namespace Sovereign.Core;

// Two existing soldiers operate a single company asset. They keep their
// own orders and can leave it behind by dispersing, embarking or retreating.
public sealed class ArmouredSupport
{
    public int Driver {get;set;}
    public int Gunner {get;set;}
    public Point At {get;set;}
    public float Heading {get;set;}
    public float Fuel {get;set;}
    public float Integrity {get;set;}
    public int Shells {get;set;}
    public long Ready {get;set;}
    public long Fired {get;set;}
}
public sealed partial class Simulation
{
    private bool ServingIn(Company force,int id)=>State.Citizens.TryGetValue(id,out var c)&&
        c.Nation==force.Nation&&c.Company==force.Id&&c.Unit is not null and not UnitKind.FlagBearer&&
        c.Embarked==0&&c.Health>0&&c.Field is not {Captor:>=0}&&!c.Reserved&&c.Kit?.Seconds is not >0;
    public bool Crewed(Company force)=>force.Armour is {Integrity:>0} a&&
        ServingIn(force,a.Driver)&&ServingIn(force,a.Gunner)&&
        State.Citizens[a.Driver].Position.DistanceTo(a.At)<6&&State.Citizens[a.Gunner].Position.DistanceTo(a.At)<9;
    private Building? MotorPool(Company force,Point at,bool chassis)=>State.Buildings.Values
        .Where(b=>b.Nation==force.Nation&&b.Complete&&b.Health>0&&b.Kind==BuildingKind.VehiclePlant&&
            b.Position.DistanceTo(at)<=14&&(!chassis||b.Design?.Kits>0)&&SameShore(b.Position,at))
        .OrderBy(b=>b.Position.DistanceTo(at)).FirstOrDefault();
    public string? MusterArmour(int nation,int id,bool preview=false)
    {
        if(!HasAges||ActiveCompany(nation,id) is not {} force)return "Select an active company";
        var n=State.Nations[nation];
        if(!HasService(n,"armoured-warfare"))return "Study Armoured warfare";
        var pair=force.Members.Where(p=>ServingIn(force,p)).Select(p=>State.Citizens[p])
            .Where(c=>!c.Moving&&c.Activity!=Activity.Fighting)
            .Where(c=>force.Armour==null||c.Position.DistanceTo(force.Armour.At)<=5)
            .OrderByDescending(c=>c.Experience).ThenBy(c=>c.Id).Take(2).ToArray();
        if(pair.Length<2||pair[0].Position.DistanceTo(pair[1].Position)>5)return "Halt two soldiers together within 5 m of the vehicle or plant";
        var at=force.Armour?.At??pair[0].Position;
        if(force.Armour==null&&State.Companies.Values.FirstOrDefault(f=>f.Archived&&f.Nation==nation&&
            f.Armour is {} parkedVehicle&&parkedVehicle.At.DistanceTo(at)<4) is {} old)
        {
            if(!preview)
            {
                force.Armour=old.Armour;
                old.Armour=null;
                force.Armour!.Driver=pair[0].Id;force.Armour.Gunner=pair[1].Id;
            }
            return null;
        }
        if(force.Armour is {} parked&&!Crewed(force))
        {
            if(!preview){parked.Driver=pair[0].Id;parked.Gunner=pair[1].Id;}
            return null;
        }
        if(force.Armour is {Shells:>=12,Integrity:>=100,Fuel:>=180})return "Already serviced";
        var pool=MotorPool(force,at,force.Armour==null);
        if(pool==null)return "Rally within 14 m of a friendly Vehicle Plant"+(force.Armour==null?" with a chassis":"");
        Dictionary<Resource,float> cost=new(){{Resource.Fuel,4},{Resource.Steel,force.Armour==null?4:1},{Resource.Tools,1}};
        var door=BuildingEntrance(pool);
        if(!CanPayNearby(nation,cost,door))return "Bring fuel, steel and tools to the Vehicle Plant";
        if(preview)return null;
        foreach(var (r,v) in cost)SpendNear(nation,r,v,door);
        if(force.Armour==null)pool.Design!.Kits--;
        force.Armour=new(){At=at,Driver=pair[0].Id,Gunner=pair[1].Id,Fuel=180,Integrity=100,Shells=12,Ready=Tick+3*Rules.TickRate};
        Record(HistoricalEventKind.Company,nation,id,force.Name,at,"Armoured support commissioned",pair[0].Id,pair[1].Id);
        return null;
    }
    public string? FieldFuel(int nation,int id)
    {
        if(!HasAges||ActiveCompany(nation,id) is not {Armour:{} a} force||!Crewed(force))return "Send the crew to the vehicle";
        if(a.Fuel>90)return "Tank is over half full";
        if(!CanPayNearby(nation,new(){[Resource.Fuel]=2},a.At))return "Deliver fuel to a nearby depot";
        SpendNear(nation,Resource.Fuel,2,a.At);a.Fuel+=90;
        return null;
    }
    private void AdvanceArmour()
    {
        foreach(var force in State.Companies.Values)
        {
            if(force.Archived||force.Armour is not {} a||!Crewed(force))continue;
            var driver=State.Citizens[a.Driver];var gunner=State.Citizens[a.Gunner];
            var delta=driver.Position-a.At;
            if(delta.Length>.6f&&a.Fuel>0)
            {
                float distance=Math.Min(a.Fuel,Math.Min(delta.Length,Step*6));
                var p=a.At+delta*(distance/delta.Length);
                if(Terrain.Walkable(p)&&Navigation.Clear(a.At,p,TravelBarrier(force.Nation)))
                {
                    a.At=p;a.Fuel-=distance;a.Heading=MathF.Atan2(delta.X,delta.Y);
                    a.Ready=Math.Max(a.Ready,Tick+Rules.TickRate);
                }
            }
            if(a.Ready>Tick||a.Shells==0||a.Fuel<=0||Tick%Rules.TickRate!=0||
               gunner.Moving||driver.Moving||gunner.Stance==SoldierStance.Passive||driver.Order==Order.Move)continue;
            var enemy=_people.Around(a.At,16).Where(c=>c.Position.DistanceTo(a.At)<=16&&ValidStrike(force.Nation,c)&&ShotClear(a.At,c.Position))
                .OrderBy(c=>c.Position.DistanceTo(a.At)).ThenBy(c=>c.Id).FirstOrDefault();
            if(enemy==null)continue;
            a.Shells--;a.Ready=Tick+4*Rules.TickRate;a.Fired=Tick;
            var aim=enemy.Position-a.At;a.Heading=MathF.Atan2(aim.X,aim.Y);
            enemy.Health-=24*DefenceAgainst(enemy,gunner,true);
            if(enemy.Health<=0)enemy.DeathCause="Combat";
            AddExperience(gunner,1);
            AddFieldEffort(gunner,Rules.Service.MealPerAttack);
            RecordCombat(force.Nation,gunner,a.At,enemy.Nation,enemy.Position,enemy,false,missile:true,directShots:1);
            Strike?.Invoke(new CombatStrike(gunner.Id,enemy.Id,a.At,enemy.Position,force.Nation,true,1.5f));
            Sound?.Invoke(GameCue.Hammer,a.At,force.Nation);
        }
    }
    private float CrewProtection(Citizen target,float damage)
    {
        if(target.Company==0||!State.Companies.TryGetValue(target.Company,out var force)||force.Armour is not {} a||
           a.Driver!=target.Id&&a.Gunner!=target.Id||!Crewed(force)||target.Position.DistanceTo(a.At)>3)return damage;
        float absorbed=Math.Min(a.Integrity,damage*.54f);
        a.Integrity-=absorbed;
        if(a.Integrity<=0)
        {
            force.Armour=null;
            Tell(target.Nation,force.Name+" lost its armoured support.");
        }
        return damage-absorbed;
    }
}
