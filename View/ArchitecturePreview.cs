using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal sealed partial class ArchitecturePreview : Node3D
{
    private readonly Node3D _models = new();

    public override void _Ready()
    {
        AddChild(_models);
        AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-49, -31, 0), LightEnergy = 1.15f,
            LightColor = new Color("#fff0d9") });
        var ambient = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color("#202c32"),
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color("#b0babe"), AmbientLightEnergy = .65f
        };
        AddChild(new WorldEnvironment { Environment = ambient });
        var camera = new Camera3D { Position = new Vector3(0, 16, 28), Projection = Camera3D.ProjectionType.Orthogonal,
            KeepAspect = Camera3D.KeepAspectEnum.Width, Size = 27, Current = true };
        AddChild(camera);
        camera.LookAt(new Vector3(0, 2.3f, 0));
    }

    public void Set(NationProfile profile, ArchitectureTheme theme, Texture2D flag)
    {
        Ui.Clear(_models);
        BuildingKind[] showcase = [BuildingKind.House, BuildingKind.TownHall, BuildingKind.Watchtower];
        float[] columns = [-8.2f, 0, 8.2f];
        for (int i = 0; i < showcase.Length; i++)
        {
            var model = Art.BuildingModel(showcase[i], new Color(profile.Color), flag, level: 2, theme: theme);
            Art.Box(model, new Vector3(i == 1 ? 9.2f : 4.5f, .19f, i == 1 ? 7.6f : 4.25f),
                new Vector3(0, -.13f, 0), new Color("#526660"));
            model.Position = new Vector3(columns[i], 0, 0);
            _models.AddChild(model);
        }
    }

    public override void _Process(double delta)
    {
        if (ClothFlags.ReducedMotion) return;
        foreach (var node in _models.GetChildren())
            if (node is Node3D building) building.RotateY((float)delta * .46f);
    }
}
