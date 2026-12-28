using System.Text.Json;

namespace Sovereign.Core;

public sealed partial class Simulation
{
    public const int SaveVersion = 28;
    public Balance Rules { get; }
    public SimulationProfile? ProfileTicks { get; set; }
    public Terrain Terrain { get; }
    public Navigation Navigation { get; }
    public GameState State { get; }
    public long Tick => State.Tick;
    public float Time => (float)Tick / Rules.TickRate;
    public float Calendar => (float)(Tick / ((double)Rules.TickRate * Rules.SecondsPerDay));
    public int Day => (int)(Tick / ((double)Rules.TickRate * Rules.SecondsPerDay)) + 1;
    public float Step => 1f / Rules.TickRate;
    public event Action<Notice>? Notified;

    private readonly SpatialIndex<Building> _sites = new(14);
    private readonly SpatialIndex<Citizen> _people = new(12);
    private readonly Dictionary<int, int> _assigned = [];
    private readonly Dictionary<int, int> _improvementCrews = [];
    private readonly Dictionary<int, int> _residents = [];
    private float[] _storage;
    private float[] _foodStorage;
    private int[] _beds;
    private NationPolicy[] _policies;
    private readonly Territory _territory;
    public Territory Borders => _territory;

    private Simulation(Balance balance, GameState state)
    {
        Rules = state.World.Ages is { } options ? balance.OriginalRules.ForAges(options) : balance.OriginalRules;
        State = state;
        Terrain = new Terrain(state.GenerationSeed ?? state.Seed, state.World);
        _traffic = new(3, Math.Clamp((int)(Terrain.Half / 3) + 1, 1, 150));
        _footprints = new(5, Math.Clamp((int)(Terrain.Half / 5) + 1, 1, 90));
        Navigation = new Navigation(Terrain);
        int capacity = Math.Max(state.World.Nations, state.Nations.Count);
        _storage = new float[capacity];
        _foodStorage = new float[capacity];
        _beds = new int[capacity];
        _policies = new NationPolicy[capacity];
        _territory = new Territory(this);
        foreach (var nation in state.Nations)
            _policies[nation.Id] = new NationPolicy(balance.Nations, nation.Profile!);
        foreach (var building in State.Buildings.Values)
            _sites.Add(building.Position, building);
        RefreshAssignments();
        RefreshPeople();
        Borders.Update();
        PrepareReconnaissance();
    }

    public static Simulation New(Balance balance, int seed, IReadOnlyList<NationProfile>? profiles = null,
        WorldSettings? world = null, bool allComputer = false) =>
        StartCampaign(balance, seed, profiles, world, allComputer, 0);

    private static Simulation StartCampaign(Balance balance, int seed, IReadOnlyList<NationProfile>? profiles,
        WorldSettings? world, bool allComputer, int firstCapital)
    {
        world ??= WorldSettings.Standard;
        balance=balance.OriginalRules;
        if (world.Problem is string problem)
            throw new ArgumentException(problem, nameof(world));
        profiles ??= balance.Nations.CampaignProfiles(world.Nations, seed);
        if (profiles.Count != world.Nations)
            throw new ArgumentException($"This campaign requires {world.Nations} nation profiles.", nameof(profiles));
        var state = new GameState { Seed = seed, LastDay = 1, World = world, Frontier = world.Ages is { } start ? new() { Open=start.Start } : null };
        Simulation simulation = new(balance, state);
        if (!world.StandardGeometry)
        {
            for (int attempt = 1; attempt <= 4 && !simulation.ValidStartingAreas(); attempt++)
            {
                state.GenerationSeed = unchecked(seed + attempt * 104729);
                simulation = new Simulation(balance, state);
            }
            if (!simulation.ValidStartingAreas())
                throw new InvalidOperationException($"Seed {seed} could not generate {world.Nations} reachable starts on a {world.Size} map.");
        }
        for (int i = 0; i < profiles.Count; i++)
        {
            Point capital = simulation.Terrain.Capitals[(firstCapital + i) % profiles.Count];
            var profile = profiles[i].Clean(balance.Nations);
            var policy = new NationPolicy(balance.Nations, profile);
            simulation._policies[i] = policy;
            var nation = new Nation
            {
                Id = i, Capital = capital, Name = profile.Name, Profile = profile,
                Computer = allComputer || world.Spectator || i > 0, ConstructionAutomation = allComputer || world.Spectator || i > 0,
                Tax = Math.Clamp(policy.Government.StartingTax ?? balance.BaseTax, 0, policy.Government.MaxTax)
            };
            foreach (var (resource, amount) in balance.StartingStock)
                nation.Stock[(int)resource] = amount;
            state.Nations.Add(nation);
            if(world.Ages is { } options)
            {
                int founding=Array.FindIndex(balance.Nations.Defaults,f=>ReferenceEquals(f,profiles[i]));
                if(founding>=0) nation.Profile=profile with { OriginId=AgeBook.Origins[founding] };
                nation.Knowledge=simulation.FoundKnowledge(nation,options);
            }
            if (simulation._recon is not null) nation.Intel.Explored = new byte[simulation._recon.ByteCount];
            var hall = simulation.AddBuilding(i, BuildingKind.TownHall, capital, 1);
            for (int j = 0; j < balance.StartingCitizens; j++)
            {
                int id = state.NextId;
                Point p = capital + Point.Polar(j * 2.399963f, 6.6f + j % 10 * 0.65f);
                var citizen = simulation.AddCitizen(i, p, 18 + simulation.RandomInt(id, 45));
                if (j < balance.Buildings[hall.Kind].Housing)
                    citizen.Home = hall.Id;
            }
            if(world.Ages!=null)simulation.PrepareEra(nation,hall);
        }
        simulation.RefreshAssignments();
        simulation.RefreshPeople();
        simulation.Borders.Update();
        simulation.ReviewLeadership();
        simulation.EstablishCapitals(record: true);
        if (simulation.HasLocalInventories) simulation.SeedInventories();
        simulation.InitFood();
        simulation.Survey();
        if (simulation.HasDiplomacy && world.HostileStart)
            foreach (var nation in state.Nations)
            foreach (var rival in state.Nations.Where(n => n.Id > nation.Id))
                simulation.DeclareWar(nation.Id, rival.Id, "Hostile opening scenario");
        simulation.ArchiveAtlas();
        return simulation;
    }

    public string Save() => JsonSerializer.Serialize(State, Balance.Json);

    private bool ValidStartingAreas()
    {
        for (int i = 0; i < Terrain.Capitals.Length; i++)
        {
            Point town = Terrain.Capitals[i];
            if (!Terrain.Walkable(town) || Terrain.Slope(town) > .38f) return false;
            if (Terrain.Capitals.Where((_, index) => index != i).Any(next => town.DistanceTo(next) < 70)) return false;
            if (Enumerable.Range(0, 12).Select(n => town + Point.Polar(n * MathF.Tau / 12, 13))
                .Count(point => Terrain.Walkable(point) && Terrain.Slope(point) < .37f) < 8) return false;
            foreach (var deposit in Terrain.Deposits.Skip(i * 3).Take(3).Append(Terrain.Deposits[^(Terrain.Capitals.Length - i)]))
                if (Navigation.Route(town, deposit.Position).Count == 0) return false;
        }
        return true;
    }

    public static Simulation Load(Balance rules, string data, bool localInventory = false) =>
        RestoreWorld(rules, JsonSerializer.Deserialize<GameState>(data, Balance.Json), localInventory);

    internal static Stream OpenCheckpointStream(string path)
    {
        // Old reports link to dated JSON files that may have since been archived.
        if (path.EndsWith(".json", StringComparison.OrdinalIgnoreCase) &&
            !File.Exists(path) && File.Exists(path + ".gz")) path += ".gz";
        var file = File.OpenRead(path);
        if (!path.EndsWith(".gz", StringComparison.OrdinalIgnoreCase) &&
            !path.EndsWith(".gz.tmp", StringComparison.OrdinalIgnoreCase)) return file;
        return new System.IO.Compression.GZipStream(file, System.IO.Compression.CompressionMode.Decompress);
    }

    public static Simulation LoadCheckpoint(Balance rules, string path, bool localInventory = false)
    {
        using var stream = OpenCheckpointStream(path);
        return LoadStream(rules, stream, localInventory);
    }

    internal static Simulation LoadStream(Balance rules, Stream data, bool localInventory = false) =>
        RestoreWorld(rules, JsonSerializer.Deserialize<GameState>(data, Balance.Json), localInventory);

    private static Simulation RestoreWorld(Balance rules, GameState? state, bool localInventory)
    {
        rules=rules.OriginalRules;
        if (state is null || state.Version is < 1 or > SaveVersion || state.World is null || state.World.Problem is not null ||
            state.Nations.Count < state.World.Nations || state.Nations.Count > 254 ||
            state.Nations.Where((nation, i) => nation.Id != i ||
                (i < state.World.Nations ? nation.OriginNation is not null :
                    nation.OriginNation is null || nation.OriginNation < 0 || nation.OriginNation >= i)).Any())
            throw new InvalidDataException("This save version is unsupported.");
        foreach (var nation in state.Nations)
        {
            if (state.Version == 1)
                nation.Profile = rules.Nations.Defaults[nation.Id] with
                {
                    Name = nation.Name, Motto = "", Government = Government.Charter, Traits = []
                };
            nation.Profile = (nation.Profile ?? throw new InvalidDataException("Missing nation profile.")).Restore(rules.Nations);
            nation.Name = nation.Profile.Name;
            nation.Tax = Math.Clamp(nation.Tax, 0, rules.Nations.Governments[nation.Profile.Government].MaxTax);
        }
        bool migrateLeaders = state.Version < 3;
        if (state.Version < 4)
        {
            foreach (var nation in state.Nations)
                nation.ConstructionAutomation = nation.Computer;
            foreach (var site in state.Buildings.Values.Where(site => !site.Complete))
                site.AutoStaffConstruction = state.Nations[site.Nation].Computer;
            foreach (var worker in state.Citizens.Values)
                if (worker.WorkOrder == WorkerOrder.Automatic &&
                    state.Buildings.TryGetValue(worker.Workplace, out var site) && !site.Complete && !site.AutoStaffConstruction)
                    ClearJob(worker);
        }
        if (migrateLeaders)
            foreach (var citizen in state.Citizens.Values)
                citizen.Family = citizen.Name.Split(' ').ElementAtOrDefault(1) ?? "Alder";
        if (state.Version < 5 && state.Buildings.Values.Any(b => b.Kind == BuildingKind.Road && b.Complete))
            state.RoadRevision++;
        if (state.Version < 6)
        {
            foreach (var building in state.Buildings.Values)
            {
                if (building.Kind == BuildingKind.TownHall) building.HousingCapacity = 32;
                if (building.Kind == BuildingKind.Farm && building.Complete) building.CropStock = rules.Buildings[BuildingKind.Farm].Crops;
            }
            foreach (var child in state.Citizens.Values.Where(c => !c.Adult))
                child.MaturesOn = state.LastDay + Math.Max(1, (int)Math.Ceiling((16 - child.Age) / 16 * rules.ChildhoodDays));
        }
        if (state.Version < 7) state.RoadRevision++;
        if (state.Version < 8) state.World = WorldSettings.Standard;
        bool migrateInventory = (localInventory && !state.World.LocalStores) || state.Version < 12 && state.World.LocalStores;
        if (localInventory && !state.World.LocalStores)
        {
            state.World = state.World with { LocalStores = true };
            // A physical carrier transports a single lot. Keep the agreed unit
            // price on conversion and leave the diplomatic history untouched.
            foreach (var treaty in state.Treaties.Values.Where(t => t.ExtraGrainLots > 0 && t.Ended is null && t.Expires > state.LastDay))
            {
                treaty.Tribute /= 1 + treaty.ExtraGrainLots;
                treaty.ExtraGrainLots = 0;
            }
            foreach (var offer in state.DiplomaticOffers.Values.Where(o => o.ExtraGrainLots > 0 && o.Status == OfferState.Pending))
            {
                offer.Tribute /= 1 + offer.ExtraGrainLots;
                offer.ExtraGrainLots = 0;
            }
        }
        bool addCapitals = state.Version < 9;
        if (state.Version < 10)
        {
            foreach (var road in state.Buildings.Values.Where(site => site.Kind == BuildingKind.Road && site.Complete))
                road.Level = 3;
            foreach (var site in state.Buildings.Values)
                site.Architecture = state.Nations[site.Nation].Profile!.Architecture;
            state.RoadRevision++;
        }
        if (state.Version < 15)
            foreach (var person in state.Citizens.Values)
                person.Household = person.Parent != 0 && state.Citizens.TryGetValue(person.Parent, out var kin) && kin.Household != 0
                    ? kin.Household : person.Parent != 0 ? person.Parent : person.Id;
        if (state.Version < 18) ExpandMaterialLedgers(state);
        ValidateProgression(state);
        bool migrateHousing = state.Version < 24;
        state.Version = SaveVersion;
        var simulation = new Simulation(rules, state);
        foreach (var person in state.Citizens.Values)
        {
            // Older campaigns could keep a provisional cause after the resident recovered.
            if (person.Health > 0) person.DeathCause = null;
            if (person.BirthNation is not null) continue;
            person.BirthNation = person.Nation;
            person.Culture = simulation.FoundingCulture(person.Nation);
        }
        if (migrateLeaders) simulation.ReviewLeadership();
        if (addCapitals) simulation.EstablishCapitals(record: false);
        if (migrateHousing) simulation.MigrateHousingDistricts();
        if (migrateInventory) simulation.SeedInventories(existingConstruction: true);
        simulation.RestoreFood(migrateInventory);
        if (simulation.State.Atlas.Count == 0) simulation.ArchiveAtlas();
        return simulation;
    }

    public NationPolicy Policy(int nation) => _policies[nation];

    public void SetTax(int nation, float rate) =>
        State.Nations[nation].Tax = Math.Clamp(rate, 0, Policy(nation).Government.MaxTax);

    public void Advance()
    {
        // Do not retain a snapshot across commands, loads or a failed tick.
        _inTick = true;
        _inLocalTick = HasLocalInventories;
        try { AdvanceTick(); }
        finally
        {
            _inCivilianWork = false;
            _inLocalTick = _projectCarriersCurrent = false;
            _projectCarriers.Clear();
            _storageResearch.Clear();
            _inTick = false;
            FinishFoodReview();
            _tickTreaties = null;
            _tickOffers = null;
            _researchFactors.Clear();
        }
    }

    private void AdvanceTick()
    {
        long profile = ProfileTicks is null ? 0 : System.Diagnostics.Stopwatch.GetTimestamp();
        State.Tick++;
        bool second = Tick % Rules.TickRate == 0;
        if (second)
        {
            AssignJobsAndHomes();
            if (!HasFood) foreach (var field in State.Buildings.Values.Where(b => Rules.Buildings[b.Kind].Crops > 0 && b.Complete && b.Health > 0))
                field.CropStock = Math.Min(Rules.Buildings[BuildingKind.Farm].Crops, field.CropStock + Rules.CropRegrowth *
                    (HasAges?FieldConditions(field):CropWeather(field.Position)) * NearbyMonument(field.Nation, field.Position, BuildingKind.TerracedReservoir, 1.18f) *
                    (HasAges&&Studies(field.Nation).SeedDeliveryUntil>Day?1.25f:1));
            if (ProfileTicks is not null) profile = ProfileTicks.Record(TickStage.Workforce, profile);
        }

        if (Day <= State.LastDay && PrepareSettlementLinks() && ProfileTicks is not null)
            profile = ProfileTicks.Record(TickStage.SettlementPreparation, profile);
        if (Day > State.LastDay)
        {
            if (HasLocalInventories) RecountLocalStocks();
            ReviewWeather();
            if (ProfileTicks is not null) profile = ProfileTicks.Record(TickStage.Weather, profile);
            ReviewIndustrialAir();
            if (ProfileTicks is not null) profile = ProfileTicks.Record(TickStage.Air, profile);
            if (HasFood) BeginFoodDay();
            NewDay();
            if (HasFood) EndFoodDay();
            if (ProfileTicks is not null) profile = ProfileTicks.Record(TickStage.DailyEconomy, profile);
            ReviewSettlements();
            if (ProfileTicks is not null) profile = ProfileTicks.Record(TickStage.SettlementLinks, profile);
            ReviewOccupations();
            ReviewEvacuations();
            ReviewHomecomings();
            ReviewDisplacedSeats();
            ReviewLabourDisputes();
            if (ProfileTicks is not null) profile = ProfileTicks.Record(TickStage.Labour, profile);
            ReviewRegionalMovements();
            ReviewCommunities();
            if (ProfileTicks is not null) profile = ProfileTicks.Record(TickStage.LocalPolitics, profile);
            CountPolicyPopulation();
            ReviewTreaties();
            ReviewOrganisations();
            if (ProfileTicks is not null) profile = ProfileTicks.Record(TickStage.Treaties, profile);
            ReviewCouncil();
            ReviewServiceTerms();
            if (ProfileTicks is not null) profile = ProfileTicks.Record(TickStage.Council, profile);
            ReviewVictory();
            _policyPopulation = null;
            if (ProfileTicks is not null) profile = ProfileTicks.Record(TickStage.Victory, profile);
            ReviewCampaignViability();
            if ((Day - 1) % AtlasIntervalDays == 0) ArchiveAtlas();
            if (ProfileTicks is not null) profile = ProfileTicks.Record(TickStage.DailyHistory, profile);
        }

        bool combat = Tick % Math.Max(1, Rules.TickRate / 2) == 0;
        if (combat)
        {
            RefreshPeople();
            Survey();
            if (ProfileTicks is not null) profile = ProfileTicks.Record(TickStage.Visibility, profile);
            ResolveCombat();
            if (ProfileTicks is not null) profile = ProfileTicks.Record(TickStage.Combat, profile);
        }
        int batch = Math.Min(4, Rules.TickRate);
        AdvanceMovement(batch);
        if (HasFood) TickFood();
        AdvanceVessels(combat);
        if(HasAges){AirTraffic();AdvanceArmour();SurfaceTraffic();}
        if (ProfileTicks is not null) profile = ProfileTicks.Record(TickStage.Movement, profile);
        // The traffic pass collected IDs before vessel movement. Read live
        // embarkation and health now, including passengers who just landed.
        _inCivilianWork = true;
        foreach (var citizen in _civilianSlice)
        {
            if (citizen.Health > 0 && citizen.Embarked == 0 && citizen.Unit is null && !citizen.Reserved)
                Civilian(citizen, Step * batch);
        }
        _inCivilianWork = false;
        if (ProfileTicks is not null) profile = ProfileTicks.Record(TickStage.CivilianWork, profile);

        if (second)
        {
            long service = profile;
            ResolveMonumentRaces();
            RemoveCasualties();
            CloseBattles();
            if (Tick % (Rules.TickRate * 4) != 0) ReviewBeachCasualties();
            AdvanceTraining();
            if (ProfileTicks is not null) service = ProfileTicks.Detail("Services.Training and casualties", service);
            ResupplyAtDepots();
            if (ProfileTicks is not null) service = ProfileTicks.Detail("Services.Depot resupply", service);
            foreach (var soldier in State.Citizens.Values)
            {
                if (soldier.DeploymentRally is not Point rally || soldier.Unit is null || soldier.Embarked != 0 ||
                    soldier.Moving || soldier.Activity == Activity.Fighting || Time < soldier.NextAction) continue;
                if (UsesFieldRations(soldier) && soldier.Rations < Rules.Meal) SendRecruitToFood(soldier);
                else if (Command(soldier.Nation, [soldier.Id], Order.Move, rally, Formation.Column) == 0)
                    soldier.NextAction = Time + 4;
            }
            ReceiveWaitingHarvest();
            if (ProfileTicks is not null) service = ProfileTicks.Detail("Services.Rallies and harvests", service);
            AdvanceResearch();
            AdvanceShipyards();
            AdvanceIntelligenceMissions();
            if (ProfileTicks is not null) service = ProfileTicks.Detail("Services.Research ships and missions", service);
            AdvanceFactories();
            StaffMarkets();
            if (ProfileTicks is not null) service = ProfileTicks.Detail("Services.Factories and markets", service);
            DispatchTrains();
            if (ProfileTicks is not null) service = ProfileTicks.Detail("Services.Trains", service);
            ReviewLeadership();
            if (ProfileTicks is not null) ProfileTicks.Detail("Services.Leadership", service);
            if (ProfileTicks is not null) profile = ProfileTicks.Record(TickStage.Services, profile);
            ReviewCompanies();
            if (State.Companies.Count > 0) ReviewReinforcements();
            if (State.Companies.Count > 0) ReviewCompanySupply();
            PruneControlGroups();
            if (ProfileTicks is not null) profile = ProfileTicks.Record(TickStage.CompanyOrders, profile);
        }
        if (Tick % (Rules.TickRate * 4) == 0)
        {
            Borders.Update();
            if (ProfileTicks is not null) profile = ProfileTicks.Record(TickStage.Borders, profile);
            DevelopNations();
            if (ProfileTicks is not null) profile = ProfileTicks.Record(TickStage.Strategy, profile);
        }
        AdvanceTrains();
        ProfileTicks?.Record(TickStage.Rail, profile);
    }

    public float Storage(int nation, Resource resource) => resource == Resource.Gold ? float.PositiveInfinity :
        HasLocalInventories || _storage[nation] == 0 && resource is Resource.Wood or Resource.Stone or Resource.Iron
            ? State.Buildings.Values.Where(b => b.Nation == nation).Sum(b => DepotCapacity(b, resource)) :
        (_storage[nation] + (resource == Resource.Food ? _foodStorage[nation] : 0)) * Policy(nation).Factor(NationEffect.Storage) *
        ResearchFactor(nation, NationEffect.Storage);
    public int Beds(int nation) => _beds[nation];
    public int Workers(int building) => _assigned.GetValueOrDefault(building);
    public int Builders(Building site) => site.Complete ? _improvementCrews.GetValueOrDefault(site.Id) : Workers(site.Id);

    private Dictionary<int, int> WorkerCounts(Citizen worker) =>
        worker.WorkOrder == WorkerOrder.Build && State.Buildings.TryGetValue(worker.Workplace, out var site) &&
        site.Complete ? _improvementCrews : _assigned;

    private void CountWorker(Citizen worker)
    {
        var count = WorkerCounts(worker);
        count[worker.Workplace] = count.GetValueOrDefault(worker.Workplace) + 1;
    }

    // Production runs in staggered slices between workforce reviews. Leaving
    // a job must affect the next slice just as rebuilding the index on load does.
    private void LeaveWorkplace(Citizen worker)
    {
        int site = worker.Workplace;
        if (site == 0) return;
        var counts = WorkerCounts(worker);
        if (counts.TryGetValue(site, out int previous))
        {
            if (previous > 1) counts[site] = previous - 1;
            else counts.Remove(site);
        }
        worker.Workplace = 0;
    }
    public int Residents(int building) => _residents.GetValueOrDefault(building);
    public int Capacity(Building building) =>
        (building.HousingCapacity ?? Rules.Buildings[building.Kind].Housing) + (LevelOf(building)?.Beds ?? 0) + ExtraBeds(building) +
        (building.Design is {Habitat:true} d ? d.HabitatUntil>Day?4:Math.Min(4,State.Citizens.Values.Count(c=>c.Home==building.Id&&c.Health>0)):0);

    // Policy reviews and food processing run in separate, short census
    // windows. Never carry a head count across a birth, death or transfer.
    private int[]? _policyPopulation;
    private int[] _foodPopulation = [];
    private bool _inFoodReview;

    private void FinishFoodReview()
    {
        _policyPopulation = null;
        _inFoodReview = false;
    }

    private void CountPolicyPopulation()
    {
        var counts = new int[State.Nations.Count];
        foreach (var person in State.Citizens.Values)
            if (person.Health > 0) counts[person.Nation]++;
        _policyPopulation = counts;
    }

    private int CountLiving(int nation) => State.Citizens.Values.Count(c => c.Nation == nation && c.Health > 0);

    public int Population(int nation)
    {
        if (_inFoodReview && _policyPopulation == null)
        {
            if (_foodPopulation.Length != State.Nations.Count) _foodPopulation = new int[State.Nations.Count];
            else Array.Clear(_foodPopulation);
            foreach (var c in State.Citizens.Values)
                if (c.Health > 0) _foodPopulation[c.Nation]++;
            _policyPopulation = _foodPopulation;
        }
        if (_policyPopulation is not { } counts || (uint)nation >= counts.Length) return CountLiving(nation);
        System.Diagnostics.Debug.Assert(counts[nation] == CountLiving(nation));
        return counts[nation];
    }

    public float FoodDays(int nation, int population) => population == 0 ? 0 : State.Nations[nation].Amount(Resource.Food) / (population * Rules.Meal);
    public float Wellbeing(int nation) => State.Citizens.Values.Where(c => c.Nation == nation).Select(c => c.Happiness)
        .DefaultIfEmpty().Average();
    public Building? At(Point p) => _sites.Around(p, 9).Where(b => State.Buildings.ContainsKey(b.Id) &&
        p.DistanceTo(b.Position) <= Rules.Buildings[b.Kind].Radius + 0.35f)
        .MinBy(b => p.DistanceTo(b.Position));

    private void RefreshPeople()
    {
        _people.Clear();
        foreach (var citizen in MovementRoster())
            if (citizen.Health > 0 && citizen.Embarked == 0)
                _people.Add(citizen.Position, citizen);
    }

    private int CountCapacity(Building site)
    {
        int beds = Capacity(site);
        _beds[site.Nation] += beds;
        _storage[site.Nation] += Rules.Buildings[site.Kind].Storage + (LevelOf(site)?.Storage ?? 0)+ExtraStorage(site);
        _foodStorage[site.Nation] += Rules.Buildings[site.Kind].FoodStorage;
        return beds;
    }

    private void RefreshAssignments(WorkforceReview? review = null)
    {
        _assigned.Clear();
        _improvementCrews.Clear();
        _residents.Clear();
        Array.Clear(_beds);
        Array.Clear(_storage);
        Array.Clear(_foodStorage);
        foreach (var site in State.Buildings.Values)
        {
            // The old membership check included buildings awaiting removal.
            review?.SiteIds.Add(site.Id);
            if (site.Health <= 0) continue;
            review?.Nations[site.Nation].Sites.Add(site);
            if (site.Complete && CountCapacity(site) > 0)
                review?.Nations[site.Nation].Homes.Add(site);
        }
        foreach (var citizen in State.Citizens.Values)
        {
            if (citizen.Health <= 0)
                continue;
            review?.Include(citizen);
            if (citizen.Workplace != 0 && citizen.Unit is null && !citizen.Reserved)
                CountWorker(citizen);
            if (citizen.Home != 0)
                _residents[citizen.Home] = _residents.GetValueOrDefault(citizen.Home) + 1;
        }
    }

    private Citizen AddCitizen(int nation, Point p, float age, Citizen? parent = null)
    {
        int id = State.NextId++;
        string[] given = ["Iona", "Mara", "Bram", "Edric", "Sera", "Neris", "Tovin", "Orla", "Rian", "Vela", "Aren", "Tess"];
        string[] family = ["Alder", "Vale", "Flint", "Voss", "Aster", "Moor", "Lark", "Cairn", "Reed", "Birch"];
        string surname = parent?.Family ?? family[RandomInt(id + 99, family.Length)];
        var citizen = new Citizen
        {
            Id = id, Nation = nation, Name = $"{given[RandomInt(id, given.Length)]} {surname} {id}",
            Family = surname, Parent = parent?.Id ?? 0, Household = parent?.Household ?? id,
            BirthNation = nation, Culture = parent?.Culture ?? FoundingCulture(nation),
            Belief = parent?.Belief ?? ((id % 3) == 0 ? Belief.Unaffiliated : (Belief)(1 + RandomInt(id + 413125, 3))),
            MaturesOn = age == 0 ? Day + Rules.ChildhoodDays : 0,
            Position = p, Destination = p, OrderPoint = p, Age = age, Wealth = (id % 9) * 0.6f,
            NextAction = Time + id % 7 * 0.23f
        };
        State.Citizens.Add(id, citizen);
        return citizen;
    }

    private int RandomInt(int salt, int max)
    {
        uint value = unchecked((uint)(State.Seed ^ salt) * 2654435761u);
        value ^= value >> 16;
        value *= 0x7feb352du;
        return (int)((value ^ (value >> 15)) % (uint)max);
    }

    private void Tell(int nation, string message) => Notified?.Invoke(new Notice(message, nation));
}
