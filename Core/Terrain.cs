using System.Numerics;
using System.Runtime.Intrinsics;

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
    private readonly bool _variedRelief;
    private readonly Point _westPeak, _eastPeak;
    // Rise over horizontal run. Existing campaigns retain their old routes.
    public float MaximumGrade => _variedRelief ? .78f : 1.2f;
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

    public Terrain(int seed, WorldSettings? settings = null, bool variedRelief = true)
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
        _variedRelief = variedRelief;
        var axis = Point.Polar(_coastPhase, 23);
        _westPeak = new Point(-6, 2) - axis;
        _eastPeak = new Point(-6, 2) + axis;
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
        if (!variedRelief || realms)
            _lakes = realms ? [] : [Point.Polar(turn + 0.9f, 111 * scale), Point.Polar(turn + 3.0f, 122 * scale)];
        else
        {
            // A pair of overlapping basins gives each lake an inlet. Preserve
            // the sheltered approach to home settlements and offshore islands.
            var water = new List<Point>();
            int count = Math.Clamp((int)(scale * 2), 2, 6);
            for (int i = 0; i < count; i++)
            {
                float angle = turn + .9f + i * MathF.Tau / count + .36f * Hash(74, i);
                float range = _geography == Geography.Archipelago ? .38f : .58f;
                var centre = Point.Polar(angle, Half * (range + .14f * Hash(i, 54)));
                if (Capitals.Any(c => c.DistanceTo(centre) < 62)) continue;
                water.Add(centre);
                water.Add(centre + Point.Polar(angle + 1.3f, 8 + 8 * Hash(17, i)));
            }
            _lakes = water.ToArray();
        }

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
        if (variedRelief)
        {
            // Secondary woodlots on the far side of each town. Scatter
            // smaller stands along fertile valley floors, leaving glades.
            foreach (var seat in seats)
            {
                var point = seat.Position + Point.Polar(seat.Bearing - 2.1f, 32);
                if (Walkable(point) && Deposits.All(d => point.DistanceTo(d.Position) >= d.Radius + 6))
                    Deposits.Add(new(DepositKind.Forest, point, 7));
            }
            for (int i = 0; i < (int)(100 * scale * scale); i++)
            {
                var p = new Point(random.Next(-limit, limit + 1), random.Next(-limit, limit + 1));
                if (Capitals.Any(c => c.DistanceTo(p) < 47) || !Walkable(p) || Fertility(p) < .42f ||
                    Deposits.Any(d => d.Position.DistanceTo(p) < d.Radius + 7)) continue;
                Deposits.Add(new(DepositKind.Forest, p, random.Next(5, 10)));
            }
        }
        for (int i = 0; i < Capitals.Length; i++)
            Deposits.Add(new(DepositKind.Forage, Capitals[i] + Point.Polar(seats[i].Bearing + 2.95f, 21), 6));
    }

    public IEnumerable<Point> OffshoreIslandCentres => _outerIslands.Select(island => island.Centre);

    public float Height(Point p)
    {
        float gentle = 3.8f + Noise(p, 40) * 4 + Noise(p, 12) * 1.8f;
        float hills = MathF.Pow(Noise(p, 30), 3) * 16;
        // Two seeded spurs with a lower saddle between them. Both lie
        // inside the same 73 m envelope used by the slope fast paths.
        float ridge = _variedRelief
            ? MathF.Max(0, 1 - Math.Min(p.DistanceTo(_westPeak), p.DistanceTo(_eastPeak)) / 42)
            : MathF.Max(0, 1 - p.DistanceTo(new Point(-9, 1)) / 63);
        float height = gentle + hills;
        if (ridge != 0) height += ridge * (12 + 25 * Noise(p, 15));
        float land;
        if (_geography == Geography.IslandRealms)
        {
            land = -28;
            float coast = 49 + (Noise(p, 18) - .5f) * 10;
            foreach (Point capital in _towns.CellSpan(p))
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

        var towns = _towns.CellSpan(p);
        for (int i = 0; i < towns.Length; i++)
        {
            Point town = towns[i];
            float blend = Smooth(Math.Clamp((56 - town.DistanceTo(p)) / 14, 0, 1));
            height += (gentle - height) * blend;
        }
        ShapeScenario(p, ref height);
        return height;
    }

    // One slope needs four exact heights. On the interior of a classic
    // island their noise octaves usually share four lattice corners. Keep
    // the scalar operation order, including Pow and the scenario override.
    // Even the highest ridge is <63 m, below the coast cap here. Likewise
    // a lake centre beyond 118 m cannot lower any of the four samples.
    private Vector128<float> SlopeHeights(Point p)
    {
        var x = Vector128.Create(p.X + .8f, p.X - .8f, p.X, p.X);
        var y = Vector128.Create(p.Y, p.Y, p.Y + .8f, p.Y - .8f);
        var gentle = Vector128.Create(3.8f) + SlopeNoise(x, y, 40) * 4 + SlopeNoise(x, y, 12) * 1.8f;
        var h = SlopeNoise(x, y, 30);
        var height = gentle + Vector128.Create(MathF.Pow(h[0], 3), MathF.Pow(h[1], 3),
            MathF.Pow(h[2], 3), MathF.Pow(h[3], 3)) * 16;
        var dx = x + Vector128.Create(9f);
        var dy = y - Vector128.Create(1f);
        var ridge = Vector128.Max(Vector128<float>.Zero, Vector128.Create(1f) -
            Vector128.Sqrt(dx * dx + dy * dy) / Vector128.Create(63f));
        if (!Vector128.EqualsAll(ridge, Vector128<float>.Zero))
            height += ridge * (Vector128.Create(12f) + SlopeNoise(x, y, 15) * 25);
        foreach (var lake in _lakes)
        {
            if ((p - lake).LengthSquared > 118 * 118) continue;
            dx = x - Vector128.Create(lake.X);
            dy = y - Vector128.Create(lake.Y);
            height = Vector128.Min(height, (Vector128.Sqrt(dx * dx + dy * dy) - Vector128.Create(13f)) * .61f);
        }
        // The index covers 58 m. Any town affecting a sample within .8 m
        // (nonzero blend inside 56 m) is present at the centre, in order.
        foreach (var town in _towns.CellSpan(p))
        {
            dx = x - Vector128.Create(town.X);
            dy = y - Vector128.Create(town.Y);
            var t = (Vector128.Create(56f) - Vector128.Sqrt(dx * dx + dy * dy)) / Vector128.Create(14f);
            t = Vector128.Min(Vector128.Create(1f), Vector128.Max(Vector128<float>.Zero, t));
            height += (gentle - height) * Smooth4(t);
        }
        return height;
    }

    private static Vector128<float> Smooth4(Vector128<float> t) => t * t * (Vector128.Create(3f) - t * 2);

    private Vector128<float> SlopeNoise(Vector128<float> px, Vector128<float> py, float size)
    {
        var x = px / Vector128.Create(size);
        var y = py / Vector128.Create(size);
        var ix = Vector128.Floor(x);
        var iy = Vector128.Floor(y);
        if (ix[0] != ix[1] || iy[2] != iy[3])
            return Vector128.Create(Noise(new(px[0], py[0]), size), Noise(new(px[1], py[1]), size),
                Noise(new(px[2], py[2]), size), Noise(new(px[3], py[3]), size));
        int i = ((int)iy[0] + _noiseOrigin) * _noiseWidth + (int)ix[0] + _noiseOrigin;
        var sx = Smooth4(x - ix);
        var sy = Smooth4(y - iy);
        var left = Vector128.Create(1f) - sx;
        var upper = _noiseGrid[i] * left + _noiseGrid[i + 1] * sx;
        i += _noiseWidth;
        var lower = _noiseGrid[i] * left + _noiseGrid[i + 1] * sx;
        return upper * (Vector128.Create(1f) - sy) + lower * sy;
    }

    public float Slope(Point p)
    {
        if (Vector128.IsHardwareAccelerated && _geography == Geography.ClassicIsland &&
            Half > 142 && p.LengthSquared < (Half - 142) * (Half - 142) &&
            (!_variedRelief || p.LengthSquared > 76 * 76))
        {
            var h = SlopeHeights(p);
            float east = h[0], west = h[1], north = h[2], south = h[3];
            ShapeScenario(p + new Point(.8f, 0), ref east);
            ShapeScenario(p - new Point(.8f, 0), ref west);
            ShapeScenario(p + new Point(0, .8f), ref north);
            ShapeScenario(p - new Point(0, .8f), ref south);
            float horizontal = (east - west) / 1.6f, vertical = (north - south) / 1.6f;
            return MathF.Sqrt(horizontal * horizontal + vertical * vertical);
        }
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

    // A long detour can retest the same stretch of open ground from
    // thousands of slightly different starting points. Cache a proof for
    // each two-metre square, never a rounded point's walkability.
    private byte[]? _openGround;
    internal bool PassageGround(Point p)
    {
        if (_geography != Geography.ClassicIsland || !(Math.Abs(p.X) < Half - 1 && Math.Abs(p.Y) < Half - 1))
            return Walkable(p);
        int width = (int)Half;
        int x = (int)((p.X + Half) * .5f), y = (int)((p.Y + Half) * .5f);
        _openGround ??= new byte[width * width];
        ref byte result = ref _openGround[y * width + x];
        if (result == 0)
            result = GentleSquare(new Point(x * 2 + 1 - Half, y * 2 + 1 - Half)) ? (byte)1 : (byte)2;
        return result == 1 || Walkable(p);
    }

    private bool GentleSquare(Point centre)
    {
        // Include the four 0.8 m slope samples, interpolation and a
        // rounding margin. Stay clear of the central ridge and map rim.
        const float reach = 2.6f;
        float radius = centre.Length;
        if (radius < 77 || radius > Half - 50) return false;
        var gentle = NoiseGradient(centre, 40) * 4 + NoiseGradient(centre, 12) * 1.8f;
        var gradient = NoiseGradient(centre, 30);
        float h = Math.Min(1.001f, Noise(centre, 30) + 1.82f * (gradient.X + gradient.Y) + .001f);
        float hill = 16 * h * h * h;
        // The height must stay above water. Skip cells where a lake
        // or the coast could lower even one of the sample heights.
        float top = 9.61f + hill;
        if ((Half - 46 - radius - reach) * .67f <= top) return false;
        foreach (var lake in _lakes)
            if ((centre.DistanceTo(lake) - reach - 13) * .61f <= top) return false;

        // Towns multiply only the 16 h^3 term by the remaining hill weight.
        // Every town can reduce the weight and add at most 1.5/14 to
        // either component of its derivative. Keep slack below the walk limit.
        var limit = gentle + gradient * (48 * h * h);
        foreach (var town in Capitals)
        {
            float d = centre.DistanceTo(town);
            if (d + reach < 42) return true;
            if (d < 56 + reach) limit += new Point(.108f, .108f) * hill;
        }
        float safe = MaximumGrade - .05f;
        return limit.LengthSquared < safe * safe;
    }

    // Smoothstep's derivative is at most 1.5. Along each axis the
    // opposite pair of corner differences bounds every interpolant.
    private Point NoiseGradient(Point centre, float size)
    {
        int left = (int)MathF.Floor((centre.X - 1.82f) / size);
        int bottom = (int)MathF.Floor((centre.Y - 1.82f) / size);
        int right = (int)MathF.Floor((centre.X + 1.82f) / size);
        int top = (int)MathF.Floor((centre.Y + 1.82f) / size);
        float dx = 0, dy = 0;
        for (int y = bottom; y <= top; y++)
        for (int x = left; x <= right; x++)
        {
            int i = (y + _noiseOrigin) * _noiseWidth + x + _noiseOrigin;
            float a = _noiseGrid[i], b = _noiseGrid[i + 1];
            float c = _noiseGrid[i + _noiseWidth], d = _noiseGrid[i + _noiseWidth + 1];
            dx = Math.Max(dx, Math.Max(Math.Abs(b - a), Math.Abs(d - c)));
            dy = Math.Max(dy, Math.Max(Math.Abs(c - a), Math.Abs(d - b)));
        }
        return new Point(dx, dy) * (1.501f / size);
    }

    public bool Walkable(Point p)
    {
        if (!(MathF.Abs(p.X) < Half - 1 && MathF.Abs(p.Y) < Half - 1)) return false;
        // Height fully blends to gentle within 42 m, including both 0.8 m
        // slope samples for points inside 41 m. Gentle is at least 3.8 m.
        // Smooth's maximum derivative is 1.5, so each axis is bounded by
        // 1.5 * (4/40 + 1.8/12) = .375 and total slope stays below .54.
        var towns = _towns.CellSpan(p);
        for (int i = 0; i < towns.Length; i++)
            if ((towns[i] - p).LengthSquared <= 41 * 41) return true;
        // Many routes revisit the exact same grid and entrance coordinates. Use the full float bits as the cache key.
        int x = BitConverter.SingleToInt32Bits(p.X), y = BitConverter.SingleToInt32Bits(p.Y);
        ref var sample = ref GroundSample(x, y);
        if (sample.Result != 0 && sample.X == x && sample.Y == y) return sample.Result == 1;
        float slope = Height(p) > 0.36f ? Slope(p) : float.PositiveInfinity;
        bool walkable = slope < MaximumGrade;
        sample = new WalkabilitySample(x, y, walkable ? (byte)1 : (byte)2, slope);
        return walkable;
    }

    public float Fertility(Point p)
    {
        var towns = _towns.CellSpan(p);
        float village = 0;
        for (int i = 0; i < towns.Length; i++)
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
