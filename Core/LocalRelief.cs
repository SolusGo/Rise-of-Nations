namespace Sovereign.Core;

public sealed partial class Simulation
{
    // At the end of meal service, check which homes lack even one more
    // meal within reach. Use ordinary freight, with one trip per destination.
    private void ReviewLocalRelief(Nation nation, List<Building> sites, Citizen[] people,
        Dictionary<int, float> portions)
    {
        int id = nation.Id;
        const Resource food = Resource.Food;
        const int routeLimit = 3;
        if (!nation.Computer || nation.Administration.Paused || !HasLocalInventories ||
            portions.Count == 0 || FoodDays(id, people.Length) < 3) return;
        int routes = people.Count(p => p.Freight is { ReliefSupply: true, Material: food });
        if (routes >= routeLimit) return;
        bool Available(Citizen p) => CanOrder(p, id) && p.WorkOrder == WorkerOrder.Automatic && !p.Moving &&
            p.Workplace == 0 && p.Cargo == 0 && p.Supply is null && p.Freight is null && p.Resupply is null &&
            p.Id != nation.Leader?.Citizen && p.StrikeUntilDay <= Day && p.Migration is null && p.Court is null &&
            p.IslandCamp == 0 && p.AgentMission == 0 && p.PendingTasks is not { Count: > 0 } &&
            p.Activity == Activity.Idle && nation.Expedition?.Settlers.Contains(p.Id) != true;
        if (!people.Any(Available)) return;
        var supply = new List<(Building Site, Point Door, float Free)>();
        var depots = new List<Building>();
        foreach (var site in sites)
        {
            if (site.Nation != id || !site.Complete || site.Health <= 0 || DepotCapacity(site, food) <= 0 ||
                SettlementOf(site)?.OccupyingNation is not null) continue;
            float free = LocalStock(site, food) - ReservedAt(site.Id, food);
            if (free > .001f) supply.Add((site, BuildingEntrance(site), free));
            if (site.Kind is BuildingKind.TownHall or BuildingKind.Warehouse or BuildingKind.Farmhouse)
                depots.Add(site);
        }
        if (depots.Count < 2 || supply.Count == 0) return;

        var needs = new List<(Point Door, float Daily, bool Short)>();
        // Meals already checked a nearby source for most homes. One
        // reachable depot with enough unreserved food proves this home
        // has cover. Keep the usual summation order for shared supplies.
        TravelBarrier(id);
        ulong? passage = PassageKey(id);
        bool knownRoutes = ReuseRoutes && _localAccessRevision == State.RoadRevision && passage.HasValue;
        foreach (var (home, fraction) in portions)
        {
            if (!State.Buildings.TryGetValue(home, out var house) || house.Nation != id ||
                !house.Complete || house.Health <= 0 || Capacity(house) <= 0) continue;
            Point door = BuildingEntrance(house);
            float demand = Residents(home) * Rules.Meal;
            float nearby = door.DistanceTo(nation.Capital) <= LocalReach ? nation.LegacyReserve[(int)food] : 0;
            if (knownRoutes && nearby < demand)
                foreach (var store in supply)
                    if (store.Free >= demand && _localAccess.GetValueOrDefault((id, door, store.Door, passage.GetValueOrDefault())))
                    {
                        nearby = demand;
                        break;
                    }
            foreach (var store in supply)
            {
                if (nearby >= demand) break;
                if (StoreReachable(id, door, store.Door, LocalReach)) nearby += store.Free;
            }
            if (nearby < demand) needs.Add((door, demand, fraction < .999f));
        }
        if (needs.Count == 0) return;

        var receivers = new List<(Building Site, float Priority, float Target)>();
        foreach (var depot in depots)
        {
            if (HasFood && FoodSpace(id,depot.Id)<1) continue;
            if (people.Any(p => p.Freight is { Material: food } trip && trip.Destination == depot.Id)) continue;
            Point door = BuildingEntrance(depot);
            float daily = 0, priority = 0;
            foreach (var home in needs)
                if (StoreReachable(id, home.Door, door, LocalReach))
                {
                    daily += home.Daily;
                    priority += home.Daily * (home.Short ? 2 : 1);
                }
            if (daily <= 0) continue;
            float target = Math.Min(DepotCapacity(depot, food), 2 * daily + ReservedAt(depot.Id, food));
            if (target - LocalStock(depot, food) >= 1) receivers.Add((depot, priority, target));
        }
        foreach (var (receiver, _, target) in receivers.OrderByDescending(r => r.Priority).ThenBy(r => r.Site.Id))
        {
            if (Dispatch(receiver, target) && ++routes >= routeLimit) return;
        }

        bool Dispatch(Building receiver, float target)
        {
            foreach (var donor in supply.Where(s => s.Free >= 25 && s.Site != receiver && depots.Contains(s.Site))
                         .OrderBy(s => s.Site.Position.DistanceTo(receiver.Position)).ThenBy(s => s.Site.Id))
            {
                if (people.Any(p => p.Freight is { ReliefSupply: true } other && other.Origin == donor.Site.Id)) continue;
                // Keep a reserve of at least three quarters of the free food at
                // planning time. Pickup rechecks reservations and inbound loads.
                float reserve = Math.Max(24, donor.Free * .75f);
                if (TravelRoute(donor.Door, BuildingEntrance(receiver), id).Count == 0) continue;
                foreach (var worker in people.Where(Available).OrderBy(p => p.Position.DistanceTo(donor.Door)).ThenBy(p => p.Id))
                {
                    if (TravelRoute(worker.Position, Entrance(donor.Site, worker.Id), id).Count == 0 ||
                        AssignFreight(id, [worker.Id], donor.Site.Id, receiver.Id, food, reserve, target) != 1) continue;
                    worker.Freight!.ReliefSupply = true;
                    return true;
                }
            }
            return false;
        }
    }
}
