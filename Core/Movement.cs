namespace Sovereign.Core;

public sealed partial class Simulation
{
    private const int ReplansPerTick = 12;
    private const int MaxReplans = 4 * ReplansPerTick;

    // Target four seconds of work per full queue. Use only the live
    // request count so a cold reload grants exactly the same orders.
    private int RouteBudget(int requests)
    {
        int window = 4 * Rules.TickRate;
        return Math.Clamp((requests + window - 1) / window, ReplansPerTick, MaxReplans);
    }
    private const float ArrivalRadius = .64f;
    private readonly SpatialIndex<Citizen> _traffic;
    private readonly TrafficGrid _steps = new();
    private RouteObstacles[] _movementBarriers = [];
    private readonly List<Citizen>[] _movementPriority = Enumerable.Range(0, 121).Select(_ => new List<Citizen>()).ToArray();
    private readonly List<Citizen> _unusualMovementPriority = [];
    // Keep the best requests. The lowest priority in this min-heap
    // is the most recent arrival, with the highest ID losing an exact tie.
    private readonly PriorityQueue<int, (long Time, int Wait, int Id)> _requests = new(ReplansPerTick);
    private readonly HashSet<int> _granted = [];

    public int PendingReplans { get; private set; }
    public long OldestReplanTicks { get; private set; }
    public long FailedRoutes { get; private set; }

    // Within a tick the ID counter also advances for unrelated projects.
    // Invalidate on actual membership changes, even a death and birth with
    // the same net count. Check the full counter again between updates.
    private readonly List<Citizen> _movementRoster = [];
    private int _rosterNextId = -1;
    private List<Citizen> MovementRoster()
    {
        if ((_inTick ? _rosterNextId >= 0 : _rosterNextId == State.NextId) &&
            _movementRoster.Count == State.Citizens.Count) return _movementRoster;
        _reviewRosterCurrent = false;
        _fieldRosterNext = -1;
        _movementRoster.Clear();
        foreach (var citizen in State.Citizens.Values) _movementRoster.Add(citizen);
        _rosterNextId = State.NextId;
        return _movementRoster;
    }

    private readonly List<Citizen> _civilianSlice = [];
    private readonly List<Citizen> _impacts = [];

    // Use the movement census for both stationary and travelling defenders.
    // Resolve in citizen order so a save between impact and motion replays identically.
    private void ResolveImpacts()
    {
        foreach (var person in _impacts)
        {
            var service = person.Field!;
            var from = person.Position;
            var next = from + service.Recoil;
            service.Recoil = default;
            if (service.Captor >= 0 || service.Stagger < Tick || !Terrain.Walkable(next) ||
                !_steps.RoomToStep(person, next) || !Navigation.Clear(from, next, TravelBarrier(person.Nation))) continue;
            person.Position = next;
            person.StepHints.MarchSpeed = 0;
            _steps.Moved(person, from);
            if ((next-from).LengthSquared > .025f) service.Recoil = (next-from) * .5f;
        }
    }
    private void AdvanceMovement(int batch) { foreach (var _ in MoveTravelers(batch)) { } }

    private IEnumerable<byte> MoveTravelers(int batch)
    {
        long start = ProfileTicks is null ? 0 : System.Diagnostics.Stopwatch.GetTimestamp();
        _traffic.Clear();
        _steps.Clear();
        _steps.FormationClearance(FieldArmy.Rules);
        _marches.Clear();
        if (_movementBarriers.Length < State.Nations.Count) _movementBarriers = new RouteObstacles[State.Nations.Count];
        else Array.Clear(_movementBarriers);
        _requests.Clear();
        _granted.Clear();
        _civilianSlice.Clear();
        _impacts.Clear();
        int current = (int)(Tick % batch), requests = 0;
        var homeSlot=Tick % Rules.TickRate;
        foreach (var bucket in _movementPriority) bucket.Clear();
        _unusualMovementPriority.Clear();
        int indexed = 0;
        foreach (var person in MovementRoster())
        {
            // A large formation measures its pace during this pass. Resume
            // the same census before resolving any impacts or granting routes.
            if ((++indexed & 255) == 0 && SliceDue)
            {
                ProfileTicks?.Record(TickStage.TrafficIndex, start);
                yield return 0;
                if (ProfileTicks is not null) start = System.Diagnostics.Stopwatch.GetTimestamp();
            }
            if (person.Id % batch == current) _civilianSlice.Add(person);
            if (person.Health <= 0 || person.Embarked != 0) continue;
            // While indoors the stored coordinate is an exit, not a body in
            // the street. Keep the worker in the civilian job and pay cycle.
            if (person.Activity != Activity.Working || IndoorWorkplace(person) == null)
                _steps.Add(person);
            if (person.Field is { } service && service.Recoil != default) _impacts.Add(person);
            if (!person.Moving)
            {
                if (person.Tactics is { Follow: 0 } stopped) stopped.Status = "";
                person.RouteDeferredAt = 0;
                continue;
            }
            if (person.Tactics is not null) MeasureMarch(person);
            // A home can change while its resident is already walking.
            // Check overdue returns once per second, including older saves.
            if (person.Activity == Activity.GoingHome && homeSlot == person.Id % Rules.TickRate)
                CheckHomewardGoal(person);
            if (person.RouteRoadRevision != State.RoadRevision && Eligible(person))
            {
                bool urgent = person.ManualMilitaryOrder || person.WorkOrder != WorkerOrder.Automatic ||
                    person.Cargo > 0 || person.Supply is not null;
                // A bounded head start gives way to even the least urgent older request.
                long since = person.RouteDeferredAt == 0 ? Tick : person.RouteDeferredAt;
                var priority = (-since + (urgent ? Rules.TickRate : 0), person.TrafficWait, -person.Id);
                requests++;
                if (_requests.Count == MaxReplans) _requests.EnqueueDequeue(person.Id, priority);
                else _requests.Enqueue(person.Id, priority);
            }
            if ((uint)person.TrafficWait < _movementPriority.Length)
                _movementPriority[person.TrafficWait].Add(person);
            else _unusualMovementPriority.Add(person);
        }

        int budget = RouteBudget(requests);
        while (_requests.Count > budget) _requests.Dequeue();
        _steps.FinishCensus();
        if (_impacts.Count != 0) ResolveImpacts();
        if (ProfileTicks is not null) start = ProfileTicks.Record(TickStage.TrafficIndex, start);
        foreach (var request in _requests.UnorderedItems) _granted.Add(request.Element);
        PendingReplans = 0;
        OldestReplanTicks = 0;
        // Citizen keys are in ascending ID order. Save data outside the usual wait range
        // still follows the same priority as normal simulation data.
        _unusualMovementPriority.Sort((a, b) =>
        {
            int priority = b.TrafficWait.CompareTo(a.TrafficWait);
            return priority == 0 ? a.Id.CompareTo(b.Id) : priority;
        });
        ProfileTicks?.Record(TickStage.MoverOrder, start);
        foreach (var person in _unusualMovementPriority)
            if (person.TrafficWait >= _movementPriority.Length) AdvanceTraveler(person, movementPass: true);
        int completed = 0;
        for (int priority = _movementPriority.Length - 1; priority >= 0; priority--)
            foreach (var person in _movementPriority[priority])
            {
                // A road revision can put a dozen full path searches in one
                // otherwise cheap group. Check the deadline after each stale
                // route, keeping the same grants, wait order and live grid.
                bool stale = person.RouteRoadRevision != State.RoadRevision;
                AdvanceTraveler(person, movementPass: true);
                if (((++completed & 31) == 0 || stale) && SliceDue) yield return 0;
            }
        foreach (var person in _unusualMovementPriority)
            if (person.TrafficWait < 0) AdvanceTraveler(person, movementPass: true);
    }

    private void CheckHomewardGoal(Citizen person)
    {
        if (!LatePedestrian(person) || person.Cargo > 0 || person.AgentMission != 0 ||
            person.Freight is not null || person.Resupply is not null || !State.Buildings.TryGetValue(person.Home, out var home) ||
            home.Nation != person.Nation || !home.Complete || home.Health <= 0) return;
        // Keep valid personal spaces, doorway detours and shared access.
        if (person.Destination.DistanceTo(home.Position) <= Rules.Buildings[home.Kind].Radius + 3 ||
            person.Destination.DistanceTo(BuildingEntrance(home)) <= SharedDoorReach) return;
        Point destination = HomePosition(home, person.Id);
        if (destination == person.Destination) return;
        person.Destination = destination;
        // Join the existing replan queue, preserving any older request.
        if (person.RouteRoadRevision == State.RoadRevision) person.RouteRoadRevision--;
    }

    private bool Eligible(Citizen person) => person.RouteDeferredAt != 0 || person.TrafficWait > 0 ||
        person.Id % Rules.TickRate == Tick % Rules.TickRate;

    private void AdvanceTraveler(Citizen person, bool movementPass = false)
    {
        if (person.Activity == Activity.Hauling && person.Cargo > 0 &&
            person.CargoKind is Resource.Food or Resource.Wood or Resource.Iron or Resource.Stone &&
            !person.CargoAlreadyCounted && person.Supply is null && person.Storehouse > 0 &&
            person.RouteRoadRevision == State.RoadRevision &&
            (person.HarvestShiftEnds > 0 && Day > person.HarvestShiftEnds + 1 && person.WorkOrder == WorkerOrder.Gather ||
             person.WorkOrder == WorkerOrder.Automatic && (person.TrafficWait >= 24 ||
                 person.TrafficWait > 0 && Time - person.NextAction >= 4 * Rules.SecondsPerDay)))
        {
            // A crowd can keep moving in place without ever reaching the wait cap.
            // Stagger checks across one day. Keep freight and player orders intact.
            int interval = Math.Max(1, (int)(Rules.TickRate * Rules.SecondsPerDay));
            if (Tick % interval == person.Id % interval) RedirectHarvest(person);
        }
        // Ownership may change between scheduled company reviews.
        if (person.GuardDestination != 0 &&
            (!State.Buildings.TryGetValue(person.GuardDestination, out var post) ||
             post.Nation != person.Nation || !post.Complete || post.Health <= 0 ||
             !State.Companies.TryGetValue(person.Company, out var force) || force.GarrisonSite != post.Id))
        {
            person.GuardDestination = 0;
            person.RouteDeferredAt = 0;
            person.Path.Clear();
            person.Waypoint = 0;
            person.Order = Order.Hold;
            person.OrderPoint = person.Position;
            person.Activity = Activity.Guarding;
            return;
        }
        if (person.RouteRoadRevision != State.RoadRevision)
        {
            if (_granted.Contains(person.Id))
            {
                Replan(person);
            }
            else
            {
                if (person.RouteDeferredAt == 0 && Eligible(person)) person.RouteDeferredAt = Tick;
                PendingReplans++;
                if (person.LastReplanWaitTick != Tick - 1) person.ReplanWaitStart = Tick;
                person.LastReplanWaitTick = Tick;
                OldestReplanTicks = Math.Max(OldestReplanTicks, Tick - person.ReplanWaitStart + 1);
            }
        }
        if ((Tick + person.Id) % 4 == 0 && person.Moving && person.TrafficWait == 0)
            AvoidQueue(person);
        Point from = person.Position;
        if (person.Tactics is not null) MatchMarch(person);
        Move(person, Step, movementPass);
        if(Rider(person))RiderStep(person,person.Field!,from);
        _steps.Moved(person, from);
        if(person.Field!=null && person.Moving && person.Position!=from)
            Terrain.RememberStep(person.Position,ref person.StepHints);
        if (!person.Moving)
        {
            if (person.Tactics is { Action: Tactic.Move or Tactic.Home or Tactic.Regroup or Tactic.Retreat or Tactic.Resupply } done &&
                person.RouteFailures == 0 && person.Position.DistanceTo(person.Destination) <= .9f)
            {
                // Routine service only tops up below its automatic threshold.
                // An explicit pickup may also fill a half-full pack at the counter.
                if (done.Action == Tactic.Resupply && UsesFieldRations(person) &&
                    person.Rations < PackTarget(person) - .001f && RefillNearbyRations(person) == null)
                    TacticalAlert(person.Nation, done.Action, "Resupply interrupted. Depot access or available stock changed.");
                done.Action = Tactic.Hold;
                done.Pace = float.PositiveInfinity;
                done.Status = "";
                if (person.Unit is not null)
                {
                    person.Order = Order.Hold;
                    person.Activity = Activity.Guarding;
                }
            }
            person.GuardDestination = 0;
            person.RouteDeferredAt = 0;
        }
    }

    private void Replan(Citizen person)
    {
        var destination = person.Destination;
        var route = TravelRoute(person.Position, destination, person.Nation);
        FollowRoute(person, destination, route);
        if (route.Count > 0) return;
        DelayRoute(person);
        if (person.RouteFailures == 1 && (person.Unit is not null || person.WorkOrder != WorkerOrder.Automatic || person.Cargo > 0))
            Tell(person.Nation, $"{person.PersonalName} stopped because the route is blocked.");
        if (person.Cargo > 0) person.Storehouse = 0;
    }

    private void DelayRoute(Citizen person)
    {
        FailedRoutes++;
        person.RouteFailures = Math.Min(6, person.RouteFailures + 1);
        person.RetryRouteAt = Tick + (1L << person.RouteFailures) * Rules.TickRate / 2 + person.Id % 5;
    }

    // Formation pacing, turning and the actual stride can all sample the same
    // four terrain heights. Only slope is immutable. Keep weather, orders,
    // fatigue and the commander's live position out of this local hint.
    private float TravelSlope(Citizen person, Point position)
    {
        ref var hint = ref person.StepHints;
        int x = BitConverter.SingleToInt32Bits(position.X);
        int y = BitConverter.SingleToInt32Bits(position.Y);
        if (ReferenceEquals(hint.SlopeSource, Terrain) && hint.SlopeX == x && hint.SlopeY == y)
            return hint.Slope;
        hint.Slope = Terrain.SlopeAfterStep(position, x, y);
        hint.SlopeX = x;
        hint.SlopeY = y;
        hint.SlopeSource = Terrain;
        return hint.Slope;
    }

    // Keep the scout-only search out of the common walking path. Capturing
    // the traveller in a predicate allocates even on an ordinary civilian step.
    private bool TrailSignal(Citizen c)
    {
        foreach (var cell in _sites.NearbyCells(c.Position, 26))
        foreach (var site in cell)
            if (site.Nation == c.Nation && site.Kind == BuildingKind.TownHall && site.Complete &&
                site.Health > 0 && site.Design!.SignalUntil > Day && site.Position.DistanceTo(c.Position) <= 26)
                return true;
        return false;
    }

    private float BaseTravelSpeed(Citizen c)
    {
        float speed = c.Unit is UnitKind unit ? Rules.Units[unit].Speed : Rules.WalkingSpeed;
        if (c.Unit.HasValue)
        {
            if(c.Field is {} f)speed*=FieldPace(c,f);
            speed *= Policy(c.Nation).Factor(NationEffect.March);
            if(Arm(c) is {} arm&&(arm.Id!="motor-logistics"||c.Kit!.Fuel>0))speed*=arm.March;
            if (HasAges && c.Unit == UnitKind.Scout && State.Nations[c.Nation].Research.Completed.Contains("trail-signs") &&
                TrailSignal(c)) speed *= 1.15f;
            if (c.Unit == UnitKind.Scout) speed *= Policy(c.Nation).Factor(NationEffect.Scouting)*(HasAges?ResearchFactor(c.Nation,NationEffect.Scouting):1);
        }
        else if (c.Cargo > 0) speed *= Policy(c.Nation).Factor(NationEffect.Hauling);
        if (c.RamBlows > 0) speed *= .78f;
        if (c.ShortMeals >= 2) speed *= ShortageFactor(c, .88f, .72f);
        return speed;
    }

    // Within this pass only the point tests are shared. Footprints and
    // gate access are still checked for the individual step. A new day or
    // topology revision cannot inherit the previous barrier configuration.
    private RouteObstacles MovementBarrier(int nation)
    {
        ref var barrier = ref _movementBarriers[nation];
        if (barrier.StaticRevision != State.RoadRevision) barrier = TravelBarrier(nation);
        return barrier;
    }

    // A movement stride is at most .44 m. Without walls or floods
    // it needs one ground sample. In a shared bucket, a single scan
    // answers both the crossing and endpoint questions.
    private bool ClearStride(Point from, Point to, in RouteObstacles obstacle)
    {
        if (obstacle.HasRamparts)
        {
            // A distant rampart still requires the 30 cm terrain samples.
            // In a single empty footprint cell with no nearby defences we
            // can answer both samples without repeated gate/footprint scans.
            // A flood has no NearDefences delegate and always takes the full path.
            if (obstacle.NearDefences is { } nearby && from != to && (to-from).LengthSquared <= .25f &&
                Point.Lerp(from,to,1) == to && _footprints.SharedCell(from,to,out var local) &&
                local.IsEmpty && !nearby(from,to))
                return Navigation.OpenDefenceStride(from,to);
            return Navigation.Clear(from,to,obstacle);
        }
        if (from == to || (to-from).LengthSquared > 1 ||
            Point.Lerp(from,to,1) != to || !_footprints.SharedCell(from,to,out var areas))
            return Navigation.Clear(from,to,obstacle);
        foreach (ref readonly var area in areas)
            if (area.Contains(to) || area.Intersects(from,to) && !area.Contains(from)) return false;
        return Navigation.StrideGround(to);
    }

    private void Move(Citizen c, float dt, bool movementPass = false)
    {
        if (!c.Moving) return;
        // Someone may already be at the public door while queuing for
        // their individual spot on the far side of the house.
        if (c.Activity == Activity.GoingHome && c.TrafficWait >= 3 && (Tick + c.Id) % 8 == 0 &&
            State.Buildings.TryGetValue(c.Home, out var home) && AtSharedDoor(c, home))
        {
            c.Waypoint = c.Path.Count;
            c.TrafficWait = 0;
            return;
        }
        var roads = Paving;
        var obstacle = movementPass ? MovementBarrier(c.Nation) : TravelBarrier(c.Nation);
        float baseSpeed = movementPass && c.Tactics != null && c.StepHints.MarchSpeed > 0
            ? c.StepHints.MarchSpeed : BaseTravelSpeed(c);
        // Every substep has the same effective speed on unpaved maps.
        // Mounted turning below still uses the current direction on each leg.
        bool paved = roads.Count != 0 && roads.Speed > 1;
        float groundSpeed = paved ? 0 : TravelPace(c, baseSpeed, 1);
        float remaining = dt;
        bool advanced = false;
        while (remaining > .00001f && c.Moving)
        {
            // A sidestep around traffic can cross the actual post long before
            // the remaining detour ends. Use the normal arrival radius and
            // line of travel, never treating the far side of a wall as arrival.
            if (c.Waypoint + 1 < c.Path.Count && c.Unit is not null && c.Order == Order.Move &&
                c.Objective is null && !c.ManualMilitaryOrder && c.GuardDestination == 0 &&
                c.Company == 0 && c.Orders.Count == 0 && c.OrderPoint == c.Destination &&
                (c.Position - c.Destination).LengthSquared <= ArrivalRadius * ArrivalRadius &&
                Navigation.Clear(c.Position, c.Destination, obstacle))
            {
                c.Waypoint = c.Path.Count;
                break;
            }
            Point waypoint = c.Path[c.Waypoint];
            Point direction = waypoint - c.Position;
            float distance = direction.Length;
            // File past a shared bend instead of converging on the same point.
            // Only bypass a waypoint when the complete next leg is traversable.
            if (distance <= .001f || c.Field is { UnderOrders:true } && distance < 1.1f &&
                c.Waypoint+1 < c.Path.Count && Navigation.Clear(c.Position,c.Path[c.Waypoint+1],obstacle))
            {
                c.Waypoint++;
                continue;
            }
            direction *= 1 / distance;
            float sample = Math.Min(.44f, distance);
            float speed = paved ? TravelPace(c, baseSpeed,
                roads.SpeedAt(c.Position + direction * (sample * .5f))) : groundSpeed;
            if(speed<=0)return;
            if(c.Field is {Horse:>0,Dismounted:false} mounted)
                speed*=Math.Clamp(.7f+.6f*Dot(mounted.Facing,direction),.15f,1);
            float traveled = Math.Min(sample, remaining * speed);
            Point next = c.Position + direction * traveled;
            ref var hints = ref c.StepHints;
            bool clear = c.TrafficWait > 0 && hints.Clear && obstacle.Passage==hints.Passage && hints.Nation==c.Nation &&
                hints.Revision == State.RoadRevision && hints.From == c.Position && hints.Next == next;
            if (!clear) clear = ClearStride(c.Position, next, obstacle);
            if (!clear && !(obstacle.Blocks(c.Position) && Terrain.Walkable(next) && Navigation.Clear(c.Position, waypoint, obstacle)))
            {
                // A long leg may clear a corner while its rounded first
                // stride clips it. Replanning gives the same leg forever.
                // Check both parts of a sidestep within this tick's budget.
                if (traveled > .12f && (!Terrain.Walkable(next) || Navigation.Clear(c.Position, waypoint, obstacle)) &&
                    TryShoulder(c, direction, traveled, obstacle))
                {
                    c.TrafficWait = 0;
                    return;
                }
                c.TrafficWait = Math.Min(c.TrafficWait + 1, 120);
                // A structure can complete halfway through a tick. Keep the old path until the replan batch.
                if (c.RouteRoadRevision == State.RoadRevision) c.RouteRoadRevision--;
                return;
            }

            if (!_steps.RoomToStep(c, next, ref hints.Straight))
            {
                // Gate access can change between ticks without a road edit.
                // No key is available during floods. Always retest traffic.
                hints.Clear = clear && obstacle.Passage.HasValue;
                hints.Passage = obstacle.Passage.GetValueOrDefault();
                hints.Nation = c.Nation;
                hints.Revision = State.RoadRevision;
                hints.From = c.Position;
                hints.Next = next;
                if (c.TrafficWait >= 8 && c.WorkOrder == WorkerOrder.Freight && AtFreightSlot(c))
                {
                    c.Waypoint = c.Path.Count;
                    break;
                }
                // A crowd or a replaced route can leave the hauler already in
                // unloading range while its next bend leads away from the door.
                if (c.TrafficWait >= 8 && c.Activity == Activity.Hauling && c.Cargo > 0 &&
                    c.WorkOrder == WorkerOrder.Automatic && c.Storehouse > 0 &&
                    (c.CargoAlreadyCounted ? AtAdjacentReturnSlot(c) :
                        c.Position.DistanceTo(c.Destination) <= .7f && Navigation.Clear(c.Position, c.Destination, obstacle) ||
                        AtHarvestEntrance(c)))
                {
                    c.Waypoint = c.Path.Count;
                    break;
                }
                if (c.Waypoint == c.Path.Count - 1 && distance <= ArrivalRadius)
                {
                    c.Waypoint++;
                    break;
                }
                // A bend is a route hint, not an entrance. Don't queue for its
                // exact centre if the next leg is already safely walkable.
                bool late = LatePedestrian(c);
                if ((HasLocalInventories && (c.Unit is null || c.ReturningToSafety) || late || c.Field is {UnderOrders:true}) &&
                    c.TrafficWait >= 3 && (late || distance <= 1.5f) && c.Waypoint + 1 < c.Path.Count &&
                    Navigation.Clear(c.Position, c.Path[c.Waypoint + 1], obstacle))
                {
                    c.Waypoint++;
                    continue;
                }
                var side = new Point(-direction.Y, direction.X);
                bool eased = false;
                // Travel on the right when opposing approaches meet. Try the left if a wall occupies that lane.
                for (int sign = 1; sign >= -1; sign -= 2)
                {
                    var lane = c.Position + direction * (traveled * .58f) + side * (sign * traveled * .78f);
                    ref int previous = ref (sign == 1 ? ref hints.Right : ref hints.Left);
                    if (!_steps.RoomToStep(c, lane, ref previous) || !ClearStride(c.Position, lane, obstacle) ||
                        !Navigation.Clear(lane, waypoint, obstacle))
                        continue;
                    c.Position = lane;
                    eased = true;
                    break;
                }
                if (!eased)
                {
                    c.TrafficWait = Math.Min(c.TrafficWait + 1, 120);
                    if (c.TrafficWait >= 8 && (Tick + c.Id) % 8 == 0)
                    {
                        // A side step can leave a long leg cutting a corner.
                        // When the very first step is also occupied the usual
                        // terrain check never sees the obstruction farther on.
                        // Ask the normal queue for a fresh route from here.
                        if (late && c.TrafficWait >= 24 && (Tick + c.Id) % 32 == 0 &&
                            c.RouteRoadRevision == State.RoadRevision &&
                            !Navigation.Clear(c.Position, waypoint, obstacle))
                        {
                            c.RouteRoadRevision--;
                            return;
                        }
                        // Long detours cannot open a lane if even the first step is boxed in.
                        // Stagger yielding and leave the rest of this tick to the oncoming queue.
                        // Rotate the eligible eight-tick interval. Otherwise a guard
                        // whose wait resets every 16 ticks can miss every attempt.
                        if (((Tick + c.Id) / 8 + Tick / 32) % 4 == 0 && TryPostBypass(c, direction, obstacle)) return;
                        if ((Tick + c.Id) % 32 == 0 && (WaitingForTraining(c) || DelayedMove(c)) &&
                            (WalkAroundCrowd(c, direction, obstacle, clearExit: true) ||
                             RouteAround(c, obstacle, new Footprint(c.Position + direction * 1.35f,
                                 new Point(.86f, .86f)), limitDetour: true, tryCorners: true))) return;
                        if ((Tick + c.Id) % 32 == 0 && (late || c.TrafficWait >= 32 ||
                            c.Home != 0 && (c.Cargo > 0 && Day - c.RestedDay >= 5 ||
                            c.TrafficWait >= 24 && HasLocalInventories && Day - c.RestedDay >= 8)) && LeaveQueue(c, direction, obstacle))
                            return;
                        // A packed corner can be closer than the normal
                        // detour range and invisible from the next straight.
                        if (late && distance <= 3 && c.Waypoint + 1 < c.Path.Count &&
                            (Tick + c.Id) % 32 == 0 && WalkAroundCrowd(c, direction, obstacle, c.Waypoint + 1))
                            return;
                        if (c.TrafficWait >= 16 && YieldToTraffic(c, direction, traveled, obstacle))
                            c.TrafficWait = 0;
                        else
                            BypassTraffic(c, direction, obstacle);
                    }
                    return;
                }
            }
            else
            {
                c.Position = next;
                if (traveled >= distance) c.Waypoint++;
            }
            if (c.Unit is not null && HasLocalInventories)
                AddFieldEffort(c, traveled * Rules.Service.MarchMealPerMetre);
            remaining -= traveled / speed;
            advanced = true;
        }
        if (advanced || !c.Moving) c.TrafficWait = 0;
    }

    private bool RoomToStep(Citizen traveler, Point next) => _steps.RoomToStep(traveler, next);

    private const float SharedDoorReach = 1.6f;

    private bool AtSharedDoor(Citizen c, Building home)
    {
        if (c.Cargo > 0 || !home.Complete || home.Health <= 0 || home.Nation != c.Nation ||
            !LatePedestrian(c) || c.Position.DistanceTo(home.Position) > 6) return false;
        var door = BuildingEntrance(home);
        var barrier = TravelBarrier(c.Nation);
        return c.Position.DistanceTo(door) <= SharedDoorReach && !barrier.Blocks(c.Position) &&
            !barrier.Blocks(door) && Navigation.Clear(c.Position, door, barrier);
    }

    private bool LatePedestrian(Citizen person) => person.Unit is null && person.Home > 0 &&
        person.WorkOrder == WorkerOrder.Automatic && person.RestedDay > 0 && Day - person.RestedDay >= 8 &&
        person.Supply is null && person.Court is null && person.IslandCamp == 0 && person.Embarked == 0 &&
        person.Migration is null && !person.Reserved && person.PendingTasks is not { Count: > 0 };

    // A crowded personal spot can be on the far side of the building.
    // First try the ordinary clear approach. After a year without rest also
    // allow an open space at the door or a route around the building.
    private bool TrySharedEntrance(Citizen person, Point heading, RouteObstacles obstacle)
    {
        if (person.Activity != Activity.GoingHome || person.Cargo > 0 || person.RouteDeferredAt != 0 ||
            person.RouteRoadRevision != State.RoadRevision || !State.Buildings.TryGetValue(person.Home, out var home) ||
            home.Nation != person.Nation || !home.Complete || home.Health <= 0) return false;
        Point door = BuildingEntrance(home);
        bool delayed = Day - person.RestedDay >= CampaignDate.DaysPerYear;
        bool nearDoor = delayed && person.Position.DistanceTo(door) <= 4;
        if (!nearDoor && person.Position.DistanceTo(person.Destination) >= 3 ||
            obstacle.Blocks(door) || obstacle.Blocks(person.Position)) return false;
        if (nearDoor && WalkAroundCrowd(person, heading, obstacle, pickupDoor: door, reach: SharedDoorReach))
            return true;
        if (person.Destination == door || person.Destination != HomePosition(home, person.Id)) return false;
        if (Navigation.Clear(person.Position, door, obstacle))
        {
            FollowRoute(person, door, [door]);
            return true;
        }
        if (!delayed) return false;
        var path = TravelRoute(person.Position, door, person.Nation);
        if (path.Count == 0 || path.Count > 32) return false;
        FollowRoute(person, door, path);
        return true;
    }

    // Two opposing queues can fill a passage that is wide enough for one
    // person. A side step toward the original bend immediately rejoins the
    // queue. Try a bounded route around the blockage, keeping the real goal.
    private bool LeaveQueue(Citizen person, Point heading, RouteObstacles obstacle)
    {
        // A commercial shipment still has to reach its contracted depot.
        // Only change the path. Payment and ownership stay with the freight order.
        bool shipment = person.WorkOrder == WorkerOrder.Freight && State.Nations[person.Nation].Computer &&
            person.Freight is { Loaded: true } && person.Cargo > 0;
        // Global storage changes where deliveries can be accepted, not how
        // many people fit between houses. Give severely overdue pedestrians
        // the same way out of a queue, without touching explicit orders.
        bool stranded = LatePedestrian(person) && person.TrafficWait >= 8;
        bool collecting = HasLocalInventories && person.Supply is { Collected: false } pickup &&
            person.WorkOrder == WorkerOrder.Automatic && person.Cargo == 0 && person.Activity == Activity.Hauling &&
            person.PendingTasks is not { Count: > 0 } && person.Workplace == pickup.Site &&
            person.RestedDay > 0 && Day - person.RestedDay >= 8 &&
            State.Buildings.TryGetValue(pickup.Source, out var source) && source.Complete &&
            source.Health > 0 && source.Nation == person.Nation &&
            person.Destination.DistanceTo(Entrance(source, person.Id)) < .55f;
        if ((!HasLocalInventories && !stranded) || person.Unit is not null ||
            (person.WorkOrder != WorkerOrder.Automatic && !shipment) ||
            person.Supply is { Collected: false } && !collecting || person.Migration is not null || person.Reserved) return false;
        if (stranded && TrySharedEntrance(person, heading, obstacle)) return true;
        bool near = person.Position.DistanceTo(person.Destination) < 3;
        if (near && (!stranded || person.Activity != Activity.GoingToWork)) return false;
        // A long detour can keep rejoining the same jam outside a depot.
        // Try walking clear of that patch before rejoining the route.
        if (shipment && person.Path.Count - person.Waypoint > 6 && DelayedDomesticLoad(person) &&
            WalkAroundCrowd(person, heading, obstacle, bypassOrigin: true)) return true;
        if ((collecting || shipment && person.Freight is { LoadedDay: > 0 } trip && Day - trip.LoadedDay >= 8) &&
            WalkAroundCrowd(person, heading, obstacle, clearExit: true)) return true;
        // Someone who never finishes the morning walk cannot reach the
        // normal evening decision. Let an empty-handed commuter go home
        // after repeated missed nights. Leave their job and real load alone.
        if (stranded && person.Activity == Activity.GoingToWork && person.Cargo == 0 &&
            Time - person.NextAction >= 8 * Rules.SecondsPerDay &&
            State.Buildings.TryGetValue(person.Home, out var home) && home.Nation == person.Nation &&
            home.Complete && home.Health > 0)
        {
            Point door = HomePosition(home, person.Id);
            var route = TravelRoute(person.Position, door, person.Nation);
            if (route.Count > 0)
            {
                FollowRoute(person, door, route);
                person.Activity = Activity.GoingHome;
                return true;
            }
        }
        if (near) return false;
        // Rejoining a route too early can trap a walker between two
        // neighbours. Give haulers who have missed a year of rest a route
        // that excludes the bottleneck after they physically walk clear.
        if (stranded && Day - person.RestedDay >= CampaignDate.DaysPerYear &&
            person.Activity == Activity.Hauling && person.Cargo > 0 && !person.CargoAlreadyCounted &&
            person.Storehouse > 0 &&
            WalkAroundCrowd(person, heading, obstacle, bypassOrigin: true)) return true;
        // A new map route can alternate between two equally blocked exits.
        // For exceptionally late walkers, find an actual gap before asking
        // the coarse grid to send them back the other way.
        if (stranded && person.Path.Count - person.Waypoint > 6 && Day - person.RestedDay >= CampaignDate.DaysPerYear &&
            WalkAroundCrowd(person, heading, obstacle, clearExit: true)) return true;
        if (person.Home != 0 && Day - person.RestedDay >= 8 && person.Path.Count - person.Waypoint is > 0 and <= 6 &&
            person.Position.DistanceTo(person.Path[person.Waypoint]) > 3 && WalkAroundCrowd(person, heading, obstacle))
            return true;
        var jam = new Footprint(person.Position + heading * 1.35f, new Point(.86f, .86f));
        return RouteAround(person, obstacle, jam);
    }

    // A packed passage has no free shoulder for those already inside.
    // Give incoming walkers a chance to turn off before they join it.
    private void AvoidQueue(Citizen person)
    {
        if (person.Unit is not null || person.WorkOrder != WorkerOrder.Automatic ||
            person.Activity is not (Activity.GoingToWork or Activity.GoingHome or Activity.Hauling) ||
            person.Supply is not null || person.Reserved || person.Court is not null ||
            person.Migration is not null || person.IslandCamp != 0 || person.PendingTasks is { Count: > 0 }) return;
        Point leg = person.Path[person.Waypoint] - person.Position;
        if (leg.LengthSquared < 9) return;
        Point ahead = person.Position + leg * (5 / leg.Length);
        if (!_steps.Congested(person.Nation, ahead, Day)) return;
        var jam = new Footprint(ahead, new Point(2.75f, 2.75f));
        if (!jam.Contains(person.Destination))
            RouteAround(person, TravelBarrier(person.Nation), jam, limitDetour: true);
    }

    private static RouteObstacles AvoidPassage(RouteObstacles obstacle, Footprint jam) =>
        new(p => jam.Contains(p) || obstacle.Blocks(p),
            (a, b) => jam.Intersects(a, b) || obstacle.CrossesBuilding(a, b), obstacle.HasRamparts);

    private bool RouteAround(Citizen person, RouteObstacles obstacle, Footprint jam, bool limitDetour = false,
        bool tryCorners = false)
    {
        var around = AvoidPassage(obstacle, jam);
        // The temporary obstacle belongs to this search alone. Do not cache
        // these edges, spend a movement step or alter a failed route.
        var path = tryCorners && person.Position.DistanceTo(person.Destination) <= LocalReach
            ? CornerRoute(person.Position, person.Destination, around) : null;
        if (path is null or { Count: 0 }) path = Navigation.Route(person.Position, person.Destination, around, 96);
        if (path.Count == 0) return false;
        Point first = path[0] - person.Position;
        if (first.Length < .001f || !RoomToStep(person, person.Position + first * Math.Min(1, .44f / first.Length))) return false;
        if (limitDetour && TravelCost(person.Position, path) >
            TravelCost(person.Position, person.Path.Skip(person.Waypoint)) + Rules.WalkingSpeed * Rules.SecondsPerDay / 4)
            return false;
        FollowRoute(person, person.Destination, path);
        return true;
    }

    // Map cells can be several metres apart. A worker pinned between a
    // stationary guard and a facade may have to step back before going
    // around them, even if the next map waypoint is a long way off.
    private bool WalkAroundCrowd(Citizen person, Point forward, RouteObstacles obstacle, int? rejoinAt = null,
        bool clearExit = false, Point? pickupDoor = null, bool bypassOrigin = false, float reach = RationReach)
    {
        const int radius = 10, side = 2 * radius + 1, size = side * side, origin = size / 2;
        const float stride = .25f;
        int join = rejoinAt ?? person.Waypoint;
        Point start = person.Position, target = person.Path[join];
        if ((clearExit || bypassOrigin) && (start.DistanceTo(target) < 3 || !RoomToStep(person, target)) && join + 1 < person.Path.Count)
            target = person.Path[++join];
        Point right = new(-forward.Y, forward.X);
        Point At(int i) => start + right * (stride * (i % side - radius)) +
            forward * (stride * (i / side - radius));
        bool ExitOpen(Point here)
        {
            Point delta = target - here;
            float length = delta.Length;
            if (length < .01f) return true;
            int samples = Math.Min(10, (int)MathF.Ceiling(length / stride));
            for (int i = 1; i <= samples; i++)
                if (!RoomToStep(person, here + delta * Math.Min(1, i * stride / length))) return false;
            return true;
        }
        // When the way out points backwards, mark the original queue as
        // blocked for the return leg to the next waypoint. Check at most
        // one candidate in each quadrant. Only the chosen path is saved.
        var around = bypassOrigin ? AvoidPassage(obstacle, new Footprint(start, new Point(1.1f, 1.1f))) : obstacle;
        int tried = 0;
        List<Point>? ExitRoute(Point here)
        {
            Point delta = here - start;
            if (delta.LengthSquared < 1.8f * 1.8f) return null;
            int bit = 1 << ((delta.X < 0 ? 1 : 0) + (delta.Y < 0 ? 2 : 0));
            if ((tried & bit) != 0) return null;
            tried |= bit;
            var route = CornerRoute(here, target, around);
            if (route.Count == 0) route = Navigation.Route(here, target, around, 96);
            return route.Count == 0 ? null : route;
        }
        Span<int> queue = stackalloc int[size];
        Span<int> parent = stackalloc int[size];
        parent.Fill(-1);
        parent[origin] = origin;
        queue[0] = origin;
        int count = 1;
        ReadOnlySpan<int> steps = [side, side + 1, side - 1, 1, -1, 1 - side, -1 - side, -side];
        for (int read = 0; read < count; read++)
        {
            int index = queue[read];
            Point here = At(index);
            // A door can be reached at any open spot inside its interaction
            // radius. Other detours must rejoin their route.
            List<Point>? onward = null;
            bool exit;
            if (bypassOrigin)
            {
                onward = ExitRoute(here);
                exit = onward is not null;
            }
            else if (pickupDoor is Point door)
                exit = read > 0 && here.DistanceTo(door) <= reach && Navigation.Clear(here, door, obstacle);
            else
                exit = (clearExit || rejoinAt.HasValue ? read > 0 : index / side >= radius + 5) &&
                    (!clearExit || ExitOpen(here)) && Navigation.Clear(here, target, obstacle);
            if (exit)
            {
                var path = new List<Point>();
                for (int i = index; i != origin; i = parent[i]) path.Add(At(i));
                path.Reverse();
                if (onward is not null) path.AddRange(onward);
                int resume = onward is null ? join : join + 1;
                // Repeated detours must not grow a saved route indefinitely.
                if ((clearExit || rejoinAt.HasValue || bypassOrigin) &&
                    path.Count + person.Path.Count - resume > 32) return false;
                if (pickupDoor is null)
                    for (int i = resume; i < person.Path.Count; i++) path.Add(person.Path[i]);
                if (bypassOrigin && TravelCost(start, path) > TravelCost(start, person.Path.Skip(person.Waypoint)) +
                    Rules.WalkingSpeed * Rules.SecondsPerDay / 4) return false;
                FollowRoute(person, pickupDoor.HasValue ? here : person.Destination, path);
                return true;
            }
            foreach (int delta in steps)
            {
                int next = index + delta;
                if ((uint)next >= size || parent[next] != -1 || Math.Abs(next % side - index % side) > 1) continue;
                Point p = At(next);
                // No one moves during this search. A neighbour occupying p
                // rejects it from all eight approaches, unlike a blocked edge.
                if (!RoomToStep(person, p))
                {
                    parent[next] = -2;
                    continue;
                }
                if (!Navigation.Clear(here, p, obstacle)) continue;
                parent[next] = index;
                queue[count++] = next;
            }
        }
        return false;
    }

    private bool YieldToTraffic(Citizen person, Point heading, float length, RouteObstacles obstacle)
    {
        if (TryShoulder(person, heading, length, obstacle)) return true;
        // Near a packed corner a full stride can intersect a neighbour even
        // though taking a smaller step gives the next pedestrian room to move.
        return person.TrafficWait >= 24 && length > .12f &&
            TryShoulder(person, heading, length * .3f, obstacle, shortStep: true);
    }

    private static readonly Point[] ShoulderOffsets = [new(.25f, .96f), new(0, 1), new(-.5f, .86f),
        new(-.86f, .5f), new(-1, 0)];
    private static readonly int ShoulderProbes = 2 * ShoulderOffsets.Length - 1;
    private const int BypassSpans = 4;

    // Allocate only for travellers who actually try to escape a queue.
    // A remembered index merely changes which live occupant is tested first.
    private static int[] DetourHints(Citizen person) =>
        person.StepHints.Detours ??= new int[2 * ShoulderProbes + 2 * BypassSpans];

    private bool TryShoulder(Citizen person, Point heading, float length, RouteObstacles obstacle, bool shortStep = false)
    {
        Point side = new(-heading.Y, heading.X);
        // Try the shoulders before stepping back. Check both legs so a retreat
        // cannot strand the traveller behind a building or cut a locked corner.
        // Neighbouring probes on a side often meet the same person. Recheck
        // that occupant first without overwriting the normal walking hints.
        int right = person.StepHints.Right, left = person.StepHints.Left;
        int[] hints = DetourHints(person);
        int probe = shortStep ? ShoulderProbes : 0;
        foreach (Point offset in ShoulderOffsets)
        for (int sign = 1; sign >= -1; sign -= 2)
        {
            if (offset.Y == 0 && sign < 0) continue; // Straight back, already checked.
            Point next = person.Position + heading * (length * offset.X) + side * (length * offset.Y * sign);
            ref int hint = ref hints[probe++];
            ref int nearby = ref (sign == 1 ? ref right : ref left);
            if (hint == 0) hint = nearby;
            if (!_steps.RoomToStep(person, next, ref hint))
            {
                nearby = hint;
                continue;
            }
            if (!Navigation.Clear(person.Position, next, obstacle) ||
                !Navigation.Clear(next, person.Path[person.Waypoint], obstacle)) continue;
            person.Position = next;
            // Keep stepping out of the bottleneck instead of immediately walking
            // back into it. This is a normal waypoint, still subject to collision.
            if (person.Path.Count - person.Waypoint < 8)
            {
                Point shoulder = next + heading * (offset.X * 1.5f) + side * (offset.Y * sign * 1.5f);
                if (RoomToStep(person, shoulder) && Navigation.Clear(next, shoulder, obstacle) &&
                    Navigation.Clear(shoulder, person.Path[person.Waypoint], obstacle))
                {
                    if (person.Waypoint > 0) person.Path.RemoveRange(0, person.Waypoint);
                    person.Waypoint = 0;
                    person.Path.Insert(0, shoulder);
                }
            }
            return true;
        }
        return false;
    }

    private void BypassTraffic(Citizen traveler, Point direction, RouteObstacles obstacle)
    {
        // Check the remaining length before trimming the walked prefix.
        // A rejected detour must retain both the route and its cursor.
        if (traveler.Path.Count - traveler.Waypoint >= 10) return;
        var side = new Point(-direction.Y, direction.X);
        int[] hints = DetourHints(traveler);
        int probe = 2 * ShoulderProbes;
        float span = 0;
        for (int sign = 1; sign >= -1; sign -= 2)
        for (int i = 0; i < BypassSpans; i++)
        {
            span = i == 0 ? .85f : span + .55f;
            Point turn = traveler.Position + side * (span * sign) + direction * .38f;
            Point clear = turn + direction * (span + .65f);
            if (!_steps.RoomToStep(traveler, turn, ref hints[probe++]) || !Navigation.Clear(traveler.Position, turn, obstacle) ||
                !RoomToStep(traveler, clear) || !Navigation.Clear(turn, clear, obstacle) ||
                !Navigation.Clear(clear, traveler.Path[traveler.Waypoint], obstacle))
                continue;
            if (traveler.Waypoint > 0) traveler.Path.RemoveRange(0, traveler.Waypoint);
            traveler.Path.InsertRange(0, [turn, clear]);
            traveler.Waypoint = 0;
            return;
        }
    }

    private bool Travel(Citizen c, Point p, [System.Runtime.CompilerServices.CallerMemberName] string caller = "",
        List<Point>? prepared = null)
    {
        if (c.Moving && c.Destination.DistanceTo(p) < .55f)
            return true;
        if (c.RouteRoadRevision == State.RoadRevision && Tick < c.RetryRouteAt)
            return false;
        FollowRoute(c, p, prepared ?? TravelRoute(c.Position, p, c.Nation, caller));
        if (!c.Moving) DelayRoute(c);
        return c.Moving;
    }

    private void FollowRoute(Citizen c, Point p, List<Point> route)
    {
        c.Path = route;
        c.Waypoint = 0;
        c.Destination = p;
        c.RouteRoadRevision = State.RoadRevision;
        c.RouteDeferredAt = 0;
        if (route.Count == 0) return;
        c.RetryRouteAt = 0;
        c.RouteFailures = 0;
        c.TrafficWait = 0;
    }
}
