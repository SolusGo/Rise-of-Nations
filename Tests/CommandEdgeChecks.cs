using Sovereign.Core;

internal static class CommandEdgeChecks
{
    private static void Check(bool ok, string detail)
    {
        if (!ok) throw new InvalidOperationException("Command continuity. " + detail);
    }

    public static void Run(Balance rules)
    {
        TransferDuringMarch(rules);
        LockDestination(rules);
        Console.WriteLine("PASS commander transfer and merger on the march, blocked destination, saved retry and queued recovery.");
    }

    private static Simulation Field(Balance rules)
    {
        var game = Simulation.New(rules, 42, world: new WorldSettings(Diplomacy: true));
        foreach (var nation in game.State.Nations) nation.Computer = false;
        return game;
    }

    private static void TransferDuringMarch(Balance rules)
    {
        var game = Field(rules);
        var owner = game.State.Nations[0];
        owner.Chart = new() { LinkNewCompanies = true };
        var soldiers = game.State.Citizens.Values.Where(c => c.Nation == 0).Take(3).ToArray();
        foreach (var soldier in soldiers)
        {
            soldier.Unit = UnitKind.Infantry;
            soldier.Order = Order.Hold;
            soldier.OrderPoint = soldier.Position;
        }
        var ids = soldiers.Select(c => c.Id).ToArray();
        var source = game.FormCompany(0, ids.Take(2), "Vanguard")!;
        var receiving = game.FormCompany(0, [ids[2]], "Main body")!;
        var plan = new FormationPlan(Formation.Line, 3, 2, new(0,1), Cohesion.Strict);
        var first = game.DispatchTactic(0, ids, Tactic.Move, owner.Capital + new Point(16,0), plan);
        var next = game.DispatchTactic(0, ids, Tactic.Move, owner.Capital + new Point(16,12), plan, queue:true);
        Check(first.Count == 3 && first.All(r => r.Accepted) && next.Count == 3 &&
            next.All(r => r.Accepted && r.Number == 1), "Issue two legs before reorganising the companies");
        game.Advance();
        Check(soldiers.All(c => c.Moving), "Army must already be in transit");
        var leader = game.State.Citizens[source.Commander];
        var start = (leader.Position, leader.Destination, leader.Tactics!.Group, leader.Orders.Single(), leader.Rations);
        int successor = source.Members.Single(id => id != leader.Id);
        Check(game.AddCompanyMembers(0, receiving.Id, [leader.Id,leader.Id]) == 1 &&
            source.Commander == successor && game.GroupMembers(0, 1).SequenceEqual([successor]) &&
            game.GroupMembers(0, 2).Order().SequenceEqual(new[] {leader.Id,ids[2]}.Order()),
            "Transferring the commander must update both live groups and appoint a successor");
        Check((leader.Position, leader.Destination, leader.Tactics!.Group, leader.Orders.Single(), leader.Rations) == start,
            "Transferring the commander changed their path, queue or pack");

        var copy = Simulation.Load(rules, game.Save());
        foreach (var branch in new[] { game, copy })
        {
            Check(branch.MergeCompanies(0, source.Id, receiving.Id) == 1 &&
                branch.State.Companies[source.Id].Archived && branch.GroupInfo(0, 1) == null &&
                branch.GroupMembers(0, 2).SequenceEqual(ids) && branch.State.Companies[receiving.Id].Members.SequenceEqual(ids),
                "Merging on the march left a stale company link or lost members");
            foreach (var receipt in first)
            {
                var c = branch.State.Citizens[receipt.Id];
                Check(c.Company == receiving.Id && c.Moving && c.Tactics?.Group == start.Group &&
                    c.Destination == receipt.Destination && c.Orders.Single().Destination == next.Single(r => r.Id == c.Id).Destination,
                    "Merger or reload reset the active or pending formation");
            }
            for (int i = 0; i < 18 * rules.TickRate; i++) branch.Advance();
            foreach (var receipt in next)
            {
                var c = branch.State.Citizens[receipt.Id];
                Check(c.Position.DistanceTo(receipt.Destination) < 1 && c.Orders.Count == 0 &&
                    c.Tactics?.Action == Tactic.Hold, "Member failed to reach the queued slot after merger");
            }
        }
        Check(game.Save() == copy.Save(), "Reload midway through the transfer changed the outcome");
    }

    private static void LockDestination(Balance rules)
    {
        var game = Field(rules);
        Point gate = game.State.Nations[0].Capital + new Point(0,11);
        Check(game.Place(0, BuildingKind.Gate, gate, out var reason), reason);
        var site = game.At(gate)!;
        site.Progress = 1;
        game.State.RoadRevision++;
        var soldier = game.State.Citizens.Values.First(c => c.Nation == 0);
        soldier.Unit = UnitKind.Infantry;
        soldier.Position = gate + new Point(0,-5);
        var start = soldier.Position;
        var initial = game.DispatchTactic(0, [soldier.Id], Tactic.Move, gate, new()).Single();
        var next = game.DispatchTactic(0, [soldier.Id], Tactic.Move, gate + new Point(0,6), new(), queue:true).Single();
        Check(initial.Accepted && initial.Destination == gate && next.Number == 1, "Gate must initially be accessible");
        string beforeEstimate=game.Save();
        var estimate=game.RemainingMarch(soldier);
        Check(estimate.Metres>0 && estimate.Seconds>0 && game.Save()==beforeEstimate,"Invalid or stateful ETA");
        game.Advance();
        Check(soldier.Moving && soldier.Position != start, "Soldier must have started before the gate closes");

        // Lock the destination itself so there is no detour around the blocked point.
        var notices = new List<Notice>();
        game.Notified += notices.Add;
        Check(game.ToggleGate(0, site.Id) && game.BlocksMovement(0, gate), "Close the gate during the march");
        for (int i = 0; i < rules.TickRate * 3 && soldier.RouteFailures == 0; i++)
        {
            game.Advance();
            Check(!game.BlocksMovement(0, soldier.Position), "Soldier entered the closed gate");
        }
        Check(!soldier.Moving && soldier.RouteFailures > 0 && soldier.RetryRouteAt > game.Tick &&
            soldier.Orders.Count == 1 && soldier.OrderPoint == gate, "Failed route consumed the next order or never scheduled a retry");
        Check(game.RemainingMarch(soldier).Seconds==null,"Blocked movement displayed a false ETA");
        Check(notices.Any(n => n.Nation == 0 && n.Text.Contains(soldier.PersonalName) && n.Text.Contains("blocked")),
            "Lost the notification identifying the soldier stranded by the gate");
        var copy = Simulation.Load(rules, game.Save());
        var restored = copy.State.Citizens[soldier.Id];
        Check(restored.RouteFailures == soldier.RouteFailures && restored.RetryRouteAt == soldier.RetryRouteAt &&
            restored.Orders.Single().Destination == next.Destination && copy.BlocksMovement(0, gate),
            "Reload lost closed gate, route failure, retry time or pending leg");
        foreach (var branch in new[] { game, copy })
        {
            var unit = branch.State.Citizens[soldier.Id];
            Check(branch.ToggleGate(0, site.Id), "Reopen the gate");
            bool reachedGate = false;
            for (int i = 0; i < rules.TickRate * 12; i++)
            {
                branch.Advance();
                if (unit.Position.DistanceTo(gate) < 1) reachedGate = true;
                Check(unit.Orders.Count == 1 || reachedGate, "The blocked leg was skipped without reaching the gate");
            }
            Check(reachedGate && unit.RouteFailures == 0 && unit.RetryRouteAt == 0 && unit.Orders.Count == 0 &&
                unit.Position.DistanceTo(next.Destination) < 1, "Recovery failed after the gate reopened");
        }
        Check(game.Save() == copy.Save(), "Reload during route failure changed the outcome");
    }
}
