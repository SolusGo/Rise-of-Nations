namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static void VerifyContestedConvoy(Simulation original, int forceId, int depotId, int townId)
    {
        static void Require(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException(message);
        }

        var sim = Load(original.Rules, original.Save());
        var company = sim.State.Companies[forceId];
        var town = sim.State.Settlements[townId];
        var depot = sim.State.Buildings[depotId];
        var runner = sim.State.Citizens.Values.First(p => p.Resupply?.Company == forceId && p.Cargo > 1 &&
            p.Position.DistanceTo(depot.Position) > 22 && p.Position.DistanceTo(town.Center) > 35);
        float stock = sim.LocalStock(depot, Resource.Food);
        float carried = runner.Cargo;

        // Losing the origin cannot cancel the physical load. The carrier may
        // have to choose a different source for a subsequent trip.
        var cut = Load(sim.Rules, sim.Save());
        var isolated = cut.State.Citizens[runner.Id];
        cut.State.Buildings.Remove(depotId);
        cut.State.RoadRevision++;
        cut.CarryRations(isolated, isolated.Resupply!);
        Require(isolated.Cargo == carried && isolated.Resupply is not null && isolated.Moving,
            "An outbound carrier must finish the journey after the depot falls.");

        // Stage a wounded escort and two full-pack raiders on the actual
        // convoy route. Their focus orders must strike the escort first.
        Citizen Infantry(int nation, float x)
        {
            var guard = sim.AddCitizen(nation, runner.Position + new Point(x, 0), 24);
            guard.Unit = UnitKind.Infantry;
            guard.Activity = Activity.Guarding;
            guard.Stance = SoldierStance.Advance;
            guard.Rations = sim.RationCapacity;
            guard.Order = Order.Hold;
            return guard;
        }
        var escort = Infantry(0, .5f);
        var attackers = new[] { Infantry(1, .95f), Infantry(1, 1.1f) };
        escort.Health = runner.Health = 1;
        var reserve = sim.AddCitizen(0, sim.BuildingEntrance(depot), 26);
        sim.RefreshPeople();
        Require(sim.Command(0, [escort.Id], Order.Escort, runner.Position, Formation.Line,
            objective: new FieldTarget(runner.Id, 0)) == 1, "Assign a real escort.");
        foreach (var attacker in attackers)
            Require(sim.Command(1, [attacker.Id], Order.Focus, runner.Position, Formation.Line,
                objective: new FieldTarget(runner.Id, 0)) == 1, "The raiders need legal orders.");
        var replay = Load(sim.Rules, sim.Save());
        foreach (var campaign in new[] { sim, replay })
        {
            campaign.RefreshPeople();
            campaign.ResolveCombat();
            campaign.RemoveCasualties();
            campaign.RemoveCasualties();
        }
        Require(sim.Save() == replay.Save(), "Convoy interception must survive reload.");
        Require(!sim.State.Citizens.ContainsKey(runner.Id) && !sim.State.Citizens.ContainsKey(escort.Id) &&
            company.FailedDeliveries == 1 && company.FoodLostInTransit == carried && company.FoodSeized == 0 &&
            sim.LocalStock(depot, Resource.Food) == stock && sim.State.History.Count(e =>
                e.Kind == HistoricalEventKind.FoodSupply && e.Subject == runner.Id && e.Value == carried) == 1,
            "A fallen escort and carrier must lose the cargo once, without refund, payment or seizure.");

        long attack = sim.Tick;
        foreach (var attacker in attackers) attacker.Stance = SoldierStance.Passive;
        // The relief force marches back to the seat while the company
        // restores the line with the one additional worker at the depot.
        Require(sim.Command(1, attackers.Select(p => p.Id), Order.Move,
            town.Center + new Point(0, 11), Formation.Line) == 2, "Order relief toward the seat.");
        bool restored = false, relieved = false;
        while (sim.Day < 18)
        {
            sim.Advance();
            restored |= reserve.Resupply?.Company == forceId && reserve.Cargo > 0;
            relieved |= attackers.All(a => a.Position.DistanceTo(town.Center) <= ControlRadius) &&
                sim.Occupant(town) is null;
            Require(sim.LocalStock(depot, Resource.Food) >= company.CivilianFoodReserve, "Relief spent protected stores.");
        }
        Require(restored && relieved && company.LastRationDelivery > attack,
            $"Resupply and relief must both arrive. Replacement {restored}, relief {relieved}, delivered {company.LastRationDelivery}.");
        var home = sim.BuildingEntrance(depot);
        Require(sim.Command(0, company.Members, Order.Move, home, Formation.Line) == 3,
            "All three troops should obey the manual withdrawal.");
        var withdrawing = Load(sim.Rules, sim.Save());
        while (sim.Day < 25) { sim.Advance(); withdrawing.Advance(); }
        Require(sim.Save() == withdrawing.Save() && company.Members.Length == 3 &&
            company.Members.All(id => sim.State.Citizens[id].Position.DistanceTo(home) < 9) &&
            sim.Occupant(town) is null && sim.LocalStock(depot, Resource.Food) >= company.CivilianFoodReserve,
            "Manual withdrawal, protected stores and a relieved town must survive reload.");
        Console.WriteLine("Siege convoy attack, escort loss, replacement, relief march and manual withdrawal passed.");
    }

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
        bool ambushed = false;
        int deliveries = 0;
        while (sim.Day < 25)
        {
            sim.Advance();
            reloaded?.Advance();
            if (force.LastRationDelivery == sim.Tick) deliveries++;
            if (!ambushed && sim.Day >= 6 && sim.Occupant(town) == 0 &&
                people.Any(p => p.Resupply?.Company == force.Id && p.Cargo > 1 &&
                    p.Position.DistanceTo(home.Position) > 22 && p.Position.DistanceTo(town.Center) > 35))
            {
                VerifyContestedConvoy(sim, force.Id, home.Id, town.Id);
                ambushed = true;
            }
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
        Check(ambushed && reloaded is not null && reloaded.Save() == sim.Save() && deliveries >= 8,
            "Long-distance supply diverged after a loaded convoy was restored.");
        Console.WriteLine($"Siege supply for 24 days, {deliveries} delivery ticks, civilian reserve, pause and reload passed.");
    }
}
