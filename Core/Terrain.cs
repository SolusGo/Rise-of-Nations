namespace Sovereign.Core;

public enum DepositKind { Forest, Stone, Iron, Forage }
public readonly record struct Deposit(DepositKind Kind, Point Position, float Radius);

public sealed class Terrain
{
    public const float Half = 190;
    public const float Sea = 0;
    private readonly int _seed;
    private readonly Point[] _lakes;
    public Point[] Capitals { get; }
    public List<Deposit> Deposits { get; } = [];

    public Terrain(int seed)
    {
        _seed = seed;
        float turn = Noise(new Point(9, 14), 1) * MathF.Tau;
        Capitals = Enumerable.Range(0, 3)
            .Select(i => Point.Polar(turn + i * MathF.Tau / 3, 96)).ToArray();
        _lakes = [Point.Polar(turn + 0.9f, 111), Point.Polar(turn + 3.0f, 122)];

        for (int i = 0; i < Capitals.Length; i++)
        {
            float angle = turn + i * MathF.Tau / 3;
            var town = Capitals[i];
            Deposits.Add(new(DepositKind.Forest, town + Point.Polar(angle - 0.80f, 24), 13));
            Deposits.Add(new(DepositKind.Stone, town + Point.Polar(angle + 1.15f, 30), 10));
            Deposits.Add(new(DepositKind.Iron, town + Point.Polar(angle + 2.48f, 39), 9));
        }

        var random = new Random(seed);
        for (int i = 0; i < 125; i++)
        {
            var p = new Point(random.Next(-162, 163), random.Next(-162, 163));
            if (!Walkable(p) || Capitals.Any(c => c.DistanceTo(p) < 46) ||
                Deposits.Any(d => d.Position.DistanceTo(p) < 19))
                continue;
            var kind = random.Next(5) switch { 0 => DepositKind.Iron, 1 => DepositKind.Stone, _ => DepositKind.Forest };
            Deposits.Add(new(kind, p, random.Next(6, 13)));
        }
        for (int i = 0; i < Capitals.Length; i++)
            Deposits.Add(new(DepositKind.Forage, Capitals[i] + Point.Polar(turn + i * MathF.Tau / 3 + 2.95f, 21), 6));
    }

    public float Height(Point p)
    {
        float angle = MathF.Atan2(p.Y, p.X);
        float coast = 163 + 11 * MathF.Sin(angle * 5 + Noise(new Point(7, 12), 1) * 6)
            + (Noise(p, 26) - 0.5f) * 14;
        float land = coast - p.Length;
        float gentle = 3.8f + Noise(p, 40) * 4 + Noise(p, 12) * 1.8f;
        float hills = MathF.Pow(Noise(p, 30), 3) * 16;
        float ridge = MathF.Max(0, 1 - p.DistanceTo(new Point(-9, 1)) / 63);
        float height = gentle + hills + ridge * (12 + 25 * Noise(p, 15));
        height = MathF.Min(height, land * 0.67f);
        foreach (var lake in _lakes)
            height = MathF.Min(height, (p.DistanceTo(lake) - 13) * 0.61f);

        foreach (var town in Capitals)
        {
            float blend = Smooth(Math.Clamp((56 - town.DistanceTo(p)) / 14, 0, 1));
            height += (gentle - height) * blend;
        }
        return height;
    }

    public float Slope(Point p)
    {
        float dx = (Height(p + new Point(0.8f, 0)) - Height(p - new Point(0.8f, 0))) / 1.6f;
        float dy = (Height(p + new Point(0, 0.8f)) - Height(p - new Point(0, 0.8f))) / 1.6f;
        return MathF.Sqrt(dx * dx + dy * dy);
    }

    public bool Walkable(Point p) => MathF.Abs(p.X) < Half - 1 && MathF.Abs(p.Y) < Half - 1
        && Height(p) > 0.36f && Slope(p) < 1.2f;

    public float Fertility(Point p)
    {
        float village = Capitals.Max(town => Math.Clamp(1 - town.DistanceTo(p) / 58, 0, 1));
        return Math.Clamp(0.16f + Noise(p, 18) * 0.63f + village * 0.37f - Slope(p) * 0.46f, 0, 1);
    }

    public bool NearDeposit(Point p, DepositKind kind, float reach = 5) =>
        Deposits.Any(d => d.Kind == kind && d.Position.DistanceTo(p) <= d.Radius + reach);

    public float Noise(Point p, float size)
    {
        float x = p.X / size, y = p.Y / size;
        int ix = (int)MathF.Floor(x), iy = (int)MathF.Floor(y);
        float sx = Smooth(x - ix), sy = Smooth(y - iy);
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
