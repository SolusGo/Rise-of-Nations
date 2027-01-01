namespace Sovereign.Core;

public enum BuildingCommand
{
    Priority, Minimum, Maximum, CrewLock, FactoryPause, Retool, Recipe, AutoRecipe, SuspendRecipe,
    Recruit, Repair, AssignIdle, Upgrade
}

public sealed record BuildingDecision(int Site, string? Problem)
{
    public bool Applied => Problem == null;
}

public sealed partial class Simulation
{
    public bool AutomaticStaffing(Building site) => AutomaticJob(State.Nations[site.Nation], site);
    public bool AvailableForAssignment(Citizen citizen, int nation) => CanOrder(citizen, nation) && ReadyToBuild(citizen);

    private bool SiteOpen(Building b) => b.Health > 0 && b.Complete && b.Design?.Paused != true &&
        b.Factory is not ({ OperatorPause:true } or { AirPause:true }) &&
        (SettlementOf(b) is not { } town || Occupant(town) == null);

    public bool SiteOperational(Building b) => SiteOpen(b) &&
        (StaffingCapacity(b) == 0 || Workers(b.Id) >= Math.Max(1, b.MinimumWorkers));

    // In Ages the capital gains an optional teaching job. The ruler can
    // conduct civic business without turning that desk into a staffed school.
    // This exception is for government hosts only, never production or study.
    private bool InstitutionalHost(Nation n,Building b)
    {
        if(b.Nation!=n.Id)return false;
        if(SiteOperational(b))return true;
        return HasAges && b.Kind==BuildingKind.TownHall && b.MinimumWorkers==0 && StaffingLimit(b)>0 &&
            b.Position.DistanceTo(n.Capital)<10 && n.SeatLostDay==0 && n.Exile==null &&
            n.Leader is {} leader && State.Citizens.TryGetValue(leader.Citizen,out var c) && c.Nation==n.Id &&
            c.Health>0 && c.Field is not {Captor:>=0} && SiteOpen(b);
    }

    public IReadOnlyList<BuildingDecision> CommandBuildings(int nation, IEnumerable<int> buildings,
        BuildingCommand command, int value = 0, string recipe = "")
    {
        var decisions = new List<BuildingDecision>();
        // Match the idle crew policy and keep the national free reserve.
        var idle = command == BuildingCommand.AssignIdle ? IdleWorkers(nation).Where(ReadyToBuild)
            .Skip(State.Nations[nation].Administration.FreeWorkers).Select(c => c.Id).ToList() : null;
        // Each order spends from the balance left by the previous one. Dispatch
        // builders once, after funding, even for a nationwide selection.
        List<Building>? upgrades = null;
        foreach (int id in buildings.Distinct().Order())
        {
            var site = State.Buildings.GetValueOrDefault(id);
            string? problem = site == null || site.Nation != nation || site.Health <= 0 || State.Nations[nation].Computer ?
                "Building unavailable" : SettlementOf(site) is { } town && Occupant(town) != null ?
                "Settlement occupied" : Apply(site);
            decisions.Add(new(id, problem));
        }
        if (upgrades != null)
            DispatchIdleBuilders(State.Nations[nation], projects: upgrades);
        if (command == BuildingCommand.CrewLock && value == 1 && decisions.Any(r => r.Applied))
            ReconcileWorkforce(nation);
        return decisions;

        string? Apply(Building site)
        {
            int capacity = StaffingCapacity(site);
            if (command is BuildingCommand.Priority or BuildingCommand.Minimum or BuildingCommand.Maximum or BuildingCommand.CrewLock &&
                capacity == 0) return "No staff positions";
            switch (command)
            {
                case BuildingCommand.Priority:
                    if (value is < 0 or > 1) return "Invalid priority";
                    site.Priority = value;
                    break;
                case BuildingCommand.Minimum:
                    if (value < 0 || value > StaffingLimit(site)) return "Above staffing limit";
                    site.MinimumWorkers = value;
                    break;
                case BuildingCommand.Maximum:
                    if (value < 0 || value > capacity) return "Outside building capacity";
                    if (value < site.MinimumWorkers) return "Below minimum staffing";
                    site.MaximumWorkers = value;
                    break;
                case BuildingCommand.CrewLock:
                    if (value is < 0 or > 1) return "Choose automatic or manual staffing";
                    site.BlockAutomaticCrew = value == 1;
                    break;
                case BuildingCommand.FactoryPause:
                    if (!SetFactoryPause(nation, site.Id, value != 0)) return "Requires a finished factory";
                    break;
                case BuildingCommand.Retool:
                    return Retool(nation, site.Id);
                case BuildingCommand.Recipe:
                case BuildingCommand.AutoRecipe:
                case BuildingCommand.SuspendRecipe:
                    FoodOrder order = command == BuildingCommand.Recipe ? FoodOrder.Continuous :
                        command == BuildingCommand.AutoRecipe ? FoodOrder.Automatic : FoodOrder.Suspended;
                    if (!SetFoodOrder(nation, site.Id, order, recipe)) return "Requires a compatible food workshop and technology";
                    break;
                case BuildingCommand.Recruit:
                    if (!Enum.IsDefined((UnitKind)value) || !Rules.Units.ContainsKey((UnitKind)value)) return "Unknown unit";
                    return Recruit(nation, site.Id, (UnitKind)value);
                case BuildingCommand.Upgrade:
                    var issue = FundImprovement(nation, site, ImprovementKind.Upgrade);
                    if (issue == null && CanAutoStaff(site)) (upgrades ??= []).Add(site);
                    return issue;
                case BuildingCommand.Repair:
                    return StartImprovement(nation, site.Id, ImprovementKind.Repair);
                case BuildingCommand.AssignIdle:
                    if (idle!.Count == 0) return "No free workers above reserve";
                    if (!NeedsConstruction(site) && capacity == 0) return "No staff positions";
                    var report = AssignWorkplace(nation, idle, site.Id, includeRoute: false);
                    if (report.Accepted == 0) return report.Results.FirstOrDefault()?.Reason ?? "No eligible workers";
                    foreach (var result in report.Results)
                        if (result.Accepted) idle.Remove(result.Id);
                    break;
                default: return "Unknown building command";
            }
            return null;
        }
    }
}
