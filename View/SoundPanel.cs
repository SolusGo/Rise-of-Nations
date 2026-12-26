using System.Text.Json;
using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal readonly record struct SoundMix(int Effects, int Ambience, int Voices, int Music)
{
    public static readonly SoundMix Default = new(100, 100, 100, 100);
    public static float Db(int gain) => gain == 0 ? -80 : Mathf.LinearToDb(gain / 100f);
    public bool Valid => Effects is >= 0 and <= 100 && Ambience is >= 0 and <= 100 &&
        Voices is >= 0 and <= 100 && Music is >= 0 and <= 100;
}

public sealed partial class Game
{
    private SoundMix _mix = SoundMix.Default;
    private string _mixFile = "user://sound-levels.json";
    private bool _testingMix;

    private void ReadMix()
    {
        string path = ProjectSettings.GlobalizePath(_mixFile);
        if (!File.Exists(path)) return;
        try
        {
            var levels = JsonSerializer.Deserialize<SoundMix>(File.ReadAllText(path), Balance.Json);
            if (levels.Valid) _mix = levels;
        }
        catch (Exception error) when (CampaignSaves.IsSaveError(error))
        {
            GD.PushWarning($"Sound settings could not be read. {error.Message}");
        }
    }

    private void Listen(SoundMix levels)
    {
        _audio?.SetLevels(levels);
        _music?.SetLevel(levels.Music);
    }

    private void ShowSoundMix()
    {
        var body = CampaignPanel("Sound mix", 282, 202);
        _testingMix = true;
        Ui.Text(body, _soundMuted ? "Sound effects are muted in the pause menu." :
            _music!.Muted ? "Music is muted in the pause menu." : "Listen as you adjust the levels. Zero silences a channel.", 14, Ui.Muted);
        var draft = _mix;
        var sliders = new List<HSlider>();
        void Channel(string name, string hint, int level, Action<int> change)
        {
            var line = Ui.Row(body, 12);
            var caption = Ui.Column(line, 0);
            caption.CustomMinimumSize = new Vector2(200, 0);
            Ui.Text(caption, name, 17);
            Ui.Text(caption, hint, 12, Ui.Muted);
            var slider = new HSlider
            {
                Name = name + "Level", MaxValue = 100, Step = 1, Value = level,
                SizeFlagsVertical = Control.SizeFlags.ShrinkCenter,
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(172, 28)
            };
            sliders.Add(slider);
            line.AddChild(slider);
            var value = Ui.Text(line, $"{level}%", 16, Ui.Gold);
            value.CustomMinimumSize = new Vector2(54, 0);
            value.HorizontalAlignment = HorizontalAlignment.Right;
            slider.ValueChanged += gain =>
            {
                value.Text = $"{gain:0}%";
                change((int)gain);
                Listen(draft);
            };
        }
        Channel("Effects", "Work, combat and commands", draft.Effects, v => draft = draft with { Effects = v });
        Channel("Ambience", "Village, water and wildlife", draft.Ambience, v => draft = draft with { Ambience = v });
        Channel("Voices", "Civilian and military replies", draft.Voices, v => draft = draft with { Voices = v });
        Channel("Music", "Campaign score", draft.Music, v => draft = draft with { Music = v });
        var previews = Ui.Row(body);
        Ui.Button(previews, "Test effects", () => _audio?.Survey(SurveyCue.Save));
        Ui.Button(previews, "Test voices", () => _audio?.CitizenReply(1, Reply.Select));
        Ui.Space(previews);
        Ui.Button(previews, "Defaults", () => { foreach (var slider in sliders) slider.Value = 100; });
        var status = Ui.Text(body, "", 13, Ui.Muted);
        var actions = Ui.Row(body);
        Ui.Button(actions, "Cancel", () => ShowPause());
        Ui.Space(actions);
        Ui.Button(actions, "Save levels", () =>
        {
            try
            {
                File.WriteAllText(ProjectSettings.GlobalizePath(_mixFile), JsonSerializer.Serialize(draft, Balance.Json));
                _mix = draft;
                ShowPause("Sound levels saved.");
            }
            catch (Exception error) when (CampaignSaves.IsSaveError(error))
            {
                status.Text = "Could not save levels. Check write access and free space.";
            }
        }, primary: true);
    }

    private void VerifySoundMix()
    {
        string original = _mixFile;
        _mixFile = $"user://sound-smoke-{Guid.NewGuid():N}.json";
        try
        {
            Press(_overlay!, "Sound mix");
            void Adjust(string id, int gain) => ((HSlider)_overlay!.FindChild(id + "Level", true, false)).Value = gain;
            Adjust("Effects", 0);
            if (_audio!.Survey(SurveyCue.Save) || !_audio.CitizenReply(1, Reply.Select))
                throw new InvalidOperationException("Effects level changed voice playback.");
            Adjust("Effects", 73);
            Adjust("Voices", 0);
            Adjust("Music", 25);
            Adjust("Ambience", 42);
            if (_audio.CitizenReply(1, Reply.Select) || !_audio.Survey(SurveyCue.Pin))
                throw new InvalidOperationException("Voice level changed effects playback.");
            Press(_overlay!, "Save levels");
            _mix = SoundMix.Default;
            ReadMix();
            if (_mix != new SoundMix(73, 42, 0, 25)) throw new InvalidOperationException("Sound levels did not reload.");
            Press(_overlay!, "Sound mix");
            Press(_overlay!, "Defaults");
            Press(_overlay!, "Cancel");
            if (_audio.CitizenReply(1, Reply.Select)) throw new InvalidOperationException("Cancelled mix was applied.");
            _mix = SoundMix.Default;
            Listen(_mix);
            GD.Print("Sound levels verified independent effects and voices, save, reload and cancel.");
        }
        finally
        {
            File.Delete(ProjectSettings.GlobalizePath(_mixFile));
            _mixFile = original;
        }
    }
}
