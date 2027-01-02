namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifyStoragePriority(Balance rules)
    {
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
