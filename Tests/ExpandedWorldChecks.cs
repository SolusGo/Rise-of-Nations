namespace Sovereign.Core;

internal static class ExpandedWorldChecks
{
    internal static void Run(Balance rules)
    {
        (MapSize Size, int Seats, int OldWidth, int NewWidth)[] sizes =
        [
            (MapSize.Small, 4, 290, 440), (MapSize.Standard, 8, 380, 600),
            (MapSize.Large, 12, 570, 880), (MapSize.Huge, 20, 810, 1200)
        ];
        foreach (var (size, seats, oldWidth, newWidth) in sizes)
        {
            foreach (var geography in Enum.GetValues<Geography>())
            {
                var old = new WorldSettings(size, seats, Reconnaissance: true, Geography: geography);
                var current = old with { ExpandedMap = true };
                var game = Simulation.New(rules, 2412, world: current);
                string label = $"{size} {geography}";
                var original = new Terrain(2412, old);
                Check(original.Half * 2 == oldWidth && game.Terrain.Half * 2 == newWidth, $"{label} width");
                Check(current.MaxNations == seats && (current with { Nations = seats + 1 }).Problem != null,
                    $"{label} nation limit");
                Check(UsableLand(game.Terrain) > UsableLand(original) * 1.3f, $"{label} usable land did not grow");
                CheckStarts(game, label);
                if (geography == Geography.IslandRealms)
                {
                    // Use the same search spiral as the naval planner to
                    // ensure larger home islands still have reachable bays.
                    foreach (var home in game.Terrain.Capitals)
                        Check(Enumerable.Range(0, 96).Any(i =>
                        {
                            Point p = home + Point.Polar(i * 2.399963f, 22 + MathF.Sqrt(i) * 4);
                            return game.Terrain.Walkable(p) && game.Terrain.Slope(p) <= .4f &&
                                game.Berth(p) != null && game.Navigation.Route(home, p).Count > 0;
                        }), $"{label} no dock access from {home}");
                    foreach (var a in game.Terrain.Capitals)
                    foreach (var b in game.Terrain.Capitals)
                        if (a != b) Check(!game.Navigation.ConnectedByLand(a, b), $"{label} land bridge");
                }
                if (size == MapSize.Huge && geography == Geography.IslandRealms)
                {
                    RoundTrip(rules, game, label);
                    RoundTrip(rules, Simulation.New(rules, 2412, world: old), $"original {label}");
                }
            }
            Console.WriteLine($"{size} {newWidth} m, {seats} starts across all four geographies passed.");
        }

        // The original three-seat map uses a fixed 96 m founding radius.
        var settings = new WorldSettings(Reconnaissance: true, LocalStores: true, Ages: new(), Food: new());
        var legacy = Simulation.New(rules, 42, world: settings);
        var expanded = Simulation.New(rules, 42, world: settings with { ExpandedMap = true });
        Check(legacy.Terrain.Capitals.All(p => MathF.Abs(p.Length - 96) < .01f) &&
            expanded.Terrain.Capitals.All(p => p.Length > 130), "three-seat capital spacing");
        CheckStarts(expanded, "three-seat Standard");
        RoundTrip(rules, legacy, "original Standard");
        RoundTrip(rules, expanded, "expanded Standard");
        Console.WriteLine("Standard and Huge preserved terrain, exploration, atlas and replay for both map generations.");
    }

    // Count samples at the same physical interval on both maps. Extra sea or
    // a different camera projection cannot increase the walkable land count.
    private static int UsableLand(Terrain terrain)
    {
        int count = 0;
        for (float y = -terrain.Half + 6; y < terrain.Half; y += 12)
        for (float x = -terrain.Half + 6; x < terrain.Half; x += 12)
            if (terrain.Walkable(new Point(x, y))) count++;
        return count;
    }

    private static void CheckStarts(Simulation game, string label)
    {
        var map = game.Terrain;
        Check(map.Capitals.Length == game.State.World.Nations && game.State.Nations.Count == map.Capitals.Length,
            $"{label} seat count");
        foreach (var nation in game.State.Nations)
        {
            var home = nation.Capital;
            int id = nation.Id;
            Check(map.Walkable(home) && game.Borders.OwnerAt(home) == id, $"{label} capital {id}");
            Check(!map.Walkable(new Point(map.Half, home.Y)) && !map.Walkable(new Point(home.X, -map.Half)),
                $"{label} edge walkability");
            Check(game.VisibilityAt(id, home) == Sight.Visible &&
                game.VisibilityAt(id, map.Capitals[(id + 1) % map.Capitals.Length]) == Sight.Unexplored,
                $"{label} starting visibility {id}");
            foreach (var kind in Enum.GetValues<DepositKind>())
                Check(map.Deposits.Any(d => d.Kind == kind && d.Position.DistanceTo(home) <= 41 &&
                    game.Navigation.Route(home, d.Position).Count > 0), $"{label} inaccessible {kind} for {id}");
        }
    }

    private static void RoundTrip(Balance rules, Simulation game, string label)
    {
        string save = game.Save();
        Check(save.Contains("\"ExpandedMap\"", StringComparison.Ordinal) == game.State.World.ExpandedMap,
            $"{label} map setting serialization");
        var replay = Simulation.Load(rules, save);
        Check(replay.State.World == game.State.World && replay.Terrain.Half == game.Terrain.Half &&
            replay.Terrain.Capitals.SequenceEqual(game.Terrain.Capitals) &&
            replay.Terrain.Deposits.SequenceEqual(game.Terrain.Deposits), $"{label} geographic changes after reload");
        Check(replay.State.Atlas[0].HalfExtent == game.Terrain.Half &&
            replay.SightPixels(0).SequenceEqual(game.SightPixels(0)), $"{label} atlas or exploration drift");
        for (int i = 0; i < rules.TickRate; i++) { game.Advance(); replay.Advance(); }
        Check(game.Save() == replay.Save(), $"{label} replay diverged");
    }

    private static void Check(bool condition, string issue)
    {
        if (!condition) throw new InvalidOperationException($"World size check failed: {issue}");
    }
}
