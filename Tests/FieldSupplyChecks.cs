using Sovereign.Core;

internal static class FieldSupplyChecks
{
    private static void Check(bool ok, string reason)
    {
        if (!ok) throw new InvalidOperationException(reason);
    }

    public static void Run(Balance rules)
    {
        Simulation.VerifyMealDistribution(rules);
        Simulation.VerifyLocalRelief(rules);
        Simulation.VerifyCrowdedBend(rules);
        Simulation.VerifyRetailFreight(rules);
        Simulation.VerifyFurnishings(rules);
        Simulation.VerifyHouseholdMarkets(rules);
        Simulation.VerifyHouseholdFormation(rules);
        Simulation.VerifyMarketConditions(rules);
        Simulation.VerifySupplyTrace(rules);
        Simulation.VerifyGarrisonPosts(rules);
        Simulation.VerifyProjectCarriers(rules);
        Simulation.VerifyMarketDiversion(rules);
        Simulation.VerifyRecruitedBuilder(rules);
        Simulation.VerifyRationApproach(rules);
        Simulation.VerifyDepotWalkEnd(rules);
        Simulation.VerifyRationQueue(rules);
        Simulation.VerifyReturnedLoad(rules);
        Simulation.VerifyReservoirSupply(rules);
        Simulation.VerifyRecruitMeals(rules);
        Simulation.VerifyRecruitProvisioning(rules);
        Simulation.VerifyTrainerRelief(rules);
        Simulation.VerifyHarvestSlots(rules);
        Simulation.VerifyPersonalSupply(rules);
        var sim = Simulation.New(rules, 42, world: new WorldSettings(LocalStores: true, Diplomacy: true));
        foreach (var country in sim.State.Nations)
        {
            country.Computer = false;
            country.ConstructionAutomation = false;
        }
        var hall = sim.State.Buildings.Values.First();
        var squad = sim.State.Citizens.Values.Where(p => p.Nation == 0).Take(2).ToArray();
        var guard = squad[0];
        for (int i = 0; i < squad.Length; i++)
        {
            var person = squad[i];
            person.Unit = UnitKind.Infantry;
            person.Position = person.OrderPoint = hall.Position + new Point(i * 2, 18);
            person.Stance = SoldierStance.Passive;
            person.Order = Order.Hold;
            person.Rations = 0;
        }
        var force = sim.FormCompany(0, squad.Select(p => p.Id), "Ridge watch")!;
        Check(sim.Readiness(guard) == SupplyCondition.Low, "A missed delivery must warn before it impairs the guard.");
        var march = Simulation.Load(rules, sim.Save());
        var walker = march.State.Citizens[guard.Id];
        walker.Rations = march.RationCapacity;
        Check(march.Command(0, [walker.Id], Order.Move, walker.Position + new Point(6, 0), Formation.Line) == 1,
            "Walk to a second field post.");
        Check(walker.FieldEffort == 0, "Orders alone cannot cost food.");
        for (int tick = 0; tick < rules.TickRate * 2; tick++) march.Advance();
        float cost = march.FieldMeal(walker);
        Check(cost > rules.Meal && cost <= rules.Meal * (1 + rules.Service.ExtraMealLimit), "March cost must be real and bounded.");
        var restored = Simulation.Load(rules, march.Save());
        while (march.Day == 1) { march.Advance(); restored.Advance(); }
        Check(march.Save() == restored.Save() && walker.FieldEffort == 0 && Math.Abs(walker.Rations + cost - march.RationCapacity) < .001f,
            "Charge carried food once after a mid-march reload.");

        var stages = new[] { SupplyCondition.Short, SupplyCondition.Weakened, SupplyCondition.Weakened, SupplyCondition.Critical };
        foreach (var stage in stages)
        {
            int day = sim.Day;
            while (sim.Day == day) sim.Advance();
            Check(guard.Unit == UnitKind.Infantry && sim.Readiness(guard) == stage,
                $"Expected {stage} on day {sim.Day} but saw {sim.Readiness(guard)}.");
        }
        var isolated = Simulation.Load(rules, sim.Save());
        while (isolated.Day < 2 + rules.Service.DesertionDays) isolated.Advance();
        Check(isolated.State.Citizens[guard.Id].Unit is null &&
            !isolated.State.Companies[force.Id].Members.Contains(guard.Id) &&
            isolated.State.History.Count(h => h.Subject == guard.Id && h.Kind == HistoricalEventKind.MilitaryService &&
                h.Cause.Contains("Deserted")) == 1, "A deserter must remain a named civilian, outside the roster, with one recorded outcome.");

        // In the second branch actual civilians restore supply from the original depot.
        sim.SetAutomaticSupply(force, true);
        force.CarrierLimit = 1;
        force.PreferredFoodDepot = hall.Id;
        while (sim.Day < 6 && !sim.State.Citizens.Values.Any(p => p.Resupply?.Company == force.Id && p.Cargo > 0))
            sim.Advance();
        Check(sim.Day == 5, "A ration load should depart on the recovery day.");
        var relief = Simulation.Load(rules, sim.Save());
        while (sim.Day < 19)
        {
            sim.Advance();
            relief.Advance();
        }
        Check(sim.Save() == relief.Save() && squad.All(p => p.Unit == UnitKind.Infantry && p.Health > 0 &&
            p.ShortMeals == 0 && p.Hunger < 1) && force.LastRationDelivery > 0,
            $"A sustained convoy should restore the garrison. {force.SupplyBlocker} {guard.ShortMeals} missed, hunger {guard.Hunger}.");
        Console.WriteLine("Field meal costs, four shortage stages, prolonged isolation, loaded convoy, recovery and replay passed.");
    }
}

namespace Sovereign.Core
{
    public sealed partial class Simulation
    {
        internal static void VerifyFurnishings(Balance rules)
        {
            foreach (bool currency in new[] { false, true })
            {
                var sim = New(rules, 42, world: new WorldSettings(LocalStores: true, MonetaryEconomy: currency));
                var nation = sim.State.Nations[0];
                var shop = sim.AddBuilding(0, BuildingKind.Marketplace, nation.Capital + new Point(11, 0), 1);
                var house = sim.AddBuilding(0, BuildingKind.House, nation.Capital + new Point(11, 11), 1);
                sim.State.RoadRevision++;
                var people = sim.State.Citizens.Values.Where(c => c.Nation == 0).ToArray();
                var buyer = people.First(c => c.Adult);
                buyer.Home = house.Id;
                foreach (var p in people) { p.Wealth = 0; p.LastClothedDay = sim.Day; }
                nation.MealCoverage = 1;
                shop.LastStaffedDay = sim.Day;
                const int cloth = (int)Resource.Textiles;
                shop.Inventory = new float[Nation.ResourceCount];
                shop.Inventory[cloth] = nation.Stock[cloth] = 10;
                sim.ReviewRetail(nation, people);
                if (house.TapestryDay > 0) throw new InvalidOperationException("An unfunded luxury sale succeeded.");

                buyer.Wealth = 100;
                buyer.LastClothedDay = 0;
                shop.Inventory[cloth] = nation.Stock[cloth] = TapestryCloth + 3;
                sim.ReviewRetail(nation, people);
                if (house.TapestryDay > 0 || buyer.LastClothedDay != sim.Day || shop.Retail!.Sold <= 0)
                    throw new InvalidOperationException("Clothing and the cloth reserve must come first.");
                shop.Inventory[cloth] = nation.Stock[cloth] = 10;
                float treasury = nation.Amount(Resource.Gold), cash = buyer.Wealth;
                sim.ReviewRetail(nation, people);
                var sale = shop.Retail.TapestryRevenue;
                if (sale <= 0 || buyer.LastBudget.Furnishings != sale || buyer.LastBudget.Clothes <= 0 ||
                    shop.Retail.Sold != 0 || shop.Retail.Revenue != 0 ||
                    Math.Abs(nation.Amount(Resource.Gold) - treasury - sale) > .001f || Math.Abs(cash - buyer.Wealth - sale) > .001f ||
                    shop.Inventory[cloth] != 10 - TapestryCloth || nation.Stock[cloth] != shop.Inventory[cloth] ||
                    sim.TapestryDays(house) != CampaignDate.DaysPerYear)
                    throw new InvalidOperationException("A sale lost cash, consumed extra goods or polluted the essentials basket.");
                var copy = Load(rules, sim.Save());
                var saved = copy.State.Buildings[house.Id];
                copy.ReviewRetail(copy.State.Nations[0], copy.State.Citizens.Values.Where(p => p.Nation == 0).ToArray());
                if (copy.TapestryDays(saved) != CampaignDate.DaysPerYear || copy.State.Nations[0].Stock[cloth] != 10 - TapestryCloth)
                    throw new InvalidOperationException("A furnished home repurchased after reload.");
                copy.State.Tick += (long)(rules.TickRate * rules.SecondsPerDay * CampaignDate.DaysPerYear);
                if (copy.TapestryDays(saved) != 0) throw new InvalidOperationException("Furnishings never expired.");
            }
            Console.WriteLine("Household tapestry, clothing reserve, cash and cloth conservation, separate receipts, expiry and reload passed.");
        }

        internal static void VerifyRetailFreight(Balance rules)
        {
            var sim = New(rules, 42, world: new WorldSettings(LocalStores: true));
            var nation = sim.State.Nations[0];
            var shop = sim.AddBuilding(0, BuildingKind.Marketplace, nation.Capital + new Point(11, 0), 1);
            var mill = sim.AddBuilding(0, BuildingKind.TextileMill, nation.Capital + new Point(11, 11), 1);
            sim.State.RoadRevision++;
            var people = sim.State.Citizens.Values.Where(c => c.Nation == 0).ToArray();
            var sites = new[] { shop, mill };
            const int cloth = (int)Resource.Textiles;
            mill.Inventory = new float[Nation.ResourceCount];
            shop.Inventory = new float[Nation.ResourceCount];
            mill.Inventory[cloth] = nation.Stock[cloth] = 12;
            shop.Retail = new RetailMarket { Customers = 2 };
            shop.LastStaffedDay = sim.Day;
            sim.SupplyTextileShops(nation, sites, people);
            if (people.Any(c => c.Freight != null))
                throw new InvalidOperationException("AI shop requests must not order player workers.");
            nation.Computer = true;
            nation.MealCoverage = .7f;
            sim.SupplyTextileShops(nation, sites, people);
            if (people.Any(c => c.Freight != null))
                throw new InvalidOperationException("Food shortages must take priority over shopping.");
            nation.MealCoverage = 1;
            sim.SupplyTextileShops(nation, sites, people);
            sim.SupplyTextileShops(nation, sites, people);
            var driver = people.Single(c => c.Freight is { RetailDelivery: true });
            if (mill.Inventory[cloth] != 12 || shop.Inventory[cloth] != 0)
                throw new InvalidOperationException("Planning a delivery cannot create an instant transfer.");
            nation.Computer = false;
            sim.CarryFreight(driver, driver.Freight!);
            if (driver.WorkOrder != WorkerOrder.Automatic || driver.Freight != null)
                throw new InvalidOperationException("Unused shop trips should release the hauler on a control change.");
            nation.Computer = true;
            sim.SupplyTextileShops(nation, sites, people);
            driver = people.Single(c => c.Freight is { RetailDelivery: true });
            driver.Position = sim.Entrance(mill, driver.Id);
            sim.CarryFreight(driver, driver.Freight!);
            if (driver.Cargo <= 0 || driver.Cargo + mill.Inventory[cloth] != 12 || shop.Inventory[cloth] != 0)
                throw new InvalidOperationException("The load must leave the mill exactly once.");
            VerifyDelayedRetailArrival(Load(rules, sim.Save()), driver.Id, shop.Id);
            nation.Computer = false;
            var replay = Load(rules, sim.Save());
            foreach (var copy in new[] { sim, replay })
            {
                var worker = copy.State.Citizens[driver.Id];
                var destination = copy.State.Buildings[shop.Id];
                worker.Position = copy.Entrance(destination, driver.Id);
                copy.CarryFreight(worker, worker.Freight!);
                copy.CarryFreight(worker, worker.Freight!);
                if (worker.Freight != null || worker.Cargo != 0 || worker.WorkOrder != WorkerOrder.Automatic ||
                    destination.Inventory![cloth] <= 0 || destination.Inventory[cloth] + mill.Inventory[cloth] != 12 ||
                    copy.State.Nations[0].Stock[cloth] != 12)
                    throw new InvalidOperationException("Finish a loaded order after handover, then release the hauler.");
            }
            if (sim.Save() != replay.Save()) throw new InvalidOperationException("Mid-delivery reload diverged.");
            Console.WriteLine("AI shop request, food priority, one load, change of control and reload passed.");
        }

        private static void VerifyDelayedRetailArrival(Simulation sim, int id, int shop)
        {
            var person = sim.State.Citizens[id];
            var store = sim.State.Buildings[shop];
            var nation = sim.State.Nations[person.Nation];
            var trip = person.Freight!;
            var endpoint = sim.Entrance(store, id);
            var other = sim.Entrance(store, id % 7 + (id / 7 % 3 == 2 ? 0 : 14));
            person.Position = other + new Point(0, Math.Sign(other.Y - endpoint.Y) * .35f);
            sim.FollowRoute(person, endpoint, [endpoint]);
            sim.State.Tick += (long)(sim.Rules.TickRate * sim.Rules.SecondsPerDay * 7);
            if (person.Position.DistanceTo(endpoint) <= SupplyReach || sim.AtFreightSlot(person))
                throw new InvalidOperationException("A routine delivery changed its assigned row.");
            sim.State.Tick += (long)(sim.Rules.TickRate * sim.Rules.SecondsPerDay);
            sim.State.LastDay = sim.Day;
            nation.Administration.Paused = true;
            if (sim.AtFreightSlot(person)) throw new InvalidOperationException("A paused administration moved a load.");
            nation.Administration.Paused = false;
            nation.Computer = false;
            if (sim.AtFreightSlot(person)) throw new InvalidOperationException("Changed a player shipment.");
            nation.Computer = true;
            trip.TreatyId = 1;
            if (sim.AtFreightSlot(person)) throw new InvalidOperationException("Changed a treaty shipment.");
            trip.TreatyId = 0;
            person.Position += new Point(1.2f, 0);
            if (sim.AtFreightSlot(person)) throw new InvalidOperationException("Accepted freight in the wrong column.");
            person.Position -= new Point(1.2f, 0);
            person.TrafficWait = 8;
            var replay = Load(sim.Rules, sim.Save());
            foreach (var branch in new[] { sim, replay })
            {
                var carrier = branch.State.Citizens[id];
                var order = carrier.Freight!;
                var start = carrier.Position;
                float amount = carrier.Cargo;
                if (!branch.AtFreightSlot(carrier)) throw new InvalidOperationException("A real receiving row was ignored.");
                carrier.Waypoint = carrier.Path.Count;
                branch.CarryFreight(carrier, order);
                branch.CarryFreight(carrier, order);
                if (carrier.Position != start || carrier.Freight != null || carrier.Cargo != 0 || order.Delivered != amount ||
                    branch.State.Buildings[shop].Inventory![(int)Resource.Textiles] != amount ||
                    branch.State.Nations[0].Stock[(int)Resource.Textiles] != 12)
                    throw new InvalidOperationException("A delayed retail load changed position, destination or stock.");
            }
            if (sim.Save() != replay.Save()) throw new InvalidOperationException("Delayed retail replay diverged.");
            Console.WriteLine("Delayed retail rows, protected trips, stock conservation and reload passed.");
        }

        internal static void VerifyProjectCarriers(Balance rules)
        {
            var sim = New(rules, 42, world: new WorldSettings(LocalStores: true));
            var hall = sim.State.Buildings.Values.First(b => b.Nation == 0);
            var home = sim.AddBuilding(0, BuildingKind.House, hall.Position + new Point(12, 0), 0);
            var builders = sim.State.Citizens.Values.Where(c => c.Nation == 0).Take(2).ToArray();
            foreach (var b in builders) b.Position = hall.Position + new Point(0, 14);
            float Reserved() => sim.ReservedAt(hall.Id, Resource.Wood);
            sim._inLocalTick = true;
            float before = sim.DepotCapacity(hall, Resource.Wood);
            sim.State.Nations[0].Research.Completed.Add("warehouse-inventory");
            float upgraded = sim.DepotCapacity(hall, Resource.Wood);
            if (upgraded <= before) throw new InvalidOperationException("Apply completed storage research in the same tick.");
            if (Reserved() != 0) throw new InvalidOperationException("Unexpected initial reservation.");
            sim.BringSupplies(builders[0], home);
            sim.BringSupplies(builders[1], home);
            if (Reserved() != 16 || sim.ReservedAt(hall.Id, Resource.Wood, builders[0].Id) != 8)
                throw new InvalidOperationException("New orders must be visible within the same tick.");
            builders[0].Position = sim.Entrance(hall, builders[0].Id);
            sim.BringSupplies(builders[0], home);
            if (Reserved() != 8 || builders[0].Cargo != 8)
                throw new InvalidOperationException("Collected wood must stop reserving storage immediately.");
            sim.Release(builders[1]);
            if (Reserved() != 0) throw new InvalidOperationException("Cancelled trips must free their stock.");
            sim.Advance();
            if (sim._inLocalTick || sim._projectCarriers.Count != 0)
                throw new InvalidOperationException("Carrier references must not survive the tick.");
            sim.State.Nations[0].Research.Completed.Clear();
            if (sim.DepotCapacity(hall, Resource.Wood) != before || sim._storageResearch.Count != 0)
                throw new InvalidOperationException("A storage lookup outside the tick must use current research.");
            Console.WriteLine("Same-tick storage research, construction reservations, load, release and cleanup passed.");
        }

        internal static void VerifyMarketDiversion(Balance rules)
        {
            var sim=New(rules,42,world:new WorldSettings(LocalStores:true));
            var n=sim.State.Nations[0];
            n.ConstructionAutomation=true;
            var hall=sim.State.Buildings.Values.First(b=>b.Nation==0 && b.Kind==BuildingKind.TownHall);
            var spare=sim.AddBuilding(0,BuildingKind.Warehouse,hall.Position+new Point(20,0),1);
            var market=sim.AddBuilding(0,BuildingKind.Marketplace,hall.Position+new Point(12,0),0);
            market.AutoStaffConstruction=true;
            const Resource wood=Resource.Wood;
            int index=(int)wood;
            spare.Inventory=new float[Nation.ResourceCount];
            spare.Inventory[index]=8;
            n.Stock[index]+=8;
            var builder=sim.AddCitizen(0,hall.Position,25);
            var door=sim.Entrance(hall,builder.Id);
            builder.Position=door+new Point(0,2);
            builder.Workplace=market.Id;
            builder.WorkOrder=WorkerOrder.Automatic;
            builder.Activity=Activity.Hauling;
            builder.Supply=new(){Material=wood,Site=market.Id,Source=hall.Id,Quantity=8};
            sim.FollowRoute(builder,door,[door]);
            builder.TrafficWait=12;
            sim.RefreshPeople();sim.RefreshAssignments();
            bool Divert()=>sim.RecoverMarketPickup(n,[builder]);
            bool Alert()=>sim.NationalBulletins(false).Any(b=>b.Route==BulletinRoute.MarketDelivery &&
                b.Urgent && b.Target==market.Id && b.Detail.Contains("#"+hall.Id));
            if(Alert())throw new InvalidOperationException("Raised a market payroll emergency without missed pay.");
            n.MissedPay=[new(builder.Id,builder.PersonalName,"Construction",1,false)];
            string before=sim.Save();
            if(!Alert() || sim.Save()!=before)throw new InvalidOperationException("Pickup alert lost its target or changed the project.");
            n.Administration.Paused=true;
            if(Divert())throw new InvalidOperationException("Paused crew changed routes.");
            n.Administration.Paused=false;
            builder.WorkOrder=WorkerOrder.Build;
            if(Divert())throw new InvalidOperationException("Manual order changed depots.");
            builder.WorkOrder=WorkerOrder.Automatic;
            builder.Supply.Collected=true;
            if(Divert() || Alert())throw new InvalidOperationException("A loaded worker was sent back.");
            builder.Supply.Collected=false;
            var rival=sim.AddCitizen(0,hall.Position,24);
            rival.Supply=new(){Material=wood,Site=market.Id,Source=spare.Id,Quantity=1};
            if(Divert())throw new InvalidOperationException("A market builder claimed another worker's timber.");
            rival.Supply=null;
            float timber=n.Amount(wood);
            if(!Divert() || builder.Supply.Source!=spare.Id || !builder.Moving ||
                builder.Destination!=sim.Entrance(spare,builder.Id) || sim.ReservedAt(hall.Id,wood)!=0 ||
                sim.ReservedAt(spare.Id,wood)!=8 || n.Amount(wood)!=timber || builder.Cargo!=0 ||
                sim.ConstructionMaterials(market,wood)!=0 || Alert() || Divert())
                throw new InvalidOperationException("Reroute changed inventory, failed to move the claim or repeated.");
            n.MissedPay=null;
            sim.RefreshPeople();sim.RefreshAssignments();
            var copy=Load(rules,sim.Save());
            foreach(var game in new[]{sim,copy})
            {
                var c=game.State.Citizens[builder.Id];var site=game.State.Buildings[market.Id];
                c.Position=c.Destination;c.Waypoint=c.Path.Count;
                game.BringSupplies(c,site);
                if(c.Cargo!=8 || c.Supply is not {Collected:true} || game.State.Nations[0].Amount(wood)!=timber-8)
                    throw new InvalidOperationException("Replacement store charged the wrong amount.");
                c.Position=game.WorkPosition(site,c);game.BringSupplies(c,site);
                if(c.Cargo!=0 || c.Supply!=null || game.ConstructionMaterials(site,wood)!=8)
                    throw new InvalidOperationException("Missing or duplicated timber at the original foundation.");
            }
            Console.WriteLine("Market pickup, manual orders, alternate reservation, delivery, notice and reload passed.");
        }

        internal static void VerifyRecruitedBuilder(Balance rules)
        {
            var sim = New(rules, 42, world: new WorldSettings(LocalStores: true));
            var hall = sim.State.Buildings.Values.First(b => b.Nation == 0);
            var camp = sim.AddBuilding(0, BuildingKind.Barracks, hall.Position + new Point(12, 0), 1);
            var home = sim.AddBuilding(0, BuildingKind.House, hall.Position + new Point(-12, 0), 0);
            var people = sim.State.Citizens.Values.Where(p => p.Nation == 0 && p.Id != sim.State.Nations[0].Leader?.Citizen).ToArray();
            var builder = people[0];
            foreach (var p in people.Skip(1)) p.WorkOrder = WorkerOrder.Hold;
            builder.Workplace = home.Id;
            builder.Position = hall.Position + new Point(0, 12);
            sim.BringSupplies(builder, home);
            float stock = sim.LocalStock(hall, Resource.Wood);
            if (sim.Recruit(0, camp.Id, UnitKind.Scout) is null || sim.ReservedAt(hall.Id, Resource.Wood) != 8)
                throw new InvalidOperationException("A failed recruitment must leave the pending collection alone.");
            people[1].Workplace = camp.Id;
            sim.RefreshAssignments();
            if (sim.Recruit(0, camp.Id, UnitKind.Scout) is not null || !builder.Reserved || !builder.Moving ||
                builder.Supply is not null || sim.ReservedAt(hall.Id, Resource.Wood) != 0 ||
                sim.LocalStock(hall, Resource.Wood) != stock)
                throw new InvalidOperationException("Enlistment should free uncollected materials and keep the barracks route.");
            SupplyAssignment Trip() => new() { Site = home.Id, Source = hall.Id, Quantity = 3.162f, Material = Resource.Wood };
            builder.Supply = Trip();
            people[2].Unit = UnitKind.Infantry;
            people[2].Supply = Trip();
            people[3].Workplace = home.Id;
            people[3].Supply = Trip();
            var original = sim.Save();
            var restored = Load(rules, original);
            if (restored.State.Citizens[builder.Id].Supply is null || restored.State.Citizens[people[2].Id].Supply is null)
                throw new InvalidOperationException("Opening an old campaign changed its archived assignments.");
            sim.AssignJobsAndHomes();
            restored.AssignJobsAndHomes();
            if (builder.Supply is not null || people[2].Supply is not null || people[3].Supply is null ||
                sim.ReservedAt(hall.Id, Resource.Wood) != 3.162f || sim.LocalStock(hall, Resource.Wood) != stock ||
                sim.Save() != restored.Save())
                throw new InvalidOperationException("Reconcile only obsolete military claims and preserve the real builder.");
            Console.WriteLine("Recruitment, old military material reservations, preserved civilian claims and reload passed.");
        }

        internal static void VerifyStoreTotals(Balance rules)
        {
            var game = New(rules, 42, world: new WorldSettings(LocalStores: true));
            var hall = game.State.Buildings.Values.First();
            var nation = game.State.Nations[0];
            const int wood = (int)Resource.Wood;
            var worker = game.State.Citizens.Values.First(c => c.Nation == 0);
            float gold = nation.Amount(Resource.Gold);
            float capacity = game.DepotCapacity(hall, Resource.Wood);
            float six = 6, seven = 7;
            hall.Inventory![wood] = capacity - 6;
            nation.Stock[wood] = capacity - 5.96f;
            game.RecountLocalStocks();
            if (nation.Amount(Resource.Wood) != capacity - 6 || nation.Amount(Resource.Gold) != gold ||
                !game.RoomForHarvest(worker, Resource.Wood, ref six) || game.RoomForHarvest(worker, Resource.Wood, ref seven))
                throw new InvalidOperationException("Count only available storage space and correct fractional residue.");
            hall.WaitingHarvest = new() { [Resource.Wood] = 3 };
            nation.Stock[wood] += 1;
            game.RecountLocalStocks();
            if (nation.Amount(Resource.Wood) != capacity - 5 || game.RoomForHarvest(worker, Resource.Wood, ref six))
                throw new InvalidOperationException("A queued load has first claim. Material ledger errors must remain visible.");
        }

        internal static void VerifyRecruitMeals(Balance rules)
        {
            var game = New(rules, 42, world: new WorldSettings(LocalStores: true, Diplomacy: true));
            var hall = game.State.Buildings.Values.First();
            var recruit = game.State.Citizens.Values.First(p => p.Nation == 0);
            var door = game.BuildingEntrance(hall);
            var start = door + new Point(0, 14);
            recruit.Position = recruit.OrderPoint = start;
            recruit.Unit = UnitKind.Archer;
            recruit.NextAction = game.Time;
            recruit.AwaitingDeployment = true;
            game.RefreshPeople();
            recruit.Activity = Activity.Guarding;
            recruit.Order = Order.Hold;
            recruit.Stance = SoldierStance.Defend;
            float stock = game.LocalStock(hall, Resource.Food);
            game.SetSupplyPermission(0, false);
            game.ResupplyAtDepots();
            if (recruit.Moving || recruit.Rations != 0) throw new InvalidOperationException("Supply switch ignored.");
            game.SetSupplyPermission(0, true);
            recruit.DeploymentRally = start;
            game.ResupplyAtDepots();
            if (recruit.Moving) throw new InvalidOperationException("Independent supply overrode a rally.");
            recruit.DeploymentRally = null;
            game.ResupplyAtDepots();
            if (!recruit.Moving || !recruit.ReturningToSafety || recruit.Rations != 0 ||
                stock != game.LocalStock(hall, Resource.Food))
                throw new InvalidOperationException("An idle recruit should walk first and draw food at the door.");
            var saved = game.Save();
            var mirror = Load(rules, saved);
            var stopped = Load(rules, saved);
            stopped.SetAdministrationPause(0, true);
            var guard = stopped.State.Citizens[recruit.Id];
            if (guard.Moving || guard.ReturningToSafety || guard.Stance != SoldierStance.Defend)
                throw new InvalidOperationException("Pause must cancel an automatic ration trip and restore stance.");
            var held = Load(rules, saved);
            held.Command(0, [recruit.Id], Order.Hold, start, Formation.Line);
            for (int i = 0; i < rules.TickRate * 10; i++)
            {
                game.Advance();
                mirror.Advance();
                held.Advance();
            }
            guard = held.State.Citizens[recruit.Id];
            if (guard.Moving || guard.ReturningToSafety || guard.Rations > 0 || guard.Position != start)
                throw new InvalidOperationException("An explicit hold must supersede automatic supply.");
            if (game.Save() != mirror.Save() || recruit.Moving || recruit.ReturningToSafety ||
                recruit.Stance != SoldierStance.Defend || recruit.Rations < rules.Meal ||
                recruit.Position.DistanceTo(door) > RationReach ||
                Math.Abs(stock - game.LocalStock(hall, Resource.Food) - recruit.Rations) > .001f)
                throw new InvalidOperationException("Recruit pickup must preserve stock, stance and replay after loading.");
            Console.WriteLine("Idle recruit collected rations with pause, hold, disabled supply, rally and reload checks.");
        }

        internal static void VerifyPersonalSupply(Balance rules)
        {
            var game = New(rules, 42, world: new WorldSettings(LocalStores: true, Diplomacy: false));
            var hall = game.State.Buildings.Values.First(b => b.Nation == 0);
            var door = game.BuildingEntrance(hall);
            var guard = game.State.Citizens.Values.First(c => c.Nation == 0);
            var worker = game.State.Citizens.Values.First(c => c.Nation == 0 && c != guard);
            guard.Unit = UnitKind.Infantry;
            guard.Position = guard.OrderPoint = door + new Point(0, 14);
            guard.Stance = SoldierStance.Passive;
            guard.Orders.Add(new(Order.Move, door + new Point(6, 10), Formation.Line));
            guard.ManualMilitaryOrder = true;
            guard.RetryRouteAt = 100;
            game.SetSupplyPermission(0, false);
            game.RefreshPeople();
            int id = guard.Id;
            float stock = game.LocalStock(hall, Resource.Food);
            string before = game.Save();
            var choice = game.PersonalSupplyOptions(0, id).Single();
            if (choice.Depot != hall.Id || choice.Seconds <= 0 || choice.InReach || choice.Available != stock ||
                game.Save() != before || game.PersonalSupplyOptions(1, id).Count > 0 ||
                game.OrderPersonalSupply(0, id, game.State.Buildings.Values.First(b => b.Nation != 0).Id))
                throw new InvalidOperationException("A supply preview changed orders, stock or ownership.");
            guard.ShortMeals = 4;
            if (game.PersonalSupplyOptions(0, id).Single().Seconds <= choice.Seconds)
                throw new InvalidOperationException("The estimate ignored the weakened soldier's speed.");
            guard.ShortMeals = 0;
            worker.Supply = new SupplyAssignment { Source = hall.Id, Material = Resource.Food, Quantity = stock };
            if (game.PersonalSupplyOptions(0, id).Count > 0 || game.OrderPersonalSupply(0, id, hall.Id))
                throw new InvalidOperationException("A stale panel overrode a construction reservation.");
            worker.Supply = null;
            var enemy = game.State.Citizens.Values.First(p => p.Nation != 0);
            var original = enemy.Position;
            enemy.Position = door;
            enemy.Unit = UnitKind.Scout;
            game.RefreshPeople();
            if (game.PersonalSupplyOptions(0, id).Count > 0 || game.OrderPersonalSupply(0, id, hall.Id))
                throw new InvalidOperationException("An occupied depot was recommended.");
            enemy.Position = original;
            enemy.Unit = null;
            game.RefreshPeople();
            guard.JoiningCompany = 1;
            if (game.OrderPersonalSupply(0, id, hall.Id)) throw new InvalidOperationException("Diverted a reinforcement.");
            guard.JoiningCompany = 0;
            guard.Reserved = true;
            if (game.OrderPersonalSupply(0, id, hall.Id)) throw new InvalidOperationException("Diverted a reserved soldier.");
            guard.Reserved = false;
            if (game.Save() != before || !game.OrderPersonalSupply(0, id, hall.Id) || guard.Orders.Count != 0 ||
                !guard.Moving || guard.Rations != 0 || game.LocalStock(hall, Resource.Food) != stock)
                throw new InvalidOperationException("Only a confirmed march may replace orders. A march cannot issue food.");
            var copy = Load(rules, game.Save());
            for (int tick = 0; tick < 10 * rules.TickRate; tick++) { game.Advance(); copy.Advance(); }
            if (game.Save() != copy.Save() || guard.Rations < rules.Meal ||
                Math.Abs(stock - game.LocalStock(hall, Resource.Food) - guard.Rations) > .001f ||
                game.PersonalSupplyOptions(0, id).Count != 0 || game.OrderPersonalSupply(0, id, hall.Id))
                throw new InvalidOperationException("Independent resupply changed the ledger, repeat orders or replay.");
            guard.Rations = 0;
            if (!game.PersonalSupplyOptions(0, id).Single().InReach || !game.OrderPersonalSupply(0, id, hall.Id) ||
                guard.Order != Order.Hold || guard.Rations != 0)
                throw new InvalidOperationException("A nearby soldier should hold and wait for a physical refill.");
            var pooled = New(rules, 42, world: new WorldSettings(LocalStores: false));
            var unit = pooled.State.Citizens.Values.First(c => c.Nation == 0);
            unit.Unit = UnitKind.Archer;
            if (pooled.NeedsPersonalSupply(0, unit) || pooled.PersonalSupplyOptions(0, unit.Id).Count > 0)
                throw new InvalidOperationException("Pooled food produced an individual supply warning.");
            Console.WriteLine("Independent supply, protected orders, threats, reservations, travel time, refill and replay passed.");
        }

        internal static void VerifyReservoirSupply(Balance rules)
        {
            var game = New(rules, 42, world: new WorldSettings(LocalStores: true, Diplomacy: true));
            var hall = game.State.Buildings.Values.First();
            var reservoir = game.AddBuilding(0, BuildingKind.TerracedReservoir, hall.Position + new Point(0, 18), 1);
            foreach (var kind in rules.Buildings.Keys)
            {
                if (game.BuildingFootprint(kind, reservoir.Position) is not Footprint footprint) continue;
                var site = new Building { Kind = kind, Position = reservoir.Position };
                if (footprint.Contains(game.BuildingEntrance(site)))
                    throw new InvalidOperationException($"{kind} places the public entrance inside its walls.");
            }
            int food = (int)Resource.Food;
            reservoir.Inventory = new float[Nation.ResourceCount];
            reservoir.Inventory[food] = game.RationCapacity + 1;
            hall.Inventory![food] = 0;
            game.State.Nations[0].Stock[food] = reservoir.Inventory[food];
            var unit = game.State.Citizens.Values.First(p => p.Nation == 0);
            unit.Unit = UnitKind.Scout;
            unit.Position = reservoir.Position + new Point(0, -4);
            game.RefillNearbyRations(unit);
            if (unit.Rations != 0) throw new InvalidOperationException("Rations passed through the back of a reservoir.");
            // Day 649, Ochre Hills. Units reached the front but could not
            // draw from the store because its door was at its centre.
            unit.Position = game.Entrance(reservoir, unit.Id);
            game.RefillNearbyRations(unit);
            if (unit.Rations != game.RationCapacity || Math.Abs(reservoir.Inventory[food] - 1) > .001f ||
                Math.Abs(game.State.Nations[0].Amount(Resource.Food) - 1) > .001f)
                throw new InvalidOperationException("Reservoir frontage must issue exactly one real pack.");
            Console.WriteLine("All public entrances clear their footprints. Reservoir pickup and stock reconciliation passed.");
        }

        internal static void VerifyReturnedLoad(Balance rules)
        {
            var game = New(rules, 42, world: new WorldSettings(LocalStores: true), allComputer: true);
            var owner = game.State.Nations[0];
            var store = game.State.Buildings.Values.First(b => b.Nation == 0);
            var worker = game.State.Citizens.Values.First(p => p.Nation == 0 && p.Id % 7 is > 0 and < 6);
            var slot = game.Entrance(store, worker.Id);
            var adjacent = game.Entrance(store, worker.Id + 1);
            float stock = game.LocalStock(store, Resource.Food);
            float national = owner.Amount(Resource.Food);
            float produced = owner.ProducedToday[(int)Resource.Food];
            worker.Cargo = game.CollectRations(store, 4);
            worker.CargoKind = Resource.Food;
            worker.CargoAlreadyCounted = true;
            worker.Activity = Activity.Hauling;
            worker.Storehouse = store.Id;
            worker.Position = adjacent;
            worker.RestedDay = 1;
            game.FollowRoute(worker, slot, [slot]);
            if (game.AtAdjacentReturnSlot(worker)) throw new InvalidOperationException("A routine delivery changed slots.");
            game.State.Tick = 10L * rules.TickRate * (int)rules.SecondsPerDay;
            owner.Computer = false;
            if (game.AtAdjacentReturnSlot(worker)) throw new InvalidOperationException("A player order changed slots.");
            owner.Computer = true;
            worker.Supply = new SupplyAssignment { Site = store.Id, Collected = true };
            if (game.AtAdjacentReturnSlot(worker)) throw new InvalidOperationException("Diverted a construction load.");
            worker.Supply = null;
            worker.Position = adjacent + new Point(0, .75f);
            if (game.AtAdjacentReturnSlot(worker)) throw new InvalidOperationException("Unloaded outside the service radius.");
            worker.Position = adjacent;
            worker.TrafficWait = 8;
            game._steps.Add(new Citizen { Id = 1000, Nation = 0, Position = Point.Lerp(adjacent, slot, .5f) });
            game.Move(worker, game.Step);
            if (worker.Moving || worker.Position != adjacent || worker.Cargo != 4 || worker.Storehouse != store.Id)
                throw new InvalidOperationException("A blocked return should stop at the next service position with the load intact.");
            game.Deliver(worker);
            if (worker.Cargo != 0 || worker.CargoAlreadyCounted || game.LocalStock(store, Resource.Food) != stock ||
                owner.Amount(Resource.Food) != national || owner.ProducedToday[(int)Resource.Food] != produced)
                throw new InvalidOperationException("A returned load must restore real stock without counting production twice.");
        }

        internal static void VerifyRationQueue(Balance rules)
        {
            var game = New(rules, 42, world: new WorldSettings(LocalStores: true));
            game.State.Tick = 12L * rules.TickRate * (int)rules.SecondsPerDay;
            var centre = game.State.Nations[0].Capital + new Point(0, 18);
            var store = game.AddBuilding(0, BuildingKind.Farmhouse, centre, 1);
            var guard = game.State.Citizens.Values.First(c => c.Nation == 0);
            guard.Unit = UnitKind.Infantry;
            guard.Position = centre + new Point(1, -4);
            var bend = centre + new Point(2.8f, -2);
            var goal = centre + new Point(2.72f, 4.95f);
            game.FollowRoute(guard, goal, [bend, goal]);
            game.AvoidRationQueue(guard);
            if (!guard.Path.SequenceEqual([bend, goal])) throw new InvalidOperationException("Detoured around an empty street.");
            for (int i = 0; i < 6; i++)
            {
                var person = new Citizen { Id = 100 + i, Nation = 0, RestedDay = 1, TrafficWait = 12,
                    Position = centre + new Point(2.5f + i % 2 * .55f, -.55f + i / 2 * .55f), Path = [goal] };
                game._steps.Add(person);
            }
            game.AvoidRationQueue(guard);
            if (guard.Path[0].X >= centre.X || guard.Destination != goal || guard.Path[^1] != goal ||
                guard.Rations != 0 || game.BuildingEntrance(store).DistanceTo(goal) > RationReach - ArrivalRadius)
                throw new InvalidOperationException("A packed lane should divert the recruit around the other side of the store.");
            Point previous = guard.Position;
            foreach (var node in guard.Path)
            {
                if (!game.Navigation.Clear(previous, node, game.TravelBarrier(0)))
                    throw new InvalidOperationException("The detour crossed a wall.");
                previous = node;
            }
        }

        internal static void VerifyDepotWalkEnd(Balance rules)
        {
            foreach (string scenario in new[] { "return", "legacy", "manual", "company", "open", "passing", "far" })
            {
                var game = New(rules, 42, world: new WorldSettings(LocalStores: true, Diplomacy: true), allComputer: true);
                var hall = game.State.Buildings.Values.First(b => b.Kind == BuildingKind.TownHall && b.Nation == 0);
                var crew = game.State.Citizens.Values.Where(c => c.Nation == 0).Take(2).ToArray();
                var (guard, other) = (crew[0], crew[1]);
                Point door = game.BuildingEntrance(hall);
                Point start = door + new Point(0, scenario == "far" ? 10 : 2);
                Point target = door + new Point(0, scenario == "passing" ? 8 : 3.85f);
                guard.Unit = other.Unit = UnitKind.Infantry;
                guard.Position = start;
                other.Position = other.OrderPoint = scenario == "open" ? door + new Point(10, 0) : target;
                other.Activity = Activity.Guarding;
                other.Order = Order.Hold;
                other.Rations = game.RationCapacity;
                guard.Rations = 0;
                guard.Activity = Activity.Marching;
                guard.Order = Order.Move;
                guard.OrderPoint = target;
                guard.NextAction = 10;
                guard.ManualMilitaryOrder = scenario == "manual";
                if (scenario == "company") guard.Company = 1;
                guard.ReturningToSafety = scenario is "return" or "far";
                guard.Stance = guard.ReturningToSafety ? SoldierStance.Passive : SoldierStance.Defend;
                if (guard.ReturningToSafety) guard.PreRetreatStance = SoldierStance.Defend;
                game.FollowRoute(guard, target, [target]);
                float before = game.LocalStock(hall, Resource.Food);
                game.RefreshPeople();
                var replay = Load(rules, game.Save());
                replay.RefreshPeople();
                game.ResupplyAtDepots();
                replay.ResupplyAtDepots();

                bool done = scenario is "return" or "legacy";
                float expected = scenario == "far" ? 0 : game.RationCapacity;
                if (guard.Position != start || guard.Rations != expected || other.Position != other.OrderPoint ||
                    MathF.Abs(before - game.LocalStock(hall, Resource.Food) - expected) > .001f ||
                    guard.ReturningToSafety != (scenario == "far") ||
                    done && (guard.Moving || guard.Activity != Activity.Guarding || guard.Stance != SoldierStance.Defend ||
                        guard.OrderPoint != start || guard.Order != Order.Hold) ||
                    !done && (!guard.Moving || guard.Order != Order.Move || guard.OrderPoint != target) ||
                    game.Save() != replay.Save())
                    throw new InvalidOperationException($"Ration pickup or protected movement changed for {scenario}.");
            }
            Console.WriteLine("Ration return, duplicate approach, protected orders, actual stock and reload passed.");
        }

        internal static void VerifyRationApproach(Balance rules)
        {
            var game = New(rules, 42, world: new WorldSettings(LocalStores: true, Diplomacy: true));
            var hall = game.State.Buildings.Values.First();
            var citizens = game.State.Citizens.Values.Where(p => p.Nation == 0).ToArray();
            var unit = citizens[0];
            Point door = game.BuildingEntrance(hall);
            unit.Unit = UnitKind.Infantry;
            unit.Position = door + new Point(0, 10);
            unit.Rations = 0;
            float before = game.LocalStock(hall, Resource.Food);
            foreach (var person in citizens.Skip(1)) person.Position = door + new Point(20, 0);
            game.RefreshPeople();
            if (!game.TryRationApproach(unit, hall, out var first))
                throw new InvalidOperationException("The open hall must offer a reachable pickup.");
            foreach (var waiting in citizens.Skip(1))
            {
                waiting.Position = first;
                waiting.TrafficWait = 20;
            }
            game.RefreshPeople();
            if (!game.TryRationApproach(unit, hall, out var next) || next.DistanceTo(first) < 2 ||
                next.DistanceTo(door) + ArrivalRadius > RationReach || !game.Navigation.Clear(next, door, game.TravelBarrier(0)))
                throw new InvalidOperationException("A queue should divert a guard to another valid pickup point.");
            unit.NextAction = 0;
            unit.RouteFailures = 6;
            unit.RetryRouteAt = game.Tick + 256;
            unit.RouteRoadRevision = game.State.RoadRevision;
            game.ReturnForProvisions(unit);
            if (!unit.Moving || !unit.ReturningToSafety || unit.RetryRouteAt > game.Tick || unit.OrderPoint != next)
                throw new InvalidOperationException("An old failed route must not delay a verified alternative.");
            game.RefillNearbyRations(unit);
            if (unit.Rations != 0 || game.LocalStock(hall, Resource.Food) != before)
                throw new InvalidOperationException("Planning a detour cannot withdraw supplies early.");
            unit.Position = next + (next - door) * (ArrivalRadius / next.DistanceTo(door));
            game.RefillNearbyRations(unit);
            if (unit.Rations != game.RationCapacity ||
                Math.Abs(game.LocalStock(hall, Resource.Food) + unit.Rations - before) > .001f)
                throw new InvalidOperationException("A diverted guard must withdraw only the carried rations.");
            Console.WriteLine("Crowded ration pickup, reachable alternative, arrival and exact stock debit passed.");
        }

        private static void VerifyQueueExit(Balance rules, bool local)
        {
            var game = New(rules, 42, world: new WorldSettings(LocalStores: local));
            var people = game.State.Citizens.Values.Where(c => c.Nation == 0).Take(4).ToArray();
            var worker = people[0];
            var start = worker.Position = game.State.Nations[0].Capital + new Point(0, 18);
            Point heading = new(1, 0);
            var next = start + heading * 7;
            var goal = start + heading * 12;
            // Close the forward and lateral quarter-metre steps even with
            // the smaller worker bodies, leaving a real exit behind them.
            people[1].Position = start + new Point(.4f, 0);
            people[2].Position = start + new Point(.15f, .38f);
            people[3].Position = start + new Point(.15f, -.38f);
            worker.Activity = Activity.Hauling;
            worker.Cargo = 5;
            worker.CargoKind = Resource.Stone;
            worker.Storehouse = worker.Home;
            game.State.Tick = (long)(rules.TickRate * rules.SecondsPerDay * CampaignDate.DaysPerYear);
            worker.RestedDay = 1;
            game.FollowRoute(worker, goal, [next, goal]);
            worker.TrafficWait = 8;
            foreach (var other in people.Skip(1)) game._steps.Add(other);
            var obstacle = game.TravelBarrier(0);
            worker.WorkOrder = WorkerOrder.Hold;
            if (game.LeaveQueue(worker, heading, obstacle) || worker.Path.Count != 2)
                throw new InvalidOperationException("An exhausted manual worker was diverted.");
            worker.WorkOrder = WorkerOrder.Automatic;
            if (!game.LeaveQueue(worker, heading, obstacle) || worker.Path.Count is < 3 or > 32 ||
                worker.Position != start || worker.Path[^1] != goal || worker.Path[^2] != next ||
                worker.Path[0].X >= start.X || worker.Cargo != 5 || worker.Storehouse != worker.Home)
                throw new InvalidOperationException("Expected a step back, a clear exit and the original delivery.");
            var jam = new Footprint(start, new Point(1.1f, 1.1f));
            Point from = start;
            bool outside = false;
            foreach (var point in worker.Path)
            {
                if (!game.Navigation.Clear(from, point, obstacle) || outside && jam.Intersects(from, point))
                    throw new InvalidOperationException("A detour returned through the original bottleneck.");
                outside |= !jam.Contains(point);
                from = point;
            }
            game.Move(worker, .1f);
            var copy = Load(rules, game.Save());
            foreach (var other in people.Skip(1)) copy._steps.Add(copy.State.Citizens[other.Id]);
            for (int i = 0; i < 80 && worker.Moving; i++)
            {
                Point before = worker.Position;
                game.Move(worker, .1f);
                copy.Move(copy.State.Citizens[worker.Id], .1f);
                if (before.DistanceTo(worker.Position) > rules.WalkingSpeed * .1f + .001f ||
                    people.Skip(1).Any(c => c.Position.DistanceTo(worker.Position) < .32f))
                    throw new InvalidOperationException("The detour exceeded normal speed or spacing.");
            }
            if (worker.Moving || worker.Position.DistanceTo(goal) > .01f || worker.Cargo != 5 ||
                worker.CargoKind != Resource.Stone || worker.Storehouse != worker.Home || game.Save() != copy.Save())
                throw new InvalidOperationException("The detour lost a load, stalled or changed on reload.");
        }

        internal static void VerifyCrowdedBend(Balance rules)
        {
            VerifyQueueExit(rules, false);
            VerifyQueueExit(rules, true);
            Console.WriteLine("Loaded detours verified manual orders, obstacle clearance, movement and exact reload.");
            var sim = New(rules, 42, world: new WorldSettings(LocalStores: true));
            var people = sim.State.Citizens.Values.Where(p => p.Nation == 0).Take(2).ToArray();
            var carrier = people[0];
            var waiting = people[1];
            var start = sim.State.Nations[0].Capital + new Point(0, 18);
            var end = start + new Point(0, 3);
            carrier.Position = start;
            carrier.CargoKind = Resource.Food;
            carrier.Cargo = 4;
            waiting.Position = start + new Point(.55f, 0);
            sim._steps.Add(waiting);
            sim.FollowRoute(carrier, end, [waiting.Position, end]);
            carrier.TrafficWait = 3;
            sim.Move(carrier, .1f);
            if (carrier.Waypoint != 1 || carrier.Position.Y <= start.Y || carrier.Position.X != start.X ||
                carrier.Position.DistanceTo(waiting.Position) < .45f || carrier.Cargo != 4 || carrier.Destination != end)
                throw new InvalidOperationException("A loaded worker must round a crowded bend without entering the queue.");

            var barrier = sim.TravelBarrier(0);
            var destination = start + new Point(12, 0);
            Point heading = new(1, 0);
            carrier.Position = start;
            sim.FollowRoute(carrier, destination, [destination]);
            carrier.WorkOrder = WorkerOrder.Hold;
            if (sim.LeaveQueue(carrier, heading, barrier) || carrier.Path.Count != 1)
                throw new InvalidOperationException("A traffic detour must preserve a player's manual route.");
            carrier.WorkOrder = WorkerOrder.Automatic;
            if (!sim.LeaveQueue(carrier, heading, barrier) || carrier.Position != start || carrier.Cargo != 4 ||
                carrier.Path.Count < 2 || carrier.Destination != destination || carrier.Path[^1] != destination)
                throw new InvalidOperationException("An automatic hauler needs an alternative route without moving, losing cargo or changing goals.");
            var queue = new Footprint(start + heading * 1.35f, new Point(.86f, .86f));
            Point at = start;
            foreach (var point in carrier.Path)
            {
                if (queue.Intersects(at, point) || !sim.Navigation.Clear(at, point, barrier))
                    throw new InvalidOperationException("The alternate route must clear the queue and real obstacles.");
                at = point;
            }
            if (sim.TravelRoute(start, destination, 0).Count != 1)
                throw new InvalidOperationException("A temporary queue must never poison the shared route cache.");
            // Reproduce a long delivery blocked immediately by a stationary
            // defender. The ordinary grid search can miss a narrow side lane.
            waiting.Unit = UnitKind.Infantry;
            sim.FollowRoute(carrier, destination, [destination]);
            if (!sim.WalkAroundCrowd(carrier, heading, barrier) || carrier.Position != start ||
                carrier.Path.Count < 3 || carrier.Destination != destination || carrier.Cargo != 4)
                throw new InvalidOperationException("Planning a short bypass must preserve cargo and position.");
            for (int i = 0; i < 100 && carrier.Moving; i++)
            {
                Point before = carrier.Position;
                sim.Move(carrier, .1f);
                if (carrier.Position.DistanceTo(waiting.Position) < .385f ||
                    !sim.Navigation.Clear(before, carrier.Position, barrier) ||
                    before.DistanceTo(carrier.Position) > rules.WalkingSpeed * .1f + .001f)
                    throw new InvalidOperationException("A bypass must respect walls, movement speed and guard spacing.");
            }
            if (carrier.Moving || carrier.Position.DistanceTo(destination) > .01f || carrier.Cargo != 4)
                throw new InvalidOperationException("A bypass must rejoin the original route.");
            // An overdue carrier can alternate between grid routes if their
            // first bends are blocked. Require a clear exit from the detour.
            var oldTick = sim.State.Tick;
            sim.State.Tick = (long)(rules.TickRate * rules.SecondsPerDay * CampaignDate.DaysPerYear);
            carrier.RestedDay = 1;
            carrier.Position = start;
            sim.FollowRoute(carrier, destination, Enumerable.Range(1, 8).Select(i => start + heading * (i * 1.5f)).ToList());
            carrier.TrafficWait = 10;
            if (!sim.LeaveQueue(carrier, heading, barrier) || carrier.Path.Count > 32 ||
                carrier.Path[^1] != destination || carrier.Position != start)
                throw new InvalidOperationException("Long-route detour failed to preserve the destination.");
            for (int i = 0; i < 100 && carrier.Moving; i++)
            {
                sim.Move(carrier, .1f);
                if (carrier.Position.DistanceTo(waiting.Position) < .385f)
                    throw new InvalidOperationException("A long-route bypass walked through another citizen.");
            }
            if (carrier.Moving || carrier.Position.DistanceTo(destination) > .01f || carrier.Cargo != 4)
                throw new InvalidOperationException("An overdue walker oscillated at the first occupied turn.");
            // The front of a queue can be too tightly packed to sidestep.
            // Divert incoming automatic walkers only when the queue is real.
            sim._steps.Clear();
            var ahead = start + heading * 5;
            carrier.Position = start;
            carrier.Activity = Activity.Hauling;
            sim.FollowRoute(carrier, destination, [destination]);
            var crowd = Enumerable.Range(0, 6).Select(i => new Citizen
            {
                Id = 1000 + i, Nation = carrier.Nation, RestedDay = 1, TrafficWait = 8,
                Path = [destination], Position = ahead + new Point(i % 3 - 1, i / 3 - .5f)
            }).ToArray();
            foreach (var other in crowd.Take(5)) sim._steps.Add(other);
            sim._steps.Add(new Citizen { Id = 1100, Nation = carrier.Nation, RestedDay = 1,
                TrafficWait = 8, Path = [destination], Position = ahead + new Point(256, 0) });
            if (sim._steps.Congested(carrier.Nation, ahead, sim.Day))
                throw new InvalidOperationException("A distant queue in a wrapped cell affected a local route.");
            sim._steps.Add(crowd[5]);
            crowd[5].TrafficWait = 0;
            sim.AvoidQueue(carrier);
            if (carrier.Path.Count != 1) throw new InvalidOperationException("Moving neighbours were counted as a queue.");
            crowd[5].TrafficWait = 8;
            carrier.WorkOrder = WorkerOrder.Hold;
            sim.AvoidQueue(carrier);
            if (carrier.Path.Count != 1) throw new InvalidOperationException("A manual route was diverted.");
            carrier.WorkOrder = WorkerOrder.Automatic;
            sim.AvoidQueue(carrier);
            if (carrier.Path.Count < 2 || carrier.Path[^1] != destination || carrier.Position != start ||
                carrier.Cargo != 4 || carrier.Destination != destination)
                throw new InvalidOperationException("A loaded walker failed to avoid a packed passage.");
            at = start;
            foreach (var bend in carrier.Path)
            {
                if (new Footprint(ahead, new Point(2, 2)).Intersects(at, bend) ||
                    !sim.Navigation.Clear(at, bend, barrier))
                    throw new InvalidOperationException("Advance diversion cut through the crowd or a building.");
                at = bend;
            }
            sim._steps.Clear();
            if (sim._steps.Congested(carrier.Nation, ahead, sim.Day))
                throw new InvalidOperationException("Queue data survived a traffic rebuild.");
            sim._steps.Add(waiting);
            sim.State.Tick = oldTick;

            carrier.Position = start;
            carrier.Storehouse = carrier.Home;
            carrier.Activity = Activity.Hauling;
            sim.FollowRoute(carrier, start + new Point(0, .65f), [waiting.Position, start + new Point(0, .65f)]);
            carrier.TrafficWait = 8;
            sim.Move(carrier, .1f);
            if (carrier.Moving || carrier.Position != start || carrier.Cargo != 4)
                throw new InvalidOperationException("A hauler within unloading reach must stop following stale bends.");
            // A freight detour cannot change the contract, settle a sale
            // early, take a second load or redirect a human player's order.
            var shipment = new FreightOrder { Loaded = true, TreatyId = 17, Origin = 9, Destination = 41, Material = Resource.Food };
            carrier.Freight = shipment;
            carrier.WorkOrder = WorkerOrder.Freight;
            carrier.CargoAlreadyCounted = true;
            carrier.Storehouse = 0;
            sim.FollowRoute(carrier, destination, [destination]);
            if (sim.LeaveQueue(carrier, heading, barrier))
                throw new InvalidOperationException("A manual freight order must retain its route.");
            var owner = sim.State.Nations[0];
            owner.Computer = true;
            double treasury = owner.Treasury;
            if (!sim.LeaveQueue(carrier, heading, barrier) || carrier.Path.Count < 2 ||
                carrier.Path[^1] != destination || carrier.Position != start || carrier.Freight != shipment ||
                shipment.TreatyId != 17 || shipment.Origin != 9 || shipment.Destination != 41 ||
                !shipment.Loaded || carrier.Cargo != 4 || owner.Treasury != treasury)
                throw new InvalidOperationException("AI freight may only change its approach to the contracted depot.");
            VerifyServiceLane(rules);
            VerifyServiceLane(rules, true);
            VerifyFactoryLane(rules);
            VerifyBarracksFreight(rules);
            VerifyObstructedTrip(rules);
            VerifyLongDetour(rules);
            VerifyCornerStride(rules);
            VerifyLateCommute(rules);
            VerifySharedEntrance(rules);
            Console.WriteLine("Opposing traffic, crowded doors, protected manual orders and loaded freight detours passed.");
        }

        private static void VerifySharedEntrance(Balance rules)
        {
            foreach (bool local in new[] { false, true })
            {
                var game = New(rules, 42, world: new WorldSettings(LocalStores: local));
                var hall = game.State.Buildings.Values.First(b => b.Nation == 0 && b.Kind == BuildingKind.TownHall);
                var entrance = game.BuildingEntrance(hall);
                // Replay the angle and assigned home slot from the day-24,601 queue.
                game.State.NextId = 105596;
                var start = entrance + new Point(4.28f, .34f);
                var walker = game.AddCitizen(0, start, 32);
                walker.Home = hall.Id;
                walker.Activity = Activity.GoingHome;
                walker.RestedDay = 1;
                game.State.Tick = (long)(rules.TickRate * rules.SecondsPerDay * 7);
                var slot = game.HomePosition(hall, walker.Id);
                game.FollowRoute(walker, slot, [slot]);
                walker.TrafficWait = 12;
                var barrier = game.TravelBarrier(0);
                Point heading = (slot - start) * (1 / slot.DistanceTo(start));
                bool Redirect() => game.LeaveQueue(walker, heading, barrier);
                if (Redirect()) throw new InvalidOperationException("A normal trip should keep the home slot.");
                game.State.Tick = (long)(rules.TickRate * rules.SecondsPerDay * 8);
                walker.TrafficWait = 7;
                if (Redirect()) throw new InvalidOperationException("A short wait should keep the home slot.");
                walker.TrafficWait = 8;
                walker.WorkOrder = WorkerOrder.Hold;
                if (Redirect()) throw new InvalidOperationException("Do not redirect a held civilian.");
                walker.WorkOrder = WorkerOrder.Automatic;
                walker.Cargo = 3;
                if (Redirect()) throw new InvalidOperationException("Finish the delivery before returning home.");
                walker.Cargo = 0;
                walker.RouteDeferredAt = 1;
                if (Redirect()) throw new InvalidOperationException("A queued route must keep its place.");
                walker.RouteDeferredAt = 0;
                if (game.LeaveQueue(walker, heading, barrier with { CrossesBuilding = (_, _) => true }) ||
                    walker.Destination != slot || !Redirect() || walker.Position != start ||
                    walker.Destination != entrance || walker.RestedDay != 1 || walker.Home != hall.Id)
                    throw new InvalidOperationException("A late walker must have a clear approach and walk the full distance.");
                var restored = Load(rules, game.Save());
                for (int i = 0; i < rules.TickRate * 6 && walker.RestedDay == 1; i++)
                {
                    game.Advance();
                    restored.Advance();
                }
                if (walker.RestedDay == 1 || walker.Position.DistanceTo(entrance) > 1.6f || game.Save() != restored.Save())
                    throw new InvalidOperationException("The resident failed to reach the shared entrance after reload.");
            }
            Console.WriteLine("Crowded home approach, protected orders, solid obstacles and arrival after reload passed.");
        }

        private static void VerifyLateCommute(Balance rules)
        {
            foreach (bool local in new[] { false, true })
            {
                var sim = New(rules, 42, world: new WorldSettings(LocalStores: local), allComputer: true);
                var person = sim.State.Citizens.Values.First(c => c.Nation == 0 && c.Home > 0);
                var home = sim.State.Buildings[person.Home];
                var door = sim.HomePosition(home, person.Id);
                var original = home.Position + new Point(0, 12);
                Point end = original + new Point(12, 0);
                Point heading = new(1, 0);
                person.Position = original;
                person.Workplace = home.Id;
                person.Activity = Activity.GoingToWork;
                person.RestedDay = 1;
                sim.State.Tick = (long)(rules.SecondsPerDay * rules.TickRate * 10);
                sim.FollowRoute(person, end, [end]);
                person.TrafficWait = 40;
                var obstacle = sim.TravelBarrier(0);
                person.WorkOrder = WorkerOrder.Hold;
                if (sim.LeaveQueue(person, heading, obstacle)) throw new InvalidOperationException("A held worker was rerouted.");
                person.WorkOrder = WorkerOrder.Automatic;
                var oncoming = sim.State.Citizens.Values.First(p => p.Nation == 0 && p.Id != person.Id);
                oncoming.Position = original + new Point(.55f, 0);
                sim._steps.Add(oncoming);
                var turn = original + new Point(0, 4);
                sim.FollowRoute(person, turn, [original + new Point(4, 0), turn]);
                person.TrafficWait = 3;
                sim.Move(person, .1f);
                if (person.Waypoint != 1 || person.Position.X != original.X || person.Position.Y <= original.Y ||
                    person.Position.DistanceTo(oncoming.Position) < .45f || person.Destination != turn)
                    throw new InvalidOperationException("A late traveller should take the clear leg beyond a blocked bend.");
                person.Position = original;
                sim.FollowRoute(person, end, [end]);
                person.TrafficWait = 40;
                person.Cargo = 4;
                person.CargoKind = Resource.Food;
                if (!sim.LeaveQueue(person, heading, obstacle) || person.Destination != end ||
                    person.Position != original || person.Cargo != 4)
                    throw new InvalidOperationException("The detour must preserve the load and real destination.");
                person.Cargo = 0;
                sim.FollowRoute(person, end, [end]);
                person.TrafficWait = 40;
                if (!sim.LeaveQueue(person, heading, obstacle) || person.Activity != Activity.GoingHome ||
                    person.Position != original || person.RestedDay != 1 || person.Destination != door || person.Workplace != home.Id)
                    throw new InvalidOperationException("An overdue commuter must walk home before resting and keep the job.");
                var saved = sim.Save();
                var mirror = Load(rules, saved);
                for (int i = 0; i < rules.TickRate * 12; i++)
                {
                    sim.Advance();
                    mirror.Advance();
                }
                if (person.RestedDay <= 1 || sim.Save() != mirror.Save())
                    throw new InvalidOperationException("Rest after a crowded commute failed across a reload.");
            }
            Console.WriteLine("Blocked commuters, protected cargo and walking home across both storage modes passed.");
        }

        private static void VerifyCornerStride(Balance rules)
        {
            // The day-24,361 marketplace corner cleared the whole leg,
            // but not its first 44 cm after rounding at world coordinates.
            var game = New(rules, 2412, world: new WorldSettings(MapSize.Huge, 20, Diplomacy: true));
            var walker = game.State.Citizens.Values.First(p => p.Nation == 12);
            var market = game.AddBuilding(12, BuildingKind.Marketplace, new Point(-286.8785f, -52.089954f), 1);
            Point start = new(-284.82443f, -50.77416f), bend = new(-280.69305f, -52.128723f);
            walker.Position = start;
            game.FollowRoute(walker, bend, [bend]);
            var obstacles = game.TravelBarrier(12);
            if (!game.Navigation.Clear(start, bend, obstacles) || game.BuildingFootprint(market.Kind, market.Position) is not Footprint area)
                throw new InvalidOperationException("Missing the market corner in the stride fixture.");
            for (int i = 0; i < 24 && walker.Moving; i++)
            {
                Point from = walker.Position;
                game.Move(walker, .1f);
                if (area.Intersects(from, walker.Position) || from.DistanceTo(walker.Position) > rules.WalkingSpeed * .1f + .001f)
                    throw new InvalidOperationException("A stride crossed a facade or exceeded its movement budget.");
            }
            if (walker.Moving || walker.Position.DistanceTo(bend) > .001f)
                throw new InvalidOperationException("The same corner caused a repeated replan.");
        }

        private static void VerifyLongDetour(Balance rules)
        {
            var game = New(rules, 42);
            var person = game.State.Citizens.Values.First();
            var start = game.State.Nations[0].Capital + new Point(0, 12);
            var direction = new Point(1, 0);
            var barrier = game.TravelBarrier(0);
            person.Position = start;
            foreach (int remaining in new[] { 9, 10, 15 })
            {
                var path = Enumerable.Range(-1, remaining + 2).Select(i => start + direction * i).ToArray();
                game.FollowRoute(person, path[^1], [..path]);
                person.Waypoint = 2;
                game.BypassTraffic(person, direction, barrier);
                if (remaining == 9)
                {
                    if (person.Waypoint != 0 || person.Path.Count != 11 || !person.Path.Skip(2).SequenceEqual(path.Skip(2)))
                        throw new InvalidOperationException("A short detour must retain all remaining bends.");
                }
                else if (person.Waypoint != 2 || !person.Path.SequenceEqual(path))
                    throw new InvalidOperationException("Declining a detour silently skipped bends on a long route.");
            }
        }

        private static void VerifyObstructedTrip(Balance rules)
        {
            var game = New(rules, 42, world: new WorldSettings(LocalStores: true), allComputer: true);
            var hall = game.State.Buildings.Values.First();
            var worker = game.State.Citizens.Values.First(c => c.Nation == hall.Nation);
            var blocker = game.State.Citizens.Values.First(c => c.Nation == hall.Nation && c != worker);
            Point from = hall.Position + new Point(0, 12);
            Point beyond = hall.Position - new Point(0, 10);
            worker.Position = from;
            worker.Activity = Activity.GoingHome;
            worker.RestedDay = 1;
            game.State.Tick = 64L * rules.TickRate * 4 - worker.Id;
            game.FollowRoute(worker, beyond, [beyond]);
            worker.TrafficWait = 31;
            blocker.Position = from - new Point(0, .5f);
            game._steps.Add(blocker);
            game.Move(worker, game.Step);
            if (worker.RouteRoadRevision == game.State.RoadRevision || worker.Position != from ||
                worker.Destination != beyond || worker.RestedDay != 1)
                throw new InvalidOperationException("The crowd hid a building on the rest of the leg.");
            var replay = Load(rules, game.Save());
            game.Advance();
            replay.Advance();
            if (game.Save() != replay.Save() || worker.RouteRoadRevision != game.State.RoadRevision ||
                !worker.Moving || worker.Position.DistanceTo(from) > rules.WalkingSpeed * game.Step + .001f)
                throw new InvalidOperationException("A hidden obstruction must use normal replan admission after reload.");

            var site = game.AddBuilding(0, BuildingKind.House, hall.Position + new Point(8, 9), 0);
            var door = game.Entrance(hall, worker.Id);
            worker.Position = from;
            worker.Workplace = site.Id;
            worker.Activity = Activity.Hauling;
            worker.Supply = new SupplyAssignment { Source = hall.Id, Site = site.Id, Material = Resource.Stone, Quantity = 5 };
            game.FollowRoute(worker, door, [door]);
            worker.TrafficWait = 35;
            float stock = game.LocalStock(hall, Resource.Stone);
            Point heading = (door - from) * (1 / door.DistanceTo(from));
            var barrier = game.TravelBarrier(0);
            worker.WorkOrder = WorkerOrder.Build;
            if (game.LeaveQueue(worker, heading, barrier))
                throw new InvalidOperationException("Manual construction must keep its route.");
            worker.WorkOrder = WorkerOrder.Automatic;
            if (!game.LeaveQueue(worker, heading, barrier) || worker.Path.Count < 2 ||
                worker.Path[^1] != door || worker.Position != from || worker.Cargo != 0 ||
                worker.Supply is not { Collected: false, Quantity: 5 } || worker.Supply.Site != site.Id ||
                worker.Supply.Source != hall.Id || game.LocalStock(hall, Resource.Stone) != stock)
                throw new InvalidOperationException("An alternate approach must preserve the entire stone reservation.");
            worker.Position = door;
            worker.Path.Clear();
            game.BringSupplies(worker, site);
            if (!worker.Supply.Collected || worker.Cargo != 5 || game.LocalStock(hall, Resource.Stone) != stock - 5)
                throw new InvalidOperationException("Collect reserved stone once at the source.");
        }

        private static void VerifyBarracksFreight(Balance rules)
        {
            var sim = New(rules, 42, world: new WorldSettings(LocalStores: true), allComputer: true);
            var nation = sim.State.Nations[0];
            var yard = sim.AddBuilding(0, BuildingKind.Barracks, nation.Capital + new Point(10, 0), 1);
            var people = sim.State.Citizens.Values.Where(c => c.Nation == 0).Take(2).ToArray();
            var carrier = people[0];
            var guard = people[1];
            sim.State.Tick = rules.TickRate * 16L * 12;
            guard.Unit = UnitKind.Infantry;
            guard.Order = Order.Move;
            guard.Activity = Activity.Guarding;
            guard.OrderPoint = guard.Position = sim.BuildingEntrance(yard) + new Point(0, 1);
            carrier.Position = guard.Position + new Point(.5f, 0);
            carrier.WorkOrder = WorkerOrder.Freight;
            carrier.Cargo = 2;
            carrier.CargoKind = Resource.Textiles;
            carrier.Activity = Activity.Hauling;
            carrier.TrafficWait = 12;
            var load = carrier.Freight = new FreightOrder { Material = carrier.CargoKind, Loaded = true,
                LoadedDay = sim.Day - 7, RetailDelivery = true };
            void Review() => sim.OpenServiceLane(nation, [yard], people);
            Review();
            load.LoadedDay--;
            guard.ManualMilitaryOrder = true;
            Review();
            guard.ManualMilitaryOrder = false;
            guard.Company = 1;
            Review();
            guard.Company = 0;
            nation.Raid = new CoastalRaid { Troops = [guard.Id] };
            Review();
            nation.Raid = null;
            if (guard.Moving) throw new InvalidOperationException("A fresh load or an assigned guard must keep the post.");
            Review();
            if (!guard.Moving || carrier.Cargo != 2 || carrier.Freight != load || load.Delivered != 0)
                throw new InvalidOperationException("An overdue shipment can ask one unassigned AI guard to step aside.");
        }

        private static void VerifyFactoryLane(Balance rules)
        {
            var sim = New(rules, 42, world: new WorldSettings(LocalStores: true), allComputer: true);
            var nation = sim.State.Nations[0];
            var mill = sim.AddBuilding(0, BuildingKind.TextileMill, nation.Capital + new Point(12, 0), 1);
            var kiln = sim.AddBuilding(0, BuildingKind.CharcoalKiln, nation.Capital + new Point(-12, 0), 1);
            var people = sim.State.Citizens.Values.Where(c => c.Nation == 0).Take(2).ToArray();
            var carrier = people[0];
            var guard = people[1];
            sim.State.Tick = rules.TickRate * 16L * 12;
            guard.Unit = UnitKind.Infantry;
            guard.Activity = Activity.Guarding;
            guard.OrderPoint = guard.Position = sim.BuildingEntrance(mill) + new Point(0, 1);
            carrier.WorkOrder = WorkerOrder.Freight;
            carrier.Position = guard.Position + new Point(.5f, 0);
            carrier.Home = carrier.RestedDay = 0;
            carrier.TrafficWait = 9;
            var trip = carrier.Freight = new FreightOrder { Origin = kiln.Id, Destination = mill.Id, Material = Resource.Fuel };
            kiln.Inventory = new float[Nation.ResourceCount];
            kiln.Inventory[(int)Resource.Fuel] = nation.Stock[(int)Resource.Fuel] = 8;
            sim.LoadFreight(carrier, trip, kiln, 8);
            void Review() => sim.OpenServiceLane(nation, [mill, kiln], people);
            Review();
            trip.LoadedDay -= 4;
            trip.TreatyId = 1;
            Review();
            trip.TreatyId = 0;
            guard.ManualMilitaryOrder = true;
            Review();
            if (guard.Moving) throw new InvalidOperationException("Fresh cargo, treaty traffic or a manual guard changed the post.");
            guard.ManualMilitaryOrder = false;
            Review();
            if (!guard.Moving || carrier.Cargo != 8 || trip.Delivered != 0 || !trip.Loaded ||
                sim.LocalStock(mill, Resource.Fuel) != 0 || sim.LocalStock(kiln, Resource.Fuel) != 0)
                throw new InvalidOperationException("Move only the workshop guard. Freight must stay with the carrier.");
            carrier.Position = sim.Entrance(mill, carrier.Id);
            sim.CarryFreight(carrier, trip);
            if (carrier.Cargo != 0 || trip.Delivered != 8 || trip.LoadedDay != 0 || sim.LocalStock(mill, Resource.Fuel) != 8)
                throw new InvalidOperationException("Unload only on arrival and reset the trip date.");
        }

        private static void VerifyServiceLane(Balance rules, bool farm = false)
        {
            // In the dense day-529 campaign an uncounted stone load was
            // weaving between five idle defenders at a town hall for weeks.
            var sim = New(rules, 42, world: new WorldSettings(LocalStores: true, Diplomacy: true), allComputer: true);
            var nation = sim.State.Nations[0];
            var hall = sim.State.Buildings.Values.Single(b => b.Nation == 0 && b.Kind == BuildingKind.TownHall);
            if (farm) hall = sim.AddBuilding(0, BuildingKind.Farmhouse, hall.Position + new Point(10, 0), 1);
            var people = sim.State.Citizens.Values.Where(c => c.Nation == 0).ToArray();
            var carrier = people[0];
            var door = sim.BuildingEntrance(hall);
            sim.State.Tick = rules.TickRate * 16L * 12;
            carrier.CargoKind = farm ? Resource.Food : Resource.Stone;
            carrier.Cargo = 2.7f;
            carrier.Storehouse = hall.Id;
            carrier.Position = door;
            carrier.Activity = Activity.Hauling;
            carrier.TrafficWait = 4;
            carrier.RestedDay = 1;
            foreach (var guard in people.Skip(1))
            {
                guard.Position = door + new Point(.5f * (guard.Id - carrier.Id), 0);
                guard.Unit = UnitKind.Infantry;
                guard.Activity = Activity.Guarding;
                guard.Order = Order.Move;
                guard.OrderPoint = guard.Position;
            }
            people[1].ManualMilitaryOrder = true;
            people[2].Company = 1;
            people[3].ReturningToSafety = true;
            void Open() => sim.OpenServiceLane(nation, [hall], people);
            carrier.NextAction = sim.Time;
            Open();
            carrier.NextAction = 0;
            carrier.WorkOrder = WorkerOrder.Gather;
            Open();
            carrier.WorkOrder = WorkerOrder.Automatic;
            nation.Computer = false;
            Open();
            if (people.Any(c => c.Moving)) throw new InvalidOperationException("A brief wait or player order displaced a guard.");
            nation.Computer = true;
            Open();
            if (!people[4].Moving || people.Take(4).Any(c => c.Moving) || people[4].Position.DistanceTo(door) > 3 ||
                people[4].Destination.DistanceTo(door) < 4 || carrier.Cargo != 2.7f || carrier.Storehouse != hall.Id)
                throw new InvalidOperationException("Only one free AI guard should leave a congested depot by its own route.");
            if (farm) return;
            var guardAtEdge = people[4];
            guardAtEdge.Path.Clear();
            guardAtEdge.Activity = Activity.Guarding;
            carrier.Position = door + new Point(-2.53f, 1.63f);
            guardAtEdge.Position = carrier.Position + new Point(.04f, .47f);
            Open();
            if (!guardAtEdge.Moving || carrier.Cargo != 2.7f || carrier.Storehouse != hall.Id)
                throw new InvalidOperationException("The end of the receiving platform must stay accessible.");

            guardAtEdge.Path.Clear();
            guardAtEdge.Activity = Activity.Guarding;
            carrier.Unit = UnitKind.Scout;
            carrier.Activity = Activity.Marching;
            carrier.Cargo = 0;
            carrier.ReturningToSafety = true;
            carrier.Path = [door];
            carrier.OrderPoint = carrier.Destination = door;
            guardAtEdge.Rations = sim.RationCapacity;
            Open();
            if (guardAtEdge.Moving) throw new InvalidOperationException("Moved a sentry before a meal was missed.");
            carrier.ShortMeals = 1;
            guardAtEdge.Reserved = true;
            Open();
            guardAtEdge.Reserved = false;
            guardAtEdge.Rations = 0;
            Open();
            guardAtEdge.Rations = sim.RationCapacity;
            float food = sim.LocalStock(hall, Resource.Food);
            hall.Inventory![(int)Resource.Food] = 0;
            Open();
            if (guardAtEdge.Moving) throw new InvalidOperationException("Ignored reservations, hunger or an empty store.");
            hall.Inventory[(int)Resource.Food] = food;
            Open();
            if (!guardAtEdge.Moving || people.Skip(1).Take(3).Any(c => c.Moving) ||
                carrier.Rations != 0 || carrier.OrderPoint != door || sim.LocalStock(hall, Resource.Food) != food)
                throw new InvalidOperationException("A blocked ration pickup should move just one available defender.");
        }

        internal static void VerifyMealDistribution(Balance rules)
        {
            var game = New(rules, 42, world: new WorldSettings(LocalStores: true));
            var nation = game.State.Nations[0];
            var hall = game.State.Buildings.Values.First();
            var people = game.State.Citizens.Values.Where(p => p.Nation == 0).ToArray();
            if (!game.Place(0, BuildingKind.House, nation.Capital + new Point(-13, 0), out string reason))
                throw new InvalidOperationException(reason);
            var cottage = game.State.Buildings.Values.Last();
            cottage.Progress = 1;
            game.State.RoadRevision++;
            people[^1].Home = cottage.Id;
            people[0].Supply = new SupplyAssignment { Source = hall.Id, Material = Resource.Food, Quantity = 1 };
            int food = (int)Resource.Food;
            float available = rules.Meal * people.Length * .6f;
            nation.Stock[food] = hall.Inventory![food] = 1 + available;
            var shares = game.ServeLocalMeals(nation, people, rules.Meal);
            if (shares.Count != 2 || shares.Values.Any(portion => Math.Abs(portion - .6f) > .001f) ||
                Math.Abs(nation.Stock[food] - 1) > .001f || Math.Abs(hall.Inventory[food] - 1) > .001f)
                throw new InvalidOperationException("Equal portions must respect construction reservations and actual stock.");
            nation.Stock[food] = hall.Inventory[food] = 1 + available;
            cottage.Position = game.State.Nations[1].Capital;
            game.State.RoadRevision++;
            var separated = game.ServeLocalMeals(nation, people, rules.Meal);
            if (separated[cottage.Id] != 0 || separated[hall.Id] <= .6f || Math.Abs(hall.Inventory[food] - 1) > .001f)
                throw new InvalidOperationException("Redistribute leftovers without feeding across an inaccessible route.");
            Console.WriteLine("Shared shortage, reserved stock and disconnected households passed.");
            VerifySharedDepot(rules);
            VerifyMealChain(rules);
            VerifyCourtyardMeals(rules);
        }

        private static void VerifyMealChain(Balance rules)
        {
            var game = New(rules, 42, world: new WorldSettings(LocalStores: true));
            var hall = game.State.Buildings.Values.First(b => b.Nation == 0);
            var edge = game.AddBuilding(0, BuildingKind.House, hall.Position + new Point(-20, 0), 1);
            var middle = game.AddBuilding(0, BuildingKind.Warehouse, hall.Position + new Point(28, 0), 1);
            var east = game.AddBuilding(0, BuildingKind.House, hall.Position + new Point(41, 0), 1);
            var far = game.AddBuilding(0, BuildingKind.Warehouse, hall.Position + new Point(62, 0), 1);
            // A remote store keeps the national share at 100%, even when
            // only a fraction is physically available on this route.
            var remote = game.AddBuilding(0, BuildingKind.Farmhouse, game.State.Nations[1].Capital, 1);
            var people = game.State.Citizens.Values.Where(p => p.Nation == 0).ToArray();
            // The hall uses its own stock, east uses the middle warehouse,
            // then the western household can only reach the empty hall.
            people[2].Home = people[3].Home = east.Id;
            people[4].Home = edge.Id;
            const int food = (int)Resource.Food;
            middle.Inventory = new float[Nation.ResourceCount];
            far.Inventory = new float[Nation.ResourceCount];
            remote.Inventory = new float[Nation.ResourceCount];
            remote.Inventory[food] = 10;
            people[0].Supply = new SupplyAssignment { Source = far.Id, Material = Resource.Food, Quantity = 1 };
            game.RefreshAssignments();
            foreach (float portion in new[] { 0f, .5f, 1f })
            {
                hall.Inventory![food] = middle.Inventory[food] = rules.Meal * 2;
                far.Inventory[food] = 1 + portion * rules.Meal;
                game.State.Nations[0].Stock[food] = rules.Meal * 4 + far.Inventory[food] + remote.Inventory[food];
                var a = game;
                var b = Load(rules, game.Save());
                foreach (var sim in new[] { a, b })
                {
                    var residents = people.Select(p => sim.State.Citizens[p.Id]).ToArray();
                    var nation = sim.State.Nations[0];
                    var shares = sim.ServeLocalMeals(nation, residents, rules.Meal);
                    if (Math.Abs(shares[edge.Id] - portion) > .001f ||
                        Math.Abs(shares[hall.Id] - 1) > .001f || Math.Abs(shares[east.Id] - 1) > .001f ||
                        Math.Abs(nation.Amount(Resource.Food) - 11) > .001f ||
                        Math.Abs(sim.State.Buildings[far.Id].Inventory![food] - 1) > .001f ||
                        sim.State.Buildings[remote.Id].Inventory![food] != 10)
                        throw new InvalidOperationException($"Chain supplied {shares[edge.Id]} of {portion}, " +
                            $"others {shares[hall.Id]} and {shares[east.Id]}, stock {nation.Amount(Resource.Food)}.");
                }
                if (a.Save() != b.Save()) throw new InvalidOperationException("Shared meal chain diverged on reload.");
            }
            Console.WriteLine("Three meal catchments shared reachable stock and protected reservations across reload.");
        }

        private static void VerifySharedDepot(Balance rules)
        {
            var game = New(rules, 42, world: new WorldSettings(LocalStores: true));
            var hall = game.State.Buildings.Values.First(b => b.Nation == 0);
            var outer = game.AddBuilding(0, BuildingKind.House, hall.Position + new Point(-20, 0), 1);
            var store = game.AddBuilding(0, BuildingKind.Warehouse, hall.Position + new Point(20, 0), 1);
            var people = game.State.Citizens.Values.Where(p => p.Nation == 0).ToArray();
            people[^1].Home = outer.Id;
            int food = (int)Resource.Food;
            float central = rules.Meal * (people.Length - 1);
            hall.Inventory![food] = central;
            store.Inventory = new float[Nation.ResourceCount];
            store.Inventory[food] = 1 + rules.Meal;
            game.State.Nations[0].Stock[food] = central + store.Inventory[food];
            var replay = Load(rules, game.Save());
            foreach (var run in new[] { game, replay })
            {
                var residents = run.State.Citizens.Values.Where(p => p.Nation == 0).ToArray();
                residents[0].Supply = new SupplyAssignment { Material = Resource.Food, Source = store.Id, Quantity = 1 };
                var nation = run.State.Nations[0];
                var shares = run.ServeLocalMeals(nation, residents, rules.Meal);
                if (shares.Count != 2 || shares.Values.Any(portion => Math.Abs(portion - 1) > .001f) ||
                    Math.Abs(nation.Stock[food] - 1) > .001f ||
                    Math.Abs(run.State.Buildings[store.Id].Inventory![food] - 1) > .001f ||
                    run.State.Buildings[hall.Id].Inventory![food] > .001f)
                    throw new InvalidOperationException("Share the central depot without taking reserved food or debiting a meal twice.");
            }
            if (game.Save() != replay.Save()) throw new InvalidOperationException("Meal exchange changed across a reload.");
            Console.WriteLine("Two overlapping food catchments shared the only accessible depot and preserved reserved stock.");
        }

        private static void VerifyCourtyardMeals(Balance rules)
        {
            // Silver Sound, day 61 of the five-nation local-store run. The town
            // hall and neighbouring houses leave a passage between grid samples.
            var game = New(rules, 42, world: new WorldSettings(MapSize.Standard, 5, true, true, true, false), allComputer: true);
            int nation = 3;
            var hall = game.State.Buildings.Values.First(b => b.Nation == nation && b.Kind == BuildingKind.TownHall);
            game.AddBuilding(nation, BuildingKind.House, new Point(16.81843f, 98.679504f), 1);
            game.AddBuilding(nation, BuildingKind.Barracks, new Point(11.419525f, 93.89112f), 1);
            var home = game.AddBuilding(nation, BuildingKind.House, new Point(18.035381f, 90.881256f), 1);
            game.State.RoadRevision++;
            var residents = game.State.Citizens.Values.Where(c => c.Nation == nation).ToArray();
            foreach (var person in residents) person.Home = home.Id;
            Point door = game.BuildingEntrance(home), store = game.BuildingEntrance(hall);
            var barrier = game.TravelBarrier(nation);
            if (game.Navigation.Clear(door, store, barrier))
                throw new InvalidOperationException("The household cannot walk straight through the hall.");
            foreach (var (a, b) in new[] { (door, store), (store, door) })
            {
                game.ReuseRoutes = false;
                bool open = game.CourtyardAccess(a, b, barrier);
                game.ReuseRoutes = true;
                if (!open || !game.CourtyardAccess(a, b, barrier) || !game.CourtyardAccess(a, b, barrier))
                    throw new InvalidOperationException("Cached courtyard price changed the walk.");
                // With identical endpoints a closed gate and an uncacheable
                // flood must still run their own collision tests.
                foreach (var pass in new ulong?[] { barrier.Passage ^ 1UL, null })
                {
                    var wall = barrier with { Passage = pass, CrossesBuilding = (_, _) => true };
                    if (game.CourtyardAccess(a, b, wall) || !game.CourtyardAccess(a, b, barrier))
                        throw new InvalidOperationException("Courtyard price escaped its gate or weather context.");
                }
                var route = game.TravelRoute(a, b, nation);
                if (route.Count < 2 || route[^1] != b || game.TravelCost(a, route) > LocalReach)
                    throw new InvalidOperationException("Household and store need a walkable two-way route.");
                Point previous = a;
                foreach (var turn in route)
                {
                    if (!game.Navigation.Clear(previous, turn, barrier))
                        throw new InvalidOperationException("A household route crossed a building.");
                    previous = turn;
                }
            }
            var replay = Load(rules, game.Save());
            foreach (var branch in new[] { game, replay })
            {
                var group = branch.State.Citizens.Values.Where(c => c.Nation == nation).ToArray();
                var country = branch.State.Nations[nation];
                float before = branch.LocalStock(branch.State.Buildings[hall.Id], Resource.Food);
                var meals = branch.ServeLocalMeals(country, group, rules.Meal);
                float spent = before - branch.LocalStock(branch.State.Buildings[hall.Id], Resource.Food);
                if (meals[home.Id] < .999f || Math.Abs(spent - rules.Meal * group.Length) > .001f)
                    throw new InvalidOperationException("Each resident must consume one real meal from the hall.");
            }
            if (game.Save() != replay.Save()) throw new InvalidOperationException("Courtyard meals diverged after loading.");
            Console.WriteLine("Silver Sound courtyard, meal debit, two-way access and reload passed.");
        }
    }
}
