namespace Sovereign.Core;

public enum ImprovementKind { Upgrade, Repair, Renovate, FoodAddition, Institution }

public sealed record LevelRule(string Name, int Residents = 0, int Beds = 0, int Storage = 0,
    float RoadBonus = 0, float Wood = 0, float Stone = 0, float Gold = 0, float Seconds = 1, float Maintenance = 0,
    string? Technology = null);

public sealed class BuildingImprovement
{
    public ImprovementKind Kind { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public FoodFacility? Addition { get; set; }
    public float Progress { get; set; }
    public float Seconds { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int DesignTarget {get;set;}
    public float RepairAmount { get; set; }
    public Dictionary<Resource, float> Cost { get; set; } = [];
}

public sealed partial class Simulation
{
    public static bool NeedsConstruction(Building site) => !site.Complete || site.Improvement is not null;

    public LevelRule? LevelOf(Building site, int offset = 0) =>
        Rules.BuildingLevels.TryGetValue(site.Kind, out var levels) && site.Level + offset >= 1 && site.Level + offset <= levels.Length
            ? levels[site.Level + offset - 1] : null;

    public float RoadBonus(Building road) => (LevelOf(road)?.RoadBonus ?? Rules.Buildings[road.Kind].SpeedBonus)
        + (road.Design is {} d ? .025f*(d.Installed-1)+.08f*d.Pavement:0);
    public float MaxStructureHealth(Building site) => Rules.Buildings[site.Kind].Health*
        (site.Design is {} d?1+(d.Installed-1)*(IsRampart(site.Kind)?.05f:.018f)+.06f*d.Frame:1);

    public string? ImprovementProblem(int nation, Building site, ImprovementKind kind)
    {
        if (site.Nation != nation || !site.Complete || site.Health <= 0)
            return "Select a finished building you control";
        if (site.Improvement is not null)
            return "A crew already has a project here";
        if(!Enum.IsDefined(kind))return "Unknown project";
        if (kind == ImprovementKind.FoodAddition) return "Choose an annex in Food & Agriculture";
        if (kind == ImprovementKind.Institution) return "Choose the institutional rooms in Government";
        if(kind==ImprovementKind.Renovate)
        {
            if(site.Design is not {} design || design.Installed>=CurrentAge(nation))return "No later design";
            if(design.Protected)return "This site is preserved";
            if(IsMonument(site.Kind))return "Landmark architecture is preserved";
            if(site.Health<MaxStructureHealth(site)*.7f)return "Repair serious damage first";
        }
        if (kind == ImprovementKind.Repair && site.Health >= MaxStructureHealth(site) - .01f)
            return "The structure has full integrity";
        if (kind == ImprovementKind.Upgrade)
        {
            var next = LevelOf(site, 1);
            if (next is null) return site.Level > 1 ? "The structure is at its highest level" : "This structure has no upgrade";
            var town = SettlementOf(site);
            if (next.Residents > 0 && (town?.Residents ?? 0) < next.Residents)
                return $"Needs a settlement with {next.Residents} residents";
            if (site.Level >= 3 && (town?.Happiness ?? 0) < 60)
                return "Needs a settlement with at least 60% happiness";
            if (site.Level >= 4 && town?.Governor is null)
                return "Needs a governor to manage the work";
            if (next.Technology is string key && !State.Nations[nation].Research.Completed.Contains(key))
                return $"Requires {Rules.Technologies[key].Name}";
        }
        return CanPayNearby(nation, ProjectCost(site, kind), BuildingEntrance(site)) ? null : "Insufficient nearby materials";
    }

    public Dictionary<Resource, float> ProjectCost(Building site, ImprovementKind kind)
    {
        var result = new Dictionary<Resource, float>();
        if(kind==ImprovementKind.Renovate)
        {
            int delta=CurrentAge(site.Nation)-(site.Design?.Installed??0);
            result[Resource.Wood]=4+delta;
            result[Resource.Stone]=3+delta;
            result[Resource.Gold]=2+delta*2;
        }
        else if (kind == ImprovementKind.Upgrade && LevelOf(site, 1) is LevelRule tier)
        {
            if (tier.Wood > 0) result[Resource.Wood] = tier.Wood;
            if (tier.Stone > 0) result[Resource.Stone] = tier.Stone;
            if (tier.Gold > 0) result[Resource.Gold] = tier.Gold;
        }
        else if (kind == ImprovementKind.Repair)
        {
            var rule = Rules.Buildings[site.Kind];
            float fraction = Math.Clamp(1 - site.Health / MaxStructureHealth(site), 0, 1);
            foreach (var (material, cost) in rule.Cost)
                if (material != Resource.Gold && cost > 0) result[material] = MathF.Ceiling(cost * fraction * .56f);
        }
        return result;
    }

    public string? StartImprovement(int nation, int building, ImprovementKind kind)
    {
        if (!State.Buildings.TryGetValue(building, out var site)) return "The building is gone";
        var issue = FundImprovement(nation, site, kind);
        if (issue == null && kind == ImprovementKind.Upgrade && !State.Nations[nation].Computer && CanAutoStaff(site))
            DispatchIdleBuilders(State.Nations[nation], site.Id);
        return issue;
    }

    private string? FundImprovement(int nation, Building site, ImprovementKind kind)
    {
        if (ImprovementProblem(nation, site, kind) is string problem) return problem;
        var cost = ProjectCost(site, kind);
        foreach (var (material, amount) in cost) SpendNear(nation, material, amount, BuildingEntrance(site));
        float missing = MaxStructureHealth(site) - site.Health;
        site.Improvement = new BuildingImprovement
        {
            DesignTarget=kind==ImprovementKind.Renovate?CurrentAge(nation):0,
            Kind = kind, Cost = cost, Seconds = kind == ImprovementKind.Renovate?6+CurrentAge(nation):kind == ImprovementKind.Repair ? Math.Max(3, missing / 18) : LevelOf(site, 1)!.Seconds,
            RepairAmount = kind == ImprovementKind.Repair ? missing : 0
        };
        return null;
    }

    private void WorkOnImprovement(Citizen person, Building site, BuildingImprovement project, float elapsed)
    {
        float before = project.Progress;
        project.Progress = Math.Min(1, before + elapsed / project.Seconds);
        if (project.Kind == ImprovementKind.Repair)
            site.Health = Math.Min(MaxStructureHealth(site), site.Health + (project.Progress - before) * project.RepairAmount);
        if (project.Progress < 1) return;
        if(site.Design!=null)Studies(site.Nation).ImprovedDay=Day;
        if(project.Kind==ImprovementKind.Renovate && site.Design is {} design)
        {
            int rooms=Capacity(site);
            float health=site.Health/MaxStructureHealth(site);
            if(site.Factory!=null&&HasService(State.Nations[site.Nation],"refit-standards"))
            {
                RestoreMaterials(site.Nation,Resource.Stone,Math.Min(2,project.Cost.GetValueOrDefault(Resource.Stone)*.5f),BuildingEntrance(site));
                Tell(site.Nation,"Recovered structural material during machinery replacement.");
            }
            design.Installed=project.DesignTarget;design.Renovated=Day;
            FinishDesign(site);
            site.Health=health*MaxStructureHealth(site);
            if(site.Kind==BuildingKind.Road)State.RoadRevision++;
            RefreshAssignments();
            if(Capacity(site)>rooms)OfferNewRooms(site,Capacity(site)-rooms);
        }
        if (project.Kind == ImprovementKind.Upgrade)
        {
            site.Level++;
            if (site.Kind == BuildingKind.Road) OpenPaving(site);
            else RefreshAssignments();
            if (site.Kind == BuildingKind.House)
                OfferNewRooms(site, (LevelOf(site)?.Beds ?? 0) - (LevelOf(site, -1)?.Beds ?? 0));
        }
        site.Improvement = null;
        _improvementCrews.Remove(site.Id);
        string action = project.Addition is FoodFacility annex ? CompleteFoodAddition(site, annex) :
            project.Kind==ImprovementKind.Institution ? CompleteSeatProject(site,project) :
            project.Kind==ImprovementKind.Renovate?"Renovated · "+DesignName(site):project.Kind == ImprovementKind.Upgrade ? $"Upgraded to level {site.Level}" : "Repairs completed";
        Record(HistoricalEventKind.StructureImproved, site.Nation, site.Id, Rules.Buildings[site.Kind].Name, site.Position, action, person.Id);
        Tell(site.Nation, $"{Rules.Buildings[site.Kind].Name}. {action}.");
        foreach (var crew in State.Citizens.Values.Where(p => p.Workplace == site.Id && p.WorkOrder == WorkerOrder.Build))
            if (crew.AutomaticUpgrade || !AdvanceRoadCrew(crew, site)) FinishConstructionDuty(crew);
        Sound?.Invoke(GameCue.Construction, site.Position, site.Nation);
    }

    private void MaintainStructures(Nation nation, List<Building> sites)
    {
        foreach (var site in sites)
        {
            if (site.Nation != nation.Id || !site.Complete || site.Health <= 0) continue;
            bool monument = IsMonument(site.Kind);
            float upkeep = monument ? 2.5f : LevelOf(site)?.Maintenance ?? 0;
            if (upkeep <= 0) continue;
            if (nation.Amount(Resource.Gold) >= upkeep)
            {
                nation.Spend(Resource.Gold, upkeep);
                if (monument) site.MonumentPaidDay = Day;
            }
            else if (site.Health > MaxStructureHealth(site) * .5f)
                site.Health = Math.Max(MaxStructureHealth(site) * .5f, site.Health - upkeep * 2);
        }
    }
}
