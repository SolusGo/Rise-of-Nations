namespace Sovereign.Core;

public readonly record struct Footprint(Point Center, Point HalfExtents)
{
    public bool Contains(Point point) => MathF.Abs(point.X - Center.X) < HalfExtents.X &&
        MathF.Abs(point.Y - Center.Y) < HalfExtents.Y;

    public bool Intersects(Point a, Point b)
    {
        Point offset = a - Center, direction = b - a;
        // Most sub-metre steps in an occupied bucket are already outside
        // the box and moving away along one axis. Keep the exact slab
        // calculation for all other cases, including exits from inside.
        if (offset.X >= HalfExtents.X && direction.X >= 0 || offset.X <= -HalfExtents.X && direction.X <= 0 ||
            offset.Y >= HalfExtents.Y && direction.Y >= 0 || offset.Y <= -HalfExtents.Y && direction.Y <= 0)
            return false;
        float enter = 0, leave = 1;
        return Axis(offset.X, direction.X, HalfExtents.X, ref enter, ref leave) &&
            Axis(offset.Y, direction.Y, HalfExtents.Y, ref enter, ref leave);
    }

    private static bool Axis(float offset, float direction, float half, ref float enter, ref float leave)
    {
        if (MathF.Abs(direction) < .00001f) return MathF.Abs(offset) < half;
        float near = (-half - offset) / direction, far = (half - offset) / direction;
        if (near > far) (near, far) = (far, near);
        enter = Math.Max(enter, near);
        leave = Math.Min(leave, far);
        return enter < leave;
    }
}

public sealed partial class Simulation
{
    private readonly SpatialIndex<Footprint> _footprints;
    private HashSet<Footprint> _currentAreas = [], _nextAreas = [];
    private int _footprintRevision = -1;
    private const float UnitClearance = .22f;

    public Footprint? BuildingFootprint(BuildingKind kind, Point at)
    {
        var rule = Rules.Buildings[kind];
        if (rule.FootprintWidth <= 0 || rule.FootprintDepth <= 0)
            return null;
        return new Footprint(at, new Point(rule.FootprintWidth / 2 + UnitClearance, rule.FootprintDepth / 2 + UnitClearance));
    }

    // A road needs a strip between the actual edges, including at diagonal
    // corners. Use the same envelope when paving the gap in either order.
    private bool StreetFits(BuildingKind left, Point a, BuildingKind right, Point b)
    {
        float LaneEdge(BuildingKind kind, Point at, out Point half)
        {
            half = default;
            if (kind == BuildingKind.Road) return 0;
            if (BuildingFootprint(kind, at) is { } footprint) half = footprint.HalfExtents;
            else return Rules.Buildings[kind].Radius + .55f + Rules.Buildings[BuildingKind.Road].Radius;
            return Rules.Buildings[BuildingKind.Road].Radius;
        }
        float first = LaneEdge(left, a, out var one), second = LaneEdge(right, b, out var two);
        Point delta = b - a;
        float dx = MathF.Abs(delta.X) - one.X - two.X, dy = MathF.Abs(delta.Y) - one.Y - two.Y;
        float width = first + second;
        if (dx > width + 1 || dy > width + 1) return true;
        float gap = new Point(Math.Max(0, dx), Math.Max(0, dy)).Length;
        if (gap + .001f < width) return false;
        if (first == 0 || second == 0 || gap > width + 1) return true;

        // In a tight gap there is little choice of centre line. Avoid
        // reserving a nominal strip that runs straight through water.
        static float Between(float x, float y, float u, float v, float t) =>
            Math.Abs(y - x) <= u + v ? (Math.Max(x - u, y - v) + Math.Min(x + u, y + v)) * .5f :
            x + MathF.CopySign(u + (Math.Abs(y - x) - u - v) * t, y - x);
        float t = .5f + (first - second) / (2 * gap);
        Point centre = new(Between(a.X, b.X, one.X, two.X, t), Between(a.Y, b.Y, one.Y, two.Y, t));
        return GroundProblem(BuildingKind.Road, centre, Rules.Buildings[BuildingKind.Road].Radius) == null;
    }

    private void RefreshFootprints()
    {
        if (_footprintRevision == State.RoadRevision) return;
        _nextAreas.Clear();
        _footprints.Clear();
        foreach (var site in State.Buildings.Values)
            if (site.Complete && site.Health > 0 && BuildingFootprint(site.Kind, site.Position) is Footprint area)
            {
                _nextAreas.Add(area);
                _footprints.Cover(area.Center - area.HalfExtents, area.Center + area.HalfExtents, area);
            }
        Navigation.RefreshStaticEdges(_footprintRevision, State.RoadRevision, _currentAreas, _nextAreas);
        _footprintRevision = State.RoadRevision;
        (_currentAreas, _nextAreas) = (_nextAreas, _currentAreas);
    }

    private bool InBuilding(Point p)
    {
        foreach (ref readonly var area in _footprints.CellSpan(p))
            if (area.Contains(p)) return true;
        return false;
    }

    private bool CrossesBuilding(Point a, Point b) => _footprints.AnyOver(a, b, (From: a, To: b),
        static (footprint, segment) => footprint.Intersects(segment.From, segment.To) &&
            (!footprint.Contains(segment.From) || footprint.Contains(segment.To)));

    private bool ChangesTravel(Building site) => site.Kind == BuildingKind.Road || CanJoinWall(site.Kind) ||
        BuildingFootprint(site.Kind, site.Position) is not null || HasPavedApproach(site);

    private string? AccessProblem(BuildingKind kind, Point at, int nation)
    {
        if (BuildingFootprint(kind, at) is not Footprint proposed)
            return null;
        Point door = at + new Point(0, MathF.Max(EntranceDepth(kind), proposed.HalfExtents.Y) + .45f);
        if (!Terrain.Walkable(door) || BlocksMovement(nation, door))
        {
            // A tower in a north-south wall has its door on a flank.
            if (kind != BuildingKind.Watchtower || !Enumerable.Range(0, 4).Any(i =>
                Terrain.Walkable(at + Point.Polar(i * MathF.PI / 2, 1.9f)) &&
                !BlocksMovement(nation, at + Point.Polar(i * MathF.PI / 2, 1.9f))))
                return "Leave walkable ground in front of the entrance";
        }

        foreach (var cell in _sites.NearbyCells(at, 10))
        foreach (var site in cell)
        {
            if (site.Health <= 0 || site.Kind is BuildingKind.Road or BuildingKind.Farm || IsRampart(site.Kind))
                continue;
            Point entry = BuildingEntrance(site) + new Point(0, .42f);
            if (proposed.Contains(entry) || proposed.Contains(entry + new Point(0, .8f)))
                return $"Keep the {Rules.Buildings[site.Kind].Name} entrance clear";
        }
        return null;
    }

    // A legal gap between two buildings can fall entirely between the four-metre
    // navigation samples. On a failed local trip, try the corners of the actual
    // obstruction. Each segment must pass the same tests as a walking citizen.
    private List<Point> LandRoute(Point from, Point to, RouteObstacles barrier)
    {
        var best = Navigation.Route(from, to, Paving, barrier);
        if (best.Count != 0 || from.DistanceTo(to) > LocalReach || !Terrain.Walkable(to) ||
            barrier.Blocks(to) || !barrier.CrossesBuilding(from, to)) return best;
        return CornerRoute(from, to, barrier);
    }

    private List<Point> CornerRoute(Point from, Point to, RouteObstacles barrier)
    {
        List<Point> best = [];
        float cost = float.PositiveInfinity;
        Span<Point> corners = stackalloc Point[4];
        foreach (var site in _sites.Around(Point.Lerp(from, to, .5f), from.DistanceTo(to) * .5f + 8))
        {
            if (!site.Complete || site.Health <= 0 || BuildingFootprint(site.Kind, site.Position) is not Footprint area ||
                !area.Intersects(from, to)) continue;
            var half = area.HalfExtents + new Point(.25f, .25f);
            corners[0] = area.Center - half;
            corners[1] = area.Center + new Point(half.X, -half.Y);
            corners[2] = area.Center + half;
            corners[3] = area.Center + new Point(-half.X, half.Y);
            for (int i = 0; i < 4; i++)
            {
                Point turn = corners[i];
                if (!Navigation.Clear(from, turn, barrier)) continue;
                if (Navigation.Clear(turn, to, barrier)) Consider([turn, to]);
                else for (int side = -1; side <= 1; side += 2)
                {
                    Point next = corners[(i + side + 4) % 4];
                    if (Navigation.Clear(turn, next, barrier) && Navigation.Clear(next, to, barrier))
                        Consider([turn, next, to]);
                }
            }
        }
        return best;

        void Consider(List<Point> route)
        {
            float price = TravelCost(from, route);
            if (price < cost) (cost, best) = (price, route);
        }
    }

    // Price directed edges independently of a particular household's remaining
    // range. Adjacent homes often expand the same courtyard. Drop collisions
    // and never reuse a crossing across road, gate or weather changes.
    private struct CourtyardEdge
    {
        public Point From, To;
        public int Nation, Revision;
        public ulong Passage;
        public float Cost;
        public bool Valid;
    }

    private CourtyardEdge[]? _courtyardEdges;

    private float CourtyardPrice(Point from, Point to, RouteObstacles obstacle, RoadNetwork roads)
    {
        if (!ReuseRoutes || obstacle.Passage is not ulong pass ||
            obstacle.StaticRevision != State.RoadRevision)
            return Navigation.Clear(from, to, obstacle) ? roads.SegmentCost(from, to) : float.PositiveInfinity;

        var edges = _courtyardEdges ??= new CourtyardEdge[8192];
        ref var edge = ref edges[HashCode.Combine(from.X, from.Y, to.X, to.Y) & (edges.Length - 1)];
        if (edge.Valid && edge.From == from && edge.To == to && edge.Nation == obstacle.Nation &&
            edge.Revision == State.RoadRevision && edge.Passage == pass) return edge.Cost;
        float price = Navigation.Clear(from, to, obstacle) ? roads.SegmentCost(from, to) : float.PositiveInfinity;
        edge = new() { From = from, To = to, Nation = obstacle.Nation, Revision = State.RoadRevision,
            Passage = pass, Cost = price, Valid = true };
        return price;
    }

    private readonly Building[] _courtyardSites = new Building[12];

    // The ordinary grid and a detour around a single footprint both missed
    // the catchment. Connect visible corners of nearby buildings, bounded to
    // the closest twelve so that dense capitals cannot trigger a citywide scan.
    private bool CourtyardAccess(Point from, Point to, RouteObstacles obstacle)
    {
        Point centre = Point.Lerp(from, to, .5f);
        Span<Point> spots = stackalloc Point[50];
        spots[0] = from;
        spots[1] = to;
        int count = 2;
        float radius = from.DistanceTo(to) * .5f + 8;
        Span<float> scores = stackalloc float[12];
        int sites = 0;
        foreach (var cell in _sites.NearbyCells(centre, radius))
        foreach (var site in cell)
        {
            if (!site.Complete || site.Health <= 0 || Rules.Buildings[site.Kind].FootprintWidth <= 0) continue;
            float score = site.Position.DistanceTo(from) + site.Position.DistanceTo(to);
            int at = sites;
            while (at > 0 && (scores[at-1] > score || scores[at-1] == score && _courtyardSites[at-1].Id > site.Id))
            {
                if (at < scores.Length)
                {
                    scores[at] = scores[at-1];
                    _courtyardSites[at] = _courtyardSites[at-1];
                }
                at--;
            }
            if (at == scores.Length) continue;
            scores[at] = score;
            _courtyardSites[at] = site;
            if (sites < scores.Length) sites++;
        }
        for (int j = 0; j < sites; j++)
        {
            var site = _courtyardSites[j];
            if (BuildingFootprint(site.Kind, site.Position) is not Footprint area) continue;
            var extent = area.HalfExtents + new Point(.25f, .25f);
            for (int x = -1; x <= 1; x += 2)
            for (int y = -1; y <= 1; y += 2)
            {
                Point corner = area.Center + new Point(extent.X * x, extent.Y * y);
                if (Terrain.Walkable(corner) && !obstacle.Blocks(corner)) spots[count++] = corner;
            }
        }
        Span<float> costs = stackalloc float[count];
        costs.Fill(float.PositiveInfinity);
        costs[0] = 0;
        var roads = Paving;
        Span<float> remaining = stackalloc float[count];
        for (int i = 0; i < count; i++) remaining[i] = spots[i].DistanceTo(to) / roads.Speed;
        while (true)
        {
            int next = -1;
            float minimum = float.PositiveInfinity;
            for (int i = 0; i < count; i++)
            {
                if (costs[i] < 0 || costs[i] >= minimum) continue;
                float lowerBound = costs[i] + remaining[i];
                if (lowerBound < minimum && lowerBound <= LocalReach) (next, minimum) = (i, lowerBound);
            }
            if (next < 0) return false;
            float spent = costs[next];
            costs[next] = -1;
            for (int i = 1; i < count; i++)
            {
                if (costs[i] <= spent) continue;
                // Even a fully paved edge must improve the price and
                // leave enough range for this corner to be considered.
                float best = spent + roads.MinimumSegmentCost(spots[next], spots[i]);
                if (best >= costs[i] || best + remaining[i] > LocalReach) continue;
                float price = spent + CourtyardPrice(spots[next], spots[i], obstacle, roads);
                if (price >= costs[i] || price > LocalReach) continue;
                // This query only needs a feasible walk, not the cheapest one.
                if (i == 1) return true;
                costs[i] = price;
            }
        }
    }

    private Point AccessiblePoint(int nation, Point target, float radius, Point from)
    {
        if (Terrain.Walkable(target) && !BlocksMovement(nation, target))
            return target;
        Point delta = from - target;
        float facing = MathF.Atan2(delta.Y, delta.X);
        for (float step = .55f; step <= radius; step += .55f)
        for (int i = 0; i < 12; i++)
        {
            int turn = (i + 1) / 2 * (i % 2 == 0 ? 1 : -1);
            var candidate = target + Point.Polar(facing + turn * MathF.Tau / 12, step);
            if (Terrain.Walkable(candidate) && !BlocksMovement(nation, candidate))
                return candidate;
        }
        return target;
    }

    private Point Entrance(Building site, int id)
    {
        Point door = BuildingEntrance(site);
        if (BuildingFootprint(site.Kind, site.Position) is not Footprint footprint)
        {
            var offset = door + Point.Polar(id * 2.399963f, .52f);
            return Terrain.Walkable(offset) && !BlocksMovement(site.Nation, offset) ? offset : door;
        }

        // Stagger service positions in front of the door so several callers can unload independently.
        int column = id % 7 - 3;
        float width = Math.Min(2.7f, footprint.HalfExtents.X + .2f);
        var front = new Point(site.Position.X + column * width / 3,
            Math.Max(door.Y, site.Position.Y + footprint.HalfExtents.Y) + .40f + id / 7 % 3 * .56f);
        if (Terrain.Walkable(front) && !BlocksMovement(site.Nation, front))
            return front;
        return AccessiblePoint(site.Nation, door + new Point(0, .42f), 2.8f, front);
    }

    private Point WorkPosition(Building site, Citizen worker)
    {
        if (site.Complete || BuildingFootprint(site.Kind, site.Position) is not Footprint footprint)
            return Entrance(site, worker.Id);

        Point direction = Point.Polar(worker.Id * 2.399963f, 1);
        float distance = Math.Min(footprint.HalfExtents.X / MathF.Abs(direction.X),
            footprint.HalfExtents.Y / MathF.Abs(direction.Y));
        var outside = site.Position + direction * (distance + .7f);
        return Terrain.Walkable(outside) && !BlocksMovement(site.Nation, outside) ? outside : Entrance(site, worker.Id);
    }

    private Point HomePosition(Building home, int person)
    {
        var direction = Point.Polar(person * 2.399963f, 1);
        float distance = Rules.Buildings[home.Kind].Radius + .5f + person % 5 * .52f;
        var position = home.Position + direction * distance;
        return Terrain.Walkable(position) && !BlocksMovement(home.Nation, position) ? position : Entrance(home, person);
    }

    private void ClearCompletedFootprint(Building site)
    {
        if (BuildingFootprint(site.Kind, site.Position) is not Footprint footprint) return;
        // Only completion needs the old broad buckets and start-of-tick
        // traversal order. Build once on demand, even for simultaneous sites.
        _steps.IndexOrigins(_traffic);
        foreach (var person in _traffic.Around(site.Position, Rules.Buildings[site.Kind].Radius + 2))
        {
            if (person.Health <= 0 || person.Moving || person.Workplace == site.Id || !footprint.Contains(person.Position))
                continue;
            Point exit = AccessiblePoint(person.Nation, person.Position, 6.2f, BuildingEntrance(site));
            Travel(person, exit);
        }
    }
}
