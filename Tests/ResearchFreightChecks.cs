namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifyResearchFreight(Balance rules)
    {
        static void Check(bool ok, string error)
        {
            if (!ok) throw new InvalidOperationException(error);
        }

        var game = New(rules, 42, world: new WorldSettings(LocalStores: true));
        var country = game.State.Nations[0];
        var school = game.AddBuilding(0, BuildingKind.University, country.Capital + new Point(0, 12), 1);
        var source = game.AddBuilding(0, BuildingKind.Warehouse, school.Position + new Point(48, 0), 1);
        var hall = game.State.Buildings.Values.First(b => b.Nation == 0 && b.Kind == BuildingKind.TownHall);
        source.Inventory = new float[Nation.ResourceCount];
        foreach (var material in new[] { Resource.Fuel, Resource.Steel })
            source.Inventory[(int)material] = country.Stock[(int)material] = 30;
        country.SetTreasury(150);
        const string project = "steam-engines";
        country.Research.Completed.UnionWith(rules.Technologies[project].Requires);
        var crew = game.IdleWorkers(0).ToArray();
        var scholar = crew[0];
        scholar.Position = school.Position;
        scholar.Workplace = school.Id;
        scholar.Activity = Activity.Working;
        var worker = crew[1];
        worker.WorkOrder = WorkerOrder.Hold;
        game.RefreshPeople();
        game.RefreshAssignments();
        Check(game.QueueTechnology(0, project) == null, "Queue refused");
        string before = game.Save();
        var offer = game.NextResearchLoad(0)!;
        Check(offer is { Material: Resource.Fuel, Quantity: 16 } && offer.Origin == source.Id &&
            offer.Destination == hall.Id && game.ResearchStatus(0, project).Contains("12 Steel") &&
            game.ResearchStatus(0, project).Contains("16 Fuel") && before == game.Save(), "Incorrect preview or mutation");
        var transit = Load(rules, before);
        var convoy = transit.State.Citizens.Values.Where(p => p.Nation == 1).ToArray();
        foreach (var carrier in convoy.Take(4))
        {
            carrier.Freight = new FreightOrder { Destination = hall.Id, Material = Resource.Fuel, Loaded = true };
            carrier.CargoKind = Resource.Fuel;
            carrier.Cargo = 3.5f;
        }
        convoy[2].Health = 0;
        convoy[3].Freight!.Loaded = false;
        Check(transit.NextResearchLoad(0) == (offer with { Quantity = 9 }), "Foreign cargo, unloaded freight or casualties counted incorrectly");
        convoy[0].Freight!.Destination = source.Id;
        Check(transit.NextResearchLoad(0) == (offer with { Quantity = 12.5f }), "A diverted shipment stayed in the next project quote");
        game.AdvanceResearch();
        Check(worker.Freight == null && country.Amount(Resource.Gold) == 150, "Automatic order or remote payment");
        crew[2].Supply = new SupplyAssignment { Source = source.Id, Material = Resource.Steel, Quantity = 20 };
        Check(game.NextResearchLoad(0) == null && !game.SendResearchLoad(0, worker.Id, offer), "Stole reserved steel");
        crew[2].Supply = null;
        Check(!game.SendResearchLoad(0, scholar.Id, offer) && game.SendResearchLoad(0, worker.Id, offer) &&
            !game.SendResearchLoad(0, crew[2].Id, offer), "Scholar taken or duplicate worker");
        game.PauseResearch(0, true);
        game.CarryFreight(worker, worker.Freight!);
        Check(worker.Freight == null && worker.WorkOrder == WorkerOrder.Hold && game.NextResearchLoad(0) == null,
            "An empty worker ignored pause");
        game.PauseResearch(0, false);
        Check(game.SendResearchLoad(0, worker.Id, offer), "Restart failed");
        worker.Position = game.Entrance(source, worker.Id);
        game.CarryFreight(worker, worker.Freight!);
        Check(worker.Cargo > 0 && worker.Cargo + game.LocalStock(source, Resource.Fuel) == 30, "Unpaid cargo");
        var reload = Load(rules, game.Save());
        var driver = reload.State.Citizens[worker.Id];
        Check(driver.Freight?.ResearchProject == project && reload.RemoveTechnology(0, project), "No saved trip");
        driver.Position = reload.Entrance(reload.State.Buildings[hall.Id], driver.Id);
        reload.CarryFreight(driver, driver.Freight!);
        Check(driver.Cargo == 0 && driver.Freight == null && driver.WorkOrder == WorkerOrder.Hold &&
            reload.LocalStock(reload.State.Buildings[hall.Id], Resource.Fuel) == worker.Cargo &&
            reload.State.Nations[0].Amount(Resource.Fuel) == 30, "Cancelled cargo lost or duplicated");

        int legs = 0;
        while (legs++ < 16 && !country.Research.Funded.Contains(project))
        {
            if (worker.Freight == null)
                Check(game.SendResearchLoad(0, worker.Id, game.NextResearchLoad(0)!), "Second ingredient not assigned");
            var trip = worker.Freight!;
            worker.Position = game.Entrance(trip.Loaded ? hall : source, worker.Id);
            game.CarryFreight(worker, trip);
            game.AdvanceResearch();
        }
        game.AdvanceResearch();
        Check(worker.WorkOrder == WorkerOrder.Hold && worker.Freight == null && country.Research.Funded.Contains(project) &&
            country.Amount(Resource.Fuel) == 14 && country.Amount(Resource.Steel) == 18 && country.Amount(Resource.Gold) == 86 &&
            game.LocalStock(source, Resource.Fuel) == 14 && game.LocalStock(source, Resource.Steel) == 18 &&
            game.NextResearchLoad(0) == null, "The full project cost must be charged exactly once");
        Console.WriteLine("Research preview, order, reservation, pause, loaded cancellation, manual handoff and funding passed.");
    }

    internal void VerifyIslandResearch()
    {
        int start = Day;
        var country = State.Nations[2];
        var workers = State.Citizens.Values.Where(p => p.Nation == 2 && p.Adult && p.Unit == null).ToArray();
        var goal = ResearchLocation(2, 3);
        Console.WriteLine($"Day {Day} · {country.Name} · {ResearchProblem(2, "steam-engines")} · " +
            $"{ResearchStaff(2, 3)} scholars, {workers.Count(p => p.Workplace == 0 && p.Freight == null)} free, " +
            $"{country.Research.Completed.Count} discoveries.");
        foreach (var material in new[] { Resource.Fuel, Resource.Steel, Resource.Tools })
            Console.WriteLine($"{material} · national {country.Amount(material):0.##}, accessible " +
                $"{StoresNear(2, material, goal, LocalReach).Sum(s => FactoryStock(s, material)):0.##}, " +
                $"nearby stores {State.Buildings.Values.Count(b => b.Nation == 2 && DepotCapacity(b, material) > 0 &&
                    StoreReachable(2, goal, BuildingEntrance(b), LocalReach))}.");
        var copy = Load(Rules, Save());
        string prior = string.Join(" ", country.Research.Completed);
        var projects = new List<string>();
        while (Day < start + 32)
        {
            int day = Day;
            while (Day == day) { Advance(); copy.Advance(); }
            if (Save() != copy.Save()) throw new InvalidOperationException($"Industrial replay diverged on day {Day}.");
            copy = Load(Rules, Save());
            string current = string.Join(" ", country.Research.Completed);
            if (current != prior)
            {
                projects.Add($"Day {Day} {string.Join(", ", country.Research.Completed.Except(prior.Split(' ')))}");
                prior = current;
            }
        }
        Console.WriteLine($"32 days · {string.Join(" · ", projects)} · queue {string.Join(",", country.Research.Queue)}");
        if (!country.Research.Completed.Contains("steam-engines"))
            throw new InvalidOperationException($"A supplied university stalled for 32 days. {ResearchProblem(2, "steam-engines")}");
    }
}
