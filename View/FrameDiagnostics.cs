using Godot;
using Sovereign.Core;
using System.Diagnostics;
using System.Text.Json;

namespace Sovereign.View;

public sealed partial class Game
{
    private static string RunningVersion => ProjectSettings.GetSetting("application/config/version").AsString();
    private readonly record struct Sample(double Time, double Frame, double MaxTick, long Tick, long Bytes, int Collections);
    private sealed record Spike(DateTime Utc, Sample Timing, string Date, int Requested, double Actual,
        double SimulationMs, double PresentationMs, double CameraMs, double HudMs, double UnattributedMs,
        string LastStages, string Peak, double PeakMs, string Detail, double DetailMs, double NavigationMs,
        long Requests, long Failures, int Queue, long Oldest, int Backlog, int Ai, int Population, int Military,
        int Buildings, int RevealedBuildings, int DrawnCitizens, int Wildlife, double GcPauseMs, string Autosave,
        double CaptureMs, bool Housing, string Placement, int Selected, float X, float Y, float Zoom, string Map);
    private readonly Queue<Sample> _frames = new(16384);
    private readonly Queue<Spike> _spikes = new(256);
    private readonly double[] _sortedFrames = new double[16384];
    private readonly long[] _thresholds = [33,50,100,200,500,1000], _counts = new long[6];
    private SimulationProfile _meter = new() { Detailed = false };
    private int _displayLevel, _priorGc;
    private bool _recording = true, _showGraph, _measuring;
    private double _clockSeconds, _simMs, _drawMs, _cameraMs, _hudMs, _peakTick;
    private long _priorBytes, _priorRoutes, _priorFailed;
    private TimeSpan _priorPause;
    private Control? _meterCard, _graph;
    private Label? _reading;
    private Task<string>? _report;
    private int Level => _displayLevel > 0 ? _displayLevel : _performance.Overlay ? 2 : 0;

    private void ResetPacing(bool mounting = true)
    {
        _frames.Clear();
        _spikes.Clear();
        Array.Clear(_counts);
        _clockSeconds = 0;
        _measuring = false;
        if (Sim.ProfileTicks == _meter) Sim.ProfileTicks = null;
        _meter = new() { Detailed = false };
        if (mounting) { _meterCard = _graph = null; _reading = null; }
    }

    private void MountPacing(Control root)
    {
        _meterCard = Ui.Card(root,.5f,0,.5f,0,-227,Spectating?115:190,227,Spectating?150:225,true);
        _meterCard.Visible = false;
        var rows = Ui.Column(_meterCard,2);
        _reading = Ui.Text(rows,"",13);
        _graph = new Control { CustomMinimumSize = new Vector2(410,40), MouseFilter = Control.MouseFilterEnum.Ignore };
        rows.AddChild(_graph);
        var plot = _graph;
        plot.Draw += () =>
        {
            int skip = Math.Max(0,_frames.Count-136);
            int i = 0;
            foreach (var sample in _frames)
            {
                if (skip-- > 0) continue;
                float height = Math.Clamp((float)sample.Frame * .4f,1,40);
                plot.DrawRect(new Rect2(i++ * 3,40-height,2,height),sample.Frame > 100 ? Colors.Salmon :
                    sample.Frame > 33 ? Ui.Gold : Colors.LightSeaGreen);
            }
            plot.DrawLine(new(0,26.8f),new(408,26.8f),Ui.Muted);
        };
    }

    private static int Collections => GC.CollectionCount(0)+GC.CollectionCount(1)+GC.CollectionCount(2);

    // A frame ends at the next process callback. Never pair a frame with
    // the ticks of the following frame, or include time in modal screens.
    private void TrackFrame(bool active, double elapsed)
    {
        bool enabled = active && _recording && Speed != 0 && (_benchmarkTicks == null || Level >= 3);
        if (_measuring && enabled)
        {
            double ms = elapsed * 1000;
            _clockSeconds += elapsed;
            var sample = new Sample(_clockSeconds,ms,_peakTick,Sim.Tick,
                GC.GetAllocatedBytesForCurrentThread()-_priorBytes,Collections-_priorGc);
            while (_frames.Count >= 16384 || _frames.TryPeek(out var oldest) && _clockSeconds-oldest.Time > 60)
                _frames.Dequeue();
            _frames.Enqueue(sample);
            if (ms > 33)
            {
                for (int i=0;i<_counts.Length;i++) if (ms > _thresholds[i]) _counts[i]++;
                if (_spikes.Count == 256) _spikes.Dequeue();
                var p = Sim.ProfileTicks ?? _meter;
                var state = Sim.State;
                var camera = Camera.FocusPoint;
                _spikes.Enqueue(new(DateTime.UtcNow,sample,Sim.Date.ToString(),Speed,SpectatorRate/Sim.Rules.TickRate,
                    _simMs,_drawMs,_cameraMs,_hudMs,Math.Max(0,ms-_simMs-_drawMs-_cameraMs-_hudMs),
                    p.PeakMs > 0 ? $"{p.PreviousStage} → {p.LastStage}" : "",
                    p.PeakMs > 0 ? p.PeakStage.ToString() : "No tick",p.PeakMs,p.HeavyDetail,p.DetailMs,p.RouteMs,
                    Math.Max(0,p.RouteRequests-_priorRoutes),Math.Max(0,p.RouteFailures-_priorFailed),
                    Sim.PendingReplans,Sim.OldestReplanTicks,(int)(_accumulator/Sim.Step),
                    state.Nations.Count(n=>n.Computer),state.Citizens.Count,state.Citizens.Values.Count(c=>c.Unit!=null && c.Health>0),
                    state.Buildings.Count,_view.RevealedBuildings,_view.VisibleCitizens,Sim.HasFood ? Sim.Food.Wildlife.Count : 0,
                    (GC.GetTotalPauseDuration()-_priorPause).TotalMilliseconds,_autosaveStatus,_lastSaveCaptureMs,
                    state.Nations[0].ConstructionAutomation,Placement?.ToString() ?? "None",Soldiers.Count+Workers.Count,
                    camera.X,camera.Y,Camera.ViewSize,Political ? "Political" : DensityMode.ToString()));
            }
        }
        _measuring = enabled;
        if (!enabled)
        {
            _meter.Detailed=false;
            if (Sim.ProfileTicks == _meter) Sim.ProfileTicks = null;
            return;
        }
        _meter.Detailed = Level >= 3;
        var profile = Sim.ProfileTicks ??= _meter;
        profile.BeginFrame();
        _priorRoutes = profile.RouteRequests;
        _priorFailed = profile.RouteFailures;
        _simMs = _drawMs = _hudMs = _peakTick = _cameraMs = 0;
        _priorGc = Collections;
        _priorPause = GC.GetTotalPauseDuration();
        _priorBytes = GC.GetAllocatedBytesForCurrentThread();
    }

    private string Readout(int level)
    {
        if (_frames.Count == 0) return $"v{RunningVersion}   ·   Waiting for gameplay";
        int count = 0, slow = 0, collections = 0;
        long bytes = 0;
        double sum = 0, worst10 = 0, worstTick = 0;
        foreach (var s in _frames)
        {
            sum += s.Frame;
            if (s.Frame > 33) slow++;
            if (s.Time >= _clockSeconds-10) worst10 = Math.Max(worst10,s.Frame);
            _sortedFrames[count++] = s.Frame;
            worstTick = Math.Max(worstTick,s.MaxTick);
            collections += s.Collections;
            bytes += s.Bytes;
        }
        Array.Sort(_sortedFrames,0,count);
        double P(double q) => _sortedFrames[(int)Math.Ceiling((count-1)*q)];
        string result = $"v{RunningVersion}   ·   {1000/Math.Max(.01,_lastFrameMilliseconds):0} FPS   ·   {1000*count/sum:0} avg   ·   {_lastFrameMilliseconds:0.0} ms";
        if (level >= 2) result += $"\nPeak 10s / 60s   {worst10:0} / {P(1):0} ms    P95 {P(.95):0.#}    P99 {P(.99):0.#}" +
            $"\nTick {_lastTickMilliseconds:0.#} ms   peak {worstTick:0}   ·   {SpectatorRate/Sim.Rules.TickRate:0.00}× recent / {(Speed<0?"∞":Speed)}× now   ·   {(int)(_accumulator/Sim.Step)} due";
        if (level >= 3) result += $"\n{_view.VisibleCitizens}/{Sim.State.Citizens.Count} people   ·   {Sim.State.Buildings.Count} sites   ·   {(Sim.HasFood?Sim.Food.Wildlife.Count:0)} wildlife" +
            $"\nReplans {Sim.PendingReplans}   oldest {Sim.OldestReplanTicks} ticks   ·   save {_lastSaveCaptureMs:0.#} ms" +
            $"\n{slow} frames >33 ms   ·   {bytes/1048.576/sum:0.0} MiB/s   ·   {collections} GC counts";
        if (level >= 4 && _spikes.TryPeek(out _))
        {
            var worst = _spikes.Where(s=>s.Timing.Time>=_clockSeconds-60).MaxBy(s=>s.PeakMs);
            if (worst is { PeakMs: >0 }) result += $"\n{worst.Peak} {worst.PeakMs:0.#} ms" +
                (worst.DetailMs>0 ? $"   ·   {worst.Detail} {worst.DetailMs:0.#} ms" : "");
        }
        return result;
    }

    private void UpdatePacing()
    {
        if (_meterCard is null || _reading is null || _graph is null) return;
        _meterCard.Visible = Level > 0 && _overlay is null;
        if (!_meterCard.Visible) return;
        _reading.Text = Readout(Level) + (_recording ? "" : "   ·   stopped");
        _graph.Visible = _showGraph;
        if (_showGraph) _graph.QueueRedraw();
        _meterCard.OffsetBottom = _meterCard.OffsetTop + 26;
    }

    private void ShowDiagnostics()
    {
        var panel = CampaignPanel($"Frame diagnostics   ·   v{RunningVersion}",423,315);
        var level = FreightPicker(panel,"Overlay");
        foreach (var option in new[]{"Off","Minimal","Standard","Detailed","Developer diagnostics"}) level.AddItem(option);
        level.Select(Level);
        level.ItemSelected += i => { _displayLevel = (int)i; _performance = _performance with { Overlay = i>0 }; };
        var graph = new CheckButton { Text="Frame graph  ·  gold above 33 ms, red above 100 ms", ButtonPressed=_showGraph };
        panel.AddChild(graph);
        graph.Toggled += on=>_showGraph=on;
        Ui.Text(panel,Readout(4),14);
        Ui.Text(panel,string.Join("     ",_thresholds.Select((v,i)=>$">{v} ms   {_counts[i]}")),13,Ui.Gold);
        var controls = Ui.Row(panel);
        MenuButton(controls,_recording?"Stop recording":"Start recording",()=>{_recording=!_recording; ShowDiagnostics();});
        MenuButton(controls,"Reset",()=>{
            ResetPacing(false);
            _view.Phases.Clear(); ShowDiagnostics();
        });
        MenuButton(controls,"Copy summary",()=>DisplayServer.ClipboardSet(Readout(4)));
        MenuButton(controls,"Export JSON",ExportReport);
        if (_report != null) Ui.Text(panel,_report.IsCompletedSuccessfully?_report.Result:
            _report.IsFaulted?"Export failed. Check folder permissions.":"Saving report…",13,Ui.Muted);
        Ui.Text(panel,"Recent spikes    ·    total / simulation / presentation / unattributed",14,Ui.Gold);
        var scroll=new ScrollContainer { SizeFlagsVertical=Control.SizeFlags.ExpandFill };
        panel.AddChild(scroll);
        var list=Ui.Column(scroll,4);
        foreach(var s in _spikes.Reverse())
            Ui.Text(list,$"{s.Date}  #{s.Timing.Tick}    {s.Timing.Frame:0} / {s.SimulationMs:0} / {s.PresentationMs:0} / {s.UnattributedMs:0} ms    {s.Peak}  {s.PeakMs:0.#}   {s.Detail}",13);
        MenuButton(panel,"Back to performance",ShowPerformance);
    }

    private void ExportReport()
    {
        if (_report is { IsCompleted:false }) return;
        string path=ProjectSettings.GlobalizePath($"user://pacing-{DateTime.UtcNow:yyyyMMdd-HHmmss-fff}.json");
        var data=new { version=RunningVersion, summary=Readout(4), thresholds=_thresholds.ToArray(), counts=_counts.ToArray(),
            stages=_meter.Timing(), details=_meter.Details.ToArray(), ai=_meter.Decisions.ToArray(),
            routes=_meter.RouteSources.ToArray(), view=_view.Phases.ToArray(), frames=_frames.ToArray(), spikes=_spikes.ToArray() };
        _report=Task.Run(async ()=>{
            await using var stream=new FileStream(path,FileMode.CreateNew,System.IO.FileAccess.Write,FileShare.None,65536,true);
            await JsonSerializer.SerializeAsync(stream,data,Balance.Json);
            return path;
        });
        ShowDiagnostics();
    }
}
