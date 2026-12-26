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
    private readonly List<float[]> _margins = [];
    private readonly ArrayMesh _borderMesh = new(), _fillMesh = new();
    private readonly List<GroundCover> _groundCover = [];
    private sealed record TreeLayer(MultiMesh Mesh, List<Transform3D> Poses, List<int> TreeIds);
    private HashSet<int> _hiddenTrees = [];
    private readonly SpatialIndex<int> _trees = new(6);
    private readonly List<Point> _treeRoots = [];
    private readonly List<TreeLayer> _canopies = [];
    private HashSet<int> _visiblePlots = [], _nextPlots = [];
    private Point[] _roadClearance = [], _railClearance = [];
    private bool _railTreesChanged;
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
    private readonly List<ShaderMaterial> _weather = [];
    private float _windTime;

    public void Animate(float dt, bool reduced)
    {
        if (dt <= 0 || reduced || ClothFlags.ReducedMotion) return;
        _windTime += dt;
        foreach (var material in _weather) material.SetShaderParameter("season_time", _windTime);
    }
    public bool Night { get; private set; }

    private sealed record GroundCover(MultiMesh Mesh, List<Transform3D> Poses, SpatialIndex<int> ByPosition)
    {
        public HashSet<int> Hidden { get; set; } = [];
    }

    private readonly SpatialIndex<Point> _pavement = new(3);

    public float RoadLift(Point at)
    {
        var centers = _pavement.At(at);
        float nearest = 2;
        for (int i = 0; i < centers.Count; i++)
            nearest = Math.Min(nearest, (centers[i] - at).LengthSquared);
        return .30f * (1 - Mathf.SmoothStep(.70f, 1.45f, nearest));
    }

    public void ClearRoadCover(IReadOnlyList<Point> pavement)
    {
        _pavement.Clear();
        var margin = new Point(1.21f, 1.21f);
        foreach (var center in pavement) _pavement.Cover(center - margin, center + margin, center);
        _roadClearance = pavement.ToArray();
        ClearGroundCover();
    }

    public void ClearRailCover(IEnumerable<int> lines)
    {
        _railClearance = lines.SelectMany(id => Simulation.RailSamples(game.State.Railways[id].Path)).ToArray();
        _railTreesChanged = true;
        ClearGroundCover();
    }

    private void ClearGroundCover()
    {
        const float radius = 1.05f;
        foreach (var batch in _groundCover)
        {
            var hidden = new HashSet<int>();
            foreach (var center in _roadClearance.Concat(_railClearance))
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
    private int _shadowTier = 2;
    public void SetShadows(bool enabled, int quality)
    {
        if (_sun.ShadowEnabled != enabled) _sun.ShadowEnabled = enabled;
        if (quality == _shadowTier) return;
        _shadowTier = quality;
        _sun.DirectionalShadowMode = quality switch
        {
            0 => DirectionalLight3D.ShadowMode.Orthogonal,
            1 => DirectionalLight3D.ShadowMode.Parallel2Splits,
            _ => DirectionalLight3D.ShadowMode.Parallel4Splits
        };
        _sun.DirectionalShadowMaxDistance = quality switch { 0 => 250, 1 => 275, _ => 300 };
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
        _outlines.Mesh = _borderMesh;
        _political.Mesh = _fillMesh;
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
        float sunset = day * (1 - Mathf.SmoothStep(.06f, .56f, height));
        _sun.LightColor = new Color("#b6cceb").Lerp(new Color("#fff3dc"), day).Lerp(new Color("#ffa267"), sunset);
        _sky.FogLightColor = new Color("#41517c").Lerp(new Color("#a4c2cb"), day).Lerp(new Color("#efb48d"), sunset);
        _sky.AmbientLightColor = new Color("#a3b5df").Lerp(new Color("#bfd9ed"), day);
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
                uniform float season_time;
                float hash(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
                float noise(vec2 p) {
                    vec2 i = floor(p), f = fract(p);
                    f = f * f * (3.0 - 2.0 * f);
                    return mix(mix(hash(i), hash(i+vec2(1,0)), f.x), mix(hash(i+vec2(0,1)), hash(i+vec2(1,1)), f.x), f.y);
                }
                void vertex() { terrain_world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz; }
                void fragment() {
                    vec2 p = terrain_world.xz;
                    float loam = noise(p * .27);
                    float blades = noise(p * vec2(10.,5.) + loam);
                    float grain = noise(p * 3.4) * .5 + blades * .5;
                    float patches = smoothstep(.21,.78, noise(p * .09) * .55 + loam * .28 + grain * .17);
                    vec3 shade = mix(vec3(.62,.81,.82),vec3(1.19,1.12,.91),patches);
                    float sun = smoothstep(.22,.73, noise(p * .047 + season_time * vec2(.027,.014)));
                    float beach = 1. - smoothstep(1.35, 3.0, terrain_world.y + .58 * loam + grain * .46);
                    vec3 sand = mix(vec3(.42,.31,.19),vec3(.79,.61,.35),smoothstep(.12,1.2,terrain_world.y));
                    ALBEDO = mix(COLOR.rgb * shade, sand, beach) * (.89 + grain * .22) * (.83 + .17 * sun);
                    ROUGHNESS = .95;
                }
                """
        };
        var turf = new ShaderMaterial { Shader = surface };
        _weather.Add(turf);
        root.AddChild(new MeshInstance3D { Mesh = mesh.Commit(), MaterialOverride = turf });
    }

    private void LandFace(SurfaceTool mesh, Vector3 a, Vector3 b, Vector3 c)
    {
        var middle = (a + b + c) / 3;
        var p = new Point(middle.X, middle.Z);
        var normal = (c - a).Cross(b - a).Normalized();
        Art.Triangle(mesh, a, b, c, LandColor(p, Math.Max(2.31f, middle.Y), normal.Y));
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
                uniform float season_time;
                uniform sampler2D depth_field : filter_linear, repeat_disable;
                uniform float span;
                varying vec2 water_position;
                void vertex() {
                    water_position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xz;
                }
                void fragment() {
                    vec2 p = water_position;
                    float t = season_time;
                    float wave = sin(p.x * .19 + p.y * .30 + t * .68) +
                        sin(p.x * .31 - p.y * .20 - t * .41) * .58 +
                        sin(p.x * .57 + p.y * .08 - t * .46) * .29;
                    float ripple = sin(p.x * 1.8 + p.y * .44 + t * 1.43) *
                        sin(p.y * 1.1 - p.x * .71 - t * .88);
                    float facets = sin(p.y * 8.2 + t * 1.8 + ripple * 3.) * sin(p.x * 3.5 - t + wave);
                    float glint = smoothstep(1.53, 2.18, wave + ripple * .65) * (.073 + .12 * facets);
                    float depth = texture(depth_field, p / span + .5).r * 12. - 2.;
                    float shallows = 1.0 - smoothstep(.05, 7., depth + .17 * wave);
                    float breaker = .5 + .5 * cos(depth * 8. + ripple + t * 2.3 + wave + .5 * facets);
                    float foam = (1. - smoothstep(.15,1.6,depth)) * smoothstep(.57,1.,breaker) * (.2 + .15*ripple + .06*facets);
                    ALBEDO = mix(vec3(.026,.123,.20), vec3(.11,.43,.42), shallows) +
                        vec3(.012,.024,.029) * wave + glint + foam;
                    ROUGHNESS = .26 + ripple * .10;
                    SPECULAR = .78;
                    NORMAL_MAP = vec3(.50 + .12 * sin(p.x*.62 + p.y*.43 + t), .50 + .11 * ripple, 1.0);
                }
                """
        };
        // Sample the actual coastline once. No screen-depth copy or per-frame terrain queries.
        const int resolution = 384;
        var depth = new byte[resolution * resolution];
        float span = Terrain.Half * 2;
        for (int y = 0; y < resolution; y++)
        for (int x = 0; x < resolution; x++)
        {
            Point point = new(((x + .5f) / resolution - .5f) * span, ((y + .5f) / resolution - .5f) * span);
            depth[y * resolution + x] = (byte)Math.Clamp((2.08f - Terrain.Height(point)) * (255 / 12f), 0, 255);
        }
        var water = new ShaderMaterial { Shader = shader };
        water.SetShaderParameter("depth_field", ImageTexture.CreateFromImage(Image.CreateFromData(resolution, resolution, false, Image.Format.R8, depth)));
        water.SetShaderParameter("span", span);
        _weather.Add(water);
        root.AddChild(new MeshInstance3D
        {
            Position = new Vector3(0, 0.08f, 0),
            Mesh = new PlaneMesh { Size = Vector2.One * Terrain.Half * 4 },
            MaterialOverride = water,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        });
    }

    internal void BeginPlots() => _nextPlots.Clear();

    internal void MarkPlot(int id) => _nextPlots.Add(id);

    internal void FinishPlots()
    {
        if (!_railTreesChanged && _visiblePlots.SetEquals(_nextPlots)) return;
        _railTreesChanged = false;
        (_visiblePlots, _nextPlots) = (_nextPlots, _visiblePlots);
        var cleared = new HashSet<int>();
        foreach (var sample in _railClearance)
            foreach (int tree in _trees.Around(sample, 1.75f))
                if (sample.DistanceTo(_treeRoots[tree]) <= 1.75f) cleared.Add(tree);
        foreach (int id in _visiblePlots)
        {
            var site = game.State.Buildings[id];
            if (game.BuildingFootprint(site.Kind, site.Position) is not Footprint plot) continue;
            var edge = new Point(1.1f, 1.1f);
            var area = plot with { HalfExtents = plot.HalfExtents + edge };
            foreach (int tree in _trees.Around(plot.Center, Math.Max(area.HalfExtents.X, area.HalfExtents.Y)))
                if (area.Contains(_treeRoots[tree])) cleared.Add(tree);
        }
        // All leaves belonging to one trunk use the same test, including offset crowns.
        foreach (var layer in _canopies)
        {
            for (int index = 0; index < layer.TreeIds.Count; index++)
            {
                int tree = layer.TreeIds[index];
                bool hide = cleared.Contains(tree);
                if (hide == _hiddenTrees.Contains(tree)) continue;
                var pose = layer.Poses[index];
                if (hide) pose.Origin -= Vector3.Up * 50;
                layer.Mesh.SetInstanceTransform(index, pose);
            }
        }
        _hiddenTrees = cleared;
    }

    private void BuildVegetation()
    {
        var random = new Random(game.State.Seed ^ 98712);
        List<Transform3D> trunks = [], pines = [], spruces = [], broadleaf = [], scrub = [], stone = [], ore = [];
        List<Transform3D> grass = [], dryGrass = [], berries = [];
        List<int> trunkIds = [], pineIds = [], spruceIds = [], broadleafIds = [];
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
                int tree = _treeRoots.Count;
                _treeRoots.Add(p);
                _trees.Add(p, tree);
                trunkIds.Add(tree);
                trunks.Add(Pose(Ground(p, s * 0.82f), turn, new Vector3(s, s * 1.1f, s)));
                switch (random.Next(3))
                {
                    case 0:
                        pineIds.Add(tree);
                        spruceIds.Add(tree);
                        pines.Add(Pose(Ground(p, s * 2.15f), turn, new Vector3(s, s * 1.24f, s)));
                        spruces.Add(Pose(Ground(p, s * 3.5f), turn + 0.4f, new Vector3(s * 0.75f, s, s * 0.75f)));
                        break;
                    case 1:
                        spruceIds.Add(tree);
                        spruces.Add(Pose(Ground(p, s * 2.23f), turn, new Vector3(s * 1.05f, s * 1.29f, s * 1.05f)));
                        break;
                    default:
                        broadleafIds.Add(tree);
                        broadleafIds.Add(tree);
                        broadleafIds.Add(tree);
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
        Scatter(trunks, Art.Shape("cone", new Vector3(0.23f, 0.12f, 1.8f)), new Color("#67523c"), trees: trunkIds);
        Scatter(pines, Evergreen(1.22f, 2.5f), new Color("#36705e"), wind: .06f, trees: pineIds);
        Scatter(spruces, Evergreen(1.03f, 2.78f), new Color("#578552"), wind: .08f, trees: spruceIds);
        var foliage = new SphereMesh { Radius = 1, Height = 1.54f, RadialSegments = 9, Rings = 5 };
        Scatter(broadleaf, foliage, new Color("#729544"), wind: .10f, trees: broadleafIds);
        Scatter(stone, Art.Shape("stone", Vector3.One), new Color("#a0a8a1"));
        Scatter(ore, Art.Shape("stone", Vector3.One), new Color("#9b6854"));
        Scatter(scrub, foliage, new Color("#658243"), clearForRoad: true, wind: .045f);
        Scatter(berries, BerryClusters(), new Color("#df4a34"), wind: .045f);
        var tuft = Tuft();
        Scatter(grass, tuft, new Color("#92ac57"), false, true, .13f);
        Scatter(dryGrass, tuft, new Color("#c8ab60"), false, true, .13f);
    }

    private static Mesh Evergreen(float radius, float height)
    {
        var mesh = new SurfaceTool();
        mesh.Begin(Mesh.PrimitiveType.Triangles);
        for (int tier = 0; tier < 3; tier++)
        {
            float y = height * (-.5f + tier * .23f);
            var peak = new Vector3(0, y + height * .54f, 0);
            Vector3 Edge(int i)
            {
                float angle = (i % 12) * Mathf.Tau / 12 + tier * .89f;
                float r = radius * (1 - .24f * tier) * (i % 2 == 0 ? 1 : .73f);
                return new Vector3(r * Mathf.Cos(angle), y + (i % 2) * .13f, r * Mathf.Sin(angle));
            }
            for (int i = 0; i < 12; i++)
            {
                var shade = Colors.White.Darkened(.08f * (2 - tier) + .06f * (i % 3));
                Art.Triangle(mesh, Edge(i), Edge(i + 1), peak, shade);
                Art.Triangle(mesh, Edge(i + 1), Edge(i), new Vector3(0, y, 0), shade.Darkened(.38f));
            }
        }
        return mesh.Commit();
    }

    private static Mesh BerryClusters()
    {
        var mesh = new SurfaceTool();
        mesh.Begin(Mesh.PrimitiveType.Triangles);
        for (int i = 0; i < 17; i++)
        {
            float angle = 2.4f * i;
            float r = .94f * Mathf.Sqrt(i / 17f);
            Vector3 p = new(Mathf.Sin(angle) * r, .66f * Mathf.Sqrt(1 - r * r), Mathf.Cos(angle) * r);
            for (int j = 0; j < 5; j++)
            {
                Vector3 a = p + new Vector3(Mathf.Sin(j * Mathf.Tau / 5), 0, Mathf.Cos(j * Mathf.Tau / 5)) * .104f;
                Vector3 b = p + new Vector3(Mathf.Sin((j + 1) * Mathf.Tau / 5), 0, Mathf.Cos((j + 1) * Mathf.Tau / 5)) * .104f;
                Art.Triangle(mesh, b, a, p + Vector3.Up * .14f, Colors.White);
                Art.Triangle(mesh, a, b, p - Vector3.Up * .13f, Colors.White);
            }
        }
        return mesh.Commit();
    }

    private Shader? _foliage;
    private ShaderMaterial Leaves(Color color, float wind)
    {
        _foliage ??= new Shader { Code = """
            shader_type spatial;
            render_mode cull_disabled, world_vertex_coords;
            uniform vec4 tint : source_color;
            uniform float sway;
            uniform float season_time;
            varying float light;
            void vertex() {
                vec3 base = MODEL_MATRIX[3].xyz;
                float phase = dot(base.xz, vec2(.45,.23));
                float height = VERTEX.y - base.y;
                float weight = clamp(sway > .12 ? height * 2. : .50 + height * .43, 0., 1.);
                float gust = sin(phase - season_time * 1.72) + .38 * sin(phase * 2.3 + season_time * 3.38);
                VERTEX.xz += vec2(1.,.43) * weight * sway * gust;
                light = .63 + weight * .54 + .12 * sin(phase * 3.27);
            }
            void fragment() {
                ALBEDO = tint.rgb * COLOR.rgb * light;
                ROUGHNESS = .94;
                SPECULAR = .16;
            }
            """ };
        var material = new ShaderMaterial { Shader = _foliage };
        material.SetShaderParameter("tint", color.SrgbToLinear());
        material.SetShaderParameter("sway", wind);
        _weather.Add(material);
        return material;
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

    private void Scatter(List<Transform3D> instances, Mesh mesh, Color color, bool shadows = true, bool clearForRoad = false,
        float wind = 0, List<int>? trees = null)
    {
        var batch = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = mesh, InstanceCount = instances.Count };
        for (int i = 0; i < instances.Count; i++)
            batch.SetInstanceTransform(i, instances[i]);
        if (trees is not null)
        {
            _canopies.Add(new TreeLayer(batch, instances, trees));
        }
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
            Multimesh = batch, MaterialOverride = wind > 0 ? Leaves(color, wind) : Art.Paint(color),
            CastShadow = shadows ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off
        });
    }

    internal (Vector3[] Edges, Vector3[] Fill) CaptureBorders()
    {
        ShowBorders(true);
        return (_borderMesh.GetFaces(), _fillMesh.GetFaces());
    }

    public void ShowBorders(bool political)
    {
        _political.Visible = political;
        // Scouting changes which edges a nation sees. Omniscient spectators
        // only need new geometry when the influence map itself changes.
        if (_revision == game.Borders.Revision && (_borderViewer < 0 || _knownBorders == game.SightRevision) &&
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
        const int width = cells + 1;
        while (_margins.Count < count) _margins.Add(new float[width * width]);
        // A triangle can only contribute if one corner has a non-negative
        // margin. Keep the rectangle of those corners with a one-cell apron.
        Span<int> left = stackalloc int[count], right = stackalloc int[count];
        Span<int> top = stackalloc int[count], bottom = stackalloc int[count];
        left.Fill(width);
        top.Fill(width);
        right.Fill(-1);
        bottom.Fill(-1);
        Span<float> scores = stackalloc float[count];
        for (int y = 0; y <= cells; y++)
        for (int x = 0; x <= cells; x++)
        {
            var point = new Point(x * step - Terrain.Half, y * step - Terrain.Half);
            if (game.VisibilityAt(_borderViewer, point) == Sight.Visible) game.Borders.SignedMargins(point, scores);
            else scores.Fill(-1);
            for (int i = 0; i < count; i++)
            {
                _margins[i][y * width + x] = scores[i];
                if (scores[i] < 0) continue;
                left[i] = Math.Min(left[i], x);
                right[i] = Math.Max(right[i], x);
                top[i] = Math.Min(top[i], y);
                bottom[i] = y;
            }
        }
        for (int nation = 0; nation < count; nation++)
        {
            var field = _margins[nation];
            Color edge = visuals.Color(nation).Lightened(0.15f);
            Color wash = new(edge, 0.25f);
            for (int y = Math.Max(0, top[nation] - 1); y <= Math.Min(cells - 1, bottom[nation]); y++)
            for (int x = Math.Max(0, left[nation] - 1); x <= Math.Min(cells - 1, right[nation]); x++)
            {
                int index = y * width + x;
                float nw = field[index], ne = field[index + 1], sw = field[index + width], se = field[index + width + 1];
                if (nw < 0 && ne < 0 && se < 0 && sw < 0)
                    continue;
                Point a = new(x * step - Terrain.Half, y * step - Terrain.Half);
                Point b = a + new Point(step, 0), c = a + new Point(step, step), d = a + new Point(0, step);
                Clip(fill, outline, new(a, nw), new(b, ne), new(c, se), wash, edge);
                Clip(fill, outline, new(a, nw), new(c, se), new(d, sw), wash, edge);
            }
        }
        if (fill is not null)
        {
            _fillMesh.ClearSurfaces();
            fill.Commit(_fillMesh);
        }
        _borderMesh.ClearSurfaces();
        outline.Commit(_borderMesh);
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

    public void Ribbon(SurfaceTool mesh, Point a, Point b, float width, float height, Color color) =>
        DrawRibbon(this, mesh, a, b, width, height, color);

    internal static void DrawRibbon(Landscape? terrain, SurfaceTool mesh, Point a, Point b, float width, float height, Color color)
    {
        Vector3 Ground(Point at, float lift) => terrain?.Ground(at, lift) ?? new Vector3(at.X, lift, at.Y);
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
