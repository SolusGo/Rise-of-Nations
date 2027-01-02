namespace Sovereign.Core;

public readonly record struct DefenseLink(Building A, Building B);

public sealed partial class Simulation
{
    public const float WallSpacing = 2.16f;
    public const float TowerLinkDistance = 4.15f;
    public const float WallLinkDistance = 2.62f;
    private readonly SpatialIndex<Barrier> _barriers;
    private int _fortificationRevision = -1;
    private int _barrierCount;
    private readonly HashSet<int> _gateOwners = [];

    // Gate permissions can expire between road edits. Empty and failed
    // routes have exactly the same dependencies as successful trips.
    private ulong? PassageKey(int nation)
    {
        if (_floods.Length != 0 || State.Nations.Count > 64) return null;
        ulong key = 0;
        foreach (int owner in _gateOwners)
            if (MayUseGate(nation, owner)) key |= 1UL << owner;
        return key;
    }
    private readonly record struct Barrier(Point A, Point B, int Owner, float Radius, bool OpenA, bool OpenB);

    public static bool IsRampart(BuildingKind kind) => kind is BuildingKind.Wall or BuildingKind.Gate;
    private static bool CanJoinWall(BuildingKind kind) => IsRampart(kind) || kind == BuildingKind.Watchtower;
    // A lone tower has a solid footprint, but only a completed wall or gate
    // can turn it into a new barrier. Keep the full check for any possible link.
    private bool ChangesBarriers(Building site) => IsRampart(site.Kind) ||
        site.Kind == BuildingKind.Watchtower && _sites.Around(site.Position, TowerLinkDistance).Any(other =>
            other.Nation == site.Nation && other.Complete && other.Health > 0 && IsRampart(other.Kind) &&
            site.Position.DistanceTo(other.Position) <= TowerLinkDistance);
    public static bool IsRouteSegment(BuildingKind kind) => kind == BuildingKind.Road || IsRampart(kind);

    public Point? DefenseAxis(int nation, Point at)
    {
        var neighbor = _sites.Around(at, TowerLinkDistance).Where(other => other.Nation == nation && other.Health > 0 &&
                CanJoinWall(other.Kind) && at.DistanceTo(other.Position) >= 1.18f &&
                at.DistanceTo(other.Position) <= (other.Kind == BuildingKind.Watchtower ? TowerLinkDistance : WallLinkDistance) &&
                Navigation.Clear(at, other.Position))
            .OrderBy(other => at.DistanceTo(other.Position)).ThenBy(other => other.Id).FirstOrDefault();
        return neighbor is null ? null : neighbor.Position - at;
    }

    public IEnumerable<DefenseLink> DefenseLinks()
    {
        foreach (var wall in State.Buildings.Values)
        {
            if (!CanJoinWall(wall.Kind) || wall.Health <= 0) continue;
            foreach (var next in _sites.Around(wall.Position, 4.35f))
            {
                if (next.Id > wall.Id && next.Nation == wall.Nation && next.Health > 0 && LinkedDefences(wall, next))
                    yield return new DefenseLink(wall, next);
            }
        }
    }

    private bool LinkedDefences(Building wall, Building next)
    {
        if (!CanJoinWall(next.Kind) || !IsRampart(wall.Kind) && !IsRampart(next.Kind)) return false;
        float span = wall.Kind == BuildingKind.Watchtower || next.Kind == BuildingKind.Watchtower ? TowerLinkDistance : WallLinkDistance;
        return wall.Position.DistanceTo(next.Position) <= span && Navigation.Clear(wall.Position, next.Position);
    }

    public bool ToggleGate(int nation, int id)
    {
        if (!State.Buildings.TryGetValue(id, out var gate) || gate.Nation != nation ||
            gate.Kind != BuildingKind.Gate || !gate.Complete || gate.Health <= 0)
            return false;
        gate.GateClosed = !gate.GateClosed;
        State.RoadRevision++;
        return true;
    }

    public Building? WallAt(int nation, Point p) => _sites.Around(p, 0.85f)
        .Where(w => w.Nation == nation && w.Kind == BuildingKind.Wall && w.Health > 0 && w.Position.DistanceTo(p) <= 0.85f)
        .MinBy(w => w.Position.DistanceTo(p));

    public Building? ReplacementWall(int nation, BuildingKind kind, Point p) =>
        kind is BuildingKind.Gate or BuildingKind.Watchtower ? WallAt(nation, p) : null;

    // A wall has two work faces. The fixed south entrance may already be
    // outside a closed perimeter or in the next section of a vertical line.
    private static Point DefencePost(Building site, Point from, int turn)
    {
        Point delta = from - site.Position;
        float angle = MathF.Atan2(delta.Y, delta.X) + turn * MathF.Tau / 8;
        return site.Position + Point.Polar(angle, site.Kind == BuildingKind.Watchtower ? 2.15f : 1.55f);
    }

    private bool ClearPost(Building site, Point post) =>
        Terrain.Walkable(post) && !BlocksMovement(site.Nation, post) &&
        Navigation.Clear(post, site.Position, TravelBarrier(site.Nation));

    // An idle worker may be standing on a future barrier after a supply
    // run. Give them time to walk to the safe side while the wall is open.
    private void ClearIdleWorkersFromWall(Building site)
    {
        foreach (var c in _people.Around(site.Position, 1))
        {
            if (c.Nation != site.Nation || c.Moving || c.Activity != Activity.Idle || c.Workplace != 0 ||
                c.Cargo > 0 || c.PendingTasks is { Count: > 0 } || c.Position.DistanceTo(site.Position) >= .94f ||
                !(c.WorkOrder == WorkerOrder.Hold && c.WarehousePost != 0 && CanOrder(c, site.Nation) || FreeForRally(c)))
                continue;
            var home = WorkSite(c.WarehousePost != 0 ? c.WarehousePost : c.Home);
            var toward = home?.Position ?? State.Nations[c.Nation].Capital;
            for (int i = 0; i < 8; i++)
            {
                int turn = (i + 1) / 2 * (i % 2 == 0 ? -1 : 1);
                var exit = DefencePost(site, toward, turn);
                if (!ClearPost(site, exit) || !Navigation.Clear(c.Position, exit, TravelBarrier(c.Nation))) continue;
                FollowRoute(c, exit, [exit]);
                break;
            }
        }
    }

    private List<Point> BuilderRoute(Citizen worker, Building site, out Point target)
    {
        if (site.Complete || !CanJoinWall(site.Kind))
        {
            target = WorkPosition(site, worker);
            return TravelRoute(worker.Position, target, worker.Nation);
        }
        target = site.Position;

        // Only try alternatives on an obstructed trip. Never walk or deliver
        // through a completed section, even if the other side is very close.
        for (int i = 0; i < 8; i++)
        {
            int turn = (i + 1) / 2 * (i % 2 == 0 ? -1 : 1);
            target = DefencePost(site, worker.Position, turn);
            if (!ClearPost(site, target)) continue;
            var route = TravelRoute(worker.Position, target, worker.Nation);
            if (route.Count > 0) return route;
        }
        return [];
    }

    public bool GateOpens(Building gate) => gate.Complete && !gate.GateClosed && _people.Around(gate.Position, 3)
        .Any(c => MayUseGate(c.Nation, gate.Nation) && c.Health > 0 && c.Position.DistanceTo(gate.Position) < 3);

    private void CheckFortifications()
    {
        if (_fortificationRevision == State.RoadRevision) return;
        _fortificationRevision = State.RoadRevision;
        _barriers.Clear();
        _barrierCount = 0;
        _gateOwners.Clear();
        foreach (var site in State.Buildings.Values)
            if (site.Complete && site.Health > 0 && IsRampart(site.Kind))
            {
                bool open = site.Kind == BuildingKind.Gate && !site.GateClosed;
                if (open) _gateOwners.Add(site.Nation);
                AddBarrier(new Barrier(site.Position, site.Position, site.Nation, .94f, open, open));
            }
        foreach (var (a, b) in DefenseLinks())
            if (a.Complete && b.Complete)
                AddBarrier(new Barrier(a.Position, b.Position, a.Nation, .52f,
                    a.Kind == BuildingKind.Gate && !a.GateClosed, b.Kind == BuildingKind.Gate && !b.GateClosed));
    }

    private void AddBarrier(Barrier barrier)
    {
        // Index the whole capsule once. An open gate can only shorten the segment.
        var a = barrier.A;
        var b = barrier.B;
        float r = barrier.Radius + .001f;
        _barriers.Cover(new Point(Math.Min(a.X,b.X)-r, Math.Min(a.Y,b.Y)-r),
            new Point(Math.Max(a.X,b.X)+r, Math.Max(a.Y,b.Y)+r), barrier);
        _barrierCount++;
    }

    public bool BlocksMovement(int nation, Point p)
    {
        RefreshFootprints();
        CheckFortifications();
        return InBuilding(p) || State.World.Seasons && FloodAt(p) || _barrierCount > 0 && BlockedAt(nation, p);
    }

    private bool BlockedAt(int nation, Point p)
    {
        var local = _barriers.CellSpan(p);
        for (int i = 0; i < local.Length; i++)
        {
            var barrier = local[i];
            Point a = barrier.A, b = barrier.B;
            float length = a.DistanceTo(b);
            if ((barrier.OpenA || barrier.OpenB) && MayUseGate(nation, barrier.Owner))
            {
                if (length < 0.1f) continue;
                Point along = (b - a) * (1 / length);
                float clearance = Math.Min(1.32f, length * (barrier.OpenA && barrier.OpenB ? 0.42f : 0.78f));
                if (barrier.OpenA) a += along * clearance;
                if (barrier.OpenB) b -= along * clearance;
            }
            Point line = b - a;
            Point offset = p - a;
            float t = line.LengthSquared < .001f ? 0 :
                Math.Clamp((offset.X * line.X + offset.Y * line.Y) / line.LengthSquared, 0, 1);
            if ((offset - line * t).LengthSquared < barrier.Radius * barrier.Radius) return true;
        }
        return false;
    }

    private RouteObstacles TravelBarrier(int nation)
    {
        RefreshFootprints();
        CheckFortifications();
        if (!_travelBlocks.TryGetValue(nation, out var pointBlocked))
            _travelBlocks[nation] = pointBlocked = CreatePointTest(nation);
        if (State.World.Seasons && _floodDay != Day) FloodAt(default);
        return new RouteObstacles(pointBlocked, _travelCrossesBuilding ??= CrossesBuilding, _barrierCount > 0 || _floods.Length > 0)
            { StaticRevision = State.RoadRevision, Nation = nation, Passage = PassageKey(nation),
                NearDefences = _floods.Length > 0 ? null : _nearDefences ??= NearDefences };
    }

    // Capture the nation only on a cache miss. The test still reads the
    // live footprints, gates and weather on every step.
    private Func<Point, bool> CreatePointTest(int nation) => p => InBuilding(p) ||
        State.World.Seasons && FloodAt(p) || _barrierCount > 0 && BlockedAt(nation, p);

    private readonly Dictionary<int, Func<Point, bool>> _travelBlocks = [];
    private Func<Point, Point, bool>? _travelCrossesBuilding, _nearDefences;
    private bool NearDefences(Point a, Point b) =>
        _barriers.AnyOver(a,b,0,static (_,_) => true);

    private bool StructureScreens(int nation, Point a, Point b)
    {
        CheckFortifications();
        if (_barrierCount == 0) return false;
        int samples = Math.Max(1, (int)MathF.Ceiling(a.DistanceTo(b) / 0.48f));
        for (int i = 1; i < samples; i++)
            if (BlockedAt(nation, Point.Lerp(a, b, (float)i / samples))) return true;
        return false;
    }
}
