namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifyLocalRelief(Balance rules)
    {
        const int food = (int)Resource.Food;
        var game = New(rules, 42, world: new WorldSettings(LocalStores: true), allComputer: true);
        var country = game.State.Nations[0];
        var hall = game.State.Buildings.Values.First(b => b.Nation == 0);
        var home = game.AddBuilding(0, BuildingKind.House, hall.Position + new Point(41, 0), 1);
        var depot = game.AddBuilding(0, BuildingKind.Warehouse, hall.Position + new Point(28, 0), 1);
        depot.Inventory = new float[Nation.ResourceCount];
        var people = game.State.Citizens.Values.Where(p => p.Nation == 0).ToArray();
        foreach (var p in people)
        {
            p.Home = home.Id;
            p.Activity = Activity.Idle;
            p.WorkOrder = WorkerOrder.Hold;
            p.Age = 27;
        }
        game.RefreshAssignments();
        var carrier = people.First(p => p.Id != country.Leader?.Citizen);
        var builder = people.First(p => p != carrier);
        builder.Supply = new SupplyAssignment { Source = hall.Id, Material = Resource.Food, Quantity = 10 };
        var sites = new List<Building> { hall, home, depot };
        void Review() => game.ReviewLocalRelief(country, sites, people, new() { [home.Id] = 1 });
        var stock = country.Amount(Resource.Food);
        Review();
        carrier.WorkOrder = WorkerOrder.Automatic;
        country.Computer = false;
        Review();
        country.Computer = true;
        country.Administration.Paused = true;
        Review();
        country.Administration.Paused = false;
        depot.Inventory[food] = rules.Meal * people.Length;
        game.ProfileTicks = new SimulationProfile();
        Review();
        long hits = game.ProfileTicks.StoreAccessHits;
        Review();
        if (game.ProfileTicks.StoreAccessHits != hits || game._localAccess.Count == 0 || carrier.Freight != null)
            throw new InvalidOperationException("An already covered household repeated the depot search.");

        // A warm access result must never stand in for today's available
        // food. Reserve the whole depot after warming the route.
        var branch = Load(rules, game.Save());
        var crew = people.Select(p => branch.State.Citizens[p.Id]).ToArray();
        var shops = sites.Select(s => branch.State.Buildings[s.Id]).ToList();
        branch.ReviewLocalRelief(branch.State.Nations[0], shops, crew, new() { [home.Id] = 1 });
        branch.State.Citizens[builder.Id].Supply = new SupplyAssignment {
            Source = depot.Id, Material = Resource.Food, Quantity = depot.Inventory[food] };
        var cold = Load(rules, branch.Save());
        cold.ReuseRoutes = false;
        foreach (var run in new[] { branch, cold })
        {
            run.ReviewLocalRelief(run.State.Nations[0], sites.Select(s => run.State.Buildings[s.Id]).ToList(),
                people.Select(p => run.State.Citizens[p.Id]).ToArray(), new() { [home.Id] = 1 });
            if (run.State.Citizens[carrier.Id].Freight is not { ReliefSupply: true } job || job.Destination != depot.Id)
                throw new InvalidOperationException("The depot's reserved meals no longer cover the home.");
        }
        if (cold.Save() != branch.Save()) throw new InvalidOperationException("A warm relief review changed dispatch.");
        depot.Inventory[food] = 0;
        builder.Supply.Quantity = stock - 5;
        Review();
        if (people.Any(p => p.Freight is not null))
            throw new InvalidOperationException("Relief ignored a manual order, existing meals or a protected reserve.");
        builder.Supply.Quantity = 10;
        Review();
        Review();
        if (carrier.Freight is not { Material: Resource.Food, ReliefSupply: true } order ||
            order.Origin != hall.Id || order.Destination != depot.Id || people.Count(p => p.Freight != null) != 1 ||
            country.Amount(Resource.Food) != stock || depot.Inventory[food] != 0)
            throw new InvalidOperationException("Expected one relief trip with no stock moved at assignment.");
        carrier.Position = game.Entrance(hall, carrier.Id);
        game.CarryFreight(carrier, order);
        float load = carrier.Cargo;
        if (!order.Loaded || load <= 0 || hall.Inventory![food] < 10 + (stock - 10) * .75f ||
            Math.Abs(stock - country.Amount(Resource.Food) - load) > .001f || depot.Inventory[food] != 0)
            throw new InvalidOperationException("Relief collection failed to protect stock or account for transit.");
        var copy = Load(rules, game.Save());
        foreach (var run in new[] { game, copy })
        {
            var worker = run.State.Citizens[carrier.Id];
            var receiver = run.State.Buildings[depot.Id];
            run.CarryFreight(worker, worker.Freight!);
            if (!worker.Moving || worker.Cargo != load || receiver.Inventory![food] != 0)
                throw new InvalidOperationException("Relief must physically travel to the destination.");
            for (int tick = 0; tick < 200 && worker.Moving; tick++)
            {
                run.State.Tick++;
                run.AdvanceMovement(Math.Min(4, rules.TickRate));
            }
            run.CarryFreight(worker, worker.Freight!);
            run.CarryFreight(worker, worker.Freight!);
            if (worker.Freight is not null || worker.WorkOrder != WorkerOrder.Automatic || worker.Cargo > 0 ||
                Math.Abs(run.State.Nations[0].Amount(Resource.Food) - stock) > .001f ||
                Math.Abs(receiver.Inventory[food] - load) > .001f || run.State.Citizens[builder.Id].Supply?.Quantity != 10)
                throw new InvalidOperationException("Relief failed to unload once, balance stocks or free its carrier.");
        }
        if (game.Save() != copy.Save()) throw new InvalidOperationException("Local relief changed after a loaded replay.");
        Console.WriteLine("Neighbourhood relief, controls, protected food, physical travel and loaded replay passed.");
    }
}
