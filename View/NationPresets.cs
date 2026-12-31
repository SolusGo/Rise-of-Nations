using Sovereign.Core;

namespace Sovereign.View;

internal sealed class NationPresets
{
    private readonly NationLibrary _personal;
    private readonly NationPreset[] _starting;
    public IEnumerable<NationPreset> Items => _starting.Concat(_personal.Items);
    public bool Shared => _personal.Shared;
    public int SkippedLibraries => _personal.SkippedLibraries;

    public NationPresets(string path, NationCatalog catalog)
    {
        _personal = OperatingSystem.IsWindows()
            ? new NationLibrary(path, catalog, Environment.GetEnvironmentVariable("LOCALAPPDATA"),
                Environment.GetEnvironmentVariable("SOVEREIGN_ORIGINAL_APPDATA")
                    ?? Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData))
            : new NationLibrary(path, catalog);
        _starting = catalog.Defaults.Select((profile, index) => profile with { OriginId = AgeBook.Origins[index] })
            .Concat(catalog.Presets)
            .Select((profile, index) => new NationPreset(new Guid(index + 1, 0, 0, new byte[8]), profile, true))
            .ToArray();
    }

    public void LoadSaved() => _personal.Load();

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

    public Guid Save(Guid? id, NationProfile profile) => _personal.Save(id, profile);
    public void Remove(Guid id) => _personal.Remove(id);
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
