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

        foreach (bool ages in new[] { false, true })
        {
            foreach (var batch in presets.Chunk(WorldSettings.MaximumNations))
            {
                var world = new WorldSettings(MapSize.Huge, batch.Length, LocalStores: true,
                    Ages: ages ? new AgesSettings() : null, Food: new FoodSettings());
                var sim = Simulation.New(rules, 42, batch, world);
                for (int tick = 0; tick < rules.TickRate; tick++) sim.Advance();
                var restored = Simulation.Load(rules, sim.Save());
                foreach (var nation in restored.State.Nations)
                {
                    var expected = batch[nation.Id];
                    if (nation.Leader is null || !restored.Policy(nation.Id).SignaturePair ||
                        nation.Computer != (nation.Id > 0) || nation.Profile?.OriginId is not null ||
                        string.IsNullOrWhiteSpace(expected.Motto) || expected.Color == expected.Accent ||
                        JsonSerializer.Serialize(nation.Profile, Balance.Json) != JsonSerializer.Serialize(expected, Balance.Json))
                        throw new InvalidDataException($"Preset failed campaign round trip: {expected.Name}, Ages {ages}.");
                }
            }
            Console.WriteLine($"All {presets.Length} presets started and reloaded with leaders, flags, architecture, doctrine and signature pairs (Ages {ages}).");
        }
    }
}
