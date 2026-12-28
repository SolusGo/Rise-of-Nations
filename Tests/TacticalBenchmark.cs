using System.Diagnostics;

namespace Sovereign.Core;

public sealed partial class Simulation
{
    // Fixtures place citizens on walkable land. The benchmark does not change
    // their costs, pathfinding rules, movement model or individual simulation.
    internal (int[] Army, int[] Workers, int Site) PopulateDrill(int population)
    {
        var center = State.Nations[0].Capital;
        var field = AddBuilding(0, BuildingKind.Barracks, center + new Point(-13, 0), 1);
        var army = new List<int>();
        var workers = State.Citizens.Values.Where(c => c.Nation == 0).Select(c => c.Id).ToArray();
        for (int i = 0; State.Citizens.Count < population; i++)
        {
            var pos = center + Point.Polar(i * 2.399963f, 6.8f + MathF.Sqrt(i) * .86f);
            if (!Terrain.Walkable(pos) || BlocksMovement(0, pos)) continue;
            var c = AddCitizen(0, pos, 24);
            c.Unit = (UnitKind)(i % 8);
            c.Order = Order.Hold;
            c.Activity = Activity.Guarding;
            army.Add(c.Id);
        }
        RefreshAssignments();
        RefreshPeople();
        return ([..army], workers, field.Id);
    }
}

internal static partial class TacticalChecks
{
    private static double Median(int iterations, Action<int> operation)
    {
        var times = new double[iterations];
        for (int i = 0; i < times.Length; i++)
        {
            long start = Stopwatch.GetTimestamp();
            operation(i);
            times[i] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        }
        Array.Sort(times);
        return times[times.Length / 2];
    }

    internal static void Benchmark(Balance rules)
    {
        Console.WriteLine("Seed 42. Paused command drill. Milliseconds per call, 5 alternating destinations. " +
            "Legacy Line and current Line use their own spacing. Normal route caches enabled.");
        Console.WriteLine("world units  filter  recall preview legacy current queue  oldOK  newOK   paths    KiB/move");
        foreach (int population in new[] { 100, 1000, 5000, 10000 })
        {
            var game = Field(rules, 5);
            var drill = game.PopulateDrill(population);
            var snapshot = new SelectionMemory(game);
            var plan = new FormationPlan(Formation.Line, Spacing: 1.5f, Facing: new Point(1, 0));
            var center = game.State.Nations[0].Capital;
            Point Goal(int i) => center + new Point(18 + i * .5f, -1 + i * .5f);
            game.ProfileTicks = new();
            var warm = drill.Army.Take(20).ToArray();
            game.AssignGroup(0, 1, warm, false);
            game.Command(0, warm, Order.Move, Goal(6), Formation.Line);
            game.DispatchTactic(0, warm, Tactic.Move, Goal(6), plan);
            game.DispatchTactic(0, warm, Tactic.Move, Goal(7), plan, queue:true);
            snapshot.Remember(game.GroupMembers(0,1));
            snapshot.Filter(c => game.Matches(c, UnitFilter.Military));
            foreach (int count in new[] {1,10,50,100,250,500,1000,1500})
            {
                if (count > drill.Army.Length) continue;
                int[] ids = drill.Army[..count];
                game.AssignGroup(0,1,ids,false);
                snapshot.Remember(ids.Concat(drill.Workers));
                int matched = 0, recalled = 0, oldOK = 0, newOK = 0;
                var filter = Median(21, i => matched = snapshot.Filter(c => game.Matches(c, UnitFilter.Military)).Length);
                var recall = Median(21, i => recalled = game.GroupMembers(0,1).Count);
                var preview = Median(9, i => game.TacticalOrder(0, ids, Tactic.Move, Goal(i), plan, preview:true));
                var legacy = Median(5, i => oldOK = game.Command(0,ids,Order.Move,Goal(i),Formation.Line));
                var profile = game.ProfileTicks = new();
                long initial = GC.GetAllocatedBytesForCurrentThread();
                var command = Median(5, i => newOK = game.DispatchTactic(0,ids,Tactic.Move,Goal(i),plan).Count(r=>r.Accepted));
                double bytes = (GC.GetAllocatedBytesForCurrentThread() - initial) / 5120d;
                long routes = profile.RouteRequests / 5;
                var queue = Median(5, i => game.DispatchTactic(0,ids,Tactic.Move,Goal(4-i),plan,queue:true));
                Check(matched==count && recalled==count && newOK>0, "Drill could not select, recall or move");
                Console.WriteLine($"{population,5} {count,5} {filter,7:F3} {recall,7:F3} {preview,7:F3} {legacy,7:F3} " +
                    $"{command,7:F3} {queue,7:F3} {oldOK,6} {newOK,6} {routes,7} {bytes,10:F1}");
            }
            var workplace = Median(5, i => game.AssignWorkplace(0,drill.Workers,drill.Site,preview:true));
            long start = Stopwatch.GetTimestamp();
            var report = game.AssignWorkplace(0,drill.Workers,drill.Site);
            double assignment = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            Check(report.Accepted > 0, "Drill barracks must receive staff");
            var tick = Median(8, i => game.Advance());
            Console.WriteLine($"  {population} · staffing preview {workplace:F3} ms, assignment {assignment:F3} ms, " +
                $"first 8 simulation ticks median {tick:F3} ms, managed heap {GC.GetTotalMemory(false)/1048576f:F1} MiB.");
        }
    }
}
