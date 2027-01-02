namespace Sovereign.Core;

public sealed class TownStaffing
{
    public bool Jobs { get; set; }
    public bool Food { get; set; }
    public bool Gathering { get; set; }
    public bool Repairs { get; set; }
    public bool ManualSites { get; set; }
}

public sealed record DiplomaticMandate(int Partner, TreatyKind Kind, int Deadline);

public sealed class Administration
{
    public SortedDictionary<int, TownStaffing> Towns { get; set; } = [];
    public SortedDictionary<TreatyKind, DiplomaticMandate> Mandates { get; set; } = [];
    public bool Paused { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool EvacuateFamilies { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool ReturnFamilies { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public SortedDictionary<int, TownShelterOrders>? ShelterOrders { get; set; }
    public bool AllocateJobs { get; set; } = true;
    public bool Gather { get; set; }
    public bool ProduceFood { get; set; }
    public bool Repair { get; set; }
    public bool EmergencyFood { get; set; }
    public bool Reinforce { get; set; } = true;
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool Recruit { get; set; }
    public bool Supply { get; set; } = true;
    public bool AllowDefensiveOrders { get; set; } = true;
    public int FreeWorkers { get; set; }
    public int DedicatedBuilders { get; set; }
    public SortedDictionary<BuildingKind, int> Priorities { get; set; } = [];
    public string LastAction { get; set; } = "";
}

public sealed partial class Simulation
{
    public bool AuthoriseOffer(int nation, int partner, TreatyKind kind)
    {
        if (!HasDiplomacy || State.Nations[nation].Computer || partner < 0 || partner >= State.Nations.Count ||
            partner == nation || !KnowsNation(nation, partner) || kind is not (TreatyKind.GrainSupply or TreatyKind.NonAggression))
            return false;
        State.Nations[nation].Administration.Mandates[kind] = new DiplomaticMandate(partner, kind, Day + 10);
        return true;
    }

    private void ReviewMandates(Nation nation, int population)
    {
        var policy = nation.Administration;
        if (!HasDiplomacy || policy.Paused || nation.Computer || policy.Mandates.Count == 0) return;
        foreach (var (kind, permission) in policy.Mandates.ToArray())
        {
            if (permission.Deadline <= Day || permission.Kind != kind ||
                kind is not (TreatyKind.GrainSupply or TreatyKind.NonAggression))
            {
                policy.Mandates.Remove(kind);
                policy.LastAction = "The authority to make an offer has expired.";
                continue;
            }
            bool trade = kind == TreatyKind.GrainSupply;
            if (trade && (FoodDays(nation.Id, population) >= 3 || nation.Amount(Resource.Gold) < 32))
            {
                policy.LastAction = "Grain imports wait for less than three days of food and at least 32 gold.";
                continue;
            }
            var result = ProposeTreaty(nation.Id, permission.Partner, kind, 8, trade ? 4 : 0);
            if (result.Problem is string reason)
            {
                policy.LastAction = $"{TreatyName(kind)} delayed. {reason}.";
                continue;
            }
            policy.Mandates.Remove(kind);
            policy.LastAction = $"Proposed {TreatyName(kind)} to {State.Nations[permission.Partner].Name}.";
            Tell(nation.Id, policy.LastAction);
        }
    }

    private static TownStaffing? StaffingOverride(Nation owner, Building site) =>
        site.Settlement == 0 ? null : owner.Administration.Towns.GetValueOrDefault(site.Settlement);

    private static bool RepairAllowed(Nation owner, Building site) =>
        StaffingOverride(owner, site)?.Repairs ?? owner.Administration.Repair;

    public void SetAdministrationPause(int nation, bool paused)
    {
        var owner = State.Nations[nation];
        if (owner.Computer) return;
        owner.Administration.Paused = paused;
        if (!paused)
        {
            ResumeCompanyDeliveries(nation);
            return;
        }
        ReconcileWorkforce(nation);
        StopRationWalks(nation);
        foreach (var worker in State.Citizens.Values.Where(c => c.Nation == nation && c.Resupply is { Automatic: true }))
        {
            // A carrier may take the paid load home during the pause.
            // Only a still-loaded and otherwise unassigned carrier can resume.
            var run = CarriesConvoyFood(worker) ? worker.Resupply : null;
            bool cart = worker.CartInUse;
            UnassignFreight(worker, "Automatic supply paused");
            worker.PausedDelivery = run;
            worker.CartInUse = cart && run != null;
        }
    }

    public void SetCrewLock(Building site, bool locked)
    {
        site.BlockAutomaticCrew = locked;
        if (locked) ReconcileWorkforce(site.Nation);
    }

    public string OrderTownFarm(int nation, int id)
    {
        if (!State.Settlements.TryGetValue(id, out var town) || town.Nation != nation || town.AbandonedDay is not null ||
            Occupant(town) is not null || State.Nations[nation].Computer) return "Select an unoccupied town under your control.";
        int[] idle = State.Citizens.Values.Where(person => CanOrder(person, nation) &&
            person.Workplace == 0 && person.WorkOrder == WorkerOrder.Automatic && person.Cargo <= .001f &&
            person.Migration is null && person.Resupply is null && person.Freight is null && person.Supply is null &&
            person.PendingTasks is not { Count: > 0 } && !person.Moving && person.StrikeUntilDay <= Day)
            .Select(person => person.Id).ToArray();
        if (idle.Length == 0) return "No idle workers are available.";
        if (!Plan(State.Nations[nation], BuildingKind.Farm, town.Center))
            return "Check available wood and reachable fertile land near this town.";
        var site = State.Buildings.Values.Last();
        int workers = OrderConstruction(nation, idle, site.Id);
        string message = $"Farm #{site.Id} ordered near {town.Name} with {workers} builders.";
        if (workers == 0) message += " Send a crew when the site is accessible.";
        else if (!State.Nations[nation].Administration.ProduceFood) message += " Assign harvesters after construction.";
        Record(HistoricalEventKind.Relief, nation, town.Id, town.Name, site.Position, message, site.Id, workers);
        return message;
    }

    public void ReconcileWorkforce(int nation)
    {
        var owner = State.Nations[nation];
        if (owner.Computer) return;
        var admin = owner.Administration;
        foreach (var worker in State.Citizens.Values)
        {
            if (worker.Nation != nation || worker.Reserved || worker.Migration is not null ||
                !State.Buildings.TryGetValue(worker.Workplace, out var site)) continue;
            if (worker.AutomaticUpgrade && !CanAutoStaff(site) ||
                worker.AutomaticRepair && (admin.Paused || !RepairAllowed(owner, site) || site.BlockAutomaticCrew) ||
                worker.WorkOrder == WorkerOrder.Automatic && !AutomaticJob(owner, site))
                Release(worker);
        }
        RefreshAssignments();
    }

    private void StopRationWalks(int nation)
    {
        if (State.Nations[nation].Computer) return;
        foreach (var person in State.Citizens.Values)
            if (person.Nation == nation && person.Unit is not null) FinishRationWalk(person);
        foreach (var site in State.Buildings.Values)
            if (site.Nation == nation && site.Queue.FirstOrDefault() is { ProvisionDepot: > 0 } course)
                SkipProvisioning(nation, site.Id, course.Citizen);
    }

    public void SetSupplyPermission(int nation, bool enabled)
    {
        State.Nations[nation].Administration.Supply = enabled;
        if (enabled) return;
        foreach (var worker in State.Citizens.Values.Where(c => c.Nation == nation)) worker.PausedDelivery = null;
        StopRationWalks(nation);
        foreach (var worker in State.Citizens.Values.Where(c => c.Nation == nation && c.Resupply is { Automatic: true }))
            UnassignFreight(worker, "Automatic supply disabled");
    }

    // A Hold can still be a march, a loaded delivery or part of a queue.
    // The roster only offers workers who have really finished their orders.
    public bool CanResumeWork(int nation, Citizen worker) =>
        !State.Nations[nation].Computer && CanOrder(worker, nation) &&
        worker.WorkOrder == WorkerOrder.Hold && worker.Activity == Activity.Idle && !worker.Moving &&
        worker.Workplace == 0 && worker.Cargo == 0 && worker.PendingTasks is not { Count: > 0 } &&
        worker.Supply is null && worker.Resupply is null && worker.Freight is null && worker.Court is null &&
        worker.Migration is null && worker.IslandCamp == 0 && worker.AgentMission == 0 &&
        worker.RescuedFrom == 0 && worker.StrikeUntilDay <= Day;

    public int ResumeHeldWorkers(int nation, IEnumerable<int> selection)
    {
        int[] ready = selection.Distinct().Where(id => State.Citizens.TryGetValue(id, out var worker) &&
            CanResumeWork(nation, worker)).ToArray();
        if (ready.Length > 0) ReleaseWorkers(nation, ready);
        return ready.Length;
    }

    public int AssignIdleCrew(Building site)
    {
        var workers = AvailableHousingBuilders(site.Nation, 0).OrderBy(c => c.Position.DistanceTo(site.Position))
            .Take(Rules.Buildings[site.Kind].Builders).Select(c => c.Id).ToArray();
        return OrderConstruction(site.Nation, workers, site.Id);
    }

    private void ReviewRepairs(Nation nation, Building[] buildings)
    {
        var admin = nation.Administration;
        if (admin.Paused || !admin.Repair && admin.Towns.Count == 0 ||
            !AvailableHousingBuilders(nation.Id, 0).Skip(admin.FreeWorkers).Any()) return;
        var site = buildings.Where(b => !b.BlockAutomaticCrew && b.Complete && RepairAllowed(nation, b) &&
                Builders(b) < Rules.Buildings[b.Kind].Builders &&
                (b.Improvement?.Kind == ImprovementKind.Repair || b.Improvement is null && b.Health < MaxStructureHealth(b) * .95f))
            .OrderByDescending(b => b.Priority).ThenBy(b => b.Health / MaxStructureHealth(b)).FirstOrDefault();
        if (site is null) return;
        if (site.Improvement is null && StartImprovement(nation.Id, site.Id, ImprovementKind.Repair) is string reason)
        {
            admin.LastAction = $"Repair #{site.Id} waiting. {reason}";
            return;
        }
        if (site.Improvement?.Kind != ImprovementKind.Repair) return;
        var available = AvailableHousingBuilders(nation.Id, 0).OrderBy(c => c.Position.DistanceTo(site.Position)).ToArray();
        int count = 0;
        foreach (var worker in available.Take(Math.Max(0, available.Length - admin.FreeWorkers)))
        {
            if (Builders(site) >= Rules.Buildings[site.Kind].Builders) break;
            if (!SendBuilder(worker, site)) continue;
            worker.AutomaticRepair = true;
            count++;
        }
        admin.LastAction = count > 0 ? $"Assigned {count} to repair #{site.Id}." : $"Repair #{site.Id} waiting for access or a free slot.";
    }

    // A construction limit applies to builders. This separate order sets
    // permanent jobs once, leaving ordinary assignment and locks in charge.
    public bool PlanOpeningCrew(int nation, int siteId, int minimum, int maximum)
    {
        if (!State.Buildings.TryGetValue(siteId, out var site) || site.Nation != nation || site.Complete ||
            site.Health <= 0 || Rules.Buildings[site.Kind].Jobs <= 0 ||
            minimum < 0 || minimum > maximum || maximum > Rules.Buildings[site.Kind].Jobs) return false;
        bool staffSite=site.OnCompletion?.StaffSite==true;
        site.OnCompletion = !staffSite && minimum == 0 && maximum == Rules.Buildings[site.Kind].Jobs
            ? null : new OpeningCrew(minimum, maximum) { StaffSite=staffSite };
        return true;
    }

    private void OpenWorkplace(Building site)
    {
        int capacity = Rules.Buildings[site.Kind].Jobs;
        var order = site.OnCompletion;
        site.OnCompletion = null;
        site.MaximumWorkers = order == null ? null : Math.Clamp(order.Maximum, 0, capacity);
        site.MinimumWorkers = order == null ? 0 : Math.Clamp(order.Minimum, 0, StaffingLimit(site));
    }

    public int StaffingCapacity(Building site) => site.Complete
        ? Math.Max(Rules.Buildings[site.Kind].Jobs, FoodJobs(site)) : Rules.Buildings[site.Kind].Builders;

    public int StaffingLimit(Building site)
    {
        int capacity = StaffingCapacity(site);
        return Math.Clamp(site.MaximumWorkers ?? capacity, 0, capacity);
    }

    private bool AutomaticJob(Nation nation, Building site)
    {
        if (!site.Complete) return CanAutoStaff(site);
        if (site.Kind == BuildingKind.LumberCamp && TimberIn(site.Position, LoggingRange).Trees == 0) return false;
        if (nation.Computer) return true;
        var policy = nation.Administration;
        if (policy.Paused || site.BlockAutomaticCrew) return false;
        var local = StaffingOverride(nation, site);
        return site.Kind switch
        {
            BuildingKind.GatheringCamp or BuildingKind.HuntingCamp or BuildingKind.Farm or BuildingKind.Pasture => local?.Food ?? (policy.ProduceFood || policy.EmergencyFood && nation.MealCoverage < .99f ||
                HasFood && FoodPlan(nation.Id) is { Automation:true } food && (site.Kind switch {
                    BuildingKind.Farm=>food.Farm, BuildingKind.Pasture=>food.Herd, BuildingKind.GatheringCamp=>food.Forage, _=>food.Hunt })),
            BuildingKind.LumberCamp or BuildingKind.TreeFarm or BuildingKind.Quarry or BuildingKind.IronMine => local?.Gathering ?? policy.Gather,
            _ => local?.Jobs ?? policy.AllocateJobs
        };
    }
}
