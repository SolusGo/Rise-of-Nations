namespace Sovereign.Core;

public sealed partial class Simulation
{
    // Terrain deposits are fixed by the map seed. Index their bounding squares
    // once so a mounted column never scans every forest on every stride.
    private SpatialIndex<Deposit>? _fieldForests;
    private bool FieldForest(Point p)
    {
        if(_fieldForests==null)
        {
            _fieldForests=new(16);
            foreach(var grove in Terrain.Deposits)
            {
                if(grove.Kind!=DepositKind.Forest)continue;
                var size=new Point(grove.Radius,grove.Radius);
                _fieldForests.Cover(grove.Position-size,grove.Position+size,grove);
            }
        }
        var entries=_fieldForests.CellSpan(p);
        for(int i=0;i<entries.Length;i++)
            if((entries[i].Position-p).LengthSquared<entries[i].Radius*entries[i].Radius)return true;
        return false;
    }

    private float FieldStorm(Point p)
    {
        if(!State.World.Seasons || State.Weather.Count==0)return 0;
        float severity=0;
        foreach(var storm in State.Weather.Values)
            if(storm.Kind==WeatherHazard.Storm && storm.Starts<=Day && Day<storm.Ends &&
                (storm.Center-p).LengthSquared<400)severity=Math.Max(severity,EffectiveSeverity(storm));
        return Math.Clamp(severity,0,1);
    }

    private float FieldFatigue(Citizen c,Wing? wing)
    {
        if(wing==null)return c.Moving || c.Activity==Activity.Fighting ? .45f : -1.7f;
        if(c.Activity==Activity.Fighting)return .45f;
        if(!c.Moving)return wing.PaceOrder==FieldPaceOrder.Rest && !c.Field!.ShieldUp && !c.Field.Braced ? -3:-1.7f;
        float effort=wing.PaceOrder switch
        {
            FieldPaceOrder.Walk or FieldPaceOrder.Rest=>-.16f,
            FieldPaceOrder.Conserve when c.Fatigue>42=>-.27f,
            FieldPaceOrder.March=>.26f,
            FieldPaceOrder.DoubleTime when c.Fatigue<75=>1.22f,
            _=>.45f
        };
        if(wing.Action==Manoeuvre.Charge)effort+=.32f;
        var step=UnitVector(c.Path[c.Waypoint]-c.Position);
        float grade=Terrain.Height(c.Position+step)-Terrain.Height(c.Position);
        effort+=Math.Clamp(grade,0,1)*.35f+(Arm(c)?.Armour??0)*.36f;
        if(State.World.Seasons&&CurrentSeason==Season.Winter)effort+=.11f;
        return effort;
    }

    private float Exertion(float amount)=>amount<=0?amount:amount*FieldArmy.Rules.Stamina;

    private bool DrawSidearm(Citizen c,Wing w)
    {
        if(!Pole(c) || c.Field is not {} f)return false;
        var weapon=Weapon(c);
        bool wants=w.Melee || weapon==FieldWeapon.Lance&&!Rider(c);
        if(!wants && !f.Braced && weapon is FieldWeapon.Pike or FieldWeapon.Lance or FieldWeapon.LongSpear)
            wants=FindEnemy(c.Nation,c.Position,Design(c).Minimum+(f.Sidearm?.35f:0),true)!=null;
        if(wants!=f.Sidearm)
        {
            f.Braced=false;
            f.Sidearm=wants;
            f.Ready=Tick+Rules.TickRate;
            c.NextAttack=Math.Max(c.NextAttack,Time+.38f);
        }
        return wants;
    }

    public static float FlightArc(Citizen c,float distance)
    {
        if(c.Kit?.Equipped=="counterweights")return Math.Min(5,distance*.4f);
        if(c.Kit?.Equipped=="industrial-artillery")return Math.Min(4,distance*.27f);
        if(Firearm(c)||Weapon(c)==FieldWeapon.Crossbow)return 0;
        return Math.Min(3.6f,distance*(Weapon(c)==FieldWeapon.Longbow?.25f:.17f));
    }

    private bool FieldShotClear(Citizen c,Point to)
    {
        if(CrossesBuilding(c.Position,to))return false;
        float apex=FlightArc(c,c.Position.DistanceTo(to));
        if(apex==0)return ShotClear(c.Position,to,Rider(c)?2.15f:1.5f);
        float start=Terrain.Height(c.Position)+(Rider(c)?2.15f:1.5f),end=Terrain.Height(to)+1;
        for(int i=1;i<8;i++)
        {
            float t=i/8f;
            if(Terrain.Height(Point.Lerp(c.Position,to,t))>start+(end-start)*t+4*t*(1-t)*apex)return false;
        }
        return true;
    }

    private bool FriendlyLane(Citizen c,Point to) =>
        FriendlyObstacle(c.Id,c.Nation,c.Position,to,FlightArc(c,c.Position.DistanceTo(to)),Rider(c),false)==null;

    private Citizen? FriendlyObstacle(int shooter,int nation,Point from,Point to,float lift,bool mounted,bool impact)
    {
        var delta=to-from;
        float length=delta.Length;
        if(length<.01f)return null;
        var direction=delta*(1/length);
        float start=Terrain.Height(from)+(mounted?2.15f:1.55f), end=Terrain.Height(to)+1;
        Citizen? first=null;
        float nearest=length;
        // Troops hold fire for anyone in the lane. An optional second check
        // at impact catches soldiers who moved into it after release.
        foreach(var cell in _people.NearbyCells(Point.Lerp(from,to,.5f),length*.5f+.5f))
        foreach(var friend in cell)
        {
            if(friend.Nation!=nation||friend.Id==shooter||friend.Health<=0||friend.Embarked!=0 ||
                impact && (friend.Unit==null || friend.Field is {Captor:>=0}))continue;
            var offset=friend.Position-from;
            float along=Dot(offset,direction);
            if(along<.15f || along>=nearest || (offset-direction*along).LengthSquared>.1f)continue;
            float t=along/length;
            float height=start+(end-start)*t+4*t*(1-t)*lift;
            if(Terrain.Height(friend.Position)+(Rider(friend)?2.25f:friend.Field?.Braced==true?1.35f:1.75f)<height)continue;
            if(!impact)return friend;
            first=friend;
            nearest=along;
        }
        return first;
    }

    private void FireMissile(Citizen c,Citizen? target,Point aim,float damage)
    {
        float distance=c.Position.DistanceTo(aim);
        float flight=distance/ProjectileSpeed(c);
        if(FieldArmy.Rules.Projectiles && target is {Moving:true} && !HeavyGun(c))
        {
            // A trained archer leads the current leg, never a future waypoint.
            // A side step or change of direction after release can still dodge.
            Point velocity=target.Path[target.Waypoint]-aim;
            float lead=Math.Min(velocity.Length,Math.Min(2.8f,flight*MoveSpeed(target)))*Math.Clamp(Discipline(c)/90,.25f,.93f);
            var predicted=aim+UnitVector(velocity)*lead;
            if(lead>.15f && FieldShotClear(c,predicted) && FriendlyLane(c,predicted) && !StructureScreens(c.Nation,c.Position,predicted))
                aim=predicted;
        }
        var shot=new Missile(c.Id,c.Nation,target?.Id??0,c.Position,aim,damage,
            Tick+Math.Max(1,(int)Math.Ceiling(Rules.TickRate*flight)),HeavyGun(c))
            { Arc=FlightArc(c,c.Position.DistanceTo(aim)), Mounted=Rider(c), FriendlyFire=FieldArmy.Rules.FriendlyFire,
                PiercingBolt=Weapon(c)==FieldWeapon.Crossbow };
        Strike?.Invoke(new CombatStrike(c.Id,shot.Victim,c.Position,aim,c.Nation,true,1.35f){Flight=shot});
        if(FieldArmy.Rules.Projectiles)FieldArmy.Missiles.Add(shot);
        else ResolveMissile(shot);
    }

    // Re-evaluate physical cover at impact. A moving front rank may have
    // opened a gap after release. Only an actual shield on the trajectory
    // can intercept a missile meant for the soldier behind it.
    private Citizen? ShieldScreen(Missile m)
    {
        var path=m.To-m.From;
        float distance=path.Length;
        if(distance<1)return null;
        var dir=path*(1/distance);
        Citizen? best=null;
        float nearest=distance;
        foreach(var cell in _people.NearbyCells(m.To,3.5f))
        foreach(var candidate in cell)
        {
            if(candidate.Id==m.Victim || candidate.Field is not { ShieldUp:true, Captor:<0 } f ||
                candidate.Health<=0 || candidate.Embarked!=0 || !Shield(candidate) || candidate.Nation==m.Nation)continue;
            var offset=candidate.Position-m.From;
            float at=Dot(dir,offset);
            if(at<=.2f || at>=nearest || distance-at>3.5f || Dot(f.Facing,dir)>-.45f)continue;
            float width=candidate.Kit?.Equipped=="shield-casting"?.62f:.48f;
            if((offset-dir*at).LengthSquared>width*width || !MayFight(m.Nation,candidate.Nation))continue;
            float t=at/distance;
            float altitude=(Terrain.Height(m.From)+(m.Mounted?2.15f:1.55f))*(1-t)+(Terrain.Height(m.To)+1)*t+4*t*(1-t)*m.Arc;
            if(altitude>Terrain.Height(candidate.Position)+(f.Canopy?2.2f:1.88f))continue;
            nearest=at;best=candidate;
        }
        return best;
    }
}
