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
            Check(guards.All(g => g.Unit == UnitKind.Infantry && g.ShortMeals == 0 && g.Hunger < 1),
                $"A guard missed a meal on day {sim.Day}.");
            Check(sim.LocalStock(home, Resource.Food) >= force.CivilianFoodReserve && force.EstimatedCarriers >= 2,
                "A long round trip must allow time for the next delivery and respect reserves.");
        }
        Check(reloaded is not null && reloaded.Save() == sim.Save() && deliveries >= 8,
            "Long-distance supply diverged after a loaded convoy was restored.");
        Console.WriteLine($"Siege supply for 24 days, {deliveries} delivery ticks, civilian reserve, pause and reload passed.");
    }
}
