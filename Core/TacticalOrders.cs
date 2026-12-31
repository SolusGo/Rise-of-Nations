namespace Sovereign.Core;

public sealed partial class Simulation
{
    // Keep the active command's occupancy separate from cursor previews.
    private readonly SpatialIndex<Point> _deploymentSlots = new(1.6f);

    private string? TacticalBlock(Citizen person, int nation, Tactic tactic, int follow)
    {
        if (person.Nation != nation || person.Health <= 0) return "Unit unavailable";
        if (person.Field is {Captor:>=0}) return "Prisoner of war";
        if (person.Field is {Routed:true} && tactic != Tactic.Retreat) return "Routing";
        if (person.Embarked != 0) return "Disembark before giving a land order";
        if (person.Reserved) return "Unit reserved for another duty";
        if (person.Unit is null)
        {
            if (tactic is not (Tactic.Move or Tactic.Home or Tactic.Hold or Tactic.Stop or Tactic.Regroup))
                return "Civilian retained previous orders";
            return WorkerBlock(person, nation);
        }
        if (tactic is Tactic.Follow or Tactic.Escort && follow == person.Id) return "Cannot follow self";
        if (tactic == Tactic.Resupply)
        {
            if (_fieldDispatch && (NeedsArrows(person) || HasLocalInventories && NeedsRepair(person))) return null;
            if (!UsesFieldRations(person)) return "This campaign has no field rations";
            if (person.Rations >= PackTarget(person) - .001f) return "Ration pack is full";
        }
        return null;
    }

    private bool FriendlyContact(int nation, int id, out Citizen? person)
    {
        return State.Citizens.TryGetValue(id, out person) && person.Nation == nation &&
            person.Health > 0 && person.Embarked == 0;
    }

    private static Order MilitaryAction(Tactic action) => action switch
    {
        Tactic.AttackMove or Tactic.Defend => Order.AttackMove,
        Tactic.Hold or Tactic.Stop => Order.Hold,
        Tactic.Patrol => Order.Patrol,
        Tactic.Escort => Order.Escort,
        _ => Order.Move
    };

    // An explicit order is transactional per recipient. Failed route checks must not
    // clear ongoing jobs, consume materials, replace orders or discard queued work.
    public List<TacticalSlot> TacticalOrder(int nation, IEnumerable<int> ids, Tactic tactic, Point target,
        FormationPlan plan, bool preview = false, int follow = 0, float radius = 12,
        RetreatTo refuge = RetreatTo.Settlement, bool preserveQueue = false) =>
        PlanOrder(nation, ids, tactic, target, plan, preview, follow, radius, refuge, preserveQueue, false);

    private List<TacticalSlot> PlanOrder(int nation, IEnumerable<int> ids, Tactic tactic, Point target,
        FormationPlan plan, bool preview, int follow, float radius, RetreatTo refuge, bool preserveQueue,
        bool queue, MarchIntent? pending = null)
    {
        ids.TryGetNonEnumeratedCount(out int capacity);
        var results = new List<TacticalSlot>(capacity);
        foreach(var _ in PlanOrderSteps(results,nation,ids,tactic,target,plan,preview,follow,radius,refuge,preserveQueue,queue,pending)){}
        return results;
    }

    private IEnumerable<byte> PlanOrderSteps(List<TacticalSlot> results,int nation,IEnumerable<int> ids,
        Tactic tactic,Point target,FormationPlan plan,bool preview,int follow,float radius,
        RetreatTo refuge,bool preserveQueue,bool queue,MarchIntent? pending=null,Func<bool>? shouldYield=null)
    {
        ids.TryGetNonEnumeratedCount(out int capacity);
        results.EnsureCapacity(capacity);
        var people = new List<Citizen>(capacity);
        var selected = new HashSet<int>(capacity);
        bool tracking = tactic is Tactic.Follow or Tactic.Escort;
        bool stop = tactic is Tactic.Hold or Tactic.Stop;
        bool individual = tactic is Tactic.Home or Tactic.Resupply || tactic == Tactic.Retreat && refuge != RetreatTo.Selected;
        radius = float.IsFinite(radius) ? Math.Clamp(radius, 1.5f, 100) : 12;
        if (!tracking) follow = 0;
        string? invalid = null;
        HashSet<int>? chain = null;
        if (tracking)
        {
            if (FriendlyContact(nation, follow, out var leader))
            {
                target = leader!.Position;
                chain = [follow];
                while (leader?.Tactics is { Follow: > 0 } prior && chain.Add(prior.Follow) &&
                    FriendlyContact(nation, prior.Follow, out leader)) { }
            }
            else invalid = "Choose an available friendly unit";
        }
        if (!stop && !individual && invalid is null)
        {
            if (!float.IsFinite(target.Length) || !Terrain.Walkable(target)) invalid = "Destination is not traversable land";
            else if (HasDiplomacy && Demilitarised(nation, target)) invalid = "Demilitarised area";
        }
        Point center = default;
        foreach (int id in ids)
        {
            if(_fieldDispatch && (selected.Count&63)==63 && (shouldYield?.Invoke()??SliceDue))yield return 0;
            if (!selected.Add(id)) continue;
            State.Citizens.TryGetValue(id, out var person);
            var reason = person is null ? "Unit unavailable" : TacticalBlock(person, nation, tactic, follow) ?? invalid;
            if (reason == null && chain?.Contains(id) == true) reason = "This would form a follow loop";
            if (reason is not null)
            {
                results.Add(new(id, target, false, reason));
                continue;
            }
            people.Add(person!);
            center += person!.Position;
        }
        if (people.Count == 0) yield break;
        center *= 1f / people.Count;
        if (stop || individual) target = center;
        int company = people[0].Company;
        if (pending == null && plan.Shape == Formation.Automatic && plan.Width == 0 &&
            company != 0 && people.All(c => c.Company == company) &&
            ActiveCompany(nation, company)?.PreferredFormation is { } preset)
            plan = preset with { Facing = plan.Facing == default ? preset.Facing : plan.Facing };
        plan = plan.Normalise(target - center);
        var placed = _fieldDispatch && !preview ? _deploymentSlots : _formationSlots;
        placed.Clear();
        var arrangement = ArrangeRanks(people, plan);
        if(_fieldDispatch && (shouldYield?.Invoke()??SliceDue))yield return 0;
        var crossing = (!_fieldDispatch || FieldArmy.Rules.NarrowPassages) && !preview && !stop && !individual && people.Count >= 3
            ? FormationPassages(nation, center, target) : null;
        long group = pending is { Group: > 0 } ? pending.Group : State.TacticalSequence + 1;
        for (int index = 0; index < people.Count; index++)
        {
            if(_fieldDispatch && (shouldYield?.Invoke()??SliceDue))yield return 0;
            var c = people[index];
            bool delayed = queue && NeedsQueue(c);
            if (delayed && (c.Unit != null ? c.Orders.Count : c.PendingTasks?.Count) >= 8)
            {
                results.Add(new(c.Id, target, false, "Queue full"));
                continue;
            }
            var offset = plan.Slot(arrangement[index], people.Count);
            Point goal = c.Position;
            string? error = null;
            bool adjusted = false;
            List<Point>? route = null;
            if (individual)
            {
                var destination = tactic == Tactic.Home ? RetreatTo.Home :
                    tactic == Tactic.Resupply ? RetreatTo.Depot : refuge;
                error = SafeDestination(c, destination, out goal, out route);
            }
            else if (!stop)
            {
                if (tracking)
                {
                    // Spread guards across the rear of their charge. Keep their slots
                    // relative to that person so that movement doesn't rotate the formation.
                    offset -= plan.Facing * radius;
                    if (pending is { Group: > 0 }) offset = pending.Offset;
                }
                if (tactic == Tactic.Defend && offset.Length > radius)
                    offset *= radius / offset.Length;
                var desired = target + offset;
                if (!SameShore(c.Position, target))
                    error = "Another island needs transport";
                else if (!PlaceSlot(nation, desired, c.Position, selected, placed, out goal) ||
                    tactic == Tactic.Defend && goal.DistanceTo(target) > radius + .01f)
                    error = "No open formation position";
                else if (!SameShore(c.Position, goal))
                    error = "Position across water needs transport";
                else
                {
                    adjusted = goal != desired;
                    placed.Add(goal, goal);
                    if (!preview && !delayed)
                    {
                        if (crossing is { Count: > 0 }) route = PassageRoute(c, crossing, goal);
                        route ??= TravelRoute(c.Position, goal, nation);
                        if (route.Count == 0) error = "No route to position";
                    }
                }
            }
            if (delayed && error == null)
            {
                var task = new MarchIntent(tactic, plan, follow, radius, refuge)
                {
                    Group = group, Offset = tracking || tactic == Tactic.Defend ? goal - target : default
                };
                int number = EnqueueMarch(c, goal, task);
                results.Add(new TacticalSlot(c.Id, goal, adjusted, number > 0 ? null : "Queue unavailable") { Number = number });
                if (number > 0) State.TacticalSequence = group;
                continue;
            }
            results.Add(new(c.Id, goal, adjusted, error));
            if (preview || error is not null) continue;
            State.TacticalSequence = Math.Max(group, State.TacticalSequence);
            var state = new TacticalState
            {
                Group = group, Action = tactic, Follow = follow, Anchor = individual || stop ? goal : target,
                Offset = tracking ? goal - target : default, Plan = plan, Radius = radius
            };
            if (pending != null && tactic == Tactic.Defend) state.Anchor = target - pending.Offset;
            if (tracking && c.Order is Order.Move or Order.AttackMove or Order.Patrol)
                state.Previous = new(c.Order, c.OrderPoint, c.Tactics?.Plan.Shape ?? Formation.Line);
            if (c.Unit is null)
            {
                // LeaveWorkplace updates the one affected staffing counter. A
                // queued group need not recount the nation once per arrival.
                BeginWorkOrder(c, WorkerOrder.Hold, preserveQueue);
                c.WorkPoint = goal;
                c.Activity = stop ? Activity.Idle : Activity.GoingToWork;
            }
            else
            {
                EndRetreat(c);
                c.AwaitingDeployment = false;
                c.ManualMilitaryOrder = true;
                if (!preserveQueue)
                {
                    c.Orders.Clear();
                    c.LoopRoute = c.PauseOrders = false;
                }
                c.JoiningCompany = c.RallySource = c.GuardDestination = 0;
                c.DeploymentRally = null;
                c.Order = MilitaryAction(tactic);
                c.Objective = tactic == Tactic.Escort ? new FieldTarget(follow, nation) : null;
                c.OrderPoint = goal;
                c.PatrolReturn = tactic == Tactic.Patrol ? c.Position : null;
                c.CombatAim = null;
                c.Activity = stop ? Activity.Guarding : Activity.Marching;
            }
            RelieveFieldOrder(c);
            c.Tactics = state;
            if (stop)
            {
                c.Path.Clear();
                c.Waypoint = c.RouteFailures = c.TrafficWait = 0;
                c.RetryRouteAt = c.RouteDeferredAt = 0;
                c.Destination = goal;
            }
            else FollowRoute(c, goal, route!);
        }
    }

    private bool StockedFor(Citizen person, Building site)
    {
        if (_fieldDispatch)
        {
            if (!HasLocalInventories)
                return NeedsArrows(person) && State.Nations[person.Nation].Amount(Ammunition(person)) >= 1 &&
                    (site.Kind == BuildingKind.Barracks || site.Kind == BuildingKind.TownHall &&
                        site.Position.DistanceTo(State.Nations[person.Nation].Capital) < 1);
            if (NeedsArrows(person)) return AvailableKit(site, Ammunition(person)) > 0;
            if (NeedsRepair(person) && (AvailableKit(site, Resource.Tools) > 0 || AvailableKit(site, Resource.Iron) > 0))
                return true;
            if (person.Rations >= PackTarget(person) - .001f) return false;
        }
        if (!HasLocalInventories || DepotCapacity(site, Resource.Food) <= 0) return false;
        return (State.Companies.TryGetValue(person.Company, out var company) ?
            AvailableRations(company, site) : RationStock(site)) >= Rules.Meal;
    }

    // In a retreat hundreds of soldiers can leave one hillside on the
    // same tick. Find the trunk once per 8 m sector, with a deterministic
    // start and approach. Joining troops keep their own validated first
    // leg and staggered door position. An empty cache produces the same
    // waypoints as a warm one. Roads and gates retain the full planner.
    private List<Point>? RetreatCorridor(Citizen person, Building site, Point goal)
    {
        var from=person.Position;
        if((from-goal).LengthSquared<96*96 || Paving.Count!=0)return null;
        var barrier=TravelBarrier(person.Nation);
        if(barrier.HasRamparts || barrier.StaticRevision==null)return null;
        var sector=new Point(MathF.Round(from.X/8)*8,MathF.Round(from.Y/8)*8);
        if(!Terrain.Walkable(sector)||barrier.Blocks(sector))return null;
        var door=Entrance(site,3);
        var path=TravelRoute(sector,door,person.Nation);
        if(path.Count==0)return null;
        // Each TravelRoute result is a private copy. Bypass the shared
        // endpoint if there is a clear segment to this soldier's position.
        if(path.Count==1 && Navigation.Clear(from,goal,barrier))return [goal];
        if(!Navigation.Clear(from,path[0],barrier))
        {
            if(!Navigation.Clear(from,sector,barrier))return null;
            path.Insert(0,sector);
        }
        if(door!=goal)
        {
            if(path.Count>=2 && Navigation.Clear(path[^2],goal,barrier))path[^1]=goal;
            else if(Navigation.Clear(door,goal,barrier))path.Add(goal);
            else return null;
        }
        return path;
    }

    private string? SafeDestination(Citizen person, RetreatTo kind, out Point goal, out List<Point>? route)
    {
        int nation = person.Nation;
        goal = person.Position;
        route = null;
        if (kind == RetreatTo.Headquarters)
        {
            if (ActiveCompany(nation, person.Company) is not { } company) return "No company headquarters";
            goal = AccessiblePoint(nation, company.Rally, 5, person.Position);
            if (!SameShore(person.Position, goal)) return "Headquarters needs transport";
            if (FindEnemy(nation, goal, 10, true) is not null) return "Headquarters under attack";
            route = TravelRoute(person.Position, goal, nation);
            return route.Count > 0 ? null : "No route to headquarters";
        }
        bool Suitable(Building b) => kind switch
        {
            RetreatTo.Settlement => b.Kind == BuildingKind.TownHall,
            RetreatTo.Home => b.Id == person.Home || b.Kind == BuildingKind.TownHall,
            RetreatTo.Medical => b.Kind is BuildingKind.Clinic or BuildingKind.Hospital,
            RetreatTo.Fortification => b.Kind is BuildingKind.Watchtower or BuildingKind.Barracks or BuildingKind.Gate,
            RetreatTo.Barracks => b.Kind == BuildingKind.Barracks,
            RetreatTo.Depot => StockedFor(person, b),
            _ => false
        };
        bool hasSite = false;
        bool sameShore = false;
        foreach (var site in State.Buildings.Values.Where(b => b.Nation == nation && b.Health > 0 && b.Complete && Suitable(b))
            .OrderBy(b => b.Id != person.Home || kind != RetreatTo.Home).ThenBy(b => (b.Position - person.Position).LengthSquared)
            .ThenBy(b => b.Id))
        {
            hasSite = true;
            if (!SameShore(person.Position, site.Position)) continue;
            sameShore = true;
            if (FindEnemy(nation, site.Position, 10, true) is not null) continue;
            var door = BuildingEntrance(site);
            goal = kind == RetreatTo.Depot ? door : Entrance(site, person.Id);
            if (HasDiplomacy && Demilitarised(nation, goal)) continue;
            if(_fieldDispatch && kind==RetreatTo.Settlement)
                route=RetreatCorridor(person,site,goal);
            else route=null;
            route ??= TravelRoute(person.Position, goal, nation);
            if (route.Count == 0) continue;
            return null;
        }
        if (!hasSite && _fieldDispatch && kind == RetreatTo.Depot) return "No depot with the supplies needed";
        if (!hasSite) return kind == RetreatTo.Depot ? "No stocked ration depot" : $"No friendly {kind.ToString().ToLowerInvariant()}";
        return !sameShore ? "Transport required" : "No safe route to a friendly destination";
    }

    public int ResumeAfterFollow(int nation, IEnumerable<int> ids)
    {
        int count = 0;
        foreach (int id in ids.Distinct())
            if (State.Citizens.TryGetValue(id, out var c) && c.Nation == nation &&
                c.Tactics is { Follow: > 0, Previous: { } saved })
                count += Command(nation, [id], saved.Order, saved.Destination, saved.Formation, preserveQueue: true);
        return count;
    }
}
