namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifyPlanner(Balance rules)
    {
        int trials = 0;
        foreach (bool local in new[] { false, true })
        {
            VerifyResearchFactors(rules, local);
            VerifyCivicPlanning(rules, local);
            var game = New(rules, 42, world: new WorldSettings(LocalStores: local, Diplomacy: true));
            var nation = game.State.Nations[0];
            var origin = nation.Capital;
            var school = game.AddBuilding(0, BuildingKind.School, origin + new Point(10, 0), 1);
            var university = game.AddBuilding(0, BuildingKind.University, origin + new Point(0, -12), 1);
            var wall = game.AddBuilding(0, BuildingKind.Wall, origin + new Point(-10, 0), 1);
            var people = game.State.Citizens.Values.Where(p => p.Nation == 0).ToArray();
            foreach (var item in new[] { (school, 2), (university, 3), (school, 2) })
            {
                people[0].Workplace = item.Item1.Id;
                people[0].Activity = Activity.Working;
                game.RefreshAssignments();
                int highest = people.Max(game.StaffedTier);
                if (highest != item.Item2 || game.ResearchStaff(0, highest) != 1 || game.ResearchStaff(0, highest + 1) != 0)
                    throw new InvalidOperationException("A change of research staff did not update eligible facilities.");
                foreach (var technology in rules.Technologies)
                {
                    if (game.ResearchProblem(0, technology.Key, highest) != game.ResearchProblem(0, technology.Key))
                        throw new InvalidOperationException("Research planning disagrees with the funding panel.");
                    trials++;
                }
                people[0].Activity = Activity.Resting;
                if (game.ResearchStaff(0, 1) != 0 || people.Max(game.StaffedTier) > 0)
                    throw new InvalidOperationException("A resting scholar counted toward active research.");
            }
            foreach (var kind in rules.Buildings.Keys)
            for (int i = 0; i < 32; i++)
            {
                Point point = i == 0 ? wall.Position : origin + Point.Polar(i * 2.399963f, i * 1.35f);
                bool preview = game.PlacementProblem(0, kind, point, false) is null;
                bool planned = game.PlacementProblem(0, kind, point, false, false, planning: true) is null;
                if (preview != planned)
                    throw new InvalidOperationException($"Planner and preview disagree for {kind} at {point.X}, {point.Y}.");
                trials++;
            }
        }
        Console.WriteLine($"Verified {trials} planning and preview comparisons, both inventories, civic investment and changing research staff.");
    }

    private static void VerifyResearchFactors(Balance rules, bool local)
    {
        var sim = New(rules, 42, world: new WorldSettings(LocalStores: local));
        var known = sim.State.Nations[0].Research.Completed;
        known.Add("crop-selection");
        sim._inTick = true;
        float crops = sim.ResearchFactor(0, NationEffect.Food);
        if (crops <= 1 || sim.ResearchFactor(1, NationEffect.Food) != 1 ||
            sim.ResearchFactor(0, NationEffect.Storage) != 1)
            throw new InvalidOperationException("An effect leaked across technologies or borders.");
        known.Add("crop-rotation");
        if (sim.ResearchFactor(0, NationEffect.Food) <= crops)
            throw new InvalidOperationException("New technology must apply in the same tick.");
        sim.Advance();
        if (sim._inTick || sim._researchFactors.Count != 0)
            throw new InvalidOperationException("Research values persisted across a simulation step.");
        known.Clear();
        known.Add("warehouse-inventory");
        if (sim.ResearchFactor(0, NationEffect.Food) != 1 || sim.ResearchFactor(0, NationEffect.Storage) <= 1)
            throw new InvalidOperationException("Commands must use current research.");
    }

    private static void VerifyCivicPlanning(Balance rules, bool local)
    {
        var game = New(rules, 42, world: new WorldSettings(LocalStores: local, Diplomacy: true), allComputer: true);
        var nation = game.State.Nations[0];
        var hall = game.State.Buildings.Values.First(b => b.Nation == 0 && b.Kind == BuildingKind.TownHall);
        var kinds = new[] { BuildingKind.CharcoalKiln, BuildingKind.Foundry, BuildingKind.Toolworks, BuildingKind.TextileMill };
        for (int i = 0; i < kinds.Length; i++)
        {
            var plant = game.AddBuilding(0, kinds[i], hall.Position + Point.Polar(i * 1.57f, 17), 1);
            plant.Factory = new FactoryOperation { Batches = i < 3 ? 1 : 0 };
        }
        for (int i = game.Population(0); i < 24; i++)
            game.AddCitizen(0, hall.Position + Point.Polar(i * 2.4f, 10), 25);
        game.RefreshAssignments();
        game.RefreshPeople();
        var people = game.State.Citizens.Values.Where(p => p.Nation == 0).ToArray();
        var sites = game.State.Buildings.Values.Where(b => b.Nation == 0).ToArray();
        nation.Research.Completed.UnionWith(rules.Technologies.Keys);
        nation.Stock[(int)Resource.Iron] = 40;
        nation.Stock[(int)Resource.Food] = 300;
        nation.Stock[(int)Resource.Gold] = 300;
        var plan = game.ReviewStrategicPlan(nation, sites, people.Length);
        if (plan.Goal != StrategicGoal.Industrialisation)
            throw new InvalidOperationException("An unproductive workshop counted as established industry.");
        nation.Strategy = plan with { ReviewDay = game.Day };
        sites.Single(b => b.Kind == BuildingKind.TextileMill).Factory!.Batches++;
        plan = game.ReviewStrategicPlan(nation, sites, people.Length);
        if (plan.Goal != StrategicGoal.CivicDevelopment)
            throw new InvalidOperationException($"Completed industry stalled development. {plan.Goal}, {game.ImprovementProblem(0, hall, ImprovementKind.Upgrade)}");
        void TryBuild() => game.MaintainLocalWorks(nation, sites, people, plan);
        nation.Stock[(int)Resource.Gold] = 40;
        TryBuild();
        nation.Stock[(int)Resource.Gold] = 300;
        nation.Stock[(int)Resource.Food] = 80;
        TryBuild();
        nation.Stock[(int)Resource.Food] = 300;
        foreach (var p in people) p.WorkOrder = WorkerOrder.Hold;
        TryBuild();
        if (hall.Improvement is not null) throw new InvalidOperationException("Ignored payroll, food or worker reservations.");
        people[0].WorkOrder = WorkerOrder.Automatic;
        float price = game.LevelOf(hall, 1)!.Gold;
        TryBuild();
        if (hall.Improvement?.Kind != ImprovementKind.Upgrade || nation.Amount(Resource.Gold) != 300 - price ||
            people[0].WorkOrder != WorkerOrder.Build || people[0].Workplace != hall.Id ||
            people.Skip(1).Any(p => p.WorkOrder != WorkerOrder.Hold))
            throw new InvalidOperationException("An affordable town improvement did not use the available builder.");
        var restored = Load(rules, game.Save());
        if (restored.State.Nations[0].Strategy != plan || restored.State.Buildings[hall.Id].Improvement?.Kind != ImprovementKind.Upgrade ||
            restored.State.Citizens[people[0].Id].Workplace != hall.Id)
            throw new InvalidOperationException("The construction order did not survive a reload.");
    }
}
