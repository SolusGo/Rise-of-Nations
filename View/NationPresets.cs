using System.Text.Json;
using Sovereign.Core;

namespace Sovereign.View;

internal sealed record NationPreset(Guid Id, NationProfile Profile, bool BuiltIn = false);

internal sealed class NationPresets
{
    private sealed record Library(int Version, NationPreset[] Presets);
    private readonly string _path;
    private readonly NationPreset[] _starting;
    private NationPreset[] _presets = [];
    public IReadOnlyList<NationPreset> Items => [.._starting, .._presets];

    public NationPresets(string path, NationCatalog catalog)
    {
        _path = path;
        _starting = catalog.Defaults.Select((profile, index) => new NationPreset(
            new Guid(index + 1, 0, 0, new byte[8]), profile with {OriginId=AgeBook.Origins[index]}, true)).ToArray();
        if (!File.Exists(path))
            return;
        var data = JsonSerializer.Deserialize<Library>(File.ReadAllText(path), Balance.Json);
        if (data is null || data.Version != 1 || data.Presets is null ||
            data.Presets.Any(p => p is null || p.Id == Guid.Empty || p.Profile is null) ||
            data.Presets.Select(p => p.Id).Distinct().Count() != data.Presets.Length)
            throw new InvalidDataException("The nation preset library is invalid.");
        _presets = data.Presets.Select(p => p with { Profile = p.Profile.Restore(catalog), BuiltIn = false }).ToArray();
    }

    public Guid Save(Guid? id, NationProfile profile)
    {
        if (_presets.Any(p => p.Id != id && StringComparer.OrdinalIgnoreCase.Equals(p.Profile.Name, profile.Name)))
            throw new InvalidDataException("That preset name is taken. Load the existing preset to update it, or change the nation name.");
        Guid key = id ?? Guid.NewGuid();
        Write([.._presets.Where(p => p.Id != key), new NationPreset(key, profile)]);
        return key;
    }

    public void Remove(Guid id) => Write(_presets.Where(p => p.Id != id).ToArray());

    private void Write(NationPreset[] edited)
    {
        var sorted = edited.OrderBy(p => p.Profile.Name, StringComparer.OrdinalIgnoreCase).ToArray();
        LocalJson.Write(_path, JsonSerializer.Serialize(new Library(1, sorted), Balance.Json));
        _presets = sorted;
    }
}

internal static class LocalJson
{
    public static void Write(string path, string payload)
    {
        string pending = path + ".tmp";
        File.WriteAllText(pending, payload);
        File.Move(pending, path, true);
    }
}
