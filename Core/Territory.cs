namespace Sovereign.Core;

public sealed class Territory(Simulation simulation)
{
    public int Resolution { get; } = 1 + (int)MathF.Round(simulation.Terrain.Half * 80 / WorldSettings.Standard.HalfExtent);
    private float Spacing => simulation.Terrain.Half * 2 / (Resolution - 1);
    private float Half => simulation.Terrain.Half;
    private const float Threshold = 0.34f;
    private readonly List<float[]> _scores = [];
    private readonly List<float> _influence = [];
    public int Revision { get; private set; }

    public Point Position(int x, int y) => new(x * Spacing - Half, y * Spacing - Half);

    public void Update()
    {
        while (_scores.Count < simulation.State.Nations.Count) _scores.Add(new float[Resolution * Resolution]);
        foreach (float[] field in _scores)
            Array.Clear(field);
        _influence.Clear();
        foreach (var nation in simulation.State.Nations)
            _influence.Add(simulation.Policy(nation.Id).Factor(NationEffect.Influence) * simulation.SurveyInfluence(nation.Id));

        foreach (var building in simulation.State.Buildings.Values)
            if (building.Complete && building.Health > 0)
                Add(building.Nation, building.Position, simulation.Rules.Buildings[building.Kind].Influence,
                    building.Kind is BuildingKind.TownHall or BuildingKind.CivicOffice ? .91f + (building.Level - 1) * .045f : .91f);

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
        strength *= _influence[nation];
        int x0 = Math.Clamp((int)MathF.Floor((p.X - radius + Half) / Spacing), 0, Resolution - 1);
        int x1 = Math.Clamp((int)MathF.Ceiling((p.X + radius + Half) / Spacing), 0, Resolution - 1);
        int y0 = Math.Clamp((int)MathF.Floor((p.Y - radius + Half) / Spacing), 0, Resolution - 1);
        int y1 = Math.Clamp((int)MathF.Ceiling((p.Y + radius + Half) / Spacing), 0, Resolution - 1);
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
        for (int i = 0; i < _scores.Count; i++)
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
        for (int i = 0; i < _scores.Count; i++)
            if (i != nation)
                other = Math.Max(other, Sample(i, p));
        float score = Sample(nation, p) - other;
        return score <= 0 ? score : Math.Min(score, simulation.Terrain.Height(p) * 0.22f);
    }

    // The map requests every nation's margin at one point. Sample each influence
    // field once and keep both leaders, including equal scores at a shared border.
    public void SignedMargins(Point p, Span<float> margins)
    {
        margins.Fill(-Threshold);
        int start = SampleCell(p, out float tx, out float ty);
        int leader = -1;
        float best = Threshold, second = Threshold;
        for (int i = 0; i < _scores.Count; i++)
        {
            float value = Sample(i, start, tx, ty);
            margins[i] = value;
            if (value > best) (leader, best, second) = (i, value, best);
            else if (value > second) second = value;
        }
        for (int i = 0; i < _scores.Count; i++)
        {
            float score = margins[i] - (i == leader ? second : best);
            margins[i] = score <= 0 ? score : Math.Min(score, simulation.Terrain.Height(p) * .22f);
        }
    }

    private int SampleCell(Point p, out float tx, out float ty)
    {
        float x = Math.Clamp((p.X + Half) / Spacing, 0, Resolution - 1.001f);
        float y = Math.Clamp((p.Y + Half) / Spacing, 0, Resolution - 1.001f);
        int ix = (int)x, iy = (int)y;
        tx = x - ix;
        ty = y - iy;
        return iy * Resolution + ix;
    }

    private float Sample(int nation, Point p)
    {
        int start = SampleCell(p, out float tx, out float ty);
        return Sample(nation, start, tx, ty);
    }

    private float Sample(int nation, int start, float tx, float ty)
    {
        var field = _scores[nation];
        float top = field[start] * (1 - tx) + field[start + 1] * tx;
        float bottom = field[start + Resolution] * (1 - tx) + field[start + Resolution + 1] * tx;
        return top * (1 - ty) + bottom * ty;
    }
}
