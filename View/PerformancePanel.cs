using System.Text.Json;
using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private const string PerformanceFile = "user://performance-settings.json";
    private readonly record struct PerformanceOptions(string Preset, int UnitDetail, bool Shadows, bool Effects, int FrameLimit, bool Overlay,
        int InterfaceScale = 100, int Foliage = 100, bool WindowLights = true);
    private static readonly PerformanceOptions[] PerformancePresets =
    [
        new("Low", 0, false, false, 0, false, Foliage: 25, WindowLights: false),
        new("Medium", 1, true, false, 0, false, Foliage: 50),
        new("High", 2, true, true, 0, false),
        new("Ultra", 3, true, true, 0, false),
        new("Strategic spectator", 0, false, false, 0, true, Foliage: 0, WindowLights: false)
    ];

    private PerformanceOptions _performance = PerformancePresets[2];
    private SampleWindow? _benchmarkTicks, _benchmarkPresentation;
    private bool _benchmarkSimulationOnly;
    private double _lastFrameMilliseconds, _lastTickMilliseconds;
    private bool MeasurePresentation => PerformanceReadout || _benchmarkTicks is not null;
    internal bool PerformanceReadout => _performance.Overlay;
    internal string PerformanceSummary =>
        $"{1000 / Math.Max(1, _lastFrameMilliseconds):0} FPS · {_lastFrameMilliseconds:0.#} ms frame · {_lastTickMilliseconds:0.#} ms tick\n" +
        $"{(Speed < 0 ? "Uncapped" : $"{Speed}× requested")} · {SpectatorRate / Sim.Rules.TickRate:0.0}× achieved · " +
        $"{_view.VisibleCitizens}/{Sim.State.Citizens.Count} citizens drawn · {Sim.PendingReplans} route replans\n" +
        $"Oldest replan {Sim.OldestReplanTicks} ticks · {(int)(_accumulator / Sim.Step)} ticks due · save {_autosaveStatus.ToLowerInvariant()} · capture {_lastSaveCaptureMs:0.#} ms";

    private void ReadPerformanceSettings()
    {
        string path = ProjectSettings.GlobalizePath(PerformanceFile);
        if (!File.Exists(path)) return;
        try
        {
            var settings = JsonSerializer.Deserialize<PerformanceOptions>(File.ReadAllText(path), Balance.Json);
            if (settings.UnitDetail is >= 0 and <= 3 && settings.FrameLimit is >= 0 and <= 240 && !string.IsNullOrEmpty(settings.Preset))
                _performance = settings;
            Engine.MaxFps = _performance.FrameLimit;
            ApplyInterfaceScale();
        }
        catch (Exception error) when (CampaignSaves.IsSaveError(error))
        {
            GD.PushWarning($"Performance settings could not be read. {error.Message}");
        }
    }

    private void ApplyInterfaceScale()
    {
        float scale = Math.Clamp(_performance.InterfaceScale, 85, 110) / 100f;
        GetWindow().ContentScaleSize = new Vector2I((int)(1440 / scale), (int)(900 / scale));
    }

    private void ShowPerformance()
    {
        var card = CampaignPanel("Performance", 310, 270);
        var body = AdministrationRows(card);
        var presets = FreightPicker(body, "Preset");
        foreach (var preset in PerformancePresets) presets.AddItem(preset.Preset);
        int custom = presets.ItemCount;
        presets.AddItem("Custom");
        int initial = Array.FindIndex(PerformancePresets, preset => preset.Preset == _performance.Preset);
        presets.Select(initial >= 0 ? initial : custom);
        var detail = FreightPicker(body, "Full animation up to zoom span");
        foreach (string label in new[] { "Near · 48 m", "Medium · 88 m", "Far · 158 m", "Full · no simplification" }) detail.AddItem(label);
        var foliage = FreightPicker(body, "Ground cover");
        foreach (int percent in new[] { 0, 25, 50, 75, 100 }) foliage.AddItem($"{percent}%", percent);
        Ui.Text(body, "Compatibility renderer · native resolution. Distance detail switches with zoom.", 13, Ui.Muted);
        var shadows = new CheckButton { Text = "Sun shadows" };
        var lights = new CheckButton { Text = "Occupied building window lights" };
        body.AddChild(lights);
        var effects = new CheckButton { Text = "Battlefield effects" };
        var overlay = new CheckButton { Text = "Performance readout" };
        body.AddChild(shadows);
        body.AddChild(effects);
        body.AddChild(overlay);
        var limit = FreightPicker(body, "Frame limit");
        foreach (int fps in new[] { 0, 30, 60, 120, 144, 240 }) limit.AddItem(fps == 0 ? "Display default" : $"{fps} FPS", fps);
        limit.Select(Math.Max(0, limit.GetItemIndex(_performance.FrameLimit)));
        var scale = FreightPicker(body, "HUD scale");
        scale.AddItem("Compact · 85%", 85);
        scale.AddItem("Standard · 100%", 100);
        scale.AddItem("Enlarged · 110%", 110);
        scale.Select(Math.Max(0, scale.GetItemIndex(_performance.InterfaceScale)));
        void LoadControls(PerformanceOptions options)
        {
            detail.Select(options.UnitDetail);
            foliage.Select(Math.Max(0, foliage.GetItemIndex(options.Foliage)));
            shadows.SetPressedNoSignal(options.Shadows);
            lights.SetPressedNoSignal(options.WindowLights);
            effects.SetPressedNoSignal(options.Effects);
            overlay.SetPressedNoSignal(options.Overlay);
        }
        LoadControls(_performance);
        presets.ItemSelected += index =>
        {
            if (index < custom) LoadControls(PerformancePresets[index]);
        };
        detail.ItemSelected += _ => presets.Select(custom);
        foliage.ItemSelected += _ => presets.Select(custom);
        shadows.Toggled += _ => presets.Select(custom);
        lights.Toggled += _ => presets.Select(custom);
        effects.Toggled += _ => presets.Select(custom);
        var status = Ui.Text(body, "", 13, Ui.Muted);
        var actions = Ui.Row(card);
        MenuButton(actions, "Apply", () =>
        {
            var settings = new PerformanceOptions(presets.GetItemText(presets.Selected), detail.Selected,
                shadows.ButtonPressed, effects.ButtonPressed, limit.GetSelectedId(), overlay.ButtonPressed, scale.GetSelectedId(), foliage.GetSelectedId(), lights.ButtonPressed);
            try
            {
                LocalJson.Write(ProjectSettings.GlobalizePath(PerformanceFile), JsonSerializer.Serialize(settings, Balance.Json));
                _performance = settings;
                if (Spectating && settings.Preset == "Strategic spectator") Political = true;
                ApplyInterfaceScale();
                Engine.MaxFps = settings.FrameLimit;
                ShowPause();
            }
            catch (Exception error) when (CampaignSaves.IsSaveError(error))
            {
                status.Text = error.Message;
            }
        }, true);
        MenuButton(actions, "Reset defaults", () =>
        {
            presets.Select(2);
            limit.Select(0);
            scale.Select(1);
            LoadControls(PerformancePresets[2]);
        });
        MenuButton(actions, "Back", () => ShowPause());
    }

    private sealed class SampleWindow
    {
        private readonly double[] _values = new double[32768];
        private long _samples;
        private double _worst;
        public void Add(double value)
        {
            _values[_samples++ % _values.Length] = value;
            _worst = Math.Max(_worst, value);
        }

        public object Summary()
        {
            int count = (int)Math.Min(_values.Length, _samples);
            var sorted = _values[..count];
            Array.Sort(sorted);
            double Percentile(double p) => count == 0 ? 0 : sorted[(int)Math.Ceiling((count - 1) * p)];
            return new
            {
                samples = _samples, retainedSamples = count, medianMs = Percentile(.50),
                p95Ms = Percentile(.95), p99Ms = Percentile(.99), worstMs = _worst
            };
        }

        public double Percentile(double p)
        {
            int count = (int)Math.Min(_values.Length, _samples);
            if (count == 0) return 0;
            var sorted = _values[..count];
            Array.Sort(sorted);
            return sorted[(int)Math.Ceiling((count - 1) * p)];
        }
    }
}
