using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal sealed partial class WorldView
{
    private readonly Simulation _sim;
    private readonly Node3D _root;
    private readonly StrategyCamera _camera;
    private readonly RoadView _roads;
    private readonly SettlementOverlays _overlays;
    private readonly Dictionary<int, SiteModel> _sites = [];
    private readonly Dictionary<int, Node3D> _ruins = [];
    private readonly UnitView _units;
    private UnitView.Batch? _rankRings, _looseRings;
    private static readonly Color SelectionGold = new("#ffe9a5");
    private readonly UnitView.Batch _walls, _roofs, _roundRoofs;
    private readonly ChimneySmoke _smoke;
    private readonly SettlementLife _life;
    private bool _stillLife;
    private bool _wide, _closeArchitecture;
    private bool _openingScenery = DisplayServer.GetName() != "headless";
    private Point _detailCenter;
    private float _detailRange;
    private bool NearDetails(Point at) => _closeArchitecture &&
        (at-_detailCenter).LengthSquared <= _detailRange*_detailRange;
    private readonly List<SiteModel> _activeSites = [];
    private int _selectedSite;
    internal bool ShowSettlementSigns { get; set; } = true;
    internal int RevealedBuildings { get; private set; }
    internal int BatchedBuildings { get; private set; }
    private readonly ConstructionGhost _ghost;
    private readonly SettlementMarkers _settlements;
    private readonly ReconView _recon;
    private readonly FleetView _fleet;
    private readonly RailView _rail;
    private readonly MeshInstance3D _markers = new() { MaterialOverride = Art.VertexPaint(false, true), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
    private readonly ArrayMesh _markerMesh = new(), _windowMesh = new();
    private readonly MeshInstance3D _windows = new() { Visible = false, MaterialOverride = Art.Lanterns(),
        CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
    internal CombatView Combat { get; }
    private long _seenTick = -1;
    private int _siteCount = -1;
    private int _observer = -2;
    private int _siteRevision = -1;
    private long _lastLights = -1;
    internal Landscape Land { get; }
    internal NationVisuals Nations { get; }
    internal PopulationDensityView Density { get; }
    internal int VisibleCitizens => _units.DrawnCount;
    internal UnitView Units => _units;
    internal Point? FirstShiftLamp => _life.FirstShiftLamp;

    private sealed record SiteWorks(Node3D Root, Node3D Stakes, Node3D Foundation, Node3D Frame, Node3D Scaffolding, Node3D Damage);

    private sealed record SiteModel(Node3D Root, BuildingKind Kind, int Level, int Nation, int Era, ArchitectureTheme? Architecture)
    {
        public bool Matches(Building site)=>Kind==site.Kind && Era==(site.Design?.Installed??0) && Level==site.Level &&
            Nation==site.Nation && Architecture==site.Architecture;
        public SiteWorks? Works { get; set; }
        public float Phase, Velocity, Target;
        public Node3D[]? Animals;
        public Node3D? Structure { get; private set; }
        public Node3D? Animated { get; private set; }

        public void Attach(Node3D structure)
        {
            Structure = structure;
            Root.AddChild(structure);
            Animated = Kind switch
            {
                BuildingKind.Farm => structure.GetNodeOrNull<Node3D>("Crops"),
                BuildingKind.Windmill => structure.GetNodeOrNull<Node3D>("Sails"),
                BuildingKind.Pasture => structure.GetNodeOrNull<Node3D>("Herd"),
                BuildingKind.Gate => structure.GetNodeOrNull<Node3D>("Portcullis"),
                _ => null
            };
        }
        public (bool Visible, float Progress, bool Damage, bool Improving, float Crops)? LastState { get; set; }
    }

    public WorldView(Node3D root, Simulation sim, StrategyCamera camera)
    {
        _root = root;
        _camera = camera;
        _sim = sim;
        Nations = new NationVisuals(sim.State.Nations);
        Land = new Landscape(root, sim, Nations);
        Land.Create();
        Land.AnimateWithWind((ShaderMaterial)_windows.MaterialOverride);
        Density = new PopulationDensityView(root, sim);
        _roads = new RoadView(root, Land, sim);
        _overlays = new SettlementOverlays(root, Land, sim, camera);
        _units = new UnitView(root, sim, Land, Nations);
        _walls = new UnitView.Batch(root, Art.Shape("box", Vector3.One));
        _roofs = new UnitView.Batch(root, Art.Shape("plain", Vector3.One));
        _roundRoofs = new UnitView.Batch(root,Art.Shape("cone",new(.5f,.085f,1)));
        _smoke = new ChimneySmoke(root);
        _life = new SettlementLife(root);
        _ghost = new ConstructionGhost(root, Land, sim, Nations);
        _settlements = new SettlementMarkers(root, Land, sim, Nations);
        _recon = new ReconView(root, sim, Land, Nations);
        _fleet = new FleetView(root, sim, Nations);
        _rail = new RailView(root, sim, Land, Nations);
        _markers.Mesh = _markerMesh;
        _windows.Mesh = _windowMesh;
        root.AddChild(_markers);
        root.AddChild(_windows);
        Combat = new CombatView(root, sim, camera, Land, _units);
        // The first visible MultiMesh compiles its own shader variant in
        // the compatibility renderer. Prepare it on the opening map draw.
        if (sim.FieldArmy.Wings.Count >= 8 || sim.State.Citizens.Count >= 512)
        {
            _rankRings = SelectionBatch(.46f, .054f, 12);
            _looseRings = SelectionBatch(.83f, .16f, 16);
            _prepareMaterials = DisplayServer.GetName() != "headless";
            // An automated house can reach the structure stage during a
            // battle. Compile its architecture and retain just the mesh on
            // load, before the first frame that has to show the new roof.
            foreach (var nation in sim.State.Nations)
            {
                var model = Art.BuildingModel(BuildingKind.House, Nations.Color(nation.Id),
                    Nations.Flag(nation.Id), 1, nation.Profile!.Architecture, _structureMeshes);
                model.Free();
            }
        }
        _sim.Strike += Combat.Start;
        _units.FormationSound += Combat.FormationSound;
    }

    internal Node3D OpeningField()
    {
        // Use the same vertex layout, scale and material pair as a newly
        // planted field. The meshes stay in the map cache when the temporary
        // nodes are released, even on maps that have no fields yet.
        var nation = _sim.State.Nations[0];
        var plot = Art.BuildingModel(BuildingKind.Farm, Nations.Color(nation.Id), Nations.Flag(nation.Id),
            1, nation.Profile!.Architecture, _structureMeshes);
        plot.GetNode<Node3D>("Crops").Scale = new Vector3(1, .08f, 1);
        return plot;
    }

    internal readonly record struct PhaseTiming(long Frames, double TotalMs, double WorstMs);
    internal Dictionary<string, PhaseTiming> Phases { get; } = [];

    private long Mark(string stage, long start)
    {
        if (start == 0) return 0;
        long now = System.Diagnostics.Stopwatch.GetTimestamp();
        double elapsed = System.Diagnostics.Stopwatch.GetElapsedTime(start, now).TotalMilliseconds;
        var previous = Phases.GetValueOrDefault(stage);
        Phases[stage] = new(previous.Frames + 1, previous.TotalMs + elapsed, Math.Max(previous.WorstMs, elapsed));
        return now;
    }

    public void Render(float dt, int speed, bool political, HashSet<int> soldiers, HashSet<int> workers, int person, int site, Point? preview,
        BuildingKind? kind, bool valid, GatherSource? hover, HousingZone? housing = null, IReadOnlyList<Point>? line = null,
        Point? anchor = null, Point? gap = null, bool constantDaylight = false, bool reducedEffects = false,
        bool showHousing = false, int selectedDistrict = 0, bool shadows = true, int unitDetail = 2, bool profile = false,
        int buildingDetail = 2, int animationRange = 100, int shadowQuality = 2, bool dynamicLod = true, bool strategic = false, bool housingBlocked = false,
        bool preparingView = false)
    {
        long clock = profile ? System.Diagnostics.Stopwatch.GetTimestamp() : 0;
        float screenHeight = _camera.GetViewport().GetVisibleRect().Size.Y;
        float metresPerPixel = _camera.Size / Math.Max(1, screenHeight);
        float threshold = buildingDetail switch { 0 => 54, 1 => 38, 2 => 28, _ => 22 };
        bool wide = dynamicLod ? 3.35f / metresPerPixel < threshold * (_wide ? 1.07f : .93f) : buildingDetail == 0;
        float limit = buildingDetail >= 3 ? .087f : .068f;
        bool close = !wide && buildingDetail >= 2 && (!dynamicLod ||
            metresPerPixel < limit * (_closeArchitecture ? 1.08f : .96f));
        // Test a padded circle on coarse camera moves, including while paused.
        // A close zoom over one port must not bake every city on a huge island.
        float radius = _camera.Size * Math.Max(1.35f, .68f*(_camera.GetViewport().GetVisibleRect().Size.X/Math.Max(1,screenHeight))) + 30;
        if (_closeArchitecture != close || (close && ((_detailCenter-_camera.FocusPoint).LengthSquared > 144 ||
            Math.Abs(radius-_detailRange) > 10)))
        {
            _closeArchitecture = close;
            _detailCenter = _camera.FocusPoint;
            _detailRange = radius;
            foreach (var (id,model) in _sites)
                if (model.Structure is BuildingParts shell && model.LastState != null &&
                    _sim.State.Buildings.TryGetValue(id, out var plot))
                    shell.SetClose(NearDetails(plot.Position));
        }
        if (_seenTick != _sim.Tick || _siteCount != _sim.State.Buildings.Count || _observer != _sim.ObservationNation ||
            _siteRevision != _sim.State.RoadRevision || wide != _wide || site != _selectedSite)
        {
            if (wide != _wide || _observer != _sim.ObservationNation || _siteCount != _sim.State.Buildings.Count ||
                _siteRevision != _sim.State.RoadRevision) _lastLights = -1;
            _wide = wide;
            _selectedSite = site;
            _observer = _sim.ObservationNation;
            _seenTick = _sim.Tick;
            _siteCount = _sim.State.Buildings.Count;
            _siteRevision = _sim.State.RoadRevision;
            RenderSites();
        }
        // A zoom can otherwise create every roof and compile the grass
        // shader in the same frame. Limit opening work to nearby designs.
        bool prepareScenery = _openingScenery && buildingDetail >= 2;
        _openingScenery = false;
        if (prepareScenery && !close)
        {
            int budget = 12;
            foreach (var (id,model) in _sites)
                if (model.LastState != null && model.Structure is BuildingParts shell &&
                    _sim.State.Buildings.TryGetValue(id, out var plot) &&
                    (plot.Position-_camera.FocusPoint).LengthSquared < 120 * 120 &&
                    shell.PrepareClose() && --budget == 0) break;
        }
        // Gallery/heritage use can change while time is paused.
        RenderInstitutionWings(buildingDetail==0);
        clock = Mark("Buildings", clock);
        var viewport = _camera.GetViewport();
        var samples = buildingDetail >= 3 ? Viewport.Msaa.Msaa4X : buildingDetail >= 2 ? Viewport.Msaa.Msaa2X : Viewport.Msaa.Disabled;
        if (viewport.Msaa3D != samples) viewport.Msaa3D = samples;
        Land.SetLighting(buildingDetail);
        Land.SetTreeScale(metresPerPixel, _closeArchitecture, prepareScenery);
        Land.Meadow(_camera,buildingDetail,prepareScenery);
        Land.SetShadows(shadows, shadowQuality);
        clock = Mark("ShadowSettings", clock);
        Land.Animate(speed > 0 ? dt : 0, reducedEffects);
        _stillLife = reducedEffects || buildingDetail == 0 || _wide;
        Land.UpdateLight(constantDaylight, midnight: preparingView && !constantDaylight);
        AnimateSites(speed > 0 ? dt : 0, speed);
        if(_sim.HasAges){RenderFlights();RenderArmour();RenderSurface();}
        clock = Mark("Terrain", clock);
        RenderWindows();
        CastWindowLight(buildingDetail);
        var prepare = PrepareMaterials(preparingView);
        _smoke.Render(_camera, _sim, speed, dt, !_wide && !reducedEffects && !ClothFlags.ReducedMotion, prepare);
        clock = Mark("Lighting", clock);
        _units.Render(dt, speed, _camera, unitDetail, profile, reducedEffects, animationRange, dynamicLod, person, soldiers, preparingView ? prepare : null);
        _life.Draw(_sim, Land, _camera, speed > 0 ? dt * Math.Min(2, 1 + .32f * (speed - 1)) : 0,
            _stillLife, _units.Occupied);
        clock = Mark("Citizens", clock);
        _overlays.Housing(housing, showHousing, selectedDistrict, housingBlocked);
        Land.ShowBorders(political);
        if (ShowSettlementSigns) _settlements.Update(metresPerPixel, strategic || metresPerPixel > .18f);
        clock = Mark("Map", clock);
        _recon.Update();
        clock = Mark("Reconnaissance", clock);
        _fleet.Update(dt, speed, !reducedEffects);
        _rail.Update();
        clock = Mark("Transport", clock);
        _ghost.Show(kind, preview, valid);
        RenderMarkers(soldiers, workers, person, site, preview, kind, valid, hover, line, anchor, gap, prepare);
        Combat.Render(speed > 0 ? dt : 0, reducedEffects || ClothFlags.ReducedMotion, prepare);
        Mark("MarkersAndEffects", clock);
    }

    public Vector3 PersonPoint(Citizen citizen) => citizen.Wild?.Boat is Point boat
        ? Land.Ground(_boatsLast.TryGetValue(citizen.Id,out var skiff) ? skiff.Centre : boat,1.16f)
        : Land.Ground(_units.At(citizen), 1.16f);
    public string HousingPreview => _overlays.PreviewMessage;
    internal HousingOverlay HousingMap => _overlays.HousingMap;

    // The simulation chooses what is active once per tick. Moving parts
    // interpolate on render frames, without feeding a pose back to the game.
    internal void AnimateSites(float dt, int speed)
    {
        bool still = ClothFlags.ReducedMotion;
        float advance = dt * Math.Min(2, 1 + .32f * (speed - 1));
        if (_sim.HasFood)
        {
            RenderHusbandry(dt,speed);
            RenderWild(dt,speed);
            RenderIndustry(dt,speed);
            RenderFoodHints();
        }
        foreach (var view in _activeSites)
        {
            var part = view.Animated!;
            switch (view.Kind)
            {
                case BuildingKind.Gate:
                    view.Phase = still ? view.Target : Mathf.MoveToward(view.Phase, view.Target, advance * 1.75f);
                    part.Position = Vector3.Up * (2.25f * Mathf.SmoothStep(0, 1, view.Phase));
                    break;
                case BuildingKind.Windmill:
                    if (still) break;
                    view.Velocity = Mathf.Lerp(view.Velocity, view.Target, 1 - MathF.Exp(-advance * 2.4f));
                    view.Phase = (view.Phase + advance * view.Velocity * .82f) % Mathf.Tau;
                    part.Rotation = new Vector3(0, 0, -view.Phase);
                    break;
                case BuildingKind.Pasture:
                    if (!still) view.Phase += advance;
                    if (_wide || view.Animals is null) break;
                    for (int i = 0; i < view.Animals.Length; i++)
                        if (view.Animals[i].Visible) Art.Graze(view.Animals[i], i, view.Phase, view.Root.Position, Land);
                    break;
            }
        }
    }

    private void RenderSites()
    {
        _roads.Update();
        _overlays.Fortifications();
        _walls.Begin();
        _roofs.Begin();
        _roundRoofs.Begin();
        _smoke.Clear();
        _life.Clear();
        _activeSites.Clear();
        Land.BeginPlots();
        RevealedBuildings = BatchedBuildings = 0;
        int retained = 0;
        foreach (var site in _sim.State.Buildings.Values)
        {
            if (site.Kind == BuildingKind.Road)
                continue;
            if (_sites.TryGetValue(site.Id, out var previous) && !previous.Matches(site))
            {
                previous.Root.Visible=false;
                previous.Root.QueueFree();
                _sites.Remove(site.Id);
                previous = null;
            }
            if (previous != null) retained++;
            bool seen = _sim.CanSeeBuilding(_sim.ObservationNation, site);
            // Unseen sites with no existing model have no drawing or
            // construction work to retire. Previously visible sites still
            // go through the normal cleanup when fog covers them.
            if (!seen && previous == null) continue;
            if (seen) { RevealedBuildings++; Land.MarkPlot(site.Id); }
            bool damaged = site.Complete && site.Health < _sim.MaxStructureHealth(site) * .72f;
            // Release temporary meshes even when zooming out sends a newly
            // completed building straight to the distant batch.
            bool needsWorks = !site.Complete || (damaged || site.Improvement is not null) &&
                _sim.BuildingFootprint(site.Kind, site.Position) is not null;
            if (!needsWorks && previous?.Works is { } finished && !previous.Root.IsQueuedForDeletion())
            {
                finished.Root.Visible = false;
                finished.Root.QueueFree();
                previous.Works = null;
            }
            if (!seen || _wide && site.Complete && !damaged && site.Improvement is null && site.Id != _selectedSite &&
                site.Kind is BuildingKind.House or BuildingKind.Farm or BuildingKind.Pasture)
            {
                if (previous?.LastState is not null)
                {
                    previous.Root.Visible = false;
                    previous.LastState = null;
                }
                if (seen) DistantSite(site);
                continue;
            }
            var view = previous;
            if (view == null)
            {
                view = DrawSite(site);
                _sites.Add(site.Id, view);
                retained++;
            }
            if (!_wide && site.Complete && site.Health > 0)
            {
                if(site.Kind==BuildingKind.TownHall) _life.Add(view.Root.Position,site.Id,site.Design?.Installed??0);
                if(site.Kind==BuildingKind.TownHall&&site.Design?.Installed is >=1 and <=3)
                    _smoke.Add(view.Root.Position+new Vector3(-1.4f,1,3.08f),site.Id,false);
                else if (site.Kind == BuildingKind.House && _sim.Residents(site.Id) > 0&&site.Design?.Installed is not (>=9))
                    _smoke.Add(view.Root.Position + new Vector3(.94f, site.Level >= 4 ? 4.74f : 3.19f, -.5f), site.Id, false);
                else if (site.Factory is { Working: true, AirPause: false } && Art.ChimneyHeight(site.Kind) > 0)
                    _smoke.Add(view.Root.Position + new Vector3(-1.48f, Art.ChimneyHeight(site.Kind) + .14f, -.91f),
                        site.Id, true, site.Factory.FilterInstalled);
            }
            if (view.LastState == null && view.Structure is BuildingParts shell) shell.SetClose(NearDetails(site.Position));
            var state = (seen, site.Progress, damaged, site.Improvement is not null, site.CropStock);
            if (view.LastState == state && site.Kind is not (BuildingKind.Windmill or BuildingKind.Pasture or BuildingKind.Gate)) continue;
            view.LastState = state;
            view.Root.Visible = seen;
            bool staged = _sim.BuildingFootprint(site.Kind, site.Position) is not null;
            if (needsWorks)
            {
                var works = view.Works ??= MarkSite(view.Root, site);
                if (staged && (site.Complete || site.Progress >= .12f) && works.Foundation.GetChildCount() == 0)
                    DrawWorks(works, site);
                works.Stakes.Visible = !site.Complete && site.Progress < .2f;
                works.Foundation.Visible = staged && !site.Complete && site.Progress is >= .12f and < .76f;
                works.Frame.Visible = staged && !site.Complete && site.Progress is >= .32f and < .76f;
                works.Scaffolding.Visible = staged && ((!site.Complete && site.Progress is >= .44f and < .97f) || site.Improvement is not null);
                works.Damage.Visible = staged && damaged;
            }
            // A plot can be cancelled while it is still marked with stakes.
            // Build the detailed model once, on the first frame that needs it.
            bool showStructure = site.Complete || site.Progress >= (staged ? .76f : .43f);
            if (showStructure && view.Structure == null) DrawStructure(view, site);
            if (view.Structure == null) continue;
            view.Structure.Visible = showStructure;
            if (_sim.HasFood && site.Kind is BuildingKind.Farm or BuildingKind.Pasture && view.Animated is not null)
            {
                view.Animated.Visible = false;
                continue;
            }
            if (site.Kind == BuildingKind.Farm && view.Animated is Node3D crops)
                crops.Scale = new Vector3(1, Math.Max(.08f, site.CropStock / _sim.Rules.Buildings[site.Kind].Crops), 1);
            if (view.Animated is null || site.Kind == BuildingKind.Farm) continue;
            if (site.Kind == BuildingKind.Gate)
            {
                view.Root.Rotation = _sim.DefenseAxis(site.Nation, site.Position) is Point facing
                    ? new Vector3(0, Mathf.Atan2(-facing.Y, facing.X), 0) : Vector3.Zero;
                view.Target = _sim.GateOpens(site) ? 1 : 0;
            }
            else if (site.Kind == BuildingKind.Windmill)
                view.Target = _sim.WorkingInside(site) > 0 ? 1 : 0;
            else if (site.Kind == BuildingKind.Pasture)
            {
                if (view.Animals is null)
                {
                    view.Phase = site.Id % 431;
                    view.Animals = view.Animated.GetChildren().OfType<Node3D>().ToArray();
                }
                int count = Math.Clamp((int)MathF.Ceiling(site.CropStock / 14), 1, 5);
                for (int i = 0; i < view.Animals.Length; i++)
                    view.Animals[i].Visible = site.Complete && i < count;
            }
            if (site.Complete) _activeSites.Add(view);
        }
        _walls.End();
        _roofs.End();
        _roundRoofs.End();
        Land.FinishPlots();
        // A demolition and placement can leave the building count unchanged.
        // Count exact model hits above so only a missing ID needs a removal scan.
        if (retained != _sites.Count)
        {
            foreach (int id in _sites.Keys.Where(id => !_sim.State.Buildings.ContainsKey(id)).ToArray())
            {
                _sites[id].Root.QueueFree();
                _sites.Remove(id);
            }
        }
        RenderRuins();
    }

    internal void CheckConstructionStages()
    {
        var hall = _sim.State.Buildings.Values.First(b => b.Nation == 0 && b.Kind == BuildingKind.TownHall);
        var before = (hall.Progress, hall.Health, hall.Improvement);
        try
        {
            RenderSites();
            var model = _sites[hall.Id];
            if (model.Works is not null) throw new InvalidOperationException("A finished hall kept its construction models.");
            // Re-enter as a newly discovered foundation, with no finished model.
            _sites.Remove(hall.Id);
            model.Root.QueueFree();
            hall.Progress = .05f;
            RenderSites();
            model = _sites[hall.Id];
            if (model.Works is not { Stakes.Visible: true, Foundation.Visible: false } ||
                model.Works.Foundation.GetChildCount() != 0 || model.Structure != null)
                throw new InvalidOperationException("The marked plot needs stakes.");
            hall.Progress = .5f;
            RenderSites();
            if (model.Works is not { Stakes.Visible: false, Frame.Visible: true, Foundation.Visible: true, Scaffolding.Visible: true })
                throw new InvalidOperationException("The half-built hall lost its frame.");
            if (model.Works.Scaffolding.GetChildCount() != 1 ||
                model.Works.Scaffolding.GetChild(0) is not MeshInstance3D { Mesh: ArrayMesh platform } ||
                platform.GetSurfaceCount() != 1)
                throw new InvalidOperationException("Expected one shared surface for the work platforms.");
            if (model.Works.Frame.GetChildCount() == 0 || model.Structure != null)
                throw new InvalidOperationException("Incorrect half-built geometry");
            hall.Progress = .8f;
            RenderSites();
            var structure = model.Structure;
            if (structure is not { Visible: true }) throw new InvalidOperationException("Missing late-stage structure");
            hall.Progress = 1;
            RenderSites();
            if (model.Works is not null || model.Structure != structure || !structure.Visible)
                throw new InvalidOperationException("Completed building failed to release scaffolds.");
            hall.Health /= 2;
            hall.Improvement = new BuildingImprovement();
            RenderSites();
            if (model.Works is not { Scaffolding.Visible: true, Damage.Visible: true } ||
                model.Works.Scaffolding.GetChild<MeshInstance3D>(0).Mesh != platform)
                throw new InvalidOperationException("A repair needs the original platform design and visible damage.");
        }
        finally
        {
            (hall.Progress, hall.Health, hall.Improvement) = before;
            RenderSites();
        }
        if (_sites[hall.Id].Works is not null) throw new InvalidOperationException("Repair meshes remained after completion.");
        GD.Print("Construction meshes verified foundation, frame, repair, damage and release.");
    }

    private void DistantSite(Building site)
    {
        BatchedBuildings++;
        var ground = Land.Ground(site.Position, .07f);
        var banner = Nations.Color(site.Nation);
        void Box(Vector3 size, Vector3 offset, Color tint) =>
            _walls.Put(new Transform3D(Basis.Identity.Scaled(size), ground + offset), tint);
        if (site.Kind == BuildingKind.House)
        {
            var theme=site.Architecture ?? _sim.State.Nations[site.Nation].Profile!.Architecture;
            var (wall, roof) = Art.ThemeColours(theme, banner);
            if (Art.DistantHome(theme, site.Design?.Installed ?? 0, site.Level, ground, wall, roof, _walls, _roofs, _roundRoofs)) return;
            float height = site.Level >= 4 ? 3.55f : 2;
            Box(new(3.35f, height, 2.8f), new(0, height / 2, 0), site.Level == 1 ? Art.Wood.Lightened(.15f) : wall);
            Box(new(.68f, 1.45f, .16f), new(0, .73f, 1.41f), Art.Dark);
            Box(new(.53f, 1.4f, .53f), new(.94f, height + .6f, -.5f), Art.Stone);
            _roofs.Put(new Transform3D(Basis.Identity.Scaled(new Vector3(3.8f, 1.18f, 3.24f)), ground + Vector3.Up * height), roof);
            return;
        }
        bool grain = site.Kind == BuildingKind.Farm;
        float stock = Mathf.Clamp(site.CropStock / Math.Max(1, _sim.Rules.Buildings[site.Kind].Crops), 0, 1);
        Box(new(6.2f, .24f, 4.8f), new(0, .1f, 0), grain ? new("#80613b") : new("#648052"));
        for (int i = -2; i <= 2; i++)
            Box(new(.79f, .14f + .48f * stock, grain ? 4.25f : .65f),
                new(i * 1.12f, .19f + .23f * stock, grain ? 0 : i % 2),
                grain ? new Color("#a48246").Lerp(new("#d2bb57"), stock) : Art.Linen);
        Box(new(6.2f, .25f, .14f), new(0, .43f, 2.4f), banner);
    }

    private void RenderRuins()
    {
        foreach (var ruin in _sim.State.Ruins.Values)
        {
            if (ruin.RestoredBy != 0 || ruin.ClearedDay != 0 || _sim.At(ruin.Position) is not null || _sim.VisibilityAt(_sim.ObservationNation, ruin.Position) != Sight.Visible)
            {
                if (_ruins.Remove(ruin.Id, out var covered)) covered.QueueFree();
                continue;
            }
            if (_ruins.ContainsKey(ruin.Id)) continue;
            float size = Math.Min(3.3f, _sim.Rules.Buildings[ruin.Kind].Radius);
            var rubble = new Node3D { Position = Land.Ground(ruin.Position, .05f) };
            for (int i = 0; i < 6; i++)
            {
                var point = Point.Polar(i * 2.3999f, (.22f + i * .10f) * size);
                Art.Box(rubble, new Vector3(size * .37f, .23f + (i % 3) * .20f, size * .28f),
                    new Vector3(point.X, .19f, point.Y), (i % 2 == 0 ? Art.Stone : Art.Wood).Darkened(.26f), i * .46f);
            }
            _root.AddChild(rubble);
            _ruins.Add(ruin.Id, rubble);
        }
    }

    private readonly Dictionary<StructureKey, ArrayMesh> _structureMeshes = [];

    private SiteModel DrawSite(Building site)
    {
        var root = new Node3D { Position = Land.Ground(site.Position, 0.07f) };
        _root.AddChild(root);
        return new SiteModel(root, site.Kind, site.Level, site.Nation, site.Design?.Installed ?? 0, site.Architecture);
    }

    internal static void CheckArchitectureRefresh()
    {
        var home=new Building { Kind=BuildingKind.House, Architecture=ArchitectureTheme.Nordic };
        var root=new Node3D();
        try
        {
            var cached=new SiteModel(root,home.Kind,home.Level,home.Nation,0,home.Architecture);
            if(!cached.Matches(home))throw new InvalidOperationException("Unchanged home lost its cached model.");
            home.Architecture=ArchitectureTheme.GardenCity;
            if(cached.Matches(home))throw new InvalidOperationException("Redesigned home retained the old architecture.");
        }
        finally { root.Free(); }
    }

    private void DrawStructure(SiteModel view, Building site)
    {
        var architecture = site.Architecture ?? _sim.State.Nations[site.Nation].Profile!.Architecture;
        var structure = Art.BuildingModel(site.Kind, Nations.Color(site.Nation), Nations.Flag(site.Nation), site.Level, architecture, _structureMeshes,site.Design?.Installed??0);
        if (structure is BuildingParts shell) shell.SetClose(NearDetails(site.Position));
        view.Attach(structure);
        if (Simulation.IsPort(site.Kind) && _sim.Berth(site.Position) is Point berth)
            AddPier(structure, view.Root.Position, site.Position, berth);
    }

    private SiteWorks MarkSite(Node3D parent, Building site)
    {
        var root = new Node3D();
        var stakes = new Node3D();
        parent.AddChild(root);
        root.AddChild(stakes);
        var rule = _sim.Rules.Buildings[site.Kind];
        for (int i = 0; i < 4; i++)
        {
            var p = Point.Polar((i + 0.5f) * MathF.PI / 2, rule.Radius * 0.83f);
            Art.Box(stakes, new Vector3(0.19f, 0.83f, 0.19f), new Vector3(p.X, 0.39f, p.Y), Art.Wood);
        }
        var foundation = new Node3D { Visible = false };
        var frame = new Node3D { Visible = false };
        var scaffold = new Node3D { Visible = false };
        var damage = new Node3D { Visible = false };
        root.AddChild(foundation);
        root.AddChild(frame);
        root.AddChild(scaffold);
        root.AddChild(damage);
        return new SiteWorks(root, stakes, foundation, frame, scaffold, damage);
    }

    private void DrawWorks(SiteWorks works, Building site)
    {
        var (_, _, foundation, frame, scaffold, damage) = works;
        if (_sim.BuildingFootprint(site.Kind, site.Position) is Footprint footprint)
        {
            var extent = footprint.HalfExtents * .92f;
            float height = site.Kind is BuildingKind.Watchtower or BuildingKind.TownHall ? 3.9f : 2.65f;
            Art.Box(foundation, new Vector3(extent.X * 2, .31f, extent.Y * 2), new Vector3(0, .12f, 0), Art.Stone);
            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
            {
                Art.Box(frame, new Vector3(.18f, height, .18f), new Vector3(x * extent.X * .85f, height * .5f, z * extent.Y * .86f), Art.Wood);
            }
            for (int z = -1; z <= 1; z += 2)
            {
                Art.Box(frame, new Vector3(extent.X * 1.85f, .19f, .16f), new Vector3(0, height * .87f, z * extent.Y * .86f), Art.Wood);
            }
            scaffold.AddChild(new MeshInstance3D
            {
                Mesh = Art.Shape("scaffold", new Vector3(extent.X, height, extent.Y)),
                MaterialOverride = Art.BuildingFinish
            });
            for (int i = 0; i < 3; i++)
                Art.Box(damage, new Vector3(.38f + i * .14f, .17f, .35f),
                    new Vector3((i - 1) * .66f, .14f, extent.Y + .21f), Art.Stone.Darkened(.28f), i * .43f);
        }
    }

    private void AddPier(Node3D structure, Vector3 origin, Point shore, Point berth)
    {
        Point span = berth - shore;
        float length = span.Length;
        Point forward = span * (1 / length);
        Point side = new(-forward.Y, forward.X);
        float yaw = Mathf.Atan2(forward.X, forward.Y);
        // Piers follow this berth's actual bank. Bake the unique span once instead of drawing each board.
        var pier = new BuildingParts();
        int count = Math.Max(1, Mathf.CeilToInt((length - 3.7f) / .48f));
        Vector3? left = null, right = null;
        Color hemp = new("#c5a571");
        for (int i = 0; i < count; i++)
        {
            float distance = 2.4f + i * .48f;
            bool landing = i >= count - 4;
            float width = landing ? 2.52f : 1.72f;
            var at = shore + forward * distance;
            var ground = Land.Ground(at);
            float top = Math.Max(.49f, ground.Y + .24f);
            var deck = new Vector3(at.X, top, at.Y) - origin;
            Art.Box(pier, new(width, .2f, .475f), deck, Art.Wood.Lightened(.18f + (i * 7 % 11) * .012f), yaw);
            if (i > 0 && i != count - 1 && (i % 4 != 0 || count - 1 - i <= 2)) continue;
            for (int edge = -1; edge <= 1; edge += 2)
            {
                var mark = at + side * ((width * .5f - .12f) * edge);
                float baseHeight = Math.Min(top - .12f, Land.Terrain.Height(mark) - .18f);
                float postHeight = top + .84f - baseHeight;
                var cap = new Vector3(mark.X, top + .84f, mark.Y) - origin;
                Art.Cone(pier, .134f, .102f, postHeight, cap - Vector3.Up * (postHeight * .5f), Art.Wood.Darkened(.16f));
                Art.Cone(pier, .122f, .118f, .13f, cap - Vector3.Up * .22f, hemp);
                Art.Cone(pier, .10f, .098f, .04f, cap, Art.Linen);
                var knot = cap - Vector3.Up * .235f;
                if ((edge < 0 ? left : right) is Vector3 last)
                {
                    var middle = (last + knot) * .5f - Vector3.Up * .21f;
                    Art.Beam(pier, last, middle, .047f, hemp);
                    Art.Beam(pier, middle, knot, .047f, hemp);
                    Art.Beam(pier, last - Vector3.Up * .72f, knot - Vector3.Up * .72f, .156f, Art.Wood.Darkened(.19f));
                }
                if (edge < 0) left = knot;
                else right = knot;
            }
        }
        pier.Finish([], default);
        structure.AddChild(pier);
    }

    public int[] TracedCitizens { get; set; } = [];
    public SupplyRouteReport? TracedSupply { get; set; }

    private bool _prepareMaterials;
    private Node3D? _loadingStake;

    private Vector3? PrepareMaterials(bool preparingView)
    {
        if (_loadingStake != null)
        {
            _loadingStake.QueueFree();
            _loadingStake = null;
        }
        if ((!_prepareMaterials && !preparingView) || !_camera.IsInsideTree()) return null;
        _prepareMaterials = false;
        _rankRings ??= SelectionBatch(.46f, .054f, 12);
        // During loading the panel hides the sample even on a bare map.
        // Present the same mesh variants under both daylight and lamps.
        var below = Land.Ground(_camera.FocusPoint, preparingView ? 1 : -4);
        // A plot uses a regular opaque mesh, separate from the instanced
        // soldiers and finished buildings. Keep it only for this draw.
        _loadingStake = new Node3D { Position = below };
        Art.Box(_loadingStake, new(.19f, .83f, .19f), Vector3.Zero, Art.Wood);
        _root.AddChild(_loadingStake);
        return below;
    }

    private UnitView.Batch SelectionBatch(float radius, float width, int sides)
    {
        using var ring = new SurfaceTool();
        ring.Begin(Mesh.PrimitiveType.Triangles);
        for (int i = 0; i < sides; i++)
            Landscape.DrawRibbon(null, ring, Point.Polar(Mathf.Tau * i / sides, radius),
                Point.Polar(Mathf.Tau * (i + 1) / sides, radius), width, 0, Colors.White);
        return new UnitView.Batch(_root, ring.Commit(), true);
    }

    private void RenderMarkers(HashSet<int> selected, HashSet<int> workers, int person, int site, Point? preview,
        BuildingKind? kind, bool valid, GatherSource? hover, IReadOnlyList<Point>? line, Point? anchor, Point? gap,
        Vector3? prepare)
    {
        bool batched = selected.Count >= 48;
        if (batched) _rankRings ??= SelectionBatch(.46f, .054f, 12);
        _rankRings?.Begin(batched ? selected.Count : 0);
        _looseRings?.Begin();
        if (!batched && prepare is Vector3 below) _rankRings!.PrepareMaterial(below);
        bool needsSurface = (!batched && selected.Count > 0) || workers.Count > 0 || person != 0 ||
            site != 0 || preview != null || line is { Count: > 0 } || hover != null ||
            TracedCitizens.Length != 0 || TracedSupply != null;
        if (batched)
        {
            foreach (int id in selected)
            {
                if (!TryPersonPosition(id, out var p)) continue;
                var soldier = _sim.State.Citizens[id];
                bool ranked = soldier.Field is { Wing: > 0 };
                // Keep both original ring sizes when soldiers leave a wing.
                // Only the larger standard aura needs a ground-following mesh.
                var rings = ranked ? _rankRings! : (_looseRings ??= SelectionBatch(.83f, .16f, 16));
                float radius = ranked ? .46f : .83f;
                var centre = Land.Ground(p);
                var x = (Land.Ground(p + new Point(radius, 0)) - centre) / radius;
                var z = (Land.Ground(p + new Point(0, radius)) - centre) / radius;
                rings.Put(new Transform3D(new Basis(x, Vector3.Up, z), centre + Vector3.Up * .52f), SelectionGold);
                needsSurface |= soldier.Unit == UnitKind.FlagBearer;
            }
        }
        _rankRings?.End();
        _looseRings?.End();
        if (!needsSurface && prepare == null)
        {
            _markers.Visible = false;
            return;
        }
        _markers.Visible = true;
        using var mesh = new SurfaceTool();
        mesh.Begin(Mesh.PrimitiveType.Triangles);
        if (!needsSurface && prepare is Vector3 sample)
        {
            // Standards and small selections also use a non-instanced ribbon.
            var a = new Point(sample.X, sample.Z);
            Landscape.DrawRibbon(null, mesh, a, a + new Point(.5f, 0), .05f, sample.Y, SelectionGold);
        }
        if(_sim.HasAges&&_sim.FlightBase(_sim.ObservationNation,site) is Point runway)
            Ring(mesh,runway,_sim.PatrolRadius(_sim.ObservationNation),.23f,Ui.Gold,140);
        if(_sim.HasAges&&_sim.State.Buildings.TryGetValue(site,out var station)&&station.Nation==_sim.ObservationNation&&
            station.Complete&&station.Kind is BuildingKind.PowerStation or BuildingKind.Substation or BuildingKind.Spaceport)
        {
            Ring(mesh,station.Position,_sim.GridReach(station),.11f,new Color("7dd6df"),96);
            foreach(var target in _sim.GridArea(station))
            {
                if(target.Design!.FedBy==station.Id&&target!=station)
                    Land.Ribbon(mesh,station.Position,target.Position,.17f,.6f,new Color("8bdbbb"));
                if(!_sim.Connected(target))Ring(mesh,target.Position,2.4f,.2f,Ui.Red,24);
            }
            if(station.Design!.CargoUntil>_sim.Day)
            {
                Ring(mesh,station.Position,6,.12f,Ui.Gold,40);
                Ring(mesh,station.Position+Point.Polar((float)_sim.Time*.7f,6),.48f,.4f,Ui.Gold,8);
            }
        }
        if (TracedSupply is { Path.Length: > 1 } plan && selected.Contains(plan.Recipient))
        {
            for (int i = 1; i < plan.Path.Length; i++)
            {
                var a = plan.Path[i - 1];
                var b = plan.Path[i];
                int segments = Math.Max(1, (int)Math.Ceiling(a.DistanceTo(b) / 2));
                for (int j = 0; j < segments; j++)
                    Land.Ribbon(mesh, Point.Lerp(a, b, j / (float)segments), Point.Lerp(a, b, (j + .80f) / segments),
                        .26f, .48f, plan.Exposed ? Ui.Red : Ui.Gold);
            }
        }
        foreach (int id in TracedCitizens)
        {
            if (!_sim.State.Citizens.TryGetValue(id, out var traveler) || traveler.Nation != 0 ||
                !traveler.Moving || traveler.Embarked != 0) continue;
            var fromPoint = traveler.Position;
            for (int index = traveler.Waypoint; index < traveler.Path.Count; index++)
            {
                var toPoint = traveler.Path[index];
                int count = Math.Clamp((int)Math.Ceiling(fromPoint.DistanceTo(toPoint) / 2), 1, 100);
                for (int part = 0; part < count; part++)
                    Land.Ribbon(mesh, Point.Lerp(fromPoint, toPoint, part / (float)count),
                        Point.Lerp(fromPoint, toPoint, (part + .84f) / count), .19f, .46f, Ui.Gold);
                fromPoint = toPoint;
            }
        }
        foreach (int id in selected)
            if (TryPersonPosition(id, out var p))
            {
                if (!batched)
                {
                    if (_sim.State.Citizens[id].Field is { Wing: > 0 }) Ring(mesh, p, .46f, .054f, SelectionGold, 12);
                    else Ring(mesh, p, .83f, .16f, SelectionGold, 16);
                }
                if (_sim.State.Citizens[id].Unit == UnitKind.FlagBearer)
                    for (int i = 0; i < 40; i++)
                    {
                        float radius = _sim.Rules.Units[UnitKind.FlagBearer].StandardRadius;
                        Land.Ribbon(mesh, p + Point.Polar(Mathf.Tau * i / 40, radius),
                            p + Point.Polar(Mathf.Tau * (i + .58f) / 40, radius), .11f, .31f, new Color("#ddbd7c"));
                    }
            }
        foreach (int id in workers)
            if (TryPersonPosition(id, out var worker))
                Ring(mesh, worker, 0.83f, 0.16f, new Color("#9be4ba"), 16);
        if (person != 0 && !selected.Contains(person) && TryPersonPosition(person, out var individual))
            Ring(mesh, individual, 0.96f, 0.18f, new Color("#fff2bc"), 16);
        if (_sim.State.Buildings.TryGetValue(site, out var building))
            Ring(mesh, building.Position, _sim.Rules.Buildings[building.Kind].Radius + 0.45f, 0.21f, new Color("#ffe6a1"), 34);
        if (preview is Point at && kind is BuildingKind type)
        {
            Ring(mesh, at, _sim.Rules.Buildings[type].Radius, 0.31f, new Color(valid ? "#f6dda0" : "#f37a69"), 30);
            if (_sim.BuildingFootprint(type, at) is Footprint footprint)
            {
                var size = footprint.HalfExtents;
                Point[] corners = [at - size, at + new Point(size.X, -size.Y), at + size, at + new Point(-size.X, size.Y)];
                for (int i = 0; i < 4; i++)
                    Land.Ribbon(mesh, corners[i], corners[(i + 1) % 4], .15f, .38f, valid ? Ui.Gold : Ui.Red);
                if (type != BuildingKind.Watchtower || _sim.WallAt(0, at) == null)
                {
                    // The outer guide marks the nearest centre line for a road.
                    float lane = _sim.Rules.Buildings[BuildingKind.Road].Radius;
                    for (int i = 0; i < 4; i++)
                    {
                        Point offset = Point.Polar((i - 1) * MathF.PI / 2, lane);
                        Land.Ribbon(mesh, corners[i] + offset, corners[(i + 1) % 4] + offset, .08f, .32f, new Color("#80cbd4"));
                    }
                }
            }
            var rule = _sim.Rules.Buildings[type];
            if (rule.Range > 0)
                Ring(mesh, at, rule.Range, .1f, new Color("#e3bd76"), 64);
            if (rule.ProcessingRange > 0)
                Ring(mesh, at, rule.ProcessingRange, .1f, Ui.Gold, 64);
            if (rule.DropOff is not null)
                Ring(mesh, at, 9, .1f, new Color("#9bdaba"), 44);
        }
        if (hover is GatherSource source)
            Ring(mesh, source.Position, source.Radius, 0.28f, new Color("#9bdaba"), 38);
        if (line is not null)
        {
            Point? last = anchor;
            foreach (Point point in line)
            {
                Ring(mesh, point, .62f, .15f, Ui.Green, 12);
                if (last is Point from) Land.Ribbon(mesh, from, point, .29f, .44f, Ui.Green);
                last = point;
            }
            if (gap is Point blocked)
            {
                Ring(mesh, blocked, .80f, .19f, Ui.Red, 16);
                if (last is Point from) Land.Ribbon(mesh, from, blocked, .17f, .44f, Ui.Red);
            }
        }
        _markerMesh.ClearSurfaces();
        mesh.Commit(_markerMesh);
    }

    private void Ring(SurfaceTool mesh, Point p, float radius, float width, Color color, int sides)
    {
        for (int i = 0; i < sides; i++)
            Land.Ribbon(mesh, p + Point.Polar(MathF.Tau * i / sides, radius),
                p + Point.Polar(MathF.Tau * (i + 1) / sides, radius), width, 0.52f, color);
    }

    public bool WindowLights { get; set; } = true;

    private void RenderWindows()
    {
        _windows.Visible = WindowLights && Land.Night && !_wide;
        long second = _sim.Tick / _sim.Rules.TickRate;
        if (!_windows.Visible || _lastLights == second) return;
        _lastLights = second;
        _litOpenings.Clear();
        _lightsChanged = true;
        using var windows = new SurfaceTool();
        windows.Begin(Mesh.PrimitiveType.Triangles);
        foreach (var site in _sim.State.Buildings.Values)
        {
            if (!site.Complete || site.Health <= 0 || site.Kind is BuildingKind.Wall or BuildingKind.Road ||
                !_sites.TryGetValue(site.Id, out var view) || !_sim.CanSeeBuilding(_sim.ObservationNation, site)) continue;
            var placement = view.Root.Transform;
            var origin = placement.Origin;
            if (site.Kind == BuildingKind.TownHall && (site.Design?.Installed ?? 0) is 0 or >=4 and <=8)
            {
                var theme = site.Architecture ?? _sim.State.Nations[site.Nation].Profile!.Architecture;
                float height = (theme == ArchitectureTheme.Nordic ? 8.25f : 6.93f) - .58f;
                for (int side = -1; side <= 1; side += 2)
                {
                    var pane = origin + new Vector3(side * .39f, height, 1.68f);
                    Quad(pane, Vector3.Right * .176f, Vector3.Up * .383f, 0);
                    Quad(pane + Vector3.Back * .038f, Vector3.Right * .74f, Vector3.Up * .85f, 1);
                    Lamp(placement, Art.HallLamp, side);
                }
            }
            if (site.Kind is BuildingKind.Gate or BuildingKind.Marketplace)
            {
                var lamp = site.Kind == BuildingKind.Gate ? Art.GateLamp : Art.MarketLamp;
                Lamp(placement, lamp, 1);
                Lamp(placement, lamp, -1);
                continue;
            }
            if (site.Kind == BuildingKind.Watchtower) Lamp(placement, Art.TowerLamp, 1);
            if (site.Kind != BuildingKind.TownHall && _sim.Residents(site.Id) == 0 && _sim.Workers(site.Id) == 0 ||
                _sim.BuildingFootprint(site.Kind, site.Position) is not Footprint plan) continue;
            var (x, y, z) = site.Kind switch
            {
                BuildingKind.TownHall => (2.42f, 2.47f, 2.71f),
                BuildingKind.Watchtower => (.78f, 5.66f, 1.35f),
                BuildingKind.House => (.88f, 1.13f, 1.568f),
                BuildingKind.Farmhouse => (.89f, 1.36f, 1.68f),
                _ => (plan.HalfExtents.X * .52f, 1.31f, plan.HalfExtents.Y - .13f)
            };
            for (int side = -1; side <= 1; side += 2)
            {
                if (side == 1 && site.Kind is BuildingKind.House or BuildingKind.Farmhouse) continue;
                var at = origin + new Vector3(side * x, y, z);
                if (site.Kind is BuildingKind.House or BuildingKind.Farmhouse or BuildingKind.TownHall)
                    _litOpenings.Add((at + Vector3.Back*.49f,false));
                float size = site.Kind == BuildingKind.TownHall ? 1.51f : 1;
                Quad(at, Vector3.Right * .235f * size, Vector3.Up * .294f * size, 0);
                Quad(at + Vector3.Back * .09f, Vector3.Right * size, Vector3.Up * size, 1);
            }
            var front = _sim.BuildingEntrance(site);
            Pool(front, site.Kind == BuildingKind.TownHall ? 3.48f : 2.36f);
        }
        void Lamp(Transform3D placement, Vector3 local, int side)
        {
            var at = placement * (local * new Vector3(side, 1, 1));
            _litOpenings.Add((at + Vector3.Back*.12f,true));
            Quad(at, Vector3.Right * 1.55f, Vector3.Up * 1.55f, 3);
            Pool(new Point(at.X, at.Z), 2.65f);
        }
        void Pool(Point centre, float radius)
        {
            // Follow sloping approaches and keep light visible over raised paving.
            var offset = new Point(radius, 0);
            var across = new Point(0, radius);
            float dx = (Land.Terrain.Height(centre + offset) - Land.Terrain.Height(centre - offset)) * .5f;
            float dz = (Land.Terrain.Height(centre + across) - Land.Terrain.Height(centre - across)) * .5f;
            float height = Land.RoadLift(centre) > .05f ? .39f : .15f;
            Quad(Land.Ground(centre, height), new(radius, dx, 0), new(0, dz, radius), 2);
        }
        void Quad(Vector3 at, Vector3 x, Vector3 y, int mode)
        {
            void Corner(int u, int v)
            {
                windows.SetUV(new Vector2(u, v));
                windows.SetUV2(new Vector2(mode, mode == 3 ? x.X : 0));
                windows.AddVertex(at + x * u + y * v);
            }
            Corner(-1,-1); Corner(1,-1); Corner(1,1);
            Corner(-1,-1); Corner(1,1); Corner(-1,1);
        }
        _windowMesh.ClearSurfaces();
        windows.Commit(_windowMesh);
    }


}
