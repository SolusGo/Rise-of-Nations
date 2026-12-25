using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Sovereign.Core;

public enum SaveSlotKind { Manual, Quick, Automatic, Legacy }

public sealed record SaveSlot(Guid Id, Guid Campaign, string Name, SaveSlotKind Kind, int Seed, int Day, int Population,
    string Nation, string MapSize, int Schema, DateTimeOffset SavedAt, byte[]? Thumbnail = null);

public sealed record SaveSlotEntry(SaveSlot? Slot, Guid Id, string? Problem, bool Recovered);

public sealed class CampaignSaves(string directory, string? legacy = null)
{
    private static readonly Guid LegacyCampaign = Guid.Parse("03c1fdff-a284-4a24-b776-8d98d75eb47e");
    private sealed record Snapshot(SaveSlot Slot, string World);
    internal sealed record CapturedSave(SaveSlot Slot, GameState World, long Tick);
    private sealed record Envelope(int Format, string Integrity, string Data);
    private readonly Dictionary<Guid, (long Length, DateTime Stamp, SaveSlot Slot)> _metadata = [];

    public IReadOnlyList<SaveSlotEntry> List(Balance rules)
    {
        var entries = new List<SaveSlotEntry>();
        if (Directory.Exists(directory))
        {
            var candidates = Directory.EnumerateFiles(directory, "*.save*").Select(Path.GetFileName)
                .Where(name => name is not null && (name.EndsWith(".save", StringComparison.Ordinal) ||
                    name.EndsWith(".save.bak", StringComparison.Ordinal)))
                .Select(name => name!.Split('.')[0]).Distinct(StringComparer.Ordinal);
            foreach (string name in candidates)
            {
                if (!Guid.TryParseExact(name, "N", out var id)) continue;
                try
                {
                    var file = new FileInfo(PathFor(id));
                    if (file.Exists && _metadata.TryGetValue(id, out var cached) &&
                        cached.Length == file.Length && cached.Stamp == file.LastWriteTimeUtc)
                    {
                        entries.Add(new SaveSlotEntry(cached.Slot, id, null, false));
                        continue;
                    }
                    var (snapshot, recovered) = Read(id);
                    if (!recovered && file.Exists) _metadata[id] = (file.Length, file.LastWriteTimeUtc, snapshot.Slot);
                    entries.Add(new SaveSlotEntry(snapshot.Slot, id, null, recovered));
                }
                catch (Exception error) when (IsSaveError(error))
                {
                    entries.Add(new SaveSlotEntry(null, id, error.Message, false));
                }
            }
        }
        if (legacy is not null && File.Exists(legacy))
        {
            try
            {
                var world = Simulation.Load(rules, File.ReadAllText(legacy));
                entries.Add(new SaveSlotEntry(Describe(Guid.Empty, LegacyCampaign, "Original campaign", SaveSlotKind.Legacy,
                    world, File.GetLastWriteTimeUtc(legacy), null), Guid.Empty, null, false));
            }
            catch (Exception error) when (IsSaveError(error))
            {
                entries.Add(new SaveSlotEntry(null, Guid.Empty, error.Message, false));
            }
        }
        return entries.OrderByDescending(e => e.Slot?.SavedAt ?? DateTimeOffset.MinValue).ThenBy(e => e.Id).ToArray();
    }

    public SaveSlot Write(Simulation world, Guid campaign, string title, SaveSlotKind kind, int rotation = 0, byte[]? thumbnail = null)
        => Write(Capture(world, campaign, title, kind, rotation, thumbnail));

    internal CapturedSave Capture(Simulation world, Guid campaign, string title, SaveSlotKind kind, int rotation, byte[]? thumbnail)
    {
        if (campaign == Guid.Empty || kind == SaveSlotKind.Legacy)
            throw new ArgumentException("A new save needs a campaign ID and a writable slot type.");
        Guid id = kind == SaveSlotKind.Manual ? Guid.NewGuid() : FixedSlot(campaign, kind, rotation);
        var slot = Describe(id, campaign, CleanName(title), kind, world, DateTimeOffset.UtcNow, thumbnail?.ToArray());
        return new CapturedSave(slot, CampaignSnapshot.Capture(world.State), world.Tick);
    }

    internal SaveSlot Write(CapturedSave capture)
    {
        WriteSnapshot(new Snapshot(capture.Slot, JsonSerializer.Serialize(capture.World, Balance.Json)));
        return capture.Slot;
    }

    public (SaveSlot Slot, Simulation World, bool Recovered) Load(Balance rules, Guid id)
    {
        if (id == Guid.Empty)
        {
            if (legacy is null || !File.Exists(legacy)) throw new FileNotFoundException("The original campaign save is missing.");
            var world = Simulation.Load(rules, File.ReadAllText(legacy));
            return (Describe(id, LegacyCampaign, "Original campaign", SaveSlotKind.Legacy, world,
                File.GetLastWriteTimeUtc(legacy), null), world, false);
        }
        var (snapshot, recovered) = Read(id);
        return (snapshot.Slot, Simulation.Load(rules, snapshot.World), recovered);
    }

    public SaveSlot Rename(Guid id, string title)
    {
        var (snapshot, _) = Read(id);
        var renamed = snapshot.Slot with { Name = CleanName(title) };
        WriteSnapshot(snapshot with { Slot = renamed });
        return renamed;
    }

    public void Delete(Guid id)
    {
        _metadata.Remove(id);
        string path = PathFor(id);
        File.Delete(path + ".tmp");
        File.Delete(path + ".bak");
        File.Delete(path);
    }

    public static int RotationIndex(int day, int days, int slots)
    {
        if (day <= 1 || days <= 0 || slots <= 0 || (day - 1) % days != 0)
            return -1;
        return ((day - 1) / days - 1) % slots;
    }

    private string PathFor(Guid id) => id == Guid.Empty ? throw new InvalidOperationException("The original campaign file is read-only here.") :
        Path.Combine(directory, id.ToString("N") + ".save");

    private static Guid FixedSlot(Guid campaign, SaveSlotKind kind, int index) =>
        new(SHA256.HashData(Encoding.UTF8.GetBytes($"{campaign:N}/{kind}/{index}")).AsSpan(0, 16));

    private static string CleanName(string title)
    {
        var clean = string.Concat(title.Trim().Where(c => !char.IsControl(c)));
        return clean.Length switch { 0 => "Campaign", > 80 => clean[..80], _ => clean };
    }

    private static SaveSlot Describe(Guid id, Guid campaign, string name, SaveSlotKind kind, Simulation game,
        DateTimeOffset date, byte[]? thumbnail) => new(id, campaign, name, kind, game.State.Seed, game.Day,
        game.Population(0), game.State.Nations[0].Name, game.State.World.Size.ToString(), game.State.Version, date, thumbnail);

    private (Snapshot Snapshot, bool Recovered) Read(Guid id)
    {
        string path = PathFor(id);
        try
        {
            return (ReadFile(path, id), false);
        }
        catch (Exception primary) when (IsSaveError(primary))
        {
            if (File.Exists(path + ".bak"))
            {
                try { return (ReadFile(path + ".bak", id), true); }
                catch (Exception backup) when (IsSaveError(backup)) { }
            }
            throw new InvalidDataException($"Save could not be read. {primary.Message}", primary);
        }
    }

    private static Snapshot ReadFile(string path, Guid id)
    {
        var envelope = JsonSerializer.Deserialize<Envelope>(File.ReadAllText(path), Balance.Json);
        if (envelope is not { Format: 1, Data: not null })
            throw new InvalidDataException("The save container has an unsupported format.");
        if (Digest(envelope.Data) != envelope.Integrity)
            throw new InvalidDataException("The save failed its integrity check.");
        var snapshot = JsonSerializer.Deserialize<Snapshot>(envelope.Data, Balance.Json);
        if (snapshot?.Slot is null || snapshot.Slot.Id != id || snapshot.Slot.Campaign == Guid.Empty ||
            string.IsNullOrEmpty(snapshot.World))
            throw new InvalidDataException("The slot identity or campaign data is missing.");
        return snapshot;
    }

    private void WriteSnapshot(Snapshot snapshot)
    {
        Directory.CreateDirectory(directory);
        string path = PathFor(snapshot.Slot.Id);
        string data = JsonSerializer.Serialize(snapshot, Balance.Json);
        byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(new Envelope(1, Digest(data), data), Balance.Json);
        string temporary = path + ".tmp";
        using (var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            stream.Write(bytes);
            stream.Flush(flushToDisk: true);
        }
        if (File.Exists(path))
        {
            bool valid;
            try { ReadFile(path, snapshot.Slot.Id); valid = true; }
            catch (Exception error) when (IsSaveError(error)) { valid = false; }
            // Retain a healthy backup if the current primary is already damaged.
            File.Replace(temporary, path, valid ? path + ".bak" : null);
        }
        else
            File.Move(temporary, path);
    }

    private static string Digest(string data) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(data)));

    public static bool IsSaveError(Exception error) => error is IOException or InvalidDataException or UnauthorizedAccessException or JsonException;
}
