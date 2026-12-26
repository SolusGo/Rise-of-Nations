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
        return ship is { Kind: VesselKind.TroopTransport, Health: > 0, Moving: false, Commerce: null, Passage: null, Ferry: null } &&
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

    private sealed class ShoreSurvey
    {
        public readonly List<Point> Occupied = [];
        public readonly List<(Point From, float Range, float Height)> Threats = [];
    }

    // Only current sightings. A visible tower is a potential battery even
    // if we cannot see the garrison. Do not inspect foreign work assignments.
    private ShoreSurvey SurveyHarbour(int nation, Point port)
    {
        var survey = new ShoreSurvey();
        foreach (var person in State.Citizens.Values)
        {
            if (person.Health <= 0 || person.Embarked != 0) continue;
            float distance = person.Position.DistanceTo(port);
            if (distance >= 14 && (person.Unit is not UnitKind unit || distance > 13 + Rules.Units[unit].Range)) continue;
            if (!CanSeeCitizen(nation, person)) continue;
            if (distance < 14) survey.Occupied.Add(person.Position);
            if (person.Unit is not UnitKind kind || kind == UnitKind.FlagBearer) continue;
            float range = Rules.Units[kind].Range;
            if (distance <= 13 + range && MayFight(nation, person.Nation))
                survey.Threats.Add((person.Position, range, 1.5f));
        }
        float radius = Rules.Buildings[BuildingKind.Watchtower].Range;
        foreach (var tower in State.Buildings.Values)
            if (tower.Kind == BuildingKind.Watchtower && tower.Complete && tower.Health > 0 &&
                tower.Position.DistanceTo(port) <= radius + 13 && CanSeeBuilding(nation, tower) && MayFight(nation, tower.Nation))
                survey.Threats.Add((tower.Position, radius, 5));
        return survey;
    }

    private sealed record LandingPlan(Point[] Positions, int Exposure);

    // Sample the same arc as the landing boats. Rank the whole party by
    // exposure. A single clear spot cannot admit a shipload of soldiers.
    private LandingPlan? LandingBeach(int nation, Point water, Building port, int count, ShoreSurvey shore, int limit = int.MaxValue)
    {
        if (count <= 0 || limit <= 0) return null;
        var candidates = new List<(Point At, int Risk)>();
        Point offset = port.Position - water;
        float bearing = MathF.Atan2(offset.Y, offset.X);
        for (int i = 0; i <= 16; i++)
        {
            float angle = bearing + (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * .15f;
            for (int r = 3; r <= 13; r++)
            {
                Point point = water + Point.Polar(angle, r);
                if (point.DistanceTo(port.Position) > 13 || VisibilityAt(nation, point) != Sight.Visible ||
                    !BeachAccess(nation, water, point) || HasDiplomacy && Demilitarised(nation, point) ||
                    shore.Occupied.Any(p => p.DistanceTo(point) < .65f)) continue;
                int risk = 0;
                foreach (var threat in shore.Threats)
                    if (threat.From.DistanceTo(point) <= threat.Range && ShotClear(threat.From, point, threat.Height)) risk++;
                if (risk < limit) candidates.Add((point, risk));
            }
        }
        if (candidates.Count < count) return null;
        int minimum = candidates.Min(c => c.Risk);
        if (minimum * count >= limit) return null;
        var barrier = TravelBarrier(nation);
        var spots = new Point[count];
        LandingPlan? best = null;
        foreach (var anchor in candidates.OrderBy(c => c.Risk))
        {
            // Even if all the other slots were at minimum risk, can we improve?
            if (anchor.Risk + (count - 1) * minimum >= limit) break;
            spots[0] = anchor.At;
            int assigned = 1, exposure = anchor.Risk;
            foreach (var next in candidates.Where(c => c.At.DistanceTo(anchor.At) <= 4.5f)
                         .OrderBy(c => c.Risk).ThenBy(c => c.At.DistanceTo(anchor.At)))
            {
                if (assigned == count || exposure + next.Risk >= limit) break;
                bool free = true;
                for (int i = 0; i < assigned; i++)
                    if (spots[i].DistanceTo(next.At) < .65f) { free = false; break; }
                if (!free || !Navigation.Clear(anchor.At, next.At, barrier)) continue;
                spots[assigned++] = next.At;
                exposure += next.Risk;
            }
            if (assigned != count) continue;
            Point approach = AccessiblePoint(nation, port.Position, 7, anchor.At);
            if (approach.DistanceTo(port.Position) < 8 && TravelRoute(anchor.At, approach, nation).Count > 0)
            {
                best = new LandingPlan([.. spots], exposure);
                limit = exposure;
            }
        }
        return best;
    }

    // Reposition at most once, using only coast currently visible from the
    // transport. The landing is checked again after the actual sea crossing.
    private bool FlankHarbour(Vessel ship, Building port, int count, ShoreSurvey survey, int risk)
    {
        Point offset = ship.Position - port.Position;
        float angle = MathF.Atan2(offset.Y, offset.X);
        List<Point>? route = null;
        for (int i = 1; i <= 12 && risk > 0; i++)
        {
            Point water = port.Position + Point.Polar(angle + (i % 2 == 0 ? 1 : -1) * ((i + 1) / 2) * .28f, 16);
            if (!Water.Open(water) || VisibilityAt(ship.Nation, water) != Sight.Visible ||
                LandingBeach(ship.Nation, water, port, count, survey, risk) is not { } plan) continue;
            var path = ConvoyRoute(ship.Nation, ship.Position, water);
            if (path.Count == 0) continue;
            risk = plan.Exposure;
            route = path;
        }
        if (route is null) return false;
        ship.Path = route;
        ship.Waypoint = 0;
        return true;
    }

    private Building? RaidPort(Vessel ship, int target) =>
        State.Buildings.Values.Where(b => (target == 0 || b.Id == target) && b.Complete && b.Health > 0 &&
                IsPort(b.Kind) && b.Position.DistanceTo(ship.Position) <= 17 && CanSeeBuilding(ship.Nation, b) &&
                MayFight(ship.Nation, b.Nation) && (!HasDiplomacy || !Demilitarised(ship.Nation, b.Position)))
            .OrderBy(b => b.Position.DistanceTo(ship.Position)).ThenBy(b => b.Id).FirstOrDefault();

    // Opening the fleet screen must not run path searches or issue orders.
    public string? LandingReport(int nation, int id)
    {
        if (!ReadyTransport(nation, id, out var ship) || ship.Passengers.Length == 0 ||
            RaidPort(ship, 0) is not { } port) return null;
        var survey = SurveyHarbour(nation, port.Position);
        return $"Port #{port.Id}  ·  Visible threats nearby {survey.Threats.Count}";
    }

    public string? LandRaid(int nation, int id, int target = 0) => TryLanding(nation, id, target, null);

    private string? TryLanding(int nation, int id, int target, CoastalRaid? mission)
    {
        if (!ReadyTransport(nation, id, out var ship))
            return "Stop a crewed troop transport outside the blockade";
        var port = RaidPort(ship, target);
        if (port is null) return "Sail within 17 metres of a visible hostile port";
        var troops = ship.Passengers.Select(i => State.Citizens.GetValueOrDefault(i)).OfType<Citizen>()
            .Where(p => p.Nation == nation && p.Health > 0 && p.Unit is not null && p.Embarked == id &&
                p.RescuedFrom == 0 && !p.Reserved).ToArray();
        if (troops.Length == 0) return "Board soldiers at a friendly port first";
        if (HasLocalInventories && troops.Any(p => FieldDays(p) < 1))
            return "Each soldier needs at least one day of field rations";
        var survey = SurveyHarbour(nation, port.Position);
        var landing = LandingBeach(nation, ship.Position, port, troops.Length, survey);
        if (mission is { TriedAlternate: false } && (landing is null || landing.Exposure > 0) &&
            FlankHarbour(ship, port, troops.Length, survey, landing?.Exposure ?? int.MaxValue))
        {
            mission.TriedAlternate = true;
            State.Nations[nation].PlanningNote = "Sailing to a clearer beach beside the harbour";
            Record(HistoricalEventKind.Voyage, nation, id, "Coastal raid", ship.Position, State.Nations[nation].PlanningNote, port.Id);
            return null;
        }
        if (landing is null) return "No clear beach for the full landing party. Try another approach.";
        if (mission is not null && survey.Threats.Count >= troops.Length && landing.Exposure > troops.Length)
            return "Withdrew after sighting concentrated fire on the beach";
        var beach = landing.Positions[0];
        for (int i = 0; i < troops.Length; i++)
        {
            var p = troops[i];
            p.Embarked = 0;
            p.Position = p.Destination = landing.Positions[i];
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
