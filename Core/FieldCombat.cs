namespace Sovereign.Core;

public sealed record Missile(int Shooter,int Nation,int Victim,Point From,Point To,float Damage,long Impact,bool Battery)
{
    public float Arc {get;init;}
    public bool FriendlyFire {get;init;}
    public bool Mounted {get;init;}
    // Null on old flights. New shots retain their penetration even if the
    // shooter changes weapons, leaves service or dies before impact.
    public bool? PiercingBolt {get;init;}
}

public sealed partial class Simulation
{
    private const float GunMinimum=5;
    public string? TrainMount(Citizen c)
    {
        if(c.Field is {WeaponTicks:>0} || c.Kit?.Seconds>0)return "Already training";
        if(FootWeapon(Weapon(c)))return "Restore service weapon before mounting";
        if(!State.Citizens.TryGetValue(c.Id,out var person) || person!=c)return "Unavailable for training";
        if(!FieldFit(c,c.Nation)||HeavyGun(c)||c.Kit?.Equipped=="motor-logistics"||c.Unit is UnitKind.Slinger or UnitKind.Clubman)
            return "Incompatible service";
        if(c.Moving||c.Activity==Activity.Fighting||c.Field is {Routed:true} or {Training:>0})return "Halt and recover first";
        if(c.Field is {Horse:>0} f)
        {
            if(f.Dismounted&&f.Wind<20)return "Rest the mount first";
            f.Dismounted=!f.Dismounted;
            f.Momentum=0;
            if(Weapon(c)==FieldWeapon.Lance)f.Sidearm=f.Dismounted;
            return null;
        }
        if(HasAges&&!Studied(c,"horsemanship") && !(c.Unit==UnitKind.Scout && CurrentAge(c.Nation)>=3 && Studied(c,"domestication")))
            return c.Unit==UnitKind.Scout?"Reach Bronze and research Domestication":"Research Horsemanship";
        if(RefitSite(c)==null)return "Halt within 12 m of a barracks";
        var horse=HasFood?Food.Herds.FirstOrDefault(p=>p.Value.Nation==c.Nation && p.Value.Species==StockKind.Horses &&
            p.Value.Adults>0 && p.Value.Health>.45f && State.Buildings.TryGetValue(p.Key,out var pen)&&pen.Complete &&
            pen.Health>0 && pen.Position.DistanceTo(c.Position)<=45 && SameShore(pen.Position,c.Position)).Value:null;
        if(HasFood&&horse==null)return "Needs an adult horse within 45 m";
        Dictionary<Resource,float> cost=new(){[Resource.Food]=6,[Resource.Gold]=HasFood?3:9,[Resource.Wood]=2};
        if(!CanPayNearby(c.Nation,cost,c.Position))return $"Requires 6 food, 2 wood and {cost[Resource.Gold]} gold";
        foreach(var (r,n) in cost)SpendNear(c.Nation,r,n,c.Position);
        if(horse!=null)horse.Adults--;
        (c.Field??=new()).Training=(int)MathF.Ceiling(Rules.SecondsPerDay*Rules.TickRate);
        return null;
    }

    private float FieldPace(Citizen c,FieldService f)
    {
        if(f.Captor>=0||Tick<f.Stagger)return 0;
        var w=f.UnderOrders?InWing(c):null;
        float slope=Math.Clamp(TravelSlope(c,c.Position),0,.6f);
        float pace=(1-slope*.38f)*(FloodAt(c.Position)?.72f:1)*(1-c.Fatigue*.0038f);
        if(Rider(c))pace*=(c.Kit?.Equipped=="horsemanship"?1:1.25f)*(1+f.Momentum*.32f)*(1-slope*.62f)*(.72f+f.Wind*.0028f);
        if(w?.Action==Manoeuvre.Charge && c.Fatigue<80)pace*=1.15f;
        if(w?.Ability==Signal.ForcedMarch&&c.Fatigue<90&&InCommand(c,w))pace*=1.24f;
        if(w!=null && !f.Routed)
        {
            if(State.World.Seasons && CurrentSeason==Season.Winter)pace*=Rider(c)?.84f:.92f;
            if(FieldForest(c.Position))pace*=Rider(c)?.69f:HeavyGun(c)?.74f:.91f;
            pace*=w.PaceOrder switch
            {
                FieldPaceOrder.Walk or FieldPaceOrder.Rest=>.58f,
                FieldPaceOrder.Conserve when c.Fatigue>42=>.66f,
                FieldPaceOrder.DoubleTime when c.Fatigue<75=>1.24f,
                FieldPaceOrder.March=>.9f,
                _=>1
            };
        }
        if(f.ShieldUp)pace*=.76f;
        if(w?.Plan.Shape is Formation.Square or Formation.PikeSquare or Formation.Phalanx)pace*=.85f;
        if(w?.Action==Manoeuvre.FallBack)pace*=.7f;
        return pace;
    }

    private void RiderStep(Citizen c,FieldService f,Point from)
    {
        Point delta=c.Position-from;
        // A rider can reach the enemy just after a combat pulse. Collision
        // holds the horse in place until the next strike. Keep the arriving
        // impulse only until that pulse, never through a queue or a turn.
        int interval=Math.Max(1,Rules.TickRate/2);
        float forward=Dot(f.Facing,UnitVector(delta));
        float speed=delta.Length/Step;
        bool impact=speed<=4 && (delta.LengthSquared==0 || forward>.73f) &&
            c.TrafficWait>0 && c.TrafficWait<=interval && (Tick%interval!=0 || c.TrafficWait==1) &&
            f.UnderOrders && f.Momentum>.38f && Tick>=f.Stagger && FieldArmy.Rules.Momentum>0 &&
            InWing(c)?.Action==Manoeuvre.Charge && _steps.HasChargeContact(this,c,f.Facing);
        float gain=speed>4 && forward>.73f && f.Wind>12 && c.Fatigue<85 && Tick>=f.Stagger ?
            delta.Length*(1-TravelSlope(c,from))*.085f:impact?0:-Step*1.5f;
        float limit=FieldArmy.Rules.Momentum<=0?0:HasAges&&!Studied(c,"horsemanship")?.45f:1;
        f.Momentum=Math.Clamp(f.Momentum+gain,0,limit);
        f.Wind=Math.Max(0,f.Wind-delta.Length*(.22f+.36f*f.Momentum));
    }

    public float Discipline(Citizen c)=>Math.Clamp((IsLevy(c.Unit!.Value)?34:56)+(int)Rank(c)*8+
        (c.Field?.Drill??0)+Math.Min(10,c.ServiceDays*.25f)-c.Fatigue*.18f-c.ShortMeals*2+
        (State.Nations[c.Nation].Profile?.Doctrine==MilitaryDoctrine.ProfessionalArmy?6:0),5,100);

    private void TurnSoldier(Citizen c,FieldService f,Wing? w)
    {
        Point desired=f.Aim;
        if(c.CombatAim is {} foe && (!f.Braced && (!f.ShieldUp||Dot(f.Aim,UnitVector(foe-c.Position))>.6f)))
            desired=foe-c.Position;
        else if(c.Moving && (w==null||w.Action is Manoeuvre.Charge or Manoeuvre.March or Manoeuvre.Retreat || Rider(c)))
            desired=c.Path[c.Waypoint]-c.Position;
        if(desired.Length<.01f)return;
        float delta=MathF.Atan2(f.Facing.X*desired.Y-f.Facing.Y*desired.X,Dot(f.Facing,desired));
        float turn=(HeavyGun(c)?.36f:Rider(c)?1.05f-f.Momentum*.65f:f.ShieldUp?.82f:1.62f)
            *(.8f+Discipline(c)*.004f)*(1-c.Fatigue*.004f)*(1-(Arm(c)?.Armour??0))*(1-Math.Min(.4f,TravelSlope(c,c.Position)));
        f.Facing=Point.Polar(MathF.Atan2(f.Facing.Y,f.Facing.X)+Math.Clamp(delta,-turn,turn),1);
        if(Math.Abs(delta)>.55f){f.Ready=Tick+Rules.TickRate;f.Braced=false;}
    }

    private float FieldReach(Citizen c,bool shooting)
    {
        float range=WeaponReach(c.Unit!.Value,shooting,Arm(c));
        if(Weapon(c)!=FieldWeapon.Standard && (shooting||!Bow(c)))range=Design(c).Reach;
        if(c.Field is not {UnderOrders:true} f)return range;
        if(!shooting && (Bow(c)||f.Sidearm))return 1.6f;
        if(shooting)
        {
            if(State.World.Seasons&&CurrentSeason==Season.Winter)range*=.90f;
            if(FieldForest(c.Position))range*=.85f;
            return range*(1-.25f*FieldStorm(c.Position));
        }
        if(Pole(c))range+=f.Braced?1.1f:.35f;
        return range;
    }

    private bool InArc(Citizen c,Point p,bool ranged)
    {
        // The same minimum applies to an individual gun and to a battery,
        // including explicitly focused targets that bypass automatic search.
        if(ranged && HeavyGun(c) && (p-c.Position).LengthSquared<GunMinimum*GunMinimum)return false;
        if(c.Field is not {UnderOrders:true} f)return true;
        float dot=Dot(f.Facing,UnitVector(p-c.Position));
        if(dot<(HeavyGun(c)?.955f:ranged?.7f:f.Braced?.55f:-.1f))return false;
        if(!ranged)return true;
        var w=InWing(c);
        if(w==null)return true;
        if((w.Packed || w.PackUntil>Tick)&&HeavyGun(c)||w.Fire==FireRule.Hold||w.Fire==FireRule.Volley&&Tick!=w.Volley)return false;
        float distance=p.DistanceTo(c.Position);
        if(w.Fire==FireRule.Controlled&&distance>AttackRange(c)*.78f)return false;
        if(Time>=c.NextAttack && !FriendlyLane(c,p))return false;
        return true;
    }

    public float Protection(Citizen target,Point origin,bool ranged)
    {
        if(target.Field is not {ShieldUp:true} f||!Shield(target))return 1;
        float dot=Dot(f.Facing,UnitVector(origin-target.Position));
        // The overhead rank trades some frontal melee cover for
        // protection from plunging arrows from either flank.
        if (f.Canopy && ranged) dot=Math.Max(.85f,dot);
        else if (f.Canopy) dot*=.5f;
        if(dot<.32f)return 1;
        var w=InWing(target);
        float readiness=(target.Kit?.Equipped is "shield-casting" or "plated-armour"?1:.78f)*(1-target.Fatigue*.0055f)*(.55f+EquipmentCondition(target)*.45f)*(.65f+(w?.Integrity??0)*.0035f);
        return 1-(ranged?w?.Plan.Shape==Formation.Testudo?.89f:.73f:.49f)*dot*readiness;
    }

    private float ContactDamage(Citizen c,Citizen target,float damage)
    {
        if(c.Field is {UnderOrders:true} a)
        {
            if(Pole(c)&&!a.Sidearm && target.Position.DistanceTo(c.Position)<(Weapon(c)==FieldWeapon.Standard?1.35f:Design(c).Minimum))damage*=.58f;
            if(FieldArmy.Rules.Momentum>0 && Rider(c)&&a.Momentum>.38f && Dot(a.Facing,UnitVector(target.Position-c.Position))>.7f)
            {
                float readiness=target.Field is {ShieldUp:true} defence && Dot(defence.Facing,UnitVector(c.Position-target.Position))>.55f?
                    1-(InWing(target)?.Integrity??0)*.003f:1;
                float force=a.Momentum*(c.Kit?.Equipped=="plated-armour"?1.5f:1)*FieldArmy.Rules.Momentum*
                    (Weapon(c)==FieldWeapon.Lance&&!a.Sidearm?1.28f:1)*readiness;
                if(target.Field is {Braced:true} b && Pole(target)&&Dot(b.Facing,UnitVector(c.Position-target.Position))>.55f)
                {
                    a.Horse=Math.Max(0,a.Horse-62*force); a.Resolve=Math.Max(0,a.Resolve-17*FieldArmy.Rules.Morale);
                    if(a.Horse==0)a.Dismounted=true;
                    a.Stagger=Tick+Rules.TickRate*2;
                    damage*=.25f;
                }
                else
                {
                    damage*=1+force*1.75f;
                    if(target.Field is {} t)
                    {
                        t.Stagger=Math.Max(t.Stagger,Tick+(int)(Rules.TickRate*force*(t.ShieldUp?.35f:1)));
                        if(target.Unit!=null && t.UnderOrders)
                        {
                            float mass=Rider(target)||HeavyGun(target)?1.65f:t.ShieldUp?1.35f:1;
                            float shove=Math.Min(.42f,.42f*force/mass);
                            if(shove>t.Recoil.Length)t.Recoil=UnitVector(target.Position-c.Position)*shove;
                        }
                        t.Resolve=Math.Max(0,t.Resolve-10*force*FieldArmy.Rules.Morale);
                    }
                }
                a.Momentum=0; a.Wind=Math.Max(0,a.Wind-14);
            }
        }
        return damage;
    }

    private void Wound(Citizen? attacker,Citizen victim,Point origin,float damage,bool ranged,bool? piercingBolt=null)
    {
        float guard=Protection(victim,origin,ranged);
        if(HasAges)
        {
            float armour=DefenceAgainst(victim,attacker,ranged);
            if(ranged && (piercingBolt ?? (attacker!=null && Weapon(attacker)==FieldWeapon.Crossbow)))
                armour+=(1-armour)*.46f;
            damage=CivilProtection(victim,CrewProtection(victim,damage*armour));
        }
        if(victim.Unit!=null && victim.Field is {} f)
        {
            float facing=Dot(f.Facing,UnitVector(origin-victim.Position));
            f.LastHit=Tick;
            if(facing<-.3f)damage*=1.22f;
            if(Rider(victim))
            {
                f.Horse=Math.Max(0,f.Horse-damage*(!ranged&&attacker!=null&&Pole(attacker)?1.15f:.28f));
                if(f.Horse==0)
                {
                    f.Dismounted=true;
                    f.Momentum=0;
                    f.Stagger=Math.Max(f.Stagger,Tick+Rules.TickRate);
                    f.Resolve=Math.Max(0,f.Resolve-8*FieldArmy.Rules.Morale);
                }
            }
            f.Resolve=Math.Max(0,f.Resolve-(damage*guard*.36f+(facing<0?5:0))*(1-Discipline(victim)*.004f)*FieldArmy.Rules.Morale);
            if(guard<1)victim.Fatigue=Math.Min(100,victim.Fatigue+Exertion(!ranged&&attacker!=null&&Weapon(attacker)==FieldWeapon.Axe?7:1.5f));
        }
        victim.Health-=damage*guard;
        if(victim.Health<=0)victim.DeathCause="Combat";
    }

    public string? OrderBombardment(Wing wing,Point point)
    {
        if(wing.Packed || wing.PackUntil>Tick)return "Deploy the guns first";
        if(VisibilityAt(wing.Nation,point)!=Sight.Visible)return "Select visible ground";
        var ready=Ranks(wing).Where(c=>HeavyGun(c)&&!c.Moving && CanShoot(c) && c.Field!.Routed==false &&
            c.Position.DistanceTo(point)>=GunMinimum && c.Position.DistanceTo(point)<=FieldReach(c,true) &&
            FieldShotClear(c,point) && !StructureScreens(c.Nation,c.Position,point)).ToArray();
        if(ready.Length==0)return "No stationary, loaded gun in range with a clear shot";
        if(wing.DrillMode==BatteryDrill.FullCrew)
        {
            ready=ready.Where(c=>GatherCrew(c,wing).Count==2).ToArray();
            if(ready.Length==0)return "Full crew needs two idle foot soldiers from this group within 3.25 m of a gun";
        }
        DelegateWing(wing,Delegation.Manual);
        wing.Focus=0;
        SetFire(wing,FireRule.Free);
        wing.Bombard=point;
        wing.BombardUntil=Tick+Rules.TickRate*10;
        foreach(var gunner in ready)
        {
            var f=gunner.Field!;
            f.UnderOrders=true;
            f.Aim=UnitVector(point-gunner.Position);
            f.SalvoDue=wing.BombardUntil;
        }
        return null;
    }

    private void FireBattery(Citizen c,Wing wing,Point point)
    {
        var f=c.Field!;
        if(f.SalvoDue!=wing.BombardUntil || c.Moving || !CanShoot(c) || c.Stance==SoldierStance.Passive)return;
        c.CombatAim=point;
        if (Time<c.NextAttack || !ArtilleryReady(c) || !InArc(c,point,true) || VisibilityAt(c.Nation,point)!=Sight.Visible ||
            c.Position.DistanceTo(point)>FieldReach(c,true)||!FieldShotClear(c,point)||StructureScreens(c.Nation,c.Position,point))return;
        float reload=Rules.Units[UnitKind.Archer].AttackSeconds*(Arm(c)?.Reload??1);
        if(!PrepareCrew(c,wing,reload,out reload))return;
        f.SalvoDue=0;
        c.Activity=Activity.Fighting;
        AddFieldEffort(c,Rules.Service.MealPerAttack);
        c.NextAttack=Time+reload+c.Fatigue*.004f;
        float damage=StrikeDamage(c,UnitKind.Archer,true,false)*(1-c.Fatigue*.004f)*(.72f+Discipline(c)*.0035f);
        c.Fatigue=Math.Min(100,c.Fatigue+Exertion(1.1f));
        FieldShot(c,point,1,-1);
        FireMissile(c,null,point,damage);
    }

    private IEnumerable<byte> LandMissiles(bool refreshOnImpact=false)
    {
        var list=FieldArmy.Missiles;
        if(list.Count==0)yield break;
        int keep=0;
        for(int i=0;i<list.Count;i++)
        {
            if(i%8==0 && SliceDue)yield return 0;
            var m=list[i];
            if(m.Impact>Tick){list[keep++]=m;continue;}
            if(refreshOnImpact)
            {
                // Between combat censuses the screen, the shooter and the
                // target can change cells. Use current positions just as a
                // reload would, once per actual impact tick.
                RefreshPeople();
                refreshOnImpact=false;
            }
            ResolveMissile(m);
        }
        list.RemoveRange(keep,list.Count-keep);
    }

    private void ResolveMissile(Missile m)
    {
        if(StructureScreens(m.Nation,m.From,m.To) || CrossesBuilding(m.From,m.To))return;
        State.Citizens.TryGetValue(m.Shooter,out var shooter);
        if(shooter?.Unit==null || shooter.Nation!=m.Nation)shooter=null;
        if(!m.Battery)
        {
            var block=ShieldScreen(m);
            if(m.FriendlyFire && FriendlyObstacle(m.Shooter,m.Nation,m.From,m.To,m.Arc,m.Mounted,true) is {} ally &&
                (block==null || Dot(ally.Position-block.Position,m.To-m.From)<0))block=ally;
            if(block!=null)Impact(block,true);
            else if(State.Citizens.TryGetValue(m.Victim,out var target))Impact(target,false);
        }
        else
        {
            // Record hostiles first so an opening bombardment includes its
            // collateral losses regardless of spatial bucket iteration order.
            foreach(var c in _people.Around(m.To,2.8f))if(c.Nation!=m.Nation)Impact(c,false);
            if(m.FriendlyFire)foreach(var c in _people.Around(m.To,2.8f))if(c.Nation==m.Nation)Impact(c,false);
        }

        void Impact(Citizen c,bool blocked)
        {
            if(c.Health<=0||c.Unit==null||c.Embarked!=0||c.Id==m.Shooter||c.Field is {Captor:>=0})return;
            bool friendly=c.Nation==m.Nation;
            if(friendly?!m.FriendlyFire:!MayFight(m.Nation,c.Nation))return;
            float gap=c.Position.DistanceTo(m.To);
            if(!blocked && gap>(m.Battery?2.8f:1.5f))return;
            if(m.Battery && (StructureScreens(m.Nation,m.To,c.Position)||CrossesBuilding(m.To,c.Position)))return;
            Wound(shooter,c,m.From,m.Damage*(m.Battery?1-gap*.27f:1),true,m.PiercingBolt);
            if(friendly){NoteFriendlyHit(m,c);return;}
            RecordCombat(m.Nation,shooter,m.From,c.Nation,c.Position,c,false,missile:true,artillery:m.Battery);
            if(shooter is {Health:>0})AddExperience(shooter,c.Health<=0?3.2f:1);
        }
    }

    private void NoteFriendlyHit(Missile shot,Citizen victim)
    {
        if(victim.Health<=0)victim.DeathCause="Friendly fire";
        // Never open a battle against the shooter's own nation or award
        // experience for a friendly hit outside an existing engagement.
        int enemy=State.Citizens.GetValueOrDefault(shot.Victim)?.Nation??-1;
        var battle=State.ActiveBattles.Values.Where(b=>Related(b,shot.Nation,enemy,shot.To))
            .OrderByDescending(b=>b.ServiceHits?.ContainsKey(shot.Shooter)==true)
            .ThenBy(b=>b.Position.DistanceTo(shot.To)).ThenBy(b=>b.Id).FirstOrDefault();
        Record(HistoricalEventKind.MilitaryService,victim.Nation,victim.Id,victim.PersonalName,
            victim.Position,victim.Health<=0?"Killed by friendly fire":"Hit by friendly fire",battle?.Id??0);
        if(battle==null)return;
        var side=battle.First.Nation==victim.Nation?battle.First:battle.Second;
        side.FriendlyHits++;
        if((battle.ServiceHits??=[]).TryAdd(victim.Id,0))
        {
            side.Engaged++;
            if(side.OpeningRoster is {} roster && Array.BinarySearch(roster,victim.Id)<0)side.Reinforcements++;
        }
        if(victim.Health>0 || victim.FinalBattle!=0)return;
        side.FriendlyDeaths++;
        if(InWing(victim)?.Officer==victim.Id)side.OfficersLost++;
        RegisterLoss(victim,side,battle);
    }
}
