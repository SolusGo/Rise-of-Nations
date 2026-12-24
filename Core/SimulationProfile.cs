using System.Diagnostics;

namespace Sovereign.Core;

public enum TickStage { Workforce, DailyEconomy, LocalPolitics, Treaties, DailyHistory, Visibility, Combat, Movement, CivilianWork, Services, Strategy, Rail }

public sealed record StageTiming(TickStage Stage, long Samples, double TotalMs, double WorstMs);

public sealed class SimulationProfile
{
    private readonly long[] _samples = new long[Enum.GetValues<TickStage>().Length];
    private readonly long[] _total = new long[Enum.GetValues<TickStage>().Length];
    private readonly long[] _worst = new long[Enum.GetValues<TickStage>().Length];
    public long RouteRequests { get; internal set; }
    public long RouteFailures { get; internal set; }

    internal long Record(TickStage stage, long start)
    {
        long now = Stopwatch.GetTimestamp();
        long elapsed = now - start;
        int index = (int)stage;
        _samples[index]++;
        _total[index] += elapsed;
        _worst[index] = Math.Max(_worst[index], elapsed);
        return now;
    }

    public StageTiming[] Timing() => Enum.GetValues<TickStage>().Select(stage =>
        new StageTiming(stage, _samples[(int)stage], Stopwatch.GetElapsedTime(0, _total[(int)stage]).TotalMilliseconds,
            Stopwatch.GetElapsedTime(0, _worst[(int)stage]).TotalMilliseconds)).ToArray();
}
