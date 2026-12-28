namespace Sovereign.Core;

public sealed record FoodWarning(int Site, string Threat, int Due, string Measure, Resource Material,
    int Cost, int Harvest = -1, bool Prepared = false);

public sealed partial class FoodPolicy
{
    public FoodWarning? Warning { get; set; }
    public int NextWarning { get; set; }
    public bool Precautions { get; set; } = true;
    public int WildlifeReview { get; set; }
}

public sealed partial class Simulation
{
    public string ProtectFood(int nation)
    {
        var p = FoodPlan(nation);
        if (p.Warning is not { Prepared: false } risk || Day >= risk.Due ||
            !State.Buildings.TryGetValue(risk.Site, out var site) || site.Nation != nation || site.Health <= 0)
            return "No outstanding warning at an active site.";
        Point door = BuildingEntrance(site);
        if (!CanPayNearby(nation, new() { [risk.Material] = risk.Cost }, door))
            return $"Bring {risk.Cost} {risk.Material} to a depot serving {site.Kind} #{site.Id}.";
        SpendNear(nation, risk.Material, risk.Cost, door);
        p.Warning = risk with { Prepared = true };
        string result = $"{risk.Measure} at {site.Kind} #{site.Id} · protected against {risk.Threat.ToLowerInvariant()}.";
        FoodNotice(State.Nations[nation], result);
        return result;
    }

    private FoodWarning? ForecastFood(int nation)
    {
        foreach (var (id,h) in Food.Herds)
        {
            if (h.Nation != nation || h.Count == 0 || !State.Buildings.TryGetValue(id, out var pen)) continue;
            if (!h.Shelter && PredatorRisk(nation, pen.Position))
                return new(id,"Predator raid",Day+2,"Reinforce fences",Resource.Wood,6);
            if (h.Health < .72f || h.Count > h.Housing || h.Pasture < .22f)
                return new(id,"Livestock disease",Day+2,"Isolate sick animals",Resource.Gold,4);
        }
        foreach (var (id,f) in Food.Fields)
        {
            if (f.Nation != nation || f.Stage is not (CropStage.Grow or CropStage.Ripen) ||
                !State.Buildings.TryGetValue(id, out var farm)) continue;
            if (f.Last == f.Crop && f.Soil < .58f)
                return new(id,"Crop disease",Day+2,"Remove infected plants",Resource.Gold,3,f.Harvests);
            if (!f.Irrigated && (Rain(farm.Position) < .4f || CropWeather(farm.Position) < .7f))
                return new(id,"Dry spell",Day+2,"Dig a catchment",Resource.Stone,5,f.Harvests);
            if (HasSeason && CurrentSeason == Season.Summer && FarmHeat(farm.Position) > .6f)
                return new(id,"Locust swarm",Day+2,"Fit protective screens",Resource.Wood,5,f.Harvests);
        }
        return null;
    }

    private void ResolveFoodWarning(Nation n, FoodWarning risk)
    {
        if (!State.Buildings.TryGetValue(risk.Site, out var site) || site.Nation != n.Id || site.Health <= 0) return;
        float severity = Math.Clamp(FoodRules.Severity, .25f, 2);
        string result = "The threat passed without loss.";
        if (risk.Prepared) result = "Precautions prevented losses.";
        else if (risk.Harvest >= 0 && Food.Fields.TryGetValue(site.Id,out var f) &&
            f.Harvests == risk.Harvest && !(risk.Threat == "Dry spell" && f.Irrigated))
        {
            float fraction = .3f * severity;
            if (f.Stage == CropStage.Harvest && site.CropStock > 0)
            {
                float lost = fraction * site.CropStock;
                site.CropStock -= lost;
                f.Yield = Math.Max(0, f.Yield - lost);
                result = $"Lost {lost:N1} units awaiting collection.";
            }
            else if (f.Stage is CropStage.Grow or CropStage.Ripen)
            {
                f.Progress *= 1 - fraction;
                if (f.Progress < .76f) f.Stage = CropStage.Grow;
                result = $"Lost {fraction:P0} of crop growth. Rotation and irrigation lower risk.";
            }
        }
        else if (risk.Harvest < 0 && Food.Herds.TryGetValue(site.Id,out var h) && h.Count > 0)
        {
            if (risk.Threat == "Livestock disease")
            {
                h.Health = Math.Max(.1f, h.Health * (1 - .25f * severity));
                result = $"Herd health fell to {h.Health:P0}. Improve feed, water and grazing.";
            }
            else if (!h.Shelter && PredatorRisk(n.Id, site.Position))
            {
                if (h.Count > 2)
                {
                    if (h.Young > 0) h.Young--; else h.Adults--;
                    h.LastLoss = Day;
                    result = "Lost one animal. Build a shelter.";
                }
                else
                {
                    h.Health *= 1 - .12f * severity;
                    result = "Animals injured. Build a shelter.";
                }
            }
        }
        FoodNotice(n,$"{risk.Threat} at {site.Kind} #{site.Id} · {result}");
    }

    private void ReviewFoodRisks(Nation n, FoodPolicy p)
    {
        if (FoodRules.Disasters <= 0 || (FoodRules.Protection && Day <= 6)) return;
        if (p.Warning is {} current)
        {
            if (Day >= current.Due)
            {
                ResolveFoodWarning(n,current);
                p.Warning = null;
                p.NextWarning = Day + 10;
            }
        }
        else if (Day >= p.NextWarning && p.CrisisUntil < Day &&
            RandomInt(n.Id * 37 + Day * 1777,100) < 12 * FoodRules.Disasters &&
            ForecastFood(n.Id) is {} risk)
        {
            p.Warning = risk;
            FoodNotice(n,$"{risk.Threat} expected at site #{risk.Site} on day {risk.Due}. {risk.Measure} under Food security.");
        }
        bool auto = p.Automation && !n.Administration.Paused;
        if (auto && p.Precautions && p.Warning is { Prepared: false } alert &&
            (alert.Harvest >= 0 ? p.Farm : p.Herd) && n.Amount(alert.Material) >= alert.Cost * 2)
            ProtectFood(n.Id);

        if (Day < p.WildlifeReview || (Day+n.Id)%4 != 0) return;
        foreach (var group in NearbyWild(n.Capital,55))
        {
            if (group.Role is not (WildRole.Hunt or WildRole.Fish) || group.Capacity < 4 ||
                group.Count * 4 > group.Capacity || group.Pressure < .5f || !CanTrack(n.Id,group)) continue;
            p.WildlifeReview = Day+12;
            FoodNotice(n,$"{(group.Role==WildRole.Fish?"Fishing pressure":"Overhunting")} · {group.Name} near the capital down to {group.Count}/{group.Capacity}. Lower quotas or protect the area.");
            break;
        }
    }
}
