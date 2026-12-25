namespace Sovereign.Core;

public sealed record DistrictLink(int Hub, int Days, bool Joined = false);

public sealed partial class Simulation
{
    public bool SetSeparateAdministration(int nation, int id, bool separate)
    {
        if (!State.Settlements.TryGetValue(id, out var town) || town.Nation != nation || town.Capital ||
            town.AbandonedDay is not null || Occupant(town) is not null) return false;
        town.KeepSeparate = separate;
        if (separate) town.District = null;
        SettlementRevision++;
        return true;
    }

    // A hamlet can share administration with an established centre. Homes, stock,
    // jobs and the old town record remain in place, even when the link later ends.
    internal void ReviewDistricts()
    {
        if (!State.Settlements.Values.Any(t => !t.Capital && (t.AbandonedDay is null || t.District is not null))) return;
        var rules = Rules.Settlements;
        var residents = State.Citizens.Values.Where(p => p.Health > 0 && State.Buildings.ContainsKey(p.Home))
            .ToLookup(p => State.Buildings[p.Home].Settlement);
        var hubs = State.Settlements.Values.Where(t => t.District is { Joined: true })
            .Select(t => t.District!.Hub).ToHashSet();
        bool changed = false;
        foreach (var town in State.Settlements.Values)
        {
            if (town.Capital)
            {
                town.District = null;
                continue;
            }
            if (town.District is { Joined: true } district)
            {
                if (!State.Settlements.TryGetValue(district.Hub, out var hub) || hub.Nation != town.Nation ||
                    hub.AbandonedDay is not null)
                {
                    Restore(town, "The former centre can no longer administer this district");
                    continue;
                }
                int here = 0, localJobs = 0;
                foreach (var person in residents[hub.Id])
                {
                    if (person.Nation != town.Nation || person.Health <= 0 ||
                        !State.Buildings.TryGetValue(person.Home, out var home) || home.Settlement != hub.Id ||
                        !InDistrict(home.Position, town, hub)) continue;
                    here++;
                    if (Workplace(person) is { } work && InDistrict(work, town, hub)) localJobs++;
                }
                int days = here >= rules.ResidentsByTier[0] && localJobs >= here * rules.CommuteShare &&
                    Occupant(hub) is null ? district.Days + 1 : 0;
                if (days >= rules.LocalWorkDays)
                    Restore(town, $"Local jobs returned for {days} days. {localJobs} of {here} residents work in the district");
                else if (days != district.Days) town.District = district with { Days = days };
                continue;
            }
            var nation = State.Nations[town.Nation];
            if (town.AbandonedDay is not null || town.KeepSeparate || town.Residents < rules.ResidentsByTier[0] ||
                town.Residents >= rules.ResidentsByTier[1] || town.Governor is not null || town.Loyalty < 50 ||
                town.Movement?.Stage is MovementStage.Referendum or MovementStage.Contested or MovementStage.Organising ||
                town.Labour.Stage is LabourStage.Strike or LabourStage.Petition || Occupant(town) is not null ||
                town.PauseHousing || town.SpareBedTarget != 2 || town.AllowOutsideHousing || hubs.Contains(town.Id) ||
                town.FoodCharterDay > 0 || town.Programme != CommunityProgramme.OpenForum || nation.Administration.Towns.ContainsKey(town.Id) ||
                nation.HousingDistricts.Values.Any(zone => zone.Settlement == town.Id) ||
                !State.Buildings.TryGetValue(town.AnchorBuilding, out var anchor) || anchor.Nation != town.Nation || !anchor.Complete || anchor.Health <= 0)
            {
                town.District = null;
                continue;
            }
            var centre = State.Settlements.Values.Where(other => other.Nation == town.Nation && other.Id != town.Id &&
                    other.AbandonedDay is null && other.Residents >= rules.ResidentsByTier[1] &&
                    other.Center.DistanceTo(town.Center) <= rules.CatchmentRadius && Occupant(other) is null)
                .OrderBy(other => other.Center.DistanceTo(town.Center)).ThenBy(other => other.Id).FirstOrDefault();
            if (centre is null || !State.Buildings.TryGetValue(centre.AnchorBuilding, out var destination) ||
                destination.Nation != town.Nation || !destination.Complete || destination.Health <= 0)
            {
                town.District = null;
                continue;
            }
            int commuters = 0;
            foreach (var person in residents[town.Id])
            {
                if (person.Nation != town.Nation || person.Health <= 0 ||
                    !State.Buildings.TryGetValue(person.Home, out var home) || home.Settlement != town.Id ||
                    Workplace(person) is not Point work) continue;
                if (work.DistanceTo(centre.Center) < work.DistanceTo(town.Center) &&
                    work.DistanceTo(centre.Center) <= rules.NeighborhoodRadius) commuters++;
            }
            if (commuters < town.Residents * rules.CommuteShare)
            {
                town.District = null;
                continue;
            }
            Point from = BuildingEntrance(anchor);
            var route = TravelRoute(from, BuildingEntrance(destination), town.Nation);
            if (route.Count == 0 || TravelCost(from, route) > rules.DistrictTravelLimit ||
                HasConflictingSites(town, centre))
            {
                town.District = null;
                continue;
            }
            int sustained = town.District?.Hub == centre.Id ? town.District.Days + 1 : 1;
            town.District = new DistrictLink(centre.Id, sustained);
            if (sustained < rules.IntegrationDays) continue;
            string cause = $"Joined {centre.Name} as a district after {sustained} days of commuting. {commuters} of {town.Residents} residents work closer to the centre";
            town.District = new DistrictLink(centre.Id, 0, true);
            town.AbandonedDay = Day;
            town.Residents = town.ResidentsEmployed = 0;
            Report(town, centre.Id, cause);
        }
        if (changed)
        {
            RefreshSettlementLinks();
            UpdateSettlementTotals(advance: false);
        }

        // A merger must not hand outlying homes or industries to an unrelated third town.
        bool HasConflictingSites(Settlement child, Settlement hub)
        {
            var others = State.Settlements.Values.Where(t => t.Nation == child.Nation && t.Id != child.Id &&
                t.Id != hub.Id && t.AbandonedDay is null).ToArray();
            foreach (var site in State.Buildings.Values)
            {
                if (site.Settlement != child.Id || site.Kind is BuildingKind.Road or BuildingKind.Wall) continue;
                float distance = site.Position.DistanceTo(hub.Center);
                if (distance > rules.CatchmentRadius || others.Any(t => t.Center.DistanceTo(site.Position) <= distance)) return true;
                if (site.Kind == BuildingKind.House &&
                    TravelRoute(BuildingEntrance(site), BuildingEntrance(State.Buildings[hub.AnchorBuilding]), child.Nation).Count == 0)
                    return true;
            }
            return false;
        }

        bool InDistrict(Point position, Settlement local, Settlement centre) =>
            position.DistanceTo(local.Center) <= rules.NeighborhoodRadius &&
            position.DistanceTo(local.Center) < position.DistanceTo(centre.Center);

        Point? Workplace(Citizen person) => person.WorkOrder == WorkerOrder.Gather && person.GatherTarget is { } task
            ? task.Position : State.Buildings.TryGetValue(person.Workplace, out var job) && job.Complete &&
                job.Health > 0 && job.Nation == person.Nation ? job.Position : null;

        void Restore(Settlement town, string cause)
        {
            int parent = town.District!.Hub;
            town.District = null;
            town.AbandonedDay = null;
            town.VacantDays = town.TierDays = 0;
            Report(town, parent, $"Separate town administration restored. {cause}");
        }

        void Report(Settlement town, int hub, string cause)
        {
            changed = true;
            Record(HistoricalEventKind.SettlementDistrict, town.Nation, town.Id, town.Name, town.Center, cause, hub);
            Tell(town.Nation, $"{town.Name} · {cause}");
        }
    }
}
