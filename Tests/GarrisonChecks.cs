namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static void VerifyHomewardGoal(Balance rules, bool local)
    {
        var game = New(rules, 42, world: new WorldSettings(LocalStores: local), allComputer: true);
        var person = game.State.Citizens.Values.First(p => p.Nation == 0);
        var old = game.State.Buildings[person.Home];
        var house = game.AddBuilding(0, BuildingKind.House, old.Position + new Point(-18, 0), 1);
        person.Position = old.Position + new Point(0, 10);
        person.Activity = Activity.GoingHome;
        person.WorkOrder = WorkerOrder.Automatic;
        game.State.Tick = (long)(rules.TickRate * rules.SecondsPerDay * 10);
        person.RestedDay = 1;
        var start = person.Position;
        Point former = game.HomePosition(old, person.Id);
        game.FollowRoute(person, former, [former]);
        game.ChangeResidence(person, house);
        var saved = game.Save();
        var loaded = Load(rules, saved);
        if (loaded.Save() != saved) throw new InvalidOperationException("Reading an old address rewrote the save.");
        foreach (var run in new[] { game, loaded })
        {
            var walker = run.State.Citizens[person.Id];
            for (int i = 0; i < rules.TickRate && walker.Destination == former; i++)
            {
                run.State.Tick++;
                run.AdvanceMovement(Math.Min(4, rules.TickRate));
            }
            if (walker.Destination != run.HomePosition(run.State.Buildings[house.Id], walker.Id) ||
                walker.RouteRoadRevision != run.State.RoadRevision || !walker.Moving ||
                walker.Position.DistanceTo(start) > run.BaseTravelSpeed(walker) + .01f)
                throw new InvalidOperationException("A new address must use the normal movement and route budget.");
        }
        if (game.Save() != loaded.Save()) throw new InvalidOperationException("Home route diverged on load.");
        foreach (string mode in new[] { "order", "cargo", "queue", "door", "soldier", "reserved", "recent" })
        {
            var branch = Load(rules, saved);
            var walker = branch.State.Citizens[person.Id];
            switch (mode)
            {
                case "order": walker.WorkOrder = WorkerOrder.Hold; break;
                case "cargo": walker.Cargo = 3; break;
                case "queue": walker.PendingTasks = [new WorkerTask(start)]; break;
                case "door": walker.Destination = branch.BuildingEntrance(house); break;
                case "soldier": walker.Unit = UnitKind.Infantry; break;
                case "reserved": walker.Reserved = true; break;
                case "recent": walker.RestedDay = branch.Day - 1; break;
            }
            var target = walker.Destination;
            branch.CheckHomewardGoal(walker);
            if (walker.Destination != target || walker.RouteRoadRevision != branch.State.RoadRevision)
                throw new InvalidOperationException($"Address correction overrode a protected {mode}.");
        }
        Console.WriteLine($"Changed home, protected routes and reload passed. Local stores {local}.");
    }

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
        // A full apron can justify earlier action for a year-old queue.
        // Only the nearby guard can move. The others have explicit orders.
        var packed = Load(rules, sim.Save());
        var group = new List<Citizen> { packed.State.Citizens[walker.Id], packed.State.Citizens[guard.Id] };
        group[0].TrafficWait = 3;
        for (int i = 0; i < 7; i++)
        {
            var posted = packed.AddCitizen(0, yard.Position + new Point(-3, i - 3), 30);
            posted.Unit = UnitKind.Infantry;
            posted.Activity = Activity.Guarding;
            posted.ManualMilitaryOrder = true;
            group.Add(posted);
        }
        var market = Load(rules, packed.Save());
        var shop = market.State.Buildings[yard.Id];
        shop.Kind = BuildingKind.Marketplace;
        market.State.RoadRevision++;
        var crowd = group.Select(c => market.State.Citizens[c.Id]).ToArray();
        if (!market.OpenHomewardLane(market.State.Nations[0], [shop], crowd) || !crowd[1].Moving ||
            crowd.Skip(2).Any(c => c.Moving) || crowd[0].Destination != home)
            throw new InvalidOperationException("A crowded market did not protect manual posts or let a guard yield.");
        if (!packed.OpenHomewardLane(packed.State.Nations[0], [packed.State.Buildings[yard.Id]], group.ToArray()) ||
            !group[1].Moving || group.Skip(2).Any(c => c.Moving) || group[0].Destination != home)
            throw new InvalidOperationException("A crowded garrison must clear a route without changing manual posts.");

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

    private static void VerifyFinalApproach(Balance rules, bool local)
    {
        var sim = New(rules, 42, world: new WorldSettings(LocalStores: local), allComputer: true);
        var country = sim.State.Nations[0];
        var crew = sim.State.Citizens.Values.Where(c => c.Nation == 0 && c.Id != country.Leader?.Citizen).ToArray();
        var walker = crew[0];
        var neighbour = crew[1];
        var guard = crew[2];
        var home = sim.State.Buildings[walker.Home];
        Point door = sim.BuildingEntrance(home);
        sim.State.Tick = (long)(rules.TickRate * rules.SecondsPerDay * 30);
        sim.State.LastDay = sim.Day;

        // A long detour can pass through the final post en route to the
        // next bend. Do not alter a player's route or a company formation.
        guard.Unit = UnitKind.Archer;
        guard.Order = Order.Move;
        guard.Activity = Activity.Marching;
        var at = door + new Point(8, 3);
        guard.OrderPoint = at + new Point(.55f, 0);
        void PassPost()
        {
            guard.Position = at;
            sim.FollowRoute(guard, guard.OrderPoint, [at + new Point(0, 2), guard.OrderPoint]);
            sim.Move(guard, sim.Step);
        }
        guard.ManualMilitaryOrder = true;
        PassPost();
        if (!guard.Moving) throw new InvalidOperationException("Altered a manual detour.");
        guard.ManualMilitaryOrder = false;
        guard.Company = 1;
        PassPost();
        if (!guard.Moving) throw new InvalidOperationException("Altered a formation.");
        guard.Company = 0;
        PassPost();
        if (guard.Moving || guard.Position != at || guard.Position.DistanceTo(guard.OrderPoint) > ArrivalRadius)
            throw new InvalidOperationException("Walked away from an already reached post.");

        walker.RestedDay = sim.Day - CampaignDate.DaysPerYear;
        walker.Activity = Activity.GoingHome;
        walker.Position = door + new Point(2.35f, .3f);
        sim.FollowRoute(walker, door, [door]);
        walker.TrafficWait = 12;
        neighbour.Position = walker.Position + new Point(-.55f, 0);
        neighbour.Workplace = 0;
        neighbour.Activity = Activity.Idle;
        var start = neighbour.Position;
        bool Yield() => sim.OpenHomewardLane(country, [home], [walker, neighbour]);
        neighbour.PendingTasks = [new WorkerTask(door)];
        if (Yield()) throw new InvalidOperationException("A queued order was interrupted.");
        neighbour.PendingTasks = null;
        neighbour.WorkOrder = WorkerOrder.Hold;
        if (Yield()) throw new InvalidOperationException("A manual hold was interrupted.");
        neighbour.WorkOrder = WorkerOrder.Automatic;
        neighbour.Cargo = 1;
        if (Yield()) throw new InvalidOperationException("A carrier was interrupted.");
        neighbour.Cargo = 0;
        if (!Yield() || neighbour.Position != start || !neighbour.Moving || neighbour.Destination.DistanceTo(start) > 1.51f ||
            walker.Destination != door || walker.RestedDay == sim.Day)
            throw new InvalidOperationException("A free neighbour must take an ordinary step aside.");
        var copy = Load(rules, sim.Save());
        foreach (var game in new[] { sim, copy })
        {
            var resident = game.State.Citizens[walker.Id];
            var other = game.State.Citizens[neighbour.Id];
            game._steps.Add(resident);
            game._steps.Add(other);
            for (int i = 0; i < 12 && other.Moving; i++) game.AdvanceTraveler(other);
            var barrier = game.TravelBarrier(0);
            if (other.Moving || other.Position == start || !game.TrySharedEntrance(resident, new Point(-1, 0), barrier) ||
                resident.Destination == door || resident.Destination.DistanceTo(door) > SharedDoorReach ||
                resident.RestedDay == game.Day || !resident.Moving)
                throw new InvalidOperationException("Missing a physical path to a free spot by the door.");
            for (int i = 0; i < 12 && resident.Moving; i++) game.AdvanceTraveler(resident);
            game.Civilian(resident, game.Step);
            if (resident.RestedDay != game.Day || resident.Position.DistanceTo(door) > SharedDoorReach ||
                resident.Position.DistanceTo(other.Position) < .32f)
                throw new InvalidOperationException("Resident must walk to an open spot before resting.");
        }
        if (sim.Save() != copy.Save()) throw new InvalidOperationException("Changed the final approach on reload.");
        Console.WriteLine($"Crowded home, idle neighbour, order protections and guard arrival passed. Local stores {local}.");
    }

    private static void VerifyPassingResident(Balance rules, bool local)
    {
        var sim = New(rules, 42, world: new WorldSettings(LocalStores: local), allComputer: true);
        var nation = sim.State.Nations[0];
        var people = sim.State.Citizens.Values.Where(c => c.Nation == nation.Id && c.Id != nation.Leader?.Citizen).ToArray();
        var walker = people[0];
        var neighbour = people[1];
        var hall = sim.State.Buildings[neighbour.Home];
        var door = sim.BuildingEntrance(hall);
        var house = sim.AddBuilding(0, BuildingKind.House, door + new Point(-10, 0), 1);
        sim.State.Tick = (long)(rules.TickRate * rules.SecondsPerDay * 30);
        sim.State.LastDay = sim.Day;
        walker.Home = house.Id;
        walker.Activity = Activity.GoingHome;
        walker.Position = door + new Point(2.35f, .3f);
        var destination = sim.HomePosition(house, walker.Id);
        sim.FollowRoute(walker, destination, [door, destination]);
        walker.TrafficWait = 12;
        walker.RestedDay = sim.Day - CampaignDate.DaysPerYear + 1;
        neighbour.Position = walker.Position + new Point(-.55f, 0);
        neighbour.Workplace = 0;
        neighbour.Activity = Activity.Idle;
        sim.RefreshAssignments();
        bool Yield() => sim.OpenHomewardLane(nation, [hall, house], [walker, neighbour]);
        if (Yield()) throw new InvalidOperationException("Moved a resident for an ordinary commute.");
        walker.RestedDay--;
        neighbour.Position = walker.Position + new Point(.55f, 0);
        if (Yield()) throw new InvalidOperationException("Moved someone behind the walker.");
        neighbour.Position = walker.Position + new Point(-.55f, 0);
        neighbour.Workplace = hall.Id;
        if (Yield()) throw new InvalidOperationException("Interrupted a job along the route.");
        neighbour.Workplace = 0;
        neighbour.WorkOrder = WorkerOrder.Hold;
        if (Yield()) throw new InvalidOperationException("Interrupted a manual hold along the route.");
        neighbour.WorkOrder = WorkerOrder.Automatic;
        var before = neighbour.Position;
        var copy = Load(rules, sim.Save());
        if (!Yield() || !copy.OpenHomewardLane(copy.State.Nations[0], [copy.State.Buildings[hall.Id], copy.State.Buildings[house.Id]],
            [copy.State.Citizens[walker.Id], copy.State.Citizens[neighbour.Id]]) || sim.Save() != copy.Save() ||
            !neighbour.Moving || neighbour.Position != before || neighbour.Destination.DistanceTo(before) > 1.51f ||
            walker.Destination != destination || walker.RestedDay == sim.Day)
            throw new InvalidOperationException("A passing commuter failed to get an ordinary step of clearance.");
        Console.WriteLine($"Verified passage past a different household, saved orders and reload. Local stores {local}.");
    }

    private static void VerifyDelayedFreightLane(Balance rules)
    {
        var sim = New(rules, 42, world: new WorldSettings(LocalStores: true), allComputer: true);
        var nation = sim.State.Nations[0];
        var people = sim.State.Citizens.Values.Where(c => c.Nation == 0 && c.Id != nation.Leader?.Citizen).ToArray();
        var (carrier, neighbour) = (people[0], people[1]);
        var hall = sim.State.Buildings[neighbour.Home];
        var door = sim.BuildingEntrance(hall);
        var market = sim.AddBuilding(0, BuildingKind.Marketplace, door + new Point(-11, 0), 1);
        sim.State.Tick = (long)(rules.TickRate * rules.SecondsPerDay * 30);
        sim.State.LastDay = sim.Day;
        carrier.WorkOrder = WorkerOrder.Freight;
        carrier.Activity = Activity.Hauling;
        carrier.Position = door + new Point(2.35f, .3f);
        var destination = sim.Entrance(market, carrier.Id);
        sim.FollowRoute(carrier, destination, [door, destination]);
        carrier.CargoKind = Resource.Textiles;
        carrier.Cargo = 10;
        carrier.CargoAlreadyCounted = true;
        carrier.Freight = new FreightOrder { Loaded = true, Material = Resource.Textiles, Origin = hall.Id,
            Destination = market.Id, Target = 30, LoadedDay = sim.Day - CampaignDate.DaysPerYear + 1 };
        carrier.TrafficWait = 3;
        neighbour.Position = carrier.Position + new Point(-.55f, 0);
        neighbour.Activity = Activity.Idle;
        sim.RefreshAssignments();
        bool Yield() => sim.OpenHomewardLane(nation, [hall, market], [carrier, neighbour]);
        if (Yield()) throw new InvalidOperationException("An ordinary freight trip displaced a neighbour.");
        carrier.Freight.LoadedDay--;
        nation.Computer = false;
        if (Yield()) throw new InvalidOperationException("AI lane assistance changed a human order.");
        nation.Computer = true;
        neighbour.PendingTasks = [new WorkerTask(door)];
        if (Yield()) throw new InvalidOperationException("Freight displaced a queued worker.");
        neighbour.PendingTasks = null;
        var replay = Load(rules, sim.Save());
        if (!Yield() || !replay.OpenHomewardLane(replay.State.Nations[0],
                [replay.State.Buildings[hall.Id], replay.State.Buildings[market.Id]],
                [replay.State.Citizens[carrier.Id], replay.State.Citizens[neighbour.Id]]) ||
            !neighbour.Moving || carrier.Cargo != 10 || carrier.Freight is not { Loaded: true, Delivered: 0 } ||
            carrier.Destination != destination || sim.Save() != replay.Save())
            throw new InvalidOperationException("Freight clearance changed a load, payment or saved route.");
        Console.WriteLine("Freight lane, order protections and loaded replay passed.");
    }

    private static void VerifyPostBypass(Balance rules, bool local)
    {
        var sim = New(rules, 42, world: new WorldSettings(LocalStores: local), allComputer: true);
        var nation = sim.State.Nations[0];
        var yard = sim.AddBuilding(0, BuildingKind.Barracks, nation.Capital + new Point(10, 0), 1);
        var guard = sim.State.Citizens.Values.First(c => c.Nation == 0 && c.Id != nation.Leader?.Citizen);
        guard.Unit = UnitKind.Infantry;
        guard.Order = Order.Move;
        guard.Activity = Activity.Marching;
        var start = guard.Position = sim.BuildingEntrance(yard) + new Point(0, 1.1f);
        var post = guard.OrderPoint = start + new Point(8, 0);
        var left = start + new Point(-1, 0);
        var right = start + new Point(1, 0);
        sim.FollowRoute(guard, post, [left, right, left, right, left, right, post]);
        guard.TrafficWait = 8;
        var original = guard.Path.ToArray();
        sim._steps.Add(guard);
        var barrier = sim.TravelBarrier(0);
        bool Detour() => sim.TryPostBypass(guard, new Point(-1, 0), barrier);
        guard.ManualMilitaryOrder = true;
        if (Detour()) throw new InvalidOperationException("Manual movement rerouted.");
        guard.ManualMilitaryOrder = false;
        guard.Company = 1;
        if (Detour()) throw new InvalidOperationException("Formation rerouted.");
        guard.Company = 0;
        guard.ReturningToSafety = true;
        if (Detour()) throw new InvalidOperationException("A retreat rerouted.");
        guard.ReturningToSafety = false;
        nation.Computer = false;
        if (Detour() || !original.SequenceEqual(guard.Path)) throw new InvalidOperationException("Player route changed.");
        nation.Computer = true;
        var mirror = Load(rules, sim.Save());
        var copy = mirror.State.Citizens[guard.Id];
        mirror._steps.Add(copy);
        if (!Detour() || !mirror.TryPostBypass(copy, new Point(-1, 0), mirror.TravelBarrier(0)) ||
            guard.Position != start || guard.Order != Order.Move || guard.OrderPoint != post ||
            guard.Destination != post || guard.Path[^1] != post || original.SequenceEqual(guard.Path) ||
            guard.Path.Count > 32 || sim.Save() != mirror.Save())
            throw new InvalidOperationException("Failed to save a physical detour to the same post.");
        Point prior = start;
        foreach (Point next in guard.Path)
        {
            if (!sim.Navigation.Clear(prior, next, barrier))
                throw new InvalidOperationException("Guard bypass crossed a building.");
            prior = next;
        }

        // A guard taught to sidestep may be closer to the post than to
        // the next bend on the old route, even with only one bend left.
        var close = guard.OrderPoint = start + new Point(1.8f, 0);
        sim.FollowRoute(guard, close, [close]);
        guard.TrafficWait = 8;
        if (Detour()) throw new InvalidOperationException("A direct approach should retain its route.");
        sim.FollowRoute(guard, close, [left, close]);
        guard.TrafficWait = 8;
        if (!Detour() || guard.Position != start || guard.Path.Contains(left) || guard.Path[^1] != close)
            throw new InvalidOperationException("A short guard detour lost its post or led back into the queue.");
        for (int i = 0; i < 30 && guard.Moving; i++) sim.Move(guard, sim.Step);
        if (guard.Moving || guard.Position.DistanceTo(close) > ArrivalRadius || guard.OrderPoint != close)
            throw new InvalidOperationException("The guard failed to walk the final steps to the post.");
    }

    private static void VerifyWorkshopMarch(Balance rules, bool local)
    {
        var sim = New(rules, 42, world: new WorldSettings(LocalStores: local), allComputer: true);
        var nation = sim.State.Nations[0];
        var site = sim.AddBuilding(0, BuildingKind.Toolworks, nation.Capital + new Point(10, 0), 1);
        sim.State.RoadRevision++;
        var people = sim.State.Citizens.Values.Where(c => c.Nation == 0 && c.Id != nation.Leader!.Citizen).Take(2).ToArray();
        var (walker, sentry) = (people[0], people[1]);
        Point start = walker.Position = sim.BuildingEntrance(site) + new Point(0, 1.1f);
        Point goal = walker.OrderPoint = start + new Point(7, 0);
        var bend = start - new Point(1, 0);
        walker.Unit = UnitKind.Archer;
        walker.Activity = Activity.Marching;
        walker.Order = Order.Move;
        sim.FollowRoute(walker, goal, [bend, goal]);
        walker.TrafficWait = 8;
        sentry.Position = sentry.OrderPoint = start + new Point(.5f, 0);
        sentry.Unit = UnitKind.Infantry;
        sentry.Activity = Activity.Guarding;
        sentry.Order = Order.Hold;
        sentry.Rations = rules.Meal * 2;
        void Protected()
        {
            if (sim.OpenPostLane(nation, [site], people) || sentry.Moving || walker.Destination != goal ||
                !walker.Path.SequenceEqual([bend, goal])) throw new InvalidOperationException("Protected post was disturbed.");
        }
        walker.ManualMilitaryOrder = true;
        Protected();
        walker.ManualMilitaryOrder = false;
        sentry.Company = 1;
        Protected();
        sentry.Company = 0;
        sentry.ManualMilitaryOrder = true;
        Protected();
        sentry.ManualMilitaryOrder = false;
        walker.ReturningToSafety = true;
        Protected();
        walker.ReturningToSafety = false;
        walker.TrafficWait = 7;
        Protected();
        walker.TrafficWait = 8;
        if (local)
        {
            sentry.Rations = 0;
            Protected();
            sentry.Rations = rules.Meal * 2;
        }
        var replay = Load(rules, sim.Save());
        foreach (var copy in new[] { sim, replay })
        {
            var team = people.Select(c => copy.State.Citizens[c.Id]).ToArray();
            var guard = team[1];
            var from = guard.Position;
            if (!copy.OpenPostLane(copy.State.Nations[0], [copy.State.Buildings[site.Id]], team) ||
                !guard.Moving || guard.Position != from || guard.Destination.DistanceTo(start) < 1.4f ||
                !copy.Navigation.Clear(from, guard.Destination, copy.TravelBarrier(0)) || team[0].Position != start ||
                team[0].Destination != goal || !team[0].Path.SequenceEqual([bend, goal]))
                throw new InvalidOperationException("Relief must move only a free sentry along a legal path.");
            copy._steps.Add(team[0]);
            if (!copy.TryPostBypass(team[0], new Point(-1, 0), copy.TravelBarrier(0)) ||
                team[0].Path.Contains(bend) || team[0].Destination != goal || team[0].Path[^1] != goal)
                throw new InvalidOperationException("An obstructed workshop approach failed to rejoin the original post.");
        }
        if (sim.Save() != replay.Save()) throw new InvalidOperationException("Workshop relief diverged on reload.");
    }

    internal static void VerifyGarrisonPosts(Balance rules)
    {
        VerifyDelayedFreightLane(rules);
        foreach (bool local in new[] { false, true })
        {
            VerifyFinalApproach(rules, local);
            VerifyPassingResident(rules, local);
            VerifyLateInstructor(rules, local);
            VerifyGuardYield(rules, local);
            VerifyHomewardGoal(rules, local);
            VerifyPostBypass(rules, local);
            VerifyWorkshopMarch(rules, local);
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
