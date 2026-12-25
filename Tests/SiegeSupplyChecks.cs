namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifySiegeSupply(Balance rules)
    {
        static void Check(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException(message);
        }

        var sim = New(rules, 42, world: new WorldSettings(LocalStores: true, Diplomacy: true, HostileStart: false));
        foreach (var nation in sim.State.Nations) nation.Computer = false;
        var home = sim.State.Buildings.Values.First(b => b.Nation == 0 && b.Kind == BuildingKind.TownHall);
        home.Inventory![(int)Resource.Food] += 100;
        sim.State.Nations[0].Stock[(int)Resource.Food] += 100;
        var town = sim.State.Settlements.Values.Single(t => t.Nation == 1 && t.Capital);
        var people = sim.State.Citizens.Values.Where(c => c.Nation == 0).ToArray();
        var guards = people.Take(3).ToArray();
        for (int i = 0; i < guards.Length; i++)
        {
            var g = guards[i];
            g.Unit = UnitKind.Infantry;
            g.Rations = sim.RationCapacity;
            g.Stance = SoldierStance.Passive;
            g.Activity = Activity.Guarding;
            g.Order = Order.Hold;
            g.Position = g.OrderPoint = town.Center + new Point((i - 1) * 1.5f, 9);
        }
        var force = sim.FormCompany(0, guards.Select(s => s.Id), "Siege train")!;
        force.PreferredFoodDepot = home.Id;
        force.CivilianFoodReserve = 12;
        force.CarrierLimit = 2;
        sim.SetAutomaticSupply(force, true);
        Check(sim.DeclareWar(0, 1, "Siege supply check") is null, "Unable to declare war.");
        sim.RefreshPeople();
        Check(sim.BuildingEntrance(home).DistanceTo(guards[0].Position) > 150, "The test needs a long supply line.");
        var screened = Load(rules, sim.Save());
        var target = screened.State.Settlements[town.Id];
        var wall = screened.AddBuilding(1, BuildingKind.Wall, target.Center + new Point(0, 4.5f), 1);
        screened.State.RoadRevision++;
        while (screened.Day < 5) screened.Advance();
        Check(screened.InspectSiege(0, target) is { Screened: 3, Days: 0, Ready: 0 } &&
            screened.Occupant(target) is null && screened.SurrenderTerms(0, target.Id) is null,
            "A wall between the troops and town centre cannot count toward control.");
        screened.State.Buildings.Remove(wall.Id);
        screened.State.RoadRevision++;
        while (screened.Day < 8) screened.Advance();
        Check(screened.Occupant(target) == 0 && screened.InspectSiege(0, target) is { Days: 3 },
            "Opening the approach must start three fresh daily reviews.");

        var reserveTest = Load(rules, sim.Save());
        var depot = reserveTest.State.Buildings[home.Id];
        var limited = reserveTest.State.Companies[force.Id];
        limited.CivilianFoodReserve = reserveTest.LocalStock(depot, Resource.Food) - 1;
        // A load can be smaller than a meal for each member. The reserve must
        // remain untouched and a second pickup cannot duplicate the first.
        foreach (var g in guards) reserveTest.State.Citizens[g.Id].Rations = 0;
        foreach (var worker in people.Skip(3))
        {
            var courier = reserveTest.State.Citizens[worker.Id];
            courier.Position = reserveTest.Entrance(depot, courier.Id);
            Check(reserveTest.AssignCompanySupply(0, [courier.Id], depot.Id, limited.Id, true) == 1,
                "The reserve test needs an automatic carrier.");
            reserveTest.CarryRations(courier, courier.Resupply!);
        }
        Check(reserveTest.LocalStock(depot, Resource.Food) == limited.CivilianFoodReserve &&
            people.Skip(3).Sum(c => reserveTest.State.Citizens[c.Id].Cargo) == 1, "The reserve was double-spent.");
        var first = reserveTest.State.Citizens[people[3].Id];
        first.Position = guards[1].Position + new Point(0, 1);
        reserveTest.CarryRations(first, first.Resupply!);
        var distribution = guards.Select(g => reserveTest.State.Citizens[g.Id].Rations).ToArray();
        Check(distribution.Max() <= rules.Meal && distribution.Sum() == 1 && first.Cargo == 0,
            "A partial load should serve the next meal before filling anyone's pack.");

        Simulation? reloaded = null;
        int deliveries = 0;
        while (sim.Day < 25)
        {
            sim.Advance();
            reloaded?.Advance();
            if (force.LastRationDelivery == sim.Tick) deliveries++;
            if (reloaded is null && people.Count(p => p.Resupply is not null && p.Cargo > 0) == 2)
            {
                float underway = people.Sum(p => p.Cargo);
                Check(underway <= guards.Length * sim.RationCapacity + .001f &&
                    underway > guards.Length * rules.Meal, "Account for meals en route without duplicate orders.");
                reloaded = Load(rules, sim.Save());
                var paused = Load(rules, sim.Save());
                paused.SetAdministrationPause(0, true);
                Check(people.All(p => paused.State.Citizens[p.Id].Resupply is null) &&
                    people.Sum(p => paused.State.Citizens[p.Id].Cargo) == underway, "Pausing lost a shipment.");
            }
            if (sim.Tick % (rules.TickRate * rules.SecondsPerDay) != 0) continue;
            if (sim.Day == 6)
            {
                var siege = Load(rules, sim.Save());
                Check(siege.Occupant(siege.State.Settlements[town.Id]) == 0 &&
                    siege.DemandSurrender(0, town.Id) is null, "A supplied army can demand surrender during the siege.");
                var offer = siege.State.DiplomaticOffers.Values.Single(o => o.SettlementTerms is { Surrender: true });
                Check(siege.SurrenderCooldown(0, siege.State.Settlements[town.Id]) == 8,
                    "A pending demand must display the same cooldown enforced at submission.");
                var signing = Load(rules, siege.Save());
                Check(signing.AnswerTreaty(1, offer.Id, true) is null && !signing.MayFight(0, 1) &&
                    signing.State.Settlements[town.Id].Nation == 1 && signing.State.Settlements[town.Id].OccupationDays == 0,
                    "Signing the live demand should lift the siege without transferring the capital.");

                var site = siege.State.Settlements[town.Id];
                var guard = siege.State.Citizens[guards[0].Id];
                guard.Rations = 0;
                siege.ReviewOccupations();
                Check(siege.Occupant(site) == 0 && siege.InspectSiege(0, site) is { NeedFood: 1 } &&
                    siege.AnswerTreaty(1, offer.Id, true) is not null, "An empty pack prevents capitulation, even just after eating.");
                guard.ShortMeals = 1;
                siege.ReviewOccupations();
                siege.ReviewTreaties();
                Check(siege.Occupant(site) is null && offer.Status == OfferState.Expired && siege.MayFight(0, 1),
                    "An actual missed meal breaks marginal control and invalidates pending demands.");

                var automated = Load(rules, sim.Save());
                var army = automated.State.Citizens[guards[0].Id];
                var occupied = automated.State.Settlements[town.Id];
                automated.State.Nations[0].Computer = true;
                army.Rations = 0;
                automated.ReviewOccupations();
                Check(!automated.State.DiplomaticOffers.Values.Any(o => o.SettlementTerms is { Surrender: true }),
                    "An AI army with an empty pack cannot demand terms.");
                army.Rations = rules.Meal;
                automated.ReviewOccupations();
                automated.ReviewOccupations();
                Check(automated.State.DiplomaticOffers.Values.Count(o => o.SettlementTerms is { Surrender: true }) == 1,
                    "AI must reconsider after resupply without issuing duplicate demands.");
                army.Health = 1;
                Check(automated.InspectSiege(0, occupied) is { Wounded: 1, Ready: 2 } &&
                    automated.SurrenderTerms(0, town.Id) is null, "A badly wounded guard cannot force surrender.");

                var relieved = Load(rules, sim.Save());
                var baseTown = relieved.State.Settlements[town.Id];
                var relief = relieved.State.Citizens.Values.Where(p => p.Nation == 1).Take(2).ToArray();
                foreach (var soldier in relief) { soldier.Unit = UnitKind.Infantry; soldier.Position = baseTown.Center; }
                relieved.ReviewOccupations();
                Check(relieved.Occupant(baseTown) is null && relieved.SurrenderTerms(0, town.Id) is null &&
                    relieved.State.History.Count(e => e.Subject == town.Id && e.Cause == "Occupation ended") == 1,
                    "A relief force must break the two-soldier advantage exactly once.");
            }
            Check(guards.All(g => g.Unit == UnitKind.Infantry && g.ShortMeals == 0 && g.Hunger < 1),
                $"A guard missed a meal on day {sim.Day}.");
            Check(sim.LocalStock(home, Resource.Food) >= force.CivilianFoodReserve && force.EstimatedCarriers >= 2,
                "A long round trip must allow time for the next delivery and respect reserves.");
        }
        Check(sim.Occupant(town) == 0 && sim.State.History.Count(e => e.Subject == town.Id &&
            e.Cause == "Siege began") == 1, "A fed garrison must hold the town continuously.");
        Check(reloaded is not null && reloaded.Save() == sim.Save() && deliveries >= 8,
            "Long-distance supply diverged after a loaded convoy was restored.");
        Console.WriteLine($"Siege supply for 24 days, {deliveries} delivery ticks, civilian reserve, pause and reload passed.");
    }
}
