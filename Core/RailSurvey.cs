namespace Sovereign.Core;

public sealed partial class Simulation
{
    // A road can climb hills that a loaded locomotive cannot. Search for a
    // pass between the two customs stations, using only surveyed ground.
    private Point[] SurveyPass(int nation, Point start, Point end)
    {
        const float spacing = 3;
        const float limit = 240;
        bool Open(Point p) => (!HasReconnaissance || VisibilityAt(nation, p) != Sight.Unexplored) &&
            Terrain.Walkable(p) && Terrain.Slope(p) <= .39f;
        if (start.DistanceTo(end) > limit || !Open(start) || !Open(end)) return [];
        var obstacles = TravelBarrier(nation);
        bool Clear(Point a, Point b)
        {
            if (!Navigation.Clear(a, b, obstacles)) return false;
            int count = Math.Max(1, (int)MathF.Ceiling(a.DistanceTo(b) / .8f));
            for (int i = 0; i <= count; i++)
                if (!Open(Point.Lerp(a, b, (float)i / count))) return false;
            return true;
        }
        Point Position((int X, int Y) cell) => start + new Point(cell.X * spacing, cell.Y * spacing);
        var frontier = new PriorityQueue<(int, int), (float, int)>();
        var best = new Dictionary<(int, int), float> { [(0, 0)] = 0 };
        var parent = new Dictionary<(int, int), (int, int)>();
        var visited = new HashSet<(int, int)>();
        int serial = 0;
        frontier.Enqueue((0, 0), (0, serial++));
        while (frontier.TryDequeue(out var here, out _))
        {
            if (!visited.Add(here)) continue;
            Point at = Position(here);
            if (at.DistanceTo(end) <= 6 && Clear(at, end))
            {
                List<Point> path = [end];
                while (here != (0, 0))
                {
                    if (at.DistanceTo(path[^1]) > .001f) path.Add(at);
                    here = parent[here];
                    at = Position(here);
                }
                path.Add(start);
                path.Reverse();
                // Remove grid bends only if the full shortcut passes the
                // same terrain, obstacle and exploration tests.
                List<Point> result = [start];
                for (int i = 1; i < path.Count; i++)
                {
                    while (i + 1 < path.Count && Clear(result[^1], path[i + 1])) i++;
                    result.Add(path[i]);
                }
                return result.ToArray();
            }
            for (int y = -1; y <= 1; y++)
            for (int x = -1; x <= 1; x++)
            {
                var next = (here.Item1 + x, here.Item2 + y);
                if (visited.Contains(next)) continue;
                Point position = Position(next);
                float length = best[here] + at.DistanceTo(position);
                float estimate = length + position.DistanceTo(end);
                if (estimate > limit || best.TryGetValue(next, out var prior) && prior <= length ||
                    !Clear(at, position)) continue;
                best[next] = length;
                parent[next] = here;
                frontier.Enqueue(next, (estimate, serial++));
            }
        }
        return [];
    }
}
