namespace Sovereign.Core;

public sealed partial class Simulation
{
    // Existing jobs normally last until a worker leaves. An older camp
    // with full depots can otherwise keep every spare worker for decades
    // while the town lacks the other ingredient for its next home.
    private void RecoverHousingMaterials(Nation nation, List<Building> sites, List<Citizen> people)
    {
        bool restore = nation.SeatLostDay > 0 && !nation.Administration.Paused && nation.ConstructionAutomation;
        if (!nation.Computer || nation.MealCoverage < .99f ||
            !restore && (nation.CrowdedDays < CampaignDate.DaysPerYear || people.Count <= Beds(nation.Id))) return;
        var cost = Rules.Buildings[restore ? BuildingKind.CivicOffice : BuildingKind.House].Cost;
        float buffer = restore ? 1.4f : 3;
        bool Surplus(Building site) => site.Kind switch
        {
            BuildingKind.LumberCamp => nation.Amount(Resource.Wood) >= cost.GetValueOrDefault(Resource.Wood) * buffer,
            BuildingKind.Quarry => nation.Amount(Resource.Stone) >= cost.GetValueOrDefault(Resource.Stone) * buffer,
            BuildingKind.IronMine => nation.Amount(Resource.Iron) >= 30,
            BuildingKind.Marketplace => nation.Amount(Resource.Gold) >= people.Count * Rules.DailyWage * 7,
            _ => false
        };

        foreach (var job in sites)
        {
            if (job.Kind is not (BuildingKind.Quarry or BuildingKind.LumberCamp) || !job.Complete ||
                job.Health <= 0 || job.BlockAutomaticCrew || Workers(job.Id) >= Math.Min(StaffingLimit(job), restore ? 2 : 1) ||
                !SameShore(nation.Capital, job.Position) || SettlementOf(job)?.OccupyingNation is not null) continue;
            var resource = job.Kind == BuildingKind.Quarry ? Resource.Stone : Resource.Wood;
            if (nation.Amount(resource) >= cost.GetValueOrDefault(resource) ||
                SourceForBuilding(job) is not GatherSource deposit) continue;
            var candidates = people.Where(c => CanOrder(c, nation.Id) && c.WorkOrder == WorkerOrder.Automatic &&
                c.Id != nation.Leader?.Citizen && c.StrikeUntilDay <= Day && !c.Moving && c.Cargo == 0 &&
                (c.Activity is Activity.Idle or Activity.Working || restore && c.Activity == Activity.Gathering) && c.PendingTasks is not { Count: > 0 } &&
                c.Supply is null && c.Freight is null && c.Resupply is null && c.Migration is null && c.Court is null &&
                c.IslandCamp == 0 && c.AgentMission == 0 && nation.Expedition?.Settlers.Contains(c.Id) != true &&
                SameShore(c.Position, job.Position) && (c.Workplace == 0 ||
                    State.Buildings.TryGetValue(c.Workplace, out var donor) && donor.Complete && !donor.BlockAutomaticCrew && Surplus(donor) &&
                    Workers(donor.Id) > Math.Max(donor.MinimumWorkers, donor.Kind == BuildingKind.Marketplace ? 2 : 1)))
                .OrderBy(c => c.Workplace != 0).ThenBy(c => c.Activity != Activity.Idle)
                .ThenBy(c => c.Position.DistanceTo(deposit.Position)).ThenBy(c => c.Id);
            foreach (var candidate in candidates)
            {
                var target = GatheringPoint(candidate, deposit);
                if (TravelRoute(candidate.Position, target, nation.Id).Count == 0 ||
                    TravelRoute(target, Entrance(job, candidate.Id), nation.Id).Count == 0) continue;
                Release(candidate);
                Assign(candidate, job);
                return;
            }
        }
    }
}
