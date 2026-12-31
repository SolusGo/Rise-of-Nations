namespace Sovereign.Core;

public sealed record Armament(string Id,UnitKind Role,string Name,Dictionary<Resource,float> Cost,int Days,float March,
    float Strike,float Reload,float Reach,float Armour);

public sealed class ServiceKit
{
    public string Equipped {get;set;}="";
    public string Pending {get;set;}="";
    public int Seconds {get;set;}
    public int Site {get;set;}
    public int Fuel {get;set;}
    public long LastMove {get;set;}
}

public sealed partial class Simulation
{
    // The catalogue is immutable. This is queried on each stride and attack.
    private static class Kits
    {
        internal static readonly Dictionary<string,Armament> Lookup =
            AgeBook.Current.Armaments.ToDictionary(a=>a.Id,StringComparer.Ordinal);
    }
    public static Armament? Arm(Citizen c)=>c.Kit is {Equipped.Length:>0} k &&
        Kits.Lookup.TryGetValue(k.Equipped,out var kit) && kit.Role==c.Unit ? kit : null;
    public static bool RangedKit(Citizen c)=>c.Unit==UnitKind.Archer&&c.Kit is {Equipped.Length:>0};
    public static bool Firearm(Citizen c)=>RangedKit(c)&&c.Kit!.Equipped!="counterweights";
    private bool ArtillerySupport(Citizen gunner) => _sites.Around(gunner.Position, 6).Any(b =>
        b.Nation == gunner.Nation && b.Complete && b.Health > 0 && b.Position.DistanceTo(gunner.Position) <= 6 &&
        SameShore(b.Position,gunner.Position) &&
        (b.Kind == BuildingKind.Road || b.Kind == BuildingKind.FreightStation && b.Design?.Paused!=true &&
            State.Railways.Values.Any(r => r.Nation == b.Nation && (r.From == b.Id || r.To == b.Id) &&
                RailStation(b.Nation,r.From)&&RailStation(b.Nation,r.To)&&DispatchTrack(r)!=null)));
    public string? DeploymentProblem(Citizen gunner)
    {
        if(gunner.Kit is not {} kit)return null;
        int delay=kit.Equipped switch
        {
            "counterweights"=>4,"field-cannons"=>2,"industrial-artillery"=>3,_=>0
        };
        if(delay==0)return null;
        if(gunner.Moving)return "Halt to deploy";
        if(kit.Equipped=="industrial-artillery"&&!ArtillerySupport(gunner))
            return "Move within 6 m of a friendly road or reopen the rail connection";
        return Tick-kit.LastMove<delay*Rules.TickRate?"Deploying":null;
    }
    public bool ArtilleryReady(Citizen gunner)=>DeploymentProblem(gunner)==null;
    private static float FortDamage(Citizen c, bool shooting) => !shooting ? .72f : c.Kit?.Equipped switch
    {
        "counterweights" => 3, "field-cannons" => 2.8f, "industrial-artillery" => 3.5f, _ => .72f
    };
    public static Resource Ammunition(Citizen c)=>Firearm(c)?Resource.Steel:Resource.Wood;
    public string? RefitProblem(int owner,Citizen c,Armament design) =>
        RefitProblem(owner,c,design,explain:true);

    private string? RefitProblem(int owner,Citizen c,Armament design,bool explain)
    {
        if(!HasAges||!AgeBook.Current.Armaments.Contains(design)||c.Nation!=owner||c.Unit!=design.Role||
            !TryFighter(c.Id,out var found)||found!=c||c.Health<=0)return "Wrong service role";
        if(!State.Nations[owner].Research.Completed.Contains(design.Id))return "Study "+Rules.Technologies[design.Id].Name;
        if(c.Field is {Captor:>=0} or {Routed:true})return "Unavailable for training";
        if(c.Field is {WeaponTicks:>0} or {Training:>0})return "Already training";
        if(!State.Nations[owner].Computer && Weapon(c)!=FieldWeapon.Standard && (design.Role==UnitKind.Archer || design.Id is "motor-logistics" or "spearcraft"))
            return "Restore the service weapon at barracks first";
        if(c.Field is {Horse:>0} or {Training:>0} && design.Id is "industrial-artillery" or "counterweights" or "field-cannons" or "motor-logistics")return "Mounted service incompatible";
        if(c.Kit?.Equipped==design.Id)return "Equipped";
        if(c.Kit?.Seconds>0)return "Already training";
        if(c.Embarked!=0||c.Moving||c.Activity==Activity.Fighting||c.RamBlows>0)return "Return to a safe garrison";
        if(RefitSite(c)==null)return "Halt within 12 m of a friendly barracks";
        if(!CanPayNearby(owner,design.Cost,c.Position))return !explain ? "Supply" : "Supply "+string.Join(", ",design.Cost.Select(x=>$"{x.Value} {x.Key}"));
        return null;
    }
    private Building? RefitSite(Citizen c)
    {
        foreach (var cell in _sites.NearbyCells(c.Position, 12))
        foreach (var site in cell)
            if (site.Nation == c.Nation && site.Kind == BuildingKind.Barracks && site.Complete &&
                site.Health > 0 && site.Position.DistanceTo(c.Position) <= 12 && SameShore(site.Position, c.Position))
                return site;
        return null;
    }
    public bool BeginRefit(int owner,Citizen c,Armament design)
    {
        if(RefitProblem(owner,c,design,explain:false)!=null)return false;
        foreach(var (r,v) in design.Cost)SpendNear(owner,r,v,c.Position);
        var kit=c.Kit??=new();
        kit.Pending=design.Id;kit.Seconds=(int)Math.Ceiling(design.Days*Rules.SecondsPerDay);
        kit.Site=RefitSite(c)!.Id;
        return true;
    }
    private bool ServiceEquipment(Citizen soldier)
    {
        var kit=soldier.Kit;
        if(kit==null)return false;
        if(soldier.Moving)kit.LastMove=Tick;
        if(kit.Seconds>0&&!soldier.Moving&&RefitSite(soldier) is {} facility)
        {
            kit.Site=facility.Id;
            if(Tick%Rules.TickRate==0&&--kit.Seconds==0)
            {
                kit.Equipped=kit.Pending;kit.Pending="";kit.LastMove=Tick;kit.Fuel=kit.Equipped=="motor-logistics"?72:0;
                if(soldier.Field is {} f && (soldier.Unit==UnitKind.Archer || kit.Equipped is "motor-logistics" or "spearcraft"))
                {
                    f.Weapon=FieldWeapon.Standard;
                    f.Sidearm=false;
                }
                soldier.ShotsUsed=soldier.EquipmentWear=0;
                Record(HistoricalEventKind.Enlistment,soldier.Nation,soldier.Id,soldier.PersonalName,soldier.Position,
                    "Retrained · "+Arm(soldier)?.Name,kit.Site);
            }
            soldier.Activity=Activity.Training;
            return true;
        }
        if(kit.Equipped=="motor-logistics"&&soldier.Moving&&Tick%Rules.TickRate==0)
        {
            if(kit.Fuel<=0&&CanPayNearby(soldier.Nation,new(){[Resource.Fuel]=1},soldier.Position))
            {
                SpendNear(soldier.Nation,Resource.Fuel,1,soldier.Position);kit.Fuel=24;
            }
            if(kit.Fuel>0)kit.Fuel--;
        }
        if(soldier.Field==null&&!HasLocalInventories&&NeedsArrows(soldier)&&State.Nations[soldier.Nation].Amount(Ammunition(soldier))>=1)
        {
            State.Nations[soldier.Nation].Spend(Ammunition(soldier),1);
            soldier.ShotsUsed-=ArrowBundle;
            BattleDelivery(soldier,Ammunition(soldier));
        }
        return false;
    }
    private void ModerniseForce(Nation n)
    {
        if(n.Administration.Paused||n.MealCoverage<.96f)return;
        if(n.Computer&&n.Amount(Resource.Gold)>65&&n.Amount(Resource.Fuel)>10&&HasService(n,"armoured-warfare"))
            foreach(var force in State.Companies.Values.Where(f=>!f.Archived&&f.Nation==n.Id))
            {
                if(force.Armour is {Shells:>3,Fuel:>30,Integrity:>50}&&Crewed(force))continue;
                if(MusterArmour(n.Id,force.Id)==null)break;
            }
        // Only one refit can begin per review. The nation's available
        // designs stay fixed until then, but artillery support is local.
        Dictionary<UnitKind,Armament?>? automatic=null;
        foreach(var c in ReviewRoster(n.Id).Where(c=>c.Nation==n.Id&&c.Unit!=null&&!c.Moving&&c.Embarked==0&&
            c.Kit?.Seconds is not >0&&c.Activity==Activity.Guarding))
        {
            var force=State.Companies.GetValueOrDefault(c.Company);
            var requested=force?.Templates?.GetValueOrDefault(c.Unit!.Value);
            if(requested==null&&(!n.Computer||n.Amount(Resource.Gold)<45))continue;
            if(c.Field is {WeaponTicks:>0} or {Training:>0} or {Captor:>=0})continue;
            var role=c.Unit!.Value;
            Armament? a;
            if(requested!=null)
            {
                if(!Kits.Lookup.TryGetValue(requested,out a)||a.Role!=role||!n.Research.Completed.Contains(a.Id))continue;
            }
            else
            {
                automatic??=[];
                if(!automatic.TryGetValue(role,out a))
                    automatic[role]=a=AgeBook.Current.Armaments.LastOrDefault(item=>
                        item.Role==role&&n.Research.Completed.Contains(item.Id));
                if(a?.Id=="industrial-artillery"&&!ArtillerySupport(c))
                    a=AgeBook.Current.Armaments.LastOrDefault(item=>item.Role==role&&
                        item.Id!="industrial-artillery"&&n.Research.Completed.Contains(item.Id));
            }
            if(a!=null&&a.Id!=c.Kit?.Equipped&&BeginRefit(n.Id,c,a))break;
        }
    }
    private float DefenceAgainst(Citizen target,Citizen? attacker,bool ranged)
    {
        var arm=Arm(target);
        float factor=1-(arm?.Armour??0)*EquipmentCondition(target);
        if(arm?.Id=="spearcraft"&&!ranged&&target.Order==Order.Hold&&attacker?.Unit==UnitKind.Scout)factor*=.69f;
        if(ranged&&target.Unit==UnitKind.Archer&&_people.Around(target.Position,3.6f).Any(c=>
            c.Nation==target.Nation&&c.Health>0&&c.Kit?.Equipped=="shield-casting"&&c.Position.DistanceTo(target.Position)<3.6f))
            factor*=.79f;
        return factor;
    }
}
