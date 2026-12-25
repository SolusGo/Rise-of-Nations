namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifyConvoySecurity(Balance rules)
    {
        static void Require(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException(message);
        }

        var sim = New(rules, 42, world: new WorldSettings(LocalStores: true, Diplomacy: true, HostileStart: false));
        foreach (var nation in sim.State.Nations) nation.Computer = false;
        var home = sim.State.Buildings.Values.First();
        var people = sim.State.Citizens.Values.Where(c => c.Nation == 0).ToArray();
        var member = people[0];
        var carrier = people[1];
        var guard = people[2];
        var raider = sim.State.Citizens.Values.First(c => c.Nation == 1);
        var road = home.Position + new Point(0, 16);
        foreach (var unit in new[] { member, guard, raider })
        {
            unit.Unit = UnitKind.Infantry;
            unit.Stance = SoldierStance.Advance;
            unit.Activity = Activity.Guarding;
            unit.Order = Order.Hold;
            unit.Rations = sim.RationCapacity;
        }
        member.Position = member.OrderPoint = road + new Point(0, 14);
        member.Rations = 0;
        guard.Position = guard.OrderPoint = road + new Point(-2, 0);
        raider.Position = raider.OrderPoint = road + new Point(.9f, 0);
        raider.Rations -= 1;
        var force = sim.FormCompany(0, [member.Id], "East watch")!;
        float before = sim.LocalStock(home, Resource.Food);
        Require(sim.AssignCompanySupply(0, [carrier.Id], home.Id, force.Id) == 1, "Missing supply assignment.");
        carrier.Position = sim.Entrance(home, carrier.Id);
        sim.RefreshPeople();
        sim.CarryRations(carrier, carrier.Resupply!);
        float loaded = carrier.Cargo;
        Require(loaded > 1 && Math.Abs(sim.LocalStock(home, Resource.Food) + loaded - before) < .001f,
            "Convoy must debit real stock.");
        carrier.Position = road;
        sim.RefreshPeople();
        var target = new FieldTarget(carrier.Id, 0);
        Require(sim.Command(1, [raider.Id], Order.Focus, road, Formation.Line, objective: target) == 0,
            "Cannot raid a neutral carrier.");
        Require(sim.DeclareWar(1, 0, "Blockade") is null, "Open the supply conflict.");
        sim.RequestConvoyGuard(carrier, member.Position);
        Require(guard.Order == Order.Hold, "Player troops must wait for escort orders.");
        Require(sim.Command(1, [raider.Id], Order.Focus, road, Formation.Line, objective: target) == 1,
            "Raider must see the carrier.");
        float health = carrier.Health;
        var state = sim.Save();
        var trade = Load(rules, state);
        var courier = trade.State.Citizens[people[3].Id];
        var destination = trade.State.Buildings.Values.First(b => b.Nation == 2);
        var seller = trade.State.Nations[0];
        var buyer = trade.State.Nations[2];
        var deal = new Treaty { Id = 801, Proposer = 2, Receiver = 0, Kind = TreatyKind.GrainSupply, Tribute = 4, Expires = 30 };
        trade.State.Treaties.Add(deal.Id, deal);
        trade.State.Treaties.Add(802, new Treaty { Id = 802, Proposer = 2, Receiver = 0, Kind = TreatyKind.FreightAccess, Expires = 30 });
        float buyerFood = buyer.Amount(Resource.Food), sellerFood = seller.Amount(Resource.Food);
        float buyerGold = buyer.Amount(Resource.Gold), sellerGold = seller.Amount(Resource.Gold);
        courier.Position = trade.Entrance(home, courier.Id);
        courier.WorkOrder = WorkerOrder.Freight;
        courier.Freight = new FreightOrder { Origin = home.Id, Destination = destination.Id, Material = Resource.Food, TreatyId = deal.Id };
        trade.CarryCommercialCargo(courier, courier.Freight);
        Require(courier.Cargo == 6 && seller.Amount(Resource.Food) == sellerFood - 6, "Load the paid grain contract.");
        courier.Position = road;
        trade.RefreshPeople();
        Require(trade.Command(1, [raider.Id], Order.Focus, road, Formation.Line,
            objective: new FieldTarget(courier.Id, 0)) == 1, "Focus a foreign grain shipment.");
        trade.ResolveCombat();
        Require(courier.Cargo == 5 && courier.Freight is null && deal.GrainDelivered == 0 &&
            buyer.Amount(Resource.Food) == buyerFood && buyer.Amount(Resource.Gold) == buyerGold &&
            seller.Amount(Resource.Gold) == sellerGold, "A robbed shipment must not complete or change treaty payments.");

        var defended = Load(rules, state);
        var escort = defended.State.Citizens[guard.Id];
        var wagon = defended.State.Citizens[carrier.Id];
        defended.State.Nations[0].Computer = true;
        escort.ManualMilitaryOrder = true;
        defended.RequestConvoyGuard(wagon, member.Position);
        Require(escort.Order == Order.Hold, "An existing manual order was overridden.");
        escort.ManualMilitaryOrder = false;
        defended.RequestConvoyGuard(wagon, member.Position);
        Require(escort.Order == Order.Escort && escort.Objective is { UntilDelivery: true } task && task.Id == carrier.Id,
            "A threatened shipment needs a nearby free guard.");
        var savedGuard = Load(rules, defended.Save());
        defended.ResolveCombat();
        savedGuard.ResolveCombat();
        Require(defended.Save() == savedGuard.Save() && wagon.Health == health && wagon.Cargo == loaded &&
            defended.State.Citizens[raider.Id].Rations == raider.Rations, "Escort failed to screen focused fire across reload.");
        wagon.Position = member.Position + new Point(0, -1);
        defended.CarryRations(wagon, wagon.Resupply!);
        defended.RefreshPeople();
        defended.ResolveCombat();
        Require(wagon.Cargo == 0 && defended.State.Citizens[member.Id].Rations == loaded && escort.Order == Order.Hold &&
            escort.Objective is null, "Temporary escort must finish once the food is delivered.");

        var reload = Load(rules, state);
        sim.ResolveCombat();
        reload.ResolveCombat();
        Require(sim.Save() == reload.Save(), "Interception diverged after reload.");
        var raid = sim.State.History.Single(e => e.Kind == HistoricalEventKind.Raid && e.Subject == raider.Id);
        Require(raid.Related == carrier.Id && raid.Witnesses!.SequenceEqual(new[] { 1, 0 }) && raid.Value == 1 &&
            carrier.Health == health && carrier.Cargo == loaded - 1 && raider.Rations == sim.RationCapacity &&
            carrier.CargoAlreadyCounted && carrier.Resupply is null && force.FailedDeliveries == 1 &&
            force.FoodSeized == 1 && force.DeliveredSinceReview == 0, "Interception must be a single recorded transfer.");
        carrier.Position = sim.Entrance(home, carrier.Id);
        float production = sim.State.Nations[0].ProducedToday[(int)Resource.Food];
        carrier.Cargo -= sim.AcceptDelivery(carrier, home);
        Require(carrier.Cargo == 0 && Math.Abs(sim.LocalStock(home, Resource.Food) + raid.Value - before) < .001f &&
            production == sim.State.Nations[0].ProducedToday[(int)Resource.Food],
            "Recovering the balance must conserve food without new production.");
        Console.WriteLine("Food interception, protected orders, AI screening, end of escort, cargo recovery and reload passed.");
    }
}
