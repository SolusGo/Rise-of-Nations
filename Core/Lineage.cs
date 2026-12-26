namespace Sovereign.Core;

public sealed partial class Simulation
{
    // Older saves may end a branch at an unrecorded emigrant. Keep that terminal ID
    // so known siblings are still related. A malformed loop must never stall succession.
    private IEnumerable<int> Lineage(int id)
    {
        var seen = new HashSet<int>();
        while (id > 0 && seen.Add(id))
        {
            yield return id;
            id = State.Citizens.TryGetValue(id, out var living) ? living.Parent :
                State.CitizenArchive.GetValueOrDefault(id)?.Parent ?? 0;
        }
    }

    private (Citizen, string) SelectHeir(Office? previous, Citizen[] eligible)
    {
        if (previous is not null)
        {
            var ancestors = Lineage(previous.Citizen).Select((id, distance) => (id, distance))
                .ToDictionary(pair => pair.id, pair => pair.distance);
            Citizen? best = null;
            var score = (int.MaxValue, int.MaxValue, float.MaxValue, int.MaxValue);
            foreach (var candidate in eligible)
            {
                int distance = 0;
                foreach (int id in Lineage(candidate.Id))
                {
                    if (ancestors.TryGetValue(id, out int generations))
                    {
                        // Descendants first, then nearest other relatives. Prefer
                        // the oldest in a generation and break exact ties by ID.
                        var rank = (generations == 0 ? 0 : 1, distance + generations, -candidate.Age, candidate.Id);
                        if (rank.CompareTo(score) < 0) (best, score) = (candidate, rank);
                        break;
                    }
                    distance++;
                }
            }
            if (best is not null)
                return (best, score.Item1 > 0 ? "Succeeded as the nearest eligible relative." :
                    score.Item2 == 1 ? "Succeeded as the eldest eligible child." : "Succeeded as the nearest eligible descendant.");
        }
        return (eligible.OrderByDescending(c => c.Age).ThenBy(c => c.Id).First(),
            previous is null ? "Installed as founding sovereign." : "Recognised as a new dynasty.");
    }

    // Use the same living adults, archived ancestors and tie breaks as
    // succession. A cached name would go stale at a death or migration.
    public Citizen? PresumptiveHeir(int nation)
    {
        if ((uint)nation >= State.Nations.Count || State.Nations[nation].Leader is not Office office ||
            Policy(nation).Government.Succession != SuccessionMode.Hereditary) return null;
        var eligible = State.Citizens.Values.Where(c => c.Nation == nation && c.Health > 0 &&
            c.Adult && c.Id != office.Citizen).ToArray();
        return eligible.Length > 0 ? SelectHeir(office, eligible).Item1 : null;
    }

    private void LeaveOffice(Nation nation, Office? office, string reason, Settlement? town = null)
    {
        if (office is null) return;
        string title = town is null ? nation.Name : $"governor of {town.Name}";
        Record(HistoricalEventKind.LeftOffice, nation.Id, office.Citizen, office.Name,
            town?.Center ?? nation.Capital, $"Left office · {title} · {reason}", town?.Id ?? 0, Day - office.SinceDay);
    }

    public ArchivedCitizen? KnownArchive(int viewer, int id) =>
        State.CitizenArchive.TryGetValue(id, out var entry) && (viewer < 0 || entry.Nation == viewer) ? entry : null;
}
