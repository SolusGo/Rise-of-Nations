using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    // Manual review only. Use -- --wild-audition. No campaign is advanced,
    // no mix preferences are written and the system's mixer is untouched.
    private async void WildAudition()
    {
        try
        {
            if (_soundMuted || _mix.Ambience==0 || _mix.Effects==0)
                throw new InvalidOperationException("Enable ambience and effects in the game before the wildlife audition.");
            Mount(Simulation.New(_rules,42,world:new WorldSettings(MapSize.Small,1,Food:new FoodSettings())),true);
            SetSpeed(0);
            _music?.SetLevel(0);
            var audio = _audio!;
            var label = new Label { Position=new(26,155), MouseFilter=Control.MouseFilterEnum.Ignore };
            label.AddThemeColorOverride("font_color", Ui.Gold);
            label.AddThemeColorOverride("font_outline_color", Colors.Black);
            label.AddThemeConstantOverride("outline_size",6);
            label.AddThemeFontSizeOverride("font_size",22);
            _canvas.AddChild(label);
            GameCue[] sequence = [GameCue.Songbird,GameCue.Waterfowl,GameCue.BeeHum,GameCue.Bleat,
                GameCue.Lowing,GameCue.Hooves,GameCue.Whinny,GameCue.Growl,GameCue.Howl,GameCue.WildForage,
                GameCue.WildSpear,GameCue.WildBow,GameCue.WildRifle,GameCue.WildTrap,GameCue.WildDress,
                GameCue.WildNet,GameCue.Splash];
            await ToSignal(GetTree().CreateTimer(.7),SceneTreeTimer.SignalName.Timeout);
            using var capture = new AudioEffectRecord();
            bool save = OS.GetCmdlineUserArgs().Contains("--wild-audition-wav");
            if (save)
            {
                AudioServer.AddBusEffect(0,capture);
                capture.SetRecordingActive(true);
            }
            int index=0;
            foreach (var cue in sequence)
            {
                label.Text=$"Field sounds    {++index} / {sequence.Length}    {FoodCatalog.Label(cue)}";
                GD.Print(label.Text);
                if (_audio != audio || !audio.Play(cue, Camera.FocusPoint, Sim.ObservationNation))
                    throw new InvalidOperationException($"No emitter accepted {cue}.");
                double spacing=cue switch { GameCue.Howl => 2.4, GameCue.Lowing or GameCue.Whinny => 2,
                    GameCue.Growl or GameCue.BeeHum or GameCue.Bleat => 1.5, _ => 1.05 };
                await ToSignal(GetTree().CreateTimer(spacing), SceneTreeTimer.SignalName.Timeout);
            }
            if (save)
            {
                capture.SetRecordingActive(false);
                using var clip=capture.GetRecording();
                AudioServer.RemoveBusEffect(0,AudioServer.GetBusEffectCount(0)-1);
                if (clip.SaveToWav("user://wild-review.wav")!=Error.Ok)
                    throw new InvalidOperationException("Cannot write the audition.");
            }
            GD.Print($"Wildlife audition passed. Played {sequence.Length} positional cues.");
            GetTree().Quit();
        }
        catch (Exception failure)
        {
            GD.PushError($"Wildlife audition failed. {failure}");
            GetTree().Quit(1);
        }
    }
}
