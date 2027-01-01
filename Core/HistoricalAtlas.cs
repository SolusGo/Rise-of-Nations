using System.Collections.Immutable;

namespace Sovereign.Core;

public sealed record NationAtDate(int Id, string Name, string Color, string Accent, FlagStyle Style, string? ImportedFlag);
public sealed record TownAtDate(int Id, int Nation, string Name, Point Position, SettlementTier Tier, int Residents, ImmutableArray<int> KnownBy);
public sealed record NationStatistics(int Nation, int Population, float Territory, int Workforce, float Wealth, float FoodCoverage,
    int Military, int DeathsInInterval, float Manufactured, int Technologies, Government Government)
{
    public LivingStatistics? Living { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public float? IronUnitPrice { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public int? ExileHost { get; init; }
}

public sealed record LivingStatistics(float GoodsPerPerson, float FoodDays, float Wellbeing, float IronTraded, int ReadyForces,
    int ActivePartners, float Overall);

public sealed class AtlasFrame
{
    // Legacy frames use the original three-byte run layout, format zero.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int MapFormat { get; set; }
    public long Tick { get; set; }
    public int Day { get; set; }
    public int Resolution { get; set; }
    public float HalfExtent { get; set; }
    public byte[] Borders { get; set; } = [];
    public SortedDictionary<int, byte[]> KnownBorders { get; set; } = [];
    public NationAtDate[] Nations { get; set; } = [];
    public TownAtDate[] Settlements { get; set; } = [];
    public NationStatistics[] Statistics { get; set; } = [];

    public byte[] Decode(int viewer)
    {
        if (MapFormat != 0)
            throw new InvalidDataException($"Historical map format {MapFormat} is unsupported. Open this date in a compatible build.");
        byte[] encoded = viewer < 0 || KnownBorders.Count == 0 ? Borders :
            KnownBorders.GetValueOrDefault(viewer) ?? throw new InvalidDataException("The viewer has no record for this date.");
        if (Resolution is < 1 or > 512 || encoded.Length % 3 != 0)
            throw new InvalidDataException("The historical map is damaged.");
        var decoded = new byte[Resolution * Resolution];
        int cursor = 0;
        for (int i = 0; i < encoded.Length; i += 3)
        {
            int count = encoded[i + 1] | encoded[i + 2] << 8;
            if (count < 1 || cursor + count > decoded.Length)
                throw new InvalidDataException("A historical border run extends beyond the map.");
            decoded.AsSpan(cursor, count).Fill(encoded[i]);
            cursor += count;
        }
        if (cursor != decoded.Length) throw new InvalidDataException("The historical map is incomplete.");
        return decoded;
    }

    internal static byte[] Encode(ReadOnlySpan<byte> field)
    {
        var encoded = new List<byte>();
        for (int i = 0; i < field.Length;)
        {
            int start = i++;
            while (i < field.Length && field[i] == field[start] && i - start < ushort.MaxValue) i++;
            int count = i - start;
            encoded.Add(field[start]);
            encoded.Add((byte)count);
            encoded.Add((byte)(count >> 8));
        }
        return encoded.ToArray();
    }
}

public sealed partial class Simulation
{
    public const int AtlasIntervalDays = 10;

    public IEnumerable<HistoricalEvent> KnownHistory(int viewer) => State.History.Where(entry =>
        viewer < 0 || entry.Nation == viewer || entry.Witnesses?.Contains(viewer) == true);

    private void ArchiveAtlas()
    {
        foreach (var step in ArchiveAtlasSteps()) { }
    }

    // The frame is private until the last viewer and nation are finished.
    // A large map can now return to input between rows and map encodes.
    private IEnumerable<byte> ArchiveAtlasSteps()
    {
        if (State.Atlas.LastOrDefault()?.Day == Day) yield break;
        int resolution = Math.Clamp((int)MathF.Round(Terrain.Half * 82 / 190), 62, 138);
        var frame = new AtlasFrame { Day = Day, Tick = Tick, Resolution = resolution, HalfExtent = Terrain.Half };
        float step = Terrain.Half * 2 / resolution;
        var field = new byte[resolution * resolution];
        var landCounts = new int[State.Nations.Count];
        byte[][] observed = HasReconnaissance ? new byte[State.Nations.Count][] : [];
        var previous = State.Atlas.LastOrDefault();
        if (HasReconnaissance)
            foreach (var nation in State.Nations)
            {
                if (SliceDue) yield return 0;
                if (previous?.Resolution == resolution && previous.KnownBorders.ContainsKey(nation.Id))
                    observed[nation.Id] = previous.Decode(nation.Id);
                else
                {
                    observed[nation.Id] = new byte[field.Length];
                    Array.Fill(observed[nation.Id], byte.MaxValue);
                }
            }
        for (int y = 0; y < resolution; y++)
        for (int x = 0; x < resolution; x++)
        {
            if (x == 0 && SliceDue) yield return 0;
            var position = new Point((x + .5f) * step - Terrain.Half, (y + .5f) * step - Terrain.Half);
            int owner = Borders.OwnerAt(position);
            int index = y * resolution + x;
            field[index] = (byte)(owner + 1);
            if (owner >= 0 && Terrain.Walkable(position)) landCounts[owner]++;
            // Each viewer has its own historical map. The conversion from
            // atlas coordinates to a survey cell is the same for all of them.
            if (_recon is null) continue;
            int cell = _recon.Cell(position);
            if (cell < 0) continue;
            for (int viewer = 0; viewer < observed.Length; viewer++)
                if (_recon.Visible(viewer, cell)) observed[viewer][index] = field[index];
        }
        frame.Borders = AtlasFrame.Encode(field);
        for (int viewer = 0; viewer < observed.Length; viewer++)
        {
            if (SliceDue) yield return 0;
            frame.KnownBorders[viewer] = AtlasFrame.Encode(observed[viewer]);
        }
        frame.Nations = State.Nations.Select(n =>
        {
            var profile = n.Profile!;
            string? key = null;
            if (profile.FlagPng is { Length: > 0 } bytes)
            {
                key = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes));
                State.AtlasFlags.TryAdd(key, bytes);
            }
            // The atlas needs only the visible secondary colour of each flag.
            string accent = key is null ? profile.Accent : profile.FlagBackground ?? profile.Accent;
            return new NationAtDate(n.Id, n.Name, profile.Color, accent, profile.FlagStyle, key);
        }).ToArray();
        frame.Settlements = State.Settlements.Values.Where(s => s.AbandonedDay is null)
            .Select(s => new TownAtDate(s.Id, s.Nation, s.Name, s.Center, s.Tier, s.Residents,
                State.Nations.Where(n => n.Id == s.Nation || VisibilityAt(n.Id, s.Center) == Sight.Visible).Select(n => n.Id).ToImmutableArray()))
            .ToArray();
        long previousTick = State.Atlas.LastOrDefault()?.Tick ?? -1;
        var deaths = new int[State.Nations.Count];
        for (int i = State.History.Count - 1; i >= 0 && State.History[i].Tick > previousTick; i--)
        {
            var entry = State.History[i];
            if (entry.Kind == HistoricalEventKind.Death) deaths[entry.Nation]++;
        }
        var residents = MovementRoster().Where(c => c.Health > 0).ToLookup(c => c.Nation);
        frame.Statistics = new NationStatistics[State.Nations.Count];
        int next = 0;
        foreach (var n in State.Nations)
        {
            if (SliceDue) yield return 0;
            var people = residents[n.Id].ToArray();
            frame.Statistics[next++] = new NationStatistics(n.Id, people.Length, landCounts[n.Id] * step * step,
                people.Count(c => c.Workplace != 0 || c.WorkOrder is WorkerOrder.Gather or WorkerOrder.Freight),
                n.Amount(Resource.Gold) + people.Sum(c => c.Wealth), n.MealCoverage, people.Count(c => c.Unit is not null),
                deaths[n.Id], n.Production.Skip((int)Resource.Fuel).Sum(), n.Research.Completed.Count, n.Profile!.Government)
            {
                Living = MeasureLivingStatistics(n, people),
                IronUnitPrice = IronUnitPrice(n.Id), ExileHost = n.Exile?.Host
            };
        }
        State.Atlas.Add(frame);
    }

    public float? IronUnitPrice(int nation)
    {
        float iron = 0, paid = 0;
        foreach (var treaty in State.Treaties.Values)
        {
            if (treaty.Kind != TreatyKind.IronSupply || treaty.IronDelivered <= 0 ||
                treaty.Proposer != nation && treaty.Receiver != nation) continue;
            iron += treaty.IronDelivered;
            paid += treaty.IronDelivered / SupplyCargo(treaty).Quantity * treaty.NetPrice;
        }
        return iron > 0 ? paid / iron : null;
    }

    private LivingStatistics MeasureLivingStatistics(Nation nation, Citizen[] people)
    {
        if (people.Length == 0) return new LivingStatistics(0, 0, 0, 0, 0, 0, 0);
        int id = nation.Id;
        var agreements = State.Treaties.Values.Where(treaty => treaty.Proposer == id || treaty.Receiver == id).ToArray();
        int partners = agreements.Where(treaty => treaty.Ended is null && Day < treaty.Expires && treaty.Kind != TreatyKind.WhitePeace)
            .Select(treaty => treaty.Proposer == id ? treaty.Receiver : treaty.Proposer).Distinct().Count();
        float ore = agreements.Where(treaty => treaty.Kind == TreatyKind.IronSupply).Sum(treaty => treaty.IronDelivered);
        float goods = (nation.Production.Sum() - nation.Production[(int)Resource.Gold]) / people.Length;
        float food = FoodDays(id, people.Length);
        float wellbeing = people.Average(person => person.Happiness);
        int ready = people.Count(person => person.Unit is UnitKind unit && unit != UnitKind.FlagBearer &&
            person.Embarked == 0 && person.Health >= .65f * Rules.Units[unit].Health &&
            person.Fatigue < 65 && person.Happiness >= 45 && (UsesFieldRations(person) ? person.Rations >= Rules.Meal : food >= 2));
        float overall = wellbeing * .25f + 20 * Math.Clamp(food / 10, 0, 1) + 15 * Math.Clamp(goods / 3, 0, 1) +
            15 * Math.Clamp(ready * 4f / people.Length, 0, 1) + 15f * nation.Research.Completed.Count / Math.Max(1, Rules.Technologies.Count) +
            10 * Math.Clamp(partners / 5f, 0, 1);
        return new LivingStatistics(goods, food, wellbeing, ore, ready, partners, overall);
    }
}
