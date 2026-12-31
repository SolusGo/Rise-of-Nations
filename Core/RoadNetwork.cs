namespace Sovereign.Core;

public readonly record struct EntranceLink(Building Building, Building Road, Point Door);

internal sealed class RoadNetwork
{
    public const float Width = 1.94f;
    private readonly SpatialIndex<int> _nodes;
    private readonly SpatialIndex<(Point A, Point Line, float LengthSquared, float Speed)> _paving;
    private readonly List<Point> _points = [];
    private readonly List<float> _speeds = [];
    private readonly List<List<int>> _links = [];
    private readonly float _worldBound;
    // Repeat the same additions as SegmentCost so the lower bound
    // stays conservative even at a household's exact travel limit.
    private readonly float[] _fastest = new float[129];
    public float Speed { get; }
    public int Count => _points.Count;

    public RoadNetwork(Simulation world)
    {
        _worldBound = world.Terrain.Half * 4;
        int centre = Math.Min(50, (int)Math.Ceiling(world.Terrain.Half / 8));
        _nodes = new(8, centre);
        _paving = new(8, centre);
        var roads = world.State.Buildings.Values.Where(site => site is { Kind: BuildingKind.Road, Complete: true, Health: > 0 })
            .ToDictionary(site => site.Id, site => Add(site.Position, 1 + world.RoadBonus(site)));
        Speed = _speeds.DefaultIfEmpty(1).Max();
        for (int n = 1; n < _fastest.Length; n++) _fastest[n] = _fastest[n - 1] + 1 / Speed;
        foreach (var (id, node) in roads)
        {
            LinkSurface(_points[node], _points[node], _speeds[node]);
            foreach (var neighbor in world.RoadNeighbors(world.State.Buildings[id]))
                if (neighbor.Id > id && roads.TryGetValue(neighbor.Id, out int next) &&
                    world.Navigation.Clear(_points[node], _points[next]))
                    Link(node, next);
        }
        if (roads.Count == 0)
            return;
        foreach (var entrance in world.EntranceLinks())
            if (entrance.Building.Complete && roads.TryGetValue(entrance.Road.Id, out int near))
                Link(near, Add(entrance.Door, _speeds[near]));
    }

    public Point Position(int node) => _points[node];
    public IReadOnlyList<int> Links(int node) => _links[node];
    public IEnumerable<int> Near(Point point, float radius) => _nodes.Around(point, radius);

    public bool MightImprove(Point from, Point to, float budget)
    {
        if (Count == 0 || Speed <= 1 || from.DistanceTo(to) / Speed >= budget - 0.12f)
            return false;
        float span = Math.Min(_worldBound, budget * Speed);
        var half = new Point(span, span);
        return _nodes.AnyOver(from - half, from + half, (Points: _points, From: from, To: to, Span: span),
            static (node, args) => args.Points[node].DistanceTo(args.From) + args.Points[node].DistanceTo(args.To) <= args.Span + Width);
    }

    public float SpeedAt(Point point)
    {
        if (Count == 0 || Speed <= 1)
            return 1;
        float best = 1;
        // Each network is rebuilt on a paving revision. Link speeds are
        // bounded by the fastest node, so no later segment can improve it.
        var nearby = _paving.CellSpan(point);
        int count = nearby.Length;
        for (int i = 0; i < count; i++)
        {
            var (a, line, lengthSquared, speed) = nearby[i];
            if (speed <= best) continue;
            Point offset = point - a;
            float t = lengthSquared <= 0.0001f ? 0 : Math.Clamp((offset.X * line.X + offset.Y * line.Y) / lengthSquared, 0, 1);
            if ((offset - line * t).LengthSquared <= Width * Width * 0.25f)
            {
                best = Math.Max(best, speed);
                if (best == Speed) return best;
            }
        }
        return best;
    }

    private static int Samples(float distance) => Math.Max(1, (int)MathF.Ceiling(distance / 0.75f));

    public float MinimumSegmentCost(Point a, Point b)
    {
        float distance = a.DistanceTo(b);
        int samples = Samples(distance);
        return samples < _fastest.Length ? distance / samples * _fastest[samples] : 0;
    }

    public float SegmentCost(Point a, Point b)
    {
        float distance = a.DistanceTo(b);
        int samples = Samples(distance);
        float sum = 0;
        for (int i = 0; i < samples; i++)
            sum += 1 / SpeedAt(Point.Lerp(a, b, (i + 0.5f) / samples));
        return distance / samples * sum;
    }

    // Paving is immutable for one road revision. Only fixed terrain and
    // network vertices have stable IDs. Direction preserves the original
    // sampling order, and the caller still checks passage on every offer.
    private readonly Dictionary<(int From, int To), float> _fixedCosts = [];
    internal float FixedCost(int from, int to, Point a, Point b)
    {
        if (_fixedCosts.TryGetValue((from, to), out float cost)) return cost;
        cost = SegmentCost(a, b);
        if (_fixedCosts.Count < 32768) _fixedCosts.Add((from, to), cost);
        return cost;
    }

    public float TripCost(Point from, IEnumerable<Point> route)
    {
        float total = 0;
        foreach (var next in route)
        {
            total += SegmentCost(from, next);
            from = next;
        }
        return total;
    }

    private int Add(Point point, float speed)
    {
        int index = _points.Count;
        _points.Add(point);
        _speeds.Add(speed);
        _links.Add([]);
        _nodes.Add(point, index);
        return index;
    }

    private void Link(int left, int right)
    {
        _links[left].Add(right);
        _links[right].Add(left);
        LinkSurface(_points[left], _points[right], Math.Min(_speeds[left], _speeds[right]));
    }

    private void LinkSurface(Point a, Point b, float speed)
    {
        const float pad = Width * .5f + .001f;
        Point line = b - a;
        _paving.Cover(new Point(Math.Min(a.X, b.X) - pad, Math.Min(a.Y, b.Y) - pad),
            new Point(Math.Max(a.X, b.X) + pad, Math.Max(a.Y, b.Y) + pad), (a, line, line.LengthSquared, speed));
    }
}
