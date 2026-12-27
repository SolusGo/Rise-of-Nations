namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifyIndustrialFuel(Balance rules, bool player = false)
    {
        static void Check(bool ok, string reason)
        {
            if (!ok) throw new InvalidOperationException(reason);
        }

        rules.StartingCitizens = 30;
        rules.StartingStock[Resource.Food] = 700;
        rules.StartingStock[Resource.Gold] = 900;
        var game = New(rules, 42, allComputer: true, world: new WorldSettings(Nations: 2, LocalStores: true));
        var country = game.State.Nations[0];
        country.Research.Completed.UnionWith(["charcoal-ovens", "steelmaking", "rail-engineering"]);
        var hall = game.CourtSeat(country)!;
        var from = Build(BuildingKind.FreightStation, 8, 9);
        var to = Build(BuildingKind.FreightStation, 30, 9);
        var source = Build(BuildingKind.CharcoalKiln, -3, 10);
        var factory = Build(BuildingKind.Foundry, 30, 18);
        var warehouse = Build(BuildingKind.Warehouse, 55, 2);
        Stock(warehouse, Resource.Tools, 65);
        Stock(from, Resource.Steel, 65);
        Stock(factory, Resource.Iron, 85);
        Stock(source, Resource.Fuel, 80);
        Stock(to, Resource.Fuel, 3);
        Stock(from, Resource.Food, 130);
        Stock(to, Resource.Food, 130);
        Stock(factory, Resource.Food, 70);
        foreach (var site in new[] { from, to, factory })
        {
            site.MinimumWorkers = 1;
            var person = game.IdleWorkers(0).First(c => c.Id != country.Leader?.Citizen);
            person.Workplace = site.Id;
            person.Position = game.BuildingEntrance(site);
            person.Activity = Activity.Working;
        }
        game.RefreshPeople();
        game.RefreshAssignments();
        var sites = game.State.Buildings.Values.Where(b => b.Nation == 0).ToArray();
        var people = game.State.Citizens.Values.Where(p => p.Nation == 0).ToArray();
        var survey = game.SurveyRail(0, from.Id, to.Id);
        Check(survey.Problem == null, $"Bad rail survey {survey.Problem}");
        if (player)
        {
            country.Computer = false;
            Stock(from, Resource.Tools, 25);
            Check(game.BuildRail(0, from.Id, to.Id) == null, "Player could not pay for railway");
            var line = game.State.Railways.Values.Single();
            line.Construction = 1;
            Check(game.CommissionTrain(0, line.Id, Resource.Fuel, 3) == null, "Player could not commission engine");
            int engine = game.State.Trains.Keys.Single();
            var snapshot = game.Save();
            CheckStationRepair(rules, snapshot, line.Id, warehouse.Id);
            var links = game.StationLinks(0, engine).ToArray();
            var delivery = links.Single(l => l.Site == factory.Id);
            Check(links.Single(l => l.Site == source.Id).Loading && !delivery.Loading &&
                delivery.Stop.Reserve >= 2 * RailFuel(line.Length) && delivery.Available == 0 &&
                !game.StationLinks(1, engine).Any() && game.ConnectStation(1, engine, factory.Id) != null &&
                game.ConnectStation(0, engine, warehouse.Id) != null && game.Save() == snapshot, "Unsafe preview");
            var idle = game.AvailableHousingBuilders(0, 0).Where(c => c.Id != country.Leader?.Citizen).ToArray();
            foreach (var worker in idle) worker.WorkOrder = WorkerOrder.Hold;
            Check(game.ConnectStation(0, engine, source.Id) != null, "Held worker reassigned");
            idle[0].WorkOrder = WorkerOrder.Automatic;
            idle[0].Resupply = new(from.Id, 1);
            Check(game.ConnectStation(0, engine, source.Id) != null, "Took a military carrier");
            idle[0].Resupply = null;
            idle[0].Supply = new() { Source = from.Id, Site = factory.Id };
            Check(game.ConnectStation(0, engine, source.Id) != null, "Took a construction carrier");
            idle[0].Supply = null;
            idle[1].WorkOrder = WorkerOrder.Automatic;
            Check(game.ConnectStation(0, engine, source.Id) == null && game.ConnectStation(0, engine, factory.Id) == null &&
                game.ConnectStation(0, engine, source.Id) != null, "Missing or duplicate carrier");
            idle[2].WorkOrder = WorkerOrder.Automatic;
            Check(game.ConnectStation(0, engine, factory.Id) != null && idle[2].Freight == null,
                "Added a second delivery with spare labour");
            var assigned = game.StationLinks(0, engine).ToArray();
            Check(assigned.All(l => l.Dedicated) && assigned.Select(l => l.Carrier).Distinct().Count() == 2, "Missing connections");
            var carrier = game.State.Citizens[assigned.Single(l => !l.Loading).Carrier];
            var order = carrier.Freight!;
            Simulation? copy = null;
            for (int i = 0; i < rules.TickRate * 240; i++)
            {
                game.Advance();
                copy?.Advance();
                if (order.Loaded && copy == null)
                {
                    Check(game.LocalStock(to, Resource.Fuel) >= order.Reserve &&
                        game.EndFreightRoute(0, carrier.Id) && order.FinishTrip && carrier.Cargo > 0, "Took engine fuel or discarded cargo");
                    copy = Load(rules, game.Save());
                }
                if (carrier.Freight == null && factory.Factory?.Batches > 0) break;
            }
            Check(copy != null && game.Save() == copy.Save() && game.State.Trains[engine].Delivered > 0 &&
                carrier.Freight == null && carrier.Cargo == 0 && carrier.WorkOrder == WorkerOrder.Hold &&
                order.Delivered > 0 && factory.Factory?.Batches > 0, $"Station transfer failed. {game.State.Trains[engine].Status}, " +
                $"factory {game.FactoryStatus(factory)}, delivered {order.Delivered}, stock {game.LocalStock(from, Resource.Fuel)} / {game.LocalStock(to, Resource.Fuel)}");
            Console.WriteLine($"Manual connection delivered {order.Delivered} fuel. Loaded cancellation, reload and steel production passed.");
            return;
        }
        Check(game.AvailableNearby(0, Resource.Tools, survey.Path[0]) == 0, "Workshop tools were not distant.");
        bool Order() => game.TryIndustrialRail(country, sites, people, source, factory, Resource.Fuel, 3);
        source.Inventory![(int)Resource.Fuel] = 19;
        country.Stock[(int)Resource.Fuel] -= 61;
        Check(!Order() && people.All(p => p.Freight == null), "A short kiln supply should stay on the road");
        source.Inventory[(int)Resource.Fuel] += 61;
        country.Stock[(int)Resource.Fuel] += 61;
        Check(!Order() && game.State.Railways.Count == 0 &&
            people.Count(p => p.Freight is { Material: Resource.Tools, RailWorks: true } job && job.Destination == from.Id) == 1,
            "The first order should fetch tools, not build track remotely");
        Check(!Order() && people.Count(p => p.Freight != null) == 1, "Duplicate works carrier");
        var replay = Load(rules, game.Save());
        bool cargo = false, transferred = false;
        int batches = 0;
        for (int tick = 0; tick < rules.TickRate * 420; tick++)
        {
            game.Advance();
            replay.Advance();
            if (game.Tick % rules.TickRate == 0)
                Check(game.Save() == replay.Save(), $"Rail works replay diverged at tick {game.Tick}");
            if (!cargo && game.State.Trains.Values.Any(t => t.Material == Resource.Fuel && t.Moving && t.Load > 0))
            {
                cargo = true;
                replay = Load(rules, game.Save());
            }
            if (!transferred && cargo && people.Any(p => p.Freight is { Material: Resource.Fuel, Delivered: > 0 } trip &&
                    trip.Origin == to.Id && trip.Destination == factory.Id))
            {
                transferred = true;
                batches = factory.Factory?.Batches ?? 0;
            }
            if (transferred && factory.Factory?.Batches > batches) break;
        }
        var train = game.State.Trains.Values.FirstOrDefault(t => t.Material == Resource.Fuel);
        Check(people.All(p => p.Freight?.RailWorks != true), "Rail construction kept its tool carrier");
        Check(cargo && transferred && train is { Delivered: > 0 } && factory.Factory?.Batches > batches &&
            game.Save() == replay.Save(), $"Rail fuel failed. {game.State.Railways.Count} lines, train {train?.Status}, " +
            $"delivered {train?.Delivered}, transfer {transferred}, fuel at stops {game.LocalStock(from, Resource.Fuel)} / " +
            $"{game.LocalStock(to, Resource.Fuel)}, tools {game.LocalStock(from, Resource.Tools)}, " +
            $"kiln {game.LocalStock(source, Resource.Fuel)}, batches {factory.Factory?.Batches}");
        Console.WriteLine($"Distant tools, funded train and last mile passed. {train!.Delivered} fuel, " +
            $"{factory.Factory!.Batches} steel batches on day {game.Day}. Mid-load replay matched.");

        Building Build(BuildingKind kind, int x, int y)
        {
            var site = game.AddBuilding(0, kind, hall.Position + new Point(x, y), 1);
            site.Settlement = hall.Settlement;
            return site;
        }

        void Stock(Building site, Resource material, float amount)
        {
            site.Inventory ??= new float[Nation.ResourceCount];
            site.Inventory[(int)material] += amount;
            country.Stock[(int)material] += amount;
        }
    }
}
