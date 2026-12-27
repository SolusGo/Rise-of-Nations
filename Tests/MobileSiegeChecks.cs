namespace Sovereign.Core;

public sealed partial class Simulation
{
    // A field company rotates between a siege and a rear assembly point.
    // Give both sides food for the entire trial, then let normal expenses,
    // dispatch, movement, training and meals run without replenishing stock.
    internal static void VerifyMobileSiege(Balance rules)
    {
        rules.StartingCitizens = 17;
        rules.StartingStock[Resource.Food] = 950;
        rules.StartingStock[Resource.Iron] = 80;
        rules.StartingStock[Resource.Gold] = 900;
        var sim = New(rules, 42, world: new WorldSettings(Nations: 2, LocalStores: true, Diplomacy: true));
        var state = sim.State;
        foreach (var n in state.Nations)
        {
            n.Computer = false;
            n.ConstructionAutomation = false;
        }
        var owner = state.Nations[0];
        var origin = sim.CourtSeat(owner)!;
        var enemy = state.Settlements.Values.Single(t => t.Nation == 1 && t.Capital);
        var civilians = state.Citizens.Values.Where(p => p.Nation == 0).ToArray();
        var soldiers = civilians.Take(3).ToArray();
        var held = civilians[^1];
        held.WorkOrder = WorkerOrder.Hold;
        Point siege = sim.AccessiblePoint(0, enemy.Center + new Point(0, 9), 6, enemy.Center);
        var route = sim.TravelRoute(sim.BuildingEntrance(origin), siege, 0);
        Point rear = route.Where(p => p.DistanceTo(siege) >= 30 && sim.TravelRoute(siege, p, 0).Count > 0)
            .MinBy(p => p.DistanceTo(Point.Lerp(origin.Position, siege, .58f)));
        foreach (var guard in soldiers)
        {
            guard.Unit = UnitKind.Infantry;
            guard.Activity = Activity.Guarding;
            guard.Order = Order.Hold;
            guard.Stance = SoldierStance.Passive;
            guard.Rations = sim.RationCapacity;
            guard.Position = guard.OrderPoint = siege + new Point((guard.Id % 3 - 1) * 1.5f, 0);
        }
        var company = sim.FormCompany(0, soldiers.Select(p => p.Id), "Rotating guard")!;
        void Check(bool ok, string issue)
        {
            if (!ok) throw new InvalidOperationException($"Mobile siege day {sim.Day} tick {sim.Tick}. {issue} " +
                $"{company.SupplyBlocker} {company.ReplacementBlocker} · {sim.FieldSupply(company)}");
        }
        Check(sim.Place(0, BuildingKind.Barracks, owner.Capital + new Point(-13, 0), out string problem), problem);
        var post = state.Buildings.Values.Last();
        post.Progress = 1;
        state.RoadRevision++;
        owner.Administration.FreeWorkers = 2;
        owner.Administration.DedicatedBuilders = 1;
        company.PreferredFoodDepot = origin.Id;
        company.CarrierLimit = 4;
        company.CivilianFoodReserve = 16;
        company.ReinforcementBarracks = post.Id;
        company.ReserveWorkers = 3;
        company.Targets[UnitKind.Archer] = 1;
        company.DailyRecruitmentBudget = 0;
        company.MaintainStrength = true;
        sim.SetAutomaticSupply(company, true);
        Check(sim.DeclareWar(0, 1, "Hold the crossing") == null, "No war");
        sim.RefreshAssignments();
        sim.RefreshPeople();
        var replay = Load(rules, sim.Save());
        int marches = 0, reloads = 0, deliveries = 0, changes = 0, controlled = 0;
        bool travelling = false, training = false;
        while (sim.Day <= 48)
        {
            int day = sim.Day;
            if (day is 5 or 8 or 17 or 20 or 29 or 32 or 41 or 44)
            {
                Point to = day % 12 == 5 ? rear : siege;
                foreach (var game in new[] { sim, replay })
                {
                    var unit = game.State.Companies[company.Id];
                    int sent = game.Command(0, unit.Members, Order.Move, to, Formation.Column);
                    Check(sent == unit.Members.Length, $"March refused {sent}/{unit.Members.Length} to {to}.");
                }
                marches++;
            }
            if (day is 4 or 16 or 28 or 40)
            {
                foreach (var game in new[] { sim, replay })
                {
                    var unit = game.State.Companies[company.Id];
                    unit.DailyRecruitmentBudget = rules.Units[UnitKind.Archer].Cost.GetValueOrDefault(Resource.Gold);
                    game.SetAdministrationPause(0, true);
                    Check(!game.State.Citizens.Values.Any(c => c.Resupply is { Automatic: true }), "Paused carrier still active");
                }
                replay = Load(rules, replay.Save());
                for (int i = 0; i < rules.TickRate; i++)
                {
                    sim.Advance();
                    replay.Advance();
                }
                foreach (var game in new[] { sim, replay })
                    game.SetAdministrationPause(0, false);
                Check(sim.Save() == replay.Save(), "Paused save changed a delivery");
                changes++;
            }
            while (sim.Day == day)
            {
                sim.Advance();
                replay.Advance();
                var strength = sim.StrengthOf(company, UnitKind.Archer);
                training |= strength.Training != 0;
                travelling |= strength.Travelling != 0;
                Check(strength.Active + strength.Training + strength.Travelling <= 1 &&
                    (day >= 4 || strength.Missing == 1) && company.RecruitmentSpent <= company.DailyRecruitmentBudget,
                    "Replacement budget or vacancy exceeded");
                if (company.LastRationDelivery == sim.Tick) deliveries++;
            }
            if (sim.Occupant(enemy) == 0) controlled++;
            Check(held.WorkOrder == WorkerOrder.Hold && held.Resupply == null && !held.Reserved && held.Unit == null &&
                sim.FieldSupply(company).Assigned <= company.CarrierLimit, "A protected worker or carrier limit was overridden");
            Check(soldiers.All(p => state.Citizens.ContainsKey(p.Id)) &&
                state.Citizens.Values.Where(p => p.Nation == 0 && p.Unit != null).All(p => p.ShortMeals == 0 && p.Hunger < 1) &&
                sim.LocalStock(origin, Resource.Food) >= company.CivilianFoodReserve, "An avoidable field shortage");
            Check(sim.Save() == replay.Save(), "Reload diverged");
            replay = Load(rules, sim.Save());
            reloads++;
        }
        Check(travelling && training && sim.StrengthOf(company, UnitKind.Archer).Active == 1 &&
            state.Citizens.Values.Count(p => p.Nation == 0 && p.Unit == UnitKind.Archer) == 1 && controlled > 0 &&
            marches == 8 && deliveries >= 10 && changes == 4, "Missing relief, return or training");
        Console.WriteLine($"PASS mobile siege over {reloads} days · {marches} marches, {changes} pauses, " +
            $"{deliveries} deliveries, {controlled} occupation days, one archer, no missed meals, all reloads matched");
    }
}
