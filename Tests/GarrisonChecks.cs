namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static void VerifyGuardYield(Balance rules, bool local)
    {
        var sim = New(rules, 42, world: new WorldSettings(LocalStores: local), allComputer: true);
        var nation = sim.State.Nations[0];
        var yard = sim.AddBuilding(0, BuildingKind.Barracks, nation.Capital + new Point(10, 0), 1);
        sim.State.RoadRevision++;
        var crew = sim.State.Citizens.Values.Where(c => c.Nation == 0).ToArray();
        var walker = crew[0];
        var guard = crew[1];
        sim.State.Tick = rules.TickRate * 16L * CampaignDate.DaysPerYear;
        walker.RestedDay = sim.Day - CampaignDate.DaysPerYear;
        walker.Position = sim.BuildingEntrance(yard) + new Point(0, 1.1f);
        var home = sim.HomePosition(sim.State.Buildings[walker.Home], walker.Id);
        sim.FollowRoute(walker, home, [home]);
        walker.Activity = Activity.GoingHome;
        walker.TrafficWait = 23;
        guard.Unit = UnitKind.Infantry;
        guard.Rations = rules.Meal * 2;
        guard.Activity = Activity.Guarding;
        guard.Order = Order.Hold;
        var start = guard.Position = guard.OrderPoint = walker.Position + new Point(.5f, 0);
        void Hold()
        {
            sim.OpenServiceLane(nation, [yard], crew);
            if (guard.Moving || guard.Order != Order.Hold || walker.Destination != home)
                throw new InvalidOperationException("Premature guard movement or lost civilian order.");
        }
        // Ordinary service orders have a separate threshold of three.
        // Only test the short-distance fallback at the 24-step boundary.
        if (sim.OpenHomewardLane(nation, [yard], crew))
            throw new InvalidOperationException("A brief wait triggered the homeward fallback.");
        walker.TrafficWait = 24;
        walker.RestedDay++;
        Hold();
        walker.RestedDay--;
        guard.ManualMilitaryOrder = true;
        Hold();
        guard.ManualMilitaryOrder = false;
        guard.JoiningCompany = 1;
        Hold();
        guard.JoiningCompany = 0;
        walker.PendingTasks = [new WorkerTask(home)];
        Hold();
        walker.PendingTasks = null;
        if (local)
        {
            guard.Rations = 0;
            Hold();
            guard.Rations = rules.Meal * 2;
        }
        var replay = Load(rules, sim.Save());
        foreach (var copy in new[] { sim, replay })
        {
            var actors = crew.Select(p => copy.State.Citizens[p.Id]).ToArray();
            copy.OpenServiceLane(copy.State.Nations[0], [copy.State.Buildings[yard.Id]], actors);
            var moving = actors[1];
            var destination = moving.Destination;
            if (moving.Position != start || moving.Order != Order.Move || moving.Path.Count != 1 ||
                start.DistanceTo(destination) is < 1.49f or > 2.76f || destination.DistanceTo(walker.Position) < 1.4f ||
                !copy.Navigation.Clear(start, destination, copy.TravelBarrier(0)) ||
                actors[0].Destination != home || actors[0].RestedDay != sim.Day - CampaignDate.DaysPerYear)
                throw new InvalidOperationException("Guards should walk a short clear route and leave the original trip intact.");
        }
        if (sim.Save() != replay.Save()) throw new InvalidOperationException("The guard yielded differently on reload.");
    }

    // A carrier may have priority and still have no usable distant guard
    // post. This must not suppress a short step for an adjacent commuter.
    private static void VerifyOccupiedPosts(Balance rules, bool local)
    {
        var sim = New(rules, 42, world: new WorldSettings(LocalStores: local), allComputer: true);
        var nation = sim.State.Nations[0];
        var yard = sim.AddBuilding(0, BuildingKind.Barracks, nation.Capital + new Point(10, 0), 1);
        sim.State.RoadRevision++;
        var crew = sim.State.Citizens.Values.Where(c => c.Nation == 0).Take(3).ToArray();
        var (walker, guard, carrier) = (crew[0], crew[1], crew[2]);
        sim.State.Tick = rules.TickRate * 16L * CampaignDate.DaysPerYear;
        walker.RestedDay = sim.Day - CampaignDate.DaysPerYear;
        walker.Position = sim.BuildingEntrance(yard) + new Point(0, 1.1f);
        var home = sim.HomePosition(sim.State.Buildings[walker.Home], walker.Id);
        sim.FollowRoute(walker, home, [home]);
        walker.Activity = Activity.GoingHome;
        walker.TrafficWait = 24;
        guard.Unit = UnitKind.Infantry;
        guard.Rations = rules.Meal * 2;
        guard.Activity = Activity.Guarding;
        guard.Order = Order.Hold;
        var start = guard.Position = guard.OrderPoint = walker.Position + new Point(.5f, 0);
        carrier.Position = walker.Position + new Point(-.7f, 1);
        carrier.Cargo = 4;
        carrier.CargoKind = Resource.Stone;
        carrier.Activity = Activity.Hauling;
        carrier.TrafficWait = 12;
        carrier.Storehouse = carrier.Home;
        carrier.NextAction = 0;
        var posts = Enumerable.Range(0, 24).Select(i => new Citizen
        {
            Id = 10000 + i, Nation = nation.Id, Health = 100,
            Position = yard.Position + Point.Polar((i + guard.Id % 24) * 2.399963f, 6.5f + i % 4)
        }).ToArray();
        var replay = Load(rules, sim.Save());
        foreach (var game in new[] { sim, replay })
        {
            var people = crew.Select(c => game.State.Citizens[c.Id]).Concat(posts).ToArray();
            var defender = people[1];
            game.OpenServiceLane(game.State.Nations[0], [game.State.Buildings[yard.Id]], people);
            if (defender.Position != start || !defender.Moving || defender.Order != Order.Move ||
                defender.Destination.DistanceTo(start) is < 1.49f or > 2.76f ||
                people[0].Destination != home || people[2].Cargo != 4 || people[2].Storehouse != carrier.Home)
                throw new InvalidOperationException("A full ring of posts suppressed a safe guard step or changed a civilian order.");
            foreach (var person in people) game._steps.Add(person);
            for (int i = 0; i < 30 && defender.Moving; i++) game.Move(defender, game.Step);
            if (defender.Moving || defender.Position.DistanceTo(start) < 1 ||
                people.Where(p => p != defender).Any(p => p.Position.DistanceTo(defender.Position) < .45f))
                throw new InvalidOperationException("Guard could not reach the open space.");
        }
        if (sim.Save() != replay.Save()) throw new InvalidOperationException("Guard post fallback diverged after reload.");
        Console.WriteLine($"Occupied guard posts verified carrier priority, a short walk and reload. Local stores {local}.");
    }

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
            VerifyGuardYield(rules, local);
            VerifyOccupiedPosts(rules, local);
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
        Console.WriteLine("Independent posts, safe guard movement, return trips, protected orders, ration checks, small crews and reload passed.");
    }
}
