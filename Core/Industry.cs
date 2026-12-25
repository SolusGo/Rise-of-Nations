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
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool FilterInstalled { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool OperatorPause { get; set; }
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

    public float FactoryStock(Building factory, Resource material) => HasLocalInventories
        ? Math.Max(0, LocalStock(factory, material) - ReservedAt(factory.Id, material))
        : State.Nations[factory.Nation].Amount(material);

    public float FactoryFreeSpace(Building factory, Resource material) => HasLocalInventories
        ? DepotCapacity(factory, material) - LocalStock(factory, material)
        : Storage(factory.Nation, material) - FactoryStock(factory, material);

    private static readonly Dictionary<Resource, float> FilterCost = new()
    {
        [Resource.Tools] = 4, [Resource.Steel] = 4, [Resource.Gold] = 12
    };

    private bool Operable(int nation, Building site) => site.Nation == nation && site.Complete && site.Health > 0 &&
        Rules.Buildings[site.Kind].Recipe is not null;

    public bool SetFactoryPause(int nation, int id, bool pause)
    {
        if (!State.Buildings.TryGetValue(id, out var site) || !Operable(nation, site) || State.Nations[nation].Computer) return false;
        var op = site.Factory ??= new FactoryOperation();
        op.OperatorPause = pause;
        if (pause) op.Working = false;
        return true;
    }

    public bool InstallFilter(int nation, int id)
    {
        if (!State.Buildings.TryGetValue(id, out var site) || !Operable(nation, site) ||
            site.Factory is { FilterInstalled: true } || !CanPayNearby(nation, FilterCost, site.Position)) return false;
        foreach (var (material, amount) in FilterCost) SpendNear(nation, material, amount, site.Position);
        (site.Factory ??= new FactoryOperation()).FilterInstalled = true;
        Record(HistoricalEventKind.IndustrialAir, nation, id, Rules.Buildings[site.Kind].Name, site.Position,
            "Chimney filter installed. New batches release 65% less pollution.");
        return true;
    }

    public string FactoryStatus(Building factory, bool findSource = false)
    {
        if (Rules.Buildings[factory.Kind].Recipe is not { } recipe) return "";
        if (!factory.Complete || factory.Health <= 0) return "Facility unavailable";
        if (factory.Factory is { OperatorPause: true } && !State.Nations[factory.Nation].Computer)
            return "Production paused by order";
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
            operation.EmissionsToday += recipe.Emissions * (operation.FilterInstalled ? .35f : 1);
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
        var vulnerable = State.Citizens.Values.Where(c => c.Home != 0 && (c.Age >= 76 || c.Health < 30))
            .Select(c => c.Home).ToHashSet();
        var residences = State.Buildings.Values.Where(site => site.Complete && site.Health > 0 && Residents(site.Id) > 0)
            .Select(site => (Site: site, Exposure: IndustrialExposure(factories, site.Position), Vulnerable: vulnerable.Contains(site.Id)))
            .Where(home => home.Exposure >= (home.Vulnerable ? 2.1f : 4)).ToArray();
        foreach (var site in factories.Where(site => site.Health > 0 && State.Nations[site.Nation].Computer))
        {
            var factory = site.Factory!;
            bool pause = false;
            foreach (var home in residences)
            {
                bool domestic = home.Site.Nation == site.Nation;
                bool protect = domestic && home.Vulnerable;
                float threshold = protect ? (factory.AirPause ? 2.1f : 3) : (factory.AirPause ? 4 : 6);
                if (home.Exposure < threshold || !domestic && VisibilityAt(site.Nation, home.Site.Position) != Sight.Visible)
                    continue;
                if (factory.Pollution * ExposureAtDistance(site.Position.DistanceTo(home.Site.Position)) < (protect ? .5f : 1))
                    continue;
                pause = true;
                break;
            }
            var faction = State.Nations[site.Nation];
            if (pause && !factory.FilterInstalled && faction.MealCoverage >= .99f && faction.Amount(Resource.Tools) >= 10 &&
                faction.Amount(Resource.Steel) >= 10 && faction.Amount(Resource.Gold) >= 72)
                InstallFilter(site.Nation, site.Id);
            if (factory.AirPause == pause) continue;
            factory.AirPause = pause;
            if (pause) factory.Working = false;
            string message = pause ? "Production paused after unsafe air was measured at occupied homes" :
                "Production cleared to restart as nearby air improved";
            Record(HistoricalEventKind.IndustrialAir, site.Nation, site.Id, Rules.Buildings[site.Kind].Name, site.Position, message);
        }
    }

    public (Building? Home, float Peak, int Endangered) ResidentialAir(int nation)
    {
        var sources = State.Buildings.Values.Where(site => site.Factory is { Pollution: > .01f }).ToArray();
        Building? worst = null;
        float peak = 0;
        int affected = 0;
        if (sources.Length > 0)
            foreach (var home in State.Buildings.Values)
            {
                if (home.Nation != nation || !home.Complete || home.Health <= 0 || Residents(home.Id) == 0) continue;
                float exposure = IndustrialExposure(sources, home.Position);
                if (exposure > 3) affected++;
                if (exposure <= peak) continue;
                peak = exposure;
                worst = home;
            }
        return (worst, peak, affected);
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
        foreach (var factory in buildings.Where(b => b.Complete && Rules.Buildings[b.Kind].Recipe is not null &&
                     b.Factory is not { AirPause: true } && b.Factory is not { OperatorPause: true }))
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
