using System.Diagnostics;
using System.Text.Json;
using Godot;
using Sovereign.Core;
using Resource = Sovereign.Core.Resource;

namespace Sovereign.View;

public sealed partial class Game
{
    private long _firstInput;
    private SampleWindow? _inputDelay, _hudRefresh;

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
            string mode = Setting("--benchmark-mode=") ?? "combined";
            bool cameraPath = OS.GetCmdlineUserArgs().Contains("--benchmark-camera-path");
            bool continuous = OS.GetCmdlineUserArgs().Contains("--benchmark-continuous");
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
                simulation = Simulation.New(rules, 2412, world: new WorldSettings(MapSize.Huge, 20, Spectator: true), allComputer: true);
            }
            else
            {
                simulation = Simulation.Load(rules, File.ReadAllText(checkpoint));
                simulation.State.World = simulation.State.World with { Spectator = true };
            }
            Mount(simulation, true);
            _campaignSaves = new CampaignSaves(ProjectSettings.GlobalizePath($"user://benchmark-{Guid.NewGuid():N}"));
            if (cameraPath) _autosaves = new AutosaveOptions(true, 1, 2);
            _performance = PerformancePresets[3];
            SetSpeed(mode == "render-only" ? 0 : speed);
            _benchmarkSimulationOnly = mode == "simulation-only";
            await ToSignal(GetTree().CreateTimer(3), SceneTreeTimer.SignalName.Timeout);
            long start = Stopwatch.GetTimestamp(), last = start, ticks = Sim.Tick;
            int first = Sim.State.Citizens.Count, min = first, max = first;
            var samples = new SampleWindow();
            var poses = new SampleWindow();
            var uploads = new SampleWindow();
            long uploadBytes = 0;
            _benchmarkTicks = new SampleWindow();
            _benchmarkPresentation = new SampleWindow();
            _inputDelay = new SampleWindow();
            _hudRefresh = new SampleWindow();
            bool selectArmy = OS.GetCmdlineUserArgs().Contains("--benchmark-selection");
            int selectionSize = 0;
            int frames = 0, peakReplans = 0, peakVisible = 0, phase = -1;
            long oldestReplanTicks = 0, peakDrawCalls = 0;
            double worstFrame = 0;
            double? housingOpenedAt = null;
            long allocations = GC.GetTotalAllocatedBytes();
            int[] collections = [GC.CollectionCount(0), GC.CollectionCount(1), GC.CollectionCount(2)];
            Point capital = Sim.State.Nations[0].Capital;
            Point battle = Sim.State.Battles.Values.LastOrDefault()?.Position ?? capital;
            Sim.ProfileTicks = new SimulationProfile();
            while (Stopwatch.GetElapsedTime(start).TotalSeconds < seconds)
            {
                await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
                long now = Stopwatch.GetTimestamp();
                double frameTime = Stopwatch.GetElapsedTime(last, now).TotalMilliseconds;
                samples.Add(frameTime);
                worstFrame = Math.Max(worstFrame, frameTime);
                frames++;
                last = now;
                min = Math.Min(min, Sim.State.Citizens.Count);
                max = Math.Max(max, Sim.State.Citizens.Count);
                peakReplans = Math.Max(peakReplans, Sim.PendingReplans);
                oldestReplanTicks = Math.Max(oldestReplanTicks, Sim.OldestReplanTicks);
                peakDrawCalls = Math.Max(peakDrawCalls, (long)RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame));
                peakVisible = Math.Max(peakVisible, _view.VisibleCitizens);
                if (!_benchmarkSimulationOnly)
                {
                    poses.Add(_view.Units.PoseMilliseconds);
                    uploads.Add(_view.Units.UploadMilliseconds);
                    uploadBytes += _view.Units.UploadedBytes;
                }
                if (!cameraPath) continue;
                double fraction = Stopwatch.GetElapsedTime(start, now).TotalSeconds / seconds;
                int nextPhase = Math.Min(7, (int)(fraction * 8));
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
            double elapsed = Stopwatch.GetElapsedTime(start, last).TotalSeconds;
            double activeSeconds = housingOpenedAt ?? elapsed;
            PumpAutosaves(drain: true);
            var stats = new
            {
                Sim.State.Seed, requestedSpeed = speed, measuredSpeed = (Sim.Tick - ticks) / (rules.TickRate * elapsed),
                continuous, housingPauseSeconds = elapsed - activeSeconds,
                speedOutsideHousing = (Sim.Tick - ticks) / (rules.TickRate * activeSeconds),
                mode, cameraPath, startTick = ticks, ticks = Sim.Tick - ticks, frames, fps = frames / elapsed,
                pendingSimulationTicks = (int)(_accumulator / Sim.Step),
                p95FrameMs = samples.Percentile(.95), worstFrameMs = worstFrame, minPopulation = min, maxPopulation = max,
                width = GetWindow().Size.X, height = GetWindow().Size.Y, elapsed,
                frameTiming = samples.Summary(), tickTiming = _benchmarkTicks.Summary(), presentationTiming = _benchmarkPresentation.Summary(),
                selectionSize, inputToUpdate = _inputDelay.Summary(), hudRefresh = _hudRefresh.Summary(), viewPhases = _view.Phases,
                poses = poses.Summary(), uploads = uploads.Summary(), uploadBytes, lastAutosaveCaptureMs = _lastSaveCaptureMs,
                peakReplans, peakVisible, oldestReplanTicks, peakDrawCalls, lastAutosaveWriteMs = _lastSaveWriteMs,
                allocations = GC.GetTotalAllocatedBytes() - allocations,
                collections = collections.Select((count, index) => GC.CollectionCount(index) - count).ToArray(),
                workingSetBytes = System.Environment.WorkingSet, gpuTiming = "Unmeasured",
                routeRequests = Sim.ProfileTicks.RouteRequests, routeFailures = Sim.ProfileTicks.RouteFailures,
                stageTiming = Sim.ProfileTicks.Timing(), routeSources = Sim.ProfileTicks.RouteSources
            };
            string output = OS.GetCmdlineUserArgs().FirstOrDefault(argument => argument.StartsWith("--output=", StringComparison.Ordinal))?[9..]
                ?? ProjectSettings.GlobalizePath("user://frame-benchmark.json");
            File.WriteAllText(output, JsonSerializer.Serialize(stats, Balance.Json));
            GD.Print($"Frame benchmark: {stats.frames} frames at {stats.fps:0.#} fps, {stats.measuredSpeed:0.00}× of requested {speed}×.");
            _audio?.Stop();
            _music?.Stop();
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
