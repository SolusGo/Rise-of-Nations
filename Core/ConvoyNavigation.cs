namespace Sovereign.Core;

public sealed partial class Simulation
{
    // Visible hostile batteries only. A sighting is not retained as a live
    // position after contact is lost. A hull needs a surviving crew to fire.
    private Func<Point, Point, bool>? SafePassage(int nation)
    {
        List<(Point Position, float Range)>? guns = null;
        foreach (var ship in State.Vessels.Values)
        {
            if (ship.Nation == nation || VisibilityAt(nation, ship.Position) != Sight.Visible ||
                ship.Health <= 0 || Rules.Vessels[ship.Kind] is not { Damage: > 0 } rule ||
                !MayFight(nation, ship.Nation) || !HasCrew(ship)) continue;
            (guns ??= []).Add((ship.Position, rule.Range));
        }
        if (guns is null) return null;

        return (start, end) =>
        {
            Point step = end - start;
            foreach (var (enemy, range) in guns)
            {
                // Test the whole edge, including shortcuts from path smoothing.
                // A newly sighted patrol can already be in range. Permit an
                // outward escape but never cross the ship to get to safety.
                float length = step.LengthSquared;
                float projection = length > 0 ? Dot(enemy - start, step) / length : 0;
                if (projection <= 0 && (end - enemy).LengthSquared > (start - enemy).LengthSquared) continue;
                Point nearest = start + step * Math.Clamp(projection, 0, 1);
                if ((nearest - enemy).LengthSquared <= range * range && Water.Clear(enemy, nearest)) return false;
            }
            return true;
        };
    }

    private List<Point> ConvoyRoute(int nation, Point origin, Point destination)
    {
        var passage = SafePassage(nation);
        if (passage is not null && !passage(destination, destination)) return [];
        return Water.Route(origin, destination, passage);
    }

    public bool SetPatrolAvoidance(int nation, int id, bool enabled)
    {
        if (!State.Vessels.TryGetValue(id, out var ship) || ship.Nation != nation || ship.Health <= 0 ||
            ship.ReservedForPassage || ship.Kind is not (VesselKind.CargoShip or VesselKind.TroopTransport)) return false;
        ship.AvoidPatrols = enabled;
        if (enabled && ship.Moving && HasCrew(ship)) CheckConvoyCourse(ship);
        return true;
    }

    private bool SurveyingWaters(Vessel ship) => ship.Kind == VesselKind.CoastalScout &&
        State.World.Geography == Geography.IslandRealms && State.Nations[ship.Nation].Computer && !ship.Patrolling;

    private void CheckConvoyCourse(Vessel ship)
    {
        var country = State.Nations[ship.Nation];
        var plan = country.Expedition;
        bool charter = country.Computer && plan?.Ship == ship.Id && (plan.Sailed || plan.Returning);
        if (!ship.Moving || !ship.AvoidPatrols && !ship.ReservedForPassage &&
            !(country.Computer && ship.Commerce is not null) && !charter && !SurveyingWaters(ship)) return;
        var passage = SafePassage(ship.Nation);
        if (passage is null) return;

        var from = ship.Position;
        for (int i = ship.Waypoint; i < ship.Path.Count; i++)
        {
            var waypoint = ship.Path[i];
            if (passage(from, waypoint) && (i + 1 < ship.Path.Count || passage(waypoint, waypoint)))
            {
                from = waypoint;
                continue;
            }
            var end = ship.Path[^1];
            var route = passage(end, end) ? Water.Route(ship.Position, end, passage) : [];
            string name = Rules.Vessels[ship.Kind].Name;
            if (route.Count > 0)
            {
                ship.Path = route;
                ship.Waypoint = 0;
                Record(HistoricalEventKind.Voyage, ship.Nation, ship.Id, name, ship.Position,
                    "Changed course around a sighted enemy patrol");
                return;
            }
            // Keep everyone and every crate aboard until the existing harbour
            // recovery logic has a safe, reachable berth with sufficient room.
            if (!charter && ship.Commerce is null)
            {
                string reason = "Holding position. No safe passage past a sighted enemy patrol.";
                if (ship.SeaOrders != null || !country.Computer && SeaOrderProblem(ship.Nation, ship.Id) == null)
                {
                    // Never skip the current stop, strand cargo, or restart
                    // a blocked course each tick. Resume retries this leg.
                    (ship.SeaOrders ??= []).Insert(0, end);
                    ship.PauseSeaOrders = true;
                    ship.SeaBlock = reason;
                }
                ship.Path.Clear();
                ship.Waypoint = 0;
                Record(HistoricalEventKind.Voyage, ship.Nation, ship.Id, name, ship.Position, reason);
                Tell(ship.Nation, $"{name} #{ship.Id} · {reason}");
                return;
            }
            if (ship.Commerce is { } contract) ReturnCommercialVessel(ship, contract);
            else
            {
                plan!.Returning = true;
                RouteToHarbour(ship, plan.Origin, true);
            }
            Record(HistoricalEventKind.Voyage, ship.Nation, ship.Id, name, ship.Position,
                ship.Moving ? "Recalled after hostile ships cut the sea route" : "Holding offshore behind a blockade");
            return;
        }
    }
}
