using System.Text.Json.Serialization;

namespace Sovereign.Core;

// A station supplies seconds of service, never a storable or tradable commodity.
public sealed record ProductionRecipe(Dictionary<Resource, float> Inputs, Resource? Product, float Output, float Work, float Emissions);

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
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int PowerSeconds { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int PoweredBy { get; set; }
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
        if (Line(factory) is not { } recipe) return "";
        if (factory.Design?.SetupUntil>Day) return "Changing production line until day "+factory.Design.SetupUntil;
        if (!factory.Complete || factory.Health <= 0) return "Facility unavailable";
        if (factory.Factory is { OperatorPause: true } && !State.Nations[factory.Nation].Computer)
            return "Production paused by order";
        if (factory.Factory is { AirPause: true } && State.Nations[factory.Nation].Computer)
            return "Production paused until air near occupied homes improves";
        if (factory.Health < Rules.Buildings[factory.Kind].Health * .35f) return "Repair the facility before restarting";
        if (!OnDuty(factory) && !AutomaticWorkshop(factory)) return "Waiting for workers to report for duty";
        if (factory.Kind == BuildingKind.PowerStation)
        {
            if (findSource)
            {
                var demand = GridCustomers(factory, null).ToArray();
                if (demand.Length == 0)
                    return HasAges&&GridArea(factory).Any()?"District supply · see site orders":"Standby · no working factory within 32 m";
                if (demand.All(b => PowerSource(b) is > 0 and var source && source != factory.Id))
                    return "Standby · nearby factories already have power";
            }
            if (factory.Factory is { PowerSeconds: > 0 }) return "";
        }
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
        if (recipe.Product is { } product && FactoryFreeSpace(factory, product) < recipe.Output) return "Output storage full";
        return "";
    }

    public const float GridRadius = 32;
    public const int GridCapacity = 4;

    private IEnumerable<Building> GridCustomers(Building station, Dictionary<int, int>? allocated) =>
        _sites.Around(station.Position, GridRadius).Where(b => b.Nation == station.Nation && b.Complete &&
            b.Health > 0 && State.Buildings.ContainsKey(b.Id) &&
            Rules.Buildings[b.Kind].Recipe?.Product is not null && b.Position.DistanceTo(station.Position) <= GridRadius &&
            allocated?.ContainsKey(b.Id) != true && FactoryStatus(b).Length == 0);

    public int PowerSource(Building site)
    {
        if (site.Factory is not { PoweredBy: > 0, Working: true } op ||
            !State.Buildings.TryGetValue(op.PoweredBy, out var station) || station.Nation != site.Nation ||
            station.Health <= 0 || station.Factory is not { Working: true }) return 0;
        return station.Id;
    }

    private Dictionary<int, int>? DispatchPower()
    {
        Dictionary<int, int>? powered = null;
        foreach (var site in State.Buildings.Values)
        {
            if (site.Kind != BuildingKind.PowerStation || !site.Complete || site.Health <= 0) continue;
            var op = site.Factory ??= new FactoryOperation();
            op.Working = false;
            if (FactoryStatus(site).Length != 0) continue;
            var customers = GridCustomers(site, powered).OrderBy(b => site.Position.DistanceTo(b.Position))
                .ThenBy(b => b.Id).Take(GridCapacity).ToArray();
            if (customers.Length == 0) continue;
            op.Working = true;
            op.LastWorkedDay = Day;
            if (op.PowerSeconds == 0)
            {
                var recipe = Rules.Buildings[site.Kind].Recipe!;
                if (!ProcessBatch(site, op, recipe, 1)) continue;
                op.PowerSeconds = (int)recipe.Output;
            }
            op.PowerSeconds--;
            powered ??= [];
            foreach (var customer in customers) powered.Add(customer.Id, site.Id);
        }
        return powered;
    }

    private bool ProcessBatch(Building site, FactoryOperation op, ProductionRecipe recipe, float speed)
    {
        op.Work += ResearchFactor(site.Nation, NationEffect.Materials) * LocalFactor(site, NationEffect.Materials)
            * speed * Policy(site.Nation).Factor(NationEffect.Industry)*(HasAges?ResearchFactor(site.Nation,NationEffect.Industry):1);
        if (op.Work < recipe.Work) return false;
        op.Work -= recipe.Work;
        op.Batches++;
        var seat=State.Nations[site.Nation].Seat;
        bool mechanical=seat.Number==546 && seat.Read("shop")==site.Id && seat.Read("running")==1 &&
            InstitutionSite(State.Nations[site.Nation],seat.Read("mill")) is {Kind:BuildingKind.Windmill} mill && SiteOperational(mill);
        op.EmissionsToday += recipe.Emissions * (op.FilterInstalled ? .35f : 1) * (mechanical ? .5f : 1);
        foreach (var (material, amount) in recipe.Inputs)
        {
            float used=site.Kind==BuildingKind.Toolworks&&site.Design is {Paused:false} d&&d.ToolUntil>Day?amount*.9f:amount;
            if (HasLocalInventories && material != Resource.Gold) site.Inventory![(int)material] -= used;
            State.Nations[site.Nation].Spend(material, used);
        }
        return true;
    }

    private void AdvanceFactories()
    {
        var grid = DispatchPower();
        foreach (var site in State.Buildings.Values)
        {
            if (Line(site) is not { Product: { } product } recipe || !site.Complete || site.Health <= 0) continue;
            var operation = site.Factory ??= new FactoryOperation();
            operation.Working = FactoryStatus(site).Length == 0;
            operation.PoweredBy = operation.Working ? grid?.GetValueOrDefault(site.Id) ?? 0 : 0;
            if (!operation.Working) continue;
            operation.LastWorkedDay = Day;
            float outputRate=CrewOutput(site,operation);
            if(site.Kind==BuildingKind.Foundry&&site.Design is {Paused:false} d&&d.ToolUntil>Day)outputRate*=1.25f;
            if (!ProcessBatch(site, operation, recipe, outputRate)) continue;
            var faction = State.Nations[site.Nation];
            if (HasLocalInventories)
            {
                site.Inventory ??= new float[Nation.ResourceCount];
                site.Inventory[(int)product] += recipe.Output;
                faction.Stock[(int)product] += recipe.Output;
                faction.ProducedToday[(int)product] += recipe.Output;
            }
            else faction.Store(product, recipe.Output, Storage(site.Nation, product));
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
            if(HasAges&&!pause)Inspire(site.Nation,"Restored industrial air",.2f,"labour-inspection","public-health","resilient-structures");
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
        bool rail = faction.Research.Completed.Contains("rail-engineering") && !FoodPressure(faction, people.Length);
        ReviewFactoryCarriers(faction, people);
        if (rail) MaintainDomesticRail(faction, buildings, people);
        foreach (var factory in buildings.Where(b => b.Complete && Rules.Buildings[b.Kind].Recipe is not null &&
                     b.Factory is not { AirPause: true } && b.Factory is not { OperatorPause: true }))
        {
            var recipe = Line(factory)!;
            if (recipe.Product is { } product && LocalStock(factory, product) >= DepotCapacity(factory, product) - recipe.Output) continue;
            foreach (var (material, amount) in recipe.Inputs)
            {
                float target = Math.Min(amount * SupplyBatches, DeliveryCeiling(factory, material));
                if (LocalStock(factory, material) >= Math.Min(amount * RefillBatches, target) || people.Any(p => p.Freight is { } f &&
                    f.Destination == factory.Id && f.Material == material)) continue;
                var source = buildings.Where(store => store.Id != factory.Id && store.Complete &&
                        LocalStock(store, material) >= amount + 1 + FactoryPickupReserve(store, material))
                    .OrderBy(store => store.Position.DistanceTo(factory.Position)).ThenBy(store => store.Id).FirstOrDefault();
                if (source is null) continue;
                if (FactoryDeliveryPending(source, factory, material, amount)) continue;
                if (rail && TryIndustrialRail(faction, buildings, people, source, factory, material, amount)) continue;
                var worker = IndustrialHauler(faction, people, source, factory);
                // A single operator cannot both stay on shift and fetch inputs.
                // Permit a surplus automatic worker to supply a stalled line.
                if (worker==null && HasFood && HasAges && faction.Computer && CurrentAge(faction.Id)>=10 &&
                    !faction.Administration.Paused && FoodPlan(faction.Id) is {Automation:true,Distribute:true,Process:true} &&
                    factory.Kind is (BuildingKind.CharcoalKiln or BuildingKind.Foundry or BuildingKind.Toolworks or BuildingKind.PowerStation) &&
                    Workers(factory.Id)>0 && LocalStock(factory,material)<amount && FoodDays(faction.Id,people.Length)>=8)
                    worker=IndustrialReliefCrew(faction).OrderBy(c=>c.Position.DistanceTo(source.Position))
                        .FirstOrDefault(c=>TravelRoute(c.Position,Entrance(source,c.Id),faction.Id).Count>0);
                if (worker is not null && AssignFreight(faction.Id, [worker.Id], source.Id, factory.Id, material, FactoryPickupReserve(source, material), target) > 0)
                    return;
            }
        }
        if (!SupplyGrainShops(faction, buildings, people)) SupplyTextileShops(faction, buildings, people);
    }
}
