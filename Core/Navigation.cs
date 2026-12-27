namespace Sovereign.Core;

public readonly record struct RouteObstacles(Func<Point, bool> Blocks, Func<Point, Point, bool> CrossesBuilding, bool HasRamparts)
{
    internal int? StaticRevision { get; init; }
    internal int Nation { get; init; }
}

public sealed partial class Navigation
{
    private readonly int Size;
    private readonly float Spacing;
    private readonly Terrain _terrain;
    private readonly bool[] _open;
    private readonly byte[] _townInteriors;
    private readonly Point[] _positions;
    private readonly int[] _previous;
    private readonly float[] _distance;
    private readonly uint[] _discovered, _closed;
    private readonly PriorityQueue<int, float> _front = new();
    private uint _search;
    private readonly byte[] _edges;
    private int? _edgeRevision;
    private readonly Dictionary<(int Nation, int From, int To), Point[]> _corridors = [];
    internal bool ShareCorridors { get; set; } = true;
    public long CorridorHits { get; private set; }
    internal bool CheckIsolatedTargets { get; set; } = true;
    public long IsolatedTargets { get; private set; }
    private static readonly (int X, int Y)[] Offsets =
        [(-1, 0), (1, 0), (0, -1), (0, 1), (-1, -1), (-1, 1), (1, -1), (1, 1)];

    public Navigation(Terrain terrain)
    {
        _terrain = terrain;
        Size = 1 + (int)MathF.Round(terrain.Half * 2 / 4);
        Spacing = 2 * terrain.Half / (Size - 1);
        _open = new bool[Size * Size];
        _townInteriors = new byte[_open.Length];
        _positions = new Point[_open.Length];
        _previous = new int[_open.Length];
        _distance = new float[_open.Length];
        _discovered = new uint[_open.Length];
        _closed = new uint[_open.Length];
        _edges = new byte[_open.Length * Offsets.Length];
        for (int i = 0; i < _open.Length; i++)
        {
            Point point = new(i % Size * Spacing - terrain.Half, i / Size * Spacing - terrain.Half);
            _positions[i] = point;
            _open[i] = terrain.Walkable(point);
        }
        // Terrain.Walkable guarantees gentle ground inside 41 m of a
        // capital. A four-metre square extends less than 2.83 m from its
        // centre. Keep a margin for interpolation and the edge of the map.
        for (int index = 0; index < terrain.Capitals.Length; index++)
        {
            Point capital = terrain.Capitals[index];
            int cx = (int)((capital.X + terrain.Half) * .25f);
            int cy = (int)((capital.Y + terrain.Half) * .25f);
            for (int y = Math.Max(0, cy - 10); y <= Math.Min(Size - 1, cy + 10); y++)
            for (int x = Math.Max(0, cx - 10); x <= Math.Min(Size - 1, cx + 10); x++)
            {
                Point centre = new(x * 4 + 2 - terrain.Half, y * 4 + 2 - terrain.Half);
                if (MathF.Abs(centre.X) < terrain.Half - 4 && MathF.Abs(centre.Y) < terrain.Half - 4 &&
                    (centre - capital).LengthSquared <= 38 * 38)
                    _townInteriors[y * Size + x] = (byte)(index + 1);
            }
        }
    }

    public List<Point> Route(Point from, Point target, RouteObstacles? blocked = null) =>
        Route(from, target, blocked, int.MaxValue);

    internal List<Point> Route(Point from, Point target, RouteObstacles? blocked, int expansionLimit)
    {
        if (!_terrain.Walkable(target) || blocked?.Blocks(target) == true)
            return [];
        if (Clear(from, target, blocked))
            return [target];

        int start = Anchor(from, blocked), end = Anchor(target, blocked);
        if (start < 0 || end < 0)
            return [];
        // The grid search depends on the two anchors. Preserve each agent's
        // exact endpoints, smoothing, road alternatives and collision checks.
        bool reusable = ShareCorridors && blocked is { StaticRevision: not null, HasRamparts: false };
        var key = (blocked.GetValueOrDefault().Nation, start, end);
        if (reusable && _edgeRevision == blocked.GetValueOrDefault().StaticRevision &&
            _corridors.TryGetValue(key, out var corridor))
        {
            CorridorHits++;
            var points = new List<Point>(corridor.Length + 1);
            points.AddRange(corridor);
            points.Add(target);
            return Smooth(from, points, blocked);
        }
        // Searches run in series on the simulation thread. A generation marks the cells used by each search.
        if (++_search == 0)
        {
            Array.Clear(_discovered);
            Array.Clear(_closed);
            _search = 1;
        }
        _front.Clear();
        _previous[start] = -1;
        _distance[start] = 0;
        _discovered[start] = _search;
        _front.Enqueue(start, 0);
        int expanded = 0;
        while (_front.TryDequeue(out int cell, out _))
        {
            if (_closed[cell] == _search)
                continue;
            _closed[cell] = _search;
            if (cell == end)
            {
                var route = new List<Point> { target };
                for (int at = end; at >= 0; at = _previous[at])
                    route.Add(Position(at));
                route.Reverse();
                if (reusable && route.Count is >= 4 and <= 129 && _edgeRevision == blocked.GetValueOrDefault().StaticRevision)
                {
                    if (_corridors.Count >= 512) _corridors.Clear();
                    _corridors[key] = System.Runtime.InteropServices.CollectionsMarshal.AsSpan(route)[..^1].ToArray();
                }
                return Smooth(from, route, blocked);
            }
            // Let short paths finish normally. Before exploring an entire
            // island, check if the destination has only a few predecessors.
            if (++expanded > expansionLimit) return [];
            if (expanded == 64 && CheckIsolatedTargets &&
                blocked is { StaticRevision: not null, HasRamparts: false } && Isolated(start, end, blocked))
            {
                IsolatedTargets++;
                return [];
            }
            int x = cell % Size, y = cell / Size;
            for (int direction = 0; direction < Offsets.Length; direction++)
            {
                var (dx, dy) = Offsets[direction];
                if (!Open(x + dx, y + dy) || !Open(x + dx, y) || !Open(x, y + dy))
                    continue;
                int next = (y + dy) * Size + x + dx;
                float distance = _distance[cell] + (dx != 0 && dy != 0 ? 1.414214f : 1);
                if (_closed[next] == _search || _discovered[next] == _search && distance >= _distance[next] ||
                    !GridEdge(cell, direction, next, blocked))
                    continue;
                _discovered[next] = _search;
                _distance[next] = distance;
                _previous[next] = cell;
                _front.Enqueue(next, distance + Position(next).DistanceTo(Position(end)) / Spacing);
            }
        }
        return [];
    }

    private bool Isolated(int start, int end, RouteObstacles? blocked)
    {
        // Follow incoming edges exactly as the forward search would traverse
        // them. Leaving a footprint can be legal even if entering it is not.
        Span<int> seen = stackalloc int[16];
        seen[0] = end;
        int count = 1;
        for (int index = 0; index < count; index++)
        {
            int cell = seen[index], x = cell % Size, y = cell / Size;
            for (int direction = 0; direction < Offsets.Length; direction++)
            {
                var (dx, dy) = Offsets[direction];
                if (!Open(x - dx, y - dy) || !Open(x - dx, y) || !Open(x, y - dy)) continue;
                int prior = (y - dy) * Size + x - dx;
                if (seen[..count].Contains(prior) || !GridEdge(prior, direction, cell, blocked)) continue;
                // An inconclusive check must leave the normal search intact.
                if (prior == start || count == seen.Length) return false;
                seen[count++] = prior;
            }
        }
        return true;
    }

    internal void RefreshStaticEdges(int previous, int revision, HashSet<Footprint> before, HashSet<Footprint> after)
    {
        if (_edgeRevision != previous) return; // The next grid search will perform a full invalidation.
        _edgeRevision = revision;
        if (before.SetEquals(after)) return;
        // Removing a building can introduce a shorter path far outside the
        // previous corridor. Only single directed edges have a local dependency.
        _corridors.Clear();
        foreach (var area in before)
            if (!after.Contains(area)) Invalidate(area);
        foreach (var area in after)
            if (!before.Contains(area)) Invalidate(area);

        void Invalidate(Footprint area)
        {
            int Low(float x) => Math.Max(0, (int)MathF.Floor((x + _terrain.Half) / Spacing) - 1);
            int High(float x) => Math.Min(Size - 1, (int)MathF.Ceiling((x + _terrain.Half) / Spacing) + 1);
            var min = area.Center - area.HalfExtents;
            var max = area.Center + area.HalfExtents;
            int left = Low(min.X), width = High(max.X) - left + 1;
            if (width <= 0) return;
            for (int row = Low(min.Y); row <= High(max.Y); row++)
                Array.Clear(_edges, (row * Size + left) * Offsets.Length, width * Offsets.Length);
        }
    }

    // Direction matters when escaping a footprint. Never share permission-sensitive edges.
    private bool GridEdge(int cell, int direction, int next, RouteObstacles? blocked)
    {
        if (blocked is not { StaticRevision: int revision, HasRamparts: false })
            return Clear(Position(cell), Position(next), blocked);
        if (_edgeRevision != revision)
        {
            Array.Clear(_edges);
            _corridors.Clear();
            _edgeRevision = revision;
        }
        ref byte edge = ref _edges[cell * Offsets.Length + direction];
        if (edge == 0) edge = Clear(Position(cell), Position(next), blocked) ? (byte)1 : (byte)2;
        return edge == 1;
    }

    private List<Point> Smooth(Point from, List<Point> route, RouteObstacles? blocked)
    {
        var smooth = new List<Point>();
        for (int i = 0; i < route.Count; i++)
        {
            int next = i;
            while (next + 1 < route.Count && Clear(from, route[next + 1], blocked))
                next++;
            from = route[next];
            smooth.Add(from);
            i = next;
        }
        return smooth;
    }

    private Point Position(int i) => _positions[i];
    private bool Open(int x, int y) => x >= 0 && y >= 0 && x < Size && y < Size && _open[y * Size + x];

    private int Anchor(Point p, RouteObstacles? blocked)
    {
        int x = (int)MathF.Round((p.X + _terrain.Half) / Spacing);
        int y = (int)MathF.Round((p.Y + _terrain.Half) / Spacing);
        int best = -1;
        float distance = float.PositiveInfinity;
        for (int oy = -2; oy <= 2; oy++)
        for (int ox = -2; ox <= 2; ox++)
        {
            if (!Open(x + ox, y + oy))
                continue;
            int candidate = (y + oy) * Size + x + ox;
            float d = Position(candidate).DistanceTo(p);
            if (d < distance && Clear(p, Position(candidate), blocked))
                (best, distance) = (candidate, d);
        }
        return best;
    }

    private byte InteriorTown(Point point)
    {
        int x = (int)((point.X + _terrain.Half) * .25f);
        int y = (int)((point.Y + _terrain.Half) * .25f);
        return (uint)x < Size && (uint)y < Size ? _townInteriors[y * Size + x] : (byte)0;
    }

    public bool Clear(Point a, Point b, RouteObstacles? blocked = null)
    {
        if (blocked?.CrossesBuilding(a, b) == true)
            return false;
        bool ramparts = blocked?.HasRamparts == true;
        int steps = (int)MathF.Ceiling(a.DistanceTo(b) / (ramparts ? .30f : 1.1f));
        if (!ramparts && steps > 0)
        {
            // A straight segment stays in a convex disc if both ends are
            // inside. A one-sample stride only tests its end. Still run the
            // exact interpolated endpoint test and the crossing test above.
            byte town = InteriorTown(b);
            if (town != 0 && (steps == 1 || InteriorTown(a) == town))
                return blocked?.Blocks(Point.Lerp(a, b, 1)) != true;
        }
        bool leaving = ramparts && steps > 1 && blocked?.Blocks(a) == true;
        for (int i = 1; i <= steps; i++)
        {
            var point = Point.Lerp(a, b, (float)i / steps);
            bool barred = (i == steps || ramparts) && blocked?.Blocks(point) == true;
            if (!_terrain.Walkable(point) || barred && (!leaving || a.DistanceTo(point) > 6.2f || i == steps))
                return false;
            leaving &= barred;
        }
        return true;
    }
}
