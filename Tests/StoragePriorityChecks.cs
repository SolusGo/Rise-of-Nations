namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static void VerifySpecialistDeliveries(Balance rules)
    {
        static void Check(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException("Specialist deliveries · " + message);
        }
        static void Set(Simulation s, Building b, StoragePolicy policy)
        {
            if (s.ConfigureStorage(0, b.Id, policy) is string message) throw new InvalidOperationException(message);
        }
        foreach (bool local in new[] { false, true })
        {
            var s = New(rules, 42, world: new(LocalStores: local));
            foreach (var n in s.State.Nations) n.Computer = false;
            var hall = s.State.Buildings.Values.Single(b => b.Nation == 0);
            var mill = s.AddBuilding(0, BuildingKind.Foundry, hall.Position + new Point(-16, 10), 1);
            Set(s, mill, new() { Priority = StoragePriority.Critical });
            var carrier = s.IdleWorkers(0).First(c => c.Id != s.State.Nations[0].Leader?.Citizen);
            carrier.Position = s.BuildingEntrance(hall) + new Point(-4, 1);
            carrier.Cargo = 7;
            carrier.CargoKind = Resource.Wood;
            carrier.Storehouse = mill.Id;
            s.Deliver(carrier);
            Check(carrier.Storehouse == hall.Id && carrier.Cargo == 7 && !s.MayStage(mill, carrier),
                "old wood destination must redirect in either inventory mode");
            Check(s.AcceptDelivery(carrier, mill) == 0, "arrival must recheck the material");
            Check(!s.AcceptsHarvest(mill, Resource.Steel) && s.AcceptsHarvest(mill, Resource.Iron),
                "foundry must accept its inputs only");
            if (!local) continue;
            Check(s.DeliveryRoom(mill, Resource.Fuel) == 15 && s.DeliveryRoom(mill, Resource.Iron) == 25,
                "five-batch limits");
            carrier.CargoKind = Resource.Iron;
            mill.Inventory = new float[Nation.ResourceCount];
            mill.Inventory[(int)Resource.Iron] = 22;
            s.State.Nations[0].Stock[(int)Resource.Iron] += 22;
            carrier.Position = s.Entrance(mill, carrier.Id);
            carrier.Path.Clear();
            carrier.Storehouse = mill.Id;
            s.Deliver(carrier);
            Check(s.LocalStock(mill, Resource.Iron) == 25 && carrier.Cargo == 4 && !s.MayStage(mill, carrier),
                "partial arrival respects another worker's delivery");
            s.Deliver(carrier);
            Check(carrier.Storehouse == hall.Id && carrier.Cargo == 4, "overflow keeps a valid destination");
            Set(s, mill, new() { Rules = { [Resource.Fuel] = new(true, 0, 4) } });
            Check(s.DeliveryRoom(mill, Resource.Fuel) == 4, "a smaller user maximum wins");
            mill.WaitingHarvest = new() { [Resource.Stone] = 3 };
            s.ReceiveWaitingHarvest();
            Check(mill.WaitingHarvest == null && s.LocalStock(mill, Resource.Stone) == 3 &&
                s.DeliveryRoom(mill, Resource.Stone) == 0, "account for a legacy platform exactly once");
        }

        foreach (int posts in new[] { 0, 2 })
        {
            var s = New(rules, 42, world: new(LocalStores: true));
            foreach (var n in s.State.Nations) n.Computer = false;
            var hall = s.State.Buildings.Values.Single(b => b.Nation == 0);
            var kiln = s.AddBuilding(0, BuildingKind.CharcoalKiln, hall.Position + new Point(-16, 10), 1);
            kiln.BlockAutomaticCrew = true;
            kiln.Factory = new() { OperatorPause = true };
            // Previously a high-priority store could take back the wood that
            // it had just supplied, or the kiln could import its own fuel.
            var total = s.LocalStock(hall, Resource.Wood);
            kiln.Inventory = new float[Nation.ResourceCount];
            kiln.Inventory[(int)Resource.Fuel] = 4;
            s.State.Nations[0].Stock[(int)Resource.Fuel] += 4;
            Set(s, hall, new() { Priority = StoragePriority.Critical });
            Set(s, kiln, new() { Redistribute = true, Haulers = posts });
            for (int i = 0; i < 45 * rules.TickRate && !s.State.Citizens.Values.Any(c =>
                c.Freight is { StorageMove: true, Loaded: true }); i++) s.Advance();
            Check(s.State.Citizens.Values.Any(c => c.Freight is { StorageMove: true, Loaded: true }), "dispatch");
            var copy = Load(rules, s.Save());
            for (int i = 0; i < 65 * rules.TickRate; i++) { s.Advance(); copy.Advance(); }
            Check(s.Save() == copy.Save(), "mid-transfer replay");
            Check(s.LocalStock(kiln, Resource.Wood) == 12 && s.LocalStock(hall, Resource.Wood) == total - 12 &&
                s.LocalStock(kiln, Resource.Fuel) == 0 && s.LocalStock(hall, Resource.Fuel) >= 4 &&
                !s.State.Citizens.Values.Any(c => c.Freight?.StorageMove == true), "refill, output collection and equilibrium");
            Check(s.AssignedHaulers(kiln.Id) == posts, "idle and dedicated dispatch");
            var manual = s.IdleWorkers(0).First(c => c.Id != s.State.Nations[0].Leader?.Citizen);
            Check(s.AssignFreight(0, [manual.Id], hall.Id, kiln.Id, Resource.Stone, 0, 3) == 1,
                "explicit manual route accepted");
            for (int i = 0; i < 45 * rules.TickRate && s.LocalStock(kiln, Resource.Stone) == 0; i++) s.Advance();
            Check(s.LocalStock(kiln, Resource.Stone) == 3, "manual delivery still works");
        }

        var ages = New(rules, 42, world: new(Nations: 1, LocalStores: true, Ages: new(16)));
        var home = ages.State.Nations[0];
        Building Site(BuildingKind kind, int x) => ages.AddBuilding(0, kind, home.Capital + new Point(x, 15), 1);
        var foundry = Site(BuildingKind.Foundry, -24);
        home.Research.Completed.Add("efficient-furnaces");
        Check(ages.DeliveryRoom(foundry, Resource.Fuel) == 10, "efficient furnace");
        home.Research.Completed.Add("programmable-factories");
        foundry.Design!.Flexible = true;
        Check(ages.DeliveryRoom(foundry, Resource.Iron) == 15 && ages.DeliveryRoom(foundry, Resource.Tools) == 5 &&
            ages.DeliveryRoom(foundry, Resource.Fuel) == 5, "flexible foundry");
        var tools = Site(BuildingKind.Toolworks, -16);
        var old = ages.IdleWorkers(0).First();
        old.Cargo = 3;
        old.CargoKind = Resource.Steel;
        old.Freight = new() { StorageMove = true, Loaded = true, Material = Resource.Steel, Destination = tools.Id };
        Check(ages.DeliveryRoom(tools, Resource.Steel) == 15, "steel input");
        tools.Design!.Flexible = true;
        Check(ages.AcceptDelivery(old, tools) == 0 && ages.DeliveryRoom(tools, Resource.Iron) == 20,
            "line change while loaded");
        var meals = Site(BuildingKind.Granary, -8);
        Check(ages.DeliveryRoom(meals, Resource.Wood) == 0 && ages.DeliveryRoom(meals, Resource.Food) > 0,
            "granary intake");
        var forge = Site(BuildingKind.Forge, 0);
        home.Research.Completed.Add("steelmaking");
        Check(ages.DeliveryRoom(forge, Resource.Fuel) == 1 && ages.DeliveryRoom(forge, Resource.Textiles) == 0,
            "forge orders");
        var power = Site(BuildingKind.PowerStation, 8);
        Check(ages.DeliveryRoom(power, Resource.Fuel) == 15 && ages.DeliveryRoom(power, Resource.Iron) == 0,
            "power station intake");
        var textile = Site(BuildingKind.TextileMill, 16);
        Check(ages.DeliveryRoom(textile, Resource.Wood) == 25 && ages.DeliveryRoom(textile, Resource.Fuel) == 10 &&
            ages.DeliveryRoom(textile, Resource.Textiles) == 0, "textile intake");
        Console.WriteLine("Specialist delivery limits, partial loads, redistribution, manual orders, retooling and replay passed.");
    }

    internal static void VerifyStoragePriority(Balance rules)
    {
        VerifySpecialistDeliveries(rules);
        static void Check(bool ok, string description)
        {
            if (!ok) throw new InvalidOperationException(description);
        }

        var sim = New(rules, 42, world: new WorldSettings(LocalStores: true));
        foreach (var country in sim.State.Nations) country.Computer = false;
        var hall = sim.State.Buildings.Values.Single(b => b.Nation == 0);
        var owner = sim.State.Nations[0];
        const Resource wood = Resource.Wood;
        float Stock(Building store) => sim.LocalStock(store, wood);
        float initial = Stock(hall);
        float InHand() => sim.State.Citizens.Values.Where(c => c.Nation == 0 && c.CargoKind == wood).Sum(c => c.Cargo);
        void Run(int seconds, Func<bool>? stop = null)
        {
            for (int i = 0; i < seconds * rules.TickRate && stop?.Invoke() != true; i++)
            {
                sim.Advance();
                Check(Math.Abs(owner.Amount(wood) + InHand() - initial) < .002f, $"Wood changed at tick {sim.Tick}");
            }
        }
        void Set(Building b, StoragePriority rank, int staff = 0, float min = 0, float? max = null)
        {
            var plan = new StoragePolicy { Priority = rank, Redistribute = staff > 0, Haulers = staff,
                Rules = { [wood] = new(true, min, max) } };
            if (staff > 0)
                foreach (var r in StoredGoods)
                    if (r != wood) plan.Rules.Add(r, new(false));
            if (sim.ConfigureStorage(0, b.Id, plan) is string error) throw new InvalidOperationException(error);
        }
        var first = sim.AddBuilding(0, BuildingKind.Warehouse, hall.Position + new Point(-16, 10), 1);
        var held = sim.State.Citizens.Values.First(c => sim.CanOrder(c, 0) && c.Id != owner.Leader?.Citizen);
        held.WorkOrder = WorkerOrder.Hold;
        Set(hall, StoragePriority.Normal, min: initial - 12);
        Set(first, StoragePriority.Critical, 2, max: 12);
        sim.SetAdministrationPause(0, true);
        Run(5);
        Check(Stock(first) == 0 && InHand() == 0 && sim.AssignedHaulers(first.Id) == 0, "Paused dispatch");
        sim.SetAdministrationPause(0, false);
        Run(30, () => InHand() > 0);
        Check(InHand() > 0 && held.WorkOrder == WorkerOrder.Hold && held.WarehousePost == 0, "Held worker exclusion");
        Set(first, StoragePriority.Disabled);
        Run(30, () => InHand() == 0);
        Check(Stock(first) == 0 && Stock(hall) == initial && sim.AssignedHaulers(first.Id) == 0, "Disable in transit");

        var second = sim.AddBuilding(0, BuildingKind.Warehouse, hall.Position + new Point(12, 1), 1);
        Set(first, StoragePriority.Critical, 1, max: 12);
        Set(second, StoragePriority.High, 1, max: 20);
        Run(100);
        Check(Stock(first) == 12 && Stock(second) == 0 && Stock(hall) == initial - 12 && InHand() == 0,
            "Competing priorities and origin reserve");
        Run(15);
        Check(Stock(first) == 12 && InHand() == 0 && !sim.State.Citizens.Values.Any(c => c.Freight?.StorageMove == true),
            "Haulers must stop at equilibrium");
        Set(first, StoragePriority.Disabled);
        Set(second, StoragePriority.Normal);
        Check(sim.AssignFreight(0, [held.Id], hall.Id, first.Id, wood, 0, 15) == 1, "Assign explicit manual route");
        Run(45, () => Stock(first) == 15);
        Check(Stock(first) == 15 && held.Freight?.StorageMove == false, "Keep manual contracts independent");

        // A posted worker waits between orders. Building a wall through
        // that waiting point must neither trap them nor cancel the post.
        Set(second, StoragePriority.Normal, 1);
        Run(10, () => sim.AssignedHaulers(second.Id) == 1);
        var porter = sim.State.Citizens.Values.Single(c => c.WarehousePost == second.Id);
        var at = hall.Position + new Point(0, 11);
        Check(sim.Place(0, BuildingKind.Wall, at, out string issue), issue);
        var wall = sim.At(at)!;
        porter.Position = at;
        int builder = sim.IdleWorkers(0).First().Id;
        Check(sim.OrderConstruction(0, [builder], wall.Id) == 1, "Assign wall builder");
        Run(45, () => wall.Complete);
        Check(wall.Complete && !sim.BlocksMovement(0, porter.Position) && porter.WarehousePost == second.Id,
            "Idle warehouse post blocked by a wall");

        var islands = New(rules, 42, world: WorldSettings.Standard with { LocalStores = true, Geography = Geography.Archipelago });
        var capital = islands.State.Buildings.Values.Single(b => b.Nation == 0);
        var shore = islands.Terrain.OffshoreIslandCentres.First(p => !islands.SameShore(capital.Position, p));
        var remote = islands.AddBuilding(0, BuildingKind.Warehouse, shore, 1);
        Check(islands.ConfigureStorage(0, remote.Id, new() { Priority = StoragePriority.Critical }) == null, "Remote depot");
        var worker = islands.State.Citizens.Values.First(c => islands.CanOrder(c, 0));
        worker.CargoKind = wood;
        worker.Cargo = 5;
        worker.Position = islands.BuildingEntrance(capital) + new Point(-4, 1);
        islands.Deliver(worker);
        Check(worker.Storehouse == capital.Id, "An unreachable priority must fall back to local storage");
        Console.WriteLine("Storage priorities passed competing depots, protected stock, held workers, pause, diversion, manual freight and islands.");
    }
}
