namespace Sovereign.Core;

public sealed partial class Simulation
{
    private bool OverdueCommute(Citizen worker, int nation, out Point work)
    {
        work = default;
        if (!CanOrder(worker, nation) || worker.WorkOrder != WorkerOrder.Automatic || worker.SeekingHomeSince > 0 ||
            worker.Migration is not null || worker.IslandCamp != 0 || worker.Court is not null || worker.AgentMission != 0 ||
            worker.PendingTasks is { Count: > 0 } || worker.RestedDay <= 0 || Day - worker.RestedDay < 8 ||
            !State.Buildings.TryGetValue(worker.Workplace, out var job) || !job.Complete || job.Health <= 0 ||
            job.Nation != nation || !State.Buildings.TryGetValue(worker.Home, out var home) || home.Nation != nation ||
            !home.Complete || home.Health <= 0) return false;
        work = BuildingEntrance(job);
        return home.Position.DistanceTo(work) >= LongCommute;
    }

    private bool NearJob(Point work, Building home) =>
        home.Position.DistanceTo(work) < Rules.Settlements.NeighborhoodRadius && CanCommute(home.Nation, work, home);

    // Assign newly opened rooms before the next workforce pass. Each move
    // frees a bed at the old address. No position, cargo or order changes.
    private void OfferNewRooms(Building home, int added)
    {
        var nation = State.Nations[home.Nation];
        if (added <= 0 || !nation.Computer || !nation.ConstructionAutomation) return;
        int remaining = Math.Min(added, Capacity(home) - Residents(home.Id) - ReservedBedsByHome().GetValueOrDefault(home.Id));
        if (remaining <= 0) return;
        var waiting = new List<Citizen>();
        foreach (var worker in State.Citizens.Values)
            if (OverdueCommute(worker, home.Nation, out var work) && worker.Home != home.Id && NearJob(work, home))
                waiting.Add(worker);
        foreach (var worker in waiting.OrderBy(p => p.RestedDay).ThenBy(p => p.Id).Take(remaining))
            ChangeResidence(worker, home);
    }

    // Use the same doors, distance thresholds and access rules as RehouseCommuters.
    private Building? CommuterProject(Nation nation, Building[] sites, Citizen[] people)
    {
        int id = nation.Id;
        if (!nation.Computer || !nation.ConstructionAutomation || nation.MealCoverage < .99f ||
            Beds(id) > people.Length + 4 || FoodDays(id, people.Length) < 8 ||
            nation.Amount(Resource.Gold) < 35 + 3 * people.Length * Rules.DailyWage ||
            !sites.Any(b => b.Kind == BuildingKind.TownHall && b.Complete && b.Health >= MaxStructureHealth(b) * .9f))
            return null;

        // A single late shift is not enough to trigger a capital project.
        var jobs = new List<Point>();
        foreach (var worker in people)
            if (OverdueCommute(worker, id, out var work)) jobs.Add(work);
        if (jobs.Count < 2) return null;
        var reserved = ReservedBedsByHome();
        int Used(Building home) => Residents(home.Id) + reserved.GetValueOrDefault(home.Id);
        foreach (var home in sites)
            if (Capacity(home) > Used(home)) jobs.RemoveAll(work => NearJob(work, home));
        if (jobs.Count < 2) return null;

        Building? best = null;
        int strongest = 1;
        float shortest = float.PositiveInfinity;
        foreach (var home in sites)
        {
            if (home.Kind != BuildingKind.House || Used(home) < Capacity(home) ||
                home.Health < MaxStructureHealth(home) * .9f || LevelOf(home, 1) is not { Maintenance: 0 } next ||
                next.Beds <= (LevelOf(home)?.Beds ?? 0) ||
                nation.Amount(Resource.Wood) < next.Wood + 35 || nation.Amount(Resource.Stone) < next.Stone + 18 ||
                nation.Amount(Resource.Gold) < next.Gold + 35 + 3 * people.Length * Rules.DailyWage ||
                nation.HousingArea is { } zone && !zone.Contains(home.Position, Rules.Buildings[home.Kind].Radius))
                continue;
            int count = 0;
            float distance = 0;
            foreach (var work in jobs)
                if (NearJob(work, home))
                {
                    count++;
                    distance += home.Position.DistanceTo(work);
                }
            if (count < 2 || count < strongest || count == strongest && distance >= shortest ||
                ImprovementProblem(id, home, ImprovementKind.Upgrade) is not null) continue;
            // Protect actual local meals as well as the national reserve.
            if (HasLocalInventories && !CanPayNearby(id, new() { [Resource.Food] =
                (Capacity(home) + next.Beds - (LevelOf(home)?.Beds ?? 0)) * Rules.Meal * 2 }, BuildingEntrance(home)))
                continue;
            (best, strongest, shortest) = (home, count, distance);
        }
        return best;
    }
}
