namespace Sovereign.Core;

public sealed partial class Simulation
{
    private bool FoodPressure(Nation nation, int population)
    {
        float reserve = FoodDays(nation.Id, population);
        return population > 0 && (nation.MealCoverage < .97f || reserve < 4 ||
            population >= 12 && reserve < 14 && nation.Production[(int)Resource.Food] < population * Rules.Meal * .90f);
    }

    // A home can be close to a warehouse in a straight line, yet beyond
    // the daily walk once walls, water or surrounding buildings intervene.
    private bool MealAccess(int nation, Point door, IEnumerable<Building> sites)
    {
        foreach (var site in sites)
        {
            if (site.Nation != nation || !site.Complete || site.Health <= 0 ||
                DepotCapacity(site, Resource.Food) <= 0 || SettlementOf(site)?.OccupyingNation != null) continue;
            if (StoreReachable(nation, door, BuildingEntrance(site), LocalReach)) return true;
        }
        return false;
    }

    private void RestoreMealAccess(Nation n, FoodPolicy policy, float days)
    {
        if (!HasLocalInventories || !n.Computer || !n.ConstructionAutomation || n.Administration.Paused ||
            !policy.Automation || !policy.Distribute || !policy.Build || n.MealCoverage >= .999f || days < 2 ||
            n.SeatLostDay > 0 || n.Exile != null || n.AbsorbedBy != null || (Day + n.Id) % 3 != 0) return;
        var sites = ReviewSites(n.Id);
        if (sites.Any(b => b.Nation == n.Id && !b.Complete && b.Kind is BuildingKind.Farmhouse or BuildingKind.Warehouse)) return;
        int last = 0;
        foreach (var c in ReviewRoster(n.Id))
        {
            if (c.Nation != n.Id || c.Health <= 0 || c.MealDeficit < .01f || EatsProvisions(c) ||
                c.Home == 0 || c.Home == last || !State.Buildings.TryGetValue(c.Home, out var house) ||
                house.Nation != n.Id || !house.Complete || house.Health <= 0) continue;
            last = c.Home;
            var door = BuildingEntrance(house);
            if (MealAccess(n.Id, door, sites)) continue;
            // Only commission a real depot. The existing freight service
            // must still find a porter, load food and deliver it there.
            var focus = Point.Lerp(door, n.Capital, .34f);
            if (Plan(n, BuildingKind.Farmhouse, focus, true, door))
                n.PlanningNote = $"Building a food depot within walking distance of home #{house.Id}";
            return;
        }
    }

    internal void ReviewFoodReserve(Nation nation, Citizen[] people, Building[] sites)
    {
        // An ageing country may have plenty of savings but too few hands.
        // Return at most one working-age home guard per review to a vacant farm.
        if (!nation.Computer || FoodDays(nation.Id, people.Length) >= 4 ||
            !sites.Any(s => s.Complete && s.Kind == BuildingKind.Farm && s.CropStock > 5 && Workers(s.Id) < StaffingLimit(s)) ||
            people.Count(p => CanOrder(p, nation.Id)) * 3 >= people.Length ||
            people.Count(p => p.Unit is not null && p.Embarked == 0) <= Math.Max(3, people.Length / 30) ||
            FindEnemy(nation.Id, nation.Capital, 49, true) is not null) return;
        var guard = people.Where(p => p.Unit is not null && p.Embarked == 0 && !p.ManualMilitaryOrder &&
                p.Age < Rules.RetirementAge && !p.Moving && p.Activity == Activity.Guarding &&
                p.Company == 0 && nation.Operation?.Participants?.Contains(p.Id) != true &&
                p.Position.DistanceTo(nation.Capital) < 35)
            .OrderBy(p => p.Experience).ThenBy(p => p.Id).FirstOrDefault();
        if (guard is not null && FindEnemy(nation.Id, guard.Position, 24, true) is null &&
            Demobilise(nation.Id, [guard.Id]) == 1)
            nation.PlanningNote = $"Released {guard.PersonalName} to help fill vacant farm jobs";
    }

    private void ReviewHarvestShifts(Nation nation, Building[] sites, Citizen[] people, bool relief)
    {
        int active = 0;
        foreach (var worker in people)
        {
            if (worker.HarvestShiftEnds == 0) continue;
            if (worker.WorkOrder != WorkerOrder.Gather || worker.GatherTarget is not GatherSource task)
            {
                worker.HarvestShiftEnds = 0;
                continue;
            }
            if (relief && Day < worker.HarvestShiftEnds && State.Buildings.TryGetValue(task.Farm, out var field) &&
                field.Nation == nation.Id && field.Health > 0 && field.CropStock >= 2)
            {
                active++;
                continue;
            }
            // Finish a loaded trip before going back into the automatic job pool.
            if (worker.Cargo > 0) { active++; continue; }
            Release(worker);
            worker.WorkOrder = WorkerOrder.Automatic;
            worker.GatherTarget = null;
        }
        if (!relief) return;
        bool crisis = FoodDays(nation.Id, people.Length) < 1.5f &&
            (people.Length >= 100 || nation.MealCoverage < .8f && people.Any(person => person.Hunger > 75));
        bool emergency = HasLocalInventories && FoodDays(nation.Id, people.Length) < 1.5f && nation.MealCoverage < .97f;
        int need = Math.Min(4, people.Length / (crisis || emergency ? 8 : 10) - active);
        if (need <= 0) return;
        var helpers = people.Where(worker => CanOrder(worker, nation.Id) && worker.Workplace == 0 &&
                worker.WorkOrder == WorkerOrder.Automatic && worker.Cargo == 0 && (!worker.Moving || crisis && worker.TrafficWait >= 24) &&
                worker.Activity == Activity.Idle && worker.PendingTasks is not { Count: > 0 } && worker.Migration is null &&
                worker.StrikeUntilDay <= Day && worker.Id != nation.Leader?.Citizen && (worker.RestedDay >= Day - 2 || crisis))
            .Skip(emergency ? 0 : 4).Take(need).ToArray();
        // A small town can have ripe fields but no unemployed reserve.
        // Borrow auxiliary hands, leaving a worker at each producing site.
        if (emergency && helpers.Length < need)
        {
            var reliefHands = people.Where(p => CanOrder(p, nation.Id) && p.WorkOrder == WorkerOrder.Automatic &&
                    p.Id != nation.Leader?.Citizen && p.Cargo == 0 && p.Migration is null && p.Supply is null &&
                    p.StrikeUntilDay <= Day && p.PendingTasks is not { Count: > 0 } && p.IslandCamp == 0 &&
                    State.Buildings.TryGetValue(p.Workplace, out var job) && job.Complete &&
                    job.Kind is BuildingKind.LumberCamp or BuildingKind.Quarry or BuildingKind.IronMine or BuildingKind.Marketplace)
                .GroupBy(p => p.Workplace).SelectMany(group => group.Skip(1))
                .Take(need - helpers.Length);
            helpers = helpers.Concat(reliefHands).ToArray();
        }
        if (helpers.Length == 0) return;
        var fields = sites.Where(site => site.Kind == BuildingKind.Farm && site.Complete && site.CropStock >= 12).ToArray();
        var assigned = people.Where(worker => worker.HarvestShiftEnds != 0 && worker.GatherTarget is not null)
            .GroupBy(worker => worker.GatherTarget!.Value.Farm).ToDictionary(group => group.Key, group => group.Count());
        foreach (var helper in helpers)
        {
            var field = fields.Where(plot => assigned.GetValueOrDefault(plot.Id) < 4 && SameShore(helper.Position, plot.Position))
                .OrderBy(plot => assigned.GetValueOrDefault(plot.Id) + (crisis ? plot.Position.DistanceTo(helper.Position) / 9 : 0))
                .ThenBy(plot => plot.Position.DistanceTo(helper.Position)).ThenBy(plot => plot.Id).FirstOrDefault();
            if (field is null) continue;
            if (OrderWorkers(nation.Id, [helper.Id], field.Position, SourceForBuilding(field)) == 0) continue;
            assigned[field.Id] = assigned.GetValueOrDefault(field.Id) + 1;
            helper.HarvestShiftEnds = Day + 3;
        }
    }

    private void RedirectHarvest(Citizen person)
    {
        if (person.Position.DistanceTo(person.Destination) <= .7f ||
            !State.Nations[person.Nation].Computer) return;
        bool saturated = !HasLocalInventories && person.WorkOrder == WorkerOrder.Automatic &&
            NationalStoreFull(person.Nation, person.CargoKind);
        var options = _sites.Around(person.Position, 44).Where(site => site.Id != person.Storehouse &&
            (!saturated || PlatformRoom(site, person)) &&
            site.Nation == person.Nation && site.Health > 0 && site.Complete &&
            site.Position.DistanceTo(person.Position) <= 44 &&
            (HasLocalInventories ? DepotCapacity(site, person.CargoKind) - LocalStock(site, person.CargoKind) >= person.Cargo :
                Rules.Buildings[site.Kind].Storage > 0 || Rules.Buildings[site.Kind].DropOff == person.CargoKind))
            .OrderBy(site => site.Position.DistanceTo(person.Position)).ThenBy(site => site.Id).Take(6).ToArray();
        // Several depots can share the same first waypoint. After an extended
        // delay, try to leave the queue before routing to another entrance.
        Point? bypass = options.Length > 0 && person.WorkOrder == WorkerOrder.Automatic &&
            Time - person.NextAction >= 8 * Rules.SecondsPerDay && person.Moving
            ? HarvestExit(person) : null;
        // Rotating the alternatives breaks a loop between the two nearest stores when
        // both approaches share the same bottleneck. Try at most three paths per day.
        for (int i = 0; i < Math.Min(3, options.Length); i++)
        {
            var site = options[(person.Id + Day + i) % options.Length];
            var door = Entrance(site, person.Id);
            var route = TravelRoute(bypass ?? person.Position, door, person.Nation);
            if (route.Count == 0)
            {
                // Keep the ordinary fallback even with only one other store.
                if (bypass is not null && options.Length == 1)
                    route = TravelRoute(person.Position, door, person.Nation);
                bypass = null;
                if (route.Count == 0) continue;
            }
            if (bypass is Point exit) route.Insert(0, exit);
            person.Storehouse = site.Id;
            FollowRoute(person, door, route);
            return;
        }
    }

    private Point? HarvestExit(Citizen worker)
    {
        Point start = worker.Position;
        Point blocked = worker.Path[worker.Waypoint];
        if (blocked.DistanceTo(start) > 5) return null;
        var obstacle = TravelBarrier(worker.Nation);
        Point? best = null;
        float space = blocked.DistanceTo(start) + .5f;
        for (int i = 0; i < 16; i++)
        {
            Point stride = Point.Polar(i * MathF.Tau / 16, .44f);
            for (int step = 1; step <= 10; step++)
            {
                Point point = start + stride * step;
                if (!RoomToStep(worker, point)) break;
                if (step < 4) continue;
                float score = point.DistanceTo(blocked);
                if (score > space && Navigation.Clear(start, point, obstacle))
                {
                    space = score;
                    best = point;
                }
            }
        }
        return best;
    }

    // Developed capitals can exhaust every legal placement in the normal
    // construction spiral while still having fertile ground near their depots.
    private bool PlanFoodRecovery(Nation nation, Building[] sites, int population)
    {
        var fields = sites.Where(site => site.Kind == BuildingKind.Farm && site.Complete).ToArray();
        if (fields.Length < 3) return false;
        var mills = sites.Where(site => site.Kind == BuildingKind.Windmill).ToArray();
        float reach = Rules.Buildings[BuildingKind.Windmill].ProcessingRange;
        var unserved = fields.Where(field => Workers(field.Id) > 0 &&
            mills.All(mill => mill.Position.DistanceTo(field.Position) > reach)).ToArray();
        var depots = sites.Where(site => site.Complete && (site.Kind == BuildingKind.Farmhouse ||
            Rules.Buildings[site.Kind].Storage > 0)).ToArray();
        if (depots.Length == 0) return false;
        float turn = RandomInt(nation.Id * 1103 + (int)Tick, 628) * .01f;
        if (unserved.Length >= 2 && nation.CanAfford(Rules.Buildings[BuildingKind.Windmill].Cost))
        {
            var centre = unserved.OrderByDescending(plot => unserved.Count(other =>
                    plot.Position.DistanceTo(other.Position) <= reach)).ThenBy(plot => plot.Id).First();
            var positions = Enumerable.Range(0, 36).Select(i => centre.Position + Point.Polar(turn + i * 2.399963f, 8 + i * .38f))
                .Select(p => (At: p, Served: unserved.Count(field => field.Position.DistanceTo(p) <= reach)))
                .Where(candidate => candidate.Served >= 2).OrderByDescending(candidate => candidate.Served);
            foreach (var candidate in positions)
                if (Fund(BuildingKind.Windmill, candidate.At)) return true;
        }

        int limit = Math.Clamp((population + 14) / 15 + 2, 3, 24);
        if (fields.Length >= limit || !nation.CanAfford(Rules.Buildings[BuildingKind.Farm].Cost)) return false;
        Point? best = null;
        float high = float.NegativeInfinity;
        for (int i = 0; i < 64; i++)
        {
            var depot = depots[i % depots.Length];
            Point point = depot.Position + Point.Polar(turn + i * 2.399963f, 9 + i % 17);
            float distance = depots.Min(stop => stop.Position.DistanceTo(point));
            float score = Terrain.Fertility(point) * 20 - distance +
                (mills.Any(mill => mill.Position.DistanceTo(point) <= reach) ? 6 : 0);
            if (score <= high || PlacementProblem(nation.Id, BuildingKind.Farm, point, false) is not null) continue;
            high = score;
            best = point;
        }
        return best.HasValue && Fund(BuildingKind.Farm, best.Value);

        bool Fund(BuildingKind kind, Point point)
        {
            if (PlacementProblem(nation.Id, kind, point, false) is not null ||
                HasLocalInventories && !CanPayNearby(nation.Id, Rules.Buildings[kind].Cost, point) ||
                !Place(nation.Id, kind, point, out _)) return false;
            var project = State.Buildings.Values.Last();
            project.Priority = 1;
            Record(HistoricalEventKind.Strategy, nation.Id, project.Id, Rules.Buildings[kind].Name, point,
                kind == BuildingKind.Windmill ? "Food shortage. Improve the harvest of nearby working fields." :
                    "Food shortage. Expand production along an existing depot route.");
            return true;
        }
    }

    private Building? RemoteFoodPlot(Building[] sites)
    {
        var depots = sites.Where(site => site.Kind == BuildingKind.Farmhouse ||
            site.Complete && Rules.Buildings[site.Kind].Storage > 0).ToArray();
        return sites.Where(site => site.Complete && site.Kind is BuildingKind.Farm or BuildingKind.Pasture)
            .Select(site => (Site: site, Distance: depots.Select(depot => site.Position.DistanceTo(depot.Position))
                .DefaultIfEmpty(float.MaxValue).Min()))
            .Where(plot => plot.Distance > 16)
            .OrderByDescending(plot => plot.Distance).ThenBy(plot => plot.Site.Id)
            .Select(plot => plot.Site).FirstOrDefault();
    }
}
