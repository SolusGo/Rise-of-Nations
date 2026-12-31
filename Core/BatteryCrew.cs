using System.Text.Json.Serialization;

namespace Sovereign.Core;

public enum BatteryDrill { Automatic, FullCrew, GunnerOnly }

public sealed partial class Wing
{
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] public BatteryDrill DrillMode {get;set;}
}

public sealed partial class FieldService
{
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] public int GunCrew {get;set;}
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] public long LoaderUntil {get;set;}
}

public sealed partial class Simulation
{
    private readonly record struct Detachment(Citizen? First,Citizen? Second)
    {
        public int Count=>First==null?0:Second==null?1:2;
    }

    // A gunner already represents a trained operator. Voluntary loaders are
    // existing foot soldiers. No one is removed from their wing or company.
    private bool CanLoad(Citizen person,Citizen gunner,Wing battery)
    {
        if(person==gunner || person.Field is not {UnderOrders:true,Routed:false,WeaponTicks:0,Training:0} post ||
            post.Wing!=battery.Id || !FieldFit(person,gunner.Nation) || person.Moving || person.Fatigue>=90 ||
            post.Stagger>Tick || person.Unit==UnitKind.FlagBearer || Rider(person) || HeavyGun(person) ||
            person.Kit?.Seconds>0 || person.RamBlows>0 || person.NextAttack>Time ||
            person.Activity is Activity.Fighting or Activity.Training || person.Orders.Count>0 ||
            person.Position.DistanceTo(gunner.Position)>3.25f)return false;
        if(State.Companies.GetValueOrDefault(person.Company)?.Armour is {Integrity:>0} armour &&
            (armour.Driver==person.Id || armour.Gunner==person.Id))return false;
        return Navigation.Clear(person.Position,gunner.Position,TravelBarrier(person.Nation));
    }

    private Detachment GatherCrew(Citizen gunner,Wing wing,HashSet<int>? allocated=null)
    {
        if(wing.DrillMode==BatteryDrill.GunnerOnly || wing.Members.Count<2)return default;
        Citizen? first=null,second=null;
        int priorityA=int.MaxValue,priorityB=int.MaxValue;
        foreach(var person in _people.Around(gunner.Position,3.25f))
        {
            if(person.Field is not {} f || f.LoaderUntil>Tick && f.GunCrew!=gunner.Id ||
                allocated?.Contains(person.Id)==true || !CanLoad(person,gunner,wing))continue;
            int cost=f.LoaderUntil>Tick?0:1+(int)((person.Position-gunner.Position).LengthSquared*1000);
            if(cost<priorityA || cost==priorityA && person.Id<first!.Id)
            {
                second=first;priorityB=priorityA;
                first=person;priorityA=cost;
            }
            else if(cost<priorityB || cost==priorityB && person.Id<second!.Id)
            {
                second=person;priorityB=cost;
            }
        }
        if(first!=null)allocated?.Add(first.Id);
        if(second!=null)allocated?.Add(second.Id);
        return new(first,second);
    }

    private bool OnLoadingDuty(Citizen person)
    {
        if(person.Field is not {GunCrew:>0} f)return false;
        if(f.LoaderUntil>Tick && State.Citizens.TryGetValue(f.GunCrew,out var gunner) &&
            InWing(gunner) is {} w && !w.Packed && w.DrillMode!=BatteryDrill.GunnerOnly &&
            FieldFit(gunner,w.Nation) && HeavyGun(gunner) && !gunner.Moving && gunner.Field is {UnderOrders:true,Routed:false} &&
            CanLoad(person,gunner,w))
        {
            person.CombatAim=gunner.Position;
            return true;
        }
        f.GunCrew=0;
        f.LoaderUntil=0;
        return false;
    }

    // The release and loading call are a single operation, so two guns
    // cannot claim the same helper on a simultaneous volley.
    private bool PrepareCrew(Citizen gunner,Wing? wing,float reload,out float duration)
    {
        duration=reload;
        if(wing==null || wing.DrillMode==BatteryDrill.GunnerOnly)return true;
        var crew=GatherCrew(gunner,wing);
        if(wing.DrillMode==BatteryDrill.FullCrew && crew.Count<2)return false;
        if(crew.Count==0)return true;
        float seconds=reload*(1-.16f*crew.Count);
        Assist(crew.First!);
        if(crew.Second!=null)Assist(crew.Second);
        duration=seconds;
        return true;

        void Assist(Citizen person)
        {
            var post=person.Field!;
            post.GunCrew=gunner.Id;
            post.LoaderUntil=Tick+Math.Max(1,(int)Math.Ceiling(seconds*Rules.TickRate));
            person.CombatAim=gunner.Position;
            person.Fatigue=Math.Min(100,person.Fatigue+Exertion(2.5f));
            AddFieldEffort(person,Rules.Service.MealPerAttack*.5f);
        }
    }

    public string BatteryReadiness(Wing wing)
    {
        var assigned=new HashSet<int>();
        int ready=0,guns=0,crew=0,shots=0;
        foreach(var gun in Ranks(wing))
        {
            if(!HeavyGun(gun))continue;
            guns++;
            shots+=Arrows(gun);
            if(gun.Field is {Routed:true} || gun.Moving || gun.Kit?.Seconds>0)continue;
            var detachment=GatherCrew(gun,wing,assigned);
            crew+=1+detachment.Count;
            if(wing.DrillMode==BatteryDrill.FullCrew && detachment.Count<2)continue;
            if(!wing.Packed && wing.PackUntil<=Tick && CanShoot(gun) && ArtilleryReady(gun) &&
                Time>=gun.NextAttack && gun.Stance!=SoldierStance.Passive && gun.Field!.Stagger<=Tick)ready++;
        }
        return $"Guns {ready}/{guns} ready   ·   Crew {crew}/{guns*(wing.DrillMode==BatteryDrill.GunnerOnly?1:3)}   ·   Rounds {shots}/{guns*Quiver}";
    }
}
