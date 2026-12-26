using Godot;

namespace Sovereign.View;

internal static partial class Art
{
    private static Mesh? _fleece, _muzzle, _legs;
    private static Material? _wool;
    private static Mesh SheepMesh(int part)
    {
        using var mesh = new SurfaceTool();
        mesh.Begin(Mesh.PrimitiveType.Triangles);
        Color wool = new("#d8c79f"), dark = new("#644938");
        if (part == 0)
        {
            Volume(new(0,.39f,0), new(.25f,.24f,.38f), wool);
            Volume(new(0,.42f,.35f), new(.073f,.10f,.084f), wool.Darkened(.12f));
        }
        else if (part == 1)
        {
            Volume(new(0,-.035f,-.10f), new(.144f,.13f,.152f), dark);
            Volume(new(0,.051f,-.069f), new(.15f,.097f,.14f), wool);
            foreach (int side in new[] {-1,1})
                Volume(new(.14f*side,.033f,-.071f), new(.086f,.048f,.06f), dark);
        }
        else
        {
            Volume(new(-.139f,-.124f,-.21f), new(.066f,.164f,.065f), dark);
            Volume(new(.139f,-.124f,.21f), new(.066f,.164f,.065f), dark);
        }
        mesh.Index();
        return mesh.Commit();

        void Volume(Vector3 center, Vector3 radius, Color tint)
        {
            const int n = 8;
            for (int i = 0; i < n; i++)
            {
                float a = Mathf.Tau * i / n, b = Mathf.Tau * (i+1) / n;
                Vector3 u = new Vector3(MathF.Sin(a),0,MathF.Cos(a)) * radius;
                Vector3 v = new Vector3(MathF.Sin(b),0,MathF.Cos(b)) * radius;
                var rise = Vector3.Up * radius.Y;
                var p = center + u * .76f + rise * .74f;
                var q = center + v * .76f + rise * .74f;
                var r = center + u * .71f - rise * .74f;
                var s = center + v * .71f - rise * .74f;
                Triangle(mesh, center + rise,q,p,tint);
                Triangle(mesh, p,q,center+v,tint);
                Triangle(mesh, p,center+v,center+u,tint);
                Triangle(mesh, center+u,center+v,s,tint);
                Triangle(mesh, center+u,s,r,tint);
                Triangle(mesh, center-rise,r,s,tint);
            }
        }
    }

    private static void GrazingSheep(Node3D animal)
    {
        _fleece ??= SheepMesh(0);
        _muzzle ??= SheepMesh(1);
        _legs ??= SheepMesh(2);
        foreach (var mesh in new[] { _muzzle, _legs, _legs, _fleece })
            animal.AddChild(new MeshInstance3D { Mesh = mesh, MaterialOverride = _wool ??= VertexPaint() });
        animal.GetChild<Node3D>(0).Position = new(0,.41f,-.30f);
        animal.GetChild<Node3D>(1).Position = animal.GetChild<Node3D>(2).Position = new(0,.29f,0);
        animal.GetChild<Node3D>(2).Scale = new(-1,1,1);
    }

    internal static void Graze(Node3D animal, int i, float time, Vector3 origin, Landscape land)
    {
        // Ease almost to a stop for a mouthful, then step out of the dip.
        float t = time * (.64f + i * .026f) + i * 2.39996f;
        float walk = .5f + .5f * MathF.Cos(t);
        float angle = .27f * (t + .94f * MathF.Sin(t)) + i * 2.39996f;
        float radius = 2.5f - i * .26f;
        float step = MathF.Sin(35 * angle) * walk;
        float tilt = (1 - walk) * (1 - MathF.Sin(t * 12) * .08f);
        float x = MathF.Sin(angle) * radius, z = MathF.Cos(angle) * 1.75f;
        float offset = land.Terrain.Height(new(origin.X + x, origin.Z + z)) - origin.Y;
        animal.Position = new Vector3(x, offset + .035f + .039f * Math.Abs(step), z);
        animal.Rotation = new Vector3(-tilt * .28f, MathF.Atan2(-radius * MathF.Cos(angle), 1.8f * MathF.Sin(angle)), 0);
        animal.GetChild<Node3D>(0).Rotation = new(-tilt * .94f, step * .12f, 0);
        animal.GetChild<Node3D>(1).Rotation = new(.36f * step, 0, 0);
        animal.GetChild<Node3D>(2).Rotation = new(-.36f * step, 0, 0);
    }
}
