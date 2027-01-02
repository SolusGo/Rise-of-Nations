using Godot;
using Sovereign.Core;
using Resource = Sovereign.Core.Resource;

namespace Sovereign.View;

public sealed partial class Game
{
    private (Simulation Game, Building Hall, Building Depot) StorageScenario(bool local, bool food = false)
    {
        var game = Simulation.New(_rules, 42, world: new WorldSettings(LocalStores: local, Food: food ? new FoodSettings() : null));
        foreach (var country in game.State.Nations) country.Computer = false;
        var hall = game.State.Buildings.Values.Single(b => b.Nation == 0);
        var at = hall.Position + new Point(-16, 10);
        if (!game.Place(0, BuildingKind.Warehouse, at, out var reason)) throw new InvalidOperationException(reason);
        var depot = game.At(at)!;
        depot.Progress = 1;
        game.State.RoadRevision++;
        return (game, hall, depot);
    }

    private void StageStorage(bool shared)
    {
        var (game, _, depot) = StorageScenario(!shared);
        var policy = new StoragePolicy { Priority = StoragePriority.Critical, Redistribute = !shared, Haulers = shared ? 0 : 2 };
        policy.Rules[Resource.Fuel] = new(false);
        if (!shared)
        {
            policy.Rules[Resource.Wood] = new(true, 20, 90);
            policy.Rules[Resource.Stone] = new(true, 10, 60);
        }
        if (game.ConfigureStorage(0, depot.Id, policy) is string error) throw new InvalidOperationException(error);
        Mount(game, true);
        SetSpeed(0);
        FocusSite(depot.Id);
        ShowStorage(depot.Id);
    }

    private void VerifyStorage()
    {
        static void Check(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException("Storage check failed · " + message);
        }
        static void Run(Simulation game, int seconds, Func<bool> done, string message)
        {
            for (int i = 0; i < game.Rules.TickRate * seconds && !done(); i++) game.Advance();
            Check(done(), message);
        }
        static void Set(Simulation s, Building b, StoragePolicy p)
        {
            if (s.ConfigureStorage(0, b.Id, p) is string error) throw new InvalidOperationException(error);
        }
        static Citizen Load(Simulation game, Building hall, Resource good, float amount)
        {
            var worker = game.State.Citizens.Values.First(c => game.CanOrder(c, 0) && c.Id != game.State.Nations[0].Leader?.Citizen);
            game.ReleaseWorkers(0, [worker.Id]);
            worker.Position = game.BuildingEntrance(hall) + new Point(-4, 1);
            worker.Cargo = amount;
            worker.CargoKind = good;
            worker.WorkOrder = WorkerOrder.Automatic;
            return worker;
        }

        foreach (bool local in new[] { false, true })
        {
            var (s, hall, depot) = StorageScenario(local);
            var c = Load(s, hall, Resource.Wood, 7);
            Run(s, 3, () => c.Storehouse == hall.Id, "default nearby store");
            Set(s, depot, new() { Priority = StoragePriority.Critical });
            Check(c.Cargo == 7 && c.Storehouse == 0, "mid-trip redirect lost goods");
            Run(s, 3, () => c.Storehouse == depot.Id, "critical did not outrank proximity");
            Set(s, depot, new() { Priority = StoragePriority.Critical, Rules = { [Resource.Wood] = new(false) } });
            Run(s, 3, () => c.Storehouse == hall.Id, "wood filter");
            Set(s, hall, new() { Priority = StoragePriority.Disabled });
            for (int i = 0; i < 3 * _rules.TickRate; i++) s.Advance();
            Check(c.Cargo == 7 && c.Storehouse == 0 && hall.WaitingHarvest == null, "closed platform accepted goods");
            Set(s, depot, new() { Priority = StoragePriority.Low });
            Run(s, 40, () => c.Cargo == 0, "worker did not recover with one accepting store");
            if (local) Check(s.LocalStock(depot, Resource.Wood) == 7, "local deposit");
            Check(s.ConfigureStorage(1, depot.Id, new()) != null, "foreign store edited");
            Check(s.ConfigureStorage(0, depot.Id, new() { Rules = { [Resource.Wood] = new(true, 25, 10) } }) != null &&
                Simulation.StorageRank(depot) == StoragePriority.Low, "invalid limits were applied");
            var copy = Simulation.Load(_rules, s.Save());
            Check(Simulation.StorageRank(copy.State.Buildings[depot.Id]) == StoragePriority.Low, "priority reload");
            GD.Print($"Storage routing passed · Local inventories {local}");
        }
        foreach (bool local in new[] { false, true })
        {
            var (s, hall, depot) = StorageScenario(local);
            var at = hall.Position + new Point(12, 1);
            if (!s.Place(0, BuildingKind.Farm, at, out var reason)) throw new InvalidOperationException(reason);
            var farm = s.At(at)!;
            farm.Progress = 1;
            farm.CropStock = 60;
            s.State.RoadRevision++;
            var admin = s.State.Nations[0].Administration;
            admin.ProduceFood = true;
            admin.DedicatedBuilders = admin.FreeWorkers = 0;
            if (local)
            {
                farm.MaximumWorkers = 1;
                Set(s, hall, new() { Priority = StoragePriority.Disabled });
                Set(s, depot, new() { Priority = StoragePriority.Critical, Rules = { [Resource.Food] = new(true, 0, 1) } });
            }
            else Set(s, depot, new() { Priority = StoragePriority.Critical });
            Run(s, 45, () => s.State.Citizens.Values.Any(c => c.Workplace == farm.Id && c.Cargo > 0 &&
                c.WorkOrder == WorkerOrder.Automatic && c.Storehouse == depot.Id), "auto-staffed farm ignored Critical");
            if (local)
            {
                Check(s.State.Citizens.Values.All(c => c.Workplace != farm.Id || c.Cargo <= 1), "load larger than the last free space");
                Run(s, 45, () => s.LocalStock(depot, Resource.Food) == 1, "real harvest never reached the warehouse");
            }
            GD.Print($"Auto-staffed farm chose Critical warehouse · Local inventories {local}");
        }
        foreach (bool food in new[] { false, true })
        {
            var (s, hall, depot) = StorageScenario(true, food);
            var good = food ? Resource.Food : Resource.Wood;
            var c = Load(s, hall, good, 7);
            if (food)
            {
                c.CargoAlreadyCounted = true;
                c.CargoLots = [new() { Kind = FoodKind.Berries, Amount = 2 }, new() { Kind = FoodKind.Berries, Amount = 5 }];
            }
            Set(s, depot, new() { Priority = StoragePriority.High, Rules = { [good] = new(true, 1, 3) } });
            Run(s, 40, () => s.LocalStock(depot, good) >= 3, "partial deposit");
            Check(Math.Abs(c.Cargo - 4) < .001f && s.LocalStock(depot, good) == 3, "partial cargo was lost");
            if (food) Check(c.CargoLots is [{ Amount: 4 }], "perishable lots lost during a split delivery");
            Run(s, 40, () => c.Cargo == 0, "overflow did not reach another store");
            Check(s.LocalStock(depot, good) == 3 && depot.WaitingHarvest == null, "max bypassed");
        }
        GD.Print("Storage limits passed · partial wood and food deliveries");
        foreach (int posts in new[] { 0, 2 })
        {
            var (s, hall, depot) = StorageScenario(true);
            const Resource good = Resource.Stone;
            float stock = s.LocalStock(hall, good);
            float total = s.State.Nations[0].Amount(good);
            Check(stock >= 12, "fixture lacks stone");
            Set(s, hall, new() { Rules = { [good] = new(true, stock - 12) } });
            Set(s, depot, new() { Redistribute = true, Haulers = posts, Rules = { [good] = new(true, 16, 20) } });
            Run(s, 30, () => s.State.Citizens.Values.Any(w => w.Freight is { StorageMove: true, Loaded: true }), "no hauler picked up stock");
            var copy = Simulation.Load(_rules, s.Save());
            var receiver = copy.State.Buildings[depot.Id];
            var origin = copy.State.Buildings[hall.Id];
            Check(copy.AssignedHaulers(depot.Id) == posts && receiver.StoragePolicy!.Rules[good].Maximum == 20, "post or cap lost on reload");
            Run(copy, 80, () => copy.LocalStock(receiver, good) >= 11.999f, "hauler did not replenish stock");
            Check(Math.Abs(copy.LocalStock(origin, good) - (stock - 12)) < .001f &&
                Math.Abs(copy.State.Nations[0].Amount(good) - total) < .001f, "reserve or national total changed");
            Set(copy, receiver, new() { Redistribute = true, Haulers = posts, Rules = { [good] = new(true, 0, 5) } });
            Run(copy, 60, () => copy.LocalStock(receiver, good) == 5 && Math.Abs(copy.State.Nations[0].Amount(good) - total) < .001f,
                "excess did not return");
            Check(copy.Demolish(0, receiver.Id) == null && copy.AssignedHaulers(receiver.Id) == 0, "demolished post kept crew");
            GD.Print($"Storage redistribution passed · {posts} dedicated workers, save in transit, reserve, excess and demolition");
        }

        foreach (bool local in new[] { false, true })
        {
            var (s, _, depot) = StorageScenario(local);
            Mount(s, true);
            FocusSite(depot.Id);
            Press(_hud!.Root, "Storage · Normal");
            Press(_overlay!, "Critical");
            Press(_overlay!, "None");
            var boxes = _overlay!.FindChildren("*", "CheckBox", true, false).OfType<CheckBox>().ToArray();
            boxes.Single(b => b.Text == "Wood").ButtonPressed = true;
            if (local)
            {
                var numbers = _overlay!.FindChildren("*", "SpinBox", true, false).OfType<SpinBox>().ToArray();
                numbers[2].Value = 25;
                numbers[3].Value = 10;
                Press(_overlay, "Apply storage");
                Check(_overlay != null && depot.StoragePolicy == null, "invalid draft committed");
                numbers[2].Value = 4;
                _overlay!.FindChildren("*", "CheckButton", true, false).OfType<CheckButton>().Single().ButtonPressed = true;
                numbers[^1].Value = 2;
            }
            Press(_overlay!, "Apply storage");
            Check(_overlay == null && Simulation.StorageRank(depot) == StoragePriority.Critical &&
                depot.StoragePolicy!.Rules[Resource.Food].Accept == false && (local ?
                    depot.StoragePolicy is { Redistribute: true, Haulers: 2 } &&
                    depot.StoragePolicy.Rules[Resource.Wood] is { Minimum: 4, Maximum: 10 } :
                    !depot.StoragePolicy.Rules.ContainsKey(Resource.Wood)),
                "controls failed to apply");
            Press(_hud.Root, "Storage · Critical");
            Press(_overlay!, "Reset defaults");
            Press(_overlay!, "Apply storage");
            Check(depot.StoragePolicy == null, "default reset");
        }
        foreach (bool local in new[] { false, true })
        {
            var (s, _, site) = StorageScenario(local);
            site.Kind = BuildingKind.Foundry;
            Set(s, site, new() { Rules = { [Resource.Tools] = new(false) } });
            Mount(s, true);
            FocusSite(site.Id);
            Press(_hud!.Root, "Storage · Normal");
            Press(_overlay!, "None");
            Press(_overlay!, "All");
            var inputs = _overlay!.FindChildren("*", "CheckBox", true, false).OfType<CheckBox>().ToArray();
            Check(inputs.Count(b => b.ButtonPressed) == 2 &&
                inputs.All(b => b.Disabled == (b.Text is not ("Iron" or "Fuel")) && b.Disabled != b.ButtonPressed),
                "foundry automatic inputs");
            if (local)
            {
                var labels = _overlay.FindChildren("*", "Label", true, false).OfType<Label>().Select(l => l.Text).ToArray();
                Check(labels.Contains("Auto cap") && labels.Contains("25") && labels.Contains("15"), "foundry caps");
            }
            Press(_overlay, "Apply storage");
            Check(site.StoragePolicy?.Rules.Count == 1 && !site.StoragePolicy.Rules[Resource.Tools].Accept,
                "inactive recipe filters preserved");
            Press(_hud.Root, "Storage · Normal");
            Press(_overlay!, "Reset defaults");
            Press(_overlay!, "Apply storage");
            Check(site.StoragePolicy == null, "specialist filter reset");
        }
        GD.Print("Storage checks passed");
    }
}
