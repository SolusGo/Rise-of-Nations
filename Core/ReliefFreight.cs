namespace Sovereign.Core;

public sealed partial class Simulation
{
    public const int ReliefGrain = 12;

    public string? ReliefProgress(int viewer, int id)
    {
        if (State.Treaties.GetValueOrDefault(id) is not { Kind: TreatyKind.GrainRelief } pledge ||
            viewer != pledge.Proposer && viewer != pledge.Receiver) return null;
        if (pledge.GrainDelivered >= ReliefGrain) return "Delivered";
        if (pledge.Ended != null || Day >= pledge.Expires) return "Pledge ended";
        if (!CommercialPassage(pledge.Receiver, pledge.Proposer)) return "Waiting for freight access";
        if (State.Citizens.Values.FirstOrDefault(c => c.Health > 0 && c.Freight?.TreatyId == id)?.Freight is { } trip)
            return trip.WaitingForDepot ? "Holding grain until a depot is accessible" :
                trip.Loaded ? "Carrier en route" : "Collecting grain";
        if (State.Trains.Values.Any(t => t.TreatyId == id)) return "By rail";
        if (State.Vessels.Values.Any(v => v.Health > 0 && v.Commerce?.TreatyId == id)) return "By sea";
        return "Awaiting dispatch";
    }

    private bool AcceptsRelief(Treaty pledge, Building? depot) =>
        depot is { Health: > 0, Complete: true } && CommercialDestination(pledge, depot) &&
        DepotCapacity(depot, Resource.Food) - LocalStock(depot, Resource.Food) >= ReliefGrain &&
        (!State.World.Seasons || !FloodAt(BuildingEntrance(depot)));

    private bool DispatchLandRelief(Treaty pledge)
    {
        int donor = pledge.Receiver;
        var home = State.Nations[donor];
        var stores = State.Buildings.Values.Where(site => site.Nation == donor && site.Complete && site.Health > 0 &&
            DepotCapacity(site, Resource.Food) > 0 &&
            LocalStock(site, Resource.Food) - ReservedAt(site.Id, Resource.Food) >= ReliefGrain &&
            (!State.World.Seasons || !FloodAt(BuildingEntrance(site))));
        var targets = State.Buildings.Values.Where(site => AcceptsRelief(pledge, site)).ToArray();
        foreach (var source in stores.OrderBy(site => site.Position.DistanceTo(home.Capital)).ThenBy(site => site.Id))
        {
            var from = BuildingEntrance(source);
            var destination = targets.OrderBy(site => site.Position.DistanceTo(from)).ThenBy(site => site.Id)
                .FirstOrDefault(site => TravelRoute(from, BuildingEntrance(site), donor).Count > 0);
            if (destination == null) continue;
            var worker = AvailableHousingBuilders(donor, 0).Where(c => c.Id != home.Leader?.Citizen &&
                    c.Migration == null && c.Court == null && c.Supply == null && c.StrikeUntilDay <= Day)
                .OrderBy(c => c.Position.DistanceTo(from)).ThenBy(c => c.Id)
                .FirstOrDefault(c => TravelRoute(c.Position, Entrance(source, c.Id), donor).Count > 0);
            if (worker == null) continue;
            Release(worker);
            worker.WorkOrder = WorkerOrder.Freight;
            worker.GatherTarget = null;
            worker.Freight = new FreightOrder { Origin = source.Id, Destination = destination.Id,
                Material = Resource.Food, Target = ReliefGrain, TreatyId = pledge.Id };
            return true;
        }
        return false;
    }

    // Keep the same person, load and pledge. A closure cannot send aid to a
    // different town, publish foreign coordinates or authorise a second pickup.
    private bool ReviewReliefStop(Treaty pledge, Citizen worker, FreightOrder order, ref Building destination)
    {
        if (pledge.ReliefSettlement is not int id || !State.Settlements.TryGetValue(id, out var town) ||
            town.Nation != pledge.Proposer || town.AbandonedDay != null || worker.CargoKind != Resource.Food ||
            worker.Cargo < ReliefGrain) return false;
        if (!order.WaitingForDepot && worker.RouteFailures < 2 && AcceptsRelief(pledge, destination)) return true;
        var alternative = State.Buildings.Values.Where(site => AcceptsRelief(pledge, site))
            .OrderBy(site => site.Position.DistanceTo(worker.Position)).ThenBy(site => site.Id)
            .FirstOrDefault(site => TravelRoute(worker.Position, Entrance(site, worker.Id), worker.Nation).Count > 0);
        worker.Path.Clear();
        worker.Waypoint = 0;
        worker.RetryRouteAt = 0;
        worker.RouteFailures = 0;
        worker.RouteDeferredAt = 0;
        worker.TrafficWait = 0;
        if (alternative is null)
        {
            if (!order.WaitingForDepot)
                RecordDiplomacy(pledge.Receiver, pledge.Proposer, pledge.Id, $"Grain for {town.Name} is waiting for a safe depot.");
            order.WaitingForDepot = true;
            worker.NextAction = Time + 2;
            worker.Activity = Activity.Hauling;
            return true;
        }
        if (order.WaitingForDepot || alternative.Id != order.Destination)
            RecordDiplomacy(pledge.Receiver, pledge.Proposer, pledge.Id, $"A depot in {town.Name} can receive the original grain shipment.");
        order.WaitingForDepot = false;
        worker.NextAction = 0;
        order.Destination = alternative.Id;
        destination = alternative;
        return true;
    }

    public Settlement? ReliefDestination(int donor, int recipient)
    {
        if (!HasDiplomacy || !HasLocalInventories || !ValidParties(donor, recipient) || !KnowsNation(donor, recipient)) return null;
        var incidents = State.Weather.Values.Where(hazard => hazard.Nation == recipient && hazard.Starts <= Day && Day < hazard.Ends &&
            VisibilityAt(donor, hazard.Center) == Sight.Visible).ToArray();
        return State.Settlements.Values.Where(town => town.Nation == recipient && town.AbandonedDay is null && town.Residents > 0 &&
                (town.Capital || VisibilityAt(donor, town.Center) == Sight.Visible) && State.Buildings.Values.Any(site =>
                    site.Nation == recipient && site.Settlement == town.Id && DepotCapacity(site, Resource.Food) - LocalStock(site, Resource.Food) >= ReliefGrain))
            .OrderByDescending(town => incidents.Any(hazard => hazard.Center.DistanceTo(town.Center) <= 28))
            .ThenByDescending(town => town.Capital).ThenBy(town => town.Id).FirstOrDefault();
    }

    public string? SendGrainRelief(int donor, int recipient, int settlement)
    {
        if (!HasDiplomacy || !HasLocalInventories || !ValidParties(donor, recipient) || !KnowsNation(donor, recipient) ||
            !CommercialPassage(donor, recipient)) return "Emergency grain needs a local-inventory campaign and the recipient's freight access";
        if (!State.Settlements.TryGetValue(settlement, out var town) || town.Nation != recipient || town.AbandonedDay is not null ||
            town.Residents == 0 || !town.Capital && VisibilityAt(donor, town.Center) != Sight.Visible ||
            !State.Buildings.Values.Any(site => site.Nation == recipient && site.Settlement == settlement &&
                DepotCapacity(site, Resource.Food) - LocalStock(site, Resource.Food) >= ReliefGrain))
            return "Choose a known settlement with room for the grain at a depot";
        if (!CommercialSurplus(donor, Resource.Food, ReliefGrain)) return "The donor needs at least five reserve days and enough grain to spare";
        if (LiveTreaties(donor, recipient, TreatyKind.GrainRelief).Any(treaty => treaty.Receiver == donor && treaty.ReliefSettlement == settlement))
            return "A grain shipment is already pledged to this settlement";
        int id = State.NextDiplomaticId++;
        State.Treaties.Add(id, new Treaty { Id = id, Proposer = recipient, Receiver = donor, Kind = TreatyKind.GrainRelief,
            Since = Day, Expires = Day + 18, ReliefSettlement = settlement });
        RecordDiplomacy(donor, recipient, id, $"Pledged {ReliefGrain} food to {town.Name} in emergency relief");
        return null;
    }
}
