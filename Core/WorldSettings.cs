namespace Sovereign.Core;

public enum MapSize { Small, Standard, Large, Huge }

public sealed record WorldSettings(MapSize Size = MapSize.Standard, int Nations = 3, bool Reconnaissance = false,
    bool LocalStores = false, bool Diplomacy = false, bool HostileStart = false)
{
    public const int MaximumNations = 20;
    public const int FoundingPresets = 3;
    public static readonly WorldSettings Standard = new();
    public float HalfExtent => Size switch { MapSize.Small => 145, MapSize.Large => 285, MapSize.Huge => 405, _ => 190 };
    public bool StandardGeometry => Size == MapSize.Standard && Nations == 3;
    public int MaxNations => Size switch { MapSize.Small => 4, MapSize.Large => 12, MapSize.Huge => MaximumNations, _ => 8 };
    public string? Problem => !Enum.IsDefined(Size) || Nations < 1 || Nations > MaxNations
        ? $"{Size} supports 1–{MaxNations} nations. Choose a larger map or reduce the nation count." : null;
}
