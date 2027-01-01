using Sovereign.Core;

internal static class ConstructionChecks
{
    private static void Check(bool pass, string issue)
    {
        if (!pass) throw new InvalidOperationException("Construction · " + issue);
    }

    private static Building Place(Simulation sim, BuildingKind kind, Point at)
    {
        Check(sim.Place(0, kind, at, out string issue), $"{kind} at {at.X}, {at.Y} · {issue}");
        return sim.At(at)!;
    }

    private static void Finish(Simulation sim, Building[] sites, int seconds)
    {
        for (int i = 0; i < seconds * sim.Rules.TickRate && sites.Any(b => !b.Complete); i++) sim.Advance();
        if (sites.All(b => b.Complete)) return;
        var jobs = string.Join(", ", sites.Select(b => $"#{b.Id} {b.Progress:P0} crew {sim.Builders(b)}"));
        var workers = sim.State.Citizens.Values.Where(c => c.Nation == 0).Select(c =>
            $"#{c.Id} {c.WorkOrder} {c.Activity} site {c.Workplace} retries {c.RouteFailures} cargo {c.Cargo}");
        throw new InvalidOperationException(jobs + " · " + string.Join(", ", workers));
    }

    internal static void Run(Balance rules)
    {
        foreach (bool local in new[] { false, true })
        {
            var options = WorldSettings.Standard with { LocalStores = local };
            var sim = Simulation.New(rules, 42, world: options);
            var n = sim.State.Nations[0];
            var origin = n.Capital + new Point(0, 11);
            float stone = n.Amount(Resource.Stone);
            var walls = Enumerable.Range(-4, 9).Select(i =>
                Place(sim, BuildingKind.Wall, origin + new Point(i * Simulation.WallSpacing, 0))).ToArray();
            Check(Math.Abs(sim.UncommittedStock(0, Resource.Stone) - (stone - 45)) < .01f, "Line budget");
            Check(walls.All(b => sim.Builders(b) == 0), "Manual policy");
            var crew = sim.IdleWorkers(0).Take(2).Select(c => c.Id).ToArray();
            Check(sim.OrderConstruction(0, crew, walls[0].Id) == 2, "Manual wall crew");
            for (int i = 0; i < 10 * rules.TickRate; i++) sim.Advance();
            sim = Simulation.Load(rules, sim.Save());
            walls = walls.Select(b => sim.State.Buildings[b.Id]).ToArray();
            Finish(sim, walls, 160);
            Check(walls.All(b => sim.BlocksMovement(0, b.Position)), "Completed sections block movement");
            sim.ReleaseWorkers(0, crew);
            sim.SetManualConstructionStaffing(0, true);
            var tower = Place(sim, BuildingKind.Watchtower, origin + new Point(.36f, 0));
            Check(tower.Id == walls[4].Id && tower.Position == origin && tower.Progress == 0 &&
                tower.Kind == BuildingKind.Watchtower && sim.Builders(tower) > 0, "Tower did not reuse the wall and request a crew");
            Check(sim.RoadRoute(walls[0]).Distinct().Count() == walls.Length, "A tower split a connected wall");
            Finish(sim, [tower], 120);
            Check(sim.BlocksMovement(0, origin) && sim.DefenseLinks().Count(l => l.A == tower || l.B == tower) == 2,
                "Tower did not reconnect to both sides");
            var gate = Place(sim, BuildingKind.Gate, walls[1].Position);
            Finish(sim, [gate], 90);
            Check(gate.Id == walls[1].Id && !sim.BlocksMovement(0, gate.Position) && sim.BlocksMovement(1, gate.Position),
                "Gate permissions after tower conversion");
            Check(!sim.Place(0, BuildingKind.Watchtower, gate.Position, out _) &&
                !sim.Place(0, BuildingKind.Watchtower, origin, out _), "Overwrote a gate or tower");
            Console.WriteLine($"PASS wall construction, reload, tower replacement, gate and links · local stores {local}");

            sim = Simulation.New(rules, 42, world: options);
            n = sim.State.Nations[0];
            var vertical = Enumerable.Range(-4, 9).Select(i =>
                Place(sim, BuildingKind.Wall, n.Capital + new Point(11, i * Simulation.WallSpacing))).ToArray();
            sim.SetManualConstructionStaffing(0, true);
            Finish(sim, vertical, 140);
            var upright = Place(sim, BuildingKind.Watchtower, vertical[4].Position);
            Finish(sim, [upright], 120);
            Check(sim.DefenseLinks().Count(l => l.A == upright || l.B == upright) == 2, "Vertical tower");
            Console.WriteLine($"PASS automatic vertical wall and tower · local stores {local}");

            sim = Simulation.New(rules, 42, world: options);
            n = sim.State.Nations[0];
            var ring = new List<Building>();
            for (int edge = 0; edge < 4; edge++)
            {
                var forward = Point.Polar(edge * MathF.PI / 2, Simulation.WallSpacing);
                var side = new Point(-forward.Y, forward.X);
                for (int j = -4; j < 4; j++)
                    ring.Add(Place(sim, BuildingKind.Wall, n.Capital + forward * j - side * 4));
            }
            Check(sim.UncommittedStock(0, Resource.Stone) == 40, "Second order reused committed stone");
            sim.SetManualConstructionStaffing(0, true);
            Finish(sim, ring.ToArray(), 210);
            Check(sim.UncommittedStock(0, Resource.Stone) == 40, "Stone was charged twice");
            Check(sim.State.Citizens.Values.Where(c => c.Nation == 0).All(c => !sim.BlocksMovement(0, c.Position)),
                "A worker finished inside a barrier");
            var insert = Place(sim, BuildingKind.Watchtower, ring[20].Position);
            Finish(sim, [insert], 110);
            Console.WriteLine($"PASS closed wall, sequential orders, crew access and tower · local stores {local}");

            sim = Simulation.New(rules, 42, world: options);
            n = sim.State.Nations[0];
            var one = Place(sim, BuildingKind.House, origin - new Point(3.3f, 0));
            float paid = n.Amount(Resource.Wood);
            var narrow = one.Position + new Point(5.7f, 0);
            Check(sim.PlacementProblem(0, BuildingKind.House, narrow)?.Contains("road") == true &&
                !sim.Place(0, BuildingKind.House, narrow, out _) && paid == n.Amount(Resource.Wood), "Narrow street spent materials");
            var two = Place(sim, BuildingKind.House, origin + new Point(3.3f, 0));
            var road = Place(sim, BuildingKind.Road, origin);
            var hall = sim.State.Buildings.Values.First(b => b.Nation == 0 && b.Complete);
            Check(sim.CancelFoundations(0, [one.Id, one.Id, two.Id, hall.Id, -1]) == 2 &&
                sim.State.Buildings.ContainsKey(hall.Id) && sim.State.Buildings.ContainsKey(road.Id) &&
                sim.At(two.Position) == null && sim.CancelFoundations(0, [one.Id]) == 0, "Cancellation scope");
            Check(Math.Abs(n.Amount(Resource.Wood) - rules.StartingStock[Resource.Wood]) < .01f, "Cancellation refund");
            var remaining = Place(sim, BuildingKind.Wall, origin + new Point(-8, 0));
            var neighbour = Place(sim, BuildingKind.Wall, remaining.Position + new Point(Simulation.WallSpacing, 0));
            var post = sim.CommandBuildings(0, [remaining.Id], BuildingCommand.AssignIdle);
            Check(post.Single().Applied && sim.Builders(remaining) == 1 && sim.Builders(neighbour) == 0,
                "Selected crew order spilled into an unselected section");
            Check(sim.CancelFoundations(0, [remaining.Id, neighbour.Id]) == 2 &&
                sim.State.Citizens.Values.All(c => c.Workplace != remaining.Id), "Cancelled crew was not released");
            var project = Place(sim, BuildingKind.Wall, n.Capital + new Point(-12, 0));
            project.Nation = 1;
            Check(!sim.Place(0, BuildingKind.Watchtower, project.Position, out _) &&
                sim.CancelFoundations(0, [project.Id]) == 0, "Foreign wall");
            Console.WriteLine($"PASS road clearance, cancellation, refunds and ownership · local stores {local}");

            sim = Simulation.New(rules, 42, world: options);
            n = sim.State.Nations[0];
            var partial = Place(sim, BuildingKind.Wall, origin);
            int worker = sim.IdleWorkers(0).First().Id;
            Check(sim.OrderConstruction(0, [worker], partial.Id) == 1, "Send wall builder");
            for (int i = 0; i < rules.TickRate * 40 && partial.Progress < .25f; i++) sim.Advance();
            Check(partial.Progress is > 0 and < 1, "Expected a partially built wall");
            float used = partial.Progress * rules.Buildings[BuildingKind.Wall].Cost[Resource.Stone];
            var converted = Place(sim, BuildingKind.Watchtower, origin);
            Check(converted.Id == partial.Id && sim.State.Citizens[worker].Workplace == partial.Id && converted.Progress == 0,
                "Worker or site lost during conversion");
            sim = Simulation.Load(rules, sim.Save());
            Finish(sim, [sim.State.Buildings[converted.Id]], 180);
            float expected = rules.StartingStock[Resource.Stone] - rules.Buildings[BuildingKind.Watchtower].Cost[Resource.Stone] - used;
            Check(Math.Abs(sim.State.Nations[0].Amount(Resource.Stone) - expected) < .01f,
                "Unused wall stone was lost or refunded twice");
            Console.WriteLine($"PASS in-progress wall replacement, crew and material conservation · local stores {local}");
        }
    }
}
