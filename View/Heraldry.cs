using Godot;
using Sovereign.Core;

namespace Sovereign.View;

// All heraldry uses the same 32-unit grid. Rasterise once per size so the HUD
// can draw an atlas of small, readable pictures without extra scene nodes.
internal static class Heraldry
{
    private static readonly Dictionary<(string, int), Texture2D> Cache = [];

    public static Texture2D Icon(string name, int pixels=22)
    {
        if (Cache.TryGetValue((name,pixels), out var icon)) return icon;
        string Paths(string fill,string path) => $"<path fill='{fill}' d='{path}'/>";
        string Gold(string path) => Paths("url(#gold)",path);
        string Ink(string path) => Paths("#192635",path);
        string Light(string path) => Paths("#fff0ba",path);
        string Sea(string path) => Paths("url(#sea)",path);
        string Roof(string path) => Paths("url(#clay)",path);
        string Ring(int x,int y,int r,string fill) => $"<circle cx='{x}' cy='{y}' r='{r}' fill='{fill}'/>";
        var picture = name switch
        {
            "Food" => Gold("M4 26 L9 29 23 12 21 10Z M17 13 Q11 9 15 2 20 6 17 13 M20 12 Q19 4 27 2 28 9 20 12 M19 15 Q25 10 31 15 25 20 19 15 M12 19 Q6 15 10 8 15 11 12 19 M14 21 Q21 15 26 21 20 25 14 21 M7 25 Q1 21 5 14 10 17 7 25 M9 26 Q15 21 21 26 15 30 9 26"),
            "Wood" => Roof("M3 17 L17 5 27 8 28 16 14 28 5 26Z") +
                Gold("M4 16 L18 4 27 7 13 19Z M6 14 L11 15 25 5 21 4Z")+
                Ring(10,22,7,"#6f3c22")+Ring(10,22,5,"#e8b572")+Ring(10,22,2,"#b3703f")+
                Light("M16 20 L28 10 27 12 16 22Z"),
            "Stone" => Paths("#8795ac","M2 21 L6 12 17 8 24 12 30 24 13 28Z")+
                Paths("#dce4df","M2 21 L6 12 17 8 24 12 11 16Z")+
                Paths("#5a6f82","M11 16 L24 12 30 24 13 28Z")+
                Paths("#a3bac4","M14 25 L20 18 27 20 30 24Z M9 10 L13 4 20 4 23 9 16 7Z"),
            "Iron" => Paths("#7299b3","M1 21 L5 13 20 5 26 7 31 17 14 27Z")+
                Paths("#dcf5fa","M5 13 L20 5 26 7 10 16Z")+
                Paths("#456074","M10 16 L26 7 31 17 14 27Z")+
                Paths("#9dcbd4","M2 20 L6 15 10 17 12 24Z M14 23 L29 14 30 16 14 25Z"),
            "Gold" => Ring(11,21,9,"#ac6022")+Ring(11,19,9,"url(#gold)")+
                Ring(20,14,10,"#975622")+Ring(20,12,10,"url(#gold)")+Ring(20,12,7,"#b87224")+
                Light("M20 4 L22 10 26 12 22 14 20 20 18 14 14 12 18 10Z"),
            "stock" => Gold("M2 10 L16 3 30 10 16 17Z M2 12 L15 19 V31 L2 24Z")+
                Roof("M17 19 L30 12 V24 L17 31Z")+Ink("M9 6 L23 13 20 15 6 8Z M5 18 L12 22 12 24 5 20Z"),
            "search" => Ring(13,13,11,"url(#gold)")+Ring(13,13,8,"#19343b")+
                Gold("M18 21 L21 18 31 27 27 31Z")+Sea("M6 13 Q6 6 14 6 L14 9 Q9 9 9 13Z"),
            "fold" => Light("M1 10 L5 6 16 17 27 6 31 10 16 26Z"),
            "unfold" => Light("M1 22 L5 26 16 15 27 26 31 22 16 6Z"),
            "Tools" or "hammer" => Roof("M3 25 L19 9 23 13 8 30Z")+Gold("M9 6 L14 1 26 9 30 15 25 20 19 13 16 12Z")+
                Light("M10 6 L14 2 26 10 23 12Z M6 25 L17 14 18 15 7 27Z"),
            "Steel" => Paths("#9eb2c5","M1 15 L20 5 29 8 10 19Z M1 21 L10 25 31 13 V18 L10 30 1 26Z")+
                Light("M1 15 L10 19 10 24 1 20Z")+Sea("M10 19 L29 8 V13 L10 24Z"),
            "Fuel" => Roof("M14 1 Q28 10 22 18 L28 12 Q34 28 17 31 0 30 4 15 L9 20 Q7 14 14 1Z")+
                Gold("M16 12 Q15 19 10 23 9 32 18 30 26 27 16 12Z"),
            "Textiles" => Sea("M3 6 L22 3 30 20 11 27Z")+Gold("M3 10 Q2 4 8 4 L16 23 11 28Z M13 25 L30 18 31 23 14 30Z")+
                Ink("M13 7 L15 6 21 20 19 21Z M18 6 L20 5 26 18 24 19Z"),
            "herd" => Light("M1 3 L8 9 14 8 14 14 5 12Z M31 3 L24 9 18 8 18 14 27 12Z")+
                Roof("M5 9 L16 6 27 9 22 25 10 25Z")+Gold("M9 21 H23 V28 L16 31 9 28Z")+
                Ink("M9 13 H13 V16 H9Z M19 13 H23 V16 H19Z M12 24 H14 V27 H12Z M18 24 H20 V27 H18Z"),
            "gate" => Gold("M2 6 H6 V9 H9 V6 H12 V11 H20 V6 H23 V9 H26 V6 H30 V28 H22 V21 Q16 9 10 21 V28 H2Z")+
                Light("M2 11 H30 V14 H2Z")+Ink("M5 16 H8 V21 H5Z M24 16 H27 V21 H24Z"),
            "wall" => Paths("#bac7cb","M1 9 H6 V14 H10 V9 H14 V14 H18 V9 H22 V14 H26 V9 H31 V28 H1Z")+
                Ink("M1 17 H31 V19 H1Z M1 22 H31 V24 H1Z M8 17 H10 V24 H8Z M21 17 H23 V24 H21Z M14 23 H16 V28 H14Z")+
                Gold("M1 27 H31 V30 H1Z"),
            "heal" => Light("M4 8 H28 V28 H4Z")+Sea("M1 10 L16 1 31 10Z")+Roof("M13 12 H19 V16 H23 V22 H19 V26 H13 V22 H9 V16 H13Z"),
            "crew" => Ring(9,12,5,"#e4ba84")+Ring(22,10,6,"#ffdda7")+
                Sea("M0 29 L2 21 9 18 15 21 16 29Z")+Gold("M11 29 L14 19 22 17 30 21 32 29Z")+
                Ink("M17 19 L22 24 26 18 24 28 21 28Z")+Roof("M2 11 L5 6 12 6 16 11Z M13 10 L16 5 24 3 29 8Z"),
            "crown" => Gold("M2 8 L10 14 16 3 22 14 30 8 26 23 6 23Z M6 25 H26 V28 H6Z")+
                Ink("M16 11 L19 16 16 20 13 16Z")+Light("M5 12 L9 16 8 21Z M16 5 L18 10 16 9 14 10Z"),
            "compass" => Ring(16,16,13,"url(#gold)")+Ring(16,16,11,"#1a3442")+
                Gold("M16 0 L19 13 32 16 19 19 16 32 13 19 0 16 13 13Z")+
                Light("M16 0 V16 H0 L13 13Z M16 16 H32 L19 19 16 32Z")+Ring(16,16,2,"#5a351d"),
            "book" => Roof("M2 5 L15 9 30 5 30 26 16 30 2 26Z")+
                Gold("M3 3 L15 7 15 26 3 22Z M17 7 L29 3 29 22 17 26Z")+
                Ink("M6 9 L13 11 13 13 6 11Z M19 11 L26 9 26 11 19 13Z M6 14 L13 16 13 18 6 16Z M19 16 L26 14 26 16 19 18Z"),
            "shield" => Gold("M16 1 L29 6 27 20 23 25 16 30 9 25 5 20 3 6Z")+
                Sea("M16 4 L26 8 24 19 16 26 8 19 6 8Z")+Light("M16 6 L18 13 24 15 18 17 16 24 14 17 8 15 14 13Z"),
            "sword" => Light("M4 2 L12 5 25 21 21 25 5 11Z M28 2 L20 5 7 21 11 25 27 11Z")+
                Gold("M2 18 L5 16 15 26 13 29Z M17 26 L27 16 30 18 19 29Z M1 28 L7 22 10 25 5 31Z M22 25 L25 22 31 28 27 31Z"),
            "road" => Paths("#8998a7","M3 30 L14 4 20 4 29 30Z")+Gold("M2 30 L13 4 15 4 7 30Z M18 4 H20 L30 30 26 30Z")+
                Ink("M12 9 H22 V11 H12Z M9 17 H25 V19 H9Z M8 24 H25 V26 H8Z M15 11 H17 V18 H15Z M19 19 H21 V24 H19Z"),
            "ship" => Roof("M2 21 H31 L24 28 H9Z")+Light("M14 3 V19 H3Z M18 5 L29 18 H18Z")+
                Gold("M15 1 H17 V22 H15Z M17 2 H25 L17 6Z M5 22 H27 L25 24 H7Z")+Sea("M1 28 Q8 25 15 28 T31 28 V31 H1Z"),
            "tower" => Gold("M6 3 H10 V7 H14 V3 H18 V7 H22 V3 H26 V11 L23 14 26 29 H6 L9 14 6 11Z")+
                Ink("M13 29 V22 Q16 17 19 22 V29Z M14 10 H18 V15 H14Z")+Light("M7 10 H25 V12 H7Z"),
            "factory" => Paths("#b6c6c6","M3 14 L12 9 12 15 21 10 21 14 29 12 29 28 3 28Z")+
                Roof("M23 13 L24 2 H28 L29 12Z")+Ink("M6 18 H11 V22 H6Z M14 18 H19 V22 H14Z M22 18 H27 V22 H22Z")+
                Gold("M3 25 H29 V28 H3Z"),
            "market" => Gold("M6 5 H26 L31 15 H1Z M4 15 H7 V27 H4Z M25 15 H28 V27 H25Z M2 24 H30 V29 H2Z")+
                Roof("M6 5 H11 L8 16 H1Z M14 5 H18 L20 16 H12Z M21 5 H26 L31 16 H24Z")+Sea("M9 18 H23 V23 H9Z"),
            "temple" => Gold("M1 11 L16 2 31 11V13 H1Z M5 14 H9 V25 H5Z M14 14 H18 V25 H14Z M23 14 H27 V25 H23Z M2 26 H30 V29 H2Z")+
                Roof("M7 10 L16 5 25 10Z")+Light("M2 26 H30 V27 H2Z"),
            "wind" => Gold("M12 12 L20 12 23 29 H9Z")+Roof("M6 3 L17 13 13 16 2 7Z M29 5 L19 16 16 12 25 1Z M27 26 L16 16 19 13 31 22Z M3 23 L13 13 16 17 6 28Z")+
                Ring(16,14,3,"#ffedac")+Ink("M14 29 V23 H18 V29Z"),
            "mine" => Gold("M3 24 L19 7 24 11 8 29Z")+Paths("#c7d9de","M8 2 Q27 2 30 24 L24 17 16 8Z")+
                Light("M8 2 Q25 0 30 24 L25 12 19 7Z"),
            "tent" => Roof("M2 26 L16 4 30 26Z")+Gold("M5 25 L16 7 26 25Z M11 2 L20 10 22 9 12 1Z")+Ink("M11 26 L16 16 21 26Z"),
            "scroll" => Gold("M5 3 H24 L28 9 H24 V26 L21 29 H4 L1 23 H6Z")+
                Light("M6 3 H26 Q30 5 30 9 H10Z M2 23 H20 L22 28 H5Z")+Ink("M10 12 H21 V14 H10Z M10 17 H19 V19 H10Z"),
            "hall" => Gold("M4 14 H28 V28 H4Z M12 12 V7 L16 2 20 7 V12Z")+
                Sea("M1 16 L6 9 H26 L31 16Z")+Light("M10 16 L16 10 22 16Z")+
                Ink("M6 19 H10 V23 H6Z M22 19 H26 V23 H22Z M13 29 V21 Q16 17 19 21 V29Z"),
            "queue" => Gold("M3 5 H8 V10 H3Z M3 14 H8 V19 H3Z M3 23 H8 V28 H3Z")+
                Light("M12 6 H30 V9 H12Z M12 15 H27 V18 H12Z M12 24 H23 V27 H12Z"),
            _ => Gold("M5 13 H27 V28 H5Z")+Roof("M2 16 L16 3 30 16Z M22 5 H25 V12 H22Z")+
                Light("M1 15 L16 2 31 15 29 16 16 5 3 16Z")+Ink("M13 28 V19 H19 V28Z M7 18 H11 V22 H7Z M21 18 H25 V22 H21Z")
        };
        string svg = $"""
            <svg xmlns="http://www.w3.org/2000/svg" width="{pixels}" height="{pixels}" viewBox="0 0 32 32">
            <defs>
            <linearGradient id="gold" x2="0" y2="100%"><stop stop-color="#fff0ad"/><stop offset="1" stop-color="#c28841"/></linearGradient>
            <linearGradient id="sea" x2="0" y2="100%"><stop stop-color="#b2e3d2"/><stop offset="1" stop-color="#387e81"/></linearGradient>
            <linearGradient id="clay" x2="0" y2="100%"><stop stop-color="#ffb87b"/><stop offset="1" stop-color="#a4402b"/></linearGradient>
            </defs>{picture}</svg>
            """;
        using var bitmap = new Image();
        if (bitmap.LoadSvgFromString(svg, 3) != Error.Ok)
            throw new InvalidOperationException($"Unable to render the {name} HUD icon.");
        bitmap.Resize(pixels,pixels,Image.Interpolation.Lanczos);
        return Cache[(name,pixels)] = ImageTexture.CreateFromImage(bitmap);
    }

    public static void Mark(Node parent,string icon,int size) =>
        parent.AddChild(new TextureRect { Texture=Icon(icon,size), MouseFilter=Control.MouseFilterEnum.Ignore,
            StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered, SizeFlagsVertical=Control.SizeFlags.ShrinkCenter });

    public static string Symbol(BuildingKind kind) => kind switch
    {
        BuildingKind.TownHall => "hall",
        BuildingKind.MeetingHouse => "crew",
        BuildingKind.CivicOffice => "scroll",
        BuildingKind.Pasture => "herd",
        BuildingKind.Granary or BuildingKind.Warehouse => "stock",
        BuildingKind.Clinic or BuildingKind.Hospital => "heal",
        BuildingKind.University => "temple",
        BuildingKind.Forge or BuildingKind.Toolworks => "hammer",
        BuildingKind.CharcoalKiln or BuildingKind.PowerStation => "Fuel",
        BuildingKind.TextileMill => "Textiles",
        BuildingKind.Gate => "gate",
        BuildingKind.Wall => "wall",
        BuildingKind.Farm or BuildingKind.GatheringCamp => "Food",
        BuildingKind.HuntingCamp or BuildingKind.EldersCircle => "tent",
        BuildingKind.LumberCamp or BuildingKind.TreeFarm => "Wood",
        BuildingKind.Foundry => "Steel",
        BuildingKind.Quarry or BuildingKind.IronMine => "mine",
        BuildingKind.Barracks => "sword",
        BuildingKind.Watchtower or BuildingKind.HarbourBeacon => "tower",
        BuildingKind.Dock or BuildingKind.Shipyard => "ship",
        BuildingKind.FreightStation or BuildingKind.Road => "road",
        BuildingKind.Marketplace => "market",
        BuildingKind.Bank => "Gold",
        BuildingKind.Windmill => "wind",
        BuildingKind.School or BuildingKind.HallOfRecords or BuildingKind.PrintingHouse => "book",
        BuildingKind.House or BuildingKind.Farmhouse => "home",
        BuildingKind.Observatory or BuildingKind.ResearchInstitute or BuildingKind.MeridianObservatory => "compass",
        BuildingKind.TerracedReservoir => "temple",
        _ => "factory"
    };
}
