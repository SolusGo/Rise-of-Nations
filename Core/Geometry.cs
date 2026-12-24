using System.Text.Json.Serialization;

namespace Sovereign.Core;

public readonly record struct Point(float X, float Y)
{
    [JsonIgnore] public float LengthSquared => X * X + Y * Y;
    [JsonIgnore] public float Length => MathF.Sqrt(LengthSquared);
    public static Point operator +(Point a, Point b) => new(a.X + b.X, a.Y + b.Y);
    public static Point operator -(Point a, Point b) => new(a.X - b.X, a.Y - b.Y);
    public static Point operator *(Point a, float b) => new(a.X * b, a.Y * b);
    public float DistanceTo(Point other) => (this - other).Length;
    public static Point Polar(float angle, float radius) => new(MathF.Cos(angle) * radius, MathF.Sin(angle) * radius);
    public static Point Lerp(Point a, Point b, float t) => a + (b - a) * t;
}

public sealed class SpatialIndex<T>(float bucketSize)
{
    private readonly Dictionary<(int, int), List<T>> _buckets = new();
    private (int, int) Cell(Point p) => ((int)MathF.Floor(p.X / bucketSize), (int)MathF.Floor(p.Y / bucketSize));

    public void Clear() => _buckets.Clear();

    public void Add(Point p, T item)
    {
        var cell = Cell(p);
        if (!_buckets.TryGetValue(cell, out var entries))
            _buckets[cell] = entries = [];
        entries.Add(item);
    }

    public IEnumerable<T> Around(Point p, float radius)
    {
        var (x0, y0) = Cell(p - new Point(radius, radius));
        var (x1, y1) = Cell(p + new Point(radius, radius));
        for (int y = y0; y <= y1; y++)
        for (int x = x0; x <= x1; x++)
            if (_buckets.TryGetValue((x, y), out var entries))
                foreach (var entry in entries)
                    yield return entry;
    }
}
