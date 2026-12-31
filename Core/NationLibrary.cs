using System.Security.Cryptography;
using System.Text.Json;

namespace Sovereign.Core;

public sealed record NationPreset(Guid Id, NationProfile Profile, bool BuiltIn = false);

// Only personal designs belong here. Keep campaign saves, browser state and
// preferences in the profile that owns them, including in the editor.
public sealed class NationLibrary
{
    private const string FileName = "nation-presets.json";
    private sealed record Library(int Version, NationPreset[] Presets, string[]? Imported = null);
    private readonly NationCatalog _catalog;
    private readonly string _path;
    private readonly string? _home;
    private readonly string? _original;
    private NationPreset[] _items = [];
    public IReadOnlyList<NationPreset> Items => _items;
    public bool Shared => _home != null;
    public int SkippedLibraries { get; private set; }

    private static string ProfileFile(string root) =>
        Path.Combine(root, "Godot", "app_userdata", "SOVEREIGN", FileName);

    public NationLibrary(string file, NationCatalog catalog, string? local = null, string? roaming = null)
    {
        _catalog = catalog;
        _path = Path.GetFullPath(file);
        if (string.IsNullOrWhiteSpace(local) || string.IsNullOrWhiteSpace(roaming)) return;

        // Never redirect a smoke-test file or an unrelated disposable profile.
        string home = Path.GetFullPath(Path.Combine(local, "SOVEREIGN"));
        string original = ProfileFile(Path.GetFullPath(roaming));
        var profile = Directory.GetParent(_path)?.Parent?.Parent?.Parent;
        bool preview = profile != null && profile.Name.StartsWith("SeatOfPower-", StringComparison.OrdinalIgnoreCase)
            && string.Equals(profile.Parent?.FullName, home, StringComparison.OrdinalIgnoreCase)
            && string.Equals(ProfileFile(profile.FullName), _path, StringComparison.OrdinalIgnoreCase);
        if (!preview && !string.Equals(_path, original, StringComparison.OrdinalIgnoreCase)) return;
        _home = home;
        _original = original;
        _path = Path.Combine(home, "Shared", FileName);
    }

    private IEnumerable<string> Sources()
    {
        yield return _original!;
        foreach (var directory in Directory.EnumerateDirectories(_home!, "SeatOfPower-*")
                     .OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
        {
            if ((File.GetAttributes(directory) & FileAttributes.ReparsePoint) == 0)
                yield return ProfileFile(directory);
        }
    }

    private Library Read(string path)
    {
        try
        {
            var data = JsonSerializer.Deserialize<Library>(File.ReadAllText(path), Balance.Json);
            if (data == null || data.Version != 1 || data.Presets == null ||
                data.Presets.Any(p => p == null || p.Id == Guid.Empty || p.Profile == null) ||
                data.Presets.Select(p => p.Id).Distinct().Count() != data.Presets.Length)
                throw new InvalidDataException("The saved nation library is invalid.");
            return data with { Presets = data.Presets.Select(p =>
                new NationPreset(p.Id, p.Profile.Restore(_catalog))).ToArray() };
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException("The saved nation library could not be read.", ex);
        }
    }

    private FileStream Lock()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        return new FileStream(_path + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite,
            FileShare.None, 1, FileOptions.DeleteOnClose);
    }

    // Record the source version of a design, not just its ID. A new edit made
    // in an old executable can be recovered without reviving a deleted copy.
    private static string Stamp(NationPreset preset) =>
        Convert.ToHexString(SHA256.HashData(JsonSerializer.SerializeToUtf8Bytes(preset, Balance.Json)));

    private static string AvailableName(string name, HashSet<string> names)
    {
        if (names.Add(name)) return name;
        for (int i = 2; ; i++)
        {
            string suffix = $" ({i})";
            int take = Math.Min(name.Length, NationProfile.NameLimit - suffix.Length);
            if (char.IsHighSurrogate(name[take - 1])) take--;
            string candidate = name[..take].TrimEnd() + suffix;
            if (names.Add(candidate)) return candidate;
        }
    }

    private Library Current() => File.Exists(_path) ? Read(_path) : new Library(1, []);

    public void Load()
    {
        SkippedLibraries = 0;
        if (!Shared)
        {
            _items = Current().Presets;
            return;
        }
        using var guard = Lock();
        var data = Current();
        var seen = new HashSet<string>(data.Imported ?? [], StringComparer.Ordinal);
        var items = data.Presets.ToList();
        var names = items.Select(p => p.Profile.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var ids = items.Select(p => p.Id).ToHashSet();
        var present = items.Select(Stamp).ToHashSet();
        bool changed = false;
        foreach (string file in Sources())
        {
            if (!File.Exists(file)) continue;
            Library source;
            try { source = Read(file); }
            catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
            {
                SkippedLibraries++;
                continue;
            }
            foreach (var p in source.Presets)
            {
                string stamp = Stamp(p);
                if (!seen.Add(stamp)) continue;
                changed = true;
                if (present.Contains(stamp)) continue;
                Guid id = p.Id;
                while (!ids.Add(id)) id = Guid.NewGuid();
                string name = AvailableName(p.Profile.Name, names);
                items.Add(new NationPreset(id, p.Profile with { Name = name }));
            }
        }
        if (changed) Write(new Library(1, items.ToArray(), seen.ToArray()));
        else _items = data.Presets;
    }

    public Guid Save(Guid? id, NationProfile profile)
    {
        profile = profile.Restore(_catalog);
        using var guard = Lock();
        var data = ForEdit(id);
        if (data.Presets.Any(p => p.Id != id && StringComparer.OrdinalIgnoreCase.Equals(p.Profile.Name, profile.Name)))
            throw new InvalidDataException("That preset name is taken. Load the existing preset to update it, or change the nation name.");
        Guid key = id ?? Guid.NewGuid();
        Write(data with { Presets = [..data.Presets.Where(p => p.Id != key), new NationPreset(key, profile)] });
        return key;
    }

    public void Remove(Guid id)
    {
        using var guard = Lock();
        var data = ForEdit(id);
        Write(data with { Presets = data.Presets.Where(p => p.Id != id).ToArray() });
    }

    // Merge unrelated changes made by another window, but never silently
    // replace or delete a design that changed since this designer opened.
    private Library ForEdit(Guid? id)
    {
        var data = Current();
        if (id == null) return data;
        var old = _items.FirstOrDefault(p => p.Id == id);
        var latest = data.Presets.FirstOrDefault(p => p.Id == id);
        if (old == null || latest == null || Stamp(old) != Stamp(latest))
            throw new InvalidDataException("This nation changed in another window. Reopen the nation designer to refresh it.");
        return data;
    }

    private void Write(Library data)
    {
        var sorted = data.Presets.OrderBy(p => p.Profile.Name, StringComparer.OrdinalIgnoreCase).ToArray();
        string temp = _path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temp, JsonSerializer.Serialize(data with { Presets = sorted }, Balance.Json));
            File.Move(temp, _path, true);
            _items = sorted;
        }
        finally { File.Delete(temp); }
    }
}
