namespace Sovereign.Core;

public sealed partial class Simulation
{
    private const float PlatformLimit = 42;
    private static bool PlatformRoom(Building site, Citizen hauler) =>
        (site.WaitingHarvest?.GetValueOrDefault(hauler.CargoKind) ?? 0) + hauler.Cargo <= PlatformLimit;

    private bool NationalStoreFull(int nation, Resource goods) =>
        Storage(nation, goods) - State.Nations[nation].Amount(goods) <= .001f;

    private void ReceiveWaitingHarvest()
    {
        foreach (var depot in State.Buildings.Values)
        {
            if (depot.WaitingHarvest is not { Count: > 0 } queue || !depot.Complete || depot.Health <= 0) continue;
            var owner = State.Nations[depot.Nation];
            foreach (var (kind, quantity) in queue)
            {
                // Loads left on a platform before a recipe change or upgrade
                // are already here. Account for them under the owner's limits.
                // MayStage prevents new loads from bypassing an input cap.
                if (!AllowsDelivery(depot, kind)) continue;
                float capacity = HasLocalInventories
                    ? owner.Amount(kind) + RoomUnderLimit(depot, kind, StockSettings(depot, kind)?.Maximum ?? float.PositiveInfinity)
                    : Storage(depot.Nation, kind);
                if (capacity <= owner.Amount(kind)) continue;
                float accepted = owner.Store(kind, quantity, capacity);
                if (HasLocalInventories)
                {
                    depot.Inventory ??= new float[Nation.ResourceCount];
                    depot.Inventory[(int)kind] += accepted;
                }
                if (quantity <= accepted) queue.Remove(kind);
                else queue[kind] = quantity - accepted;
                if (queue.Count == 0) depot.WaitingHarvest = null;
                // One material per platform per second. Changing a sorted
                // dictionary invalidates its enumerator.
                break;
            }
        }
    }

    private Point GatheringPoint(Citizen worker, GatherSource source)
    {
        var point = source.Position + Point.Polar(worker.Id * 2.399963f, source.Radius * .65f);
        return Terrain.Walkable(point) ? point : source.Position;
    }

    private void Civilian(Citizen c, float dt)
    {
        if (c.WorkerRallySite != 0) CheckWorkerRally(c);
        if (c.StrikeUntilDay > Day)
        {
            c.Activity = Activity.Resting;
            return;
        }
        // A queue can outlast a trade agreement. Recheck the right to travel
        // before waiting for the next arrival, including on an older save.
        if (c.Moving && c.WorkOrder == WorkerOrder.Freight && c.Freight is { TreatyId: > 0 } shipment &&
            !CommercialRouteOpen(c, shipment, out _, out _, out _))
            UnassignFreight(c, "The export route closed in transit");
        // A lost bed or revoked passage can invalidate an entire journey.
        // Stop following the old path even if the destination is unreachable.
        if (c.Migration is { Transport: 0, Destination: > 0 } booking &&
            (booking.AdmittedNation is int host && !ShelterOpen(c.Nation, host) ||
                c.Moving && !AvailableResidence(c, booking, out _)))
        {
            c.Path.Clear();
            c.Waypoint = 0;
            c.RouteDeferredAt = 0;
            c.RetryRouteAt = 0;
            c.RouteFailures = 0;
            c.TrafficWait = 0;
            ContinueRelocation(c);
            return;
        }
        if (c.Moving || Time < c.NextAction)
            return;
        if (c.Migration is not null)
        {
            ContinueRelocation(c);
            return;
        }
        if (AdvanceWorkerQueue(c)) return;
        if (c.Court is { } journey)
        {
            ContinueCourtJourney(c, journey);
            return;
        }
        if (c.WorkOrder == WorkerOrder.Hold)
        {
            c.Activity = Activity.Idle;
            return;
        }
        if (c.WorkOrder == WorkerOrder.Build)
        {
            if (State.Buildings.TryGetValue(c.Workplace, out var site) && NeedsConstruction(site) && site.Health > 0)
                BuildAt(c, site, dt);
            else
                Release(c);
            return;
        }
        if (c.WorkOrder == WorkerOrder.Freight && c.Freight is FreightOrder freight)
        {
            CarryFreight(c, freight);
            return;
        }
        if (c.WorkOrder == WorkerOrder.Resupply && c.Resupply is { } resupply)
        {
            CarryRations(c, resupply);
            return;
        }
        if (c.Supply is not null && State.Buildings.TryGetValue(c.Workplace, out var supplied) &&
            NeedsConstruction(supplied) && supplied.Health > 0 && CanAutoStaff(supplied))
        {
            BuildAt(c, supplied, dt);
            return;
        }
        if (HasFood && c.Wild != null && WildWork(c,dt)) return;
        if (c.Cargo > 0)
        {
            Deliver(c);
            return;
        }
        if (c.WorkOrder == WorkerOrder.Gather && c.GatherTarget is GatherSource targeted)
        {
            Harvest(c, targeted, c.WorkPoint, dt);
            return;
        }

        bool dueHome = Day - c.RestedDay >= 2 && Calendar % 1 >= 0.63f + c.Id % 21 * 0.009f;
        if ((dueHome || c.Activity == Activity.GoingHome) && WorkSite(c.Home) is { } residence)
        {
            Point door = HomePosition(residence, c.Id);
            if (c.Position.DistanceTo(door) > 0.8f && !AtSharedDoor(c, residence) && Travel(c, door))
            {
                c.Activity = Activity.GoingHome;
                return;
            }
            c.Activity = Activity.Resting;
            c.RestedDay = Day;
            c.NextAction = Time + Rules.SecondsPerDay * 0.22f;
            return;
        }

        if (c.ManualGround != 0 && WorkGround(c) is { } zone)
        {
            WorkAtGround(c, zone, dt);
            return;
        }
        if (WorkSite(c.Workplace) is not { Health: > 0 } job)
        {
            c.Activity = Activity.Idle;
            if (!WalkToWorkerRally(c) && WorkSite(c.Home) is { } home)
            {
                var door = HomePosition(home, c.Id);
                if (c.Position.DistanceTo(door) > 3) Travel(c, door);
            }
            c.NextAction = Time + 1 + c.Id % 7 * 0.11f;
            return;
        }
        if (HasFood && job.Complete)
        {
            if (job.Kind == BuildingKind.Pasture && GuideLivestock(c,job)) return;
            if (job.Kind is BuildingKind.GatheringCamp or BuildingKind.HuntingCamp)
            {
                CampWild(c,job);
                return;
            }
        }
        if (job.Complete && job.Kind == BuildingKind.TreeFarm)
        {
            TendWoodland(c, job, dt);
            return;
        }
        if (job.Complete && SourceForBuilding(job) is GatherSource source)
        {
            Harvest(c, source, GatheringPoint(c, source), dt);
            return;
        }

        if (!job.Complete)
        {
            if (CanAutoStaff(job)) BuildAt(c, job, dt);
            else Release(c);
            return;
        }
        if (!ReachWork(c, job))
            return;
        var rule = Rules.Buildings[job.Kind];
        c.Activity = Activity.Working;
        WorkedAs(c, TradeAt(job.Kind), job.Id);
        if (rule.Product is not Resource resource)
            return;

        c.Worked += dt;
        if (c.Worked < 2.6f)
            return;
        float productivity = 0.65f + c.Happiness * 0.005f;
        productivity *= Policy(c.Nation).YieldFactor(resource);
        if(resource==Resource.Wood)productivity*=ManagedTimber(c.Nation,job.Position);
        if (resource == Resource.Gold) productivity *= LocalFactor(job, NationEffect.Trade) * ResearchFactor(c.Nation, NationEffect.Trade);
        float output = rule.Yield * c.Worked / Rules.SecondsPerDay * productivity;
        c.Worked = 0;
        if(HasAges)output*=ExtractionFactor(job);
        if(job.Design is {} design && job.Kind is BuildingKind.HuntingCamp or BuildingKind.GatheringCamp)
        {
            output*=ResearchFactor(c.Nation,NationEffect.Food);
            if(job.Kind==BuildingKind.HuntingCamp)
            {
                output=Math.Min(output,design.Wildlife*12);
                design.Wildlife=Math.Max(0,design.Wildlife-output/12);
                if(output<=.01f)return;
            }
        }
        if (resource == Resource.Gold && job.Kind == BuildingKind.Marketplace)
        {
            EarnMarketIncome(State.Nations[c.Nation], output);
            return;
        }
        c.CargoKind = resource;
        c.Cargo = output;
        c.CargoAlreadyCounted = false;
        Deliver(c);
    }

    // The path endpoint stays on the walkable apron. Working is set only after
    // ReachWork succeeds, so a shift needs no saved flag or extra path request.
    public static bool IndoorJob(BuildingKind kind) => kind is
        BuildingKind.TownHall or BuildingKind.MeetingHouse or BuildingKind.CivicOffice or
        BuildingKind.Warehouse or BuildingKind.Granary or BuildingKind.Windmill or
        BuildingKind.Barracks or BuildingKind.Watchtower or BuildingKind.School or
        BuildingKind.University or BuildingKind.ResearchInstitute or BuildingKind.HallOfRecords or
        BuildingKind.Observatory or BuildingKind.MeridianObservatory or BuildingKind.ComputingCentre or
        BuildingKind.Clinic or BuildingKind.Hospital or BuildingKind.Bank or BuildingKind.PrintingHouse or
        BuildingKind.Forge or BuildingKind.Foundry or BuildingKind.Toolworks or BuildingKind.TextileMill or
        BuildingKind.PowerStation or BuildingKind.VehiclePlant or BuildingKind.RoboticsWorks;

    public Building? IndoorWorkplace(Citizen worker)
    {
        if (worker.Activity != Activity.Working || worker.Moving || worker.Workplace == 0 ||
            worker.Health <= 0 || worker.Unit != null || worker.Embarked != 0 || worker.Cargo > 0 ||
            worker.StrikeUntilDay > Day || worker.WorkOrder is not (WorkerOrder.Automatic or WorkerOrder.Workplace) ||
            !State.Buildings.TryGetValue(worker.Workplace, out var job) || worker.Nation != job.Nation ||
            !IndoorJob(job.Kind) || !SiteOpen(job)) return null;
        // Service slots are staggered on either side of the front door.
        return (worker.Position - BuildingEntrance(job)).LengthSquared <= 4.5f * 4.5f ? job : null;
    }

    public int WorkingInside(Building site)
    {
        if (!site.Complete || !IndoorJob(site.Kind)) return 0;
        int count = 0;
        foreach (var worker in _people.Around(BuildingEntrance(site), 4.5f))
            if (worker.Workplace == site.Id && IndoorWorkplace(worker) == site) count++;
        return count;
    }

    private bool ReachWork(Citizen worker, Building site)
    {
        if (!site.Complete && CanJoinWall(site.Kind))
        {
            float reach = site.Kind == BuildingKind.Watchtower ? 2.7f : 2.1f;
            if ((worker.Position - site.Position).LengthSquared <= reach * reach &&
                (worker.Position - site.Position).LengthSquared >= 1 &&
                BuildingFootprint(site.Kind, site.Position)?.Contains(worker.Position) != true &&
                ClearPost(site, worker.Position)) return true;
            worker.Activity = Activity.GoingToWork;
            if (worker.RouteRoadRevision == State.RoadRevision && Tick < worker.RetryRouteAt) return false;
            var route = BuilderRoute(worker, site, out Point post);
            if (!Travel(worker, post, prepared: route)) worker.NextAction = Time + 2;
            return false;
        }
        Point work = WorkPosition(site, worker);
        if (worker.Position.DistanceTo(work) <= 0.7f)
            return true;
        worker.Activity = Activity.GoingToWork;
        if (!Travel(worker, work))
            worker.NextAction = Time + 2;
        return false;
    }

    private void BuildAt(Citizen worker, Building site, float dt)
    {
        if (UnsuccessfulMonument(site)) return;
        if (!BringSupplies(worker, site))
            return;
        if (!ReachWork(worker, site))
            return;
        worker.Activity = Activity.Building;
        WorkedAs(worker, "Builder", site.Id);
        worker.Worked += dt;
        if (worker.Worked >= 1.8f)
        {
            worker.Worked = 0;
            Sound?.Invoke(GameCue.Hammer, worker.Position, worker.Nation);
        }
        var rule = Rules.Buildings[site.Kind];
        float speed = Policy(worker.Nation).BuildingFactor(site.Kind, site.Improvement?.Kind == ImprovementKind.Repair)
            * LocalFactor(site, NationEffect.Construction);
        if (PolicyActive(worker.Nation, CivicPolicy.PublicWorks)) speed *= 1.16f;
        speed *= ResearchFactor(worker.Nation, NationEffect.Construction);
        if(HasAges&&BuilderTools(site))speed*=1.15f;
        if (site.Improvement is BuildingImprovement improvement)
        {
            WorkOnImprovement(worker, site, improvement, dt * speed / rule.Builders);
            return;
        }
        if(site.Kind==BuildingKind.Road&&LeagueCrew(site))speed*=1.35f;
        float previous = site.Progress;
        site.Progress = Math.Min(1, site.Progress + dt * speed / (rule.Seconds * rule.Builders));
        TrackConstructionUse(site, site.Progress - previous);
        if (site.Kind == BuildingKind.Wall && previous < .5f && site.Progress >= .5f)
            ClearIdleWorkersFromWall(site);
        if (!site.Complete)
            return;
        if (HasAges && !IsRouteSegment(site.Kind)) Studies(site.Nation).ImprovedDay=Day;
        site.CropStock = HasFood && site.Kind is BuildingKind.Farm or BuildingKind.Pasture ? 0 : Rules.Buildings[site.Kind].Crops;
        OpenWorkplace(site);
        CompleteMonument(site);
        if (State.Nations[site.Nation].Seat.Number == 191) NoteGuildWork(site);
        if (!IsRouteSegment(site.Kind))
            Record(HistoricalEventKind.StructureCompleted, site.Nation, site.Id, rule.Name, site.Position, "Construction", worker.Id);
        if (site.FoundingPort) EstablishCoastalTown(site);
        CompleteTravelSite(site);
        ClearCompletedFootprint(site);
        CountCapacity(site);
        _assigned.Remove(site.Id);
        bool crewContinues = false;
        foreach (var builder in State.Citizens.Values.Where(c => c.Workplace == site.Id))
        {
            if (AdvanceRoadCrew(builder, site))
                crewContinues = true;
            else
                FinishConstructionDuty(builder);
        }
        if (!crewContinues && (!IsRouteSegment(site.Kind) || RoadRoute(site).All(road => road.Complete)))
            Tell(worker.Nation, site.Kind == BuildingKind.Road ? "Road route completed." : $"{rule.Name} completed.");
        Sound?.Invoke(GameCue.Construction, site.Position, worker.Nation);
    }

    // A cancelled shipment and a new harvest use different accounting.
    // Both can reach the next slot on the same depot's unloading row.
    private bool AtAdjacentReturnSlot(Citizen c) =>
        HasLocalInventories && c.CargoAlreadyCounted && AtAdjacentServiceSlot(c);

    private bool AtHarvestEntrance(Citizen c) =>
        !c.CargoAlreadyCounted && c.CargoKind == Resource.Food && !State.Nations[c.Nation].Administration.Paused &&
        AtAdjacentServiceSlot(c);

    private bool AtAdjacentServiceSlot(Citizen c)
    {
        if (c.WorkOrder != WorkerOrder.Automatic ||
            c.Activity != Activity.Hauling || c.Cargo <= 0 || c.Supply is not null || c.Resupply is not null ||
            c.Freight is not null || c.Reserved || c.PendingTasks is { Count: > 0 } || Day - c.RestedDay < 8 ||
            !State.Nations[c.Nation].Computer || !State.Buildings.TryGetValue(c.Storehouse, out var store) ||
            store.Nation != c.Nation || store.Health <= 0 || !store.Complete ||
            BuildingFootprint(store.Kind, store.Position) is null || c.Destination != Entrance(store, c.Id) ||
            c.Position.DistanceTo(c.Destination) > 1.6f) return false;
        var barrier = TravelBarrier(c.Nation);
        if (!c.CargoAlreadyCounted && (barrier.Blocks(c.Position) || DepotCapacity(store, Resource.Food) <= 0)) return false;
        if (!Navigation.Clear(c.Position, BuildingEntrance(store), barrier)) return false;
        int column = c.Id % 7;
        return column > 0 && Reached(c.Id - 1) || column < 6 && Reached(c.Id + 1);

        bool Reached(int index)
        {
            var slot = Entrance(store, index);
            return c.Position.DistanceTo(slot) <= .7f && Navigation.Clear(c.Position, slot, barrier) &&
                (c.CargoAlreadyCounted || Navigation.Clear(slot, BuildingEntrance(store), barrier));
        }
    }

    // An enclosed personal slot need not seal an entire warehouse. Look at
    // the public door and the seven front-row service positions only after
    // normal reception fails. The chosen point is the saved route endpoint.
    private bool TryHarvestSlot(Citizen carrier, Building store, out Point slot, bool arrival)
    {
        var barrier = TravelBarrier(carrier.Nation);
        var door = BuildingEntrance(store);
        for (int column = -1; column < 7; column++)
        {
            var point = column < 0 ? door : Entrance(store, (carrier.Id % 7 + column) % 7);
            if (arrival && (carrier.Destination != point || carrier.Position.DistanceTo(point) > .7f ||
                !Navigation.Clear(carrier.Position, point, barrier))) continue;
            if (!Terrain.Walkable(point) || barrier.Blocks(point) || !Navigation.Clear(point, door, barrier)) continue;
            if (!arrival && TravelRoute(carrier.Position, point, carrier.Nation).Count == 0) continue;
            slot = point;
            return true;
        }
        slot = default;
        return false;
    }

    // Site identities and ownership change much less often than stock or
    // staffing. Keep live references in building ID order. Include unfinished
    // stores and all potential upgrades, checking capacity at delivery time.
    private bool _inCivilianWork;
    private int _deliveryNextId = -1;
    private readonly Dictionary<int, Building> _workSites = [];
    private readonly List<List<Building>> _ownedSites = [];
    private readonly List<List<Building>> _depots = [];

    private void GroupOwnedSites()
    {
        foreach (var sites in _ownedSites) sites.Clear();
        foreach (var depots in _depots) depots.Clear();
        _workSites.Clear();
        while (_ownedSites.Count < State.Nations.Count)
        {
            _ownedSites.Add([]);
            _depots.Add([]);
        }
        foreach (var site in State.Buildings.Values)
        {
            _workSites.Add(site.Id, site);
            _ownedSites[site.Nation].Add(site);
            var rule = Rules.Buildings[site.Kind];
            if (rule.Storage > 0 || rule.FoodStorage > 0 || rule.DropOff.HasValue || site.Kind == BuildingKind.Marketplace ||
                Rules.BuildingLevels.TryGetValue(site.Kind, out var levels) && levels.Any(level => level.Storage > 0))
                _depots[site.Nation].Add(site);
        }
        _deliveryNextId = State.NextId;
    }

    private void CheckWorkSites()
    {
        if ((_inTick ? _deliveryNextId < 0 : _deliveryNextId != State.NextId) || _workSites.Count != State.Buildings.Count ||
            _ownedSites.Count < State.Nations.Count) GroupOwnedSites();
    }

    // Census in building ID order. Refresh on ownership transfer, new
    // construction or removal using the same invalidation as deliveries.
    private List<Building> NationalSites(int id)
    {
        CheckWorkSites();
        return _ownedSites[id];
    }

    // Read only. Never regroup a list while accounts are using it.
    private Building? ReviewWorkplace(int id) => id==0 ? null :
        _inTick && _deliveryNextId>=0 && _workSites.Count==State.Buildings.Count
            ? _workSites.GetValueOrDefault(id) : State.Buildings.GetValueOrDefault(id);

    private Building? WorkSite(int id)
    {
        if (id == 0) return null;
        CheckWorkSites();
        var site = _workSites.GetValueOrDefault(id);
        System.Diagnostics.Debug.Assert(ReferenceEquals(site, State.Buildings.GetValueOrDefault(id)));
        return site;
    }

    private IEnumerable<Building> DeliverySites(int nation)
    {
        // Food review uses the same ordered ownership groups as deliveries,
        // including every potential storage site while policies change.
        if (!_inCivilianWork) return _inFoodReview ? NationalSites(nation) :
            State.Buildings.Values.Where(site => site.Nation == nation);
        CheckWorkSites();
        return _depots[nation];
    }

    private void Deliver(Citizen c)
    {
        if (c.CargoKind == Resource.Gold)
        {
            State.Nations[c.Nation].Store(Resource.Gold, c.Cargo, float.PositiveInfinity);
            c.Cargo = 0;
            return;
        }
        if (c.RouteRoadRevision == State.RoadRevision && Tick < c.RetryRouteAt)
            return;
        bool automatic = c.WorkOrder is WorkerOrder.Automatic or WorkerOrder.Workplace && !c.CargoAlreadyCounted;
        bool alternate = automatic && HasLocalInventories && c.Supply is null && c.Freight is null &&
            c.Resupply is null && c.PendingTasks is not { Count: > 0 } && !c.Reserved && Day - c.RestedDay >= 8;
        Point? overrideSlot = null;
        List<Point>? deliveryRoute = null;
        Point checkedDoor = default;
        bool saturated = automatic && !HasLocalInventories && NationalStoreFull(c.Nation, c.CargoKind);
        bool typed = HasFood && HasLocalInventories && c.CargoKind==Resource.Food;
        bool Room(Building b) => DeliveryRoom(b, c.CargoKind) > .001f;
        if (!State.Buildings.TryGetValue(c.Storehouse, out var store) || store.Nation != c.Nation ||
            !HasLocalInventories && !AcceptsHarvest(store, c.CargoKind) || saturated && !MayStage(store, c) ||
            !store.Complete || store.Health <= 0 ||
            HasLocalInventories && !Room(store))
        {
            var barrier = TravelBarrier(c.Nation);
            bool Reachable(Building depot)
            {
                var door = Entrance(depot, c.Id);
                // Use the same island test as RoomForHarvest before trying
                // every road on the map for a depot across open water.
                if (!SameShore(c.Position, door)) return false;
                if (!automatic || !HasLocalInventories)
                    return Navigation.Route(c.Position, door, barrier).Count > 0;
                var route = TravelRoute(c.Position, door, c.Nation);
                if (route.Count == 0) return false;
                checkedDoor = door;
                deliveryRoute = route;
                return true;
            }
            // A full timber yard elsewhere cannot pay a local levy bill.
            // Keep one real harvest load close enough to a staffed barracks.
            // Manual deliveries and existing destinations are never diverted.
            Building? trainingStore=null;
            if(c.CargoKind==Resource.Wood && automatic && c.WorkOrder==WorkerOrder.Automatic &&
                HasLocalInventories && HasFood && !HasAges && c.Supply==null && c.Resupply==null &&
                c.Freight==null && !c.Reserved && c.PendingTasks is not {Count:>0} &&
                State.Nations[c.Nation] is {Computer:true,Administration:{Paused:false,Supply:true}} owner &&
                owner.Treasury<4 && owner.MealCoverage>=.99f)
            {
                float kit=Rules.Units[UnitKind.Militia].Cost[Resource.Wood];
                var yard=ReviewSites(c.Nation).FirstOrDefault(b=>b.Nation==c.Nation && b.Kind==BuildingKind.Barracks &&
                    !b.BlockAutomaticCrew && SiteOperational(b) && Workers(b.Id)>0 &&
                    AvailableNearby(c.Nation,Resource.Wood,BuildingEntrance(b))<kit);
                if(yard!=null)
                    trainingStore=DeliverySites(c.Nation)
                        .Where(b=>SiteOpen(b) && DeliveryRoom(b,Resource.Wood)>=c.Cargo &&
                            StoreReachable(c.Nation,BuildingEntrance(yard),BuildingEntrance(b),LocalReach))
                        .OrderByDescending(StorageRank).ThenBy(b=>b.Position.DistanceTo(c.Position)).ThenBy(b=>b.Id).FirstOrDefault(Reachable);
            }
            store = trainingStore ?? DeliverySites(c.Nation).Where(b => b.Complete && b.Health > 0 &&
                (HasLocalInventories ? Room(b) : StorageSite(b, c.CargoKind) &&
                    (saturated ? MayStage(b, c) : AcceptsHarvest(b, c.CargoKind))))
                .OrderByDescending(StorageRank)
                .ThenByDescending(b => NeedsStock(b, c.CargoKind))
                .ThenByDescending(b => typed && DeliveryRoom(b, c.CargoKind) >= c.Cargo - .001f)
                .ThenBy(b => b.Position.DistanceTo(c.Position) - (Rules.Buildings[b.Kind].DropOff == c.CargoKind ? 9 : 0)).ThenBy(b => b.Id)
                .FirstOrDefault(Reachable);
            // A local harvest that left the field before the last free
            // space was taken can wait on a compatible receiving platform.
            // Prefer any reachable open store, even if it is further away.
            if (store is null && automatic && HasLocalInventories && !typed)
                store = DeliverySites(c.Nation).Where(b => MayStage(b, c) &&
                        DepotCapacity(b, c.CargoKind) > 0)
                    .OrderByDescending(StorageRank).ThenBy(b => b.Position.DistanceTo(c.Position)).ThenBy(b => b.Id)
                    .FirstOrDefault(Reachable);
            if (store is null && alternate)
            {
                var options = DeliverySites(c.Nation).Where(b =>
                        DepotCapacity(b, c.CargoKind) > 0 && (!typed && MayStage(b,c) || Room(b)))
                    .OrderByDescending(StorageRank).ThenBy(b => b.Position.DistanceTo(c.Position)).ThenBy(b => b.Id).Take(3);
                foreach (var candidate in options)
                {
                    if (!SameShore(c.Position, BuildingEntrance(candidate)) ||
                        !TryHarvestSlot(c, candidate, out var slot, false)) continue;
                    store = candidate;
                    overrideSlot = slot;
                    break;
                }
            }
            c.Storehouse = store?.Id ?? 0;
        }
        if (store is null)
        {
            c.NextAction = Time + 2;
            return;
        }
        Point door = overrideSlot ?? Entrance(store, c.Id);
        if (c.Position.DistanceTo(door) > .7f && !AtAdjacentReturnSlot(c) && !AtHarvestEntrance(c) &&
            !(alternate && c.Activity == Activity.Hauling && c.Position.DistanceTo(c.Destination) <= .7f &&
                TryHarvestSlot(c, store, out _, true)))
        {
            c.Activity = Activity.Hauling;
            if (!Travel(c, door, prepared: checkedDoor == door ? deliveryRoute : null))
            {
                c.Storehouse = 0;
                c.NextAction = Time + 2;
            }
            return;
        }
        float delivered = AcceptDelivery(c, store);
        if (HasFood && delivered > 0 && c.CargoKind == Resource.Food) WildDelivery(c, store, delivered);
        c.Cargo -= delivered;
        if (!(HasFood && c.CargoKind == Resource.Food) && automatic && (!HasLocalInventories || delivered <= 0) && c.Cargo > .001f && MayStage(store, c))
        {
            store.WaitingHarvest ??= [];
            store.WaitingHarvest[c.CargoKind] = store.WaitingHarvest.GetValueOrDefault(c.CargoKind) + c.Cargo;
            c.Cargo = 0;
        }
        if (c.Cargo <= .001f)
        {
            c.Cargo = 0;
            c.FoodLoad = null;
            c.FoodFreshness = 0;
            c.CargoLots = null;
            c.CargoAlreadyCounted = false;
            c.PausedDelivery = null;
            c.CartInUse = false;
            if (c.HarvestShiftEnds > 0 && c.HarvestShiftEnds <= Day && c.WorkOrder == WorkerOrder.Gather)
            {
                Release(c);
                c.WorkOrder = WorkerOrder.Automatic;
                c.GatherTarget = null;
            }
        }
        if (HasAges && delivered > 0 && c.CargoKind is Resource.Wood or Resource.Stone or Resource.Iron or Resource.Tools)
            Studies(c.Nation).MaterialDay=Day;
        if (delivered > 0) Sound?.Invoke(GameCue.Delivery, store.Position, c.Nation);
        c.NextAction = Time + (c.Cargo > 0 ? 1.4f : 0.25f);
        c.Storehouse = 0;
        c.Activity = Activity.Hauling;
    }

    private bool ActiveFactoryWorker(Citizen person) =>
        ReviewWorkplace(person.Workplace) is {} worksite &&
        worksite.Nation == person.Nation &&
        worksite.Factory is { LastWorkedDay: > 0 } factory && factory.LastWorkedDay >= Day - 1;

    private float WageDue(Nation nation, Citizen person) =>
        Rules.DailyWage * (HasMonetaryEconomy ? nation.Money.PricePressure : 1) *
        (person.CareerStudy?.HigherPay==true&&StaffedTier(person)>0?1.5f:1) *
        (ActiveFactoryWorker(person) ? 1.22f * (PolicyActive(nation.Id, CivicPolicy.WorkerProtection) ? 1.15f : 1) : 1);

    private float RestedHealth(Citizen c,NationPolicy policy) =>
        Math.Min(c.Unit is UnitKind type ? Rules.Units[type].Health : 100, c.Health + 2 * ShortageFactor(c, .5f, 0) * policy.Factor(NationEffect.Recovery) * (HasAges?ResearchFactor(c.Nation,NationEffect.Recovery):1));

    private void NewDay() { foreach (var _ in CloseAccounts()) { } }

    // One workspace per day. Keep first-seen order for both homes and their
    // residents, and reuse list capacity across nations without retaining
    // citizens past the end of the review.
    private sealed class DailyGroups
    {
        private readonly Dictionary<int, int> _indices = [];
        private readonly List<List<Citizen>> _members = [];
        public int Count => _indices.Count;
        public List<Citizen> this[int i] => _members[i];

        public void Clear()
        {
            for (int i = 0; i < Count; i++) _members[i].Clear();
            _indices.Clear();
        }

        public void Add(int key, Citizen member)
        {
            if (!_indices.TryGetValue(key, out int index))
            {
                index = Count;
                _indices.Add(key, index);
                if (index == _members.Count) _members.Add([]);
            }
            _members[index].Add(member);
        }
    }

    private readonly DailyGroups _dayGroups=new();
    private readonly HashSet<int> _claimedHomes=[];
    private readonly Dictionary<int,float> _dayExposure=[];
    private IEnumerable<byte> CloseAccounts()
    {
        State.LastDay = Day;
        var commitments = WartimeCommitments();
        CheckWorkSites();
        _townMeals.Clear();
        foreach (var town in State.Settlements.Values) town.Accounts?.CloseDay();
        var nearbyIndustry = State.Buildings.Values.Where(b => b.Factory is { Pollution: > .01f }).ToArray();
        var householdExposure = _dayExposure;
        householdExposure.Clear();
        // Capture one census before any nation's payroll can change health
        // or add residents. Both passes use the original citizen order.
        var claimed = _claimedHomes;
        claimed.Clear();
        var groups = _dayGroups;
        groups.Clear();
        int indexedPantries = -1;
        var counts = new int[State.Nations.Count];
        var roster = MovementRoster();
        foreach (var c in roster)
        {
            if (!(c.Health > 0)) continue;
            if (c.Household > 0) claimed.Add(c.Household);
            counts[c.Nation]++;
        }
        var census = new Citizen[counts.Length][];
        for (int i = 0; i < counts.Length; i++) census[i] = new Citizen[counts[i]];
        Array.Clear(counts);
        foreach (var c in roster)
            if (c.Health > 0) census[c.Nation][counts[c.Nation]++] = c;
        foreach (var nation in State.Nations)
        {
            if (SliceDue) yield return 0;
            long daily = ProfileTicks is null ? 0 : System.Diagnostics.Stopwatch.GetTimestamp();
            var previousShortfalls=nation.MissedPay;
            nation.MissedPay = null;
            float servicePaid = 0;
            if (!nation.Computer) nation.LastHarvest = nation.HarvestToday;
            nation.HarvestToday = 0;
            var policy = Policy(nation.Id);
            var sites = _ownedSites[nation.Id];
            MaintainStructures(nation, sites);
            var population = census[nation.Id];
            ReviewHouseholds(population, claimed, groups);
            if (ProfileTicks is not null) daily = ProfileTicks.Detail("Daily.Maintenance and households", daily);
            if (SliceDue) { yield return 0; daily = System.Diagnostics.Stopwatch.GetTimestamp(); }
            ReviewPayrollRate(nation,previousShortfalls,population);
            nation.Money.MarketReserve = MarketReserve(population.Length);
            WageEstimate? estimate=null;
            if (HasAges) CoverEarlyPayday(nation, population, sites,ref estimate);
            if(nation.Money.Notes!=null || nation.Money.AllowNotes || HasAges && nation.Computer && HasLocalInventories)
                ReviewPaydayNotes(nation,population,ref estimate);
            if(HasAges)ClosePayrollGap(nation,population,ref estimate);
            nation.Money.LastMarketIncome = nation.Money.MarketIncomeToday;
            nation.Money.MarketIncomeToday = 0;
            if (HasMonetaryEconomy) nation.Money.GrainVolume = nation.Money.GrainRevenue = 0;
            nation.Money.LastPayroll = nation.Money.LastTax = nation.Money.LastUpkeep = 0;
            nation.Money.StandardPayRecorded = !HasMonetaryEconomy;
            nation.Money.BudgetDay = Day;
            foreach (var person in population) person.LastBudget = default;
            ReviewRetail(nation, population, sites, groups);
            if (ProfileTicks is not null) daily = ProfileTicks.Detail("Daily.Retail", daily);
            if (SliceDue) { yield return 0; daily = System.Diagnostics.Stopwatch.GetTimestamp(); }
            bool rationed = PolicyActive(nation.Id, CivicPolicy.Rationing);
            float wageTax = EffectiveWageTax(nation.Id);
            bool safeguards = PolicyActive(nation.Id, CivicPolicy.WorkerProtection);
            float sizeOfMeal = Rules.Meal * (rationed ? .86f : 1) * FoodPortion(nation.Id);
            int beds = Beds(nation.Id);
            float congestion = Math.Max(0, population.Length - beds) / (float)Math.Max(1, beds);
            float serving=Math.Max(0,nation.Amount(Resource.Food)-LockedReserve(nation.Id));
            float availableFood = population.Length == 0 ? 1 : Math.Clamp(serving /
                (population.Length * sizeOfMeal), 0, 1);
            var pantries=BeginMealAccounts(nation.Id,ref indexedPantries);
            Dictionary<int, float>? localMeals = null;
            if (HasLocalInventories)
            {
                localMeals = ServeLocalMeals(nation, population, sizeOfMeal, sites, groups, out var sent);
                ShareFieldMeals(nation, population, sizeOfMeal, localMeals, sent);
                PayShopkeepers(nation, population);
                availableFood = population.Length == 0 ? 1 : population.Average(c => EatsProvisions(c)
                    ? Math.Min(1, c.Rations / MealDue(c, sizeOfMeal)) : localMeals[MealLocation(c)]);
            }
            else
            {
                // A packed scout has already withdrawn these meals. Only the
                // uncovered part of the final meal comes from shared stores.
                int regular = population.Length;
                float shortfall = 0;
                foreach (var person in population)
                {
                    if (!EatsProvisions(person)) continue;
                    regular--;
                    if (person.Unit == UnitKind.Scout)
                        shortfall += Math.Max(0, MealDue(person, sizeOfMeal) - person.Rations);
                }
                float due = regular * sizeOfMeal + shortfall;
                availableFood = due <= 0 ? 1 : Math.Min(1, serving / due);
                nation.Spend(Resource.Food, Math.Min(serving, due));
            }
            foreach (var pantry in pantries) Reconcile(pantry, true);
            pantries.Clear();
            var individual = IndividualMeals(nation.Id, population, availableFood, localMeals, groups);
            CollectForPayday(nation,population,availableFood,wageTax,sites);
            if(nation.Money.TradeTaxBase.HasValue)wageTax=EffectiveWageTax(nation.Id);
            if (ProfileTicks is not null) daily = ProfileTicks.Detail("Daily.Meals", daily);
            int fieldShort = 0, localShort = 0, served = 0;
            Point? firstShort = null;
            foreach (var c in population)
            {
                if (served++ % 32 == 0 && SliceDue)
                {
                    if (served > 1) ProfileTicks?.Detail("Daily.Citizens", daily);
                    yield return 0;
                    daily = System.Diagnostics.Stopwatch.GetTimestamp();
                }
                bool wasAdult = c.Adult;
                bool belowRetirement = c.Age < Rules.RetirementAge;
                if (c.MaturesOn > 0 && !c.Adult)
                    c.Age = Day >= c.MaturesOn ? 16 : Math.Min(15.9f, c.Age + 16f / Rules.ChildhoodDays);
                else
                    c.Age += 1f / CampaignDate.DaysPerYear;
                if (!wasAdult && c.Adult)
                    Record(HistoricalEventKind.Adulthood, nation.Id, c.Id, c.PersonalName, c.Position, "Reached working age");
                if (belowRetirement && c.Age >= Rules.RetirementAge && c.Unit is null && !c.Reserved) Retire(c);
                if (c.Age >= Rules.RetirementAge && c.Unit is null && !c.Reserved &&
                    (c.Workplace != 0 || c.WorkOrder is WorkerOrder.Gather or WorkerOrder.Build or WorkerOrder.Resupply))
                {
                    Release(c);
                    c.WorkOrder = WorkerOrder.Automatic;
                    c.GatherTarget = null;
                }
                float meal = individual != null && individual.TryGetValue(c.Id, out float portion)
                    ? portion : localMeals?.GetValueOrDefault(MealLocation(c)) ?? availableFood;
                if (EatsProvisions(c))
                {
                    float due = MealDue(c, sizeOfMeal);
                    if (c.Migration is { FleeingTown: > 0, UsesProvisions: true } && c.Rations < due && c.Embarked == 0)
                    {
                        float extra = SpendNear(c.Nation, Resource.Food, due - c.Rations, c.Position);
                        nation.UsedToday[(int)Resource.Food] -= extra;
                        c.Rations += extra;
                    }
                    float eaten = Math.Min(c.Rations, due);
                    c.Rations -= eaten;
                    nation.UsedToday[(int)Resource.Food] += eaten;
                    if (!HasLocalInventories && c.Unit == UnitKind.Scout && eaten < due)
                        eaten += (due - eaten) * availableFood;
                    if(c.Unit!=null)BattleMeal(c,eaten);
                    meal = eaten / due;
                    if (UsesFieldRations(c)) ReviewFieldMeal(c, meal);
                }
                else if(c.Unit!=null)BattleMeal(c,meal*sizeOfMeal);
                if(HasFood)
                {
                    c.MealDeficit = Math.Clamp(1 - meal, 0, 1);
                    if(c.Unit!=null) FoodPlan(c.Nation).Service+=meal*sizeOfMeal;
                    if(FoodRules.Hunger<=0) meal=1;
                }
                // The home cannot change between dinner and payroll. Use
                // the building index captured at the start of this close.
                var dwelling = _workSites.GetValueOrDefault(c.Home);
                RecordTownMeal(c, dwelling, meal);
                if (meal < .99f)
                {
                    c.LastBudget = c.LastBudget with { Nation = c.Nation, ShortMeal = true };
                    firstShort ??= c.Position;
                    if (UsesFieldRations(c)) fieldShort++;
                    else localShort++;
                }
                float deficit=22-meal*(rationed?29:34);
                if(HasFood&&deficit>0) deficit*=FoodRules.Hunger*(FoodRules.Protection&&Day<=5?.5f:1);
                c.Hunger = Math.Clamp(c.Hunger + deficit, 0, 100);
                float target = 79 + (HasFood ? FoodPlan(nation.Id).Variety * 4 : 0) + policy.Adjustment(NationEffect.Happiness) - c.Hunger * 0.65f -
                    (c.Home == 0 ? 21 : 0) - wageTax * 42 * policy.Factor(NationEffect.TaxDiscontent) - (rationed ? 6 : 0);
                float exposure = 0;
                if (nearbyIndustry.Length > 0 && !householdExposure.TryGetValue(c.Home, out exposure))
                {
                    if (dwelling != null)
                        householdExposure[c.Home] = exposure = IndustrialExposure(nearbyIndustry, dwelling.Position);
                    else exposure = IndustrialExposure(nearbyIndustry, c.Position);
                }
                if (safeguards && ActiveFactoryWorker(c)) exposure *= .5f;
                target -= Math.Min(20, exposure * 2.2f);
                if (c.LastClothedDay > 0 && Day - c.LastClothedDay <= 4) target += 4;
                if (HasLocalInventories && c.Home != 0 && c.Embarked == 0 &&
                    dwelling != null && TapestryDays(dwelling) > 0) target += 2;
                if (congestion > 0)
                    target -= Math.Min(56, 13 + congestion * 72);
                if (c.Unit is UnitKind unit)
                {
                    c.ServiceDays++;
                    AddExperience(c, .38f);
                    float upkeep = Rules.Units[unit].Upkeep * policy.Factor(NationEffect.Upkeep);
                    if (upkeep == 0)
                        c.UnpaidServiceDays = 0;
                    else if (nation.Amount(Resource.Gold) >= upkeep)
                    {
                        c.UnpaidServiceDays = 0;
                        nation.Spend(Resource.Gold, upkeep);
                        servicePaid += upkeep;
                    }
                    else
                    {
                        c.UnpaidServiceDays++;
                        (nation.MissedPay ??= []).Add(new(c.Id, c.PersonalName, UnitName(unit), upkeep, true));
                        target -= 16;
                        c.Health -= 3;
                        if (c.Health <= 0) c.DeathCause = "Unpaid military upkeep";
                    }
                }
                else if ((c.Workplace != 0 || c.WorkOrder == WorkerOrder.Gather) && !c.Reserved && c.StrikeUntilDay <= Day)
                {
                    float wage = WageDue(nation, c);
                    float gross = Math.Min(nation.Amount(Resource.Gold), wage);
                    if (gross + .0001f < wage)
                        (nation.MissedPay ??= []).Add(new(c.Id, c.PersonalName, Occupation(c), wage - gross, false));
                    float tax = gross * wageTax;
                    c.LastBudget = c.LastBudget with { Nation = c.Nation, Gross = gross, Tax = tax, Unpaid = Math.Max(0, wage - gross) };
                    RecordTownWages(c, dwelling, wage, gross, tax);
                    nation.Money.LastPayroll += gross;
                    nation.Money.LastTax += tax;
                    nation.Spend(Resource.Gold, gross);
                    nation.Store(Resource.Gold, tax, float.PositiveInfinity);
                    c.Wealth += gross - tax;
                    target += gross >= Rules.DailyWage * 0.8f ? 9 : -5;
                }
                if(nation.Knowledge is {} study)
                {
                    if(study.PressUntil>Day)target+=2;
                    if(dwelling?.Design is {} homeService)
                    {
                        if(homeService.NewsUntil>Day)target+=3;
                        if(homeService.WarmUntil>Day)target+=2;
                        if(homeService.WaterUntil>Day)homeService.Pressure=Math.Max(0,homeService.Pressure-.15f);
                    }
                    if(study.FestivalUntil>Day)target+=4;
                    if(study.RelayUntil>Day)target+=1;
                    if(study.MissionStages>=3)target+=3;
                    if(study.PublicBenefitUntil>Day)target+=2;
                    if(c.Unit==null&&dwelling?.Design is {Pressure:>0} homeRisk)
                    {
                        target-=homeRisk.Pressure;
                        if(homeRisk.Pressure>=3&&(Day+c.Id)%4==0)
                            c.NextAction=Math.Max(c.NextAction,Time+Rules.SecondsPerDay*.15f);
                    }
                }
                c.Happiness = Math.Clamp(c.Happiness + (target - c.Happiness) * 0.17f, 0, 100);
                if (c.Hunger > 56)
                {
                    c.Health -= (5 + (c.Hunger - 56) * 0.24f) * (1 - meal);
                    if (c.Health <= 0) c.DeathCause ??= "Starvation";
                }
                else if (c.Age >= 76 && !EnduringOffice(nation,c))
                {
                    bool supported=HasAges&&ReviewWorkplace(c.Home)?.Design is {CareDay:>0} care&&care.CareDay>=Day-1;
                    c.Health -= (c.Age - 75) * (supported?.42f:.7f);
                    if (c.Health <= 0) c.DeathCause ??= "Old age";
                }
                else
                {
                    c.Health = RestedHealth(c,policy);
                    // An unpaid guard can recover in this same daily update.
                    if (c.Health > 0) c.DeathCause = null;
                }
                if (exposure > 3)
                {
                    c.Health -= Math.Min(5, (exposure - 3) * .6f);
                    if (c.Health <= 0) c.DeathCause ??= "Industrial pollution";
                }
                if (c.ShortMeals > 0) CheckDesertion(c);
            }
            Array.Copy(nation.ProducedToday, nation.Production, Nation.ResourceCount);
            Array.Copy(nation.UsedToday, nation.Consumption, Nation.ResourceCount);
            Array.Clear(nation.ProducedToday);
            Array.Clear(nation.UsedToday);
            if (ProfileTicks is not null) daily = ProfileTicks.Detail("Daily.Citizens", daily);

            if (population.Length > 0 && (nation.MealCoverage < .99f) != (availableFood < .99f))
            {
                string cause = availableFood >= .99f ? $"Meal service recovered to {availableFood:P0}." :
                    $"{availableFood:P0} of meals served. " +
                    (fieldShort > 0 ? $"{fieldShort} {(fieldShort == 1 ? "soldier" : "soldiers")} lacked field rations. " : "") +
                    (localShort > 0 ? $"{localShort} {(localShort == 1 ? "resident" : "residents")} received less than a full meal. " : "") +
                    (HasLocalInventories ? $"{nation.Amount(Resource.Food):0.#} food remained in depots and reserves after distribution." :
                        $"Shared stores had {nation.Amount(Resource.Food):0.#} food left after distribution.");
                Record(HistoricalEventKind.FoodSupply, nation.Id, nation.Id, nation.Name, firstShort ?? nation.Capital,
                    cause, value: availableFood);
            }
            ReviewIslandRelief(nation, sites, population);
            if (localMeals is not null)
            {
                ReviewLocalRelief(nation, sites, population, localMeals);
                _dailyMeals.Clear();
            }
            if (ProfileTicks is not null) daily = ProfileTicks.Detail("Daily.Relief", daily);
            if (SliceDue) { yield return 0; daily = System.Diagnostics.Stopwatch.GetTimestamp(); }
            UpdatePopulation(nation, population, availableFood, sites);
            nation.Money.LastUpkeep = servicePaid;
            if (population.Length>0 && OutcomesToday(nation) is {} outcomes)
                outcomes.CloseDay(Day,nation.MissedPay is { Count:>0 },localShort>0,fieldShort>0);
            if (HasMonetaryEconomy) ReviewMoney(nation, population, availableFood, sites);
            if (commitments?.GetValueOrDefault(nation.Id) is { } fronts) CloseWarAccounts(nation, fronts, servicePaid);
            if (ProfileTicks is not null) ProfileTicks.Detail("Daily.Population and money", daily);
        }
        groups.Clear();
    }

    private static int MealLocation(Citizen person) => person.IslandCamp != 0 ? person.IslandCamp : person.Home;

    internal bool EatsProvisions(Citizen person) => UsesFieldRations(person) ||
        person.Unit == UnitKind.Scout && person.Embarked == 0 && person.Rations > 0 || person.Migration?.UsesProvisions == true ||
        person.IslandCamp != 0 && person.Rations >= Rules.Meal;
}
