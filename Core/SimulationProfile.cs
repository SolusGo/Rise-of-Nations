using System.Diagnostics;

namespace Sovereign.Core;

public enum TickStage { Workforce, DailyEconomy, LocalPolitics, Treaties, DailyHistory, Visibility, Combat, Movement, CivilianWork, Services, Strategy, Rail,
    Weather, Air, SettlementLinks, Labour, Council, Victory, TrafficIndex, MoverOrder, Borders, CompanyOrders, SettlementPreparation }

public sealed record StageTiming(TickStage Stage, long Samples, double TotalMs, double WorstMs);

public sealed class SimulationProfile
{
    private readonly long[] _samples = new long[Enum.GetValues<TickStage>().Length];
    private readonly long[] _total = new long[Enum.GetValues<TickStage>().Length];
    private readonly long[] _worst = new long[Enum.GetValues<TickStage>().Length];
    // A timed scope (for example one AI nation) can now straddle an
    // input poll or a render. Attribute only the work inside AdvanceSlice.
    private long _suspendedAt, _heldTicks;
    internal void Suspend() => _suspendedAt = Stopwatch.GetTimestamp();
    internal void Resume()
    {
        if (_suspendedAt == 0) return;
        _heldTicks += Stopwatch.GetTimestamp() - _suspendedAt;
        _suspendedAt = 0;
    }

    internal readonly struct Scope(SimulationProfile profile, string name, long start) : IDisposable
    {
        public void Dispose() => profile.Detail(name, start + profile._heldTicks);
    }

    internal Scope Track(string name) => new(this, name, Stopwatch.GetTimestamp() - _heldTicks);
    public bool Detailed { get; set; } = true;
    public TickStage LastStage, PreviousStage, PeakStage;
    public double PeakMs, DetailMs, RouteMs;
    public string HeavyDetail = "";
    public void BeginFrame()
    {
        PeakMs = DetailMs = RouteMs = 0;
        HeavyDetail = "";
    }

    public long RouteRequests { get; internal set; }
    public long RouteHits { get; internal set; }
    public long CatchmentHits { get; internal set; }
    public long StoreAccessHits { get; internal set; }
    public long RouteFailures { get; internal set; }
    public readonly record struct RouteTiming(long Requests, long Failed, double TotalMs, double WorstMs);
    public SortedDictionary<string, RouteTiming> RouteSources { get; } = new(StringComparer.Ordinal);

    // Nested totals for the strategy pass. They are included in TickStage.Strategy.
    public readonly record struct DecisionTiming(long Reviews, double TotalMs, double WorstMs);
    public SortedDictionary<string, DecisionTiming> Decisions { get; } = new(StringComparer.Ordinal);

    // Subtotals are already included in the parent stage. Keep strategic
    // reviews separate from service calls and each nation's daily accounting.
    public SortedDictionary<string, DecisionTiming> Details { get; } = new(StringComparer.Ordinal);
    internal long Decision(string name, long start) => Measure(Decisions, name, start);
    internal long Detail(string name, long start) => Measure(Details, name, start);

    private long Measure(SortedDictionary<string, DecisionTiming> group, string name, long start)
    {
        long now = Stopwatch.GetTimestamp();
        double elapsed = Stopwatch.GetElapsedTime(start, now).TotalMilliseconds;
        if (elapsed > DetailMs) (DetailMs, HeavyDetail) = (elapsed, name);
        if (!Detailed) return now;
        var prior = group.GetValueOrDefault(name);
        group[name] = new(prior.Reviews + 1, prior.TotalMs + elapsed, Math.Max(prior.WorstMs, elapsed));
        return now;
    }

    internal void RouteCost(string caller, long start, bool failed)
    {
        double elapsed = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        RouteMs += elapsed;
        if (elapsed > DetailMs) (DetailMs, HeavyDetail) = (elapsed, caller);
        if (!Detailed) return;
        var prior = RouteSources.GetValueOrDefault(caller);
        RouteSources[caller] = new RouteTiming(prior.Requests + 1, prior.Failed + (failed ? 1 : 0),
            prior.TotalMs + elapsed, Math.Max(prior.WorstMs, elapsed));
    }

    internal long Record(TickStage stage, long start)
    {
        long now = Stopwatch.GetTimestamp();
        long elapsed = now - start;
        (PreviousStage, LastStage) = (LastStage, stage);
        double ms = Stopwatch.GetElapsedTime(start, now).TotalMilliseconds;
        if (ms > PeakMs) (PeakStage, PeakMs) = (stage, ms);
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
