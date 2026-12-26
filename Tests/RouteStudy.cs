using System.Diagnostics;

namespace Sovereign.Core;

// These experiments compile only into the test runner. Use the game's own
// terrain, directed edge checks and final smoothing in every alternative.
public sealed partial class Simulation
{
    public void CompareRoutes()
    {
        Point centre = State.Nations[0].Capital;
        var starts = Enumerable.Range(0, 240).Select(i => centre + new Point(-30 + i % 12 * .48f, (i / 12 - 10) * .52f)).ToArray();
        Point target = centre + new Point(30, 0);
        var blocks = TravelBarrier(0);
        if (blocks.HasRamparts || !Terrain.Walkable(target)) throw new InvalidOperationException("Unexpected route fixture terrain.");
        Navigation.Compare(starts, target, blocks);
        // A newly completed footprint cuts through the existing path. Removing
        // it must restore the original shortest path, including the same ties.
        var original = starts.Select(p => TravelRoute(p, target)).ToArray();
        var house = AddBuilding(0, BuildingKind.House, centre + new Point(15, 0), 1);
        VerifyCold();
        State.Buildings.Remove(house.Id);
        State.RoadRevision++;
        VerifyCold();
        for (int i = 0; i < starts.Length; i++)
            if (!original[i].SequenceEqual(TravelRoute(starts[i], target)))
                throw new InvalidOperationException("Route did not return to its original path.");
        Console.WriteLine("Regional edge invalidation agrees with a cold search after construction and removal.");

        void VerifyCold()
        {
            var cold = new Navigation(Terrain) { ShareCorridors = false };
            foreach (var from in starts)
                if (!TravelRoute(from, target).SequenceEqual(cold.Route(from, target, TravelBarrier(0))))
                    throw new InvalidOperationException("Stale edge or corridor.");
        }
    }
}

public sealed partial class Navigation
{
    internal void VerifyIsolatedTargets(Point centre, RoadNetwork roads)
    {
        var reference = new Navigation(_terrain) { CheckIsolatedTargets = false, ShareCorridors = false };
        // An enclosed destination with one-way edges. Direct travel and the grid
        // both allow movement out, so a forward flood from the end would be wrong.
        int end = Anchor(centre, null);
        Point target = Position(end);
        var sealedRing = new RouteObstacles(_ => false,
            (a, b) => b.DistanceTo(target) < 6 && a.DistanceTo(target) >= 6, false) { StaticRevision = 5 };
        Point from = target + new Point(28, 0);
        if (Route(from, target, sealedRing).Count != 0 || reference.Route(from, target, sealedRing).Count != 0 ||
            IsolatedTargets != 1 || Route(target, from, sealedRing).Count == 0)
            throw new InvalidOperationException("One-way access to a closed area was misclassified.");
        // Open a narrow entrance in the north. Several paths now take a detour.
        var breach = new RouteObstacles(_ => false, (a, b) => sealedRing.CrossesBuilding(a, b) &&
            (a.Y > target.Y - 6 || Math.Abs(a.X - target.X) > .5f), false) { StaticRevision = 6 };
        if (!NoRoadApproach(from, target, roads, sealedRing) || NoRoadApproach(from, target, roads, breach) ||
            NoRoadApproach(target, from, roads, sealedRing))
            throw new InvalidOperationException("The road search must distinguish a sealed destination from an open approach.");
        int calls = 0;
        for (int i = 0; i < 64; i++)
        {
            var start = target + Point.Polar(i * MathF.Tau / 64, 30);
            var before = reference.Route(start, target, breach);
            if (before.Count == 0 || !Route(start, target, breach).SequenceEqual(before))
                throw new InvalidOperationException("Reopening a directed edge changed the normal route.");
            calls++;
        }
        long count = IsolatedTargets;
        Route(from, target, sealedRing with { HasRamparts = true });
        if (IsolatedTargets != count)
            throw new InvalidOperationException("Gate and flood permissions must bypass the static check.");
        Point near = target + new Point(6.05f, 0);
        var shut = sealedRing with { HasRamparts = true };
        if (!NoRoadApproach(near, target, roads, shut) || NoRoadApproach(target, near, roads, shut) ||
            NoRoadApproach(near, target, roads, breach with { HasRamparts = true }))
            throw new InvalidOperationException("A nearby road approach needs a clear step in the direction of travel.");
        Console.WriteLine($"Closed approach, one-way escape, gate bypass and {calls} routes through a reopened entrance passed.");
    }

    internal void Compare(Point[] starts, Point target, RouteObstacles blocks)
    {
        ShareCorridors = false;
        foreach (var p in starts) Route(p, target, blocks);
        foreach (var variant in new[] { "Grid", "Anchors", "Sector", "Flow" })
        {
            double[] runs = new double[5];
            int differences = 0;
            for (int trial = 0; trial < runs.Length; trial++)
            {
                ShareCorridors = false;
                var expected = starts.Select(p => Route(p, target, blocks)).ToArray();
                if (expected.Any(route => route.Count == 0)) throw new InvalidOperationException("Unreachable reference destination.");
                _corridors.Clear();
                ShareCorridors = variant == "Anchors";
                long start = Stopwatch.GetTimestamp();
                var output = variant switch
                {
                    "Flow" => ReverseField(starts, target, blocks),
                    "Sector" => SectorRoutes(starts, target, blocks),
                    _ => starts.Select(p => Route(p, target, blocks)).ToArray()
                };
                runs[trial] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                differences = 0;
                for (int i = 0; i < output.Length; i++)
                {
                    Point current = starts[i];
                    foreach (var next in output[i])
                    {
                        if (!Clear(current, next, blocks)) throw new InvalidOperationException($"{variant} crossed an obstacle.");
                        current = next;
                    }
                    if (current != target) throw new InvalidOperationException($"{variant} missed its destination.");
                    if (!expected[i].SequenceEqual(output[i])) differences++;
                }
            }
            if (variant == "Anchors" && differences > 0) throw new InvalidOperationException("Shared corridor changed a route.");
            Array.Sort(runs);
            Console.WriteLine($"{variant} median {runs[2]:0.000} ms for {starts.Length} arrivals, {differences} changed routes.");
        }
        ShareCorridors = true;
    }

    // Two-level approximation with one exit per 12 m sector. Fall back to A*
    // when the approach to the selected exit is blocked.
    private List<Point>[] SectorRoutes(Point[] starts, Point target, RouteObstacles blocks)
    {
        var exits = new Dictionary<(int, int), List<Point>>();
        return starts.Select(p =>
        {
            var sector = ((int)MathF.Floor(p.X / 12), (int)MathF.Floor(p.Y / 12));
            if (!exits.TryGetValue(sector, out var path)) exits[sector] = path = Route(p, target, blocks);
            if (path.Count == 0 || !Clear(p, path[0], blocks)) return Route(p, target, blocks);
            return Smooth(p, path, blocks);
        }).ToArray();
    }

    private List<Point>[] ReverseField(Point[] starts, Point target, RouteObstacles blocks)
    {
        int goal = Anchor(target, blocks);
        int[] anchors = starts.Select(p => Anchor(p, blocks)).ToArray();
        var wanted = anchors.ToHashSet();
        var next = new int[_open.Length];
        var distances = new float[_open.Length];
        Array.Fill(distances, float.PositiveInfinity);
        var todo = new PriorityQueue<int, (float Cost, int Cell)>();
        distances[goal] = 0;
        todo.Enqueue(goal, (0, goal));
        while (wanted.Count != 0 && todo.TryDequeue(out int cell, out var best))
        {
            if (best.Cost > distances[cell]) continue;
            wanted.Remove(cell);
            int x = cell % Size, y = cell / Size;
            for (int d = 0; d < Offsets.Length; d++)
            {
                var (dx, dy) = Offsets[d];
                if (!Open(x - dx, y - dy) || !Open(x - dx, y) || !Open(x, y - dy)) continue;
                int from = (y - dy) * Size + x - dx;
                float cost = best.Cost + (dx * dy != 0 ? 1.414214f : 1);
                if (cost >= distances[from] || !GridEdge(from, d, cell, blocks)) continue;
                distances[from] = cost;
                next[from] = cell;
                todo.Enqueue(from, (cost, from));
            }
        }
        return starts.Select((p, i) =>
        {
            if (wanted.Contains(anchors[i]) || Clear(p, target, blocks)) return Route(p, target, blocks);
            var path = new List<Point>();
            for (int at = anchors[i]; at != goal; at = next[at]) path.Add(Position(at));
            path.Add(Position(goal));
            path.Add(target);
            return Smooth(p, path, blocks);
        }).ToArray();
    }
}
