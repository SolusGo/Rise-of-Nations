namespace Sovereign.Core;

public enum RaidStage { Assembly, Crossing, Assault, Evacuation, Returning }

public sealed class CoastalRaid
{
    public int Ship { get; init; }
    public int Escort { get; init; }
    public int Origin { get; init; }
    public int Target { get; init; }
    public int Enemy { get; init; }
    public int[] Troops { get; init; } = [];
    public Point Beach { get; set; }
    public RaidStage Stage { get; set; }
    public int Since { get; set; }
    public bool TriedAlternate { get; set; }
    public int Returned { get; set; }
}

public sealed partial class Simulation
{
    private bool ReadyTransport(int nation, int id, out Vessel ship)
    {
        ship = State.Vessels.GetValueOrDefault(id)!;
        return ship is { Kind: VesselKind.TroopTransport, Health: > 0, Moving: false, Commerce: null, Passage: null } &&
            ship.Nation == nation && HasCrew(ship) && !NavalBlockade(nation, ship.Position);
    }

    // Landing boats can cross shallows. They cannot pass through a building,
    // a closed wall, a second waterway or a stretch of impassable hillside.
    private bool BeachAccess(int nation, Point water, Point point)
    {
        float distance = water.DistanceTo(point);
        if (distance > 14 || !Terrain.Walkable(point) || BlocksMovement(nation, point)) return false;
        bool ashore = false;
        int steps = (int)Math.Ceiling(distance * 2);
        for (int i = 1; i < steps; i++)
        {
            Point p = Point.Lerp(water, point, (float)i / steps);
            if (BlocksMovement(nation, p)) return false;
            if (Terrain.Height(p) > .36f) ashore = true;
            if (ashore && !Terrain.Walkable(p)) return false;
        }
        return true;
    }

    private Point? LandingBeach(int nation, Point water, Building port)
    {
        Point offset = port.Position - water;
        float bearing = MathF.Atan2(offset.Y, offset.X);
        for (int i = 0; i <= 16; i++)
        {
            float angle = bearing + (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * .15f;
            for (int r = 3; r <= 13; r++)
            {
                Point point = water + Point.Polar(angle, r);
                if (point.DistanceTo(port.Position) > 13 || VisibilityAt(nation, point) != Sight.Visible ||
                    !BeachAccess(nation, water, point) || HasDiplomacy && Demilitarised(nation, point)) continue;
                Point approach = AccessiblePoint(nation, port.Position, 7, point);
                if (approach.DistanceTo(port.Position) < 8 && TravelRoute(point, approach, nation).Count > 0)
                    return point;
            }
        }
        return null;
    }

    // Reposition once, using coast visible from the actual transport. The
    // landing is validated again when the ship arrives at the new position.
    private bool FlankHarbour(Vessel ship, int target)
    {
        if (!State.Buildings.TryGetValue(target, out var port) || !CanSeeBuilding(ship.Nation, port) ||
            port.Position.DistanceTo(ship.Position) > 17 || !IsPort(port.Kind)) return false;
        Point offset = ship.Position - port.Position;
        float angle = MathF.Atan2(offset.Y, offset.X);
        for (int i = 1; i <= 12; i++)
        {
            Point water = port.Position + Point.Polar(angle + (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * .28f, 16);
            if (!Water.Open(water) || VisibilityAt(ship.Nation, water) != Sight.Visible ||
                LandingBeach(ship.Nation, water, port) is null || !SetCourse(ship, water, true)) continue;
            return true;
        }
        return false;
    }

    public string? LandRaid(int nation, int id, int target = 0)
    {
        if (!ReadyTransport(nation, id, out var ship))
            return "Stop a crewed troop transport outside the blockade";
        var port = State.Buildings.Values.Where(b => (target == 0 || b.Id == target) && b.Complete && b.Health > 0 &&
                IsPort(b.Kind) && b.Position.DistanceTo(ship.Position) <= 17 && CanSeeBuilding(nation, b) &&
                MayFight(nation, b.Nation) && (!HasDiplomacy || !Demilitarised(nation, b.Position)))
            .OrderBy(b => b.Position.DistanceTo(ship.Position)).ThenBy(b => b.Id).FirstOrDefault();
        if (port is null) return "Sail within 17 metres of a visible hostile port";
        var troops = ship.Passengers.Select(i => State.Citizens.GetValueOrDefault(i)).OfType<Citizen>()
            .Where(p => p.Nation == nation && p.Health > 0 && p.Unit is not null && p.Embarked == id &&
                p.RescuedFrom == 0 && !p.Reserved).ToArray();
        if (troops.Length == 0) return "Board soldiers at a friendly port first";
        if (HasLocalInventories && troops.Any(p => FieldDays(p) < 1))
            return "Each soldier needs at least one day of field rations";
        if (LandingBeach(nation, ship.Position, port) is not Point beach) return "No clear approach to the port from here";
        foreach (var p in troops)
        {
            p.Embarked = 0;
            p.Position = beach;
            EndFieldOrder(p);
        }
        ship.Passengers = ship.Passengers.Except(troops.Select(p => p.Id)).ToArray();
        if (State.Nations[nation].Raid is { } raid && raid.Ship == id) raid.Beach = beach;
        Command(nation, troops.Select(p => p.Id), Order.Focus, port.Position, Formation.Line,
            objective: new FieldTarget(port.Id, port.Nation, true));
        Record(HistoricalEventKind.Voyage, nation, ship.Id, Rules.Vessels[ship.Kind].Name, beach,
            "Troops landed to raid a hostile port", port.Id, troops.Length);
        Tell(port.Nation, $"Enemy troops landed at {Rules.Buildings[port.Kind].Name} #{port.Id}.");
        return null;
    }

    public int RecoverTroops(int nation, int id, IEnumerable<int> selected)
    {
        if (!ReadyTransport(nation, id, out var ship)) return 0;
        var seats = Rules.Vessels[ship.Kind].Seats - ship.Passengers.Length;
        var troops = selected.Distinct().Select(i => State.Citizens.GetValueOrDefault(i)).OfType<Citizen>()
            .Where(p => p.Nation == nation && p.Health > 0 && p.Unit is not null && p.Embarked == 0 &&
                !p.Reserved && p.Cargo <= .001f && BeachAccess(nation, ship.Position, p.Position)).Take(seats).ToArray();
        if (troops.Length == 0) return 0;
        foreach (var p in troops)
        {
            EndFieldOrder(p);
            Release(p);
            p.Embarked = id;
            p.Activity = Activity.Resting;
        }
        ship.Passengers = [..ship.Passengers, ..troops.Select(p => p.Id)];
        Record(HistoricalEventKind.Voyage, nation, id, Rules.Vessels[ship.Kind].Name, ship.Position,
            "Troops evacuated from shore", 0, troops.Length);
        return troops.Length;
    }
}
