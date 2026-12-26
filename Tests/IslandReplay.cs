using Sovereign.Core;

internal static class IslandReplay
{
    private static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    internal static void Run(Balance rules)
    {
        Simulation.VerifyPatrolDetour(rules);
        Simulation.VerifyCoastalRaids(rules);
        Simulation.VerifyCoastalSurvey(rules);
        bool checkedRecall = false;
        var settings = new WorldSettings(Reconnaissance: true, LocalStores: true, Diplomacy: true,
            Geography: Geography.Archipelago);
        var game = Simulation.New(rules, 42, world: settings, allComputer: true);
        Simulation? mirror = null;
        bool freight = false, sailed = false, landed = false, settled = false, returned = false;
        int[] settlers = [];
        int transport = 0, port = 0, home = 0;
        void Resume(string reason)
        {
            string state = game.Save();
            if (mirror is not null) Require(mirror.Save() == state, $"Reload diverged at {reason} on day {game.Day}");
            mirror = Simulation.Load(rules, state);
            Console.WriteLine($"Day {game.Day} checked {reason}.");
        }
        while (game.Day < 166)
        {
            game.Advance();
            mirror?.Advance();
            var expedition = game.State.Nations[1].Expedition;
            if (expedition is null)
            {
                if (!sailed || returned) continue;
                var ship = game.State.Vessels[transport];
                Require(!ship.Moving && ship.Passengers.Length == 0 && ship.Hold.Sum() < .001f &&
                    game.State.History.Any(e => e.Subject == transport && e.Cause == "Expedition vessel returned to harbour"),
                    "The charter ended without returning its transport.");
                if (!settled)
                {
                    Require(!landed && settlers.All(id => game.State.Citizens[id].Embarked == 0),
                        "An aborted expedition left a settler behind.");
                    sailed = false;
                    Resume("recalled expedition and passengers home");
                    continue;
                }
                returned = true;
                Resume("homecoming");
                Simulation.VerifyIslandRelief(rules, game.Save(), transport, port);
                continue;
            }
            if (!freight && game.State.Citizens.Values.Any(c => c.Nation == 1 && c.Freight is { IslandSupply: true }))
            {
                freight = true;
                Resume("local freight into the port");
            }
            if (!sailed && expedition is { Sailed: true, Landing: 0, Returning: false })
            {
                transport = expedition.Ship;
                settlers = expedition.Settlers;
                var ship = game.State.Vessels[transport];
                Require(ManifestIntact() && settlers.Length >= 2 && ship.Passengers.SequenceEqual(settlers) &&
                    settlers.All(id => game.State.Citizens[id].Embarked == transport) &&
                    !game.Navigation.ConnectedByLand(game.State.Buildings[expedition.Origin].Position, expedition.Shore),
                    "The ship left without its settlers, food, dock materials or an independent destination.");
                bool ManifestIntact() => ship.Hold[(int)Resource.Food] >= 15 &&
                    rules.Buildings[BuildingKind.Dock].Cost.All(cost => ship.Hold[(int)cost.Key] >= cost.Value);
                sailed = true;
                Resume("loaded transport at sea");
                CrewLost(rules, game.Save(), transport, settlers);
                if (!checkedRecall)
                {
                    Simulation.VerifyLandingRecall(rules, game.Save(), transport, settlers);
                    checkedRecall = true;
                }
            }
            if (!landed && expedition.Landing != 0)
            {
                port = expedition.Landing;
                var ship = game.State.Vessels[transport];
                Require(ship.Passengers.Length == 0 && ship.Hold.Sum() < .001f &&
                    settlers.All(id => game.State.Citizens[id].IslandCamp == port) &&
                    settlers.Sum(id => game.State.Citizens[id].Rations) >= 14.99f &&
                    game.State.Buildings[port] is { Complete: false, FoundingPort: true },
                    $"Incomplete landing on day {game.Day}. Passengers [{string.Join(",", ship.Passengers)}], " +
                    $"hold [{string.Join(",", ship.Hold)}], settlers " +
                    string.Join(", ", settlers.Select(id => game.State.Citizens.GetValueOrDefault(id) is { } person ?
                        $"{id} camp {person.IslandCamp} job {person.Workplace} rations {person.Rations} status {person.Activity}" : $"{id} missing")));
                landed = true;
                Resume("dock foundations");
            }
            if (!settled && expedition is { Returning: true, House: > 0 })
            {
                home = expedition.House;
                Require(game.State.Buildings[home].Complete && game.State.Buildings[port].Complete &&
                    settlers.All(id => game.State.Citizens[id].Home == home && game.State.Citizens[id].IslandCamp == 0),
                    "The settlers did not move into a completed island home.");
                settled = true;
                Resume("first island household");
            }
        }
        Require(freight && sailed && landed && settled && returned, "Incomplete unassisted expedition.");
        var town = game.State.Settlements[game.State.Buildings[port].Settlement];
        Require(town.AbandonedDay is null && town.Residents >= settlers.Length,
            "The new settlement did not survive the first generation.");
        foreach (var resident in game.State.Citizens.Values.Where(p => p.Home == home && p.Workplace != 0))
            Require(game.Navigation.ConnectedByLand(game.State.Buildings[home].Position,
                game.State.Buildings[resident.Workplace].Position), "An island resident received a mainland job.");
        Require(!game.State.History.Any(e => e.Kind == HistoricalEventKind.Death && e.Cause == "Starvation"),
            "Starvation on the expedition test map.");
        Resume("next generation");
        Console.WriteLine($"Verified {town.Name} with {town.Residents} residents.");
    }

    private static void CrewLost(Balance rules, string state, int transport, int[] party)
    {
        // Only this separate failure branch removes the crew. The campaign above is unmodified.
        var game = Simulation.Load(rules, state);
        var ship = game.State.Vessels[transport];
        foreach (int id in ship.Crew) game.State.Citizens[id].Health = 0;
        int until = game.Day + 12;
        while (game.Day < until && game.State.Nations[1].Expedition is not null) game.Advance();
        Require(ship.Crew.Length == 1 && party.Contains(ship.Crew[0]) &&
            ship.Passengers.Length == 0 && ship.Hold.Sum() < .001f &&
            game.State.Nations[1].Expedition is null &&
            party.Except(ship.Crew).All(id => game.State.Citizens[id].Embarked == 0),
            $"A disabled charter failed to bring its remaining passengers and supplies home. Day {game.Day}, " +
            $"crew [{string.Join(",", ship.Crew)}], passengers [{string.Join(",", ship.Passengers)}], " +
            $"hold [{string.Join(",", ship.Hold)}], moving {ship.Moving}, home {ship.HomePort}, " +
            $"party [{string.Join(",", party.Select(id => game.State.Citizens.GetValueOrDefault(id)?.Embarked))}], " +
            $"returning {game.State.Nations[1].Expedition?.Returning}, " +
            $"space [{string.Join(",", Enum.GetValues<Resource>().Select(kind => game.DepotCapacity(game.State.Buildings[ship.HomePort], kind) - game.LocalStock(game.State.Buildings[ship.HomePort], kind)))}].");
    }
}
