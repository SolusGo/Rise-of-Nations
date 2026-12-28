using System.Diagnostics;
using System.Text.Json;
using Godot;
using Sovereign.Core;
using Resource = Sovereign.Core.Resource;

namespace Sovereign.View;

public sealed partial class Game
{
    private long _firstInput;
    private SampleWindow? _inputDelay, _hudRefresh, _dayTicks;

    private async void FrameBenchmark()
    {
        try
        {
            if (DisplayServer.GetName() == "headless") throw new InvalidOperationException("A frame benchmark needs the Windows renderer.");
            int citizens = Number("--citizens=", 5000);
            int seconds = Number("--seconds=", 15);
            int speed = Number("--speed=", 4);
            if (citizens < 20 || citizens % 20 != 0 || seconds < 3 || speed is not (1 or 2 or 4 or 5 or 10 or 20 or 50))
                throw new InvalidOperationException("Choose a positive multiple of twenty citizens, at least three seconds, and a valid speed.");
            string? checkpoint = Setting("--benchmark-save=");
            bool researchOverlay=OS.GetCmdlineUserArgs().Contains("--benchmark-tree");
            bool agesWorld=researchOverlay||OS.GetCmdlineUserArgs().Contains("--benchmark-ages");
            string mode = Setting("--benchmark-mode=") ?? "combined";
            bool cameraPath = OS.GetCmdlineUserArgs().Contains("--benchmark-camera-path");
            bool continuous = OS.GetCmdlineUserArgs().Contains("--benchmark-continuous");
            bool exclusive = OS.GetCmdlineUserArgs().Contains("--benchmark-exclusive");
            bool clash = OS.GetCmdlineUserArgs().Contains("--benchmark-battle");
            bool probe = OS.GetCmdlineUserArgs().Contains("--benchmark-input");
            int preset = Math.Clamp(Number("--benchmark-preset=", 3), 0, PerformancePresets.Length - 1);
            if (clash && (checkpoint is not null || citizens < 1000))
                throw new InvalidOperationException("Stage a battle on a fresh synthetic map with at least 1000 citizens.");
            if (mode is not ("combined" or "render-only" or "simulation-only"))
                throw new InvalidOperationException("Choose combined, render-only or simulation-only.");
            var rules = Balance.Read(Godot.FileAccess.GetFileAsString("res://Data/balance.json"),
                Godot.FileAccess.GetFileAsString("res://Data/nations.json"));
            Simulation simulation;
            if (checkpoint is null)
            {
                rules.StartingCitizens = citizens / 20;
                rules.StartingStock[Resource.Food] = 84 * rules.StartingCitizens / 5f;
                rules.Buildings[BuildingKind.TownHall].Housing = rules.StartingCitizens + 4;
                simulation = Simulation.New(rules, 2412, world: new WorldSettings(MapSize.Huge, 20, Spectator: true,Ages:agesWorld?new():null,
                    Food:OS.GetCmdlineUserArgs().Contains("--benchmark-food")?new FoodSettings{Density=Number("--wild-percent=",100)*.01f}:null), allComputer: true);
            }
            else
            {
                simulation = Simulation.LoadCheckpoint(rules, checkpoint);
                simulation.State.World = simulation.State.World with { Spectator = true };
            }
            Mount(simulation, true);
            int staged = 0, strikes = 0;
            Point battlefield = Sim.State.Nations[0].Capital + new Point(0, 15);
            if (clash)
            {
                for (int nation = 0; nation < 2; nation++)
                {
                    var ranks = Sim.State.Citizens.Values.Where(person => Sim.CanOrder(person, nation))
                        .Take(Math.Min(300, citizens / 25)).ToArray();
                    int i = 0;
                    foreach (var soldier in ranks)
                    {
                        soldier.Unit = (i % 10) switch { 0 => UnitKind.FlagBearer, 1 or 2 => UnitKind.Archer, 3 => UnitKind.Scout, _ => UnitKind.Infantry };
                        soldier.Health = rules.Units[soldier.Unit.Value].Health;
                        soldier.Position = battlefield + new Point((i % 18 - 8.5f) * .85f, (nation == 0 ? -1 : 1) * (1 + i / 18 * .76f));
                        soldier.Order = Order.Hold;
                        soldier.OrderPoint = soldier.Position;
                        i++;
                    }
                    foreach (var squad in ranks.Chunk(20))
                        Sim.FormCompany(nation, squad.Select(s => s.Id), $"Battalion {++staged}");
                }
                Sim.Strike += _ => strikes++;
                Camera.Focus(battlefield, true);
            }
            if (cameraPath) _autosaves = new AutosaveOptions(true, 1, 2);
            if (exclusive)
            {
                GetWindow().Mode = Window.ModeEnum.ExclusiveFullscreen;
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            }
            _performance = PerformancePresets[preset];
            SetSpeed(mode == "render-only" || clash ? 0 : speed);
            _benchmarkSimulationOnly = mode == "simulation-only";
            if(OS.GetCmdlineUserArgs().Contains("--benchmark-food-panel"))
            {
                if(!Sim.HasFood||_benchmarkSimulationOnly)throw new ArgumentException("A food panel requires rendered food rules.");
                ShowFood("Overview");
            }
            if(researchOverlay)
            {
                if(!Sim.HasAges||_benchmarkSimulationOnly)throw new ArgumentException("The discovery map requires a rendered Ages world.");
                ShowAges("steelmaking");
            }
            await ToSignal(GetTree().CreateTimer(3), SceneTreeTimer.SignalName.Timeout);
            // Start immediately before _Process, not partway through the
            // final warm-up frame. Sample only completed presentation work.
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            _peakDueTicks = (int)(_accumulator / Sim.Step);
            _throttledSeconds = 0;
            if (clash && mode != "render-only") SetSpeed(speed);
            _view.Phases.Clear();
            long start = Stopwatch.GetTimestamp(), last = start, ticks = Sim.Tick;
            long priorCorridors = Sim.Navigation.CorridorHits;
            int first = Sim.State.Citizens.Count, min = first, max = first;
            var samples = new SampleWindow();
            var poses = new SampleWindow();
            var uploads = new SampleWindow();
            var minimap = new SampleWindow();
            _hud!.ProfileMap(minimap.Add);
            long uploadBytes = 0;
            long visible = 0, fullDetail = 0, simplified = 0, distant = 0;
            _benchmarkTicks = new SampleWindow();
            _dayTicks = new SampleWindow();
            _benchmarkPresentation = new SampleWindow();
            _inputDelay = new SampleWindow();
            _hudRefresh = new SampleWindow();
            _captures = new SampleWindow();
            _thumbnailTimes = new SampleWindow();
            _snapshotTimes = new SampleWindow();
            _encodings = new SampleWindow();
            _verifications = new SampleWindow();
            _diskWrites = new SampleWindow();
            bool selectArmy = OS.GetCmdlineUserArgs().Contains("--benchmark-selection");
            int selectionSize = 0;
            int peakBatchedBuildings = 0, probes = 0;
            var phases = Enumerable.Range(0, 8).Select(_ => new SampleWindow()).ToArray();
            var phaseUploadBytes = new long[phases.Length];
            int frames = 0, peakReplans = 0, peakVisible = 0, phase = -1;
            long oldestReplanTicks = 0, peakDrawCalls = 0;
            double worstFrame = 0;
            var boundaryFrames = new SampleWindow();
            var ordinaryFrames = new SampleWindow();
            var saveFrames = new SampleWindow();
            long priorDays = 0, priorCaptures = 0;
            int aboveBudget = 0, above50 = 0, above100 = 0, peakSaveBacklog = 0;
            int Backlog() => _pendingAutosaves.Count + (_autosaveWrite is null ? 0 : 1);
            var memory = new List<(double Seconds, long ProcessBytes, long ManagedBytes)>();
            void SampleMemory(double time) =>
                memory.Add((time, System.Environment.WorkingSet, GC.GetTotalMemory(false)));
            SampleMemory(0);
            double? housingOpenedAt = null;
            long allocations = GC.GetTotalAllocatedBytes();
            int[] collections = [GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2)];
            Point capital = Sim.State.Nations[0].Capital;
            Point battle = clash ? battlefield : Sim.State.Battles.Values.LastOrDefault()?.Position ?? capital;
            Sim.ProfileTicks = new SimulationProfile();
            while (Stopwatch.GetElapsedTime(start).TotalSeconds < seconds)
            {
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                long now = Stopwatch.GetTimestamp();
                double frameTime = Stopwatch.GetElapsedTime(last, now).TotalMilliseconds;
                samples.Add(frameTime);
                // Between consecutive ProcessFrame signals, group slow frames by
                // the work that ran on that interval. The groups can overlap.
                (_dayTicks.Count != priorDays ? boundaryFrames : ordinaryFrames).Add(frameTime);
                if (_captures.Count != priorCaptures) saveFrames.Add(frameTime);
                priorDays = _dayTicks.Count;
                priorCaptures = _captures.Count;
                if (frameTime > 1000.0 / 60) aboveBudget++;
                if (frameTime > 50) above50++;
                if (frameTime > 100) above100++;
                peakSaveBacklog = Math.Max(peakSaveBacklog, Backlog());
                double time = Stopwatch.GetElapsedTime(start, now).TotalSeconds;
                if (time - memory[^1].Seconds >= 1) SampleMemory(time);
                worstFrame = Math.Max(worstFrame, frameTime);
                frames++;
                phases[Math.Max(0, phase)].Add(frameTime);
                if (probe && frames % 10 == 1)
                {
                    // The viewport can retain the event after PushInput returns.
                    // Let Godot release the reference when dispatch finishes.
                    var at = GetViewport().GetMousePosition();
                    GetViewport().PushInput(new InputEventMouseMotion { Position = at, GlobalPosition = at }, true);
                    probes++;
                }
                last = now;
                min = Math.Min(min, Sim.State.Citizens.Count);
                max = Math.Max(max, Sim.State.Citizens.Count);
                peakReplans = Math.Max(peakReplans, Sim.PendingReplans);
                oldestReplanTicks = Math.Max(oldestReplanTicks, Sim.OldestReplanTicks);
                peakDrawCalls = Math.Max(peakDrawCalls, (long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame));
                peakVisible = Math.Max(peakVisible, _view.VisibleCitizens);
                peakBatchedBuildings = Math.Max(peakBatchedBuildings, _view.BatchedBuildings);
                if (!_benchmarkSimulationOnly)
                {
                    poses.Add(_view.Units.PoseMilliseconds);
                    uploads.Add(_view.Units.UploadMilliseconds);
                    int bytes = _view.Units.UploadedBytes;
                    uploadBytes += bytes;
                    phaseUploadBytes[Math.Max(0, phase)] += bytes;
                    visible += _view.VisibleCitizens;
                    fullDetail += _view.Units.FullDetailCount;
                    simplified += _view.Units.SimplifiedCount;
                    distant += _view.Units.DistantCount;
                }
                if (!cameraPath && !clash) continue;
                double fraction = Stopwatch.GetElapsedTime(start, now).TotalSeconds / seconds;
                int nextPhase = cameraPath ? Math.Min(7, (int)(fraction * 8)) : 2;
                if (nextPhase == 5)
                    Camera.Focus(Point.Lerp(capital, Sim.State.Nations[^1].Capital, (float)(fraction * 8 - 5)), immediate: true);
                if (nextPhase == phase) continue;
                phase = nextPhase;
                switch (phase)
                {
                    case 1: Camera.Zoom(5); break;
                    case 2:
                        Camera.Focus(battle);
                        if (selectArmy)
                        {
                            foreach (var member in Sim.State.Citizens.Values.Where(person => person.Unit is not null &&
                                person.Nation == 0 && person.Embarked == 0 && Sim.CanSeeCitizen(Sim.ObservationNation, person)).Take(300))
                                Soldiers.Add(member.Id);
                            selectionSize = Soldiers.Count;
                        }
                        break;
                    case 3: Camera.Focus(new Point(0, Sim.Terrain.Half * .9f)); break;
                    case 4: Camera.Zoom(-11); if (selectArmy) ClearSelection(); break;
                    case 6: Camera.Focus(capital); Camera.Zoom(6); break;
                    case 7 when !_benchmarkSimulationOnly && !continuous:
                        housingOpenedAt = Stopwatch.GetElapsedTime(start, now).TotalSeconds;
                        ShowHousing();
                        break;
                }
            }
            if (visible != fullDetail + simplified + distant || phaseUploadBytes.Sum() != uploadBytes)
                throw new InvalidOperationException("Inconsistent visibility or upload counters.");
            double elapsed = Stopwatch.GetElapsedTime(start, last).TotalSeconds;
            double activeSeconds = housingOpenedAt ?? elapsed;
            SampleMemory(elapsed);
            int savesAtExit = Backlog();
            long drainStart = Stopwatch.GetTimestamp();
            PumpAutosaves(drain: true);
            double saveDrainMs = Stopwatch.GetElapsedTime(drainStart).TotalMilliseconds;
            long allocationDelta = GC.GetTotalAllocatedBytes() - allocations;
            var collectionDelta = collections.Select((count, index) => GC.CollectionCount(index) - count).ToArray();
            long workingSet = System.Environment.WorkingSet;
            // Read back one frame after all timed work. Texture size alone can be
            // expressed in scaled canvas coordinates rather than actual pixels.
            int viewportWidth, viewportHeight;
            using (var surface = GetViewport().GetTexture().GetImage())
                (viewportWidth, viewportHeight) = (surface.GetWidth(), surface.GetHeight());
            var canvas = GetViewport().GetVisibleRect().Size;
            var stats = new
            {
                Sim.State.Seed, ages=Sim.HasAges, researchOverlay, requestedSpeed = speed, measuredSpeed = (Sim.Tick - ticks) / (rules.TickRate * elapsed),
                preset = _performance.Preset, stagedCompanies = staged, strikes, syntheticPointerEvents = probes, peakBatchedBuildings,
                foodUs=Sim.FoodMicroseconds, wildlifeUs=Sim.WildlifeMicroseconds, groups=Sim.HasFood?Sim.Food.Wildlife.Count:0,
                phaseTiming = phases.Select(p => p.Summary()).ToArray(), phaseUploadBytes,
                continuous, housingPauseSeconds = elapsed - activeSeconds,
                speedOutsideHousing = (Sim.Tick - ticks) / (rules.TickRate * activeSeconds),
                mode, cameraPath, startTick = ticks, ticks = Sim.Tick - ticks, frames, fps = frames / elapsed,
                pendingSimulationTicks = (int)(_accumulator / Sim.Step),
                peakDueTicks = _peakDueTicks, throttledSeconds = _throttledSeconds,
                aboveBudget, above50, above100,
                ordinaryFrames = ordinaryFrames.Summary(), boundaryFrames = boundaryFrames.Summary(),
                saveFrames = saveFrames.Summary(), peakSaveBacklog, savesAtExit, saveDrainMs,
                memory = memory.Select(m => new { seconds = m.Seconds, processBytes = m.ProcessBytes,
                    managedBytes = m.ManagedBytes }).ToArray(),
                peakSampledWorkingSetBytes = memory.Max(m => m.ProcessBytes),
                p95FrameMs = samples.Percentile(.95), worstFrameMs = worstFrame, minPopulation = min, maxPopulation = max,
                width = GetWindow().Size.X, height = GetWindow().Size.Y, elapsed,
                requestedExclusive = exclusive, displayMode = GetWindow().Mode.ToString(),
                viewportWidth, viewportHeight, renderScale = GetViewport().Scaling3DScale,
                sceneNodes = GetTree().GetNodeCount(),
                logicalWidth = canvas.X, logicalHeight = canvas.Y,
                frameTiming = samples.Summary(), tickTiming = _benchmarkTicks.Summary(), presentationTiming = _benchmarkPresentation.Summary(),
                selectionSize, inputToUpdate = _inputDelay.Summary(), hudRefresh = _hudRefresh.Summary(),
                minimapDraw = minimap.Summary(), viewPhases = _view.Phases,
                poses = poses.Summary(), uploads = uploads.Summary(), uploadBytes, lastAutosaveCaptureMs = _lastSaveCaptureMs,
                citizenFrames = new { visible, fullDetail, simplified, distant },
                peakReplans, peakVisible, oldestReplanTicks, peakDrawCalls, lastAutosaveWriteMs = _lastSaveWriteMs,
                autosaveCapture = _captures.Summary(), autosaveEncoding = _encodings.Summary(),
                dayBoundaryTicks = _dayTicks.Summary(), autosaveThumbnail = _thumbnailTimes.Summary(),
                autosaveSnapshot = _snapshotTimes.Summary(),
                autosaveVerification = _verifications.Summary(), autosaveDisk = _diskWrites.Summary(),
                allocations = allocationDelta, collections = collectionDelta,
                workingSetBytes = workingSet, gpuTiming = "Unmeasured",
                routeRequests = Sim.ProfileTicks.RouteRequests, routeFailures = Sim.ProfileTicks.RouteFailures,
                corridorHits = Sim.Navigation.CorridorHits - priorCorridors,
                stageTiming = Sim.ProfileTicks.Timing(), routeSources = Sim.ProfileTicks.RouteSources
            };
            string output = OS.GetCmdlineUserArgs().FirstOrDefault(argument => argument.StartsWith("--output=", StringComparison.Ordinal))?[9..]
                ?? ProjectSettings.GlobalizePath("user://frame-benchmark.json");
            File.WriteAllText(output, JsonSerializer.Serialize(stats, Balance.Json));
            GD.Print($"Frame benchmark: {stats.frames} frames at {stats.fps:0.#} fps, {stats.measuredSpeed:0.00}× of requested {speed}×.");
            // Do this only after recording the samples. Give the engine time
            // to free the scene and retire managed wrappers before it exits.
            SetProcessInput(false);
            SetProcessUnhandledInput(false);
            UnmountWorld();
            await DrainTestAudio();
            GC.Collect();
            await System.Threading.Tasks.Task.Run(GC.WaitForPendingFinalizers);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            GetTree().Quit();
        }
        catch (Exception error)
        {
            GD.PushError(error.ToString());
            GetTree().Quit(1);
        }

        static int Number(string prefix, int fallback) => OS.GetCmdlineUserArgs()
            .FirstOrDefault(argument => argument.StartsWith(prefix, StringComparison.Ordinal)) is string argument
            ? int.Parse(argument[prefix.Length..], System.Globalization.CultureInfo.InvariantCulture) : fallback;
        static string? Setting(string prefix) => OS.GetCmdlineUserArgs()
            .FirstOrDefault(argument => argument.StartsWith(prefix, StringComparison.Ordinal))?[prefix.Length..];
    }
}
