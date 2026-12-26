namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifySupplyTrace(Balance rules)
    {
        static void Check(bool ok, string reason)
        {
            if (!ok) throw new InvalidOperationException(reason);
        }
        const Resource food = Resource.Food;
        const int grain = (int)food;
        foreach (var world in new[] { new WorldSettings(), new WorldSettings(LocalStores: true),
                     new WorldSettings(LocalStores: true, MonetaryEconomy: true) })
        {
            var sample = New(rules, 42, world: world);
            string initial = sample.Save();
            foreach (var resource in Enum.GetValues<Resource>())
            {
                var domestic = sample.TraceResource(0, 0, resource)!;
                Check(domestic.Stock == sample.State.Nations[0].Amount(resource) &&
                    domestic.Stops.SequenceEqual(sample.TraceResource(-1, 0, resource)!.Stops) &&
                    domestic.Stops.All(r => (r.Site <= 0 || sample.State.Buildings[r.Site].Nation == 0) &&
                        (r.Citizen <= 0 || sample.State.Citizens[r.Citizen].Nation == 0)), "Incorrect domestic scope.");
                Check(sample.TraceResource(0, 1, resource) == null && sample.TraceResource(-2, 0, resource) == null,
                    "Foreign stock records leaked.");
            }
            Check(sample.TraceResource(-1, -1, food) == null && sample.TraceResource(0, 0, (Resource)99) == null &&
                initial == sample.Save(), "Inspection changed state or accepted invalid arguments.");
        }

        var sim = New(rules, 42, world: new WorldSettings(LocalStores: true, MonetaryEconomy: true));
        var nation = sim.State.Nations[0];
        var people = sim.State.Citizens.Values.Where(c => c.Nation == 0).ToArray();
        var hall = sim.State.Buildings.Values.First(b => b.Nation == 0 && b.Kind == BuildingKind.TownHall);
        var shop = sim.AddBuilding(0, BuildingKind.Marketplace, nation.Capital + new Point(10, 0), 1);
        var farm = sim.AddBuilding(0, BuildingKind.Farm, nation.Capital + new Point(-10, 0), 1);
        sim.State.RoadRevision++;
        sim.State.Tick = (long)(rules.TickRate * rules.SecondsPerDay);
        shop.Inventory = new float[Nation.ResourceCount];
        shop.LastStaffedDay = sim.Day;
        shop.Retail = new() { Conditions = new() { GrainWanted = 5 } };
        hall.Inventory![grain] = nation.Stock[grain] = 100;
        nation.MealCoverage = 1;
        bool Request() => sim.SupplyGrainShops(nation, [hall, shop, farm], people);
        Check(!Request(), "An AI order commandeered player workers.");
        nation.Computer = true;
        nation.MealCoverage = .9f;
        Check(!Request(), "Feed residents before supplying markets.");
        nation.MealCoverage = 1;
        people[0].Supply = new() { Source = hall.Id, Site = shop.Id, Material = food, Quantity = 25 };
        Check(!Request(), "A retail order used the protected reserve.");
        var rows = sim.TraceResource(0, 0, food)!.Stops;
        Check(rows.Any(r => r.Stage == SupplyStage.Storage && r.Site == hall.Id && r.Details.Contains("25 reserved")) &&
              rows.Any(r => r.Stage == SupplyStage.Production && r.Site == farm.Id) &&
              rows.Any(r => r.Stage == SupplyStage.Demand && r.Site == shop.Id && r.Problem), "Missing supply records.");
        people[0].Supply = null;
        Check(Request() && !Request() && hall.Inventory[grain] == 100 && shop.Inventory[grain] == 0,
            "Shop requests duplicated or teleported stock.");
        var first = people.Single(c => c.Freight is { RetailDelivery: true });
        shop.Retail.Conditions.GrainWanted = 0;
        sim.CarryFreight(first, first.Freight!);
        Check(first.Freight == null && first.WorkOrder == WorkerOrder.Automatic, "Obsolete orders need to release the driver.");
        shop.Retail.Conditions.GrainWanted = 5;
        Check(Request(), "The replacement order did not start.");
        var driver = people.Single(c => c.Freight is { RetailDelivery: true });
        driver.Position = sim.Entrance(hall, driver.Id);
        sim.CarryFreight(driver, driver.Freight!);
        driver.RouteFailures = 2;
        var report = sim.TraceResource(0, 0, food)!;
        Check(driver.Cargo == 10 && hall.Inventory[grain] == 90 && shop.Inventory[grain] == 0 &&
            report.Stock == 90 && report.InTransit == 10 &&
            report.Stops.Any(r => r.Citizen == driver.Id && r.Stage == SupplyStage.Shipment && r.Problem),
            "Wrong cargo, stock or blocked shipment.");
        driver.RouteFailures = 0;
        nation.Computer = false;
        sim.State.Tick += 24;
        var replay = Load(rules, sim.Save());
        foreach (var copy in new[] { sim, replay })
        {
            var worker = copy.State.Citizens[driver.Id];
            var destination = copy.State.Buildings[shop.Id];
            worker.Position = copy.Entrance(destination, driver.Id);
            copy.CarryFreight(worker, worker.Freight!);
            copy.CarryFreight(worker, worker.Freight!);
            Check(worker.Freight == null && worker.Cargo == 0 && worker.WorkOrder == WorkerOrder.Automatic &&
                destination.Inventory![grain] == 10 && destination.Retail!.Conditions!.FoodFreight > 0 &&
                copy.TraceResource(0, 0, food) is { Stock: 100, InTransit: 0 }, "Incorrect delivery after handover.");
        }
        Check(sim.Save() == replay.Save(), "Grain delivery diverged after reload.");
        Console.WriteLine("Supply trace, inspector privacy, local grain demand, reserve, physical delivery and reload passed.");
    }
}
