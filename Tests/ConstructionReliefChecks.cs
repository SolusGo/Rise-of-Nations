namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifyHarvestEntrance(Balance rules)
    {
        foreach (bool local in new[] { false, true })
        {
            var game = New(rules, 42, world: new WorldSettings(LocalStores: local), allComputer: true);
            game.State.Tick = (long)(8 * rules.TickRate * rules.SecondsPerDay);
            var owner = game.State.Nations[0];
            var hall = game.State.Buildings.Values.Single(b => b.Nation == 0 && b.Kind == BuildingKind.TownHall);
            var carrier = game.State.Citizens.Values.First(c => c.Nation == 0 && c.Id % 7 == 3);
            carrier.Cargo = 4;
            carrier.CargoKind = Resource.Food;
            carrier.Activity = Activity.Hauling;
            carrier.Storehouse = hall.Id;
            carrier.WorkOrder = WorkerOrder.Automatic;
            carrier.RestedDay = game.Day - 8;
            carrier.NextAction = 0;
            var start = game.Entrance(hall, carrier.Id + 1);
            carrier.Position = start;
            var goal = game.Entrance(hall, carrier.Id);
            game.FollowRoute(carrier, goal, [goal]);
            carrier.TrafficWait = 8;
            var blocker = game.State.Citizens.Values.First(c => c.Nation == 0 && c.Id != carrier.Id);
            blocker.Position = Point.Lerp(carrier.Position, goal, .6f);
            if (carrier.Position.DistanceTo(goal) <= .7f || !game.AtHarvestEntrance(carrier))
                throw new InvalidOperationException("A different unloading position should be in reach.");
            string save = game.Save();
            foreach (string scenario in new[] { "player", "reserved", "queued", "manual", "paused", "counted",
                         "wood", "far", "destroyed", "foreign", "detour", "inside", "rested", "other row" })
            {
                var sim = Load(rules, save);
                var c = sim.State.Citizens[carrier.Id];
                var depot = sim.State.Buildings[hall.Id];
                switch (scenario)
                {
                    case "player": sim.State.Nations[0].Computer = false; break;
                    case "reserved": c.Reserved = true; break;
                    case "rested": c.RestedDay++; break;
                    case "queued": c.PendingTasks = [new WorkerTask(owner.Capital)]; break;
                    case "manual": c.WorkOrder = WorkerOrder.Gather; break;
                    case "paused": sim.State.Nations[0].Administration.Paused = true; break;
                    case "counted": c.CargoAlreadyCounted = true; break;
                    case "wood": c.CargoKind = Resource.Wood; break;
                    case "far": c.Position += new Point(0, .8f); break;
                    case "destroyed": depot.Health = 0; break;
                    case "foreign": depot.Nation = 1; break;
                    case "detour": c.Destination = owner.Capital; break;
                    case "inside": c.Position = owner.Capital; break;
                    case "other row": c.Position = sim.Entrance(depot, 20); break;
                }
                if (sim.AtHarvestEntrance(c)) throw new InvalidOperationException($"Invalid unloading for {scenario}.");
            }
            var mirror = Load(rules, save);
            foreach (var sim in new[] { game, mirror })
            {
                var c = sim.State.Citizens[carrier.Id];
                float stock = sim.State.Nations[0].Amount(Resource.Food);
                sim._steps.Clear();
                sim._steps.Add(c);
                sim._steps.Add(sim.State.Citizens[blocker.Id]);
                sim._steps.FinishCensus();
                sim.Move(c, sim.Step);
                if (c.Moving || c.Position != start || c.Cargo != 4 ||
                    sim.State.Nations[0].Amount(Resource.Food) != stock)
                    throw new InvalidOperationException("A blocked carrier must reach the slot before unloading.");
                sim.Civilian(c, sim.Step);
                if (c.Moving || c.Cargo != 0 || sim.State.Nations[0].Amount(Resource.Food) != stock + 4)
                    throw new InvalidOperationException("A harvest at the depot was not credited once.");
            }
            if (game.Save() != mirror.Save()) throw new InvalidOperationException("Unloading diverged after reload.");
        }
        Console.WriteLine("Alternate farm unloading slots, clear approaches, actual stock and reload passed.");
    }

    internal static void VerifyConstructionRelief(Balance rules)
    {
        foreach (bool local in new[] { false, true })
        {
            var sim = New(rules, 42, world: new WorldSettings(LocalStores: local), allComputer: true);
            var country = sim.State.Nations[0];
            country.ConstructionAutomation = true;
            var site = sim.AddBuilding(0, BuildingKind.House, country.Capital + new Point(11, 0), .3f);
            site.AutoStaffConstruction = true;
            site.MaximumWorkers = 1;
            var group = sim.State.Citizens.Values.Where(c => c.Nation == 0 && c.Id != country.Leader?.Citizen).Take(3).ToList();
            foreach (var c in group)
            {
                c.Activity = Activity.Idle;
                c.Age = 25;
                c.WorkOrder = WorkerOrder.Automatic;
                c.Position = country.Capital + new Point(1, 8);
            }
            var waiting = group[0];
            var ready = group[1];
            ready.Position = sim.WorkPosition(site, ready);
            sim.Assign(waiting, site);
            sim.FollowRoute(waiting, ready.Position, [ready.Position]);
            waiting.TrafficWait = 8;
            waiting.Activity = Activity.GoingToWork;
            string saved = sim.Save();

            foreach (string scenario in new[] { "replace", "returning", "working", "manual", "queued", "reserved",
                         "cargo", "supplies", "recent", "distant", "paused", "disabled", "player", "blocked" })
            {
                var branch = Load(rules, saved);
                var nation = branch.State.Nations[0];
                var house = branch.State.Buildings[site.Id];
                var team = group.Select(c => branch.State.Citizens[c.Id]).ToList();
                switch (scenario)
                {
                    case "returning": team[0].Activity = Activity.GoingHome; break;
                    case "working":
                        house.MaximumWorkers = 2;
                        branch.Assign(team[2], house);
                        team[2].Activity = Activity.Building;
                        break;
                    case "manual": team[0].WorkOrder = WorkerOrder.Build; break;
                    case "queued": team[1].PendingTasks = [new WorkerTask(nation.Capital)]; break;
                    case "reserved": team[1].Reserved = true; break;
                    case "cargo": team[1].Cargo = 2; break;
                    case "supplies": team[0].Supply = new() { Site = house.Id, Quantity = 8 }; break;
                    case "recent": team[0].TrafficWait = 7; break;
                    case "distant": team[1].Position = team[0].Position; break;
                    case "paused": nation.Administration.Paused = true; break;
                    case "disabled": nation.ConstructionAutomation = false; break;
                    case "player": nation.Computer = false; break;
                    case "blocked": house.BlockAutomaticCrew = true; break;
                }
                var before = branch.Save();
                var replay = Load(rules, before);
                branch.RelieveBlockedConstruction(nation, [house], team);
                if (scenario is not ("replace" or "returning"))
                {
                    if (branch.Save() != before)
                        throw new InvalidOperationException($"Construction relief changed a protected {scenario}.");
                    continue;
                }
                foreach (var run in new[] { branch, replay })
                {
                    var crew = group.Select(c => run.State.Citizens[c.Id]).ToList();
                    var plot = run.State.Buildings[site.Id];
                    if (run == replay) run.RelieveBlockedConstruction(run.State.Nations[0], [plot], crew);
                    if (crew[0].Workplace != 0 || crew[1].Workplace != plot.Id || run.Workers(plot.Id) != 1 ||
                        crew[1].Position != ready.Position || plot.Progress != site.Progress ||
                        crew[0].Moving != (scenario == "returning"))
                        throw new InvalidOperationException("Invalid site exchange, lost trip home or instant construction.");
                    run.BuildAt(crew[1], plot, run.Step);
                    if (plot.Progress <= site.Progress || crew[1].Activity != Activity.Building)
                        throw new InvalidOperationException("The replacement could not work at the site.");
                }
                if (branch.Save() != replay.Save()) throw new InvalidOperationException("Crew exchange diverged after reload.");
            }
        }
        Console.WriteLine("On-site builder relief, protected crews, return route, physical work and reload passed.");
    }
}
