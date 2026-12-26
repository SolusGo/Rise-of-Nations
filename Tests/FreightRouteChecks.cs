namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifyFreightRoutes(Balance rules)
    {
        static void Check(bool ok, string why)
        {
            if (!ok) throw new InvalidOperationException(why);
        }
        var game = New(rules, 42, world: new WorldSettings(LocalStores: true, Diplomacy: true));
        foreach (var country in game.State.Nations) country.Computer = false;
        var owner = game.State.Nations[0];
        var hall = game.State.Buildings.Values.Single(b => b.Nation == 0);
        var west = game.AddBuilding(0, BuildingKind.Warehouse, hall.Position + new Point(-16, 10), 1);
        var east = game.AddBuilding(0, BuildingKind.Warehouse, hall.Position + new Point(14, 4), 1);
        var person = game.State.Citizens.Values.First(c => c.Nation == 0 && c.Id != owner.Leader?.Citizen);
        var standard = new FreightStop(hall.Id, west.Id, Resource.Wood, 50, 60);
        var urgent = new FreightStop(hall.Id, east.Id, Resource.Stone, 20, 15, 2);
        var backhaul = new FreightStop(east.Id, west.Id, Resource.Stone, 10, 30);
        Check(game.AssignFreightRoute(0, [person.Id], [standard, urgent, backhaul], true) == 1, "Assign a circuit");
        Check(game.AssignFreightRoute(0, [person.Id], [standard, standard], true) == 0 &&
            game.AssignFreightRoute(0, [person.Id], [standard, urgent with { Target = float.NaN }], true) == 0 &&
            game.AssignFreightRoute(0, [person.Id], [standard with { Origin = east.Id, Destination = east.Id }], false) == 0 &&
            game.AssignFreightRoute(1, [person.Id], [urgent], true) == 0 && person.Freight!.Stops!.Length == 3,
            "Reject duplicates, bad quantities and foreign depots before replacing existing orders");
        person.Position = game.Entrance(hall, person.Id);
        game.CarryFreight(person, person.Freight!);
        Check(person.CartInUse && person.Cargo == 15 && person.CargoKind == Resource.Stone &&
            game.InspectFreight(1, person.Id) is null && game.InspectFreight(0, person.Id) is { Traffic: 1 },
            "Priority and report privacy");
        game.CarryFreight(person, person.Freight!);
        Check(game.InspectFreight(0, person.Id)!.Seconds > 0 && !game.EndFreightRoute(1, person.Id), "Journey time and ownership");
        var copy = Load(rules, game.Save());
        for (int i = 0; i < rules.TickRate * 28 && person.Freight?.Receipts is null; i++)
        {
            game.Advance();
            copy.Advance();
        }
        Check(person.Freight?.Receipts is [{ Cart: true, Seconds: > 0, Quantity: 15 }] &&
            game.Save() == copy.Save(), "Actual trip and deterministic saved route");
        person.Position = game.Entrance(east, person.Id);
        game.CarryFreight(person, person.Freight!);
        Check(!person.CartInUse && person.Cargo == 5 && person.Freight!.Origin == east.Id &&
            game.LocalStock(east, Resource.Stone) == 10, "A return load respects reserve and equal priority rotation");
        var closed = Load(rules, game.Save());
        closed.State.Buildings[west.Id].Nation = 1;
        var stranded = closed.State.Citizens[person.Id];
        closed.CarryFreight(stranded, stranded.Freight!);
        Check(stranded.Freight is null && stranded.Cargo == 5 && stranded.CargoAlreadyCounted,
            "An occupied receiver releases its driver with the physical load");
        Check(game.EndFreightRoute(0, person.Id) && person.Freight is { Loaded: true, FinishTrip: true }, "Finish current load");
        person.Position = game.Entrance(west, person.Id);
        game.CarryFreight(person, person.Freight!);
        Check(person.Freight is null && person.WorkOrder == WorkerOrder.Hold && person.Cargo == 0 &&
            game.LocalStock(west, Resource.Stone) == 5, "Release only after unloading");
        game.AssignFreightRoute(0, [person.Id], [urgent, standard], false);
        east.Health = 0;
        person.Position = game.Entrance(hall, person.Id);
        game.CarryFreight(person, person.Freight!);
        Check(person.Freight is { Loaded: true, Material: Resource.Wood }, "Unavailable urgent stop leaves other work active");
        Console.WriteLine("Priorities, rotating loads, reserves, reports, replay, changed ownership, release and destroyed stops passed.");
    }
}
