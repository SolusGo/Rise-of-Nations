namespace Sovereign.Core;

public sealed partial class Simulation
{
    private bool OpenReliefPort(Building port, int nation) =>
        port.Nation == nation && IsPort(port.Kind) && port.Complete && port.Health > 0 &&
        SettlementOf(port)?.OccupyingNation is null;

    // Once a day after serving meals. A charter has first claim on its own
    // ship and stores. Other commitments, passengers and cargo stay aboard.
    private void ReviewIslandRelief(Nation nation, List<Building> sites, Citizen[] people)
    {
        if (!nation.Computer || !HasLocalInventories || !State.World.SeparateShores) return;
        int id = nation.Id;
        if (people.Length == 0 || nation.Expedition is not null ||
            State.Vessels.Values.Any(v => v.Nation == id && v.Health > 0 && v.Commerce is { Relief: true })) return;
        var ship = State.Vessels.Values.FirstOrDefault(v => v.Nation == id && v.Kind == VesselKind.CargoShip &&
            v.Health >= Rules.Vessels[v.Kind].Health * .6f && !v.Moving && v.Commerce is null && v.Repair is null &&
            !v.ReservedForPassage && v.Passengers.Length == 0 && v.Hold.All(q => q == 0) && HasCrew(v) &&
            Docked(v, v.HomePort) is { } port && OpenReliefPort(port, id) && SameShore(nation.Capital, port.Position));
        if (ship is null) return;
        var origin = State.Buildings[ship.HomePort];
        var homes = people.Where(p => p.Health > 0 && !EatsProvisions(p)).GroupBy(MealLocation)
            .Select(group => (Home: State.Buildings.GetValueOrDefault(group.Key), Daily: group.Count() * Rules.Meal))
            .Where(group => group.Home is { Complete: true, Health: > 0 } home && home.Nation == id &&
                !SameShore(origin.Position, home.Position))
            .Select(group => (Door: BuildingEntrance(group.Home!), group.Daily)).ToArray();
        if (homes.Length == 0) return;

        const Resource food = Resource.Food;
        float Free(Building store) => Math.Max(0, LocalStock(store, food) - ReservedAt(store.Id, food));
        var stores = sites.Where(b => LocalStock(b, food) > .001f && DepotCapacity(b, food) > 0).ToArray();
        // Never rely on the receiving island's own inventory to justify a
        // withdrawal. Protect four days of meals and a buffer at the pier.
        float surplus = stores.Where(b => SameShore(origin.Position, b.Position)).Sum(Free) -
            4 * people.Length * Rules.Meal;
        if (surplus < 1) return;
        float buffer = Math.Min(DepotCapacity(origin, food) * .5f, Math.Max(LandingFood, people.Length * Rules.Meal));
        float available = Free(origin) - buffer;
        var requests = new List<(Building Port, float Days, float Daily, float Room)>();
        foreach (var port in sites)
        {
            if (!OpenReliefPort(port, id) || SameShore(origin.Position, port.Position)) continue;
            float room = DepotCapacity(port, food) - LocalStock(port, food);
            if (room < 1) continue;
            Point door = BuildingEntrance(port);
            var served = homes.Where(h => StoreReachable(id, h.Door, door, LocalReach)).ToArray();
            if (served.Length == 0) continue;
            float daily = served.Sum(h => h.Daily);
            // Count a shared granary only once, and only if a resident can
            // actually reach it using the same rule as the daily meal pass.
            float stock = stores.Where(b => served.Any(h =>
                StoreReachable(id, h.Door, BuildingEntrance(b), LocalReach))).Sum(Free);
            if (stock < daily * 5) requests.Add((port, stock / daily, daily, room));
        }
        foreach (var (port, days, daily, room) in requests.OrderBy(r => r.Days).ThenBy(r => r.Port.Id))
        {
            if (Berth(port.Position) is not Point water || SightedBlockade(id, water)) continue;
            float target = Math.Min(Math.Min(room, surplus), Math.Min(Rules.Vessels[ship.Kind].Cargo, (14 - days) * daily));
            if (target < 1) continue;
            var route = ConvoyRoute(id, ship.Position, water);
            if (route.Count == 0) continue;
            if (available < Math.Min(target, Math.Max(1, 3 * daily)))
            {
                if (people.Any(p => p.Freight is { Material: food } job && job.Destination == origin.Id)) return;
                var donor = stores.Where(b => b != origin && Free(b) > buffer + 1 && SameShore(b.Position, origin.Position))
                    .OrderBy(b => b.Position.DistanceTo(origin.Position)).ThenBy(b => b.Id)
                    .FirstOrDefault(b => TravelRoute(BuildingEntrance(b), BuildingEntrance(origin), id).Count > 0);
                if (donor is not null && PortCarrier(nation, people, donor, origin) is { } carrier &&
                    AssignFreight(id, [carrier.Id], donor.Id, origin.Id, food, buffer,
                        buffer + target + ReservedAt(origin.Id, food)) == 1)
                    carrier.Freight!.ReliefSupply = true;
                return;
            }
            float loaded = TransferShipCargo(id, ship.Id, origin.Id, food, Math.Min(target, available), load: true);
            if (loaded <= 0) return;
            ship.Path = route;
            ship.Waypoint = 0;
            ship.Commerce = new CommercialVoyage(0, origin.Id, port.Id) { Relief = true };
            ProtectShipment(ship);
            Record(HistoricalEventKind.Voyage, id, ship.Id, Rules.Vessels[ship.Kind].Name, ship.Position,
                "Food shipped to an island settlement", port.Id, loaded);
            return;
        }
    }

    private void DeliverIslandRelief(Vessel ship, CommercialVoyage voyage)
    {
        if (HasLocalInventories && State.Buildings.TryGetValue(voyage.Destination, out var port) &&
            OpenReliefPort(port, ship.Nation))
        {
            if (ship.Moving) return;
            // Lift the manifest lock for the ordinary dock transfer only.
            // If the pier filled en route any excess sails back on the ship.
            ship.Commerce = null;
            float delivered = TransferShipCargo(ship.Nation, ship.Id, port.Id, Resource.Food,
                ship.Hold[(int)Resource.Food], load: false);
            if (delivered > 0)
                Record(HistoricalEventKind.Voyage, ship.Nation, ship.Id, Rules.Vessels[ship.Kind].Name, ship.Position,
                    "Food delivered to an island settlement", port.Id, delivered);
        }
        ReturnCommercialVessel(ship, voyage);
    }
}
