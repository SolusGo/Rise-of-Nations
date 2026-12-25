using Sovereign.Core;

internal static class AccessReplay
{
    // Natural five-worker starts. These previously lost one resident at a
    // distant door, all 34 residents in a jammed town and ten in a courtyard.
    internal static void Run(Balance rules)
    {
        foreach (var (seed, day) in new[] { (1, 57), (4, 81), (42, 61) })
        {
            var world = new WorldSettings(MapSize.Standard, 5, Reconnaissance: true,
                LocalStores: true, Diplomacy: true, HostileStart: false);
            var game = Simulation.New(rules, seed, world: world, allComputer: true);
            if (game.State.Nations.Any(n => game.Population(n.Id) != 5))
                throw new InvalidOperationException("Access replay requires the standard opening.");
            while (game.Day < day) game.Advance();
            var replay = Simulation.Load(rules, game.Save());
            while (game.Day < 121)
            {
                game.Advance();
                replay.Advance();
            }
            var victims = game.State.History.Where(e => e.Kind == HistoricalEventKind.Death && e.Cause == "Starvation")
                .Select(e => $"{e.Name} on day {e.Day}").ToArray();
            if (victims.Length > 0 || game.State.Nations.Any(n => game.Population(n.Id) == 0))
                throw new InvalidOperationException($"Seed {seed} lost access to food. {string.Join(", ", victims)}");
            if (game.Save() != replay.Save())
                throw new InvalidOperationException($"Seed {seed} diverged after resuming day {day}.");
            Console.WriteLine($"Access replay seed {seed}, {game.State.Citizens.Count} residents, five nations, no starvation, matched reload.");
        }
    }
}
