namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifyPlanner(Balance rules)
    {
        int trials = 0;
        foreach (bool local in new[] { false, true })
        {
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
        Console.WriteLine($"Verified {trials} planning and preview comparisons, both inventories and changing research staff.");
    }
}
