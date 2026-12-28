namespace Sovereign.Core;

internal static class TimelessLevyChecks
{
    internal static void Run(Balance rules)
    {
        int population = rules.StartingCitizens;
        var hall = rules.Buildings[BuildingKind.TownHall];
        int housing = hall.Housing;
        float food = rules.StartingStock[Resource.Food], gold = rules.StartingStock[Resource.Gold];
        try
        {
            rules.StartingStock[Resource.Gold] = 0;
            rules.StartingCitizens = 5;
            Exercise(rules, false);
            Exercise(rules, true);
            foreach (int start in new[] { 16, 38 })
            {
                rules.StartingCitizens = start;
                hall.Housing = start + 8;
                rules.StartingStock[Resource.Food] = start * 22;
                Exercise(rules, false);
                Exercise(rules, true);
            }
        }
        finally
        {
            rules.StartingCitizens = population;
            hall.Housing = housing;
            rules.StartingStock[Resource.Food] = food;
            rules.StartingStock[Resource.Gold] = gold;
        }
    }

    private static void AdvanceBroke(Simulation game)
    {
        foreach (var nation in game.State.Nations) nation.SetTreasury(0);
        game.Advance();
    }

    private static void Exercise(Balance rules, bool local)
    {
        var world = new WorldSettings(Nations: 3, LocalStores: local, Food: new FoodSettings());
        var game = Simulation.New(rules, 42, world: world, allComputer: true);
        string label = $"Timeless AI ({rules.StartingCitizens} founders, local {local})";
        // Give five-founder settlements time to grow and deliver local supplies.
        const int target = 4;
        int lastDay = rules.StartingCitizens == 5 ? 64 : 26;
        int[] built = new int[world.Nations], active = new int[world.Nations], fedPeak = new int[world.Nations];
        bool checkedReplay = false;
        while (game.Day < lastDay)
        {
            int day = game.Day;
            AdvanceBroke(game);
            foreach (var site in game.State.Buildings.Values)
                if (site.Kind == BuildingKind.Barracks && site.Complete && built[site.Nation] == 0)
                    built[site.Nation] = game.Day;
            Array.Clear(active);
            foreach (var soldier in game.State.Citizens.Values)
                if (soldier.Health > 0 && soldier.Unit is UnitKind kind && Simulation.IsLevy(kind) &&
                    soldier.MealDeficit == 0 && soldier.UnpaidServiceDays == 0)
                    active[soldier.Nation]++;
            foreach (var nation in game.State.Nations)
                if (nation.MealCoverage >= .97f)
                    fedPeak[nation.Id] = Math.Max(fedPeak[nation.Id], active[nation.Id]);

            if (game.Day == day) continue;
            if (!checkedReplay && built.Any(d => d > 0))
            {
                CheckReplay(rules, game, label);
                checkedReplay = true;
            }
            if (game.Day < 26) continue;
            bool passed = built.All(d => d > 0) && fedPeak.All(count => count >= target);
            if (game.Day == 26 || game.Day == lastDay || passed)
                Console.WriteLine($"{label} day {game.Day}: barracks days [{string.Join(", ", built)}], fed levy peaks [{string.Join(", ", fedPeak)}].");
            if (passed) return;
        }
        throw new InvalidOperationException($"{label}: each AI must build barracks and field at least {target} fed levies at zero gold.");
    }

    private static void CheckReplay(Balance rules, Simulation game, string label)
    {
        var replay = Simulation.Load(rules, game.Save());
        for (int i = 0; i < 4 * rules.TickRate; i++)
        {
            AdvanceBroke(game);
            AdvanceBroke(replay);
        }
        if (game.Save() != replay.Save())
            throw new InvalidOperationException($"{label}: AI diverged after reloading the barracks checkpoint.");
    }
}
