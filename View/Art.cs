using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal static partial class Art
{
    private static readonly Dictionary<(Color, bool), StandardMaterial3D> Materials = [];
    private static readonly Dictionary<(string, Vector3), Mesh> Shapes = [];
    public static readonly Color Linen = new("#d2baa0");
    public static readonly Color Wood = new("#6f4c3c");
    public static readonly Color Stone = new("#7b827b");
    public static readonly Color Dark = new("#293638");

    public static StandardMaterial3D Paint(Color color, bool vertexColor = false)
    {
        if (!Materials.TryGetValue((color, vertexColor), out var material))
        {
            material = new StandardMaterial3D { AlbedoColor = color, Roughness = 0.94f, VertexColorUseAsAlbedo = vertexColor };
            Materials.Add((color, vertexColor), material);
        }
        return material;
    }

    public static StandardMaterial3D VertexPaint(bool transparent = false, bool unshaded = false) => new()
    {
        VertexColorUseAsAlbedo = true, Roughness = 0.99f,
        Transparency = transparent ? BaseMaterial3D.TransparencyEnum.Alpha : BaseMaterial3D.TransparencyEnum.Disabled,
        ShadingMode = unshaded ? BaseMaterial3D.ShadingModeEnum.Unshaded : BaseMaterial3D.ShadingModeEnum.PerPixel,
        CullMode = BaseMaterial3D.CullModeEnum.Disabled
    };

    public static void Box(Node3D parent, Vector3 size, Vector3 at, Color color, float turn = 0) =>
        Part(parent, Shape("box", size), at, color, turn);

    public static void Cone(Node3D parent, float radius, float top, float height, Vector3 at, Color color) =>
        Part(parent, Shape("cone", new Vector3(radius, top, height)), at, color);

    public static void Roof(Node3D parent, float width, float depth, float height, Vector3 at, Color color, float turn = 0)
    {
        var mesh = Shape("roof", new Vector3(width, height, depth));
        var pose = new Transform3D(new Basis(Vector3.Up, turn), at);
        if (parent is not BuildingParts batch || !batch.Collect(mesh, pose, color, 2))
            parent.AddChild(new MeshInstance3D { Mesh = mesh, Transform = pose, MaterialOverride = Paint(color, true) });
        Color oak = Wood.Darkened(.31f);
        Box(parent, new(.17f, .15f, depth + .18f), at + Vector3.Up * height, color.Lightened(.17f), turn);
        for (int side = -1; side <= 1; side += 2)
        {
            Box(parent, new(.105f, .135f, depth + .09f), pose * new Vector3(side * width * .5f, -.015f, 0), oak, turn);
            for (int end = -1; end <= 1; end += 2)
            {
                float edge = end * (depth * .5f + .026f);
                Beam(parent, pose * new Vector3(side * width * .507f, -.02f, edge),
                    pose * new Vector3(0, height, edge), .12f, oak);
            }
        }
    }

    public static void Part(Node3D parent, Mesh mesh, Vector3 p, Color color, float turn = 0)
    {
        if (parent is BuildingParts batch && batch.Collect(mesh, p, color, turn)) return;
        parent.AddChild(new MeshInstance3D { Mesh = mesh, MaterialOverride = Paint(color), Position = p, Rotation = new Vector3(0, turn, 0) });
    }

    public static Mesh Shape(string shape, Vector3 size)
    {
        if (Shapes.TryGetValue((shape, size), out var shared))
            return shared;
        Mesh mesh = shape switch
        {
            "box" => new BoxMesh { Size = size },
            "scaffold" => BuildingParts.Scaffold(size),
            "dressed" => DressedBlock(size),
            "cooperage" => Cooperage(),
            "trailing" => TrailingLeaves(size),
            "pantiles" => Pantiles(size),
            "turned" => new CylinderMesh { BottomRadius = size.X, TopRadius = size.Y, Height = size.Z,
                RadialSegments = size.X > .65f ? 32 : 16, Rings = 0 },
            "reed" => ReedCourses(size),
            "sailcloth" => StallCover(false),
            "sailcloth-close" => StallCover(true),
            "fruit" => new SphereMesh { Radius = size.X, Height = size.Y, RadialSegments = 6, Rings = 2 },
            "fruit-close" => new SphereMesh { Radius = size.X, Height = size.Y, RadialSegments = 10, Rings = 5 },
            "thatch" => new CylinderMesh { BottomRadius = size.X, TopRadius = size.Y, Height = size.Z, RadialSegments = 28, Rings = 1 },
            "cone" => new CylinderMesh { BottomRadius = size.X, TopRadius = size.Y, Height = size.Z, RadialSegments = 7, Rings = 0 },
            "wheat" => Wheat(),
            "stone" => new SphereMesh { Radius = 1, Height = 1.45f, RadialSegments = 5, Rings = 2, IsHemisphere = false },
            _ => Gable(size)
        };
        Shapes.Add((shape, size), mesh);
        return mesh;
    }

    private static Mesh Gable(Vector3 s)
    {
        var a = new Vector3(-s.X / 2, 0, -s.Z / 2);
        var b = new Vector3(s.X / 2, 0, -s.Z / 2);
        var c = new Vector3(0, s.Y, -s.Z / 2);
        var d = a + new Vector3(0, 0, s.Z);
        var e = b + new Vector3(0, 0, s.Z);
        var f = c + new Vector3(0, 0, s.Z);
        var mesh = new SurfaceTool();
        mesh.Begin(Mesh.PrimitiveType.Triangles);
        Triangle(mesh, a, b, c, Colors.White);
        Triangle(mesh, e, d, f, Colors.White);
        Triangle(mesh, d, a, c, Colors.White.Darkened(0.11f));
        Triangle(mesh, d, c, f, Colors.White.Darkened(0.11f));
        Triangle(mesh, b, e, f, Colors.White.Darkened(0.11f));
        Triangle(mesh, b, f, c, Colors.White.Darkened(0.11f));
        // Tile courses are shaded on the shared roof surface. Keep a
        // continuous silhouette at a distance instead of subpixel gaps.
        return mesh.Commit();
    }

    public static void Triangle(SurfaceTool mesh, Vector3 a, Vector3 b, Vector3 c, Color color)
    {
        var normal = (c - a).Cross(b - a).Normalized();
        mesh.SetColor(color.SrgbToLinear());
        mesh.SetNormal(normal);
        mesh.AddVertex(a);
        mesh.AddVertex(b);
        mesh.AddVertex(c);
    }

    public static Node3D BuildingModel(BuildingKind kind, Color banner, Texture2D flag, int level = 1,
        ArchitectureTheme theme = ArchitectureTheme.Mediterranean, Dictionary<StructureKey, ArrayMesh>? cache = null, int era=0)
    {
        cache ??= [];
        var model = new BuildingParts();
        var key = new StructureKey(kind, level, banner, theme, false,era);
        // Houses have no moving parts or separate flags. Avoid rebuilding
        // their trim lists on the first zoom into a large settlement.
        if (kind == BuildingKind.House && cache.TryGetValue(key, out var house))
        {
            model.Install(house);
            return model;
        }
        var (pale, roof) = ThemeColours(theme, banner);
        if(era>0&&PeriodArchitecture(model,kind,era,theme,banner,pale,roof,flag))
        {
            if (Traditions.TryGetValue(theme, out var tradition))
                RegionalPeriod(model, tradition, kind, era, pale, roof);
            model.Finish(cache,key);
            return model;
        }
        switch (kind)
        {
            case BuildingKind.TownHall:
                Box(model, new(9, 0.55f, 6.8f), new(0, 0.18f, 0), Stone);
                Box(model, new(7.5f, 3.5f, 5), new(0, 2, 0), level == 1 ? pale.Darkened(.22f) : pale);
                if (OriginalRoof(theme))
                    Roof(model, 8.3f, 5.8f, 2, new(0, 3.75f, 0), roof);
                HallDetails(model, banner, pale, roof, theme);
                Box(model, new(1.12f, 1.75f, 0.15f), new(0, 1.25f, 2.57f), Dark);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    Box(model, new(0.62f, 0.95f, 0.12f), new(sign * 2.4f, 2.55f, 2.55f), Dark);
                    Box(model, new(0.32f, 2.8f, 0.32f), new(sign * 1.5f, 1.65f, 3), Wood);
                    Box(model, new(0.75f, 1.55f, 0.12f), new(sign * 1.46f, 2.69f, 3.29f), banner);
                }
                for (int i = -2; i <= 2; i++)
                {
                    Box(model, new(0.97f, 0.16f, 0.07f), new(i * 1.55f, 0.49f, 3.43f), Stone.Darkened(0.27f));
                    Box(model, new(0.09f, 3.23f, 0.1f), new(i * 1.42f, 2.10f, -2.54f), Wood);
                }
                Box(model, new(7.6f, 0.15f, 0.12f), new(0, 3.63f, -2.53f), Wood.Darkened(0.26f));
                Box(model, new(1.65f, 0.14f, 0.55f), new(0, 0.3f, 3.55f), Stone.Lightened(0.12f));
                Flag(model, flag, new(0, theme == ArchitectureTheme.Nordic ? 10f : 8.66f, .52f));
                if (level >= 2) CivicLevels(model, level, banner, hall: true);
                break;
            case BuildingKind.House:
                HouseModel(model, level, pale, roof, banner, theme);
                break;
            case BuildingKind.Farm:
                var crops = new BuildingParts();
                crops.Name = "Crops";
                crops.Position = new Vector3(0, 0.22f, 0);
                model.AddChild(crops);
                Box(model, new(6.2f, 0.17f, 4.8f), new(0, 0.055f, 0), new("#80613b"));
                for (int i = 0; i < 7; i++)
                {
                    Box(model, new(0.47f, 0.15f, 4.4f), new(i * 0.83f - 2.49f, 0.17f, 0), new("#67462d"));
                }
                Part(crops, Shape("wheat", Vector3.One), default, Colors.White);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    Box(model, new(.11f, .57f, 4.45f), new(sign * 3.08f, .31f, 0), Wood.Darkened(.25f));
                    for (int i = -2; i <= 2; i++)
                        Box(model, new(.16f, .79f, .18f), new(sign * 3.10f, .37f, i * .97f), Wood);
                }
                break;
            case BuildingKind.TreeFarm:
                // Low potting shed, timber seed trays and nursery rows.
                Shed(model, 2.25f, 2.55f, 1.45f, Wood, new Color("#547965"));
                for (int side = -1; side <= 1; side += 2)
                {
                    Box(model, new(.84f, .25f, 3.24f), new(side * 1.64f, .14f, 0), Wood);
                    Box(model, new(.72f, .09f, 3.08f), new(side * 1.64f, .29f, 0), new("#554331"));
                    for (int i = 0; i < 4; i++)
                    {
                        float z = .74f * i - 1.12f;
                        float h = .48f + .09f * i;
                        Cone(model, .05f, .03f, .4f, new(side * 1.64f, .49f, z), Wood.Darkened(.25f));
                        Cone(model, .32f, .025f, h, new(side * 1.64f, .54f + h * .5f, z), new("#5d914b"));
                        Cone(model, .24f, .01f, h * .84f, new(side * 1.64f, .75f + h * .5f, z), new("#8dbb56"));
                    }
                }
                break;
            case BuildingKind.LumberCamp:
                Shed(model, 2.6f, 2.2f, 1.6f, Wood, roof);
                for (int i = 0; i < 5; i++)
                    Box(model, new(0.38f, 0.34f, 2.3f), new(i % 3 * 0.41f - 2.15f, 0.18f + i / 3 * 0.29f, 0.48f), new("#ad7c4b"), -0.22f);
                break;
            case BuildingKind.Quarry:
                Box(model, new(4.4f, 0.45f, 3.5f), new(0, 0.15f, 0), Stone);
                Box(model, new(1.1f, 0.7f, 1.1f), new(-1.4f, 0.68f, 0.8f), new("#bbbea9"));
                Box(model, new(1, 0.95f, 0.95f), new(1.05f, 0.73f, -0.89f), new("#a2a894"));
                Box(model, new(0.37f, 3.2f, 0.4f), new(-0.85f, 1.74f, -0.95f), Wood);
                Box(model, new(3.25f, 0.25f, 0.43f), new(0.25f, 3.23f, -0.95f), Wood);
                Box(model, new(0.09f, 2.3f, 0.09f), new(1.47f, 2, -0.95f), Dark);
                break;
            case BuildingKind.IronMine:
                Cone(model, 2.65f, 0.5f, 2.9f, new(0, 1.22f, -0.38f), Dark);
                Box(model, new(1.64f, 1.77f, 0.31f), new(0, 0.93f, 1.72f), Wood);
                Box(model, new(1.24f, 1.35f, 0.35f), new(0, 0.74f, 1.89f), new("#1d2526"));
                for (int sign = -1; sign <= 1; sign += 2)
                    Box(model, new(0.11f, 0.12f, 2.6f), new(sign * 0.43f, 0.14f, 1.5f), new("#a27561"));
                break;
            case BuildingKind.Warehouse:
                Shed(model, 4.2f, 3.6f, 2.65f, pale.Darkened(.16f), roof, theme);
                for (int i = 0; i < 3; i++)
                    Box(model, new(0.7f, 0.7f, 0.73f), new(i % 2 * .74f - 1.64f, .39f + i / 2 * .71f, 2.22f), Wood);
                Flag(model, flag, new(1.91f, 2.75f, -.68f));
                break;
            case BuildingKind.Marketplace:
                Box(model, new(4.7f, .51f, 3.6f), new(0, -.025f, 0), Linen);
                for (int i = -1; i <= 1; i++)
                {
                    Box(model, new(1.05f, .86f, 1.42f), new(i * 1.52f, .65f, .55f), Wood);
                    Box(model, new(.17f, 2.58f, .18f), new(i * 1.52f, 1.495f, -1.12f), Wood);
                    MarketStall(model, i, banner, pale, roof);
                }
                Flag(model, flag, new(-2.04f, 2.88f, -1.13f));
                break;
            case BuildingKind.Barracks:
                Shed(model, 4.75f, 3.65f, 2.45f, pale.Darkened(.18f), roof, theme);
                for (int side = -1; side <= 1; side += 2)
                {
                    Box(model, new(.65f, 1.28f, .11f), new(side * 1.3f, 1.26f, 1.91f), banner);
                    Box(model, new(.89f, .09f, .16f), new(side * 1.3f, 1.91f, 1.92f), Wood);
                }
                Flag(model, flag, new(2.24f, 2.57f, -1.2f));
                Box(model, new(1.3f, 0.1f, 1.55f), new(1.45f, 0.13f, 2.26f), Stone);
                break;
            case BuildingKind.Watchtower:
                Box(model, new(2.14f, 4.8f, 2.14f), new(0, 2.43f, 0), Stone.Lerp(pale, .38f));
                Box(model, new(2.4f, .45f, 2.4f), new(0, .24f, 0), Stone.Darkened(.18f));
                Box(model, new(.7f, 1.44f, .12f), new(0, .81f, 1.08f), Wood.Darkened(.34f));
                for (int post = -1; post <= 1; post += 2)
                {
                    Box(model, new(.18f, .78f, .13f), new(post * .54f, 3.28f, 1.08f), Dark);
                    var towerPane = new Vector3(post * .78f, 5.66f, 1.28f);
                    Box(model, new(.51f, .58f, .11f), towerPane, Dark);
                    model.Pane(towerPane + Vector3.Back * .055f, .51f, .58f);
                    Box(model, new(.21f, 4.6f, .23f), new(post * 1.01f, 2.46f, 1.02f), pale.Darkened(.23f));
                }
                Box(model, new(2.92f, 0.5f, 2.92f), new(0, 4.95f, 0), Wood);
                Box(model, new(2.5f, 1.33f, 2.5f), new(0, 5.7f, 0), pale);
                if (OriginalRoof(theme))
                    Roof(model, 3.22f, 3.08f, 1.43f, new(0, 6.35f, 0), roof);
                Box(model, new(0.68f, 1.1f, 0.13f), new(0, 5.48f, 1.29f), banner);
                if (Traditions.ContainsKey(theme))
                    Cone(model, .09f, .074f, 1.04f, new(0, 6.86f, 0), Brass);
                Flag(model, flag, new(0, 7.35f, 0));
                break;
            case BuildingKind.Farmhouse:
                Shed(model, 3.8f, 3.0f, 2.24f, new Color("#c5a675"), new Color("#766043"), theme);
                Box(model, new Vector3(1.13f, .56f, .82f), new(1.31f, .32f, 1.56f), Wood);
                for (int i = 0; i < 3; i++)
                    Cone(model, .25f, .258f, .51f, new(-1.4f + i * .45f, .26f, 1.97f), new Color("#b99b62"));
                Flag(model, flag, new(-1.66f, 2.40f, -.5f));
                break;
            case BuildingKind.MeetingHouse:
                Shed(model, 4.25f, 3.50f, 2.4f, Linen, roof, theme);
                Box(model, new(.96f, 2.2f, .9f), new(-1.37f, 2.59f, -.72f), Stone);
                Cone(model, .72f, 0, 1.4f, new(-1.37f, 4.35f, -.72f), roof);
                Box(model, new(.41f, .82f, .12f), new(1.21f, 1.49f, 1.79f), banner);
                Flag(model, flag, new(1.79f, 1.7f, .06f));
                break;
            case BuildingKind.CivicOffice:
                Shed(model, 4.55f, 3.4f, 2.65f, pale.Darkened(.07f), roof, theme);
                for (int i = -1; i <= 1; i += 2)
                {
                    Box(model, new(.21f, 2.12f, .24f), new(i * 1.59f, 1.18f, 1.75f), Stone.Lightened(.2f));
                    Box(model, new(.56f, .68f, .11f), new(i * 1.12f, 1.59f, 1.75f), Dark);
                }
                Flag(model, flag, new(1.58f, 2.89f, -.48f));
                if (level >= 2) CivicLevels(model, level, banner, hall: false);
                break;
            case BuildingKind.Pasture:
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int row = 0; row < 2; row++)
                    {
                        float y = .24f + .27f * row;
                        Box(model, new(.11f, .11f, 4.6f), new(side * 3.01f, y, 0), Wood);
                        Box(model, new(2.24f, .11f, .11f), new(side * 1.94f, y, 2.27f), Wood);
                    }
                    for (int post = -2; post <= 2; post++)
                        Box(model, new(.15f, 1.21f, .15f), new(side * 3.01f, .105f, post * 1.13f), Wood.Darkened(.22f));
                    Box(model, new(.16f, 1.21f, .16f), new(side * .82f, .105f, 2.27f), Wood.Darkened(.22f));
                }
                Box(model, new(5.84f, .37f, .15f), new(0, .25f, -2.28f), Wood);
                var herd = new Node3D { Name = "Herd" };
                model.AddChild(herd);
                for (int i = 0; i < 5; i++)
                {
                    var sheep = new Node3D();
                    herd.AddChild(sheep);
                    GrazingSheep(sheep);
                }
                break;
            case BuildingKind.Windmill:
                Shed(model, 3.35f, 3.55f, 2.65f, pale, roof);
                Cone(model, 1.25f, .75f, 2.2f, new(0, 3.48f, -.23f), Stone);
                Cone(model, 1.06f, 0, 1.2f, new(0, 5.07f, -.23f), roof);
                var sails = new Node3D { Name = "Sails", Position = new Vector3(0, 3.68f, 1.97f) };
                model.AddChild(sails);
                for (int i = 0; i < 4; i++)
                {
                    var blade = new Node3D { Rotation = new Vector3(0, 0, i * Mathf.Pi / 2) };
                    sails.AddChild(blade);
                    Box(blade, new(.10f, 2.22f, .11f), new(0, 1.04f, 0), Wood);
                    Box(blade, new(.41f, 1.22f, .034f), new(.2f, 1.48f, 0), Linen.Darkened(.08f));
                    Box(blade, new(.037f, 1.26f, .055f), new(.412f, 1.48f, 0), Wood);
                    for (int rib = 0; rib < 5; rib++)
                        Box(blade, new(.49f, .035f, .06f), new(.2f, .88f + .3f * rib, .015f), Wood.Lightened(.07f));
                }
                Box(sails, new(.36f, .36f, .34f), new(0, 0, .08f), Wood);
                break;
            case BuildingKind.School:
                Shed(model, 4.65f, 3.52f, 2.46f, pale, roof, theme);
                Box(model, new(1.02f, .92f, .10f), new(-1.26f, 1.35f, 1.79f), Dark);
                Box(model, new(1.02f, .92f, .10f), new(1.26f, 1.35f, 1.79f), Dark);
                Flag(model, flag, new(2.13f, 1.8f, -.80f));
                break;
            case BuildingKind.University:
            case BuildingKind.ResearchInstitute:
                bool institute = kind == BuildingKind.ResearchInstitute;
                Shed(model, institute ? 7.28f : 6.25f, institute ? 5.3f : 4.25f, institute ? 4.1f : 3.32f, pale, roof, theme);
                Box(model, new(3.15f, .15f, .92f), new(0, .2f, 2.11f), Stone);
                CivicLevels(model, 4, banner, hall: false);
                for (int side = -1; side <= 1; side += 2)
                    Flag(model, flag, new(side * 2.68f, 3.01f, -1.03f));
                break;
            case BuildingKind.Dock:
            case BuildingKind.Shipyard:
                bool yard = kind == BuildingKind.Shipyard;
                Shed(model, yard ? 4.95f : 3.65f, yard ? 3.85f : 3.30f, yard ? 2.65f : 2.16f, Wood.Lightened(.16f), roof, theme);
                for (int i = -2; i <= 2; i++)
                    Box(model, new(.62f, .15f, 1.52f), new(i * .64f, .19f, 2.06f), Wood.Lightened(.28f));
                PortCrane(model, yard);
                Flag(model, flag, new(1.51f, 2.81f, -.93f));
                break;
            case BuildingKind.CharcoalKiln:
            case BuildingKind.Foundry:
            case BuildingKind.Toolworks:
            case BuildingKind.TextileMill:
            case BuildingKind.PowerStation:
            {
                bool power = kind == BuildingKind.PowerStation;
                bool foundry = kind == BuildingKind.Foundry || power;
                bool kiln = kind == BuildingKind.CharcoalKiln;
                Color brick = new Color(power ? "#725049" : kiln ? "#765b4c" : "#946954");
                Shed(model, power ? 5.6f : foundry ? 5.2f : 4.25f, foundry ? 3.9f : 3.25f, foundry ? 3.2f : 2.2f, brick, roof.Darkened(.15f), theme);
                if (power)
                {
                    Color copper = new("#b57a48");
                    Box(model, new(1.46f, .35f, 1.85f), new(1.85f, 3.87f, -.65f), Dark);
                    for (int i = -1; i <= 1; i++)
                    {
                        float z = -.65f + i * .62f;
                        Box(model, new(1.22f, .58f, .4f), new(1.85f, 4.31f, z), new Color("#467372"));
                        Box(model, new(1.36f, .11f, .48f), new(1.85f, 4.68f, z), copper);
                        for (int side = -1; side <= 1; side += 2)
                        {
                            float x = 1.85f + side * .41f;
                            Box(model, new(.12f, .57f, .12f), new(x, 4.97f, z), Stone.Lightened(.35f));
                            Box(model, new(.22f, .09f, .22f), new(x, 5.12f, z), copper);
                        }
                    }
                    for (int side = -1; side <= 1; side += 2)
                        Box(model, new(.07f, .07f, 1.57f), new(1.85f + side * .41f, 5.28f, -.65f), copper);
                }
                float stack = ChimneyHeight(kind);
                Box(model, new(.77f, stack, .77f), new(-1.48f, stack / 2, -.91f), brick.Darkened(.20f));
                Box(model, new(.92f, .21f, .90f), new(-1.48f, stack, -.91f), Stone.Darkened(.28f));
                Box(model, new(.57f, .08f, .56f), new(-1.48f, stack + .11f, -.91f), new Color("#211e1c"));
                Box(model, new(.80f, .18f, .80f), new(-1.48f, stack - .54f, -.91f), Stone);
                if (power)
                {
                    for (int stripe = 0; stripe < 2; stripe++)
                        Box(model, new(.80f, .34f, .80f), new(-1.48f, stack - 1.22f - stripe * .7f, -.91f), new Color("#dfc7a3"));
                    Box(model, new(1.2f, .32f, .18f), new(.12f, 2.03f, 2.02f), Dark);
                    for (int pane = -1; pane <= 1; pane++)
                        Box(model, new(.27f, .22f, .08f), new(.12f + pane * .35f, 2.03f, 2.13f), new Color("#f2b850"));
                }
                if (!kiln)
                {
                    float ridge = foundry ? 4.84f : 3.50f;
                    Box(model, new(1.07f, .92f, 2.31f), new(0, ridge, .08f), Dark);
                    for (int bay = -2; bay <= 2; bay++)
                        Box(model, new(1.11f, .38f, .30f), new(0, ridge + .18f, .08f + bay * .43f), new Color("#8babaa"));
                    Roof(model, 1.4f, 2.63f, .38f, new(0, ridge + .45f, .08f), roof.Lightened(.14f));
                }
                float face = foundry ? 1.98f : 1.65f;
                for (int bay = -1; bay <= 1; bay += 2)
                {
                    float x = bay * 1.22f;
                    Box(model, new(.81f, .95f, .12f), new(x, 1.44f, face + .04f), Wood.Darkened(.31f));
                    Box(model, new(.63f, .74f, .09f), new(x, 1.44f, face + .09f), new Color("#53676a"));
                    Box(model, new(.06f, .75f, .05f), new(x, 1.44f, face + .14f), Dark);
                    Box(model, new(.68f, .07f, .05f), new(x, 1.44f, face + .14f), Dark);
                    Box(model, new(.92f, .13f, .23f), new(x, .98f, face + .10f), Stone);
                }
                Box(model, new(.86f, .15f, .28f), new(.18f, 1.39f, face + .08f), Stone.Lightened(.12f));
                Box(model, new(1.04f, .14f, .46f), new(.18f, .12f, face + .21f), Stone);
                Flag(model, flag, power ? new(.1f, 4.86f, 1.46f) : new(1.84f, foundry ? 3.94f : 2.82f, .36f));
                break;
            }
            case BuildingKind.FreightStation:
                Shed(model, 6.1f, 3.85f, 2.4f, pale, roof, theme);
                Box(model, new(6.7f, .25f, 1.25f), new(0, .28f, 2.36f), Stone);
                Box(model, new(6.7f, .15f, 1.35f), new(0, 2.24f, 2.39f), roof);
                for (int sign = -1; sign <= 1; sign += 2)
                    Box(model, new(.13f, 2.10f, .13f), new(sign * 2.74f, 1.25f, 2.66f), Wood);
                Flag(model, flag, new(2.65f, 2.64f, -.95f));
                break;
            case BuildingKind.TerracedReservoir:
                for (int tier = 0; tier < 3; tier++)
                    Box(model, new(9.1f - tier * 1.22f, .43f, 6.95f - tier * 1.05f), new(0, .21f + tier * .4f, 0),
                        Stone.Lightened(tier * .09f));
                Box(model, new(6.2f, .14f, 4.25f), new(0, 1.27f, -.21f), new Color("#428c9b"));
                for (int pier = -2; pier <= 2; pier++)
                    Box(model, new(.57f, 1.85f, .63f), new(pier * 1.5f, 1.12f, 2.52f), pale);
                Flag(model, flag, new(3.25f, 1.65f, 2.41f));
                break;
            case BuildingKind.MeridianObservatory:
                Cone(model, 3.85f, 3.58f, 3.9f, new(0, 1.95f, 0), pale);
                Cone(model, 3.68f, 1.75f, 1.4f, new(0, 4.57f, 0), roof);
                Cone(model, 1.75f, .45f, 1.1f, new(0, 5.81f, 0), roof.Lightened(.2f));
                Box(model, new(.62f, .75f, 3.52f), new(0, 5.74f, .9f), new Color("#e2b46f"));
                Box(model, new(1.2f, 2.18f, .37f), new(0, 1.22f, 3.65f), Dark);
                Flag(model, flag, new(2.77f, 4.05f, -1.13f));
                break;
            case BuildingKind.HarbourBeacon:
                Cone(model, 2.42f, 1.85f, 1.25f, new(0, .72f, 0), Stone);
                Cone(model, 1.63f, .92f, 7.02f, new(0, 4.15f, 0), pale);
                Cone(model, 1.43f, 1.43f, .57f, new(0, 7.65f, 0), Stone);
                Cone(model, .96f, .84f, 1.2f, new(0, 8.45f, 0), new Color("#f7bd66"));
                Cone(model, 1.38f, .1f, 1.45f, new(0, 9.56f, 0), roof);
                Flag(model, flag, new(1.23f, 7.88f, -.52f));
                break;
            case BuildingKind.HallOfRecords:
                Shed(model, 7.8f, 5.8f, 3.65f, pale, roof);
                Box(model, new(8.5f, .48f, 7.1f), new(0, .24f, .5f), Stone);
                Box(model, new(7.8f, .48f, 1.4f), new(0, 3.42f, 3.26f), pale.Lightened(.14f));
                for (int pillar = -2; pillar <= 2; pillar++)
                    Box(model, new(.53f, 3.32f, .61f), new(pillar * 1.44f, 1.82f, 3.33f), pale.Lightened(.19f));
                Box(model, new(1.58f, 2.19f, .14f), new(0, 1.35f, 2.95f), Dark);
                Flag(model, flag, new(3.22f, 3.6f, 2.19f));
                break;
            case BuildingKind.Wall:
                Box(model, new(1.45f, 2.3f, .91f), new(0, 1.18f, 0), Stone);
                Box(model, new(1.56f, .22f, 1.04f), new(0, 2.28f, 0), Stone.Lightened(.16f));
                for (int i = -1; i <= 1; i++)
                    Box(model, new(.31f, .42f, .37f), new(i * .51f, 2.57f, 0), Stone.Darkened(.08f));
                break;
            case BuildingKind.Gate:
                for (int i = -1; i <= 1; i += 2)
                {
                    Box(model, new(.48f, 3.42f, 1.14f), new(i * 1.01f, 1.7f, 0), Stone);
                    Box(model, new(.62f, .34f, 1.30f), new(i * 1.01f, 3.32f, 0), Stone.Lightened(.22f));
                }
                Box(model, new(2.03f, .36f, .92f), new(0, 2.85f, 0), Stone);
                var leaves = new Node3D { Name = "Portcullis" };
                model.AddChild(leaves);
                for (int i = -3; i <= 3; i++)
                    Box(leaves, new(.12f, 2.57f, .16f), new(i * .23f, 1.21f, 0), Wood.Darkened(.42f));
                Box(leaves, new(1.64f, .15f, .22f), new(0, 1.01f, 0), Stone.Darkened(.25f));
                Box(leaves, new(1.64f, .15f, .22f), new(0, 2.15f, 0), Stone.Darkened(.25f));
                Flag(model, flag, new(-1.02f, 3.3f, 0));
                break;
        }
        ArchitectureDetails(model, kind, level, theme, banner, pale, roof);
        StreetDetails(model, kind, banner);
        model.Finish(cache, key);
        if (kind == BuildingKind.Farm && model.GetNodeOrNull<Node3D>("Crops") is BuildingParts field)
            // The wheat has identical vertices on every plot, across themes and nations.
            field.Finish(cache, new StructureKey(kind, 1, Colors.White, default, true));
        return model;
    }

    internal static float ChimneyHeight(BuildingKind kind) => kind switch
    {
        BuildingKind.PowerStation => 7.2f,
        BuildingKind.Foundry => 6.25f,
        BuildingKind.CharcoalKiln => 4.55f,
        BuildingKind.Toolworks or BuildingKind.TextileMill => 4.84f,
        _ => 0
    };

    private static void PortCrane(Node3D model, bool yard)
    {
        float x = yard ? -1.94f : -1.5f, z = yard ? 2.12f : 1.83f, height = yard ? 4.36f : 3.33f;
        Color timber = Wood.Darkened(.23f);
        Box(model, new(.61f, .62f, .64f), new(x, .31f, z), Stone);
        Box(model, new(.28f, height, .28f), new(x, height * .5f, z), timber);
        Box(model, new(2.6f, .24f, .28f), new(x + .42f, height, z), Wood.Lightened(.24f));
        Box(model, new(.52f, .63f, .42f), new(x - .59f, height - .34f, z), Dark);
        Box(model, new(.064f, 1.62f, .064f), new(x + 1.52f, height - .8f, z), Dark);
        Box(model, new(.2f, .27f, .24f), new(x + 1.52f, height - 1.61f, z), Stone);
        for (int i = 0; i < (yard ? 3 : 2); i++)
            Box(model, new(.71f, .49f, .65f), new(.92f + i % 2 * .75f, .51f + i / 2 * .51f, z + .25f), Wood.Lightened(.12f + .08f * i));
    }

    private static void HouseModel(Node3D model, int level, Color walls, Color roof, Color banner, ArchitectureTheme theme)
    {
        float height = level >= 4 ? 3.55f : 2.0f;
        Color siding = level switch { 1 => Wood.Lightened(.15f), 2 => walls, 3 => Stone.Lightened(.27f), _ => walls.Lightened(.24f) };
        if (Traditions.ContainsKey(theme)) siding = walls.Lerp(siding, .21f);
        Shed(model, 3.35f, 2.8f, height, siding, level == 5 ? roof.Lightened(.24f) : roof, theme);
        Box(model, new(.52f, 2.35f, .52f), new(.94f, height, -.5f), Stone);
        Window(model, new(-.88f, 1.13f, 1.45f), .51f, .62f, Linen);
        Box(model, new(.63f,.16f,.62f), new(.94f,height+1.13f,-.5f), Stone.Darkened(.21f));
        Box(model, new(.41f,.06f,.41f), new(.94f,height+1.23f,-.5f), Dark);
        if (level >= 2)
            for (int side = -1; side <= 1; side += 2)
                Box(model, new(.14f, height, .12f), new(side * 1.50f, height * .54f, 1.43f), Wood.Darkened(.18f));
        if (level >= 3)
            for (int course = 0; course < 4; course++)
                Box(model, new(3.25f, .04f, .065f), new(0, .36f + course * .37f, 1.43f), Stone.Darkened(.2f));
        if (level >= 4)
        {
            for (int side = -1; side <= 1; side += 2)
                Box(model, new(.53f, .75f, .14f), new(side * .80f, 2.75f, 1.45f), Dark);
            Box(model, new(3.42f, .12f, .14f), new(0, 2.13f, 1.46f), Wood);
        }
        if (level == 5)
        {
            Box(model, new(1.25f, .99f, 1.1f), new(0, height + .33f, 1.25f), walls.Lightened(.32f));
            Box(model, new(.57f, .56f, .13f), new(0, height + .41f, 1.82f), Dark);
            Roof(model, 1.6f, 1.33f, .74f, new(0, height + .84f, 1.23f), roof.Lightened(.26f));
            Box(model, new(2.4f, .16f, .71f), new(0, 2.15f, 1.66f), Stone.Lightened(.28f));
            Box(model, new(2.4f, .09f, .1f), new(0, 2.72f, 1.98f), Wood);
            for (int rail = -3; rail <= 3; rail++)
                Box(model, new(.08f, .5f, .08f), new(rail * .37f, 2.43f, 1.98f), Wood);
            Box(model, new(.62f, .34f, .1f), new(0, 3.0f, 1.48f), banner);
        }
    }

    private static void CivicLevels(Node3D model, int level, Color banner, bool hall)
    {
        float width = hall ? 5.9f : 3.4f, depth = hall ? 3.22f : 2.14f;
        float height = hall ? 3.31f : 2.51f;
        Box(model, new(width, .23f, 1.05f), new(0, height, depth - .14f), Linen.Lightened(.22f));
        Box(model, new(width, .12f, .17f), new(0, height, depth + .40f), banner);
        Box(model, new(width, .16f, 1.12f), new(0, .16f, depth - .14f), Stone.Lightened(.12f));
        if (level >= 3)
            for (int col = -3; col <= 3; col += 2)
            {
                float x = col * width / 8;
                Box(model, new(.26f, height, .29f), new(x, height / 2, depth + .18f), Linen.Lightened(.29f));
                Box(model, new(.39f, .25f, .43f), new(x, height - .19f, depth + .18f), Stone.Lightened(.26f));
            }
        if (level >= 4)
        {
            Roof(model, width + .52f, 1.55f, 1.06f, new(0, height + .12f, depth - .12f), banner.Darkened(.24f));
            Box(model, new(.45f, .42f, .11f), new(0, height + .53f, depth + .67f), Linen.Lightened(.33f));
        }
        if (level == 5)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * (hall ? 3.47f : 2.02f), top = height * 1.65f;
                Box(model, new(1.13f, top, 1.13f), new(x, top * .5f, 1.01f), Stone.Lightened(.30f));
                Box(model, new(1.29f, .24f, 1.29f), new(x, top, 1.01f), Linen);
                Box(model, new(.35f, .82f, .12f), new(x, top - .65f, 1.58f), Dark);
                Cone(model, .86f, 0, 1.8f, new(x, top + .96f, 1.01f), banner.Darkened(.15f));
            }
        }
    }

    private static void Shed(Node3D model, float width, float depth, float height, Color walls, Color roof,
        ArchitectureTheme theme = ArchitectureTheme.Mediterranean)
    {
        Box(model, new(width, height, depth), new(0, height * 0.5f, 0), walls);
        if (OriginalRoof(theme))
            Roof(model, width + 0.52f, depth + 0.53f, width * 0.34f, new(0, height, 0), roof);
        Box(model, new(0.66f, 1.28f, 0.11f), new(0.18f, 0.67f, depth / 2 + 0.05f), Dark);
        Box(model, new(width + 0.11f, 0.27f, depth + 0.13f), new(0, 0.14f, 0), Stone.Darkened(0.13f));
        foreach (int side in new[] { -1, 1 })
        {
            Box(model, new(0.14f, height, 0.13f), new(side * (width / 2 - 0.06f), height / 2, depth / 2), Wood);
            Box(model, new(0.10f, height, 0.13f), new(side * (width / 2 - 0.06f), height / 2, -depth / 2), Wood);
            Box(model, new(0.11f, 0.55f, 0.6f), new(side * (width / 2 + 0.035f), height * 0.63f, 0), Wood);
            var pane = new Vector3(side * (width / 2 + .045f), height * .63f, 0);
            Box(model, new(.122f, .36f, .41f), pane, new Color("#4b6266"));
            if (model is BuildingParts shell)
                shell.Pane(pane + Vector3.Right * (side * .061f), .41f, .36f, side * Mathf.Pi / 2);
        }
        Box(model, new(width + 0.13f, 0.13f, 0.11f), new(0, height * 0.82f, depth / 2 + 0.03f), Wood);
        TimberFrame(model, width, depth, height);
    }

    internal static void Flag(Node3D model, Texture2D texture, Vector3 p)
    {
        Box(model, new(0.12f, 2.72f, 0.12f), p + new Vector3(0, 1.31f, 0), Dark);
        float ratio = texture.GetWidth() / (float)texture.GetHeight();
        var size = new Vector2(Math.Min(2.3f, 1.26f * ratio), Math.Min(1.26f, 2.3f / ratio));
        model.AddChild(new MeshInstance3D
        {
            Mesh = ClothFlags.Mesh,
            Scale = new Vector3(size.X, size.Y, 1),
            Position = p + new Vector3(0.065f, 2.55f - size.Y * 0.5f, 0.06f),
            MaterialOverride = ClothFlags.Material(texture),
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        });
    }
}
