namespace Sovereign.Core;

public sealed partial class Simulation
{
    private bool FoodPressure(Nation nation, int population)
    {
        float reserve = FoodDays(nation.Id, population);
        return population > 0 && (nation.MealCoverage < .97f || reserve < 4 ||
            population >= 12 && reserve < 14 && nation.Production[(int)Resource.Food] < population * Rules.Meal * .90f);
    }

    private Building? RemoteFoodPlot(Building[] sites)
    {
        var depots = sites.Where(site => site.Kind == BuildingKind.Farmhouse ||
            site.Complete && Rules.Buildings[site.Kind].Storage > 0).ToArray();
        return sites.Where(site => site.Complete && site.Kind is BuildingKind.Farm or BuildingKind.Pasture)
            .Select(site => (Site: site, Distance: depots.Select(depot => site.Position.DistanceTo(depot.Position))
                .DefaultIfEmpty(float.MaxValue).Min()))
            .Where(plot => plot.Distance > 16)
            .OrderByDescending(plot => plot.Distance).ThenBy(plot => plot.Site.Id)
            .Select(plot => plot.Site).FirstOrDefault();
    }
}
