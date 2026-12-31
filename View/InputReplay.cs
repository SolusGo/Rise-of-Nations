using System.Diagnostics;
using System.Text.Json;
using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    // Partition event-to-commit samples by the state already visible when
    // the earliest input arrived. Later coalesced motions must not reset it.
    private SampleWindow? _replayBusy, _replayReady, _arrivalWindow;

    // At faster clocks a single process batch can cross the finish line.
    // Stop admitting ticks there, but always finish and publish a partial one.
    private long _replayUntil = long.MaxValue;
    private Action? _replayDawnProbe;
    private long _heldRankFrames;

    // A separate headless workload. Drive Godot's real queue and _Process
    // at the selected player speed without drawing frames or sending events to the desktop.
    private async Task ReplayViewportInput(int seconds, int speed, string? output)
    {
        if (speed is not (1 or 2 or 4)) throw new ArgumentOutOfRangeException(nameof(speed));
        // Optional headless CPU pass. Exercise actual pose, marker, HUD and
        // instance-buffer updates, with no OS window or graphics driver.
        bool scene = OS.GetCmdlineUserArgs().Contains("--replay-scene");
        _benchmarkSimulationOnly = !scene;
        var poses = new SampleWindow();
        var uploads = new SampleWindow();
        var intervals = new SampleWindow();
        var subsequent = new SampleWindow();
        // Track actual partial rank uploads separately. Do not count
        // those as a complete scene or shorten any event-to-commit time.
        long firstRankFrame = _heldRankFrames;
        long lastScene = 0;
        double firstScene = 0;
        int peakVisible = 0, selected = 0;
        if (scene)
        {
            _benchmarkPresentation = new();
            _view.Phases.Clear();
            if (OS.GetCmdlineUserArgs().Any(s => s.StartsWith("--field-size=", StringComparison.Ordinal)))
            {
                Camera.Focus(Sim.State.Nations[0].Capital + new Point(0, 18), true);
                foreach (var person in Sim.State.Citizens.Values.Where(c => c.Unit != null && c.Nation == 0 &&
                    c.Embarked == 0 && Sim.CanSeeCitizen(Sim.ObservationNation, c)).Take(300))
                    Soldiers.Add(person.Id);
                selected = Soldiers.Count;
            }
        }
        _autosaves = new(false, 10, 5);
        _inputDelay = new();
        _replayBusy = new();
        _replayReady = new();
        // Retain the original cadence for historical comparisons. At 40 Hz
        // an interval of eleven walks through all five phases of an 8 Hz tick.
        int motionInterval = OS.GetCmdlineUserArgs().Contains("--replay-spread") ? 11 : 10;
        _dayTicks = new();
        _benchmarkSlices = new();
        _benchmarkTicks = new();
        SetSpeed(speed);
        var viewport = GetViewport();
        viewport.GuiReleaseFocus();
        var at = viewport.GetVisibleRect().Size / 2;
        long first = Sim.Tick, until = first + (long)seconds * Sim.Rules.TickRate;
        _replayUntil = until;
        long start = Stopwatch.GetTimestamp(), keySent = 0;
        var acknowledgements = new SampleWindow();
        var nextFrame = new SampleWindow();
        int passes = 0, motions = 0, lastDawn = Sim.Day;
        bool before = Political;
        int inFrameKeys=0;
        void SendDawnKey()
        {
            if(!Sim.TickInProgress || Sim.Day==_startingDay || Sim.Day==lastDawn || keySent!=0)
                throw new InvalidOperationException("Invalid or duplicate dawn probe.");
            _replayDawnProbe=null;
            lastDawn=Sim.Day;
            before=Political;
            keySent=Stopwatch.GetTimestamp();
            var key=_commands[WorldAction.Political];
            viewport.PushInput(new InputEventKey { PhysicalKeycode=key,Keycode=key,Pressed=true },true);
            if(Political!=before || _orderReceipt?.Visible!=true)
                throw new InvalidOperationException("Missing receipt or premature command at dawn.");
            acknowledgements.Add(Stopwatch.GetElapsedTime(keySent).TotalMilliseconds);
        }
        // Prefer a real inter-frame hold. A fast battle can finish every
        // dawn in one frame. In that case interrupt only at a job boundary
        // on the last dawn, with no forced frame wait or extra tick.
        _replayDawnProbe=()=>{inFrameKeys++;SendDawnKey();};
        while (true)
        {
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            passes++;
            if (scene && _benchmarkPresentation!.Count > poses.Count)
            {
                // ProcessFrame follows the previous _Process. Include skipped
                // updates in the interval and retain the cold first draw separately.
                long now = Stopwatch.GetTimestamp();
                if (lastScene != 0)
                {
                    intervals.Add(Stopwatch.GetElapsedTime(lastScene, now).TotalMilliseconds);
                    subsequent.Add(_drawMs);
                }
                else firstScene = _drawMs;
                lastScene = now;
                poses.Add(_view.Units.PoseMilliseconds);
                uploads.Add(_view.Units.UploadMilliseconds);
                peakVisible = Math.Max(peakVisible, _view.VisibleCitizens);
            }
            double elapsed = Stopwatch.GetElapsedTime(start).TotalSeconds;
            if (elapsed > 3 * seconds + 15)
                throw new InvalidOperationException("Input replay failed to advance.");
            if (keySent != 0 && Political != before)
            {
                // Upper bound. Includes waiting for the next process signal.
                nextFrame.Add(Stopwatch.GetElapsedTime(keySent).TotalMilliseconds);
                keySent = 0;
            }
            if (Sim.Tick >= until)
            {
                if (!Sim.TickInProgress && keySent == 0 && _firstInput == 0 && _heldInput.Count == 0) break;
                continue;
            }
            if (Sim.TickInProgress && Sim.Day != _startingDay && Sim.Day != lastDawn)
            {
                SendDawnKey();
            }
            else if (passes % motionInterval == 1)
            {
                viewport.PushInput(new InputEventMouseMotion { Position = at, GlobalPosition = at }, true);
                motions++;
            }
        }
        _replayDawnProbe=null;
        var duration = Stopwatch.GetElapsedTime(start).TotalSeconds;
        if (motions == 0 || _inputDelay.Count == 0 || acknowledgements.Count == 0 ||
            acknowledgements.Count != nextFrame.Count)
            throw new InvalidOperationException("Incomplete viewport replay.");
        if (scene && (poses.Count == 0 || poses.Count != _benchmarkPresentation!.Count || peakVisible == 0))
            throw new InvalidOperationException("Missing headless scene work.");
        if (_inputDelay.Count != _replayBusy.Count + _replayReady.Count)
            throw new InvalidOperationException("Unclassified replay input.");
        if (Sim.Tick != until || _benchmarkTicks.Count != until - first)
            throw new InvalidOperationException("Replay did not commit the requested number of ticks.");
        // Exclude serialisation and the checksum from the timed interval.
        string state = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
            JsonSerializer.SerializeToUtf8Bytes(Sim.State, Balance.Json)));
        var result = new
        {
            version = RunningVersion, mode = scene ? "headless scene CPU, no display" : "headless, no rendering",
            sceneCpu = scene ? new { selected, peakVisible, heldRankFrames = _heldRankFrames - firstRankFrame, poses = poses.Summary(), uploads = uploads.Summary(),
                presentation = _benchmarkPresentation!.Summary(), firstSceneMs = firstScene,
                subsequent = subsequent.Summary(), sceneIntervals = intervals.Summary(), phases = _view.Phases } : null,
            simTicks = Sim.Tick - first, requestedSpeed = speed, finalState = state,
            elapsedSeconds = duration, measuredSpeed = (Sim.Tick - first) / (Sim.Rules.TickRate * duration),
            motions, passes, motionInterval, inFrameKeys,
            queuedOnArrival = _replayBusy.Summary(), readyOnArrival = _replayReady.Summary(),
            dayWork = _dayTicks.Summary(), tickWork = _benchmarkTicks.Summary(), simulationSlices = _benchmarkSlices.Summary(),
            firstEventToCommit = _inputDelay.Summary(), dawnKeyToReceipt = acknowledgements.Summary(),
            dawnKeyToNextFrameAfterAction = nextFrame.Summary()
        };
        File.WriteAllText(output ?? ProjectSettings.GlobalizePath("user://input-replay.json"),
            JsonSerializer.Serialize(result, Balance.Json));
        GD.Print($"Viewport replay completed · {result.simTicks} ticks, {motions} pointer events, {nextFrame.Count} dawn commands.");
        _arrivalWindow = _replayBusy = _replayReady = null;
        SetSpeed(0);
        _replayUntil = long.MaxValue;
    }
}
