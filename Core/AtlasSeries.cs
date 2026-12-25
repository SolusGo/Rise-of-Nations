namespace Sovereign.Core;

public sealed record AtlasSample(int Day, NationStatistics Stat, int CombatDeaths, int GovernmentChanges);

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
        var deaths = new Dictionary<int, int>();
        int cursor = 0;
        foreach (var frame in State.Atlas)
        {
            deaths.Clear();
            while (cursor < State.History.Count && State.History[cursor].Tick <= frame.Tick)
            {
                var entry = State.History[cursor++];
                if ((viewer < 0 || viewer == entry.Nation) && entry.Kind == HistoricalEventKind.Death &&
                    entry.Cause is "Combat" or "Watchtower fire")
                    deaths[entry.Nation] = deaths.GetValueOrDefault(entry.Nation) + 1;
            }
            foreach (var stat in frame.Statistics)
            {
                int nation = stat.Nation;
                if (viewer >= 0 && viewer != nation) continue;
                if (governments.TryGetValue(nation, out var previous) && previous != stat.Government)
                    transitions[nation] = transitions.GetValueOrDefault(nation) + 1;
                governments[nation] = stat.Government;
                yield return new(frame.Day, stat, deaths.GetValueOrDefault(nation), transitions.GetValueOrDefault(nation));
            }
        }
    }
}
