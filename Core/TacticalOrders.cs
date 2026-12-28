namespace Sovereign.Core;

public sealed partial class Simulation
{
    private string? TacticalBlock(Citizen person, int nation, Tactic tactic, int follow)
    {
        if (person.Nation != nation || person.Health <= 0) return "Unit unavailable";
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
        if (people.Count == 0) return results;
        center *= 1f / people.Count;
        if (stop || individual) target = center;
        int company = people[0].Company;
        if (pending == null && plan.Shape == Formation.Automatic && plan.Width == 0 &&
            company != 0 && people.All(c => c.Company == company) &&
            ActiveCompany(nation, company)?.PreferredFormation is { } preset)
            plan = preset with { Facing = plan.Facing == default ? preset.Facing : plan.Facing };
        plan = plan.Normalise(target - center);
        var placed = _formationSlots;
        placed.Clear();
        var arrangement = ArrangeRanks(people, plan);
        var crossing = !preview && !stop && !individual && people.Count >= 3
            ? FormationPassages(nation, center, target) : null;
        long group = pending is { Group: > 0 } ? pending.Group : State.TacticalSequence + 1;
        for (int index = 0; index < people.Count; index++)
        {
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
        return results;
    }

    private bool StockedFor(Citizen person, Building site)
    {
        if (!HasLocalInventories || DepotCapacity(site, Resource.Food) <= 0) return false;
        return (State.Companies.TryGetValue(person.Company, out var company) ?
            AvailableRations(company, site) : RationStock(site)) >= Rules.Meal;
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
            route = TravelRoute(person.Position, goal, nation);
            if (route.Count == 0) continue;
            return null;
        }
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
