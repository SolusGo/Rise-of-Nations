namespace Sovereign.Core;

public sealed partial class Simulation
{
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
