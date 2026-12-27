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
            bool acted = false, voted = false, prepared = false, suspended = false, compared = false;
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
                    var (leaving, staying) = game.ForecastIndependence(town);
                    Issue("Recognise the vote", g => g.RecogniseIndependence(0, townId));
                    bool Matches(int nation, RegionalFood forecast) => game.Population(nation) == forecast.Population &&
                        Math.Abs(game.State.Nations[nation].Amount(Resource.Food) - forecast.Stock) < .001f;
                    if (town.Nation == 0 || !Matches(town.Nation, leaving) || !Matches(0, staying))
                        throw new InvalidOperationException("National stocks after recognition differ from the referendum preview.");
                }
                if (!compared && response == "one-farm" && town.Nation != 0 &&
                    game.State.DiplomaticOffers.Values.FirstOrDefault(o => o.Proposer == town.Nation && o.Receiver == 0 &&
                        o.Kind == TreatyKind.GrainSupply && o.Status == OfferState.Pending) is { } request)
                {
                    CompareGrainReplies(game, rules, directory, key, request, negotiate);
                    compared = true;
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
            if (!acted || response == "one-farm" && !compared || game.State.Nations.Any(n => game.Population(n.Id) == 0 || n.MealCoverage < .99f) ||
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

    // An actual request to the old government after independence. The
    // other two suppliers and the weather continue without test orders.
    private static void CompareGrainReplies(Simulation opening, Balance rules, string directory, string key, TreatyOffer bid, bool negotiated)
    {
        string state = opening.Save();
        float alternative = 0;
        foreach (bool sign in new[] { false, true })
        {
            var game = Simulation.Load(rules, state);
            var reserve = game.GrainExportReserve(0, bid.ExtraGrainLots);
            if (game.Save() != state || game.AnswerTreaty(0, bid.Id, sign) != null ||
                game.State.Treaties.ContainsKey(bid.Id) != sign || game.State.Nations[0].Amount(Resource.Food) != reserve.Food)
                throw new InvalidOperationException("Reviewing or answering a grain request moved goods.");
            int buyer = bid.Proposer;
            var log = new List<object>();
            var copy = Simulation.Load(rules, game.Save());
            float delivered = 0, other = 0;
            while (game.Day < opening.Day + 12)
            {
                int day = game.Day;
                while (game.Day == day) { game.Advance(); copy.Advance(); }
                string saved = game.Save();
                if (saved != copy.Save()) throw new InvalidOperationException($"Grain reply diverged on {game.Day}.");
                copy = Simulation.Load(rules, saved);
                var town = game.State.Nations[buyer];
                var contract = game.State.Treaties.GetValueOrDefault(bid.Id);
                delivered = contract?.GrainDelivered ?? 0;
                other = game.State.Treaties.Values.Where(t => t.Proposer == buyer && t.Receiver != 0 &&
                    t.Kind == TreatyKind.GrainSupply).Sum(t => t.GrainDelivered);
                log.Add(new { game.Day, delivered, other, town.MealCoverage, town.Money.GrainPrice,
                    Population = game.Population(buyer), Stock = town.Amount(Resource.Food), Treasury = town.Amount(Resource.Gold) });
            }
            if (!sign) alternative = other;
            if ((sign && negotiated) != (delivered > 0) || other <= 0 || reserve.Ready ||
                Math.Abs(other + delivered - alternative) > .001f || game.Population(buyer) == 0 ||
                game.State.Nations[buyer].MealCoverage < .99f)
                throw new InvalidOperationException($"Inconsistent food reserves or deliveries in {key} with acceptance {sign}. " +
                    $"Old government {delivered}, others {other}, refusal total {alternative}.");
            string reply = sign ? "signed" : "declined";
            File.WriteAllText(Path.Combine(directory, $"{key}-{reply}.json"), JsonSerializer.Serialize(new
                { opening.Day, bid.Id, buyer, reply, reserve.Food, reserve.Required, reserve.Ready, log }, Balance.Json));
            Console.WriteLine($"{key} · day {opening.Day} {reply}, {reserve.Food:0.#}/{reserve.Required:0.#} food at signing, " +
                $"{delivered} from former government, {other} from other suppliers, 12 reloads matched.");
        }
    }
}
