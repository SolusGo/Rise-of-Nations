using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal static class Art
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

    public static void Roof(Node3D parent, float width, float depth, float height, Vector3 at, Color color, float turn = 0) =>
        parent.AddChild(new MeshInstance3D { Mesh = Shape("roof", new Vector3(width, height, depth)),
            Position = at, Rotation = new Vector3(0, turn, 0), MaterialOverride = Paint(color, true) });

    public static void Part(Node3D parent, Mesh mesh, Vector3 p, Color color, float turn = 0) =>
        parent.AddChild(new MeshInstance3D { Mesh = mesh, MaterialOverride = Paint(color), Position = p, Rotation = new Vector3(0, turn, 0) });

    public static Mesh Shape(string shape, Vector3 size)
    {
        if (Shapes.TryGetValue((shape, size), out var shared))
            return shared;
        Mesh mesh = shape switch
        {
            "box" => new BoxMesh { Size = size },
            "cone" => new CylinderMesh { BottomRadius = size.X, TopRadius = size.Y, Height = size.Z, RadialSegments = 7, Rings = 0 },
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
        Triangle(mesh, d, a, c, Colors.White.Darkened(0.31f));
        Triangle(mesh, d, c, f, Colors.White.Darkened(0.31f));
        Triangle(mesh, b, e, f, Colors.White.Darkened(0.31f));
        Triangle(mesh, b, f, c, Colors.White.Darkened(0.31f));
        int rows = Math.Max(2, (int)(s.X * 1.04f)), columns = Math.Max(2, (int)(s.Z * 2.5f));
        for (int side = 0; side < 2; side++)
        for (int row = 0; row < rows; row++)
        for (int column = 0; column < columns; column++)
        {
            Vector3 start = side == 0 ? a : e, end = side == 0 ? d : b;
            Vector3 highStart = side == 0 ? c : f, highEnd = side == 0 ? f : c;
            float shift = (row % 2 == 0 ? 0 : 0.37f) / columns;
            float u = Math.Max(0, (column - 0.5f) / columns + shift);
            float v = column == columns - 1 ? 1 : (column + 0.48f) / columns + shift;
            float lower = row / (float)rows, upper = (row + 0.95f) / rows;
            var lowA = start.Lerp(end, u).Lerp(highStart.Lerp(highEnd, u), lower) + Vector3.Up * 0.031f;
            var lowB = start.Lerp(end, v).Lerp(highStart.Lerp(highEnd, v), lower) + Vector3.Up * 0.031f;
            var highA = start.Lerp(end, u).Lerp(highStart.Lerp(highEnd, u), upper) + Vector3.Up * 0.025f;
            var highB = start.Lerp(end, v).Lerp(highStart.Lerp(highEnd, v), upper) + Vector3.Up * 0.025f;
            float shade = (row * 27 + column * 37 + side * 9) % 13 / 86f;
            Color tile = Colors.White.Darkened(shade);
            Triangle(mesh, lowB, lowA, highA, tile);
            Triangle(mesh, lowB, highA, highB, tile);
        }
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

    public static Node3D BuildingModel(BuildingKind kind, Color banner, Texture2D flag)
    {
        var model = new Node3D();
        Color roof = new Color("#63463a").Lerp(banner, 0.25f), pale = Linen;
        switch (kind)
        {
            case BuildingKind.TownHall:
                Box(model, new(9, 0.55f, 6.8f), new(0, 0.18f, 0), Stone);
                Box(model, new(7.5f, 3.5f, 5), new(0, 2, 0), pale);
                Roof(model, 8.3f, 5.8f, 2, new(0, 3.75f, 0), roof);
                Box(model, new(2.4f, 5.25f, 2.5f), new(0, 2.7f, 0.85f), new("#c8af85"));
                Cone(model, 2, 0, 2.3f, new(0, 6.4f, 0.85f), roof);
                Box(model, new(1.12f, 1.75f, 0.15f), new(0, 1.25f, 2.57f), Dark);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    Box(model, new(0.62f, 0.95f, 0.12f), new(sign * 2.4f, 2.55f, 2.55f), Dark);
                    Box(model, new(0.32f, 2.8f, 0.32f), new(sign * 1.5f, 1.65f, 3), Wood);
                    Box(model, new(0.75f, 1.55f, 0.12f), new(sign * 1.46f, 2.95f, 3.1f), banner);
                }
                for (int i = -2; i <= 2; i++)
                {
                    Box(model, new(0.97f, 0.16f, 0.07f), new(i * 1.55f, 0.49f, 3.43f), Stone.Darkened(0.27f));
                    Box(model, new(0.09f, 3.23f, 0.1f), new(i * 1.42f, 2.10f, -2.54f), Wood);
                }
                Box(model, new(7.6f, 0.15f, 0.12f), new(0, 3.63f, -2.53f), Wood.Darkened(0.26f));
                Box(model, new(1.65f, 0.14f, 0.55f), new(0, 0.3f, 3.55f), Stone.Lightened(0.12f));
                Flag(model, flag, new(0, 7.5f, 0.85f));
                break;
            case BuildingKind.House:
                Shed(model, 3.35f, 2.8f, 2, pale, roof);
                Box(model, new(0.52f, 2.35f, 0.52f), new(0.94f, 2, -0.5f), Stone);
                Box(model, new(0.48f, 0.58f, 0.1f), new(-0.89f, 1.28f, 1.44f), Dark);
                break;
            case BuildingKind.Farm:
                var crops = new Node3D { Name = "Crops", Position = new Vector3(0, 0.22f, 0) };
                model.AddChild(crops);
                Box(model, new(6.2f, 0.17f, 4.8f), new(0, 0.055f, 0), new("#80613b"));
                for (int i = 0; i < 7; i++)
                {
                    Box(model, new(0.47f, 0.15f, 4.4f), new(i * 0.83f - 2.49f, 0.17f, 0), new("#b69148"));
                    for (int j = 0; j < 5; j++)
                        Cone(crops, 0.24f, 0.07f, 0.48f + j % 2 * 0.11f,
                            new(i * 0.83f - 2.49f, 0.24f, j * 0.88f - 1.75f), i % 2 == 0 ? new("#d0b955") : new("#a8af49"));
                }
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    Box(model, new(.11f, .57f, 4.45f), new(sign * 3.08f, .31f, 0), Wood.Darkened(.25f));
                    for (int i = -2; i <= 2; i++)
                        Box(model, new(.16f, .79f, .18f), new(sign * 3.10f, .37f, i * .97f), Wood);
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
                Shed(model, 4.2f, 3.6f, 2.65f, new("#a79575"), Dark);
                for (int i = 0; i < 3; i++)
                    Box(model, new(0.7f, 0.7f, 0.73f), new(i * 0.77f - 1.35f, 0.42f, 2.4f), Wood);
                Flag(model, flag, new(2.04f, .2f, -.68f));
                break;
            case BuildingKind.Marketplace:
                Box(model, new(4.7f, 0.24f, 3.6f), new(0, 0.1f, 0), Linen);
                for (int i = -1; i <= 1; i++)
                {
                    Box(model, new(1.05f, 1.03f, 1.4f), new(i * 1.52f, 0.72f, 0.33f), Wood);
                    Box(model, new(0.17f, 2.13f, 0.18f), new(i * 1.52f, 1.25f, -0.38f), Wood);
                    Roof(model, 1.4f, 2.2f, 0.53f, new(i * 1.52f, 2.35f, 0), i == 0 ? banner : pale);
                }
                Flag(model, flag, new(-2.04f, 0, -1.13f));
                break;
            case BuildingKind.Barracks:
                Shed(model, 4.75f, 3.65f, 2.45f, new("#ad9880"), Dark);
                Flag(model, flag, new(2.42f, 0, -1.2f));
                Box(model, new(1.3f, 0.1f, 1.55f), new(1.45f, 0.13f, 2.26f), Stone);
                break;
            case BuildingKind.Watchtower:
                Box(model, new(2.14f, 4.8f, 2.14f), new(0, 2.43f, 0), Stone);
                Box(model, new(2.92f, 0.5f, 2.92f), new(0, 4.95f, 0), Wood);
                Box(model, new(2.5f, 1.33f, 2.5f), new(0, 5.7f, 0), pale);
                Roof(model, 3.22f, 3.08f, 1.43f, new(0, 6.35f, 0), roof);
                Box(model, new(0.68f, 1.1f, 0.13f), new(0, 5.48f, 1.29f), banner);
                Flag(model, flag, new(0, 7.35f, 0));
                break;
            case BuildingKind.Farmhouse:
                Shed(model, 3.8f, 3.0f, 2.24f, new Color("#c5a675"), new Color("#766043"));
                Box(model, new Vector3(1.15f, .6f, .85f), new(1.38f, .34f, 1.57f), Wood);
                for (int i = 0; i < 4; i++)
                    Cone(model, .33f, .26f, .42f, new(-1.4f + i * .46f, .29f, 1.77f), new Color("#b99b62"));
                Flag(model, flag, new(-1.83f, 1.4f, -.5f));
                break;
            case BuildingKind.MeetingHouse:
                Shed(model, 4.25f, 3.50f, 2.4f, Linen, roof);
                Box(model, new(.96f, 2.2f, .9f), new(-1.37f, 2.59f, -.72f), Stone);
                Cone(model, .72f, 0, 1.4f, new(-1.37f, 4.35f, -.72f), roof);
                Box(model, new(.41f, .82f, .12f), new(1.21f, 1.49f, 1.79f), banner);
                Flag(model, flag, new(1.79f, 1.7f, .06f));
                break;
            case BuildingKind.CivicOffice:
                Shed(model, 4.55f, 3.4f, 2.65f, new Color("#b8ab8d"), Dark);
                for (int i = -1; i <= 1; i += 2)
                {
                    Box(model, new(.21f, 2.12f, .24f), new(i * 1.59f, 1.18f, 1.75f), Stone.Lightened(.2f));
                    Box(model, new(.56f, .68f, .11f), new(i * 1.12f, 1.59f, 1.75f), Dark);
                }
                Flag(model, flag, new(1.58f, 2.89f, -.48f));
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
        return model;
    }

    private static void Shed(Node3D model, float width, float depth, float height, Color walls, Color roof)
    {
        Box(model, new(width, height, depth), new(0, height * 0.5f, 0), walls);
        Roof(model, width + 0.52f, depth + 0.53f, width * 0.34f, new(0, height, 0), roof);
        Box(model, new(0.66f, 1.28f, 0.11f), new(0.18f, 0.67f, depth / 2 + 0.05f), Dark);
        Box(model, new(width + 0.11f, 0.27f, depth + 0.13f), new(0, 0.14f, 0), Stone.Darkened(0.13f));
        foreach (int side in new[] { -1, 1 })
        {
            Box(model, new(0.14f, height, 0.13f), new(side * (width / 2 - 0.06f), height / 2, depth / 2), Wood);
            Box(model, new(0.10f, height, 0.13f), new(side * (width / 2 - 0.06f), height / 2, -depth / 2), Wood);
            Box(model, new(0.11f, 0.55f, 0.6f), new(side * (width / 2 + 0.035f), height * 0.63f, 0), Wood);
            Box(model, new(0.122f, 0.36f, 0.41f), new(side * (width / 2 + 0.045f), height * 0.63f, 0), new Color("#4b6266"));
        }
        Box(model, new(width + 0.13f, 0.13f, 0.11f), new(0, height * 0.82f, depth / 2 + 0.03f), Wood);
    }

    private static void Flag(Node3D model, Texture2D texture, Vector3 p)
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
