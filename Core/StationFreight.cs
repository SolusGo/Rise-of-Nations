namespace Sovereign.Core;

public sealed record StationLink(FreightStop Stop, bool Loading, int Site, float Distance, float Available,
    int Carrier, string? Problem, bool Dedicated);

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
        var country = State.Nations[nation];
        var worker = AvailableHousingBuilders(nation, 0).Where(c => c.Id != country.Leader?.Citizen &&
                c.Migration == null && c.Supply == null && c.AgentMission == 0 && c.Court == null &&
                c.IslandCamp == 0 && c.StrikeUntilDay <= Day)
            .OrderBy(c => c.Position.DistanceTo(from.Position)).ThenBy(c => c.Id)
            .FirstOrDefault(c => TravelRoute(c.Position, Entrance(from, c.Id), nation).Count > 0 &&
                TravelRoute(Entrance(from, c.Id), Entrance(to, c.Id), nation).Count > 0);
        if (worker == null) return "An idle worker on automatic orders must be able to walk to both doors.";
        return AssignFreightRoute(nation, [worker.Id], [link.Stop], false) == 1 ? null : "Could not assign this route.";
    }
}
