namespace Sovereign.Core;

public sealed record AtlasSample(int Day, NationStatistics Stat, int CombatDeaths, int GovernmentChanges,
    int Births = 0, int StarvationDeaths = 0, int Immigrants = 0, int Emigrants = 0);

public sealed partial class Simulation
{
    // Both the playback slider and dated event jumps resolve to the same recorded frame.
    // A tied date belongs to the earlier sample. Never show an interpolated world.
    public int AtlasIndex(int day)
    {
        var frames = State.Atlas;
        int lo = 0, hi = frames.Count;
        while (lo < hi)
        {
            int mid = lo + (hi - lo) / 2;
            if (frames[mid].Day < day) lo = mid + 1;
            else hi = mid;
        }
        if (lo == frames.Count) return lo - 1;
        if (lo == 0 || frames[lo].Day - (long)day < (long)day - frames[lo - 1].Day) return lo;
        return lo - 1;
    }

    // Merge in tick order. Foreign exact statistics stay private in limited perspective,
    // even for a witnessed death. An accession within the same system is not a regime change.
    public IEnumerable<AtlasSample> AtlasSeries(int viewer)
    {
        var governments = new Dictionary<int, Government>();
        var transitions = new Dictionary<int, int>();
        var totals = new Dictionary<int, (int Combat, int Starvation, int Births, int Arrivals, int Departures)>();
        int cursor = 0;
        foreach (var frame in State.Atlas)
        {
            totals.Clear();
            while (cursor < State.History.Count && State.History[cursor].Tick <= frame.Tick)
            {
                var entry = State.History[cursor++];
                if (viewer >= 0 && viewer != entry.Nation) continue;
                var count = totals.GetValueOrDefault(entry.Nation);
                switch (entry.Kind)
                {
                    case HistoricalEventKind.Birth: count.Births++; break;
                    case HistoricalEventKind.Immigration: count.Arrivals++; break;
                    case HistoricalEventKind.Departure: count.Departures++; break;
                    case HistoricalEventKind.Death when entry.Cause == "Starvation": count.Starvation++; break;
                    case HistoricalEventKind.Death when entry.Cause is "Combat" or "Watchtower fire": count.Combat++; break;
                    default: continue;
                }
                totals[entry.Nation] = count;
            }
            foreach (var stat in frame.Statistics)
            {
                int nation = stat.Nation;
                if (viewer >= 0 && viewer != nation) continue;
                if (governments.TryGetValue(nation, out var previous) && previous != stat.Government)
                    transitions[nation] = transitions.GetValueOrDefault(nation) + 1;
                governments[nation] = stat.Government;
                var sample = totals.GetValueOrDefault(nation);
                yield return new(frame.Day, stat, sample.Combat, transitions.GetValueOrDefault(nation),
                    sample.Births, sample.Starvation, sample.Arrivals, sample.Departures);
            }
        }
    }
}
