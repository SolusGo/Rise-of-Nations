namespace Sovereign.Core;

public sealed class Territory(Simulation simulation)
{
    public int Resolution { get; } = 1 + (int)MathF.Round(simulation.Terrain.Half * 80 / WorldSettings.Standard.HalfExtent);
    private float Spacing => simulation.Terrain.Half * 2 / (Resolution - 1);
    private float Half => simulation.Terrain.Half;
    private const float Threshold = 0.34f;
    private readonly List<float[]> _scores = [];
    private float[] _axis = [];
    // A point interpolates four neighbours. If none of them received a
    // contribution from a nation, that nation's score is exactly zero.
    private uint[]? _contributors;
    private readonly List<float> _influence = [];
    private readonly Dictionary<(int Nation, int Home), (int First, int End)> _homeRanges = [];
    private readonly List<(int Cell, float Strength)> _homeCells = [];
    public int Revision { get; private set; }

    public Point Position(int x, int y) => new(x * Spacing - Half, y * Spacing - Half);

    public void Update() => Update(reuseHomes: true);

    internal void Update(bool reuseHomes)
    {
        if (_axis.Length == 0)
        {
            _axis = new float[Resolution];
            for (int i = 0; i < Resolution; i++) _axis[i] = i * Spacing - Half;
        }
        if (reuseHomes && simulation.State.Nations.Count <= 32)
        {
            _contributors ??= new uint[Resolution * Resolution];
            Array.Clear(_contributors);
        }
        else _contributors = null;
        _homeRanges.Clear();
        _homeCells.Clear();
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

        // Residents at one address share the same footprint for this update.
        // Replay the exact additions in citizen order, including any intervening
        // soldiers. A multiplied contribution would change floating-point ties.
        foreach (var citizen in simulation.State.Citizens.Values)
            if (citizen.Health > 0 && citizen.Field is not {Captor:>=0})
            {
                if (citizen.Unit is UnitKind unit)
                    Add(citizen.Nation, citizen.Position, simulation.Rules.Units[unit].Influence, 0.23f);
                else if (reuseHomes && _homeRanges.TryGetValue((citizen.Nation, citizen.Home), out var range))
                {
                    var field = _scores[citizen.Nation];
                    for (int i = range.First; i < range.End; i++)
                    {
                        var entry = _homeCells[i];
                        field[entry.Cell] += entry.Strength;
                    }
                }
                else if (simulation.State.Buildings.TryGetValue(citizen.Home, out var home))
                {
                    int first = _homeCells.Count;
                    bool remember = reuseHomes && first < 65536 && _homeRanges.Count < 4096;
                    Add(citizen.Nation, home.Position, 17, 0.019f, remember);
                    if (remember) _homeRanges.Add((citizen.Nation, citizen.Home), (first, _homeCells.Count));
                }
            }
        Revision++;
    }

    private void Add(int nation, Point p, float radius, float strength, bool remember = false)
    {
        strength *= _influence[nation];
        var field = _scores[nation];
        int x0 = Math.Clamp((int)MathF.Floor((p.X - radius + Half) / Spacing), 0, Resolution - 1);
        int x1 = Math.Clamp((int)MathF.Ceiling((p.X + radius + Half) / Spacing), 0, Resolution - 1);
        int y0 = Math.Clamp((int)MathF.Floor((p.Y - radius + Half) / Spacing), 0, Resolution - 1);
        int y1 = Math.Clamp((int)MathF.Ceiling((p.Y + radius + Half) / Spacing), 0, Resolution - 1);
        uint bit = 1u << nation;
        for (int y = y0; y <= y1; y++)
        {
            float dy = _axis[y] - p.Y;
            float dy2 = dy * dy;
            int row = y * Resolution;
            for (int x = x0; x <= x1; x++)
            {
                float dx = _axis[x] - p.X;
                float f = 1 - MathF.Sqrt(dx * dx + dy2) / radius;
                if (!(f > 0)) continue;
                int cell = row + x;
                float value = f * f * (3 - 2 * f) * strength;
                field[cell] += value;
                if (_contributors != null) _contributors[cell] |= bit;
                if (remember) _homeCells.Add((cell, value));
            }
        }
    }

    // Walk low bits first for the original tie-breaking order. Full scans
    // remain available to the reference checks and for worlds above 32 nations.
    private struct Candidates(uint bits, int fullCount)
    {
        private int _next;
        public bool Empty => bits == 0 && fullCount == 0;
        public bool Take(out int index)
        {
            if (bits == 0)
            {
                index = _next++;
                return index < fullCount;
            }
            index = System.Numerics.BitOperations.TrailingZeroCount(bits);
            bits &= bits - 1;
            return true;
        }
    }

    private Candidates Contributors(int start)
    {
        if (_contributors is not { } cells) return new(0, _scores.Count);
        int bottom = start + Resolution;
        return new(cells[start] | cells[start + 1] | cells[bottom] | cells[bottom + 1], 0);
    }

    public int OwnerAt(Point p)
    {
        int owner = -1;
        float top = Threshold;
        int start = SampleCell(p, out float tx, out float ty);
        var remaining = Contributors(start);
        while (remaining.Take(out int i))
        {
            float score = Sample(i, start, tx, ty);
            if (score > top)
                (owner, top) = (i, score);
        }
        return owner >= 0 && simulation.Terrain.Height(p) >= 0 ? owner : -1;
    }

    public float Signed(int nation, Point p)
    {
        float other = Threshold;
        int start = SampleCell(p, out float tx, out float ty);
        var remaining = Contributors(start);
        while (remaining.Take(out int i))
            if (i != nation)
                other = Math.Max(other, Sample(i, start, tx, ty));
        float score = Sample(nation, start, tx, ty) - other;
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
        var remaining = Contributors(start);
        if (remaining.Empty) return;
        margins[.._scores.Count].Clear();
        while (remaining.Take(out int i))
        {
            float value = Sample(i, start, tx, ty);
            margins[i] = value;
            if (value > best) (leader, best, second) = (i, value, best);
            else if (value > second) second = value;
        }
        for (int n = 0; n < _scores.Count; n++)
        {
            float score = margins[n] - (n == leader ? second : best);
            margins[n] = score <= 0 ? score : Math.Min(score, simulation.Terrain.Height(p) * .22f);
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

    private float Sample(int nation, int start, float tx, float ty)
    {
        var field = _scores[nation];
        float top = field[start] * (1 - tx) + field[start + 1] * tx;
        float bottom = field[start + Resolution] * (1 - tx) + field[start + Resolution + 1] * tx;
        return top * (1 - ty) + bottom * ty;
    }
}
