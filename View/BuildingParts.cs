using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal readonly record struct StructureKey(BuildingKind Kind, int Level, Color Banner, ArchitectureTheme Theme, bool Crops, int Era=0);

// Only fixed, opaque parts enter this local mesh. Flags, gates, livestock, sails and
// construction stages retain separate transforms and their original materials.
internal sealed partial class BuildingParts : Node3D
{
    private readonly List<(Mesh Shape, Transform3D Pose, Color Tint, int Finish)> _parts = [];
    // Keep luminous surfaces in model space, next to the mesh that owns them.
    // The house fast path skips geometry collection on a cache hit.
    internal readonly record struct Opening(Vector3 Face, Vector3 Across, Vector3 Up, bool Lantern)
    {
        internal Vector3 Normal => Across.Cross(Up).Normalized();
    }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<ArrayMesh, Opening[]> LightLayouts = new();
    private List<Opening>? _openings;
    internal Opening[] Openings { get; private set; } = [];

    internal void Pane(Vector3 face, float width, float height, float yaw = 0)
    {
        var across = new Basis(Vector3.Up, yaw).X;
        (_openings ??= []).Add(new(face, across * (width * .47f), Vector3.Up * (height * .47f), false));
    }

    internal void Lamp(Vector3 centre) =>
        (_openings ??= []).Add(new(centre, Vector3.Right, Vector3.Up, true));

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
        Openings = LightLayouts.TryGetValue(mesh, out var layout) ? layout : [];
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
        if (finish == 0 && shape is BoxMesh box)
        {
            if (color == Art.Glass) finish = 5;
            else if (Math.Max(box.Size.X, box.Size.Z) > 1 && box.Size.Y > .2f)
                finish = color.R > color.B * 1.38f && color.G < .55f ? 1 : 3;
        }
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
            if (_openings is { Count: > 0 }) LightLayouts.Add(mesh, _openings.ToArray());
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
        _openings = null;
        if (!key.Crops && key.Kind == BuildingKind.Farm) _field = GetNodeOrNull<BuildingParts>("Crops");
        Install(mesh, key.Crops);
    }

    // One reusable, opaque surface per footprint. Braces leave the middle
    // open for the door. The same platforms serve new builds and repairs.
    internal static ArrayMesh Scaffold(Vector3 halfSize)
    {
        var pieces = new List<(Mesh, Transform3D, Color, int)>();
        void Board(Vector3 at, Vector3 size, Color color) =>
            pieces.Add((Art.Shape("box",size),new Transform3D(Basis.Identity,at),color,0));
        void Brace(Vector3 a, Vector3 b, float width, Color color)
        {
            var axis = b-a;
            var turn = new Basis(new Quaternion(Vector3.Up, axis.Normalized()));
            pieces.Add((Art.Shape("box",new(width,axis.Length(),width)),
                new Transform3D(turn,(a+b)*.5f),color,0));
        }
        float x = halfSize.X+.32f, deck = halfSize.Y*.61f, rail = deck+.67f;
        Color pole = new("#91633f"), plank = new("#ae8055"), rope = new("#c7a671");
        for (int sign=-1; sign<=1; sign+=2)
        {
            float z = sign*(halfSize.Z+.27f);
            float front = z+sign*.24f;
            for (int i=-1; i<=1; i++)
                Board(new(0,deck,z+i*.18f),new(2*x+.21f,.074f,.164f),plank.Darkened(.067f*(i+1)));
            Board(new(0,rail,front),new(2*x+.14f,.07f,.071f),pole);
            for (int side=-1; side<=1; side+=2)
            {
                float end = side*x;
                Board(new(end,rail*.5f,front),new(.11f,rail+.26f,.115f),pole);
                Board(new(end,deck-.095f,z),new(.14f,.113f,.79f),Art.Wood);
                Board(new(end,deck+.028f,front),new(.143f,.135f,.143f),rope);
                Brace(new(end,.51f,front),new(end*.48f,deck-.05f,front),.09f,pole);
                if (x>2.6f)
                    Board(new(end*.52f,rail*.5f,front),new(.09f,rail+.12f,.093f),Art.Wood);
            }
        }
        // A short ladder on one corner reaches the walking boards.
        Vector3 Rung(float t) => new(-.81f*x,t*deck,halfSize.Z+.87f-.25f*t);
        foreach (float dx in new[] {-.225f,.225f})
            Brace(Rung(0)+Vector3.Right*dx,Rung(1.08f)+Vector3.Right*dx,.062f,Art.Wood);
        int steps = (int)MathF.Ceiling(deck/.32f);
        for (int i=1; i<steps; i++)
            Board(Rung((float)i/steps),new(.51f,.061f,.062f),plank);
        return Bake([..pieces],false);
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
            // The second component is free. Give tall parts their own
            // height coordinate for shadows under eaves, including storeys
            // that start well above street level. Keep the same vertex format.
            float heightScale = source switch
            {
                BoxMesh block when block.Size.Y > .34f => 1 / block.Size.Y,
                CylinderMesh reeds when finish == 4 && reeds.Height > 0 => 1 / reeds.Height,
                _ => 0
            };
            surface.SetUV(new Vector2(finish, 0));
            surface.SetColor(tint);
            for (int i = 0; i < (indices.Length == 0 ? vertices.Length : indices.Length); i++)
            {
                int index = indices.Length == 0 ? i : indices[i];
                if (shades is { Length: > 0 }) surface.SetColor(shades[index] * tint);
                if (heightScale > 0)
                    surface.SetUV(new Vector2(finish, Math.Clamp(vertices[index].Y*heightScale+.5f,0,1)));
                surface.SetNormal(pose.Basis * normals[index]);
                surface.AddVertex(pose * vertices[index]);
            }
        }
        surface.Index();
        return surface.Commit();
    }
}
