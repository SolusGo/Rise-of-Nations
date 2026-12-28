namespace Sovereign.Core;

public sealed partial class Simulation
{
    public const int MaxSeaOrders = 8;

    private string? SeaReservation(int nation, int id)
    {
        if ((uint)nation >= State.Nations.Count || !State.Vessels.TryGetValue(id, out var ship) ||
            ship.Nation != nation || ship.Health <= 0) return "Choose a vessel in your fleet";
        if (!HasCrew(ship)) return "This vessel needs a living crew";
        if (ship.ReservedForPassage) return "Reserved for a passenger crossing";
        if (ship.DefendingPort != 0 || ExpeditionShip(ship) ||
            State.Nations[nation].Raid is { } raid && (raid.Ship == id || raid.Escort == id) ||
            State.Wars.Values.Any(w => w.Ended == null && w.BlockadeShip == id))
            return "Committed to a naval operation";
        return null;
    }

    private static string? SeaDuty(Vessel ship)
    {
        if (ship.Commerce != null) return "Completing a cargo voyage";
        if (ship.Repair != null) return "Hull repairs in progress";
        if (ship.Patrolling) return "On patrol";
        if (ship.Escort != null) return "Escorting another vessel";
        return null;
    }

    public string? SeaOrderProblem(int nation, int id) => SeaReservation(nation, id) ?? SeaDuty(State.Vessels[id]);

    public bool CanReplaceSeaDuty(int nation, int id) =>
        SeaReservation(nation, id) == null && SeaDuty(State.Vessels[id]) != null;

    // Only a confirmed takeover can interrupt these duties. Sail calculates
    // the new route before releasing the old assignment, preserving the hold.
    public string? ReplaceSeaDuty(int nation, int id, Point at)
    {
        if (SeaReservation(nation, id) is string problem) return problem;
        if (SeaDuty(State.Vessels[id]) == null) return "The ship's duty has already ended";
        return Sail(nation, id, at) ? null : SeaRouteError(State.Vessels[id]);
    }

    private static void ResetSeaQueue(Vessel ship)
    {
        ship.SeaOrders = null;
        ship.PauseSeaOrders = false;
        ship.SeaBlock = null;
    }

    private static string SeaRouteError(Vessel ship) => ship.AvoidPatrols
        ? "No safe route. Check the depth and sighted patrols."
        : "Choose reachable open water or a friendly berth.";

    // Ordinary movement commands never take over a vessel committed to a duty.
    // Existing simulation callers of Sail retain their explicit override.
    public string? SailTo(int nation, int id, Point target)
    {
        if (SeaOrderProblem(nation, id) is string problem) return problem;
        return Sail(nation, id, target) ? null : SeaRouteError(State.Vessels[id]);
    }

    public string? ExtendCourse(int nation, int id, Point target) =>
        InsertSeaOrder(nation, id, State.Vessels.GetValueOrDefault(id)?.SeaOrders?.Count ?? 0, target);

    public string? InsertSeaOrder(int nation, int id, int index, Point target)
    {
        if (SeaOrderProblem(nation, id) is string problem) return problem;
        var ship = State.Vessels[id];
        int count = ship.SeaOrders?.Count ?? 0;
        if (index < 0 || index > count) return "No such course position";
        if (count >= MaxSeaOrders) return "Course full. Remove a pending stop first.";
        if (!ship.Moving && count == 0) return Sail(nation, id, target) ? null : SeaRouteError(ship);
        List<Point> revised = [.. ship.SeaOrders ?? []];
        revised.Insert(index, target);
        return ReviseCourse(ship, revised, index, index + 1);
    }

    public string? EditSeaOrder(int nation, int id, int from, int to, Point? destination = null)
    {
        if (SeaOrderProblem(nation, id) is string problem) return problem;
        var ship = State.Vessels[id];
        if (ship.SeaOrders is not { } stops || from < 0 || from >= stops.Count ||
            to < -1 || to >= stops.Count || to == -1 && destination != null)
            return "Select a pending stop";
        List<Point> revised = [.. stops];
        revised.RemoveAt(from);
        if (to >= 0) revised.Insert(to, destination ?? stops[from]);
        // A blocked stop can always be removed. The next leg still needs a
        // fresh route at departure, including any newly sighted patrols.
        return to < 0 ? ReviseCourse(ship, revised, 0, -1) :
            ReviseCourse(ship, revised, Math.Min(from, to), Math.Max(from, to) + 1);
    }

    private string? ReviseCourse(Vessel ship, List<Point> revised, int first, int last)
    {
        if (revised.Count == 0)
        {
            ResetSeaQueue(ship);
            return null;
        }
        // Check only affected legs. A normal append does one route search.
        // Never commit half of an edit if one side of a stop is inaccessible.
        var start = first > 0 ? revised[first - 1] : ship.Moving ? ship.Path[^1] : ship.Position;
        for (int i = first; i < revised.Count && i <= last; i++)
        {
            var next = revised[i];
            var route = ship.AvoidPatrols ? ConvoyRoute(ship.Nation, start, next) : Water.Route(start, next);
            if (route.Count == 0) return SeaRouteError(ship);
            start = next;
        }
        if (ship.SeaOrders?[0] != revised[0]) ship.SeaBlock = null;
        ship.SeaOrders = revised;
        return null;
    }

    public string? PauseSeaQueue(int nation, int id, bool pause)
    {
        if (SeaOrderProblem(nation, id) is string problem) return problem;
        var ship = State.Vessels[id];
        if (ship.SeaOrders == null) return "No pending stops";
        ship.PauseSeaOrders = pause;
        if (!pause && !ship.Moving) return StartSeaOrder(ship);
        return null;
    }

    public string? ClearSeaQueue(int nation, int id)
    {
        if (SeaOrderProblem(nation, id) is string problem) return problem;
        ResetSeaQueue(State.Vessels[id]);
        return null;
    }

    public string? CancelSeaOrder(int nation, int id, bool clear = false)
    {
        if (SeaOrderProblem(nation, id) is string problem) return problem;
        var ship = State.Vessels[id];
        if (!ship.Moving && !clear) return "No active sailing order";
        ship.Path.Clear();
        ship.Waypoint = 0;
        if (clear) ResetSeaQueue(ship);
        if (ship.SeaOrders != null && !ship.PauseSeaOrders) return StartSeaOrder(ship);
        return null;
    }

    private string? StartSeaOrder(Vessel ship)
    {
        if (ship.SeaOrders is not { Count: > 0 } stops) return null;
        string? issue = SeaOrderProblem(ship.Nation, ship.Id);
        if (issue != null || !SetCourse(ship, stops[0], ship.AvoidPatrols))
        {
            ship.PauseSeaOrders = true;
            ship.SeaBlock = issue ?? SeaRouteError(ship);
            Tell(ship.Nation, $"Ship #{ship.Id} · course paused. {ship.SeaBlock}");
            return ship.SeaBlock;
        }
        ship.SeaBlock = null;
        stops.RemoveAt(0);
        if (stops.Count == 0) ResetSeaQueue(ship);
        return null;
    }

    private void RestoreSeaOrders()
    {
        foreach (var ship in State.Vessels.Values)
        {
            // Older campaigns may have several legs in a single path. Leave
            // the path untouched and append new stops beyond its last point.
            if (ship.SeaOrders is not { Count: > 0 } orders || SeaOrderProblem(ship.Nation, ship.Id) != null)
            {
                ResetSeaQueue(ship);
                continue;
            }
            // An interrupted leg can be returned in front of eight queued stops.
            int max = MaxSeaOrders + (ship.PauseSeaOrders && !ship.Moving ? 1 : 0);
            if (orders.Count > max) orders.RemoveRange(max, orders.Count - max);
            orders.RemoveAll(p => !Water.Open(p));
            if (orders.Count == 0) ResetSeaQueue(ship);
            if (!ship.PauseSeaOrders) ship.SeaBlock = null;
        }
    }
}
