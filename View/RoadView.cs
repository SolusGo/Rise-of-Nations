using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal sealed class RoadView
{
    private readonly Landscape _land;
    private readonly Simulation _game;
    private readonly MeshInstance3D _paving = new() { CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
    private readonly MeshInstance3D _survey = new() { MaterialOverride = Art.VertexPaint(false, true), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
    private readonly Dictionary<int, (bool Complete, int Level)> _rendered = [];
    private readonly Dictionary<(int Building, int Road), bool> _renderedEntrances = [];
    private static readonly Color Earth = new("#6e6250");
    private static readonly Color Gravel = new("#ae9e80");
    private static readonly Color Kerb = new("#b8ae98");
    private static readonly Color Plan = new("#dec18a");

    public RoadView(Node3D root, Landscape land, Simulation game)
    {
        _land = land;
        _game = game;
        _paving.MaterialOverride = new ShaderMaterial { Shader = new Shader { Code = """
            shader_type spatial;
            render_mode cull_disabled;
            varying vec2 ground;
            void vertex() { ground = (MODEL_MATRIX * vec4(VERTEX, 1.)).xz; }
            float stone(vec2 p) {
                vec3 q = fract(vec3(p.xyx) * vec3(.1031,.103,.0973));
                q += dot(q, q.yzx + 33.33);
                return fract((q.x + q.y) * q.z);
            }
            void fragment() {
                vec2 p = ground * 7.;
                float coarse = stone(floor(p));
                float grit = stone(floor(p * 3.));
                float chip = smoothstep(.45,.49,coarse * .5) * (1. - smoothstep(.12,.46,length(fract(p) - .5)));
                float fade = 1. - smoothstep(.15,.50,length(fwidth(p)));
                ALBEDO = COLOR.rgb * (1. + fade * (.13 * (coarse - .5) + .26 * (grit - .5) + chip * .52));
                ROUGHNESS = .94;
            }
            """ } };
        root.AddChild(_paving);
        root.AddChild(_survey);
    }

    public void Update()
    {
        var roads = _game.State.Buildings.Values.Where(site => site.Kind == BuildingKind.Road && site.Health > 0 &&
            _game.CanSeeBuilding(_game.ObservationNation, site)).ToArray();
        var entrances = roads.Length == 0 ? [] : _game.EntranceLinks()
            .Where(link => _game.CanSeeBuilding(_game.ObservationNation, link.Road) && _game.CanSeeBuilding(_game.ObservationNation, link.Building)).ToArray();
        if (_rendered.Count == roads.Length && roads.All(road => _rendered.TryGetValue(road.Id, out var stamp) && stamp == (road.Complete, road.Level)) &&
            _renderedEntrances.Count == entrances.Length && entrances.All(link =>
                _renderedEntrances.TryGetValue((link.Building.Id, link.Road.Id), out bool complete) && complete == (link.Building.Complete && link.Road.Complete)))
            return;
        _rendered.Clear();
        _renderedEntrances.Clear();
        var cleared = new List<Point>();
        var paved = new SurfaceTool();
        var planned = new SurfaceTool();
        paved.Begin(Mesh.PrimitiveType.Triangles);
        planned.Begin(Mesh.PrimitiveType.Triangles);
        foreach (var road in roads)
        {
            _rendered.Add(road.Id, (road.Complete, road.Level));
            var neighbors = _game.RoadNeighbors(road).Where(site => _game.CanSeeBuilding(_game.ObservationNation, site)).ToArray();
            if (road.Complete)
            {
                cleared.Add(road.Position);
                Cap(paved, road.Position, 1.03f, 0.23f, Earth);
                Cap(paved, road.Position, 0.91f, 0.25f, Surface(road.Level));
            }
            else
            {
                var point = road.Position;
                _land.Ribbon(planned, point - new Point(0.24f, 0), point + new Point(0.24f, 0), 0.12f, 0.37f, Plan);
                _land.Ribbon(planned, point - new Point(0, 0.24f), point + new Point(0, 0.24f), 0.12f, 0.37f, Plan);
            }
            foreach (var next in neighbors.Where(site => site.Id > road.Id))
            {
                if (road.Complete && next.Complete)
                {
                    PaveLink(paved, road.Position, next.Position, Math.Min(road.Level, next.Level), _land);
                    cleared.Add(Point.Lerp(road.Position, next.Position, 0.5f));
                }
                else
                    Dashes(planned, road.Position, next.Position);
            }
        }
        foreach (var link in entrances)
        {
            bool ready = link.Building.Complete && link.Road.Complete;
            _renderedEntrances.Add((link.Building.Id, link.Road.Id), ready);
            if (ready)
            {
                PaveLink(paved, link.Road.Position, link.Door, link.Road.Level, _land);
                for (int i = 1; i <= 4; i++)
                    cleared.Add(Point.Lerp(link.Road.Position, link.Door, i * 0.25f));
            }
            else
                Dashes(planned, link.Road.Position, link.Door);
        }
        _paving.Mesh = paved.Commit();
        _survey.Mesh = planned.Commit();
        _land.ClearRoadCover(cleared);
    }

    private void Cap(SurfaceTool mesh, Point point, float radius, float lift, Color color)
    {
        var center = _land.Ground(point, lift);
        for (int i = 0; i < 16; i++)
        {
            Point a = point + Point.Polar(i * MathF.Tau / 16, radius);
            Point b = point + Point.Polar((i + 1) * MathF.Tau / 16, radius);
            Art.Triangle(mesh, center, _land.Ground(a, lift), _land.Ground(b, lift), color);
        }
    }

    private static Color Surface(int level) => level switch
    {
        1 => new Color("#887355"), 2 => new Color("#b6a183"), 3 => Gravel,
        4 => new Color("#838e92"), _ => new Color("#a7a8a0")
    };

    internal static void PaveLink(SurfaceTool mesh, Point a, Point b, int level, Landscape? ground)
    {
        Color surface = Surface(level);
        var direction = b - a;
        var side = new Point(-direction.Y, direction.X) * (1 / direction.Length);
        for (int i = 0; i < 4; i++)
        {
            var start = Point.Lerp(a, b, i * 0.25f);
            var end = Point.Lerp(a, b, (i + 1) * 0.25f);
            Landscape.DrawRibbon(ground, mesh, start, end, 2.04f, 0.27f, Earth);
            Landscape.DrawRibbon(ground, mesh, start, end, 1.82f, 0.30f, surface.Darkened((i % 2) * (level == 3 ? .10f : .035f)));
            for (int edge = -1; edge <= 1; edge += 2)
            {
                var lip = side * (edge * 0.9f);
                if (level >= 3)
                    Landscape.DrawRibbon(ground, mesh, start + lip, Point.Lerp(start, end, 0.88f) + lip, 0.13f, 0.34f,
                        (level == 5 ? new Color("#d2b481") : Kerb).Darkened((i % 3) * 0.045f));
                var rut = side * (edge * 0.43f);
                if (level <= 3) Landscape.DrawRibbon(ground, mesh, start + rut, end + rut, 0.16f, 0.325f, surface.Darkened(0.13f));
            }
            if (level == 5) Landscape.DrawRibbon(ground, mesh, start, Point.Lerp(start, end, .55f), .095f, .342f, new Color("#e2c494"));
        }
    }

    private void Dashes(SurfaceTool mesh, Point a, Point b)
    {
        for (int i = 0; i < 3; i++)
            _land.Ribbon(mesh, Point.Lerp(a, b, i / 3f + 0.07f), Point.Lerp(a, b, i / 3f + 0.24f),
                0.15f, 0.35f, Plan);
    }
}
