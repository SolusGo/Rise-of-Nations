namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifySupplyMerge(Balance rules)
    {
        static void Check(bool ok, string why)
        {
            if (!ok) throw new InvalidOperationException(why);
        }

        rules.StartingCitizens = 12;
        var game = New(rules, 42, world: new WorldSettings(Nations: 2, LocalStores: true, Diplomacy: true));
        foreach (var nation in game.State.Nations)
        {
            nation.Computer = false;
            nation.ConstructionAutomation = false;
        }
        var hall = game.CourtSeat(game.State.Nations[0])!;
        var team = game.IdleWorkers(0).Where(p => p.Id != game.State.Nations[0].Leader?.Citizen).ToArray();
        var front = hall.Position + new Point(30, 7);
        for (int i = 0; i < 3; i++)
        {
            var soldier = team[i];
            soldier.Unit = i == 1 ? UnitKind.Archer : UnitKind.Infantry;
            soldier.Position = soldier.OrderPoint = front + new Point(i, 0);
            soldier.Order = Order.Hold;
            soldier.Stance = SoldierStance.Passive;
            soldier.Rations = i == 2 ? game.RationCapacity : 0;
        }
        var left = game.FormCompany(0, [team[0].Id, team[1].Id], "Ridge watch")!;
        var right = game.FormCompany(0, [team[2].Id], "Eastern guard")!;
        Check(game.AssignGroup(0, 3, left.Members, false), "No control group");
        left.Casualties = 2;
        right.Casualties = 3;
        right.Targets[UnitKind.Infantry] = 2;
        left.CarrierLimit = right.CarrierLimit = 1;
        game.SetAutomaticSupply(left, true);
        game.SetAutomaticSupply(right, true);
        int commander = right.Commander;
        var driver = team[3];
        driver.Position = game.Entrance(hall, driver.Id);
        Check(game.AssignCompanySupply(0, [driver.Id], hall.Id, left.Id, automatic: true) == 1, "No carrier");
        game.CarryRations(driver, driver.Resupply!);
        game.CarryRations(driver, driver.Resupply!);
        Check(driver.Cargo > 0 && driver.Moving, "No paid departure");
        var archer = game.IdleWorkers(1).First();
        archer.Unit = UnitKind.Archer;
        archer.Rations = game.RationCapacity;
        archer.Position = archer.OrderPoint = front + new Point(5, 1);
        archer.Order = Order.Hold;
        archer.Stance = SoldierStance.Defend;
        Check(game.DeclareWar(0, 1, "Contest the ford") == null, "Missing combat");
        game.RefreshPeople();
        game.RefreshAssignments();
        bool hit = false;
        game.Strike += strike => hit |= strike.Ranged && strike.Attacker == archer.Id && strike.Defender != 0;
        for (int i = 0; !hit && i < rules.TickRate * 3; i++) game.Advance();
        Check(hit && driver.Cargo > 0, "No shot during delivery");
        string before = game.Save();
        var plan = game.MergeSupplyPreview(0, left.Id, right.Id);
        Check(plan == (1, driver.Cargo) && game.Save() == before, "Incorrect or mutating preview");
        var full = Load(rules, before);
        Check(full.AssignCompanySupply(0, [team[4].Id], hall.Id, right.Id) == 1 &&
            full.MergeSupplyPreview(0, left.Id, right.Id).Carriers == 0 &&
            full.MergeCompanies(0, left.Id, right.Id, true) == 2 &&
            full.State.Citizens[team[4].Id].Resupply?.Company == right.Id &&
            full.State.Citizens[driver.Id].Resupply == null && full.State.Citizens[driver.Id].Cargo == plan.Food,
            "A full destination should protect its manual carrier and return the other load");
        var disabled = Load(rules, before);
        disabled.SetAutomaticSupply(disabled.State.Companies[right.Id], false);
        Check(disabled.MergeSupplyPreview(0, left.Id, right.Id).Carriers == 0, "Disabled automation ignored");
        var declined = Load(rules, before);
        declined.MergeCompanies(0, left.Id, right.Id, false);
        Check(declined.State.Citizens[driver.Id].Resupply == null && declined.State.Citizens[driver.Id].Cargo == plan.Food,
            "Player declined delivery transfer");

        foreach (bool paused in new[] { false, true })
        {
            var sim = Load(rules, before);
            var carrier = sim.State.Citizens[driver.Id];
            var merged = sim.State.Companies[right.Id];
            if (paused) sim.SetAdministrationPause(0, true);
            Check(sim.MergeSupplyPreview(0, left.Id, right.Id) == plan && sim.MergeCompanies(0, left.Id, right.Id, true) == 2,
                "Missing eligible delivery");
            Check(merged.Commander == commander && merged.Casualties == 3 && merged.Targets[UnitKind.Infantry] == 2 &&
                merged.Members.Length == 3 && sim.GroupMembers(0, 3).SequenceEqual(left.Members) &&
                sim.State.Companies[left.Id] is { Archived: true, Casualties: 2 } && carrier.Cargo == plan.Food,
                "Membership, history or paid load changed during merge");
            if (paused) Check(carrier.Resupply == null && carrier.PausedDelivery?.Company == merged.Id,
                "Merge restarted a paused order");
            var replay = Load(rules, sim.Save());
            foreach (var copy in new[] { sim, replay })
            {
                if (paused) copy.SetAdministrationPause(0, false);
                Check(copy.State.Citizens[driver.Id].Resupply?.Company == right.Id &&
                    copy.FieldSupply(copy.State.Companies[right.Id]).Assigned == 1, "Carrier not attached");
                Check(copy.Command(0, merged.Members, Order.Move, front + new Point(-9, 2), Formation.Column) == 3,
                    "Company could not withdraw under fire");
            }
            for (int i = 0; i < rules.TickRate * 30 && merged.LastRationDelivery == 0; i++)
            {
                sim.Advance();
                replay.Advance();
            }
            Check(merged.LastRationDelivery > 0 && carrier.Cargo < plan.Food && sim.Save() == replay.Save() &&
                merged.Members.Length == 3 && merged.Members.All(id => sim.State.Citizens[id].ShortMeals == 0),
                $"No timely resupply after merge. Paused {paused}, cargo {carrier.Cargo}, last delivery {merged.LastRationDelivery}");
            Console.WriteLine($"Merge under fire · paused {paused}, {plan.Food:0.##} food, delivery tick {merged.LastRationDelivery}, matching reload.");
        }
    }
}
