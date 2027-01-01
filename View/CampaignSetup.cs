using System.Text.Json;
using Godot;
using Sovereign.Core;

namespace Sovereign.View;

// The designer keeps the full food editor even when Classic maps to null in a live world.
// This snapshot never contains simulation state or links to editable library entries.
internal sealed record CampaignSetup(int Version, string Seed, WorldSettings World, int FoodPreset, NationProfile[] Nations)
{
    private const int Format = 1;
    private static readonly JsonSerializerOptions Json = new(Balance.Json)
        { IgnoreReadOnlyProperties = true, WriteIndented = false };

    internal static string FileFor(string presetPath) => Path.ChangeExtension(presetPath, "setup.json");

    internal static CampaignSetup Create(string seed, WorldSettings world, int preset, NationProfile[] nations, NationCatalog catalog)
    {
        if (world.Problem is string problem) throw new InvalidDataException(problem);
        var food = world.Food;
        if (seed is null || seed.Length > 42 || seed.Any(char.IsControl) || world.HostileStart ||
            world.EnduranceDay is < 30 or > 365000 || preset is < 0 or > 5 ||
            food is null || !Enum.IsDefined(food.Complexity) || !Enum.IsDefined(food.Focus) ||
            food.Fertility is < 0 or > 2 || food.Livestock is < 0 or > 2 ||
            food.StartingFood is < 0 or > 5 || food.Reproduction is < 0 or > 4 ||
            food.Density is < 0 or > 3 || food.Predators is < 0 or > 2.5f || food.Pressure is < .6f or > 1.4f ||
            food.Spoilage is < 0 or > 2 || food.Seasons is < 0 or > 1.6f || food.Hunger is < 0 or > 2 ||
            food.Disasters is < 0 or > 3 || food.Severity is < .5f or > 2 ||
            nations is null || nations.Length != world.Nations || nations.Any(p => p is null))
            throw new InvalidDataException("Invalid campaign settings.");
        var cleaned = nations.Select(p => p.Clean(catalog)).ToArray();
        if (cleaned.DistinctBy(p => p.Name, StringComparer.OrdinalIgnoreCase).Count() != cleaned.Length)
            throw new InvalidDataException("Give each nation a distinct name.");
        return new(Format, seed, world, preset, cleaned);
    }

    internal static CampaignSetup? Load(string path, NationCatalog catalog, out bool unavailable)
    {
        unavailable = false;
        try
        {
            if (!File.Exists(path)) return null;
            // Allow base64 flags for every slot without reading an unbounded file into the menu.
            const long limit = WorldSettings.MaximumNations * (NationProfile.FlagByteLimit * 4L / 3 + 16384);
            if (new FileInfo(path).Length > limit) throw new InvalidDataException();
            var setup = JsonSerializer.Deserialize<CampaignSetup>(File.ReadAllText(path), Json);
            if (setup is not { Version: Format, World: not null }) throw new InvalidDataException();
            return Create(setup.Seed, setup.World, setup.FoodPreset, setup.Nations, catalog);
        }
        catch (Exception ex) when (CampaignSaves.IsSaveError(ex) || ex is ArgumentException)
        {
            unavailable = true;
            return null;
        }
    }

    internal void Save(string path)
    {
        try { LocalJson.Write(path, JsonSerializer.Serialize(this, Json)); }
        catch (Exception ex) when (CampaignSaves.IsSaveError(ex))
        {
            GD.PushWarning($"Could not remember campaign setup. {ex.Message}");
        }
    }
}

internal sealed partial class NationDesigner
{
    internal CampaignSetup CaptureSetup() => CampaignSetup.Create(Seed.Text, World with { Food = _foodRules },
        _foodPreset, _drafts[..SeatCount], _catalog);

    private void ApplySetup(CampaignSetup? setup, int defaultSeed)
    {
        var world = setup?.World ?? new WorldSettings(ExpandedMap: true, Seasons: true, Ages: new(), Food: new());
        Seed.Text = setup?.Seed ?? defaultSeed.ToString();
        _mapSize.Select(Array.FindIndex(MapChoices, c => c.Size == world.Size && c.ExpandedMap == world.ExpandedMap));
        _nationCount.SetValueNoSignal(world.Nations);
        _geography.Select((int)world.Geography);
        _victory.Select((int)world.Victory);
        _endurance.SetValueNoSignal(world.EnduranceDay);
        _endurance.Visible = world.Victory == VictoryMode.Endurance;
        _spectator.SetPressedNoSignal(world.Spectator);
        _fog.SetPressedNoSignal(world.Reconnaissance);
        _stores.SetPressedNoSignal(world.LocalStores);
        _diplomacy.SetPressedNoSignal(world.Diplomacy);
        _seasons.SetPressedNoSignal(world.Seasons);
        _calmWeather.Disabled = !world.Seasons;
        _calmWeather.SetPressedNoSignal(world.CalmWeather);
        _money.SetPressedNoSignal(world.MonetaryEconomy);
        _communities.SetPressedNoSignal(world.LivingPopulation);
        _legacy.SetPressedNoSignal(world.RoyalLegacy);
        _charters.SetPressedNoSignal(world.CharterVictories);
        _progression = world.Ages;
        AgeSummary();
        _foodRules = world.Food!;
        _foodPreset = setup?.FoodPreset ?? 1;
        _foodButton.Text = "Food · " + _foodRules.Complexity;
        _seat = 0;
        // Supply unique spare slots in case the player increases the nation count.
        FillRoster(setup is null ? _library.Shuffle(Random.Shared) : setup.Nations, 0, _drafts.Length);
    }
}
