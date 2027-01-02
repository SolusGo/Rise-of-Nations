namespace Sovereign.Core;

internal static class ForestryChecks
{
    internal static void Check(bool ok, string issue)
    {
        if (!ok) throw new InvalidOperationException("Forestry · " + issue);
    }

    public static void Run(Balance balance)
    {
        foreach (var geography in Enum.GetValues<Geography>())
        {
            var world = new WorldSettings(Geography: geography, ExpandedMap: true);
            var game = Simulation.New(balance, 42, world: world);
            var terrain = game.Terrain;
            var old = new Terrain(42, world, false);
            int previous = old.Deposits.Where(d => d.Kind == DepositKind.Forest).Sum(d => (int)(d.Radius * 3.8f));
            Check(game.Trees.Count > previous, $"{geography} did not gain woodland");
            Check(game.Trees.All(t => terrain.Walkable(t.Position) && t.Loads == Simulation.LoadsPerTree), "Invalid wild tree");
            foreach (var capital in terrain.Capitals)
            {
                Check(game.TimberIn(capital, 40).Trees >= 65, "Starting timber");
                Check(terrain.Deposits.Any(d => d.Kind == DepositKind.Forest && d.Position.DistanceTo(capital) <= 40 &&
                    game.Navigation.Route(capital, d.Position).Count > 0), "No reachable opening grove");
            }
            int blocked = 0;
            for (float y = -terrain.Half; y <= terrain.Half; y += 3)
            for (float x = -terrain.Half; x <= terrain.Half; x += 3)
            {
                Point p = new(x, y);
                if (terrain.Height(p) <= .36f || terrain.Slope(p) < terrain.MaximumGrade) continue;
                Check(!terrain.Walkable(p) && !terrain.PassageGround(p), "Slope shortcut");
                if (blocked++ < 4) Check(game.Navigation.Route(terrain.Capitals[0], p).Count == 0, "Cliff destination");
            }
            Check(blocked > 0, "No impassable grades");
            var replay = Simulation.Load(balance, game.Save());
            Check(game.Trees.Select(t => t.Position).SequenceEqual(replay.Trees.Select(t => t.Position)), "Root drift");
            Console.WriteLine($"PASS {geography} · {game.Trees.Count} trees vs {previous} previous maximum · {blocked} steep samples");
        }

        var detour = Simulation.New(balance, 42, world: new(Nations: 1));
        Point start = new(-56, -10), end = new(56, -10);
        var nav = detour.Navigation;
        var terrainMap = detour.Terrain;
        Check(terrainMap.Walkable(start) && terrainMap.Walkable(end) && !nav.Clear(start, end), "Two sides of a ridge");
        var scout = detour.IdleWorkers(0).First();
        scout.Unit = UnitKind.Scout;
        scout.Position = start;
        Check(detour.Command(0, [scout.Id], Order.Move, end, Formation.Line) == 1 && scout.Path.Count > 1, "Plan around the cliff");
        for (int i = 0; i < 70 * balance.TickRate && scout.Moving; i++)
        {
            detour.Advance();
            Check(terrainMap.Walkable(scout.Position) && terrainMap.Slope(scout.Position) < terrainMap.MaximumGrade,
                "Scout crossed a cliff");
        }
        Check(scout.Position.DistanceTo(end) <= 1, "Scout could not reach the pass");
        Console.WriteLine("PASS scout detour around steep ground");

        var economy = Balance.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "balance.json")),
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "nations.json")));
        economy.StartingCitizens = 16;
        economy.StartingStock[Resource.Food] = 500;
        economy.Buildings[BuildingKind.TownHall].Housing = 24;
        var ai = Simulation.New(economy, 42, world: new(Nations: 1), allComputer: true);
        var grove = ai.Terrain.Deposits[0];
        Check(ai.Place(0, BuildingKind.LumberCamp, grove.Position, out string why), why);
        var camp = ai.State.Buildings.Values.Last();
        camp.Progress = 1;
        foreach (var t in ai.Trees.Where(t => t.Position.DistanceTo(camp.Position) <= Simulation.LoggingRange))
            (ai.State.Woodland ??= new()).Changed[t.Id] = new(0);
        ai = Simulation.Load(economy, ai.Save());
        for (int i = 0; i < 120 * economy.TickRate && ai.TimberIn(camp.Position, Simulation.LoggingRange).Trees == 0; i++)
            ai.Advance();
        Check(ai.State.Buildings.Values.Any(b => b.Kind == BuildingKind.TreeFarm && b.Complete) &&
            ai.TimberIn(camp.Position, Simulation.LoggingRange).Trees > 0, "AI did not replace its timber supply");
        Console.WriteLine("PASS AI built and staffed a Tree Farm beside an exhausted logging camp");

        var original = Simulation.New(balance, 2412);
        original.State.VariedRelief = false;
        string previousSave = original.Save();
        Check(!previousSave.Contains("VariedRelief"), "Legacy flag must be absent");
        var legacy = Simulation.Load(balance, previousSave);
        var baseline = new Terrain(2412, WorldSettings.Standard, false);
        Check(legacy.Terrain.MaximumGrade == 1.2f && legacy.Terrain.Deposits.SequenceEqual(baseline.Deposits) &&
            legacy.Terrain.Height(default) == baseline.Height(default), "Relief changed on legacy load");
        Check(legacy.Save() == previousSave, "Legacy state drift");
        Console.WriteLine("PASS original map geometry and deposits on a campaign without the relief setting");

        foreach (bool local in new[] { false, true })
        foreach (bool ages in new[] { false, true })
        foreach (bool food in new[] { false, true })
        {
            var game = Simulation.New(balance, 42, world: new(LocalStores: local, Ages: ages ? new() : null,
                Food: food ? new() { Automatic = false } : null));
            game.CheckForesters(balance);
        }
    }
}

public sealed partial class Simulation
{
    internal void CheckForesters(Balance balance)
    {
        static void Check(bool ok, string issue) => ForestryChecks.Check(ok, issue);
        var home = State.Nations[0].Capital;
        var tree = Trees.OrderBy(t => t.Position.DistanceTo(home)).First();
        var worker = IdleWorkers(0).First();
        Check(GatherAt(tree.Position, 0) is { Resource: Resource.Wood }, "Pick a tree");
        var source = new GatherSource(Resource.Wood, tree.Position, .5f);
        Check(OrderWorkers(0, [worker.Id], tree.Position, source) == 1 && worker.TimberTarget == tree.Id, "Manual timber order");
        for (int i = 0; i < 40 * Rules.TickRate && tree.Loads == LoadsPerTree; i++) Advance();
        Check(tree.Loads == LoadsPerTree - 1 && worker.Cargo > 0, "First load");
        var replay = Load(balance, Save());
        Check(replay.Trees[tree.Id - 1].Loads == tree.Loads, "Partial cut lost");
        for (int i = 0; i < 110 * Rules.TickRate && tree.Loads > 0; i++)
        {
            Advance();
            replay.Advance();
        }
        Check(tree.Loads == 0 && replay.Trees[tree.Id - 1].Loads == 0 && Save() == replay.Save(), "Felling or continuation");
        Check(OrderWorkers(0, [worker.Id], source.Position, source) == 0, "A stump yielded timber");
        for (int i = 0; i < 30 * Rules.TickRate && worker.WorkOrder == WorkerOrder.Gather; i++) Advance();
        Check(worker.WorkOrder != WorkerOrder.Gather && worker.Cargo == 0, "Idle after last delivery");

        var point = home + new Point(-11, 0);
        Check(Place(0, BuildingKind.TreeFarm, point, out string why), "Tree Farm placement " + why);
        var farm = State.Buildings.Values.Last();
        Check(SetPlantingArea(0, farm.Id, tree.Position) != null, "Unfinished farm");
        var crew = State.Citizens.Values.Where(c => CanOrder(c, 0)).Take(2).Select(c => c.Id).ToArray();
        OrderConstruction(0, crew, farm.Id);
        for (int i = 0; i < 55 * Rules.TickRate && !farm.Complete; i++) Advance();
        Check(farm.Complete, $"Unbuilt Tree Farm · {farm.Progress}");
        Check(SetPlantingArea(1, farm.Id, tree.Position) != null &&
            SetPlantingArea(0, farm.Id, home + new Point(50, 0)) != null, "Farm limits");
        var area = Enumerable.Range(0, 32).Select(i => home + Point.Polar(i * MathF.Tau / 32, 20))
            .Where(p => p.DistanceTo(point) > 11 && p.DistanceTo(point) <= PlantingRange)
            .MinBy(p => TimberIn(p, GroveRadius).Trees);
        Check(SetPlantingArea(0, farm.Id, area) == null, "Choosing a grove");
        var order = AssignWorkplace(0, crew, farm.Id);
        Check(order.Accepted > 0 || Workers(farm.Id) > 0, "No planter · " + order.Summary);
        int count = Trees.Count;
        for (int i = 0; i < 30 * Rules.TickRate && Trees.Count == count; i++) Advance();
        Check(Trees.Count > count, "No planting");
        var sapling = Trees[count];
        Check(sapling.MatureDay == Day + GrowthDays && sapling.Position.DistanceTo(area) <= GroveRadius &&
            !sapling.Harvestable && GatherAt(sapling.Position, 0) == null, "Premature harvest");
        int mature = sapling.MatureDay;
        var grown = Load(balance, Save());
        Check(grown.State.Buildings[farm.Id].PlantingArea == area && grown.Trees[count].MatureDay == mature, "Sapling reload");
        while (grown.Day < mature) grown.Advance();
        Check(grown.Trees[count].Harvestable && grown.GatherAt(sapling.Position, 0)?.Resource == Resource.Wood, "Maturity");
        var campSite = Enumerable.Range(0, 16).Select(i => sapling.Position + Point.Polar(i * MathF.Tau / 16, 7))
            .First(p => grown.PlacementProblem(0, BuildingKind.LumberCamp, p, false) == null);
        var camp = grown.AddBuilding(0, BuildingKind.LumberCamp, campSite, 1);
        // Leave only the planted stand available to this crew.
        foreach (var wild in grown.Trees.Take(count))
            if (wild.Loads > 0 && wild.Position.DistanceTo(campSite) <= LoggingRange)
                grown.ChangeTree(wild, 0);
        grown.RefreshAssignments();
        var logging = grown.AssignWorkplace(0, [crew[0]], camp.Id);
        Check(logging.Accepted == 1, "Lumber camp · " + logging.Summary);
        int cuts = grown.TimberIn(camp.Position, LoggingRange).Loads;
        for (int i = 0; i < 20 * Rules.TickRate && grown.State.Citizens[crew[0]].Cargo == 0; i++) grown.Advance();
        Check(grown.State.Citizens[crew[0]] is { Cargo: > 0, CargoKind: Resource.Wood } &&
            grown.Trees.Skip(count).Any(t => t.Loads is > 0 and < LoadsPerTree),
            $"Nursery harvest · {cuts} loads · {grown.State.Citizens[crew[0]].Activity} · {grown.State.Citizens[crew[0]].Cargo}");
        Console.WriteLine($"PASS logging, exhaustion, construction, planting, growth, camp, replay · local {HasLocalInventories} · Ages {HasAges} · detailed food {HasFood}");
    }
}
