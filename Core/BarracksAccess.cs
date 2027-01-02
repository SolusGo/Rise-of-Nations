namespace Sovereign.Core;

public sealed partial class Simulation
{
    // A paid recruit is reserved and therefore excluded from civilian detours.
    // Check the real queue and destination so ship crews, resupply and completed
    // courses cannot acquire a replacement order here.
    private bool WaitingForTraining(Citizen trainee) =>
        trainee.Activity == Activity.Training && trainee.RestedDay > 0 &&
        Day - trainee.RestedDay >= 8 && TrainingYard(trainee) is not null;

    private Building? TrainingYard(Citizen trainee)
    {
        if (!trainee.Reserved || trainee.Activity != Activity.Training || trainee.Unit is not null ||
            trainee.Cargo > 0 || trainee.Embarked != 0 || !trainee.Moving || !State.Nations[trainee.Nation].Computer ||
            trainee.PendingTasks is { Count: > 0 } || trainee.Supply is not null || trainee.Migration is not null ||
            trainee.WorkOrder != WorkerOrder.Automatic) return null;
        foreach (var yard in _sites.Around(trainee.Destination, 10))
            if (yard.Kind == BuildingKind.Barracks && yard.Nation == trainee.Nation && yard.Complete && yard.Health > 0 &&
                State.Buildings.ContainsKey(yard.Id) && Entrance(yard, trainee.Id).DistanceTo(trainee.Destination) <= .1f &&
                yard.Queue.Any(q => q.Citizen == trainee.Id && q.ProvisionDepot == 0)) return yard;
        return null;
    }

    // An instructor who just gave up a post can be first in line for
    // the next automatic job or draft. Preserve overdue trips home.
    private bool ReturningForRest(Nation nation, Citizen person) =>
        nation.Computer && HasLocalInventories && person.Activity == Activity.GoingHome && LatePedestrian(person);

    // A full roster can hide an empty training yard. Once a day, let a
    // rested local replace one homebound instructor if the entire crew
    // is stuck. No job changes until a route around the queue is found.
    private void RelieveTrainers(Nation nation, IEnumerable<Building> sites, IEnumerable<Citizen> citizens)
    {
        if (!nation.Computer || !HasLocalInventories || nation.Administration.Paused) return;
        foreach (var yard in sites)
        {
            if (yard.Kind != BuildingKind.Barracks || !yard.Complete || yard.Health <= 0 ||
                yard.BlockAutomaticCrew || yard.Queue.Count == 0 || yard.Queue[0].ProvisionDepot != 0 ||
                Workers(yard.Id) == 0 || Workers(yard.Id) != StaffingLimit(yard)) continue;
            var crew = citizens.Where(c => c.Workplace == yard.Id && c.WorkOrder != WorkerOrder.Build).ToArray();
            if (crew.Length != Workers(yard.Id) || crew.Any(c => !LatePedestrian(c) || !c.Moving ||
                c.Activity is not (Activity.GoingHome or Activity.GoingToWork) || c.Cargo > 0 ||
                c.Freight is not null || c.Resupply is not null || c.AgentMission != 0 || c.StrikeUntilDay > Day)) continue;
            var tired = crew.Where(c => c.Activity == Activity.GoingHome && c.TrafficWait > 0)
                .OrderBy(c => c.RestedDay).ThenBy(c => c.Id).FirstOrDefault();
            if (tired is null) continue;

            int heir = PresumptiveHeir(nation.Id)?.Id ?? 0;
            var idle = citizens.Where(c => c.Workplace == 0 && c.Activity == Activity.Idle && !c.Moving &&
                c.WorkOrder == WorkerOrder.Automatic && CanOrder(c, nation.Id) && c.Health > 45 &&
                c.RestedDay > 0 && Day - c.RestedDay <= 2 && c.StrikeUntilDay <= Day && c.Cargo == 0 &&
                c.Court is null && c.Migration is null && c.IslandCamp == 0 && c.RescuedFrom == 0 && c.AgentMission == 0 &&
                c.Supply is null && c.Freight is null && c.Resupply is null && c.PendingTasks is not { Count: > 0 } &&
                c.Id != nation.Leader?.Citizen && c.Id != heir && SameShore(c.Position, yard.Position)).ToArray();
            if (idle.Length <= nation.Administration.FreeWorkers + nation.Administration.DedicatedBuilders) continue;
            var jam = new Footprint(tired.Position, new Point(2.75f, 2.75f));
            var bypass = AvoidPassage(TravelBarrier(nation.Id), jam);
            foreach (var spare in idle.Where(c => !jam.Contains(c.Position) && c.Position.DistanceTo(yard.Position) <= 32)
                .OrderBy(c => c.Position.DistanceTo(yard.Position)).ThenBy(c => c.Id).Take(6))
            {
                Point post = WorkPosition(yard, spare);
                var route = Navigation.Route(spare.Position, post, bypass, 96);
                if (route.Count == 0) continue;
                // Release would cancel the instructor's walk home.
                LeaveWorkplace(tired);
                Assign(spare, yard);
                spare.Activity = Activity.GoingToWork;
                FollowRoute(spare, post, route);
                return;
            }
        }
    }

    private bool IdleNeighbour(Citizen c, Nation nation) =>
        c.Nation == nation.Id && c.Unit is null && c.Adult && c.Activity == Activity.Idle &&
        !c.Moving && !c.Reserved && c.Embarked == 0 && c.Home > 0 && c.Workplace == 0 &&
        c.WorkOrder == WorkerOrder.Automatic && c.Cargo == 0 && c.PendingTasks is not { Count: > 0 } &&
        c.Court is null && c.Migration is null && c.IslandCamp == 0 && c.RescuedFrom == 0 &&
        c.AgentMission == 0 && c.Supply is null && c.Freight is null && c.Resupply is null &&
        c.StrikeUntilDay <= Day && c.Id != nation.Leader?.Citizen;

    // When the blockage is partway home, ask only a resident of the
    // house beside this leg, standing in the walker's immediate path.
    private static bool InWalkingLane(Citizen walker, Citizen resident)
    {
        Point offset = resident.Position - walker.Position;
        if (offset.LengthSquared > 1.1f * 1.1f) return false;
        Point leg = walker.Path[walker.Waypoint] - walker.Position;
        float along = Dot(leg, offset);
        if (along <= 0 || along > leg.LengthSquared) return false;
        return (offset - leg * (along / leg.LengthSquared)).LengthSquared < .65f * .65f;
    }

    // Let one free neighbour step out of the way at a time. The returning
    // worker still has to physically reach the house before resting.
    private bool OpenHomewardLane(Nation nation, Building[] sites, Citizen[] people)
    {
        if (!nation.Computer) return false;
        bool DelayedFreight(Citizen c) => HasLocalInventories && c.WorkOrder == WorkerOrder.Freight &&
            c.Unit is null && c.Embarked == 0 && !c.Reserved && c.Activity == Activity.Hauling && c.Cargo > 0 &&
            c.Freight is { Loaded: true, LoadedDay: > 0 } load && c.CargoKind == load.Material &&
            Day - load.LoadedDay >= CampaignDate.DaysPerYear;
        var waiting = people.Where(c => c.Moving && c.TrafficWait >= 3 &&
                (c.Activity == Activity.GoingHome && c.Cargo == 0 &&
                    Day - c.RestedDay >= CampaignDate.DaysPerYear && LatePedestrian(c) || DelayedFreight(c)))
            .OrderBy(c => c.RestedDay).ThenBy(c => c.Id).Take(3);
        foreach (var walker in waiting)
        {
            var yard = sites.FirstOrDefault(b => b.Id == walker.Home && b.Complete && b.Health > 0 &&
                b.Nation == nation.Id && b.Position.DistanceTo(walker.Position) < 6);
            bool passing = false;
            if (yard is null)
            {
                foreach (var resident in people)
                {
                    if (resident.Health <= 0 || !InWalkingLane(walker, resident) || !IdleNeighbour(resident, nation) ||
                        !State.Buildings.TryGetValue(resident.Home, out var dwelling) ||
                        dwelling.Kind is not (BuildingKind.House or BuildingKind.TownHall) || !dwelling.Complete || dwelling.Health <= 0 ||
                        dwelling.Nation != nation.Id || dwelling.Position.DistanceTo(walker.Position) >= 6) continue;
                    yard = dwelling;
                    passing = true;
                    break;
                }
            }
            bool freight = DelayedFreight(walker);
            if (yard is null && freight)
                yard = sites.FirstOrDefault(b => b.Kind == BuildingKind.House && b.Complete && b.Health > 0 &&
                    b.Nation == nation.Id && b.Position.DistanceTo(walker.Position) < 5);
            // A defender crowd can spill from the barracks into a nearby
            // workplace. Sidesteps can reset the wait every few seconds even
            // after a year without rest. Keep the higher wait for quiet sites.
            bool Crowded(Building site) => people.Count(c => c.Unit is not null && c.Health > 0 &&
                c.Embarked == 0 && c.Position.DistanceTo(site.Position) < 6) >= 8;
            if (yard is null)
                yard = sites.FirstOrDefault(b => b.Complete && b.Health > 0 && b.Nation == nation.Id &&
                    b.Position.DistanceTo(walker.Position) < 6 && (b.Kind == BuildingKind.Barracks ||
                        Rules.Buildings[b.Kind].Jobs > 0 && (walker.TrafficWait >= 24 || Crowded(b))));
            if (yard is null || FindEnemy(nation.Id, yard.Position, 30, true) is not null) continue;
            var nearby = people.Where(c => c.Health > 0 && c.Embarked == 0 &&
                (c.Position.DistanceTo(walker.Position) < 8 || c.Moving && c.Destination.DistanceTo(walker.Position) < 8)).ToArray();
            bool crowdedYard = (yard.Kind == BuildingKind.Barracks || Rules.Buildings[yard.Kind].Jobs > 0) && Crowded(yard);
            if (!crowdedYard && !freight && walker.TrafficWait < (yard.Kind == BuildingKind.Barracks ? 24 : 8)) continue;
            var neighbours = nearby.Where(c => c.Position.DistanceTo(walker.Position) <= (crowdedYard ? 5 : 3) &&
                    (passing ? c.Home == yard.Id && InWalkingLane(walker, c) && IdleNeighbour(c, nation) :
                     c.Order is Order.Hold or Order.Move && FreeDefender(c, nation) && (!UsesFieldRations(c) || FieldDays(c) >= 1) ||
                     (yard.Id == walker.Home || freight) && IdleNeighbour(c, nation)))
                .OrderBy(c => (c.Position - walker.Position).LengthSquared).ThenBy(c => c.Id).ToArray();
            if (neighbours.Length == 0 || neighbours[0].Position.DistanceTo(walker.Position) > 1.1f) continue;
            if (YieldFromLane(nation, sites, walker, yard, nearby, neighbours, crowdedYard)) return true;
        }
        return false;
    }

    private bool YieldFromLane(Nation nation, Building[] sites, Citizen walker, Building yard,
        Citizen[] nearby, Citizen[] neighbours, bool crowdedYard)
    {
        var barrier = TravelBarrier(nation.Id);
        // Where a whole garrison fills the doorway, search outward
        // from the trapped pedestrian for a defender with room to move.
        foreach (var neighbour in neighbours.Take(crowdedYard ? 32 : 16))
        {
            var offset = neighbour.Position - walker.Position;
            float facing = MathF.Atan2(offset.Y, offset.X);
            float clearance = neighbour.Unit is null ? .5f : .85f;
            float minimum = neighbour.Unit is null ? Math.Max(.9f, offset.Length + .4f) : Math.Max(1.4f, offset.Length + .5f);
            ReadOnlySpan<float> options = neighbour.Unit is null ? [1.5f, .8f, .55f] : [2.75f, 1.5f];
            for (int i = 0; i < 12; i++)
            {
                float angle = facing + ((i + 1) / 2) * (i % 2 == 0 ? 1 : -1) * .35f;
                var heading = Point.Polar(angle, 1);
                foreach (float length in options)
                {
                    Point post = neighbour.Position + heading * length;
                    if (post.DistanceTo(walker.Position) < minimum ||
                        post.DistanceTo(yard.Position) > 9 || !Terrain.Walkable(post) || barrier.Blocks(post) ||
                        Paving.SpeedAt(post) > 1 || Borders.OwnerAt(post) != nation.Id ||
                        HasDiplomacy && Demilitarised(nation.Id, post)) continue;
                    bool obstructed = false;
                    foreach (var other in nearby)
                    {
                        if (other.Id == neighbour.Id) continue;
                        Point relative = other.Position - neighbour.Position;
                        float along = Dot(relative, heading);
                        if (along > 0 && (relative - heading * Math.Min(length, along)).LengthSquared <
                                TrafficGrid.StreetSpacingSquared(neighbour, other) ||
                            other.Position.DistanceTo(post) < clearance || other.Moving && other.Destination.DistanceTo(post) < clearance)
                        {
                            obstructed = true;
                            break;
                        }
                    }
                    if (obstructed || !Navigation.Clear(neighbour.Position, post, barrier) ||
                        sites.Any(s => s.Complete && s.Kind is not (BuildingKind.Road or BuildingKind.Wall) &&
                            BuildingEntrance(s).DistanceTo(post) < 1.3f)) continue;
                    if (neighbour.Unit is null)
                        FollowRoute(neighbour, post, [post]);
                    else
                    {
                        if (Command(nation.Id, [neighbour.Id], Order.Move, post, Formation.Line) == 0) continue;
                        if (neighbour.Destination == post) FollowRoute(neighbour, post, [post]);
                    }
                    return true;
                }
            }
        }
        return false;
    }

    // New independent recruits hold their graduation spot. A large garrison
    // can fill the entire apron before the first worker even asks to pass.
    // Peel one free defender from the outside toward a clear watch post.
    private bool SpreadGarrison(Nation nation, Building[] sites, Citizen[] people)
    {
        if (!nation.Computer || nation.Operation is not null) return false;
        foreach (var yard in sites)
        {
            if (yard.Kind != BuildingKind.Barracks || !yard.Complete || yard.Health <= 0 ||
                yard.Nation != nation.Id) continue;
            var idle = people.Where(c => c.Order == Order.Hold && FreeDefender(c, nation) &&
                    c.Position.DistanceTo(yard.Position) < 6 && (!UsesFieldRations(c) || FieldDays(c) >= 1))
                .OrderByDescending(c => (c.Position - yard.Position).LengthSquared).ThenBy(c => c.Id).ToArray();
            if (idle.Length < 5 || FindEnemy(nation.Id, yard.Position, 30, true) is not null) continue;

            var barrier = TravelBarrier(nation.Id);
            foreach (var guard in idle.Take(16))
            {
                var offset = guard.Position - yard.Position;
                float angle = MathF.Atan2(offset.Y, offset.X);
                for (int i = 0; i < 24; i++)
                {
                    int side = i % 2 == 0 ? 1 : -1;
                    var post = yard.Position + Point.Polar(angle + side * ((i + 1) / 2) * .17f, 6.5f + i % 5);
                    if (!Terrain.Walkable(post) || barrier.Blocks(post) || Paving.SpeedAt(post) > 1 ||
                        Borders.OwnerAt(post) != nation.Id || HasDiplomacy && Demilitarised(nation.Id, post) ||
                        !Navigation.Clear(guard.Position, post, barrier)) continue;
                    var step = post - guard.Position;
                    var heading = step * (1 / step.Length);
                    // Opposing traffic within the first metre should stop a
                    // new order. Someone already behind can safely separate.
                    bool Obstructed(Citizen c)
                    {
                        if (c == guard || c.Embarked != 0 || c.Health <= 0) return false;
                        if (c.Position.DistanceTo(post) < 1.1f || c.Moving && c.Destination.DistanceTo(post) < 1.1f)
                            return true;
                        var relative = c.Position - guard.Position;
                        float along = Dot(relative, heading);
                        return along > 0 && (relative - heading * Math.Min(1, along)).LengthSquared <
                            TrafficGrid.StreetSpacingSquared(guard, c);
                    }
                    if (people.Any(Obstructed)) continue;
                    if (sites.Any(site => site.Complete && site.Kind is not (BuildingKind.Road or BuildingKind.Wall) &&
                        (BuildingEntrance(site).DistanceTo(post) < 2.2f || site.Kind == BuildingKind.House &&
                         site.Position.DistanceTo(post) < 4))) continue;
                    if (Command(nation.Id, [guard.Id], Order.Move, post, Formation.Line) == 1) return true;
                }
            }
        }
        return false;
    }

    private bool IndependentPostMarch(Citizen guard)
    {
        if (guard.Unit is null || !guard.Moving || guard.RouteRoadRevision != State.RoadRevision ||
            guard.Activity != Activity.Marching || guard.Order != Order.Move || guard.ManualMilitaryOrder ||
            guard.Company != 0 || guard.JoiningCompany != 0 || guard.Orders.Count > 0 ||
            guard.Objective is not null || guard.GuardDestination != 0 || guard.Embarked != 0 ||
            guard.AwaitingDeployment || guard.DeploymentRally is not null || guard.ReturningToSafety ||
            guard.Reserved || guard.Destination != guard.OrderPoint || guard.Path[^1] != guard.Destination) return false;
        var nation = State.Nations[guard.Nation];
        return nation.Computer && nation.Operation is null && nation.Raid?.Troops.Contains(guard.Id) != true;
    }

    private bool NearPost(Citizen guard, Building site) =>
        site.Nation == guard.Nation && site.Complete && site.Health > 0 &&
        (site.Kind == BuildingKind.Barracks ? site.Position.DistanceTo(guard.Position) <= 10.5f :
            (site.Kind == BuildingKind.House || Rules.Buildings[site.Kind].Jobs > 0) &&
            site.Position.DistanceTo(guard.Position) <= 5);

    // A guard can be sent to relieve a queue at a workshop or house as well
    // as a barracks. Discard obsolete bends only after finding a walkable exit.
    private bool TryPostBypass(Citizen guard, Point heading, RouteObstacles obstacle)
    {
        int legs = guard.Path.Count - guard.Waypoint;
        if (guard.TrafficWait < 8 || legs < 2 || !IndependentPostMarch(guard) ||
            !_sites.Around(guard.Position, 11).Any(site => NearPost(guard, site))) return false;
        int goal = guard.Path.Count - 1;
        if (guard.Position.DistanceTo(guard.Destination) < 5)
            return WalkAroundCrowd(guard, heading, obstacle, goal, clearExit: true);
        if (legs >= 7 && WalkAroundCrowd(guard, heading, obstacle, goal, bypassOrigin: true)) return true;
        return WalkAroundCrowd(guard, heading, obstacle, goal, clearExit: true);
    }

    // A packed ring can leave no legal first step. Once workers, supply
    // and recruits have had priority, let one free sentry step outwards.
    private bool OpenPostLane(Nation nation, Building[] sites, Citizen[] people)
    {
        var waiting = people.Where(c => c.TrafficWait >= 8 && c.Path.Count - c.Waypoint >= 2 &&
                IndependentPostMarch(c) && c.Nation == nation.Id)
            .OrderByDescending(c => c.TrafficWait).ThenBy(c => c.Id).Take(3);
        foreach (var walker in waiting)
        {
            var yard = sites.FirstOrDefault(b => NearPost(walker, b));
            if (yard is null || FindEnemy(nation.Id, walker.Position, 30, true) is not null) continue;
            var nearby = people.Where(c => c.Health > 0 && c.Embarked == 0 &&
                (c.Position.DistanceTo(walker.Position) < 8 || c.Moving && c.Destination.DistanceTo(walker.Position) < 8)).ToArray();
            var guards = nearby.Where(c => c.Order is Order.Hold or Order.Move && FreeDefender(c, nation) &&
                    c.Position.DistanceTo(walker.Position) <= 3 && (!UsesFieldRations(c) || FieldDays(c) >= 1))
                .OrderBy(c => (c.Position - walker.Position).LengthSquared).ThenBy(c => c.Id).ToArray();
            if (guards.Length > 0 && guards[0].Position.DistanceTo(walker.Position) < .8f &&
                YieldFromLane(nation, sites, walker, yard, nearby, guards, false)) return true;
        }
        return false;
    }

    private static bool FreeDefender(Citizen c, Nation nation) =>
        c.Nation == nation.Id && c.Health > 0 && c.Unit is not null && c.Activity == Activity.Guarding &&
        !c.Moving && c.Company == 0 && c.Embarked == 0 && c.Objective is null &&
        nation.Raid?.Troops.Contains(c.Id) != true && !c.ManualMilitaryOrder && !c.AwaitingDeployment &&
        c.JoiningCompany == 0 && c.DeploymentRally is null && !c.ReturningToSafety &&
        !c.Reserved && c.GuardDestination == 0 && c.Orders.Count == 0;

    // A recruit without a company or rally point can hold its training position
    // indefinitely. Move at most one guard off the entrance every four planning reviews.
    private void OpenServiceLane(Nation nation, Building[] sites, Citizen[] people)
    {
        if (!nation.Computer || nation.Operation is not null || Tick / (Rules.TickRate * 4) % 4 != nation.Id % 4) return;
        // An occupied ring can leave every distant post unavailable. Cap
        // the total searches, but allow a short guard step later in the
        // same review when no distant order could actually be issued.
        int postSearches = 0, attempts = 0;
        // An independent soldier may have found a stocked door but be
        // unable to reach it past earlier arrivals. Only a missed meal
        // warrants displacing an idle guard ahead of civilian deliveries.
        if (HasLocalInventories)
            foreach (var soldier in people)
            {
                if (!soldier.ReturningToSafety || soldier.ShortMeals == 0 || !soldier.Moving ||
                    soldier.Activity != Activity.Marching || soldier.ManualMilitaryOrder ||
                    !NeedsPersonalSupply(nation.Id, soldier)) continue;
                var depot = sites.FirstOrDefault(s => s.Position.DistanceTo(soldier.Position) <= 10 &&
                    DepotCapacity(s, Resource.Food) > 0 && BuildingEntrance(s).DistanceTo(soldier.OrderPoint) <= RationReach &&
                    RationStock(s) >= Rules.Meal);
                if (depot is not null && ClearPost(soldier, depot, 2)) return;
            }
        foreach (var carrier in people)
        {
            if (carrier.Cargo <= 0 || carrier.Embarked != 0 || carrier.TrafficWait == 0) continue;
            bool builder = carrier.Activity == Activity.GoingToWork && carrier.Supply is { Collected: true };
            if (!builder && carrier.Activity != Activity.Hauling) continue;
            var yard = !builder && Time - carrier.NextAction >= 4 * Rules.SecondsPerDay
                ? sites.FirstOrDefault(s => s.Kind == BuildingKind.Barracks && s.Complete &&
                    s.Position.DistanceTo(carrier.Position) <= 7)
                : null;
            // Only reposition idle defenders after ordinary queue avoidance
            // has failed. Leave active garrisons, companies and orders intact.
            // A carrier weaving between defenders can move a few centimetres
            // each review, repeatedly clearing its consecutive wait counter.
            bool overdue = !builder && carrier.Supply is null && !carrier.CargoAlreadyCounted &&
                carrier.Storehouse > 0 && Time - carrier.NextAction >= 4 * Rules.SecondsPerDay;
            if (yard is null && HasLocalInventories && (carrier.TrafficWait >= 24 || overdue) &&
                carrier.WorkOrder == WorkerOrder.Automatic && Day - carrier.RestedDay >= 8)
                yard = sites.FirstOrDefault(s => s.Complete && s.Health > 0 &&
                    (s.Kind is BuildingKind.Warehouse or BuildingKind.TownHall or BuildingKind.Farmhouse ||
                        s.Id == carrier.Storehouse && Rules.Buildings[s.Kind].Recipe is not null) &&
                    (BuildingEntrance(s).DistanceTo(carrier.Position) <= 3 || AtFrontage(s, carrier.Position)));
            // A new freight worker may have no home or recorded rest yet.
            // Only the receiving workshop can ask for a guard to make way.
            if (yard is null && HasLocalInventories && carrier.WorkOrder == WorkerOrder.Freight &&
                carrier.Freight is { Loaded: true, LoadedDay: > 0, TreatyId: 0 } trip &&
                Day - trip.LoadedDay >= 4 && carrier.CargoKind == trip.Material &&
                State.Buildings.TryGetValue(trip.Destination, out var mill) && mill.Nation == nation.Id &&
                mill.Complete && mill.Health > 0 && Rules.Buildings[mill.Kind].Recipe is not null &&
                AtFrontage(mill, carrier.Position)) yard = mill;
            if (yard is not null && ClearPost(carrier, yard, 3)) return;
        }

        if (OpenHomewardLane(nation, sites, people) || SpreadGarrison(nation, sites, people)) return;

        // Let deliveries go first. A guard can also block a civilian's
        // commute for years, especially along a barracks or housing row.
        foreach (var walker in people)
        {
            // A paid recruit can be surrounded on every side. Require
            // a sustained wait right by the assigned training entrance.
            // A missing rest date by itself is never evidence of delay.
            if (walker.Activity == Activity.Training && TrainingYard(walker) is { } barracks &&
                barracks.Queue[0].Citizen == walker.Id)
            {
                var course = barracks.Queue[0];
                if (walker.Position.DistanceTo(walker.Destination) > 3) course.BlockedAtDoorDay = 0;
                else
                {
                    // A short sidestep resets TrafficWait even if the same
                    // crowd still blocks the entrance days later.
                    if (walker.TrafficWait > 0 && course.BlockedAtDoorDay == 0) course.BlockedAtDoorDay = Day;
                    if ((walker.TrafficWait >= 32 || course.BlockedAtDoorDay > 0 && Day - course.BlockedAtDoorDay >= 2)
                        && ClearPost(walker, barracks, 1.1f)) return;
                }
            }
            if (walker.TrafficWait < 3 || !walker.Moving || walker.Cargo > 0 ||
                walker.Activity is not (Activity.GoingHome or Activity.GoingToWork) ||
                !LatePedestrian(walker) || Day - walker.RestedDay < CampaignDate.DaysPerYear) continue;
            var yard = sites.FirstOrDefault(s => s.Complete && s.Health > 0 &&
                (s.Kind is BuildingKind.Barracks or BuildingKind.House && s.Position.DistanceTo(walker.Position) <= 5 ||
                    AtFrontage(s, walker.Position)));
            if (yard is not null && ClearPost(walker, yard, 1.1f)) return;
        }

        OpenPostLane(nation, sites, people);

        // Wide halls have seven service columns in three rows. A circle
        // around the door misses workers and guards in the outer rows.
        bool AtFrontage(Building site, Point position)
        {
            if ((site.Kind is not (BuildingKind.TownHall or BuildingKind.Warehouse or BuildingKind.Farmhouse) &&
                Rules.Buildings[site.Kind].Recipe is null) ||
                BuildingFootprint(site.Kind, site.Position) is not Footprint area) return false;
            Point offset = position - site.Position;
            return Math.Abs(offset.X) <= area.HalfExtents.X + ArrivalRadius && offset.Y >= area.HalfExtents.Y &&
                offset.Y <= EntranceDepth(site.Kind) + .4f + 2 * .56f + ArrivalRadius;
        }

        bool ClearPost(Citizen carrier, Building yard, float reach)
        {
            if (postSearches >= 3 || attempts >= 2) return false;
            // After a long wait a loaded carrier may need to pass defenders
            // who have already finished an automatic move beside the barracks.
            bool delayedLoad = HasLocalInventories && carrier.WorkOrder == WorkerOrder.Freight &&
                carrier.Freight is { Loaded: true, LoadedDay: > 0 } load && Day - load.LoadedDay >= 8 &&
                carrier.CargoKind == load.Material && carrier.Cargo > 0;
            var guard = people.Where(c => FreeDefender(c, nation) &&
                    (c.Order == Order.Hold || c.Order == Order.Move && (yard.Kind != BuildingKind.Barracks || delayedLoad)) &&
                    c.Position.DistanceTo(carrier.Position) <= reach &&
                    (carrier.Unit is null && carrier.Activity != Activity.GoingHome || !UsesFieldRations(c) || FieldDays(c) >= 1) &&
                    (c.Position.DistanceTo(yard.Position) < 6 || AtFrontage(yard, c.Position)))
                .OrderBy(c => c.Position.DistanceTo(carrier.Position)).ThenBy(c => c.Id).FirstOrDefault();
            if (guard is null) return false;
            if (FindEnemy(nation.Id, yard.Position, 30, true) is not null) return false;
            postSearches++;
            for (int i = 0; i < 24; i++)
            {
                // Remain on defence near the same building. Avoid roads, doors,
                // other guards, and any location outside the home territory.
                var post = yard.Position + Point.Polar((i + guard.Id % 24) * 2.399963f, 6.5f + i % 4);
                if (!Terrain.Walkable(post) || BlocksMovement(nation.Id, post) ||
                    post.DistanceTo(carrier.Position) < 4 || Paving.SpeedAt(post) > 1 || Borders.OwnerAt(post) != nation.Id ||
                    sites.Any(site => site.Complete && BuildingEntrance(site).DistanceTo(post) < 2.2f) ||
                    people.Any(c => c.Embarked == 0 && (c.Position.DistanceTo(post) < 1.1f ||
                        c.Moving && c.Destination.DistanceTo(post) < 1.1f))) continue;
                if (Command(nation.Id, [guard.Id], Order.Move, post, Formation.Line) == 1) return true;
                if (++attempts >= 2) break;
            }
            return false;
        }
    }
}
