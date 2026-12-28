using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal sealed partial class ArchitecturePreview : Node3D
{
    private readonly Node3D _models = new();

    private readonly Camera3D _camera = new() { Projection = Camera3D.ProjectionType.Orthogonal,
        KeepAspect = Camera3D.KeepAspectEnum.Width, Current = true };
    private float _angle = -.34f;
    private float _clock;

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
        AddChild(_camera);
    }

    public void Set(NationProfile profile, ArchitectureTheme theme, Texture2D flag, int era = 0)
    {
        // Reserve space for the highest mast and for the base when the
        // buildings turn. In the last Ages the hall grows a storey per Age.
        float top = era>=9 ? (era-6)*1.1f+7.18f : 12;
        float target = Math.Max(4.75f, (top-2.32f)*.5f);
        _camera.Size = Math.Max(35, top*2.29f+9);
        _camera.Position = new Vector3(0, target + 16, 28);
        _camera.LookAt(new Vector3(0, target, 0));
        Ui.Clear(_models);
        BuildingKind[] showcase = [BuildingKind.House, BuildingKind.TownHall, BuildingKind.Watchtower];
        float half = _camera.Size * .319f;
        float[] columns = [-half, 0, half];
        for (int i = 0; i < showcase.Length; i++)
        {
            var model = Art.BuildingModel(showcase[i], new Color(profile.Color), flag, level: 2, theme: theme, era: era);
            Art.Box(model, new Vector3(i == 1 ? 9.2f : 4.5f, .19f, i == 1 ? 7.6f : 4.25f),
                new Vector3(0, -.13f, 0), new Color("#526660"));
            model.Position = new Vector3(columns[i], 0, 0);
            model.Rotation = new Vector3(0, _angle, 0);
            _models.AddChild(model);
        }
    }

    public void Turn()
    {
        _angle = (_angle + Mathf.Pi * .5f) % Mathf.Tau;
        Pose();
    }

    private void Pose()
    {
        float yaw = _angle + (ClothFlags.ReducedMotion ? 0 : .42f * Mathf.Sin(_clock*.46f));
        foreach (var node in _models.GetChildren())
            if (node is Node3D building) building.Rotation = new(0,yaw,0);
    }

    public override void _Process(double delta)
    {
        if (ClothFlags.ReducedMotion) return;
        _clock += (float)delta;
        Pose();
    }
}
