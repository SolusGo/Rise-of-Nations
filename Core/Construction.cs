namespace Sovereign.Core;

public sealed partial class Simulation
{
    public string? PlacementProblem(int nation, BuildingKind kind, Point p, bool checkFunds = true) =>
        PlacementProblem(nation, kind, p, checkFunds, overseas: false);

    private string? PlacementProblem(int nation, BuildingKind kind, Point p, bool checkFunds, bool overseas, bool planning = false)
    {
        if(!Rules.Buildings.ContainsKey(kind))return "Unavailable in this campaign";
        if(BuildLock(nation,kind) is {} block)return block;
        return SiteProblem(nation, kind, p, checkFunds, overseas, planning);
    }

    // Plan checks the design once before searching the spiral. Each point
    // still needs its own collision, terrain, access and territory checks.
    private string? SiteProblem(int nation, BuildingKind kind, Point p, bool checkFunds, bool overseas, bool planning)
    {
        var replacing = ReplacementWall(nation, kind, p);
        if (replacing?.Improvement != null) return "Finish or cancel the wall work before replacing it";
        if (replacing is not null) p = replacing.Position;
        var rule = Rules.Buildings[kind];
        if (HasFood && Food.Reserves.Count != 0 && ReservedForOtherUse(nation, kind, p, rule.Radius))
            return "Reserved land. Change the designation in Agriculture first.";
        // Most late-game search points are already occupied. The planner
        // needs a yes/no answer. Keep normal feedback order for player previews.
        if (planning && FootprintProblem(kind, p, rule.Radius, replacing) is { } occupied) return occupied;
        if (MonumentProblem(nation, kind, p) is string monumentProblem) return monumentProblem;
        if (kind == BuildingKind.FreightStation && !HasLocalInventories) return "Rail freight needs local inventories";
        if (rule.Technology is string technology && !State.Nations[nation].Research.Completed.Contains(technology))
            return $"Requires {Rules.Technologies[technology].Name}";
        if (IsPort(kind) && Berth(p) is null)
            return "Choose firm coastal ground close to navigable water";
        if (checkFunds && (HasLocalInventories ? State.Nations[nation].Amount(Resource.Gold) < rule.Cost.GetValueOrDefault(Resource.Gold) :
            !State.Nations[nation].CanAfford(rule.Cost)))
            return "Insufficient materials";
        if (HasReconnaissance && VisibilityAt(nation, p) != Sight.Visible)
            return "Scout the ground before placing construction";
        if (GroundProblem(kind, p, rule.Radius) is string unstable) return unstable;

        int owner = Borders.OwnerAt(p);
        if (owner >= 0 && owner != nation)
            return "Claimed by a rival nation";
        if (!overseas && !NearSettlement(nation, p))
            return "Build closer to a completed settlement";
        if (kind is BuildingKind.Farm or BuildingKind.Pasture && Terrain.Fertility(p) < 0.31f)
            return "Farms require fertile ground";
        if (kind == BuildingKind.LumberCamp && !HasAges && TimberIn(p, LoggingRange) is { Trees: 0, Saplings: 0 })
            return "Choose a site within 22 m of trees or plant a grove first";
        if (rule.Deposit is DepositKind deposit && kind != BuildingKind.LumberCamp && !(HasAges && kind == BuildingKind.Quarry) && !Terrain.NearDeposit(p, deposit))
            return $"Build near a {deposit.ToString().ToLowerInvariant()} deposit";
        if (!planning && FootprintProblem(kind, p, rule.Radius, replacing) is { } conflict) return conflict;
        return AccessProblem(kind, p, nation);
    }

    private bool NearSettlement(int nation, Point p)
    {
        foreach (var cell in _sites.NearbyCells(p, 82))
        foreach (var site in cell)
            if (site.Nation == nation && site.Complete && site.Health > 0 && site.Kind != BuildingKind.Road &&
                site.Position.DistanceTo(p) < MathF.Max(26, Rules.Buildings[site.Kind].Influence + 15)) return true;
        return false;
    }

    private string? FootprintProblem(BuildingKind kind, Point p, float radius, Building? replacing)
    {
        foreach (var cell in _sites.NearbyCells(p, 18))
        foreach (var site in cell)
        {
            if (site.Health <= 0 || site.Id == replacing?.Id)
                continue;
            var other = site.Kind;
            bool road = kind == BuildingKind.Road || other == BuildingKind.Road;
            bool rampart = IsRampart(kind) || IsRampart(other);
            float distance = (site.Position - p).LengthSquared;
            float gap = kind == BuildingKind.Road && other == BuildingKind.Road ? 1.05f :
                IsRampart(kind) && IsRampart(other) ? 1.18f :
                rampart && CanJoinWall(kind) && CanJoinWall(other) ? WallSpacing - .12f :
                radius + Rules.Buildings[other].Radius + .55f;
            if (distance < gap * gap && (!road || rampart || kind == other))
                return "This footprint overlaps construction";
            if (rampart || road && kind == other || distance > (gap + 4) * (gap + 4)) continue;
            if (!StreetFits(kind, p, other, site.Position))
                return road ? "Move the road clear of the building" : "Leave room for a road between buildings";
        }
        return null;
    }

    private readonly Dictionary<(Point, float), string?> _housingGround = [];

    private string? GroundProblem(BuildingKind kind, Point p, float radius)
    {
        // Only immutable geometry is cached. Access, money, visibility, neighbours and claims stay live.
        if (kind == BuildingKind.House && _housingGround.TryGetValue((p, radius), out var cached)) return cached;
        float height = Terrain.Height(p);
        string? reason = null;
        if (!Terrain.Walkable(p) || height < .7f || Terrain.Slope(p) > (kind == BuildingKind.Road ? .74f : .47f))
            reason = "Choose stable ground above water";
        for (int i = 0; reason is null && i < 6; i++)
        {
            var edge = p + Point.Polar(i * MathF.Tau / 6, radius);
            if (!Terrain.Walkable(edge) || MathF.Abs(Terrain.Height(edge) - height) > radius * .65f)
                reason = "The footprint crosses water or steep ground";
        }
        if (kind == BuildingKind.House)
        {
            if (_housingGround.Count >= 8192) _housingGround.Clear();
            _housingGround[(p, radius)] = reason;
        }
        return reason;
    }

    public bool Place(int nation, BuildingKind kind, Point p, out string reason, bool autonomous = false)
    {
        var replacing = ReplacementWall(nation, kind, p);
        if (replacing is not null) p = replacing.Position;
        reason = PlacementProblem(nation, kind, p) ?? "";
        if (reason.Length > 0)
            return false;
        if (!CanReachConstruction(nation, kind, p))
        {
            reason = "No worker route from your settlement";
            return false;
        }
        foreach (var (resource, amount) in Rules.Buildings[kind].Cost)
            if (!HasLocalInventories || resource == Resource.Gold) State.Nations[nation].Spend(resource, amount);
        var site = replacing ?? AddBuilding(nation, kind, p, 0);
        if (replacing is not null)
        {
            if (site.Complete) State.RoadRevision++;
            else if (!HasLocalInventories)
                foreach (var (resource, amount) in Rules.Buildings[site.Kind].Cost)
                    RestoreMaterials(nation, resource, amount * (1 - site.Progress), BuildingEntrance(site));
            // Delivered stone and outstanding trips to a foundation keep the
            // same destination. Both conversions use more stone than a wall.
            site.Kind = kind;
            site.Progress = 0;
            site.Level = 1;
            site.Health = MaxStructureHealth(site);
        }
        site.AutoStaffConstruction = autonomous || State.Nations[nation].Computer;
        // Direct placement at a lost wonder has the same claim as the ruin inspector.
        if (WorldWonder(kind) && State.UniqueMonuments.TryGetValue(kind, out int original) &&
            State.Ruins.TryGetValue(original, out var ruin) && ruin.Position == site.Position)
        {
            site.Architecture = ruin.Architecture;
            if (ruin.Heritage is { } heritage) site.Design = heritage.Restore();
            State.Ruins[original] = ruin with { RestoredBy = site.Id };
        }
        if (autonomous)
            Tell(nation, kind==BuildingKind.House?"Residents started a new home.":$"Food programme · {Rules.Buildings[kind].Name} started.");
        if (kind is BuildingKind.Gate or BuildingKind.Watchtower && CanAutoStaff(site))
            DispatchIdleBuilders(State.Nations[nation], projects: [site]);
        return true;
    }

    public void StaffRoute(int nation, IEnumerable<Building> segments)
    {
        if (State.Nations[nation].StaffManualConstruction || State.Nations[nation].Administration.Towns.Count != 0)
            DispatchIdleBuilders(State.Nations[nation], projects: segments);
    }

    public bool Cancel(int nation, int id)
    {
        if (!State.Buildings.TryGetValue(id, out var site) || site.Nation != nation || !NeedsConstruction(site))
            return false;
        if (site.Improvement is BuildingImprovement project)
        {
            foreach (var (resource, cost) in project.Cost)
                RestoreMaterials(nation, resource, cost * (1 - project.Progress), BuildingEntrance(site));
            site.Improvement = null;
            foreach (var worker in State.Citizens.Values.Where(p => p.Workplace == site.Id && p.WorkOrder == WorkerOrder.Build))
                Release(worker);
            RefreshAssignments();
            return true;
        }
        return CancelFoundations(nation, [id]) == 1;
    }

    public int CancelFoundations(int nation, IEnumerable<int> ids)
    {
        // Recheck ownership and progress when the player confirms. A finished
        // building or its upgrade must never be removed by a site selection.
        var sites = ids.Distinct().Order().Select(State.Buildings.GetValueOrDefault)
            .OfType<Building>().Where(b => b.Nation == nation && b.Health > 0 && !b.Complete && b.Improvement == null).ToArray();
        if (sites.Length == 0) return 0;
        foreach (var site in sites)
        {
            foreach (var (resource, cost) in Rules.Buildings[site.Kind].Cost)
                RestoreMaterials(nation, resource, HasLocalInventories && resource != Resource.Gold ? ConstructionMaterials(site, resource) :
                    cost * (1 - site.Progress), BuildingEntrance(site));
            site.Health = 0;
        }
        RemoveStructures(sites, demolished: false, cancelled: true);
        return sites.Length;
    }

    public bool CanAutoStaff(Building building) =>
        !building.BlockAutomaticCrew && !State.Nations[building.Nation].Administration.Paused && (building.AutoStaffConstruction && building.Improvement?.Kind != ImprovementKind.Upgrade
            ? HasFood && building.Kind is BuildingKind.Farm or BuildingKind.Farmhouse or BuildingKind.Pasture or BuildingKind.Granary or BuildingKind.GatheringCamp or BuildingKind.HuntingCamp
                ? FoodPlan(building.Nation) is { Automation:true, Build:true } : State.Nations[building.Nation].ConstructionAutomation
            : StaffingOverride(State.Nations[building.Nation], building)?.ManualSites ??
                (State.Nations[building.Nation].StaffManualConstruction ||
                 building.OnCompletion?.StaffSite==true));

    public void SetConstructionAutomation(int nation, bool enabled)
    {
        State.Nations[nation].ConstructionAutomation = enabled;
        if (enabled)
            return;
        ReleaseIneligibleConstructionCrews(nation);
    }

    private void ReleaseIneligibleConstructionCrews(int nation)
    {
        foreach (var worker in State.Citizens.Values)
            if (worker.Nation == nation && State.Buildings.TryGetValue(worker.Workplace, out var site) &&
                (worker.AutomaticUpgrade || worker.WorkOrder == WorkerOrder.Automatic && !site.Complete) && !CanAutoStaff(site))
                Release(worker);
        RefreshAssignments();
    }

    public void SetManualConstructionStaffing(int nation, bool enabled)
    {
        State.Nations[nation].StaffManualConstruction = enabled;
        if (!enabled) ReleaseIneligibleConstructionCrews(nation);
        else DispatchIdleBuilders(State.Nations[nation]);
    }

    // Auto work shares the existing saved construction policy. It may fill
    // vacancies on placed foundations and paid upgrades. It never orders either.
    private bool ReadyToBuild(Citizen c) =>
        c.WorkOrder == WorkerOrder.Automatic && c.Wild==null && c.Workplace == 0 && c.Cargo <= 0 &&
        (!c.Moving || c.WorkerRallySite != 0) && c.Activity == Activity.Idle && c.PendingTasks is not { Count: > 0 } &&
        c.Supply is null && c.Resupply is null && c.Freight is null && c.Court is null &&
        c.Migration is null && c.IslandCamp == 0 && c.AgentMission == 0 && c.RescuedFrom == 0 &&
        c.StrikeUntilDay <= Day;

    public int ConstructionCrewLimit(Building site) =>
        site.Complete ? Rules.Buildings[site.Kind].Builders : StaffingLimit(site);

    private bool AutoBuildOpening(Building site) =>
        (site.Complete ? site.Improvement?.Kind == ImprovementKind.Upgrade : !site.AutoStaffConstruction) &&
        CanAutoStaff(site) && Builders(site) < ConstructionCrewLimit(site);

    // Dispatch on click and retry waiting projects during the normal job review.
    private void DispatchIdleBuilders(Nation owner, int onlySite = 0, WorkforceReview.Roster? roster = null,
        IEnumerable<Building>? projects = null)
    {
        var admin = owner.Administration;
        if (owner.Computer || admin.Paused) return;
        IEnumerable<Citizen> people = roster is null ? IdleWorkers(owner.Id) : roster.People;
        var ready = people.Where(c => ReadyToBuild(c) && CanOrder(c, owner.Id)).ToList();
        if (ready.Count <= admin.FreeWorkers) return;
        if (roster is null) RefreshAssignments();
        IEnumerable<Building> candidates = projects ?? (roster is null ? State.Buildings.Values : roster.Sites);
        var sites = candidates.Where(b => b.Nation == owner.Id && b.Health > 0 &&
                (onlySite == 0 || b.Id == onlySite) && AutoBuildOpening(b))
            .OrderByDescending(b => admin.EmergencyFood && owner.MealCoverage < .99f && FoodWork(b))
            .ThenByDescending(b => Workers(b.Id) < b.MinimumWorkers)
            .ThenByDescending(b => admin.Priorities.GetValueOrDefault(b.Kind))
            .ThenByDescending(b => b.Priority).ThenBy(b => b.Id);
        foreach (var site in sites)
        {
            int slots = ConstructionCrewLimit(site) - Builders(site);
            if (ready.Count <= admin.FreeWorkers) break;
            foreach (var worker in ready.Where(c => SameShore(c.Position,site.Position))
                .OrderBy(c => (c.Position-site.Position).LengthSquared).ThenBy(c => c.Id).ToArray())
            {
                if (slots <= 0 || ready.Count <= admin.FreeWorkers) break;
                if (site.Complete)
                {
                    // An open site keeps its normal staff. Builders use the separate
                    // improvement crew and return to automation on completion.
                    if (!SendBuilder(worker, site)) continue;
                    worker.AutomaticUpgrade = true;
                }
                else Assign(worker, site);
                slots--;
                ready.Remove(worker);
            }
        }
    }

    public void TogglePriority(int nation, int site)
    {
        if (State.Buildings.TryGetValue(site, out var building) && building.Nation == nation && NeedsConstruction(building))
        {
            building.Priority = building.Priority == 0 ? 1 : 0;
            if (building.Complete || !CanAutoStaff(building))
                return;
            foreach (var citizen in State.Citizens.Values)
                if (citizen.Nation == nation && citizen.WorkOrder == WorkerOrder.Automatic &&
                    State.Buildings.TryGetValue(citizen.Workplace, out var assigned) &&
                    !assigned.Complete && assigned.Priority < building.Priority)
                    Release(citizen);
        }
    }

    public string Occupation(Citizen c)
    {
        if (c.Embarked != 0) return State.Trains.ContainsKey(c.Embarked) ? "Rail passenger" : "At sea";
        if (c.Unit is UnitKind unit) return UnitName(unit);
        if (c.Reserved) return "Recruit";
        if (c.Migration is not null) return "Relocating resident";
        if (!c.Adult) return "Child";
        if (c.Age >= Rules.RetirementAge) return "Retired";
        if (c.WorkOrder == WorkerOrder.Workplace && c.ManualGround > 0 && WorkGround(c) is { } zone)
            return GroundProfession(zone.Role);
        if (c.WorkOrder == WorkerOrder.Workplace && State.Buildings.TryGetValue(c.Workplace, out var job))
            return WorkplaceRole(job);
        if (c.GatherTarget is GatherSource source) return GatheringTrade(source, State.Buildings.GetValueOrDefault(source.Farm));
        if (c.Freight is not null) return "Freight carrier";
        if (c.Resupply is not null) return "Company supply carrier";
        if (c.Court is { } court) return court.Returning ? "Returning from exile" :
            court.Arrived ? "Governing in exile" : "Travelling to refuge";
        if (c.WarehousePost != 0) return "Warehouse hauler";
        if (c.WorkOrder == WorkerOrder.Hold) return "Directed worker";
        if (!State.Buildings.TryGetValue(c.Workplace, out var site)) return "Unemployed";
        if (!site.Complete || c.WorkOrder == WorkerOrder.Build) return "Builder";
        return TradeAt(site.Kind);
    }

    private Building AddBuilding(int nation, BuildingKind kind, Point p, float progress)
    {
        var building = new Building
        {
            Id = State.NextId++, Nation = nation, Kind = kind, Position = p, Progress = progress,
            Health = Rules.Buildings[kind].Health, CropStock = Rules.Buildings[kind].Crops * progress,
            Architecture = State.Nations[nation].Profile!.Architecture
        };
        if(HasAges)
        {
            var k=Studies(nation);
            int design=k.PreserveDesigns?EarliestDesign(kind):k.Age;
            building.Design=new(){Built=k.Age,Installed=design,Founder=nation};
            FinishDesign(building);
            building.Health=MaxStructureHealth(building);
        }
        State.Buildings.Add(building.Id, building);
        ClearTrees(building);
        _deliveryNextId = -1;
        _sites.Add(p, building);
        if(building.Complete && (uint)nation<State.Nations.Count && State.Nations[nation].Seat.Number==191)NoteGuildWork(building);
        if (building.Complete && ChangesTravel(building)) State.RoadRevision++;
        return building;
    }

    private IEnumerable<Building> Refuges(int nation) => State.Buildings.Values.Where(b => b.Nation == nation &&
        b.Complete && b.Health > 0 && Rules.Buildings[b.Kind].Storage > 0);

    private void Release(Citizen c)
    {
        if (c.Court is not null && CourtTransport(c) is { } ship) ship.Passage = null;
        if (c.Wild != null) WildById(c.Wild.Target)?.Crew?.Remove(c.Id);
        LeaveWorkplace(c);
        ClearJob(c);
    }

    private static void ClearJob(Citizen c)
    {
        c.WarehousePost = 0;
        c.WorkerRallySite = 0;
        c.TimberTarget = 0;
        c.PlantingTarget = null;
        c.Tactics = null;
        c.Wild = null;
        c.ManualGround = 0;
        c.AfterBuilding = AfterBuild.Hold;
        c.PreviousWorkplace = 0;
        if (c.WorkOrder == WorkerOrder.Workplace)
        {
            c.WorkOrder = WorkerOrder.Automatic;
            c.GatherTarget = null;
        }
        if (c.Cargo <= 0) { c.FoodLoad = null; c.FoodFreshness = 0; }
        c.HarvestShiftEnds = 0;
        c.GuardDestination = 0;
        c.RouteDeferredAt = 0;
        c.Workplace = 0;
        c.Worked = 0;
        c.Path.Clear();
        c.Waypoint = 0;
        c.NextAction = 0;
        c.RetryRouteAt = 0;
        c.RouteFailures = 0;
        c.TrafficWait = 0;
        c.Activity = Activity.Idle;
        c.Supply = null;
        c.Freight = null;
        c.CartInUse = false;
        c.Resupply = null;
        c.PausedDelivery = null;
        c.Migration = null;
        if (c.Court is not null)
        {
            c.Court = null;
            c.WorkOrder = WorkerOrder.Automatic;
        }
        if (c.WorkOrder == WorkerOrder.Build) c.WorkOrder = c.AutomaticRepair || c.AutomaticUpgrade || c.KitchenBuilder || c.Cargo > 0 ? WorkerOrder.Automatic : WorkerOrder.Hold;
        c.KitchenBuilder=false;
        c.AutomaticRepair = false;
        c.AutomaticUpgrade = false;
    }

    // Only the scheduled review repairs old service reservations and assigns
    // workers. Refreshing counters for an inspector or a load remains read-only.
    private sealed class WorkforceReview
    {
        internal sealed class Roster
        {
            public readonly List<Citizen> People = [];
            public readonly List<Building> Sites = [];
            public readonly List<Building> Homes = [];
        }

        public readonly List<Roster> Nations = [];
        public readonly HashSet<int> SiteIds = [];
        public readonly Dictionary<int, int> Reserved = [];

        public void Begin(int count)
        {
            while (Nations.Count < count) Nations.Add(new Roster());
            foreach (var roster in Nations)
            {
                roster.People.Clear();
                roster.Sites.Clear();
                roster.Homes.Clear();
            }
            SiteIds.Clear();
            Reserved.Clear();
        }

        public void Include(Citizen person)
        {
            if (person.Migration is not null && person.Embarked == 0 &&
                (person.Unit is not null || person.Reserved && person.Activity == Activity.Training))
            {
                person.Migration = null;
                person.SeekingHomeSince = 0;
            }
            CountReservation(person, Reserved);
            Nations[person.Nation].People.Add(person);
        }
    }

    private readonly WorkforceReview _workforce = new();

    private void AssignJobsAndHomes()
    {
        _workforce.Begin(State.Nations.Count);
        RefreshAssignments(_workforce);
        var reserved = _workforce.Reserved;
        foreach (var nation in State.Nations)
        {
            var roster = _workforce.Nations[nation.Id];
            var sites = roster.Sites;
            var homes = roster.Homes;
            var citizens = roster.People;
            var policy = nation.Administration;
            // Retry queued upgrades after a load, a pause or a shortage of free hands.
            if (!nation.Computer && !policy.Paused && (nation.StaffManualConstruction || policy.Towns.Count > 0) &&
                sites.Any(b => b.Improvement?.Kind == ImprovementKind.Upgrade && AutoBuildOpening(b)))
                DispatchIdleBuilders(nation, roster: roster);
            int available = nation.Computer || policy.FreeWorkers + policy.DedicatedBuilders == 0 ? int.MaxValue :
                citizens.Count(c => CanOrder(c, nation.Id) && c.WorkOrder == WorkerOrder.Automatic && c.Workplace == 0 && c.Cargo == 0);
            bool relief = HasFood && !nation.Computer && !policy.Paused &&
                FoodPlan(nation.Id) is { Automation:true, Farm:true } &&
                FoodDays(nation.Id,citizens.Count)<7 && FoodPressure(nation,citizens.Count);
            bool foodPressure = relief || nation.Computer && FoodPressure(nation, citizens.Count);
            bool wagePressure = nation.Computer && citizens.Count >= 12 &&
                nation.Amount(Resource.Gold) < citizens.Count * Rules.DailyWage * 3 &&
                nation.Production[(int)Resource.Gold] < citizens.Count * Rules.DailyWage;
            if (Day > State.LastDay && (!foodPressure && !wagePressure ||
                nation.SeatLostDay > 0 && FoodDays(nation.Id, citizens.Count) >= 3))
                RecoverHousingMaterials(nation, sites, citizens);
            bool urgentFood = foodPressure || !nation.Computer && policy.EmergencyFood && nation.MealCoverage < .99f;
            // A cash-poor town needs one builder or trainer even when the
            // marketplace has vacancies. A food emergency still comes first.
            // A proven civilian fleet can seek a military customer. Staff a
            // real testing post only while stock and payroll both permit it.
            bool armyTrial=nation.Computer && !HasAges && nation.Seat.Number==192 &&
                !policy.Paused && nation.ConstructionAutomation && nation.SeatLostDay==0 &&
                nation.AbsorbedBy==null && nation.Exile==null && !urgentFood && nation.MealCoverage>=.99f &&
                nation.Seat.Read("civilian")>=2 && nation.Seat.Read("military")<2 &&
                nation.Seat.Read("parts")>0 && nation.MissedPay is not {Count:>0} &&
                nation.Treasury>=RoutineReserve(nation)+Math.Max(40,8*PreviousPayday(nation)) &&
                !sites.Any(b=>b.Kind==BuildingKind.Barracks && Workers(b.Id)>0) &&
                !State.Companies.Values.Any(c=>c.Nation==nation.Id && !c.Archived && c.Members.Length>=2);
            bool guardDuty = nation.Computer && !HasAges && !urgentFood &&
                (armyTrial || wagePressure || nation.Amount(Resource.Gold) < 4);
            bool GuardVacancy(Building b) => guardDuty && b.Kind == BuildingKind.Barracks && Workers(b.Id) == 0 &&
                (!armyTrial || !b.BlockAutomaticCrew && b.Health>0 && b.Design?.Paused!=true);
            var fiscal = FiscalStaffing(nation, sites, urgentFood);
            int timber=FoundingTimber(nation,sites,citizens.Count,urgentFood);
            int shift=GuildTradeShift(nation,citizens.Count,foodPressure);
            bool opening=FoundingTrade(nation,citizens.Count,urgentFood) &&
                sites.Any(site=>site.Complete && site.Health>0 && FoodWork(site));
            if(opening)shift=citizens.Count<9?1:Math.Clamp((int)Math.Ceiling(PreviousPayday(nation)/4),2,4);
            bool bridge=shift>0 || BridgeMarket(nation,citizens.Count,foodPressure);
            // Older settlements can lose several traders to a building
            // rush between reviews. Fill vacancies from newly available
            // workers until trade can cover a day's wages again.
            int merchants=0;
            if(shift>0 || bridge && citizens.Count>=18 && FoodDays(nation.Id,citizens.Count)>=14)
            {
                merchants=shift>0 ? shift : Math.Clamp((int)Math.Ceiling(PreviousPayday(nation)/3),2,10);
                foreach(var site in sites)
                    if(site.Kind==BuildingKind.Marketplace && site.Complete && SiteOpen(site))
                        merchants=Math.Max(0,merchants-Workers(site.Id));
            }
            // Review once at dawn, before a new vacancy can pre-empt the
            // existing crew. Only an outstanding pickup may change depots.
            if (Day > State.LastDay && HasLocalInventories && nation.MissedPay is { Count: > 0 })
                RecoverMarketPickup(nation, citizens);
            var guild=GuildWork(nation,sites,urgentFood);
            int GuildRank(Building b)=>b.Id==guild.Market && Workers(b.Id)<guild.Hands ? 2 :
                b.Id==guild.Contract && Workers(b.Id)==0 ? 1 : 0;
            bool dairyShift = nation.Computer && nation.Seat.Number==445 && HasFood && !policy.Paused &&
                !wagePressure && !urgentFood && FoodPlan(nation.Id) is { Automation:true,Herd:true };
            int milkPen=dairyShift?nation.Seat.Read("milkPen"):0;
            int IncomeRank(Building b)
            {
                if(timber==b.Id && Workers(b.Id)==0)return 4;
                if(milkPen!=0 && b.Id==milkPen && b.Complete && Workers(b.Id)==0 &&
                    !b.BlockAutomaticCrew && SiteOpen(b))return 2;
                if(opening && b.Kind==BuildingKind.Marketplace && !b.Complete && merchants>0 &&
                    Workers(b.Id)<2 && !b.BlockAutomaticCrew)return 4;
                if(bridge && b.Kind==BuildingKind.Marketplace && b.Complete && (Workers(b.Id)==0 || merchants>0))return 5;
                int rank = fiscal.Active ? fiscal.Rank(b.Id) : 0;
                return rank > 0 && Workers(b.Id) == 0 ? rank : wagePressure && b.Kind == BuildingKind.Marketplace ? 1 : 0;
            }
            List<Building> RankJobs(IEnumerable<Building> openings)
            {
                var ranked = openings.OrderByDescending(b => urgentFood && FoodWork(b))
                    .ThenByDescending(GuardVacancy)
                    .ThenByDescending(IncomeRank)
                    .ThenByDescending(b => Workers(b.Id) < b.MinimumWorkers)
                    .ThenByDescending(b => policy.Priorities.GetValueOrDefault(b.Kind))
                    .ThenByDescending(b => b.Priority);
                if (guild != default) ranked = ranked.ThenByDescending(GuildRank);
                return ranked.ThenBy(b => b.Complete).ThenBy(b => b.Id).ToList();
            }
            // A new campus should not fill every post at the expense of the first farm or trainer.
            int AutomaticLimit(Building site)
            {
                int slots=StaffingLimit(site);
                if(HasFood && site.Complete && site.Priority==0 && site.MinimumWorkers==0 &&
                    FoodPlan(nation.Id).Automation && !urgentFood && citizens.Count<18)
                    slots=site.Kind switch {
                        BuildingKind.GatheringCamp or BuildingKind.HuntingCamp or BuildingKind.Pasture=>Math.Min(slots,1),
                        BuildingKind.Farm=>Math.Min(slots,Math.Max(2,citizens.Count/5)), _=>slots };
                if(!HasAges||!site.Complete||TeachingTier(site)==0||site.Priority>0||site.MinimumWorkers>0||citizens.Count>=14)return slots;
                if(site.Kind==BuildingKind.TownHall&&(!nation.Computer||CurrentAge(nation.Id)>3))return 0;
                return Math.Min(slots,1);
            }
            var jobs = RankJobs(sites.Where(b => Workers(b.Id) < AutomaticLimit(b) && AutomaticJob(nation, b)));

            foreach (var c in citizens)
            {
                // Older campaigns can have unclaimed reservations on
                // soldiers. Repair during the normal job review so merely
                // inspecting an archive never rewrites its contents.
                if (c.Supply is { Collected: false } && c.Cargo == 0 &&
                    (c.Unit is not null || c.Reserved && c.Activity == Activity.Training))
                    c.Supply = null;
                if (c.Migration is not null) continue;
                if (c.IslandCamp > 0)
                {
                    if (State.Buildings.TryGetValue(c.IslandCamp, out var camp) && camp.Nation == c.Nation && camp.Health > 0)
                        continue;
                    c.IslandCamp = 0;
                }
                if (c.SeekingHomeSince == 0 && (c.Home == 0 || !_workforce.SiteIds.Contains(c.Home)))
                {
                    Building? home = null;
                    float nearest = float.PositiveInfinity;
                    foreach (var house in homes)
                    {
                        if (Residents(house.Id) + reserved.GetValueOrDefault(house.Id) >= Capacity(house)) continue;
                        float distance = house.Position.DistanceTo(c.Position);
                        if (distance >= nearest || !SameShore(c.Position, house.Position)) continue;
                        nearest = distance;
                        home = house;
                    }
                    c.Home = home?.Id ?? 0;
                    if (home is not null)
                        _residents[home.Id] = Residents(home.Id) + 1;
                }

                if (c.WorkOrder == WorkerOrder.Workplace && !ValidManualPost(c)) Release(c);
                if (!CanOrder(c, nation.Id) || c.WorkOrder != WorkerOrder.Automatic)
                    continue;
                if ((c.Workplace != 0 && _workforce.SiteIds.Contains(c.Workplace)) || c.Cargo > 0 || jobs.Count == 0)
                    continue;
                if (ReturningForRest(nation, c)) continue;
                if (available <= policy.FreeWorkers) continue;
                bool buildersOnly = available <= policy.FreeWorkers + policy.DedicatedBuilders;
                // Keep the ranked order without capturing every resident in
                // a predicate, including people who already have a job.
                Building? job = null;
                foreach (var candidate in jobs)
                {
                    if (buildersOnly && candidate.Complete) continue;
                    if (State.World.SeparateShores && !SameShore(c.Position, candidate.Position)) continue;
                    job = candidate;
                    break;
                }
                if (job is null) continue;
                if (!nation.Computer && !job.Complete && !job.AutoStaffConstruction && !ReadyToBuild(c))
                    continue;
                Assign(c, job);
                bool shiftFilled=merchants>0 && job.Complete && job.Kind==BuildingKind.Marketplace && --merchants==0;
                available--;
                if (Workers(job.Id) >= AutomaticLimit(job)) jobs.Remove(job);
                else if (jobs.Count > 1 && (shiftFilled || Workers(job.Id) == job.MinimumWorkers ||
                    job.Id==guild.Market && Workers(job.Id)==guild.Hands || job.Id==guild.Contract && Workers(job.Id)==1 ||
                    fiscal.Active && fiscal.Rank(job.Id) > 0 && Workers(job.Id) == 1 ||
                    guardDuty && job.Kind == BuildingKind.Barracks && Workers(job.Id) == 1))
                    jobs = RankJobs(jobs);
            }

            // Check once between paydays after long journeys have finished.
            // A delivery in progress at dawn can make every farmhand ineligible.
            if(merchants>0 && HasFood && nation.Treasury<3*PreviousPayday(nation) &&
                Tick%(Rules.SecondsPerDay*Rules.TickRate)==Rules.SecondsPerDay*Rules.TickRate/2)
                ReopenMarketShift(nation,sites,citizens);
            // During a player shortage, draw only from surplus automatic jobs
            // once a day. Leave builders, explicit orders and minimum crews alone.
            Building? provision = relief ? (Day>State.LastDay ? jobs.FirstOrDefault(b=>b.Complete&&b.Kind==BuildingKind.Farm) : null) :
                foodPressure ? jobs.FirstOrDefault(FoodWork) : null;
            if (guardDuty) provision ??= jobs.FirstOrDefault(GuardVacancy);
            if (fiscal.Active && Day > State.LastDay && jobs.Count > 0 && IncomeRank(jobs[0]) > 1)
                provision ??= jobs[0];
            provision ??= wagePressure ? jobs.FirstOrDefault(site => site.Kind == BuildingKind.Marketplace) : null;
            if (provision is not null)
            {
                // Only transfer a spare hand into a missing essential post.
                // A later market expansion must not raid the first shift.
                bool firstShift = fiscal.Active && IncomeRank(provision) > 1;
                bool urgentHarvest = nation.Computer && FoodWork(provision) && provision.Complete &&
                    FoodDays(nation.Id, citizens.Count) < 3 && nation.Amount(Resource.Gold) > citizens.Count * Rules.DailyWage * 5;
                // A Timeless town can have every spare worker at the farms.
                // Keep two growers and every required post. Take one empty-handed
                // volunteer only after ordinary vacancies and transfers fail.
                bool train = guardDuty && HasLocalInventories && HasFood && !policy.Paused &&
                    provision.Kind == BuildingKind.Barracks && provision.Complete && SiteOpen(provision) &&
                    !provision.BlockAutomaticCrew && nation.MealCoverage >= .99f &&
                    FoodDays(nation.Id,citizens.Count) >= 8;
                bool SpareGrower(Citizen c,Building source) => train && source.Complete && source.Priority <= 0 && !source.BlockAutomaticCrew &&
                    source.Kind == BuildingKind.Farm && Workers(source.Id) > Math.Max(2,source.MinimumWorkers) &&
                    c.Activity is (Activity.Idle or Activity.Working or Activity.Gathering or Activity.GoingToWork) &&
                    c.Cargo==0 && c.Supply==null && c.Freight==null && !c.PausedWorkQueue &&
                    c.Resupply==null && c.PendingTasks is not {Count:>0} && !c.Reserved && c.PausedDelivery==null;
                var worker = citizens.Where(c => CanOrder(c, nation.Id) && c.WorkOrder == WorkerOrder.Automatic &&
                        c.Cargo <= .001f && c.Migration is null && c.StrikeUntilDay <= Day && SameShore(c.Position, provision.Position) &&
                        State.Buildings.TryGetValue(c.Workplace, out var current) && (!FoodWork(current) || SpareGrower(c,current)) &&
                        (!fiscal.Active || fiscal.Rank(current.Id)==0 || Workers(current.Id)>1) &&
                        (!firstShift || current.Complete && current.Priority<=0 && Workers(current.Id)>Math.Max(1,current.MinimumWorkers)) &&
                        (!relief || current.Complete && current.Priority<=0 && Workers(current.Id)>Math.Max(1,current.MinimumWorkers)) &&
                        (!guardDuty || current.Kind != BuildingKind.Barracks || Workers(current.Id) > 1) &&
                        (provision.Kind == BuildingKind.Barracks
                            ? current.Complete && Workers(current.Id) > Math.Max(1, current.MinimumWorkers)
                            : current.Kind != BuildingKind.Marketplace || !wagePressure &&
                            Workers(current.Id) > (urgentHarvest ? Math.Max(1, current.MinimumWorkers) : 2)) &&
                        (current.Kind != BuildingKind.LumberCamp || Workers(current.Id) > 1))
                    .OrderBy(c => train && FoodWork(State.Buildings[c.Workplace]))
                    .ThenBy(c => c.Position.DistanceTo(provision.Position)).ThenBy(c => c.Id).FirstOrDefault();
                if (worker is not null)
                {
                    Release(worker);
                    Assign(worker, provision);
                    continue;
                }
            }

            if (Day > State.LastDay)
            {
                RelieveBlockedConstruction(nation, sites, citizens);
                if(timber>0 && Workers(timber)==0)
                    TransferSpareWorker(nation,citizens,State.Buildings[timber],2);
                if (HasFood && (bridge || !HasAges && wagePressure && !policy.Paused && nation.MissedPay is {Count:>0}) &&
                    nation.MealCoverage>=.99f && FoodDays(nation.Id,citizens.Count)>=7)
                    ReopenMarketShift(nation,sites,citizens);
                if (HasAges && HasFood && fiscal.Active && !urgentFood)
                    RecoverPaydayShift(nation,sites,citizens,fiscal);
                if (HasLocalInventories && nation.Computer && nation.ConstructionAutomation &&
                    !policy.Paused && nation.MealCoverage >= .99f && nation.SeatLostDay == 0)
                    SupplyBlockedHome(nation, sites, citizens);
            }
            var urgent = guild.Contract!=0 ? jobs.FirstOrDefault(b=>b.Id==guild.Contract && Workers(b.Id)==0) : null;
            urgent ??= jobs.FirstOrDefault(b => !b.Complete && (b.Priority > 0 || b.Kind == BuildingKind.House));
            if (Day > State.LastDay && urgent is null && provision is null)
                RelieveTrainers(nation, sites, citizens);
            if (urgent is null || !nation.Computer)
                continue;
            var helper = citizens.Where(c => c.Cargo == 0 && (nation.Computer || c.WorkOrder == WorkerOrder.Automatic) &&
                !c.Moving && c.Activity == Activity.Working && SameShore(c.Position, urgent.Position) && State.Buildings.TryGetValue(c.Workplace, out var site) &&
                (urgent.Id!=guild.Contract || c.WorkOrder==WorkerOrder.Automatic && site.Priority<=0 && Workers(site.Id)>site.MinimumWorkers &&
                    c.Supply==null && c.Resupply==null && c.Freight==null && c.PendingTasks is not {Count:>0} &&
                    c.Id!=nation.Leader?.Citizen && (!FoodWork(site) || Workers(site.Id)>2 && FoodDays(nation.Id,citizens.Count)>=7)) &&
                (!bridge || site.Kind!=BuildingKind.Marketplace) &&
                site.Complete && Workers(site.Id) > (site.Id==guild.Market?Math.Max(1,guild.Hands):1) && (site.Kind != BuildingKind.Farm || nation.Amount(Resource.Food) > 160))
                .MinBy(c => c.Position.DistanceTo(urgent.Position));
            if (helper is not null)
            {
                Release(helper);
                Assign(helper, urgent);
            }
        }
    }

    // A crew can be fully assigned without ever reaching the foundation.
    // Once per day exchange one blocked automatic assignment for an idle
    // resident already within building reach. BuildAt still handles the job.
    private void RelieveBlockedConstruction(Nation nation, IEnumerable<Building> sites, List<Citizen> people)
    {
        if (!nation.Computer || nation.Administration.Paused || !nation.ConstructionAutomation) return;
        bool Eligible(Citizen c) => CanOrder(c, nation.Id) && c.WorkOrder == WorkerOrder.Automatic &&
            c.Cargo == 0 && c.Supply is null && c.Resupply is null && c.Freight is null &&
            c.PendingTasks is not { Count: > 0 } && c.Migration is null && c.Court is null &&
            c.IslandCamp == 0 && c.AgentMission == 0 && c.RescuedFrom == 0 && c.StrikeUntilDay <= Day;
        foreach (var site in sites)
        {
            if (site.Complete || site.Health <= 0 || !site.AutoStaffConstruction || !CanAutoStaff(site) ||
                Workers(site.Id) == 0 || Workers(site.Id) != StaffingLimit(site)) continue;
            Citizen? delayed = null;
            foreach (var c in people)
            {
                if (c.Workplace != site.Id) continue;
                if (c.Activity == Activity.Building)
                {
                    delayed = null;
                    break;
                }
                if (c.Activity is Activity.GoingToWork or Activity.GoingHome && c.Moving &&
                    c.TrafficWait >= 8 && Eligible(c) && (delayed is null || c.TrafficWait > delayed.TrafficWait))
                    delayed = c;
            }
            if (delayed is null) continue;

            var barrier = TravelBarrier(nation.Id);
            foreach (var spare in people)
            {
                if (spare.Workplace != 0 || spare.Activity != Activity.Idle || spare.Id == nation.Leader?.Citizen ||
                    !Eligible(spare) || spare.Position.DistanceTo(site.Position) > Rules.Buildings[site.Kind].Radius + 3)
                    continue;
                Point post = WorkPosition(site, spare);
                if (spare.Position.DistanceTo(post) > .7f || !Navigation.Clear(spare.Position, post, barrier)) continue;
                if (delayed.Activity == Activity.GoingHome) LeaveWorkplace(delayed);
                else Release(delayed);
                Assign(spare, site);
                return;
            }
        }
    }

    private static bool FoodWork(Building site) => site.Kind is BuildingKind.HuntingCamp or BuildingKind.GatheringCamp or BuildingKind.Farm or BuildingKind.Pasture ||
        !site.Complete && site.Kind == BuildingKind.Farmhouse;

    private void Assign(Citizen worker, Building job)
    {
        if (worker.Moving && worker.Activity is Activity.GoingHome or Activity.Idle)
            Release(worker);
        worker.WorkerRallySite = 0;
        worker.Workplace = job.Id;
        worker.NextAction = 0;
        CountWorker(worker);
    }

}
