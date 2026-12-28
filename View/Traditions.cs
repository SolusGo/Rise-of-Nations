using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal static partial class Art
{
    private enum RoofForm { Gable, Cross, Hip, Steps, Battlements, Dome, Terrace, Bulb, Crown, Buttress, Vault, Pavilions, Pagoda, Pyramid, Sweep, Horns, Setbacks, Sawtooth }
    private enum Front { Balcony, Braces, Logs, Bands, Lancets, Arcade, Turrets, Thatch, Shutters, Bay, Pegs, Screen, Fluting, Finials, Buttresses, Ribbon, Planters }

    private sealed record Tradition(string Name, string Family, RoofForm Form, Front Detail,
        Color Plaster, Color Tile, Color Trim, float Rise);

    // Each style has a unique pair of roof construction and facade treatment.
    // Rise is expressed as a fraction of the half span, before the height limit.
    private static readonly Dictionary<ArchitectureTheme, Tradition> Traditions = new()
    {
        // Mountain timber
        [ArchitectureTheme.Alpine] = new("Alpine Chalet", "Mountain timber", RoofForm.Gable, Front.Balcony,
            new("#deb880"), new("#844528"), new("#5a3429"), .48f),
        [ArchitectureTheme.Tudor] = new("Tudor", "Mountain timber", RoofForm.Cross, Front.Braces,
            new("#f4e6c7"), new("#5a4647"), new("#493127"), .61f),
        [ArchitectureTheme.Fachwerk] = new("Fachwerk", "Mountain timber", RoofForm.Gable, Front.Braces,
            new("#f7e9ca"), new("#bc5532"), new("#6b2f28"), .72f),
        [ArchitectureTheme.Walser] = new("Walser Loghouse", "Mountain timber", RoofForm.Gable, Front.Logs,
            new("#a96a3d"), new("#55534c"), new("#e9c590"), .35f),
        [ArchitectureTheme.BlackForest] = new("Black Forest", "Mountain timber", RoofForm.Hip, Front.Balcony,
            new("#d3be91"), new("#53362e"), new("#753a24"), .70f),
        // Northern Europe
        [ArchitectureTheme.Dutch] = new("Dutch Canal", "Northern Europe", RoofForm.Steps, Front.Bands,
            new("#a24933"), new("#423f45"), new("#f5dfba"), .68f),
        [ArchitectureTheme.Hanseatic] = new("Hanseatic Brick", "Northern Europe", RoofForm.Steps, Front.Lancets,
            new("#a0513c"), new("#39746c"), new("#eec58c"), .54f),
        [ArchitectureTheme.Flemish] = new("Flemish Guildhall", "Northern Europe", RoofForm.Steps, Front.Arcade,
            new("#b99562"), new("#5a5455"), new("#fff2d1"), .74f),
        [ArchitectureTheme.Norman] = new("Norman Keep", "Northern Europe", RoofForm.Battlements, Front.Turrets,
            new("#b8ac91"), new("#566174"), new("#706255"), .42f),
        [ArchitectureTheme.Irish] = new("Irish Cottage", "Northern Europe", RoofForm.Hip, Front.Thatch,
            new("#faf0d9"), new("#c1873b"), new("#33795a"), .51f),
        // Mediterranean coast
        [ArchitectureTheme.Cycladic] = new("Cycladic", "Mediterranean coast", RoofForm.Dome, Front.Shutters,
            new("#fff7df"), new("#306fc9"), new("#4071af"), .43f),
        [ArchitectureTheme.Venetian] = new("Venetian Gothic", "Mediterranean coast", RoofForm.Hip, Front.Lancets,
            new("#e8a484"), new("#b95336"), new("#fceaca"), .35f),
        [ArchitectureTheme.Tuscan] = new("Tuscan", "Mediterranean coast", RoofForm.Hip, Front.Arcade,
            new("#e2b16e"), new("#a44228"), new("#faddb5"), .32f),
        [ArchitectureTheme.Andalusian] = new("Andalusian", "Mediterranean coast", RoofForm.Terrace, Front.Arcade,
            new("#fff5d6"), new("#bd5833"), new("#18867b"), .36f),
        [ArchitectureTheme.Provencal] = new("Provençal", "Mediterranean coast", RoofForm.Gable, Front.Shutters,
            new("#edc590"), new("#c16643"), new("#56879a"), .38f),
        // Eastern Mediterranean & Persia
        [ArchitectureTheme.Byzantine] = new("Byzantine", "Eastern Mediterranean & Persia", RoofForm.Dome, Front.Bands,
            new("#ba6654"), new("#536f70"), new("#f5d19e"), .54f),
        [ArchitectureTheme.Ottoman] = new("Ottoman", "Eastern Mediterranean & Persia", RoofForm.Dome, Front.Bay,
            new("#efdfb9"), new("#65989b"), new("#844832"), .47f),
        [ArchitectureTheme.Persian] = new("Persian Garden", "Eastern Mediterranean & Persia", RoofForm.Bulb, Front.Lancets,
            new("#daa668"), new("#149597"), new("#244e85"), .68f),
        [ArchitectureTheme.Moorish] = new("Moorish", "Eastern Mediterranean & Persia", RoofForm.Crown, Front.Arcade,
            new("#e7c39d"), new("#32837d"), new("#ab5034"), .42f),
        [ArchitectureTheme.Levantine] = new("Levantine", "Eastern Mediterranean & Persia", RoofForm.Hip, Front.Bay,
            new("#e9cc98"), new("#bd4d2e"), new("#597672"), .41f),
        // Africa & Arabia
        [ArchitectureTheme.Sahelian] = new("Sahelian Adobe", "Africa & Arabia", RoofForm.Buttress, Front.Pegs,
            new("#c18355"), new("#945335"), new("#4b3226"), .58f),
        [ArchitectureTheme.Kasbah] = new("Atlas Kasbah", "Africa & Arabia", RoofForm.Crown, Front.Turrets,
            new("#c6754a"), new("#843d2c"), new("#f6cb90"), .60f),
        [ArchitectureTheme.Nubian] = new("Nubian Vault", "Africa & Arabia", RoofForm.Vault, Front.Bands,
            new("#e8a454"), new("#e0c08c"), new("#267b9d"), .48f),
        [ArchitectureTheme.Swahili] = new("Swahili Coast", "Africa & Arabia", RoofForm.Hip, Front.Screen,
            new("#fff1d0"), new("#ae7d44"), new("#633f28"), .56f),
        [ArchitectureTheme.Yemeni] = new("Yemeni Tower", "Africa & Arabia", RoofForm.Terrace, Front.Bands,
            new("#a75c3f"), new("#7e3928"), new("#fff1d5"), .48f),
        // South Asia
        [ArchitectureTheme.Rajput] = new("Rajput", "South Asia", RoofForm.Pavilions, Front.Bay,
            new("#dc9769"), new("#b4432f"), new("#ffe4b4"), .63f),
        [ArchitectureTheme.Mughal] = new("Mughal", "South Asia", RoofForm.Bulb, Front.Arcade,
            new("#fff3db"), new("#b7dbd2"), new("#aa5346"), .59f),
        [ArchitectureTheme.Kerala] = new("Kerala", "South Asia", RoofForm.Pagoda, Front.Braces,
            new("#f2e8cb"), new("#ac4931"), new("#66391f"), .62f),
        [ArchitectureTheme.Bengali] = new("Bengali", "South Asia", RoofForm.Vault, Front.Arcade,
            new("#ae5832"), new("#993925"), new("#edd599"), .49f),
        [ArchitectureTheme.Dravidian] = new("Dravidian", "South Asia", RoofForm.Pyramid, Front.Fluting,
            new("#efc589"), new("#278789"), new("#b74f30"), .77f),
        // East Asia
        [ArchitectureTheme.Machiya] = new("Kyoto Machiya", "East Asia", RoofForm.Sweep, Front.Screen,
            new("#d7b993"), new("#434953"), new("#683d2a"), .44f),
        [ArchitectureTheme.Hanok] = new("Korean Hanok", "East Asia", RoofForm.Sweep, Front.Braces,
            new("#fff1d1"), new("#49596a"), new("#9d5034"), .56f),
        [ArchitectureTheme.Hakka] = new("Hakka Courtyard", "East Asia", RoofForm.Hip, Front.Logs,
            new("#d0a265"), new("#625248"), new("#804526"), .36f),
        [ArchitectureTheme.Jiangnan] = new("Jiangnan", "East Asia", RoofForm.Sweep, Front.Bands,
            new("#fffbed"), new("#363e48"), new("#8798a0"), .33f),
        [ArchitectureTheme.Tibetan] = new("Tibetan Fortress", "East Asia", RoofForm.Terrace, Front.Pegs,
            new("#f4e9cf"), new("#772f2c"), new("#aa482b"), .46f),
        // Southeast Asia & Pacific
        [ArchitectureTheme.Balinese] = new("Balinese Meru", "Southeast Asia & Pacific", RoofForm.Pagoda, Front.Arcade,
            new("#b65f36"), new("#3f352d"), new("#e8b361"), .83f),
        [ArchitectureTheme.Minangkabau] = new("Minangkabau", "Southeast Asia & Pacific", RoofForm.Horns, Front.Braces,
            new("#913f27"), new("#382e35"), new("#edbe5e"), .78f),
        [ArchitectureTheme.Khmer] = new("Khmer", "Southeast Asia & Pacific", RoofForm.Pyramid, Front.Lancets,
            new("#b6a28a"), new("#675b4c"), new("#dfc58c"), .84f),
        [ArchitectureTheme.Thai] = new("Thai Pavilion", "Southeast Asia & Pacific", RoofForm.Pagoda, Front.Finials,
            new("#eee0bd"), new("#277453"), new("#e9b749"), .69f),
        [ArchitectureTheme.Polynesian] = new("Polynesian Fale", "Southeast Asia & Pacific", RoofForm.Vault, Front.Thatch,
            new("#cb8d58"), new("#ac7733"), new("#704023"), .41f),
        // Americas
        [ArchitectureTheme.Pueblo] = new("Pueblo Adobe", "Americas", RoofForm.Terrace, Front.Logs,
            new("#d88d59"), new("#aa5c3c"), new("#305b63"), .63f),
        [ArchitectureTheme.Maya] = new("Maya Revival", "Americas", RoofForm.Pyramid, Front.Bands,
            new("#e1c391"), new("#af4133"), new("#366f68"), .61f),
        [ArchitectureTheme.Inca] = new("Inca Stone", "Americas", RoofForm.Gable, Front.Buttresses,
            new("#918574"), new("#c8a15d"), new("#5e5142"), .58f),
        [ArchitectureTheme.Hacienda] = new("Hacienda", "Americas", RoofForm.Gable, Front.Arcade,
            new("#f6e1ba"), new("#bd593d"), new("#924126"), .29f),
        [ArchitectureTheme.Caribbean] = new("Caribbean Creole", "Americas", RoofForm.Hip, Front.Shutters,
            new("#76c8c1"), new("#b45145"), new("#fff1c8"), .43f),
        // Modern
        [ArchitectureTheme.ArtDeco] = new("Art Deco", "Modern", RoofForm.Setbacks, Front.Fluting,
            new("#f4d39a"), new("#326769"), new("#b88d45"), .72f),
        [ArchitectureTheme.Bauhaus] = new("Bauhaus", "Modern", RoofForm.Terrace, Front.Ribbon,
            new("#f6f2df"), new("#434c5a"), new("#c3452b"), .31f),
        [ArchitectureTheme.Brutalist] = new("Brutalist", "Modern", RoofForm.Setbacks, Front.Buttresses,
            new("#a6a198"), new("#666e70"), new("#d7d4c9"), .52f),
        [ArchitectureTheme.Solarium] = new("Solar Modern", "Modern", RoofForm.Sawtooth, Front.Ribbon,
            new("#e4ddcf"), new("#25536c"), new("#509984"), .46f),
        [ArchitectureTheme.GardenCity] = new("Garden City", "Modern", RoofForm.Terrace, Front.Planters,
            new("#e8dbc1"), new("#4e8160"), new("#8c644a"), .46f),
    };

    internal static string ThemeFamily(ArchitectureTheme theme) =>
        Traditions.TryGetValue(theme, out var style) ? style.Family : "Original";

    private static bool OriginalRoof(ArchitectureTheme theme) =>
        theme is not (ArchitectureTheme.Nordic or ArchitectureTheme.EastAsian) && !Traditions.ContainsKey(theme);
}
