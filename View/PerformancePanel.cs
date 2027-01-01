using System.Text.Json;
using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private const string PerformanceFile = "user://performance-settings.json";
    private readonly record struct PerformanceOptions(string Preset, int UnitDetail, bool Shadows, bool Effects, int FrameLimit, bool Overlay,
        int InterfaceScale = 100, int Foliage = 100, bool WindowLights = true, int BuildingDetail = 2,
        int AnimationRange = 100, int ShadowQuality = 2, bool FixedDetail = false);
    private static readonly PerformanceOptions[] PerformancePresets =
    [
        new("Low", 0, false, false, 0, false, Foliage: 25, WindowLights: false, BuildingDetail: 0, AnimationRange: 75, ShadowQuality: 0),
        new("Medium", 1, true, false, 0, false, Foliage: 50, BuildingDetail: 1, ShadowQuality: 1),
        new("High", 2, true, true, 0, false),
        new("Ultra", 3, true, true, 0, false, BuildingDetail: 3),
        new("Strategic spectator", 0, false, false, 0, true, Foliage: 0, WindowLights: false, BuildingDetail: 0, AnimationRange: 75)
    ];

    private PerformanceOptions _performance = PerformancePresets[2];
    private SampleWindow? _benchmarkTicks, _benchmarkPresentation;
    private bool _benchmarkSimulationOnly;
    private double _lastFrameMilliseconds, _lastTickMilliseconds;
    private bool MeasurePresentation => _measuring || PerformanceReadout || _benchmarkTicks is not null;
    internal bool PerformanceReadout => _performance.Overlay;
    private void ReadPerformanceSettings()
    {
        string path = ProjectSettings.GlobalizePath(PerformanceFile);
        if (!File.Exists(path)) return;
        try
        {
            var settings = JsonSerializer.Deserialize<PerformanceOptions>(File.ReadAllText(path), Balance.Json);
            if (settings.UnitDetail is >= 0 and <= 3 && settings.FrameLimit is >= 0 and <= 240 && !string.IsNullOrEmpty(settings.Preset))
                _performance = settings with
                {
                    BuildingDetail = Math.Clamp(settings.BuildingDetail, 0, 3),
                    ShadowQuality = Math.Clamp(settings.ShadowQuality, 0, 2),
                    AnimationRange = settings.AnimationRange is 50 or 75 or 125 or 150 ? settings.AnimationRange : 100
                };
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
        var card = CampaignPanel($"Performance   ·   v{RunningVersion}", 352, 296);
        MenuButton(card, "Frame diagnostics and recording", ShowDiagnostics);
        var body = AdministrationRows(card);
        var presets = FreightPicker(body, "Preset");
        foreach (var preset in PerformancePresets) presets.AddItem(preset.Preset);
        int custom = presets.ItemCount;
        presets.AddItem("Custom");
        int initial = Array.FindIndex(PerformancePresets, preset => preset.Preset == _performance.Preset);
        presets.Select(initial >= 0 ? initial : custom);
        var detail = FreightPicker(body, "Citizen detail");
        var structures = FreightPicker(body, "Buildings");
        detail.TooltipText = "High and Ultra show sculpted faces, layered hair, cloth folds, leather gear and fitted armour at close range.";
        structures.TooltipText = "High and Ultra add fine architecture, field and tree detail, contact shadows, lamplight and coastal reflections. Ultra uses more lighting samples and 4× multisample anti-aliasing.";
        foreach (string label in new[] { "Low", "Medium", "High", "Ultra" })
        {
            detail.AddItem(label);
            structures.AddItem(label);
        }
        var distance = FreightPicker(body, "Animation range");
        foreach (int percent in new[] {50, 75, 100, 125, 150}) distance.AddItem($"{percent}%", percent);
        var adaptive = new CheckButton { Text = "Adjust detail with zoom" };
        body.AddChild(adaptive);
        var foliage = FreightPicker(body, "Ground cover");
        foreach (int percent in new[] { 0, 25, 50, 75, 100 }) foliage.AddItem($"{percent}%", percent);
        Ui.Text(body, "Compatibility renderer · native resolution only", 13, Ui.Muted);
        var shadows = FreightPicker(body, "Sun shadows");
        foreach (string label in new[] { "Off", "Low", "Medium", "High" }) shadows.AddItem(label);
        var lights = new CheckButton { Text = "Occupied building window lights" };
        body.AddChild(lights);
        var effects = new CheckButton { Text = "Battlefield effects" };
        var overlay = new CheckButton { Text = "Performance readout" };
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
            shadows.Select(options.Shadows ? options.ShadowQuality + 1 : 0);
            structures.Select(options.BuildingDetail);
            adaptive.SetPressedNoSignal(!options.FixedDetail);
            distance.Select(Math.Max(0, distance.GetItemIndex(options.AnimationRange)));
            distance.Disabled = options.FixedDetail;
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
        shadows.ItemSelected += _ => presets.Select(custom);
        structures.ItemSelected += _ => presets.Select(custom);
        adaptive.Toggled += on => { distance.Disabled = !on; presets.Select(custom); };
        distance.ItemSelected += _ => presets.Select(custom);
        lights.Toggled += _ => presets.Select(custom);
        effects.Toggled += _ => presets.Select(custom);
        var actions = Ui.Row(card);
        MenuButton(actions, "Preview", () =>
        {
            var settings = new PerformanceOptions(presets.GetItemText(presets.Selected), detail.Selected,
                shadows.Selected > 0, effects.ButtonPressed, limit.GetSelectedId(), overlay.ButtonPressed, scale.GetSelectedId(),
                foliage.GetSelectedId(), lights.ButtonPressed, structures.Selected, distance.GetSelectedId(),
                Math.Max(0, shadows.Selected - 1), !adaptive.ButtonPressed);
            PreviewPerformance(settings);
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

    private (PerformanceOptions Options, bool Political, ulong Expires)? _preview;

    private void ApplyPerformance(PerformanceOptions settings, bool political)
    {
        _performance = settings;
        if (!settings.Overlay) _displayLevel = 0;
        Political = political;
        ApplyInterfaceScale();
        Engine.MaxFps = settings.FrameLimit;
    }

    private void PreviewPerformance(PerformanceOptions settings)
    {
        CloseOverlay();
        _preview = (_performance, Political, Time.GetTicksMsec() + 15000);
        ApplyPerformance(settings, Political || Spectating && settings.Preset == "Strategic spectator");
        _overlay = Ui.Layer(_canvas);
        var card = Ui.Column(Ui.Card(_overlay, .5f, .1f, .5f, .1f, -220, 0, 220, 112), 6);
        var status = Ui.Text(card, "Preview · reverts automatically after 15 seconds", 15, Ui.Gold);
        var row = Ui.Row(card);
        MenuButton(row, "Keep changes", () =>
        {
            try
            {
                LocalJson.Write(ProjectSettings.GlobalizePath(PerformanceFile), JsonSerializer.Serialize(settings, Balance.Json));
                _preview = null;
                ShowPause();
            }
            catch (Exception error) when (CampaignSaves.IsSaveError(error)) { status.Text = error.Message; }
        }, true);
        MenuButton(row, "Revert", ShowPerformance);
    }

    private sealed class SampleWindow
    {
        private readonly double[] _values = new double[32768];
        private long _samples;
        public long Count => _samples;
        private double _worst;
        private long _over33, _over200, _over500, _over1000;
        public void Add(double value)
        {
            _values[_samples++ % _values.Length] = value;
            _worst = Math.Max(_worst, value);
            if (value > 33) _over33++;
            if (value > 200) _over200++;
            if (value > 500) _over500++;
            if (value > 1000) _over1000++;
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
                p95Ms = Percentile(.95), p99Ms = Percentile(.99), p999Ms = Percentile(.999),
                above33 = _over33, above200 = _over200, above500 = _over500, above1000 = _over1000, worstMs = _worst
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
