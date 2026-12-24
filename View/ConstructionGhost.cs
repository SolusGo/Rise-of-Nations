using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal sealed class ConstructionGhost(Node3D parent, Landscape land, Simulation world, NationVisuals nations)
{
    private readonly Dictionary<BuildingKind, Node3D> _models = [];
    private readonly StandardMaterial3D _valid = MakeMaterial(new Color("#a9d6b4", .42f));
    private readonly StandardMaterial3D _invalid = MakeMaterial(new Color("#f48b77", .47f));
    private Node3D? _visible;
    private bool? _correct;

    public void Show(BuildingKind? kind, Point? at, bool valid)
    {
        if (kind is not BuildingKind building || at is not Point position)
        {
            if (_visible is not null) _visible.Hide();
            _visible = null;
            return;
        }
        if (!_models.TryGetValue(building, out var model))
        {
            model = Art.BuildingModel(building, nations.Color(0), nations.Flag(0),
                theme: world.State.Nations[0].Profile!.Architecture);
            if (building == BuildingKind.Road)
                Art.Box(model, new Vector3(1.94f, .1f, Simulation.RoadSpacing), new Vector3(0, .07f, 0), Art.Stone);
            parent.AddChild(model);
            _models.Add(building, model);
        }
        if (_visible != model)
        {
            _visible?.Hide();
            _correct = null;
        }
        _visible = model;
        _visible.Show();
        model.Position = land.Ground(position, .074f);
        model.Rotation = building == BuildingKind.Gate && world.DefenseAxis(0, position) is Point axis
            ? new Vector3(0, Mathf.Atan2(-axis.Y, axis.X), 0) : Vector3.Zero;
        if (_correct != valid)
        {
            _correct = valid;
            Paint(model, valid ? _valid : _invalid);
        }
    }

    private static void Paint(Node node, Material material)
    {
        if (node is MeshInstance3D part)
        {
            part.MaterialOverride = material;
            part.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;
        }
        foreach (var child in node.GetChildren()) Paint(child, material);
    }

    private static StandardMaterial3D MakeMaterial(Color colour) => new()
    {
        AlbedoColor = colour,
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded
    };
}
