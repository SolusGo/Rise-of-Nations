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
    public IEnumerable<NationPreset> Items => _starting.Concat(_presets);

    public NationPresets(string path, NationCatalog catalog)
    {
        _path = path;
        _starting = catalog.Defaults.Select((profile, index) => profile with { OriginId = AgeBook.Origins[index] })
            .Concat(catalog.Presets)
            .Select((profile, index) => new NationPreset(new Guid(index + 1, 0, 0, new byte[8]), profile, true))
            .ToArray();
    }

    // A damaged personal library must not hide built-ins or be overwritten.
    public void LoadSaved(NationCatalog catalog)
    {
        if (!File.Exists(_path))
            return;
        var data = JsonSerializer.Deserialize<Library>(File.ReadAllText(_path), Balance.Json);
        if (data is null || data.Version != 1 || data.Presets is null ||
            data.Presets.Any(p => p is null || p.Id == Guid.Empty || p.Profile is null) ||
            data.Presets.Select(p => p.Id).Distinct().Count() != data.Presets.Length)
            throw new InvalidDataException("The nation preset library is invalid.");
        _presets = data.Presets.Select(p => p with { Profile = p.Profile.Restore(catalog), BuiltIn = false }).ToArray();
    }

    // Prefer distinct map colours and flag silhouettes in the random lineup.
    // Fall back to the shuffled order on large maps or in a small library.
    public IEnumerable<NationProfile> Shuffle(Random random)
    {
        var pool = Items.OrderBy(_ => random.Next()).Select(p => p.Profile)
            .DistinctBy(p => p.Name, StringComparer.OrdinalIgnoreCase).Select(p =>
            {
                var colour = new Godot.Color(p.Color);
                return (Profile: p, Colour: new Godot.Vector3(colour.R, colour.G, colour.B));
            }).ToList();
        var colours = new List<Godot.Vector3>();
        var patterns = new HashSet<FlagStyle>();
        while (pool.Count > 0)
        {
            bool DistinctColour(Godot.Vector3 colour) => colours.All(c => c.DistanceSquaredTo(colour) >= .09f);
            int index = pool.FindIndex(p => (p.Profile.FlagPng is not null || !patterns.Contains(p.Profile.FlagStyle)) &&
                DistinctColour(p.Colour));
            if (index < 0) index = pool.FindIndex(p => DistinctColour(p.Colour));
            if (index < 0) index = 0;
            var choice = pool[index];
            pool.RemoveAt(index);
            colours.Add(choice.Colour);
            if (choice.Profile.FlagPng is null) patterns.Add(choice.Profile.FlagStyle);
            yield return choice.Profile;
        }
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
