namespace Sovereign.Core;

public sealed record TownWorkplace(int Site, int Assigned, int Local, int Inbound, int Missing);
public sealed record TownEmployment(int Local, int Inbound, int Outbound, int Unsettled, int Gatherers, TownWorkplace[] Sites);

public sealed partial class Simulation
{
    private bool MayInspectTown(int viewer, int townId) =>
        State.Settlements.TryGetValue(townId, out var town) && (viewer == -1 || town.Nation == viewer);

    // Use actual home and workplace links. People between homes are not
    // commuters, and a direct gathering order need not have a workplace.
    public TownEmployment? TownJobs(int viewer, int townId)
    {
        if (!MayInspectTown(viewer, townId)) return null;
        var town = State.Settlements[townId];
        var assignments = new Dictionary<int, (int Local, int Inbound, int Unsettled)>();
        int local = 0, inbound = 0, outbound = 0, unsettled = 0, gatherers = 0;
        foreach (var person in State.Citizens.Values)
        {
            if (person.Nation != town.Nation || person.Health <= 0) continue;
            int home = HomeTown(person.Home);
            if (!State.Buildings.TryGetValue(person.Workplace, out var job) || job.Health <= 0 || job.Nation != town.Nation)
            {
                if (home == townId && person.WorkOrder == WorkerOrder.Gather) gatherers++;
                continue;
            }
            if (job.Settlement != townId)
            {
                if (home == townId && job.Settlement != 0) outbound++;
                continue;
            }
            var counts = assignments.GetValueOrDefault(job.Id);
            if (home == townId) { local++; counts.Local++; }
            else if (home != 0) { inbound++; counts.Inbound++; }
            else { unsettled++; counts.Unsettled++; }
            assignments[job.Id] = counts;
        }
        var sites = new List<TownWorkplace>();
        foreach (var site in State.Buildings.Values)
        {
            if (site.Settlement != townId || site.Nation != town.Nation || site.Health <= 0) continue;
            var counts = assignments.GetValueOrDefault(site.Id);
            int assigned = counts.Local + counts.Inbound + counts.Unsettled;
            if (assigned == 0 && !NeedsConstruction(site) && Rules.Buildings[site.Kind].Jobs == 0) continue;
            int minimum = Math.Min(site.MinimumWorkers, StaffingLimit(site));
            sites.Add(new(site.Id, assigned, counts.Local, counts.Inbound, Math.Max(0, minimum - assigned)));
        }
        return new(local, inbound, outbound, unsettled, gatherers,
            sites.OrderByDescending(s => s.Missing).ThenBy(s => s.Site).ToArray());
    }

    // Citizen IDs and town IDs can overlap. Governor events identify the
    // officeholder in Subject and the locality in Related.
    public IEnumerable<HistoricalEvent> TownChanges(int viewer, int townId)
    {
        if (!MayInspectTown(viewer, townId)) return [];
        return KnownHistory(viewer).Where(entry => entry.Kind switch
        {
            HistoricalEventKind.Governor or HistoricalEventKind.LeftOffice => entry.Related == townId,
            HistoricalEventKind.SettlementFounded or HistoricalEventKind.SettlementRenamed or
            HistoricalEventKind.SettlementTier or HistoricalEventKind.SettlementDistrict or
            HistoricalEventKind.SettlementAbandoned or HistoricalEventKind.Speciality or
            HistoricalEventKind.LocalPriority => entry.Subject == townId,
            _ => false
        }).Reverse();
    }
}
