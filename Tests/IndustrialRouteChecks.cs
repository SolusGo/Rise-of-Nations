namespace Sovereign.Core;

public sealed partial class Simulation
{
    // Ordinary opening with five inhabitants per country. Do not provide
    // starting platforms, technology, contracts, expedited orders or stock.
    internal static void ObserveIndustry(Balance rules, int seed, int days, bool verify = false)
    {
        var game = New(rules, seed, world: new WorldSettings(Nations: 3, Geography: Geography.Continent,
            LocalStores: true, Diplomacy: true, Reconnaissance: true, MonetaryEconomy: true,
            LivingPopulation: true, Seasons: true), allComputer: true);
        if (game.State.Citizens.Count != 15 || days <= 0) throw new InvalidOperationException("Expected a five-person start.");
        var state = game.State;
        var events = new HashSet<string>();
        var agents = new HashSet<int>();
        var condition = new Dictionary<int, float>();
        int repairs = 0;
        var trips = new List<(FreightOrder Order, float Before)>();
        Simulation? closed = null;
        int service = 0, works = 0, batches = 0;
        float received = 0;
        var lastMile = new HashSet<(int, int, Resource)>();
        var road = new HashSet<(int, int, Resource)>();
        Simulation? mirror = null;
        bool delivered = false;
        for (int day = 1; day <= days; day++)
        {
            while (game.Day == day)
            {
                trips.Clear();
                if (delivered)
                    foreach (var worker in state.Citizens.Values)
                        if (worker.Freight is { Loaded: true } order && state.Buildings.TryGetValue(order.Origin, out var origin) &&
                            origin.Kind == BuildingKind.FreightStation)
                            trips.Add((order, order.Delivered));
                game.Advance();
                mirror?.Advance();
                closed?.Advance();
                if (verify && closed == null && state.Railways.Values.FirstOrDefault(l => l.Construction >= 1) is { } opening)
                {
                    service = opening.Id;
                    closed = Load(rules, game.Save());
                    if (!closed.ToggleRail(opening.Nation, service)) throw new InvalidOperationException("Cannot close the comparison line.");
                }
                foreach (var train in state.Trains.Values)
                {
                    if (train.Moving && !train.Returning && train.Load > 0 && agents.Add(train.Id))
                    {
                        Console.WriteLine($"Day {day} train #{train.Id} hauling {train.Load:0.##} {train.Material} on #{train.Line}");
                        mirror ??= Load(rules, game.Save());
                    }
                    if (train.Delivered > 0) delivered = true;
                }
                foreach (var (trip, before) in trips)
                {
                    if (trip.Delivered <= before || !state.Buildings.TryGetValue(trip.Destination, out var site) ||
                        rules.Buildings[site.Kind].Recipe?.Inputs.ContainsKey(trip.Material) != true) continue;
                    var train = state.Trains.Values.FirstOrDefault(t => t.Delivered > 0 && t.Material == trip.Material &&
                        state.Railways[t.Line].To == trip.Origin);
                    if (train == null) continue;
                    float amount = trip.Delivered - before;
                    if (lastMile.Add((trip.Origin, site.Id, trip.Material)))
                        Console.WriteLine($"Day {day} final delivery #{trip.Origin} → {site.Kind} #{site.Id} · {amount:0.##} {trip.Material}");
                    if (train.Line != service || trip.Material != Resource.Fuel) continue;
                    if (works == 0)
                    {
                        works = site.Id;
                        batches = site.Factory?.Batches ?? 0;
                    }
                    if (works == site.Id) received += amount;
                }
            }
            if (mirror != null)
            {
                if (mirror.Save() != game.Save()) throw new InvalidOperationException($"Mid-journey reload disagrees on day {day}.");
                if (delivered) mirror = null;
            }
            foreach (var site in state.Buildings.Values.Where(b => b.Kind == BuildingKind.FreightStation))
            {
                var country = state.Nations[site.Nation];
                if (events.Add($"platform {site.Id} {site.Complete}") || day % 30 == 0)
                {
                    var projects = state.Buildings.Values.Where(b => !b.Complete && b.Nation == site.Nation);
                    Console.WriteLine($"Day {day} {country.Name} platform #{site.Id} {site.Progress:P0} " +
                        $"staff {game.Workers(site.Id)} · steel {country.Amount(Resource.Steel):0} tools {country.Amount(Resource.Tools):0} " +
                        $"· work {string.Join(',', projects.Select(b => b.Kind))}");
                }
            }
            foreach (var worker in state.Citizens.Values)
            {
                if (worker.Freight is not { } trip || !state.Nations[worker.Nation].Research.Completed.Contains("rail-engineering") ||
                    !state.Buildings.TryGetValue(trip.Origin, out var source) ||
                    !state.Buildings.TryGetValue(trip.Destination, out var target) ||
                    source.Position.DistanceTo(target.Position) < 36 || !road.Add((source.Id, target.Id, trip.Material))) continue;
                Console.WriteLine($"Day {day} {worker.Nation} road {trip.Material} · {source.Kind} #{source.Id} → {target.Kind} #{target.Id} " +
                    $"{source.Position.DistanceTo(target.Position):0.#} m");
            }
            foreach (var line in state.Railways.Values)
            {
                if (condition.TryGetValue(line.Id, out var previous) && previous < 35 && line.Health > previous)
                {
                    repairs++;
                    Console.WriteLine($"Day {day} restored #{line.Id} from {previous:0.#}% to {line.Health:0.#}%");
                }
                condition[line.Id] = line.Health;
                if (line.Health < 35 && (day % 15 == 0 || events.Add($"damage {line.Id}")))
                {
                    var owner = state.Nations[line.Nation];
                    var platform = state.Buildings[line.From];
                    var cost = RailRepairCost(line);
                    var delivery = game.ProjectShipment(owner.Id, nameof(BuildingKind.FreightStation), line.Path[0], cost, platform);
                    string needs = string.Join(", ", cost.Select(item =>
                        $"{item.Key} {game.AvailableNearby(owner.Id, item.Key, line.Path[0]):0.##}/{item.Value} nearby · {owner.Amount(item.Key):0.##} national"));
                    Console.WriteLine($"Day {day} repair #{line.Id} {line.Health:0.#}% · staff {game.OnDuty(platform)} · " +
                        $"{needs} · available load {delivery?.Material} {delivery?.Quantity:0.##}");
                }
                if (events.Add($"line {line.Id} {line.Construction >= 1}"))
                    Console.WriteLine($"Day {day} line #{line.Id} · {line.Length:0.#} m · {line.From} to {line.To} · {line.Construction:P0}");
            }
        }
        foreach (var train in state.Trains.Values)
            Console.WriteLine($"Train #{train.Id} {train.Status}, {train.Delivered:0.##} {train.Material} delivered");
        if (verify)
        {
            if (closed == null || !closed.State.Railways[service].Closed || agents.Count == 0 ||
                !state.Buildings.TryGetValue(works, out var factory) || factory.Factory == null ||
                !closed.State.Buildings.TryGetValue(works, out var other) || other.Factory == null ||
                factory.Factory.Batches <= batches || received <= 0 || !state.Trains.Values.Any(t => t.Line == service && t.Delivered > 24))
                throw new InvalidOperationException("Expected sustained service and production after delivery.");
            Console.WriteLine($"Factory #{works} received {received:0.##} fuel from the receiving station, " +
                $"{factory.Factory.Batches - batches} batches since first observed handoff. " +
                $"Lifetime batches with line open {factory.Factory.Batches}, closed {other.Factory.Batches}.");
        }
        Console.WriteLine($"Seed {seed}, {days} days · {state.Citizens.Count} people, " +
            $"{state.Buildings.Values.Count(b => b.Kind == BuildingKind.FreightStation)} platforms, " +
            $"{state.Railways.Count} lines, {agents.Count} loaded trains, {lastMile.Count} last-mile connections, {repairs} repairs");
    }
}
