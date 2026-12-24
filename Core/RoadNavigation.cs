namespace Sovereign.Core;

public sealed partial class Navigation
{
    private const float RampRadius = 6.1f;

    internal List<Point> Route(Point from, Point target, RoadNetwork roads, Func<Point, bool>? blocked)
    {
        var normal = Route(from, target, blocked);
        if (roads.Count == 0 || !_terrain.Walkable(from) || !_terrain.Walkable(target) || blocked?.Invoke(target) == true)
            return normal;
        float budget = normal.Count > 0 ? roads.TripCost(from, normal) : float.PositiveInfinity;
        return roads.MightImprove(from, target, budget)
            ? FindFastRoute(from, target, roads, budget, blocked) ?? normal
            : normal;
    }

    private List<Point>? FindFastRoute(Point from, Point target, RoadNetwork roads, float budget, Func<Point, bool>? blocked)
    {
        const int terrainNodes = Size * Size;
        int start = terrainNodes + roads.Count;
        int finish = start + 1;
        float threshold = budget - 0.12f;
        Point At(int id) => id == start ? from : id == finish ? target : id < terrainNodes
            ? Position(id) : roads.Position(id - terrainNodes);

        var open = new PriorityQueue<int, (float Estimate, int Node)>();
        var scores = new Dictionary<int, float> { [start] = 0 };
        var parent = new Dictionary<int, int>();
        open.Enqueue(start, (from.DistanceTo(target) / roads.Speed, start));
        while (open.TryDequeue(out int current, out var best))
        {
            if (best.Estimate >= threshold)
                break;
            Point point = At(current);
            float walked = scores[current];
            if (best.Estimate > walked + point.DistanceTo(target) / roads.Speed + 0.0001f)
                continue;
            if (current == finish)
            {
                var path = new List<Point>();
                for (int next = current; next != start; next = parent[next])
                    path.Add(At(next));
                path.Reverse();
                return path;
            }

            if (point.DistanceTo(target) <= RampRadius)
                Offer(finish, false);
            if (current < terrainNodes)
            {
                int x = current % Size, y = current / Size;
                foreach (var (dx, dy) in Offsets)
                    if (Open(x + dx, y + dy) && Open(x + dx, y) && Open(x, y + dy))
                        Offer((y + dy) * Size + x + dx, false);
            }
            else
            {
                if (current != start)
                    foreach (int next in roads.Links(current - terrainNodes))
                        Offer(terrainNodes + next, true);
                foreach (int next in NearbyTerrain(point, RampRadius))
                    Offer(next, false);
            }
            if (current <= terrainNodes - 1 || current == start)
                foreach (int entry in roads.Near(point, RampRadius))
                    if (roads.Position(entry).DistanceTo(point) <= RampRadius)
                        Offer(terrainNodes + entry, false);

            void Offer(int next, bool pavedLink)
            {
                var at = At(next);
                float remaining = at.DistanceTo(target) / roads.Speed;
                float length = point.DistanceTo(at);
                float lowerBound = walked + length / roads.Speed;
                if (lowerBound + remaining >= threshold ||
                    scores.TryGetValue(next, out float known) && lowerBound >= known ||
                    (!pavedLink || blocked is not null) && !Clear(point, at, blocked))
                    return;
                float cost = pavedLink ? lowerBound : walked + roads.SegmentCost(point, at);
                if (cost + remaining >= threshold || scores.TryGetValue(next, out known) && cost >= known)
                    return;
                scores[next] = cost;
                parent[next] = current;
                open.Enqueue(next, (cost + remaining, next));
            }
        }
        return null;
    }

    private IEnumerable<int> NearbyTerrain(Point p, float radius)
    {
        int minX = (int)MathF.Floor((p.X - radius + Terrain.Half) / Spacing);
        int maxX = (int)MathF.Ceiling((p.X + radius + Terrain.Half) / Spacing);
        int minY = (int)MathF.Floor((p.Y - radius + Terrain.Half) / Spacing);
        int maxY = (int)MathF.Ceiling((p.Y + radius + Terrain.Half) / Spacing);
        for (int y = minY; y <= maxY; y++)
        for (int x = minX; x <= maxX; x++)
            if (Open(x, y) && Position(y * Size + x).DistanceTo(p) <= radius)
                yield return y * Size + x;
    }
}
