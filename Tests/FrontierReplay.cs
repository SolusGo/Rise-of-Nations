using Sovereign.Core;
using System.Text.Json;

internal static class FrontierReplay
{
    internal static void Run(Balance rules, string directory)
    {
        Directory.CreateDirectory(directory);
        foreach (bool negotiate in new[] { false, true })
        foreach (string response in new[] { "relief", "vote", "one-farm" })
        {
            bool recognise = response != "relief";
            string key = (negotiate ? "trade-" : "dispute-") + response;
            var game = Simulation.FrontierScenario(rules, spectator: false, negotiate, crossing: true);
            int townId = game.State.Settlements.Values.Single(t => t.Name == "Briar Crossing").Id;
            int mineId = game.State.Buildings.Values.Single(b => b.Kind == BuildingKind.IronMine).Id;
            var replay = Simulation.Load(rules, game.Save());
            if (!game.State.Atlas.Single().Settlements.Any(t => t.Id == townId && t.Residents >= 75) ||
                game.State.Settlements[townId].Governor is not null || game.State.Wars.Count != 0)
                throw new InvalidOperationException("Opening must show the real district before any government or military decision.");
            var ledger = new List<object>();
            var orders = new List<object>();
            bool acted = false, voted = false, prepared = false, suspended = false;
            void Issue(string order, Func<Simulation, string?> command)
            {
                string? result = command(game);
                if (result != command(replay)) throw new InvalidOperationException("Mismatched order result on reload.");
                orders.Add(new { game.Tick, game.Day, order, result });
            }
            while (game.Day <= 48)
            {
                var town = game.State.Settlements[townId];
                if (!acted && town.Movement is { Stage: MovementStage.Organising })
                {
                    acted = true;
                    foreach (var grievance in game.State.Settlements.Values.Where(t => t.Nation == 0 &&
                        t.Labour.Stage is LabourStage.Strike or LabourStage.Petition && (!recognise || t.Id != townId)))
                        Issue($"Fund relief at {grievance.Name}", g => g.NegotiateLabourRelief(0, grievance.Id));
                    Issue("Order a farm", g => g.OrderTownFarm(0, townId));
                    if (!recognise) Issue("Order a second farm", g => g.OrderTownFarm(0, townId));
                }
                if (response == "vote" && acted && !prepared && town.Nation == 0 &&
                    game.State.Weather.Values.Any(w => w.Nation == 0 && w.Kind == WeatherHazard.Drought && w.Starts > game.Day))
                {
                    prepared = true;
                    Issue("Order a second farm after the drought warning", g => g.OrderTownFarm(0, townId));
                }
                if (recognise && !voted && town.Movement is { Stage: MovementStage.Referendum })
                {
                    voted = true;
                    Issue("Recognise the vote", g => g.RecogniseIndependence(0, townId));
                }
                var country = game.State.Nations[town.Nation];
                var mine = game.State.Buildings.GetValueOrDefault(mineId);
                var iron = game.State.Nations[1];
                var buyers = game.State.Nations[2];
                bool closed = mine is null || game.MineWorkSuspended(mine.Nation, mine.Position);
                suspended |= closed;
                var residents = game.State.Citizens.Values.Where(p => p.Nation == town.Nation).ToArray();
                ledger.Add(new
                {
                    game.Day, town.Nation, town.Residents, town.ResidentsEmployed, town.Loyalty, town.Happiness,
                    town.Labour.Pressure, town.Labour.Stage, Movement = town.Movement?.Stage, town.Movement?.VotesFor,
                    country.MealCoverage, Food = country.Amount(Resource.Food), country.Money.GrainPrice,
                    Hunger = residents.Select(p => p.Hunger).DefaultIfEmpty().Average(),
                    Health = residents.Select(p => p.Health).DefaultIfEmpty().Average(),
                    MineClosed = closed,
                    Ironwood = iron.Amount(Resource.Iron), Gullhaven = buyers.Amount(Resource.Iron),
                    Steel = iron.Amount(Resource.Steel), IronPrice = game.IronUnitPrice(buyers.Id),
                    iron.Money.BasketIndex, iron.Money.LastPayroll,
                    Employment = game.State.Citizens.Values.Count(p => p.Nation == iron.Id && p.Workplace != 0)
                });
                int day = game.Day;
                while (game.Day == day) { game.Advance(); replay.Advance(); }
                string state = game.Save();
                if (replay.Save() != state) throw new InvalidOperationException($"{key} diverged on day {game.Day}.");
                replay = Simulation.Load(rules, state);
            }
            var history = game.State.History;
            File.WriteAllText(Path.Combine(directory, key + ".json"), JsonSerializer.Serialize(new
                { game.State.Seed, orders, ledger, history }, Balance.Json));
            File.WriteAllText(Path.Combine(directory, key + ".save.json"), game.Save());
            var outcome = game.State.Settlements[townId].Movement;
            bool access = game.State.Wars.Count == 0 && !suspended &&
                game.State.Atlas.Any(frame => frame.Statistics.Any(n => n.Nation == 2 &&
                    n.IronUnitPrice.HasValue && Math.Abs(n.IronUnitPrice.Value - 7f / 3) < .001f));
            if (!acted || game.State.Nations.Any(n => game.Population(n.Id) == 0 || n.MealCoverage < .99f) ||
                history.Any(e => e.Kind == HistoricalEventKind.Death && e.Cause == "Starvation") ||
                game.State.Nations[1].Amount(Resource.Steel) <= 0 ||
                (negotiate ? !access : !suspended || !game.State.Wars.Values.Any(w => w.Ended is not null)) ||
                (recognise ? outcome is not { Stage: MovementStage.Recognised, Successor: int successor } ||
                    !game.State.Treaties.Values.Any(t => t.Proposer == successor && t.GrainDelivered > 0) :
                    outcome?.Stage != MovementStage.Conceded || game.State.Nations.Count != 3))
                throw new InvalidOperationException($"Incomplete economic, political or recovery outcome for {key}. See the replay ledger.");
            Console.WriteLine($"{key} · {orders.Count} orders, {game.State.Nations.Count} nations, {game.State.Wars.Count} wars, " +
                $"{history.Count(e => e.Kind == HistoricalEventKind.Death)} deaths, {game.State.Settlements[townId].Movement?.Stage}.");
        }
    }
}
