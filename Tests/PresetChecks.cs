using System.Text.Json;
using Sovereign.Core;

internal static class PresetChecks
{
    internal static void Run(Balance rules)
    {
        var catalog = rules.Nations;
        var presets = catalog.Presets;
        if (!catalog.Defaults.Select(p => p.Name).SequenceEqual(["Aurelia", "Verdant League", "Crimson March"]) ||
            !catalog.CampaignProfiles(3, 42).SequenceEqual(catalog.Defaults))
            throw new InvalidDataException("Founding profiles changed.");

        if (presets.Length != 100 || presets.Select(p => p.Government).Distinct().Count() != presets.Length ||
            presets.Select(p => p.Motto).Distinct().Count() != presets.Length ||
            presets.Select(p => (p.Color, p.Accent, p.FlagStyle)).Distinct().Count() != presets.Length ||
            presets.Select(p => p.Architecture).Distinct().Count() != Enum.GetValues<ArchitectureTheme>().Length ||
            presets.Select(p => p.FlagStyle).Distinct().Count() != Enum.GetValues<FlagStyle>().Length ||
            presets.Select(p => p.Doctrine).Distinct().Count() != Enum.GetValues<MilitaryDoctrine>().Length)
            throw new InvalidDataException("Nation preset catalogue is incomplete.");

        var builtIns = presets.Concat(catalog.Defaults).ToArray();
        foreach (var profile in builtIns)
        {
            var traits = profile.Traits;
            if (traits.Length != NationProfile.TraitLimit || traits.Distinct().Count() != traits.Length ||
                traits.Count(t => catalog.Traits[t].ExclusiveTo == profile.Government) != 2 ||
                traits.Count(t => catalog.Traits[t].ExclusiveTo is null) != 2)
                throw new InvalidDataException($"Expected two signatures and two shared traits for {profile.Name}.");
        }
        foreach (var preset in presets)
        {
            var policy = new NationPolicy(catalog, preset);
            if (!policy.ActiveSynergies.Any(pair => catalog.SharedTraits.Contains(pair.First) && catalog.SharedTraits.Contains(pair.Second)))
                throw new InvalidDataException($"Missing shared tradition bonus for {preset.Name}.");
        }

        foreach (bool ages in new[] { false, true })
        {
            foreach (var batch in builtIns.Chunk(WorldSettings.MaximumNations))
            {
                var world = new WorldSettings(MapSize.Huge, batch.Length, LocalStores: true,
                    Ages: ages ? new AgesSettings() : null, Food: new FoodSettings());
                var sim = Simulation.New(rules, 42, batch, world);
                for (int tick = 0; tick < rules.TickRate; tick++) sim.Advance();
                var restored = Simulation.Load(rules, sim.Save());
                foreach (var nation in restored.State.Nations)
                {
                    var expected = batch[nation.Id];
                    int founding = Array.IndexOf(catalog.Defaults, expected);
                    if (ages && founding >= 0) expected = expected with { OriginId = AgeBook.Origins[founding] };
                    if (nation.Leader is null || !restored.Policy(nation.Id).SignaturePair ||
                        nation.Computer != (nation.Id > 0) ||
                        string.IsNullOrWhiteSpace(expected.Motto) || expected.Color == expected.Accent ||
                        JsonSerializer.Serialize(nation.Profile, Balance.Json) != JsonSerializer.Serialize(expected, Balance.Json))
                        throw new InvalidDataException($"Preset failed campaign round trip: {expected.Name}, Ages {ages}.");
                }
            }
            Console.WriteLine($"All {builtIns.Length} built-ins started and reloaded with leaders, flags, architecture, doctrine, four traits and signature pairs (Ages {ages}).");
        }
    }
}
