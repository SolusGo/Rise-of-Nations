using Godot;

namespace Sovereign.View;

public sealed partial class Game
{
    private void VerifyGroupKeys()
    {
        if (_shortcutFile == SpeedSettingsFile) throw new InvalidOperationException("Use isolated preferences.");
        static void Check(bool pass, string reason)
        {
            if (!pass) throw new InvalidOperationException(reason);
        }
        void Hit(Key physical, Key logical, bool ctrl = false, bool shift = false, bool alt = false, bool repeat = false) =>
            _UnhandledInput(new InputEventKey
            {
                PhysicalKeycode = physical, Keycode = logical, KeyLabel = logical, Pressed = true, Echo = repeat,
                CtrlPressed = ctrl, ShiftPressed = shift, AltPressed = alt
            });

        ShowSpeedKeys();
        Press(_overlay!, "Restore defaults");
        var form = _overlay!;
        OptionButton Find(string name) => (OptionButton)form.FindChild(name, true, false);
        var layout = Find("NumberLayout");
        layout.Select(1);
        Press(form, "Control groups");
        var binding = Find("Group3Key");
        foreach (var collision in new[] { Key.Key4, Key.C, Key.Equal, Key.F2, Key.Q })
        {
            binding.Select(binding.GetItemIndex((int)collision));
            Press(form, "Apply");
            Check(_overlay == form, $"Control group overwrote {collision}.");
        }
        binding.Select(binding.GetItemIndex((int)Key.F9));
        Press(form, "Apply");
        Press(_overlay!, "Resume");
        _groupKeys = [.. NumberKeys];
        _legacySpeedKeys = false;
        ReadSpeedKeys();
        Check(_legacySpeedKeys && _groupKeys[2] == Key.F9 && GroupHint(2).Contains("Alt+") &&
            !GroupHint(3).Contains("Alt+") && SpeedHint(2).Contains(KeyName(Key.Key2)), "Incorrect classic bindings or hints.");
        var workers = Sim.State.Citizens.Values.Where(c => Sim.CanOrder(c, 0)).Take(2).Select(c => c.Id).ToArray();
        ClearSelection();
        Workers.Add(workers[0]);
        Hit(Key.Key2, (Key)'é', ctrl: true);
        Workers.Clear();
        Workers.Add(workers[1]);
        Hit(Key.Key2, (Key)'é', shift: true);
        Hit(Key.F9, Key.F9, ctrl: true);
        ClearSelection();
        SetSpeed(1);
        Hit(Key.Key2, (Key)'é');
        Check(Speed == 2 && Workers.Count == 0, "A classic speed triggered a recall.");
        Hit(Key.Key2, (Key)'é', alt: true);
        Check(Speed == 2 && Workers.Count == 2 && workers.All(Workers.Contains), "Cannot recall a group behind a preset.");
        Hit(Key.F9, Key.F9);
        Check(Workers.Count == 1 && Workers.Contains(workers[1]) && Speed == 2, "The remapped group was not recalled.");
        Hit(Key.Key3, (Key)'"');
        Check(Speed == 4 && Workers.Count == 1, "The classic preset was lost on remap.");
        string before = Sim.Save();
        ClearSelection();
        Hit(Key.Key2, (Key)'é', ctrl: true, alt: true);
        Hit(Key.F9, Key.F9, repeat: true);
        Hit(Key.Key2, (Key)'é', repeat: true);
        Check(before == Sim.Save() && Workers.Count == 0 && Speed == 4, "AltGr or a repeating key issued an order.");
        var text = new LineEdit();
        _hud!.Root.AddChild(text);
        text.GrabFocus();
        Hit(Key.Key2, (Key)'é');
        Hit(Key.F9, Key.F9);
        Hit(Key.Equal, (Key)'+');
        Hit(Key.Key2, (Key)'é', ctrl: true);
        Check(Speed == 4 && Workers.Count == 0 && before == Sim.Save(), "Typing triggered a group or speed.");
        text.ReleaseFocus();
        text.QueueFree();
        ShowSpeedKeys();
        Press(_overlay!, "Restore defaults");
        Press(_overlay!, "Apply");
        Press(_overlay!, "Resume");
        Check(!_legacySpeedKeys && _groupKeys.SequenceEqual(NumberKeys), "Reset lost a group key.");
        SetSpeed(0);
        Hit(Key.Key2, (Key)'é');
        Check(Speed == 0 && Workers.Count == 2, "Default group recall failed on alternate labels.");
        ClearSelection();
        GD.Print("Control group remapping, alternate labels, classic speeds, text entry and reset verified.");
    }
}
