using System.Text.Json.Serialization;

namespace Sovereign.Core;

public sealed record ProductionRecipe(Dictionary<Resource, float> Inputs, Resource Product, float Output, float Work, float Emissions);

public sealed class FactoryOperation
{
    public float Work { get; set; }
    public int Batches { get; set; }
    public bool Working { get; set; }
    public int LastWorkedDay { get; set; }
    public float EmissionsToday { get; set; }
    public float Pollution { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool AirPause { get; set; }
}

public sealed partial class Simulation
{
    private static void ExpandMaterialLedgers(GameState state)
    {
        static float[] Expand(float[] values)
        {
            Array.Resize(ref values, Nation.ResourceCount);
            return values;
        }

        foreach (var nation in state.Nations)
        {
            nation.Stock = Expand(nation.Stock);
            nation.LegacyReserve = Expand(nation.LegacyReserve);
            nation.Production = Expand(nation.Production);
            nation.Consumption = Expand(nation.Consumption);
            nation.ProducedToday = Expand(nation.ProducedToday);
            nation.UsedToday = Expand(nation.UsedToday);
        }
        foreach (var building in state.Buildings.Values)
        {
            if (building.Inventory is not null) building.Inventory = Expand(building.Inventory);
            if (building.SiteMaterials is not null) building.SiteMaterials = Expand(building.SiteMaterials);
        }
        foreach (var ship in state.Vessels.Values) ship.Hold = Expand(ship.Hold);
    }

    private float FactoryStock(Building factory, Resource material) => HasLocalInventories
        ? Math.Max(0, LocalStock(factory, material) - ReservedAt(factory.Id, material))
        : State.Nations[factory.Nation].Amount(material);

    private float FactoryFreeSpace(Building factory, Resource material) => HasLocalInventories
        ? DepotCapacity(factory, material) - LocalStock(factory, material)
        : Storage(factory.Nation, material) - FactoryStock(factory, material);

    public string FactoryStatus(Building factory, bool findSource = false)
    {
        if (Rules.Buildings[factory.Kind].Recipe is not { } recipe) return "";
        if (!factory.Complete || factory.Health <= 0) return "Facility unavailable";
        if (factory.Factory is { AirPause: true } && State.Nations[factory.Nation].Computer)
            return "Production paused until air near occupied homes improves";
        if (factory.Health < Rules.Buildings[factory.Kind].Health * .35f) return "Repair the facility before restarting";
        if (!OnDuty(factory)) return "Waiting for workers to report for duty";
        foreach (var (material, amount) in recipe.Inputs)
        {
            if (FactoryStock(factory, material) >= amount) continue;
            string message = $"Needs {amount:0.#} {material.ToString().ToLowerInvariant()}";
            if (!findSource || !HasLocalInventories) return message;
            var available = State.Buildings.Values.Where(b => b.Nation == factory.Nation && b.Id != factory.Id &&
                    b.Complete && b.Health > 0 && FactoryStock(b, material) >= .001f)
                .OrderBy(b => b.Position.DistanceTo(factory.Position)).ThenBy(b => b.Id).FirstOrDefault();
            if (available is not null)
            {
                bool connected = TravelRoute(BuildingEntrance(available), BuildingEntrance(factory), factory.Nation).Count > 0;
                return $"{message} · {Rules.Buildings[available.Kind].Name} #{available.Id} has stock. " +
                    (connected ? "Assign a freight route" : "No walkable freight route");
            }
            return $"{message} · no depot currently holds it";
        }
        if (FactoryFreeSpace(factory, recipe.Product) < recipe.Output) return "Output storage full";
        return "";
    }

    private void AdvanceFactories()
    {
        foreach (var site in State.Buildings.Values)
        {
            if (Rules.Buildings[site.Kind].Recipe is not { } recipe || !site.Complete || site.Health <= 0) continue;
            var operation = site.Factory ??= new FactoryOperation();
            operation.Working = FactoryStatus(site).Length == 0;
            if (!operation.Working) continue;
            operation.LastWorkedDay = Day;
            operation.Work += ResearchFactor(site.Nation, NationEffect.Materials) * LocalFactor(site, NationEffect.Materials);
            if (operation.Work < recipe.Work) continue;
            operation.Work -= recipe.Work;
            operation.Batches++;
            operation.EmissionsToday += recipe.Emissions;
            var faction = State.Nations[site.Nation];
            foreach (var (material, amount) in recipe.Inputs)
            {
                if (HasLocalInventories && material != Resource.Gold) site.Inventory![(int)material] -= amount;
                faction.Spend(material, amount);
            }
            if (HasLocalInventories)
            {
                site.Inventory ??= new float[Nation.ResourceCount];
                site.Inventory[(int)recipe.Product] += recipe.Output;
                faction.Stock[(int)recipe.Product] += recipe.Output;
                faction.ProducedToday[(int)recipe.Product] += recipe.Output;
            }
            else faction.Store(recipe.Product, recipe.Output, Storage(site.Nation, recipe.Product));
        }
    }

    private void ReviewIndustrialAir()
    {
        var factories = State.Buildings.Values.Where(site => site.Factory is not null).ToArray();
        foreach (var site in factories)
        {
            var factory = site.Factory!;
            float reduction = PolicyActive(site.Nation, CivicPolicy.CleanAir) ? .45f : 1;
            factory.Pollution = Math.Min(12, factory.Pollution * .72f + factory.EmissionsToday * reduction);
            factory.EmissionsToday = 0;
        }
        if (factories.Length == 0) return;
        var residences = State.Buildings.Values.Where(site => site.Complete && site.Health > 0 && Residents(site.Id) > 0)
            .Select(site => (Site: site, Exposure: IndustrialExposure(factories, site.Position)))
            .Where(home => home.Exposure >= 4).ToArray();
        foreach (var site in factories.Where(site => site.Health > 0 && State.Nations[site.Nation].Computer))
        {
            var factory = site.Factory!;
            bool pause = residences.Any(home => home.Exposure >= (factory.AirPause ? 4 : 6) &&
                (home.Site.Nation == site.Nation || VisibilityAt(site.Nation, home.Site.Position) == Sight.Visible) &&
                factory.Pollution * ExposureAtDistance(site.Position.DistanceTo(home.Site.Position)) >= 1);
            if (factory.AirPause == pause) continue;
            factory.AirPause = pause;
            if (pause) factory.Working = false;
            string message = pause ? "Production paused after unsafe air was measured at occupied homes" :
                "Production cleared to restart as nearby air improved";
            Record(HistoricalEventKind.IndustrialAir, site.Nation, site.Id, Rules.Buildings[site.Kind].Name, site.Position, message);
        }
    }

    private static float IndustrialExposure(Building[] factories, Point here) => factories.Sum(site =>
        site.Factory!.Pollution * ExposureAtDistance(site.Position.DistanceTo(here)));

    private static float ExposureAtDistance(float metres) => Math.Max(0, 1 - metres / 24);

    private void PlanIndustrialFreight(Nation faction, Building[] buildings, Citizen[] people)
    {
        if (!HasLocalInventories || faction.MealCoverage < .95f || people.Length < 22) return;
        var worker = people.FirstOrDefault(p => CanOrder(p, faction.Id) && p.Workplace == 0 &&
            p.WorkOrder == WorkerOrder.Automatic && p.Cargo <= .001f && !p.Moving);
        if (worker is null) return;
        foreach (var factory in buildings.Where(b => b.Complete && Rules.Buildings[b.Kind].Recipe is not null))
        {
            var recipe = Rules.Buildings[factory.Kind].Recipe!;
            if (LocalStock(factory, recipe.Product) >= DepotCapacity(factory, recipe.Product) - recipe.Output) continue;
            foreach (var (material, amount) in recipe.Inputs)
            {
                if (LocalStock(factory, material) >= amount * 2 || people.Any(p => p.Freight is { } f &&
                    f.Destination == factory.Id && f.Material == material)) continue;
                var source = buildings.Where(store => store.Id != factory.Id && store.Complete &&
                        LocalStock(store, material) >= amount + 4)
                    .OrderBy(store => store.Position.DistanceTo(factory.Position)).ThenBy(store => store.Id).FirstOrDefault();
                if (source is not null && AssignFreight(faction.Id, [worker.Id], source.Id, factory.Id, material, 3, amount * 5) > 0)
                    return;
            }
        }
    }
}
