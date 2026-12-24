namespace Sovereign.Core;

public sealed record NationAtDate(int Id, string Name, string Color, string Accent, FlagStyle Style, string? ImportedFlag);
public sealed record TownAtDate(int Id, int Nation, string Name, Point Position, SettlementTier Tier, int Residents, int[] KnownBy);

public sealed class AtlasFrame
{
    public long Tick { get; set; }
    public int Day { get; set; }
    public int Resolution { get; set; }
    public float HalfExtent { get; set; }
    public byte[] Borders { get; set; } = [];
    public SortedDictionary<int, byte[]> KnownBorders { get; set; } = [];
    public NationAtDate[] Nations { get; set; } = [];
    public TownAtDate[] Settlements { get; set; } = [];

    public byte[] Decode(int viewer)
    {
        byte[] encoded = KnownBorders.Count == 0 ? Borders :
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
        entry.Nation == viewer || entry.Witnesses?.Contains(viewer) == true);

    private void ArchiveAtlas()
    {
        if (State.Atlas.LastOrDefault()?.Day == Day) return;
        int resolution = Math.Clamp((int)MathF.Round(Terrain.Half * 82 / 190), 62, 138);
        var frame = new AtlasFrame { Day = Day, Tick = Tick, Resolution = resolution, HalfExtent = Terrain.Half };
        float step = Terrain.Half * 2 / resolution;
        var field = new byte[resolution * resolution];
        var observed = new SortedDictionary<int, byte[]>();
        if (HasReconnaissance)
            foreach (var nation in State.Nations)
                observed[nation.Id] = new byte[field.Length];
        for (int y = 0; y < resolution; y++)
        for (int x = 0; x < resolution; x++)
        {
            var position = new Point((x + .5f) * step - Terrain.Half, (y + .5f) * step - Terrain.Half);
            int owner = Borders.OwnerAt(position);
            int index = y * resolution + x;
            field[index] = (byte)(owner + 1);
            foreach (var (viewer, map) in observed)
                map[index] = VisibilityAt(viewer, position) == Sight.Visible ? field[index] : byte.MaxValue;
        }
        frame.Borders = AtlasFrame.Encode(field);
        foreach (var (viewer, map) in observed)
            frame.KnownBorders[viewer] = AtlasFrame.Encode(map);
        frame.Nations = State.Nations.Select(n =>
        {
            var profile = n.Profile!;
            string? key = null;
            if (profile.FlagPng is { Length: > 0 } bytes)
            {
                key = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(bytes));
                State.AtlasFlags.TryAdd(key, bytes);
            }
            return new NationAtDate(n.Id, n.Name, profile.Color, profile.Accent, profile.FlagStyle, key);
        }).ToArray();
        frame.Settlements = State.Settlements.Values.Where(s => s.AbandonedDay is null)
            .Select(s => new TownAtDate(s.Id, s.Nation, s.Name, s.Center, s.Tier, s.Residents,
                State.Nations.Where(n => n.Id == s.Nation || VisibilityAt(n.Id, s.Center) == Sight.Visible).Select(n => n.Id).ToArray()))
            .ToArray();
        State.Atlas.Add(frame);
    }
}
