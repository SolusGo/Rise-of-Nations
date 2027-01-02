namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static void VerifyIndependentRecruitWalk(Balance rules)
    {
        var game = New(rules, 42, world: new WorldSettings(LocalStores: true));
        var people = game.State.Citizens.Values.Where(c => c.Nation == 0).ToArray();
        var hall = game.State.Buildings[people[1].Home];
        var yard = game.AddBuilding(0, BuildingKind.Barracks, hall.Position + new Point(21, 0), 1);
        game.State.RoadRevision++;
        var recruit = people[1];
        people[0].Workplace = yard.Id;
        people[0].Position = game.BuildingEntrance(yard);
        people[0].Activity = Activity.Working;
        recruit.Position = game.Entrance(yard, recruit.Id);
        recruit.Hunger = 0;
        recruit.Reserved = true;
        recruit.Activity = Activity.Training;
        var course = new Training { Citizen = recruit.Id, Kind = UnitKind.Archer, Progress = 1 };
        yard.Queue.Add(course);
        game.RefreshAssignments();
        game.RefreshPeople();
        float stock = game.LocalStock(hall, Resource.Food);
        if (game.BeginProvisioning(course, recruit)) throw new InvalidOperationException("Player deployment delayed.");
        var owner = game.State.Nations[0];
        owner.Computer = true;
        if (game.BeginProvisioning(course, recruit)) throw new InvalidOperationException("Unnecessary provisioning delay at dawn.");
        game.State.Tick = (long)(rules.TickRate * rules.SecondsPerDay) - 2;
        owner.Computer = false;
        if (game.BeginProvisioning(course, recruit)) throw new InvalidOperationException("Delayed a player order before roll call.");
        owner.Computer = true;
        course.Company = 42;
        if (game.BeginProvisioning(course, recruit)) throw new InvalidOperationException("Company timing changed.");
        course.Company = 0;
        owner.Administration.Paused = true;
        if (game.BeginProvisioning(course, recruit)) throw new InvalidOperationException("Ignored the supply pause.");
        owner.Administration.Paused = false;
        game.AdvanceTraining();
        if (!recruit.Reserved || !recruit.Moving || recruit.Unit is not null || course.ProvisionDepot != hall.Id ||
            recruit.Position.DistanceTo(recruit.Destination) <= ProvisionReach || recruit.Rations != 0 ||
            stock != game.LocalStock(hall, Resource.Food) || course.ProvisionUntil - game.Tick > rules.TickRate * rules.SecondsPerDay)
            throw new InvalidOperationException("The trainee must start a bounded, physical walk before receiving any food.");
        var replay = Load(rules, game.Save());
        for (int i = 0; i < rules.SecondsPerDay * rules.TickRate && recruit.Reserved; i++)
        {
            game.Advance();
            replay.Advance();
        }
        if (game.Save() != replay.Save() || recruit.Unit != UnitKind.Archer || recruit.Rations < rules.Meal ||
            recruit.Position.DistanceTo(game.BuildingEntrance(hall)) > RationReach ||
            recruit.ShortMeals != 0 || recruit.Hunger > 0 || owner.MealCoverage < .999f ||
            game.LocalStock(hall, Resource.Food) > stock - recruit.Rations + .001f)
            throw new InvalidOperationException("The recruit did not collect the initial pack intact.");
        Console.WriteLine("Independent AI provision walk, player timing, pause, company, real food and reload passed.");
    }

    internal static void VerifyRecruitProvisioning(Balance rules)
    {
        VerifyIndependentRecruitWalk(rules);
        VerifyApronPickup(rules);
        VerifyFieldSharing(rules);
        VerifyHarvestRation(rules);
        VerifyDepotHandoff(rules);
        VerifyRecruitDetour(rules);
        VerifyTrainingEntrance(rules);
        var game = New(rules, 42, world: new WorldSettings(LocalStores: true));
        var hall = game.State.Buildings.Values.First(b => b.Nation == 0);
        var probe = game.State.Citizens.Values.First(c => c.Nation == 0);
        var previous = probe.Position;
        var entrance = game.BuildingEntrance(hall);
        probe.Position = entrance + new Point(-13, 0);
        if (game.TryRationApproach(probe, hall, out _) ||
            !game.TryRationApproach(probe, hall, out var nearby, training: true) ||
            probe.Position.DistanceTo(nearby) > ProvisionReach || nearby.DistanceTo(entrance) + ArrivalRadius > RationReach)
            throw new InvalidOperationException("Measure the recruit's walk to a reachable pickup point.");
        probe.Position = entrance + new Point(-16, 0);
        if (game.TryRationApproach(probe, hall, out _, training: true))
            throw new InvalidOperationException("A distant warehouse should not delay training.");
        probe.Position = previous;
        var barracks = game.AddBuilding(0, BuildingKind.Barracks, hall.Position + new Point(10, 0), 1);
        var people = game.State.Citizens.Values.Where(c => c.Nation == 0).ToArray();
        var trainer = people[0];
        trainer.Workplace = barracks.Id;
        trainer.Position = barracks.Position + new Point(0, 3);
        trainer.Activity = Activity.Working;
        var recruit = people[1];
        recruit.Position = game.Entrance(barracks, recruit.Id);
        recruit.Reserved = true;
        recruit.Activity = Activity.Training;
        var start = recruit.Position;
        var course = new Training { Citizen = recruit.Id, Progress = 1, Kind = UnitKind.Archer };
        barracks.Queue.Add(course);
        game.RefreshPeople();
        game.RefreshAssignments();
        float food = game.LocalStock(hall, Resource.Food);
        var admin = game.State.Nations[0].Administration;
        admin.Paused = true;
        if (game.BeginProvisioning(course, recruit)) throw new InvalidOperationException("Paused resupply dispatched a recruit.");
        admin.Paused = false;
        admin.Supply = false;
        if (game.BeginProvisioning(course, recruit)) throw new InvalidOperationException("Disabled resupply dispatched a recruit.");
        admin.Supply = true;
        var company = new Company { Id = 5, Nation = 0, CivilianFoodReserve = food };
        game.State.Companies.Add(company.Id, company);
        course.Company = company.Id;
        if (game.BeginProvisioning(course, recruit)) throw new InvalidOperationException("Company opted out of resupply.");
        company.AutoResupply = true;
        if (game.BeginProvisioning(course, recruit)) throw new InvalidOperationException("Civilian reserve was offered to a recruit.");
        game.State.Companies.Remove(company.Id);
        course.Company = 0;
        people[2].Supply = new SupplyAssignment { Site = barracks.Id, Source = hall.Id, Material = Resource.Food, Quantity = food };
        if (game.BeginProvisioning(course, recruit)) throw new InvalidOperationException("An assigned load was offered to a recruit.");
        people[2].Supply = null;
        game.AdvanceTraining();
        if (course.ProvisionDepot != hall.Id || !recruit.Moving || recruit.Position != start ||
            recruit.Unit is not null || recruit.Rations != 0 || game.LocalStock(hall, Resource.Food) != food)
            throw new InvalidOperationException("The trained recruit needs a real walk to the stocked entrance.");
        string mid = game.Save();
        foreach (string stop in new[] { "manual", "disabled", "empty", "timeout", "destroyed" })
        {
            var branch = Load(rules, mid);
            var person = branch.State.Citizens[recruit.Id];
            var source = branch.State.Buildings[hall.Id];
            if (stop == "manual" && (branch.SkipProvisioning(1, barracks.Id, recruit.Id) ||
                branch.SkipProvisioning(0, barracks.Id, trainer.Id) ||
                !branch.SkipProvisioning(0, barracks.Id, recruit.Id)))
                throw new InvalidOperationException("A supply override targeted the wrong training order.");
            if (stop == "disabled") branch.SetSupplyPermission(0, false);
            if (stop is "disabled" or "manual" && person.Moving)
                throw new InvalidOperationException("Provision walk continued after cancellation.");
            if (stop == "empty") source.Inventory![(int)Resource.Food] = 0;
            if (stop == "timeout") branch.State.Tick = course.ProvisionUntil;
            if (stop == "destroyed") branch.State.Buildings[barracks.Id].Health = 0;
            branch.AdvanceTraining();
            if (person.Reserved || person.Rations > 0 || person.Position != start ||
                (stop == "destroyed" ? person.Unit is not null : person.Unit != UnitKind.Archer || person.Moving))
                throw new InvalidOperationException($"Training interruption failed · {stop}.");
        }
        var loaded = Load(rules, mid);
        for (int i = 0; i < rules.SecondsPerDay * rules.TickRate && recruit.Reserved; i++)
        {
            game.Advance();
            loaded.Advance();
        }
        if (recruit.Unit != UnitKind.Archer || recruit.Position == start || recruit.Rations < rules.Meal ||
            recruit.Position.DistanceTo(game.BuildingEntrance(hall)) > RationReach || game.Save() != loaded.Save() ||
            Math.Abs(food - game.LocalStock(hall, Resource.Food) - recruit.Rations) > .001f)
            throw new InvalidOperationException("Initial field supplies must be collected exactly once after a real trip.");

        // Two entrances in reach. The nearer one can only provide a fraction
        // of a meal after protecting the company's civilian stock.
        var door = game.BuildingEntrance(hall);
        var farm = game.AddBuilding(0, BuildingKind.Farmhouse, door + new Point(-7, -game.EntranceDepth(BuildingKind.Farmhouse)), 1);
        recruit.Position = door + new Point(-3, .1f);
        game.State.Companies.Add(company.Id, company);
        recruit.JoiningCompany = company.Id;
        recruit.Rations = 0;
        company.CivilianFoodReserve = 1;
        int grain = (int)Resource.Food;
        hall.Inventory![grain] = 1 + .25f * rules.Meal;
        farm.Inventory = new float[Nation.ResourceCount];
        farm.Inventory[grain] = 1 + rules.Meal;
        game.RefillNearbyRations(recruit);
        if (Math.Abs(recruit.Rations - 1.25f * rules.Meal) > .001f ||
            Math.Abs(hall.Inventory[grain] - 1) > .001f || Math.Abs(farm.Inventory[grain] - 1) > .001f)
            throw new InvalidOperationException("A partial meal blocked a second pickup or depleted the civilian reserve.");
    }

    private static void VerifyTrainingEntrance(Balance rules)
    {
        var sim = New(rules, 42, allComputer: true);
        var nation = sim.State.Nations[0];
        var yard = sim.AddBuilding(0, BuildingKind.Barracks, nation.Capital + new Point(10, 0), 1);
        var people = sim.State.Citizens.Values.Where(p => p.Nation == 0).ToArray();
        var trainee = people[0];
        trainee.Reserved = true;
        trainee.Activity = Activity.Training;
        trainee.RestedDay = 0;
        Point door = sim.Entrance(yard, trainee.Id);
        trainee.Position = door + new Point(0, 1);
        sim.FollowRoute(trainee, door, [door]);
        var course = new Training { Citizen = trainee.Id, Kind = UnitKind.Scout, Progress = .25f };
        yard.Queue.Add(new Training { Citizen = people[3].Id, Kind = UnitKind.Infantry });
        yard.Queue.Add(course);
        foreach (var guard in people.Skip(1).Take(2))
        {
            guard.Position = trainee.Position + new Point(guard == people[1] ? .5f : -.5f, 0);
            guard.Unit = UnitKind.Infantry;
            guard.Activity = Activity.Guarding;
        }
        void Review() => sim.OpenServiceLane(nation, [yard], people);
        trainee.TrafficWait = 60;
        Review();
        yard.Queue.RemoveAt(0);
        trainee.TrafficWait = 31;
        Review();
        trainee.TrafficWait++;
        course.ProvisionDepot = trainee.Home;
        Review();
        course.ProvisionDepot = 0;
        people[1].ManualMilitaryOrder = true;
        people[2].Company = 1;
        Review();
        if (people[1].Moving || people[2].Moving)
            throw new InvalidOperationException("A second recruit, short wait or protected post displaced a guard.");
        people[2].Company = 0;
        if (course.BlockedAtDoorDay != sim.Day || sim.WaitingForTraining(trainee))
            throw new InvalidOperationException("A blocked entrance and an overdue walking route require separate evidence.");
        var continuous = Load(rules, sim.Save());
        continuous.OpenServiceLane(continuous.State.Nations[0], [continuous.State.Buildings[yard.Id]],
            continuous.State.Citizens.Values.Where(p => p.Nation == 0).ToArray());
        if (!continuous.State.Citizens[people[2].Id].Moving)
            throw new InvalidOperationException("After 32 blocked steps an idle guard should yield.");
        trainee.TrafficWait = 0;
        Review();
        if (people[2].Moving) throw new InvalidOperationException("A brief wait was treated as a prolonged delay.");
        sim.State.Tick = rules.TickRate * 16L * 2;
        var replay = Load(rules, sim.Save());
        Review();
        replay.OpenServiceLane(replay.State.Nations[0], [replay.State.Buildings[yard.Id]],
            replay.State.Citizens.Values.Where(p => p.Nation == 0).ToArray());
        if (people[1].Moving || !people[2].Moving || trainee.Destination != door || !trainee.Reserved ||
            yard.Queue.Single() != course || course.Progress != .25f || replay.Save() != sim.Save())
            throw new InvalidOperationException("A trapped trainee should receive a path past one free defender on both branches.");
        Console.WriteLine("A paid recruit can request one idle defender to move while keeping the course and entrance.");
    }

    private static void VerifyRecruitDetour(Balance rules)
    {
        var sim = New(rules, 42, world: new WorldSettings(LocalStores: true), allComputer: true);
        var nation = sim.State.Nations[0];
        var yard = sim.AddBuilding(0, BuildingKind.Barracks, nation.Capital + new Point(10, 0), 1);
        var trainee = sim.State.Citizens.Values.First(p => p.Nation == 0 && p.Id != nation.Leader?.Citizen);
        var destination = sim.Entrance(yard, trainee.Id);
        var start = destination + new Point(0, 5);
        trainee.Position = start;
        trainee.Activity = Activity.Training;
        trainee.Reserved = true;
        sim.FollowRoute(trainee, destination, [destination]);
        sim.State.Tick = (long)(rules.TickRate * rules.SecondsPerDay * 16) + (32 - trainee.Id % 32) % 32;
        trainee.RestedDay = sim.Day - 8;
        trainee.TrafficWait = 8;
        var course = new Training { Kind = UnitKind.FlagBearer, Citizen = trainee.Id, Progress = .34f };
        if (sim.WaitingForTraining(trainee)) throw new InvalidOperationException("Ship crew mistaken for a recruit.");
        yard.Queue.Add(course);
        nation.Computer = false;
        if (sim.WaitingForTraining(trainee)) throw new InvalidOperationException("Manual recruitment should retain its route.");
        nation.Computer = true;
        course.ProvisionDepot = trainee.Home;
        if (sim.WaitingForTraining(trainee)) throw new InvalidOperationException("A provisioning trip cannot be diverted to the yard.");
        course.ProvisionDepot = 0;
        trainee.RestedDay++;
        if (sim.WaitingForTraining(trainee)) throw new InvalidOperationException("A recent recruit took a long detour.");
        trainee.RestedDay--;
        double treasury = nation.Treasury;
        var branch = Load(rules, sim.Save());
        foreach (var run in new[] { sim, branch })
        {
            var person = run.State.Citizens[trainee.Id];
            run._steps.Clear();
            // A lone pedestrian leaves both sidesteps open now. Block those
            // lanes as well to exercise the reserved recruit's route change.
            run._steps.Add(new Citizen { Nation = 0, Id = 10001, Health = 100, Position = start + new Point(0, -.46f) });
            run._steps.Add(new Citizen { Nation = 0, Id = 10002, Health = 100, Position = start + new Point(.39f, -.25f) });
            run._steps.Add(new Citizen { Nation = 0, Id = 10003, Health = 100, Position = start + new Point(-.39f, -.25f) });
            if (!run.WaitingForTraining(person)) throw new InvalidOperationException("Lost the barracks reservation.");
            run.Move(person, .075f);
            if (person.Position != start || person.Path.Count < 2 || person.Path[^1] != destination ||
                person.Destination != destination || !person.Reserved || person.Unit is not null ||
                run.State.Nations[0].Treasury != treasury ||
                run.State.Buildings[yard.Id].Queue.Single() is not { Kind: UnitKind.FlagBearer, Progress: .34f })
                throw new InvalidOperationException("A detour should change only the walking route to the reserved course.");
            Point at = start;
            foreach (var next in person.Path)
            {
                if (!run.Navigation.Clear(at, next, run.TravelBarrier(0)))
                    throw new InvalidOperationException("The trainee shortcut crossed a building.");
                at = next;
            }
        }
        if (sim.Save() != branch.Save()) throw new InvalidOperationException("Trainee detour changed after a reload.");
        Console.WriteLine("Blocked recruit kept the paid queue slot, training progress and destination across reload.");
    }

    private static void VerifyHarvestRation(Balance rules)
    {
        var sim = New(rules, 42, world: new WorldSettings(LocalStores: true));
        var nation = sim.State.Nations[0];
        nation.Computer = true;
        var farm = sim.AddBuilding(0, BuildingKind.Farm, nation.Capital + new Point(12, 0), 1);
        var store = sim.AddBuilding(0, BuildingKind.Farmhouse, nation.Capital + new Point(0, 15), 1);
        var worker = sim.AddCitizen(0, sim.BuildingEntrance(store) + new Point(1, 1), 24);
        var soldier = sim.AddCitizen(0, worker.Position + new Point(0, 1), 25);
        soldier.Unit = UnitKind.Archer;
        soldier.Rations = .15f;
        soldier.ReturningToSafety = true;
        worker.Workplace = farm.Id;
        worker.Activity = Activity.Hauling;
        worker.Storehouse = store.Id;
        worker.CargoKind = Resource.Food;
        worker.Cargo = 4;
        float initial = nation.Amount(Resource.Food), production = nation.ProducedToday[(int)Resource.Food];
        void Review(float coverage = 1) => sim.ShareFieldMeals(nation, [worker, soldier], rules.Meal, new() { [0] = coverage });
        Review(.98f);
        worker.CargoAlreadyCounted = true;
        Review();
        worker.CargoAlreadyCounted = false;
        worker.WorkOrder = WorkerOrder.Gather;
        Review();
        worker.WorkOrder = WorkerOrder.Automatic;
        worker.Freight = new FreightOrder { Loaded = true };
        Review();
        worker.Freight = null;
        soldier.Company = 3;
        Review();
        soldier.Company = 0;
        soldier.Position += new Point(0, 2);
        Review();
        soldier.Position -= new Point(0, 2);
        if (worker.Cargo != 4 || soldier.Rations != .15f || nation.Amount(Resource.Food) != initial)
            throw new InvalidOperationException("The handoff took restricted, distant or civilian food.");
        Review();
        Review();
        float given = rules.Meal - .15f;
        if (Math.Abs(worker.Cargo - (4 - given)) > .0001f || Math.Abs(soldier.Rations - rules.Meal) > .0001f ||
            nation.Amount(Resource.Food) != initial || worker.Storehouse != store.Id || worker.Activity != Activity.Hauling)
            throw new InvalidOperationException("The handoff must only cover the shortfall and preserve the delivery.");
        var replay = Load(rules, sim.Save());
        foreach (var game in new[] { sim, replay })
        {
            var carrier = game.State.Citizens[worker.Id];
            var depot = game.State.Buildings[store.Id];
            carrier.Position = game.Entrance(depot, carrier.Id);
            game.Deliver(carrier);
            if (carrier.Cargo != 0 || Math.Abs(game.LocalStock(depot, Resource.Food) + given - 4) > .0001f ||
                Math.Abs(game.State.Nations[0].ProducedToday[(int)Resource.Food] - production - 4) > .0001f)
                throw new InvalidOperationException("The carrier or warehouse counted the same food twice.");
        }
        if (sim.Save() != replay.Save()) throw new InvalidOperationException("Harvest ration delivery diverged on reload.");
    }

    private static void VerifyDepotHandoff(Balance rules)
    {
        var sim = New(rules,42,world:new WorldSettings(LocalStores:true,Food:new FoodSettings()));
        var country = sim.State.Nations[0];
        country.Computer = true;
        var depot = sim.AddBuilding(0,BuildingKind.Farmhouse,country.Capital+new Point(0,15),1);
        var door = sim.BuildingEntrance(depot);
        var helper = sim.AddCitizen(0,door+new Point(0,3),25);
        var guard = sim.AddCitizen(0,door+new Point(0,6),25);
        guard.Unit = UnitKind.Archer;
        guard.ReturningToSafety = true;
        guard.Rations = .1f;
        helper.Activity = Activity.Idle;
        sim.RefreshPeople();
        sim.RefreshAssignments();
        if (sim.PutFood(0,depot.Id,FoodKind.Provisions,8)<7.99f)
            throw new InvalidOperationException("Could not stock the test depot.");
        float start = sim.LocalStock(depot,Resource.Food);
        void Review(float coverage=1) => sim.ShareFieldMeals(country,[helper,guard],rules.Meal,new(){[0]=coverage});
        Review(.7f);
        country.Administration.Paused=true;Review();country.Administration.Paused=false;
        helper.WorkOrder=WorkerOrder.Gather;Review();helper.WorkOrder=WorkerOrder.Automatic;
        helper.Position=door+new Point(0,5);Review();
        helper.Position=door+new Point(0,3);
        if(guard.Rations!=.1f || sim.LocalStock(depot,Resource.Food)!=start)
            throw new InvalidOperationException("Depot bypassed a civilian shortage, manual task, pause or reach limit.");
        Review();Review();
        float difference=start-sim.LocalStock(depot,Resource.Food);
        if(Math.Abs(guard.Rations-rules.Meal)>.0001f || Math.Abs(difference+.1f-guard.Rations)>.0001f)
            throw new InvalidOperationException($"One depot ration failed conservation. Issued {difference}, carried {guard.Rations}.");
        var check=Load(rules,sim.Save());
        if(check.State.Citizens[guard.Id].Rations!=guard.Rations ||
            check.LocalStock(check.State.Buildings[depot.Id],Resource.Food)!=sim.LocalStock(depot,Resource.Food))
            throw new InvalidOperationException("Depot handoff changed across a checkpoint.");
        guard.Position=door+new Point(0,10);
        guard.Rations=0;
        var link=sim.AddCitizen(0,door+new Point(0,6.5f),27);
        link.Activity=Activity.Idle;
        link.WorkOrder=WorkerOrder.Gather;
        float before=sim.LocalStock(depot,Resource.Food);
        void Transfer()=>sim.ShareFieldMeals(country,[helper,link,guard],rules.Meal,new(){[0]=1});
        Transfer();
        link.WorkOrder=WorkerOrder.Automatic;link.Reserved=true;Transfer();link.Reserved=false;
        helper.Position=door+new Point(0,1);Transfer();helper.Position=door+new Point(0,3);
        if(guard.Rations!=0 || sim.LocalStock(depot,Resource.Food)!=before)
            throw new InvalidOperationException("Meal skipped a leg of the queue, order or reservation.");
        Transfer();Transfer();
        if(Math.Abs(guard.Rations-rules.Meal)>.0001f ||
            Math.Abs(before-sim.LocalStock(depot,Resource.Food)-guard.Rations)>.0001f)
            throw new InvalidOperationException("Two helpers must transfer precisely one meal.");
        guard.Rations=0;
        link.Unit=UnitKind.Infantry;
        // Isolate the handoff. A returning guard without a meal can also
        // request one for himself during the same roll call.
        link.Rations=rules.Meal;
        link.Activity=Activity.Marching;
        link.TrafficWait=9;
        before=sim.LocalStock(depot,Resource.Food);
        Transfer();
        link.ReturningToSafety=true;link.ManualMilitaryOrder=true;Transfer();
        link.ManualMilitaryOrder=false;link.TrafficWait=1;Transfer();
        if(guard.Rations!=0 || sim.LocalStock(depot,Resource.Food)!=before)
            throw new InvalidOperationException("A marching unit abandoned an order to pass rations.");
        link.TrafficWait=9;
        var destination=link.Destination;
        float pack=link.Rations;
        Transfer();Transfer();
        if(Math.Abs(guard.Rations-rules.Meal)>.0001f ||
            Math.Abs(before-sim.LocalStock(depot,Resource.Food)-guard.Rations)>.0001f ||
            link.Rations!=pack || link.Destination!=destination || !link.ReturningToSafety)
            throw new InvalidOperationException("The returning guard changed assignment or lost rations.");
        Console.WriteLine("Depot handoff, two helpers, reach, civilian priority, automation, conservation and reload passed.");
        VerifyClerkRound(rules);
    }

    private static void VerifyClerkRound(Balance rules)
    {
        var sim=New(rules,42,world:new WorldSettings(LocalStores:true,Food:new FoodSettings()));
        var n=sim.State.Nations[0];
        n.Computer=true;
        var depot=sim.AddBuilding(0,BuildingKind.Warehouse,n.Capital+new Point(0,15),1);
        var door=sim.BuildingEntrance(depot);
        var clerk=sim.AddCitizen(0,door+new Point(0,1),28);
        clerk.Home=sim.State.Buildings.Values.First(b=>b.Nation==0 && b.Kind==BuildingKind.TownHall).Id;
        clerk.Workplace=depot.Id;
        clerk.Activity=Activity.Working;
        var guards=Enumerable.Range(0,6).Select(i=>
        {
            var soldier=sim.AddCitizen(0,door+new Point(.2f*i,15),25);
            soldier.Unit=UnitKind.Archer;
            soldier.Activity=Activity.Marching;
            soldier.ReturningToSafety=true;
            soldier.Rations=0;
            return soldier;
        }).ToArray();
        guards[1].Rations=.1f;
        sim.RefreshPeople();
        sim.RefreshAssignments();
        if (!sim.SiteOperational(depot) || sim.PutFood(0,depot.Id,FoodKind.Provisions,10)<9.99f)
            throw new InvalidOperationException("Missing warehouse staff or provisions.");
        var group=guards.Append(clerk).ToArray();
        float start=sim.LocalStock(depot,Resource.Food),total=n.Amount(Resource.Food);
        void Serve(float portion=1,HashSet<int>? sent=null) =>
            sim.ShareFieldMeals(n,group,rules.Meal,new(){[clerk.Home]=portion},sent);
        Serve();
        guards[0].TrafficWait=6;
        Serve(.9f);
        Serve(sent:[clerk.Id]);
        clerk.Cargo=1;Serve();clerk.Cargo=0;
        clerk.Reserved=true;Serve();clerk.Reserved=false;
        sim.FoodPlan(0).Distribute=false;Serve();sim.FoodPlan(0).Distribute=true;
        guards[0].ManualMilitaryOrder=true;Serve();guards[0].ManualMilitaryOrder=false;
        var post=clerk.Position;
        clerk.Position=door+new Point(0,80);Serve();clerk.Position=post;
        if (guards.Sum(c=>c.Rations)!=.1f || sim.LocalStock(depot,Resource.Food)!=start || n.Amount(Resource.Food)!=total)
            throw new InvalidOperationException("Clerk ignored an unavailable route, civilian priority, duty or orders.");
        Serve();Serve();
        float issued=6*rules.Meal-.1f;
        if (guards.Any(c=>Math.Abs(c.Rations-rules.Meal)>.0001f || !c.ReturningToSafety || c.Activity!=Activity.Marching) ||
            Math.Abs(start-sim.LocalStock(depot,Resource.Food)-issued)>.001f ||
            Math.Abs(total-n.Amount(Resource.Food)-issued)>.001f || clerk.Workplace!=depot.Id || clerk.Position!=post)
            throw new InvalidOperationException("Stalled guards must receive only the missing portions from one real load.");
        Console.WriteLine("Six returning guards, one clerk, prior jobs, physical stock and civilian priority passed.");
    }

    private static void VerifyFieldSharing(Balance rules)
    {
        var sim = New(rules, 42, world: new WorldSettings(LocalStores: true));
        var nation = sim.State.Nations[0];
        var farm = sim.AddBuilding(0, BuildingKind.Farmhouse, nation.Capital + new Point(0, 15), 1);
        var door = sim.BuildingEntrance(farm);
        var donor = sim.AddCitizen(0, door, 27);
        donor.Unit = UnitKind.Archer;
        donor.Rations = sim.RationCapacity;
        donor.FieldEffort = .15f;
        var archer = sim.AddCitizen(0, door + new Point(-3.52f, -.42f), 24);
        archer.Unit = UnitKind.Archer;
        archer.ReturningToSafety = true;
        archer.FieldEffort = .1f;
        void NoTransfer()
        {
            sim.ShareFieldMeals(nation, [archer, donor], rules.Meal);
            if (archer.Rations != 0 || donor.Rations != sim.RationCapacity)
                throw new InvalidOperationException("Rations crossed an obstruction, order or supply restriction.");
        }
        nation.Computer = true;
        NoTransfer();
        archer.Position = door + new Point(0, RationReach + .1f);
        NoTransfer();
        archer.Position = door + new Point(0, 2);
        nation.Computer = false;
        NoTransfer();
        nation.Computer = true;
        donor.ManualMilitaryOrder = true;
        NoTransfer();
        donor.ManualMilitaryOrder = false;
        donor.Company = 1;
        NoTransfer();
        donor.Company = 0;
        nation.Administration.Supply = false;
        NoTransfer();
        nation.Administration.Supply = true;
        var second = sim.AddCitizen(0, archer.Position + new Point(1, 0), 31);
        second.Unit = UnitKind.Infantry;
        second.ReturningToSafety = true;
        sim.ShareFieldMeals(nation, [archer, donor, second], rules.Meal);
        if (Math.Abs(archer.Rations - sim.FieldMeal(archer)) > .0001f || second.Rations <= 0 ||
            Math.Abs(donor.Rations - 2 * sim.FieldMeal(donor)) > .0001f ||
            Math.Abs(archer.Rations + second.Rations + donor.Rations - sim.RationCapacity) > .0001f)
            throw new InvalidOperationException("Share only the next meal and preserve the donor's two exertion-adjusted meals.");
    }

    private static void VerifyApronPickup(Balance rules)
    {
        var sim = New(rules, 42, world: new WorldSettings(LocalStores: true));
        var person = sim.State.Citizens.Values.First(c => c.Nation == 0);
        var farm = sim.AddBuilding(0, BuildingKind.Farmhouse, sim.State.Nations[0].Capital + new Point(0, 15), 1);
        farm.Inventory = new float[Nation.ResourceCount];
        farm.Inventory[(int)Resource.Food] = 6;
        var door = sim.BuildingEntrance(farm);
        person.Position = door + new Point(-3.52f, -.42f);
        person.Unit = UnitKind.Infantry;
        var barrier = sim.TravelBarrier(0);
        sim.RefillNearbyRations(person);
        if (person.Rations > 0 || !sim.TryClearPickup(person, door, barrier, out var stop) ||
            !sim.Navigation.Clear(person.Position, stop, barrier))
            throw new InvalidOperationException("A blocked pickup must require a real walk around the corner.");
        var leg = stop - person.Position;
        person.Position = stop - leg * (ArrivalRadius / leg.Length);
        sim.RefillNearbyRations(person);
        if (person.Rations != sim.RationCapacity ||
            Math.Abs(sim.LocalStock(farm, Resource.Food) + person.Rations - 6) > .001f)
            throw new InvalidOperationException("A step ending at the arrival radius must clear the wall and debit the store once.");

        // The last half metre can be blocked by a guard. A side path may
        // end at another position only when the same door is in reach.
        var guard = sim.State.Citizens.Values.First(c => c.Nation == 0 && c != person);
        guard.Position = door + new Point(0, RationReach - .25f);
        person.Position = door + new Point(0, RationReach + .4f);
        sim._steps.Clear();
        sim._steps.Add(guard);
        sim._steps.Add(person);
        sim.FollowRoute(person, guard.Position, [guard.Position]);
        if (!sim.WalkAroundCrowd(person, new Point(0, -1), barrier, pickupDoor: door) ||
            person.Destination.DistanceTo(door) > RationReach || person.Position.DistanceTo(door) <= RationReach ||
            !sim.Navigation.Clear(person.Destination, door, barrier) || person.Path.Any(p => !sim.RoomToStep(person, p)))
            throw new InvalidOperationException("A waiting guard must leave other reachable ration positions open.");

        // A deployed archer can face the same crowd after graduation.
        person.Unit = UnitKind.Archer;
        person.Rations = 0;
        person.NextAction = 0;
        person.ReturningToSafety = true;
        person.Activity = Activity.Marching;
        person.Order = Order.Move;
        person.OrderPoint = guard.Position;
        sim.FollowRoute(person, guard.Position, [guard.Position]);
        person.TrafficWait = rules.TickRate;
        float before = sim.LocalStock(farm, Resource.Food);
        sim.ReturnForProvisions(person);
        if (person.OrderPoint == guard.Position || person.OrderPoint != person.Destination ||
            person.Destination.DistanceTo(door) > RationReach || !sim.Navigation.Clear(person.Destination, door, barrier) ||
            !person.Moving || person.Rations > 0 || sim.LocalStock(farm, Resource.Food) != before)
            throw new InvalidOperationException("A returning archer must reroute before collecting any food.");
        person.Position = person.Destination;
        sim.RefillNearbyRations(person);
        if (person.Rations != sim.RationCapacity || Math.Abs(sim.LocalStock(farm, Resource.Food) + person.Rations - before) > .001f)
            throw new InvalidOperationException("The new pickup spot must draw only from real unreserved stock.");
    }
}
