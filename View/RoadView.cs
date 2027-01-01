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

    internal static ShaderMaterial Paving()
    {
        var material = new ShaderMaterial { Shader = new Shader { Code = """
            shader_type spatial;
            render_mode cull_disabled;
            uniform sampler2D strokes : repeat_enable, filter_linear_mipmap;
            uniform sampler2D surface_relief : repeat_enable, filter_linear_mipmap;
            varying vec2 ground;
            void vertex() { ground = (MODEL_MATRIX * vec4(VERTEX, 1.)).xz; }
            float stone(vec2 p) {
                vec3 q = fract(vec3(p.xyx) * vec3(.1031,.103,.0973));
                q += dot(q, q.yzx + 33.33);
                return fract((q.x + q.y) * q.z);
            }
            void fragment() {
                vec4 sand = texture(strokes, ground * .163);
                vec4 wear = texture(strokes, ground * .052);
                float shade = .69 + .34 * sand.g + .28 * wear.r;
                vec2 p = ground * 6.7;
                float near_fade = 1. - smoothstep(.18,.74,length(fwidth(p)));
                bool rounded = UV.x < 3.5;
                vec2 spacing = UV.x > 4.5 ? vec2(1.43,2.32) : vec2(2.36,3.48);
                vec2 course = ground * (rounded ? vec2(3.53,4.15) : spacing);
                vec2 pixel = fwidth(course);
                if (UV.x > 2.5) {
                    // Block paving is continuous across junctions, even as a road turns.
                    course += (sand.rg-.5) * .114;
                    course.x += .5 * mod(floor(course.y),2.);
                    vec2 relief = abs(fract(course)-.5);
                    vec2 seam = smoothstep(vec2(.47)-pixel*.57,vec2(.49)+pixel*.5,relief);
                    float fade = 1.-smoothstep(.34,.88,length(pixel));
                    float mortar = max(seam.x,seam.y);
                    if (rounded) {
                        float corner = length(max(relief-.24,vec2(0.)));
                        mortar = smoothstep(.225 - .26*length(pixel),.255 + .26*length(pixel),corner);
                    }
                    float tint = stone(floor(course));
                    shade *= 1. + fade * (.24*tint - .058 - .43*mortar
                        + .065*(1.-2.*fract(course.y)));
                } else {
                    // Compacted soil, fading wheel tracks and a broken dry verge.
                    // Lateral distance is interpolated across the existing strip.
                    float edge = abs(UV.y + .21*(wear.r-.5)+.12*(sand.g-.5));
                    float wheel = (1.-smoothstep(.018,.146,abs(edge-.472)))*smoothstep(.17,.63,wear.g);
                    shade *= .77+.50*wear.r+.43*(sand.g-.5)+.27*(wear.g-.45);
                    shade *= 1.08-.29*wheel-.21*smoothstep(.73,.99,edge)+.21*(sand.a-.5)*near_fade;
                }
                // Worn paving has bevelled edges. Small stones are shared
                // with the terrain so unfinished surfaces blend at junctions.
                vec4 chip_field = texture(surface_relief,ground/8. + .0021*sand.rg);
                vec2 grit_slope = (chip_field.rg-.5)*near_fade;
                if (UV.x > 2.5) {
                    vec2 mid = fract(course) - .5;
                    vec2 bevel = sign(mid) * smoothstep(vec2(.28),vec2(.46),abs(mid));
                    grit_slope = (grit_slope*.27+.21*bevel)*(1.-smoothstep(.32,.78,length(pixel)));
                    shade *= .97 + .12*(sand.r-.5);
                } else {
                    float grit_fade = 1.-smoothstep(.15,.62,length(pixel));
                    shade *= 1. + (chip_field.b-.094)*.68*grit_fade;
                    grit_slope = (chip_field.rg-.5)*grit_fade;
                }
                NORMAL = normalize(NORMAL+mat3(VIEW_MATRIX)*vec3(grit_slope.x,0.,grit_slope.y));
                ALBEDO = COLOR.rgb * shade;
                ROUGHNESS = UV.x > 3.5 ? .78 : .96;
            }
            """ } };
        material.SetShaderParameter("strokes", SurfaceDetail.Tile);
        material.SetShaderParameter("surface_relief", GroundRelief.Texture);
        return material;
    }

    public RoadView(Node3D root, Landscape land, Simulation game)
    {
        _land = land;
        _game = game;
        _paving.MaterialOverride = Paving();
        root.AddChild(_paving);
        root.AddChild(_survey);
    }

    public void Update()
    {
        var roads = _game.State.Buildings.Values.Where(site => site.Kind == BuildingKind.Road && site.Health > 0 &&
            _game.CanSeeBuilding(_game.ObservationNation, site)).ToArray();
        var entrances = roads.Length == 0 ? [] : _game.EntranceLinks(_game.ObservationNation).ToArray();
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
                paved.SetUV(Vector2.Zero);
                Cap(paved, road.Position, 1.03f, 0.23f, Earth);
                paved.SetUV(new Vector2(road.Level, 0));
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
            mesh.SetUV(Vector2.Zero);
            Landscape.DrawRibbon(ground, mesh, start, end, 2.04f, 0.27f, Earth);
            if (level <= 2)
            {
                // Keep both ruts in the road surface, avoiding extra overlapping
                // geometry and discontinuous dark lines across junctions.
                Track(mesh,ground,start,end,side*.91f,level,surface);
                continue;
            }
            mesh.SetUV(new Vector2(level, 0));
            Landscape.DrawRibbon(ground, mesh, start, end, 1.82f, 0.30f, surface);
            mesh.SetUV(Vector2.Zero);
            for (int edge = -1; edge <= 1; edge += 2)
            {
                var lip = side * (edge * 0.9f);
                Landscape.DrawRibbon(ground, mesh, start + lip, Point.Lerp(start, end, 0.88f) + lip, 0.13f, 0.34f,
                    (level == 5 ? new Color("#d2b481") : Kerb).Darkened((i % 3) * 0.045f));
            }
            if (level == 5) Landscape.DrawRibbon(ground, mesh, start, Point.Lerp(start, end, .55f), .095f, .342f, new Color("#e2c494"));
        }
    }

    private static void Track(SurfaceTool mesh, Landscape? land, Point start, Point end,
        Point side, int level, Color color)
    {
        Vector3 Lift(Point p) => land?.Ground(p,.30f) ?? new Vector3(p.X,.30f,p.Y);
        void Vertex(Vector3 p, float offset)
        {
            mesh.SetUV(new Vector2(level,offset));
            mesh.AddVertex(p);
        }
        var a=Lift(start+side); var b=Lift(start-side);
        var c=Lift(end-side); var d=Lift(end+side);
        mesh.SetColor(color.SrgbToLinear());
        mesh.SetNormal((c-a).Cross(b-a).Normalized());
        Vertex(a,1); Vertex(b,-1); Vertex(c,-1);
        mesh.SetNormal((d-a).Cross(c-a).Normalized());
        Vertex(a,1); Vertex(c,-1); Vertex(d,1);
    }

    private void Dashes(SurfaceTool mesh, Point a, Point b)
    {
        for (int i = 0; i < 3; i++)
            _land.Ribbon(mesh, Point.Lerp(a, b, i / 3f + 0.07f), Point.Lerp(a, b, i / 3f + 0.24f),
                0.15f, 0.35f, Plan);
    }
}
