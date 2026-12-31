using System.Text.Json.Serialization;

namespace Sovereign.Core;

public enum Muster { Balanced, Defensive, Aggressive, Ranged, Mobile, Siege, Elite, Companies, Equipment, Experience, Custom }
public enum Manoeuvre { Await, Move, Follow, Charge, Advance, FallBack, Stop, Retreat, Regroup, Reserve, March, Resupply }
public enum Bearing { Manual, Enemy, Maintain, Threat, Selected, Automatic }
public enum FireRule { Free, Hold, Volley, Controlled }
public enum Delegation { Manual, Automatic, Aggressive, Defensive, Cautious, SupportInfantry, ProtectArchers,
    ProtectCommander, ProtectSupplies, Skirmish, Harass, HoldReserve, Reinforce, Pursue, DefendArea, Independent }
public enum Signal { Rally, HoldFast, Inspire, ForcedMarch, Brace, Volley, Reform, Withdraw, Commit, Standard }
public enum Trigger { None, LowMorale, Exhaustion, LowAmmo, Hungry, BrokenRanks, Contact, AllyInTrouble, Cavalry, Losses, AllyLosses, CommanderLost, Winter, Arrived, AllyRetreat,
    LowRations, Recovered, AreaEntered, AllyRequestsHelp, EnemyRetreat, Outnumbered }
public enum Response { Retreat, FallBack, Hold, Reform, Charge, Reinforce, Resupply, Brace, Volley,
    RequestSupport, ConserveAmmo, CloseRanks, ReturnToStation, EscortAlly, Counterattack, DefendArea }
public enum Temper { Bold, Methodical, Cautious, Inspiring, Logistician, Horseman }
public sealed record StandingOrder(Trigger When, Response Then, int Threshold = 35, bool Enabled = true)
{
    public Trigger And {get;init;}
    public int SecondThreshold {get;init;}=35;
    public int Cooldown {get;init;}=8;
}
public sealed record Disposition(FormationPlan Plan, Point Target, Manoeuvre Action)
{
    public Delegation? AfterDeployment { get; init; }
    public FireRule? AfterFire {get;init;}
    public bool? AfterBrace {get;init;}
    public bool? AfterMelee {get;init;}
    public Point? ReservePoint {get;init;}
}
public sealed record FieldTemplate(string Name, FormationPlan Plan, FireRule Fire, Delegation Officer, bool Reserve,
    bool Brace, StandingOrder[] Rules, int Number, int Colour, string Icon)
{
    public OfficerOrders? Orders {get;init;}
}
public enum FieldDifficulty { Standard, Apprentice, Veteran }
public sealed record FieldRules
{
    public float Stamina {get; set;}=1;
    public float Morale {get; set;}=1;
    public float Surrender {get; set;}=1;
    public float Routing {get; set;}=1;
    public float Momentum {get; set;}=1;
    public float Durability {get; set;}=1;
    public FieldDifficulty Difficulty {get;set;}
    public Muster AiGrouping {get;set;}=Muster.Balanced;
    public bool AdaptTactics {get;set;}=true;
    public bool CommitReserves {get;set;}=true;
    public bool MountedClearance {get;set;}=true;
    public int Separation {get;set;}=100;
    public bool FriendlyFire {get;set;}
    public bool Projectiles {get; set;}=true;
    public bool CloseGaps {get; set;}=true;
    public bool Reform {get; set;}=true;
    public bool NarrowPassages {get; set;}=true;
    public int ReviewSeconds {get; set;}=2;
}

public sealed class Battlefield
{
    public FieldRules Rules {get;set;}=new();
    public List<Dictionary<int,Disposition>> Phases {get;set;}=[];
    public List<LaunchRecord> Flights {get;set;}=[];
    public List<int> BattleSurveys {get;set;}=[];
    public int Sequence { get; set; }
    public SortedDictionary<int, Wing> Wings { get; set; } = [];
    public List<ArmyPattern> Patterns { get; set; } = [];
    public List<FieldTemplate> Templates { get; set; } = [];
    public Dictionary<int, Disposition> Deployment { get; set; } = [];
    public Dictionary<int, Disposition> Saved { get; set; } = [];
    public Dictionary<UnitKind,int> Custom { get; set; } = [];
    public List<Missile> Missiles { get; set; } = [];
}

public sealed partial class FieldService
{
    public int Wing { get; set; }
    public Point Facing { get; set; } = new(0,1);
    public Point Aim { get; set; }
    public float Resolve { get; set; } = 75;
    public float Drill { get; set; }
    public float Command { get; set; }
    public float Momentum { get; set; }
    public float Horse { get; set; }
    public float Wind { get; set; } = 100;
    public int Training { get; set; }
    public bool Dismounted { get; set; }
    public bool Routed { get; set; }
    public int Captor { get; set; } = -1;
    public long Resting { get; set; }
    public long Stagger { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public Point Recoil { get; set; }
    public long Ready { get; set; }
    public long SalvoDue { get; set; }
    public long LastHit { get; set; }
    public long AbilityReady { get; set; }
    public bool ShieldUp { get; set; }
    public bool Braced { get; set; }
    public bool Canopy { get; set; }
    public int Slot { get; set; } = -1;
    public Point? Post { get; set; }
    public bool UnderOrders { get; set; }
}

public sealed partial class Wing
{
    public int Id { get; set; }
    public int Nation { get; set; }
    public int Number { get; set; }
    public string Name { get; set; } = "";
    public string Icon { get; set; } = "◆";
    public int Colour { get; set; }
    public List<int> Members { get; set; } = [];
    public int Officer { get; set; }
    public int Deputy {get;set;}
    public int MusterStrength {get;set;}
    public long Succession {get;set;}
    public bool RulesEnabled {get;set;}=true;
    public int ReserveThreshold {get;set;}=60;
    [JsonIgnore] public int StrengthPercent => 100*Members.Count/Math.Max(1,MusterStrength);
    public int Link { get; set; }
    public int Focus { get; set; }
    public bool Locked { get; set; }
    public bool Reserve { get; set; }
    public bool Brace { get; set; }
    public bool Melee { get; set; }
    public bool Packed { get; set; }
    public bool Exercising { get; set; }
    public bool Skirmish { get; set; }
    public bool Reverse { get; set; }
    public bool Fill { get; set; }
    public List<Point> Front { get; set; } = [];
    public int Replacements { get; set; }
    public int Rallied { get; set; }
    public int Breaks { get; set; }
    public long DisorderedUntil { get; set; }
    public long PackUntil { get; set; }
    public Point? Bombard { get; set; }
    public long BombardUntil { get; set; }
    public FireRule Fire { get; set; }
    public Bearing Bearing { get; set; } = Bearing.Maintain;
    public Delegation Delegate { get; set; }
    public Manoeuvre Action { get; set; }
    public Manoeuvre Previous { get; set; }
    public Signal? Ability { get; set; }
    public long Until { get; set; }
    public long Review { get; set; }
    public long Volley { get; set; }
    public long RuleReady { get; set; }
    public List<StandingOrder> Rules { get; set; } = [];
    public float Integrity { get; set; }
    public float Morale { get; set; }
    public float Discipline { get; set; }
    public float Stamina { get; set; }
    public float FollowDistance { get; set; } = 4;
    public float Radius { get; set; } = 45;
    public Point Station { get; set; }
    public Point Centre { get; set; }
    public Point Target { get; set; }
    public Point ReserveAt { get; set; }
    public RetreatTo Refuge { get; set; }
    public FormationPlan Plan { get; set; } = new(Formation.Line, Spacing:1.45f, Facing:new(0,1), Cohesion:Cohesion.Strict, Separation:6, BreakCombat:false);
    public FormationPlan? Original { get; set; }
    public string Decision { get; set; } = "";
    [JsonIgnore] public Temper Trait => (Temper)(Officer % 6);
    public FieldTemplate Template() => new(Name,Plan,Fire,Delegate,Reserve,Brace,[..Rules],Number,Colour,Icon){Orders=Orders};
}

public sealed partial class Simulation
{
    public Battlefield FieldArmy => State.Battlefield;
    // Keep the sorted ledger for initiative and saves. A wing may lose
    // members during the tick, so index the live wing, never its members.
    private readonly Dictionary<int,Wing> _tickWings=[];
    public Wing? InWing(Citizen c)
    {
        if(c.Field is not { Wing:>0 } f)return null;
        if(!_inTick)return FieldArmy.Wings.GetValueOrDefault(f.Wing);
        if(_tickWings.TryGetValue(f.Wing,out var w))return w;
        if(!FieldArmy.Wings.TryGetValue(f.Wing,out w))return null;
        _tickWings.Add(f.Wing,w);
        return w;
    }
    public static bool FieldFit(Citizen c,int owner) => c.Nation==owner && c.Health>0 && c.Unit!=null &&
        !c.Reserved && c.Embarked==0 && c.Field is not {Captor:>=0};
    public static bool Shield(Citizen c) => Weapon(c) switch
    {
        FieldWeapon.Pike or FieldWeapon.LongSpear or FieldWeapon.Longsword or FieldWeapon.Lance=>false,
        FieldWeapon.ShortSpear or FieldWeapon.Axe=>c.Unit==UnitKind.Infantry || c.Kit?.Equipped=="shield-casting",
        _=>c.Kit?.Equipped is "shield-casting" or "plated-armour" || c.Unit==UnitKind.Militia ||
            c.Unit==UnitKind.Infantry && c.Kit?.Equipped!="spearcraft"
    };
    public static bool Pole(Citizen c) => Weapon(c) switch
    {
        FieldWeapon.ShortSpear or FieldWeapon.LongSpear or FieldWeapon.Pike or FieldWeapon.Lance=>true,
        FieldWeapon.Standard=>c.Unit==UnitKind.Spearman || c.Kit?.Equipped=="spearcraft",
        _=>false
    };
    public static bool Rider(Citizen c) => c.Field is {Horse:>0,Dismounted:false};
    public static bool Bow(Citizen c) => c.Unit is UnitKind.Archer or UnitKind.Slinger;
    public static int ArmGroup(Citizen c) => HeavyGun(c)?7:Rider(c)?Bow(c)?4:3:Pole(c)?5:Bow(c)?2:
        c.Unit==UnitKind.FlagBearer?9:c.Kit?.Equipped is "plated-armour" or "tempered-arms" or "motor-logistics"?6:1;
    public static readonly string[] Corps = ["Army","Infantry","Missiles","Horse","Horse archers","Spears","Heavy","Battery","Reserve","Support"];

    // Sorted membership is authoritative. Reuse the same live people for
    // muster, rank and officer queries while that membership is unchanged.
    // Avoid an array indexed by save IDs, which can be very sparse.
    private readonly Dictionary<int, Citizen> _fieldRoster = [];
    private int _fieldRosterNext = -1;

    private bool TryFighter(int id, out Citizen person)
    {
        if (!_inTick || State.Citizens.Count < 256)
            return State.Citizens.TryGetValue(id, out person!);
        if (_fieldRosterNext < 0 || _rosterNextId < 0 || _fieldRoster.Count != State.Citizens.Count)
        {
            _fieldRoster.Clear();
            foreach (var c in MovementRoster()) _fieldRoster.Add(c.Id, c);
            _fieldRosterNext = State.NextId;
        }
        return _fieldRoster.TryGetValue(id, out person!);
    }

    public IEnumerable<Citizen> Ranks(Wing w)
    {
        foreach(int id in w.Members)
            if(TryFighter(id,out var c) && FieldFit(c,w.Nation) && c.Field?.Wing==w.Id) yield return c;
    }

    private readonly HashSet<int> _musterMembers = [];

    internal void ReviewMuster() { foreach (var _ in MusterSteps()) { } }

    private IEnumerable<byte> MusterSteps()
    {
        foreach(var w in FieldArmy.Wings.Values.ToArray())
        {
            if (SliceDue) yield return 0;
            var seen = _musterMembers;
            seen.Clear();
            int lost = w.Members.RemoveAll(id=>!seen.Add(id) || !TryFighter(id,out var c) ||
                !FieldFit(c,w.Nation) || c.Field?.Wing!=w.Id);
            if(w.Members.Count==0)
            {
                FieldArmy.Wings.Remove(w.Id);
                _tickWings.Remove(w.Id);
                FieldArmy.Deployment.Remove(w.Id);
                FieldArmy.Saved.Remove(w.Id);
                foreach(var phase in FieldArmy.Phases)phase.Remove(w.Id);
                continue;
            }
            if(lost>0)
            {
                w.Fill=true;
                bool succession=!seen.Contains(w.Officer) || !w.Members.Contains(w.Officer);
                foreach(var c in Ranks(w))
                    c.Field!.Resolve=Math.Max(0,c.Field.Resolve-Math.Min(28,120f*lost/(lost+w.Members.Count))-(succession?14:0));
                if(succession){w.Succession=Tick;Appoint(w,w.Deputy);}
            }
            if(!w.Members.Contains(w.Officer)) Appoint(w);
            if(!FieldArmy.Wings.TryGetValue(w.Link,out var other)||other.Nation!=w.Nation||other==w) w.Link=0;
        }
        int reviewed = 0;
        foreach(var c in State.Citizens.Values)
        {
            if ((++reviewed & 255) == 0 && SliceDue) yield return 0;
            if(c.Field is {Wing:>0} f && (!FieldFit(c,c.Nation)||InWing(c)==null))
            { f.Wing=0; f.Post=null; f.UnderOrders=false; f.ShieldUp=f.Braced=false; }
        }
    }

    public void Appoint(Wing w,int id=0)
    {
        var best=Ranks(w).Where(c=>!c.Field!.Routed).OrderByDescending(c=>c.Id==id)
            .ThenByDescending(c=>c.Experience+c.Field!.Command+c.Health*.08f+(State.Companies.GetValueOrDefault(c.Company)?.Commander==c.Id?30:0))
            .ThenBy(c=>c.Id).FirstOrDefault();
        int former=w.Officer;
        w.Officer=best?.Id??0;
        if(former!=w.Officer)
        {
            w.Ability=null;
            w.Until=0;
            if(best?.Field is {} trained) trained.Appointments++;
        }
        if(best!=null && former!=w.Officer && former!=0)
            Record(HistoricalEventKind.Command,w.Nation,w.Officer,best.PersonalName,best.Position,$"Took command of {w.Name}",w.Id);
        if(w.Deputy==w.Officer || !w.Members.Contains(w.Deputy))w.Deputy=0;
        if(best==null || w.Action==Manoeuvre.Await)return;
        Tell(w.Nation,$"{best.PersonalName} takes command of {w.Name}");
    }

    public record Division(int Number,string Name,int[] People);
    public List<Division> Organise(int nation,IEnumerable<int> ids,Muster preset,bool apply=false,int max=200)
    {
        int Role(Citizen c)
        {
            int role=ArmGroup(c);
            if(c.Health<30 && preset!=Muster.Companies)return 8;
            return preset switch
            {
                Muster.Defensive when Shield(c)=>1,
                Muster.Defensive when role is 3 or 4=>8,
                Muster.Aggressive when !Bow(c)&&!IsLevy(c.Unit!.Value)&&role==1=>6,
                Muster.Ranged when Bow(c)&&Arrows(c)==0=>8,
                Muster.Ranged when !Bow(c)&&!Shield(c)&&!Pole(c)=>8,
                Muster.Mobile when !Rider(c)&&c.Unit!=UnitKind.Scout=>8,
                Muster.Siege when !HeavyGun(c)&&Bow(c)=>9,
                Muster.Elite when Rank(c)>=SoldierRank.Veteran=>8,
                Muster.Experience=>1+(int)Rank(c),
                Muster.Custom=>Math.Clamp(FieldArmy.Custom.GetValueOrDefault(c.Unit!.Value,role),1,9),
                _=>role
            };
        }
        var result=new List<Division>();
        var roster=ids.Distinct().Select(id=>State.Citizens.GetValueOrDefault(id)).OfType<Citizen>()
            .Where(c=>FieldFit(c,nation)&&InWing(c)?.Locked!=true);
        foreach(var set in roster.GroupBy(c=>preset switch
        {
            Muster.Companies when c.Company!=0=>"Company "+c.Company,
            Muster.Equipment=>Arm(c)?.Name??UnitName(c.Unit!.Value),
            Muster.Experience=>Rank(c).ToString(),
            _=>Corps[Role(c)]
        }))
        {
            var sorted=set.OrderBy(c=>c.Company).ThenByDescending(c=>c.Experience).ToArray();
            int count=(sorted.Length+Math.Max(1,max)-1)/Math.Max(1,max);
            foreach(var part in sorted.Chunk((sorted.Length+count-1)/count))
            {
                int key=part.GroupBy(Role).MaxBy(x=>x.Count())!.Key;
                var d=new Division(key,set.Key,part.Select(c=>c.Id).ToArray());
                result.Add(d);
                if(apply) MusterWing(nation,d.People,d.Number,d.Name);
            }
        }
        return result;
    }

    public Wing? MusterWing(int owner,IEnumerable<int> ids,int key,string name,Wing? into=null,bool remove=false)
    {
        if(into!=null&&(into.Nation!=owner||into.Locked||!FieldArmy.Wings.ContainsKey(into.Id)))return null;
        var people=ids.Distinct().Select(i=>State.Citizens.GetValueOrDefault(i)).OfType<Citizen>()
            .Where(c=>FieldFit(c,owner)&&InWing(c)?.Locked!=true&& (remove||InWing(c)!=into||into==null)).ToArray();
        if(people.Length==0)return null;
        Point at=new(people.Average(c=>c.Position.X),people.Average(c=>c.Position.Y));
        if(!remove && into==null)
        {
            into=new Wing{Id=++FieldArmy.Sequence,Nation=owner,Number=key,Name=name,Colour=key%6,Reserve=key==8,
                Centre=at,Target=at,Station=at,ReserveAt=at};
            FieldArmy.Wings.Add(into.Id,into);
        }
        var changed=new HashSet<Wing>();
        foreach(var c in people)
        {
            if(InWing(c) is {} old)changed.Add(old);
            var f=c.Field??=new();
            f.Wing=remove?0:into!.Id;
            f.Slot=-1; f.Post=null; f.UnderOrders=f.ShieldUp=f.Braced=false;
            if(!remove)into!.Members.Add(c.Id);
        }
        foreach(var old in changed)
        {
            old.Members.RemoveAll(i=>State.Citizens.GetValueOrDefault(i)?.Field?.Wing!=old.Id);
            old.MusterStrength=old.Members.Count;
            if(!old.Members.Contains(old.Officer))Appoint(old);
        }
        if(into!=null && !remove)
        {
            if(into.Officer==0)Appoint(into);
            into.MusterStrength=Math.Max(into.MusterStrength,into.Members.Count);
            into.Morale=Ranks(into).Average(c=>c.Field!.Resolve);
            into.Discipline=Ranks(into).Average(Discipline);
            into.Stamina=100-Ranks(into).Average(c=>c.Fatigue);
        }
        ReviewMuster();
        return into;
    }
}
