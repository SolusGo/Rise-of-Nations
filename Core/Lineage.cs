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
        int appointed = State.Nations[nation].Ministry.CrownHeir;
        if (appointed != office.Citizen && State.Citizens.TryGetValue(appointed,out var heir) &&
            heir.Nation == nation && heir.Health > 0 && heir.Field is not { Captor:>=0 }) return heir;
        var eligible = State.Citizens.Values.Where(c => CanServe(c,nation) && c.Id != office.Citizen).ToArray();
        return eligible.Length > 0 ? SelectHeir(office, eligible).Item1 : null;
    }

    private void LeaveOffice(Nation nation, Office? office, string reason, Settlement? town = null)
    {
        if (office is null) return;
        string title = town is null ? nation.Name : $"governor of {town.Name}";
        Record(HistoricalEventKind.LeftOffice, nation.Id, office.Citizen, office.Name,
            town?.Center ?? nation.Capital, $"Left office · {title} · {reason}", town?.Id ?? 0, Day - office.SinceDay);
    }

    // A person can leave several countries and still be alive. Only the country
    // they leave keeps this snapshot. The global archive remains a death register.
    private void RecordDeparture(Citizen person, int destination)
    {
        var origin = State.Nations[person.Nation];
        var host = State.Nations[destination];
        string cause = $"Settled in {host.Name} under a shelter agreement";
        (origin.Departures ??= [])[person.Id] = new ArchivedCitizen(person.Id, origin.Id, person.PersonalName,
            person.Family, person.Parent, person.Household, person.Age, Day, person.LastTrade ??
            (person.Adult ? "Resident" : "Child"), cause, person.ServiceDays, 0, [], 0)
        { Emigrated = true, Identity = CitizenIdentity.From(person), Academic = AcademicRecord.From(person.CareerStudy) };
        host.Departures?.Remove(person.Id);
        if (host.Departures?.Count == 0) host.Departures = null;
        Record(HistoricalEventKind.Departure, origin.Id, person.Id, person.PersonalName, person.Position, cause, destination);
    }

    public ArchivedCitizen? KnownArchive(int viewer, int id)
    {
        if (State.CitizenArchive.TryGetValue(id, out var entry) && (viewer < 0 || entry.Nation == viewer)) return entry;
        if ((uint)viewer >= State.Nations.Count || State.Citizens.GetValueOrDefault(id)?.Nation == viewer) return null;
        return State.Nations[viewer].Departures?.GetValueOrDefault(id);
    }

    public IEnumerable<ArchivedCitizen> KnownArchives(int viewer)
    {
        foreach (var entry in State.CitizenArchive.Values)
            if (viewer < 0 || entry.Nation == viewer) yield return entry;
        if ((uint)viewer >= State.Nations.Count || State.Nations[viewer].Departures is not { } departed) yield break;
        foreach (var entry in departed.Values)
            if (KnownArchive(viewer, entry.Id) == entry) yield return entry;
    }
}
