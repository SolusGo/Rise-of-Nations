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
    private MeshInstance3D? _shell;
    private ArrayMesh? _standard;
    private bool _close;
    private BuildingParts? _field;
    // One deferred close mesh per shared design. Zoom never replaces the scene
    // node, so moving parts, flags and construction state survive a detail change.
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<ArrayMesh, Lazy<ArrayMesh>> CloseMeshes = new();

    internal void Install(ArrayMesh mesh, bool crops = false)
    {
        _standard = mesh;
        _shell = new MeshInstance3D { Mesh = mesh, MaterialOverride = crops ? Art.Harvest : Art.BuildingFinish };
        AddChild(_shell);
    }

    internal bool PrepareClose()
    {
        bool preparedField = _field?.PrepareClose() == true;
        if (_standard == null || !CloseMeshes.TryGetValue(_standard, out var fine) || fine.IsValueCreated)
            return preparedField;
        _ = fine.Value;
        return true;
    }

    internal void SetClose(bool value)
    {
        if (_close == value || _standard == null || _shell == null) return;
        _close = value;
        _field?.SetClose(value);
        _shell.Mesh = value && CloseMeshes.TryGetValue(_standard, out var fine) ? fine.Value : _standard;
    }

    public bool Collect(Mesh shape, Vector3 at, Color color, float turn)
        => Collect(shape, new Transform3D(new Basis(Vector3.Up, turn), at), color);

    public bool Collect(Mesh shape, Transform3D pose, Color color, int finish = 0)
    {
        if (_sealed || shape is not (BoxMesh or CylinderMesh or SphereMesh or ArrayMesh)) return false;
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
            var parts = _parts.ToArray();
            mesh = Bake(parts, false);
            cache.Add(key, mesh);
            if (key.Crops) CloseMeshes.Add(mesh, new Lazy<ArrayMesh>(() => Art.Wheat(true)));
            else CloseMeshes.Add(mesh, new Lazy<ArrayMesh>(() =>
            {
                if (key.Era != 0 || key.Kind is not (BuildingKind.House or BuildingKind.TownHall or
                    BuildingKind.Marketplace or BuildingKind.Warehouse or BuildingKind.Farmhouse))
                    return Bake(parts, true);

                var trim = new BuildingParts();
                try
                {
                    Art.Joinery(trim,key);
                    return Bake([..parts,..trim._parts],true);
                }
                finally { trim.Free(); }
            }));
        }
        _parts.Clear();
        if (!key.Crops && key.Kind == BuildingKind.Farm) _field = GetNodeOrNull<BuildingParts>("Crops");
        Install(mesh, key.Crops);
    }

    private static ArrayMesh Bake((Mesh Shape, Transform3D Pose, Color Tint, int Finish)[] parts, bool close)
    {
        using var surface = new SurfaceTool();
        surface.Begin(Mesh.PrimitiveType.Triangles);
        foreach (var (source, pose, color, material) in parts)
        {
            int finish = material;
            var shape = close ? Art.ClosePart(source, ref finish) : source;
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
        return surface.Commit();
    }
}
