using Godot;
using Sovereign.Core;
using System.Text.Json;

namespace Sovereign.View;

public sealed partial class Game
{
    private const string VisualsFile = "user://visual-settings.json";
    private VisualOptions _visualOptions = new(false, false, false);
    private sealed record VisualOptions(bool Daylight, bool ReduceMotion, bool ReduceEffects);

    private void ReadVisualSettings()
    {
        string path = ProjectSettings.GlobalizePath(VisualsFile);
        if (!File.Exists(path)) return;
        try
        {
            _visualOptions = JsonSerializer.Deserialize<VisualOptions>(File.ReadAllText(path), Balance.Json) ?? _visualOptions;
            ClothFlags.SetReducedMotion(_visualOptions.ReduceMotion);
        }
        catch (Exception error) when (CampaignSaves.IsSaveError(error))
        {
            GD.PushWarning($"Visual settings could not be read. {error.Message}");
        }
    }

    private void VisualSettings()
    {
        var body = CampaignPanel("Visual settings", 260, 160);
        var daylight = new CheckButton { Text = "Constant daylight", ButtonPressed = _visualOptions.Daylight };
        var motion = new CheckButton { Text = "Reduce decorative motion", ButtonPressed = _visualOptions.ReduceMotion };
        var effects = new CheckButton { Text = "Reduce battlefield effects", ButtonPressed = _visualOptions.ReduceEffects };
        body.AddChild(daylight);
        body.AddChild(motion);
        body.AddChild(effects);
        var status = Ui.Text(body, "", 13, Ui.Muted);
        var actions = Ui.Row(body);
        MenuButton(actions, "Apply", () =>
        {
            var settings = new VisualOptions(daylight.ButtonPressed, motion.ButtonPressed, effects.ButtonPressed);
            try
            {
                LocalJson.Write(ProjectSettings.GlobalizePath(VisualsFile), JsonSerializer.Serialize(settings, Balance.Json));
                _visualOptions = settings;
                ClothFlags.SetReducedMotion(settings.ReduceMotion);
                ShowPause();
            }
            catch (Exception error) when (CampaignSaves.IsSaveError(error))
            {
                status.Text = error.Message;
            }
        }, true);
        MenuButton(actions, "Back", () => ShowPause());
    }
}
