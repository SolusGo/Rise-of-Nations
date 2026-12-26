namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static void VerifyLateInstructor(Balance rules, bool local)
    {
        var sim = New(rules, 42, world: new WorldSettings(LocalStores: local), allComputer: true);
        var person = sim.State.Citizens.Values.First(c => c.Nation == 0 && c.Home > 0);
        var yard = sim.AddBuilding(0, BuildingKind.Barracks, sim.State.Nations[0].Capital + new Point(10, 0), 1);
        sim.State.RoadRevision++;
        sim.State.Tick = (long)(10 * rules.TickRate * rules.SecondsPerDay);
        sim.Assign(person, yard);
        Point goal = sim.WorkPosition(yard, person);
        var start = person.Position = goal + new Point(0, 1.4f);
        sim.FollowRoute(person, goal, [goal]);
        person.Activity = Activity.GoingToWork;
        person.RestedDay = 1;
        person.TrafficWait = 24;
        bool TurnBack() => sim.LeaveQueue(person, new Point(0, -1), sim.TravelBarrier(0));
        person.PendingTasks = [new WorkerTask(goal)];
        if (TurnBack()) throw new InvalidOperationException("Interrupted a queued task at the last bend.");
        person.PendingTasks = null;
        person.Cargo = 1;
        if (TurnBack()) throw new InvalidOperationException("Interrupted a real delivery for rest.");
        person.Cargo = 0;
        person.WorkOrder = WorkerOrder.Hold;
        if (TurnBack()) throw new InvalidOperationException("Ignored a manual order.");
        person.WorkOrder = WorkerOrder.Automatic;
        if (!TurnBack() || person.Activity != Activity.GoingHome || person.Position != start ||
            person.Workplace != yard.Id || person.Destination != sim.HomePosition(sim.State.Buildings[person.Home], person.Id) ||
            !person.Moving || person.RestedDay != 1)
            throw new InvalidOperationException("An exhausted instructor needs a real route home without losing the post.");
    }

    internal static void VerifyGarrisonPosts(Balance rules)
    {
        foreach (bool local in new[] { false, true })
        {
            VerifyLateInstructor(rules, local);
            var sim = New(rules, 42, world: new WorldSettings(LocalStores: local), allComputer: true);
            var nation = sim.State.Nations[0];
            var yard = sim.AddBuilding(0, BuildingKind.Barracks, nation.Capital + new Point(10, 0), 1);
            sim.State.RoadRevision++;
            var people = sim.State.Citizens.Values.Where(c => c.Nation == 0).Take(5).ToArray();
            foreach (var p in people)
            {
                p.Unit = UnitKind.Infantry;
                p.Activity = Activity.Guarding;
                p.Order = Order.Hold;
                p.Rations = rules.Meal * 2;
                p.Position = p.OrderPoint = sim.BuildingEntrance(yard) + new Point((p.Id % 5 - 2) * .8f, .5f);
            }
            void CheckPosts()
            {
                sim.OpenServiceLane(nation, [yard], people);
                if (people.Any(c => c.Moving)) throw new InvalidOperationException("Guard ordered out of a protected post.");
            }
            nation.Computer = false;
            CheckPosts();
            nation.Computer = true;
            var guard = people[0];
            guard.ManualMilitaryOrder = true;
            CheckPosts();
            guard.ManualMilitaryOrder = false;
            guard.Company = 1;
            CheckPosts();
            guard.Company = 0;
            guard.ReturningToSafety = true;
            CheckPosts();
            guard.ReturningToSafety = false;
            guard.DeploymentRally = nation.Capital;
            CheckPosts();
            guard.DeploymentRally = null;
            if (local)
            {
                guard.Rations = 0;
                CheckPosts();
                guard.Rations = rules.Meal * 2;
            }
            var starts = people.ToDictionary(p => p.Id, p => p.Position);
            var replay = Load(rules, sim.Save());
            foreach (var copy in new[] { sim, replay })
            {
                var crew = people.Select(c => copy.State.Citizens[c.Id]).ToArray();
                var buildings = new[] { copy.State.Buildings[yard.Id] };
                copy.OpenServiceLane(copy.State.Nations[0], buildings, crew);
                var soldier = crew.Single(c => c.Moving);
                var end = soldier.Destination;
                if (soldier.Order != Order.Move || soldier.Position != starts[soldier.Id] ||
                    end.DistanceTo(yard.Position) is < 6 or > 11 || copy.Borders.OwnerAt(end) != 0 ||
                    copy.BlocksMovement(0, end) || copy.Paving.SpeedAt(end) > 1)
                    throw new InvalidOperationException("Invalid guard post or instant repositioning.");
                var last = soldier.Position;
                foreach (var leg in soldier.Path)
                {
                    if (!copy.Navigation.Clear(last, leg, copy.TravelBarrier(0)))
                        throw new InvalidOperationException("Guard route crosses an obstacle.");
                    last = leg;
                }
                copy.OpenServiceLane(copy.State.Nations[0], buildings, crew);
                if (crew.Count(c => c.Moving) != 1) throw new InvalidOperationException("The last four guards should hold.");
            }
            if (replay.Save() != sim.Save()) throw new InvalidOperationException("Garrison planning diverged on reload.");
        }
        Console.WriteLine("Independent garrison posts, protected orders, ration checks, small crews and reload passed.");
    }
}
