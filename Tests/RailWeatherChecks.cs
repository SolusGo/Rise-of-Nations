namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifyRailWeather(Balance rules) => VerifyRailInvestment(rules, weather: true);

    // Reuse the staffed export market, but give it a commissioned line and
    // two known floods so the comparison doesn't depend on random forecasts.
    private void CheckRailFloods(Building from, Building to, Treaty sale)
    {
        static void Check(bool pass, string message)
        {
            if (!pass) throw new InvalidOperationException(message);
        }
        State.World = State.World with { Seasons = true };
        Check(BuildRail(0, from.Id, to.Id) == null, "Unable to build the flood crossing.");
        var line = State.Railways.Values.Single();
        line.Construction = 1;
        Check(CommissionTrain(0, line.Id, Resource.Iron, 0) == null, "Missing export locomotive.");
        var engine = State.Trains.Values.Single();
        var center = RailPoint(line, line.Length / 2);
        foreach (int day in new[] { 2, 9 })
            State.Weather.Add(day, new WeatherIncident(day, 0, WeatherHazard.Flood, Day, day, day + 3, center, .2f, from.Id));

        int ticks = (int)(Rules.TickRate * Rules.SecondsPerDay);
        var first = Load(Rules, Save());
        first.State.Tick = ticks;
        float fuel = first.LocalStock(first.State.Buildings[from.Id], Resource.Fuel);
        Check(!first.DispatchTreatyTrain(first.State.Treaties[sale.Id], Resource.Iron, 3) &&
            first.LocalStock(first.State.Buildings[from.Id], Resource.Fuel) == fuel,
            "A submerged track accepted a new export and debited fuel.");
        Check(first.ExportRailAdvice(0, engine.Id)?.Contains("Flooded track") == true && first.ExportRailAdvice(1, engine.Id) == null,
            "The departure office needs a flood explanation without leaking advice to another nation.");
        Load(Rules, Save()).CheckInterruptedTrain(sale.Id, ticks);
        Load(Rules, Save()).CheckDryBypass(ticks);
        Load(Rules, Save()).CheckSeaFallback(sale.Id, ticks);

        var mirror = Load(Rules, Save());
        var floodCarriers = new HashSet<int>();
        var byRail = new float[2];
        var byRoad = new float[2];
        for (int day = 1; day <= 18; day++)
        {
            float rail = engine.Delivered, total = sale.IronDelivered;
            while (Day == day)
            {
                Advance();
                mirror.Advance();
                var carriers = State.Citizens.Values.Where(c => c.Freight?.TreatyId == sale.Id).ToArray();
                Check(carriers.Length + (engine.TreatyId == sale.Id ? 1 : 0) <= 1, "Duplicate transport for one contract.");
                if (RailFlooded(line) && carriers.Any(c => c.Cargo > 0))
                    floodCarriers.Add(Day < 9 ? 1 : 2);
            }
            int wave = day < 9 ? 0 : 1;
            byRail[wave] += engine.Delivered - rail;
            byRoad[wave] += sale.IronDelivered - total - (engine.Delivered - rail);
            Check(Save() == mirror.Save(), $"Weather freight diverged after day {day}.");
            mirror = Load(Rules, Save());
        }
        Console.WriteLine($"Two floods over 18 days · rail {string.Join("/", byRail)} · land {string.Join("/", byRoad)} · floods with loaded carriers {floodCarriers.Count} · duties {sale.DutiesRetained}.");
        Check(floodCarriers.Count == 2 && byRail.All(v => v > 0) && byRoad.All(v => v > 0) && sale.IronDelivered == sale.DutiesRetained * 3,
            "The exporter failed to alternate between a carrier and train, or charged twice.");
    }

    private void CheckInterruptedTrain(int contract, int ticks)
    {
        // Step just the railway so other economic debits cannot obscure
        // whether this single train spent fuel or changed either treasury.
        var train = State.Trains.Values.Single();
        var line = State.Railways[train.Line];
        var source = State.Buildings[line.From];
        var sale = State.Treaties[contract];
        float fuel = LocalStock(source, Resource.Fuel), iron = LocalStock(source, Resource.Iron);
        double budget = State.Nations[1].Treasury;
        State.Tick = ticks - 1;
        if (!DispatchTreatyTrain(sale, Resource.Iron, 3)) throw new InvalidOperationException("Dry crossing refused an export.");
        while (Day < 3) { State.Tick++; AdvanceTrains(); }
        float stopped = train.Distance;
        if (!train.Moving || stopped <= 0 || stopped >= line.Length / 2 || train.Load != 3 ||
            FloodAt(TrainLocation(train)) || sale.DutiesRetained != 0)
            throw new InvalidOperationException("The loaded train did not stop before the flooded span.");
        var reload = Load(Rules, Save());
        var recalled = Load(Rules, Save());
        var permit = recalled.State.Treaties.Values.Single(t => t.Kind == TreatyKind.FreightAccess);
        if (!recalled.RevokeTreaty(1, permit.Id)) throw new InvalidOperationException("Crossing permit revocation failed.");
        foreach (var game in new[] { this, reload, recalled })
        {
            var engine = game.State.Trains[train.Id];
            while (game.Day < 6 && engine.TreatyId != 0)
            {
                game.State.Tick++;
                game.AdvanceTrains();
                game.DispatchTrains();
                if (game.Day < 5 && engine.Distance != stopped) throw new InvalidOperationException("Train crossed floodwater.");
            }
            bool returned = game == recalled;
            var agreement = game.State.Treaties[contract];
            var origin = game.State.Buildings[line.From];
            if (engine.Load != 0 || engine.TreatyId != 0 || engine.Returning ||
                game.LocalStock(origin, Resource.Fuel) != fuel - 2 * RailFuel(line.Length) ||
                game.LocalStock(origin, Resource.Iron) != iron - (returned ? 0 : 3) ||
                game.LocalStock(game.State.Buildings[line.To], Resource.Iron) != (returned ? 0 : 3) ||
                agreement.DutiesRetained != (returned ? 0 : 1) || game.State.Nations[1].Treasury != budget - (returned ? 0 : 4))
                throw new InvalidOperationException($"Bad cargo, duty or fuel balance after flooding. Revoked {returned}, {engine.Status}.");
        }
        if (Save() != reload.Save()) throw new InvalidOperationException("Flooded rail journey diverged after reload.");
        Console.WriteLine("Interrupted export · blocked before water, one fuel debit, paid once or returned unpaid after permit loss.");
    }

    private void CheckDryBypass(int ticks)
    {
        var line = State.Railways.Values.Single();
        var from = State.Buildings[line.From];
        var to = State.Buildings[line.To];
        to.Nation = 0;
        var relay = AddBuilding(0, BuildingKind.FreightStation, from.Position + new Point(11, -14), 1);
        State.RoadRevision++;
        string? problem = BuildRail(0, relay.Id, from.Id) ?? BuildRail(0, to.Id, relay.Id);
        if (problem != null) throw new InvalidOperationException($"Cannot lay bypass. {problem}");
        foreach (var span in State.Railways.Values) span.Construction = 1;
        State.Tick = ticks;
        if (DispatchTrack(line)?.Via != relay.Id) throw new InvalidOperationException("Missing dry bypass.");
        State.Weather.Add(33, new WeatherIncident(33, 0, WeatherHazard.Flood, Day, Day + 1, Day + 2,
            BuildingEntrance(relay), .2f, relay.Id));
        State.Tick += ticks;
        if (DispatchTrack(line) != null) throw new InvalidOperationException("A flooded bypass stayed open.");
        State.Tick += 2 * ticks;
        if (DispatchTrack(line) != line) throw new InvalidOperationException("The direct track did not reopen.");
        Console.WriteLine("Domestic freight · dry two-span bypass, second flooded platform, normal service restored.");
    }

    private void CheckSeaFallback(int contract, int ticks)
    {
        // The same two countries have stocked coastal terminals and a crew,
        // but no idle carrier. The contract does not request sea preference.
        Building Port(int nation, Point? departure)
        {
            var shore = Enumerable.Range(0, 600).Select(i => State.Nations[nation].Capital +
                Point.Polar(i * 2.399963f, 20 + MathF.Sqrt(i) * 4)).First(p =>
                Terrain.Walkable(p) && Berth(p) is Point water && State.Buildings.Values.All(b => p.DistanceTo(b.Position) > 8) &&
                (departure is null || (departure.Value.DistanceTo(water) > 40 && Water.Route(departure.Value, water).Count > 0)));
            var dock = AddBuilding(nation, BuildingKind.Dock, shore, 1);
            dock.Inventory = new float[Nation.ResourceCount];
            return dock;
        }
        var sender = Port(0, null);
        Point berth = Berth(sender.Position)!.Value;
        var receiver = Port(1, berth);
        sender.Inventory![(int)Resource.Iron] = 3;
        State.Nations[0].Stock[(int)Resource.Iron] += 3;
        State.Nations[0].Computer = false;
        var ship = new Vessel { Id = State.NextId++, Kind = VesselKind.CargoShip, HomePort = sender.Id,
            Position = berth, Health = Rules.Vessels[VesselKind.CargoShip].Health };
        ship.Crew = Enumerable.Range(0, Rules.Vessels[ship.Kind].Crew).Select(_ =>
        {
            var crew = AddCitizen(0, berth, 30);
            crew.Embarked = ship.Id;
            return crew.Id;
        }).ToArray();
        State.Vessels.Add(ship.Id, ship);
        foreach (var person in State.Citizens.Values.Where(p => p.Nation == 0 && p.Workplace == 0 && p.Embarked == 0))
            person.WorkOrder = WorkerOrder.Hold;
        State.RoadRevision++;
        RefreshPeople();
        State.Tick = ticks;
        State.Weather.Add(31, new(31, 1, WeatherHazard.Storm, 3, 5, 8, receiver.Position, .25f, receiver.Id));
        var sale = State.Treaties[contract];
        var dry = Load(Rules, Save());
        dry.State.Weather.Clear();
        dry.DispatchCommercialCargo(dry.State.Treaties[contract]);
        if (dry.State.Trains.Values.Single().Load != 3) throw new InvalidOperationException("The dry control did not use rail.");
        DispatchCommercialCargo(sale);
        if (!ship.Moving || ship.Hold[(int)Resource.Iron] != 3 || LocalStock(sender, Resource.Iron) != 0 ||
            State.Trains.Values.Single().Load != 0 || sale.DutiesRetained != 0)
            throw new InvalidOperationException("The rail flood did not switch the iron shipment to a single merchant ship.");
        var calm = Load(Rules, Save());
        calm.State.Weather.Remove(31);
        int Sail(Simulation game)
        {
            while (game.Day < 12 && game.State.Treaties[contract].SeaDeliveries == 0)
            {
                game.State.Tick++;
                game.AdvanceVessels(false);
            }
            return (int)game.Tick - ticks;
        }
        int direct = Sail(calm);
        var mirror = Load(Rules, Save());
        int storm = Sail(this);
        if (storm <= direct || Sail(mirror) != storm || Save() != mirror.Save() || sale.SeaDeliveries != 1 ||
            sale.DutiesRetained != 1 || sale.IronDelivered != 3 || LocalStock(receiver, Resource.Iron) != 3)
            throw new InvalidOperationException($"Mismatched storm sailing or payment. Calm {direct}, storm {storm}, deliveries {sale.SeaDeliveries}.");
        Console.WriteLine($"Rail to sea fallback · one paid shipment, calm {direct} ticks, storm {storm} ticks, loaded replay matched.");
    }
}
