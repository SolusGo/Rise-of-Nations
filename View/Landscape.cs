using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal sealed partial class Landscape(Node3D root, Simulation game, NationVisuals visuals)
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
    private sealed record TreeLayer(Groves Mesh, List<Transform3D> Poses, List<int> TreeIds)
    {
        public Dictionary<int, int> First { get; } = [];
    }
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
            if (!batch.Permanent) batch.Mesh.Density(percent);
    }
    private DirectionalLight3D _sun = null!;
    private Godot.Environment _sky = null!;
    private float _lastSun = -1;
    private readonly List<ShaderMaterial> _weather = [];
    private float _windTime;
    private readonly List<ShaderMaterial> _seasonal = [];
    internal float? PreviewDay { get; set; }
    private float _phenology = -1;
    internal Vector3 SeasonBlend { get; private set; }

    private void UpdateSeasons()
    {
        // Derive foliage and snow from campaign time, including on a paused load.
        float date=PreviewDay ?? (game.State.World.Seasons ? game.Date.DayOfYear-1+game.Calendar%1 : 2.5f);
        if(Math.Abs(date-_phenology)<.034f)return;
        _phenology=date;
        float Peak(float centre,float width)
        {
            float distance=Math.Abs(centre-date);
            return 1-Mathf.SmoothStep(1,width,Math.Min(distance,24-distance));
        }
        SeasonBlend=new(Peak(8.9f,5.6f),Peak(15,5.25f),Peak(20.9f,4.92f));
        foreach(var material in _seasonal)material.SetShaderParameter("season_mix",SeasonBlend);
        Art.BuildingFinish.SetShaderParameter("snowpack",SeasonBlend.Z);
    }

    public void Animate(float dt, bool reduced)
    {
        if (dt <= 0 || reduced || ClothFlags.ReducedMotion) return;
        _windTime += dt;
        Art.WindInFields(_windTime);
        foreach (var material in _weather) material.SetShaderParameter("season_time", _windTime);
    }
    public bool Night { get; private set; }
    internal void AnimateWithWind(ShaderMaterial material) => _weather.Add(material);

    private sealed record GroundCover(Groves Mesh, List<Transform3D> Poses, SpatialIndex<int> ByPosition, bool Permanent)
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
        var piers = new List<Point>();
        foreach (int id in _visiblePlots)
        {
            if (!game.State.Buildings.TryGetValue(id, out var site) || !Simulation.IsPort(site.Kind) ||
                game.Berth(site.Position) is not Point end) continue;
            int samples = (int)Math.Ceiling(site.Position.DistanceTo(end));
            for (int step = 0; step < samples; step++)
                piers.Add(Point.Lerp(site.Position, end, step / (float)samples));
        }
        foreach (var batch in _groundCover)
        {
            var hidden = new HashSet<int>();
            foreach (var center in piers)
                foreach (int index in batch.ByPosition.Around(center, 2))
                {
                    var p = batch.Poses[index].Origin;
                    if (new Point(p.X, p.Z).DistanceTo(center) < 1.84f) hidden.Add(index);
                }
            if (!batch.Permanent)
            {
                foreach (var center in _roadClearance.Concat(_railClearance))
                    foreach (int index in batch.ByPosition.Around(center, radius))
                    {
                        var p = batch.Poses[index].Origin;
                        if (new Point(p.X, p.Z).DistanceTo(center) <= radius)
                            hidden.Add(index);
                    }
            }
            foreach (int id in _visiblePlots)
            {
                // Road updates may precede removal of a demolished plot.
                if (!game.State.Buildings.TryGetValue(id, out var site) || PlotArea(site) is not Footprint plot) continue;
                if (batch.Permanent)
                    plot = plot with { HalfExtents = plot.HalfExtents + new Point(.56f,.56f) };
                float reach = Math.Max(plot.HalfExtents.X, plot.HalfExtents.Y) + .45f;
                foreach (int index in batch.ByPosition.Around(plot.Center, reach))
                {
                    var pos = batch.Poses[index].Origin;
                    if (plot.Contains(new Point(pos.X, pos.Z))) hidden.Add(index);
                }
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

    // Frustum checks, body placement and foot planting often revisit the
    // same points. Terrain is immutable for the lifetime of this view. Use
    // both coordinates verbatim so nearby feet never share a rounded height.
    private readonly record struct HeightSample(uint X, uint Y, float Height, bool Valid);
    private readonly HeightSample[] _heights = new HeightSample[1 << 15];

    internal float GroundHeight(Point point)
    {
        uint x = BitConverter.SingleToUInt32Bits(point.X), y = BitConverter.SingleToUInt32Bits(point.Y);
        uint hash = unchecked(x * 0x9e3779b1u + System.Numerics.BitOperations.RotateLeft(y * 0x85ebca77u, 11));
        ref var entry = ref _heights[(hash ^ hash >> 16) & (uint)(_heights.Length - 1)];
        if (!entry.Valid || entry.X != x || entry.Y != y)
            entry = new(x, y, Terrain.Height(point), true);
        return entry.Height;
    }

    public Vector3 Ground(Point p, float offset = 0) => new(p.X, GroundHeight(p) + offset, p.Y);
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
                FogEnabled = true, FogLightColor = new Color("#91abac"), FogDensity = 0.00020f,
                FogSunScatter = 0.18f
            };
        root.AddChild(new WorldEnvironment { Environment = _sky });
        BuildTerrain();
        BuildWater();
        BuildVegetation();
        CreateDaylight();
        _outlines.Mesh = _borderMesh;
        _political.Mesh = _fillMesh;
        root.AddChild(_political);
        root.AddChild(_outlines);
    }

    public void UpdateLight(bool daylight, bool midnight = false)
    {
        UpdateSeasons();
        float time = daylight ? .53f : midnight ? 0 : game.Calendar % 1;
        if (MathF.Abs(time - _lastSun) < .0025f) return;
        _lastSun = time;
        float height = MathF.Sin((time - .25f) * MathF.Tau);
        float day = Mathf.SmoothStep(-.20f, .28f, height);
        Night = day < .46f;
        _sun.RotationDegrees = new Vector3(-16 - Math.Max(0, height) * 23, -147 + time * 215, 0);
        Art.BuildingFinish.SetShaderParameter("window_night",1-day);
        _sun.LightEnergy = Mathf.Lerp(.35f, 1.10f, day);
        float sunset = day * (1 - Mathf.SmoothStep(.06f, .56f, height));
        _sun.LightColor = new Color("#b6cceb").Lerp(new Color("#fff0db"), day).Lerp(new Color("#ffa267"), sunset);
        _sky.FogLightColor = new Color("#41517c").Lerp(new Color("#a4c2cb"), day).Lerp(new Color("#efb48d"), sunset);
        _sky.AmbientLightColor = new Color("#a2c7fb").Lerp(new Color("#c5d6f2"), day);
        _sky.AmbientLightEnergy = Mathf.Lerp(.78f, .57f, day);
        SetSkyLight(day, sunset);
        _sky.BackgroundColor = new Color("#122632").Lerp(new Color("#183e50"), day);
    }

    private void BuildTerrain()
    {
        int cells = Math.Min(Math.Max(312, (int)MathF.Ceiling(Terrain.Half / 1.65f)),
            (int)MathF.Round(236 * Terrain.Half / 190));
        float step = Terrain.Half * 2 / cells;
        var vertices = new Vector3[cells + 1, cells + 1];
        for (int y = 0; y <= cells; y++)
        for (int x = 0; x <= cells; x++)
        {
            Point p = new(x * step - Terrain.Half, y * step - Terrain.Half);
            Point jitter = new(Terrain.Noise(p + new Point(8, 21), 2) - 0.5f, Terrain.Noise(p - new Point(9, 6), 2) - 0.5f);
            vertices[x, y] = Ground(p + jitter * .30f);
        }
        var mesh = new SurfaceTool();
        mesh.Begin(Mesh.PrimitiveType.Triangles);
        // A shared normal and tint at each junction keep the original
        // terrain silhouette without the flat triangular colour breaks.
        int stride = cells + 1;
        for (int y = 0; y <= cells; y++)
        for (int x = 0; x <= cells; x++)
        {
            var v = vertices[x, y];
            var across = vertices[Math.Min(x + 1, cells), y] - vertices[Math.Max(0, x - 1), y];
            var down = vertices[x, Math.Min(y + 1, cells)] - vertices[x, Math.Max(0, y - 1)];
            var normal = down.Cross(across).Normalized();
            mesh.SetNormal(normal);
            mesh.SetColor(LandColor(new Point(v.X, v.Z), Math.Max(2.31f, v.Y), normal.Y).SrgbToLinear());
            mesh.AddVertex(v);
        }
        for (int y = 0; y < cells; y++)
        for (int x = 0; x < cells; x++)
        {
            int a = x + y * stride, b = a + 1, c = b + stride, d = a + stride;
            if ((x + y) % 2 == 0)
            {
                mesh.AddIndex(a); mesh.AddIndex(b); mesh.AddIndex(c);
                mesh.AddIndex(a); mesh.AddIndex(c); mesh.AddIndex(d);
            }
            else
            {
                mesh.AddIndex(a); mesh.AddIndex(b); mesh.AddIndex(d);
                mesh.AddIndex(b); mesh.AddIndex(c); mesh.AddIndex(d);
            }
        }
        var surface = GD.Load<Shader>("res://View/Shaders/Terrain.gdshader");
        using var mask = Image.CreateFromData(MaskSize, MaskSize, false, Image.Format.Rg8, _wear);
        _plots = ImageTexture.CreateFromImage(mask);
        var turf = _ground = new ShaderMaterial { Shader = surface };
        turf.SetShaderParameter("strokes", SurfaceDetail.Tile);
        turf.SetShaderParameter("plots", _plots);
        turf.SetShaderParameter("surface_relief", GroundRelief.Texture);
        turf.SetShaderParameter("fractures", GroundRelief.Fractures);
        turf.SetShaderParameter("span", Terrain.Half * 2);
        turf.SetShaderParameter("cliff_up", 1 / MathF.Sqrt(1 + Terrain.MaximumGrade * Terrain.MaximumGrade));
        _weather.Add(turf);
        _seasonal.Add(turf);
        root.AddChild(new MeshInstance3D { Mesh = mesh.Commit(), MaterialOverride = turf });
    }

    public Color LandColor(Point p, float height, float up)
    {
        float tone = Terrain.Noise(p + new Point(71, 93), 8) * 0.7f + Terrain.Noise(p, 1.35f) * 0.3f;
        if (height < 0.13f)
            return new Color("#185a60").Lerp(new Color("#44796d"), tone);
        if (height < 2.3f)
            return new Color("#ac946f").Lerp(new Color("#d2bb92"), tone);
        if (up < 1 / MathF.Sqrt(1 + Terrain.MaximumGrade * Terrain.MaximumGrade) || height > 34)
            return new Color("#686d70").Lerp(new Color("#a39e91"), tone);
        if (up < 0.67f)
            return new Color("#778367").Lerp(new Color("#909b79"), tone);
        if (Terrain.NearDeposit(p, DepositKind.Forest, 0))
            return new Color("#435f49").Lerp(new Color("#6b8056"), tone);
        Color green = new Color("#56714a").Lerp(new Color("#96a569"), Terrain.Fertility(p));
        if (height > 19)
            green = green.Lerp(new Color("#809276"), Math.Clamp((height - 19) / 15, 0, 0.85f));
        return green.Lerp(new Color("#b1b880"), tone * 0.24f).Darkened((1 - tone) * 0.09f);
    }

    private void BuildWater()
    {
        var shader = GD.Load<Shader>("res://View/Shaders/Sea.gdshader");
        // Sample the actual coastline once. No screen-depth copy or per-frame terrain queries.
        const int resolution = 512;
        var depth = new byte[resolution * resolution];
        float span = Terrain.Half * 2;
        for (int y = 0; y < resolution; y++)
        for (int x = 0; x < resolution; x++)
        {
            Point point = new(((x + .5f) / resolution - .5f) * span, ((y + .5f) / resolution - .5f) * span);
            depth[y * resolution + x] = (byte)Math.Clamp((2.08f - Terrain.Height(point)) * (255 / 12f), 0, 255);
        }
        var water = _sea = new ShaderMaterial { Shader = shader };
        water.SetShaderParameter("depth_field", ImageTexture.CreateFromImage(Image.CreateFromData(resolution, resolution, false, Image.Format.R8, depth)));
        water.SetShaderParameter("span", span);
        water.SetShaderParameter("strokes", SurfaceDetail.Tile);
        _weather.Add(water);
        root.AddChild(new MeshInstance3D
        {
            Position = new Vector3(0, 0.08f, 0),
            // Cover the corners of the rotated world overview on wide screens.
            Mesh = new PlaneMesh { Size = Vector2.One * Terrain.Half * 8 },
            MaterialOverride = water,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
        });
    }

    internal void BeginPlots() => _nextPlots.Clear();

    internal void MarkPlot(int id) => _nextPlots.Add(id);

    internal void FinishPlots()
    {
        UpdateTrees();
        if (!_railTreesChanged && _visiblePlots.SetEquals(_nextPlots)) return;
        _railTreesChanged = false;
        (_visiblePlots, _nextPlots) = (_nextPlots, _visiblePlots);
        UpdateGround();
        ClearGroundCover();
    }

    // A tree's trunk, needles and offset crowns share one simulation ID.
    // The seed determines the full-size poses even for a young sapling.
    private IEnumerable<(int Layer, Transform3D Pose)> TreeParts(ForestTree tree)
    {
        float turn = tree.Turn, s = tree.Size;
        Point p = tree.Position;
        yield return (0, Pose(Ground(p, s * .82f), turn, new Vector3(s, s * 1.1f, s)));
        switch (tree.Species)
        {
            case 0:
                yield return (1, Pose(Ground(p, s * 2.15f), turn, new Vector3(s, s * 1.24f, s)));
                yield return (2, Pose(Ground(p, s * 3.5f), turn + .4f, new Vector3(s * .75f, s, s * .75f)));
                break;
            case 1:
                yield return (2, Pose(Ground(p, s * 2.23f), turn, new Vector3(s * 1.05f, s * 1.29f, s * 1.05f)));
                break;
            default:
                yield return (3, Pose(Ground(p, s * 2.46f), turn, new Vector3(s * 1.31f, s * 1.74f, s * 1.35f)));
                yield return (3, Pose(Ground(p + Point.Polar(turn, s * .72f), s * 2), turn, new Vector3(s, s * 1.1f, s)));
                yield return (3, Pose(Ground(p + Point.Polar(turn + 2.4f, s * .55f), s * 2.9f), turn, new Vector3(s * .73f, s, s)));
                break;
        }
    }

    private readonly HashSet<int> _treeUpdates = [];
    private int _plantedCount;

    private void ChangedTree(ForestTree tree) => _treeUpdates.Add(tree.Id);

    private void UpdateTrees()
    {
        while (_plantedCount < game.Trees.Count)
        {
            var tree = game.Trees[_plantedCount++];
            foreach (var (index, transform) in TreeParts(tree))
            {
                var layer = _canopies[index];
                layer.First.TryAdd(tree.Id, layer.Poses.Count);
                layer.TreeIds.Add(tree.Id);
                layer.Poses.Add(transform);
                layer.Mesh.Append(transform);
            }
        }
        if (_treeUpdates.Count == 0) return;
        foreach (int id in _treeUpdates)
        {
            var tree = game.Trees[id - 1];
            Vector3 rootPos = Ground(tree.Position, 0);
            foreach (var layer in _canopies)
            {
                if (!layer.First.TryGetValue(id, out int first)) continue;
                for (int i = first; i < layer.TreeIds.Count && layer.TreeIds[i] == id; i++)
                {
                    var pose = layer.Poses[i];
                    if (tree.Loads == 0) pose = new Transform3D(new Basis(), rootPos);
                    else if (tree.MatureDay > 0)
                    {
                        pose.Basis = pose.Basis.Scaled(Vector3.One * .32f);
                        pose.Origin = rootPos.Lerp(pose.Origin, .32f);
                    }
                    layer.Mesh.SetInstanceTransform(i, pose);
                }
            }
        }
        UpdateTreeShade();
        _treeUpdates.Clear();
    }

    private void BuildVegetation()
    {
        var random = new Random(game.State.Seed ^ 98712);
        List<Transform3D> trunks = [], pines = [], spruces = [], broadleaf = [], scrub = [], stone = [], ore = [];
        List<Transform3D> grass = [], dryGrass = [], berries = [];
        List<int> trunkIds = [], pineIds = [], spruceIds = [], broadleafIds = [];
        foreach (var deposit in Terrain.Deposits)
        {
            if (deposit.Kind == DepositKind.Forest) continue;
            const int count = 10;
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
                var rocks = deposit.Kind == DepositKind.Iron ? ore : stone;
                rocks.Add(Pose(Ground(p, s * .35f), turn, new Vector3(s * 1.17f, s, s * .82f)));
            }
        }
        List<Transform3D>[] layers = [trunks, pines, spruces, broadleaf];
        List<int>[] indices = [trunkIds, pineIds, spruceIds, broadleafIds];
        foreach (var tree in game.Trees)
        {
            foreach (var (layer, pose) in TreeParts(tree))
            {
                layers[layer].Add(pose);
                indices[layer].Add(tree.Id);
            }
            if (!tree.Harvestable) _treeUpdates.Add(tree.Id);
        }
        _plantedCount = game.Trees.Count;
        float spread = Terrain.Half * .94f;
        for (int i = 0; i < 24700; i++)
        {
            var p = new Point((2 * random.NextSingle() - 1) * spread, (2 * random.NextSingle() - 1) * spread);
            float height = Terrain.Height(p);
            if (height < 2 || height > 26 || Terrain.Slope(p) > 0.54f || Terrain.Capitals.Any(c => c.DistanceTo(p) < 6.2f) ||
                Terrain.Noise(p, 9) < 0.38f)
                continue;
            float s = 0.57f + random.NextSingle() * .8f;
            var group = i % 5 == 0 ? dryGrass : grass;
            group.Add(Pose(Ground(p, 0.07f), i * 2.399963f, new Vector3(s, s, s)));
        }
        for (int i = 0; i < 1250; i++)
        {
            var p = new Point((2 * random.NextSingle() - 1) * spread, (2 * random.NextSingle() - 1) * spread);
            if (Terrain.Height(p) < 1.6f || Terrain.Slope(p) > 0.6f || Terrain.Capitals.Any(c => c.DistanceTo(p) < 10))
                continue;
            float s = 0.31f + (float)random.NextDouble() * 0.42f;
            scrub.Add(Pose(Ground(p, 0.21f), i * 0.47f, new Vector3(s, s * 0.69f, s)));
        }
        Scatter(trunks, Art.Shape("cone", new Vector3(0.23f, 0.12f, 1.8f)), new Color("#67523c"), trees: trunkIds, close: Trunk, finish: Bark());
        Scatter(pines, Conifer(1.36f, 2.75f), new Color("#58866d"), wind: .07f, trees: pineIds,
            distant: Art.Shape("cone", new Vector3(1.23f, .07f, 2.84f)), close: () => Fir(1.36f,2.75f));
        Scatter(spruces, Conifer(1.27f, 3.16f), new Color("#80a16a"), wind: .09f, trees: spruceIds,
            distant: Art.Shape("cone", new Vector3(1.12f, .05f, 3.36f)), close: () => Fir(1.27f,3.16f));
        Scatter(broadleaf, Crown(false), new Color("#818f46"), wind: .11f, trees: broadleafIds, close: () => Crown(false,true),
            distant: Art.Shape("stone", Vector3.One));
        // The first plot pass paints the entire ground mask.
        UpdateTrees();
        game.TreeChanged += ChangedTree;
        root.TreeExiting += () => game.TreeChanged -= ChangedTree;
        Scatter(stone, Outcrop(false), Colors.White, permanent: true, finish: MineralFinish(false), close: () => Outcrop(false,true));
        Scatter(ore, Outcrop(true), Colors.White, permanent: true, finish: MineralFinish(true), close: () => Outcrop(true,true));
        Scatter(scrub, Crown(true), new Color("#7d9349"), clearForRoad: true, wind: .045f, close: () => Crown(true,true),
            distant: Art.Shape("stone", Vector3.One));
        Scatter(berries, BerryClusters(), new Color("#bd4330"), wind: .045f, permanent: true);
        Scatter(grass, Tuft(false), new Color("#a8b861"), false, true, .13f);
        Scatter(dryGrass, Tuft(true), Colors.White, false, true, .13f);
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

    private static ShaderMaterial Bark() => new() { Shader = new Shader { Code = """
        shader_type spatial;
        void fragment(){
            ALBEDO = mix(vec3(.126,.076,.045),COLOR.rgb,1.-step(.95,COLOR.r));
            ROUGHNESS = .96;
        }
        """ } };

    private Shader? _foliage;
    private ShaderMaterial Leaves(Color color, float wind)
    {
        _foliage ??= new Shader { Code = """
            shader_type spatial;
            render_mode cull_disabled, world_vertex_coords;
            uniform vec4 tint : source_color;
            uniform float sway;
            uniform sampler2D strokes : repeat_enable, filter_linear_mipmap;
            uniform vec3 season_mix;
            varying vec3 tree_position;
            varying float warmth;
            uniform float season_time;
            varying float light;
            void vertex() {
                vec3 base = MODEL_MATRIX[3].xyz;
                float phase = dot(base.xz, vec2(.45,.23));
                tree_position = VERTEX;
                warmth = .5 + .5 * sin(phase * 3.27);
                float height = VERTEX.y - base.y;
                float weight = clamp(sway > .12 ? height * 2. : .50 + height * .43, 0., 1.);
                float gust = sin(phase - season_time * 1.72) + .38 * sin(phase * 2.3 + season_time * 3.38);
                float breeze = .52 + .48*sin(.094*base.x-.65*season_time+.026*base.z);
                VERTEX.xz += vec2(1.,.43) * weight * sway * gust * (.68+1.35*breeze);
                VERTEX.z += .135 * sway * weight * sin(dot(VERTEX.xz,vec2(3.1,2.1))+season_time*4.74);
                light = .72 + weight * .50 + .06 * sin(phase * 3.27);
                // The original tuft and wildflower meshes share this shader
                // with the taller trees. Sink only short cover into deep snow.
                if (sway > .12) VERTEX = mix(VERTEX,base,smoothstep(.27,.76,season_mix.z));
            }
            void fragment() {
                vec2 p = tree_position.xz + tree_position.y * vec2(.32,.68);
                vec4 fleck = texture(strokes, p * .15);
                vec3 variation = mix(vec3(.72,.93,1.11), vec3(1.23,1.03,.74), warmth);
                vec3 leaf = tint.rgb * COLOR.rgb * light * variation * (.7 + .61 * fleck.g + .4 * (fleck.b-.45));
                float deciduous = smoothstep(.09,.108,sway);
                vec3 maple = mix(vec3(.42,.102,.021),vec3(.96,.51,.057),warmth);
                leaf = mix(leaf,leaf*vec3(1.23,1.04,.78),season_mix.x);
                leaf = mix(leaf,maple*light*(.5+.62*fleck.g),deciduous*season_mix.y*.96);
                leaf *= 1.-season_mix.z*.43;
                float snow = smoothstep(.62,1.53,season_mix.z*.84 + .7*(light-.99)+.58*(fleck.g-.4));
                ALBEDO = mix(leaf,vec3(.67,.79,.84)*(.75+.24*fleck.r),snow);
                // Sky fill on small sprays keeps unlit faces readable.
                float up = clamp(.45+.55*dot(NORMAL,mat3(VIEW_MATRIX)*vec3(0.,1.,0.)),0.,1.);
                vec3 detail = texture(strokes,p*.42).rgb;
                float micro = 1.-smoothstep(.04,.19,length(fwidth(p)));
                ALBEDO *= .97 + micro*((detail.b-.47)*.51 + (detail.g-.5)*.31);
                BACKLIGHT = leaf * (sway>.12 ? .47 : .24);
                if(sway>.12) NORMAL = normalize(mat3(VIEW_MATRIX)*vec3(0.,1.,0.));
                EMISSION = leaf * (.029+.065*up);
                if (sway > .12) {
                    vec3 bounce = vec3(.087,.127,.035)*mix(.65,1.,light);
                    ALBEDO = max(ALBEDO,bounce);
                    EMISSION += bounce*.19;
                }
                NORMAL = normalize(NORMAL+mat3(VIEW_MATRIX)*vec3(0.,.33,0.));
                ROUGHNESS = .94;
                SPECULAR = .16;
            }
            """ };
        var material = new ShaderMaterial { Shader = _foliage };
        material.SetShaderParameter("tint", color.SrgbToLinear());
        material.SetShaderParameter("sway", wind);
        material.SetShaderParameter("strokes", SurfaceDetail.Tile);
        _weather.Add(material);
        _seasonal.Add(material);
        return material;
    }

    private static Mesh Tuft(bool flowers)
    {
        using var mesh = new SurfaceTool();
        mesh.Begin(Mesh.PrimitiveType.Triangles);
        var rng = new Random(45);
        for (int i = 0; i < 20; i++)
        {
            float angle = i * 2.399963f;
            var along = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
            var right = along.Cross(Vector3.Up) * (.014f + .02f * rng.NextSingle());
            var foot = along * (.08f + .027f * i) - Vector3.Up * .09f;
            var tip = foot + along * (.07f + .12f * rng.NextSingle()) +
                Vector3.Up * (.21f + .22f * rng.NextSingle());
            var shade = Colors.White.Darkened(.28f * rng.NextSingle());
            Art.Triangle(mesh, foot - right, foot + right, tip, flowers ? new Color("#859642") * shade : shade);
            if (!flowers || i % 3 != 0) continue;
            var cross = along * .077f;
            var petals = right.Normalized() * .057f;
            var colour = i % 2 == 0 ? new Color("#e9b941") : new Color("#eddbbc");
            for(int j=0;j<5;j++)
            {
                float a=angle+j*Mathf.Tau/5;
                var edge=MathF.Sin(a)*cross+MathF.Cos(a)*petals;
                var side=edge.Cross(Vector3.Up)*.37f;
                var mid=tip+edge*.61f+Vector3.Up*.017f;
                Art.Triangle(mesh,tip,mid-side,mid+side,colour.Darkened(.09f));
                Art.Triangle(mesh,mid+side,mid-side,tip+edge+Vector3.Up*.024f,colour);
            }
        }
        return mesh.Commit();
    }

    private static Transform3D Pose(Vector3 p, float y, Vector3 scale) => new(new Basis(Vector3.Up, y).Scaled(scale), p);

    // Keep global indices for tree clearing and road clearance. The renderer
    // can now reject whole sections of woodland outside the camera frustum.
    private sealed class Groves
    {
        private readonly List<MultiMesh> _tiles = [];
        private readonly List<(MultiMesh Tile, int Slot)> _index;
        public Groves(Node3D parent, List<Transform3D> poses, Mesh shape, Material material, bool shadow)
        {
            _parent = parent;
            _material = material;
            _shadow = shadow;
            _shape = shape;
            _index = new(poses.Count);
            for (int i = 0; i < poses.Count; i++) _index.Add(default);
            const float span = 82;
            var groups = Enumerable.Range(0, poses.Count).GroupBy(i =>
                (MathF.Floor(poses[i].Origin.X / span), MathF.Floor(poses[i].Origin.Z / span)));
            foreach (var group in groups)
            {
                var tile = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                    Mesh = shape, InstanceCount = group.Count() };
                _tiles.Add(tile);
                int slot = 0;
                foreach (int id in group)
                {
                    _index[id] = (tile,slot);
                    tile.SetInstanceTransform(slot++,poses[id]);
                }
                parent.AddChild(new MultiMeshInstance3D
                {
                    Multimesh = tile, MaterialOverride = material,
                    CastShadow = shadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off
                });
            }
        }

        // Append in small spatial batches. Growing a forest never reallocates
        // the initial woodland or invalidates a saved transform index.
        private readonly Dictionary<(int X, int Y), MultiMesh> _nursery = [];
        private readonly Node3D _parent;
        private readonly Material _material;
        private readonly bool _shadow;
        private Mesh _shape;
        public void Append(Transform3D pose)
        {
            var key = (Mathf.FloorToInt(pose.Origin.X / 82), Mathf.FloorToInt(pose.Origin.Z / 82));
            if (!_nursery.TryGetValue(key, out var tile) || tile.VisibleInstanceCount == tile.InstanceCount)
            {
                tile = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                    Mesh = _shape, InstanceCount = 32, VisibleInstanceCount = 0 };
                _tiles.Add(tile);
                _nursery[key] = tile;
                _parent.AddChild(new MultiMeshInstance3D
                {
                    Multimesh = tile, MaterialOverride = _material,
                    CastShadow = _shadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off
                });
            }
            int slot = tile.VisibleInstanceCount;
            tile.SetInstanceTransform(slot, pose);
            tile.VisibleInstanceCount = slot + 1;
            _index.Add((tile, slot));
        }

        public void SetShape(Mesh shape)
        {
            _shape = shape;
            foreach (var tile in _tiles) tile.Mesh = shape;
        }

        public void Density(int percent)
        {
            foreach (var tile in _tiles) tile.VisibleInstanceCount = tile.InstanceCount * percent / 100;
        }

        public void SetInstanceTransform(int index, Transform3D pose)
        {
            var (tile,slot) = _index[index];
            tile.SetInstanceTransform(slot, pose);
        }
    }

    private readonly List<(Groves Group, Mesh Full, Mesh Far, Lazy<Mesh>? Near)> _foliageLod = [];
    private int _treeScale = 1;

    public void SetTreeScale(float metresPerPixel, bool close, bool prepare)
    {
        // Only the shared prototypes need to be built now. Leave the grove
        // instances on their ordinary meshes until they are large enough.
        if (prepare && !close && _coverPercent > 0)
            foreach (var entry in _foliageLod)
                if (entry.Near != null) _ = entry.Near.Value;
        int scale = metresPerPixel > (_treeScale==0 ? .125f : .142f) ? 0 : close ? 2 : 1;
        if (scale == _treeScale) return;
        _treeScale = scale;
        foreach (var (group, full, distant, near) in _foliageLod)
            group.SetShape(scale == 0 ? distant : scale == 2 && near != null ? near.Value : full);
    }

    private void Scatter(List<Transform3D> instances, Mesh mesh, Color color, bool shadows = true, bool clearForRoad = false,
        float wind = 0, List<int>? trees = null, bool permanent = false, Mesh? distant = null, Material? finish = null, Func<Mesh>? close = null)
    {
        Material material = finish ?? (wind > 0 ? Leaves(color, wind) : mesh is ArrayMesh ? Art.VertexPaint() : Art.Paint(color));
        var batch = new Groves(root, instances, mesh, material, shadows);
        if (distant != null || close != null)
            _foliageLod.Add((batch, mesh, distant ?? mesh, close == null ? null : new Lazy<Mesh>(close)));
        if (trees is not null)
        {
            var layer = new TreeLayer(batch, instances, trees);
            for (int i = 0; i < trees.Count; i++) layer.First.TryAdd(trees[i], i);
            _canopies.Add(layer);
        }
        if (clearForRoad || permanent)
        {
            var near = new SpatialIndex<int>(5);
            for (int i = 0; i < instances.Count; i++)
            {
                var position = instances[i].Origin;
                near.Add(new Point(position.X, position.Z), i);
            }
            _groundCover.Add(new GroundCover(batch, instances, near, permanent));
        }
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
