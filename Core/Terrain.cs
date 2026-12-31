using System.Numerics;

namespace Sovereign.Core;

public enum DepositKind { Forest, Stone, Iron, Forage }
public readonly record struct Deposit(DepositKind Kind, Point Position, float Radius);

public sealed partial class Terrain
{
    // Optional terrain fixture supplied only by the simulation test assembly.
    partial void ShapeScenario(Point point, ref float height);
    public float Half { get; }
    public const float Sea = 0;
    private readonly int _seed;
    private readonly float _coastPhase;
    private readonly Point[] _lakes;
    private readonly Geography _geography;
    private readonly bool _expandedRealms;
    private readonly (Point Centre, float Radius)[] _outerIslands;
    private readonly SpatialIndex<Point> _towns = new(44, 11);
    private readonly WalkabilitySample[] _walkability = new WalkabilitySample[1 << 15];
    private readonly record struct WalkabilitySample(int X, int Y, byte Result, float Slope);
    private readonly float[] _noiseGrid;
    private readonly int _noiseOrigin, _noiseWidth;
    public Point[] Capitals { get; }
    public List<Deposit> Deposits { get; } = [];

    public Terrain(int seed, WorldSettings? settings = null)
    {
        settings ??= WorldSettings.Standard;
        if (settings.Problem is string problem) throw new ArgumentException(problem, nameof(settings));
        Half = settings.HalfExtent;
        _seed = seed;
        // Every terrain octave uses the same seeded integer lattice. The
        // finest height octave is 12 m. Keep its corners, not sampled or
        // rounded heights, so interpolation remains identical at every point.
        _noiseOrigin = (int)MathF.Ceiling(Half / 12) + 2;
        _noiseWidth = 2 * _noiseOrigin + 1;
        _noiseGrid = new float[_noiseWidth * _noiseWidth];
        for (int y = 0; y < _noiseWidth; y++)
        for (int x = 0; x < _noiseWidth; x++)
            _noiseGrid[y * _noiseWidth + x] = Hash(x - _noiseOrigin, y - _noiseOrigin);
        _coastPhase = Noise(new Point(7, 12), 1) * 6;
        _geography = settings.Geography;
        float turn = Noise(new Point(9, 14), 1) * MathF.Tau;
        _outerIslands = _geography == Geography.Archipelago ? Enumerable.Range(0, 5).Select(i =>
            (Point.Polar(turn + .31f + MathF.Tau * i / 5, Half * .91f), Half * (.105f + i % 3 * .008f))).ToArray() : [];
        bool original = settings.StandardGeometry;
        float scale = Half / 190;
        var seats = new (Point Position, float Bearing)[settings.Nations];
        int inner = seats.Length > 8 ? seats.Length / 3 : 0;
        // Keep a shipping channel between all home islands, including at
        // the maximum seat count. Eight standard starts need a central seat.
        bool realms = _geography == Geography.IslandRealms;
        _expandedRealms = realms && settings.ExpandedMap;
        if (realms) inner = seats.Length > 12 ? seats.Length / 3 :
            settings.Size == MapSize.Standard && seats.Length == 8 ? 1 : 0;
        for (int i = 0; i < seats.Length; i++)
        {
            bool outer = i >= inner;
            float angle = i < inner ? turn + (i + .5f) * MathF.Tau / inner :
                turn + (i - inner) * MathF.Tau / (seats.Length - inner);
            float radius = original ? 96 : _geography == Geography.Archipelago ? Half * (outer ? .47f : .22f) :
                outer ? Half * (inner > 0 ? .65f : .52f) : Half * .28f;
            if (realms)
            {
                float reference = settings.OriginalHalfExtent;
                radius = seats.Length == 1 || !outer && inner == 1 ? 0 :
                    !outer ? 145 : inner > 1 ? reference - 80 :
                    Math.Clamp((seats.Length - inner) * 21.25f, reference * .52f, reference - 58);
                if (_expandedRealms) radius *= Half / reference;
            }
            seats[i] = (Point.Polar(angle, radius), angle);
        }
        Capitals = seats.Select(s => s.Position).ToArray();
        float reach = _expandedRealms ? 80 : 58;
        var extent = new Point(reach, reach);
        foreach (var capital in Capitals) _towns.Cover(capital - extent, capital + extent, capital);
        _lakes = realms ? [] : [Point.Polar(turn + 0.9f, 111 * scale), Point.Polar(turn + 3.0f, 122 * scale)];

        for (int i = 0; i < Capitals.Length; i++)
        {
            float angle = seats[i].Bearing;
            var town = Capitals[i];
            Deposits.Add(new(DepositKind.Forest, town + Point.Polar(angle - 0.80f, 24), 13));
            Deposits.Add(new(DepositKind.Stone, town + Point.Polar(angle + 1.15f, 30), 10));
            Deposits.Add(new(DepositKind.Iron, town + Point.Polar(angle + 2.48f, 39), 9));
        }

        var random = new Random(seed);
        int limit = (int)(162 * scale);
        for (int i = 0; i < (int)(125 * scale * scale); i++)
        {
            var p = new Point(random.Next(-limit, limit + 1), random.Next(-limit, limit + 1));
            if (!Walkable(p) || Capitals.Any(c => c.DistanceTo(p) < 46) ||
                Deposits.Any(d => d.Position.DistanceTo(p) < 19))
                continue;
            var kind = random.Next(5) switch { 0 => DepositKind.Iron, 1 => DepositKind.Stone, _ => DepositKind.Forest };
            Deposits.Add(new(kind, p, random.Next(6, 13)));
        }
        foreach (var (centre, radius) in _outerIslands)
        {
            Deposits.Add(new(DepositKind.Forest, centre + new Point(radius * .28f, 0), radius * .30f));
            Deposits.Add(new(DepositKind.Stone, centre + new Point(-radius * .28f, 0), radius * .18f));
            Deposits.Add(new(DepositKind.Forage, centre + new Point(0, radius * .28f), radius * .21f));
        }
        for (int i = 0; i < Capitals.Length; i++)
            Deposits.Add(new(DepositKind.Forage, Capitals[i] + Point.Polar(seats[i].Bearing + 2.95f, 21), 6));
    }

    public IEnumerable<Point> OffshoreIslandCentres => _outerIslands.Select(island => island.Centre);

    public float Height(Point p)
    {
        float gentle = 3.8f + Noise(p, 40) * 4 + Noise(p, 12) * 1.8f;
        float hills = MathF.Pow(Noise(p, 30), 3) * 16;
        float ridge = MathF.Max(0, 1 - p.DistanceTo(new Point(-9, 1)) / 63);
        float height = gentle + hills;
        if (ridge != 0) height += ridge * (12 + 25 * Noise(p, 15));
        float land;
        if (_geography == Geography.IslandRealms)
        {
            land = -28;
            float coast = 49 + (Noise(p, 18) - .5f) * 10;
            foreach (Point capital in _towns.At(p))
            {
                var offset = p - capital;
                // Extend three headlands while leaving sheltered bays within
                // the existing home settlement's dock construction range.
                float radius = _expandedRealms
                    ? coast + 14 + 10 * MathF.Cos(3 * MathF.Atan2(offset.Y, offset.X) + _coastPhase)
                    : coast;
                land = Math.Max(land, radius - offset.Length);
            }
        }
        else if (_geography == Geography.Continent)
        {
            var stretched = new Point(p.X * .95f, p.Y * 1.13f);
            land = Half * .94f - stretched.Length + (Noise(p, 32) - .5f) * 23;
        }
        else if (_geography == Geography.Archipelago)
        {
            land = Half * .65f - p.Length + (Noise(p, 33) - .5f) * 14;
            float shore = (Noise(p, 20) - .5f) * 5;
            foreach (var (centre, radius) in _outerIslands)
                land = Math.Max(land, radius - p.DistanceTo(centre) + shore);
        }
        else
        {
            float radius = p.Length;
            // The coast cannot be closer than Half - 27 - 11 - 7.
            // Allow another metre for rounding. Only omit the trig and
            // noise when the coast cannot possibly lower this height.
            land = Half - 46 - radius;
            if (height >= land * .67f)
            {
                float angle = MathF.Atan2(p.Y, p.X);
                float coast = Half - 27 + 11 * MathF.Sin(angle * 5 + _coastPhase) + (Noise(p, 26) - 0.5f) * 14;
                land = coast - radius;
            }
        }
        height = MathF.Min(height, land * 0.67f);
        foreach (var lake in _lakes)
            height = MathF.Min(height, (p.DistanceTo(lake) - 13) * 0.61f);

        var towns = _towns.At(p);
        for (int i = 0; i < towns.Count; i++)
        {
            Point town = towns[i];
            float blend = Smooth(Math.Clamp((56 - town.DistanceTo(p)) / 14, 0, 1));
            height += (gentle - height) * blend;
        }
        ShapeScenario(p, ref height);
        return height;
    }

    public float Slope(Point p)
    {
        float dx = (Height(p + new Point(0.8f, 0)) - Height(p - new Point(0.8f, 0))) / 1.6f;
        float dy = (Height(p + new Point(0, 0.8f)) - Height(p - new Point(0, 0.8f))) / 1.6f;
        return MathF.Sqrt(dx * dx + dy * dy);
    }

    private ref WalkabilitySample GroundSample(int x, int y)
    {
        uint key = unchecked((uint)x * 0x9E3779B1u + BitOperations.RotateLeft((uint)y * 0x85EBCA77u, 11));
        return ref _walkability[(key ^ key >> 16) & (uint)(_walkability.Length - 1)];
    }

    // A step outside a capital already had its slope checked before the
    // traveller moved. Reuse that exact value only at the accepted endpoint.
    internal float SlopeAfterStep(Point p, int x, int y)
    {
        ref var sample = ref GroundSample(x, y);
        return sample.Result == 1 && sample.X == x && sample.Y == y ? sample.Slope : Slope(p);
    }

    // The shared path cache can evict this sample before the soldier's
    // next turn. Preserve the exact tested slope, never a rounded neighbour.
    internal void RememberStep(Point point,ref StepHints hint)
    {
        int x=BitConverter.SingleToInt32Bits(point.X), y=BitConverter.SingleToInt32Bits(point.Y);
        ref var sample=ref GroundSample(x,y);
        if(sample.Result!=1 || sample.X!=x || sample.Y!=y)return;
        hint.SlopeSource=this;
        hint.SlopeX=x;
        hint.SlopeY=y;
        hint.Slope=sample.Slope;
    }

    public bool Walkable(Point p)
    {
        if (!(MathF.Abs(p.X) < Half - 1 && MathF.Abs(p.Y) < Half - 1)) return false;
        // Height fully blends to gentle within 42 m, including both 0.8 m
        // slope samples for points inside 41 m. Gentle is at least 3.8 m.
        // Smooth's maximum derivative is 1.5, so each axis is bounded by
        // 1.5 * (4/40 + 1.8/12) = .375 and total slope stays below .54.
        var towns = _towns.At(p);
        for (int i = 0; i < towns.Count; i++)
            if ((towns[i] - p).LengthSquared <= 41 * 41) return true;
        // Many routes revisit the exact same grid and entrance coordinates. Use the full float bits as the cache key.
        int x = BitConverter.SingleToInt32Bits(p.X), y = BitConverter.SingleToInt32Bits(p.Y);
        ref var sample = ref GroundSample(x, y);
        if (sample.Result != 0 && sample.X == x && sample.Y == y) return sample.Result == 1;
        float slope = Height(p) > 0.36f ? Slope(p) : float.PositiveInfinity;
        bool walkable = slope < 1.2f;
        sample = new WalkabilitySample(x, y, walkable ? (byte)1 : (byte)2, slope);
        return walkable;
    }

    public float Fertility(Point p)
    {
        var towns = _towns.At(p);
        float village = 0;
        for (int i = 0; i < towns.Count; i++)
            village = Math.Max(village, Math.Clamp(1 - towns[i].DistanceTo(p) / 58, 0, 1));
        return Math.Clamp(0.16f + Noise(p, 18) * 0.63f + village * 0.37f - Slope(p) * 0.46f, 0, 1);
    }

    public bool NearDeposit(Point p, DepositKind kind, float reach = 5) =>
        Deposits.Any(d => d.Kind == kind && d.Position.DistanceTo(p) <= d.Radius + reach);

    public float Noise(Point p, float size)
    {
        float x = p.X / size, y = p.Y / size;
        int ix = (int)MathF.Floor(x), iy = (int)MathF.Floor(y);
        float sx = Smooth(x - ix), sy = Smooth(y - iy);
        int col = ix + _noiseOrigin, row = iy + _noiseOrigin;
        if ((uint)col < _noiseWidth - 1 && (uint)row < _noiseWidth - 1)
        {
            int i = row * _noiseWidth + col;
            float upper = _noiseGrid[i] * (1 - sx) + _noiseGrid[i + 1] * sx;
            i += _noiseWidth;
            float lower = _noiseGrid[i] * (1 - sx) + _noiseGrid[i + 1] * sx;
            return upper * (1 - sy) + lower * sy;
        }
        float top = Hash(ix, iy) * (1 - sx) + Hash(ix + 1, iy) * sx;
        float bottom = Hash(ix, iy + 1) * (1 - sx) + Hash(ix + 1, iy + 1) * sx;
        return top * (1 - sy) + bottom * sy;
    }

    private static float Smooth(float t) => t * t * (3 - 2 * t);

    private float Hash(int x, int y)
    {
        uint h = unchecked((uint)_seed * 73428767u + (uint)x * 912931u + (uint)y * 288667u);
        h = (h ^ (h >> 16)) * 0x7feb352du;
        h = (h ^ (h >> 15)) * 0x846ca68bu;
        return (h ^ (h >> 16)) / (float)uint.MaxValue;
    }
}
