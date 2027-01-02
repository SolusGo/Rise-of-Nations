namespace Sovereign.Core;

public sealed partial class Simulation
{
    // The two ends still need people. Reconsider only empty domestic factory
    // orders. A loaded worker must finish the trip even if the line reopens.
    private void ReviewFactoryCarriers(Nation nation, Citizen[] people)
    {
        foreach (var worker in people)
        {
            if (worker.Freight is not { TreatyId: 0, Loaded: false } order || worker.Cargo > 0 ||
                !State.Buildings.TryGetValue(order.Origin, out var from) ||
                !State.Buildings.TryGetValue(order.Destination, out var to) ||
                from.Nation != nation.Id || to.Nation != nation.Id ||
                to.Kind != BuildingKind.FreightStation && Rules.Buildings[to.Kind].Recipe is null) continue;
            if (LocalStock(to, order.Material) < order.Target - .05f &&
                LocalStock(from, order.Material) > order.Reserve + .05f) continue;
            Release(worker);
            worker.WorkOrder = WorkerOrder.Automatic;
        }
    }

    private void MaintainDomesticRail(Nation nation, Building[] stores, Citizen[] people)
    {
        foreach (var line in State.Railways.Values)
        {
            if (line.Nation != nation.Id || line.Closed || line.Construction < 1 || !DomesticRail(line)) continue;
            if (line.Health < 35)
                MaintainTrack(nation, line, people);
            if (DispatchTrack(line) is not { } track || !State.Trains.Values.Any(t => t.Line == line.Id)) continue;
            // Keep a reserve at BOTH platforms so even an empty returning
            // locomotive is able to get home when the factory is stocked.
            float fuel = RailFuel(track.Length);
            FuelStation(State.Buildings[line.From], fuel);
            FuelStation(State.Buildings[line.To], fuel);
        }

        void FuelStation(Building stop, float cost)
        {
            if (LocalStock(stop, Resource.Fuel) >= 2 * cost) return;
            var source = stores.Where(s => s.Complete && s.Kind != BuildingKind.FreightStation &&
                    LocalStock(s, Resource.Fuel) >= 4 * cost + 6)
                .OrderBy(s => s.Position.DistanceTo(stop.Position)).ThenBy(s => s.Id).FirstOrDefault();
            if (source is not null)
                FeedStation(nation, people, source, stop, Resource.Fuel, 6, 4 * cost);
        }
    }

    // Repair bills use the same local depots as construction. Orders only
    // move stock. The station crew checks and pays the live bill on arrival.
    private void MaintainTrack(Nation country, RailLine line, Citizen[]? people = null)
    {
        if (!country.Computer || country.Administration.Paused || line.Closed || line.Nation != country.Id ||
            line.Construction < 1 || line.Health >= 35 || !RailStation(country.Id, line.From)) return;
        var platform = State.Buildings[line.From];
        if (OnDuty(platform) && RailBudgetReady(country, platform, RailRepairCost(line), people))
            RepairRail(country.Id, line.Id);
    }

    private bool FeedStation(Nation nation, Citizen[] people, Building from, Building to,
        Resource material, float reserve, float target)
    {
        if (people.Any(p => p.Freight is { } job && job.Destination == to.Id && job.Material == material))
            return true;
        var carrier = IndustrialHauler(nation, people, from, to);
        return carrier is not null && AssignFreight(nation.Id, [carrier.Id], from.Id, to.Id, material, reserve, target) > 0;
    }

    private Citizen? IndustrialHauler(Nation nation, Citizen[] people, Building from, Building to)
    {
        // A fully staffed destination can be idle for lack of a single
        // delivery. Let one of its own hands fetch it without closing it.
        bool Spare(Building site) => site.Complete &&
            (site.Kind == BuildingKind.FreightStation || Rules.Buildings[site.Kind].Recipe is not null) &&
            Workers(site.Id) > Math.Max(1, site.MinimumWorkers);
        return people.Where(p => CanOrder(p, nation.Id) && p.WorkOrder == WorkerOrder.Automatic &&
                p.Cargo <= .001f && !p.Moving && p.Id != nation.Leader?.Citizen && p.Supply is null &&
                p.Migration is null && p.StrikeUntilDay <= Day && p.Resupply is null &&
                (p.Workplace == 0 || p.Workplace == to.Id && Spare(to) || p.Workplace == from.Id && Spare(from)))
            .OrderBy(p => p.Workplace == 0 ? 0 : 1).ThenBy(p => p.Position.DistanceTo(from.Position))
            .ThenBy(p => p.Id).FirstOrDefault();
    }

    // A loaded train can bring its origin below the investment threshold.
    // Avoid a duplicate cross-town walk. Give an unstaffed arrival platform
    // one day to unload before allowing the road fallback again.
    private bool FactoryDeliveryPending(Building source, Building factory, Resource material, float amount)
    {
        if (source.Kind != BuildingKind.FreightStation) return false;
        foreach (var train in State.Trains.Values)
        {
            if (train.Material != material || train.Load < amount || train.TreatyId != 0 ||
                train.Moving == train.Returning || !train.Moving && Tick - train.ReadySince >= Rules.TickRate * Rules.SecondsPerDay ||
                !State.Railways.TryGetValue(train.Line, out var line) || line.From != source.Id || line.Closed ||
                !RailStation(factory.Nation, line.To)) continue;
            var distance = State.Buildings[line.To].Position.DistanceTo(factory.Position);
            if (distance <= 18 && distance < source.Position.DistanceTo(factory.Position)) return true;
        }
        return false;
    }

    // Only borrow the difference from distant depots. Keep normal road
    // deliveries available while the station is awaiting track materials.
    private bool RailBudgetReady(Nation country, Building origin, Dictionary<Resource, float> budget, Citizen[]? people = null)
    {
        int id = country.Id;
        var door = BuildingEntrance(origin);
        if (CanPayNearby(id, budget, door)) return true;
        if (!country.Computer || country.Administration.Paused || !country.CanAfford(budget) ||
            ProjectShipment(id, nameof(BuildingKind.FreightStation), door, budget, origin) is not { } trip) return false;
        people ??= State.Citizens.Values.Where(p => p.Nation == id && p.Health > 0).ToArray();
        if (people.Any(p => p.Freight is { } route && route.Destination == origin.Id &&
            budget.ContainsKey(route.Material))) return false;
        var source = State.Buildings[trip.Origin];
        if (IndustrialHauler(country, people, source, origin) is { } carrier && carrier.PendingTasks is not { Count: > 0 } &&
            carrier.AgentMission == 0 && carrier.Court == null && carrier.IslandCamp == 0 &&
            TravelRoute(carrier.Position, Entrance(source, carrier.Id), id).Count > 0 &&
            AssignFreight(id, [carrier.Id], source.Id, origin.Id, trip.Material, 0, trip.Target) == 1)
            carrier.Freight!.RailWorks = true;
        return false;
    }

    // Delivered fuel can feed a factory only after both legs of the service
    // are covered. Protect outbound and return departures at shared stations.
    private float FactoryPickupReserve(Building store, Resource material)
    {
        if (material != Resource.Fuel || store.Kind != BuildingKind.FreightStation)
            return Math.Max(3, TransferReserve(store, material));
        float keep = 3;
        foreach (var line in State.Railways.Values)
        {
            if (line.Nation != store.Nation || line.Closed || line.From != store.Id && line.To != store.Id ||
                line.Construction < 1 || !State.Trains.Values.Any(t => t.Line == line.Id)) continue;
            keep = Math.Max(keep, 2 * RailFuel(DispatchTrack(line)?.Length ?? line.Length));
        }
        return keep;
    }

    // Estimate 40 units as four walks versus one train and four short
    // feeder journeys. Require the labour saving to pay back the track
    // and engine over a season of repeated deliveries.
    private bool TryIndustrialRail(Nation nation, Building[] buildings, Citizen[] people, Building source,
        Building factory, Resource goods, float amount)
    {
        float distance = source.Position.DistanceTo(factory.Position);
        if (distance < 18 || LocalStock(source, goods) < Math.Max(16, 4 * amount) ||
            goods == Resource.Gold || nation.Amount(Resource.Fuel) < 8) return false;
        // The train cannot consume the factory's entire consignment just
        // getting there. Keep the last mile and short supplies on the road.
        if (goods == Resource.Fuel && (source.Kind == BuildingKind.FreightStation ||
            FactoryStock(source, goods) < 24 + 4 * RailFuel(distance))) return false;
        var stops = buildings.Where(b => b.Kind == BuildingKind.FreightStation).ToArray();
        Building? Nearest(Building b) => stops.Where(s => s.Position.DistanceTo(b.Position) <= 18)
            .OrderBy(s => s.Position.DistanceTo(b.Position)).ThenBy(s => s.Id).FirstOrDefault();
        var first = Nearest(source);
        var last = Nearest(factory);
        if (first is null || last is null)
        {
            // Don't crowd a capital or compete with emergency construction.
            if (distance >= 54 && distance <= 210 && people.Length >= 48 && stops.Length < 4 &&
                !buildings.Any(b => !b.Complete) && nation.Amount(Resource.Gold) >= 110 &&
                nation.Amount(Resource.Steel) >= 70 + .31f * distance && nation.Amount(Resource.Tools) >= 26 &&
                nation.Amount(Resource.Wood) >= 180 && nation.Amount(Resource.Stone) >= 115)
                Plan(nation, BuildingKind.FreightStation, first is null ? source.Position : factory.Position);
            return false;
        }
        if (first == last || !first.Complete || !last.Complete) return false;
        int id = nation.Id;
        var line = State.Railways.Values.FirstOrDefault(r => r.From == first.Id && r.To == last.Id && r.Nation == id);
        if (line is null)
        {
            if (nation.Amount(Resource.Gold) < 55 || !OnDuty(first) || !OnDuty(last)) return false;
            var plan = SurveyRail(id, first.Id, last.Id);
            if (plan.Problem is not null) return false;
            float approaches = source.Position.DistanceTo(first.Position) + factory.Position.DistanceTo(last.Position);
            float secondsSaved = 8 * (distance - approaches) / Rules.WalkingSpeed - 2 * plan.Length / 13;
            var budget = new Dictionary<Resource, float>(plan.Cost);
            foreach (var (item, cost) in LocomotiveCost) budget[item] = budget.GetValueOrDefault(item) + cost;
            if (secondsSaved * 12 < budget.Values.Sum() || !CanRunRoundTrip(first, last, plan.Length, buildings) ||
                !RailBudgetReady(nation, first, budget, people)) return false;
            return BuildRail(id, first.Id, last.Id) is null;
        }
        if (line.Closed || !OnDuty(first) || !OnDuty(last)) return false;
        if (line.Construction < 1) return true;
        if (DispatchTrack(line) is not { } track) return false;
        var train = State.Trains.Values.FirstOrDefault(t => t.Line == line.Id && t.Material == goods && t.TreatyId == 0);
        if (train is null)
        {
            if (nation.Amount(Resource.Gold) < 45 || !CanRunRoundTrip(first, last, track.Length, buildings) ||
                !RailBudgetReady(nation, first, LocomotiveCost, people) ||
                CommissionTrain(id, line.Id, goods, goods == Resource.Fuel ? Math.Max(3, RailFuel(track.Length)) : 3) is not null) return false;
        }
        else if (train.Load > 0) return true;
        if (!CanRunRoundTrip(first, last, track.Length, buildings)) return false;
        float fuel = goods == Resource.Fuel ? RailFuel(track.Length) : 0;
        float reserve = train?.Reserve ?? Math.Max(3, fuel);
        if (source == first || FactoryStock(first, goods) >= amount + reserve + fuel) return true;
        return FeedStation(nation, people, source, first, goods, 4, Math.Max(24, 6 * amount) + fuel * 2);
    }

    private bool CanRunRoundTrip(Building first, Building last, float length, Building[] buildings)
    {
        float cost = RailFuel(length);
        if (LocalStock(first, Resource.Fuel) >= cost && LocalStock(last, Resource.Fuel) >= cost) return true;
        return buildings.Any(b => b.Complete && b.Kind != BuildingKind.FreightStation &&
            LocalStock(b, Resource.Fuel) >= 8 * cost + 6);
    }
}
