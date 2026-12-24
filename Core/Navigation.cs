namespace Sovereign.Core;

public readonly record struct RouteObstacles(Func<Point, bool> Blocks, Func<Point, Point, bool> CrossesBuilding, bool HasRamparts);

public sealed partial class Navigation
{
    private readonly int Size;
    private readonly float Spacing;
    private readonly Terrain _terrain;
    private readonly bool[] _open;
    private readonly Point[] _positions;
    private readonly int[] _previous;
    private readonly float[] _distance;
    private readonly uint[] _discovered, _closed;
    private readonly PriorityQueue<int, float> _front = new();
    private uint _search;
    private static readonly (int X, int Y)[] Offsets =
        [(-1, 0), (1, 0), (0, -1), (0, 1), (-1, -1), (-1, 1), (1, -1), (1, 1)];

    public Navigation(Terrain terrain)
    {
        _terrain = terrain;
        Size = 1 + (int)MathF.Round(terrain.Half * 2 / 4);
        Spacing = 2 * terrain.Half / (Size - 1);
        _open = new bool[Size * Size];
        _positions = new Point[_open.Length];
        _previous = new int[_open.Length];
        _distance = new float[_open.Length];
        _discovered = new uint[_open.Length];
        _closed = new uint[_open.Length];
        for (int i = 0; i < _open.Length; i++)
        {
            Point point = new(i % Size * Spacing - terrain.Half, i / Size * Spacing - terrain.Half);
            _positions[i] = point;
            _open[i] = terrain.Walkable(point);
        }
    }

    public List<Point> Route(Point from, Point target, RouteObstacles? blocked = null)
    {
        if (!_terrain.Walkable(target) || blocked?.Blocks(target) == true)
            return [];
        if (Clear(from, target, blocked))
            return [target];

        int start = Anchor(from, blocked), end = Anchor(target, blocked);
        if (start < 0 || end < 0)
            return [];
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
                return Smooth(from, route, blocked);
            }
            int x = cell % Size, y = cell / Size;
            foreach (var (dx, dy) in Offsets)
            {
                if (!Open(x + dx, y + dy) || !Open(x + dx, y) || !Open(x, y + dy))
                    continue;
                int next = (y + dy) * Size + x + dx;
                float distance = _distance[cell] + (dx != 0 && dy != 0 ? 1.414214f : 1);
                if (_closed[next] == _search || _discovered[next] == _search && distance >= _distance[next] ||
                    !Clear(Position(cell), Position(next), blocked))
                    continue;
                _discovered[next] = _search;
                _distance[next] = distance;
                _previous[next] = cell;
                _front.Enqueue(next, distance + Position(next).DistanceTo(Position(end)) / Spacing);
            }
        }
        return [];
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

    public bool Clear(Point a, Point b, RouteObstacles? blocked = null)
    {
        if (blocked?.CrossesBuilding(a, b) == true)
            return false;
        int steps = (int)MathF.Ceiling(a.DistanceTo(b) / (blocked?.HasRamparts == true ? .30f : 1.1f));
        bool leaving = blocked?.Blocks(a) == true;
        for (int i = 1; i <= steps; i++)
        {
            var point = Point.Lerp(a, b, (float)i / steps);
            bool barred = (i == steps || blocked?.HasRamparts == true) && blocked?.Blocks(point) == true;
            if (!_terrain.Walkable(point) || barred && (!leaving || a.DistanceTo(point) > 6.2f || i == steps))
                return false;
            leaving &= barred;
        }
        return true;
    }
}
