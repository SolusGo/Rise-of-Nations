namespace Sovereign.Core;

public enum MapSize { Small, Standard, Large, Huge }
public enum Geography { ClassicIsland, Continent, Archipelago, IslandRealms }

public sealed record WorldSettings(MapSize Size = MapSize.Standard, int Nations = 3, bool Reconnaissance = false,
    bool LocalStores = false, bool Diplomacy = false, bool HostileStart = false, bool Spectator = false,
    VictoryMode Victory = VictoryMode.Sandbox, int EnduranceDay = 365, Geography Geography = Geography.ClassicIsland,
    bool Seasons = false, bool CalmWeather = false, bool MonetaryEconomy = false, bool LivingPopulation = false,
    [property:System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] AgesSettings? Ages = null,
    [property:System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)] FoodSettings? Food = null,
    [property:System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)] bool ExpandedMap = false,
    [property:System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)] bool RoyalLegacy = false,
    [property:System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)] bool CharterVictories = false)
{
    public const int MaximumNations = 20;
    public const int FoundingPresets = 3;
    public static readonly WorldSettings Standard = new();
    // Saves without ExpandedMap must regenerate their exact terrain, deposits
    // and exploration grid. Only the new-campaign designer opts in by default.
    public float HalfExtent => ExpandedMap ? Size switch
    {
        MapSize.Small => 220, MapSize.Large => 440, MapSize.Huge => 600, _ => 300
    } : OriginalHalfExtent;
    internal float OriginalHalfExtent => Size switch { MapSize.Small => 145, MapSize.Large => 285, MapSize.Huge => 405, _ => 190 };
    [System.Text.Json.Serialization.JsonIgnore]
    public bool SeparateShores => Geography is Geography.Archipelago or Geography.IslandRealms;
    public bool StandardGeometry => !ExpandedMap && Size == MapSize.Standard && Nations == 3 && Geography == Geography.ClassicIsland;
    public int MaxNations => Size switch { MapSize.Small => 4, MapSize.Large => 12, MapSize.Huge => MaximumNations, _ => 8 };
    public string? Problem => Ages?.Problem is string issue ? issue : !Enum.IsDefined(Size) || Nations < 1 || Nations > MaxNations
        ? $"{Size} supports 1–{MaxNations} nations. Choose a larger map or reduce the nation count."
        : !Enum.IsDefined(Geography) ? "Unknown geography."
        : !Enum.IsDefined(Victory) ? "Unknown victory condition."
        : Victory == VictoryMode.Dominion && Nations < 2 ? "Dominion needs at least two nations."
        : Victory == VictoryMode.DiplomaticUnion && (!Diplomacy || Nations < 2) ? "Diplomatic union needs diplomacy and at least two nations."
        : Victory == VictoryMode.Endurance && EnduranceDay is < 30 or > 365000 ? "Endurance ends between days 30 and 365,000." : null;
}
