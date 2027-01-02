namespace Sovereign.Core;

public sealed partial class Simulation
{
    public string? DemolitionProblem(int nation, int id)
    {
        if (TickInProgress) return "Wait for the current update to finish.";
        if ((uint)nation >= State.Nations.Count || !State.Buildings.TryGetValue(id, out var site) ||
            site.Health <= 0 || site.Nation != nation)
            return "Select a building owned by your nation.";
        if (!site.Complete) return "Use Cancel site for unfinished construction.";
        if (site.Improvement != null) return "Cancel the repair or upgrade before demolishing this building.";
        if (site.Design?.Protected == true) return "Remove landmark protection in the Age panel first.";
        if (WorldWonder(site.Kind)) return "A unique world wonder cannot be demolished.";
        var owner = State.Nations[nation];
        if (site.Id == owner.SeatBuilding || site.Kind == BuildingKind.TownHall &&
            (site == CourtSeat(owner) || !State.Buildings.Values.Any(other => other != site &&
                other.Nation == nation && other.Kind == BuildingKind.TownHall && other.Complete && other.Health > 0)))
            return "The seat of government and your last town hall must remain standing.";
        if (SettlementOf(site) is { } town && UnderSiege(town))
            return "This settlement is under siege. Use Scorched earth for eligible production sites.";
        if (site.Kind == BuildingKind.FreightStation)
        {
            foreach (var line in State.Railways.Values)
            {
                if (line.From != id && line.To != id) continue;
                if (State.Trains.Values.Any(t => t.Line == line.Id &&
                    (t.Moving || t.Load > 0 || t.Passengers is { Length: > 0 })))
                    return "Wait for trains to stop and unload their cargo and passengers.";
                if (!line.Closed && line.Nation == nation)
                    return "Close the connecting lines in Railways first.";
            }
        }
        return null;
    }

    public string? Demolish(int nation, int id)
    {
        if (DemolitionProblem(nation, id) is { } problem) return problem;
        var site = State.Buildings[id];
        var seat = State.Nations[nation].Seat;
        if (seat.Number == 327 && seat.Read("open") == 1 && seat.Read("debris") < 30)
        {
            int timber = (int)(Rules.Buildings[site.Kind].Cost.GetValueOrDefault(Resource.Wood) / 4);
            if (timber > 0)
            {
                seat.Set("debris", Math.Min(30, seat.Read("debris") + timber));
                seat.Add("sites", 1);
            }
        }
        site.Health = 0;
        RemoveStructures([site], demolished: true);
        UpdateSettlementTotals(advance: false);
        SettlementRevision++;
        Tell(nation, $"{Rules.Buildings[site.Kind].Name} #{id} demolished. The site is clear.");
        return null;
    }

    private void ClearDemolishedSite(Building site)
    {
        int id = site.Id;
        // LoseInventory already debited physical stores. Erase their food
        // projections without crediting national stock or salvage.
        if (HasFood)
        {
            Food.Stores.Remove(id);
            Food.Workshops.Remove(id);
            Food.Fields.Remove(id);
            Food.Herds.Remove(id);
            Food.Reserves.RemoveAll(r => r.Site == id);
        }
        State.SettlementCandidates.Remove(id);
        foreach (var town in State.Settlements.Values)
        {
            if (town.AnchorBuilding != id) continue;
            var replacement = State.Buildings.Values.Where(b => b.Nation == town.Nation &&
                b.Settlement == town.Id && b.Complete && b.Health > 0 && !IsRouteSegment(b.Kind))
                .OrderByDescending(b => b.Kind == BuildingKind.TownHall)
                .ThenBy(b => b.Position.DistanceTo(town.Center)).ThenBy(b => b.Id).FirstOrDefault();
            town.AnchorBuilding = replacement?.Id ?? 0;
        }
        foreach (var company in State.Companies.Values)
            if (company.GarrisonSite == id) company.GarrisonSite = 0;
    }

    private void ClearDemolitionOrders(Citizen person, int id)
    {
        // The normal freight, migration and vessel systems reroute loaded
        // trips. Do not return goods already in transit to the lost depot.
        if (person.Supply is { Collected: false } pickup && pickup.Source == id)
            person.Supply = null;
        if (person.WarehousePost == id || person.Freight is { StorageMove: true } move &&
            (move.Origin == id || move.Destination == id))
        {
            if (person.WarehousePost == id) person.WarehousePost = 0;
            FinishStorageMove(person);
        }
        if (person.PreviousWorkplace == id) person.PreviousWorkplace = 0;
        if (person.RallySource == id) person.RallySource = 0;
        if (person.PendingTasks is { } queue)
        {
            queue.RemoveAll(task => task.Construction == id || task.Workplace == id ||
                task.Resource?.Farm == id || task.Delivery?.Origin == id || task.Delivery?.Destination == id);
            if (queue.Count == 0) ClearWorkerQueue(person);
        }
        if (person.GatherTarget?.Farm == id)
        {
            person.GatherTarget = null;
            if (person.WorkOrder == WorkerOrder.Gather)
            {
                Release(person);
                person.WorkOrder = WorkerOrder.Automatic;
            }
        }
        if (person.GuardDestination == id)
        {
            person.GuardDestination = 0;
            person.Order = Order.Hold;
            person.OrderPoint = person.Position;
            StopTrip(Activity.Guarding);
        }
        if (person.Home == id && person.Activity is Activity.GoingHome or Activity.Resting)
            StopTrip(Activity.Idle);
        if (person.Storehouse == id && person.Activity == Activity.Hauling && person.Freight == null)
            StopTrip(Activity.Idle);

        void StopTrip(Activity next)
        {
            person.Path.Clear();
            person.Waypoint = 0;
            person.RouteDeferredAt = 0;
            person.Destination = person.Position;
            person.Activity = next;
            person.NextAction = 0;
        }
    }
}
