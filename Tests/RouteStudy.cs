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
        VerifyTownCrossings(blocks);
        VerifyWorkerLane();
        VerifyTrafficGrid();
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

    private void VerifyTownCrossings(RouteObstacles blocks)
    {
        int count = 0;
        foreach (Point town in Terrain.Capitals)
        for (int i = 0; i < 24; i++)
        {
            Point direction = Point.Polar(i * MathF.Tau / 24, 1);
            foreach (float radius in new[] { 0f, 18f, 37.9f, 40.99f, 41.01f, 58f })
            {
                Point end = town + direction * radius;
                Check(end - direction * .44f, end);
                Check(town + new Point(-13, -8), end);
            }
        }
        Point capital = Terrain.Capitals[0];
        var gate = new RouteObstacles(p => p.DistanceTo(capital) < .45f, (_, _) => false, true);
        if (Navigation.Clear(capital - new Point(3, 0), capital + new Point(3, 0), gate) ||
            Navigation.Clear(capital - new Point(3, 0), capital, gate with { HasRamparts = false }))
            throw new InvalidOperationException("A town crossing missed an interior barrier or blocked endpoint.");
        Console.WriteLine($"{count} town segments matched full terrain sampling. Interior and endpoint barriers held.");

        void Check(Point from, Point to)
        {
            bool clear = !blocks.CrossesBuilding(from, to);
            int steps = (int)MathF.Ceiling(from.DistanceTo(to) / 1.1f);
            for (int i = 1; clear && i <= steps; i++)
            {
                var p = Point.Lerp(from, to, (float)i / steps);
                clear = Terrain.Walkable(p) && (i != steps || !blocks.Blocks(p));
            }
            if (Navigation.Clear(from, to, blocks) != clear)
                throw new InvalidOperationException($"Full terrain sampling disagrees between {from} and {to}.");
            count++;
        }
    }

    private void VerifyWorkerLane()
    {
        // Two waiting workers leave 72 cm between their centres. A hauler
        // should keep the straight path instead of yielding indefinitely.
        var sim = New(Rules, 42);
        var crew = sim.IdleWorkers(0).Take(3).ToArray();
        var carrier = crew[0];
        var start = sim.State.Nations[0].Capital + new Point(0, 18);
        var goal = start + new Point(3, 0);
        carrier.Position = start;
        carrier.Activity = Activity.Hauling;
        carrier.Cargo = 4;
        carrier.CargoKind = Resource.Wood;
        sim.FollowRoute(carrier, goal, [goal]);
        crew[1].Position = start + new Point(.44f, .36f);
        crew[2].Position = start + new Point(.44f, -.36f);
        var copy = Load(Rules, sim.Save());
        foreach (var game in new[] { sim, copy })
        {
            var walker = game.State.Citizens[carrier.Id];
            foreach (var c in crew) game._steps.Add(game.State.Citizens[c.Id]);
            for (int i=0; i<16 && walker.Moving; i++)
            {
                float x = walker.Position.X;
                game.Move(walker, game.Step);
                if (walker.Position.X <= x || walker.Position.Y != start.Y || walker.TrafficWait != 0)
                    throw new InvalidOperationException("A hauler stalled or detoured in the narrow lane.");
            }
            if (walker.Moving || walker.Position.DistanceTo(goal) > .01f || walker.Cargo != 4)
                throw new InvalidOperationException("The hauler did not finish the narrow lane with its load.");
        }
        if (sim.Save()!=copy.Save()) throw new InvalidOperationException("Worker spacing changed on reload.");
        Console.WriteLine("Narrow worker lane, cargo and reload passed.");
    }

    private static void VerifyTrafficGrid()
    {
        // Overlap the wrapped buckets of two distant queues. Reversing the
        // census invalidates old hint indices, while movement adds new links.
        var people = Enumerable.Range(0, 320).Select(i => new Citizen
        {
            Id = i + 1, Nation = i % 3, Unit = i % 4 == 0 ? UnitKind.Infantry : null,
            Position = new((i % 16 - 8) * .31f + (i < 160 ? 0 : 256), (i / 16 % 10 - 5) * .28f)
        }).ToArray();
        static float ExpectedGapSquared(Citizen a, Citizen b) =>
            (a.Unit is null, b.Unit is null) switch
            {
                (true, true) => .32f * .32f,
                (false, false) => .45f * .45f,
                _ => .385f * .385f
            };
        var grid = new TrafficGrid();
        int count = 0, blocked = 0;
        for (int pass = 0; pass < 3; pass++)
        {
            grid.Clear();
            Array.Reverse(people);
            foreach (var person in people) grid.Add(person);
            grid.FinishCensus();
            foreach (var person in people)
            {
                for (int i = 0; i < 12; i++)
                {
                    Point next = person.Position + Point.Polar(i * MathF.Tau / 12, .44f);
                    bool room = !people.Any(other => other.Id != person.Id && other.Nation == person.Nation &&
                        other.Health > 0 && (other.Position - next).LengthSquared < ExpectedGapSquared(person, other) &&
                        (other.Position - next).LengthSquared <= (other.Position - person.Position).LengthSquared + .0001f);
                    if (grid.RoomToStep(person, next) != room ||
                        grid.RoomToStep(person, next, ref person.StepHints.Straight) != room)
                        throw new InvalidOperationException($"Traffic differs from a full scan for {person.Id} at {next}.");
                    if (!room) blocked++;
                    count++;
                }
                Point before = person.Position;
                person.Position += new Point(person.Id % 2 == 0 ? -.67f : .44f, .33f);
                if (person.Id % 11 == 0) person.Health = 0;
                grid.Moved(person, before);
            }
        }
        if (blocked == 0 || blocked == count) throw new InvalidOperationException("Traffic fixture lacked a mixed queue.");
        Console.WriteLine($"{count} traffic probes matched full scans with and without hints. {blocked} blocked.");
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
        // The reverse search checks live directed edges too. Test the
        // permission boundary itself, including a change without a road edit.
        var dynamicShut=sealedRing with {HasRamparts=true};
        var dynamicOpen=breach with {HasRamparts=true,StaticRevision=sealedRing.StaticRevision};
        var detour=reference.Route(from,target,dynamicOpen);
        if(detour.Count==0 || Route(from,target,dynamicShut).Count!=0 ||
            !Route(from,target,dynamicOpen).SequenceEqual(detour) ||
            Route(from,target,dynamicShut).Count!=0)
            throw new InvalidOperationException("Gate and flood permissions reused a static approach.");
        // Two nations with opposing permissions must not share defended edges.
        if(Route(from,target,dynamicShut with {Passage=0}).Count!=0 ||
            !Route(from,target,dynamicOpen with {Passage=1}).SequenceEqual(detour) ||
            Route(from,target,dynamicShut with {Passage=0}).Count!=0)
            throw new InvalidOperationException("A gate admitted another nation's traffic.");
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
