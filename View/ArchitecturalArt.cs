using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal static partial class Art
{
    public static string ThemeName(ArchitectureTheme theme) => Traditions.TryGetValue(theme, out var style)
        ? style.Name : theme == ArchitectureTheme.EastAsian ? "East Asian" : theme.ToString();

    internal static (Color Wall, Color Roof) ThemeColours(ArchitectureTheme theme, Color banner) => theme switch
    {
        ArchitectureTheme.Imperial => (new Color("#dcd6bf"), new Color("#af6040").Lerp(banner, .12f)),
        ArchitectureTheme.Nordic => (new Color("#a28361"), new Color("#4e4a40").Lerp(banner, .16f)),
        ArchitectureTheme.EastAsian => (new Color("#d4c09a"), new Color("#434957").Lerp(banner, .20f)),
        ArchitectureTheme.Gothic => (new Color("#767980"), new Color("#424453").Lerp(banner, .17f)),
        ArchitectureTheme.Frontier => (new Color("#967454"), new Color("#614c3a").Lerp(banner, .10f)),
        ArchitectureTheme.Mercantile => (new Color("#c0a97d").Lerp(banner, .21f), new Color("#685446").Lerp(banner, .22f)),
        _ when Traditions.TryGetValue(theme, out var style) => (style.Plaster, style.Tile.Lerp(banner, .065f)),
        _ => (Linen, new Color("#865341").Lerp(banner, .15f))
    };

    private static void ArchitectureDetails(Node3D model, BuildingKind kind, int level, ArchitectureTheme theme,
        Color national, Color wall, Color roof)
    {
        // Ornament follows the real structure's proportions. The door and navigation envelope stay fixed.
        var proportions = kind switch
        {
            BuildingKind.House => new Vector3(3.35f, level >= 4 ? 3.55f : 2, 2.8f),
            BuildingKind.TownHall => new Vector3(7.5f, 3.75f, 5),
            BuildingKind.Watchtower => new Vector3(2.92f, 5.5f, 2.4f),
            BuildingKind.Barracks => new Vector3(4.75f, 2.45f, 3.65f),
            BuildingKind.Warehouse => new Vector3(4.2f, 2.65f, 3.6f),
            // The market builds its own themed frame below the sloping canvas.
            BuildingKind.Farmhouse => new Vector3(3.8f, 2.24f, 3.0f),
            BuildingKind.MeetingHouse => new Vector3(4.25f, 2.4f, 3.5f),
            BuildingKind.CivicOffice => new Vector3(4.55f, 2.65f, 3.4f),
            BuildingKind.School => new Vector3(4.65f, 2.46f, 3.52f),
            BuildingKind.University => new Vector3(6.25f, 3.32f, 4.25f),
            BuildingKind.ResearchInstitute => new Vector3(7.28f, 4.1f, 5.3f),
            BuildingKind.Dock => new Vector3(3.65f, 2.16f, 3.30f),
            BuildingKind.Shipyard => new Vector3(4.95f, 2.65f, 3.85f),
            BuildingKind.Foundry => new Vector3(5.2f, 3.2f, 3.9f),
            BuildingKind.PowerStation => new Vector3(5.6f, 3.2f, 3.9f),
            BuildingKind.CharcoalKiln or BuildingKind.Toolworks or BuildingKind.TextileMill => new Vector3(4.25f, 2.2f, 3.25f),
            BuildingKind.FreightStation => new Vector3(6.1f, 2.4f, 3.85f),
            BuildingKind.Gate => new Vector3(2.30f, 3.38f, 1.12f),
            _ => Vector3.Zero
        };
        if (proportions == Vector3.Zero) return;
        float width = proportions.X, eaves = proportions.Y, depth = proportions.Z;
        float face = depth * .5f + .045f;
        bool hall = kind == BuildingKind.TownHall, tower = kind == BuildingKind.Watchtower,
            gate = kind == BuildingKind.Gate;
        float floor = tower ? 4.7f : .18f;
        if (Traditions.TryGetValue(theme, out var style))
        {
            if (tower) { eaves = 6.35f; width = depth = 2.50f; }
            if (gate)
            {
                // Nothing below the lintel may enter the portcullis opening.
                Box(model,new(2.61f,.115f,1.29f),new(0,3.44f,0),style.Trim);
                RegionalRoof(model,style,1.68f,1.04f,3.47f,roof,.87f);
                return;
            }
            RegionalRoof(model, style, width, depth, eaves, roof, hall ? 2.29f : tower ? 1.42f : 2.1f);
            RegionalFront(model, style, width, depth, floor, eaves, wall, roof, hall);
            return;
        }
        Color trim = wall.Lightened(.25f);
        switch (theme)
        {
            case ArchitectureTheme.Imperial:
                Box(model, new(width + .34f, .15f, depth + .32f), new(0, eaves - .096f, 0), trim.Darkened(.18f));
                for (int side = -1; side <= 1; side += 2)
                {
                    float x = side * width * .39f, height = eaves - floor;
                    Box(model, new(.20f, height, .21f), new(x, floor + height * .5f, face), trim);
                    Box(model, new(.34f, .12f, .33f), new(x, eaves, face), new Color("#bf9e52"));
                }
                Box(model, new(width, .13f, .12f), new(0, eaves + .06f, face), new Color("#c2a565"));
                break;
            case ArchitectureTheme.Nordic:
                Roof(model, width + .38f, depth + .74f, width * .5f, new(0, eaves + (tower ? .82f : .05f), 0), roof);
                Box(model, new(.19f, .22f, depth + 1.05f), new(0, eaves + width * .50f + (tower ? .82f : .05f), 0), Wood);
                if (!gate)
                {
                    for (int side = -1; side <= 1; side += 2)
                        Box(model, new(.19f, .19f, depth + .43f), new(side * width * .48f, eaves + .24f, 0), Wood.Darkened(.22f));
                }
                Cone(model, .17f, 0, .7f, new(0, eaves + width * .50f + .24f, face - .04f), national.Darkened(.22f));
                break;
            case ArchitectureTheme.EastAsian:
                SweptRoof(model, width + 1, depth + .98f, width * .32f, new(0, eaves + (tower ? .72f : .1f), 0), roof);
                Box(model, new(width + 1, .18f, .18f), new(0, eaves + width * .32f + (tower ? .72f : .1f), 0), roof.Lightened(.25f));
                if (hall || tower || gate)
                    SweptRoof(model, width * .75f, depth * .71f, width * .27f,
                        new(0, eaves + width * .32f + .62f, 0), roof.Lightened(.14f));
                for (int side = -1; side <= 1; side += 2)
                    Box(model, new(.16f, .43f, .19f), new(side * width * .38f, eaves - .12f, face), new Color("#a04f3c"));
                break;
            case ArchitectureTheme.Gothic:
                for (int side = -1; side <= 1; side += 2)
                {
                    float height = (eaves - floor) * .85f;
                    Box(model, new(.29f, height, .27f), new(side * width * .42f, floor + height * .5f, face), wall.Darkened(.27f));
                    float spire = hall || tower ? 2.5f : 1.64f;
                    Box(model, new(.5f, eaves + .46f - floor, .53f), new(side * width * .47f, (eaves + .46f + floor) / 2, face), wall);
                    Cone(model, .48f, 0, spire, new(side * width * .47f, eaves + .46f + spire / 2, face), roof);
                }
                if (!gate) Cone(model, .45f, 0, .86f, new(0, eaves + .2f, face - .65f), roof);
                break;
            case ArchitectureTheme.Frontier:
                for (int side = -1; side <= 1; side += 2)
                {
                    for (float row = floor + .15f; row < eaves; row += .43f)
                        Box(model, new(.38f, .17f, .33f), new(side * width * .5f, row, face - .10f), Wood.Lightened(.15f));
                }
                Box(model, new(width + .31f, .15f, .24f), new(0, eaves, face), Wood.Darkened(.29f));
                if (!tower && !gate)
                    for (int end = -1; end <= 1; end += 2)
                        Box(model, new(.22f, .19f, depth + .82f), new(end * width * .29f, eaves + width * .18f, 0), Wood.Lightened(.15f));
                break;
            case ArchitectureTheme.Mercantile:
                if (tower || gate)
                    Box(model, new(width, .18f, .21f), new(0, eaves - .33f, face), national);
                else
                    for (int bay = -1; bay <= 1; bay += 2)
                    {
                        float x = bay * width * .27f;
                        for (int stripe = -2; stripe <= 2; stripe++)
                            Box(model, new(width * .084f, .16f, .84f), new(x + stripe * width * .084f, eaves * .72f, face + .36f),
                                stripe % 2 == 0 ? national : trim);
                        Roof(model, width * .41f, .92f, .55f, new(x, eaves + .09f, face - .10f), bay < 0 ? national : trim);
                        Box(model, new(width * .28f, .13f, .10f), new(x, eaves * .83f, face), roof);
                    }
                break;
            default:
                if (!gate)
                {
                    Box(model, new(width + .18f, .09f, .13f), new(0, eaves, face), new Color("#bf7657"));
                    if (kind is BuildingKind.House or BuildingKind.Farmhouse)
                        Box(model, new(.64f, .13f, .39f), new(-.77f, .13f, face), Stone.Lightened(.28f));
                }
                break;
        }
    }

    private static void SweptRoof(Node3D model, float width, float depth, float height, Vector3 at, Color roof)
    {
        // Share geometry across all banners. The roof tint is part of the
        // opaque building batch, including its lighter edges.
        var key = ("swept", new Vector3(width, height, depth));
        if (Shapes.TryGetValue(key, out var existing))
        {
            Part(model, existing, at, roof);
            return;
        }
        using var mesh = new SurfaceTool();
        mesh.Begin(Mesh.PrimitiveType.Triangles);
        Vector3 Edge(float x, float z)
        {
            float edge = MathF.Abs(z);
            return new Vector3(x * width * .5f, height * ((1 - edge) * (1 - edge) + edge * MathF.Pow(MathF.Abs(x), 3) * .27f),
                z * depth * .5f);
        }
        for (int y = -4; y < 4; y++)
        for (int x = -4; x < 4; x++)
        {
            float p = x / 4f, q = y / 4f;
            var a = Edge(p, q);
            var b = Edge(p + .25f, q);
            var c = Edge(p + .25f, q + .25f);
            var d = Edge(p, q + .25f);
            Color tone = Colors.White.Darkened((x + 4) % 3 * .055f);
            Triangle(mesh, a, b, c, tone);
            Triangle(mesh, a, c, d, tone);
        }
        var swept = mesh.Commit();
        Shapes.Add(key, swept);
        Part(model, swept, at, roof);
    }
}
