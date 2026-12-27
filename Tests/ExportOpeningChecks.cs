namespace Sovereign.Core;

public sealed partial class Simulation
{
    // Count opportunities after each day of an ordinary start. The observer
    // never changes diplomacy, resources, visibility, staffing or build orders.
    internal static void ObserveExportOpening(Balance rules, int seed, int days, MapSize size, bool fog, bool verify,
        string? checkpoint = null, int captureDay = 0)
    {
        var game = checkpoint != null && captureDay == 0 ? LoadCheckpoint(rules, checkpoint) : New(rules, seed, world: new WorldSettings(Size: size, Nations: 3, Geography: Geography.Continent,
            LocalStores: true, Diplomacy: true, Reconnaissance: fog, MonetaryEconomy: true,
            LivingPopulation: true, Seasons: true), allComputer: true);
        var state = game.State;
        if ((game.Day == 1 && state.Citizens.Count != 15) || days < game.Day ||
            (verify && (game.Day != 1 || state.Railways.Count > 0 || state.Treaties.Count > 0 ||
                state.Nations.Any(n => !n.Computer || game.Population(n.Id) != 5) ||
                state.Buildings.Values.Any(b => b.Kind == BuildingKind.FreightStation))))
            throw new InvalidOperationException("Invalid opening.");
        HashSet<int> treaties = [], tracks = [];
        var windows = new SortedDictionary<string, int>();
        void Count(string stage) => windows[stage] = windows.GetValueOrDefault(stage) + 1;
        Simulation? replay = null;
        int service = 0, contract = 0, firstDay = 0;
        float total = 0;
        int arrivals = 0;
        for (int day = game.Day; day <= days; day++)
        {
            while (game.Day == day)
            {
                game.Advance();
                replay?.Advance();
                foreach (var train in state.Trains.Values)
                {
                    if (train.TreatyId == 0 || train.Returning || !train.Moving || train.Load <= 0) continue;
                    if (service != 0) continue;
                    service = train.Id;
                    firstDay = day;
                    contract = train.TreatyId;
                    Console.WriteLine($"Day {day} export train #{service} hauling {train.Load} {train.Material} · treaty #{contract}");
                    replay = Load(rules, game.Save());
                }
                if (service == 0 || !state.Trains.TryGetValue(service, out var active) || active.Delivered <= total) continue;
                if (active.TreatyId == 0 || game.DomesticRail(state.Railways[active.Line]) ||
                    !state.Treaties.TryGetValue(active.TreatyId, out var sale) ||
                    sale.LastDeliveryDay != game.Day || sale.NetPrice <= 0)
                    throw new InvalidOperationException("No paid receipt for the observed train.");
                arrivals++;
                Console.WriteLine($"Day {day} received {active.Delivered - total} {active.Material} for {sale.NetPrice} gold at station #{state.Railways[active.Line].To}.");
                total = active.Delivered;
            }
            if (replay != null)
            {
                if (replay.Save() != game.Save()) throw new InvalidOperationException($"Reload diverged on day {day}.");
                if (arrivals > 0 && day >= firstDay + 2) replay = null;
            }
            if (checkpoint != null && day == captureDay)
            {
                using var stream = File.Open(checkpoint, FileMode.CreateNew, FileAccess.Write);
                using var writer = new StreamWriter(stream);
                writer.Write(game.Save());
            }
            foreach (var line in state.Railways.Values.Where(l => !game.DomesticRail(l)))
            {
                if (tracks.Add(line.Id))
                {
                    Console.WriteLine($"Day {day} foreign line #{line.Id} · {line.From} to {line.To}, {line.Length:0.#} m");
                    if (verify && (line.Length is < 12 or > 240 || !game.RailDestination(line.Nation, line.To) ||
                        RailSamples(line.Path).Any(p => !game.Terrain.Walkable(p) || game.Terrain.Slope(p) > .39f ||
                            game.HasReconnaissance && game.VisibilityAt(line.Nation, p) == Sight.Unexplored)))
                        throw new InvalidOperationException("Unpermitted or unsurveyed export track.");
                }
                var station = state.Buildings[line.From];
                var target = state.Buildings[line.To];
                var export = game.ActiveAgreements(station.Nation, target.Nation).FirstOrDefault(t =>
                    t.Receiver == station.Nation && IsSupplyTreaty(t.Kind));
                if (export == null && day % 20 != 0) continue;
                var crews = state.Citizens.Values.Where(c => c.Nation == station.Nation && c.Freight is { } f &&
                    (f.Destination == station.Id || f.TreatyId == export?.Id));
                var trains = state.Trains.Values.Where(t => t.Line == line.Id);
                Console.WriteLine($"Day {day} #{line.Id} {line.Construction:P0} sight {game.CanSeeBuilding(station.Nation, target)} " +
                    $"staff {game.OnDuty(station)}/{game.OnDuty(target)} cover {(export == null ? 0 : game.ExportWindow(export))} " +
                    $"pressure {game.FoodPressure(state.Nations[station.Nation], game.Population(station.Nation))} " +
                    $"fuel {game.FactoryStock(station, Resource.Fuel):0.#} food {game.FactoryStock(station, Resource.Food):0.#} " +
                    $"paid {export?.GrainDelivered} engine {game.CanPayNearby(line.Nation, LocomotiveCost, line.Path[0])} " +
                    $"orders {string.Join(',', crews.Select(c => c.Freight!.Material))} {string.Join(',', trains.Select(t => t.Status))}");
            }
            var platforms = state.Buildings.Values.Where(b => game.RailStation(b.Nation, b.Id)).ToArray();
            foreach (var seller in state.Nations.Where(n => n.Research.Completed.Contains("rail-engineering")))
            {
                foreach (var buyer in state.Nations.Where(n => n.Id != seller.Id && game.KnowsNation(seller.Id, n.Id)))
                {
                    Count("1 contact");
                    var stops = platforms.Where(s => s.Nation == buyer.Id).ToArray();
                    bool staffed = platforms.Any(s => s.Nation == seller.Id && game.OnDuty(s)) && stops.Any(game.OnDuty);
                    if (staffed) Count("2 staffed pair");
                    if (staffed && stops.Any(s => game.OnDuty(s) && game.CanSeeBuilding(seller.Id, s))) Count("3 visible pair");
                    if (!game.CommercialPassage(seller.Id, buyer.Id)) continue;
                    Count("4 permit");
                    foreach (var sale in game.ActiveAgreements(buyer.Id, seller.Id).Where(t =>
                        t.Receiver == seller.Id && IsSupplyTreaty(t.Kind) && !game.EmbargoApplies(t)))
                    {
                        if (treaties.Add(sale.Id))
                            Console.WriteLine($"Day {day} deal #{sale.Id} {seller.Id} to {buyer.Id} {sale.Kind} window {game.ExportWindow(sale)}");
                        Count("5 contract");
                        if (game.ExportWindow(sale) < 8 || !game.FinanceEngine(sale)) continue;
                        Count("6 financed window");
                        if (!staffed) continue;
                        Count("7 both staffed with terms");
                        var destinations = stops.Where(s => game.OnDuty(s) && game.RailDestination(seller.Id, s.Id)).ToArray();
                        if (destinations.Length == 0) continue;
                        Count("8 visible with terms");
                        bool surveyed = false;
                        foreach (var source in platforms.Where(a => a.Nation == seller.Id && game.OnDuty(a)))
                        foreach (var end in destinations)
                        {
                            var quote = game.SurveyRail(seller.Id, source.Id, end.Id);
                            if (quote.Problem == null) surveyed = true;
                            if (quote.Problem == "The stations are already connected") continue;
                            var a = game.BuildingEntrance(source);
                            var b = game.BuildingEntrance(end);
                            Point[] path = [a, ..game.TravelRoute(a, b, seller.Id)];
                            var samples = RailSamples(path).ToArray();
                            int unknown = samples.Count(p => game.VisibilityAt(seller.Id, p) == Sight.Unexplored);
                            int steep = samples.Count(p => game.Terrain.Slope(p) > .39f);
                            Console.WriteLine($"Day {day} #{source.Id} to #{end.Id} · {quote.Problem ?? "surveyed"} " +
                                $"· {a.DistanceTo(b):0} m direct, {unknown} unseen, {steep} steep, {path.Length} nodes " +
                                $"· fuel {game.LocalStock(source, Resource.Fuel):0}, steel {seller.Amount(Resource.Steel):0}, wood {seller.Amount(Resource.Wood):0}");
                        }
                        if (surveyed) Count("9 surveyed");
                    }
                }
            }
            if (day % 50 == 0)
                foreach (var n in state.Nations)
                {
                    var shops = state.Buildings.Values.Where(b => b.Nation == n.Id && b.Kind == BuildingKind.Marketplace);
                    string locations = string.Join(',', platforms.Where(b => b.Nation == n.Id)
                        .Select(p => $"#{p.Id}({p.Position.X:0},{p.Position.Y:0})"));
                    Console.WriteLine($"Day {day} #{n.Id} ({n.Capital.X:0},{n.Capital.Y:0}) contact {string.Join(',', n.Intel.Nations)} " +
                        $"iron {n.Amount(Resource.Iron):0} fuel {n.Amount(Resource.Fuel):0} cloth {n.Amount(Resource.Textiles):0} " +
                        $"unfilled {shops.Sum(b => UnfilledOrders(b, Resource.Textiles)):0.#}, steel {n.Amount(Resource.Steel):0}, " +
                        $"rail {n.Research.Completed.Contains("rail-engineering")} {locations}");
                }
        }
        Console.WriteLine(string.Join(" · ", windows.Select(p => $"{p.Key} {p.Value}")));
        Console.WriteLine($"Seed {state.Seed}, {state.World.Size}, fog {state.World.Reconnaissance}, through day {days} · {tracks.Count} cross-border lines, {arrivals} paid trips on first service, {total} delivered.");
        if (verify && (arrivals == 0 || total <= 0 || tracks.Count == 0 || replay != null))
            throw new InvalidOperationException("Expected a self-funded route, paid freight and a matching in-transit reload.");
    }
}
