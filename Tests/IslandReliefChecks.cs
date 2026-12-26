namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifyIslandRelief(Balance rules, string landing, int transport, int port)
    {
        static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }

        // Exercise separate branches of a genuine first homecoming without
        // changing the parallel natural campaign.
        var sim = Load(rules, landing);
        var ship = sim.State.Vessels[transport];
        int id = ship.Nation;
        var nation = sim.State.Nations[id];
        var source = sim.State.Buildings[ship.HomePort];
        var island = sim.State.Buildings[port];
        var sites = sim.State.Buildings.Values.Where(b => b.Nation == id).ToList();
        var people = sim.State.Citizens.Values.Where(p => p.Nation == id && p.Health > 0).ToArray();
        const Resource food = Resource.Food;
        void Stock(Building b, float amount)
        {
            b.Inventory ??= new float[Nation.ResourceCount];
            b.Inventory[(int)food] = amount;
            sim.RecountLocalStocks();
        }
        void Review() => sim.ReviewIslandRelief(nation, sites, people);
        foreach (var b in sites.Where(b => sim.LocalStock(b, food) > 0)) Stock(b, 0);
        Stock(source, 6);
        Review();
        Require(ship.Commerce is null && ship.Hold.Sum() == 0, "Relief drew down the last food at home.");
        foreach (var b in sites.Where(b => sim.SameShore(b.Position, source.Position)))
            if (sim.DepotCapacity(b, food) > 0) Stock(b, sim.DepotCapacity(b, food));
        nation.Computer = false;
        Review();
        nation.Computer = true;
        Require(ship.Commerce is null && ship.Hold.Sum() == 0, "An automatic voyage took a player's ship.");
        var worker = people.First(c => c.Supply is null && c.Embarked == 0);
        worker.Supply = new SupplyAssignment { Source = source.Id, Material = food, Quantity = sim.LocalStock(source, food) };
        Review();
        Require(ship.Commerce is null && ship.Hold.Sum() == 0, "The vessel stole a reserved shipment.");
        worker.Supply = null;
        Stock(island, sim.DepotCapacity(island, food));
        Review();
        Require(ship.Commerce is null, "A full overseas depot attracted relief.");
        Stock(island, 0);
        float before = nation.Amount(food);
        double gold = nation.Treasury;
        float pier = sim.LocalStock(source, food);
        Review();
        float cargo = ship.Hold[(int)food];
        Require(ship.Commerce is { Relief: true, Returning: false, Prize: false } voyage && voyage.Destination == port &&
            ship.Moving && cargo > 0 && Math.Abs(pier - sim.LocalStock(source, food) - cargo) < .001f &&
            Math.Abs(nation.Amount(food) + cargo - before) < .001f && nation.Treasury == gold && sim.LocalStock(island, food) == 0,
            $"Expected a physical food shipment at {sim.Day}. Pier {pier}, cargo {cargo}, reserves {before}.");
        string sailing = sim.Save();
        var mirror = Load(rules, sailing);
        int deadline = sim.Day + 12;
        while (sim.Day < deadline && ship.Commerce is not null)
        {
            sim.Advance();
            mirror.Advance();
        }
        Require(sim.Save() == mirror.Save() && ship.Commerce is null && ship.Hold.Sum() == 0 &&
            sim.Docked(ship, source.Id) is not null && sim.State.History.Any(e => e.Subject == transport &&
                e.Cause == "Food delivered to an island settlement" && e.Related == port && e.Value == cargo),
            "The relief voyage failed to deliver and return intact across reload.");

        // A late arrival finds just two free places. No sale, loss, or
        // captured-ship announcement. A manual sailing order keeps the load.
        var late = Load(rules, sailing);
        var lateShip = late.State.Vessels[transport];
        var pierAtArrival = late.State.Buildings[port];
        float capacity = late.DepotCapacity(pierAtArrival, food);
        pierAtArrival.Inventory![(int)food] = capacity - 2;
        late.RecountLocalStocks();
        lateShip.Position = lateShip.Path[^1];
        lateShip.Waypoint = lateShip.Path.Count;
        late.AdvanceCommercialVessel(lateShip);
        Require(lateShip.Commerce is { Returning: true, Prize: false, Relief: true } && lateShip.Moving &&
            Math.Abs(lateShip.Hold.Sum() - cargo + 2) < .001f && late.LocalStock(pierAtArrival, food) == capacity &&
            late.State.Nations[id].Treasury == gold, "Relief exceeded the pier's remaining capacity.");
        Require(late.Sail(id, transport, lateShip.Path[^1]) && lateShip.Commerce is null &&
            Math.Abs(lateShip.Hold.Sum() - cargo + 2) < .001f, "Redirecting the voyage lost its surplus.");
        var lost = Load(rules, sailing);
        var diverted = lost.State.Vessels[transport];
        lost.State.Buildings[port].Nation = (id + 1) % lost.State.Nations.Count;
        lost.AdvanceCommercialVessel(diverted);
        Require(diverted.Commerce is { Returning: true, Prize: false } && diverted.Hold.Sum() == cargo &&
            lost.LocalStock(lost.State.Buildings[port], food) == 0, "Relief unloaded at a lost port.");
        Console.WriteLine($"Day {sim.Day} island supply, reserve, capacity, control, lost port and replay verified.");
    }
}
