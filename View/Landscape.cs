using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal sealed class Landscape(Node3D root, Simulation game, NationVisuals visuals)
{
    public Terrain Terrain => game.Terrain;
    private readonly MeshInstance3D _outlines = new() { MaterialOverride = Art.VertexPaint(false, true), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
    private readonly MeshInstance3D _political = new() { MaterialOverride = Art.VertexPaint(true, true), Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
    private int _revision = -1;
    private int _knownBorders = -1;
    private int _borderViewer = int.MinValue;
    private bool _hasPoliticalFill;
    private readonly List<float[,]> _margins = [];
    private readonly List<GroundCover> _groundCover = [];
    private int _coverPercent = -1;

    public void SetGroundCover(int percent)
    {
        percent = Math.Clamp(percent, 0, 100);
        if (_coverPercent == percent) return;
        _coverPercent = percent;
        foreach (var batch in _groundCover)
            batch.Mesh.VisibleInstanceCount = batch.Poses.Count * percent / 100;
    }
    private DirectionalLight3D _sun = null!;
    private Godot.Environment _sky = null!;
    private float _lastSun = -1;
    public bool Night { get; private set; }

    private sealed record GroundCover(MultiMesh Mesh, List<Transform3D> Poses, SpatialIndex<int> ByPosition)
    {
        public HashSet<int> Hidden { get; set; } = [];
    }

    public void ClearRoadCover(IReadOnlyList<Point> pavement)
    {
        const float radius = 1.05f;
        foreach (var batch in _groundCover)
        {
            var hidden = new HashSet<int>();
            foreach (var center in pavement)
                foreach (int index in batch.ByPosition.Around(center, radius))
                {
                    var p = batch.Poses[index].Origin;
                    if (new Point(p.X, p.Z).DistanceTo(center) <= radius)
                        hidden.Add(index);
                }
            foreach (int index in batch.Hidden.Except(hidden))
                batch.Mesh.SetInstanceTransform(index, batch.Poses[index]);
            foreach (int index in hidden.Except(batch.Hidden))
            {
                var pose = batch.Poses[index];
                pose.Origin -= Vector3.Up * 45;
                batch.Mesh.SetInstanceTransform(index, pose);
            }
            batch.Hidden = hidden;
        }
    }

    public Vector3 Ground(Point p, float offset = 0) => new(p.X, Terrain.Height(p) + offset, p.Y);
    public void SetShadows(bool enabled)
    {
        if (_sun.ShadowEnabled != enabled) _sun.ShadowEnabled = enabled;
    }

    public void Create()
    {
        _sun = new DirectionalLight3D
        {
            RotationDegrees = new Vector3(-44, -31, 0), LightColor = new Color("#fff1db"), LightEnergy = 0.92f,
            ShadowEnabled = true, DirectionalShadowMaxDistance = 300
        };
        root.AddChild(_sun);
        _sky = new Godot.Environment
            {
                BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new Color("#183e50"),
                AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new Color("#c2dfdb"),
                AmbientLightEnergy = 0.60f, ReflectedLightSource = Godot.Environment.ReflectionSource.Disabled,
                FogEnabled = true, FogLightColor = new Color("#91abac"), FogDensity = 0.00034f,
                FogSunScatter = 0.18f
            };
        root.AddChild(new WorldEnvironment { Environment = _sky });
        BuildTerrain();
        BuildWater();
        BuildVegetation();
        root.AddChild(_political);
        root.AddChild(_outlines);
    }

    public void UpdateLight(bool daylight)
    {
        float time = daylight ? .53f : game.Calendar % 1;
        if (MathF.Abs(time - _lastSun) < .0025f) return;
        _lastSun = time;
        float height = MathF.Sin((time - .25f) * MathF.Tau);
        float day = Mathf.SmoothStep(-.20f, .28f, height);
        Night = day < .46f;
        _sun.RotationDegrees = new Vector3(-20 - Math.Max(0, height) * 30, -147 + time * 215, 0);
        _sun.LightEnergy = Mathf.Lerp(.27f, .95f, day);
        _sun.LightColor = new Color("#b6cceb").Lerp(new Color("#fff1db"), day);
        _sky.AmbientLightColor = new Color("#a3b5df").Lerp(new Color("#c2dfdb"), day);
        _sky.AmbientLightEnergy = Mathf.Lerp(.49f, .65f, day);
        _sky.BackgroundColor = new Color("#122632").Lerp(new Color("#183e50"), day);
    }

    private void BuildTerrain()
    {
        int cells = Math.Min(226, (int)MathF.Round(164 * Terrain.Half / 190));
        float step = Terrain.Half * 2 / cells;
        var vertices = new Vector3[cells + 1, cells + 1];
        for (int y = 0; y <= cells; y++)
        for (int x = 0; x <= cells; x++)
        {
            Point p = new(x * step - Terrain.Half, y * step - Terrain.Half);
            Point jitter = new(Terrain.Noise(p + new Point(8, 21), 2) - 0.5f, Terrain.Noise(p - new Point(9, 6), 2) - 0.5f);
            vertices[x, y] = Ground(p + jitter * 1.32f);
        }
        var mesh = new SurfaceTool();
        mesh.Begin(Mesh.PrimitiveType.Triangles);
        for (int y = 0; y < cells; y++)
        for (int x = 0; x < cells; x++)
        {
            var a = vertices[x, y]; var b = vertices[x + 1, y];
            var c = vertices[x + 1, y + 1]; var d = vertices[x, y + 1];
            if ((x + y) % 2 == 0)
            {
                LandFace(mesh, a, b, c);
                LandFace(mesh, a, c, d);
            }
            else
            {
                LandFace(mesh, a, b, d);
                LandFace(mesh, b, c, d);
            }
        }
        var surface = new Shader
        {
            Code = """
                shader_type spatial;
                render_mode cull_disabled;
                varying vec3 terrain_world;
                float hash(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
                float noise(vec2 p) {
                    vec2 i = floor(p), f = fract(p);
                    f = f * f * (3.0 - 2.0 * f);
                    return mix(mix(hash(i), hash(i+vec2(1,0)), f.x), mix(hash(i+vec2(0,1)), hash(i+vec2(1,1)), f.x), f.y);
                }
                void vertex() { terrain_world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
                void fragment() {
                    vec2 p = terrain_world.xz;
                    float patches = noise(p * .11) * .50 + noise(p * .46) * .25;
                    float grain = noise(p * 2.4) * .15 + noise(p * 7.0) * .10;
                    float detail = patches + grain;
                    float seam = smoothstep(.78,.91,noise(p * vec2(2.2,.97)));
                    vec3 earth = mix(COLOR.rgb * vec3(.80,.86,.89), COLOR.rgb * vec3(1.17,1.10,.96), detail);
                    ALBEDO = earth * (1.0 - .14 * seam);
                    ROUGHNESS = .95;
                    NORMAL_MAP = vec3(.5 + .12 * (noise(p * 5.0)-.5), .5 + .1 * (noise(p * 4.7 + 12.0)-.5), 1.0);
                    NORMAL_MAP_DEPTH = .24;
                }
                """
        };
        root.AddChild(new MeshInstance3D { Mesh = mesh.Commit(), MaterialOverride = new ShaderMaterial { Shader = surface } });
    }

    private void LandFace(SurfaceTool mesh, Vector3 a, Vector3 b, Vector3 c)
    {
        var middle = (a + b + c) / 3;
        var p = new Point(middle.X, middle.Z);
        var normal = (c - a).Cross(b - a).Normalized();
        Art.Triangle(mesh, a, b, c, LandColor(p, middle.Y, normal.Y));
    }

    public Color LandColor(Point p, float height, float up)
    {
        float tone = Terrain.Noise(p + new Point(71, 93), 8) * 0.7f + Terrain.Noise(p, 1.35f) * 0.3f;
        if (height < 0.13f)
            return new Color("#185a60").Lerp(new Color("#44796d"), tone);
        if (height < 2.3f)
            return new Color("#ac946f").Lerp(new Color("#d2bb92"), tone);
        if (height > 26 && up < 0.76f || height > 34)
            return new Color("#686d70").Lerp(new Color("#a39e91"), tone);
        if (up < 0.67f)
            return new Color("#778367").Lerp(new Color("#909b79"), tone);
        if (Terrain.NearDeposit(p, DepositKind.Forest, 0))
            return new Color("#435f49").Lerp(new Color("#6b8056"), tone);
        Color green = new Color("#62794e").Lerp(new Color("#a4aa72"), Terrain.Fertility(p));
        if (height > 19)
            green = green.Lerp(new Color("#809276"), Math.Clamp((height - 19) / 15, 0, 0.85f));
        return green.Lerp(new Color("#b1b880"), tone * 0.24f).Darkened((1 - tone) * 0.09f);
    }

    private void BuildWater()
    {
        var shader = new Shader
        {
            Code = """
                shader_type spatial;
                render_mode cull_disabled, specular_schlick_ggx;
                varying vec2 water_position;
                void vertex() {
                    water_position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xz;
                }
                void fragment() {
                    vec2 p = water_position;
                    float wave = sin(p.x * .19 + p.y * .30 + TIME * .68) +
                        sin(p.x * .31 - p.y * .20 - TIME * .41) * .58 +
                        sin(p.x * .57 + p.y * .08 - TIME * .46) * .29;
                    float ripple = sin(p.x * 1.8 + p.y * .44 + TIME * 1.43) *
                        sin(p.y * 1.1 - p.x * .71 - TIME * .88);
                    float glint = smoothstep(1.48, 1.80, wave) * .032;
                    float shallows = 1.0 - smoothstep(120.0, 210.0, length(p));
                    ALBEDO = mix(vec3(.032,.112,.159), vec3(.061,.214,.221), shallows) +
                        vec3(.009,.019,.020) * wave + glint;
                    ROUGHNESS = .26 + ripple * .10;
                    SPECULAR = .78;
                    NORMAL_MAP = vec3(.50 + .12 * sin(p.x*.62 + p.y*.43 + TIME), .50 + .11 * ripple, 1.0);
                }
                """
        };
        root.AddChild(new MeshInstance3D
        {
            Position = new Vector3(0, 0.08f, 0),
            Mesh = new PlaneMesh { Size = Vector2.One * Terrain.Half * 4 },
            MaterialOverride = new ShaderMaterial { Shader = shader },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        });
    }

    private void BuildVegetation()
    {
        var random = new Random(game.State.Seed ^ 98712);
        List<Transform3D> trunks = [], pines = [], spruces = [], broadleaf = [], scrub = [], stone = [], ore = [];
        List<Transform3D> grass = [], dryGrass = [], berries = [];
        foreach (var deposit in Terrain.Deposits)
        {
            int count = deposit.Kind == DepositKind.Forest ? (int)(deposit.Radius * 3.8f) : 10;
            for (int i = 0; i < count; i++)
            {
                float turn = (float)random.NextDouble() * MathF.Tau;
                float distance = MathF.Sqrt((float)random.NextDouble()) * deposit.Radius;
                Point p = deposit.Position + Point.Polar(turn, distance);
                if (Terrain.Height(p) < 1.3f || Terrain.Slope(p) > 0.82f)
                    continue;
                float s = 0.65f + (float)random.NextDouble() * 0.85f;
                if (deposit.Kind == DepositKind.Forage)
                {
                    berries.Add(Pose(Ground(p, 0.37f), turn, new Vector3(s * 0.76f, s * 0.64f, s)));
                    scrub.Add(Pose(Ground(p, 0.3f), turn, new Vector3(s, s * 0.58f, s)));
                    continue;
                }
                if (deposit.Kind != DepositKind.Forest)
                {
                    var rocks = deposit.Kind == DepositKind.Iron ? ore : stone;
                    rocks.Add(Pose(Ground(p, s * 0.35f), turn, new Vector3(s * 1.17f, s, s * 0.82f)));
                    continue;
                }
                trunks.Add(Pose(Ground(p, s * 0.82f), turn, new Vector3(s, s * 1.1f, s)));
                switch (random.Next(3))
                {
                    case 0:
                        pines.Add(Pose(Ground(p, s * 2.15f), turn, new Vector3(s, s * 1.24f, s)));
                        spruces.Add(Pose(Ground(p, s * 3.5f), turn + 0.4f, new Vector3(s * 0.75f, s, s * 0.75f)));
                        break;
                    case 1:
                        spruces.Add(Pose(Ground(p, s * 2.23f), turn, new Vector3(s * 1.05f, s * 1.29f, s * 1.05f)));
                        break;
                    default:
                        broadleaf.Add(Pose(Ground(p, s * 2.46f), turn, new Vector3(s * 1.31f, s * 1.74f, s * 1.35f)));
                        broadleaf.Add(Pose(Ground(p + Point.Polar(turn, s * 0.72f), s * 2.0f), turn, new Vector3(s, s * 1.1f, s)));
                        broadleaf.Add(Pose(Ground(p + Point.Polar(turn + 2.4f, s * 0.55f), s * 2.9f), turn, new Vector3(s * 0.73f, s, s)));
                        break;
                }
            }
        }
        for (int i = 0; i < 14500; i++)
        {
            var p = new Point((float)random.NextDouble() * 328 - 164, (float)random.NextDouble() * 328 - 164);
            float height = Terrain.Height(p);
            if (height < 2 || height > 26 || Terrain.Slope(p) > 0.54f || Terrain.Capitals.Any(c => c.DistanceTo(p) < 6.2f) ||
                Terrain.Noise(p, 9) < 0.34f)
                continue;
            float s = 0.48f + (float)random.NextDouble() * 1.26f;
            var group = i % 5 == 0 ? dryGrass : grass;
            group.Add(Pose(Ground(p, 0.07f), i * 2.399963f, new Vector3(s, s, s)));
        }
        for (int i = 0; i < 1250; i++)
        {
            var p = new Point(random.Next(-170, 171), random.Next(-170, 171));
            if (Terrain.Height(p) < 1.6f || Terrain.Slope(p) > 0.6f || Terrain.Capitals.Any(c => c.DistanceTo(p) < 10))
                continue;
            float s = 0.31f + (float)random.NextDouble() * 0.42f;
            scrub.Add(Pose(Ground(p, 0.21f), i * 0.47f, new Vector3(s, s * 0.69f, s)));
        }
        Scatter(trunks, Art.Shape("cone", new Vector3(0.23f, 0.12f, 1.8f)), new Color("#67523c"));
        Scatter(pines, Art.Shape("cone", new Vector3(1.22f, 0, 2.5f)), new Color("#346c54"));
        Scatter(spruces, Art.Shape("cone", new Vector3(1.03f, 0, 2.78f)), new Color("#4b8056"));
        var foliage = new SphereMesh { Radius = 1, Height = 1.54f, RadialSegments = 9, Rings = 5 };
        Scatter(broadleaf, foliage, new Color("#607c4d"));
        Scatter(stone, Art.Shape("stone", Vector3.One), new Color("#a0a8a1"));
        Scatter(ore, Art.Shape("stone", Vector3.One), new Color("#9b6854"));
        Scatter(scrub, Art.Shape("stone", Vector3.One), new Color("#768752"), clearForRoad: true);
        Scatter(berries, Art.Shape("stone", Vector3.One), new Color("#8b5149"));
        Scatter(grass, Tuft(), new Color("#83915b"), false, true);
        Scatter(dryGrass, Tuft(), new Color("#ada176"), false, true);
    }

    private static Mesh Tuft()
    {
        var mesh = new SurfaceTool();
        mesh.Begin(Mesh.PrimitiveType.Triangles);
        for (int i = 0; i < 7; i++)
        {
            float angle = i * 2.399963f;
            var right = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
            var basePoint = right * (0.03f + i * 0.022f);
            var tip = basePoint + right * (0.15f + i * 0.023f) + Vector3.Up * (0.27f + i % 3 * 0.09f);
            Art.Triangle(mesh, basePoint - right * 0.04f, basePoint + right * 0.04f, tip, Colors.White);
            Art.Triangle(mesh, basePoint + right * 0.04f, basePoint - right * 0.04f, tip, Colors.White);
        }
        return mesh.Commit();
    }

    private static Transform3D Pose(Vector3 p, float y, Vector3 scale) => new(new Basis(Vector3.Up, y).Scaled(scale), p);

    private void Scatter(List<Transform3D> instances, Mesh mesh, Color color, bool shadows = true, bool clearForRoad = false)
    {
        var batch = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = mesh, InstanceCount = instances.Count };
        for (int i = 0; i < instances.Count; i++)
            batch.SetInstanceTransform(i, instances[i]);
        if (clearForRoad)
        {
            var near = new SpatialIndex<int>(5);
            for (int i = 0; i < instances.Count; i++)
            {
                var position = instances[i].Origin;
                near.Add(new Point(position.X, position.Z), i);
            }
            _groundCover.Add(new GroundCover(batch, instances, near));
        }
        root.AddChild(new MultiMeshInstance3D
        {
            Multimesh = batch, MaterialOverride = Art.Paint(color),
            CastShadow = shadows ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off
        });
    }

    public void ShowBorders(bool political)
    {
        _political.Visible = political;
        if (_revision == game.Borders.Revision && _knownBorders == game.SightRevision &&
            _borderViewer == game.ObservationNation && (!political || _hasPoliticalFill))
            return;
        _borderViewer = game.ObservationNation;
        _hasPoliticalFill = political;
        _revision = game.Borders.Revision;
        _knownBorders = game.SightRevision;
        const int cells = 152;
        using var fill = political ? new SurfaceTool() : null;
        using var outline = new SurfaceTool();
        fill?.Begin(Mesh.PrimitiveType.Triangles);
        outline.Begin(Mesh.PrimitiveType.Triangles);
        float step = Terrain.Half * 2 / cells;
        int count = game.State.Nations.Count;
        while (_margins.Count < count) _margins.Add(new float[cells + 1, cells + 1]);
        Span<float> scores = stackalloc float[count];
        for (int y = 0; y <= cells; y++)
        for (int x = 0; x <= cells; x++)
        {
            var point = new Point(x * step - Terrain.Half, y * step - Terrain.Half);
            if (game.VisibilityAt(_borderViewer, point) == Sight.Visible) game.Borders.SignedMargins(point, scores);
            else scores.Fill(-1);
            for (int i = 0; i < count; i++) _margins[i][x, y] = scores[i];
        }
        for (int nation = 0; nation < count; nation++)
        {
            var field = _margins[nation];
            Color edge = visuals.Color(nation).Lightened(0.15f);
            Color wash = new(edge, 0.25f);
            for (int y = 0; y < cells; y++)
            for (int x = 0; x < cells; x++)
            {
                if (field[x, y] < 0 && field[x + 1, y] < 0 && field[x + 1, y + 1] < 0 && field[x, y + 1] < 0)
                    continue;
                Point a = new(x * step - Terrain.Half, y * step - Terrain.Half);
                Point b = a + new Point(step, 0), c = a + new Point(step, step), d = a + new Point(0, step);
                Clip(fill, outline, new(a, field[x, y]), new(b, field[x + 1, y]), new(c, field[x + 1, y + 1]), wash, edge);
                Clip(fill, outline, new(a, field[x, y]), new(c, field[x + 1, y + 1]), new(d, field[x, y + 1]), wash, edge);
            }
        }
        if (fill is not null) _political.Mesh = fill.Commit();
        _outlines.Mesh = outline.Commit();
    }

    private readonly record struct EdgePoint(Point Point, float Score);

    private void Clip(SurfaceTool? fill, SurfaceTool outline, EdgePoint a, EdgePoint b, EdgePoint c, Color wash, Color edge)
    {
        if (fill is null && a.Score >= 0 && b.Score >= 0 && c.Score >= 0) return;
        ReadOnlySpan<EdgePoint> triangle = [a, b, c];
        Span<Point> polygon = stackalloc Point[4];
        Span<Point> cut = stackalloc Point[2];
        int n = 0, k = 0;
        for (int i = 0; i < 3; i++)
        {
            var prev = triangle[(i + 2) % 3];
            var current = triangle[i];
            if ((prev.Score >= 0) != (current.Score >= 0))
            {
                var p = Point.Lerp(prev.Point, current.Point, prev.Score / (prev.Score - current.Score));
                polygon[n++] = p;
                cut[k++] = p;
            }
            if (current.Score >= 0)
                polygon[n++] = current.Point;
        }
        for (int i = 1; fill is not null && i + 1 < n; i++)
            Art.Triangle(fill, Ground(polygon[0], 0.47f), Ground(polygon[i], 0.47f), Ground(polygon[i + 1], 0.47f), wash);
        if (k == 2)
            Ribbon(outline, cut[0], cut[1], 0.44f, 0.6f, edge);
    }

    public void Ribbon(SurfaceTool mesh, Point a, Point b, float width, float height, Color color)
    {
        Point v = b - a;
        if (v.Length < 0.001f)
            return;
        Point side = new Point(-v.Y, v.X) * (width * 0.5f / v.Length);
        var p = Ground(a + side, height);
        var q = Ground(a - side, height);
        var r = Ground(b - side, height);
        var s = Ground(b + side, height);
        Art.Triangle(mesh, p, q, r, color);
        Art.Triangle(mesh, p, r, s, color);
    }
}
