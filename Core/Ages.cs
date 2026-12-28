using System.Text.Json;
using System.Text.Json.Serialization;
namespace Sovereign.Core;

public enum StudyManagement { Manual, Assisted, Automatic }
public enum AdvancementPolicy { Confirm, Automatic, Hold }
public enum AppliedCourse { Storage, Food, Construction, Recovery, Research }
public enum StudyFocus { Balanced, Farm, Industry, Military, Trade, Exploration, Knowledge }
public sealed record AgesSettings(int Start = 1, int Ceiling = 16, bool Independent = true, float Cost = 1,
    bool Diffusion = true, StudyManagement Management = StudyManagement.Assisted,
    AdvancementPolicy Advancement = AdvancementPolicy.Confirm)
{
    public static readonly string[] Speeds = ["Blitz", "Quick", "Standard", "Epic", "Marathon", "Historical", "Eternity", "Custom"];
    public static readonly float[] Multipliers = [.25f, .5f, 1, 2, 4, 8, 16];
    [JsonIgnore] public string? Problem => Start is < 1 or > 16 || Ceiling < Start || Ceiling > 16 ? "Choose an Age ceiling at or above the start."
        : !float.IsFinite(Cost) || Cost is < .1f or > 32 ? "Research work must be 0.1–32×."
        : !Enum.IsDefined(Management) || !Enum.IsDefined(Advancement) ? "Unknown research policy." : null;
    [JsonIgnore] public string Summary => $"{AgeBook.Name(Start)} → {AgeBook.Name(Ceiling)} · {Cost:0.##}× work · {(Independent ? "independent" : "shared frontier")} · diffusion {(Diffusion ? "on" : "off")}";
    public float Scale(float work) => Math.Max(1, MathF.Round(work * Cost, MidpointRounding.AwayFromZero));
}
public sealed record Era(int Number, string Name, string Project, string Theme, float Work, int Deadline);
public sealed record Discovery(int Age, ResearchField Field, string Id, string Name, string[] Requires,
    bool Foundation, string Eligibility, string Outcome, float Work, Dictionary<Resource,float> Cost, int Facility,
    Dictionary<NationEffect,float> Effects, float Sight, float Capacity, int Priority)
{
    [JsonIgnore] public bool Common => Eligibility == "common";
}
public sealed class AgeBook
{
    public required Armament[] Armaments {get;init;}
    public required Era[] Ages { get; init; }
    public required Dictionary<BuildingKind,string> Unlocks { get; init; }
    public required Discovery[] Technologies { get; init; }
    [JsonIgnore] public Dictionary<string,Discovery> ById { get; } = new(StringComparer.Ordinal);
    [JsonIgnore] public Dictionary<string,Discovery[]> Children { get; } = new(StringComparer.Ordinal);
    public static readonly string[] Origins = ["aurelia","verdant-league","crimson-march"];
    private static readonly Lazy<AgeBook> Pack = new(() =>
    {
        using var data = typeof(AgeBook).Assembly.GetManifestResourceStream("Sovereign.ages.json")
            ?? throw new InvalidDataException("Missing Data/ages.json. Rebuild the game with the Ages catalogue.");
        using var reader = new StreamReader(data);
        return Parse(reader.ReadToEnd());
    });
    public static AgeBook Current => Pack.Value;
    public static string Name(int n) => Current.Ages[n-1].Name;
    public static AgeBook Parse(string json)
    {
        var book = JsonSerializer.Deserialize<AgeBook>(json, Balance.Json) ?? throw new InvalidDataException("Missing Ages catalogue");
        if (book.Ages is not { Length:16 } || book.Technologies is not { Length:281 } || book.Unlocks is not {Count:37})
            throw new InvalidDataException("Expected 16 Ages, 281 discoveries and building grants.");
        var special = Enum.GetNames<GovernmentGroup>().Select(g=>"group/"+g)
            .Concat(Origins.Select(g=>"origin/"+g)).Concat("Directorate MerchantRepublic UniversitySenate PirateRepublic MedicalCollege Restaurant EsportOrganization GameStudio".Split(' ').Select(g=>"government/"+g)).ToHashSet();
        foreach (var d in book.Technologies)
        {
            if (d is null || string.IsNullOrWhiteSpace(d.Id) || !book.ById.TryAdd(d.Id,d) ||
                d.Age is <1 or >16 || d.Facility<1 || d.Facility>Simulation.NeededTier(d.Age) || string.IsNullOrWhiteSpace(d.Outcome) ||
                string.IsNullOrWhiteSpace(d.Name) || !Enum.IsDefined(d.Field) || d.Requires is null ||
                d.Requires.Any(string.IsNullOrWhiteSpace) || d.Requires.Distinct(StringComparer.Ordinal).Count()!=d.Requires.Length ||
                !float.IsFinite(d.Work) || d.Work is <=0 or >100000 || d.Priority is <1 or >100 ||
                d.Cost is not {Count:>0} || d.Cost.Any(p=>!Enum.IsDefined(p.Key) || !float.IsFinite(p.Value) || p.Value is <0 or >10000) ||
                d.Effects is not { Count:>0 } || d.Effects.Any(p=>!Enum.IsDefined(p.Key) || !float.IsFinite(p.Value) || p.Value is <=0 or >1) ||
                !float.IsFinite(d.Sight+d.Capacity) || d.Sight < 0 || d.Capacity < 0 ||
                !d.Common && (!special.Remove(d.Eligibility) || d.Foundation))
                throw new InvalidDataException($"Invalid discovery {d?.Id}.");
        }
        if (special.Count!=0 || book.Technologies.Select(d=>d.Field).Distinct().Count()!=14 ||
            book.Unlocks.Any(p=>!Enum.IsDefined(p.Key) || string.IsNullOrWhiteSpace(p.Value) || !book.ById.TryGetValue(p.Value,out var tech) || !tech.Common))
            throw new InvalidDataException("Missing fields, specialities or invalid building grants.");
        for(int i=1;i<=16;i++)
        {
            var era=book.Ages[i-1];
            var nodes=book.Technologies.Where(d=>d.Age==i && d.Common).ToArray();
            if(era==null||string.IsNullOrWhiteSpace(era.Theme)||era.Number!=i || string.IsNullOrWhiteSpace(era.Name) || string.IsNullOrWhiteSpace(era.Project) ||
               !float.IsFinite(era.Work) || era.Work is <=0 or >100000 || era.Deadline is <1 or >10000 ||
               nodes.Length!=16 || nodes.Where((d,j)=>d.Foundation!=(j<2)).Any() || nodes.Select(d=>d.Field).Distinct().Count()<5)
                throw new InvalidDataException($"Invalid Age {i} foundations or breadth.");
        }
        HashSet<string> done=[], path=[];
        void Visit(Discovery row)
        {
            if(done.Contains(row.Id)) return;
            if(!path.Add(row.Id)) throw new InvalidDataException("Research cycle at "+row.Id);
            foreach(var id in row.Requires)
            {
                if(!book.ById.TryGetValue(id,out var dep)||!dep.Common||dep.Age>row.Age)
                    throw new InvalidDataException("Impossible prerequisite "+id+" for "+row.Id);
                Visit(dep);
            }
            path.Remove(row.Id);done.Add(row.Id);
            book.Children[row.Id]=book.Technologies.Where(e=>e.Requires.Contains(row.Id)).ToArray();
        }
        if(book.Armaments is not {Length:13}||book.Armaments.Any(a=>a==null||a.Cost==null||string.IsNullOrWhiteSpace(a.Id)||string.IsNullOrWhiteSpace(a.Name)||!float.IsFinite(a.March+a.Reload+a.Reach+a.Armour+a.Strike))||book.Armaments.Select(a=>a.Id).Distinct().Count()!=book.Armaments.Length||
            book.Armaments.Any(a=>!book.ById.ContainsKey(a.Id)||!Enum.IsDefined(a.Role)||a.Cost.Count==0||
                a.Cost.Any(p=>!Enum.IsDefined(p.Key)||p.Value<=0||!float.IsFinite(p.Value))||a.Days<=0||a.Reach<0||a.Reload<0||a.Role==UnitKind.Archer&&a.Reload<=0||a.March<=0||a.Strike<=0||a.Armour is <0 or >.5f))
            throw new InvalidDataException("Invalid armament data");
        if(Simulation.Shuttles.Any(s=>!book.ById.ContainsKey(s.Key)||s.Capacity<=0||s.Speed<=0||s.Gold<=0))
            throw new InvalidDataException("Invalid surface service");
        if(Simulation.Works.Select(w=>w.Study).Distinct().Count()!=Simulation.Works.Length||
           Simulation.Works.Any(w=>!book.ById.ContainsKey(w.Study)||!Enum.IsDefined(w.Site)||w.Days<=0||
               w.Price.Count==0||w.Price.Any(p=>p.Value<=0||!float.IsFinite(p.Value))||w.Product!=null&&w.Amount<=0))
            throw new InvalidDataException("Invalid, duplicate or missing public works grant");
        foreach(var row in book.Technologies) Visit(row);
        return book;
    }
}
public sealed class FrontierState
{
    public int Open {get; set;}
    public int FirstReady {get; set;}
}
public sealed class StudyRecord
{
    public string Id {get;set;}="";
    public int Day {get;set;}
    public int Lead {get;set;}
    public int Site {get;set;}
    public string Name {get;set;}="";
    public string Source {get;set;}="";
    public int Era {get;set;}
}
public sealed class Knowledge
{
    public int Age {get;set;}
    public int[] Entered {get;set;}=new int[17];
    public int Founded {get;set;}
    public List<string> Plan {get;set;}=[];
    public StudyManagement Management {get;set;}
    public AdvancementPolicy Advancement {get;set;}
    public StudyFocus Focus {get;set;}
    public int Lead {get;set;}
    public int Site {get;set;}
    public int DaysLearning {get;set;}
    public int LastStudied {get;set;}
    public int CivicDays {get;set;}
    public int MaterialDay {get;set;}
    public int ImprovedDay {get;set;}
    public float Transition {get;set;}
    public SortedSet<string> Bartered {get;set;}=new(StringComparer.Ordinal);
    public bool LabourProject {get;set;}
    public bool Commissioned {get;set;}
    public bool Ready {get;set;}
    public bool Capstone {get;set;}
    public int OperatingDays {get;set;}
    public int LastAttendance {get;set;}
    public int Repeat {get;set;}
    public AppliedCourse Course {get;set;}
    public int[]? Refinements {get;set;}
    public int PublicBenefitUntil {get;set;}
    public bool RepeatOn {get;set;}
    public List<StudyRecord> Chronicle {get;set;}=[];
    public SortedDictionary<string,float> Insights {get;set;}=new(StringComparer.Ordinal);
    public SortedDictionary<string,float> Donations {get;set;}=new(StringComparer.Ordinal);
    public int SeedDeliveryUntil {get;set;}
    public SortedDictionary<string,string> Sources {get;set;}=new(StringComparer.Ordinal);
    public SortedSet<string> Milestones {get;set;}=new(StringComparer.Ordinal);
    public SortedDictionary<string,SortedDictionary<int,float>> Credits {get;set;}=new(StringComparer.Ordinal);
    public int[] Directions {get;set;}=new int[4];
    public int[] ChangeDay {get;set;}=new int[4];
    public string Goal {get;set;}="";
    public SortedSet<int> ProductiveFarms {get;set;}=[];
    public SortedSet<int> Deliveries {get;set;}=[];
    public bool Hungry {get;set;}
    public int Stalled {get;set;}
    public bool PreserveDesigns {get;set;}
    public bool Renew {get;set;}
    public int Visits {get;set;}
    public int ReliefDays {get;set;}
    public int ReliefSeat {get;set;}
    public int ReliefSeconds {get;set;}
    public int LastInvestment {get;set;}
    public int LastReviewDay {get;set;}
    public int Peace {get;set;}
    public float Wellbeing {get;set;}
    public bool CoverFreight {get;set;}
    public float Premiums {get;set;}
    public int Policies {get;set;}
    public int Claims {get;set;}
    public float ClaimsPaid {get;set;}
    public float CreditBalance {get;set;}
    public ResearchField Grant {get;set;}
    public int GrantUntil {get;set;}
    public int WarningUntil {get;set;}
    public LaunchBooking? Booked {get;set;}
    public int Endowment {get;set;}
    public int Pledge {get;set;}
    public bool Synthesis {get;set;}
    public int PressUntil {get;set;}
    public int StudyLink {get;set;}
    public int RelayUntil {get;set;}
    public int MappingUntil {get;set;}
    public int LabUntil {get;set;}
    public int ComputeUntil {get;set;}
    public int MissionStages {get;set;}
    public int FestivalUntil {get;set;}
    public int ReviewUntil {get;set;}
    public float SeedStores {get;set;}
    public SortedDictionary<string,int> Contacts {get;set;}=new(StringComparer.Ordinal);
    public int LastReview {get;set;}
    public List<SurfaceTrip> Trips {get;set;}=[];
    public List<AirStation> Aviation {get;set;}=[];
}
public enum AccessState { Locked, Known, Available, Operational, Obsolete, Damaged, Unavailable, AboveCeiling }
public sealed record Requirement(string Code,string Actual,string Needed,string Remedy);
public sealed record Decision(AccessState State,List<Requirement> Blocks)
{
    public bool Allowed => State is AccessState.Available or AccessState.Operational;
    public string? Problem => Blocks.FirstOrDefault()?.Remedy;
}
