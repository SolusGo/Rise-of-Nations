using System.Text.Json;
using System.Text.Json.Serialization;

namespace Sovereign.Core;

public enum Resource { Food, Wood, Stone, Iron, Gold, Fuel, Steel, Tools, Textiles }
public sealed record PayShortfall(int Person, string Name, string Job, float Amount, bool Upkeep);
public enum BuildingKind
{
    TownHall, House, Farm, LumberCamp, Quarry, IronMine, Warehouse, Marketplace, Barracks, Watchtower, Road, Farmhouse, Wall, Gate,
    MeetingHouse, CivicOffice, Pasture, Windmill, School, University, Dock, Shipyard, CharcoalKiln, Foundry, Toolworks, TextileMill,
    ResearchInstitute, FreightStation, TerracedReservoir, MeridianObservatory, HarbourBeacon, HallOfRecords, PowerStation,
    GatheringCamp, HuntingCamp, EldersCircle, Forge, Granary, Clinic, Hospital, Bank, PrintingHouse,
    VehiclePlant, ComputingCentre, Substation, Airfield, RoboticsWorks, Spaceport, Observatory, TreeFarm
}
public enum UnitKind { Infantry, Archer, Scout, FlagBearer, Militia, Spearman, Slinger, Clubman }
public enum Order { Move, AttackMove, Hold, Explore, Patrol, Escort, Focus }
public enum Formation { Line, Column, Wedge, Automatic, Box, Square, Staggered, Loose, Tight, Defensive, Marching, MixedArms, Custom, ShieldWall, Phalanx, Circle, Crescent, Testudo, PikeSquare, EchelonLeft, EchelonRight }
public enum Activity { Idle, GoingToWork, Building, Working, Hauling, GoingHome, Resting, Training, Marching, Guarding, Fighting, Gathering, Migrating }

public sealed partial class Balance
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
    public VisionRules Vision { get; set; } = new();
    public ConflictRules Conflict { get; set; } = new();
    public ServiceRules Service { get; set; } = new();
    public Dictionary<MilitaryDoctrine, DoctrineRule> Doctrines { get; set; } = [];
    public Dictionary<CivicPolicy, CivicRule> CivicPolicies { get; set; } = [];
    public Dictionary<string, TechnologyRule> Technologies { get; set; } = [];
    public Dictionary<VesselKind, VesselRule> Vessels { get; set; } = [];
    public static readonly JsonSerializerOptions Json = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static Balance Read(string json, string nationJson)
    {
        var balance = JsonSerializer.Deserialize<Balance>(json, Json) ?? throw new InvalidDataException("Balance file is empty.");
        if (balance.TickRate is < 1 or > 60 || balance.SecondsPerDay <= 0 ||
            !Enum.GetValues<BuildingKind>().Where(k=>k<=BuildingKind.PowerStation || k==BuildingKind.TreeFarm).All(balance.Buildings.ContainsKey) ||
            !Enum.GetValues<UnitKind>().All(balance.Units.ContainsKey))
            throw new InvalidDataException("Invalid simulation frequency or missing building or unit definitions.");
        foreach (var (kind, rule) in balance.Buildings)
            if (rule.FootprintWidth < 0 || rule.FootprintDepth < 0 || (rule.FootprintWidth == 0) != (rule.FootprintDepth == 0))
                throw new InvalidDataException($"Set both footprint dimensions for {kind}, or omit both for a traversable building.");
        foreach (var (kind, levels) in balance.BuildingLevels)
            if (!Enum.IsDefined(kind) || levels.Length != 5 || levels.Any(level => level.Seconds <= 0 ||
                level.Wood < 0 || level.Stone < 0 || level.Gold < 0 || level.Maintenance < 0 || level.RoadBonus < 0 ||
                level.Technology is string key && !balance.Technologies.ContainsKey(key)))
                throw new InvalidDataException($"{kind} requires five valid building levels with nonnegative costs.");
        var settlements = balance.Settlements;
        var tiers = settlements.ResidentsByTier;
        if (tiers.Length != Enum.GetValues<SettlementTier>().Length || tiers[0] < 1 ||
            tiers.Skip(1).Where((minimum, previous) => minimum <= tiers[previous]).Any() ||
            settlements.FoundingDays < 1 || settlements.TierDays < 1 || settlements.AbandonmentDays < 1 ||
            settlements.IntegrationDays < 1 || settlements.LocalWorkDays < 1 || settlements.CommuteShare is <= .5f or > 1 ||
            settlements.DistrictTravelLimit <= 0 ||
            settlements.CatchmentRadius < settlements.NeighborhoodRadius || settlements.NeighborhoodRadius <= 0)
            throw new InvalidDataException("Settlement tiers need increasing thresholds and valid timing and catchment settings.");
        if (balance.Vision.CellSize is < 2 or > 12 || balance.Vision.WorkerRadius <= 0 ||
            balance.Vision.TowerRadius < balance.Vision.HallRadius || balance.Vision.ScoutRadius < balance.Vision.SoldierRadius)
            throw new InvalidDataException("Vision needs valid cell sizes and positive, differentiated sight ranges.");
        if (balance.Service is not { DesertionDays: >= 5 and <= 30, ExtraMealLimit: >= 0 and <= 1,
                MarchMealPerMetre: >= 0 and <= .1f, MealPerAttack: >= 0 and <= 1 })
            throw new InvalidDataException("Set Service field meal costs to nonnegative fractions and desertion to 5–30 days.");
        if (balance.Service.PromotionExperience.Length != Enum.GetValues<SoldierRank>().Length ||
            balance.Service.PromotionExperience[0] != 0 || balance.Service.PromotionExperience.Skip(1)
                .Where((xp, index) => xp <= balance.Service.PromotionExperience[index]).Any())
            throw new InvalidDataException("Military promotions require four increasing experience thresholds, starting at zero.");
        if (balance.Doctrines.Any(rule => !Enum.IsDefined(rule.Key) || rule.Value.Recruitment is <= 0 or > 1 ||
            rule.Value.Mobility is < 0 or > 1 || rule.Value.HomeReserve is < 0 or > 1 ||
            rule.Value.MinimumForce < 1 || rule.Value.CommitmentDays < 1))
            throw new InvalidDataException("Military doctrine values must describe a feasible force and commitment.");
        Simulation.VerifyTechnologies(balance.Technologies);
        foreach (var (kind, rule) in balance.Buildings)
            if (rule.Technology is string key && !balance.Technologies.ContainsKey(key) ||
                kind == BuildingKind.PowerStation && rule.Recipe is not { Product: null } || rule.Recipe is { } recipe &&
                (recipe.Work <= 0 || recipe.Output <= 0 || recipe.Emissions < 0 || recipe.Inputs.Count == 0 ||
                 recipe.Inputs.Any(p => p.Value <= 0 || !Enum.IsDefined(p.Key) || p.Key == recipe.Product) ||
                 (recipe.Product is { } product ? !Enum.IsDefined(product) : kind != BuildingKind.PowerStation ||
                     recipe.Output != MathF.Truncate(recipe.Output) || !recipe.Inputs.ContainsKey(Resource.Fuel)) ||
                 rule.Jobs <= 0 || rule.Storage <= 0))
                throw new InvalidDataException($"Invalid research unlock or recipe for {kind}.");
        foreach (var (kind, hull) in balance.Vessels)
            if (!Enum.IsDefined(kind) || hull.Crew < 1 || hull.Seats < 0 || hull.Cargo < 0 || hull.Health <= 0 ||
                hull.Speed <= 0 || hull.Work <= 0)
                throw new InvalidDataException($"Invalid construction, capacity or speed for {kind}.");
        balance.Nations = NationCatalog.Read(nationJson);
        if (balance.Technologies.Keys.Any(key => !AgeBook.Current.ById.ContainsKey(key)))
            throw new InvalidDataException("An original discovery is missing from the Ages catalogue.");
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
    public string? Technology { get; set; }
    public ProductionRecipe? Recipe { get; set; }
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
    public const int ResourceCount = (int)Resource.Textiles + 1;
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public NationProfile? Profile { get; set; }
    public Office? Leader { get; set; }
    public SeatLeadership Ministry { get; set; } = new();
    public SeatState Seat { get; set; } = new();
    public SeatAgenda Agenda { get; set; } = new();
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public SortedDictionary<int, ArchivedCitizen>? Departures { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public ElectionResult[]? Elections { get; set; }
    public Point Capital { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? OriginNation { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? AbsorbedBy { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? AbsorbedDay { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int SeatBuilding { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int SeatLostDay { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public ExileMission? Exile { get; set; }
    public bool Computer { get; set; }
    public bool ConstructionAutomation { get; set; }
    public SortedDictionary<int, int[]> ControlGroups { get; set; } = [];
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public CommandChart? Chart { get; set; }
    public Intelligence Intel { get; set; } = new();
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int CounterWatchUntil { get; set; }
    public CampaignOperation? Operation { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public StrategicPlan? Strategy { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public BorderDemand? Demand { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int NextOperationDay { get; set; }
    public string PlanningNote { get; set; } = "";
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public CoastalRaid? Raid { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int NextRaidDay { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int FailedRaidSite { get; set; }
    public int LastNavalPlanDay { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public IslandExpedition? Expedition { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int NextExpeditionDay { get; set; }
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] public Knowledge? Knowledge {get;set;}
    public ResearchProgramme Research { get; set; } = new();
    public SortedDictionary<CivicPolicy, int> PolicyExpiry { get; set; } = [];
    public float Tax { get; set; }
    public int LastBirthDay { get; set; }
    public HousingZone? HousingArea { get; set; }
    public SortedDictionary<int, HousingDistrict> HousingDistricts { get; set; } = [];
    public bool StaffManualConstruction { get; set; }
    public Administration Administration { get; set; } = new();
    public SortedDictionary<string, SortedDictionary<UnitKind, int>> CompanyTemplates { get; set; } = [];
    public List<BuildingKind> FavouriteBuildings { get; set; } = [];
    public float BirthProgress { get; set; }
    public int CrowdedDays { get; set; }
    public float MealCoverage { get; set; } = 1;
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public float HarvestToday { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public float? LastHarvest { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public List<PayShortfall>? MissedPay { get; set; }
    public MonetaryAccount Money { get; set; } = new();
    public ViabilityReport? Viability { get; set; }
    public ViabilityReport? FinalViableCensus { get; set; }
    public float[] Stock { get; set; } = new float[ResourceCount];

    // Keep the existing resource array and save layout. Above two million gold
    // even a single payroll tax payment can round away in that float array.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public double TreasuryRemainder { get; set; }
    [JsonIgnore] public double Treasury => Stock[(int)Resource.Gold] + TreasuryRemainder;

    internal void SetTreasury(double balance)
    {
        int i = (int)Resource.Gold;
        balance = Math.Max(0, balance);
        Stock[i] = (float)balance;
        TreasuryRemainder = balance - Stock[i];
    }

    public float[] LegacyReserve { get; set; } = new float[ResourceCount];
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
        if (resource == Resource.Gold) SetTreasury(amount >= Treasury ? 0 : Treasury - paid);
        else Stock[i] -= paid;
        UsedToday[i] += paid;
    }

    public float Store(Resource resource, float amount, float capacity)
    {
        int i = (int)resource;
        float deposited = Math.Clamp(amount, 0, Math.Max(0, capacity - Stock[i]));
        if (resource == Resource.Gold) SetTreasury(Treasury + deposited);
        else Stock[i] += deposited;
        ProducedToday[i] += deposited;
        return deposited;
    }

    public void Refund(Resource resource, float amount, float capacity) => Store(resource, amount, capacity);
}

public sealed record OpeningCrew(int Minimum, int Maximum)
{
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)]
    public bool StaffSite {get;init;}
}

public sealed class Building
{
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] public DesignHistory? Design {get;set;}
    public int Id { get; set; }
    public int Nation { get; set; }
    public BuildingKind Kind { get; set; }
    public Point Position { get; set; }
    public float Progress { get; set; }
    public float Health { get; set; }
    public float NextShot { get; set; }
    public int Priority { get; set; }
    public bool AutoStaffConstruction { get; set; }
    public bool BlockAutomaticCrew { get; set; }
    public int MinimumWorkers { get; set; }
    public int? MaximumWorkers { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public OpeningCrew? OnCompletion { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public Point? PlantingArea { get; set; }
    public Point? Rally { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public Dictionary<int, RallyOrder>? RallyOrders { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? AutomaticTrainingLimit { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int EnlistRemaining { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public UnitKind EnlistRole { get; set; }
    public int HousingDistrict { get; set; }
    public int? HousingCapacity { get; set; }
    public float CropStock { get; set; }
    public bool GateClosed { get; set; }
    public int Settlement { get; set; }
    public int Level { get; set; } = 1;
    public BuildingImprovement? Improvement { get; set; }
    public ArchitectureTheme? Architecture { get; set; }
    public VesselProject? VesselWork { get; set; }
    public bool FoundingPort { get; set; }
    public FactoryOperation? Factory { get; set; }
    public RetailMarket? Retail { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int TapestryDay { get; set; }
    public int LastStaffedDay { get; set; }
    public int MonumentPaidDay { get; set; }
    // Harvest waiting on the loading platform is neither spendable stock
    // nor production until the depot actually has room to receive it.
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public SortedDictionary<Resource, float>? WaitingHarvest { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public StoragePolicy? StoragePolicy { get; set; }
    public float[]? Inventory { get; set; }
    public float[]? SiteMaterials { get; set; }
    public List<Training> Queue { get; set; } = [];
    [JsonIgnore] public bool Complete => Progress >= 1;
}

public sealed class Training
{
    public int Citizen { get; set; }
    public UnitKind Kind { get; set; }
    public float Progress { get; set; }
    public int Company { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int ProvisionDepot { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public long ProvisionUntil { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int BlockedAtDoorDay { get; set; }
}

public sealed class Citizen
{
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public FieldService? Field { get; set; }
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] public bool KitchenBuilder {get;set;}
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] public WildTask? Wild {get;set;}
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] public FoodKind? FoodLoad {get;set;}
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] public float FoodFreshness {get;set;}
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] public List<FoodLot>? CargoLots {get;set;}
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] public ScholarCareer? CareerStudy {get;set;}
    public int Id { get; set; }
    public int Nation { get; set; }
    public string Name { get; set; } = "";
    public string Family { get; set; } = "";
    public int? BirthNation { get; set; }
    public Culture Culture { get; set; }
    public Culture? CommunityCulture { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public Culture[]? FurtherLanguages { get; set; }
    public bool Speaks(Culture language) => Culture == language || CommunityCulture == language || FurtherLanguages?.Contains(language) == true;
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public Culture? LearningLanguage { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool LearningAtHome { get; set; }
    public float Integration { get; set; }
    public Belief Belief { get; set; }
    public int Parent { get; set; }
    public int Household { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int ReceptionGrantDay { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public HouseholdTrial HouseholdTrial { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int SeekingHomeSince { get; set; }
    public int MaturesOn { get; set; }
    public int ServiceDays { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int ServiceUntil { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int LastPaidService { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public float FieldEffort { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int ShortMeals { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int ReenlistAfter { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? LastTrade { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int UnpaidServiceDays { get; set; }
    public float Experience { get; set; }
    public float Fatigue { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int RamBlows { get; set; }
    public int Company { get; set; }
    public int Embarked { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int IslandCamp { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int RescuedFrom { get; set; }
    public int AgentMission { get; set; }
    public SoldierStance Stance { get; set; }
    public float Age { get; set; }
    public float Health { get; set; } = 100;
    public float Happiness { get; set; } = 65;
    public float Hunger { get; set; }
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] public float MealDeficit {get;set;}
    public int Home { get; set; }
    public int Workplace { get; set; }
    public float Wealth { get; set; }
    public WorkerOrder WorkOrder { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int WarehousePost { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public DailyBudget LastBudget { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public CourtJourney? Court { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int TimberTarget { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public Point? PlantingTarget { get; set; }
    public GatherSource? GatherTarget { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int HarvestShiftEnds { get; set; }
    public Point WorkPoint { get; set; }
    public Activity Activity { get; set; }
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] public ServiceKit? Kit {get;set;}
    public UnitKind? Unit { get; set; }
    public bool Reserved { get; set; }
    public Point Position { get; set; }
    public Point Destination { get; set; }
    public List<Point> Path { get; set; } = [];
    public int Waypoint { get; set; }
    public int RouteRoadRevision { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public long RouteDeferredAt { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public long RetryRouteAt { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int RouteFailures { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int TrafficWait { get; set; }
    public float NextAction { get; set; }
    public int RestedDay { get; set; }
    public float Worked { get; set; }
    public float Cargo { get; set; }
    public bool CargoAlreadyCounted { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool CartInUse { get; set; }
    public float Rations { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int ShotsUsed { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int EquipmentWear { get; set; }
    public CompanySupply? Resupply { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public CompanySupply? PausedDelivery { get; set; }
    public int JoiningCompany { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public List<WorkerTask>? PendingTasks { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool PausedWorkQueue { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int ManualGround { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public AfterBuild AfterBuilding { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int PreviousWorkplace { get; set; }
    public Point? DeploymentRally { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int RallySource { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int WorkerRallySite { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public TacticalState? Tactics { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool AwaitingDeployment { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool ManualMilitaryOrder { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int GuardDestination { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool AutomaticRepair { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool AutomaticUpgrade { get; set; }
    [JsonIgnore] internal long ReplanWaitStart { get; set; }
    [JsonIgnore] internal long LastReplanWaitTick { get; set; } = -1;
    [JsonIgnore] internal StepHints StepHints;
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool ReturningToSafety { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public SoldierStance PreRetreatStance { get; set; }
    public int LastClothedDay { get; set; }
    public int FinalBattle { get; set; }
    public int StrikeUntilDay { get; set; }
    public SupplyAssignment? Supply { get; set; }
    public FreightOrder? Freight { get; set; }
    public ResidenceMove? Migration { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public RefugeStatus? Refuge { get; set; }
    public Resource CargoKind { get; set; }
    public int Storehouse { get; set; }
    public Order Order { get; set; } = Order.Hold;
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public FieldTarget? Objective { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public Point[]? SavedRoute { get; set; }
    public List<PlannedOrder> Orders { get; set; } = [];
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool PauseOrders { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool LoopRoute { get; set; }
    public Point OrderPoint { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public Point? PatrolReturn { get; set; }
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
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] public FoodWorld? Food {get;set;}
    public int Version { get; set; } = Simulation.SaveVersion;
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] public FrontierState? Frontier {get;set;}
    public int RoadRevision { get; set; }
    public int Seed { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public int? GenerationSeed { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool VariedRelief { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public WoodlandChanges? Woodland { get; set; }
    public WorldSettings World { get; set; } = WorldSettings.Standard;
    public long Tick { get; set; }
    public int LastDay { get; set; }
    public int NextId { get; set; } = 1;
    public List<Nation> Nations { get; set; } = [];
    // IDs are allocated in ascending order. Dense sorted storage keeps that
    // deterministic iteration order, including after a load with gaps in IDs.
    public SortedList<int, Citizen> Citizens { get; set; } = [];
    public SortedList<int, Building> Buildings { get; set; } = [];
    public List<HistoricalEvent> History { get; set; } = [];
    public int NextSettlementId { get; set; } = 1;
    public int NextHousingDistrictId { get; set; } = 1;
    public SortedDictionary<int, Settlement> Settlements { get; set; } = [];
    public SortedDictionary<int, int> SettlementCandidates { get; set; } = [];
    public SortedDictionary<int, RuinedSite> Ruins { get; set; } = [];
    public int NextCompanyId { get; set; } = 1;
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public long TacticalSequence { get; set; }
    public Battlefield Battlefield { get; set; } = new();
    public SortedDictionary<int, Company> Companies { get; set; } = [];
    public int NextDiplomaticId { get; set; } = 1;
    public SortedDictionary<string, Relation> Relations { get; set; } = [];
    public SortedDictionary<int, TreatyOffer> DiplomaticOffers { get; set; } = [];
    public SortedDictionary<int, Treaty> Treaties { get; set; } = [];
    public SortedDictionary<int, War> Wars { get; set; } = [];
    public SortedDictionary<int, WeatherIncident> Weather { get; set; } = [];
    public SortedDictionary<BuildingKind, int> UniqueMonuments { get; set; } = [];
    public int NextMissionId { get; set; } = 1;
    public SortedDictionary<int, IntelligenceMission> Missions { get; set; } = [];
    public int NextOrganisationId { get; set; } = 1;
    public SortedDictionary<int, DiplomaticOrganization> Organisations { get; set; } = [];
    public List<AtlasFrame> Atlas { get; set; } = [];
    public SortedDictionary<string, byte[]> AtlasFlags { get; set; } = [];
    public int NextMotionId { get; set; } = 1;
    public SortedDictionary<int, CouncilMotion> Motions { get; set; } = [];
    public SortedDictionary<int, Vessel> Vessels { get; set; } = [];
    public SortedDictionary<int, int> VictoryStreak { get; set; } = [];
    public VictoryOutcome? VictoryOutcome { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ClosingAccount[]? ClosingAccounts { get; set; }
    public SortedDictionary<int, RailLine> Railways { get; set; } = [];
    public SortedDictionary<int, FreightTrain> Trains { get; set; } = [];
    public int NextBattleId { get; set; } = 1;
    public SortedDictionary<int, Engagement> ActiveBattles { get; set; } = [];
    public SortedDictionary<int, Engagement> Battles { get; set; } = [];
    public SortedDictionary<int, ArchivedCitizen> CitizenArchive { get; set; } = [];
}

public readonly record struct Notice(string Text, int Nation);
