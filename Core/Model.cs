using System.Text.Json;
using System.Text.Json.Serialization;

namespace Sovereign.Core;

public enum Resource { Food, Wood, Stone, Iron, Gold }
public enum BuildingKind
{
    TownHall, House, Farm, LumberCamp, Quarry, IronMine, Warehouse, Marketplace, Barracks, Watchtower, Road, Farmhouse, Wall, Gate,
    MeetingHouse, CivicOffice, Pasture, Windmill
}
public enum UnitKind { Infantry, Archer, Scout, FlagBearer }
public enum Order { Move, AttackMove, Hold }
public enum Formation { Line, Column, Wedge }
public enum Activity { Idle, GoingToWork, Building, Working, Hauling, GoingHome, Resting, Training, Marching, Guarding, Fighting, Gathering }

public sealed class Balance
{
    public int TickRate { get; set; } = 8;
    public float SecondsPerDay { get; set; } = 14;
    public float WalkingSpeed { get; set; } = 5.8f;
    public float Meal { get; set; } = 0.65f;
    public float GatherSeconds { get; set; } = 3;
    public Dictionary<Resource, float> GatherLoads { get; set; } = new()
    {
        [Resource.Food] = 3.6f, [Resource.Wood] = 4.3f, [Resource.Stone] = 3.4f, [Resource.Iron] = 3.1f
    };
    public float DailyWage { get; set; } = 1.3f;
    public float BaseTax { get; set; } = 0.12f;
    public float BirthIntervalDays { get; set; } = 3;
    public float RetirementAge { get; set; } = 67;
    public int StartingCitizens { get; set; } = 5;
    public int ChildhoodDays { get; set; } = 4;
    public float CropRegrowth { get; set; } = 5.5f;
    public SettlementRules Settlements { get; set; } = new();
    public Dictionary<Resource, float> StartingStock { get; set; } = [];
    public Dictionary<BuildingKind, BuildingRule> Buildings { get; set; } = [];
    public Dictionary<BuildingKind, LevelRule[]> BuildingLevels { get; set; } = [];
    public Dictionary<UnitKind, UnitRule> Units { get; set; } = [];
    public NationCatalog Nations { get; private set; } = null!;
    public static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static Balance Read(string json, string nationJson)
    {
        var balance = JsonSerializer.Deserialize<Balance>(json, Json) ?? throw new InvalidDataException("Balance file is empty.");
        if (balance.TickRate is < 1 or > 60 || balance.SecondsPerDay <= 0 ||
            !Enum.GetValues<BuildingKind>().All(balance.Buildings.ContainsKey) ||
            !Enum.GetValues<UnitKind>().All(balance.Units.ContainsKey))
            throw new InvalidDataException("Invalid simulation frequency or missing building or unit definitions.");
        foreach (var (kind, rule) in balance.Buildings)
            if (rule.FootprintWidth < 0 || rule.FootprintDepth < 0 || (rule.FootprintWidth == 0) != (rule.FootprintDepth == 0))
                throw new InvalidDataException($"Set both footprint dimensions for {kind}, or omit both for a traversable building.");
        foreach (var (kind, levels) in balance.BuildingLevels)
            if (!Enum.IsDefined(kind) || levels.Length != 5 || levels.Any(level => level.Seconds <= 0 ||
                level.Wood < 0 || level.Stone < 0 || level.Gold < 0 || level.Maintenance < 0 || level.RoadBonus < 0))
                throw new InvalidDataException($"{kind} requires five valid building levels with nonnegative costs.");
        var settlements = balance.Settlements;
        var tiers = settlements.ResidentsByTier;
        if (tiers.Length != Enum.GetValues<SettlementTier>().Length || tiers[0] < 1 ||
            tiers.Skip(1).Where((minimum, previous) => minimum <= tiers[previous]).Any() ||
            settlements.FoundingDays < 1 || settlements.TierDays < 1 || settlements.AbandonmentDays < 1 ||
            settlements.CatchmentRadius < settlements.NeighborhoodRadius || settlements.NeighborhoodRadius <= 0)
            throw new InvalidDataException("Settlement tiers need increasing thresholds and valid timing and catchment settings.");
        balance.Nations = NationCatalog.Read(nationJson);
        return balance;
    }
}

public sealed class BuildingRule
{
    public string Name { get; set; } = "";
    public string Description { get; set; } = "";
    public Dictionary<Resource, float> Cost { get; set; } = [];
    public float Seconds { get; set; }
    public int Builders { get; set; }
    public float Radius { get; set; }
    public float FootprintWidth { get; set; }
    public float FootprintDepth { get; set; }
    public int Housing { get; set; }
    public int Storage { get; set; }
    public int Jobs { get; set; }
    public Resource? Product { get; set; }
    public Resource? DropOff { get; set; }
    public int FoodStorage { get; set; }
    public float Crops { get; set; }
    public float ProcessingRange { get; set; }
    public float ProcessingBonus { get; set; }
    public float Yield { get; set; }
    public float Influence { get; set; }
    public DepositKind? Deposit { get; set; }
    public float SpeedBonus { get; set; }
    public float Range { get; set; }
    public float Damage { get; set; }
    public float Health { get; set; } = 245;
    public float AttackSeconds { get; set; } = 1;
}

public sealed class UnitRule
{
    public Dictionary<Resource, float> Cost { get; set; } = [];
    public float Seconds { get; set; }
    public float Health { get; set; }
    public float Damage { get; set; }
    public float Range { get; set; }
    public float Speed { get; set; }
    public float Upkeep { get; set; }
    public float Influence { get; set; }
    public float AttackSeconds { get; set; } = 1;
    public float StandardRadius { get; set; }
    public float StandardMorale { get; set; }
    public float StandardDamage { get; set; }
}

public sealed class Nation
{
    public const int ResourceCount = 5;
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public NationProfile? Profile { get; set; }
    public Office? Leader { get; set; }
    public Point Capital { get; set; }
    public bool Computer { get; set; }
    public bool ConstructionAutomation { get; set; }
    public SortedDictionary<int, int[]> ControlGroups { get; set; } = [];
    public float Tax { get; set; }
    public int LastBirthDay { get; set; }
    public HousingZone? HousingArea { get; set; }
    public float BirthProgress { get; set; }
    public int CrowdedDays { get; set; }
    public float MealCoverage { get; set; } = 1;
    public float[] Stock { get; set; } = new float[ResourceCount];
    public float[] ProducedToday { get; set; } = new float[ResourceCount];
    public float[] UsedToday { get; set; } = new float[ResourceCount];
    public float[] Production { get; set; } = new float[ResourceCount];
    public float[] Consumption { get; set; } = new float[ResourceCount];
    public float Amount(Resource resource) => Stock[(int)resource];
    public bool CanAfford(Dictionary<Resource, float> cost) => cost.All(x => Amount(x.Key) >= x.Value);

    public void Spend(Resource resource, float amount)
    {
        int i = (int)resource;
        float paid = Math.Clamp(amount, 0, Stock[i]);
        Stock[i] -= paid;
        UsedToday[i] += paid;
    }

    public float Store(Resource resource, float amount, float capacity)
    {
        int i = (int)resource;
        float deposited = Math.Clamp(amount, 0, Math.Max(0, capacity - Stock[i]));
        Stock[i] += deposited;
        ProducedToday[i] += deposited;
        return deposited;
    }

    public void Refund(Resource resource, float amount, float capacity)
    {
        int i = (int)resource;
        float received = Math.Clamp(amount, 0, Math.Max(0, capacity - Stock[i]));
        Stock[i] += received;
        ProducedToday[i] += received;
    }
}

public sealed class Building
{
    public int Id { get; set; }
    public int Nation { get; set; }
    public BuildingKind Kind { get; set; }
    public Point Position { get; set; }
    public float Progress { get; set; }
    public float Health { get; set; }
    public float NextShot { get; set; }
    public int Priority { get; set; }
    public bool AutoStaffConstruction { get; set; }
    public int? HousingCapacity { get; set; }
    public float CropStock { get; set; }
    public bool GateClosed { get; set; }
    public int Settlement { get; set; }
    public int Level { get; set; } = 1;
    public BuildingImprovement? Improvement { get; set; }
    public ArchitectureTheme? Architecture { get; set; }
    public List<Training> Queue { get; set; } = [];
    [JsonIgnore] public bool Complete => Progress >= 1;
}

public sealed class Training
{
    public int Citizen { get; set; }
    public UnitKind Kind { get; set; }
    public float Progress { get; set; }
}

public sealed class Citizen
{
    public int Id { get; set; }
    public int Nation { get; set; }
    public string Name { get; set; } = "";
    public string Family { get; set; } = "";
    public int Parent { get; set; }
    public int MaturesOn { get; set; }
    public int ServiceDays { get; set; }
    public float Age { get; set; }
    public float Health { get; set; } = 100;
    public float Happiness { get; set; } = 65;
    public float Hunger { get; set; }
    public int Home { get; set; }
    public int Workplace { get; set; }
    public float Wealth { get; set; }
    public WorkerOrder WorkOrder { get; set; }
    public GatherSource? GatherTarget { get; set; }
    public Point WorkPoint { get; set; }
    public Activity Activity { get; set; }
    public UnitKind? Unit { get; set; }
    public bool Reserved { get; set; }
    public Point Position { get; set; }
    public Point Destination { get; set; }
    public List<Point> Path { get; set; } = [];
    public int Waypoint { get; set; }
    public int RouteRoadRevision { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public long RetryRouteAt { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int RouteFailures { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int TrafficWait { get; set; }
    public float NextAction { get; set; }
    public int RestedDay { get; set; }
    public float Worked { get; set; }
    public float Cargo { get; set; }
    public Resource CargoKind { get; set; }
    public int Storehouse { get; set; }
    public Order Order { get; set; } = Order.Hold;
    public Point OrderPoint { get; set; }
    public float NextAttack { get; set; }
    public Point? CombatAim { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? DeathCause { get; set; }
    [JsonIgnore] public bool Adult => Age >= 16;
    [JsonIgnore] public bool Moving => Waypoint < Path.Count;
    [JsonIgnore] public string PersonalName => Name.EndsWith($" {Id}", StringComparison.Ordinal)
        ? Name[..Name.LastIndexOf(' ')] : Name;
}

public sealed class GameState
{
    public int Version { get; set; } = Simulation.SaveVersion;
    public int RoadRevision { get; set; }
    public int Seed { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? GenerationSeed { get; set; }
    public WorldSettings World { get; set; } = WorldSettings.Standard;
    public long Tick { get; set; }
    public int LastDay { get; set; }
    public int NextId { get; set; } = 1;
    public List<Nation> Nations { get; set; } = [];
    public SortedDictionary<int, Citizen> Citizens { get; set; } = [];
    public SortedDictionary<int, Building> Buildings { get; set; } = [];
    public List<HistoricalEvent> History { get; set; } = [];
    public int NextSettlementId { get; set; } = 1;
    public SortedDictionary<int, Settlement> Settlements { get; set; } = [];
    public SortedDictionary<int, int> SettlementCandidates { get; set; } = [];
    public SortedDictionary<int, RuinedSite> Ruins { get; set; } = [];
}

public readonly record struct Notice(string Text, int Nation);
