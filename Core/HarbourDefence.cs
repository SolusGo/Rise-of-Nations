namespace Sovereign.Core;

public sealed partial class Simulation
{
    // A defender sails to its own berth. It must not follow an enemy back
    // into fog or turn a short relief mission into an offensive patrol.
    private bool SightedBlockade(int nation, Point berth) => State.Vessels.Values.Any(enemy =>
        enemy.Nation != nation && VisibilityAt(nation, enemy.Position) == Sight.Visible && BlocksBerth(enemy, nation, berth));

    // Count visible support, including ships just beyond firing range.
    private float ReliefStrengthNeeded(int nation, Point berth) => Rules.Conflict.MarshalRatio *
        State.Vessels.Values.Where(v => v.Health > 0 && v.Position.DistanceTo(berth) < 36 &&
            VisibilityAt(nation, v.Position) == Sight.Visible && MayFight(nation, v.Nation) && HasCrew(v))
            .Sum(v => v.Health * Rules.Vessels[v.Kind].Damage);

    private void ConsiderReliefWarship(Nation owner, Building[] ports, int population)
    {
        int id = owner.Id;
        var hull = Rules.Vessels[VesselKind.Warship];
        if (!owner.Computer || !HasDiplomacy || population < 24 || owner.MealCoverage < .98f ||
            FoodDays(id, population) < Rules.Conflict.FoodReserveDays ||
            ports.Any(p => p.VesselWork?.Kind == VesselKind.Warship) ||
            State.Vessels.Values.Any(v => v.Nation == id && v.Kind == VesselKind.Warship && v.Health > 0) ||
            !owner.CanAfford(hull.Cost) || owner.Amount(Resource.Gold) - hull.Cost.GetValueOrDefault(Resource.Gold) < Rules.Conflict.GoldReserve ||
            owner.Amount(Resource.Iron) - hull.Cost.GetValueOrDefault(Resource.Iron) < Rules.Conflict.IronReserve ||
            owner.Amount(Resource.Wood) - hull.Cost.GetValueOrDefault(Resource.Wood) < 40) return;
        foreach (var port in ports)
        {
            if (!OpenReliefPort(port, id) || Berth(port.Position) is not Point goal || !SightedBlockade(id, goal) ||
                State.Vessels.Values.Any(v => v.Nation == id && v.DefendingPort == port.Id)) continue;
            float strength = ReliefStrengthNeeded(id, goal);
            var escort = Rules.Vessels[VesselKind.Escort];
            if (strength <= escort.Health * escort.Damage || strength > hull.Health * hull.Damage) continue;
            foreach (var yard in ports.Where(b => b.Kind == BuildingKind.Shipyard && OpenReliefPort(b, id) &&
                         b.VesselWork is null && Workers(b.Id) > 0 && !State.Vessels.Values.Any(v => v.Repair?.Port == b.Id)))
            {
                if (Berth(yard.Position) is not Point from || NavalBlockade(id, from) ||
                    ReliefCourse(from, goal, hull) is null) continue;
                PrepareHull(owner, yard, VesselKind.Warship);
                if (yard.VesselWork is not null)
                    Record(HistoricalEventKind.Voyage, id, yard.Id, hull.Name, yard.Position,
                        "Ordered a warship to challenge a port blockade", port.Id);
                return;
            }
        }
    }

    private List<Point>? ReliefCourse(Point from, Point to, VesselRule hull)
    {
        var route = Water.Route(from, to);
        float distance = 0;
        foreach (var point in route) { distance += from.DistanceTo(point); from = point; }
        return route.Count > 0 && distance <= hull.Speed * Rules.SecondsPerDay * Rules.Conflict.MaxSailingDays ? route : null;
    }

    private void ReviewHarbourDefence()
    {
        if (State.Vessels.Count == 0) return;
        foreach (var ship in State.Vessels.Values)
        {
            if (ship.DefendingPort == 0) continue;
            int id = ship.Nation;
            if (!State.Nations[id].Computer || ship.Health <= 0 || !HasCrew(ship))
            {
                ship.DefendingPort = 0;
                continue;
            }
            if (State.Buildings.TryGetValue(ship.DefendingPort, out var port) && OpenReliefPort(port, id) &&
                Berth(port.Position) is Point water && SightedBlockade(id, water) &&
                ship.Health > .35f * Rules.Vessels[ship.Kind].Health && (ship.Moving || AtBerth(ship, water))) continue;
            int landing = RouteToHarbour(ship, ship.HomePort, unload: false);
            if (landing == 0) continue;
            Record(HistoricalEventKind.Voyage, id, ship.Id, Rules.Vessels[ship.Kind].Name, ship.Position,
                "Port defence ended, returning to harbour", ship.DefendingPort);
            ship.DefendingPort = 0;
        }

        if (Tick % (4 * Rules.TickRate) != 0 || !State.World.SeparateShores) return;
        foreach (var guard in State.Vessels.Values)
        {
            int id = guard.Nation;
            var owner = State.Nations[id];
            var hull = Rules.Vessels[guard.Kind];
            if (!owner.Computer || hull.Damage <= 0 || guard.Health < .7f * hull.Health || guard.Repair is not null ||
                !FreeForRepairs(guard) || guard.Passengers.Length > 0 || guard.Hold.Any(q => q > 0) || !HasCrew(guard) ||
                Docked(guard, guard.HomePort) is null) continue;
            foreach (var port in State.Buildings.Values.Where(b => OpenReliefPort(b, id) && b.Id != guard.HomePort)
                         .OrderBy(b => guard.Position.DistanceTo(b.Position)).ThenBy(b => b.Id))
            {
                if (Berth(port.Position) is not Point berth || !SightedBlockade(id, berth) ||
                    State.Vessels.Values.Any(v => v.Nation == id && v.DefendingPort == port.Id)) continue;
                if (guard.Health * hull.Damage < ReliefStrengthNeeded(id, berth) ||
                    ReliefCourse(guard.Position, berth, hull) is not { } route) continue;
                guard.Path = route;
                guard.Waypoint = 0;
                guard.DefendingPort = port.Id;
                Record(HistoricalEventKind.Voyage, id, guard.Id, hull.Name, guard.Position,
                    "Sailed to lift a sighted blockade", port.Id);
                break;
            }
        }
    }
}
