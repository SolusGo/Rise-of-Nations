using System.Buffers.Binary;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;
using System.Text.Json;

namespace Sovereign.Core;

public enum SaveSlotKind { Manual, Quick, Automatic, Legacy }

public sealed record SaveSlot(Guid Id, Guid Campaign, string Name, SaveSlotKind Kind, int Seed, int Day, int Population,
    string Nation, string MapSize, int Schema, DateTimeOffset SavedAt, byte[]? Thumbnail = null);

public sealed record SaveSlotEntry(SaveSlot? Slot, Guid Id, string? Problem, bool Recovered);

public sealed partial class CampaignSaves(string directory, string? legacy = null)
{
    private static readonly Guid LegacyCampaign = Guid.Parse("03c1fdff-a284-4a24-b776-8d98d75eb47e");
    private sealed record Snapshot(SaveSlot Slot, string World)
    {
        [System.Text.Json.Serialization.JsonIgnore] public byte[]? Packed { get; init; }
    }
    internal sealed record CapturedSave(SaveSlot Slot, Lazy<GameState> Data, long Tick)
    {
        public GameState World => Data.Value;
    }
    private sealed record Envelope(int Format, string Integrity, string Data);
    // Keep the format-1 envelope and integrity check. The inner world is only
    // used as local JSON, so avoid indentation and multiple layers of \u0022.
    private static readonly JsonSerializerOptions Compact = new(Balance.Json)
    {
        WriteIndented = false, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };
    internal readonly record struct SaveResult(SaveSlot Slot, double EncodingMs, double VerificationMs, double DiskMs)
    {
        public double TotalMs => EncodingMs + VerificationMs + DiskMs;
    }
    private readonly ConcurrentDictionary<Guid, (long Length, DateTime Stamp, SaveSlot Slot)> _metadata = new();
    private readonly ConcurrentDictionary<Guid, byte[]> _written = new();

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
                    var (snapshot, recovered) = Read(id, metadataOnly: true);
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
        if (world.TickInProgress) throw new InvalidOperationException("Finish the current tick before capturing a campaign.");
        if (campaign == Guid.Empty || kind == SaveSlotKind.Legacy)
            throw new ArgumentException("A new save needs a campaign ID and a writable slot type.");
        Guid id = kind == SaveSlotKind.Manual ? Guid.NewGuid() : FixedSlot(campaign, kind, rotation);
        var slot = Describe(id, campaign, CleanName(title), kind, world, DateTimeOffset.UtcNow, thumbnail?.ToArray());
        return new CapturedSave(slot, CampaignSnapshot.CaptureForWrite(world.State), world.Tick);
    }

    internal SaveSlot Write(CapturedSave capture) => WriteMeasured(capture).Slot;

    internal SaveResult WriteMeasured(CapturedSave capture)
    {
        long start = Stopwatch.GetTimestamp();
        // Avoid building a nested JSON string for large worlds. The .NET
        // string-token limit is below the size of a millennium campaign.
        if (capture.World.History.Count >= 4096 || capture.World.Citizens.Count >= 1000)
            return Publish(capture.Slot, Pack(capture.Slot, capture.World), start);
        string json = JsonSerializer.Serialize(capture.World, Compact);
        return json.Length >= 4 * 1024 * 1024
            ? Publish(capture.Slot, Pack(capture.Slot, capture.World), start)
            : WriteSnapshot(new Snapshot(capture.Slot, json), start);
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
        if (snapshot.Packed is { } packed)
        {
            using var input = new MemoryStream(packed, writable: false);
            using var zip = new GZipStream(input, CompressionMode.Decompress);
            return (snapshot.Slot, Simulation.LoadStream(rules, zip), recovered);
        }
        return (snapshot.Slot, Simulation.Load(rules, snapshot.World), recovered);
    }

    public SaveSlot Rename(Guid id, string title)
    {
        var (snapshot, _) = Read(id);
        var renamed = snapshot.Slot with { Name = CleanName(title) };
        WriteSnapshot(snapshot with { Slot = renamed }, Stopwatch.GetTimestamp());
        return renamed;
    }

    public void Delete(Guid id)
    {
        _metadata.TryRemove(id, out _);
        _written.TryRemove(id, out _);
        string path = PathFor(id);
        File.Delete(path + ".tmp");
        File.Delete(path + ".bak");
        File.Delete(path);
    }

    // Atlas marks belong to the player's campaign, shared across slots.
    // Keep them out of the authoritative state and automatic save rotation.
    private string BookmarkPath(Guid campaign) =>
        Path.Combine(directory, $"{campaign:N}.bookmarks.json");

    private static SortedSet<int> ReadDates(string path)
    {
        var dates = JsonSerializer.Deserialize<SortedSet<int>>(File.ReadAllText(path));
        if (dates is null || dates.Any(day => day < 1)) throw new InvalidDataException("Invalid atlas dates.");
        return dates;
    }

    public SortedSet<int> ReadBookmarks(Guid campaign, out bool recovered)
    {
        string path = BookmarkPath(campaign);
        recovered = false;
        if (!File.Exists(path) && !File.Exists(path + ".bak")) return [];
        try { return ReadDates(path); }
        catch (Exception error) when (IsSaveError(error) && File.Exists(path + ".bak"))
        {
            recovered = true;
            return ReadDates(path + ".bak");
        }
    }

    public void SaveBookmarks(Guid campaign, SortedSet<int> dates)
    {
        if (campaign == Guid.Empty || dates.Any(day => day < 1)) throw new InvalidDataException("Invalid campaign or atlas date.");
        Directory.CreateDirectory(directory);
        string path = BookmarkPath(campaign);
        string temporary = path + ".tmp";
        File.WriteAllText(temporary, JsonSerializer.Serialize(dates));
        if (!File.Exists(path))
        {
            File.Move(temporary, path);
            return;
        }
        bool valid;
        try { ReadDates(path); valid = true; }
        catch (Exception error) when (IsSaveError(error)) { valid = false; }
        File.Replace(temporary, path, valid ? path + ".bak" : null);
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

    private (Snapshot Snapshot, bool Recovered) Read(Guid id, bool metadataOnly = false)
    {
        string path = PathFor(id);
        try
        {
            return (ReadFile(path, id, metadataOnly), false);
        }
        catch (Exception primary) when (IsSaveError(primary))
        {
            if (File.Exists(path + ".bak"))
            {
                try { return (ReadFile(path + ".bak", id, metadataOnly), true); }
                catch (Exception backup) when (IsSaveError(backup)) { }
            }
            throw new InvalidDataException($"Save could not be read. {primary.Message}", primary);
        }
    }

    // Format 2 stores the digest, length-prefixed slot metadata and a gzip
    // stream of the ordinary world JSON. Hash the length and both payloads
    // together. The library can verify a slot without expanding the world.
    private static ReadOnlySpan<byte> PackedHeader => "SOVSAVE\x02"u8;
    private const int MetadataLimit = 16 * 1024 * 1024;

    private static byte[] Pack(SaveSlot slot, GameState? world, byte[]? existing = null)
    {
        byte[] metadata = JsonSerializer.SerializeToUtf8Bytes(slot, Compact);
        if (metadata.Length > MetadataLimit) throw new InvalidDataException("The save thumbnail is too large.");
        using var output = new MemoryStream();
        output.Write(PackedHeader);
        output.Position += SHA256.HashSizeInBytes;
        Span<byte> length = stackalloc byte[sizeof(int)];
        BinaryPrimitives.WriteInt32LittleEndian(length, metadata.Length);
        output.Write(length);
        output.Write(metadata);
        if (existing is not null) output.Write(existing);
        else
        {
            using var zip = new GZipStream(output, CompressionLevel.Fastest, leaveOpen: true);
            JsonSerializer.Serialize(zip, world, Compact);
        }
        var bytes = output.ToArray();
        int start = PackedHeader.Length + SHA256.HashSizeInBytes;
        SHA256.HashData(bytes.AsSpan(start), bytes.AsSpan(PackedHeader.Length, SHA256.HashSizeInBytes));
        return bytes;
    }

    private static Snapshot ReadPacked(Stream input, Guid id, bool metadataOnly)
    {
        Span<byte> expected = stackalloc byte[SHA256.HashSizeInBytes];
        input.ReadExactly(expected);
        long start = input.Position;
        if (!expected.SequenceEqual(SHA256.HashData(input)))
            throw new InvalidDataException("The save failed its integrity check.");
        input.Position = start;
        Span<byte> length = stackalloc byte[sizeof(int)];
        input.ReadExactly(length);
        int size = BinaryPrimitives.ReadInt32LittleEndian(length);
        if (size is <= 0 or > MetadataLimit || size >= input.Length - input.Position)
            throw new InvalidDataException("The slot metadata length is invalid.");
        byte[] metadata = new byte[size];
        input.ReadExactly(metadata);
        var slot = JsonSerializer.Deserialize<SaveSlot>(metadata, Compact);
        if (slot is null || slot.Id != id || slot.Campaign == Guid.Empty)
            throw new InvalidDataException("The slot identity or campaign data is missing.");
        if (metadataOnly) return new Snapshot(slot, "");
        long remaining = input.Length - input.Position;
        if (remaining > Array.MaxLength) throw new InvalidDataException("The compressed save exceeds the supported size.");
        byte[] packed = new byte[(int)remaining];
        input.ReadExactly(packed);
        return new Snapshot(slot, "") { Packed = packed };
    }

    private static Snapshot ReadFile(string path, Guid id, bool metadataOnly)
    {
        using var input = File.OpenRead(path);
        Span<byte> header = stackalloc byte[PackedHeader.Length];
        input.ReadExactly(header);
        if (header.SequenceEqual(PackedHeader)) return ReadPacked(input, id, metadataOnly);
        if (header.StartsWith("SOVSAVE"u8)) throw new InvalidDataException("Unsupported campaign container version.");
        input.Position = 0;
        using var reader = new StreamReader(input);
        var envelope = JsonSerializer.Deserialize<Envelope>(reader.ReadToEnd(), Balance.Json);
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

    // Test-only partials are compiled away in the game. A separate process
    // can stop inside the real writer without adding runtime switches.
    partial void WritingTemporary(FileStream stream, byte[] bytes);
    partial void WritingComplete(bool published);

    private SaveResult WriteSnapshot(Snapshot snapshot, long start)
    {
        if (snapshot.Packed is not null)
            return Publish(snapshot.Slot, Pack(snapshot.Slot, null, snapshot.Packed), start);
        string data = JsonSerializer.Serialize(snapshot, Compact);
        byte[] bytes = JsonSerializer.SerializeToUtf8Bytes(new Envelope(1, Digest(data), data), Compact);
        return Publish(snapshot.Slot, bytes, start);
    }

    private SaveResult Publish(SaveSlot slot, byte[] bytes, long start)
    {
        Directory.CreateDirectory(directory);
        string path = PathFor(slot.Id);
        byte[] fingerprint = SHA256.HashData(bytes);
        long encoded = Stopwatch.GetTimestamp();
        string temporary = path + ".tmp";
        bool opened = false;
        try
        {
            using var stream = new FileStream(temporary, FileMode.Create, FileAccess.Write, FileShare.None);
            opened = true;
            WritingTemporary(stream, bytes);
            stream.Write(bytes);
            stream.Flush(flushToDisk: true);
        }
        catch (Exception error) when (opened && IsSaveError(error))
        {
            // Release the partial file's disk space, preserving the original
            // write failure. Never clean up a file we could not open.
            try { File.Delete(temporary); }
            catch (Exception cleanup) when (IsSaveError(cleanup)) { }
            throw;
        }
        WritingComplete(false);
        long flushed = Stopwatch.GetTimestamp();
        bool replace = File.Exists(path);
        bool valid = false;
        if (replace)
        {
            try
            {
                // An unchanged file from this writer already passed encoding. A file
                // changed outside the game still needs the complete reader check.
                if (_written.TryGetValue(slot.Id, out var expected))
                {
                    using var current = File.OpenRead(path);
                    valid = SHA256.HashData(current).AsSpan().SequenceEqual(expected);
                }
                if (!valid) { ReadFile(path, slot.Id, metadataOnly: true); valid = true; }
            }
            catch (Exception error) when (IsSaveError(error)) { valid = false; }
        }
        long verified = Stopwatch.GetTimestamp();
        // Retain a healthy backup if the current primary is already damaged.
        if (replace) File.Replace(temporary, path, valid ? path + ".bak" : null);
        else File.Move(temporary, path);
        WritingComplete(true);
        _written[slot.Id] = fingerprint;
        _metadata[slot.Id] = (bytes.Length, File.GetLastWriteTimeUtc(path), slot);
        return new(slot, Stopwatch.GetElapsedTime(start, encoded).TotalMilliseconds,
            Stopwatch.GetElapsedTime(flushed, verified).TotalMilliseconds,
            Stopwatch.GetElapsedTime(encoded, flushed).TotalMilliseconds + Stopwatch.GetElapsedTime(verified).TotalMilliseconds);
    }

    private static string Digest(string data) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(data)));

    public static bool IsSaveError(Exception error) => error is IOException or InvalidDataException or UnauthorizedAccessException or JsonException;
}
