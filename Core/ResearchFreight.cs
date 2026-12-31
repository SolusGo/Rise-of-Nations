namespace Sovereign.Core;

public sealed record ProjectLoad(string Project, Resource Material, float Quantity, int Origin, int Destination, float Target);

public sealed partial class Simulation
{
    // Scholars still pay the full cost from stores they can actually walk to.
    // A plan is only an instruction to carry existing uncommitted stock.
    public ProjectLoad? NextResearchLoad(int nation)
    {
        var country = State.Nations[nation];
        if (country.Research.Queue.FirstOrDefault() is not string project ||
            State.Citizens.Values.Any(p => p.Nation == nation && p.Health > 0 && p.Freight?.ResearchProject == project))
            return null;
        return PrepareResearchLoad(country, project);
    }

    private ProjectLoad? PrepareResearchLoad(Nation nation, string project, IEnumerable<Citizen>? candidates = null)
    {
        var programme = nation.Research;
        int id = nation.Id;
        if (!HasLocalInventories || programme.Paused || programme.Funded.Contains(project) ||
            programme.Completed.Contains(project) || !Rules.Technologies.TryGetValue(project, out var rule) ||
            (!HasAges&&!rule.Cost.Keys.Any(Industrial)) || rule.Requires.Any(key => !programme.Completed.Contains(key)) ||
            !nation.CanAfford(StudyCost(id,project)) || !(candidates ?? State.Citizens.Values)
                .Any(person => person.Nation == id && StaffedTier(person) >= rule.Facility)) return null;

        return ProjectShipment(id, project, ResearchLocation(id, rule.Facility), StudyCost(id,project));
    }

    private static bool Industrial(Resource kind) => kind is Resource.Tools or Resource.Steel or Resource.Fuel;

    // Count the same walking catchment and construction reservations used
    // when paying. A rail project receives its cargo at the actual platform.
    private ProjectLoad? ProjectShipment(int id, string project, Point here, Dictionary<Resource, float> costs,
        Building? platform = null)
    {
        ProjectLoad? next = null;
        // A project quote does not issue orders. Read existing loads once, in
        // citizen order, including foreign carriers headed for these depots.
        // Discard the lookup before the next quote or assignment.
        ILookup<(int Destination, Resource Material), float>? loads = null;
        float Arriving(int depot, Resource material)
        {
            loads ??= State.Citizens.Values.Where(p => p.Health > 0 && p.Freight is { Loaded: true })
                .ToLookup(p => (p.Freight!.Destination, p.Freight.Material), p => p.Cargo);
            float quantity = loads[(depot, material)].Sum();
            System.Diagnostics.Debug.Assert(quantity == InboundFreight(depot, material));
            return quantity;
        }
        foreach (var (material, cost) in costs.OrderBy(item => item.Key))
        {
            if (material == Resource.Gold) continue;
            float missing = cost - AvailableNearby(id, material, here);
            if (missing <= .001f) continue;
            if (!HasAges&&platform == null && !Industrial(material)) return null;

            var depots = ReviewSites(id).Where(b => b.Nation == id && DepotCapacity(b, material) > 0).ToArray();
            var nearby = depots.Where(b => StoreReachable(id, here, BuildingEntrance(b), LocalReach))
                .OrderBy(b => b.Kind is BuildingKind.TownHall or BuildingKind.Warehouse ? 0 : 1)
                .ThenBy(b => b.Position.DistanceTo(here)).ThenBy(b => b.Id).ToArray();
            float incoming = nearby.Sum(b => Arriving(b.Id, material) + InboundRail(b.Id, material));
            missing -= incoming;
            if (missing <= .001f) continue;
            // Check every ingredient before committing an AI to this project.
            // Prefer a single source but allow several small deliveries.
            bool possible = false;
            foreach (var store in nearby)
            {
                if (platform != null && store != platform) continue;
                float expected = LocalStock(store, material) + Arriving(store.Id, material) + InboundRail(store.Id, material);
                if (DepotCapacity(store, material) < expected + missing) continue;
                var candidates = depots.Except(nearby).Where(b => FactoryStock(b, material) > .05f)
                    .OrderByDescending(b => FactoryStock(b, material) >= missing)
                    .ThenBy(b => b.Position.DistanceTo(store.Position)).ThenBy(b => b.Id);
                float available = 0;
                Building? first = null;
                foreach (var source in candidates)
                {
                    if (TravelRoute(BuildingEntrance(source), BuildingEntrance(store), id).Count == 0) continue;
                    first ??= source;
                    available += FactoryStock(source, material);
                    if (available < missing - .001f) continue;
                    float quantity = Math.Min(Math.Max(.1f, missing), FactoryStock(first, material));
                    next ??= new ProjectLoad(project, material, quantity, first.Id, store.Id, expected + quantity);
                    possible = true;
                    break;
                }
                if (possible) break;
            }
            if (!possible) return null;
        }
        return next;
    }

    public bool SendResearchLoad(int nation, int worker, ProjectLoad plan)
    {
        if (NextResearchLoad(nation) != plan || !State.Citizens.TryGetValue(worker, out var person) ||
            !CanOrder(person, nation) || person.Cargo > .001f || person.Supply != null || person.Resupply != null ||
            person.Freight != null || person.PendingTasks is { Count: > 0 } || person.Migration != null ||
            person.Court != null || person.Moving || person.WorkOrder is not (WorkerOrder.Hold or WorkerOrder.Automatic) ||
            person.Workplace != 0 && !State.Nations[nation].Computer ||
            TravelRoute(person.Position, BuildingEntrance(State.Buildings[plan.Origin]), nation).Count == 0 ||
            AssignFreight(nation, [worker], plan.Origin, plan.Destination, plan.Material, 0, plan.Target) == 0)
            return false;
        person.Freight!.ResearchProject = plan.Project;
        return true;
    }

    private bool NeedsResearchDelivery(int nation, string project, FreightOrder trip)
    {
        var country = State.Nations[nation];
        var programme = country.Research;
        if (programme.Paused || country.Computer && country.Administration.Paused ||
            programme.Queue.FirstOrDefault() != project || programme.Funded.Contains(project) ||
            !Rules.Technologies.TryGetValue(project, out var rule) || ResearchStaff(nation, rule.Facility) == 0 ||
            !State.Buildings.TryGetValue(trip.Destination, out var depot) ||
            LocalStock(depot, trip.Material) >= trip.Target - .001f) return false;
        var here = ResearchLocation(nation, rule.Facility);
        return StoreReachable(nation, here, BuildingEntrance(depot), LocalReach) &&
            AvailableNearby(nation, trip.Material, here) < rule.Cost.GetValueOrDefault(trip.Material) - .001f;
    }

    private void EndResearchDelivery(Citizen worker)
    {
        bool restore = worker.Freight?.ReturnToAutomation == true;
        Release(worker);
        worker.WorkOrder = restore || State.Nations[worker.Nation].Computer ? WorkerOrder.Automatic : WorkerOrder.Hold;
    }

    private void PlanResearchFreight(Nation nation, Citizen[] people, StrategicPlan strategy)
    {
        if (!HasLocalInventories || !nation.Computer || nation.Administration.Paused ||
            nation.Research.Paused || FoodPressure(nation, people.Length) ||
            people.Any(p => p.Freight?.ResearchProject != null)) return;
        bool queued = nation.Research.Queue.Count > 0;
        IEnumerable<string> options = queued ? nation.Research.Queue.Take(1) :
            Rules.Technologies.Keys.Where(key => !nation.Research.Completed.Contains(key))
                .OrderBy(key => Rules.Technologies[key].Work).ThenBy(key => key, StringComparer.Ordinal);
        foreach (string project in options)
        {
            if (HasAges&&(!queued||Availability(nation.Id,project).Problem!=null)||
                !HasAges&&nation.Amount(Resource.Gold) < strategy.GoldReserve + Rules.Technologies[project].Cost.GetValueOrDefault(Resource.Gold) ||
                PrepareResearchLoad(nation, project, people) is not { } plan) continue;
            var worker = IndustrialHauler(nation, people, State.Buildings[plan.Origin], State.Buildings[plan.Destination]);
            if (worker == null || !queued && QueueTechnology(nation.Id, project) != null) continue;
            if (!SendResearchLoad(nation.Id, worker.Id, plan) && !queued) RemoveTechnology(nation.Id, project);
            return;
        }
    }
}
