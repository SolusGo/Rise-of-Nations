using System.Text.Json;

namespace Sovereign.Core;

public sealed partial class Simulation
{
    public const int SaveVersion = 31;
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

    private readonly SpatialIndex<Building> _sites;
    private readonly SpatialIndex<Citizen> _people;
    private readonly SpatialIndex<Citizen> _fieldStandards = new(12);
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
        _storageOrders = state.Buildings.Values.Where(b => b.StoragePolicy != null).Select(b => b.Nation).ToHashSet();
        _warehouseService = state.Buildings.Values.Any(b => b.StoragePolicy?.Redistribute == true) ||
            state.Citizens.Values.Any(c => c.WarehousePost != 0 || c.Freight?.StorageMove == true);
        Terrain = new Terrain(state.GenerationSeed ?? state.Seed, state.World, state.VariedRelief);
        // The daily census, site searches and wall checks reuse these
        // cells throughout the tick. Keep each dense array below 80 KiB.
        // SpatialIndex retains its sparse fringe for large and coastal maps.
        _people = new(12,Math.Clamp((int)(Terrain.Half/12)+1,1,50));
        _sites = new(14,Math.Clamp((int)(Terrain.Half/14)+1,1,50));
        _barriers = new(8,Math.Clamp((int)(Terrain.Half/8)+1,1,50));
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
        PrepareWoodland();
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
        var state = new GameState { Seed = seed, VariedRelief = true, LastDay = 1, World = world, Frontier = world.Ages is { } start ? new() { Open=start.Start } : null };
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
        simulation.PrepareSeats(false);
        simulation.ArchiveAtlas();
        return simulation;
    }

    public string Save() => TickInProgress ? throw new InvalidOperationException("Cannot save an incomplete tick.") : JsonSerializer.Serialize(State, Balance.Json);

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
        bool existingSeats = state.Version >= 31;
        state.Version = SaveVersion;
        var simulation = new Simulation(rules, state);
        simulation.ReviewMuster();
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
        simulation.RestoreWorkerOrders();
        simulation.RestoreCommandCharts();
        simulation.ValidateItineraries();
        simulation.RestoreTactics();
        simulation.RestoreSeaOrders();
        simulation.PrepareSeats(existingSeats);
        if (simulation.State.Atlas.Count == 0) simulation.ArchiveAtlas();
        return simulation;
    }

    public NationPolicy Policy(int nation) => _policies[nation];

    public void SetTax(int nation, float rate)
    {
        State.Nations[nation].Money.TradeTaxBase=null;
        State.Nations[nation].Tax = Math.Clamp(rate, 0, Policy(nation).Government.MaxTax);
    }

    private IEnumerator<byte>? _continuation;
    private long _deadline = long.MaxValue;
    // Only resume jobs that are already suspended. The renderer reads its
    // own submitted scene. The game must take back ownership before input
    // dispatch, an inspection of the world, or another call to AdvanceSlice.
    private bool _canOverlapDraw;
    private DrawSlice? _drawing;

    // Only the local presentation listener can discard an event before
    // handing back the world. A replay or a second subscriber is entitled
    // to the complete event stream, including other nations' activity.
    private Action<Notice>? _observerNotice;
    private Action<GameCue, Point, int>? _observerSound;

    internal void ObserveEvents(Action<Notice> log, Action<GameCue, Point, int> play)
    {
        void NoticeForViewer(Notice n)
        {
            if (n.Nation != ObservationNation) return;
            if (_drawing is { } draw) draw.DeliverNotice(log, n);
            else log(n);
        }
        void SoundForViewer(GameCue cue, Point at, int nation)
        {
            if (cue is GameCue.Archer or GameCue.Infantry) return;
            if (nation != ObservationNation &&
                (cue is GameCue.NewAge or GameCue.Discovery || VisibilityAt(ObservationNation, at) != Sight.Visible))
                return;
            if (_drawing is { } draw) draw.DeliverSound(play, cue, at, nation);
            else play(cue, at, nation);
        }
        _observerNotice = NoticeForViewer;
        _observerSound = SoundForViewer;
        Notified += _observerNotice;
        Sound += _observerSound;
    }

    internal DrawSlice? BeginDrawSlice(double milliseconds)
    {
        if (!_canOverlapDraw || !TickInProgress || _drawing != null) return null;
        var slice = new DrawSlice(this, milliseconds);
        _drawing = slice;
        if (ThreadPool.UnsafeQueueUserWorkItem(static work => work.Run(), slice, preferLocal: false))
            return slice;
        _drawing = null;
        return null;
    }

    // One short handoff per held frame. No queued backlog and no speculative
    // ticks. If the pool is busy when the draw finishes, cancel before the
    // worker takes ownership. Never touch scene objects on the worker.
    internal sealed class DrawSlice(Simulation world, double budget)
    {
        private readonly int _owner = Environment.CurrentManagedThreadId;
        private readonly long _start = System.Diagnostics.Stopwatch.GetTimestamp();
        private readonly object _gate = new();
        private bool _running;
        private Action? _callback;
        private System.Runtime.ExceptionServices.ExceptionDispatchInfo? _fault;
        private double _work;
        internal volatile bool Stop;

        // A subscriber can inspect live state (including fog of war). Suspend
        // the iterator at the call site until the owner has delivered the
        // event. A notification also ends this slice at the next checkpoint.
        internal void DeliverNotice(Action<Notice> log, Notice n) => Deliver(() => log(n));
        internal void DeliverSound(Action<GameCue, Point, int> play, GameCue cue, Point at, int nation) =>
            Deliver(() => play(cue, at, nation));

        private void Deliver(Action callback)
        {
            // An event handler may itself raise another event synchronously.
            if (Environment.CurrentManagedThreadId == _owner) { callback(); return; }
            lock (_gate)
            {
                Stop = true;
                _callback = callback;
                Monitor.Pulse(_gate);
                while (_callback != null) Monitor.Wait(_gate);
                _fault?.Throw();
            }
        }

        internal void Run()
        {
            lock (_gate)
            {
                if (Stop) return;
                _running = true;
            }
            var notice = world.Notified;
            var sound = world.Sound;
            var strike = world.Strike;
            long begin = System.Diagnostics.Stopwatch.GetTimestamp();
            try
            {
                double left = budget - System.Diagnostics.Stopwatch.GetElapsedTime(_start, begin).TotalMilliseconds;
                if (left <= 0 || Stop) return;
                if (notice != null && notice != world._observerNotice)
                    world.Notified = n => DeliverNotice(notice, n);
                if (sound != null && sound != world._observerSound)
                    world.Sound = (cue, at, owner) => DeliverSound(sound, cue, at, owner);
                if (strike != null) world.Strike = hit => Deliver(() => strike(hit));
                if (world.AdvanceSlice(left))
                    throw new InvalidOperationException("Only the owner may commit a simulation tick.");
                _work = System.Diagnostics.Stopwatch.GetElapsedTime(begin).TotalMilliseconds;
            }
            catch (Exception error)
            {
                _fault = System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error);
            }
            finally
            {
                world.Notified = notice;
                world.Sound = sound;
                world.Strike = strike;
                lock (_gate)
                {
                    _running = false;
                    Monitor.Pulse(_gate);
                }
            }
        }

        internal double Finish()
        {
            if (Environment.CurrentManagedThreadId != _owner || world._drawing != this)
                throw new InvalidOperationException("Draw ownership must return to its original caller once.");
            lock (_gate)
            {
                Stop = true;
                while (_running)
                {
                    if (_callback == null) { Monitor.Wait(_gate); continue; }
                    try { _callback(); }
                    catch (Exception error)
                    {
                        _fault = System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(error);
                    }
                    _callback = null;
                    Monitor.Pulse(_gate);
                }
                world._drawing = null;
            }
            _fault?.Throw();
            return _work;
        }
    }

    private bool SliceDue => _deadline != long.MaxValue &&
        (_drawing is { Stop: true } || System.Diagnostics.Stopwatch.GetTimestamp() >= _deadline);
    public bool TickInProgress => _continuation != null;

    public void Advance() => AdvanceSlice(double.PositiveInfinity);

    internal void WarmDailyJobs()
    {
        if (TickInProgress) throw new InvalidOperationException("Cannot rehearse an incomplete tick.");
        // Capture here so that a different world with a matching revision
        // number can never supply the live map with routes.
        var detached=CampaignSnapshot.CaptureForWrite(State).Value;
        var trial=RestoreWorld(Rules,detached,false);
        int day=trial.Day;
        // Retain valid arrival dates, scheduled jobs and the real tick order.
        while(trial.Day==day)trial.Advance();
        // National reviews now run after dawn, outside the loop above. Prime
        // only the active institutions on the disposable copy. In particular
        // keep the first large engagement free of cold cabinet and vote code.
        foreach (var n in trial.State.Nations) trial.ReviewSeat(n);
        _ = SeatDebates.Book.Count;
        // Remember daily requests even if the rehearsal changed the map.
        _dailyVisits.Clear();
        _dailyVisits.AddRange(trial._dailyVisits);
        _visitRevision=-1;

        // No decisions, bookings, or world objects cross this boundary.
        // The normal caches distinguish exact endpoints, nation and passage
        // grants. Flooded trips never enter them. A future revision in the
        // trial might mean something entirely different once play starts.
        if (!ReuseRoutes || !Navigation.ShareCorridors) return;
        Navigation.TakeTerrainSamples(trial.Navigation);
        int revision = State.RoadRevision;
        if (trial.State.RoadRevision != revision) return;
        if (trial._recentRouteRevision == revision && _recentRoutes.Count == 0)
        {
            foreach (var key in trial._routeOrder)
            {
                _recentRoutes.Add(key, trial._recentRoutes[key]);
                _routeOrder.Enqueue(key);
            }
            _recentRouteRevision = revision;
        }
        if (trial._localAccessRevision == revision && _localAccess.Count == 0)
        {
            foreach (var (key, value) in trial._localAccess) _localAccess.Add(key, value);
            _localAccessRevision = revision;
        }
        if (trial._catchmentRevision == revision && _catchmentCosts.Count == 0 && _pendingLinks == null)
        {
            foreach (var (key, value) in trial._catchmentCosts) _catchmentCosts.Add(key, value);
            _catchmentRevision = revision;
        }
    }

    // One owner, one in-flight tick. A deadline may suspend execution only
    // between jobs. It never changes their order, inputs or frequency.
    public bool AdvanceSlice(double milliseconds)
    {
        _deadline = double.IsPositiveInfinity(milliseconds) ? long.MaxValue :
            System.Diagnostics.Stopwatch.GetTimestamp() + (long)(milliseconds * System.Diagnostics.Stopwatch.Frequency / 1000);
        _continuation ??= AdvanceTick().GetEnumerator();
        try
        {
            ProfileTicks?.Resume();
            if (_continuation.MoveNext())
            {
                ProfileTicks?.Suspend();
                return false;
            }
        }
        catch
        {
            _continuation.Dispose();
            _continuation = null;
            throw;
        }
        _continuation.Dispose();
        _continuation = null;
        return true;
    }

    private IEnumerable<byte> AdvanceTick()
    {
        // Do not retain a snapshot across commands, loads or a failed tick.
        // Commands and imports can change IDs between updates. Within
        // a tick, only changes to people and construction affect the indices.
        if (_rosterNextId != State.NextId) _rosterNextId = -1;
        if (_deliveryNextId != State.NextId) _deliveryNextId = -1;
        _inTick = true;
        _inLocalTick = HasLocalInventories;
        // Keep a single owner across the suspended jobs. Even if a draw
        // reaches the last service or strategy job, the main thread must
        // finish finally, publish the tick and process player commands.
        _canOverlapDraw = true;
        try
        {
            foreach (var step in TickJobs()) yield return step;
            _canOverlapDraw = false;
            if (_drawing != null) yield return 0;
        }
        finally
        {
            _canOverlapDraw = false;
            _inCivilianWork = false;
            _recordVisits=false;
            _inLocalTick = _projectCarriersCurrent = false;
            _projectCarriers.Clear();
            _storageResearch.Clear();
            if (_rosterNextId >= 0) _rosterNextId = State.NextId;
            if (_deliveryNextId >= 0) _deliveryNextId = State.NextId;
            _reviewRosterCurrent = false;
            _inTick = false;
            FinishFoodReview();
            _tickWings.Clear();
            _tickTreaties = null;
            _tickOffers = null;
            _researchFactors.Clear();
        }
    }

    private IEnumerable<byte> TickJobs()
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
            if (SliceDue) { yield return 0; profile = System.Diagnostics.Stopwatch.GetTimestamp(); }
        }

        if (Day <= State.LastDay)
        {
            if(PrepareSettlementLinks() && ProfileTicks is not null)
                profile=ProfileTicks.Record(TickStage.SettlementPreparation,profile);
            if(SliceDue){yield return 0;profile=System.Diagnostics.Stopwatch.GetTimestamp();}
            if(PrepareVisits() && ProfileTicks is not null)
                profile=ProfileTicks.Record(TickStage.SettlementPreparation,profile);
            if(SliceDue){yield return 0;profile=System.Diagnostics.Stopwatch.GetTimestamp();}
        }
        if (Day > State.LastDay)
        {
            GrowWoodland();
            StartVisits();
            if (HasLocalInventories) RecountLocalStocks();
            ReviewWeather();
            if (ProfileTicks is not null) profile = ProfileTicks.Record(TickStage.Weather, profile);
            ReviewIndustrialAir();
            if (ProfileTicks is not null) profile = ProfileTicks.Record(TickStage.Air, profile);
            if (SliceDue) { yield return 0; profile = System.Diagnostics.Stopwatch.GetTimestamp(); }
            if (HasFood)
            {
                long start = System.Diagnostics.Stopwatch.GetTimestamp();
                foreach (var step in BeginFoodDay())
                {
                    ProfileTicks?.Detail("Food.Dawn",start);
                    ProfileTicks?.Record(TickStage.DailyEconomy,profile);
                    yield return step;
                    profile = start = System.Diagnostics.Stopwatch.GetTimestamp();
                }
                ProfileTicks?.Detail("Food.Dawn",start);
            }
            foreach (var step in CloseAccounts())
            {
                ProfileTicks?.Record(TickStage.DailyEconomy,profile);
                yield return step;
                profile = System.Diagnostics.Stopwatch.GetTimestamp();
            }
            if (HasFood)
            {
                long start = System.Diagnostics.Stopwatch.GetTimestamp();
                foreach (var step in EndFoodDay())
                {
                    ProfileTicks?.Detail("Food.Dusk",start);
                    ProfileTicks?.Record(TickStage.DailyEconomy,profile);
                    yield return step;
                    profile = start = System.Diagnostics.Stopwatch.GetTimestamp();
                }
                ProfileTicks?.Detail("Food.Dusk",start);
            }
            if (ProfileTicks is not null) profile = ProfileTicks.Record(TickStage.DailyEconomy, profile);
            if (SliceDue) { yield return 0; profile = System.Diagnostics.Stopwatch.GetTimestamp(); }
            // Keep collecting actual local requests through research, refits
            // and AI. The tick's finally block closes the recording window.
            foreach (var step in ReviewSettlements())
            {
                ProfileTicks?.Record(TickStage.SettlementLinks, profile);
                yield return step;
                profile = System.Diagnostics.Stopwatch.GetTimestamp();
            }
            if (ProfileTicks is not null) profile = ProfileTicks.Record(TickStage.SettlementLinks, profile);
            if (SliceDue) { yield return 0; profile = System.Diagnostics.Stopwatch.GetTimestamp(); }
            ReviewOccupations();
            ReviewEvacuations();
            ReviewHomecomings();
            ReviewDisplacedSeats();
            ReviewLabourDisputes();
            if (ProfileTicks is not null) profile = ProfileTicks.Record(TickStage.Labour, profile);
            if (SliceDue) { yield return 0; profile = System.Diagnostics.Stopwatch.GetTimestamp(); }
            ReviewRegionalMovements();
            if (SliceDue)
            {
                ProfileTicks?.Record(TickStage.LocalPolitics, profile);
                yield return 0;
                profile = System.Diagnostics.Stopwatch.GetTimestamp();
            }
            ReviewCommunities();
            if (ProfileTicks is not null) profile = ProfileTicks.Record(TickStage.LocalPolitics, profile);
            if (SliceDue) { yield return 0; profile = System.Diagnostics.Stopwatch.GetTimestamp(); }
            foreach (var step in CountPolicyPopulation())
            {
                ProfileTicks?.Record(TickStage.LocalPolitics,profile);
                yield return step;
                profile=System.Diagnostics.Stopwatch.GetTimestamp();
            }
            if (ProfileTicks is not null) profile = ProfileTicks.Record(TickStage.LocalPolitics, profile);
            if (SliceDue) { yield return 0; profile = System.Diagnostics.Stopwatch.GetTimestamp(); }
            foreach (var step in TreatyReviewSteps())
            {
                ProfileTicks?.Record(TickStage.Treaties, profile);
                yield return step;
                profile = System.Diagnostics.Stopwatch.GetTimestamp();
            }
            if (SliceDue)
            {
                ProfileTicks?.Record(TickStage.Treaties,profile);
                yield return 0;
                profile=System.Diagnostics.Stopwatch.GetTimestamp();
            }
            ReviewOrganisations();
            if (ProfileTicks is not null) profile = ProfileTicks.Record(TickStage.Treaties, profile);
            if (SliceDue) { yield return 0; profile = System.Diagnostics.Stopwatch.GetTimestamp(); }
            ReviewCouncil();
            ReviewServiceTerms();
            if (ProfileTicks is not null) profile = ProfileTicks.Record(TickStage.Council, profile);
            ReviewVictory();
            _policyPopulation = null;
            if (ProfileTicks is not null) profile = ProfileTicks.Record(TickStage.Victory, profile);
            if (SliceDue) { yield return 0; profile = System.Diagnostics.Stopwatch.GetTimestamp(); }
            ReviewCampaignViability();
            if ((Day - 1) % AtlasIntervalDays == 0)
                foreach (var step in ArchiveAtlasSteps())
                {
                    ProfileTicks?.Record(TickStage.DailyHistory, profile);
                    yield return step;
                    profile = System.Diagnostics.Stopwatch.GetTimestamp();
                }
            if (ProfileTicks is not null) profile = ProfileTicks.Record(TickStage.DailyHistory, profile);
            // A survey can use the rest of this draw without an extra handoff.
            if (SliceDue) { yield return 0; profile = System.Diagnostics.Stopwatch.GetTimestamp(); }
        }

        bool combat = Tick % Math.Max(1, Rules.TickRate / 2) == 0;
        if (combat)
        {
            RefreshPeople();
            if (_recon != null)
            {
                foreach (var step in SurveySteps())
                {
                    ProfileTicks?.Record(TickStage.Visibility, profile);
                    yield return step;
                    profile = System.Diagnostics.Stopwatch.GetTimestamp();
                }
            }
            if (ProfileTicks is not null) profile = ProfileTicks.Record(TickStage.Visibility, profile);
            if (SliceDue) { yield return 0; profile = System.Diagnostics.Stopwatch.GetTimestamp(); }
            foreach (var step in ReviewBattlefield())
            {
                ProfileTicks?.Detail("Combat.Formations",profile);
                ProfileTicks?.Record(TickStage.Combat,profile);
                yield return step;
                profile = System.Diagnostics.Stopwatch.GetTimestamp();
            }
            ProfileTicks?.Detail("Combat.Formations",profile);
            // A volley can generate many ordered scene callbacks. Resolve
            // strikes on the main thread instead of bouncing between owners.
            _canOverlapDraw = false;
            if (_drawing != null)
            {
                ProfileTicks?.Record(TickStage.Combat,profile);
                yield return 0;
                profile = System.Diagnostics.Stopwatch.GetTimestamp();
            }
            long strikes = System.Diagnostics.Stopwatch.GetTimestamp();
            foreach (var step in CombatSteps())
            {
                ProfileTicks?.Detail("Combat.Strikes",strikes);
                ProfileTicks?.Record(TickStage.Combat,profile);
                yield return step;
                profile = strikes = System.Diagnostics.Stopwatch.GetTimestamp();
            }
            ProfileTicks?.Detail("Combat.Strikes",strikes);
            _canOverlapDraw = true;
            if (ProfileTicks is not null) profile = ProfileTicks.Record(TickStage.Combat, profile);
            if (SliceDue) { yield return 0; profile = System.Diagnostics.Stopwatch.GetTimestamp(); }
        }
        if(!combat && FieldArmy.Missiles.Count!=0)
        {
            _canOverlapDraw = false;
            if (_drawing != null) { yield return 0; profile = System.Diagnostics.Stopwatch.GetTimestamp(); }
            foreach(var step in LandMissiles(refreshOnImpact:true))
            {
                ProfileTicks?.Record(TickStage.Combat,profile);
                yield return step;
                profile=System.Diagnostics.Stopwatch.GetTimestamp();
            }
            _canOverlapDraw = true;
        }
        int batch = Math.Min(4, Rules.TickRate);
        foreach (var step in MoveTravelers(batch))
        {
            ProfileTicks?.Record(TickStage.Movement,profile);
            yield return step;
            profile = System.Diagnostics.Stopwatch.GetTimestamp();
        }
        if (HasFood)
        {
            long foodStart=ProfileTicks==null?0:System.Diagnostics.Stopwatch.GetTimestamp();
            foreach(var step in FoodSteps())
            {
                ProfileTicks?.Detail("Food.Tick",foodStart);
                ProfileTicks?.Record(TickStage.Movement,profile);
                yield return step;
                profile=foodStart=System.Diagnostics.Stopwatch.GetTimestamp();
            }
            ProfileTicks?.Detail("Food.Tick",foodStart);
        }
        if (SliceDue) { yield return 0; profile = System.Diagnostics.Stopwatch.GetTimestamp(); }
        AdvanceVessels(combat);
        if(HasAges){AirTraffic();AdvanceArmour();SurfaceTraffic();}
        if (ProfileTicks is not null) profile = ProfileTicks.Record(TickStage.Movement, profile);
        if (SliceDue) { yield return 0; profile = System.Diagnostics.Stopwatch.GetTimestamp(); }
        // The traffic pass collected IDs before vessel movement. Read live
        // embarkation and health now, including passengers who just landed.
        _inCivilianWork = true;
        int completed = 0;
        foreach (var citizen in _civilianSlice)
        {
            if (++completed % 16 == 0 && SliceDue)
            {
                ProfileTicks?.Record(TickStage.CivilianWork,profile);
                yield return 0;
                profile = System.Diagnostics.Stopwatch.GetTimestamp();
            }
            if (citizen.Health > 0 && citizen.Embarked == 0 && citizen.Unit is null && !citizen.Reserved)
                Civilian(citizen, Step * batch);
        }
        _inCivilianWork = false;
        if (ProfileTicks is not null) profile = ProfileTicks.Record(TickStage.CivilianWork, profile);
        if (SliceDue) { yield return 0; profile = System.Diagnostics.Stopwatch.GetTimestamp(); }

        if (second)
        {
            long service = profile;
            ResolveMonumentRaces();
            foreach (var step in CasualtySteps())
            {
                ProfileTicks?.Detail("Services.Training and casualties", service);
                ProfileTicks?.Record(TickStage.Services, profile);
                yield return step;
                profile = service = System.Diagnostics.Stopwatch.GetTimestamp();
            }
            if (SliceDue)
            {
                ProfileTicks?.Detail("Services.Training and casualties", service);
                ProfileTicks?.Record(TickStage.Services, profile);
                yield return 0;
                profile = service = System.Diagnostics.Stopwatch.GetTimestamp();
            }
            CloseBattles();
            if (Tick % (Rules.TickRate * 4) != 0) ReviewBeachCasualties();
            AdvanceTraining();
            if (ProfileTicks is not null) service = ProfileTicks.Detail("Services.Training and casualties", service);
            if (SliceDue)
            {
                ProfileTicks?.Record(TickStage.Services,profile);
                yield return 0;
                profile=service=System.Diagnostics.Stopwatch.GetTimestamp();
            }
            foreach (var step in ReviewDepotSupply())
            {
                ProfileTicks?.Detail("Services.Depot resupply", service);
                ProfileTicks?.Record(TickStage.Services, profile);
                yield return 0;
                profile = service = System.Diagnostics.Stopwatch.GetTimestamp();
            }
            if (ProfileTicks is not null) service = ProfileTicks.Detail("Services.Depot resupply", service);
            if (SliceDue)
            {
                ProfileTicks?.Record(TickStage.Services, profile);
                yield return 0;
                profile = service = System.Diagnostics.Stopwatch.GetTimestamp();
            }
            foreach (var soldier in MovementRoster())
            {
                if (soldier.DeploymentRally is not Point rally || soldier.Unit is null || soldier.Embarked != 0 ||
                    soldier.Moving || soldier.Activity == Activity.Fighting || Time < soldier.NextAction) continue;
                DeployRecruit(soldier, rally);
            }
            ReceiveWaitingHarvest();
            if (_warehouseService && HasLocalInventories && Tick % (2 * Rules.TickRate) == 0)
                ReviewStorage();
            if (ProfileTicks is not null) service = ProfileTicks.Detail("Services.Rallies and harvests", service);
            foreach (var step in ResearchSteps())
            {
                ProfileTicks?.Detail("Services.Research",service);
                ProfileTicks?.Record(TickStage.Services,profile);
                yield return step;
                profile = service = System.Diagnostics.Stopwatch.GetTimestamp();
            }
            if (ProfileTicks is not null) service = ProfileTicks.Detail("Services.Research", service);
            if (SliceDue)
            {
                ProfileTicks?.Record(TickStage.Services, profile);
                yield return 0;
                profile = service = System.Diagnostics.Stopwatch.GetTimestamp();
            }
            AdvanceShipyards();
            AdvanceIntelligenceMissions();
            if (ProfileTicks is not null) service = ProfileTicks.Detail("Services.Ships and missions", service);
            AdvanceFactories();
            StaffMarkets();
            if (ProfileTicks is not null) service = ProfileTicks.Detail("Services.Factories and markets", service);
            DispatchTrains();
            if (ProfileTicks is not null) service = ProfileTicks.Detail("Services.Trains", service);
            if (SliceDue)
            {
                ProfileTicks?.Record(TickStage.Services,profile);
                yield return 0;
                profile=service=System.Diagnostics.Stopwatch.GetTimestamp();
            }
            ReviewLeadership();
            if (ProfileTicks is not null) ProfileTicks.Detail("Services.Leadership", service);
            if (ProfileTicks is not null) profile = ProfileTicks.Record(TickStage.Services, profile);
            if (SliceDue) { yield return 0; profile = System.Diagnostics.Stopwatch.GetTimestamp(); }
            ReviewCompanies();
            if (State.Companies.Count > 0) ReviewReinforcements();
            if (SliceDue)
            {
                ProfileTicks?.Record(TickStage.CompanyOrders,profile);
                yield return 0;
                profile=System.Diagnostics.Stopwatch.GetTimestamp();
            }
            if (State.Companies.Count > 0) ReviewCompanySupply();
            PruneControlGroups();
            if (ProfileTicks is not null) profile = ProfileTicks.Record(TickStage.CompanyOrders, profile);
        }
        if (Tick % (Rules.TickRate * 4) == 0)
        {
            // Every fourth second can coincide with a day change. Do not
            // stack a complete border refresh onto an exhausted service slice.
            if (SliceDue) { yield return 0; profile = System.Diagnostics.Stopwatch.GetTimestamp(); }
            Borders.Update();
            if (ProfileTicks is not null) profile = ProfileTicks.Record(TickStage.Borders, profile);
            if (SliceDue) { yield return 0; profile = System.Diagnostics.Stopwatch.GetTimestamp(); }
            foreach (var step in DevelopNations())
            {
                ProfileTicks?.Record(TickStage.Strategy,profile);
                yield return step;
                profile = System.Diagnostics.Stopwatch.GetTimestamp();
            }
            if (ProfileTicks is not null) profile = ProfileTicks.Record(TickStage.Strategy, profile);
        }
        AdvanceTrains();
        ProfileTicks?.Record(TickStage.Rail, profile);
        // Distribute national business around the day, away from the dawn batch.
        int period = Math.Max(1, (int)(Rules.TickRate * Rules.SecondsPerDay));
        int slot = (int)((Tick + period - Math.Min(period - 1, 3)) % period);
        for (int i = slot; i < State.Nations.Count; i += period)
        {
            long start = ProfileTicks is null ? 0 : System.Diagnostics.Stopwatch.GetTimestamp();
            foreach(var step in SeatReviewSteps(State.Nations[i]))
            {
                ProfileTicks?.Detail("Politics.National",start);
                yield return step;
                start=System.Diagnostics.Stopwatch.GetTimestamp();
            }
            ProfileTicks?.Detail("Politics.National", start);
            if (SliceDue) yield return 0;
        }
    }

    public float Storage(int nation, Resource resource) => resource == Resource.Gold ? float.PositiveInfinity :
        HasLocalInventories || _storage[nation] == 0 && resource is Resource.Wood or Resource.Stone or Resource.Iron
            ? NationalStorage(nation, resource) :
        (_storage[nation] + (resource == Resource.Food ? _foodStorage[nation] : 0)) * Policy(nation).Factor(NationEffect.Storage) *
        ResearchFactor(nation, NationEffect.Storage);
    private float NationalStorage(int nation, Resource resource)
    {
        // A capacity query can run inside a site traversal. Reuse a current
        // list without regrouping it, and preserve Sum(float)'s double sum.
        if (!_inTick || _deliveryNextId < 0 || _workSites.Count != State.Buildings.Count ||
            (uint)nation >= _ownedSites.Count)
            return State.Buildings.Values.Where(b => b.Nation == nation).Sum(b => DepotCapacity(b, resource));
        double total = 0;
        foreach (var site in _ownedSites[nation]) total += DepotCapacity(site,resource);
        return (float)total;
    }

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
    public int Capacity(Building building)
    {
        int beds = (building.HousingCapacity ?? Rules.Buildings[building.Kind].Housing) +
            (LevelOf(building)?.Beds ?? 0) + ExtraBeds(building);
        if (building.Design is not { Habitat: true } habitat) return beds;
        if (habitat.HabitatUntil > Day) return beds + 4;
        // An expired module protects up to four current occupants.
        int occupied = 0;
        foreach (var person in State.Citizens.Values)
            if (person.Home == building.Id && person.Health > 0 && ++occupied == 4) break;
        return beds + occupied;
    }

    // Policy reviews and food processing run in separate, short census
    // windows. Never carry a head count across a birth, death or transfer.
    private int[]? _policyPopulation;
    private int[] _foodPopulation = [];
    // Keep live people in citizen order. A health, trade or research
    // change is not a citizenship change. Transfers explicitly invalidate
    // these buckets. The movement roster handles births and departures.
    private bool _inStudyReview, _reviewRosterCurrent;
    private readonly List<List<Citizen>> _reviewRosters=[];
    private List<Citizen> ReviewRoster(int nation, bool national = false)
    {
        if(!(_inStudyReview || _inFoodReview || national && _inTick) ||
            (uint)nation>=State.Nations.Count)return MovementRoster();
        var people = MovementRoster();
        if(!_reviewRosterCurrent || _reviewRosters.Count<State.Nations.Count)
        {
            foreach(var roster in _reviewRosters)roster.Clear();
            while(_reviewRosters.Count<State.Nations.Count)_reviewRosters.Add([]);
            foreach(var c in people)_reviewRosters[c.Nation].Add(c);
            _reviewRosterCurrent=true;
        }
        return _reviewRosters[nation];
    }

    private IEnumerable<Building> ReviewSites(int nation) =>
        _inTick && (uint)nation<State.Nations.Count ? NationalSites(nation) : State.Buildings.Values;

    private bool _inFoodReview;

    private void FinishFoodReview()
    {
        _policyPopulation = null;
        _inFoodReview = false;
        if (!_inTick) _reviewRosterCurrent=false;
    }

    private IEnumerable<byte> CountPolicyPopulation()
    {
        // Census and population share one traversal. Finish both before
        // treaties can query them, yielding only at safe roster boundaries.
        int remaining = 256;
        var counts = new int[State.Nations.Count];
        foreach (var n in State.Nations) n.Seat.Census.Begin();
        foreach (var person in MovementRoster())
        {
            if (--remaining == 0)
            {
                remaining = 256;
                if (SliceDue) yield return 0;
            }
            if (person.Health <= 0) continue;
            counts[person.Nation]++;
            if (person.Adult) State.Nations[person.Nation].Seat.Census.Add(person, Interest(person));
        }
        _policyPopulation = counts;
    }

    private int CountLiving(int nation)
    {
        int count=0;
        foreach(var person in ReviewRoster(nation, national:true))
            if(person.Nation==nation && person.Health>0) count++;
        return count;
    }

    public int Population(int nation)
    {
        if (_inFoodReview && _policyPopulation == null)
        {
            if (_foodPopulation.Length != State.Nations.Count) _foodPopulation = new int[State.Nations.Count];
            else Array.Clear(_foodPopulation);
            foreach (var c in MovementRoster())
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
        _fieldStandards.Clear();
        foreach (var citizen in MovementRoster())
            if (citizen.Health > 0 && citizen.Embarked == 0)
            {
                _people.Add(citizen.Position, citizen);
                if(citizen.Unit==UnitKind.FlagBearer)_fieldStandards.Add(citizen.Position,citizen);
            }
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
        // An explicit refresh after a command or import can follow a
        // same-size ownership change without allocating a new object ID.
        if (!_inTick) _deliveryNextId = _rosterNextId = -1;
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
        foreach (var citizen in MovementRoster())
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
        _rosterNextId = -1;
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
