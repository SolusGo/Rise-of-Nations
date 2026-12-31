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

public sealed class SpatialIndex<T>(float bucketSize, int halfCells = 0)
{
    private readonly Dictionary<(int, int), List<T>> _buckets = new();
    private readonly Stack<List<T>> _spareBuckets = new();
    // Hot indexes have a bounded flat centre. Outlying cells and other
    // indexes retain the sparse representation and exactly the same ordering.
    private readonly List<T>?[] _cells = new List<T>?[4 * halfCells * halfCells];
    private readonly List<int> _occupied = [];
    private (int, int) Cell(Point p) => ((int)MathF.Floor(p.X / bucketSize), (int)MathF.Floor(p.Y / bucketSize));
    private int Offset(int x, int y)
    {
        int size = 2 * halfCells;
        int column = x + halfCells, row = y + halfCells;
        return (uint)column < size && (uint)row < size ? row * size + column : -1;
    }

    private List<T>? Entries(int x, int y)
    {
        int index = Offset(x, y);
        return index >= 0 ? _cells[index] : _buckets.GetValueOrDefault((x, y));
    }

    public void Clear()
    {
        foreach (int index in _occupied)
        {
            var bucket = _cells[index]!;
            _cells[index] = null;
            if (_spareBuckets.Count >= 8192) continue;
            bucket.Clear();
            _spareBuckets.Push(bucket);
        }
        _occupied.Clear();
        foreach (var bucket in _buckets.Values)
        {
            if (_spareBuckets.Count >= 2048) break;
            bucket.Clear();
            _spareBuckets.Push(bucket);
        }
        _buckets.Clear();
    }

    public void Add(Point p, T item)
    {
        var cell = Cell(p);
        Add(cell, item);
    }

    private void Add((int, int) cell, T item)
    {
        int index = Offset(cell.Item1, cell.Item2);
        if (index >= 0)
        {
            if (_cells[index] is null)
            {
                _cells[index] = _spareBuckets.Count > 0 ? _spareBuckets.Pop() : [];
                _occupied.Add(index);
            }
            _cells[index]!.Add(item);
            return;
        }
        if (!_buckets.TryGetValue(cell, out var entries))
            _buckets[cell] = entries = _spareBuckets.Count > 0 ? _spareBuckets.Pop() : [];
        entries.Add(item);
    }

    public void Cover(Point min, Point max, T item)
    {
        var (x0, y0) = Cell(min);
        var (x1, y1) = Cell(max);
        for (int y = y0; y <= y1; y++)
        for (int x = x0; x <= x1; x++)
            Add((x, y), item);
    }

    // Valid only until the next insert or rebuild. A point test can
    // check the live bucket without interface dispatch per obstacle.
    internal ReadOnlySpan<T> CellSpan(Point p)
    {
        var (x, y) = Cell(p);
        return System.Runtime.InteropServices.CollectionsMarshal.AsSpan(Entries(x, y));
    }

    internal bool SharedCell(Point a,Point b,out ReadOnlySpan<T> entries)
    {
        var cell=Cell(a);
        if (cell!=Cell(b)) { entries=default; return false; }
        entries=System.Runtime.InteropServices.CollectionsMarshal.AsSpan(Entries(cell.Item1,cell.Item2));
        return true;
    }

    public IReadOnlyList<T> At(Point p)
    {
        var (x, y) = Cell(p);
        return Entries(x, y) is { } entries ? entries : Array.Empty<T>();
    }

    public IEnumerable<T> Over(Point a, Point b)
    {
        var (x0, y0) = Cell(a);
        var (x1, y1) = Cell(b);
        if (x0 > x1) (x0, x1) = (x1, x0);
        if (y0 > y1) (y0, y1) = (y1, y0);
        for (int y = y0; y <= y1; y++)
        for (int x = x0; x <= x1; x++)
            if (Entries(x, y) is { } entries)
                foreach (var entry in entries)
                    yield return entry;
    }

    public IEnumerable<T> Around(Point p, float radius)
    {
        var (x0, y0) = Cell(p - new Point(radius, radius));
        var (x1, y1) = Cell(p + new Point(radius, radius));
        for (int y = y0; y <= y1; y++)
        for (int x = x0; x <= x1; x++)
            if (Entries(x, y) is { } entries)
                foreach (var entry in entries)
                    yield return entry;
    }

    // Combat reads hundreds of neighbours per query in a packed line.
    // Traverse each occupied cell once, in precisely the order of Around.
    // A span is valid only during the synchronous scan of this index.
    internal Cells NearbyCells(Point p, float radius)
    {
        var extent = new Point(radius, radius);
        return new(this, Cell(p - extent), Cell(p + extent));
    }

    internal struct Cells
    {
        private readonly SpatialIndex<T> _index;
        private readonly int _left, _right, _bottom;
        private int _x, _y;
        private List<T>? _entries;
        internal Cells(SpatialIndex<T> index, (int X,int Y) min, (int X,int Y) max)
        {
            _index = index;
            _x = _left = min.X;
            _y = min.Y;
            _right = max.X;
            _bottom = max.Y;
        }
        public readonly Cells GetEnumerator() => this;
        public readonly ReadOnlySpan<T> Current => System.Runtime.InteropServices.CollectionsMarshal.AsSpan(_entries);
        public bool MoveNext()
        {
            while (_y <= _bottom)
            {
                if (_x > _right) { _x = _left; _y++; continue; }
                _entries = _index.Entries(_x++, _y);
                if (_entries is { Count: > 0 }) return true;
            }
            return false;
        }
    }

    public bool AnyOver<TState>(Point a, Point b, TState state, Func<T, TState, bool> matches)
    {
        var (x0, y0) = Cell(a);
        var (x1, y1) = Cell(b);
        if (x0 > x1) (x0, x1) = (x1, x0);
        if (y0 > y1) (y0, y1) = (y1, y0);
        for (int y = y0; y <= y1; y++)
        for (int x = x0; x <= x1; x++)
            if (Entries(x, y) is { } entries)
                for (int i = 0; i < entries.Count; i++)
                    if (matches(entries[i], state)) return true;
        return false;
    }
}
