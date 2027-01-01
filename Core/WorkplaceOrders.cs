namespace Sovereign.Core;

public sealed record WorkplaceDecision(int Id, int Site, Point Destination, string Reason)
{
    public bool Accepted => Reason.Length == 0;
}

public sealed record WorkplaceReport(string Role, int Staff, int Limit, int Eligible,
    IReadOnlyList<WorkplaceDecision> Results, string Summary)
{
    public int Accepted => Results.Count(r => r.Accepted);
    public int Vacancies => Math.Max(0, Limit - Staff);
}

public sealed partial class Simulation
{
    // Do not cancel another job, release a reservation or spend materials until both
    // the person and a real, reachable vacancy have been checked.
    public string? WorkerBlock(Citizen c, int nation)
    {
        if (c.Nation != nation || c.Health <= 0) return "Worker unavailable";
        if (c.Unit != null) return "Soldiers cannot take civilian jobs";
        if (c.Embarked != 0 || c.Wild?.Boat != null) return "Worker is aboard transport";
        if (!c.Adult) return "Too young to work";
        if (c.Age >= Rules.RetirementAge) return "Worker has retired";
        if (c.Reserved) return "Reserved for service";
        if (c.StrikeUntilDay > Day) return "Labour dispute in progress";
        if (c.IslandCamp != 0 || c.Migration != null || c.Court != null || c.RescuedFrom != 0 ||
            c.AgentMission != 0) return "Temporarily assigned elsewhere";
        if (c.Freight != null || c.Supply != null || c.Resupply != null || c.PausedDelivery != null ||
            c.WorkOrder is WorkerOrder.Freight or WorkerOrder.Resupply)
            return "Reserved delivery in progress";
        if (c.Cargo > 0) return "Finish delivering carried goods first";
        return null;
    }

    public string EmploymentStatus(Citizen c)
    {
        if (c.Health <= 0 || c.Unit != null || !c.Adult || c.Age >= Rules.RetirementAge) return "Unavailable";
        if (c.Embarked != 0 || c.StrikeUntilDay > Day || c.Reserved) return "Temporarily absent";
        if (c.Migration != null || c.Court != null || c.Freight != null || c.Resupply != null ||
            c.IslandCamp != 0 || c.AgentMission != 0) return "Temporarily reassigned";
        string mode = c.WorkOrder == WorkerOrder.Automatic ? "Automatic" : "Manual";
        if (c.Activity is Activity.Resting or Activity.GoingHome) return $"{mode} · on break";
        if (c.RouteFailures > 0) return $"{mode} · workplace inaccessible";
        if (c.TrafficWait >= Rules.TickRate || c.RouteDeferredAt > 0) return $"{mode} · waiting for access";
        if (c.Cargo > 0) return $"{mode} · delivering {c.CargoKind}";
        if (c.Supply != null) return $"{mode} · collecting building materials";
        if (c.WorkOrder == WorkerOrder.Hold) return c.Moving ? "Manual · travelling" : "Manual · awaiting orders";
        if (c.Workplace == 0 && c.ManualGround == 0 && c.GatherTarget == null) return "Released to automation";
        if (c.Moving) return $"{mode} · travelling to work";
        if (c.Activity == Activity.Idle)
            return c.ManualGround != 0 ? $"{mode} · awaiting available catch" : $"{mode} · waiting for materials or storage";
        return $"{mode} · {Occupation(c)}";
    }

    private string WorkplaceRole(Building site)
    {
        if (TeachingTier(site) > 0) return site.Kind == BuildingKind.ResearchInstitute ? "Researcher" : "Scholar";
        if (FoodJobs(site) > 0 && Rules.Buildings[site.Kind].Jobs == 0) return "Food processor";
        return TradeAt(site.Kind);
    }

    private static WorkplaceReport WorkReport(string role, string name, int staff, int limit, int eligible,
        List<WorkplaceDecision> decisions, bool preview)
    {
        int accepted = decisions.Count(d => d.Accepted);
        string message = $"{name} · {staff}/{limit} · {Math.Max(0,limit-staff)} open";
        if (preview) message += $" · {eligible} eligible";
        if (accepted != 0)
        {
            string job = role.ToLowerInvariant();
            if (accepted != 1 && job != "ground crew") job += "s";
            message += preview ? $"\nAssign {accepted} {job}" : $"\n+{accepted} {job} assigned";
        }
        if (decisions.Count > accepted)
        {
            var issues = decisions.Where(d => !d.Accepted).GroupBy(d => d.Reason)
                .OrderByDescending(g => g.Count()).ToArray();
            string reasons = issues.Length == 1 ? issues[0].Key :
                string.Join(" · ",issues.Select(g => $"{g.Key} ({g.Count()})"));
            message += $"\n{reasons} · {decisions.Count-accepted} unchanged";
        }
        if (decisions.Count == 0) message += "\nSelect a worker first";
        return new(role, staff, limit, eligible, decisions, message);
    }

    private sealed class WorkSlot(Building site, int used, int limit, string? issue)
    {
        public readonly Building Site = site;
        public readonly int Limit = limit;
        public readonly string? Issue = issue;
        public int Used = used;
    }

    private string? JobProblem(Building site, bool construction, bool repair, bool housing, int limit)
    {
        if (site.Health <= 0) return "Building destroyed";
        if (SettlementOf(site) is { } town && Occupant(town) != null) return "Settlement is occupied";
        if (repair && site.Improvement?.Kind != ImprovementKind.Repair)
            return ImprovementProblem(site.Nation, site, ImprovementKind.Repair);
        if (!construction && !housing)
        {
            var rule = Rules.Buildings[site.Kind];
            if (site.Design?.Paused == true || site.Factory is {OperatorPause:true} or {AirPause:true})
                return "Production paused";
            if (site.Health < MaxStructureHealth(site) - .01f) return "Damaged building · request repairs first";
            if (rule.Technology is string tech && !State.Nations[site.Nation].Research.Completed.Contains(tech))
                return $"Requires {Rules.Technologies.GetValueOrDefault(tech)?.Name ?? tech}";
            if (StaffingCapacity(site) == 0) return "No staffed jobs here";
            if (HasAges && TeachingTier(site) > 0 && BlocksMovement(site.Nation, BuildingEntrance(site)))
                return "Clear the teaching entrance";
        }
        return limit == 0 ? "Maximum staff is zero · increase in Staffing" : null;
    }

    public WorkplaceReport AssignWorkplace(int nation, IEnumerable<int> ids, int siteId, bool preview = false,
        bool distribute = false, bool repair = false, bool preserveQueue = false, AfterBuild after = AfterBuild.Hold,
        bool includeRoute = true)
    {
        if (!State.Buildings.TryGetValue(siteId, out var primary) || primary.Nation != nation || primary.Health <= 0)
        {
            const string why = "Select a building you control";
            return new("Worker", 0, 0, 0, ids.Distinct().Select(id => new WorkplaceDecision(id, siteId, default, why)).ToArray(), why);
        }

        bool road = includeRoute && IsRouteSegment(primary.Kind) && !repair;
        bool build = repair || NeedsConstruction(primary) || road;
        bool house = !build && primary.Kind == BuildingKind.House;
        string name = Rules.Buildings[primary.Kind].Name;
        string role = repair || primary.Improvement?.Kind == ImprovementKind.Repair ? "Repairer" :
            build ? "Builder" : house ? "Resident" : WorkplaceRole(primary);
        var reservations = house ? ReservedBedsByHome() : null;
        var slots = new List<WorkSlot>();
        void Include(Building site)
        {
            int limit = house ? Capacity(site) : build && site.Complete ? Rules.Buildings[site.Kind].Builders : StaffingLimit(site);
            int staff = house ? Residents(site.Id) + reservations!.GetValueOrDefault(site.Id) :
                build ? Builders(site) : Workers(site.Id);
            slots.Add(new(site, staff, limit, JobProblem(site, build, repair, house, limit)));
        }
        if (!road || NeedsConstruction(primary)) Include(primary);
        if (road)
        {
            foreach (var site in RoadRoute(primary))
                if (site.Id != primary.Id && NeedsConstruction(site)) Include(site);
        }
        else if (distribute && !build && !house)
        {
            foreach (var site in _sites.Around(primary.Position, 55).Where(s => s != primary && s.Kind == primary.Kind &&
                s.Nation == nation && s.Health > 0 && s.Complete && !NeedsConstruction(s) &&
                s.Position.DistanceTo(primary.Position) <= 55 && State.Buildings.ContainsKey(s.Id))
                .OrderBy(s => s.Position.DistanceTo(primary.Position)).ThenBy(s => s.Id))
                Include(site);
        }
        int staff = slots.Sum(s => s.Used), limit = slots.Sum(s => s.Limit), eligible = 0;
        if (slots.Count > 1) name += $" · {slots.Count} sites";
        var decisions = new List<WorkplaceDecision>();
        foreach (int id in ids.Distinct().OrderBy(id => State.Citizens.TryGetValue(id, out var c)
            ? c.Position.DistanceTo(primary.Position) : float.PositiveInfinity).ThenBy(id => id))
        {
            var worker = State.Citizens.GetValueOrDefault(id);
            var problem = worker == null ? "Worker unavailable" : WorkerBlock(worker, nation);
            if (worker == null || problem != null)
            {
                decisions.Add(new(id, siteId, primary.Position, problem ?? "Worker unavailable"));
                continue;
            }
            eligible++;
            string? failure = null;
            WorkplaceDecision? decision = null;
            foreach (var slot in slots)
            {
                var site = slot.Site;
                if (slot.Issue != null) { failure ??= slot.Issue; continue; }
                bool already = house ? worker.Home == site.Id : worker.Workplace == site.Id &&
                    (!site.Complete || build == (worker.WorkOrder == WorkerOrder.Build));
                if (already && (house || worker.WorkOrder == WorkerOrder.Workplace && worker.ManualGround == 0))
                {
                    failure ??= house ? "Already living here" : "Already assigned here";
                    continue;
                }
                if (!already && slot.Used >= slot.Limit)
                {
                    failure ??= house ? "House full" : build ? "Construction crew full" : "Workplace full";
                    continue;
                }
                Point goal = house ? HomePosition(site, id) : WorkPosition(site, worker);
                if (!SameShore(worker.Position, goal))
                {
                    failure = "Another island · transport required";
                    continue;
                }
                var path = build && !site.Complete && CanJoinWall(site.Kind)
                    ? BuilderRoute(worker, site, out goal) : TravelRoute(worker.Position, goal, nation);
                if (path.Count == 0)
                {
                    failure = "No accessible route to this site";
                    continue;
                }
                if (!preview)
                {
                    if (repair && site.Improvement == null && StartImprovement(nation, site.Id, ImprovementKind.Repair) is { } blocked)
                    {
                        failure = blocked;
                        continue;
                    }
                    if (house)
                    {
                        // Preserve any employment. Idle citizens can visit the home
                        // immediately without cancelling an active gathering trip.
                        worker.Home = site.Id;
                        worker.SeekingHomeSince = 0;
                        if (worker.Workplace == 0 && worker.WorkOrder is WorkerOrder.Automatic or WorkerOrder.Hold)
                        {
                            BeginWorkOrder(worker, worker.WorkOrder, preserveQueue);
                            worker.WorkPoint = goal;
                            FollowRoute(worker, goal, path);
                            worker.Activity = Activity.GoingHome;
                        }
                    }
                    else
                    {
                        int former = worker.WorkOrder == WorkerOrder.Build ? worker.PreviousWorkplace : worker.Workplace;
                        BeginWorkOrder(worker, build ? WorkerOrder.Build : WorkerOrder.Workplace, preserveQueue);
                        if (build)
                        {
                            worker.AfterBuilding = after;
                            worker.PreviousWorkplace = after == AfterBuild.ReturnToWorkplace ? former : 0;
                        }
                        Assign(worker, site);
                        if (!build && HasAges && TeachingTier(site) > 0)
                            AppointFaculty(nation, worker, site, retainLead:true);
                        FollowRoute(worker, goal, path);
                        worker.Activity = Activity.GoingToWork;
                    }
                }
                if (!already) slot.Used++;
                decision = new(id, site.Id, goal, "");
                break;
            }
            decisions.Add(decision ?? new(id, siteId, primary.Position, failure ?? "No vacancy"));
        }
        if (!preview && house && decisions.Any(d => d.Accepted)) RefreshAssignments();
        return WorkReport(role, name, preview ? staff : slots.Sum(s => s.Used), limit, eligible, decisions, preview);
    }

    private void BeginWorkOrder(Citizen worker, WorkerOrder order, bool preserveQueue)
    {
        Release(worker);
        if (!preserveQueue) ClearWorkerQueue(worker);
        worker.WorkOrder = order;
        worker.GatherTarget = null;
    }
}
