namespace Sovereign.Core;

public sealed record EscortDuty(int Ship, bool Commercial);

public sealed partial class Simulation
{
    private const float ScreenDistance = 6;

    public string? OrderEscort(int nation, int guardId, int shipId) => AssignEscort(nation, guardId, shipId, false);

    private string? AssignEscort(int nation, int guardId, int shipId, bool commercial)
    {
        if (!State.Vessels.TryGetValue(guardId, out var guard) || guard.Nation != nation ||
            guard.Kind is not (VesselKind.Escort or VesselKind.Warship) || guard.Health <= 0)
            return "Choose one of your escorts or warships";
        if (shipId == 0)
        {
            if (guard.Escort is null) return "No escort order to end";
            StandDown(guard, false);
            return null;
        }
        if (guard.SeaOrders is not null) return "Clear queued sailing orders before assigning an escort";
        if (!HasCrew(guard) || guard.Commerce is not null ||
            State.Wars.Values.Any(w => w.Ended is null && w.BlockadeShip == guardId))
            return "The guard needs a crew and must be free of other duties";
        if (!State.Vessels.TryGetValue(shipId, out var ship) || ship.Nation != nation || ship.Health <= 0 ||
            ship.Kind is not (VesselKind.CargoShip or VesselKind.TroopTransport) || !HasCrew(ship))
            return "Choose a crewed cargo ship or troop transport from your fleet";
        if (guard.Escort?.Ship == shipId) return null;
        // Validate the rendezvous before replacing an existing sailing order.
        var path = Water.Route(guard.Position, ship.Position);
        if (path.Count == 0) return "The guard cannot reach that vessel by sea";
        guard.Escort = new(shipId, commercial);
        guard.Repair = null;
        guard.DefendingPort = 0;
        guard.Patrolling = false;
        guard.Path = guard.Position.DistanceTo(ship.Position) <= 2 && Water.Clear(guard.Position, ship.Position) ? [] : path;
        guard.Waypoint = 0;
        Record(HistoricalEventKind.Voyage, nation, guard.Id, Rules.Vessels[guard.Kind].Name, guard.Position,
            $"Escorting {Rules.Vessels[ship.Kind].Name} #{ship.Id}", shipId);
        return null;
    }

    private void ProtectShipment(Vessel ship)
    {
        if (!State.Nations[ship.Nation].Computer || State.Vessels.Values.Any(other => other.Escort?.Ship == ship.Id)) return;
        foreach (var guard in State.Vessels.Values.Where(v => v.Nation == ship.Nation &&
                     v.Kind is VesselKind.Escort or VesselKind.Warship && v.Escort is null && v.DefendingPort == 0 && v.Repair is null &&
                     !v.Moving && v.Health >= .6f * Rules.Vessels[v.Kind].Health && v.Passengers.Length == 0 &&
                     v.Position.DistanceTo(ship.Position) <= 22 && v.Hold.All(amount => amount <= .001f))
                 .OrderBy(v => v.Position.DistanceTo(ship.Position)).ThenBy(v => v.Id))
            if (Docked(guard, guard.HomePort) is not null && AssignEscort(ship.Nation, guard.Id, ship.Id, true) is null)
                return;
    }

    private void StandDown(Vessel guard, bool returnHome)
    {
        int ship = guard.Escort!.Ship;
        guard.Escort = null;
        guard.Path.Clear();
        guard.Waypoint = 0;
        bool returning = returnHome && RouteToHarbour(guard, guard.HomePort, unload: false) > 0;
        Record(HistoricalEventKind.Voyage, guard.Nation, guard.Id, Rules.Vessels[guard.Kind].Name, guard.Position,
            returning ? $"Escort of #{ship} ended, returning to port" : $"Escort of #{ship} ended", ship);
    }

    private void FollowVessel(Vessel guard, EscortDuty order)
    {
        if (!State.Vessels.TryGetValue(order.Ship, out var ship) || ship.Nation != guard.Nation ||
            ship.Health <= 0 || !HasCrew(ship) || order.Commercial && ship.Commerce is null && !ExpeditionShip(ship))
        {
            StandDown(guard, order.Commercial);
            return;
        }
        // Keep a gap in open water. Behind a headland keep following the safe course
        // until a straight segment opens, or refresh the detour at a staggered interval.
        float distance = guard.Position.DistanceTo(ship.Position);
        if (distance <= 2 && Water.Clear(guard.Position, ship.Position))
        {
            if (guard.Moving) { guard.Path.Clear(); guard.Waypoint = 0; }
            return;
        }
        if (guard.Moving && guard.Path[^1].DistanceTo(ship.Position) < 1) return;
        if (distance <= 18 && Water.Clear(guard.Position, ship.Position))
        {
            Point destination = Point.Lerp(ship.Position, guard.Position, 1.7f / distance);
            if (guard.Path.Count == 1) guard.Path[0] = destination;
            else guard.Path = [destination];
            guard.Waypoint = 0;
        }
        else if ((Tick + guard.Id) % (2 * Rules.TickRate) == 0 || !guard.Moving && (Tick + guard.Id) % Rules.TickRate == 0)
            SetCourse(guard, ship.Position);
    }

    // A guard must physically be close to the transport and in the attacker's
    // line of fire. No damage reduction or interception through land.
    private Vessel ScreenedTarget(Vessel attacker, Vessel target, float range)
    {
        if (target.Kind is not (VesselKind.CargoShip or VesselKind.TroopTransport)) return target;
        foreach (var guard in State.Vessels.Values)
            if (guard.Escort?.Ship == target.Id && guard.Nation == target.Nation && guard.Health > 0 && HasCrew(guard) &&
                guard.Position.DistanceTo(target.Position) <= ScreenDistance && attacker.Position.DistanceTo(guard.Position) <= range &&
                Water.Clear(guard.Position, target.Position) && Water.Clear(attacker.Position, guard.Position))
                return guard;
        return target;
    }
}
