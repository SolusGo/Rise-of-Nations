namespace Sovereign.Core;

public sealed record StationLink(FreightStop Stop, bool Loading, int Site, float Distance, float Available,
    int Carrier, string? Problem, bool Dedicated);

public sealed record TrackRepair(string Supplies, string Advice, ProjectLoad? Load = null, int Carrier = 0);

public sealed partial class Simulation
{
    // Show both ends of an actual domestic service. These are ordinary freight
    // routes, so closing the track does not discard or teleport a carried load.
    public IEnumerable<StationLink> StationLinks(int nation, int trainId)
    {
        if (!HasLocalInventories || !State.Trains.TryGetValue(trainId, out var train) || train.TreatyId != 0 ||
            !State.Railways.TryGetValue(train.Line, out var line) || line.Nation != nation || !DomesticRail(line)) yield break;
        var origin = State.Buildings[line.From];
        var arrival = State.Buildings[line.To];
        var goods = train.Material;
        float fuel = goods == Resource.Fuel ? 2 * RailFuel(DispatchTrack(line)?.Length ?? line.Length) : 0;
        foreach (var site in State.Buildings.Values)
        {
            if (site.Nation != nation || !site.Complete || site.Health <= 0 || DepotCapacity(site, goods) <= 0) continue;
            var recipe = Rules.Buildings[site.Kind].Recipe;
            bool loading = recipe?.Product == goods;
            float target;
            if (loading) target = train.Reserve + 42 + fuel;
            else if (recipe != null && recipe.Inputs.TryGetValue(goods, out float amount)) target = 5 * amount;
            else if (site.Kind == BuildingKind.Marketplace && goods is Resource.Textiles or Resource.Food) target = 24;
            else continue;
            var from = loading ? site : arrival;
            var to = loading ? origin : site;
            float keep = loading ? 3 : fuel > 0 ? Math.Max(fuel, FactoryPickupReserve(arrival, goods)) : 0;
            var stop = new FreightStop(from.Id, to.Id, goods, keep, Math.Min(target, DepotCapacity(to, goods)));
            static bool Same(FreightStop a, FreightStop b) =>
                a.Material == b.Material && a.Origin == b.Origin && a.Destination == b.Destination;
            var carrier = State.Citizens.Values.FirstOrDefault(c => c.Nation == nation && c.Health > 0 &&
                c.Freight is { TreatyId: 0 } job && (job.Stops?.Any(s => Same(stop, s)) == true ||
                    job.Origin == from.Id && job.Destination == to.Id && job.Material == goods));
            var existing = carrier?.Freight?.Stops;
            bool dedicated = existing is [var current] && Same(stop, current);
            if (dedicated) stop = existing![0];
            var issue = TravelRoute(BuildingEntrance(from), BuildingEntrance(to), nation).Count == 0
                ? "No walking route between these doors." : null;
            yield return new(stop, loading, site.Id, from.Position.DistanceTo(to.Position),
                Math.Max(0, FreightDemand(from, to, goods, stop.Reserve, stop.Target)), carrier?.Id ?? 0, issue, dedicated);
        }
    }

    public string? ConnectStation(int nation, int trainId, int site)
    {
        var link = StationLinks(nation, trainId).FirstOrDefault(l => l.Site == site);
        if (link == null) return "Check the service and ownership of both buildings.";
        if (link.Carrier != 0) return "A worker already serves this route.";
        if (link.Problem != null) return link.Problem;
        var from = State.Buildings[link.Stop.Origin];
        var to = State.Buildings[link.Stop.Destination];
        var worker = StationWorker(nation, from, to);
        if (worker == null) return "An idle worker on automatic orders must be able to walk to both doors.";
        return AssignFreightRoute(nation, [worker.Id], [link.Stop], false) == 1 ? null : "Could not assign this route.";
    }

    private Citizen? StationWorker(int nation, Building from, Building to)
    {
        var country = State.Nations[nation];
        return AvailableHousingBuilders(nation, 0).Where(c => c.Id != country.Leader?.Citizen &&
                c.Migration == null && c.Supply == null && c.AgentMission == 0 && c.Court == null &&
                c.IslandCamp == 0 && c.StrikeUntilDay <= Day)
            .OrderBy(c => c.Position.DistanceTo(from.Position)).ThenBy(c => c.Id)
            .FirstOrDefault(c => TravelRoute(c.Position, Entrance(from, c.Id), nation).Count > 0 &&
                TravelRoute(Entrance(from, c.Id), Entrance(to, c.Id), nation).Count > 0);
    }

    public TrackRepair? RepairSupplies(int nation, int id)
    {
        if (!HasLocalInventories || !State.Railways.TryGetValue(id, out var line) || line.Nation != nation ||
            line.Health >= 100 || line.Construction < 1 || !RailStation(nation, line.From)) return null;
        var station = State.Buildings[line.From];
        var costs = RailRepairCost(line);
        var door = line.Path[0];
        string summary = $"Repair at #{station.Id}    ·    " + string.Join("    ·    ", costs.Select(pair =>
            $"{pair.Value} {pair.Key.ToString().ToLowerInvariant()} ({AvailableNearby(nation, pair.Key, door):0.#} nearby)"));
        if (CanPayNearby(nation, costs, door))
            return new(summary, OnDuty(station) ? "Ready for repair." : "Post a worker at the departure station.");
        var person = State.Citizens.Values.FirstOrDefault(c => c.Health > 0 && c.Nation == nation &&
            c.Freight is { RailWorks: true } job && job.Destination == station.Id && costs.ContainsKey(job.Material));
        if (person?.Freight is { } trip)
            return new(summary, $"Worker #{person.Id} is {(trip.Loaded ? "delivering" : "collecting")} {trip.Material.ToString().ToLowerInvariant()}.",
                Carrier: person.Id);
        if (!State.Nations[nation].CanAfford(costs)) return new(summary, "Produce or import the missing materials.");
        var load = ProjectShipment(nation, nameof(BuildingKind.FreightStation), door, costs, station);
        if (load == null) return new(summary, "Check incoming loads, available storage and roads to distant depots.");
        return new(summary, $"Fetch {load.Quantity:0.##} {load.Material.ToString().ToLowerInvariant()} from #{load.Origin}. " +
            "Return here to repair after delivery.", load);
    }

    // Manual repair orders remain valid while automatic planning is paused.
    // A load already picked up must still reach the station even after repair.
    private bool NeedsRailDelivery(int nation, FreightOrder order)
    {
        if (order.RequestedRepair == 0)
        {
            var owner = State.Nations[nation];
            return owner.Computer && !owner.Administration.Paused && owner.MealCoverage >= .98f;
        }
        return State.Railways.TryGetValue(order.RequestedRepair, out var line) && line.Nation == nation &&
            line.From == order.Destination && line.Health < 100 && RailStation(nation, line.From) &&
            AvailableNearby(nation, order.Material, line.Path[0]) < RailRepairCost(line).GetValueOrDefault(order.Material);
    }

    public string? SendRepairLoad(int nation, int id, ProjectLoad plan)
    {
        if (plan == null || RepairSupplies(nation, id)?.Load != plan) return "The repair order changed. Check local stock again.";
        var worker = StationWorker(nation, State.Buildings[plan.Origin], State.Buildings[plan.Destination]);
        if (worker == null || AssignFreight(nation, [worker.Id], plan.Origin, plan.Destination,
                plan.Material, 0, plan.Target) != 1)
            return "Provide an idle worker on automatic orders with a route to both depots.";
        worker.Freight!.RailWorks = true;
        worker.Freight.RequestedRepair = id;
        return null;
    }
}
