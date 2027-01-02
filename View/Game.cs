using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game : Node
{
    private const string SaveFile = "user://sovereign-campaign.json";
    private const string PresetFile = "user://nation-presets.json";
    private const int DefaultSeed = 2412;
    private Balance _rules = null!;
    private Node3D? _world;
    private CanvasLayer _canvas = null!;
    private WorldView _view = null!;
    private GameAudio? _audio;
    private GameMusic? _music;
    private bool _soundMuted;
    private Hud? _hud;
    private Control? _overlay;
    private NationDesigner? _designer;
    private string _presetPath = "";
    private ColorRect _marquee = null!;
    private bool _playing;
    private bool _dragCamera;
    private bool _dragSelection;
    private Point? _housingStart;
    private Vector2 _housingPointer;
    private Point? _lastRoad;
    private Vector2 _mouseStart;
    private double _accumulator;
    private long _previousFrame;
    private int _startingDay;
    private bool _concluded;
    private double _tickCpu;
    private int _renderOwner;
    private bool _drawReady;
    private Simulation.DrawSlice? _drawWork;
    private long _sceneSubmitted;
    private double _renderCostMs;

    // Measure the remaining canvas and renderer work only on fresh scenes.
    // The camera, settlement UI and mass selection can change its cost even
    // at the same window size. Limit the effect of a single driver stall.
    private void CompleteDraw()
    {
        FinishDrawWork();
        if (_sceneSubmitted == 0) return;
        double cost = System.Diagnostics.Stopwatch.GetElapsedTime(_sceneSubmitted).TotalMilliseconds;
        _sceneSubmitted = 0;
        _renderCostMs += (Math.Min(20, cost) - _renderCostMs) * .25;
    }

    // A held frame has already submitted the last committed scene. Give
    // its render interval to one suspended job, only on the main-thread
    // renderer. No new tick, presentation, or input dispatch in this window.
    private void BeginDrawWork()
    {
        if (_benchmarkPresentation != null) _trace.BeforeDraw = System.Diagnostics.Stopwatch.GetTimestamp();
        if (!_drawReady || System.Environment.CurrentManagedThreadId != _renderOwner || _drawWork != null) return;
        _drawReady = false;
        if (_world == null || _overlay != null || !_playing || !Sim.TickInProgress) return;
        // The render thread signals Stop as soon as its draw finishes.
        // A crowded field has a longer draw and can fit a larger slice.
        double room = LargeFormationView && Speed == 4 ? 14 :
            Sim.Day != _startingDay || Speed == 4 ? 12 : LargeFormationView ? 9 : 6;
        _drawWork = Sim.BeginDrawSlice(room);
    }

    private void FinishDrawWork()
    {
        if (_drawWork is not { } work) return;
        _drawWork = null;
        long start = System.Diagnostics.Stopwatch.GetTimestamp();
        double cpu = work.Finish();
        _drawJoins?.Add(System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds);
        if (cpu <= 0) return;
        _tickCpu += cpu;
        _simMs += cpu;
        _benchmarkSlices?.Add(cpu);
        _drawSlices?.Add(cpu);
    }
    // Recent cost of a completed crowd draw. Expensive frames reserve
    // time immediately. Release that reservation gradually as work falls.
    private double _crowdSceneMs = 8;
    private bool LargeFormationView => _view.VisibleCitizens >= 950 && Sim.FieldArmy.Wings.Count >= 8;

    // Count only intervals following a cheap, simulation-free presentation.
    // A heavy tick, a held pose or a single hitch is no evidence of spare time.
    private double _townSceneMs = 8;
    private int _pacedCrowdFrames;
    private bool _ranSlice, _publishInputAtCommit;
    private static int CrowdCadence(int recent, double intervalMs, double drawMs) =>
        intervalMs is >= 22 and <= 35 && drawMs is > 0 and <= 8 ? Math.Min(4, recent + 1) : 0;

    // A queued order cannot run until the tick commits. At 60 Hz a
    // 20 ms slice can miss a full refresh. Leave time for input and
    // presentation, but use more of an otherwise idle held frame.
    private static double TownBudget(double budget, double intervalMs, bool resuming, bool waiting)
    {
        if (intervalMs is not (>= 14 and <= 19 or >= 29 and <= 36)) return budget;
        // The previous world is already on screen during a suspended day.
        // At a steady 60 Hz, finish a little more of it before replaying
        // the queue. Keep the shorter allowance after a missed refresh.
        if (waiting && resuming)
        {
            double room = intervalMs is >=16 and <=17.5 ? Math.Min(15.5,intervalMs-1.25) : 14;
            return Math.Min(budget,room);
        }
        if (budget == 5 && !resuming) return 7;
        return resuming && budget == 7 ? 11 : budget;
    }

    // Use spare time on an ordinary town tick only after measuring cheap
    // presentations. A held tick cannot publish new poses or release input.
    // Keep two milliseconds for the engine and never borrow from a slow draw.
    private static double TownSceneBudget(double budget, double intervalMs, double drawMs)
    {
        if (intervalMs is < 15.5 or > 17.75 || drawMs is <= 0 or > 6) return budget;
        return Math.Max(budget, Math.Min(12, intervalMs - drawMs - 2));
    }

    // At 60 Hz a fresh battle tick still has to pay for poses, the scene
    // and the driver. Leave some room for all three. A held tick can use
    // the draw interval for movement, then resume on its normal budget.
    private static double FreshBattleBudget(double budget, double sceneMs, double intervalMs) =>
        intervalMs is >= 14 and <= 19 && sceneMs > 0
            ? Math.Min(budget, Math.Clamp(11.5 - sceneMs, 6, 8.5)) : budget;

    // A fresh tick in an accelerated battle has to share the frame
    // with a full pose upload. Leave that room while the clock is close.
    // A held frame has already paid for poses and can finish more work.
    private static double FastBattleBudget(double sceneMs, double owedTicks, bool held)
    {
        if (owedTicks >= 4) return 18;
        if (held) return 15;
        double scene = Math.Clamp(sceneMs, 4, 9);
        return Math.Clamp((owedTicks >= 2 ? 20 : 16) - scene, 8, 15);
    }

    // Avoid stacking a long simulation slice, a full formation upload and
    // a periodic HUD rebuild on one draw. Never defer a direct command.
    private static double ReserveBattleDraw(double budget, double owedTicks, float refresh)
    {
        if (owedTicks >= 3) return budget;
        return Math.Min(budget, refresh >= .23f ? 8 : 12);
    }

    // Leave a margin for a late slice and the OS before a 33 ms frame.
    // A loaded renderer can do more of a suspended job during the draw.
    // Give the clock priority once there are two whole ticks to catch up.
    private static double ReserveDrawTime(double budget, double owedTicks, double sceneMs, double renderMs)
    {
        if (owedTicks >= 2 || renderMs < 9) return budget;
        return Math.Min(budget, Math.Max(7, 29 - renderMs - Math.Clamp(sceneMs, 3, 9)));
    }

    private static double CrowdBudget(double sceneMs, bool longTick, int pacedFrames = 0, double intervalMs = 0)
    {
        // At 40 Hz a new tick can arrive after only two spare frames.
        // Start conservatively, then use at most 23 ms of sustained room
        // for the entire simulation and draw. Never infer slack at 60 Hz.
        if(pacedFrames>=2 && sceneMs is >0 and <=8 && intervalMs is >=22 and <=35)
        {
            // At 40 Hz there are five frames per tick. If the previous tick
            // used two of them, only three clean samples remain before this one.
            bool steady = pacedFrames >= 4 || pacedFrames == 3 && intervalMs is >=24 and <=26;
            double total = Math.Min(steady ? 23 : 21,intervalMs-2);
            int cap = !steady ? 15 : intervalMs is >=24 and <=26 ? 20 : 18;
            return Math.Min(cap,total-sceneMs);
        }
        return Math.Clamp((longTick ? 18 : 16) - sceneMs, 8, 12);
    }
    // A single expensive upload should not price the following second of
    // battle frames as if every draw cost the same. Wait for two clean
    // frames before retiring the peak faster. Always reserve the last draw.
    private static double CrowdSceneCost(double previous,double draw,int pacedFrames)
    {
        double weight=pacedFrames>=2 && draw is >0 and <=8 ? .25 : .10;
        return Math.Min(16,Math.Max(draw,previous+(draw-previous)*weight));
    }

    // Don't bury a completed scene behind the first millisecond of a
    // second expensive tick. Use the last whole tick as a bounded estimate
    // and keep the debt on the clock. Catch-up takes priority at three owed.
    private static bool PublishBeforeNext(double left, double lastTick, double owed, double step) =>
        owed < 3 * step && left < Math.Clamp(lastTick, 2, 8);

    // Show a completed, multi-frame dawn before starting another tick.
    // Catch-up still runs normally when at least three ticks are outstanding.
    private static bool ShowDawn(int speed, int residents, float held, double owed, double step) =>
        speed is 1 or 2 or 4 && residents>=512 && held>0 && owed<3*step;

    // At accelerated player speeds a long tick may leave several more
    // due. At 4x allow a second tick in the budget of a short hold if
    // two more are due. Input, victory and pause always publish first.
    private static bool PublishBattleTick(int speed, bool massed, float heldSeconds, double owedTicks = 0) =>
        speed is 2 or 4 && massed && heldSeconds > 0 &&
        (speed != 4 || owedTicks < 2 || heldSeconds >= .040f);

    // A battle already spanning multiple frames can spend the remaining
    // room in a 20 ms frame on the held tick. Stop at the first commit.
    private static double ResumeBattleBudget(double budget,double sceneMs,float heldSeconds)
    {
        if (heldSeconds<.025f || sceneMs is <=0 or >8) return budget;
        return Math.Max(budget,Math.Min(14,20-sceneMs));
    }

    // A held frame has no new poses to upload. At a steady refresh,
    // finish more of a long day or resume a crowded battle with the
    // measured cost of a draw reserved. A late frame gets no extra room.
    private static double ContinuationBudget(double budget,double intervalMs,bool townDawn,
        bool heldBattle,double drawMs)
    {
        if(townDawn && intervalMs is >=15.5 and <=17.75)
            return Math.Max(budget,Math.Min(15.5,intervalMs-1.25));
        if(heldBattle && intervalMs is >=24 and <=26 && drawMs is >0 and <=8)
            return Math.Max(budget,Math.Min(20,intervalMs-2-drawMs));
        return budget;
    }

    // Give the OS event queue a chance to acknowledge clicks inside a
    // long frame. Each continuation uses only the time still available
    // in the original batch. Gameplay commands wait for a complete world.
    private static double InputWindow(double remaining,bool interactive,double sincePoll=0)
    {
        if(!interactive)return remaining;
        // Consecutive short ticks share a polling interval. Leave at least
        // one millisecond for the following slice if we split this one.
        double window=Math.Max(1,4-sincePoll);
        return remaining>=window+2 ? window : remaining;
    }

    private readonly List<InputEvent> _heldInput = new();
    private bool _replayingInput, _collectingAtCommit;
    private Label? _orderReceipt;

    private void DeliverHeldInput()
    {
        if (Sim.TickInProgress || _fieldWork!=null) return;
        if (_clockFeedback)
        {
            _clockFeedback = false;
            if (_orderReceipt != null)
            {
                _orderReceipt.Visible = false;
                _orderReceipt.Text = WaitingForUpdate;
            }
            _hud?.Refresh();
            _refresh = 0;
        }
        if (_heldInput.Count == 0) return;
        ClearBoxPreview();
        _holdAim = false;
        if (_orderReceipt!=null) _orderReceipt.Visible=false;
        _replayingInput = true;
        try
        {
            var pending=_heldInput.ToArray();
            _heldInput.Clear();
            foreach (var e in pending)
            {
                if(_fieldWork==null)GetViewport().PushInput(e,true);
                else
                {
                    if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left or MouseButton.Right }) _holdAim = true;
                    _heldInput.Add(e);
                }
            }
        }
        finally
        {
            _replayingInput = false;
        }
    }
    private int _priorSpeed, _peakDueTicks;
    private double _throttledSeconds;
    private const int TickCapacity = 24;
    private float _refresh;
    private int _resumeSpeed = 1;

    internal Simulation Sim { get; private set; } = null!;
    internal StrategyCamera Camera { get; private set; } = null!;
    internal int Speed { get; private set; } = 1;
    internal BuildingKind? Placement { get; private set; }
    internal string? PlacementMessage { get; private set; }
    internal Point? PlacementPoint { get; private set; }
    internal GatherSource? HoveredResource { get; private set; }
    internal Building? HoveredConstruction { get; private set; }
    internal bool Political { get; private set; }
    internal PopulationMap DensityMode { get; private set; }
    internal bool AttackArmed { get; private set; }
    internal bool PatrolArmed { get; private set; }
    internal bool DrawingHousing { get; private set; }
    internal HousingZone? HousingDraft { get; private set; }
    internal string HousingPreview => _view.HousingPreview;
    private int _editHousingDistrict;
    private int _selectedHousingDistrict;
    private bool _showHousingZones;
    internal Formation Formation { get; private set; }
    internal HashSet<int> Soldiers { get; } = [];
    internal HashSet<int> Workers { get; } = [];
    internal int Person { get; private set; }
    internal int Site { get; private set; }

    public override void _Ready()
    {
        if (System.Environment.ProcessorCount >= 4 && DisplayServer.GetName() != "headless")
        {
            _renderOwner = System.Environment.CurrentManagedThreadId;
            RenderingServer.FramePreDraw += BeginDrawWork;
            RenderingServer.FramePostDraw += CompleteDraw;
        }
        _keyboard = KeyboardLabels.Read();
        _rules = Balance.Read(Godot.FileAccess.GetFileAsString("res://Data/balance.json"),
            Godot.FileAccess.GetFileAsString("res://Data/nations.json"));
        _canvas = new CanvasLayer();
        AddChild(_canvas);
        _marquee = new ColorRect { Color = new Color("#e5d29255"), MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
        _canvas.AddChild(_marquee);
        bool smoke = OS.GetCmdlineUserArgs().Contains("--smoke");
        bool housingCheck = OS.GetCmdlineUserArgs().Contains("--housing-check");
        bool renderCheck = OS.GetCmdlineUserArgs().Contains("--render-check");
        bool frameBenchmark = OS.GetCmdlineUserArgs().Contains("--frame-benchmark");
        if (smoke) _shortcutFile = $"user://speed-keys-smoke-{Guid.NewGuid():N}.json";
        if (!smoke && !frameBenchmark)
        {
            ReadSpeedKeys();
            ReadVisualSettings();
            if (!housingCheck && !renderCheck && !smoke) ReadPerformanceSettings();
        }
        if (!smoke && !renderCheck && !frameBenchmark && !housingCheck) ReadCommandOptions();
        ReadDisplaySettings(smoke || renderCheck || frameBenchmark || housingCheck);
        ReadCampaignLibrary(smoke || frameBenchmark);
        _presetPath = ProjectSettings.GlobalizePath(smoke ? $"user://nation-presets-smoke-{Guid.NewGuid():N}.json" : PresetFile);
        if (!smoke && !housingCheck && !renderCheck && !frameBenchmark) ReadMix();
        _music = new GameMusic(this, _mix.Music, _mix.Playlist);
        Mount(Simulation.New(_rules, DefaultSeed), false);
        ShowFront();
        if (OS.GetCmdlineUserArgs().Contains("--wild-audition")) CallDeferred(MethodName.WildAudition);
        if (!smoke && !renderCheck && !housingCheck && !frameBenchmark &&
            OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--open-checkpoint=")) is string path)
            _ = ImportCheckpoint(path["--open-checkpoint=".Length..]);
        if (smoke)
            CallDeferred(MethodName.Smoke);
        if (renderCheck)
            CallDeferred(MethodName.RenderCheck);
        if (frameBenchmark)
            CallDeferred(MethodName.FrameBenchmark);
        if (housingCheck)
            CallDeferred(MethodName.HousingCheck);
    }

    private bool _restoreGcMode;

    private void RestoreGcMode()
    {
        if (_restoreGcMode && System.Runtime.GCSettings.LatencyMode == System.Runtime.GCLatencyMode.SustainedLowLatency)
            System.Runtime.GCSettings.LatencyMode = System.Runtime.GCLatencyMode.Interactive;
        _restoreGcMode = false;
    }

    private void DetachHud()
    {
        if (_hud == null) return;
        // QueueFree alone leaves the old minimap eligible for a draw until
        // the end of this frame, even if its camera has left the tree.
        _canvas.RemoveChild(_hud.Root);
        _hud.Root.QueueFree();
        _hud = null;
        ReleaseCommandStrip();
    }

    private void MountSpectatorHud()
    {
        DetachHud();
        _hud = new Hud(_canvas, this, _view.Nations);
    }

    private void UnmountWorld()
    {
        FinishDrawWork();
        RestoreGcMode();
        _drawReady = false;
        PumpAutosaves(drain: true);
        UnmountCommands();
        _audio?.SetMuted(true);
        CloseOverlay();
        DetachHud();
        if (_world is not null)
        {
            _audio?.Stop();
            RemoveChild(_world);
            _world.QueueFree();
            _world = null;
        }
        _audio = null;
        _view = null!;
        Camera = null!;
    }

    private void Mount(Simulation sim, bool live)
    {
        UnmountWorld();
        Sim = sim;
        ResetPacing();
        _openingStage = 0;
        _loadingMap = null;
        _loadingLight = null;
        _loadingCrop = null;
        _openingViewMs = 0;
        _prepareOpeningViews = live && DisplayServer.GetName() != "headless" &&
            !OS.GetCmdlineUserArgs().Contains("--render-check");
        if (live) WarmCampaignCapture(sim);
        // Let the runtime collect the old generation in the background in
        // large playable scenes. Memory pressure can still force a collection.
        if (_prepareOpeningViews && sim.State.Citizens.Count >= 512 &&
            System.Runtime.GCSettings.LatencyMode == System.Runtime.GCLatencyMode.Interactive)
        {
            // The disposable rehearsal has just released a second population
            // and its route and policy data. Reclaim it on the load screen
            // before the first autosave needs another copy of the world.
            if (sim.State.Citizens.Count >= 1000)
                System.GC.Collect(System.GC.MaxGeneration, System.GCCollectionMode.Forced, blocking: true, compacting: true);
            System.Runtime.GCSettings.LatencyMode = System.Runtime.GCLatencyMode.SustainedLowLatency;
            _restoreGcMode = true;
        }
        _memory = new(sim);
        _playing = live;
        _observeAfterVictory = false;
        _eliminationAnnounced = false;
        _pausedThumbnail = null;
        _readyThumbnail = null;
        _observedHistory = sim.State.History.Count;
        _spectatorRate = _rateWindow = _renderWindow = 0;
        _rateTicks = 0;
        if (Spectating) sim.SetObservationNation(-1);
        _world = new Node3D();
        AddChild(_world);
        Camera = new StrategyCamera { Terrain = sim.Terrain };
        _world.AddChild(Camera);
        Point capital = sim.State.Nations[0].Capital;
        Camera.Focus(live ? capital : capital + new Point(-6, 1), true);
        if (!live)
        {
            Camera.Zoom(10);
            Camera.Animate(1, Vector2.Zero, 0);
        }
        _view = new WorldView(_world, Sim, Camera);
        if (!live) _view.ShowSettlementSigns = false;
        Speed = _resumeSpeed = 1;
        _accumulator = 0;
        _heldInput.Clear();
        _receiptPending = false;
        _orderReceipt=null;
        _pendingBoxStart = null;
        _discreteInput = _inputFrame = _gaveMotionFrame = _gaveInputFrame = _holdAim = _clockFeedback = false;
        _firstInput = 0;
        _previousFrame = 0;
        _crowdSceneMs = 8;
        _sceneSubmitted = 0;
        _renderCostMs = 0;
        _pacedCrowdFrames = 0;
        _townSceneMs = 8;
        _priorSpeed = _peakDueTicks = 0;
        _publishInputAtCommit = false;
        _throttledSeconds = 0;
        ResetInfrastructure();
        _housingStart = null;
        HousingDraft = null;
        ResetFoodArea();
        DrawingHousing = false;
        _editHousingDistrict = _selectedHousingDistrict = 0;
        _readAlerts.Clear();
        _showHousingZones = false;
        Placement = null;
        PlacementMessage = null;
        Political = false;
        DensityMode = PopulationMap.Off;
        AttackArmed = false;
        Formation = _options.Plan.Shape;
        _lastGroup = _lastIdleWorker = 0;
        _followCitizen = 0;
        _selectedVessel = 0;
        _coastalLanding = 0;
        ClearSelection();
        if (live)
        {
            var audio = new GameAudio(_world, _view.Land, Sim, _mix);
            _audio = audio;
            _view.Units.Footfall += audio.Footfall;
            _view.Units.Hoofbeat += (at,owner)=>audio.Battle(BattleCue.Gallop,at,owner);
            _view.Units.StandardRaised += (at, owner) => audio.Battle(BattleCue.Banner, at, owner);
            _view.Combat.Sound += audio.Battle;
            _view.Units.Impact += (cue, point, nation, iron) => audio.Play(cue, point, nation, iron);
            audio.Follow(Camera);
            audio.SetMuted(_soundMuted);
            MountCommands();
            PrepareDispatch();
            _hud = new Hud(_canvas, this, _view.Nations);
            MountPacing(_hud.Root);
            _orderReceipt=Ui.Text(_hud.Root,WaitingForUpdate,15,Ui.Gold);
            _orderReceipt.Visible=false;
            _orderReceipt.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterTop);
            _orderReceipt.Position=new Vector2(GetViewport().GetVisibleRect().Size.X*.5f-160,Spectating?118:162);
            _orderReceipt.AddThemeColorOverride("font_outline_color",new Color("151818"));
            _orderReceipt.AddThemeConstantOverride("outline_size",5);
            Sim.ObserveEvents(notice => _hud?.Log(notice.Text), (cue, point, nation) =>
            {
                // Detailed workers already make a sound when the tool lands.
                if (cue is GameCue.Wood or GameCue.Stone or GameCue.Food or GameCue.Hammer &&
                    _view.Units.HasToolContact(point)) return;
                audio.Play(cue, point, nation);
            });
        }
    }

    public override void _ExitTree()
    {
        if (_renderOwner != 0)
        {
            RenderingServer.FramePreDraw -= BeginDrawWork;
            RenderingServer.FramePostDraw -= CompleteDraw;
            _renderOwner = 0;
        }
        FinishDrawWork();
        RestoreGcMode();
        PumpAutosaves(drain: true);
        _testSaves?.Dispose();
        _audio?.Stop();
        _music?.Stop();
    }

    // Bill the preceding interval at its actual speed, even when a new
    // shortcut was dispatched just before this frame. An overlay, pause or
    // world switch breaks the interval. Already admitted ticks stay due.
    private void ScheduleTicks(double elapsed, bool active)
    {
        int previous = _priorSpeed;
        _priorSpeed = active ? Speed : 0;
        if (previous <= 0 || _priorSpeed == 0) return;
        double due = _accumulator + elapsed * previous;
        // At 4×, 24 ticks cover just 750 ms. A late draw can arrive on
        // top of several ticks already owed. Keep up to one second of 4×
        // time, without increasing the per-frame work limit. Slowing down
        // must not discard work already admitted at the previous speed.
        double limit = TickCapacity * Sim.Step;
        if (previous == 4) limit = Math.Max(limit, 4);
        _accumulator = Math.Min(Math.Max(limit, _accumulator), due);
        _throttledSeconds += (due - _accumulator) / previous;
        _peakDueTicks = Math.Max(_peakDueTicks, (int)(_accumulator / Sim.Step));
    }

    public override void _Process(double delta)
    {
        _music?.Update(delta, _view?.Land.Night == true);
        FinishDrawWork();
        if (_benchmarkPresentation != null) _trace.Process = System.Diagnostics.Stopwatch.GetTimestamp();
        _drawReady = false;
        if (_world is null)
            return;
        if (_prepareOpeningViews && PrepareOpeningViews()) return;
        // If a multi-frame order finishes here, let its result reach the
        // player before a new simulation slice can hold the scene again.
        bool processingOrder = _fieldWork != null || _pendingMarch != null;
        ResumeFieldWork();
        DeliverHeldInput();
        if (!Sim.TickInProgress && _fieldWork==null) MarchFrame();
        if (_autosaveWrite is not null) PumpAutosaves();
        if (_preview is { } trial && Time.GetTicksMsec() >= trial.Expires) ShowPerformance();
        float dt = Math.Min(0.12f, (float)delta);
        if (_playing && _overlay is null && !Sim.TickInProgress && !Spectating && _testSaves is null) PollAccession();
        bool active = _playing && _overlay is null;
        // Engine delta can be clipped after a slow render or a save. Use
        // elapsed time for tick scheduling and the displayed achieved rate.
        // Never bill a new campaign or a resumed game for a paused interval.
        long frameNow = System.Diagnostics.Stopwatch.GetTimestamp();
        double elapsed = _previousFrame == 0 ? delta :
            System.Diagnostics.Stopwatch.GetElapsedTime(_previousFrame, frameNow).TotalSeconds;
        _previousFrame = frameNow;
        if (!active || Speed is not (1 or 2 or 4) || !LargeFormationView || elapsed > .035 || elapsed < .022)
            _pacedCrowdFrames = 0;
        // At 2x and 4x a cheap, fully drawn frame may include a tick.
        // Count only completed frames. A held scene is never evidence of slack.
        else if ((!_ranSlice || Speed > 1) && _renderWindow == 0 && !Sim.TickInProgress && !processingOrder)
            _pacedCrowdFrames = CrowdCadence(_pacedCrowdFrames, elapsed * 1000, _drawMs);
        _ranSlice = false;
        TrackFrame(active, elapsed);
        ScheduleTicks(elapsed, active);
        long frameStart = MeasurePresentation ? frameNow : 0;
        UpdateViewCamera(dt);
        _audio?.Follow(Camera, dt);
        if (_measuring) _cameraMs = System.Diagnostics.Stopwatch.GetElapsedTime(frameNow).TotalMilliseconds;
        // Route assignment holds the world, but its frames still count
        // towards elapsed time and the measured simulation rate.
        if (active && !_benchmarkSimulationOnly && _accumulator < Sim.Step && !_inputFrame && !_clockFeedback && _heldInput.Count == 0) PrepareThumbnail();
        bool showCommand = _discreteInput || processingOrder || _clockFeedback;
        // PresentInputFirst consumes the frame flags. Remember feedback
        // that was already applied, even if catch-up must advance one tick.
        _publishInputAtCommit |= _inputFrame && Speed > 0;
        bool committedTick = false;
        if (!PresentInputFirst(elapsed >= .1) && !processingOrder && _fieldWork==null && (Sim.TickInProgress || active && Speed != 0 && _pendingMarch==null))
        {
            bool unlimited = Speed < 0;
            long batchStart = System.Diagnostics.Stopwatch.GetTimestamp();
            double budget = _orderReceipt?.Visible==true ? 16 : unlimited || Speed >= 4 ? 13 :
                Sim.TickInProgress && _tickCpu>=32 ? 11 : Speed > 1 ? 10 : 8;
            // During an unfinished day boundary the world view is already held
            // at the previous tick. Let the simulation spend more of that
            // frame on committing the day before dispatching queued orders.
            bool dawn = Sim.TickInProgress && Sim.Day != _startingDay;
            if (Sim.TickInProgress && (_heldInput.Count != 0 || _clockFeedback))
                budget = Math.Max(budget, dawn ? 20 : 16);
            else if (dawn) budget = Math.Max(budget, 15);
            // At 1x a large economy will normally yield at dawn. Spend
            // the first frame on it too, before the first queued command.
            else if (Speed == 1 && !Sim.TickInProgress && _accumulator >= Sim.Step &&
                Sim.State.Citizens.Count >= 512 && NextTickDay != Sim.Day)
                budget = Math.Max(budget, 12);
            // At ordinary speed leave room for the scene and the driver.
            // Shorten only routine work when no input or catch-up is due.
            else if (Speed == 1 && budget == 8 && _accumulator < 1.6 * Sim.Step &&
                Sim.State.ActiveBattles.Count == 0 && Sim.FieldArmy.Wings.Count < 8)
                // A fresh tick also has to pay for the scene if it
                // completes, including a visibility and site refresh.
                budget = Sim.State.Citizens.Count >= 512
                    ? (Sim.TickInProgress ? 7 : 5)
                    : (Sim.TickInProgress ? 4.5 : 3.5);
            bool town = Speed is 1 or 2 or 4 && Sim.State.Citizens.Count >= 512 &&
                Sim.State.ActiveBattles.Count == 0 && Sim.FieldArmy.Wings.Count < 8;
            if (town)
            {
                bool waiting = _heldInput.Count != 0 || _clockFeedback;
                if (Speed == 1 || waiting)
                    budget = TownBudget(budget, elapsed * 1000, Sim.TickInProgress, waiting);
                if (!waiting && !dawn && budget < 12)
                    budget = TownSceneBudget(budget, elapsed * 1000, _townSceneMs);
            }
            // A large dawn has already suspended at a safe checkpoint.
            // At 4x a frame spans most of a simulation tick. Use a little
            // more of a timely held frame for daily work, continuing to
            // poll for player input between the same four-ms slices.
            if (town && dawn && Speed == 4 && _renderOwner != 0 && elapsed <= .028)
                budget = Math.Max(budget, 18);
            // Spend spare CPU time on a crowded battle so a 9-11 ms tick
            // need not hold the previous poses for another full screen refresh.
            // Leave dawn, input, and emergency catch-up allowances intact.
            bool crowd = Speed == 1 && LargeFormationView;
            if (crowd || Speed is 2 or 4 && LargeFormationView && _pacedCrowdFrames >= 2 &&
                elapsed is >= .024 and <= .026)
                budget = Math.Max(budget, CrowdBudget(_crowdSceneMs, Sim.TickInProgress && _tickCpu >= 16, _pacedCrowdFrames, elapsed*1000));
            // With a mass of formations on screen, rendering the same committed
            // scene can itself take longer than a normal slice. Give combat more
            // of the frame when the simulation owes at least one extra tick.
            if(Sim.FieldArmy.Wings.Count>=8 && _accumulator>=2*Sim.Step && Sim.State.ActiveBattles.Count>0)
                budget=Math.Max(budget,_accumulator>=5*Sim.Step?18:14);
            // Formation orders can be expensive before either side lands
            // its first strike. Account for that work even before the game
            // has a formal battle record. Keep the original tick capacity.
            if (Speed == 4 && LargeFormationView)
            {
                if (_renderOwner != 0 && !dawn && _heldInput.Count == 0 && !_clockFeedback &&
                    !_publishInputAtCommit && _orderReceipt?.Visible != true)
                {
                    double owed = _accumulator / Sim.Step;
                    budget = ReserveBattleDraw(FastBattleBudget(_crowdSceneMs, owed, Sim.TickInProgress), owed, _refresh);
                }
                else if (_accumulator >= 2 * Sim.Step)
                    budget = Math.Max(budget, _accumulator >= 4 * Sim.Step ? 18 : 15);
            }
            if (crowd && _renderOwner != 0 && !Sim.TickInProgress && _accumulator < 1.5 * Sim.Step &&
                !_clockFeedback && _heldInput.Count == 0 && NextTickDay == Sim.Day)
                budget = FreshBattleBudget(budget, _crowdSceneMs, elapsed * 1000);
            bool finishingBattle=crowd && !_clockFeedback && !dawn && Sim.TickInProgress && _renderWindow>=.025f;
            if(finishingBattle)budget=ResumeBattleBudget(budget,_crowdSceneMs,_renderWindow);
            if(active && Speed is 1 or 2 or 4)
            {
                bool townDay=town && (dawn || !Sim.TickInProgress && NextTickDay!=Sim.Day);
                bool battleResume=Sim.TickInProgress && LargeFormationView && _renderWindow>=.023f &&
                    !_clockFeedback && !dawn && _pacedCrowdFrames>=2;
                budget=ContinuationBudget(budget,elapsed*1000,townDay,battleResume,_crowdSceneMs);
            }
            int ticks = 0;
            // Present a new receipt or camera change at the first short
            // checkpoint. The held draw can still continue the same update.
            bool interactiveDraw = active && _renderOwner != 0 && !_benchmarkSimulationOnly && !unlimited;
            if (interactiveDraw && Speed == 4 && (town || LargeFormationView) && !dawn &&
                _heldInput.Count == 0 && !_publishInputAtCommit && !_clockFeedback)
                budget = ReserveDrawTime(budget, _accumulator / Sim.Step,
                    town ? _townSceneMs : _crowdSceneMs, _renderCostMs);
            // Avoid combining a long dawn slice with the first full pose
            // upload and new status labels. The held draw can still process
            // the rest of the slice. Preserve catch-up and queued commands.
            if (interactiveDraw && LargeFormationView && dawn && Speed is 1 or 2 or 4 &&
                _accumulator < 2 * Sim.Step && !_publishInputAtCommit && _heldInput.Count == 0 && !_clockFeedback)
                budget = Math.Min(budget, 8);
            if (interactiveDraw && _receiptPending) budget = Math.Min(budget, 6);
            long lastPoll=batchStart;
            while (ticks < TickCapacity && (Sim.TickInProgress || Sim.Tick < _replayUntil && Speed != 0 && (unlimited || _accumulator >= Sim.Step)))
            {
                double left = budget - System.Diagnostics.Stopwatch.GetElapsedTime(batchStart).TotalMilliseconds;
                if (ticks > 0 && (left < 1 || Speed is 2 or 4 && (town || LargeFormationView) &&
                    PublishBeforeNext(left,_lastTickMilliseconds,_accumulator,Sim.Step))) break;
                // Publish this tick if only a sliver of the frame is left
                // before a new day. Don't pay for it with a held scene.
                if(ticks>0 && !Sim.TickInProgress && !unlimited && left<7 &&
                    NextTickDay!=Sim.Day && _accumulator<3*Sim.Step)break;
                if (!Sim.TickInProgress)
                {
                    _startingDay = Sim.Day;
                    _tickSpectating = Spectating;
                    _concluded = Sim.State.VictoryOutcome is not null;
                    _tickCpu = 0;
                }
                int day = _startingDay;
                bool concluded = _concluded;
                long tickStart = System.Diagnostics.Stopwatch.GetTimestamp();
                if (_dayCommit != null && !Sim.TickInProgress) _benchmarkTickStart = tickStart;
                _ranSlice = true;
                // If no day in a short replay has yielded a frame, inject
                // its test key at a job boundary inside the final dawn.
                bool probe=_replayDawnProbe!=null && !Sim.TickInProgress && NextTickDay!=Sim.Day &&
                    Sim.Tick+1+(long)Sim.Rules.TickRate*Sim.Rules.SecondsPerDay>_replayUntil;
                double window=probe?0:InputWindow(left,active && !_benchmarkSimulationOnly && !unlimited,
                    System.Diagnostics.Stopwatch.GetElapsedTime(lastPoll,tickStart).TotalMilliseconds);
                bool complete = Sim.AdvanceSlice(window);
                long sliceEnd=System.Diagnostics.Stopwatch.GetTimestamp();
                double cpu = System.Diagnostics.Stopwatch.GetElapsedTime(tickStart,sliceEnd).TotalMilliseconds;
                bool poll=active && !_benchmarkSimulationOnly &&
                    System.Diagnostics.Stopwatch.GetElapsedTime(lastPoll,sliceEnd).TotalMilliseconds>=4;
                if(poll)lastPoll=sliceEnd;
                _tickCpu += cpu;
                _simMs += cpu;
                _benchmarkSlices?.Add(cpu);
                if (!complete)
                {
                    // Let the viewport acknowledge input that arrived during
                    // this slice. HoldInput still queues gameplay commands
                    // until AdvanceSlice publishes a complete world.
                    if(probe && Sim.Day!=day)_replayDawnProbe?.Invoke();
                    if(poll)Input.FlushBufferedEvents();
                    if (interactiveDraw && _receiptPending) break;
                    if(window<left && budget-System.Diagnostics.Stopwatch.GetElapsedTime(batchStart).TotalMilliseconds>1)
                        continue;
                    break;
                }
                // Catch events that arrived during a long *completed* slice
                // before the scene upload or another catch-up tick. Keep the
                // same FIFO as a suspended tick until the clock is settled.
                if(poll)
                {
                    _collectingAtCommit=true;
                    try { Input.FlushBufferedEvents(); }
                    finally { _collectingAtCommit=false; }
                }
                committedTick = true;
                _lastTickMilliseconds = _tickCpu;
                _peakTick = Math.Max(_peakTick, _tickCpu);
                _benchmarkTicks?.Add(_tickCpu);
                if (Sim.Day != day)
                {
                    _dayTicks?.Add(_tickCpu);
                    // Include time between slices as well as actual simulation
                    // work. An order held at dawn waits for the entire tick.
                    _dayCommit?.Add(System.Diagnostics.Stopwatch.GetElapsedTime(_benchmarkTickStart).TotalMilliseconds);
                }
                ticks++;
                if (Sim.Day != day) Autosave();
                if (_accumulator >= Sim.Step) _accumulator -= Sim.Step;
                if (!concluded && Sim.State.VictoryOutcome is not null)
                {
                    SetSpeed(0);
                    ShowCampaignResult();
                    break;
                }
                if (Sim.Day != day && !Spectating && !_eliminationAnnounced && LocalNationEliminated)
                {
                    _eliminationAnnounced = true;
                    SetSpeed(0);
                    ShowCampaignResult();
                    break;
                }
                if (ObserveEvent() || _heldInput.Count > 0 || _clockFeedback || _publishInputAtCommit) break;
                // After a held frame let the completed battle reach the
                // screen before admitting another tick, unless far behind.
                if(Sim.Day!=day && ShowDawn(Speed,Sim.State.Citizens.Count,_renderWindow,_accumulator,Sim.Step))break;
                if (finishingBattle || PublishBattleTick(Speed, LargeFormationView, _renderWindow, _accumulator / Sim.Step) ||
                    crowd && (_renderWindow > 0 || _pacedCrowdFrames>=2) && _accumulator < 3 * Sim.Step) break;
            }
            _rateTicks += ticks;
        }
        _rateWindow += (float)elapsed;
        if (frameStart != 0) _lastFrameMilliseconds = elapsed * 1000;
        if (_rateWindow >= 1)
        {
            _spectatorRate = _rateTicks / _rateWindow;
            _rateWindow = 0;
            _rateTicks = 0;
        }
        _receiptPending = false;
        // On a hold only the camera and existing rank animations advance.
        // Commands, HUD queries, saves and selection see complete ticks.
        // Rebuild full poses from the previous commit and total time once.
        // Cap catch-up like a slow frame so a long pause cannot teleport a rank.
        if (Sim.TickInProgress || _fieldWork!=null)
        {
            if (active && Speed > 0 && !_benchmarkSimulationOnly)
            {
                _renderWindow = Math.Min(.12f, _renderWindow + dt);
                if (_view.Units.PresentHeldRanks(_renderWindow) > 0) _heldRankFrames++;
                _drawReady = _renderOwner != 0 && Sim.TickInProgress && _fieldWork == null &&
                    Sim.State.Citizens.Count >= 512 && (Sim.Day != _startingDay || Speed >= 4 || LargeFormationView);
            }
            return;
        }
        bool feedbackFrame = _publishInputAtCommit || _heldInput.Count != 0 || _clockFeedback || showCommand;
        _publishInputAtCommit = false;
        // Replay once the tick commits, before a second costly tick can
        // intervene. In particular, pause, selection and save see this state.
        var committed=Sim;
        DeliverHeldInput();
        if (_fieldWork!=null || _world==null || Sim!=committed)return;
        // Replayed commands get their presentation below, in this frame.
        showCommand |= _discreteInput;
        feedbackFrame |= _inputFrame || _discreteInput;
        _inputFrame = _discreteInput = false;
        active=_playing && _overlay is null;
        if (_firstInput != 0)
        {
            double latency = System.Diagnostics.Stopwatch.GetElapsedTime(_firstInput).TotalMilliseconds;
            _inputDelay?.Add(latency);
            _arrivalWindow?.Add(latency);
            _arrivalWindow = null;
            // Retain the earliest event until a committed world has also
            // reached the renderer. Do not reset latency on queued replay.
            if (_inputToDraw != null && _waitingForRender == 0) _waitingForRender = _firstInput;
            _firstInput = 0;
        }
        if (_benchmarkSimulationOnly) return;
        _renderWindow = Speed < 0 ? _renderWindow + dt : Math.Min(.12f, _renderWindow + dt);
        if (active && Speed < 0 && !showCommand && _renderWindow < .13f) return;
        float renderDt = _renderWindow;
        _renderWindow = 0;
        if (!_playing || active && Speed != 0) ClothFlags.Advance(renderDt);

        PruneMilitarySelection();
        Workers.RemoveWhere(id => !Sim.State.Citizens.TryGetValue(id, out var worker) || !Sim.CanOrder(worker, 0));
        if (Person != 0 && !Sim.State.Citizens.ContainsKey(Person)) Person = 0;
        if (Site != 0 && !Sim.State.Buildings.ContainsKey(Site)) Site = 0;
        if (Person != 0 && !_view.VisiblePerson(Sim.State.Citizens[Person])) Person = 0;
        if (Site != 0 && !Sim.CanSeeBuilding(Sim.ObservationNation, Sim.State.Buildings[Site])) Site = 0;
        if (_dragCamera && !Input.IsMouseButtonPressed(MouseButton.Middle)) _dragCamera = false;
        if (_dragSelection && !Input.IsMouseButtonPressed(MouseButton.Left)) StopMarquee();

        Point? preview = null;
        PlacementMessage = null;
        HoveredResource = null;
        HoveredConstruction = null;
        if (active && Placement is BuildingKind kind)
        {
            var hovered = GetViewport().GuiGetHoveredControl();
            if (hovered is null || hovered.MouseFilter == Control.MouseFilterEnum.Ignore)
                preview = Camera.PickGround(GetViewport().GetMousePosition());
            if (preview is Point p)
            {
                if (kind == BuildingKind.Road && Sim.RoadSnap(0, p) is Point entrance)
                {
                    p = entrance;
                    preview = entrance;
                }
                if (Sim.ReplacementWall(0, kind, p) is Building wall)
                    preview = p = wall.Position;
                PlacementMessage = kind == BuildingKind.Road && Sim.At(p) is { Kind: BuildingKind.Road, Nation: 0 }
                    ? null : Sim.PlacementProblem(0, kind, p);
            }
        }
        if (active && Placement is null && Workers.Count > 0 && !AttackArmed &&
            GetViewport().GuiGetHoveredControl() is null && Camera.PickGround(GetViewport().GetMousePosition()) is Point hover)
        {
            HoveredConstruction = Sim.At(hover) is { Nation: 0 } site && Simulation.NeedsConstruction(site) ? site : null;
            if (HoveredConstruction is null && Sim.VisibilityAt(Sim.ObservationNation, hover) == Sight.Visible) HoveredResource = Sim.GatherAt(hover, 0);
        }
        bool housingBlocked = false;
        if (_housingStart is Point start && DrawingHousing)
        {
            Point? point = Camera.PickGround(_housingPointer);
            housingBlocked = point is null || DragBlocked(_housingPointer);
            if (point is Point end)
                HousingDraft = new HousingZone(new(Math.Min(start.X, end.X), Math.Min(start.Y, end.Y)),
                    new(Math.Max(start.X, end.X), Math.Max(start.Y, end.Y)));
        }
        else HousingDraft = null;
        PlacementPoint = preview;
        bool measureTown = active && Speed is 1 or 2 or 4 && Sim.State.Citizens.Count >= 512 &&
            Sim.State.ActiveBattles.Count == 0 && Sim.FieldArmy.Wings.Count < 8;
        long presentationStart = frameStart == 0 && !LargeFormationView && !measureTown
            ? 0 : System.Diagnostics.Stopwatch.GetTimestamp();
        _view.Land.SetGroundCover(_performance.Foliage);
        _view.WindowLights = _performance.WindowLights;
        _view.HousingMap.Purpose=FoodAreaLabel;
        _view.Render(renderDt, active ? Speed < 0 ? 1 : Speed : 0, Political, Soldiers, Workers, Person, Site, preview, Placement, PlacementMessage is null,
            HoveredResource, HousingDraft, InfrastructureDraft, InfrastructureOrigin, InvalidSegment,
            constantDaylight: _visualOptions.Daylight || !_playing, reducedEffects: _visualOptions.ReduceEffects || !_performance.Effects,
            showHousing: DrawingHousing || _showHousingZones, selectedDistrict: DrawingHousing ? _editHousingDistrict : _selectedHousingDistrict,
            shadows: _performance.Shadows, unitDetail: _performance.UnitDetail, profile: _benchmarkTicks is not null || _meter.Detailed,
            buildingDetail: _performance.BuildingDetail, animationRange: _performance.AnimationRange,
            shadowQuality: _performance.ShadowQuality, dynamicLod: !_performance.FixedDetail,
            strategic: Spectating && _performance.Preset == "Strategic spectator", housingBlocked: housingBlocked);
        if (_benchmarkPresentation != null) _trace.Scene = System.Diagnostics.Stopwatch.GetTimestamp();
        _view.Density.Update(DensityMode);
        if (_playing && !Spectating) UpdateCommands(renderDt);
        if (_benchmarkPresentation != null) _trace.Orders = System.Diagnostics.Stopwatch.GetTimestamp();
        if (_waitingForRender != 0)
        {
            if (_inputForDraw == 0) _inputForDraw = _waitingForRender;
            _waitingForRender = 0;
        }
        if (presentationStart != 0)
        {
            _drawMs = System.Diagnostics.Stopwatch.GetElapsedTime(presentationStart).TotalMilliseconds;
            if (LargeFormationView)
                _crowdSceneMs = CrowdSceneCost(_crowdSceneMs,_drawMs,Speed==1?_pacedCrowdFrames:0);
            else _crowdSceneMs = 8;
            _townSceneMs = measureTown
                ? Math.Min(16, Math.Max(_drawMs, _townSceneMs * .90 + _drawMs * .10))
                : 8;
            _benchmarkPresentation?.Add(_drawMs);
        }
        _refresh += dt;
        // Prefer the frame after a world commit for a periodic refresh.
        // Force it when ticks are finishing every frame. Direct feedback
        // and input-triggered refreshes bypass this timer.
        // Leave periodic HUD queries off the first feedback frame when
        // possible. Continuous pointer motion can defer them only to .30 s.
        bool refreshNow = !committedTick || _refresh >= .26f;
        if (_refresh >= .19f && active && Speed == 4 && LargeFormationView && _renderOwner != 0)
        {
            double spent = System.Diagnostics.Stopwatch.GetElapsedTime(frameNow).TotalMilliseconds;
            refreshNow = spent <= 11 || _refresh >= .26f && spent <= 15 || _refresh >= .30f;
        }
        if (_refresh >= .19f && refreshNow && (!feedbackFrame || _refresh >= .30f))
        {
            _refresh = 0;
            CheckKeyboardLayout();
            long hudStart = !_measuring && _hudRefresh is null ? 0 : System.Diagnostics.Stopwatch.GetTimestamp();
            _hud?.Refresh();
            if (hudStart != 0)
            {
                _hudMs = System.Diagnostics.Stopwatch.GetElapsedTime(hudStart).TotalMilliseconds;
                _hudRefresh?.Add(_hudMs);
            }
            UpdatePacing();
            if (DensityMode != PopulationMap.Off)
            {
                var cursor = active && GetViewport().GuiGetHoveredControl() is null
                    ? Camera.PickGround(GetViewport().GetMousePosition()) : null;
                _hud?.ReadDensity(cursor is Point point ? _view.Density.CountNear(point) : null);
            }
        }
        if (_benchmarkPresentation != null) _trace.Hud = System.Diagnostics.Stopwatch.GetTimestamp();
        if (active && _renderOwner != 0 && Speed == 4 && Sim.State.Citizens.Count >= 512)
            _sceneSubmitted = System.Diagnostics.Stopwatch.GetTimestamp();
    }

    private bool DragBlocked(Vector2 cursor)
    {
        var viewport = GetViewport();
        return WorldInputBlocked || !viewport.GetVisibleRect().HasPoint(cursor) ||
            viewport.GuiGetHoveredControl() is { } control && control.GetGlobalRect().HasPoint(cursor);
    }

    public override void _Input(InputEvent input)
    {
        FinishDrawWork();
        if (_prepareOpeningViews)
        {
            GetViewport().SetInputAsHandled();
            return;
        }
        if (_inputDelay is not null && _firstInput == 0)
        {
            _firstInput = System.Diagnostics.Stopwatch.GetTimestamp();
            _arrivalWindow = Sim.TickInProgress || _fieldWork != null || _heldInput.Count != 0 ? _replayBusy : _replayReady;
        }
        if (!_replayingInput && _playing && (_collectingAtCommit || Sim.TickInProgress || _fieldWork!=null || _heldInput.Count != 0))
        {
            HoldInput(input);
            GetViewport().SetInputAsHandled();
            return;
        }
        if (_playing && _overlay == null && input is InputEventMouseMotion or InputEventMouseButton or InputEventKey { Pressed:true, Echo:false })
        {
            _inputFrame = true;
            _discreteInput |= input is InputEventMouseButton or InputEventKey;
        }
        if (_pendingMarch!=null && input is InputEventKey {Pressed:true} or InputEventMouseButton {Pressed:true})
            FinishMarch();
        if (CaptureShortcut(input)) return;
        if (_battleStart!=null && input is InputEventMouseButton {Pressed:false, ButtonIndex:MouseButton.Right} releaseField && DragBlocked(releaseField.Position))
        { CancelField(); GetViewport().SetInputAsHandled(); return; }
        if (input is InputEventKey advanced && AdvancedKey(advanced))
        {
            GetViewport().SetInputAsHandled();
            return;
        }
        if ((_dragSelection || _rightStart != null || _waypointDrag != null || DraggingCourse) &&
            input is InputEventMouseButton {Pressed:false} up && DragBlocked(up.Position))
        {
            CancelCommand();
            StopMarquee();
            GetViewport().SetInputAsHandled();
            return;
        }
        // Capture motion before GUI routing, including movements onto a panel.
        if (_housingStart.HasValue && input is InputEventMouseMotion drag)
            _housingPointer = drag.Position;
        if ((_housingStart is null && _lastRoad is null) ||
            input is not InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: false } release)
            return;
        // Release may arrive over a panel even when the original press was on terrain.
        if (DragBlocked(release.Position))
        {
            if (_housingStart.HasValue) _audio?.Survey(SurveyCue.Cancel);
            _housingStart = null;
            ResetInfrastructure();
            GetViewport().SetInputAsHandled();
            return;
        }
        MouseButtonInput(release);
        _housingStart = null;
        ResetInfrastructure();
        GetViewport().SetInputAsHandled();
    }

    public override void _Notification(int what)
    {
        if (what == NotificationApplicationFocusIn) _keyboardDirty = true;
        if (what == NotificationApplicationFocusOut)
        {
            FinishDrawWork();
            _heldInput.Clear();
            _pendingBoxStart = null;
            _discreteInput = _inputFrame = _gaveMotionFrame = _gaveInputFrame = _holdAim = _dragCamera = false;
            _firstInput = 0;
            if (_playing && _orderReceipt!=null) _orderReceipt.Visible=false;
            StopShortcutCapture();
            CancelCommand();
            StopMarquee();
            _housingStart = null;
            ResetInfrastructure();
        }
    }

    public override void _UnhandledInput(InputEvent input)
    {
        if (input is InputEventKey { Pressed: true, Echo: false } key)
        {
            if (EditingText) return;
            var action = BoundAction(key.PhysicalKeycode);
            if (action == WorldAction.Back)
            {
                if (_playing && _overlay is null && (Placement is not null || AttackArmed || PatrolArmed || DrawingHousing || _coastalLanding != 0 || _planningSeaPatrol || _choosingFieldTarget))
                {
                    Placement = null;
                    ResetInfrastructure();
                    AttackArmed = false;
                    PatrolArmed = false;
                    if (DrawingHousing) _audio?.Survey(SurveyCue.Cancel);
                    DrawingHousing = false;
                    ResetFoodArea();
                    _housingStart = null;
                    _coastalLanding = 0;
                    _choosingFieldTarget = false;
                    if (_planningSeaPatrol) ClearSelection();
                }
                else if (_playing)
                    ToggleMenu();
                else
                    ShowFront();
                GetViewport().SetInputAsHandled();
                return;
            }
            if (WorldInputBlocked)
                return;
            if (!Spectating && HandleRtsShortcut(key))
            {
                GetViewport().SetInputAsHandled();
                return;
            }
            if (key.CtrlPressed || key.AltPressed || key.MetaPressed) return;
            switch (action)
            {
                case WorldAction.Pause: SetSpeed(Speed == 0 ? _resumeSpeed : 0); break;
                case WorldAction.Stop: SetSpeed(0); break;
                case WorldAction.Political: TogglePolitical(); break;
                case WorldAction.Nations: ShowNations(); break;
                case WorldAction.Towns: ShowSettlements(); break;
                case WorldAction.Housing: ShowHousing(); break;
                case WorldAction.Overview when !Spectating: ShowOverview(); break;
                case WorldAction.Orders when !Spectating: ShowSelectedOrders(); break;
                case WorldAction.Companies when !Spectating: ShowCompanies(); break;
                case WorldAction.Railways when !Spectating && Sim.HasLocalInventories: ShowRailways(); break;
                case WorldAction.Fleet when !Spectating: ShowFleet(); break;
                case WorldAction.Industry when !Spectating: ShowIndustry(); break;
                case WorldAction.Victory: ShowCampaignResult(); break;
                case WorldAction.Chronicle: ShowChronicle(); break;
                case WorldAction.Research when !Spectating || Sim.HasAges: ShowResearch(); break;
                case WorldAction.Government when !Spectating: ShowGovernment(); break;
                case WorldAction.Council when !Spectating: ShowCouncil(); break;
                case WorldAction.Freight when !Spectating && Sim.HasLocalInventories: ShowFreight(); break;
                case WorldAction.Attack when !Spectating: ToggleAttack(); break;
                case WorldAction.Explore when !Spectating && Sim.HasReconnaissance: Explore(); break;
                case WorldAction.Patrol when !Spectating && Sim.HasReconnaissance: TogglePatrol(); break;
                case WorldAction.Formation when !Spectating: CycleFormation(); break;
                case WorldAction.Hold when !Spectating: Hold(); break;
                case WorldAction.Release when !Spectating: ReleaseWorkers(); break;
                case WorldAction.Capital: _followCitizen = 0; Camera.Focus(Sim.State.Nations[Math.Max(0, Sim.ObservationNation)].Capital); break;
                case WorldAction.Save: QuickSave(); break;
                default: return;
            }
            GetViewport().SetInputAsHandled();
            return;
        }
        if (WorldInputBlocked)
            return;
        if (input is InputEventMouseButton click)
            MouseButtonInput(click);
        else if (input is InputEventMouseMotion motion)
            MouseMotion(motion);
    }

    private void MouseButtonInput(InputEventMouseButton click)
    {
        if (DrawingHousing && click.ButtonIndex is MouseButton.Left or MouseButton.Right)
        {
            if (click.ButtonIndex == MouseButton.Right)
            {
                if (click.Pressed) ToggleHousingArea();
            }
            else if (click.Pressed)
            {
                _housingPointer = click.Position;
                _housingStart = Camera.PickGround(click.Position);
                _audio?.Survey(_housingStart.HasValue ? SurveyCue.Pin : SurveyCue.Cancel);
                HousingDraft = null;
            }
            else if (_housingStart is Point start && Camera.PickGround(click.Position) is Point end)
            {
                if (_foodArea is {} mark)
                {
                    DrawingHousing=false;
                    ResetFoodArea();
                    _housingStart=null;
                    HousingDraft=null;
                    mark(start,end);
                    _view.RefreshFoodLayer();
                    _hud?.Refresh(true);
                    return;
                }
                if (Sim.DesignateHousing(0, start, end, _editHousingDistrict))
                {
                    DrawingHousing = false;
                    _selectedHousingDistrict = _editHousingDistrict != 0 ? _editHousingDistrict : Sim.State.NextHousingDistrictId - 1;
                    var zone = Sim.State.Nations[0].HousingDistricts[_selectedHousingDistrict];
                    _view.HousingMap.Confirm(zone.Bounds);
                    _audio?.Survey(SurveyCue.Save);
                    _hud?.Log(Sim.HousingAccessProblem(0, zone) ?? (Sim.State.Nations[0].ConstructionAutomation
                        ? "Zone saved. Open Housing to review demand and builders." : "Housing zone saved. Enable Auto housing to let residents build."));
                    if (!Sim.State.Nations[0].ConstructionAutomation) OfferHousingAutomation();
                }
                else
                {
                    _audio?.Survey(SurveyCue.Cancel);
                    _hud?.Log("Drag a housing zone at least 8 × 8 metres inside the map.");
                }
                _housingStart = null;
            }
            else if (_housingStart.HasValue) _audio?.Survey(SurveyCue.Cancel);
            GetViewport().SetInputAsHandled();
            return;
        }
        if(_battle && BattleMouse(click)){GetViewport().SetInputAsHandled();return;}
        if (!Spectating && CommandMouse(click)) { GetViewport().SetInputAsHandled(); return; }
        switch (click.ButtonIndex)
        {
            case MouseButton.Middle:
                _dragCamera = click.Pressed;
                if (click.Pressed) _followCitizen = 0;
                break;
            case MouseButton.WheelUp when click.Pressed:
                Camera.Zoom(click.Factor);
                break;
            case MouseButton.WheelDown when click.Pressed:
                Camera.Zoom(-click.Factor);
                break;
            case MouseButton.Right when click.Pressed && !Spectating:
                if (_coastalLanding != 0)
                    _coastalLanding = 0;
                else if (Placement is not null)
                {
                    Placement = null;
                    ResetInfrastructure();
                }
                else if ((_choosingFieldTarget || click.CtrlPressed) && Soldiers.Count > 0)
                    AssignFieldTarget(click.Position, click.ShiftPressed);
                else if (Camera.PickGround(click.Position) is Point where)
                {
                    if (_selectedVessel != 0)
                    {
                        VesselOrder(where,Modified(click,"Queue"));
                        break;
                    }
                    IssueContext(click, where);
                }
                break;
            case MouseButton.Left when click.Pressed:
                if (Spectating)
                {
                    ClickInspect(click.Position, false);
                    if (click.DoubleClick && Person != 0 && Sim.State.Citizens.TryGetValue(Person, out var tracked))
                        _followCitizen = tracked.Id;
                    break;
                }
                if (_coastalLanding != 0 && Camera.PickGround(click.Position) is Point shore)
                {
                    var landing = Sim.LandExpedition(0, _coastalLanding, shore);
                    if (landing.Port is Building outpost)
                    {
                        _coastalLanding = 0;
                        InspectSite(outpost);
                        _hud?.Log("Settlers landed with materials and are building a dock.");
                    }
                    else _hud?.Log(landing.Problem ?? "Choose a different shore.");
                }
                else if (Placement is BuildingKind kind)
                {
                    if (Camera.PickGround(click.Position) is Point position)
                    {
                        if (kind is BuildingKind.Road or BuildingKind.Wall) StartInfrastructure(kind, position);
                        else if (Place(kind, position) && !click.ShiftPressed) Placement = null;
                    }
                }
                else if (_choosingFieldTarget)
                    AssignFieldTarget(click.Position, click.ShiftPressed);
                else if (AttackArmed && Camera.PickGround(click.Position) is Point target)
                    OrderAt(target, Order.AttackMove, click.ShiftPressed);
                else if (PatrolArmed && Camera.PickGround(click.Position) is Point patrol)
                {
                    OrderAt(patrol, Order.Patrol);
                    PatrolArmed = false;
                }
                else if (_options.DoubleSelect && click.DoubleClick &&
                    PickBuilding(click.Position) is { Nation: 0, Complete: false } foundation)
                    EquivalentSites(foundation, true);
                else if (_options.DoubleSelect && click.DoubleClick && PickCitizen(click.Position) is { Nation: 0 } unit &&
                    (unit.Unit is not null || Sim.CanOrder(unit, 0)))
                {
                    SelectArea(GetViewport().GetVisibleRect(), Gesture(click,"Add")!="", unit);
                }
                else if (click.DoubleClick && PickBuilding(click.Position) is Building building)
                {
                    if (building.Nation == 0 && _options.DoubleSelect) EquivalentSites(building,true);
                    else { InspectSite(building); Camera.Focus(building.Position); }
                }
                else
                {
                    _mouseStart = click.Position;
                    _dragSelection = true;
                }
                break;
            case MouseButton.Left when !click.Pressed:
                if (Placement is BuildingKind.Road or BuildingKind.Wall && _lastRoad is not null)
                    CommitInfrastructure(Placement.Value, click.Position);
                if (!_dragSelection)
                    break;
                CommitLeft(click);
                StopMarquee();
                break;
            default: return;
        }
        GetViewport().SetInputAsHandled();
    }

    private void MouseMotion(InputEventMouseMotion motion)
    {
        if (_dragCamera)
            Camera.Drag(motion.Relative);
        MoveCommandMouse(motion);
        if (_dragSelection && _mouseStart.DistanceTo(motion.Position) > _options.Threshold)
        {
            ShowSelectionBox(motion.Position);
            PreviewBox(motion, new Rect2(_marquee.Position, _marquee.Size));
        }
        if (_lastRoad is not null && Placement is BuildingKind line && Camera.PickGround(motion.Position) is Point p)
            ExtendInfrastructure(line, p);
    }

    private bool Place(BuildingKind kind, Point position, bool showFailure = true)
    {
        if (!Sim.Place(0, kind, position, out var reason))
        {
            if (showFailure) _hud?.Log(reason);
            return false;
        }
        _audio?.Survey(SurveyCue.Place);
        if (kind != BuildingKind.Road)
        {
            if (Sim.At(position) is { } placed) InspectSite(placed);
        }
        if (kind != BuildingKind.Road) _hud?.Refresh();
        return true;
    }

    private void StopMarquee()
    {
        _dragSelection = false;
        _marquee.Visible = false;
        _marqueeIds=[];
        if (_ink!=null) _ink.Dirty=true;
    }

    private Citizen? PickCitizen(Vector2 screen)
    {
        VisibleUnits();
        float closest = 100;
        Citizen? result = null;
        foreach (var (id, at) in _visibleUnits)
        {
            float distance = at.DistanceSquaredTo(screen);
            if (distance > closest || !Sim.State.Citizens.TryGetValue(id,out var person) || !_view.CanPickPerson(person)) continue;
            closest = distance;
            result = person;
        }
        return result;
    }

    private void ClickInspect(Vector2 screen, bool additive)
    {
        Citizen? person = PickCitizen(screen);
        if (person is not null)
        {
            if (!additive) ClearSelection();
            Site = 0;
            if (!Spectating && person.Nation == 0 && person.Unit is not null && !person.Reserved)
            {
                Soldiers.Add(person.Id);
                if (CanShow) _view.Units.Acknowledge(person.Id);
                if (CanHear && _options.SelectionSound)
                {
                    _audio?.Select();
                    _audio?.SoldierReply(person.Unit.Value, MilitaryReply.Select, person);
                }
                Person = additive ? 0 : person.Id;
            }
            else if (!Spectating && Sim.CanOrder(person, 0))
            {
                Workers.Add(person.Id);
                if (CanShow) _view.Units.Acknowledge(person.Id);
                if (CanHear && _options.SelectionSound)
                {
                    _audio?.Select();
                    _audio?.CitizenReply(person.Id, Reply.Select);
                }
                Person = additive ? 0 : person.Id;
            }
            else
            {
                Soldiers.Clear();
                Workers.Clear();
                Person = person.Id;
            }
        }
        else if (PickBuilding(screen) is Building building)
            InspectSite(building);
        else if (!Spectating && Camera.PickGround(screen) is Point water && Sim.State.Vessels.Values.FirstOrDefault(ship => ship.Nation == 0 &&
                     ship.Health > 0 && ship.Position.DistanceTo(water) < 3) is Vessel vessel)
        {
            SelectVessel(vessel);
            _hud?.Log($"Right-click water to sail. {ModText(Mod("Queue"))}right-click adds a stop. Orders [{OrdersShortcut}] edits the course.");
        }
        else if (Camera.PickGround(screen) is Point at && Sim.VisibilityAt(Sim.ObservationNation, at) == Sight.Visible && Sim.RuinAt(at) is RuinedSite ruin)
            InspectRuin(ruin);
        else if (!additive)
            ClearSelection();
        _hud?.Refresh();
    }

    private void InspectRuin(RuinedSite ruin)
    {
        ClearSelection();
        var body = CampaignPanel($"{Sim.Rules.Buildings[ruin.Kind].Name} ruins", 315, ruin.Heritage is null ? 162 : 220);
        Ui.Text(body, $"{Sim.State.Nations[ruin.Nation].Name} · Lost {new CampaignDate(ruin.Day)}", 15, Ui.Muted);
        Ui.Text(body, $"Former level {ruin.Level} · {Art.ThemeName(ruin.Architecture)} architecture", 14);
        if (ruin.Heritage is { } heritage)
        {
            NationText.Paragraph(body, $"Built in the {AgeBook.Name(heritage.Built)} Age · Rebuild as {Sim.DesignName(ruin.Kind, heritage.Installed)}", 14, Ui.Gold);
            if (heritage.Subject != "" && (Spectating || ruin.Nation == 0))
                NationText.Paragraph(body, $"In honour of {heritage.Subject}", 14, Ui.Muted);
        }
        if (!Spectating && ruin.Nation == 0)
        {
            string stock = string.Join(" · ", Sim.SalvageRemaining(ruin)
                .Select(item => $"{item.Amount:0.#} {item.Material.ToString().ToLowerInvariant()}"));
            if (stock.Length > 0)
            {
                Ui.Text(body, $"Salvage remaining · {stock}", 16, Ui.Gold);
                NationText.Paragraph(body, "Select workers and right-click these ruins to recover materials. Clearing the last load ends the restoration option. You can still build here.", 14, Ui.Muted);
            }
        }
        var buttons = Ui.Row(body);
        if (!Spectating && ruin.Nation == 0)
            MenuButton(buttons, "Rebuild", () =>
            {
                string? problem = Sim.Rebuild(0, ruin.Id);
                CloseOverlay();
                if (problem is null && Sim.At(ruin.Position) is Building building)
                    InspectSite(building);
                _hud?.Log(problem ?? "Rebuilding queued. Assign workers to the site.");
                _hud?.Refresh();
            }, true);
        MenuButton(buttons, "Site history", () => ShowChronicleForSite(ruin.Id));
        MenuButton(buttons, "Return to map", CloseOverlay);
    }

    private Building? PickBuilding(Vector2 screen)
    {
        if (Camera.PickGround(screen) is Point p && Sim.At(p) is Building directly && Sim.CanSeeBuilding(Sim.ObservationNation, directly))
            return directly;
        float pixels = GetViewport().GetVisibleRect().Size.Y / Camera.ViewSize;
        return Sim.State.Buildings.Values.Where(b => b.Kind != BuildingKind.Road && Sim.CanSeeBuilding(Sim.ObservationNation, b))
            .Select(b => (Site: b, Distance: Camera.UnprojectPosition(_view.Land.Ground(b.Position,
                b.Kind is BuildingKind.TownHall or BuildingKind.Watchtower ? 3.8f : 1.3f)).DistanceTo(screen)))
            .Where(x => x.Distance <= pixels * Sim.Rules.Buildings[x.Site.Kind].Radius * 0.87f).OrderBy(x => x.Distance).FirstOrDefault().Site;
    }

    private void InspectSite(Building building)
    {
        ClearSelection();
        Site = building.Id;
        if (building.Nation == 0) _sites.Add(Site);
    }

    internal void FocusSite(int id)
    {
        if (!Sim.State.Buildings.TryGetValue(id, out var site)) return;
        Placement = null;
        InspectSite(site);
        Camera.Focus(site.Position);
        _hud?.Refresh();
    }

    private void SelectArea(Rect2 area, bool additive, Citizen? match = null)
    {
        var ids = People(OnScreen(area)).Where(c => match == null || Simulation.UnitRole(c) == Simulation.UnitRole(match)).Select(c => c.Id);
        ChooseUnits(additive ? Selection.Union(ids) : ids);
    }

    private void PruneMilitarySelection()
    {
        // A selected soldier can demobilise, change allegiance or board a
        // transport during a simulation update, before the next HUD refresh.
        Soldiers.RemoveWhere(id => !Sim.State.Citizens.TryGetValue(id, out var person) ||
            person.Unit is null || person.Nation != 0 || person.Health <= 0 || person.Embarked != 0 || person.Reserved);
        if (Soldiers.Count == 0) AttackArmed = PatrolArmed = _choosingFieldTarget = false;
    }

    private void ClearSelection()
    {
        if (_ink!=null) _ink.Dirty=true;
        _sites.Clear();
        _constructionSelection = false;
        _armed = null;
        _rallyArmed = false;
        _view.TracedCitizens = [];
        _view.TracedSupply = null;
        Soldiers.Clear();
        Workers.Clear();
        Person = Site = 0;
        AttackArmed = false;
        PatrolArmed = false;
        _planningSeaPatrol = _choosingFieldTarget = false;
        _selectedVessel = 0;
        _courseEdit = null;
    }

    internal void ChooseBuild(BuildingKind kind)
    {
        if (Sim.HasAges && Sim.BuildLock(0,kind)!=null && Sim.Rules.Buildings[kind].Technology is {} topic)
        {
            ShowAges(topic);
            return;
        }
        ResetInfrastructure();
        Placement = Placement == kind ? null : kind;
        ResetFoodArea();
        DrawingHousing = false;
        _housingStart = null;
        AttackArmed = false;
        PatrolArmed = false;
        _hud?.Refresh();
    }

    internal void SetSpeed(int speed)
    {
        if (speed is not (0 or 1 or 2 or 4) && (!Spectating || speed is not (-1 or 5 or 10 or 20 or 50))) return;
        ChangeClock(speed);
        _hud?.Refresh();
    }

    private void ChangeClock(int speed)
    {
        if (speed == 0 || Speed == 0) _priorSpeed = 0;
        if (speed == 0) _readyThumbnail = null;
        Speed = speed;
        if (speed != 0) _resumeSpeed = speed;
    }

    internal void TogglePolitical()
    {
        DensityMode = PopulationMap.Off;
        Political = !Political;
        _hud?.Refresh();
    }

    internal void CyclePopulationMap()
    {
        Political = false;
        DensityMode = DensityMode switch
        {
            PopulationMap.Off => PopulationMap.Residents,
            PopulationMap.Residents => PopulationMap.Present,
            _ => PopulationMap.Off
        };
        _hud?.Refresh();
    }

    internal void ToggleAttack()
    {
        if (Soldiers.Count == 0) return;
        _choosingFieldTarget = false;
        AttackArmed = !AttackArmed;
        PatrolArmed = false;
        Placement = null;
        if (AttackArmed) _hud?.Log("Attack-move armed. Choose a destination.");
        _hud?.Refresh();
    }

    internal void TogglePatrol()
    {
        if (Soldiers.Count == 0 || !Sim.HasReconnaissance) return;
        _choosingFieldTarget = false;
        PatrolArmed = !PatrolArmed;
        AttackArmed = false;
        Placement = null;
        if (PatrolArmed) _hud?.Log("Click the end of the patrol. Troops will return to their starting positions.");
        _hud?.Refresh();
    }

    internal void Explore()
    {
        var scout = Soldiers.Select(id => Sim.State.Citizens[id]).FirstOrDefault(p => p.Unit == UnitKind.Scout);
        if (scout is null) { _hud?.Log("Select a scout to explore unknown terrain."); return; }
        if (Sim.ExploreFrom(0, scout.Position) is Point next) OrderAt(next, Order.Explore);
        else _hud?.Log("The scouts found no reachable unexplored ground nearby.");
    }

    internal void CycleFormation()
    {
        Formation = (Formation)(((int)Formation + 1) % Enum.GetValues<Formation>().Length);
        _nextPreview = 0;
        _hud?.Refresh();
    }

    internal void Hold() => OrderAt(default, Order.Hold);

    internal void ReleaseWorkers()
    {
        if (Workers.Count == 0) return;
        Publish(new("Release",SelectionCentre()), Sim.ReturnToAutomation(0,Workers));
    }

    internal void ToggleAutoWork()
    {
        if (Spectating) return;
        var owner = Sim.State.Nations[0];
        bool enabled = !owner.StaffManualConstruction;
        Sim.SetManualConstructionStaffing(0, enabled);
        _audio?.Select();
        _hud?.Log(!enabled ? "Auto work off. Manual crews keep their orders." :
            owner.Administration.Paused ? "Auto work is ready. Resume automation in Overview." :
            "Auto work on. Free workers will build sites and carry out upgrades you order.");
        _hud?.Refresh(true);
    }

    internal void ToggleConstructionAutomation()
    {
        bool enabled = !Sim.State.Nations[0].ConstructionAutomation;
        Sim.SetConstructionAutomation(0, enabled);
        _hud?.Log(enabled ? "Residents can plan and build homes as needed." :
            "Automatic housing paused. Manually assigned crews keep working.");
        _hud?.Refresh();
    }

    internal void ToggleHousingArea()
    {
        if (Spectating) return;
        ResetFoodArea();
        DrawingHousing = !DrawingHousing;
        _audio?.Survey(DrawingHousing ? SurveyCue.Open : SurveyCue.Cancel);
        _editHousingDistrict = 0;
        Placement = null;
        AttackArmed = false;
        PatrolArmed = false;
        _housingStart = null;
        if (DrawingHousing) _hud?.Log("Drag on the ground to designate a housing area.");
        _hud?.Refresh();
    }

    internal void ClearHousingArea()
    {
        Sim.ClearHousing(0);
        _hud?.Log("Housing area cleared.");
        _hud?.Refresh();
    }

    internal void ImproveBuilding(Building site, ImprovementKind kind)
    {
        if (!_playing || Spectating) return;
        if (kind == ImprovementKind.Upgrade && _sites.Count > 1)
        {
            if (_sites.Contains(site.Id)) SubmitSiteOrders(site, _sites.ToArray(), BuildingCommand.Upgrade);
            return;
        }
        string? problem = Sim.StartImprovement(0, site.Id, kind);
        _hud?.Log(problem ?? (kind == ImprovementKind.Upgrade && Sim.CanAutoStaff(site)
            ? Sim.Builders(site) > 0 ? $"Upgrade started with {Sim.Builders(site)} assigned." : "Upgrade queued. Auto work is waiting for free builders."
            : $"{kind} queued. Select a crew and right-click the site."));
        _hud?.Refresh();
    }

    private void MilitaryVoice(MilitaryReply reply)
    {
        if (Spectating || !CanHear || reply==MilitaryReply.Select && !_options.SelectionSound) return;
        // One speaker for the whole group, even for box selection or a recalled company.
        Citizen? speaker=null;
        foreach (int id in Soldiers)
            if (Sim.State.Citizens.TryGetValue(id, out var soldier) && soldier is { Nation: 0, Health: > 0, Embarked: 0, Unit: UnitKind kind } &&
                (reply != MilitaryReply.Explore || kind == UnitKind.Scout))
            {
                speaker??=soldier;
                if(reply==MilitaryReply.Select || _audio==null)break;
                if(_audio.IsCommander(soldier)){speaker=soldier;break;}
            }
        if(speaker?.Unit is not {} unit)return;
        if(reply==MilitaryReply.Select)_view.Units.Acknowledge(speaker.Id);
        _audio?.SoldierReply(unit,reply,speaker);
    }

    private void OrderAt(Point where, Order order, bool queue = false, bool confirmed = false, FieldTarget? objective = null)
    {
        if (Soldiers.Count == 0) return;
        if (_options.WarnFood && !confirmed && Sim.HasLocalInventories && order != Order.Hold && Soldiers.Any(id =>
            Sim.State.Citizens.TryGetValue(id, out var soldier) && Sim.FieldDays(soldier) < 1))
        {
            var hungry = IndependentShortages(Soldiers.Select(Sim.State.Citizens.GetValueOrDefault).OfType<Citizen>());
            var panel = CampaignPanel("Awaiting rations", 240, hungry.Length > 0 ? 155 : 132);
            Ui.Text(panel, "Some soldiers carry less than one meal. Moving out can leave them without food.", 14, Ui.Gold)
                .AutowrapMode = TextServer.AutowrapMode.WordSmart;
            if (hungry.Length > 0)
                MenuButton(panel, "Find food for independent soldiers", () =>
                    ShowPersonalSupply(hungry, () => OrderAt(where, order, queue, objective: objective)), true);
            MenuButton(panel, "Proceed anyway", () => { CloseOverlay(); OrderAt(where, order, queue, confirmed: true, objective: objective); });
            MenuButton(panel, "Review company supplies", ShowCompanies);
            MenuButton(panel, "Cancel order", CloseOverlay);
            return;
        }
        DispatchOrder(where, order, queue, objective);
    }

    internal void Recruit(int site, UnitKind kind)
    {
        string? problem = Sim.Recruit(0, site, kind);
        _hud?.Log(problem ?? $"{kind} added to training queue.");
        _hud?.Refresh();
    }

    private void ShowFront(string? error = null)
    {
        CloseOverlay();
        _overlay = Ui.Layer(_canvas);
        var shade = new TextureRect
        {
            MouseFilter = Control.MouseFilterEnum.Ignore, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            Texture = new GradientTexture2D
            {
                Width = 256, Height = 2, FillFrom = new(0,0), FillTo = new(1,0),
                Gradient = new Gradient
                {
                    Offsets = [0, .23f, .45f, .76f, 1],
                    Colors = [new("#071317ff"),new("#09191df2"),new("#08171c91"),new("#0b1b2408"),new("#08141f33")]
                }
            }
        };
        _overlay.AddChild(shade);
        shade.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);

        var latest = _campaignSaves.List(_rules).FirstOrDefault(entry => entry.Slot is not null);
        var body = Ui.Column(_overlay, 10);
        body.SetAnchorsPreset(Control.LayoutPreset.CenterLeft);
        body.OffsetLeft = 72;
        body.OffsetRight = 530;
        body.OffsetTop = -300;
        body.OffsetBottom = 300;
        body.Alignment = BoxContainer.AlignmentMode.Center;
        body.AddChild(new Regalia());
        Ui.Text(body, "SOVEREIGN", 64, Ui.Gold, true).HorizontalAlignment = HorizontalAlignment.Center;
        var subtitle = Ui.Row(body, 15);
        void Rule() => subtitle.AddChild(new ColorRect
        {
            Color = new("#b89659b0"), CustomMinimumSize = new(0,1),
            SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore
        });
        Rule();
        Ui.Text(subtitle, "THE  UNTAMED  WORLD", 16, Ui.Paper, true);
        Rule();
        body.AddChild(new Control { CustomMinimumSize = new(0, 12) });

        Button Command(string label, Action action, string icon, bool primary = false)
        {
            var command = MenuButton(body, label, action, primary);
            command.CustomMinimumSize = new(0, primary ? 54 : 46);
            command.Alignment = HorizontalAlignment.Left;
            command.Icon = Heraldry.Icon(icon, 25);
            command.AddThemeConstantOverride("h_separation", 14);
            command.AddThemeFontSizeOverride("font_size", primary ? 20 : 18);
            if (!primary)
                command.AddThemeStyleboxOverride("normal",Ui.ButtonSkin(new("#193037db"),Ui.Edge,14,6));
            return command;
        }
        if (latest?.Slot is { } save)
        {
            var resume = Command("Continue", () => OpenSlot(latest.Id), "crown", true);
            resume.TooltipText = $"{save.Name}   ·   {save.Nation}   ·   Day {save.Day}";
            var detail = Ui.Text(resume, $"{save.Nation}   ·   Day {save.Day}", 15, Ui.Ink);
            Ui.Trim(detail);
            detail.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            detail.OffsetLeft = 164;
            detail.OffsetRight = -16;
            detail.HorizontalAlignment = HorizontalAlignment.Right;
            detail.VerticalAlignment = VerticalAlignment.Center;
        }
        Command("New campaign", ShowDesigner, "compass", latest is null);
        Command("Load campaign", () => ShowCampaignLibrary(), "book");
        Command("Frontier scenario", ShowFrontierScenario, "tower");
        var settings = Ui.Row(body, 8);
        MenuButton(settings, "Display", ShowDisplaySettings).SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        MusicButton(settings).SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        MenuButton(settings, "Quit", () => GetTree().Quit()).SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        foreach (var button in settings.GetChildren().OfType<Button>()) Ui.Quiet(button);
        if (error is not null) Ui.Text(body, error, 13, Ui.Red).AutowrapMode = TextServer.AutowrapMode.WordSmart;

        var foot = Ui.Row(_overlay, 9);
        foot.SetAnchorsPreset(Control.LayoutPreset.BottomLeft);
        foot.OffsetLeft = 72;
        foot.OffsetTop = -56;
        foot.OffsetBottom = -24;
        void Guide(string keys, string action)
        {
            Ui.Caption(Ui.Inset(foot, new("#203439ee"),8,4),keys,Ui.Paper);
            var text = Ui.Text(foot,action + "   ",14,Ui.Muted);
            text.VerticalAlignment = VerticalAlignment.Center;
        }
        Guide($"{Shortcut(WorldAction.PanUp)} {Shortcut(WorldAction.PanLeft)} {Shortcut(WorldAction.PanDown)} {Shortcut(WorldAction.PanRight)}", "Pan");
        Guide($"{Shortcut(WorldAction.TurnLeft)} {Shortcut(WorldAction.TurnRight)}", "Rotate");
        Guide("Wheel", "Zoom");
        Guide(Shortcut(WorldAction.Pause), "Pause");
        var version = Ui.Caption(Ui.Inset(_overlay, new("#0a171be3"),10,6), $"v{RunningVersion}", Ui.Muted);
        var tag = version.GetParent<Control>();
        tag.SetAnchorsPreset(Control.LayoutPreset.BottomRight);
        tag.OffsetLeft = -106;
        tag.OffsetRight = -30;
        tag.OffsetTop = -56;
        tag.OffsetBottom = -24;
        version.HorizontalAlignment = HorizontalAlignment.Center;
    }

    private void ShowDesigner()
    {
        CloseOverlay();
        _overlay = Ui.Layer(_canvas);
        AddScrim(_overlay, new Color("#0b131bc4"));
        _designer = new NationDesigner(_overlay, _rules.Nations, _presetPath, DefaultSeed, Begin, () => ShowFront(), _options.HistoricInstitutions, _options.OverrideFounderPresentation);
    }

    private void ShowFrontierScenario()
    {
        var body = CampaignPanel("The frontier mine", 392, 184);
        NationText.Paragraph(body, "Ironwood Works controls the mine that coastal Gullhaven wants to supply its economy. " +
            "As Ironwood Works, decide whether to supply Gullhaven or risk a confrontation.");
        var crossing = new CheckButton { Text = "Lead Briar Reach instead  ·  Established frontier town" };
        body.AddChild(crossing);
        NationText.Paragraph(body, "Briar Crossing has 80 townspeople and one farm to share with the capital. " +
            "Open Towns to order farms, respond to petitions and decide whether to recognise an independence vote. " +
            "The two other governments handle the mine dispute.");
        var spectator = new CheckButton { Text = "All-AI spectator" };
        body.AddChild(spectator);
        var choices = Ui.Row(body, 7);
        var notice = Ui.Text(body, "", 14, Ui.Red);
        MenuButton(choices, "Open with an iron offer", () => BeginFrontier(negotiate: true), true);
        MenuButton(choices, "Let the dispute develop", () => BeginFrontier(negotiate: false));
        MenuButton(choices, "Back", () => ShowFront());

        void BeginFrontier(bool negotiate)
        {
            try
            {
                var sim = Simulation.FrontierScenario(_rules, spectator.ButtonPressed, negotiate, crossing.ButtonPressed);
                _campaignId = Guid.NewGuid();
                _campaignName = crossing.ButtonPressed ? "Briar Crossing" : "The frontier mine";
                Mount(sim, true);
                if (crossing.ButtonPressed && !spectator.ButtonPressed) SetSpeed(0);
            }
            catch (InvalidOperationException error) { notice.Text = error.Message; }
        }
    }

    private void Begin(string input, IReadOnlyList<NationProfile> profiles, WorldSettings world)
    {
        input = input.Trim();
        int seed = DefaultSeed;
        if (int.TryParse(input, out int number)) seed = number;
        else if (input.Length > 0)
        {
            seed = 17;
            foreach (char c in input) seed = unchecked(seed * 31 + c);
        }
        _campaignId = Guid.NewGuid();
        _campaignName = null;
        Mount(Simulation.New(_rules, seed, profiles,
            world with { Reconnaissance = world.Reconnaissance || OS.GetCmdlineUserArgs().Contains("--reconnaissance"),
                LocalStores = world.LocalStores || OS.GetCmdlineUserArgs().Contains("--local-stores"),
                Diplomacy = world.Diplomacy || OS.GetCmdlineUserArgs().Contains("--diplomacy"),
                HostileStart = OS.GetCmdlineUserArgs().Contains("--hostile-start") }), true);
        FrameNewCampaign();
    }

    private void FrameNewCampaign()
    {
        if (!Spectating)
        {
            Camera.Zoom(3);
            Camera.Animate(1, Vector2.Zero, 0);
        }
    }

    internal void ShowNations()
    {
        if (!_playing || _overlay is not null) return;
        _overlay = Ui.Layer(_canvas);
        AddScrim(_overlay, new Color("#0b131bb4"));
        var panel = Ui.Card(_overlay, 0.5f, 0.5f, 0.5f, 0.5f, -587, -327, 587, 327);
        var body = Ui.Column(panel, 12);
        var heading = Ui.Row(body);
        Ui.Text(heading, "Nations", 33, Ui.Gold, true);
        Ui.Space(heading);
        var search = new LineEdit { PlaceholderText = "Nation, government, leader or trait", CustomMinimumSize = new Vector2(302, 32) };
        heading.AddChild(search);
        Ui.Button(heading, "Return to campaign", CloseOverlay, primary: true);
        if (Sim.HasDiplomacy) Ui.Button(heading, "Organisations", () => ShowOrganisations());
        var nationScroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        body.AddChild(nationScroll);
        var row = new GridContainer { Columns = 3, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        row.AddThemeConstantOverride("h_separation", 10);
        row.AddThemeConstantOverride("v_separation", 10);
        nationScroll.AddChild(row);
        var cards = new List<(Control Card, string Search)>();
        foreach (var nation in Sim.State.Nations.Where(n => Sim.KnowsNation(Sim.ObservationNation, n.Id)))
        {
            var profile = nation.Profile!;
            var policy = Sim.Policy(nation.Id);
            Color color = _view.Nations.Color(nation.Id);
            var column = NationText.Section(row, 345, color.Darkened(0.45f));
            cards.Add(((Control)column.GetParent(), $"{nation.Name} {policy.Government.Name} {nation.Leader?.Name} " +
                $"{policy.Government.LeaderTitle} {string.Join(' ', profile.Traits.Select(id => _rules.Nations.Traits[id].Name))}"));
            NationFlags.Add(column, new Vector2(0, 150), _view.Nations.Flag(nation.Id));
            NationText.Paragraph(column, nation.Name, 24, color.Lightened(0.12f));
            Ui.Text(column, $"{policy.Government.Name}  ·  {(nation.Computer ? "Rival" : "Player")}", 14);
            Ui.Text(column, $"{Simulation.DoctrineName(profile.Doctrine)} doctrine", 13, Ui.Muted);
            if (nation.Leader is Office office)
                NationText.Paragraph(column, $"{policy.Government.LeaderTitle} {office.Name}\n{office.Reason}", 13, Ui.Gold);
            NationText.Paragraph(column, Simulation.SuccessionSummary(policy.Government) +
                (nation.Leader is { NextDay: > 0 } elected ? $" · next selection {new CampaignDate(elected.NextDay)}" : ""), 12);
            if (profile.Motto.Length > 0)
                NationText.Paragraph(column, $"“{profile.Motto}”");
            column.AddChild(new HSeparator());
            NationText.Paragraph(column, profile.Traits.Length == 0 ? "No national traits" :
                string.Join(" · ", profile.Traits.Select(trait => _rules.Nations.Traits[trait].Name)), 14, Ui.Gold);
            if (policy.SignaturePair)
                NationText.Paragraph(column, $"Signature pair active · {NationText.Pair(policy.Government)}", 13, Ui.Green);
            NationText.EffectList(column, policy);
            Ui.Text(column, $"Wage tax {Sim.EffectiveWageTax(nation.Id):0.#%}  ·  up to {policy.Government.MaxTax:0%}", 13, Ui.Muted);
            Ui.Button(column, "Locate capital", () =>
            {
                if (Sim.KnownCapital(Sim.ObservationNation, nation.Id) is not KnownStructure knownCapital) return;
                CloseOverlay();
                Camera.Focus(knownCapital.Position);
            }, "Discover the capital with a scout to make it locatable.").Disabled = Sim.KnownCapital(Sim.ObservationNation, nation.Id) is null;
            if (!Spectating && Sim.HasDiplomacy && nation.Id != 0)
                Ui.Button(column, "Embassy", () => ShowEmbassy(nation.Id));
        }
        search.TextChanged += query =>
        {
            foreach (var entry in cards)
                entry.Card.Visible = entry.Search.Contains(query.Trim(), StringComparison.OrdinalIgnoreCase);
        };
    }

    internal void ToggleMenu()
    {
        if (!_playing) return;
        if (_overlay is not null)
        {
            CloseOverlay();
            return;
        }
        ShowPause();
    }

    private void ShowPause(string? status = null)
    {
        if (_overlay is null) _pausedThumbnail = SaveThumbnail();
        CloseOverlay();
        StopMarquee();
        ResetInfrastructure();
        _overlay = Ui.Layer(_canvas);
        AddScrim(_overlay, new Color("#040e12be"));
        var card = Ui.Card(_overlay, .5f, .5f, .5f, .5f, -350, -232, 350, 232);
        card.Ornate = true;
        card.AddThemeStyleboxOverride("panel",Ui.Frame(new("#0c1b20fe"),Ui.Edge,22,20));
        var body = Ui.Column(card, 14);
        var identity = Ui.Row(body, 14);
        NationFlags.Add(identity, new Vector2(70, 45), _view.Nations.Flag(0));
        var realm = Ui.Column(identity, 1);
        realm.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        Ui.Text(realm, "Campaign paused", 28, Ui.Gold, true);
        var name = Ui.Text(realm, $"{Sim.State.Nations[0].Name}  ·  {Sim.Date}  ·  Seed {Sim.State.Seed}", 14, Ui.Muted);
        Ui.Trim(name);
        name.MouseFilter = Control.MouseFilterEnum.Pass;
        name.TooltipText = name.Text;
        var resume = MenuButton(identity, "Resume", CloseOverlay, primary: true);
        resume.CustomMinimumSize = new(138,43);
        resume.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        resume.GrabFocus();

        var columns = Ui.Row(body, 14);
        VBoxContainer Section(string caption, string symbol)
        {
            var inset = Ui.Inset(columns,new("#13272c"),12,12);
            inset.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            var stack = Ui.Column(inset, 8);
            var heading = Ui.Row(stack,8);
            Heraldry.Mark(heading,symbol,20);
            Ui.Caption(heading,caption);
            return stack;
        }
        var saves = Section("CAMPAIGN","book");
        MenuButton(saves, "Save as", () => ShowSaveName());
        var quick = MenuButton(saves, $"Quicksave [{Shortcut(WorldAction.Save)}]", QuickSave);
        MenuButton(saves, "Load campaign", () => ShowCampaignLibrary());
        MenuButton(saves, "Autosave settings", ShowAutosaveOptions);
        Ui.Caption(saves,"NATIONAL ACCOUNTS");
        var finances = Ui.Row(saves);
        if (Sim.HasMonetaryEconomy)
            MenuButton(finances, "Economy", () => ShowEconomy()).SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        else
            MenuButton(finances, "Households", () => ShowHouseholds(Math.Max(0, Sim.ObservationNation), () => ShowPause()))
                .SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        MenuButton(finances, "Treasury", () => ShowEconomy(ledger: true)).SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        var settings = Section("PREFERENCES","compass");
        MenuButton(settings, "Keyboard shortcuts", ShowSpeedKeys);
        MenuButton(settings, "Command & Control", () => CommandSettings());
        var display = Ui.Row(settings, 6);
        MenuButton(display, "Display", ShowDisplaySettings).SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        MenuButton(display, "Visual settings", VisualSettings).SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        var controls = Ui.Row(settings,6);
        MenuButton(controls, "Performance", ShowPerformance).SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        if (Sim.State.World.Seasons) MenuButton(controls, "Weather", () => ShowWeather()).SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        var sound = Ui.Row(settings,6);
        MenuButton(sound, "Sound mix", ShowSoundMix).SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        MusicButton(sound).SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        MenuButton(settings, _soundMuted ? "Unmute sound effects" : "Mute sound effects", () =>
        {
            _soundMuted = !_soundMuted;
            _audio?.SetMuted(_soundMuted);
            ShowPause();
        });
        var footer = Ui.Row(body, 13);
        MenuButton(footer, "Main menu", () =>
        {
            Mount(Simulation.New(_rules, DefaultSeed), false);
            ShowFront();
        });
        string Hint() => status ?? $"{Shortcut(WorldAction.Pause)} pauses time while leaving the map interactive.";
        var reminder = NationText.Paragraph(footer, Hint(), 14, status == null ? Ui.Muted : Ui.Gold);
        reminder.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        reminder.VerticalAlignment = VerticalAlignment.Center;
        reminder.HorizontalAlignment = HorizontalAlignment.Right;
        _refreshMenuKeys = () =>
        {
            quick.Text = $"Quicksave [{Shortcut(WorldAction.Save)}]";
            reminder.Text = Hint();
        };
    }

    private Button MusicButton(Node parent)
    {
        var music = _music!;
        static string Caption(GameMusic player) => player.Muted ? "Unmute music" : "Mute music";
        Button? button = null;
        button = MenuButton(parent, Caption(music), () =>
        {
            music.Toggle();
            button!.Text = Caption(music);
        });
        return button;
    }

    private static void AddScrim(Control parent, Color color)
    {
        var scrim = new ColorRect { Color = color, MouseFilter = Control.MouseFilterEnum.Stop };
        parent.AddChild(scrim);
        scrim.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
    }

    private void CloseOverlay()
    {
        StopShortcutCapture();
        _refreshMenuKeys = null;
        if (_testingMix)
        {
            _testingMix = false;
            Listen(_mix);
        }
        if (_preview is { } previous)
        {
            _preview = null;
            ApplyPerformance(previous.Options, previous.Political);
        }
        CancelWorldGestures();
        if (_overlay is null) return;
        _refreshBulletins=true;
        _canvas.RemoveChild(_overlay);
        _overlay.QueueFree();
        _overlay = null;
        _designer = null;
    }

    private async void Smoke()
    {
        string imagePath = ProjectSettings.GlobalizePath($"user://flag-smoke-{Guid.NewGuid():N}.png");
        string campaignPath = ProjectSettings.GlobalizePath($"user://campaign-smoke-{Guid.NewGuid():N}.json");
        try
        {
            if (OS.GetCmdlineUserArgs().Contains("--uniform-check"))
            {
                VerifyMilitaryDress();
                await DrainTestAudio();
                GetTree().Quit();
                return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--storage-check"))
            {
                VerifyStorage();
                await DrainTestAudio();
                GetTree().Quit();
                return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--sound-check"))
            {
                Mount(Simulation.New(_rules, DefaultSeed), true);
                ShowPause();
                VerifySoundMix();
                await DrainTestAudio();
                GetTree().Quit();
                return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--scenery-check"))
            {
                await VerifyScenery();
                if (OS.GetCmdlineUserArgs().Contains("--architecture-check")) VerifyArchitectureMeshes();
                await DrainTestAudio();
                GetTree().Quit();
                return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--forestry-check"))
            {
                await CheckTreeFarms();
                await DrainTestAudio();
                GetTree().Quit();
                return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--rally-check"))
            {
                await CheckRallyControls();
                await DrainTestAudio();
                GetTree().Quit();
                return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--setup-check"))
            {
                await CheckCampaignSetup();
                await DrainTestAudio();
                GetTree().Quit();
                return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--construction-check"))
            {
                await CheckConstructionControls();
                await DrainTestAudio();
                GetTree().Quit();
                return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--auto-work-check"))
            {
                VerifyUpgradeCrews();
                VerifySelectedUpgrades();
                await DrainTestAudio();
                GetTree().Quit();
                return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--workplace-check"))
            {
                VerifyIndoorShifts();
                await DrainTestAudio();
                GetTree().Quit();
                return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--input-only"))
            {
                VerifyResponsiveInput();
                await DrainTestAudio();
                GetTree().Quit();
                return;
            }
            if (_music is not { Playing: true, Muted: false })
                throw new InvalidOperationException("The soundtrack did not start at the title screen.");
            if (DisplayServer.GetName() != "headless")
                await VerifyMixer("The soundtrack did not reach the Windows audio mixer.", 80);
            Press(_overlay!, "Mute music");
            if (!_music.Muted) throw new InvalidOperationException("The music mute control did not respond.");
            Press(_overlay!, "Unmute music");
            if (_music.Muted) throw new InvalidOperationException("The soundtrack did not resume.");
            Press(_overlay!, "Mute music");
            Press(_overlay!, "Display");
            Press(_overlay!, "Back");
            Press(_overlay!, "New campaign");
            Press(_overlay!, "Restore slot defaults");
            var presets = (OptionButton)_overlay!.FindChild("NationPresetPicker", true, false);
            var mapSize = (OptionButton)_overlay.FindChild("MapSizePicker", true, false);
            if (mapSize.ItemCount != 8 || !mapSize.Text.Contains("600 m") || !mapSize.GetItemText(5).Contains("380 m"))
                throw new InvalidOperationException("Expanded or original map sizes missing from campaign setup.");
            await VerifyPresetPicker(presets);
            await VerifySeatDesigner();
            VerifyExaminationDesk();
            Press(_overlay!, "Restore slot defaults");
            var name = _overlay!.FindChildren("*", "LineEdit", true, false).OfType<LineEdit>()
                .Single(entry => entry.PlaceholderText == "Nation name");
            name.Text = "Lantern Privateers";
            name.EmitSignal(LineEdit.SignalName.TextChanged, name.Text);
            var government = (OptionButton)_overlay.FindChild("GovernmentPicker", true, false);
            var group = (OptionButton)_overlay.FindChild("GovernmentGroupPicker", true, false);
            if (government.ItemCount != _rules.Nations.Governments.Count || government.GetItemIndex((int)Government.Theocracy) < 0)
                throw new InvalidOperationException("The government selector did not show the full roster.");
            await VerifyGovernmentPopup(government);
            VerifyGovernmentPicker();
            ChooseOption(group, Enumerable.Range(0, group.ItemCount).Single(i => group.GetItemText(i) == "Business"));
            if (government.GetItemIndex((int)Government.Restaurant) < 0 || government.GetItemIndex((int)Government.FootballClub) >= 0)
                throw new InvalidOperationException("The government category did not filter the selector.");
            var catalogueSearch = (LineEdit)_overlay.FindChild("GovernmentSearch", true, false);
            catalogueSearch.Text = "Car Brand";
            catalogueSearch.EmitSignal(LineEdit.SignalName.TextChanged, catalogueSearch.Text);
            await VerifyGovernmentPopup(government, Government.CarBrand);
            Press(_overlay, "Assembly Lines");
            catalogueSearch.Text = "";
            catalogueSearch.EmitSignal(LineEdit.SignalName.TextChanged, "");
            ChooseOption(group, Enumerable.Range(0, group.ItemCount).Single(i => group.GetItemText(i) == "Frontier"));
            ChooseOption(government, government.GetItemIndex((int)Government.PirateRepublic));
            Press(_overlay, "Boarding Drills");
            Press(_overlay, "Articles of Share");
            Press(_overlay, "Architecture · ", exact: false);
            var architecture = (ConfirmationDialog)_overlay.FindChild("ArchitectureDialog", true, false);
            var theme = (OptionButton)architecture.FindChild("ArchitecturePicker", true, false);
            VerifyStylePicker(architecture, theme);
            architecture.EmitSignal(ConfirmationDialog.SignalName.Confirmed);

            var sourceFlag = Image.CreateEmpty(620, 380, false, Image.Format.Rgba8);
            sourceFlag.Fill(new Color("#1c5289"));
            sourceFlag.FillRect(new Rect2I(0, 0, 162, 380), new Color("#e6db83"));
            if (sourceFlag.SavePng(imagePath) != Error.Ok)
                throw new InvalidOperationException("Could not create the smoke test flag.");
            var fileDialog = _overlay.FindChildren("*", "FileDialog", true, false).OfType<FileDialog>().Single();
            fileDialog.EmitSignal(FileDialog.SignalName.FileSelected, imagePath);
            Press(_overlay, "Save as preset");
            File.Delete(imagePath);
            Press(_overlay, "Back");
            Press(_overlay!, "New campaign");
            presets = (OptionButton)_overlay!.FindChild("NationPresetPicker", true, false);
            if (presets.ItemCount != 104)
                throw new InvalidOperationException("Personal library did not retain the 103 built-in nations and one saved nation.");
            var mine = (Button)_overlay.FindChild("PersonalPresets", true, false);
            mine.ButtonPressed = true;
            if (presets.ItemCount != 1 || presets.GetItemText(0) != "Lantern Privateers" ||
                presets.GetItemIcon(0)?.GetWidth() != 32)
                throw new InvalidOperationException("Personal preset filter or imported flag preview failed.");
            Press(_overlay!, "Use");
            _designer!.Seed.Text = "42";
            // This is the published Timeless script. Choose that campaign through the live picker.
            Press(_overlay!,"Progression");
            var progressionDialog=_overlay!.FindChildren("*","ConfirmationDialog",true,false).OfType<ConfirmationDialog>().Single(w=>w.Visible);
            var modePicker=progressionDialog.FindChildren("*","OptionButton",true,false).OfType<OptionButton>().First();
            if(modePicker.Selected!=0)throw new InvalidOperationException("Fresh campaigns must default to Ages.");
            modePicker.Select(1);modePicker.EmitSignal(OptionButton.SignalName.ItemSelected,1);
            progressionDialog.Hide();
            progressionDialog.EmitSignal(AcceptDialog.SignalName.Confirmed);
            Press(_overlay!, "Start campaign");
            if(Sim.HasAges)throw new InvalidOperationException("Timeless was not applied.");
            if (!Sim.State.World.ExpandedMap || Sim.Terrain.Half != 300)
                throw new InvalidOperationException("The designer failed to start an expanded Standard map.");
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (Sim.State.Seed != 42 || Camera.PickGround(GetViewport().GetVisibleRect().Size / 2) is null)
                throw new InvalidOperationException("Campaign or camera initialization failed.");
            var profile = Sim.State.Nations[0].Profile!;
            if (profile.Name != "Lantern Privateers" || profile.Government != Government.PirateRepublic || !Sim.Policy(0).SignaturePair ||
                profile.Architecture != ArchitectureTheme.GardenCity ||
                Sim.State.Buildings.Values.First(b => b.Nation == 0).Architecture != ArchitectureTheme.GardenCity ||
                !profile.Traits.SequenceEqual([NationTrait.BoardingDrills, NationTrait.ArticlesOfShare]) || profile.FlagPng is null ||
                _view.Nations.Flag(0).GetWidth() != 480 || Sim.State.Nations[0].Leader is null)
                throw new InvalidOperationException("The saved custom nation or its imported flag did not load.");

            if (OS.GetCmdlineUserArgs().Contains("--architecture-check")) VerifyArchitectureMeshes();
            _view.CheckConstructionStages();
            Press(_hud!.Root, "Nations");
            Press(_overlay!, "Return to campaign");
            Point capital = Sim.State.Nations[0].Capital;
            if (Sim.Population(0) != 5 || Sim.Beds(0) != 10)
                throw new InvalidOperationException("The opening workforce or town hall capacity was incorrect.");

            Press(_hud.Root, "House");
            if (Placement != BuildingKind.House) throw new InvalidOperationException("The Civic tab did not select a house.");
            Press(_hud.Root, "Economy");
            if (Placement is not null || _hud.Root.FindChildren("*", "Button", true, false).OfType<Button>()
                    .Any(button => button.Text == "House" && button.IsVisibleInTree()))
                throw new InvalidOperationException("The construction tabs did not hide the previous category and clear placement.");
            Press(_hud.Root, "Lumber Camp");
            Press(_hud.Root, "Defence");
            Press(_hud.Root, "Barracks");
            Press(_hud.Root, "Industry");
            var kiln = _hud.Root.FindChildren("*", "Button", true, false).OfType<Button>()
                .Single(button => button.Text == "Charcoal Kiln");
            if (!kiln.IsVisibleInTree() || !kiln.Disabled || Placement is not null)
                throw new InvalidOperationException("The Industry tab did not show its research requirement.");
            Press(_hud.Root, "Civic");
            Press(_hud!.Root, "Housing area");
            var areaStart = Camera.UnprojectPosition(_view.Land.Ground(capital + new Point(-24, -10)));
            var areaEnd = Camera.UnprojectPosition(_view.Land.Ground(capital + new Point(-10, 1)));
            MouseButtonInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Position = areaStart, Pressed = true });
            MouseButtonInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Position = areaEnd });
            if (Sim.State.Nations[0].HousingArea is null)
                throw new InvalidOperationException("The housing designation control did not create an area.");
            Press(_overlay!, "Keep manual control");
            if (Sim.State.Nations[0].ConstructionAutomation ||
                ValidBindings(new SpeedSettings(false, Key.Minus, Key.Equal, Housing: Key.F3)))
                throw new InvalidOperationException("Manual housing or duplicate shortcut validation failed.");
            Press(_hud.Root, "Overview");
            Press(_overlay!, "Automation");
            Press(_overlay!, "Overview");
            Press(_overlay!, "Return to campaign");
            ShowPerformance();
            Press(_overlay!, "Reset defaults");
            var initialGraphics = _performance;
            PreviewPerformance(PerformancePresets[0] with { InterfaceScale = 110 });
            if (_performance.Shadows || _performance.InterfaceScale != 110) throw new InvalidOperationException("Preview failed.");
            Press(_overlay!, "Revert");
            if (_performance != initialGraphics || _preview is not null) throw new InvalidOperationException("Rollback failed.");
            Press(_overlay!, "Back");
            CloseOverlay();
            Press(_hud.Root, "Food");
            Press(_hud!.Root, "Farm");
            var farm = Sim.State.Nations[0].Capital + new Point(12, 1);
            MouseButtonInput(new InputEventMouseButton
            {
                ButtonIndex = MouseButton.Left, Pressed = true, Position = Camera.UnprojectPosition(_view.Land.Ground(farm))
            });
            if (!Sim.State.Buildings.TryGetValue(Site, out var pending) || pending.Kind != BuildingKind.Farm || pending.Complete)
                throw new InvalidOperationException("The placement control did not queue a farm.");
            Press(_hud.Root, "Queue (1)");
            Press(_hud.Root, $"Farm #{pending.Id} ", exact: false);
            Press(_hud.Root, "Close");
            for (int i = 0; i < 40; i++) Sim.Advance();
            if (pending.Progress != 0 || Sim.Workers(pending.Id) != 0 || Sim.State.Nations[0].ConstructionAutomation)
                throw new InvalidOperationException("Player construction did not stay unstaffed.");
            VerifyAutoWork(pending);
            var worker = Sim.State.Citizens.Values.First(c => Sim.CanOrder(c, 0));
            Soldiers.Add(worker.Id);
            AttackArmed = true;
            PruneMilitarySelection();
            if (Soldiers.Contains(worker.Id) || AttackArmed)
                throw new InvalidOperationException("A former soldier remained in the military selection.");
            Workers.Add(worker.Id);
            HandleRtsShortcut(new InputEventKey { PhysicalKeycode = Key.Key3, CtrlPressed = true });
            Workers.Clear();
            HandleRtsShortcut(new InputEventKey { PhysicalKeycode = Key.Key3 });
            HandleRtsShortcut(new InputEventKey { PhysicalKeycode = Key.Key3 });
            if (!Workers.Contains(worker.Id) || Camera.FocusTarget.DistanceTo(worker.Position) > .01f)
                throw new InvalidOperationException("Control group recall or double-tap focus failed.");
            HandleRtsShortcut(new InputEventKey { PhysicalKeycode = Key.Equal });
            if (Speed != 2) throw new InvalidOperationException("The speed shortcut did not work independently of group keys.");
            Point forest = Sim.Terrain.Deposits[0].Position;
            MouseButtonInput(new InputEventMouseButton
            {
                ButtonIndex = MouseButton.Right, Pressed = true, Position = Camera.UnprojectPosition(_view.Land.Ground(forest))
            });
            if (worker.WorkOrder != WorkerOrder.Gather || worker.GatherTarget?.Resource != Sovereign.Core.Resource.Wood)
                throw new InvalidOperationException("Worker right-click did not target the forest.");
            MouseButtonInput(new InputEventMouseButton
            {
                ButtonIndex = MouseButton.Right, Pressed = true, Position = Camera.UnprojectPosition(_view.Land.Ground(pending.Position))
            });
            if (worker.WorkOrder != WorkerOrder.Build || worker.Workplace != pending.Id)
                throw new InvalidOperationException("Worker right-click did not assign construction.");
            Press(_hud.Root, "Transport");
            Press(_hud.Root, "Road");
            Point roadStart = Sim.State.Nations[0].Capital + new Point(-12, 2);
            MouseButtonInput(new InputEventMouseButton
            {
                ButtonIndex = MouseButton.Left, Pressed = true, Position = Camera.UnprojectPosition(_view.Land.Ground(roadStart))
            });
            var roadEnd = roadStart + new Point(-Simulation.RoadSpacing * 3.3f, 0);
            var roadCursor = Camera.UnprojectPosition(_view.Land.Ground(roadEnd));
            MouseMotion(new InputEventMouseMotion { Position = roadCursor });
            MouseButtonInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Position = roadCursor });
            var roadPlan = Sim.State.Buildings.Values.First(site => site.Kind == BuildingKind.Road && site.Nation == 0);
            if (Sim.RoadRoute(roadPlan).Count() != 4 || Sim.RoadRoute(roadPlan).Any(site => site.Progress > 0))
                throw new InvalidOperationException("Dragging a road did not queue one connected, unstaffed plan.");
            var hall = Sim.State.Buildings.Values.First(site => site.Kind == BuildingKind.TownHall && site.Nation == 0);
            Vector2 doorway = Camera.UnprojectPosition(_view.Land.Ground(Sim.BuildingEntrance(hall)));
            MouseButtonInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Position = doorway, Pressed = true });
            MouseButtonInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Position = doorway });
            if (!Sim.EntranceLinks().Any(link => link.Building.Id == hall.Id))
                throw new InvalidOperationException("Clicking the town hall doorway did not plan an entrance link.");
            Press(_hud.Root, "Road");
            var paver = Sim.State.Citizens.Values.First(c => c.Id != worker.Id && Sim.CanOrder(c, 0));
            Workers.Clear();
            Workers.Add(paver.Id);
            MouseButtonInput(new InputEventMouseButton
            {
                ButtonIndex = MouseButton.Right, Pressed = true, Position = Camera.UnprojectPosition(_view.Land.Ground(roadPlan.Position))
            });
            if (paver.WorkOrder != WorkerOrder.Build || paver.Workplace != roadPlan.Id)
                throw new InvalidOperationException("A single right-click did not assign the road crew.");
            Press(_hud.Root, "4×");
            Press(_hud.Root, "Political");
            Press(_hud.Root, "Menu");
            if (_overlay is null || !Political || Speed != 4)
                throw new InvalidOperationException("Campaign interface did not update.");
            VerifySoundMix();
            Press(_overlay!, "Mute sound effects");
            if (_audio!.Acknowledge() || _audio.CitizenReply(worker.Id, Reply.Move))
                throw new InvalidOperationException("Muted sound played.");
            Press(_overlay!, "Unmute sound effects");
            Press(_overlay!, "Resume");
            if (!_audio.Select() || !_audio.CitizenReply(worker.Id, Reply.Gather) ||
                !_audio.SoldierReply(UnitKind.Infantry, MilitaryReply.Attack))
                throw new InvalidOperationException("Selection sound did not start.");
            if (!_audio.Play(GameCue.Wood, Sim.State.Nations[0].Capital, 0) ||
                !_audio.Play(GameCue.Infantry, Sim.State.Nations[0].Capital, 0) ||
                !_audio.Play(GameCue.Archer, Sim.State.Nations[0].Capital, 0))
                throw new InvalidOperationException("Worker or military sound playback did not start.");
            if (DisplayServer.GetName() != "headless")
            {
                await VerifyMixer("The sound effects did not reach the Windows audio mixer.");
                GD.Print("Windows audio mixer verified soundtrack and gameplay cues.");
            }
            for (int i = 0; i < 200; i++) Sim.Advance();
            if (pending.Progress <= 0)
                throw new InvalidOperationException($"The manual builder did not work at the site. {worker.Position} to {worker.Destination}. {worker.Activity} waypoint {worker.Waypoint}/{worker.Path.Count}. Wait {worker.TrafficWait} failed {worker.RouteFailures}. Path {string.Join(", ", worker.Path)}");
            if (!roadPlan.Complete || Sim.RoadRoute(roadPlan).Count(road => road.Complete) < 2)
                throw new InvalidOperationException("The road crew did not continue past the first segment.");
            LocalJson.Write(campaignPath, Sim.Save());
            var loaded = Simulation.Load(_rules, File.ReadAllText(campaignPath));
            if (loaded.Tick != Sim.Tick || loaded.State.Buildings.Count != Sim.State.Buildings.Count ||
                loaded.State.Nations[0].Profile!.Architecture != ArchitectureTheme.GardenCity ||
                loaded.State.Buildings.Values.First(b => b.Nation == 0).Architecture != ArchitectureTheme.GardenCity ||
                !loaded.State.Nations[0].Profile!.FlagPng!.SequenceEqual(profile.FlagPng) ||
                loaded.State.Citizens[worker.Id].WorkOrder != WorkerOrder.Build ||
                !loaded.GroupMembers(0, 3).SequenceEqual([worker.Id]))
                throw new InvalidOperationException("Campaign save did not restore.");
            await VerifyBulletins();
            Mount(loaded, true);
            ShowChronicle();
            Press(_overlay!, "Historical atlas");
            Press(_overlay!, "Return to live map");
            string beforeSeat = Sim.Save();
            Key governmentKey = _commands[WorldAction.Government];
            if (BoundAction(governmentKey) != WorldAction.Government)
                throw new InvalidOperationException("The Government shortcut conflicts with another control.");
            _UnhandledInput(new InputEventKey { PhysicalKeycode = governmentKey, Pressed = true });
            foreach (int tab in new[] { 1, 4, 5, 7, 8, 9, 10, 11, 12, 13, 14, 15 })
                Press(_overlay!, SeatSections[tab]);
            Press(_overlay!, "Close");
            if (Sim.Save() != beforeSeat) throw new InvalidOperationException("Government navigation changed the campaign.");
            GD.Print("Verified institutional decisions, legislation, political history and government navigation.");
            ShowCouncil();
            Press(_overlay!, "Education funding", false);
            Press(_overlay!, "Propose for", false);
            if (Sim.State.Motions.Values.LastOrDefault(m => m.Nation == 0 && m.Policy == CivicPolicy.Education)?.Opening is null)
                throw new InvalidOperationException("The council did not retain the opening vote.");
            Press(_overlay!, "Return to campaign");
            ShowResearch();
            Press(_overlay!, "Return to campaign");
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (DisplayServer.GetName() != "headless") await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            ShowPause();
            string beforeBooks = Sim.Save();
            Press(_overlay!, "Treasury");
            var accountLabels = _overlay!.FindChildren("*", "Label", true, false).OfType<Label>().ToArray();
            if (!accountLabels.Any(label => label.Text.Contains("gold on hand")) ||
                _overlay.FindChildren("*", "Button", true, false).OfType<Button>().Any(b => b.Text == "Issue currency"))
                throw new InvalidOperationException("The treasury statement was missing or accepted a monetary order.");
            Press(_overlay!, "Back");
            if (Sim.HasMonetaryEconomy) Press(_overlay!, "Economy");
            Press(_overlay!, "Households");
            Press(_overlay!, "Details");
            Press(_overlay!, "All households");
            Press(_overlay!, "Back");
            if (Sim.HasMonetaryEconomy) Press(_overlay!, "Back");
            if (beforeBooks != Sim.Save()) throw new InvalidOperationException("Reading a household statement changed the campaign.");
            Press(_overlay!, "Save as");
            var saveName = _overlay!.FindChildren("*", "LineEdit", true, false).OfType<LineEdit>().Single();
            saveName.Text = "Smoke test save";
            Press(_overlay!, "Save");
            var slot = _campaignSaves.List(_rules).Single().Slot;
            if (slot is not { Name: "Smoke test save" } || DisplayServer.GetName() != "headless" && slot.Thumbnail is not { Length: > 0 })
                throw new InvalidOperationException("The save library did not preserve the named campaign or its thumbnail.");
            Press(_overlay!, "Rename");
            _overlay!.FindChildren("*", "LineEdit", true, false).OfType<LineEdit>().Single().Text = "Renamed smoke test save";
            Press(_overlay!, "Save");
            if (_campaignSaves.List(_rules).Single().Slot?.Name != "Renamed smoke test save")
                throw new InvalidOperationException("The save library did not retain the new name.");
            Press(_overlay!, "Load");
            if (Sim.Tick != loaded.Tick) throw new InvalidOperationException("The named save did not restore the saved tick.");
            ShowCampaignLibrary();
            Press(_overlay!, "Delete");
            Press(_overlay!, "Delete save");
            if (_campaignSaves.List(_rules).Count != 0) throw new InvalidOperationException("The deleted save is still present.");
            CloseOverlay();
            VerifySaveRecovery();
            ShowIndustry();
            Press(_overlay!, "Return to campaign");
            VerifyWorkerAnimation();
            VerifyMilitaryDress();
            VerifyCombat();
            await VerifyRailInput();
            var backlog = Simulation.New(_rules, DefaultSeed);
            Guid campaign = Guid.NewGuid();
            CampaignSaves.CapturedSave Pending(int index) => _campaignSaves.Capture(backlog, campaign,
                "Switch check", SaveSlotKind.Automatic, index, null);
            QueueAutosave(Pending(0));
            PumpAutosaves();
            backlog.Advance();
            var stale = Pending(0);
            QueueAutosave(stale);
            QueueAutosave(Pending(1));
            var manual = _campaignSaves.Write(backlog, campaign, "Keep me", SaveSlotKind.Manual);
            backlog.Advance();
            var latest = Pending(0);
            QueueAutosave(latest);
            QueueAutosave(stale);
            if (_pendingAutosaves.Count != 2) throw new InvalidOperationException("Rotation coalescing failed.");
            Mount(Simulation.New(_rules, DefaultSeed, world: WorldSettings.Standard with
                { Reconnaissance = true, Spectator = true }), true);
            var checks = _campaignSaves.List(_rules).Where(s => s.Slot?.Campaign == campaign).ToArray();
            if (_pendingAutosaves.Count > 0 || _autosaveWrite is not null || checks.Length != 3 ||
                _campaignSaves.Load(_rules, latest.Slot.Id).World.Save() != backlog.Save() ||
                _campaignSaves.Load(_rules, manual.Id).World.Tick != stale.Tick)
                throw new InvalidOperationException("Campaign switch failed to flush the latest captures.");
            foreach (var check in checks) _campaignSaves.Delete(check.Id);
            PumpAutosaves(drain: true);
            if (_campaignSaves.List(_rules).Any(s => s.Slot?.Campaign == campaign))
                throw new InvalidOperationException("Deleted autosave reappeared.");
            GD.Print("Save backlog verified coalescing, manual save, campaign switch and deletion.");
            if (!Spectating || !Sim.State.Nations.All(n => n.Computer) || Sim.ObservationNation != -1)
                throw new InvalidOperationException("All-AI setup did not activate unrestricted observation.");
            Press(_hud!.Root, "10×");
            if (Speed != 10) throw new InvalidOperationException("Spectator speed button did not activate.");
            Press(_hud.Root, "Observe");
            string spectatorSave = Sim.Save();
            Press(_overlay!, "Statistics");
            var charts = _overlay!.FindChildren("*", "OptionButton", true, false).OfType<OptionButton>().ToArray();
            void ChangeFilter(OptionButton field, int option)
            {
                field.Select(option);
                field.EmitSignal(OptionButton.SignalName.ItemSelected, option);
            }
            ChangeFilter(charts[1], 1);
            ChangeFilter(charts[2], 2);
            ChangeFilter(charts[3], 1);
            ChangeFilter(charts[0], charts[0].ItemCount - 1);
            var graph = _overlay.FindChildren("*", "Control", true, false).OfType<StatisticsPlot>().Single();
            if (graph.Series.Length != 2 || graph.Series.Any(s => s.Points.Length != 1 || s.Points[0].Y != 0))
                throw new InvalidOperationException("Government comparison did not restrict the series to two nations.");
            graph.OpenDay!(1);
            bool HasCensus() => _overlay!.FindChildren("*", "Label", true, false).OfType<Label>()
                .Any(label => label.Text.Contains("people worldwide") && label.Text.Contains("on settlement rolls"));
            if (!HasCensus()) throw new InvalidOperationException("The unrestricted atlas needs both populations.");
            Press(_overlay!, "Return to live map");
            Sim.SetObservationNation(0);
            ShowAtlas();
            if (HasCensus()) throw new InvalidOperationException("The restricted atlas disclosed the world census.");
            Press(_overlay!, "Return to live map");
            Sim.SetObservationNation(-1);
            Press(_hud.Root, "Observe");
            GD.Print("Statistics verified a two-nation comparison and historical map jump.");
            var perspective = _overlay!.FindChildren("*", "OptionButton", true, false).OfType<OptionButton>().Single();
            perspective.EmitSignal(OptionButton.SignalName.ItemSelected, 2);
            if (Sim.ObservationNation != 1 || Sim.Save() != spectatorSave)
                throw new InvalidOperationException("The chosen perspective changed campaign state.");
            Press(_overlay!, "Statistics");
            foreach (string extension in new[] { "csv", "json" })
            {
                string report = Path.ChangeExtension(imagePath, extension);
                try
                {
                    Press(_overlay!, $"Export {extension.ToUpperInvariant()}");
                    var export = _overlay!.FindChildren("*", "FileDialog", true, false).OfType<FileDialog>().Last();
                    export.EmitSignal(FileDialog.SignalName.FileSelected, report);
                    string exported = File.ReadAllText(report);
                    if (extension == "csv" && (!exported.Contains("1,1,5,") || !exported.Contains("combat_deaths,government_changes") ||
                            exported.Split('\n').Length != 2) ||
                        extension == "json" && (!exported.Contains("\"Population\": 5") || !exported.Contains("\"GovernmentChanges\"") ||
                            exported.Contains("\"Nation\": 0")))
                        throw new InvalidOperationException($"Spectator statistics {extension} export did not contain the selected perspective.");
                }
                finally { File.Delete(report); }
            }
            Press(_overlay!, "Historical atlas");
            Press(_overlay!, "Bookmark date");
            Press(_overlay!, "Return to live map");
            ShowAtlas();
            Press(_overlay!, "Remove bookmark");
            if (_campaignSaves.ReadBookmarks(_campaignId, out _).Count != 0)
                throw new InvalidOperationException("Removing the last atlas bookmark did not persist.");
            string bookmarks = Path.Combine(_testSaves!.Folder, $"{_campaignId:N}.bookmarks.json");
            File.Delete(bookmarks);
            File.Delete(bookmarks + ".bak");
            Press(_overlay!, "Return to live map");
            SetSpeed(0);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (DisplayServer.GetName() != "headless") await VerifyDisplayModes();
            VerifyLivingDiplomacy();
            StageMediation(true);
            if (_overlay!.FindChildren("*", "Button", true, false).OfType<Button>().Any(b => b.Text == "Offer peace"))
                throw new InvalidOperationException("The mediator was given authority to sign peace.");
            StageMediation(false);
            Press(_overlay!, "Offer peace");
            if (!Sim.MayFight(0, 2) || Sim.State.DiplomaticOffers.Values.Single() is not
                { Kind: TreatyKind.WhitePeace, Proposer: 0, Receiver: 2 })
                throw new InvalidOperationException("Mediation did not open bilateral talks.");
            GD.Print("Mediation verified conflict selection, neutral sponsor, invited non-member and separate ratification.");
            await VerifyCheckpointImport();
            VerifyResponsiveInput();
            await VerifyDemolitionInput();
            GD.Print("Godot smoke passed: government filtering, exclusive traits, preset reuse, construction, workers, road snaps, control groups, audio, spectator speed, perspective and historical panels.");
            await DrainTestAudio();
            GetTree().Quit();
        }
        catch (Exception ex)
        {
            GD.PushError(ex.ToString());
            GetTree().Quit(1);
        }
        finally
        {
            File.Delete(imagePath);
            File.Delete(campaignPath);
            File.Delete(_presetPath);
            File.Delete(CampaignSetup.FileFor(_presetPath));
            if (_shortcutFile != SpeedSettingsFile) File.Delete(ProjectSettings.GlobalizePath(_shortcutFile));
        }
    }

    private void StageMediation(bool sponsor)
    {
        Mount(Simulation.New(_rules, 42, world: WorldSettings.Standard with { Diplomacy = true }), true);
        SetSpeed(0);
        foreach (var country in Sim.State.Nations) country.Computer = false;
        int neutral = sponsor ? 0 : 1;
        int target = sponsor ? 1 : 0;
        var group = Sim.FoundOrganisation(neutral, OrganisationKind.InternationalCongress)!;
        if (Sim.DeclareWar(target, 2, "Frontier dispute") is not null)
            throw new InvalidOperationException("Mediation needs an active dispute.");
        if (sponsor)
        {
            ShowOrganisations();
            Press(_overlay!, "Propose");
            var picker = _overlay!.FindChildren("*", "OptionButton", true, false).OfType<OptionButton>().First();
            ChooseOption(picker, picker.GetItemIndex((int)OrganisationProposal.Mediate));
            Press(_overlay!, "Submit for the next session");
        }
        else Sim.SubmitOrganisationMotion(neutral, group.Id, OrganisationProposal.Mediate, target);
        int session = group.NextSession;
        while (Sim.Day < session) Sim.Advance();
        if (!Sim.OpenMediation(group, group.Motions.Values.Single()))
            throw new InvalidOperationException("Mediation did not reach the invited government.");
        ShowOrganisations();
    }

    private void VerifyLivingDiplomacy()
    {
        var forecast = Simulation.New(_rules, 42, world: WorldSettings.Standard with { Reconnaissance = true, Diplomacy = true });
        foreach (var country in forecast.State.Nations) country.Intel.Nations.UnionWith([0, 1, 2]);
        var pledge = forecast.ProposeTreaty(1, 2, TreatyKind.DefensiveAlliance).Offer!;
        if (forecast.AnswerTreaty(2, pledge.Id, true) is not null)
            throw new InvalidOperationException("A defence pledge is required for the declaration preview.");
        forecast.State.Nations[0].Intel.Nations.Remove(2);
        Mount(forecast, true);
        bool ShowsAlly() => _overlay!.FindChildren("*", "Label", true, false).OfType<Label>()
            .Any(label => label.Text == Sim.State.Nations[2].Name);
        ConfirmWar(1);
        if (ShowsAlly()) throw new InvalidOperationException("The war preview disclosed an unknown country.");
        Sim.State.Nations[0].Intel.Nations.Add(2);
        ConfirmWar(1);
        if (!ShowsAlly()) throw new InvalidOperationException("The war preview missed a known ally.");
        Press(_overlay!, "Cancel");
        if (Sim.State.Wars.Count > 0) throw new InvalidOperationException("Cancelling the preview started a war.");
        GD.Print("Defence preview verified hidden partners, contact and cancellation.");
        Mount(Simulation.New(_rules, 42, world: WorldSettings.Standard with { LocalStores = true, Diplomacy = true }), true);
        ShowEmbassy(1);
        Press(_overlay!, "Offer agreement");
        var agreement = _overlay!.FindChildren("*", "OptionButton", true, false).OfType<OptionButton>().Single();
        ChooseOption(agreement, agreement.GetItemIndex((int)TreatyKind.FreightAccess));
        Press(_overlay!, "Send offer");
        var freight = Sim.State.DiplomaticOffers.Values.Single(offer => offer.Kind == TreatyKind.FreightAccess);
        if (Sim.AnswerTreaty(1, freight.Id, true) is not null || !Sim.CommercialPassage(1, 0) || Sim.MayUseGate(1, 0))
            throw new InvalidOperationException("The Embassy did not establish commercial passage independently of military access.");
        ShowOfferTerms(1, TreatyKind.IronSupply);
        ((SpinBox)_overlay!.FindChild("ImportTariff", true, false)).Value = 20;
        Press(_overlay!, "Send offer");
        var invoice = Sim.State.DiplomaticOffers.Values.Single(offer => offer.Kind == TreatyKind.IronSupply);
        if (invoice.TariffPercent != 20 || invoice.NetPrice != 3.2f || !Sim.WithdrawOffer(0, invoice.Id))
            throw new InvalidOperationException("The Embassy did not preserve customs terms.");
        var reciprocal = Sim.ProposeTreaty(1, 0, TreatyKind.FreightAccess).Offer;
        if (reciprocal is null) throw new InvalidOperationException("Missing reciprocal freight proposal.");
        ShowEmbassy(1);
        Press(_overlay!, "Counter");
        _overlay!.FindChildren("*", "SpinBox", true, false).OfType<SpinBox>().Single().Value = 12;
        Press(_overlay!, "Send counteroffer");
        var counter = Sim.State.DiplomaticOffers.Values.Single(t => t.CounterOf == reciprocal.Id);
        if (counter.Duration != 12 || counter.Awaiting != 1 || Sim.AnswerTreaty(1, counter.Id, true) is not null ||
            !Sim.CommercialPassage(0, 1) || Sim.MayUseGate(0, 1))
            throw new InvalidOperationException("The counteroffer must preserve the direction of commercial passage.");
        var grain = Sim.ProposeTreaty(1, 0, TreatyKind.GrainSupply, 14, 5, tariffPercent: 25).Offer!;
        ShowEmbassy(1);
        Press(_overlay!, "Counter");
        ((SpinBox)_overlay!.FindChild("ImportTariff", true, false)).Value = 20;
        Press(_overlay!, "Send counteroffer");
        var revised = Sim.State.DiplomaticOffers.Values.Single(o => o.CounterOf == grain.Id);
        if (revised.TariffPercent != 20 || revised.NetPrice != 4 || revised.Awaiting != 1 || !Sim.WithdrawOffer(0, revised.Id))
            throw new InvalidOperationException("An import tariff counteroffer changed the direction of payment.");
        ShowEmbassy(1);
        Press(_overlay!, "Send emergency grain to ", exact: false);
        if (!Sim.State.Treaties.Values.Any(treaty => treaty.Kind == TreatyKind.GrainRelief && treaty.ReliefSettlement.HasValue))
            throw new InvalidOperationException("The Embassy did not pledge a shipment to the named settlement.");
        if (Sim.DeclareWar(0, 1, "Peace interface exercise") is not null)
            throw new InvalidOperationException("The peace interface needs a wartime campaign.");
        ShowEmbassy(1);
        Press(_overlay!, "Offer peace");
        var town = _overlay!.FindChildren("*", "OptionButton", true, false).OfType<OptionButton>().Single(picker => picker.ItemCount > 1);
        int capital = Sim.State.Settlements.Values.Single(settlement => settlement.Capital && settlement.Nation == 0).Id;
        ChooseOption(town, town.GetItemIndex(capital));
        var demilitarise = _overlay!.FindChildren("*", "CheckButton", true, false).OfType<CheckButton>()
            .Single(button => button.Text == "Demilitarise");
        if (demilitarise.Disabled) throw new InvalidOperationException("Selecting a capital did not expose demilitarisation terms.");
        demilitarise.ButtonPressed = true;
        Press(_overlay!, "Send offer");
        if (Sim.State.DiplomaticOffers.Values.Single(offer => offer.Kind == TreatyKind.WhitePeace).SettlementTerms is not { Demilitarise: true })
            throw new InvalidOperationException("The Embassy did not send the selected peace terms.");
        CloseOverlay();
        Mount(Simulation.New(_rules, 42, world: WorldSettings.Standard with { Diplomacy = true }), true);
        StageProtectionCheck(1, true);
        Press(_overlay!, "Withdraw petition");
        if (Sim.ProtectionOf(0)?.IndependenceDay != 0) throw new InvalidOperationException("Petition withdrawal failed.");
        CloseOverlay();
        Mount(Simulation.New(_rules, 42, world: WorldSettings.Standard with { Diplomacy = true }), true);
        var frontier = Sim.State.Settlements.Values.Single(t => t.Capital && t.Nation == 1);
        if (!Sim.Place(0, BuildingKind.Gate, Sim.State.Nations[0].Capital + new Point(0, 11), out string gateError))
            throw new InvalidOperationException(gateError);
        var passageGate = Sim.State.Buildings.Values.Last();
        passageGate.Progress = 1;
        Sim.State.RoadRevision++;
        Sim.State.Nations[1].Demand = new BorderDemand(0, passageGate.Id, Sim.Day, Sim.Day + 4,
            "Restore passage to Riverside", DemandPurpose.RestorePassage);
        ShowEmbassy(1);
        Press(_overlay!, "Locate gate");
        if (Site != passageGate.Id || passageGate.GateClosed || Sim.MayUseGate(1, 0))
            throw new InvalidOperationException("Locating a disputed gate changed its access or selected another building.");
        GD.Print("Embassy passage demand selected the gate without granting access.");

        Sim.State.Nations[1].Demand = new BorderDemand(0, frontier.AnchorBuilding, Sim.Day, Sim.Day + 4,
            $"Withdraw troops from {frontier.Name}", DemandPurpose.WithdrawPatrol) { PressuredTown = frontier.Id };
        var patrol = Sim.State.Citizens.Values.Where(p => p.Nation == 0).Take(3).ToArray();
        for (int i = 0; i < patrol.Length; i++)
        {
            var soldier = patrol[i];
            soldier.Unit = UnitKind.Infantry;
            soldier.Position = frontier.Center + Point.Polar(i * 2, 10);
            soldier.Activity = Activity.Guarding;
            soldier.Order = Order.Hold;
        }
        patrol[0].ManualMilitaryOrder = true;
        ShowEmbassy(1);
        Press(_overlay!, "Select patrol");
        if (Soldiers.Count != 3 || patrol.Any(c => !Soldiers.Contains(c.Id)))
            throw new InvalidOperationException("The Embassy failed to select the troops around the named town.");
        ShowEmbassy(1);
        Press(_overlay!, "Recall idle guards");
        if (patrol[0].Moving || !patrol.Skip(1).All(c => c.Moving && c.Order == Order.Move))
            throw new InvalidOperationException("Patrol withdrawal must preserve existing orders.");
        CloseOverlay();
        Mount(Simulation.New(_rules, 42, world: WorldSettings.Standard with { Diplomacy = true }), true);
        foreach (var nation in Sim.State.Nations) nation.Computer = false;
        var defender = Sim.State.Citizens.Values.First(c => c.Nation == 0);
        defender.Unit = UnitKind.Infantry;
        Sim.State.Nations[1].Money.LastMarketIncome = 9876;
        if (Sim.DeclareWar(0, 1, "Expense review") is not null) throw new InvalidOperationException("Missing expense review.");
        while (Sim.Day == 1) Sim.Advance();
        ShowEmbassy(1);
        var ledger = _overlay!.FindChildren("*", "Label", true, false).OfType<Label>()
            .Single(x => x.Text.StartsWith("Our share over 1 day"));
        if (ledger.Text.Contains("9876") || Sim.State.Wars.Values.Single().Accounts?[0].ServicePaid is not > 0)
            throw new InvalidOperationException("The embassy must show only our own wartime expenses.");
        CloseOverlay();
        GD.Print("Embassy smoke verified wartime costs, patrol selection and recall, trade, emergency grain, settlement peace, vassalage and independence.");
    }

    private async Task VerifyMixer(string failure, int attempts = 12)
    {
        int master = AudioServer.GetBusIndex("Master");
        for (int i = 0; i < attempts; i++)
        {
            await ToSignal(GetTree().CreateTimer(0.025), SceneTreeTimer.SignalName.Timeout);
            if (Math.Max(AudioServer.GetBusPeakVolumeLeftDb(master, 0), AudioServer.GetBusPeakVolumeRightDb(master, 0)) > -70)
                return;
        }
        throw new InvalidOperationException(failure);
    }

    private async Task VerifyRailInput()
    {
        if (PrintedKey(Key.Q, Key.A) != "A" || PrintedKey(Key.Y, Key.Z) != "Z" ||
            PrintedKey(Key.Key2, (Key)'é') != "é" || PrintedKey(Key.C, (Key)0) != "C" ||
            PrintedKey(Key.F2, Key.F2) != OS.GetKeycodeString(Key.F2))
            throw new InvalidOperationException("Physical shortcut label conversion failed.");
        foreach (bool localStores in new[] { false, true })
        {
            Mount(Simulation.New(_rules, DefaultSeed, world: WorldSettings.Standard with { LocalStores = localStores }), true);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            if (DisplayServer.GetName() != "headless")
            {
                SetSpeed(0);
                float yaw = Camera.Rotation.Y;
                try
                {
                    Rotate(true);
                    _Process(.06);
                    if (Mathf.IsEqualApprox(yaw, Camera.Rotation.Y))
                        throw new InvalidOperationException("Polling E did not rotate the live camera.");
                    yaw = Camera.Rotation.Y;
                    ShowPause();
                    _Process(.06);
                    CloseOverlay();
                    _Process(.06);
                    if (!Mathf.IsEqualApprox(yaw, Camera.Rotation.Y))
                        throw new InvalidOperationException("A key held through a modal panel rotated the camera.");
                }
                finally
                {
                    Rotate(false);
                    _Process(.01);
                }
            }
            // Different logical letters must neither open a panel nor break
            // the physical camera and rail bindings on another layout.
            _UnhandledInput(new InputEventKey { PhysicalKeycode = Key.Q, Keycode = Key.A, KeyLabel = Key.A, Pressed = true });
            _UnhandledInput(new InputEventKey { PhysicalKeycode = Key.E, Keycode = Key.C, KeyLabel = Key.C, Pressed = true });
            if (_overlay is not null || BoundAction(Key.E) != WorldAction.TurnRight)
                throw new InvalidOperationException("Holding E for camera rotation opened a panel.");
            _UnhandledInput(new InputEventKey { PhysicalKeycode = Key.C, Keycode = Key.E, KeyLabel = Key.E, Pressed = true });
            if ((_overlay is not null) != localStores)
                throw new InvalidOperationException("The rail shortcut did not follow the local inventories setting.");
            if (!localStores) continue;
            var panel = _overlay;
            _UnhandledInput(new InputEventKey { PhysicalKeycode = Key.C, Pressed = true });
            if (panel != _overlay) throw new InvalidOperationException("An open rail panel accepted a second world shortcut.");
            Press(_overlay!, "Return to campaign");
        }

        ShowPause();
        Press(_overlay!, "Keyboard shortcuts");
        var picker = (OptionButton)_overlay!.FindChild("RailwaysKey", true, false);
        picker.Select(picker.GetItemIndex((int)Key.Equal));
        var preferences = _overlay;
        Press(_overlay!, "Apply");
        if (_overlay != preferences || _railwaysKey != Key.C)
            throw new InvalidOperationException("A conflicting rail binding replaced a speed shortcut.");
        picker.Select(picker.GetItemIndex((int)Key.F6));
        var hold = (OptionButton)_overlay.FindChild("HoldKey", true, false);
        hold.Select(hold.GetItemIndex((int)Key.Q));
        Press(_overlay!, "Apply");
        if (_overlay != preferences || BoundAction(Key.Q) != WorldAction.TurnLeft)
            throw new InvalidOperationException("A combat binding overwrote the camera.");
        hold.Select(hold.GetItemIndex((int)Key.F8));
        Press(_overlay!, "Apply");
        Press(_overlay!, "Resume");
        if (BoundAction(Key.F8) != WorldAction.Hold || BoundAction(Key.H) is not null)
            throw new InvalidOperationException("The combat shortcut did not move.");
        _railwaysKey = Key.C;
        _commands[WorldAction.Hold] = Key.H;
        ReadSpeedKeys();
        if (_railwaysKey != Key.F6 || BoundAction(Key.F8) != WorldAction.Hold || BoundAction(Key.H) is not null)
            throw new InvalidOperationException("Keyboard settings failed to reload from the isolated preferences file.");
        _commands[WorldAction.Hold] = Key.H;
        _hud!.RefreshShortcuts();
        _UnhandledInput(new InputEventKey { PhysicalKeycode = Key.C, Pressed = true });
        if (_overlay is not null) throw new InvalidOperationException("The old rail shortcut remained active.");
        _UnhandledInput(new InputEventKey { PhysicalKeycode = Key.F6, Pressed = true });
        Press(_overlay!, "Return to campaign");
        _railwaysKey = Key.C;

        var entry = new LineEdit();
        _hud!.Root.AddChild(entry);
        entry.GrabFocus();
        _UnhandledInput(new InputEventKey { PhysicalKeycode = Key.C, Pressed = true });
        if (_overlay is not null || !WorldInputBlocked || CameraInput() != default)
            throw new InvalidOperationException("Typing focus did not block the world controls.");
        entry.ReleaseFocus();
        entry.QueueFree();
        VerifyGroupKeys();
        GD.Print("Rail shortcut smoke verified mode gating, input isolation, remapping, and collision rejection.");

        static void Rotate(bool pressed)
        {
            Input.ParseInputEvent(new InputEventKey { PhysicalKeycode = Key.E, Keycode = Key.E, Pressed = pressed });
            Input.FlushBufferedEvents();
        }
    }

    private async Task VerifyPresetPicker(OptionButton picker)
    {
        var root = _overlay!;
        var search = (LineEdit)root.FindChild("NationPresetSearch", true, false);
        var name = root.FindChildren("*", "LineEdit", true, false).OfType<LineEdit>()
            .Single(entry => entry.PlaceholderText == "Nation name");
        void Filter(string text)
        {
            search.Text = text;
            search.EmitSignal(LineEdit.SignalName.TextChanged, text);
        }
        var names = _rules.Nations.Defaults.Concat(_rules.Nations.Presets).Select(p => p.Name);
        if (picker.ItemCount != 103 || !names.SequenceEqual(Enumerable.Range(0, picker.ItemCount).Select(picker.GetItemText)) ||
            Enumerable.Range(0, picker.ItemCount).Any(i => picker.GetItemIcon(i)?.GetWidth() != 32))
            throw new InvalidOperationException("Built-in nations or flag thumbnails are missing.");

        var builtIns = new NationPresets(_presetPath, _rules.Nations);
        for (int seed = 0; seed < 32; seed++)
        {
            var lineup = builtIns.Shuffle(new Random(seed)).Take(WorldSettings.MaximumNations).ToArray();
            if (lineup.Select(p => p.Name).Distinct().Count() != WorldSettings.MaximumNations ||
                lineup.Take(3).Select(p => p.FlagStyle).Distinct().Count() != 3)
                throw new InvalidOperationException($"Preset shuffle repeated a nation or initial flag pattern at seed {seed}.");
            var colours = lineup.Take(3).Select(p => new Color(p.Color)).ToArray();
            for (int i = 0; i < colours.Length; i++)
            for (int j = 0; j < i; j++)
            {
                var delta = colours[i] - colours[j];
                if (new Vector3(delta.R, delta.G, delta.B).LengthSquared() < .09f)
                    throw new InvalidOperationException($"Similar starting colours at seed {seed}.");
            }
        }

        var popup = await OpenDesignerPopup(picker);
        int last = picker.ItemCount - 1;
        popup.SetFocusedItem(last);
        popup.ScrollToItem(last);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        GetViewport().PushInput(new InputEventKey { Keycode = Key.Enter, Pressed = true });
        GetViewport().PushInput(new InputEventKey { Keycode = Key.Enter, Pressed = false });
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if (popup.Visible || picker.Selected != last) throw new InvalidOperationException("Last preset is inaccessible.");
        Press(root, "Use");
        if (name.Text != _rules.Nations.Presets[^1].Name || picker.Selected != last)
            throw new InvalidOperationException("The selected built-in preset did not load.");

        Filter("no matching preset");
        search.EmitSignal(LineEdit.SignalName.TextSubmitted, search.Text);
        if (!picker.Disabled || name.Text != _rules.Nations.Presets[^1].Name)
            throw new InvalidOperationException("An empty search changed the draft.");
        Filter("scaled guard");
        search.EmitSignal(LineEdit.SignalName.TextSubmitted, search.Text);
        if (picker.ItemCount != 1 || name.Text != "Court of Embers" ||
            ((OptionButton)root.FindChild("GovernmentPicker", true, false)).GetSelectedId() != (int)Government.DragonCourt)
            throw new InvalidOperationException("Filtered selection did not load the matching nation.");
        Filter("");
        GD.Print("Verified 103 built-in nations, flag thumbnails, scrolling, empty results, trait search and loading.");
    }

    private async System.Threading.Tasks.Task<PopupMenu> OpenDesignerPopup(OptionButton picker)
    {
        // A newly opened designer needs a layout pass before Godot measures
        // the popup. Check the actual menu after its controls have settled.
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        picker.ShowPopup();
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        var popup = picker.GetPopup();
        GD.Print($"{picker.Name} popup {popup.Size}, control {picker.Size}, {picker.ItemCount} items.");
        if (!popup.Visible || popup.Size.X < picker.Size.X || popup.Size.Y < picker.Size.Y * Math.Min(3, picker.ItemCount))
            throw new InvalidOperationException($"{picker.Name} popup collapsed to {popup.Size} for a {picker.Size} picker.");
        return popup;
    }

    private async System.Threading.Tasks.Task VerifyGovernmentPopup(OptionButton picker, Government? click = null)
    {
        var popup = await OpenDesignerPopup(picker);
        int index = click is Government id ? picker.GetItemIndex((int)id) : popup.ItemCount - 1;
        if (index < 0) throw new InvalidOperationException($"Missing government {click}.");
        int target = popup.GetItemId(index);
        if (click.HasValue)
        {
            // The short, filtered list fits in full. Click the centre of the requested row.
            var at = (Vector2)popup.Position + new Vector2(popup.Size.X / 2f, popup.Size.Y * (index + .5f) / popup.ItemCount);
            GetViewport().PushInput(new InputEventMouseMotion { Position = at, GlobalPosition = at }, true);
            foreach (bool down in new[] { true, false })
                GetViewport().PushInput(new InputEventMouseButton { Position = at, GlobalPosition = at,
                    ButtonIndex = MouseButton.Left, Pressed = down }, true);
        }
        else
        {
            popup.SetFocusedItem(index);
            popup.ScrollToItem(index);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            GetViewport().PushInput(new InputEventKey { Keycode = Key.Enter, Pressed = true });
            GetViewport().PushInput(new InputEventKey { Keycode = Key.Enter, Pressed = false });
        }
        await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
        if (popup.Visible || picker.GetSelectedId() != target ||
            !picker.TooltipText.StartsWith(_rules.Nations.Governments[(Government)target].Name + "\n", StringComparison.Ordinal))
            throw new InvalidOperationException($"Government popup selected {picker.Text} instead of {(Government)target}.");
        GD.Print($"Government popup selected {picker.Text}.");
    }

    private void VerifyGovernmentPicker()
    {
        var root = _overlay!;
        var search = (LineEdit)root.FindChild("GovernmentSearch", true, false);
        var group = (OptionButton)root.FindChild("GovernmentGroupPicker", true, false);
        var government = (OptionButton)root.FindChild("GovernmentPicker", true, false);
        var pair = (Label)root.FindChild("SignaturePair", true, false);
        void Search(string query)
        {
            search.Text = query;
            search.EmitSignal(LineEdit.SignalName.TextChanged, query);
        }
        void CheckPair(bool active)
        {
            if (pair.Text.StartsWith("Pair active", StringComparison.Ordinal) != active ||
                !pair.Text.Contains("+13% iron yield", StringComparison.Ordinal))
                throw new InvalidOperationException($"Wrong Dragon Court bonus. {pair.Text}");
        }
        Search("no such government");
        search.EmitSignal(LineEdit.SignalName.TextSubmitted, search.Text);
        if (government.ItemCount != 0 || !government.Disabled)
            throw new InvalidOperationException("An empty search must disable government selection.");
        Search("dragon hoard");
        if (government.ItemCount != 1 || government.GetItemId(0) != (int)Government.DragonCourt)
            throw new InvalidOperationException("Could not find a government by signature.");
        search.EmitSignal(LineEdit.SignalName.TextSubmitted, search.Text);
        Search("Dragon Regent");
        if (government.GetSelectedId() != (int)Government.DragonCourt)
            throw new InvalidOperationException("The selected government was lost during leader search.");
        Search("Iron yield");
        if (government.ItemCount < 2 || government.GetSelectedId() != (int)Government.DragonCourt)
            throw new InvalidOperationException("Effect search lost a matching pair bonus.");
        Search("");
        if (government.ItemCount != _rules.Nations.Governments.Count)
            throw new InvalidOperationException("Clearing the search did not restore the full roster.");
        ChooseOption(group, Enumerable.Range(0, group.ItemCount).Single(i => group.GetItemText(i) == "Fantasy"));
        Press(root, "Roll pair");
        CheckPair(true);
        Press(root, "Clear");
        CheckPair(false);
        Press(root, "Dragon Hoard");
        Press(root, "Deep Granaries");
        CheckPair(false);
        Press(root, "Scaled Guard");
        CheckPair(true);
        Press(root, "Deep Granaries");
        CheckPair(true);
        var complete=root.FindChild("CompleteTraditions",true,false) as Button;
        if(complete==null || !complete.Visible || !complete.TooltipText.Contains("Changes to starting rates") ||
            !complete.TooltipText.Contains('%'))
            throw new InvalidOperationException("The founding comparison was missing.");
        complete.EmitSignal(BaseButton.SignalName.Pressed);
        if(complete.Visible)throw new InvalidOperationException("A four-trait draft offered another pair.");
        CheckPair(true);
        // Shared traits intentionally survive a change of government.
        // Leave the next, unrelated preset test its original two signatures.
        Press(root, "Clear");
        Press(root, "Dragon Hoard");
        Press(root, "Scaled Guard");
        CheckPair(true);
        GD.Print("Verified government filters, four-slot selection, shared traditions and signature bonuses.");
    }

    private static void ChooseOption(OptionButton picker, int index)
    {
        if (index < 0) throw new InvalidOperationException($"An expected choice is missing from {picker.Name}.");
        picker.Select(index);
        picker.EmitSignal(OptionButton.SignalName.ItemSelected, index);
    }

    private void PressControl(Button button)
    {
        var view=GetViewport();
        var rect=button.GetGlobalRect();
        if(!button.IsVisibleInTree()||!view.GetVisibleRect().Encloses(rect))
            throw new InvalidOperationException($"Hidden {button.Text} at {rect} in {view.GetVisibleRect()}.");
        Vector2 at=rect.GetCenter();
        view.PushInput(new InputEventMouseMotion{Position=at,GlobalPosition=at},true);
        foreach(bool down in new[]{true,false})
            view.PushInput(new InputEventMouseButton{Position=at,GlobalPosition=at,ButtonIndex=MouseButton.Left,Pressed=down},true);
    }

    private static void Press(Control root, string text, bool exact = true)
    {
        var button = root.FindChildren("*", "Button", true, false).OfType<Button>().FirstOrDefault(candidate =>
            candidate.IsVisibleInTree() && (exact ? candidate.Text == text : candidate.Text.StartsWith(text, StringComparison.Ordinal)));
        if (button is null || button.Disabled)
            throw new InvalidOperationException($"Unavailable interface button: {text}");
        button.EmitSignal(BaseButton.SignalName.Pressed);
    }

    private async Task VerifyDisplayModes()
    {
        var window = GetWindow();
        var originalMode = window.Mode;
        var originalSize = window.Size;
        var originalPosition = window.Position;
        try
        {
            VerifyViewportAspect();
            ShowPause();
            Press(_overlay!, "Display");
            var pickers = _overlay!.FindChildren("*", "OptionButton", true, false).OfType<OptionButton>().ToArray();
            var mode = pickers[0];
            var size = pickers[1];
            SelectMode(DisplayMode.Fullscreen);
            if (!size.Disabled) throw new InvalidOperationException("Fullscreen should use the monitor's size.");
            Press(_overlay!, "Apply");
            await ToSignal(GetTree().CreateTimer(.25), SceneTreeTimer.SignalName.Timeout);
            if (window.Mode != Window.ModeEnum.Fullscreen)
                throw new InvalidOperationException("Borderless fullscreen did not activate.");
            VerifyViewportAspect();

            SelectMode(DisplayMode.Maximized);
            Press(_overlay!, "Apply");
            await ToSignal(GetTree().CreateTimer(.25), SceneTreeTimer.SignalName.Timeout);
            if (window.Mode != Window.ModeEnum.Maximized)
                throw new InvalidOperationException("Maximized mode did not activate.");

            SelectMode(DisplayMode.Windowed);
            if (size.Disabled) throw new InvalidOperationException("Windowed mode should allow size selection.");
            size.Select(0);
            Press(_overlay!, "Apply");
            await ToSignal(GetTree().CreateTimer(.25), SceneTreeTimer.SignalName.Timeout);
            if (window.Mode != Window.ModeEnum.Windowed || size.GetItemText(0) != $"{window.Size.X} × {window.Size.Y}")
                throw new InvalidOperationException("The window did not resize to the selected preset.");
            VerifyViewportAspect();
            Press(_overlay!, "Back");
            Press(_overlay!, "Resume");
            GD.Print("Display settings verified borderless fullscreen, maximized mode, window presets, and viewport scaling.");

            void SelectMode(DisplayMode choice)
            {
                mode.Select((int)choice);
                mode.EmitSignal(OptionButton.SignalName.ItemSelected, (int)choice);
            }

            void VerifyViewportAspect()
            {
                Vector2 logical = GetViewport().GetVisibleRect().Size;
                if (Math.Abs(logical.X / logical.Y - (float)window.Size.X / window.Size.Y) > .005)
                    throw new InvalidOperationException($"Viewport {logical} does not fill the window {window.Size}.");
            }
        }
        finally
        {
            window.Mode = originalMode;
            if (originalMode == Window.ModeEnum.Windowed)
            {
                window.Size = originalSize;
                window.Position = originalPosition;
            }
        }
    }

    private async void RenderCheck()
    {
        Citizen[] actors = [];
        bool menu = OS.GetCmdlineUserArgs().Contains("--menu");
        bool huge = OS.GetCmdlineUserArgs().Contains("--huge");
        var args = OS.GetCmdlineUserArgs();
        Vector2I? expected = null;
        // Window chrome may shorten a requested 1080p client area on Windows.
        // This opt-in check applies only to the isolated render-test session.
        if (args.FirstOrDefault(a => a.StartsWith("--capture-size=")) is string dimensions)
        {
            var parts = dimensions["--capture-size=".Length..].Split('x');
            if (parts.Length != 2 || !int.TryParse(parts[0], out int width) || !int.TryParse(parts[1], out int height) ||
                width is < 640 or > 7680 || height is < 360 or > 4320)
            {
                GD.PushError("Use --capture-size=WIDTHxHEIGHT between 640x360 and 7680x4320.");
                GetTree().Quit(1);
                return;
            }
            var window = GetWindow();
            window.Mode = Window.ModeEnum.Windowed;
            window.Borderless = true;
            expected = new Vector2I(width, height);
            window.Size = expected.Value;
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        }
        if(args.Contains("--command-check")) { await CommandChecks(args); return; }
        if(args.Contains("--ages-gallery"))
        {
            try
            {
                string folder=args.First(a=>a.StartsWith("--gallery-folder="))["--gallery-folder=".Length..];
                System.IO.Directory.CreateDirectory(folder);
                var history=args.FirstOrDefault(s=>s.StartsWith("--ages-district="))?["--ages-district=".Length..];
                if(history!=null)_visualOptions=_visualOptions with {Daylight=true,ReduceMotion=true};
                int hearth=0;
                foreach(int era in history==null?Enumerable.Range(1,16):new[]{1,2,5,6,9,10,13,16})
                {
                    var world=history==null?Simulation.New(_rules,DefaultSeed,world:new(Ages:new(Start:era))):
                        Simulation.LoadCheckpoint(_rules,System.IO.Path.Combine(history,$"enter-{era}.json"));
                    if(history!=null)
                    {
                        var site=world.State.Buildings.Values.First(b=>b.Kind==BuildingKind.TownHall&&b.Nation==0);
                        if(world.CurrentAge(0)!=era||site.Design is not {Protected:true,Built:1}||hearth!=0&&site.Id!=hearth)
                            throw new InvalidOperationException("The founding district changed in the supplied history");
                        hearth=site.Id;
                    }
                    Mount(world,true);
                    SetSpeed(0);FrameNewCampaign();
                    for(int f=0;f<7;f++)await ToSignal(RenderingServer.Singleton,RenderingServer.SignalName.FramePostDraw);
                    using var frame=GetViewport().GetTexture().GetImage();
                    var result=args.Contains("--gallery-jpg")
                        ?frame.SaveJpg(System.IO.Path.Combine(folder,$"era-{era:D2}.jpg"),.86f)
                        :frame.SavePng(System.IO.Path.Combine(folder,$"era-{era:D2}.png"));
                    if(result!=Error.Ok)throw new InvalidOperationException("Capture failed");
                    GD.Print("Captured "+AgeBook.Name(era));
                }
                GetTree().Quit(0);
            }
            catch(Exception problem){GD.PushError(problem.ToString());GetTree().Quit(1);}
            return;
        }
        if (args.FirstOrDefault(a => a.StartsWith("--campaign-save=")) is string source)
        {
            Mount(Simulation.LoadCheckpoint(_rules, source["--campaign-save=".Length..]), true);
            Speed = 0;
            int OptionId(string prefix) => int.TryParse(args.FirstOrDefault(a => a.StartsWith(prefix))?[prefix.Length..],
                out int id) ? id : 0;
            if(Spectating&&args.Any(a=>a.StartsWith("--viewer=")))Sim.SetObservationNation(OptionId("--viewer="));
            int person = OptionId("--person=");
            int date = OptionId("--date=");
            if (person > 0 && Sim.State.Citizens.TryGetValue(person, out var citizen) &&
                Sim.CanSeeCitizen(Sim.ObservationNation, citizen))
            {
                Camera.Focus(citizen.Position, true);
                _followCitizen = person;
                Camera.Zoom(6);
            }
            if(args.Contains("--ages-daylight"))_visualOptions=_visualOptions with {Daylight=true};
            if(args.Contains("--close-capital") || args.Contains("--district-view"))
            {
                Camera.Focus(Sim.State.Nations[0].Capital + new Point(0,.65f),true);
                Camera.Zoom(args.Contains("--close-capital") ? 9 : 3.5f);
                Camera.Animate(1,Vector2.Zero,0);
                _hud!.Root.Hide();
            }
            if(args.Contains("--autumn-view"))_view.Land.PreviewDay=15;
            if(args.Contains("--winter-view"))_view.Land.PreviewDay=21;
            if(args.FirstOrDefault(a=>a.StartsWith("--ages-discovery=")) is string discovery)
                ShowAges(discovery["--ages-discovery=".Length..]);
            else if(args.Contains("--ages-actions-check"))
            {
                try
                {
                    if(Spectating)
                    {
                        string saved=Sim.Save();
                        ShowAges();Press(_overlay!,"History");Press(_overlay!,"Age");
                        CloseOverlay();ShowAtlas(Sim.Day,0);CloseOverlay();
                        if(saved!=Sim.Save())throw new InvalidOperationException("Viewing a nation changed the world");
                        ShowAges();Press(_overlay!,"History");
                    }
                    else if(Sim.NextResearchLoad(0) is {} load)
                    {
                        var worker=Sim.IdleWorkers(0).First(c=>c.WorkOrder==WorkerOrder.Hold);
                        Workers.Clear();Workers.Add(worker.Id);
                        ShowAges(load.Project);Press(_overlay!,"Arrange delivery");
                        if(worker.Freight?.ResearchProject!=load.Project)throw new InvalidOperationException("Missing shipment");
                    }
                    else if(Sim.State.Companies.Values.FirstOrDefault(c=>c.Nation==0&&c.Armour!=null) is {} company)
                    {
                        ManageCompany(company);Press(_overlay!,"Equipment and refits");
                        Press(_overlay!,"Use as template");
                        if(company.Templates is not {Count:>0})throw new InvalidOperationException("Template ignored");
                        Press(_overlay!,"Preserve all current equipment");
                        if(company.Templates!=null)throw new InvalidOperationException("Preservation ignored");
                    }
                    else if(Sim.State.Buildings.Values.FirstOrDefault(s=>s.Nation==0&&s.Design?.AutomationUntil>Sim.Day) is {} auto)
                    {
                        ShowDesign(auto);Press(_overlay!,"Change production line");
                        if(auto.Design?.Flexible!=true)throw new InvalidOperationException("Factory failed to retool");
                    }
                    else
                    {
                        var old=Sim.State.Buildings.Values.First(s=>s.Nation==0&&s.Kind==BuildingKind.House&&s.Design?.Installed<Sim.CurrentAge(0));
                        ShowDesign(old);Press(_overlay!,"Renovate this site");
                        if(old.Improvement?.Kind!=ImprovementKind.Renovate)throw new InvalidOperationException("Missing renovation");
                        Press(_overlay!,"Cancel and return unused materials");
                        if(old.Improvement!=null)throw new InvalidOperationException("Could not cancel renovation");
                    }
                    GD.Print("Ages campaign actions check passed.");
                }
                catch(Exception err){GD.PushError(err.ToString());GetTree().Quit(1);return;}
            }
            else if (args.FirstOrDefault(a=>a.StartsWith("--ages-tab=")) is string chapter)
            {
                ShowAges();
                Press(_overlay!,chapter["--ages-tab=".Length..]);
            }
            else if(args.FirstOrDefault(a=>a.StartsWith("--ages-site=")) is string focus)
            {
                var type=Enum.Parse<BuildingKind>(focus["--ages-site=".Length..]);
                var site=Sim.State.Buildings.Values.First(b=>b.Nation==0&&b.Kind==type);
                Camera.Focus(site.Position,true);
                Camera.Zoom(6);
                if(args.Contains("--site-orders"))ShowDesign(site);
            }
            else if (args.Contains("--atlas")) ShowAtlas(date > 0 ? date : Sim.Day, person);
            else if (args.Contains("--town-records-check")) VerifyTownRecords(args.Contains("--town-history"));
            else if (args.Contains("--supply-check"))
            {
                string before = Sim.Save();
                ShowPause();
                if (Sim.HasMonetaryEconomy) Press(_overlay!, "Economy");
                else Press(_overlay!, "Households");
                Press(_overlay!, "Supply");
                var pickers = _overlay!.FindChildren("*", "OptionButton", true, false).OfType<OptionButton>().ToArray();
                var selector = pickers.Single(p => p.ItemCount == Enum.GetValues<Sovereign.Core.Resource>().Length);
                foreach (var kind in new[] { Sovereign.Core.Resource.Textiles, Sovereign.Core.Resource.Food })
                {
                    int index = selector.GetItemIndex((int)kind);
                    selector.Select(index);
                    selector.EmitSignal(OptionButton.SignalName.ItemSelected, index);
                }
                var query = _overlay!.FindChildren("*", "LineEdit", true, false).OfType<LineEdit>().Single();
                foreach (string term in new[] { "##unmatched", "" })
                {
                    query.Text = term;
                    query.EmitSignal(LineEdit.SignalName.TextChanged, term);
                }
                var stage = pickers.Single(p => p != selector);
                foreach (int index in new[] { (int)SupplyStage.Shipment + 1, 0 })
                {
                    stage.Select(index);
                    stage.EmitSignal(OptionButton.SignalName.ItemSelected, index);
                }
                var problems = _overlay!.FindChildren("*", "CheckButton", true, false).OfType<CheckButton>().Single();
                problems.ButtonPressed = true;
                problems.ButtonPressed = false;
                if (_overlay!.FindChildren("*", "Button", true, false).OfType<Button>().Any(b => b.Text == "Next" && !b.Disabled))
                {
                    Press(_overlay!, "Next");
                    Press(_overlay!, "Previous");
                }
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                Press(_overlay!, "Back");
                if (Sim.HasMonetaryEconomy) Press(_overlay!, "Households");
                var member = _overlay!.FindChildren("*", "LineEdit", true, false).OfType<LineEdit>().Single();
                member.Text = "#123";
                member.EmitSignal(LineEdit.SignalName.TextChanged, member.Text);
                Press(_overlay!, "Supply");
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                Press(_overlay!, "Back");
                if (_overlay!.FindChildren("*", "LineEdit", true, false).OfType<LineEdit>().Single().Text != "#123")
                    throw new InvalidOperationException("Household search lost after returning from supply.");
                Press(_overlay!, "Supply");
                if (before != Sim.Save()) throw new InvalidOperationException("Supply inspection changed campaign state.");
                GD.Print("Supply trace, filters, search, return navigation and save equality passed.");
            }
            else if (args.Contains("--household-check"))
            {
                ShowPause();
                if (Sim.HasMonetaryEconomy) Press(_overlay!, "Economy");
                Press(_overlay!, "Households");
                if (Sim.InspectHouseholds(Sim.ObservationNation, Math.Max(0, Sim.ObservationNation)).Length > 8)
                {
                    Press(_overlay!, "Next");
                    Press(_overlay!, "Previous");
                }
                var query = _overlay!.FindChildren("*", "LineEdit", true, false).OfType<LineEdit>().Single();
                query.Text = $"#{(person > 0 ? person : Sim.State.Citizens.Values.First(p => p.Nation == Math.Max(0, Sim.ObservationNation)).Id)}";
                query.EmitSignal(LineEdit.SignalName.TextChanged, query.Text);
                Press(_overlay!, "Details");
                if (!args.Contains("--household-detail"))
                {
                    Press(_overlay!, "All households");
                    var restored = _overlay!.FindChildren("*", "LineEdit", true, false).OfType<LineEdit>().Single();
                    if (restored.Text.Length < 2) throw new InvalidOperationException("Lost household search on return.");
                    restored.Text = "";
                    restored.EmitSignal(LineEdit.SignalName.TextChanged, "");
                }
                GD.Print("Household navigation, search and detail view passed.");
            }
            else if (args.Contains("--election-check"))
            {
                ShowCouncil();
                Press(_overlay!, "Leadership");
                if (Simulation.CurrentElection(Sim.State.Nations[0]) is not { } result)
                    throw new InvalidOperationException("No current national ballot.");
                Press(_overlay!, "Review policy");
                Press(_overlay!, "Leadership");
                if (args.Contains("--service-check"))
                {
                    string before = Sim.Save();
                    Press(_overlay!, "Military service");
                    Press(_overlay!, "Review enlistment");
                    Press(_overlay!, "Cancel enlistment");
                    if (before != Sim.Save()) throw new InvalidOperationException("Preview changed the game.");
                    Press(_overlay!, "Review enlistment");
                }
                GD.Print($"Election {result.Term}, {result.Turnout} votes, {result.Candidates.Length} candidates.");
            }
            else if (args.Contains("--service-register"))
            {
                ShowCompanies();
                Press(_overlay!, "Service register");
                Press(_overlay!, "Veterans’ pay");
                Press(_overlay!, "Fixed service terms", false);
                ShowCompanies();
                Press(_overlay!, "Service register");
            }
            else if (args.Contains("--tax-check"))
            {
                ShowCouncil();
                Press(_overlay!, "Wage tax relief", false);
                Press(_overlay!, "Propose for", false);
                if (Sim.State.Motions.Values.Last(m => m.Nation == 0).Policy != CivicPolicy.WageRelief)
                    throw new InvalidOperationException("Wage relief proposal missing.");
            }
            else if (args.Contains("--council-check"))
            {
                ShowCouncil();
                Press(_overlay!, "Emergency rationing", false);
                Press(_overlay!, "Propose for", false);
                if (Sim.State.Motions.Values.Last(m => m.Nation == 0).Opening is null)
                    throw new InvalidOperationException("Missing opening vote on the new motion.");
                if (args.Contains("--petition-check"))
                {
                    Press(_overlay!, "Pledge relief", false);
                    if (Sim.State.Motions.Values.Last(m => m.Nation == 0).Relief is not { } aid)
                        throw new InvalidOperationException("No relief pledge was recorded.");
                    GD.Print($"Petition accepted from {aid.Groups.Length} groups with {aid.Signatures} signatures.");
                }
                int tomorrow = Sim.Day + 1;
                while (Sim.Day < tomorrow) Sim.Advance();
                ShowCouncil();
            }
            else if (args.Contains("--biography")) ShowBiography(person);
            else if (args.Contains("--embassy"))
            {
                int partner = OptionId("--partner=");
                if (args.Contains("--protection-check"))
                    StageProtectionCheck(partner, args.Contains("--request-protection"));
                else if (args.Contains("--counter-check"))
                {
                    var bid = Sim.ProposeTreaty(partner, 0, TreatyKind.Tribute, 16, 3);
                    if (bid.Offer is null) throw new InvalidOperationException(bid.Problem);
                    ShowEmbassy(partner);
                    Press(_overlay!, "Counter");
                    var terms = _overlay!.FindChildren("*", "SpinBox", true, false).OfType<SpinBox>().ToArray();
                    terms[0].Value = 12;
                    terms[1].Value = 1.5;
                    if (args.Contains("--counter-sent"))
                    {
                        Press(_overlay!, "Send counteroffer");
                        var counter = Sim.State.DiplomaticOffers.Values.Single(o => o.CounterOf == bid.Offer.Id);
                        if (counter.Duration != 12 || counter.Tribute != 1.5f || counter.Awaiting != partner)
                            throw new InvalidOperationException("Unexpected revised tribute terms.");
                    }
                }
                else ShowEmbassy(partner);
                if (args.Contains("--relations-check")) Press(_overlay!, "Relations");
            }
            else if (args.Contains("--result")) ShowCampaignResult();
            GD.Print($"Campaign capture day {Sim.Day}, citizen {person}, atlas date {date}.");
        }
        else if (OS.GetCmdlineUserArgs().Contains("--designer"))
        {
            if (OS.GetCmdlineUserArgs().Contains("--large-ui"))
            {
                _performance = _performance with { InterfaceScale = 110 };
                ApplyInterfaceScale();
            }
            ShowDesigner();
            if (huge) _designer!.PreviewFullRoster();
            if(args.Contains("--food-setup"))
            {
                Press(_overlay!,"Food ·",exact:false);
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                var window=(ConfirmationDialog)_overlay!.FindChild("FoodSetup",true,false);
                if(!window.Visible||window.Position.Y<0||window.Position.Y+window.Size.Y>GetViewport().GetVisibleRect().Size.Y||
                    window.GetOkButton().GetGlobalRect().End.Y>window.Size.Y)
                    throw new InvalidOperationException($"Food controls off screen {window.Position} {window.Size}");
                var options=window.FindChildren("*","OptionButton",true,false).OfType<OptionButton>().First();
                if(options.ItemCount!=6)throw new InvalidOperationException("Missing food preset");
                GD.Print($"Verified six presets and visible controls at {window.Size}.");
            }
            if(args.Contains("--progression-check"))
            {
                Press(_overlay!,"Progression");
                var setup=_overlay!.FindChildren("*","ConfirmationDialog",true,false).OfType<ConfirmationDialog>().Single(w=>w.Visible);
                var pickers=setup.FindChildren("*","OptionButton",true,false).OfType<OptionButton>().ToArray();
                if(pickers.Length<3||pickers[1].ItemCount!=16||pickers[2].ItemCount!=16)
                    throw new InvalidOperationException("Age choices missing");
                pickers[2].Select(5);pickers[2].EmitSignal(OptionButton.SignalName.ItemSelected,5);
                if(args.Contains("--timeless")){pickers[0].Select(1);pickers[0].EmitSignal(OptionButton.SignalName.ItemSelected,1);}
            }
            if (args.Contains("--signature-check")) VerifyGovernmentPicker();
            if (args.Contains("--government-popup"))
                await OpenDesignerPopup((OptionButton)_overlay!.FindChild("GovernmentPicker", true, false));
            if (args.Contains("--preset-popup"))
                await OpenDesignerPopup((OptionButton)_overlay!.FindChild("NationPresetPicker", true, false));
            if (args.Contains("--architectural-preview"))
            {
                _designer!.ShowArchitecture();
                if (args.FirstOrDefault(a => a.StartsWith("--style=")) is string id)
                {
                    var style = Enum.Parse<ArchitectureTheme>(id[8..],true);
                    var picker = (OptionButton)_overlay!.FindChild("ArchitecturePicker",true,false);
                    picker.Select(picker.GetItemIndex((int)style));
                    picker.EmitSignal(OptionButton.SignalName.ItemSelected,picker.Selected);
                }
                if (args.FirstOrDefault(a=>a.StartsWith("--preview-age=")) is string era)
                {
                    var age = (OptionButton)_overlay!.FindChild("ArchitectureAge",true,false);
                    age.Select(Math.Clamp(int.Parse(era["--preview-age=".Length..]),0,16));
                    age.EmitSignal(OptionButton.SignalName.ItemSelected,age.Selected);
                }
            }
        }
        else if (!menu)
        {
            bool fullLedger=args.Contains("--untamed-populated");
            var agesTest=fullLedger||args.Contains("--ages-ui-check")||args.Contains("--ages");
            int era=fullLedger?16:1;
            if(args.FirstOrDefault(x=>x.StartsWith("--era=")) is {} which)
            {
                era=int.Parse(which[6..]);
                agesTest=true;
            }
            Mount(Simulation.New(_rules, huge ? 2412 : DefaultSeed, world: (huge ?
                    new WorldSettings(MapSize.Huge, WorldSettings.MaximumNations, Diplomacy: true) : WorldSettings.Standard) with
                { ExpandedMap = args.Contains("--expanded-world"),
                    Food=args.Any(a=>a.StartsWith("--untamed"))?new FoodSettings():null, Ages = agesTest?new AgesSettings(Start:era):null, Reconnaissance = OS.GetCmdlineUserArgs().Contains("--fog"),
                    Spectator = OS.GetCmdlineUserArgs().Contains("--spectator"),
                    LocalStores = fullLedger || OS.GetCmdlineUserArgs().Contains("--rail"),
                    Seasons=fullLedger, Diplomacy=fullLedger||huge,
                    Geography = OS.GetCmdlineUserArgs().Contains("--archipelago") ? Geography.Archipelago : Geography.ClassicIsland }), true);
            if (huge)
            {
                SetSpeed(0);
                Camera.Focus(default, true);
                Camera.Zoom(-30);
                Camera.Animate(1, Vector2.Zero, 0);
                TogglePolitical();
            }
            if (OS.GetCmdlineUserArgs().Contains("--nations")) ShowNations();
            if (OS.GetCmdlineUserArgs().Contains("--grain-demo"))
            {
                SetSpeed(0);
                ShowOfferTerms(1, TreatyKind.GrainSupply);
                if (OS.GetCmdlineUserArgs().Contains("--tariff-demo"))
                    ((SpinBox)_overlay!.FindChild("ImportTariff", true, false)).Value = 15;
            }
            if (args.Contains("--opening")) FrameNewCampaign();
            if (args.Contains("--close-capital"))
            {
                SetSpeed(0);
                Camera.Focus(Sim.State.Nations[0].Capital + new Point(0, .65f), true);
                Camera.Zoom(15);
                Camera.Animate(1, Vector2.Zero, 0);
                _hud!.Root.Hide();
            }
            if (args.Contains("--minimap-check"))
            {
                try { await VerifyWorldMap(args.Contains("--map-detail")); }
                catch (Exception ex) { GD.PushError(ex.ToString()); GetTree().Quit(1); return; }
            }
            if(agesTest) SetSpeed(0);
            if(args.Contains("--ages-ui-check"))
            {
                try
                {
                    async System.Threading.Tasks.Task NextFrame() => await ToSignal(GetTree(),SceneTree.SignalName.ProcessFrame);
                    ShowPause();Press(_overlay!,"Load campaign");Press(_overlay!,"Back");
                    CloseOverlay();await NextFrame();
                    var original=_performance;
                    var originalKey=_commands[WorldAction.Research];
                    bool motion=ClothFlags.ReducedMotion;
                    foreach(int ui in new[]{85,110,100})
                    {
                        _performance=_performance with {InterfaceScale=ui};
                        ApplyInterfaceScale();
                        await NextFrame();
                        ClothFlags.SetReducedMotion(ui!=100);
                        var key=ui==100?originalKey:Key.F8;
                        _commands[WorldAction.Research]=key;
                        _UnhandledInput(new InputEventKey{PhysicalKeycode=key,Keycode=key,Pressed=true});
                        await NextFrame();await NextFrame();
                        var screen=GetViewport().GetVisibleRect();
                        var search=_overlay!.FindChildren("*","LineEdit",true,false).OfType<LineEdit>().Single();
                        search.GrabFocus();
                        var panel=_overlay;
                        _UnhandledInput(new InputEventKey{PhysicalKeycode=Key.M,Keycode=Key.M,Pressed=true});
                        if(panel!=_overlay)throw new InvalidOperationException("Search leaked a world hotkey");
                        search.Text="steel";
                        search.EmitSignal(LineEdit.SignalName.TextChanged,search.Text);
                        var map=_overlay.FindChildren("*","Control",true,false).OfType<DiscoveryMap>().Single();
                        if(map.Query!="steel")throw new InvalidOperationException("Search input did not reach the map");
                        search.Text="";
                        search.EmitSignal(LineEdit.SignalName.TextChanged,"");
                        var pick=_overlay.FindChildren("*","OptionButton",true,false).OfType<OptionButton>().Single();
                        pick.Select(2);pick.EmitSignal(OptionButton.SignalName.ItemSelected,2);
                        if(map.Field!=1)throw new InvalidOperationException("Branch filter ignored");
                        pick.Select(0);pick.EmitSignal(OptionButton.SignalName.ItemSelected,0);
                        map.GrabFocus();
                        map._GuiInput(new InputEventKey{Keycode=Key.End,Pressed=true});
                        if(map.Choice.Age!=16)throw new InvalidOperationException("Last age navigation");
                        map._GuiInput(new InputEventKey{Keycode=Key.Home,Pressed=true});
                        if(map.Choice.Age!=1)throw new InvalidOperationException("First age navigation");
                        map._GuiInput(new InputEventKey{Keycode=Key.Right,Pressed=true});
                        await NextFrame();
                        foreach(string label in new[]{"Queue to target","Assign scholar","Return"})
                        {
                            var action=_overlay.FindChildren("*","Button",true,false).OfType<Button>()
                                .First(b=>b.IsVisibleInTree()&&b.Text==label);
                            if(!screen.Encloses(action.GetGlobalRect()))
                                throw new InvalidOperationException($"Clipped {label} at {ui}%");
                        }
                        foreach(string chapter in new[]{"Plan","Age","People","History","Idea"})
                        {
                            Press(panel!,chapter);await NextFrame();
                            var tab=panel!.FindChildren("*","Button",true,false).OfType<Button>()
                                .First(b=>b.Text==chapter&&b.IsVisibleInTree());
                            if(!screen.Encloses(tab.GetGlobalRect())||tab.FocusMode!=Control.FocusModeEnum.All)
                                throw new InvalidOperationException($"Inaccessible {chapter} at {ui}%");
                        }
                        CloseOverlay();
                        await NextFrame();
                    }
                    _commands[WorldAction.Research]=originalKey;ClothFlags.SetReducedMotion(motion);
                    _performance=original;ApplyInterfaceScale();
                    var hearth=Sim.State.Buildings.Values.First(b=>b.Kind==BuildingKind.TownHall&&b.Nation==0);
                    ShowDesign(hearth);
                    Press(_overlay!,"Preserve landmark");
                    if(!hearth.Design!.Protected)throw new InvalidOperationException("Heritage control missed the site");
                    Press(_overlay!,"Remove protection");
                    CloseOverlay();
                    await NextFrame();
                    _UnhandledInput(new InputEventKey{PhysicalKeycode=originalKey,Keycode=originalKey,Pressed=true});
                    if(_overlay==null)throw new InvalidOperationException("Research input did not open the diagram.");
                    var diagram=_overlay.FindChildren("*","Control",true,false).OfType<DiscoveryMap>().Single();
                    diagram._GuiInput(new InputEventMouseButton{Position=new(102,100),ButtonIndex=MouseButton.WheelUp,Pressed=true});
                    diagram._GuiInput(new InputEventMouseButton{Position=new(102,100),ButtonIndex=MouseButton.Left,Pressed=true});
                    diagram._GuiInput(new InputEventMouseMotion{Position=new(160,110),Relative=new(58,10)});
                    diagram._GuiInput(new InputEventMouseButton{Position=new(160,110),ButtonIndex=MouseButton.Left,Pressed=false});
                    Press(_overlay!,"List / tree");
                    Press(_overlay!,"Assign scholar");
                    Press(_overlay!,"Queue to target");
                    Press(_overlay!,"Cancel plan");
                    CloseOverlay();
                    ChooseBuild(BuildingKind.Foundry);
                    Press(_overlay!,"Queue to target");
                    if(Sim.Studies(0).Plan.Count<=8||Sim.State.Nations[0].Research.Queue.Count!=8)
                        throw new InvalidOperationException("Long research plan did not persist");
                    Press(_overlay!,"People");
                    Press(_overlay!,"History");
                    Press(_overlay!,"Age");
                    Press(_overlay!,"Plan");
                    Press(_overlay!,"Cancel plan");
                    CloseOverlay();ChooseBuild(BuildingKind.Foundry);
                    GD.Print("Ages UI check passed, including the foundry path.");
                }
                catch(Exception err){GD.PushError(err.ToString());GetTree().Quit(1);return;}
            }
            if (args.Contains("--levy-check"))
            {
                try { await CheckLevyRecruitment(args); }
                catch (Exception err) { GD.PushError(err.ToString()); GetTree().Quit(1); return; }
            }
            if (args.Contains("--levy-detail")) StageLevyDetail();
            if (args.Contains("--unit-detail")) StageUnitDetail();
            if (args.Contains("--portrait-detail")) StagePortraitDetail();
            if (args.Contains("--combat-detail"))
            {
                actors = StageCombat(args.Contains("--field-gun") ? "industrial-artillery" :
                    args.Contains("--rifles") ? "rifling" : null);
                if (!args.Contains("--motion"))
                    for (int i = 0; i < 8; i++) CombatFrame(1 / 30f);
            }
            if (args.Contains("--uniform-check")) StageRegiments(args);
            if (args.Contains("--march")) actors = StageMarch();
            if (OS.GetCmdlineUserArgs().Contains("--work-detail"))
            {
                StageWorkers();
                for (int i = 0; i < 24; i++) _view.Units.Render(1 / 30f, 1, Camera, 3, false, false);
            }
            if (OS.GetCmdlineUserArgs().Contains("--road-entrance")) StageRoadEntrance();
            if (args.Contains("--settlement")) StageSettlement();
            if (args.Contains("--auto-work-demo")) StageAutoWork();
            if (Sim.HasFood && fullLedger) PopulateFoodScreen();
            if (Sim.HasFood && args.Contains("--untamed-controls"))
            {
                try { await CheckFoodControls(); }
                catch (Exception e) { GD.PushError(e.ToString()); GetTree().Quit(1); return; }
            }
            if (Sim.HasFood) StageFood(args);
            if (args.Contains("--pasture")) StagePasture();
            if (args.Contains("--market")) StageMarket();
            if (args.Contains("--district-drag")) StageHousingDrag(args);
            if (args.Contains("--sound-mix"))
            {
                ShowSoundMix();
                if (args.Contains("--playlist")) Press(_overlay!, "Playlist");
            }
            if (OS.GetCmdlineUserArgs().Contains("--town-report"))
            {
                StageSettlement();
                for (int i = 0; i < Sim.Rules.TickRate * Sim.Rules.SecondsPerDay * 5; i++) Sim.Advance();
                ShowTownDetails(Sim.State.Settlements.Values.Single(t => t.Nation == 0 && t.Capital));
            }
            if (args.FirstOrDefault(a=>a.StartsWith("--style-atlas=")) is string atlasPath)
            {
                try
                {
                    _visualOptions = _visualOptions with { Daylight = true };
                    await CaptureStyles(atlasPath["--style-atlas=".Length..]);
                    await DrainTestAudio();
                    GetTree().Quit(0);
                }
                catch (Exception exception) { GD.PushError(exception.ToString()); GetTree().Quit(1); }
                return;
            }
            if (OS.GetCmdlineUserArgs().Contains("--themes")) StageGradeComparison(true, civic: true);
            if (OS.GetCmdlineUserArgs().Contains("--grades")) StageGradeComparison(false);
            if (OS.GetCmdlineUserArgs().Contains("--workshops")) StageGradeComparison(true);
            if (OS.GetCmdlineUserArgs().Contains("--chimneys")) StageChimneys();
            if (OS.GetCmdlineUserArgs().Contains("--power-demo")) StageChimneys(grid: true);
            if (OS.GetCmdlineUserArgs().Contains("--ruins"))
            {
                SetSpeed(0);
                var centre = Sim.State.Nations[0].Capital;
                Point at = centre + new Point(14, -10);
                if (!Sim.Place(0, BuildingKind.CivicOffice, at, out string issue)) throw new InvalidOperationException(issue);
                var office = Sim.At(at)!;
                office.Progress = 1;
                office.Health = 0;
                for (int tick = 0; tick < Sim.Rules.TickRate; tick++) Sim.Advance();
                Camera.Focus(at, true);
                Camera.Zoom(8);
                InspectRuin(Sim.State.Ruins[office.Id]);
                if (OS.GetCmdlineUserArgs().Contains("--site-history")) ShowChronicleForSite(office.Id);
            }
            if (OS.GetCmdlineUserArgs().Contains("--atlas"))
            {
                for (int i = 0; i < Sim.Rules.TickRate * Sim.Rules.SecondsPerDay * 11; i++) Sim.Advance();
                ShowAtlas();
            }
            else if (!OS.GetCmdlineUserArgs().Contains("--town-report")) Sim.State.Tick = OS.GetCmdlineUserArgs().Contains("--night") ? 0 :
                    (int)(Sim.Rules.SecondsPerDay * Sim.Rules.TickRate * .53f);
            if (OS.GetCmdlineUserArgs().Contains("--research")) ShowResearch();
            if (OS.GetCmdlineUserArgs().Contains("--spectator")) ShowCampaignResult();
            if (OS.GetCmdlineUserArgs().Contains("--statistics"))
            {
                for (int i = 0; i < Sim.Rules.TickRate * Sim.Rules.SecondsPerDay * 11; i++) Sim.Advance();
                ShowStatistics();
            }
            if (args.Contains("--storage-check")) StageStorage(args.Contains("--shared"));
            if (OS.GetCmdlineUserArgs().Contains("--rail")) StageRailway();
            if (OS.GetCmdlineUserArgs().Contains("--shortcut-check")) ShowSpeedKeys();
            if (OS.GetCmdlineUserArgs().Contains("--harbour")) StageHarbour();
            if (args.Contains("--hull-check")) StageHullCheck();
            if (OS.GetCmdlineUserArgs().Contains("--battle-history")) StageBattleHistory();
            if (OS.GetCmdlineUserArgs().Contains("--biography")) StageBiography();
            if (OS.GetCmdlineUserArgs().Contains("--exile")) StageExile();
            if (OS.GetCmdlineUserArgs().Contains("--field-orders")) StageFieldOrders();
            if (OS.GetCmdlineUserArgs().Contains("--island-view")) StageIslandVoyage();
            if (OS.GetCmdlineUserArgs().Contains("--siege-view")) StageSiege();
            if (OS.GetCmdlineUserArgs().Contains("--surrender-view")) StageSurrender();
            if (args.Contains("--replacement-check"))
            {
                var game = Simulation.New(_rules, 42, world: WorldSettings.Standard with { LocalStores = true });
                var owner = game.State.Nations[0];
                var soldier = game.State.Citizens.Values.First(c => c.Nation == 0);
                soldier.Unit = UnitKind.Infantry;
                var company = game.FormCompany(0, [soldier.Id], "River company")!;
                if (!game.Place(0, BuildingKind.Barracks, owner.Capital + new Point(-13, 0), out string error))
                    throw new InvalidOperationException(error);
                var post = game.State.Buildings.Values.Last();
                post.Progress = 1;
                game.State.RoadRevision++;
                company.ReinforcementBarracks = post.Id;
                owner.Administration.FreeWorkers = owner.Administration.DedicatedBuilders = company.ReserveWorkers = 0;
                company.Targets[UnitKind.Infantry] = 3;
                company.Targets[UnitKind.Archer] = 2;
                company.Targets[UnitKind.Scout] = 1;
                for (int i = 0; i < 65; i++) game.Advance();
                if (game.ReplacementProblem(0, company.Id, UnitKind.Archer) is string reason)
                    throw new InvalidOperationException(reason);
                Mount(game, true);
                SetSpeed(0);
                ManageCompany(company);
                Press(_overlay!, "Review replacements");
                Press(_overlay!, "Train one Archer");
                if (post.Queue.Count != 1 || company.MaintainStrength) throw new InvalidOperationException("Explicit replacement failed.");
            }
            if (args.Contains("--plot-check"))
            {
                var capital = Sim.State.Nations[0].Capital;
                Sim.DesignateHousing(0, capital + new Point(-21, -14), capital + new Point(15, 10));
                ShowHousing();
                Press(_overlay!, "Survey plots");
                Press(_overlay!, "Build here");
                if (Sim.State.Buildings.Values.All(b => b.HousingDistrict == 0)) throw new InvalidOperationException("Survey build failed.");
                ShowHousing();
                Press(_overlay!, "Survey plots");
            }
            if (args.Contains("--merge-supply-check")) StageSupplyMerge();
            if (args.Contains("--supply-view") || args.Contains("--supply-route-check") || args.Contains("--supply-map-check")) StageFieldSupply();
            if (args.Contains("--overview-check")) await StageOverviewCheck();
            if (args.Contains("--workforce-check")) StageWorkforceCheck();
            if (args.Contains("--town-life-check")) StageTownLifeCheck();
            if (args.Contains("--opening-crew-check")) VerifyOpeningStaffing();
            if (args.Contains("--group-keys-check") || args.Contains("--keyboard-layout-check"))
            {
                string initial = _shortcutFile;
                _shortcutFile = $"user://group-check-{Guid.NewGuid():N}.json";
                try
                {
                    Mount(Simulation.New(_rules, 42), true);
                    VerifyGroupKeys();
                    if (args.Contains("--keyboard-layout-check")) VerifyKeyboardLayouts();
                    ShowSpeedKeys();
                    Press(_overlay!, "Control groups");
                    if (args.Contains("--preview-azerty")) SetKeyboardLabels(AzertyExample());
                    if (args.Contains("--preview-modifier"))
                    {
                        Press(_overlay!, "Check key");
                        _Input(new InputEventKey { Pressed = true, CtrlPressed = true, PhysicalKeycode = Key.Key2,
                            KeyLabel = (Key)'é', Keycode = (Key)'é' });
                    }
                    if (args.Contains("--preview-swap"))
                    {
                        var first = _overlay!.FindChild("Group1Key", true, false);
                        Press((Control)first.GetParent(), "Bind");
                        _Input(new InputEventKey { Pressed = true, PhysicalKeycode = Key.Key2, Keycode = Key.Key2 });
                    }
                }
                finally
                {
                    File.Delete(ProjectSettings.GlobalizePath(_shortcutFile));
                    _shortcutFile = initial;
                }
            }
            if (args.Contains("--cart-check") || args.Contains("--freight-check") || args.Contains("--traffic-check") || args.Contains("--freight-map-check"))
                StageCartCheck(args.Contains("--freight-check"), args.Contains("--traffic-check"), args.Contains("--freight-map-check"));
            if (args.Contains("--evacuation-check")) StageEvacuationCheck();
            if (args.Contains("--coalition-check")) StageCoalitionCheck();
            if (args.Contains("--allied-relief-check")) StageAlliedRelief();
            if (args.Contains("--restore-seat-check")) StageCapitalRecoveryCheck();
            if (args.Contains("--family-sailing-check") || args.Contains("--journey-check")) StageFamilySailingCheck();
            if (args.Contains("--denial-check")) StageSupplyDenialCheck();
            if (args.Contains("--homecoming-check")) StageHomecomingCheck();
            if (args.Contains("--closing-check")) StageClosingCheck();
            if (args.Contains("--shelter-controls-check")) StageShelterControlsCheck();
            if (args.Contains("--community-check")) StageCommunityCheck();
            if (args.Contains("--home-lesson-check")) StageHomeLessonCheck();
            if (args.Contains("--permit-check")) StagePermitReview();
            if (args.Contains("--grain-offer")) StageGrainOffer();
            if (args.Contains("--research-load-check")) StageResearchLoadCheck();
            if (args.Contains("--departure-check") || args.Contains("--shelter-check"))
                StageDepartureCheck(args.Contains("--shelter-check"));
            if (OS.GetCmdlineUserArgs().Contains("--ration-check")) StagePersonalSupplyCheck();
            if (OS.GetCmdlineUserArgs().Contains("--construction-demo"))
            {
                StageSettlement();
                Press(_hud!.Root, "Defence");
                Press(_hud.Root, "Barracks");
            }
            if (OS.GetCmdlineUserArgs().Contains("--density-demo"))
            {
                StageSettlement();
                CyclePopulationMap();
                CyclePopulationMap();
            }
            if (OS.GetCmdlineUserArgs().Contains("--standings-demo"))
            {
                Sim.SetObservationNation(-1);
                ShowWorldStandings();
            }
            if (OS.GetCmdlineUserArgs().Contains("--successor-demo"))
                StageSuccessor(OS.GetCmdlineUserArgs().Contains("--community-detail"));
            if (OS.GetCmdlineUserArgs().Contains("--industry-demo"))
            {
                Mount(Simulation.FrontierScenario(_rules, spectator: false, negotiate: false), true);
                SetSpeed(0);
                ShowIndustry();
            }
            if (OS.GetCmdlineUserArgs().Contains("--crossing-menu")) ShowFrontierScenario();
            if (OS.GetCmdlineUserArgs().Contains("--crossing-town"))
            {
                Mount(Simulation.FrontierScenario(_rules, false, false, true), true);
                SetSpeed(0);
                var town = Sim.State.Settlements.Values.Single(t => t.Name == "Briar Crossing");
                while (Sim.Day < 32 && town.Movement is null) Sim.Advance();
                if (args.Contains("--vote-check"))
                {
                    foreach (var other in Sim.State.Settlements.Values.Where(t => t.Nation == 0 && t.Id != town.Id &&
                        t.Labour.Stage is LabourStage.Strike or LabourStage.Petition))
                        Sim.NegotiateLabourRelief(0, other.Id);
                    Sim.OrderTownFarm(0, town.Id);
                    while (Sim.Day < 45 && town.Movement?.Stage != MovementStage.Referendum) Sim.Advance();
                    if (town.Movement?.Stage != MovementStage.Referendum)
                        throw new InvalidOperationException("No referendum in the one-farm campaign.");
                }
                ShowTownDetails(town);
                if (args.Contains("--vote-check") && !_overlay!.FindChildren("*", "Label", true, false)
                        .OfType<Label>().Any(label => label.Text.StartsWith("Remaining nation ·")))
                    throw new InvalidOperationException("Missing post-vote reserve projection.");
            }
            if (OS.GetCmdlineUserArgs().Contains("--event-report"))
            {
                Mount(Simulation.FrontierScenario(_rules, spectator: true, negotiate: false), true);
                SetSpeed(0);
                while (Sim.Day < 14) Sim.Advance();
                var declaration = Sim.State.History.First(e => e.Kind == HistoricalEventKind.Diplomacy &&
                    Sim.State.Wars.ContainsKey(e.Subject) && e.Day == Sim.State.Wars[e.Subject].Since);
                ShowEventReport(declaration, ShowChronicle);
            }
            if (OS.GetCmdlineUserArgs().Contains("--shelter-check"))
                StageWeatherShelter();
            if (OS.GetCmdlineUserArgs().Contains("--forecast-demo") || OS.GetCmdlineUserArgs().Contains("--agents-demo"))
            {
                Mount(Simulation.FrontierScenario(_rules, spectator: false, negotiate: false), true);
                SetSpeed(0);
                var seat = Sim.State.Buildings.Values.First(site => site.Nation == 0 && site.Kind == BuildingKind.TownHall);
                Sim.State.Weather[1] = new WeatherIncident(1, 0, WeatherHazard.Flood, Sim.Day, Sim.Day + 2, Sim.Day + 5,
                    Sim.BuildingEntrance(seat), .25f, seat.Id);
                if (OS.GetCmdlineUserArgs().Contains("--forecast-demo")) ShowWeather();
                else ShowIntelligence(1);
            }
            if (OS.GetCmdlineUserArgs().Contains("--gathering-demo"))
            {
                Mount(Simulation.FrontierScenario(_rules, spectator: false, negotiate: false), true);
                ShowTownDetails(Sim.State.Settlements.Values.Single(town => town.Nation == 0 && town.Capital));
            }
            if (OS.GetCmdlineUserArgs().Contains("--treasury-check"))
            {
                var campaign = Simulation.New(_rules, DefaultSeed, allComputer: true);
                while (campaign.Day < 45) campaign.Advance();
                Mount(campaign, true);
                if (Sim.InspectTreasury(Sim.ObservationNation, 0) is not { Payroll: > 0, WageTax: > 0 })
                    throw new InvalidOperationException("Missing paid workforce in the treasury display check.");
                string before = Sim.Save();
                ShowPause();
                Press(_overlay!, "Treasury");
                var countries = _overlay!.FindChildren("*", "OptionButton", true, false).OfType<OptionButton>().Single();
                ChooseOption(countries, 1);
                Press(_overlay!, "Households");
                Press(_overlay!, "Back");
                countries = _overlay!.FindChildren("*", "OptionButton", true, false).OfType<OptionButton>().Single();
                if (countries.GetSelectedId() != 1 || Sim.Save() != before)
                    throw new InvalidOperationException("Treasury navigation lost the selected nation or changed its accounts.");
                ChooseOption(countries, 0);
                GD.Print("Verified treasury payroll, spectator choice, household navigation and read-only accounts.");
            }
            if (OS.GetCmdlineUserArgs().Contains("--mediation-demo")) StageMediation(false);
            if (OS.GetCmdlineUserArgs().Contains("--negotiation-demo") || OS.GetCmdlineUserArgs().Contains("--economy-demo"))
            {
                Mount(Simulation.FrontierScenario(_rules, spectator: false, negotiate: true), true);
                if (OS.GetCmdlineUserArgs().Contains("--economy-demo")) ShowEconomy();
                else ShowEmbassy(1);
            }
        }
        if (args.Contains("--showcase") && _hud is not null)
        {
            _hud.Root.Hide();
            _view.ShowSettlementSigns = false;
            Soldiers.Clear();
            Workers.Clear();
            if (args.Contains("--settlement"))
            {
                Camera.Zoom(1.21f);
                Camera.Focus(Sim.State.Nations[0].Capital + new Point(-1, 1.6f), true);
                Camera.Animate(1, Vector2.Zero, .16f);
            }
        }
        for (int i = 0; i < 24; i++)
            await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        if (args.Contains("--vote-check"))
        {
            var vote = _overlay!.FindChildren("*", "Button", true, false).OfType<Button>()
                .Where(b => b.Text is "Recognise independence" or "Reject the referendum").ToArray();
            var panel = _overlay.FindChildren("*", "ScrollContainer", true, false).OfType<ScrollContainer>()
                .FirstOrDefault(s => vote.Length == 2 && vote.All(b => s.IsAncestorOf(b)));
            if (panel is null || vote.Any(b => !b.IsVisibleInTree() || !panel.GetGlobalRect().Encloses(b.GetGlobalRect())))
            {
                GD.PushError("The referendum actions were clipped.");
                GetTree().Quit(1);
                return;
            }
            GD.Print("Both referendum actions are visible.");
        }
        using var image = GetViewport().GetTexture().GetImage();
        if (expected.HasValue && image.GetSize() != expected.Value)
        {
            GD.PushError($"Expected {expected.Value} but captured {image.GetSize()}.");
            GetTree().Quit(1);
            return;
        }
        GD.Print($"Captured viewport {image.GetSize()}.");
        string output = OS.GetCmdlineUserArgs().FirstOrDefault(arg => arg.StartsWith("--output="))?[9..]
            ?? ProjectSettings.GlobalizePath("user://sovereign-render.png");
        var status = output.EndsWith(".jpg",StringComparison.OrdinalIgnoreCase)?image.SaveJpg(output,.88f):image.SavePng(output);
        GD.Print($"Render capture: {status} {output}");
        if (status == Error.Ok && args.Contains("--motion"))
        {
            try { await CaptureMotion(args, actors, System.IO.Path.ChangeExtension(output, ".webp")); }
            catch (Exception ex) { GD.PushError(ex.ToString()); status = Error.Failed; }
        }
        await DrainTestAudio();
        GetTree().Quit(status == Error.Ok ? 0 : 1);
    }

    private async System.Threading.Tasks.Task DrainTestAudio()
    {
        SetProcess(false);
        _audio?.Stop();
        _music?.Stop();
        // Playback is retired by the mixer on a separate clock. A frame
        // timer can include time spent saving the screenshot before Stop.
        var drain = System.Diagnostics.Stopwatch.StartNew();
        while (drain.ElapsedMilliseconds < 350)
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
    }

    private void StageCartCheck(bool panel, bool traffic, bool map)
    {
        var game = Simulation.New(_rules, 42, world: new WorldSettings(LocalStores: true));
        foreach (var country in game.State.Nations) country.Computer = false;
        var depot = game.State.Buildings.Values.Single(b => b.Nation == 0);
        var driver = game.State.Citizens.Values.First(c => c.Nation == 0 && c.Id != game.State.Nations[0].Leader?.Citizen);
        var position = depot.Position + new Point(-16, 10);
        if (!game.Place(0, BuildingKind.Warehouse, position, out var reason)) throw new InvalidOperationException(reason);
        var receiver = game.At(position)!;
        receiver.Progress = 1;
        game.State.RoadRevision++;
        if (!panel)
        {
            if (game.AssignFreightRoute(0, [driver.Id], [
                new FreightStop(depot.Id, receiver.Id, Sovereign.Core.Resource.Wood, 5, 28, 2),
                new FreightStop(depot.Id, receiver.Id, Sovereign.Core.Resource.Stone, 5, 30)], true) != 1)
                throw new InvalidOperationException("Cart assignment failed.");
            for (int i = 0; i < _rules.TickRate * 25 && !(driver.CartInUse && driver.Position.DistanceTo(depot.Position) > 9); i++)
                game.Advance();
            if (traffic || map)
                for (int i = 0; i < _rules.TickRate * 50 && !(driver.Freight?.Receipts is not null && driver.CartInUse && driver.Moving); i++)
                    game.Advance();
            if (!driver.CartInUse || (traffic || map) && driver.Freight?.Receipts is null)
                throw new InvalidOperationException("Cart did not depart.");
        }
        Mount(game, true);
        SetSpeed(0);
        Workers.Add(driver.Id);
        Camera.Focus(driver.Position, true);
        Camera.Zoom(map ? 5 : 20);
        if (panel) ShowFreight();
        if (traffic) ShowFreightTraffic();
        if (map) TraceOrders([driver]);
    }

    private void StageSupplyMerge()
    {
        var game = Simulation.New(_rules, 42, world: new WorldSettings(LocalStores: true));
        var hall = game.State.Buildings.Values.Single(b => b.Nation == 0 && b.Kind == BuildingKind.TownHall);
        var team = game.IdleWorkers(0).ToArray();
        foreach (var guard in team.Take(2))
        {
            guard.Unit = UnitKind.Infantry;
            guard.Position = guard.OrderPoint = hall.Position + new Point(33, guard.Id);
            guard.Order = Order.Hold;
            guard.Rations = 0;
        }
        var first = game.FormCompany(0, [team[0].Id], "Ridge watch")!;
        var second = game.FormCompany(0, [team[1].Id], "Eastern guard")!;
        var driver = team[2];
        game.SetAutomaticSupply(first, true);
        game.SetAutomaticSupply(second, true);
        driver.Position = game.BuildingEntrance(hall);
        game.AssignCompanySupply(0, [driver.Id], hall.Id, first.Id, automatic: true);
        for (int i = 0; i < _rules.TickRate * 6 && driver.Cargo <= 0; i++) game.Advance();
        Mount(game, true);
        SetSpeed(0);
        string prior = Sim.Save();
        ConfirmCompanyChange(first, true);
        var box = _overlay!.FindChildren("*", "CheckBox", true, false).OfType<CheckBox>()
            .Single(c => c.Text.Contains("incoming automatic"));
        if (box.Disabled || !box.ButtonPressed) throw new InvalidOperationException("Missing ration transfer");
        box.ButtonPressed = false;
        box.ButtonPressed = true;
        if (prior != Sim.Save()) throw new InvalidOperationException("The merge preview changed a company");
        Press(_overlay!, "Merge and archive");
        if (!first.Archived || driver.Resupply?.Company != second.Id || driver.Cargo <= 0)
            throw new InvalidOperationException("Supply merge did not retain the delivery");
        GD.Print("Confirmed merge and archived source without losing the paid delivery.");
    }

    private void StageFieldSupply()
    {
        var game = Simulation.New(_rules, 42, world: new WorldSettings(LocalStores: true, Diplomacy: true));
        var guards = game.State.Citizens.Values.Where(c => c.Nation == 0).Take(2).ToArray();
        for (int i = 0; i < guards.Length; i++)
        {
            guards[i].Unit = UnitKind.Infantry;
            guards[i].Position = game.State.Nations[0].Capital + new Point(i * 2, 18);
            guards[i].Stance = SoldierStance.Passive;
            guards[i].Order = Order.Hold;
            guards[i].Rations = i * _rules.Meal;
        }
        var company = game.FormCompany(0, guards.Select(c => c.Id), "Ridge watch")!;
        while (game.Day < 5) game.Advance();
        var runner = game.State.Citizens.Values.First(c => c.Nation == 0 && c.Unit is null && c.Cargo == 0 && c.Adult);
        var hall = game.State.Buildings.Values.First(b => b.Nation == 0 && b.Kind == BuildingKind.TownHall);
        if (game.AssignCompanySupply(0, [runner.Id], hall.Id, company.Id) != 1)
            throw new InvalidOperationException("Could not assign a carrier to the supply panel.");
        guards[0].Stance = SoldierStance.Defend;
        guards[1].Unit = UnitKind.Archer;
        guards[1].ShotsUsed = Simulation.Quiver;
        guards[1].EquipmentWear = 58;
        bool handoff = OS.GetCmdlineUserArgs().Contains("--handoff-check");
        if (handoff)
            for (int i = 0; i < _rules.TickRate * 8 && game.NextRations(0, company.Id) == null; i++)
                game.Advance();
        Mount(game, true);
        SetSpeed(0);
        Soldiers.Add(guards[0].Id);
        Camera.Focus(guards[0].Position, true);
        ShowCompanySupply(company);
        Press(_overlay!, "Auto-resupply off");
        Press(_overlay!, "Pin selected depot");
        if (!company.AutoResupply || company.PreferredFoodDepot == 0 ||
            !_overlay!.FindChildren("*", "Label", true, false).OfType<Label>().Any(label => label.Text.Contains("Critical")))
            throw new InvalidOperationException("The supply panel lost the readiness warning or depot assignment.");
        if (handoff)
        {
            var before = Sim.Save();
            Press(_overlay!, "Locate carrier");
            if (_overlay != null || Sim.NextRations(0, company.Id)?.Carrier != runner.Id || Sim.Save() != before)
                throw new InvalidOperationException("Locating the supply runner changed an order or left the panel open.");
            GD.Print("Verified current delivery, arrival estimate and carrier focus.");
            ShowCompanySupply(company);
            return;
        }
        if (OS.GetCmdlineUserArgs().Any(a => a is "--supply-route-check" or "--supply-map-check"))
        {
            var before = Sim.Save();
            Press(_overlay!, "Review supply route");
            Press(_overlay!, "Trace plan");
            if (_view.TracedSupply?.Path.Length is not > 1 || before != Sim.Save())
                throw new InvalidOperationException("The planned route must be visible without issuing an order.");
            GD.Print("Verified depot, route preview and map without changing the simulation.");
            if (OS.GetCmdlineUserArgs().Contains("--supply-route-check"))
                ShowCompanyRoute(company, company.PreferredFoodDepot);
            return;
        }
        Press(_overlay!, "Escort carrier");
        if (guards[0].Order != Order.Escort || guards[0].Objective?.Id != runner.Id)
            throw new InvalidOperationException("The selected guard did not follow the company carrier.");
        if (!_overlay!.FindChildren("*", "Button", true, false).OfType<Button>().Any(b => b.Text == "Trace wood") ||
            !_overlay.FindChildren("*", "Button", true, false).OfType<Button>().Any(b => b.Text == "Trace tools"))
            throw new InvalidOperationException("Missing equipment and ammunition guidance.");
        GD.Print("Field supply verified critical warning, auto-resupply, pinned depot, carrier escort and kit shortages.");
    }

    private void StageSurrender()
    {
        var game = Simulation.New(_rules, 42, world: new WorldSettings(Diplomacy: true));
        game.State.Nations[1].Computer = false;
        var town = game.State.Settlements.Values.Single(t => t.Capital && t.Nation == 1);
        int line = -1;
        foreach (var person in game.State.Citizens.Values.Where(p => p.Nation == 0).Take(3))
        {
            person.Unit = UnitKind.Infantry;
            person.Stance = SoldierStance.Passive;
            person.Position = town.Center + new Point(line++ * 1.6f, 8);
        }
        if (game.DeclareWar(0, 1, "Gate exercise") is string problem) throw new InvalidOperationException(problem);
        while (game.Day < 3) game.Advance();
        Mount(game, true);
        SetSpeed(0);
        Camera.Focus(town.Center, true);
        ShowTownDetails(town);
        if (!_overlay!.FindChildren("*", "Label", true, false).OfType<Label>().Any(label =>
            label.Text.Contains("2/3 days held") && label.Text.Contains("3 ready")))
            throw new InvalidOperationException("The siege panel should show actual control and readiness.");
        Press(_overlay!, "Demand surrender");
        var demand = game.State.DiplomaticOffers.Values.Single(o => o.SettlementTerms is { Surrender: true });
        if (!_overlay!.FindChildren("*", "Label", true, false).OfType<Label>().Any(label => label.Text.Contains("Ownership stays")))
            throw new InvalidOperationException("A capital's terms must explain the limits of surrender.");
        GD.Print($"Surrender verified for {town.Name} with offer #{demand.Id}.");
    }

    private void StageSiege()
    {
        var stage = Simulation.New(_rules, 42);
        var nation = stage.State.Nations[0];
        var gate = nation.Capital + new Point(0, 11);
        if (!stage.Place(0, BuildingKind.Barracks, nation.Capital + new Point(-13, 0), out var problem))
            throw new InvalidOperationException(problem);
        var yard = stage.State.Buildings.Values.Last();
        yard.Progress = 1;
        int target = 0;
        for (int i = -3; i <= 3; i++)
        {
            if (!stage.Place(0, i == 0 ? BuildingKind.Gate : BuildingKind.Wall, gate + new Point(i * Simulation.WallSpacing, 0), out problem))
                throw new InvalidOperationException(problem);
            var site = stage.State.Buildings.Values.Last();
            site.Progress = 1;
            site.Health = stage.Rules.Buildings[site.Kind].Health;
            site.GateClosed = i == 0;
            if (i == 0) target = site.Id;
        }
        foreach (var section in stage.State.Buildings.Values.Where(b => Simulation.IsRampart(b.Kind)))
            section.Nation = 1;
        stage.State.RoadRevision++;
        var squad = stage.State.Citizens.Values.Where(c => c.Nation == 0).OrderBy(c => c.Id).Take(2).ToArray();
        for (int i = 0; i < squad.Length; i++)
        {
            squad[i].Unit = UnitKind.Infantry;
            squad[i].Stance = SoldierStance.Advance;
            squad[i].Position = stage.BuildingEntrance(yard) + new Point(i, 1);
        }
        nation.Stock[(int)Sovereign.Core.Resource.Iron] = 10;
        var company = stage.FormCompany(0, squad.Select(c => c.Id), "Gate guard")!;
        Mount(stage, true);
        SetSpeed(0);
        ManageCompany(company);
        Press(_overlay!, "Equip battering ram");
        if (squad[0].RamBlows != Simulation.RamLife ||
            !_overlay!.FindChildren("*", "Label", true, false).OfType<Label>().Any(label => label.Text.Contains("blows left")))
            throw new InvalidOperationException("The company panel did not equip a ram.");
        CloseOverlay();
        for (int i = 0; i < squad.Length; i++)
            squad[i].Position = gate + new Point(i * 2.8f - 1.4f, 6);
        if (stage.Command(0, company.Members, Order.Focus, gate, Formation.Line, objective: new FieldTarget(target, 1, true)) != 2)
            throw new InvalidOperationException("Cannot order the company to the gate.");
        for (int tick = 0; tick < 48 && squad[0].RamBlows == Simulation.RamLife; tick++) stage.Advance();
        if (squad[0].RamBlows == Simulation.RamLife) throw new InvalidOperationException("No ram impact.");
        Camera.Focus(gate + new Point(0, 1), true);
        Camera.Zoom(20);
        Camera.Animate(1, Vector2.Zero, 0);
        Soldiers.Add(squad[0].Id);
        GD.Print($"Siege crew verified company equipment and a gate strike with {squad[0].RamBlows} blows left.");
    }

    private void StageIslandVoyage()
    {
        var game = Simulation.New(_rules, 42, world: new WorldSettings(Reconnaissance: true,
            LocalStores: true, Diplomacy: true, Geography: Geography.Archipelago), allComputer: true);
        while (game.Day < 100 && game.State.Nations[1].Expedition is not { Sailed: true, Returning: false }) game.Advance();
        var plan = game.State.Nations[1].Expedition ?? throw new InvalidOperationException("No island voyage");
        var ship = game.State.Vessels[plan.Ship];
        Mount(game, true);
        SetSpeed(0);
        Camera.Focus(ship.Position, true);
        ShowSettlements();
        if (!Spectating || !ship.Moving || ship.Passengers.Length < 2)
            throw new InvalidOperationException("Expected a loaded transport under sail");
        GD.Print($"Island voyage verified on day {game.Day} with {ship.Passengers.Length} settlers.");
    }

    private void StageFieldOrders()
    {
        SetSpeed(0);
        ClearSelection();
        var people = Sim.State.Citizens.Values.Where(c => c.Nation == 0).Take(2).ToArray();
        var guard = people[0];
        var protectedWorker = people[1];
        var enemy = Sim.State.Citizens.Values.First(c => c.Nation == 1);
        Point start = Sim.State.Nations[0].Capital + new Point(12, 0);
        guard.Unit = UnitKind.Infantry;
        guard.Stance = SoldierStance.Advance;
        guard.Position = start;
        protectedWorker.Position = start + new Point(0, 4);
        enemy.Unit = UnitKind.Infantry;
        enemy.Position = start + new Point(0, -4);
        Camera.Focus(start, true);
        Soldiers.Add(guard.Id);
        ShowSelectedOrders();
        Press(_overlay!, "Escort or focus");
        MouseButtonInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true,
            Position = Camera.UnprojectPosition(_view.PersonPoint(protectedWorker)) });
        if (guard.Objective?.Id != protectedWorker.Id || guard.Order != Order.Escort)
            throw new InvalidOperationException("Orders panel did not target a visible worker.");
        MouseButtonInput(new InputEventMouseButton { ButtonIndex = MouseButton.Right, Pressed = true,
            CtrlPressed = true, Position = Camera.UnprojectPosition(_view.PersonPoint(enemy)) });
        if (guard.Objective?.Id != enemy.Id || guard.Order != Order.Focus)
            throw new InvalidOperationException("Control-click did not focus the enemy.");
        MouseButtonInput(new InputEventMouseButton { ButtonIndex = MouseButton.Right, Pressed = true, ShiftPressed = true,
            CtrlPressed = true, Position = Camera.UnprojectPosition(_view.PersonPoint(protectedWorker)) });
        if (guard.Orders.Single().Objective?.Id != protectedWorker.Id || guard.Order != Order.Focus)
            throw new InvalidOperationException("Control-shift-click did not queue the escort.");
        ShowSelectedOrders();
        GD.Print("Field commands verified selection, mouse shortcuts and queued orders.");
    }

    private void StageExile()
    {
        var stage = Simulation.New(_rules, 42, world: WorldSettings.Standard with { Diplomacy = true });
        foreach (var nation in stage.State.Nations)
        {
            nation.Computer = false;
            nation.ConstructionAutomation = false;
        }
        var offer = stage.ProposeTreaty(0, 1, TreatyKind.DefensiveAlliance, 24).Offer;
        if (offer is null || stage.AnswerTreaty(1, offer.Id, true) is not null)
            throw new InvalidOperationException("The host must consent before recognising an exiled government.");
        stage.State.Buildings.Values.First(b => b.Nation == 0 && b.Kind == BuildingKind.TownHall).Progress = .5f;
        for (int i = 0; i < _rules.TickRate * _rules.SecondsPerDay * 10; i++) stage.Advance();
        Mount(stage, true);
        SetSpeed(0);
        bool HasText(string phrase) => _overlay!.FindChildren("*", "Label", true, false).OfType<Label>()
            .Any(label => label.Text.Contains(phrase));
        ShowCampaignResult();
        if (!HasText("Recognised in exile")) throw new InvalidOperationException("Missing diplomatic seat in campaign results.");
        ShowAtlas();
        if (!HasText("In exile")) throw new InvalidOperationException("The atlas did not record the host nation.");
        GD.Print("Exile verified in campaign results and historical atlas.");
        if (OS.GetCmdlineUserArgs().Contains("--evacuate"))
        {
            ShowCampaignResult();
            Press(_overlay!, "Evacuate leader");
            if (!HasText("travelling to")) throw new InvalidOperationException("Missing court journey in campaign results.");
            Press(_overlay!, "End journey");
            Press(_overlay!, "Evacuate leader");
            if (!HasText("travelling to")) throw new InvalidOperationException("Could not resume court travel.");
            GD.Print("Court travel verified in campaign results.");
        }
    }

    private void StageBiography()
    {
        StageBattleHistory();
        int id = Sim.State.Citizens.Values.First(c => c.Nation == 0 && c.Unit is not null).Id;
        OpenRegister($"#{id}", 3, 0);
        Press(_overlay!, "Biography");
        Press(_overlay!, "Family tree");
        Press(_overlay!, "Military service");
        Press(_overlay!, "Engagement");
        Press(_overlay!, "Commander biography");
        Press(_overlay!, "Military service");
        if (!_overlay!.FindChildren("*", "Button", true, false).OfType<Button>().Any(b => b.Text == "Engagement"))
            throw new InvalidOperationException("Missing service record link");
        GD.Print("Biography verified service, register search, family tab, field engagement and commander.");
    }

    private void StageBattleHistory()
    {
        var soldier = Sim.State.Citizens.Values.First(c => c.Nation == 0);
        var enemy = Sim.State.Citizens.Values.First(c => c.Nation == 1);
        Point clearing = Sim.State.Nations[0].Capital + new Point(9, 4);
        soldier.Unit = UnitKind.Infantry;
        soldier.Position = clearing;
        enemy.Unit = UnitKind.Archer;
        enemy.Health = 1;
        enemy.Position = clearing + new Point(.60f, 0);
        Sim.FormCompany(0, [soldier.Id], "Capital Guard");
        for (int i = 0; i < Sim.Rules.TickRate * 10; i++) Sim.Advance();
        Camera.Focus(clearing, true);
        Camera.Zoom(6);
        ShowEngagement(Sim.State.Battles.Values.First());
    }

    private void StageSuccessor(bool showCommunity)
    {
        var stage = Simulation.FrontierScenario(_rules, spectator: true, negotiate: true);
        Mount(stage, true);
        SetSpeed(0);
        var frontier = stage.State.Settlements.Values.Single(town => town.Name == "Briar Crossing");
        for (int i = 0; i < _rules.TickRate * _rules.SecondsPerDay * 6; i++) stage.Advance();
        var voters = stage.State.Citizens.Values.Where(person => person.Adult && person.Health > 0 &&
            stage.State.Buildings.TryGetValue(person.Home, out var home) && home.Settlement == frontier.Id).ToArray();
        var spokesperson = voters.First();
        frontier.Movement = new RegionalMovement(spokesperson.Id, spokesperson.PersonalName, stage.Day, stage.Day,
            voters.Length - 1, voters.Length, MovementStage.Referendum);
        if (stage.RecogniseIndependence(frontier.Nation, frontier.Id) is string problem)
            throw new InvalidOperationException($"The staged successor could not be recognised. {problem}");
        Camera.Focus(frontier.Center, true);
        Camera.Zoom(6);
        if (showCommunity) ShowTownDetails(frontier);
        else
        {
            for (int i = 0; i < _rules.TickRate * _rules.SecondsPerDay * 11 &&
                stage.State.Atlas[^1].Nations.Length < stage.State.Nations.Count; i++) stage.Advance();
            ShowWorldStandings();
        }
    }

    private void StageHarbour()
    {
        Point capital = Sim.State.Nations[0].Capital;
        Point at = Enumerable.Range(0, 1200).Select(i => capital + Point.Polar(i * 2.399963f, 7 + MathF.Sqrt(i) * 1.9f))
            .First(candidate => Sim.PlacementProblem(0, BuildingKind.Dock, candidate) is null);
        if (!Sim.Place(0, BuildingKind.Dock, at, out _) || Sim.Berth(at) is not Point berth)
            throw new InvalidOperationException("No berth for the harbour render fixture.");
        var dock = Sim.At(at)!;
        dock.Progress = 1;
        Sim.State.RoadRevision++;
        var crew = Sim.State.Citizens.Values.Where(c => c.Nation == 0).Take(2).ToArray();
        var transport = OS.GetCmdlineUserArgs().Contains("--raid") ? VesselKind.TroopTransport : VesselKind.CargoShip;
        var vessel = new Vessel { Id = Sim.State.NextId++, Nation = 0, Kind = transport, Position = berth,
            Health = Sim.Rules.Vessels[transport].Health, HomePort = dock.Id, Crew = crew.Select(c => c.Id).ToArray() };
        foreach (var sailor in crew) sailor.Embarked = vessel.Id;
        Sim.State.Vessels.Add(vessel.Id, vessel);
        Camera.Focus(Point.Lerp(at, berth, .42f), true);
        Camera.Zoom(8);
        SetSpeed(0);
        _hud!.Root.Hide();
        if (OS.GetCmdlineUserArgs().Contains("--escort"))
        {
            var kind = OS.GetCmdlineUserArgs().Contains("--boarding") ? VesselKind.Warship : VesselKind.Escort;
            var hull = Sim.Rules.Vessels[kind];
            var guard = new Vessel { Id = Sim.State.NextId++, Nation = 0, Kind = kind, Position = berth,
                Health = hull.Health, HomePort = dock.Id, Crew = Sim.State.Citizens.Values.Where(p => p.Nation == 0 &&
                    p.Embarked == 0).Take(hull.Crew).Select(p => p.Id).ToArray() };
            foreach (int id in guard.Crew) Sim.State.Citizens[id].Embarked = guard.Id;
            Sim.State.Vessels.Add(guard.Id, guard);
            ShowFleet(dock.Id);
            Press(_overlay!, "Avoid patrols off");
            if (!vessel.AvoidPatrols) throw new InvalidOperationException("Fleet failed to toggle safe passage.");
            if (transport == VesselKind.TroopTransport)
            {
                Press(_overlay!, "Raid port");
                Press(_overlay!, "Pick up soldiers");
                GD.Print("Fleet verified raid and shore pickup controls.");
            }
            GD.Print("Fleet verified patrol avoidance for a transport.");
            if (kind == VesselKind.Warship)
            {
                Press(_overlay!, "Boarding off");
                if (!guard.TakePrizes) throw new InvalidOperationException("Could not arm the boarding party.");
                Press(_overlay!, "Boarding on");
                if (guard.TakePrizes) throw new InvalidOperationException("Could not stand down the boarding party.");
                Press(_overlay!, "Boarding off");
                if (guard.Crew.Length < hull.Crew)
                {
                    int relief = vessel.Crew.First(id => Sim.State.Nations[0].Leader?.Citizen != id);
                    vessel.Crew = vessel.Crew.Where(id => id != relief).ToArray();
                    guard.Passengers = [relief];
                    Sim.State.Citizens[relief].Embarked = guard.Id;
                    ShowFleet(dock.Id);
                    Press(_overlay!, "Crew from passengers");
                    if (!guard.Crew.Contains(relief) || guard.Passengers.Length > 0)
                        throw new InvalidOperationException("The boarding crew could not be replenished.");
                }
                GD.Print("Boarding verified warship controls.");
            }
            Press(_overlay!, "Escort");
            if (guard.Escort?.Ship != vessel.Id) throw new InvalidOperationException("Fleet controls failed to issue escort orders.");
            Press(_overlay!, "Stand down");
            if (guard.Escort is not null) throw new InvalidOperationException("Fleet controls failed to end escort orders.");
            Press(_overlay!, "Escort");
            Press(_overlay!, "Patrol");
            if (!_planningSeaPatrol || _selectedVessel != guard.Id || guard.Escort?.Ship != vessel.Id)
                throw new InvalidOperationException("Choosing a patrol point must preserve the current escort until confirmed.");
            ClearSelection();
            var patrolEnd = Enumerable.Range(0, 64).Select(i => berth + Point.Polar(i * 2.399963f, 12))
                .First(p => Sim.Water.Route(berth, p).Count > 0);
            if (Sim.OrderSeaPatrol(0, guard.Id, patrolEnd) is not null || guard.Escort is not null)
                throw new InvalidOperationException("A valid patrol should replace the escort.");
            ShowFleet(dock.Id);
            Press(_overlay!, "End patrol");
            if (guard.Patrolling || guard.Moving) throw new InvalidOperationException("End patrol failed.");
            Press(_overlay!, "Escort");
            GD.Print("Fleet controls verified escort, patrol and stand down orders.");
            if (OS.GetCmdlineUserArgs().Contains("--rescue"))
            {
                vessel.Health = 0;
                for (int i = 0; i < Sim.Rules.TickRate && Sim.State.Vessels.ContainsKey(vessel.Id); i++) Sim.Advance();
                ShowFleet(dock.Id);
                if (Sim.SurvivorsAboard(guard) != 2 ||
                    !_overlay!.FindChildren("*", "Label", true, false).OfType<Label>().Any(label => label.Text.Contains("Rescued aboard")))
                    throw new InvalidOperationException("The fleet list did not show the two rescued sailors.");
                GD.Print("Sea rescue verified after losing a guarded ship.");
            }
        }
    }

    private void StageRailway()
    {
        var nation = Sim.State.Nations[0];
        var capital = nation.Capital;
        nation.Stock[(int)Sovereign.Core.Resource.Gold] += 200;
        nation.Research.Completed.UnionWith(["rail-engineering", "charcoal-ovens", "steelmaking"]);
        var first = Stage(BuildingKind.FreightStation, capital + new Point(-17, 11));
        var second = Stage(BuildingKind.FreightStation, capital + new Point(11, 11));
        Stage(BuildingKind.CharcoalKiln, capital + new Point(-5, -10));
        Stage(BuildingKind.Foundry, capital + new Point(9, -10));
        first.Inventory = new float[Nation.ResourceCount];
        foreach (var kind in new[] { Sovereign.Core.Resource.Tools, Sovereign.Core.Resource.Steel })
        {
            first.Inventory[(int)kind] = 100;
            nation.Stock[(int)kind] += 100;
        }
        string? issue = Sim.BuildRail(0, first.Id, second.Id);
        if (issue is not null) throw new InvalidOperationException($"Rail render fixture: {issue}");
        var line = Sim.State.Railways.Values.Single();
        line.Construction = 1;
        Sim.CommissionTrain(0, line.Id, Sovereign.Core.Resource.Steel, 10);
        var train = Sim.State.Trains.Values.Single();
        if (OS.GetCmdlineUserArgs().Contains("--coach"))
        {
            var problem = Sim.AttachCoach(0, train.Id);
            if (problem is not null) throw new InvalidOperationException(problem);
        }
        if (OS.GetCmdlineUserArgs().Contains("--rail-diversion"))
        {
            var bypass = Stage(BuildingKind.FreightStation, capital + new Point(-3, 24));
            string? routeIssue = Sim.BuildRail(0, first.Id, bypass.Id) ?? Sim.BuildRail(0, bypass.Id, second.Id);
            if (routeIssue is not null) throw new InvalidOperationException(routeIssue);
            foreach (var track in Sim.State.Railways.Values) track.Construction = 1;
            line.Health = 12;
            if (Sim.DispatchTrack(line)?.Via != bypass.Id) throw new InvalidOperationException("Missing rail diversion");
        }
        train.Distance = line.Length * .55f;
        Camera.Focus(capital + new Point(-1, 2), true);
        Camera.Zoom(6);
        SetSpeed(0);
        if (OS.GetCmdlineUserArgs().Contains("--repair-supplies-check"))
        {
            var store = Stage(BuildingKind.Warehouse, capital + new Point(23, -4));
            int tools = (int)Sovereign.Core.Resource.Tools;
            store.Inventory ??= new float[Nation.ResourceCount];
            store.Inventory[tools] += first.Inventory[tools];
            first.Inventory[tools] = 0;
            line.Health = 18;
            var before = Sim.Save();
            ShowRailways();
            if (Sim.RepairSupplies(0, line.Id)?.Load?.Origin != store.Id || Sim.Save() != before)
                throw new InvalidOperationException("Unexpected repair preview.");
            Press(_overlay!, "Bring supplies");
            for (int i = 0; i < 8; i++) Sim.Advance();
            if (Sim.RepairSupplies(0, line.Id) is not { Carrier: > 0, Load: null } || line.Health != 18)
                throw new InvalidOperationException("Expected one real delivery before station repairs.");
            Press(_overlay!, "Follow carrier");
            ShowRailways();
            GD.Print("Verified local repair quote, requesting supplies and following the carrier.");
            return;
        }
        if (OS.GetCmdlineUserArgs().Contains("--station-links-check"))
        {
            StageStationLinks(train, second);
            return;
        }
        if (OS.GetCmdlineUserArgs().Contains("--export-rail-check"))
        {
            StageExportRail(line, train, second);
            return;
        }
        if (OS.GetCmdlineUserArgs().Contains("--timetable-check"))
        {
            StageRailSchedule(train);
            return;
        }
        if (OS.GetCmdlineUserArgs().Contains("--coach-panel"))
        {
            train.Distance = 0;
            ShowRailways();
            return;
        }
        _hud!.Root.Hide();

        Building Stage(BuildingKind kind, Point near)
        {
            for (int i = 0; i < 100; i++)
            {
                Point at = near + Point.Polar(i * 2.399963f, MathF.Sqrt(i) * .83f);
                if (!Sim.Place(0, kind, at, out _)) continue;
                var building = Sim.At(at)!;
                building.Progress = 1;
                Sim.State.RoadRevision++;
                return building;
            }
            throw new InvalidOperationException($"No render position for {kind}.");
        }
    }

    private Citizen[] StageWorkers()
    {
        SetSpeed(0);
        _hud!.Root.Hide();
        Point focus = Sim.State.Nations[0].Capital + new Point(-16, 2);
        Camera.Focus(focus, true);
        Camera.Zoom(20);
        var crew = Sim.State.Citizens.Values.Where(c => c.Nation == 0).Take(5).ToArray();
        Sovereign.Core.Resource[] goods = [Sovereign.Core.Resource.Wood, Sovereign.Core.Resource.Stone, Sovereign.Core.Resource.Food];
        for (int i = 0; i < crew.Length; i++)
        {
            var worker = crew[i];
            worker.Position = focus + new Point((i - 2) * 2.6f, 0);
            worker.Unit = null;
            worker.Workplace = 0;
            worker.Activity = i < 3 ? Activity.Gathering : i == 3 ? Activity.Building : Activity.Hauling;
            worker.GatherTarget = i < 3 ? new GatherSource(goods[i], worker.Position + new Point(-1, 1), 1) : null;
            worker.Cargo = i == 4 ? 5 : 0;
            worker.CargoKind = Sovereign.Core.Resource.Food;
        }
        return crew;
    }

    private void VerifyWorkerAnimation()
    {
        // This is a disposable smoke campaign. Never mutate the save under test.
        Mount(Simulation.New(_rules, DefaultSeed), true);
        var crew = StageWorkers();
        var units = _view.Units;
        var contacts = new HashSet<GameCue>();
        int steps = 0;
        units.Impact += (cue, _, _, _) => contacts.Add(cue);
        units.Footfall += _ => steps++;
        for (int i = 0; i < 36; i++)
        {
            crew[4].Position += new Point(0, .11f);
            units.Render(1 / 30f, 1, Camera, 3, false, false);
        }
        if (!contacts.SetEquals([GameCue.Hammer, GameCue.Wood, GameCue.Stone, GameCue.Food]) || steps == 0)
            throw new InvalidOperationException("Missing worker impact or footstep.");
        contacts.Clear();
        steps = 0;
        Point held = units.At(crew[4]);
        for (int i = 0; i < 40; i++) units.Render(1 / 30f, 0, Camera, 3, false, false);
        if (contacts.Count != 0 || steps != 0 || units.At(crew[4]) != held)
            throw new InvalidOperationException("A paused worker moved or made a sound.");
        // Emulate a single movement tick sampled at four render frames.
        // The feet and torso must travel evenly, and a pause must hold the
        // in-between pose instead of jumping to the simulation destination.
        units.Render(Sim.Step, 1, Camera, 3, false, false);
        Point start = crew[4].Position;
        var walk = new Point(.34f, .17f);
        crew[4].Position += walk;
        string saved = Sim.Save();
        for (int frame = 1; frame <= 4; frame++)
        {
            units.Render(Sim.Step / 4, 1, Camera, 3, false, false);
            Point expected = start + walk * (frame * .25f);
            if (units.At(crew[4]).DistanceTo(expected) > .0001f)
                throw new InvalidOperationException("Uneven worker interpolation between ticks.");
            units.Render(.08f, 0, Camera, 3, false, false);
            if (units.At(crew[4]).DistanceTo(expected) > .0001f)
                throw new InvalidOperationException("Paused movement advanced between ticks.");
        }
        if (Sim.Save() != saved) throw new InvalidOperationException("Animation changed campaign data.");
        GD.Print("Worker interpolation verified four frame samples, mid-step pause and unchanged campaign data.");
        foreach (var reply in Enum.GetValues<Reply>())
            foreach (var speaker in new[] { 1, 2, 3 })
                for (int i = 0; i < 3; i++)
                    if (!_audio!.CitizenReply(speaker, reply)) throw new InvalidOperationException($"Missing {reply} reply.");
        GD.Print("Worker animation smoke verified contacts, footsteps, pause and all three citizen voice sets.");
    }

    private Citizen[] StageCombat(string? kit = null)
    {
        var crew = StageWorkers();
        Point center = Camera.FocusPoint;
        UnitKind[] roles = [UnitKind.Archer, UnitKind.Infantry, UnitKind.Infantry, UnitKind.Scout, UnitKind.FlagBearer];
        Point[] offsets = [new(-5, -1), new(-1.9f, 1.4f), new(.1f, 1.4f), new(1.7f, .55f), new(4, -1)];
        for (int i = 0; i < crew.Length; i++)
        {
            var soldier = crew[i];
            soldier.Unit = roles[i];
            if (i == 0 && kit != null) soldier.Kit = new() { Equipped = kit };
            soldier.Nation = i is 2 or 4 ? 1 : 0;
            soldier.Cargo = 0;
            soldier.GatherTarget = null;
            soldier.Activity = i == 4 ? Activity.Guarding : Activity.Fighting;
            soldier.Position = center + offsets[i];
            soldier.CombatAim = center + offsets[i == 2 ? 1 : 2];
        }
        for (int i = 0; i < 12; i++) CombatFrame(1 / 30f);
        StageStrikes(crew, [0, 2, 3]);
        return crew;
    }

    private void StageStrikes(Citizen[] crew, int[] attackers)
    {
        foreach (int i in attackers)
        {
            var attacker = crew[i];
            var defender = crew[i == 2 ? 1 : 2];
            _view.Combat.Start(new CombatStrike(attacker.Id, defender.Id, attacker.Position, defender.Position,
                attacker.Nation, i == 0, 1.35f));
        }
    }

    private void CombatFrame(float dt, bool reduced = false)
    {
        _view.Units.Render(dt, dt > 0 ? 1 : 0, Camera, 3, false, reduced);
        _view.Combat.Render(dt, reduced);
    }

    private void VerifyCombat()
    {
        foreach (var kind in Enum.GetValues<UnitKind>())
        foreach (var action in Enum.GetValues<MilitaryReply>())
            for (int i = 0; i < 3; i++)
                if (!_audio!.SoldierReply(kind, action)) throw new InvalidOperationException($"Missing {kind} {action}.");
        var cues = new List<BattleCue>();
        _view.Combat.Sound += (cue, _, _) => cues.Add(cue);
        var crew = StageCombat();
        var before = Sim.Save();
        CombatFrame(.1f);
        int launched = cues.Count;
        if (launched != 3 || !cues.Contains(BattleCue.Release)) throw new InvalidOperationException("Incorrect weapon release timing.");
        for (int i = 0; i < 40; i++) CombatFrame(0);
        if (cues.Count != launched || _view.Combat.Count != 3) throw new InvalidOperationException("Combat advanced while paused.");
        for (int i = 0; i < 40; i++) CombatFrame(1 / 30f, i > 5);
        if (cues.Count(c => c == BattleCue.ArrowHit) != 1 || !cues.Contains(BattleCue.Knife) ||
            !cues.Any(c => c is BattleCue.Shield or BattleCue.Parry) || _view.Combat.Count != 0 || before != Sim.Save())
            throw new InvalidOperationException("Combat cue timing, cleanup or world isolation failed.");
        var original = crew[0].Kit;
        foreach (var (equipment, launch, hit) in new[] {
            ("rifling", BattleCue.Rifle, BattleCue.Pierce),
            ("counterweights", BattleCue.Sling, BattleCue.Shield),
            ("field-cannons", BattleCue.Cannon, BattleCue.Shield),
            ("industrial-artillery", BattleCue.Cannon, BattleCue.Shield) })
        {
            crew[0].Kit = new() { Equipped = equipment };
            before = Sim.Save();
            cues.Clear();
            StageStrikes(crew, [0]);
            for (int i = 0; i < 52; i++) CombatFrame(i is > 2 and < 8 ? 0 : 1 / 30f);
            if (cues.Count(c => c == launch) != 1 || cues.Count(c => c == hit) != 1 ||
                cues.Contains(BattleCue.Release) || cues.Contains(BattleCue.ArrowHit) ||
                cues.Count(c => c == BattleCue.Bolt) != (launch == BattleCue.Rifle ? 1 : 0) ||
                _view.Combat.Count != 0 || before != Sim.Save())
                throw new InvalidOperationException($"Unexpected {equipment} presentation {string.Join(", ", cues)}");
            foreach (var order in Enum.GetValues<MilitaryReply>())
                for (int i = 0; i < 6; i++)
                    if (!_audio!.SoldierReply(UnitKind.Archer, order, crew[0]))
                        throw new InvalidOperationException($"Missing {equipment} response to {order}.");
        }
        crew[0].Kit = original;
        GD.Print("Verified rifle, artillery and counterweight audio, timing and world isolation.");
        var members = Sim.State.Citizens.Values.Where(person => person.Nation == 0 && person.Unit.HasValue).Select(person => person.Id);
        var guard = Sim.FormCompany(0, members, "Test guard") ?? throw new InvalidOperationException("Forming test guard failed.");
        var hall = Sim.State.Buildings.Values.First(site => site.Nation == 0 && site.Kind == BuildingKind.TownHall);
        ManageCompany(guard);
        var post = (OptionButton)_overlay!.FindChild("GarrisonPost", true, false);
        post.Select(post.GetItemIndex(hall.Id));
        post.EmitSignal(OptionButton.SignalName.ItemSelected, post.Selected);
        if (guard.GarrisonSite != hall.Id || guard.DefendRally) throw new InvalidOperationException("Garrison picker failed.");
        Press(_overlay!, "Defend rally off");
        if (guard.GarrisonSite != 0 || !guard.DefendRally) throw new InvalidOperationException("Rally did not replace garrison.");
        ShowAutomation();
        var towns = (OptionButton)_overlay!.FindChild("AutomationTown", true, false);
        if (towns.ItemCount < 2) throw new InvalidOperationException("Automation is missing the capital.");
        towns.Select(1);
        towns.EmitSignal(OptionButton.SignalName.ItemSelected, 1);
        ShowStaffing(hall);
        CloseOverlay();
        cues.Clear();
        crew[0].Unit = UnitKind.Slinger;
        crew[1].Unit = UnitKind.Spearman;
        crew[2].Unit = UnitKind.Militia;
        crew[3].Unit = UnitKind.Clubman;
        var drill = Sim.Save();
        StageStrikes(crew, [0, 1, 2, 3]);
        for (int i=0; i<6; i++) CombatFrame(1 / 30f);
        if (cues.Contains(BattleCue.Sling)) throw new InvalidOperationException("Sling released before windup.");
        for (int i=0; i<45; i++) CombatFrame(1 / 30f);
        if (cues.Count(c=>c==BattleCue.Sling)!=1 || !cues.Contains(BattleCue.Shield) ||
            _view.Combat.Count!=0 || Sim.Save()!=drill) throw new InvalidOperationException("Levy strike playback failed.");
        GD.Print("Combat smoke verified all eight roles, sling release, impacts, pause, cleanup, unchanged campaign data and garrison controls.");
    }

    private void StageUnitDetail()
    {
        Point focus = Sim.State.Nations[0].Capital + new Point(-16, 2);
        Camera.Focus(focus, true);
        Camera.Zoom(20);
        _hud!.Root.Hide();
        var lineup = Sim.State.Citizens.Values.Where(c => c.Nation == 0).Take(6).ToArray();
        for (int i = 0; i < lineup.Length; i++)
        {
            var unit = lineup[i];
            unit.Position = focus + new Point((i % 3 - 1) * 3.9f, (i / 3 - .5f) * 5);
            unit.Unit = i < 3 ? (UnitKind)i : null;
            if (i == 3)
            {
                unit.Cargo = 3;
                unit.CargoKind = Sovereign.Core.Resource.Wood;
                unit.WorkOrder = WorkerOrder.Hold;
                unit.Activity = Activity.Hauling;
            }
        }
        for (int i = -6; i <= 5; i++)
        {
            Point at = focus + new Point(i * Simulation.RoadSpacing, 5.7f);
            if (Sim.Place(0, BuildingKind.Road, at, out _) && i < 2)
                Sim.State.Buildings.Values.Last().Progress = 1;
        }
        SetSpeed(0);
    }

    private void StageRoadEntrance()
    {
        var hall = Sim.State.Buildings.Values.First(b => b.Nation == 0 && b.Kind == BuildingKind.TownHall);
        Point door = Sim.BuildingEntrance(hall);
        Point approach = Sim.RoadSnap(0, door) ?? door;
        for (int i = 0; i < 8; i++)
            if (Sim.Place(0, BuildingKind.Road, approach + new Point(0, i * Simulation.RoadSpacing), out _))
                Sim.State.Buildings.Values.Last().Progress = 1;
        Sim.State.RoadRevision++;
        Camera.Focus(Point.Lerp(door, approach + new Point(0, 6), 0.36f), true);
        Camera.Zoom(15);
        SetSpeed(0);
        _hud!.Root.Hide();
    }

    private void StageSettlement()
    {
        Point capital = Sim.State.Nations[0].Capital;
        var sites = new (BuildingKind, Point)[]
        {
            (BuildingKind.Farm, new Point(12, 0)), (BuildingKind.Farmhouse, new Point(16, -7)),
            (BuildingKind.Watchtower, new Point(-15.8f, 12)), (BuildingKind.Wall, new Point(-12.2f, 12)),
            (BuildingKind.Gate, new Point(-10.1f, 12)), (BuildingKind.Wall, new Point(-8, 12)),
            (BuildingKind.House, new Point(-9, -7)), (BuildingKind.House, new Point(-15, -11))
        };
        foreach (var (kind, offset) in sites)
            if (Sim.Place(0, kind, capital + offset, out _))
            {
                var site = Sim.State.Buildings.Values.Last();
                site.Progress = 1;
                site.CropStock = Sim.Rules.Buildings[kind].Crops;
            }
        var standard = Sim.State.Citizens.Values.First(c => c.Nation == 0);
        standard.Unit = UnitKind.FlagBearer;
        standard.Position = capital + new Point(-7, 7);
        Soldiers.Add(standard.Id);
        Sim.DesignateHousing(0, capital + new Point(-22, -16), capital + new Point(-5, -4));
        Sim.State.RoadRevision++;
        Camera.Focus(capital + new Point(0, 2), true);
        Camera.Zoom(6);
        SetSpeed(0);
    }
}
