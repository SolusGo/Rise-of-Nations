using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal static partial class Art
{
    private static readonly Color Oak = new("#543426"), Brass = new("#dbab55");
    internal static readonly Color Glass = new("#263443");

    internal static void Beam(Node3D model, Vector3 a, Vector3 b, float gauge, Color color)
    {
        Vector3 axis = b - a;
        var shape = Shape("box", new Vector3(gauge, axis.Length(), gauge));
        var pose = new Transform3D(new Basis(new Quaternion(Vector3.Up, axis.Normalized())), (a + b) * .5f);
        if (model is BuildingParts parts && parts.Collect(shape, pose, color)) return;
        model.AddChild(new MeshInstance3D { Mesh = shape, Transform = pose, MaterialOverride = Paint(color) });
    }

    private static void Window(Node3D model, Vector3 centre, float width, float height, Color trim)
    {
        Box(model, new(width + .115f, height + .13f, .12f), centre, Oak);
        var inner = centre + Vector3.Back * .058f;
        if (model is BuildingParts parts)
        {
            Glaze(parts, new(width,height,.094f), inner, Glass);
            parts.Pane(inner + Vector3.Back * .047f, width, height);
        }
        else Box(model, new(width,height,.094f), inner, Glass);
        Box(model, new(width + .16f, .068f, .19f), centre + new Vector3(0, height*.5f+.065f, .046f), Oak);
        foreach (int side in new[] { -1,1 })
        {
            var post = centre + new Vector3(side*(width*.5f+.019f),0,.083f);
            Box(model, new(.046f, height+.064f, .07f), post, trim.Darkened(.20f));
        }
        Box(model, new(.052f, height, .065f), centre + Vector3.Back * .117f, trim);
        Box(model, new(width, .05f, .07f), centre + new Vector3(0, height * .14f, .115f), trim);
        Box(model, new(width + .24f, .08f, .27f), centre + new Vector3(0, -height / 2 - .055f, .064f), trim);
    }

    private static void TimberFrame(Node3D model, float width, float depth, float height)
    {
        float front = depth * .5f + .047f;
        var wood = Wood.Lightened(.22f);
        // Recessed plank door, iron straps, lintel and a worn doorstep.
        Box(model, new(.94f, .12f, .22f), new(.18f, 1.38f, front), Oak);
        Box(model, new(.55f, 1.17f, .07f), new(.18f, .655f, front + .05f), Wood);
        Box(model, new(.98f, .17f, .39f), new(.18f, .081f, front + .12f), Stone);
        for (int side = -1; side <= 1; side += 2)
        {
            Box(model, new(.078f, 1.34f, .13f), new(.18f + side * .36f, .67f, front), Oak);
            Box(model, new(.4f, .047f, .06f), new(.106f, .69f + side * .36f, front + .11f), Dark);
            float x = side * (width * .5f + .04f);
            Box(model, new(.117f, .137f, depth + .23f), new(x, height - .14f, 0), Oak);
            Box(model, new(.14f, .09f, .71f), new(x, height * .63f - .26f, 0), wood);
            Box(model, new(.136f, .4f, .047f), new(x, height * .63f, 0), wood);
            for (int end = -1; end <= 1; end += 2)
            {
                float z = end * depth * .46f;
                Beam(model, new(x, height * .59f, z), new(x, height - .15f, z * .37f), .097f, Oak);
            }
            Beam(model, new(side * (width * .5f - .14f), height - .14f, front),
                new(side * (width * .5f - .6f), height - .58f, front), .11f, Oak);
        }
        Box(model, new(.064f, .087f, .09f), new(.354f, .71f, front + .13f), Brass);
    }

    private static void HallDetails(Node3D hall, Color banner, Color plaster, Color roof, ArchitectureTheme theme)
    {
        var dressed = plaster.Lightened(.12f);
        var slate = theme == ArchitectureTheme.Imperial ? new Color("#36566a") : roof.Darkened(.23f);
        var bronze = Brass.Lerp(banner, .14f);
        // The central lantern rises clear of the roof and the tall northern gable.
        float top = theme == ArchitectureTheme.Nordic ? 8.25f : 6.93f;
        const float z = .52f;
        Box(hall, new(2.16f, top - 4, 2.16f), new(0, (top + 4) * .5f, z), plaster);
        Box(hall, new(2.47f, .22f, 2.47f), new(0, top - 1.23f, z), Oak);
        Box(hall, new(2.58f, .15f, 2.58f), new(0, top, z), Oak);
        Box(hall, new(2.51f, .105f, 2.51f), new(0, top + .11f, z), bronze);
        for (int side = -1; side <= 1; side += 2)
        {
            float x = side * .91f;
            for (int end = -1; end <= 1; end += 2)
            {
                Box(hall, new(.15f, 1.24f, .14f), new(x, top - .6f, z + end * 1.08f), Oak);
                Box(hall, new(.12f, .81f, .45f), new(side * 1.086f, top - .58f, z + end * .36f), Glass);
                var pane = new Vector3(side * .39f, top - .58f, z + end * 1.086f);
                Box(hall, new(.36f, .79f, .12f), pane, Glass);
                if (end > 0 && hall is BuildingParts shell)
                    shell.Pane(pane + Vector3.Back * .06f, .36f, .79f);
            }
            Box(hall, new(.045f, .75f, .08f), new(side * .39f, top - .58f, z + 1.17f), bronze);
        }
        if (Traditions.TryGetValue(theme, out var style))
        {
            RegionalRoof(hall, style, 2.54f, 2.54f, top + .16f, roof, 1.36f, z);
            // Mast foot joins even the shallowest parapet to the existing flag.
            Cone(hall, .115f, .082f, 1.65f, new(0, top + .948f, z), bronze);
        }
        else if (theme == ArchitectureTheme.EastAsian)
            SweptRoof(hall, 3.65f, 3.55f, 1.46f, new(0, top + .1f, z), slate);
        else
        {
            Cone(hall, 1.88f, 1.25f, .56f, new(0, top + .39f, z), slate);
            Cone(hall, 1.26f, .19f, 1.02f, new(0, top + 1.15f, z), slate.Lightened(.07f));
            Cone(hall, 1.29f, 1.23f, .074f, new(0, top + .66f, z), bronze);
            for (int i = 0; i < 7; i++)
            {
                var rib = new Vector3(MathF.Sin(i * Mathf.Tau / 7), 0, MathF.Cos(i * Mathf.Tau / 7));
                var crown = new Vector3(0, top + 1.72f, z);
                var joint = new Vector3(0, top + .65f, z) + rib * 1.285f;
                Beam(hall, new Vector3(0, top + .15f, z) + rib * 1.88f, joint, .056f, bronze);
                Beam(hall, joint, crown, .056f, bronze);
            }
        }
        Cone(hall, .28f, .17f, .32f, new(0, top + 1.75f, z), bronze);
        // Stone portico surrounding the entrance. Keep the path and the
        // lower storeys clear for the later civic upgrades.
        Box(hall, new(7.68f, .25f, 5.25f), new(0, .65f, 0), Stone.Lightened(.15f));
        Box(hall, new(7.75f, .19f, 5.22f), new(0, 3.52f, 0), Oak);
        Box(hall, new(3.99f, .22f, 1.31f), new(0, 3.63f, 2.97f), Oak);
        Roof(hall, 4.12f, 1.56f, .91f, new(0, 3.72f, 2.95f), slate);
        Box(hall, new(4.08f, .12f, .16f), new(0, 3.7f, 3.72f), bronze);
        for (int step = 0; step < 3; step++)
            Box(hall, new(2.91f - step * .28f, .16f, .47f), new(0, .09f + step * .146f, 3.88f - step * .25f), Stone.Lightened(.07f));
        Box(hall, new(.98f, 1.72f, .11f), new(0, 1.34f, 2.669f), Wood);
        Box(hall, new(.052f, 1.7f, .08f), new(0, 1.36f, 2.76f), Oak);
        for (int side = -1; side <= 1; side += 2)
        {
            Window(hall, new(side * 2.42f, 2.47f, 2.592f), .73f, 1.10f, dressed);
            Box(hall, new(.41f, .31f, .4f), new(side * 1.5f, 3.38f, 3), dressed);
            Box(hall, new(.51f, .43f, .53f), new(side * 1.5f, .68f, 3), Stone);
            Box(hall, new(.96f, .07f, .17f), new(side * 1.46f, 3.46f, 3.29f), bronze);
            Box(hall, new(.60f, .092f, .049f), new(side * 1.46f, 2.07f, 3.359f), dressed);
            for (int i = -1; i <= 1; i++)
            {
                float x = 3.793f * side;
                Box(hall, new(.13f, 1.21f, .62f), new(x, 2.44f, i * 1.51f), Glass);
                Box(hall, new(.195f, .08f, .79f), new(x, 1.81f, i * 1.51f), dressed);
                Box(hall, new(.18f, 1.15f, .057f), new(x, 2.44f, i * 1.51f), Oak);
            }
            for (int i = 0; i < 5; i++)
                Box(hall, new(.36f, .26f, .28f), new(side * 3.61f, 1.01f + i * .52f, 2.46f), dressed);
        }
    }
}
