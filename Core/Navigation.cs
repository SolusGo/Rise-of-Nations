namespace Sovereign.Core;

public sealed partial class Navigation
{
    private const int Size = 96;
    private const float Spacing = 2 * Terrain.Half / (Size - 1);
    private readonly Terrain _terrain;
    private readonly bool[] _open = new bool[Size * Size];
    private static readonly (int X, int Y)[] Offsets =
        [(-1, 0), (1, 0), (0, -1), (0, 1), (-1, -1), (-1, 1), (1, -1), (1, 1)];

    public Navigation(Terrain terrain)
    {
        _terrain = terrain;
        for (int i = 0; i < _open.Length; i++)
            _open[i] = terrain.Walkable(Position(i));
    }

    public List<Point> Route(Point from, Point target, Func<Point, bool>? blocked = null)
    {
        if (!_terrain.Walkable(target) || blocked?.Invoke(target) == true)
            return [];
        if (Clear(from, target, blocked))
            return [target];

        int start = Anchor(from, blocked), end = Anchor(target, blocked);
        if (start < 0 || end < 0)
            return [];
        var front = new PriorityQueue<int, float>();
        var previous = new Dictionary<int, int> { [start] = -1 };
        var cost = new Dictionary<int, float> { [start] = 0 };
        var closed = new HashSet<int>();
        front.Enqueue(start, 0);
        while (front.TryDequeue(out int cell, out _))
        {
            if (!closed.Add(cell))
                continue;
            if (cell == end)
            {
                var route = new List<Point> { target };
                for (int at = end; at >= 0; at = previous[at])
                    route.Add(Position(at));
                route.Reverse();
                return route;
            }
            int x = cell % Size, y = cell / Size;
            foreach (var (dx, dy) in Offsets)
            {
                if (!Open(x + dx, y + dy) || !Open(x + dx, y) || !Open(x, y + dy))
                    continue;
                int next = (y + dy) * Size + x + dx;
                if (closed.Contains(next) || !Clear(Position(cell), Position(next), blocked))
                    continue;
                float distance = cost[cell] + (dx != 0 && dy != 0 ? 1.414214f : 1);
                if (cost.TryGetValue(next, out float old) && distance >= old)
                    continue;
                cost[next] = distance;
                previous[next] = cell;
                front.Enqueue(next, distance + Position(next).DistanceTo(Position(end)) / Spacing);
            }
        }
        return [];
    }

    private static Point Position(int i) => new(i % Size * Spacing - Terrain.Half, i / Size * Spacing - Terrain.Half);
    private bool Open(int x, int y) => x >= 0 && y >= 0 && x < Size && y < Size && _open[y * Size + x];

    private int Anchor(Point p, Func<Point, bool>? blocked)
    {
        int x = (int)MathF.Round((p.X + Terrain.Half) / Spacing);
        int y = (int)MathF.Round((p.Y + Terrain.Half) / Spacing);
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

    public bool Clear(Point a, Point b, Func<Point, bool>? blocked = null)
    {
        int steps = (int)MathF.Ceiling(a.DistanceTo(b) / (blocked is null ? 1.6f : .48f));
        bool leaving = blocked?.Invoke(a) == true;
        for (int i = 1; i <= steps; i++)
        {
            var point = Point.Lerp(a, b, (float)i / steps);
            bool barred = blocked?.Invoke(point) == true;
            if (!_terrain.Walkable(point) || barred && (!leaving || a.DistanceTo(point) > 1.55f || i == steps))
                return false;
            leaving &= barred;
        }
        return true;
    }
}
