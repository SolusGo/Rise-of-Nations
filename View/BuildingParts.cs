using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal readonly record struct StructureKey(BuildingKind Kind, int Level, Color Banner, ArchitectureTheme Theme, bool Crops, int Era=0);

// Only fixed, opaque parts enter this local mesh. Flags, gates, livestock, sails and
// construction stages retain separate transforms and their original materials.
internal sealed partial class BuildingParts : Node3D
{
    private readonly List<(Mesh Shape, Transform3D Pose, Color Tint, int Finish)> _parts = [];
    private bool _sealed;

    public bool Collect(Mesh shape, Vector3 at, Color color, float turn)
        => Collect(shape, new Transform3D(new Basis(Vector3.Up, turn), at), color);

    public bool Collect(Mesh shape, Transform3D pose, Color color, int finish = 0)
    {
        if (_sealed || shape is not (BoxMesh or CylinderMesh or ArrayMesh)) return false;
        if (finish == 0 && shape is BoxMesh box && Math.Max(box.Size.X, box.Size.Z) > 1 && box.Size.Y > .2f)
            finish = color.R > color.B * 1.38f && color.G < .55f ? 1 : 3;
        _parts.Add((shape, pose, color, finish));
        return true;
    }

    public void Finish(Dictionary<StructureKey, ArrayMesh> cache, StructureKey key)
    {
        _sealed = true;
        if (_parts.Count == 0) return;
        if (!cache.TryGetValue(key, out var mesh))
        {
            using var surface = new SurfaceTool();
            surface.Begin(Mesh.PrimitiveType.Triangles);
            foreach (var (shape, pose, color, finish) in _parts)
            {
                using var arrays = shape.SurfaceGetArrays(0);
                var vertices = arrays[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                var normals = arrays[(int)Mesh.ArrayType.Normal].AsVector3Array();
                var indices = arrays[(int)Mesh.ArrayType.Index].AsInt32Array();
                var shades = shape is ArrayMesh ? arrays[(int)Mesh.ArrayType.Color].AsColorArray() : null;
                var tint = color.SrgbToLinear();
                surface.SetUV(new Vector2(finish, 0));
                surface.SetColor(tint);
                for (int i = 0; i < (indices.Length == 0 ? vertices.Length : indices.Length); i++)
                {
                    int index = indices.Length == 0 ? i : indices[i];
                    if (shades is { Length: > 0 }) surface.SetColor(shades[index] * tint);
                    surface.SetNormal(pose.Basis * normals[index]);
                    surface.AddVertex(pose * vertices[index]);
                }
            }
            surface.Index();
            cache.Add(key, mesh = surface.Commit());
        }
        _parts.Clear();
        AddChild(new MeshInstance3D { Mesh = mesh, MaterialOverride = key.Crops ? Art.Harvest : Art.BuildingFinish });
    }
}
