using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal sealed partial class Landscape
{
    private MeshInstance3D? _lightPass;
    private ShaderMaterial? _daylight;
    private ShaderMaterial _sea = null!;
    private ShaderMaterial _ground = null!;
    private int _lighting = -1;

    // This draw reads only the opaque 3D scene. Alpha effects, map overlays,
    // the sight mask and the UI are drawn afterwards, in that order.
    private void CreateDaylight()
    {
        if (DisplayServer.GetName() == "headless") return;
        _daylight = new ShaderMaterial
        {
            RenderPriority = -127,
            Shader = GD.Load<Shader>("res://View/Shaders/Daylight.gdshader")
        };
        _daylight.SetShaderParameter("clouds", SurfaceDetail.Tile);
        _weather.Add(_daylight);
        _lightPass = new MeshInstance3D
        {
            Mesh = new QuadMesh { Size = Vector2.One * 2 },
            MaterialOverride = _daylight,
            ExtraCullMargin = 100000,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            Visible = false
        };
        root.AddChild(_lightPass);
    }

    internal void SetLighting(int detail)
    {
        if (_lighting == detail) return;
        _lighting = detail;
        if (_lightPass != null) _lightPass.Visible = detail >= 2;
        _daylight?.SetShaderParameter("extra_samples",detail == 3);
        _ground.SetShaderParameter("fine_ground",detail >= 2);
        _sea.SetShaderParameter("fine_water",detail >= 2);
    }

    private void SetSkyLight(float day, float sunset)
    {
        _daylight?.SetShaderParameter("daylight", day);
        _daylight?.SetShaderParameter("twilight", sunset);
        _sea.SetShaderParameter("sun_dir", _sun.Transform.Basis.Z);
        _sea.SetShaderParameter("daylight", day);
        _sea.SetShaderParameter("twilight", sunset);
        _ground.SetShaderParameter("night", 1-day);
    }
}
