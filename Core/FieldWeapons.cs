using System.Text.Json.Serialization;

namespace Sovereign.Core;

// A specialist weapon is carried by an existing soldier. The service kit still
// controls armour, research, artillery, firearms, fuel and company templates.
public enum FieldWeapon { Standard, ShortSpear, LongSpear, Pike, Axe, Longsword, Lance, Longbow, Crossbow, Javelin }
public enum FieldPaceOrder { Automatic, Rest, Walk, March, DoubleTime, Conserve }

public sealed partial class FieldService
{
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] public FieldWeapon Weapon {get;set;}
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] public FieldWeapon Learning {get;set;}
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] public int WeaponTicks {get;set;}
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] public bool Sidearm {get;set;}
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] public float WearCarry {get;set;}
}

public sealed partial class Wing
{
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] public FieldPaceOrder PaceOrder {get;set;}
}

public sealed partial class Simulation
{
    private sealed record WeaponDesign(string Name,string? Research,float Reach,float Minimum,float Recovery,
        float Damage,float Exertion, Dictionary<Resource,float> Materials,string Instructions);

    private static readonly WeaponDesign[] Weapons =
    [
        new("Service weapon",null,0,0,1,1,1,[],"Restore the current service kit. Spent ammunition stays spent."),
        new("Short spear","spearcraft",2.45f,.8f,.82f,.91f,.87f,new(){[Resource.Wood]=2},"Foot infantry or spearmen. Quick recovery, one hand free for a shield."),
        new("Long spear","spearcraft",3.55f,1.35f,1.09f,1.07f,1.1f,new(){[Resource.Wood]=4},"Foot infantry or spearmen. Reach past the first rank, both hands required."),
        new("Pike","plated-armour",4.65f,2,1.37f,1.2f,1.45f,new(){[Resource.Wood]=5,[Resource.Iron]=2},"Foot infantry or spearmen. A long defensive reach but vulnerable inside the point."),
        new("Battle axe","bronze-casting",1.95f,.3f,1.29f,1.16f,1.32f,new(){[Resource.Wood]=2,[Resource.Stone]=2},"Foot infantry. Heavy blows fatigue a blocking shield arm."),
        new("Longsword","tempered-arms",2.58f,.45f,1.15f,1.16f,1.19f,new(){[Resource.Iron]=3,[Resource.Gold]=1},"Foot infantry. Two-handed cuts with an extended reach."),
        new("Lance","horsemanship",3.6f,1.85f,1.3f,1.06f,1.32f,new(){[Resource.Wood]=4,[Resource.Iron]=1},"Mounted scouts, infantry or spearmen. Best at speed, sidearm on foot."),
        new("Longbow","composite-bows",17,1.65f,1.24f,1.2f,1.22f,new(){[Resource.Wood]=6,[Resource.Gold]=2},"Foot archers. Long, high trajectory over friendly ranks."),
        new("Crossbow","counterweights",14,1.65f,1.63f,1.6f,1.26f,new(){[Resource.Wood]=4,[Resource.Iron]=2},"Foot archers. Flat flight, good armour penetration, long stationary reload."),
        new("Javelin","spearcraft",7,1.55f,.76f,.95f,1.08f,new(){[Resource.Wood]=3},"Archers. Short throws while moving, drains the quiver twice as fast.")
    ];

    public static FieldWeapon Weapon(Citizen c)=>c.Field is {} f && (uint)f.Weapon<Weapons.Length ? f.Weapon : FieldWeapon.Standard;
    private static WeaponDesign Design(Citizen c)=>Weapons[(int)Weapon(c)];
    private static bool FootWeapon(FieldWeapon weapon)=>weapon is not (FieldWeapon.Standard or FieldWeapon.Lance or FieldWeapon.Javelin);

    public static float ProjectileSpeed(Citizen c)=>Weapon(c) switch
    {
        FieldWeapon.Crossbow=>38, FieldWeapon.Longbow=>30, FieldWeapon.Javelin=>18,
        _=>Firearm(c)?68:c.Unit==UnitKind.Slinger?21:24
    };

    public string WeaponDescription(FieldWeapon weapon)
    {
        var d=Weapons[(int)weapon];
        string study=HasAges&&d.Research!=null ? " · "+Rules.Technologies[d.Research].Name : "";
        string cost=d.Materials.Count==0?"":$"  ·  {string.Join(", ",d.Materials.Select(pair=>$"{pair.Value} {pair.Key}"))} each  ·  {d.Reach:0.##} m";
        return $"{d.Name}{study}{cost}  ·  {d.Instructions}";
    }

    public string FieldSummary(Wing w)
    {
        var ranks=Ranks(w).ToArray();
        if(ranks.Length==0)return "No active soldiers";
        var parts=new List<string>();
        var study=ranks.Where(c=>c.Field!.WeaponTicks>0).ToArray();
        if(study.Length>0)parts.Add($"{study.Length} training, up to {study.Max(c=>c.Field!.WeaponTicks)*Step:0.#} s remaining near barracks");
        var archers=ranks.Where(c=>c.Unit==UnitKind.Archer).ToArray();
        if(archers.Length>0)parts.Add($"Shots {archers.Sum(Arrows)}/{archers.Length*Quiver}, {archers.Count(NeedsArrows)} need ammunition");
        var guns=archers.Where(HeavyGun).ToArray();
        if(guns.Length>0)
        {
            parts.Add(BatteryReadiness(w));
        }
        var riders=ranks.Where(Rider).ToArray();
        if(riders.Length>0)parts.Add($"Mounts {riders.Length}  ·  {riders.Average(c=>c.Field!.Horse):0}% health  ·  {riders.Average(c=>c.Field!.Wind):0}% wind");
        if(HasLocalInventories)
        {
            float daily=ranks.Sum(FieldMeal),food=ranks.Sum(c=>c.Rations);
            var companies=ranks.Where(c=>c.Company!=0).Select(c=>c.Company).ToHashSet();
            int carriers=State.Citizens.Values.Count(c=>c.Health>0&&c.Resupply is {} route&&companies.Contains(route.Company));
            parts.Add($"{food:0.#} rations at {daily:0.#}/day, {food/Math.Max(.01f,daily):0.#} days pooled, {ranks.Count(c=>FieldDays(c)<1)} below one day");
            parts.Add($"{carriers} company carriers  ·  {ranks.Count(NeedsRepair)} worn kits");
        }
        else parts.Add($"National food  ·  {ranks.Sum(FieldMeal):0.#}/day");
        if(FieldForest(w.Centre))parts.Add("Woodland restricts movement and range");
        if(Terrain.Slope(w.Centre)>.45f)parts.Add("Steep slope restricts turning and speed");
        if(FieldStorm(w.Centre)>0)parts.Add("Storm reduces effective range");
        if(State.World.Seasons&&CurrentSeason==Season.Winter)parts.Add("Winter slows travel and reduces range");
        return string.Join("   ·   ",parts);
    }

    public string? WeaponProblem(Citizen c,FieldWeapon weapon)
    {
        if((uint)weapon>=Weapons.Length || !State.Citizens.TryGetValue(c.Id,out var citizen) || c!=citizen ||
            !FieldFit(c,c.Nation) || c.Field is { Routed:true })return "Unavailable for training";
        if(c.Field is {WeaponTicks:>0} or {Training:>0} || c.Kit?.Seconds>0)return "Already training";
        if(Weapon(c)==weapon)return "Already equipped";
        bool fit=weapon switch
        {
            FieldWeapon.Standard=>true,
            FieldWeapon.ShortSpear or FieldWeapon.LongSpear or FieldWeapon.Pike=>c.Unit is UnitKind.Infantry or UnitKind.Spearman,
            FieldWeapon.Axe or FieldWeapon.Longsword=>c.Unit==UnitKind.Infantry,
            FieldWeapon.Lance=>Rider(c) && c.Unit is UnitKind.Scout or UnitKind.Infantry or UnitKind.Spearman,
            _=>c.Unit==UnitKind.Archer && !RangedKit(c)
        };
        if(!fit || FootWeapon(weapon) && c.Field is {Horse:>0})return "Incompatible role, mount or service kit";
        var d=Weapons[(int)weapon];
        if(HasAges && d.Research!=null && !Studied(c,d.Research))return "Research "+Rules.Technologies[d.Research].Name;
        if(c.Moving||c.Activity==Activity.Fighting||c.RamBlows>0||RefitSite(c)==null)return "Halt within 12 m of friendly barracks";
        if(!CanPayNearby(c.Nation,d.Materials,c.Position))return "Insufficient local supplies";
        return null;
    }

    public string? IssueWeapon(Citizen c,FieldWeapon weapon)
    {
        if(WeaponProblem(c,weapon) is {} issue)return issue;
        foreach(var (material,count) in Weapons[(int)weapon].Materials) SpendNear(c.Nation,material,count,c.Position);
        var f=c.Field??=new();
        f.Learning=weapon;
        f.WeaponTicks=Math.Max(1,(int)Math.Ceiling(Rules.SecondsPerDay*Rules.TickRate*.5f));
        return null;
    }

    private bool WeaponTraining(Citizen c,FieldService f)
    {
        if(c.Moving||c.Activity==Activity.Fighting||RefitSite(c)==null || FindEnemy(c.Nation,c.Position,10,true)!=null)return false;
        f.WeaponTicks=Math.Max(0,f.WeaponTicks-Math.Max(1,Rules.TickRate/2));
        c.Activity=Activity.Training;
        if(f.WeaponTicks==0)
        {
            f.Weapon=f.Learning;
            f.Learning=FieldWeapon.Standard;
            f.Sidearm=f.ShieldUp=f.Braced=f.Canopy=false;
            f.Ready=Tick+Rules.TickRate;
            c.Activity=Activity.Guarding;
            Record(HistoricalEventKind.MilitaryService,c.Nation,c.Id,c.PersonalName,c.Position,"Issued "+Design(c).Name);
        }
        return true;
    }

    private void ProvisionFieldWeapons(Nation n,Citizen[] ready)
    {
        if(n.MealCoverage<.95f || n.Amount(Resource.Gold)<45 || n.Amount(Resource.Wood)<45 ||
            HasDiplomacy && !State.Wars.Values.Any(w=>w.Ended==null && (w.Attackers.Contains(n.Id)||w.Defenders.Contains(n.Id))))return;
        // Rotate the starting point so one ineligible guard cannot monopolise review.
        int first=(int)(Tick/(4*Rules.TickRate)%ready.Length);
        for(int i=0;i<Math.Min(8,ready.Length);i++)
        {
            var c=ready[(first+i)%ready.Length];
            if(c.Activity!=Activity.Guarding || c.Moving || c.Field is {WeaponTicks:>0} or {Weapon:not FieldWeapon.Standard} || c.Kit is {Equipped.Length:>0})continue;
            if(!HasAges && c.Unit==UnitKind.Scout && !Rider(c))continue;
            var choice=c.Unit switch
            {
                _ when Rider(c)=>FieldWeapon.Lance,
                UnitKind.Spearman=>n.Amount(Resource.Iron)>24 && (!HasAges||Studied(c,"plated-armour"))?FieldWeapon.Pike:FieldWeapon.LongSpear,
                UnitKind.Archer when n.Profile?.Doctrine==MilitaryDoctrine.Raider=>FieldWeapon.Javelin,
                UnitKind.Archer=>c.Id%3==0 && n.Amount(Resource.Iron)>24 && (!HasAges || Studied(c,"counterweights"))?FieldWeapon.Crossbow:FieldWeapon.Longbow,
                UnitKind.Infantry when c.Id%4==0=>n.Profile?.Doctrine==MilitaryDoctrine.Fortress?FieldWeapon.ShortSpear:FieldWeapon.Axe,
                _=>FieldWeapon.Standard
            };
            if(choice!=FieldWeapon.Standard && IssueWeapon(c,choice)==null)return;
        }
    }
}
