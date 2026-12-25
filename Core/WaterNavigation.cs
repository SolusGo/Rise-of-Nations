namespace Sovereign.Core;

public sealed class WaterNavigation(Terrain terrain)
{
    private const float Segment = 1.1f;
    private const float Grid = 5.5f;
    private static readonly (int X, int Y)[] Directions =
        [(-1, 0), (1, 0), (0, -1), (0, 1), (-1, -1), (-1, 1), (1, -1), (1, 1)];

    public bool Open(Point at) => MathF.Abs(at.X) < terrain.Half - 1 && MathF.Abs(at.Y) < terrain.Half - 1 &&
        terrain.Height(at) < -.75f;

    public bool Clear(Point a, Point b)
    {
        int count = Math.Max(1, (int)MathF.Ceiling(a.DistanceTo(b) / Segment));
        for (int i = 0; i <= count; i++)
            if (!Open(Point.Lerp(a, b, i / (float)count))) return false;
        return true;
    }

    public List<Point> Route(Point from, Point to, Func<Point, Point, bool>? passage = null)
    {
        bool Cross(Point first, Point last) => Clear(first, last) && (passage is null || passage(first, last));
        if (!Open(from) || !Open(to)) return [];
        if (Cross(from, to)) return [to];
        var origin = Anchor(from, passage, false);
        var destination = Anchor(to, passage, true);
        if (origin is null || destination is null) return [];
        var queue = new PriorityQueue<(int X, int Y), (float Total, int X, int Y)>();
        var costs = new Dictionary<(int X, int Y), float> { [origin.Value] = 0 };
        var previous = new Dictionary<(int X, int Y), (int X, int Y)>();
        var tested = new HashSet<(int X, int Y)>();
        queue.Enqueue(origin.Value, (0, origin.Value.X, origin.Value.Y));
        while (queue.TryDequeue(out var current, out _))
        {
            if (!tested.Add(current)) continue;
            if (current == destination)
            {
                var points = new List<Point> { to, Position(current) };
                while (previous.TryGetValue(current, out var parent))
                {
                    points.Add(Position(parent));
                    current = parent;
                }
                points.Reverse();
                var smooth = new List<Point>();
                for (int i = 0; i < points.Count; i++)
                {
                    while (i + 1 < points.Count && Cross(from, points[i + 1])) i++;
                    from = points[i];
                    smooth.Add(from);
                }
                return smooth;
            }
            Point at = Position(current);
            foreach (var (dx, dy) in Directions)
            {
                var next = (X: current.X + dx, Y: current.Y + dy);
                Point p = Position(next);
                if (tested.Contains(next) || !Cross(at, p)) continue;
                float number = costs[current] + at.DistanceTo(p);
                if (costs.TryGetValue(next, out var known) && known <= number) continue;
                costs[next] = number;
                previous[next] = current;
                queue.Enqueue(next, (number + p.DistanceTo(to), next.X, next.Y));
            }
        }
        return [];
    }

    private (int X, int Y)? Anchor(Point p, Func<Point, Point, bool>? passage, bool destination)
    {
        (int X, int Y)? closest = null;
        float best = float.PositiveInfinity;
        int x = (int)MathF.Round(p.X / Grid), y = (int)MathF.Round(p.Y / Grid);
        for (int dy = -2; dy <= 2; dy++)
        for (int dx = -2; dx <= 2; dx++)
        {
            var node = (x + dx, y + dy);
            Point at = Position(node);
            float distance = at.DistanceTo(p);
            if (distance < best && Clear(at, p) && (passage is null ||
                (destination ? passage(at, p) : passage(p, at)))) (best, closest) = (distance, node);
        }
        return closest;
    }

    private static Point Position((int X, int Y) node) => new(node.X * Grid, node.Y * Grid);
}
