using System.Collections.Concurrent;
using System.Collections.Immutable;
using System.Diagnostics;
using Sovereign.Core;

// An isolated Core experiment. Neither the producer nor the consumers touch a
// live campaign, a scene node, a shared simulation cache or a user's save file.
internal static class IsolationCheck
{
    private readonly record struct Dot(int Nation, Point Position, bool Soldier);
    private readonly record struct Frame(long Tick, ImmutableArray<Dot> Dots);
    private readonly record struct TaxCommand(long Tick, int Nation, float Rate);

    internal static void Run(Balance rules, string json)
    {
        int length = (int)Math.Ceiling(2 * rules.TickRate * rules.SecondsPerDay);
        var serial = Simulation.Load(rules, json);
        // Warm up both paths before comparing them. The first advance of a
        // mature save has one-time code generation and cold terrain caches.
        for (int i = 0; i < length; i++) serial.Advance();
        var separate = Simulation.Load(rules, serial.Save());
        serial = Simulation.Load(rules, serial.Save());
        var commands = new[] { new TaxCommand(serial.Tick + 1, 0, .09f), new TaxCommand(serial.Tick + length / 2, 0, .15f) };
        Frame Next(Simulation sim)
        {
            foreach (var order in commands)
                if (order.Tick == sim.Tick + 1) sim.SetTax(order.Nation, order.Rate);
            sim.Advance();
            var dots = ImmutableArray.CreateBuilder<Dot>(sim.State.Citizens.Count);
            foreach (var person in sim.State.Citizens.Values)
                if (person.Health > 0 && person.Embarked == 0)
                    dots.Add(new Dot(person.Nation, person.Position, person.Unit.HasValue));
            return new Frame(sim.Tick, dots.DrainToImmutable());
        }

        // Both paths count visible symbols in the same stable partition order.
        // This estimates transfer and scheduling overhead, not GPU cost.
        static long Count(Frame frame, int begin, int end)
        {
            long result = 0;
            for (int i = begin; i < end; i++)
            {
                var dot = frame.Dots[i];
                if (dot.Position.LengthSquared <= 220 * 220) result += (dot.Nation + 1) * (dot.Soldier ? 2 : 1);
            }
            return result;
        }

        var expected = new (long Tick, long Count)[length];
        var warm = Next(serial);
        var repeat = Next(separate);
        Parallel.For(0, 2, part => Count(warm, warm.Dots.Length * part / 2, warm.Dots.Length * (part + 1) / 2));
        if (!warm.Dots.SequenceEqual(repeat.Dots)) throw new InvalidOperationException("Warm-up frames differ.");
        var timer = Stopwatch.StartNew();
        for (int i = 0; i < length; i++)
        {
            var frame = Next(serial);
            expected[i] = (frame.Tick, Count(frame, 0, frame.Dots.Length));
        }
        double baseline = timer.Elapsed.TotalMilliseconds;
        using var queue = new BlockingCollection<Frame>(2);
        using var stop = new CancellationTokenSource();
        timer.Restart();
        var producer = Task.Factory.StartNew(() =>
        {
            try
            {
                for (int i = 0; i < length; i++) queue.Add(Next(separate), stop.Token);
            }
            catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
            finally { queue.CompleteAdding(); }
        }, stop.Token, TaskCreationOptions.LongRunning, TaskScheduler.Default);
        int index = 0;
        var limits = new ParallelOptions { MaxDegreeOfParallelism = 2 };
        try
        {
            foreach (var frame in queue.GetConsumingEnumerable())
            {
                var parts = new long[2];
                Parallel.For(0, 2, limits, part =>
                    parts[part] = Count(frame, frame.Dots.Length * part / 2, frame.Dots.Length * (part + 1) / 2));
                if (expected[index++] != (frame.Tick, parts[0] + parts[1]))
                    throw new InvalidOperationException($"Isolated view diverged at tick {frame.Tick}.");
            }
        }
        finally
        {
            if (index != length) stop.Cancel();
            producer.GetAwaiter().GetResult();
        }
        double isolated = timer.Elapsed.TotalMilliseconds;
        if (index != length || separate.Save() != serial.Save())
            throw new InvalidOperationException("Threaded campaign and serial reference differ.");
        Console.WriteLine($"Matched {length} ticks and final save. Serial {baseline:0} ms, isolated {isolated:0} ms, two queued frames maximum.");
    }
}
