using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal sealed class PopulationDensityView(Node3D root, Simulation simulation)
{
    private const float Cell = 6;
    internal const float TooltipRadius = 12;
    private readonly int _size = (int)MathF.Ceiling(simulation.Terrain.Half * 2 / Cell);
    private MeshInstance3D? _surface;
    private ImageTexture? _map;
    private PopulationSample[] _samples = [];
    private long _period = -1;
    private int _viewer = -2;
    private PopulationMap _mode;

    internal void Update(PopulationMap mode)
    {
        if (mode == PopulationMap.Off)
        {
            if (_surface is not null) _surface.Visible = false;
            _mode = mode;
            return;
        }
        _surface ??= CreateMesh();
        _surface.Visible = true;
        long period = simulation.Tick / simulation.Rules.TickRate;
        int viewer = simulation.ObservationNation;
        if (_mode == mode && _period == period && _viewer == viewer) return;
        (_mode, _period, _viewer) = (mode, period, viewer);
        _samples = simulation.PopulationSurvey(viewer, mode).ToArray();
        var mass = new float[_size * _size];
        float extent = simulation.Terrain.Half;
        float scale = _size / (extent * 2);
        foreach (var sample in _samples)
        {
            float x = (sample.Position.X + extent) * scale - .5f;
            float y = (sample.Position.Y + extent) * scale - .5f;
            for (int row = Math.Max(0, (int)MathF.Floor(y) - 2); row <= Math.Min(_size - 1, (int)y + 2); row++)
            for (int column = Math.Max(0, (int)MathF.Floor(x) - 2); column <= Math.Min(_size - 1, (int)x + 2); column++)
            {
                float distance = (x - column) * (x - column) + (y - row) * (y - row);
                mass[row * _size + column] += Math.Clamp(1 - distance / 6.25f, 0, 1);
            }
        }

        var heat = mass.Select(value => (byte)Math.Clamp(MathF.Log2(1 + value) / MathF.Log2(21) * 255, 0, 255)).ToArray();
        using var image = Image.CreateFromData(_size, _size, false, Image.Format.R8, heat);
        if (_map is null)
        {
            _map = ImageTexture.CreateFromImage(image);
            ((ShaderMaterial)_surface.MaterialOverride).SetShaderParameter("density", _map);
        }
        else _map.Update(image);
    }

    internal int[] CountNear(Point position)
    {
        var count = new int[Enum.GetValues<PopulationPresence>().Length];
        foreach (var sample in _samples)
            if ((sample.Position - position).LengthSquared <= TooltipRadius * TooltipRadius)
                count[(int)sample.Presence]++;
        return count;
    }

    private MeshInstance3D CreateMesh()
    {
        var shader = new Shader
        {
            Code = """
                shader_type spatial;
                render_mode unshaded, cull_disabled, blend_mix, depth_draw_never;
                uniform sampler2D density : filter_linear, repeat_disable;
                void fragment() {
                    float heat = texture(density, UV).r;
                    ALBEDO = mix(vec3(0.20, 0.75, 0.99), vec3(1.0, 0.76, 0.25), smoothstep(0.20, 0.83, heat));
                    ALPHA = smoothstep(0.025, 0.66, heat) * 0.82;
                }
                """
        };
        var terrain = simulation.Terrain;
        var mesh = new SurfaceTool();
        mesh.Begin(Mesh.PrimitiveType.Triangles);
        for (int y = 0; y < _size; y++)
        for (int x = 0; x < _size; x++)
        {
            Vertex(x, y);
            Vertex(x, y + 1);
            Vertex(x + 1, y);
            Vertex(x + 1, y);
            Vertex(x, y + 1);
            Vertex(x + 1, y + 1);
        }
        var model = new MeshInstance3D { Mesh = mesh.Commit(), MaterialOverride = new ShaderMaterial { Shader = shader },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        root.AddChild(model);
        return model;

        void Vertex(int x, int y)
        {
            var uv = new Vector2((float)x / _size, (float)y / _size);
            var point = new Point((uv.X * 2 - 1) * terrain.Half, (uv.Y * 2 - 1) * terrain.Half);
            mesh.SetUV(uv);
            mesh.AddVertex(new Vector3(point.X, Math.Max(0, terrain.Height(point)) + .23f, point.Y));
        }
    }
}
