namespace Sovereign.Core;

public sealed partial class Simulation
{
    public const float RoadSpacing = 2.05f;
    public const float RoadJoinDistance = 2.48f;
    private const float EntranceApproach = 4.8f;
    private RoadNetwork? _roadNetwork;
    private int _cachedRoadRevision = -1;
    // Save exact trips between work sites and homes. Evict one old trip
    // at a time, so crossing the limit cannot flush a whole town at once.
    internal bool ReuseRoutes { get; set; } = true;
    private const int RouteCapacity = 16384;
    private readonly Dictionary<(Point From, Point To, int Nation, ulong Passage), Point[]> _recentRoutes = [];
    private readonly Queue<(Point From, Point To, int Nation, ulong Passage)> _routeOrder = [];
    private int _recentRouteRevision = -1;

    private float PavingReach => Rules.Buildings.Values.Max(b => b.Radius) +
        Rules.Buildings[BuildingKind.Road].Radius + EntranceApproach + RoadNetwork.Width;

    private void OpenPaving(Building road) => ReviseLocalRoutes(road.Position, PavingReach, road);

    // For light traffic preserve the ordinary route refresh, including
    // straightening a detour after a crowded corner. Restrict new local
    // invalidations when one full eligibility cycle cannot handle them.
    private bool ExceedsReplanBudget()
    {
        int budget = ReplansPerTick * Rules.TickRate;
        if (State.Citizens.Count <= budget) return false;
        foreach (var c in State.Citizens.Values)
            if (c.Moving && c.Health > 0 && c.Embarked == 0 && --budget < 0) return true;
        return false;
    }

    private void CompleteTravelSite(Building site)
    {
        if (site.Kind == BuildingKind.Road) OpenPaving(site);
        // Linked defences change access and the sampling interval for movement.
        else if (ChangesBarriers(site)) State.RoadRevision++;
        else if (HasPavedApproach(site)) ReviseLocalRoutes(site.Position, PavingReach);
        else if (BuildingFootprint(site.Kind, site.Position) is Footprint area)
        {
            // A new solid footprint with no road link can only close paths.
            // Check every remaining leg, including a bend back into town.
            int old = State.RoadRevision++;
            if (!ExceedsReplanBudget()) return;
            foreach (var person in State.Citizens.Values)
            {
                if (!person.Moving || person.RouteRoadRevision != old || person.RouteDeferredAt != 0) continue;
                Point from = person.Position;
                int i = person.Waypoint;
                for (; i < person.Path.Count; i++)
                {
                    Point to = person.Path[i];
                    if (area.Intersects(from, to)) break;
                    from = to;
                }
                if (i == person.Path.Count && !area.Contains(person.Destination))
                    person.RouteRoadRevision = State.RoadRevision;
            }
        }
    }

    // A path through the changed area must be able to beat the remaining
    // walk even at the fastest configured speed. This also retains every
    // route that could cross a new obstruction for the usual checks.
    private void ReviseLocalRoutes(Point center, float reach, Building? road = null)
    {
        int old = State.RoadRevision++;
        if (road is null && !ExceedsReplanBudget()) return;
        float fastest = 1 + Math.Max(Rules.Buildings[BuildingKind.Road].SpeedBonus,
            Rules.BuildingLevels.GetValueOrDefault(BuildingKind.Road)?.Max(level => level.RoadBonus) ?? 0);
        bool Remote(Point from, Point to, float cost) =>
            from.DistanceTo(center) + to.DistanceTo(center) > fastest * cost + 2 * reach;

        foreach (var person in State.Citizens.Values)
        {
            if (!person.Moving || person.RouteRoadRevision != old || person.RouteDeferredAt != 0) continue;
            Point last = person.Position;
            float remaining = 0;
            for (int i = person.Waypoint; i < person.Path.Count; i++)
            {
                remaining += last.DistanceTo(person.Path[i]);
                last = person.Path[i];
            }
            remaining += last.DistanceTo(person.Destination);
            if (Remote(person.Position, person.Destination, remaining)) person.RouteRoadRevision = State.RoadRevision;
        }

        // A change in the network-wide search heuristic can affect tie
        // breaking anywhere. Keep the full invalidation in that case.
        if (road is null || _catchmentRevision != old || _cachedRoadRevision != old || _roadNetwork is null ||
            _roadNetwork.Speed < 1 + RoadBonus(road)) return;
        foreach (var (key, cost) in _catchmentCosts)
            if (!Remote(key.From, key.To, cost)) _catchmentCosts.Remove(key);
        _catchmentRevision = State.RoadRevision;
    }

    private RoadNetwork Paving
    {
        get
        {
            if (_roadNetwork is null || _cachedRoadRevision != State.RoadRevision)
            {
                _roadNetwork = new RoadNetwork(this);
                _cachedRoadRevision = State.RoadRevision;
            }
            return _roadNetwork;
        }
    }

    // Door geometry depends only on the design and immutable ground. Use
    // the full position as well as the ID because planning reuses NextId
    // for several hypothetical sites. Gate and route tests remain live.
    private readonly record struct SiteDoor(int Id, BuildingKind Kind, Point At, Point Door);
    private SiteDoor[]? _doors;
    public Point BuildingEntrance(Building building)
    {
        if (building.Id <= 0) return ResolveDoor(building);
        var doors = _doors ??= new SiteDoor[4096];
        ref var entry = ref doors[building.Id & (doors.Length - 1)];
        if (entry.Id == building.Id && entry.Kind == building.Kind && entry.At == building.Position)
            return entry.Door;
        entry = new(building.Id, building.Kind, building.Position, ResolveDoor(building));
        return entry.Door;
    }

    private Point ResolveDoor(Building building)
    {
        var doorway = building.Position + new Point(0, EntranceDepth(building.Kind));
        if (Terrain.Walkable(doorway)) return doorway;
        if (BuildingFootprint(building.Kind, building.Position) is not Footprint area) return building.Position;
        // Placement checks a clear apron in front. Keep a shoreline door on
        // that side of the facade even if the first terrain sample is water.
        var apron = building.Position + new Point(0, Math.Max(area.HalfExtents.Y, EntranceDepth(building.Kind)) + .45f);
        return Terrain.Walkable(apron) ? apron : doorway;
    }

    private float EntranceDepth(BuildingKind kind) => kind switch
        {
            BuildingKind.TownHall => 3.65f, BuildingKind.House => 1.76f,
            BuildingKind.Farm => 2.9f, BuildingKind.LumberCamp => 1.56f,
            BuildingKind.Quarry => 2.1f, BuildingKind.IronMine => 2.93f,
            BuildingKind.Warehouse => 2.33f, BuildingKind.Marketplace => 2.15f,
            BuildingKind.Barracks => 2.35f, BuildingKind.Watchtower => 1.38f,
            BuildingKind.Farmhouse => 2.23f, BuildingKind.Wall or BuildingKind.Gate => 1.39f,
            BuildingKind.MeetingHouse or BuildingKind.CivicOffice => 2.20f,
            BuildingKind.Windmill => 2.19f, BuildingKind.Pasture => 2.75f,
            BuildingKind.School => 2.14f, BuildingKind.University => 2.57f,
            BuildingKind.Dock => 2.48f, BuildingKind.Shipyard => 2.69f,
            BuildingKind.CharcoalKiln => 2.00f, BuildingKind.Foundry or BuildingKind.PowerStation => 2.33f,
            BuildingKind.Toolworks or BuildingKind.TextileMill => 2.16f,
            BuildingKind.ResearchInstitute => 3.05f, BuildingKind.FreightStation => 2.31f,
        // Monuments and future sites without a custom doorway must still
        // be served from outside their padded collision footprint.
        _ => BuildingFootprint(kind, default) is Footprint area ? area.HalfExtents.Y + .15f : 0
        };

    public Point? RoadSnap(int nation, Point point)
    {
        var candidate = _sites.Around(point, 12).Where(building => building.Kind != BuildingKind.Road &&
                building.Nation == nation && building.Health > 0)
            .Select(building => (Door: BuildingEntrance(building), Apron: RoadApron(building)))
            .Where(site => MathF.Abs(site.Door.X - point.X) <= 1.65f &&
                point.Y >= site.Door.Y - 0.8f && point.Y <= site.Apron.Y + 1.2f)
            .OrderBy(site => site.Apron.DistanceTo(point)).FirstOrDefault();
        // A neighbouring building can leave room for a street, but not for
        // the usual entrance snap. Keep a legal cursor position in that case.
        if (candidate == default || !Navigation.Clear(candidate.Door, candidate.Apron)) return null;
        float radius = Rules.Buildings[BuildingKind.Road].Radius;
        if (FootprintProblem(BuildingKind.Road, candidate.Apron, radius, null) != null ||
            GroundProblem(BuildingKind.Road, candidate.Apron, radius) != null) return null;
        return candidate.Apron;
    }

    public IEnumerable<EntranceLink> EntranceLinks() => EntranceLinks(-1);

    internal IEnumerable<EntranceLink> EntranceLinks(int observer)
    {
        foreach (var building in State.Buildings.Values)
        {
            if (building.Kind == BuildingKind.Road || building.Health <= 0 ||
                observer >= 0 && !CanSeeBuilding(observer, building)) continue;
            Point door = BuildingEntrance(building);
            // Determine the actual connection before applying fog to the road.
            // A hidden winner must never make a different connection appear.
            if (EntranceRoad(building, door) is { } road && (observer < 0 || CanSeeBuilding(observer, road)))
                yield return new EntranceLink(building, road, door);
        }
    }

    // One scan of the same spatial cells. Keep completed roads first, then
    // compare the original (rounded) distances and finally the stable ID.
    private Building? EntranceRoad(Building building, Point door)
    {
        Point apron = RoadApron(building);
        Building? best = null;
        float distance = float.PositiveInfinity;
        foreach (var cell in _sites.NearbyCells(apron, EntranceApproach))
        foreach (var road in cell)
        {
            if (road.Kind != BuildingKind.Road || road.Nation != building.Nation || road.Health <= 0 ||
                road.Position.Y < apron.Y - .35f || MathF.Abs(road.Position.X - apron.X) > 1.95f) continue;
            float d = road.Position.DistanceTo(apron);
            if (d > 1.85f || !Navigation.Clear(door, road.Position)) continue;
            if (best != null && (best.Complete != road.Complete ? best.Complete :
                    distance < d || distance == d && best.Id <= road.Id)) continue;
            best = road;
            distance = d;
        }
        return best;
    }

    private Point RoadApron(Building building) => building.Position +
        new Point(0, Rules.Buildings[building.Kind].Radius + Rules.Buildings[BuildingKind.Road].Radius + 0.58f);

    private bool HasPavedApproach(Building building) =>
        _sites.Around(RoadApron(building), 2.05f).Any(road => road is { Kind: BuildingKind.Road, Complete: true, Health: > 0 } &&
            road.Nation == building.Nation && road.Position.DistanceTo(RoadApron(building)) <= 2.05f);

    public List<Point> TravelRoute(Point from, Point to, int nation = 0,
        [System.Runtime.CompilerServices.CallerMemberName] string caller = "")
    {
        var route=QueryTravelRoute(from,to,nation,caller);
        return route as List<Point> ?? new List<Point>(route);
    }

    // Movement must own a mutable list, while retail and settlement checks
    // only read the result. Keep both on the same route and profiling path.
    private IReadOnlyList<Point> QueryTravelRoute(Point from,Point to,int nation,string caller)
    {
        long start = ProfileTicks is null ? 0 : System.Diagnostics.Stopwatch.GetTimestamp();
        var route = FindTravelRoute(from, to, nation);
        if (ProfileTicks is not null)
        {
            ProfileTicks.RouteRequests++;
            ProfileTicks.RouteCost(caller, start, route.Count == 0);
            if (route.Count == 0) ProfileTicks.RouteFailures++;
        }
        return route;
    }

    internal bool CanPrepareMarch(int nation) => ReuseRoutes && !TravelBarrier(nation).HasRamparts;

    internal void PrepareMarchRoute(Point from, Point to, int nation)
    {
        if (_recentRouteRevision!=State.RoadRevision || !_recentRoutes.ContainsKey((from,to,nation,0UL)))
            TravelRoute(from,to,nation);
    }

    private IReadOnlyList<Point> FindTravelRoute(Point from, Point to, int nation)
    {
        var obstacles = TravelBarrier(nation);
        if (ReuseRoutes && obstacles.Passage is ulong passage)
        {
            if (_recentRouteRevision != State.RoadRevision)
            {
                _recentRoutes.Clear();
                _routeOrder.Clear();
                _recentRouteRevision = State.RoadRevision;
            }
            var key = (from, to, nation, passage);
            if (_recentRoutes.TryGetValue(key, out var path))
            {
                if (ProfileTicks is not null) ProfileTicks.RouteHits++;
                return path;
            }
            var computed = RouteViaGates(from, to, nation, obstacles);
            if (computed.Count <= 32)
            {
                if (_routeOrder.Count == RouteCapacity) _recentRoutes.Remove(_routeOrder.Dequeue());
                _recentRoutes.Add(key, computed.ToArray());
                _routeOrder.Enqueue(key);
            }
            return computed;
        }
        return RouteViaGates(from, to, nation, obstacles);
    }

    private List<Point> RouteViaGates(Point from, Point to, int nation, RouteObstacles obstacles)
    {
        var route = LandRoute(from, to, obstacles);
        if (route.Count == 1 || !obstacles.HasRamparts || obstacles.Blocks(to))
            return route;

        float cost = route.Count > 0 ? Paving.TripCost(from, route) : float.PositiveInfinity;
        // Gates are continuous-world portals, even when the terrain grid has no sample inside a narrow opening.
        foreach (var gate in _sites.Around(Point.Lerp(from, to, .5f), from.DistanceTo(to) * .5f + 6)
            .Where(b => b.Kind == BuildingKind.Gate && b.Complete && b.Health > 0 && !b.GateClosed && MayUseGate(nation, b.Nation))
            .OrderBy(b => from.DistanceTo(b.Position) + to.DistanceTo(b.Position)).ThenBy(b => b.Id).Take(3))
        {
            Point via = gate.Position;
            if ((from.DistanceTo(via) + via.DistanceTo(to)) / Paving.Speed >= cost) continue;
            var left = Navigation.Route(from, via, Paving, obstacles);
            if (left.Count == 0) continue;
            var right = Navigation.Route(via, to, Paving, obstacles);
            if (right.Count == 0) continue;
            float alternative = Paving.TripCost(from, left) + Paving.TripCost(via, right);
            if (alternative >= cost) continue;
            left.AddRange(right);
            (route, cost) = (left, alternative);
        }
        return route;
    }

    public float TravelCost(Point from, IEnumerable<Point> route) => Paving.TripCost(from, route);

    public IEnumerable<Building> RoadNeighbors(Building road) => _sites.Around(road.Position, RoadJoinDistance)
        .Where(site => site.Id != road.Id && site.Kind == BuildingKind.Road && site.Nation == road.Nation &&
            site.Health > 0 && site.Position.DistanceTo(road.Position) <= RoadJoinDistance);

    public IEnumerable<Building> RoadRoute(Building start)
    {
        if (!(IsRouteSegment(start.Kind) || start.Kind == BuildingKind.Watchtower) || start.Health <= 0)
            yield break;
        var open = new Queue<Building>();
        var seen = new HashSet<int> { start.Id };
        open.Enqueue(start);
        while (open.TryDequeue(out var road))
        {
            yield return road;
            var neighbors = road.Kind == BuildingKind.Road ? RoadNeighbors(road) :
                _sites.Around(road.Position, TowerLinkDistance).Where(site => !seen.Contains(site.Id) &&
                    site.Nation == road.Nation && site.Health > 0 && LinkedDefences(road, site));
            foreach (var neighbor in neighbors.OrderBy(site => site.Id))
                if (seen.Add(neighbor.Id))
                    open.Enqueue(neighbor);
        }
    }

    private bool AdvanceRoadCrew(Citizen worker, Building finished)
    {
        if (worker.WorkOrder != WorkerOrder.Build || !(IsRouteSegment(finished.Kind) || finished.Kind == BuildingKind.Watchtower) ||
            !CanOrder(worker, finished.Nation) || worker.PendingTasks is { Count: > 0 })
            return false;
        foreach (var next in RoadRoute(finished))
        {
            if (!NeedsConstruction(next) || Builders(next) >= (next.Complete ? Rules.Buildings[next.Kind].Builders : StaffingLimit(next)))
                continue;
            var after = worker.AfterBuilding;
            int previous = worker.PreviousWorkplace;
            if (SendBuilder(worker, next))
            {
                worker.AfterBuilding = after;
                worker.PreviousWorkplace = previous;
                return true;
            }
        }
        return false;
    }
}
