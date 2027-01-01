namespace Sovereign.Core;

public sealed record CompanySupply(int Depot, int Company, bool Automatic = false);

public readonly record struct FieldSupplyStatus(float AverageDays, float LowestDays, int AtRisk, int Assigned);

public sealed partial class Simulation
{
    private bool UsesFieldRations(Citizen c) => HasLocalInventories && c.Unit is not null && c.Embarked == 0;
    public float RationCapacity => Rules.Meal * 4;
    public float PackTarget(Citizen soldier) => HasFood && State.Companies.TryGetValue(
        soldier.JoiningCompany!=0 ? soldier.JoiningCompany : soldier.Company,out var company)
        ? Rules.Meal*Math.Clamp(company.ProvisionDays>0 ? company.ProvisionDays : FoodPlan(soldier.Nation).ArmyDays,1,21) : RationCapacity;

    public const int ScoutPackDays = 60;

    // Only an explicit expedition order can fill the large pack. Normal
    // recruitment, convoy requests and automatic depot visits keep PackTarget.
    private IEnumerable<Building> ScoutStores(Citizen scout) =>
        _sites.Around(scout.Position, 11).Where(site =>
        {
            if (site.Nation != scout.Nation || DepotCapacity(site, Resource.Food) <= 0) return false;
            var door = BuildingEntrance(site);
            return door.DistanceTo(scout.Position) <= RationReach &&
                Navigation.Clear(scout.Position, door, TravelBarrier(scout.Nation));
        });

    public bool CanPackScout(Citizen scout) => scout.Unit == UnitKind.Scout && scout.Health > 0 &&
        scout.Embarked == 0 && scout.Field is not { Captor: >= 0 } && scout.Activity != Activity.Fighting &&
        ScoutStores(scout).Any();

    public (int Filled, float Food) PackScouts(int nation, IEnumerable<int> ids, int days)
    {
        if (days is < 1 or > ScoutPackDays || (uint)nation >= State.Nations.Count) return default;
        float free = UncommittedStock(nation, Resource.Food) - LockedReserve(nation);
        float total = 0;
        int filled = 0;
        var scouts = ids.Distinct().Select(id => State.Citizens.GetValueOrDefault(id)).OfType<Citizen>()
            .Where(c => c.Nation == nation && CanPackScout(c)).OrderBy(c => c.Rations).ThenBy(c => c.Id);
        foreach (var scout in scouts)
        {
            if (free <= .001f) break;
            float need = Math.Min(free, days * Rules.Meal - scout.Rations);
            if (need <= .001f) continue;
            float loaded = 0;
            if (HasLocalInventories)
            {
                State.Companies.TryGetValue(scout.JoiningCompany != 0 ? scout.JoiningCompany : scout.Company, out var company);
                float reserve = company is { AutoResupply: true } ? company.CivilianFoodReserve : 0;
                foreach (var store in ScoutStores(scout).OrderBy(b => b.Id))
                {
                    loaded += CollectRations(store, need - loaded, reserve, company);
                    if (loaded >= need - .001f) break;
                }
            }
            else
            {
                loaded = HasFood ? PackFood(nation, 0, need, true).Sum(l => l.Amount) : need;
                TransferFromStores(nation, Resource.Food, loaded);
            }
            if (loaded <= 0) continue;
            scout.Rations += loaded;
            BattleDelivery(scout, Resource.Food, loaded);
            free -= loaded;
            total += loaded;
            filled++;
        }
        return (filled, total);
    }

    // At roll call a returning soldier can be surrounded by friendly
    // guards, yet unable to reach the door. Check spare field rations
    // before asking an adjacent harvest worker for food.
    private void ShareFieldMeals(Nation nation, Citizen[] population, float meal,
        Dictionary<int, float>? civilianMeals = null, HashSet<int>? sent = null)
    {
        if (!nation.Computer || nation.Administration is { Supply: false } or { Paused: true }) return;
        bool Available(Citizen c) => c.Nation == nation.Id && c.Health > 0 && UsesFieldRations(c) &&
            c.Company == 0 && c.JoiningCompany == 0 && c.GuardDestination == 0 && c.DeploymentRally is null &&
            c.Activity != Activity.Fighting && !c.ManualMilitaryOrder && !c.Reserved && c.Orders.Count == 0;
        SpatialIndex<Citizen>? packs = null;
        SpatialIndex<Citizen>? harvest = null;
        List<Citizen>? waiting = null;
        foreach (var soldier in population)
        {
            if (!soldier.ReturningToSafety || !Available(soldier)) continue;
            float missing = MealDue(soldier, meal) - soldier.Rations;
            if (missing <= 0) continue;
            if (packs is null)
            {
                packs = new(RationReach);
                foreach (var other in population)
                    if (other.Rations > 2 * meal && other.ShortMeals == 0 && Available(other))
                        packs.Add(other.Position, other);
            }
            var barrier = TravelBarrier(nation.Id);
            foreach (var donor in packs.Around(soldier.Position, RationReach)
                .Where(c => c.Position.DistanceTo(soldier.Position) <= RationReach)
                .OrderBy(c => c.Position.DistanceTo(soldier.Position)).ThenBy(c => c.Id))
            {
                float surplus = donor.Rations - 2 * MealDue(donor, meal);
                if (surplus <= 0 || !Navigation.Clear(donor.Position, soldier.Position, barrier)) continue;
                float portion = Math.Min(missing, surplus);
                donor.Rations -= portion;
                soldier.Rations += portion;
                missing -= portion;
                if (missing <= 0) break;
            }
            if (missing <= 0 || civilianMeals is null || FoodDays(nation.Id, population.Length) < 2) continue;
            if (harvest is null)
            {
                if (civilianMeals.Values.Any(portion => portion < .999f)) continue;
                harvest = new(2);
                foreach (var worker in population)
                    if (worker.Nation == nation.Id && worker.CargoKind == Resource.Food && worker.Cargo > meal &&
                        !worker.CargoAlreadyCounted && worker.Activity == Activity.Hauling &&
                        worker.WorkOrder == WorkerOrder.Automatic && worker.Unit is null && worker.Health > 0 &&
                        worker.Supply is null && worker.Freight is null && worker.Resupply is null &&
                        worker.PendingTasks is not { Count: > 0 } && !worker.Reserved && worker.Embarked == 0 &&
                        State.Buildings.TryGetValue(worker.Workplace, out var field) && field.Nation == nation.Id &&
                        field.Kind is BuildingKind.Farm or BuildingKind.Pasture &&
                        State.Buildings.TryGetValue(worker.Storehouse, out var store) && store.Nation == nation.Id &&
                        DepotCapacity(store, Resource.Food) > 0 && worker.Position.DistanceTo(store.Position) <= 7)
                        harvest.Add(worker.Position, worker);
            }
            // Both people are physically in the delivery queue. A full
            // meal stays on the cart. Record only the part actually handed
            // over here, since AcceptDelivery credits the remaining load.
            var carrier = harvest.Around(soldier.Position, 1.25f)
                .Where(c => c.Cargo >= meal + missing && c.Position.DistanceTo(soldier.Position) <= 1.25f &&
                    Navigation.Clear(c.Position, soldier.Position, barrier))
                .OrderBy(c => c.Position.DistanceTo(soldier.Position)).ThenBy(c => c.Id).FirstOrDefault();
            if (carrier is null)
            {
                // At a crowded doorway an uncommitted helper can pass a
                // single meal across the queue. This never stocks a pack.
                if (HasFood)
                {
                    PassDepotMeal(soldier, population, missing, barrier);
                    if (soldier.Activity == Activity.Marching && soldier.Rations < MealDue(soldier,meal))
                        (waiting ??= []).Add(soldier);
                }
                continue;
            }
            carrier.Cargo -= missing;
            soldier.Rations += missing;
            BattleDelivery(soldier,Resource.Food,missing);
            nation.ProducedToday[(int)Resource.Food] += missing;
        }
        if (waiting is { Count: >= 2 }) DeliverGuardMeals(nation,population,waiting,meal,sent);
    }

    // Returning guards can be stuck behind the same street queue even
    // when the local warehouse is open. After civilian rounds, one free
    // clerk can take a single parcel to a stalled group on a safe route.
    private void DeliverGuardMeals(Nation nation, Citizen[] people, List<Citizen> waiting, float meal,
        HashSet<int>? sent)
    {
        int id = nation.Id;
        if (FoodPlan(id) is not { Automation:true, Distribute:true, PausedByPlayer:false }) return;
        bool Safe(Point p) => FindEnemy(id,p,9,true)==null;
        bool SafeLeg(Point from,Point to)
        {
            if (from.DistanceTo(to) > LocalReach || !Safe(from)) return false;
            if (from == to) return true;
            var path = TravelRoute(from,to,id);
            if (path.Count == 0 || TravelCost(from,path) > LocalReach) return false;
            foreach (var end in path)
            {
                int steps = Math.Max(1,(int)Math.Ceiling(from.DistanceTo(end)/RationReach));
                for (int i=1; i<=steps; i++)
                    if (!Safe(Point.Lerp(from,end,(float)i/steps))) return false;
                from = end;
            }
            return true;
        }
        foreach (var guard in waiting)
        {
            if (guard.TrafficWait < 6 || !Safe(guard.Position)) continue;
            var group = waiting.Where(c => c.Position.DistanceTo(guard.Position) <= RationReach &&
                (c.Position == guard.Position || Safe(c.Position) && StoreReachable(id,guard.Position,c.Position,RationReach)))
                .Take(Math.Max(2,(int)(10/meal))).ToArray();
            if (group.Length < 2) continue;
            float load = group.Sum(c=>MealDue(c,meal)-c.Rations);
            if (load > 10 || load > nation.Amount(Resource.Food)-LockedReserve(id)) continue;
            foreach (var site in _sites.Around(guard.Position,LocalReach+7)
                .OrderBy(s=>s.Position.DistanceTo(guard.Position)).ThenBy(s=>s.Id))
            {
                if (site.Nation != id || !site.Complete || site.Health <= 0 || site.Design?.Paused == true ||
                    DepotCapacity(site,Resource.Food) <= 0 || RationStock(site) < load ||
                    SettlementOf(site)?.OccupyingNation != null) continue;
                var door = BuildingEntrance(site);
                if (!SafeLeg(door,guard.Position)) continue;
                foreach (var clerk in people)
                {
                    if (sent?.Contains(clerk.Id)==true || !CanCarryMeal(clerk,id,true) ||
                        clerk.Orders.Count != 0 || !SafeLeg(clerk.Position,door)) continue;
                    foreach (var soldier in group)
                    {
                        float due = MealDue(soldier,meal)-soldier.Rations;
                        float issued = CollectRations(site,due);
                        soldier.Rations += issued;
                        if (issued > 0) BattleDelivery(soldier,Resource.Food,issued);
                    }
                    return;
                }
            }
        }
    }

    private void PassDepotMeal(Citizen soldier, Citizen[] people, float missing, RouteObstacles barrier)
    {
        int nation = soldier.Nation;
        if (State.Nations[nation].Amount(Resource.Food) - LockedReserve(nation) < missing ||
            FindEnemy(nation,soldier.Position,9,true)!=null) return;

        // A crowded gate may require two hands to pass the same parcel.
        // Keep the last hop local, and require a clear walk for every leg.
        var queue = new SpatialIndex<Citizen>(RationReach);
        foreach (var helper in people)
        {
            if (helper == soldier || helper.Nation != nation || helper.Health <= 0 || !helper.Adult ||
                helper.Embarked != 0 || helper.Cargo > 0 || helper.Reserved || helper.Migration != null ||
                helper.Supply != null || helper.Resupply != null || helper.Freight != null || helper.PausedDelivery != null ||
                helper.ManualMilitaryOrder || helper.Orders.Count != 0 || helper.Company != 0 ||
                helper.JoiningCompany != 0 || helper.DeploymentRally != null || helper.GuardDestination != 0 ||
                helper.WorkOrder != WorkerOrder.Automatic || helper.PendingTasks is { Count: > 0 } ||
                helper.PausedWorkQueue || helper.AgentMission!=0 || helper.Court!=null || helper.Wild!=null ||
                helper.StrikeUntilDay>Day || helper.IslandCamp!=0 ||
                (helper.Activity is not (Activity.Idle or Activity.Working or Activity.Guarding) &&
                 !(helper.Unit != null && helper.ReturningToSafety && helper.Activity == Activity.Marching && helper.TrafficWait >= 6)) ||
                helper.Position.DistanceTo(soldier.Position)>2*RationReach) continue;
            queue.Add(helper.Position,helper);
        }
        bool Clear(Point a, Point b) => a.DistanceTo(b)<=RationReach &&
            (a==b || Navigation.Clear(a,b,barrier));
        foreach (var site in _sites.Around(soldier.Position, 3 * RationReach + 7))
        {
            if (site.Nation != nation || !site.Complete || site.Health <= 0 || site.Design?.Paused==true ||
                DepotCapacity(site, Resource.Food) <= 0 || RationStock(site) < missing ||
                SettlementOf(site)?.OccupyingNation != null) continue;
            var door = BuildingEntrance(site);
            if (door.DistanceTo(soldier.Position) > 3 * RationReach ||
                FindEnemy(nation, door, 9, true) != null) continue;
            foreach (var helper in queue.Around(door,RationReach))
            {
                if (!Clear(helper.Position,door)) continue;
                if (!Clear(helper.Position,soldier.Position) &&
                    !queue.Around(soldier.Position,RationReach).Any(last=>last!=helper &&
                        Clear(last.Position,soldier.Position) && Clear(last.Position,helper.Position))) continue;
                float issued = CollectRations(site,missing);
                soldier.Rations += issued;
                if (issued > 0) BattleDelivery(soldier, Resource.Food, issued);
                return;
            }
        }
    }

    public int AssignCompanySupply(int nation, IEnumerable<int> workers, int depotId, int companyId, bool automatic = false)
    {
        if (!HasLocalInventories || !State.Companies.TryGetValue(companyId, out var company) || company.Nation != nation ||
            !State.Buildings.TryGetValue(depotId, out var store) || store.Nation != nation || DepotCapacity(store, Resource.Food) <= 0 ||
            company.Members.Length == 0) return 0;
        int assigned = 0;
        foreach (int id in workers.Distinct())
        {
            if (!State.Citizens.TryGetValue(id, out var worker) || !CanOrder(worker, nation) || worker.Cargo > .001f ||
                TravelRoute(worker.Position, Entrance(store, id), nation).Count == 0) continue;
            Release(worker);
            worker.PendingTasks = null;
            worker.WorkOrder = WorkerOrder.Resupply;
            worker.Resupply = new CompanySupply(depotId, companyId, automatic);
            assigned++;
        }
        return assigned;
    }

    private void ResupplyAtDepots()
    {
        foreach (var step in ReviewDepotSupply()) { }
    }

    private IEnumerable<byte> ReviewDepotSupply()
    {
        if (!HasLocalInventories) yield break;
        int checkedSoldiers = 0;
        foreach (var soldier in MovementRoster())
        {
            if (++checkedSoldiers % 64 == 0 && SliceDue) yield return 0;
            if (soldier.Health > 0 && soldier.Resupply is { Automatic: true }) RecheckCarrier(soldier);
            if (soldier.Health <= 0 || !UsesFieldRations(soldier)) continue;
            RefitAtDepot(soldier);
            var owner = State.Nations[soldier.Nation];
            bool independent = (owner.Computer || CanFetchOwnRations(soldier, owner)) && soldier.Company == 0 &&
                soldier.JoiningCompany == 0 && soldier.DeploymentRally is null && soldier.Orders.Count == 0 &&
                !soldier.ManualMilitaryOrder && !soldier.Reserved;
            float threshold = HasFood && soldier.Company!=0 ? PackTarget(soldier) : Math.Min(PackTarget(soldier), FieldMeal(soldier) *
                (independent && soldier.Unit == UnitKind.Scout ? 3 : 2));
            Point? pickup = soldier.Rations < threshold ? RefillNearbyRations(soldier) : null;
            if (!independent) continue;
            if (soldier.Rations >= threshold)
            {
                if (owner.Computer)
                {
                    bool done = CompletedDepotWalk(owner, soldier, pickup);
                    EndRetreat(soldier);
                    if (done) HoldAtPickup(soldier);
                }
                else FinishRationWalk(soldier);
                continue;
            }
            ReturnForProvisions(soldier);
        }
    }

    // Player recruits without a company or rally can otherwise starve
    // just outside their barracks. Explicit orders always take precedence.
    private static bool CanFetchOwnRations(Citizen soldier, Nation owner) =>
        soldier.AwaitingDeployment && owner.Administration is { Supply: true, Paused: false } &&
        soldier.GuardDestination == 0 &&
        soldier.Activity != Activity.Fighting && (soldier.ReturningToSafety ||
            soldier.Order == Order.Hold && !soldier.Moving);

    // Only called for a provisioned, independent AI soldier. A pickup can
    // succeed several metres before the chosen service point. Continuing
    // all the way to that point can trap the next soldier in the queue.
    private bool CompletedDepotWalk(Nation owner, Citizen soldier, Point? pickup)
    {
        if (!soldier.ReturningToSafety && pickup is null) return false;
        if (soldier.Order != Order.Move || soldier.Objective is not null || soldier.GuardDestination != 0 ||
            soldier.Activity is not (Activity.Marching or Activity.Guarding) || soldier.OrderPoint != soldier.Destination ||
            owner.Operation is not null || owner.Raid?.Troops.Contains(soldier.Id) == true) return false;
        if (soldier.ReturningToSafety) return true;

        // Older campaigns cleared the retreat flag on pickup but retained
        // its path. Only retire a duplicate approach after another real
        // issue at the same counter, with a friendly guard already there.
        return soldier.Moving && pickup is Point door && door.DistanceTo(soldier.OrderPoint) <= RationReach &&
            _people.Around(soldier.OrderPoint, 2).Any(other => other != soldier && other.Nation == owner.Id &&
                other.Unit is not null && other.Health > 0 && other.Embarked == 0 && !other.Moving &&
                other.Activity == Activity.Guarding && other.Position.DistanceTo(soldier.OrderPoint) <= ArrivalRadius);
    }

    private static void FinishRationWalk(Citizen soldier)
    {
        if (!soldier.AwaitingDeployment || !soldier.ReturningToSafety || soldier.Company != 0 || soldier.ManualMilitaryOrder) return;
        EndRetreat(soldier);
        HoldAtPickup(soldier);
    }

    private static void HoldAtPickup(Citizen soldier)
    {
        soldier.Path.Clear();
        soldier.Waypoint = 0;
        soldier.Order = Order.Hold;
        soldier.OrderPoint = soldier.Position;
        soldier.Activity = Activity.Guarding;
    }

    private void ReturnForProvisions(Citizen soldier)
    {
        // Company trains and player commands have their own policies. A lone
        // scout or guard must actually walk back, including around walls.
        if (soldier.Activity == Activity.Fighting && FieldDays(soldier) >= 1 || Time < soldier.NextAction) return;
        soldier.NextAction = Time + 4;
        var choices = State.Buildings.Values.Where(site => site.Nation == soldier.Nation &&
                DepotCapacity(site, Resource.Food) > 0 && LocalStock(site, Resource.Food) >= Rules.Meal)
            .OrderBy(site => site.Position.DistanceTo(soldier.Position)).ThenBy(site => site.Id);
        foreach (var depot in choices)
        {
            if (RationStock(depot) < Rules.Meal || FindEnemy(soldier.Nation, depot.Position, 9, true) is not null) continue;
            var door = BuildingEntrance(depot);
            if (soldier.ReturningToSafety && soldier.Moving && soldier.TrafficWait >= Rules.TickRate &&
                TryOpenPickup(soldier, door, TravelBarrier(soldier.Nation)))
            {
                soldier.OrderPoint = soldier.Destination;
                return;
            }
            var goal = Entrance(depot, soldier.Id);
            if (TryRationApproach(soldier, depot, out var nearby))
            {
                goal = nearby;
                // This approach has a verified route. A failed trip to the old
                // destination can otherwise block even a new order for days.
                soldier.RetryRouteAt = 0;
            }
            // A crowded service position can stop a soldier just around the
            // corner. Walk to the actual ration door instead of repeatedly
            // requesting the same offset or handing food through a wall.
            if (soldier.Position.DistanceTo(goal) <= 1.3f &&
                !Navigation.Clear(soldier.Position, door, TravelBarrier(soldier.Nation)))
                goal = door;
            if (soldier.ReturningToSafety && soldier.Moving && soldier.OrderPoint == goal && soldier.TrafficWait < 16) return;
            if (Command(soldier.Nation, [soldier.Id], Order.Move, goal, Formation.Column, preserveQueue: true) == 0) continue;
            AvoidRationQueue(soldier);
            if (!soldier.ReturningToSafety) soldier.PreRetreatStance = soldier.Stance;
            soldier.ReturningToSafety = true;
            soldier.Stance = SoldierStance.Passive;
            return;
        }
    }

    private const float RationReach = 4.5f;

    // Already walking to a stocked counter. A nearby open spot may
    // be reachable even if the original approach has filled up.
    private bool TryOpenPickup(Citizen person, Point door, RouteObstacles barrier)
    {
        var inward = door - person.Position;
        return inward.Length > .01f && inward.Length <= RationReach + 2.5f &&
            WalkAroundCrowd(person, inward * (1 / inward.Length), barrier, pickupDoor: door);
    }

    // The end of a walk may be short of its target by the arrival radius.
    // At a corner that can leave a wall between the traveller and the food.
    // Try a short step onto the apron before planning a trip around the block.
    private bool TryClearPickup(Citizen person, Point door, RouteObstacles barrier, out Point stop)
    {
        stop = default;
        if (person.Position.DistanceTo(door) > RationReach + ArrivalRadius ||
            Navigation.Clear(person.Position, door, barrier)) return false;
        for (float distance = 1; distance <= 3; distance += .5f)
        for (int i = 0; i < 16; i++)
        {
            var direction = Point.Polar(i * MathF.Tau / 16, 1);
            var point = person.Position + direction * distance;
            var approach = point - direction * ArrivalRadius;
            if (point.DistanceTo(door) > RationReach || approach.DistanceTo(door) > RationReach ||
                !Terrain.Walkable(point) || barrier.Blocks(point) ||
                !Navigation.Clear(person.Position, point, barrier) || !Navigation.Clear(approach, door, barrier) ||
                !Navigation.Clear(point, door, barrier) || !RoomToStep(person, point) || !RoomToStep(person, approach))
                continue;
            stop = point;
            return true;
        }
        return false;
    }

    // A packed lane can sit between two clear waypoints. Look through
    // the first bends before entering it, while there is space to turn.
    private void AvoidRationQueue(Citizen soldier)
    {
        Point start = soldier.Position;
        float distance = 0, sample = 3;
        for (int i = soldier.Waypoint; i < soldier.Path.Count && sample <= 12; i++)
        {
            Point end = soldier.Path[i];
            float length = start.DistanceTo(end);
            for (; sample <= 12 && sample <= distance + length; sample += 1.5f)
            {
                Point ahead = Point.Lerp(start, end, (sample - distance) / length);
                if (!_steps.Congested(soldier.Nation, ahead, Day)) continue;
                var jam = new Footprint(ahead, new Point(2, 2));
                if (!jam.Contains(soldier.Destination) && !jam.Contains(soldier.Position))
                    RouteAround(soldier, TravelBarrier(soldier.Nation), jam, limitDetour: true, tryCorners: true);
                return;
            }
            distance += length;
            start = end;
        }
    }

    // A clear doorway may still have a gridlocked approach. Near the store,
    // compare eight possible pickup points within the normal 4.5 m reach.
    // This only chooses a destination. RefillNearbyRations still rechecks
    // distance, obstructions, live stock and reservations on arrival.
    private bool TryRationApproach(Citizen soldier, Building depot, out Point target, bool training = false,
        float walkLimit = ProvisionReach)
    {
        var door = BuildingEntrance(depot);
        target = default;
        if (soldier.Position.DistanceTo(door) > (training ? walkLimit + RationReach - ArrivalRadius : 12)) return false;
        float best = float.PositiveInfinity;
        var barrier = TravelBarrier(soldier.Nation);
        if (TryClearPickup(soldier, door, barrier, out target)) return true;
        for (int i = 0; i < 8; i++)
        {
            // Movement can finish one arrival radius short in a crowd.
            Point point = door + Point.Polar(i * MathF.Tau / 8, RationReach - ArrivalRadius - .01f);
            if (training && soldier.Position.DistanceTo(point) > walkLimit) continue;
            if (!Terrain.Walkable(point) || barrier.Blocks(point) || !Navigation.Clear(point, door, barrier)) continue;
            var route = TravelRoute(soldier.Position, point, soldier.Nation);
            if (route.Count == 0) continue;
            float cost = TravelCost(soldier.Position, route);
            foreach (var node in route)
                foreach (var other in _people.Around(node, 2))
                    if (other.Nation == soldier.Nation && other.Id != soldier.Id && other.Position.DistanceTo(node) < 2)
                        cost += other.TrafficWait > 0 ? 5 : 1;
            if (cost >= best) continue;
            best = cost;
            target = point;
        }
        return float.IsFinite(best);
    }

    private float RationStock(Building depot, float reserve = 0) =>
        Math.Max(0, LocalStock(depot, Resource.Food) - ReservedAt(depot.Id, Resource.Food) - reserve);

    public float AvailableRations(Company company, Building depot) =>
        depot.Nation != company.Nation || DepotCapacity(depot, Resource.Food) <= 0 ? 0 :
        RationStock(depot, company.AutoResupply ? company.CivilianFoodReserve : 0);

    private Point? RefillNearbyRations(Citizen soldier)
    {
        Point? pickup = null;
        int companyId = soldier.JoiningCompany != 0 ? soldier.JoiningCompany : soldier.Company;
        float reserve = State.Companies.TryGetValue(companyId, out var joining) && joining.AutoResupply
            ? joining.CivilianFoodReserve : 0;
        var depots = _sites.Around(soldier.Position, 11).Where(site => site.Nation == soldier.Nation &&
                DepotCapacity(site, Resource.Food) > 0 && RationStock(site, reserve) > .01f)
            .Select(site => (Site: site, Door: BuildingEntrance(site)))
            .Where(site => site.Door.DistanceTo(soldier.Position) <= RationReach && Navigation.Clear(soldier.Position, site.Door, TravelBarrier(soldier.Nation)))
            .OrderBy(site => site.Door.DistanceTo(soldier.Position)).ThenBy(site => site.Site.Id);
        // A nearly empty store shouldn't prevent an adjacent depot from
        // supplying this meal. Leave further top-ups to the regular review.
        foreach (var depot in depots)
        {
            float collected = CollectRations(depot.Site, PackTarget(soldier) - soldier.Rations, reserve, joining);
            soldier.Rations += collected;
            BattleDelivery(soldier,Resource.Food,collected);
            if (collected > 0) pickup = depot.Door;
            if (soldier.Rations >= Rules.Meal) break;
        }
        return pickup;
    }

    private void SendRecruitToFood(Citizen soldier)
    {
        if (Time < soldier.NextAction) return;
        soldier.NextAction = Time + 4;
        float reserve = State.Companies.TryGetValue(soldier.JoiningCompany, out var joining) && joining.AutoResupply
            ? joining.CivilianFoodReserve : 0;
        var depots = State.Buildings.Values.Where(depot => depot.Nation == soldier.Nation && DepotCapacity(depot, Resource.Food) > 0 &&
                RationStock(depot, reserve) >= Rules.Meal && FindEnemy(soldier.Nation, depot.Position, 10, true) == null)
            .OrderBy(depot => depot.Position.DistanceTo(soldier.Position)).ThenBy(depot => depot.Id);
        foreach (var depot in depots)
            if (Command(soldier.Nation, [soldier.Id], Order.Move, BuildingEntrance(depot), Formation.Column, preserveQueue: true) > 0)
                return;
    }

    private float CollectRations(Building depot, float requested, float reserve = 0, Company? company = null)
    {
        float amount = Math.Min(requested, RationStock(depot, reserve));
        if (amount <= 0) return 0;
        if(HasFood)amount=PackFood(depot.Nation,depot.Id,amount,company?.FieldFood?.SoonestExpiry!=true).Sum(l=>l.Amount);
        depot.Inventory![(int)Resource.Food] -= amount;
        TransferFromStores(depot.Nation, Resource.Food, amount);
        return amount;
    }

    // A carrier may be on the road for several mealtimes. Order against the
    // missing food on arrival, crediting loads already on their way.
    private float DispatchLoad(Company company, Citizen[] needy, float payload)
    {
        float outward = Math.Max(0, company.ExpectedRoundTrip * .5f);
        double dayTicks = (double)Rules.TickRate * Rules.SecondsPerDay;
        int meals = (int)((Tick % dayTicks + Math.Ceiling(outward * Rules.TickRate)) / dayTicks);
        float standard = Rules.Meal * (PolicyActive(company.Nation, CivicPolicy.Rationing) ? .86f : 1);
        float missing = 0;
        float daily = 0;
        bool longRoute = outward >= Rules.SecondsPerDay;
        foreach (var soldier in longRoute ? FieldMembers(company) : needy)
        {
            daily += FieldMeal(soldier);
            float due = meals == 0 ? 0 : MealDue(soldier, standard) + (meals - 1) * standard;
            missing += Math.Max(0,PackTarget(soldier) - Math.Max(0, soldier.Rations - due));
        }
        float inbound = 0;
        foreach (var other in State.Citizens.Values)
            if (other.Resupply?.Company == company.Id && CarriesConvoyFood(other))
                inbound += other.Cargo;
        missing -= inbound;
        // A third shift can wait at the depot while the first two make
        // their rounds. With only a pair, send each day's shortfall.
        float batch = daily * (company.CarrierLimit >= 3 ? 2 : 1);
        if (longRoute && missing < Math.Min(payload, batch) - .001f &&
            (inbound > 0 || FieldDays(needy[0]) >= 1)) return 0;
        return missing < .01f ? 0 : Math.Min(payload, missing);
    }

    private void CarryRations(Citizen worker, CompanySupply assignment)
    {
        // A paid-for load can finish its trip even if the store falls.
        var depot = State.Buildings.GetValueOrDefault(assignment.Depot);
        if (!State.Companies.TryGetValue(assignment.Company, out var company) ||
            company.Nation != worker.Nation || company.Members.Length == 0 ||
            worker.Cargo <= 0 && (depot is null || depot.Nation != worker.Nation || DepotCapacity(depot, Resource.Food) <= 0))
        {
            UnassignFreight(worker, "A company or supply depot is unavailable");
            return;
        }
        if (worker.Cargo > 0 && worker.CargoKind != Resource.Food)
        {
            DeliverKit(worker, company);
            return;
        }
        if (worker.Cargo <= 0 && DispatchKit(worker, company, depot!)) return;
        var needy = company.Members.Where(State.Citizens.ContainsKey).Select(id => State.Citizens[id])
            .Where(c => c.Health > 0 && UsesFieldRations(c) && c.Rations <= PackTarget(c) - .1f)
            .OrderBy(FieldDays).ThenBy(c => c.Id).ToArray();
        if (needy.Length == 0)
        {
            if (assignment.Automatic && worker.Cargo <= 0 && !ReachSupply(worker, Entrance(depot!, worker.Id))) return;
            worker.NextAction = Time + 1;
            return;
        }
        if (worker.Cargo <= 0)
        {
            if (!ReachSupply(worker, Entrance(depot!, worker.Id)))
            {
                if (worker.RouteFailures >= 3) ReportFailedDelivery(worker, company, "The company supply depot cannot be reached");
                return;
            }
            worker.CargoKind = Resource.Food;
            float payload = CartCapacity(worker.Nation);
            float request = assignment.Automatic ? DispatchLoad(company, needy, payload)
                : Math.Min(payload, needy.Sum(c => PackTarget(c) - c.Rations));
            float reserve = assignment.Automatic ? company.CivilianFoodReserve : 0;
            float available = Math.Min(request, RationStock(depot!, reserve));
            float load = LoadTeam(worker, available, company.HireCarts, company.ReserveTreasury);
            worker.Cargo = CollectRations(depot!, load, reserve, company);
            worker.CargoAlreadyCounted = worker.Cargo > 0;
            if (worker.Cargo > 0)
            {
                WorkedAs(worker, "Company supply carrier", depot!.Id);
                RequestConvoyGuard(worker, needy[0].Position);
            }
            worker.Activity = worker.Cargo > 0 ? Activity.Hauling : Activity.Idle;
            if (worker.Cargo <= 0) worker.NextAction = Time + 1.5f;
            return;
        }
        // Give every reachable soldier their next meal before filling packs.
        var recipients = needy.Where(c => c.Position.DistanceTo(worker.Position) <= 3 &&
            Navigation.Clear(worker.Position, c.Position, TravelBarrier(worker.Nation))).ToArray();
        for (int pass = 1; pass <= 4 && worker.Cargo > 0; pass++)
        {
            foreach (var soldier in recipients)
            {
                float goal = pass == 4 ? PackTarget(soldier) : Math.Min(PackTarget(soldier), FieldMeal(soldier) * pass);
                float moved = Math.Min(worker.Cargo, goal - soldier.Rations);
                if (moved <= 0) continue;
                soldier.Rations += moved;
                BattleDelivery(soldier,Resource.Food,moved,assignment);
                worker.Cargo -= moved;
                company.LastRationDelivery = Tick;
                company.DeliveredSinceReview += moved;
            }
            if (recipients.Length < needy.Length && needy.Any(c => FieldDays(c) + .001f < pass)) break;
        }
        if (worker.Cargo <= 0)
        {
            worker.CartInUse = false;
            worker.CargoAlreadyCounted = false;
            worker.NextAction = Time + .6f;
            return;
        }
        var front = needy.Where(c => c.Rations <= PackTarget(c) - .1f)
            .OrderBy(FieldDays).ThenBy(c => c.Position.DistanceTo(worker.Position)).FirstOrDefault();
        if (front is null) { worker.NextAction = Time + 1; return; }
        worker.Activity = Activity.Hauling;
        if (!CarrierTravel(worker, AccessiblePoint(worker.Nation, front.Position, 2.5f, worker.Position)) && worker.RouteFailures >= 3)
            ReportFailedDelivery(worker, company, "The supply carrier cannot reach the company");
    }

    private void ReportFailedDelivery(Citizen worker, Company company, string reason)
    {
        company.FailedDeliveries++;
        company.SupplyBlocker = reason;
        UnassignFreight(worker, reason);
    }

    public FieldSupplyStatus FieldSupply(Company company)
    {
        var soldiers = FieldMembers(company).ToArray();
        return new FieldSupplyStatus(soldiers.Length == 0 ? 0 : soldiers.Average(FieldDays),
            soldiers.Length == 0 ? 0 : soldiers.Min(FieldDays),
            soldiers.Count(soldier => FieldDays(soldier) < 1),
            State.Citizens.Values.Count(worker => worker.Health > 0 && worker.Resupply?.Company == company.Id));
    }

    // Overview only needs the shortage count. Counting assigned carriers for
    // every company would scan the whole population once per row.
    public int HungryMembers(Company company) => FieldMembers(company).Count(soldier => FieldDays(soldier) < 1);

    private IEnumerable<Citizen> FieldMembers(Company company) => company.Members
        .Select(State.Citizens.GetValueOrDefault)
        .OfType<Citizen>().Where(soldier => soldier.Health > 0 && soldier.Field is not {Captor:>=0} && UsesFieldRations(soldier));

    private void ReviewCompanySupply()
    {
        if (!HasLocalInventories) return;
        long second = Tick / Rules.TickRate;
        foreach (var company in State.Companies.Values)
        {
            if (company.Archived || company.Id % 8 != second % 8) continue;
            var soldiers = FieldMembers(company).ToArray();
            if (soldiers.Length == 0) continue;
            int risk = soldiers.Count(soldier => FieldDays(soldier) < 1);
            if (risk > 0 && company.LastSupplyWarningDay != Day)
            {
                company.LastSupplyWarningDay = Day;
                string affected = risk == 1 ? "1 soldier has" : $"{risk} soldiers have";
                Tell(company.Nation, $"{company.Name} · {affected} less than one day of rations. Open Companies for supply.");
            }
            if (!company.AutoResupply || State.Nations[company.Nation].Administration is { Paused: true } or { Supply: false }) continue;
            var carriers = State.Citizens.Values.Where(worker => worker.Health > 0 && worker.Resupply?.Company == company.Id).ToArray();
            var front = soldiers.MinBy(FieldDays)!;
            bool arrows = risk == 0 && soldiers.Any(NeedsArrows);
            bool repair = risk == 0 && soldiers.Any(NeedsRepair);
            var depots = State.Buildings.Values.Where(depot => depot.Nation == company.Nation && DepotCapacity(depot, Resource.Food) > 0 &&
                    RationStock(depot, company.CivilianFoodReserve) >= Rules.Meal && FindEnemy(company.Nation, depot.Position, 10, true) is null)
                .OrderByDescending(depot => depot.Id == company.PreferredFoodDepot)
                .ThenByDescending(depot => depot.Id == company.BackupFoodDepot)
                .ThenBy(depot => depot.Position.DistanceTo(front.Position)).ThenBy(depot => depot.Id);
            var threats = SupplyThreats(company.Nation);
            bool bestExposed = false;
            Building? best = null;
            float travel = float.PositiveInfinity, bestScore = float.PositiveInfinity;
            float payload = CanHireCart(company.Nation, company.HireCarts, company.ReserveTreasury)
                ? CartCapacity(company.Nation) : PackCapacity(company.Nation);
            foreach (var depot in depots)
            {
                Point door = BuildingEntrance(depot);
                var route = CarrierPath(company.Nation, door, front.Position, threats, out bool exposed, out _);
                exposed |= threats.Any(t => t.Contains(door));
                if (route.Count == 0 || best != null && !bestExposed && exposed) continue;
                float cost = TravelCost(door, route);
                int competing = State.Companies.Values.Count(other => other.Id != company.Id && other.Nation == company.Nation &&
                    other.AutoResupply && !other.Archived && other.SupplyDepot == depot.Id && other.Members.Length > 0);
                float availableLoads = RationStock(depot, company.CivilianFoodReserve) / payload;
                float score = cost * (1 + (competing + 1) / (1 + availableLoads));
                if (arrows && AvailableKit(depot, Resource.Wood) == 0) score += 25;
                if (repair && AvailableKit(depot, Resource.Tools) == 0 && AvailableKit(depot, Resource.Iron) == 0) score += 15;
                if (best != null && exposed == bestExposed && score >= bestScore) continue;
                bestScore = score;
                bestExposed = exposed;
                (best, travel) = (depot, cost);
                if (!exposed && (depot.Id == company.PreferredFoodDepot || depot.Id == company.BackupFoodDepot)) break;
            }
            company.SupplyDepot = best?.Id ?? 0;
            if (best is not null && RationStock(best, company.CivilianFoodReserve) < payload)
                payload = Math.Max(PackCapacity(company.Nation), RationStock(best, company.CivilianFoodReserve));
            company.ExpectedRoundTrip = best is null ? 0 : travel * 2 / Rules.WalkingSpeed + 2;
            float dailyMeal = Rules.Meal * (PolicyActive(company.Nation, CivicPolicy.Rationing) ? .86f : 1);
            float dailyDemand = soldiers.Sum(c => MealDue(c, dailyMeal));
            float days = (Tick - company.SupplyReviewTick) / (Rules.TickRate * (float)Rules.SecondsPerDay);
            if (company.SupplyReviewTick > 0 && days > 0)
                company.DeliveredPerDay = .6f * company.DeliveredPerDay + .4f * company.DeliveredSinceReview / days;
            company.SupplyReviewTick = Tick;
            company.DeliveredSinceReview = 0;
            int estimated = best is null ? 0 : Math.Max(1,
                (int)MathF.Ceiling(dailyDemand * company.ExpectedRoundTrip / Rules.SecondsPerDay / payload));
            // Even a small company can run dry before one carrier returns.
            // Allow one meal of slack for a moving front or delayed pickup.
            if (best is not null)
            {
                float packDays = PackTarget(soldiers[0]) / soldiers.Max(FieldMeal);
                // If a full pack won't last for the round trip, leave another
                // shift at the depot for the next load while runners return.
                float coverage = Math.Max(1, packDays - (company.ExpectedRoundTrip > packDays * Rules.SecondsPerDay ? 2 : 1));
                estimated = Math.Max(estimated, (int)MathF.Ceiling(company.ExpectedRoundTrip / Rules.SecondsPerDay / coverage));
            }
            if (best is not null && risk > 0 && company.DeliveredPerDay < dailyDemand && carriers.Length >= estimated &&
                !carriers.Any(c => c.Cargo > 0)) estimated++;
            company.EstimatedCarriers = Math.Max(estimated, company.EstimatedCarriers - 1);
            company.SupplyBlocker = best is null ? "No reachable depot with food above the civilian reserve." :
                bestExposed ? "No clear supply route around visible threats. Assign an escort." : null;
            int manual = carriers.Count(worker => worker.Resupply is { Automatic: false });
            int target = best is null ? manual : Math.Min(manual + company.CarrierLimit, Math.Max(manual, company.EstimatedCarriers));
            if (carriers.Length <= target) company.SurplusCarrierSince = 0;
            else if (company.SurplusCarrierSince == 0) company.SurplusCarrierSince = Tick;
            bool sustained = company.SurplusCarrierSince > 0 && Tick - company.SurplusCarrierSince >= 16 * Rules.TickRate;
            var releasable = carriers.LastOrDefault(worker => worker.Resupply is { Automatic: true } && worker.Cargo <= 0 &&
                (sustained || best is not null && worker.Resupply.Depot != company.SupplyDepot));
            if (releasable is not null)
                UnassignFreight(releasable, "Company supply requirements changed");
            else if (best is not null && carriers.Length < target)
            {
                var staffing = State.Nations[company.Nation].Administration;
                int reserve = staffing.FreeWorkers + staffing.DedicatedBuilders;
                var available = AvailableHousingBuilders(company.Nation, 0)
                    .OrderBy(worker => worker.Position.DistanceTo(best.Position)).ThenBy(worker => worker.Id).ToArray();
                if (available.Length <= reserve)
                {
                    company.SupplyBlocker = "No free carriers above the labour reserve.";
                    continue;
                }
                if (!available.Any(worker => AssignCompanySupply(company.Nation, [worker.Id], best.Id, company.Id, automatic: true) != 0))
                    company.SupplyBlocker = "Available carriers cannot reach the selected depot.";
            }
        }
    }

    public void SetAutomaticSupply(Company company, bool enabled)
    {
        company.ResumeFoodSupply = false;
        company.AutoResupply = enabled;
        company.SupplyReviewTick = company.SurplusCarrierSince = 0;
        company.DeliveredSinceReview = company.DeliveredPerDay = 0;
        if (!enabled)
            foreach (var worker in State.Citizens.Values.Where(c => c.PausedDelivery?.Company == company.Id))
                worker.PausedDelivery = null;
        if (!enabled)
            foreach (var worker in State.Citizens.Values.Where(worker => worker.Resupply is { Automatic: true } run && run.Company == company.Id))
                UnassignFreight(worker, "Automatic company supply paused");
    }
}
