namespace Sovereign.Core;

public sealed class Territory(Simulation simulation)
{
    public const int Resolution = 81;
    public const float Spacing = Terrain.Half * 2 / (Resolution - 1);
    public const int NationCount = 3;
    private const float Threshold = 0.34f;
    private readonly float[][] _scores = Enumerable.Range(0, NationCount)
        .Select(_ => new float[Resolution * Resolution]).ToArray();
    public int Revision { get; private set; }

    public static Point Position(int x, int y) => new(x * Spacing - Terrain.Half, y * Spacing - Terrain.Half);

    public void Update()
    {
        foreach (float[] field in _scores)
            Array.Clear(field);

        foreach (var building in simulation.State.Buildings.Values)
            if (building.Complete && building.Health > 0)
                Add(building.Nation, building.Position, simulation.Rules.Buildings[building.Kind].Influence, 0.91f);

        foreach (var citizen in simulation.State.Citizens.Values)
            if (citizen.Health > 0)
            {
                if (citizen.Unit is UnitKind unit)
                    Add(citizen.Nation, citizen.Position, simulation.Rules.Units[unit].Influence, 0.23f);
                else if (simulation.State.Buildings.TryGetValue(citizen.Home, out var home))
                    Add(citizen.Nation, home.Position, 17, 0.019f);
            }
        Revision++;
    }

    private void Add(int nation, Point p, float radius, float strength)
    {
        strength *= simulation.Policy(nation).Factor(NationEffect.Influence);
        int x0 = Math.Clamp((int)MathF.Floor((p.X - radius + Terrain.Half) / Spacing), 0, Resolution - 1);
        int x1 = Math.Clamp((int)MathF.Ceiling((p.X + radius + Terrain.Half) / Spacing), 0, Resolution - 1);
        int y0 = Math.Clamp((int)MathF.Floor((p.Y - radius + Terrain.Half) / Spacing), 0, Resolution - 1);
        int y1 = Math.Clamp((int)MathF.Ceiling((p.Y + radius + Terrain.Half) / Spacing), 0, Resolution - 1);
        for (int y = y0; y <= y1; y++)
        for (int x = x0; x <= x1; x++)
        {
            float f = 1 - Position(x, y).DistanceTo(p) / radius;
            if (f > 0)
                _scores[nation][y * Resolution + x] += f * f * (3 - 2 * f) * strength;
        }
    }

    public int OwnerAt(Point p)
    {
        int owner = -1;
        float top = Threshold;
        for (int i = 0; i < NationCount; i++)
        {
            float score = Sample(i, p);
            if (score > top)
                (owner, top) = (i, score);
        }
        return owner >= 0 && simulation.Terrain.Height(p) >= 0 ? owner : -1;
    }

    public float Signed(int nation, Point p)
    {
        float other = Threshold;
        for (int i = 0; i < NationCount; i++)
            if (i != nation)
                other = Math.Max(other, Sample(i, p));
        float score = Sample(nation, p) - other;
        return score <= 0 ? score : Math.Min(score, simulation.Terrain.Height(p) * 0.22f);
    }

    private float Sample(int nation, Point p)
    {
        float x = Math.Clamp((p.X + Terrain.Half) / Spacing, 0, Resolution - 1.001f);
        float y = Math.Clamp((p.Y + Terrain.Half) / Spacing, 0, Resolution - 1.001f);
        int ix = (int)x, iy = (int)y;
        float tx = x - ix, ty = y - iy;
        var field = _scores[nation];
        int start = iy * Resolution + ix;
        float top = field[start] * (1 - tx) + field[start + 1] * tx;
        float bottom = field[start + Resolution] * (1 - tx) + field[start + Resolution + 1] * tx;
        return top * (1 - ty) + bottom * ty;
    }
}
