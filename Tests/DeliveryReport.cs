namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifyHarvestSlots(Balance rules)
    {
        // A packed warehouse district from the Huge world, reproduced
        // without requiring a local campaign or a particular citizen ID.
        var game = New(rules, 2412, world: new WorldSettings(MapSize.Huge, 20, LocalStores: true));
        game.State.Tick = 10L * rules.TickRate * (int)rules.SecondsPerDay;
        var site = game.AddBuilding(0, BuildingKind.Warehouse, new Point(124.53689f, 221.54001f), 1);
        game.AddBuilding(0, BuildingKind.Farmhouse, new Point(118.20782f, 225.88055f), 1);
        game.AddBuilding(0, BuildingKind.House, new Point(129.10678f, 225.86462f), 1);
        game.AddBuilding(0, BuildingKind.House, new Point(118.12026f, 218.83762f), 1);
        game.AddBuilding(0, BuildingKind.House, new Point(124.17518f, 227.66791f), 1);
        game.AddBuilding(0, BuildingKind.House, new Point(121.70677f, 214.6401f), 1);
        var carrier = game.State.Citizens.Values.First(p => p.Nation == 0);
        carrier.Position = game.BuildingEntrance(site) + new Point(.8f, .2f);
        carrier.Activity = Activity.Hauling;
        carrier.Storehouse = site.Id;
        carrier.CargoKind = Resource.Stone;
        carrier.Cargo = 6;
        game.RefreshPeople();
        if (game.TryHarvestSlot(carrier, site, out _, true) || !game.TryHarvestSlot(carrier, site, out var point, false))
            throw new InvalidOperationException("An alternate entrance needs a real route and physical arrival.");
        carrier.Position = carrier.Destination = point;
        game.RefreshPeople();
        if (!game.TryHarvestSlot(carrier, site, out _, true))
            throw new InvalidOperationException("A reachable warehouse service position was lost.");
        float stock = game.State.Nations[0].Amount(Resource.Stone);
        var loaded = Load(rules, game.Save());
        game.Deliver(carrier);
        loaded.Deliver(loaded.State.Citizens[carrier.Id]);
        if (carrier.Cargo > 0 || game.LocalStock(site, Resource.Stone) != 6 ||
            game.State.Nations[0].Amount(Resource.Stone) != stock + 6 || game.Save() != loaded.Save())
            throw new InvalidOperationException("An alternate entrance must credit one delivery across a reload.");
    }

    internal void ReportDelivery(int id)
    {
        var c = State.Citizens[id];
        if (!HasLocalInventories || c.Cargo <= 0)
            throw new ArgumentException("Choose a loaded worker in a local inventory campaign.");
        var barrier = TravelBarrier(c.Nation);
        Console.WriteLine($"Day {Day} · {c.Name} · {c.Cargo:0.###} {c.CargoKind} · last rested {c.RestedDay} · {c.WorkOrder} · {c.Activity}");
        Console.WriteLine("Store\tKind\tFree\tPlatformFree\tShore\tPersonal\tDoor\tAccess");
        foreach (var b in State.Buildings.Values.Where(b => b.Nation == c.Nation && DepotCapacity(b, c.CargoKind) > 0))
        {
            var entry = Entrance(b, c.Id);
            var door = BuildingEntrance(b);
            float room = DepotCapacity(b, c.CargoKind) - LocalStock(b, c.CargoKind);
            float platform = PlatformLimit - (b.WaitingHarvest?.GetValueOrDefault(c.CargoKind) ?? 0);
            Console.WriteLine($"{b.Id}\t{b.Kind}\t{room:0.###}\t{platform:0.###}\t{SameShore(c.Position, b.Position)}\t" +
                $"{Navigation.Route(c.Position, entry, barrier).Count}\t{Navigation.Route(c.Position, door, barrier).Count}\t" +
                $"{TravelRoute(c.Position, entry, c.Nation).Count}");
        }
    }
}
