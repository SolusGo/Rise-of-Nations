namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifyIronPartners(Balance rules)
    {
        static void Check(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException(message);
        }
        foreach (bool fog in new[] { false, true })
        foreach (bool local in new[] { false, true })
        {
            var sim = New(rules, 42, world: new WorldSettings(Diplomacy: true, Reconnaissance: fog, LocalStores: local));
            var buyer = sim.State.Nations[0];
            buyer.Computer = true;
            foreach (var soldier in sim.State.Citizens.Values.Where(c => c.Nation == 0))
            {
                soldier.Unit = UnitKind.Infantry;
                soldier.Health = rules.Units[UnitKind.Infantry].Health;
                soldier.Experience = 150;
                soldier.Happiness = 85;
            }
            sim.State.Nations[1].Computer = sim.State.Nations[2].Computer = false;
            buyer.Stock[(int)Resource.Iron] = 0;
            buyer.MealCoverage = 1;
            sim.State.Tick = (long)(rules.TickRate * rules.SecondsPerDay * 11);
            var near = sim.AddBuilding(1, BuildingKind.IronMine, buyer.Capital + new Point(22, 0), 1);
            var far = sim.AddBuilding(2, BuildingKind.IronMine, buyer.Capital + new Point(50, 0), 1);
            sim.State.RoadRevision++;
            sim.State.Relations["0/2"] = new Relation { Trust = 36 };
            if (fog)
            {
                buyer.Intel.Nations.Add(1);
                buyer.Intel.Structures.Add(near.Id, sim.Remember(near));
                buyer.Intel.Structures.Add(far.Id, sim.Remember(far));
                Check(sim.IronSuppliers(buyer).Single().Mine.Id == near.Id, "Unknown partners were inspected.");
                buyer.Intel.Nations.Add(2);
                buyer.Intel.Structures[far.Id] = sim.Remember(far) with { SeenDay = sim.Day - rules.Conflict.IntelligenceDays - 1 };
                Check(sim.IronSuppliers(buyer).Single().Mine.Id == near.Id, "Stale reports should not drive imports.");
                buyer.Intel.Structures[far.Id] = sim.Remember(far);
                sim.State.Nations[2].Intel.Nations.Add(0);
            }
            var options = sim.IronSuppliers(buyer);
            Check(options.Length == 2 && options[0].Mine.Id == far.Id, "A closer rival hid a trusted alternative.");
            // A domestic stock forecast can defer both spending and threats.
            buyer.Production[(int)Resource.Iron] = 5;
            sim.ReviewStrategicWars();
            Check(sim.State.DiplomaticOffers.Count == 0 && sim.WarAssessment(0)!.Decision.StartsWith("Domestic"),
                "Ignored a harvestable domestic surplus.");
            buyer.Production[(int)Resource.Iron] = 0;
            var before = Load(rules, sim.Save());
            foreach (var branch in new[] { sim, before })
            {
                branch.ReviewStrategicWars();
                branch.ReviewStrategicWars();
                var request = branch.State.DiplomaticOffers.Values.Single();
                Check(request.Receiver == 2 && request.Proposer == 0 &&
                    request.Kind == (local ? TreatyKind.FreightAccess : TreatyKind.IronSupply) &&
                    branch.State.Nations[0].Demand is null && branch.WarAssessment(0)!.Alternatives.Contains($"#{far.Id}"),
                    "Bargain with one trusted supplier before threatening a rival.");
                if (local)
                {
                    Check(branch.AnswerTreaty(2, request.Id, true) == null, "Seller could not sign freight access.");
                    branch.ReviewStrategicWars();
                    request = branch.State.DiplomaticOffers.Values.Single(o => o.Kind == TreatyKind.IronSupply);
                }
                Check(branch.AnswerTreaty(2, request.Id, true) == null, "Seller could not accept the supply contract.");
                var deal = branch.State.Treaties.Values.Single(t => t.Kind == TreatyKind.IronSupply);
                branch.State.Nations[0].Demand = new(1, near.Id, branch.Day - 2, branch.Day, "Supply dispute");
                var seller = branch.State.Nations[2];
                float funds = branch.State.Nations[0].Amount(Resource.Gold);
                var depot = branch.State.Buildings.Values.Single(b => b.Nation == 2 && b.Kind == BuildingKind.TownHall);
                seller.Stock[(int)Resource.Iron] = 20;
                if (local) depot.Inventory![(int)Resource.Iron] = 20;
                branch.SettleSupply(deal);
                if (local)
                {
                    var carrier = branch.State.Citizens.Values.Single(c => c.Freight?.TreatyId == deal.Id);
                    var order = carrier.Freight!;
                    carrier.Position = branch.Entrance(depot, carrier.Id);
                    branch.CarryFreight(carrier, order);
                    Check(carrier.Cargo == 3 && deal.IronDelivered == 0 && branch.RecentIronSeller(0) == null,
                        "An unreceived shipment cannot settle a dispute.");
                    carrier.Position = branch.Entrance(branch.State.Buildings[order.Destination], carrier.Id);
                    branch.CarryFreight(carrier, order);
                }
                Check(deal.IronDelivered == 3 && seller.Amount(Resource.Iron) == 17 &&
                    branch.State.Nations[0].Amount(Resource.Iron) == 3 && branch.State.Nations[0].Amount(Resource.Gold) == funds - 3,
                    "The alternative supplier was not paid for an actual delivery.");
                branch.ReviewStrategicWars();
                Check(branch.State.Nations[0].Demand is null && !branch.MayFight(0, 1) &&
                    branch.WarAssessment(0)!.Decision.StartsWith("Purchased iron"), "A third-party supply failed to settle the dispute.");
            }
            Check(sim.Save() == before.Save(), "Iron negotiations diverged across a reload.");
        }
        Console.WriteLine("Alternative iron partners, contact dates, domestic supply, passage, third-party relief and reload passed.");
    }
}
