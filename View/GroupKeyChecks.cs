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
        var feedback = (Label)form.FindChild("KeyFeedback", true, false);
        var swap = (Button)form.FindChild("ShortcutSwap", true, false);
        void Listen() => Press((Control)binding.GetParent(), "Bind");
        void Capture(Key physical, Key label, bool ctrl = false, bool alt = false, bool repeat = false) =>
            _Input(new InputEventKey { PhysicalKeycode = physical, KeyLabel = label, Keycode = label,
                Pressed = true, CtrlPressed = ctrl, AltPressed = alt, Echo = repeat });
        string initial = Sim.Save();
        Press(form, "Check key");
        Capture(Key.Key2, (Key)'é');
        Check(feedback.Text.Contains("é") && feedback.Text.Contains("Group 2") && feedback.Text.Contains("Speed 2"),
            "Key check lost the printed label, group or classic preset");
        Capture(Key.W, Key.Z);
        Check(feedback.Text.Contains("Z") && feedback.Text.Contains("Pan up"), "A second AZERTY key was missed.");
        Capture(Key.Y, Key.Z);
        Check(feedback.Text.Contains("Z") && feedback.Text.Contains("Chronicle"), "QWERTZ position was lost.");
        Capture(Key.Escape, Key.Escape);
        Check(_shortcutCapture == null && _overlay == form, "Key lookup failed to finish.");
        Press((Control)Find("Group1Key").GetParent(), "Bind");
        Capture(Key.Key2, (Key)'é');
        Check(swap.Visible && feedback.Text.Contains("Group 2"), "A group exchange was unavailable.");
        Press(form, "Swap keys");
        Check(Find("Group1Key").GetSelectedId() == (int)Key.Key2 && Find("Group2Key").GetSelectedId() == (int)Key.Key1 &&
            !swap.Visible && _groupKeys[0] == Key.Key1, "A group swap applied outside the draft.");
        Press(form, "Restore defaults");
        layout.Select(1);
        Listen();
        Capture(Key.Q, Key.A);
        Check(feedback.Text.Contains("Rotate left") && feedback.Text.Contains("Group 3") &&
            binding.GetSelectedId() == (int)Key.Q && !swap.Visible && _groupKeys[2] == Key.Key3, "Missing physical conflict or early write.");
        Listen();
        Capture(Key.F9, Key.F9, ctrl: true, alt: true);
        Capture(Key.F9, Key.F9, repeat: true);
        Check(_shortcutCapture != null && binding.GetSelectedId() == (int)Key.Q, "AltGr or echo bound a shortcut.");
        Capture(Key.Escape, Key.Escape);
        Check(_shortcutCapture == null && _overlay == form && binding.GetSelectedId() == (int)Key.Q, "Esc closed the editor.");
        Listen();
        _Notification((int)NotificationApplicationFocusOut);
        Check(_shortcutCapture == null, "Focus loss left key capture armed.");
        Listen();
        Press(form, "Commands and speed");
        Check(_shortcutCapture == null, "Changing tab left key capture armed.");
        var railway = Find("RailwaysKey");
        Press((Control)railway.GetParent(), "Bind");
        Capture(Key.Key2, (Key)'é');
        Check(_shortcutCapture != null && railway.GetSelectedId() == (int)Key.C,
            "A number position was assigned to a command.");
        Capture(Key.Semicolon, (Key)'ö');
        Check(_shortcutCapture == null && railway.GetSelectedId() == (int)Key.Semicolon &&
            _railwaysKey == Key.C, "The physical position was lost or applied prematurely.");
        void SelectKey(OptionButton picker, Key key)
        {
            int index = picker.GetItemIndex((int)key);
            picker.Select(index);
            picker.EmitSignal(OptionButton.SignalName.ItemSelected, index);
        }
        SelectKey(railway, Key.C);
        var slower = Find("SlowerKey");
        var faster = Find("FasterKey");
        SelectKey(slower, Key.Equal);
        Check(swap.Visible && feedback.Text.Contains("Faster"), "Speed exchange unavailable from the dropdown.");
        Press(form, "Swap keys");
        Check(!swap.Visible && faster.GetSelectedId() == (int)Key.Minus && slower.GetSelectedId() == (int)Key.Equal &&
            _slowerKey == Key.Minus && _fasterKey == Key.Equal, "Speed exchange was incomplete or applied too soon.");
        Press((Control)faster.GetParent(), "Bind");
        Capture(Key.Semicolon, (Key)'ö');
        Press(form, "Check key");
        Capture(Key.Semicolon, (Key)'ö');
        Check(feedback.Text.Contains("ö") && feedback.Text.Contains("Faster"), "Remapped speed label was lost.");
        Press(form, "Control groups");
        Check(Sim.Save() == initial, "Shortcut diagnosis issued an order.");
        foreach (var collision in new[] { Key.Key4, Key.C, Key.Equal, Key.F2, Key.Q })
        {
            SelectKey(binding, collision);
            Press(form, "Apply");
            Check(_overlay == form, $"Control group overwrote {collision}.");
        }
        Listen();
        Capture(Key.F9, Key.F9);
        Check(_shortcutCapture == null && binding.GetSelectedId() == (int)Key.F9, "Capture failed");
        Press(form, "Apply");
        Press(_overlay!, "Resume");
        _groupKeys = [.. NumberKeys];
        _legacySpeedKeys = false;
        _slowerKey = Key.Minus;
        _fasterKey = Key.Equal;
        ReadSpeedKeys();
        Check(_slowerKey == Key.Equal && _fasterKey == Key.Semicolon, "Speed and group preferences did not reload together.");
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
        Hit(Key.Semicolon, (Key)'ö');
        Check(Speed == 2, "The new Faster position failed.");
        Hit(Key.Equal, (Key)'+');
        Check(Speed == 1, "The exchanged Slower position failed.");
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
        ReadSpeedKeys();
        Check(!_legacySpeedKeys && _groupKeys.SequenceEqual(NumberKeys) && _fasterKey == Key.Equal && _slowerKey == Key.Minus,
            "Reset lost a group or speed key.");
        SetSpeed(0);
        Hit(Key.Key2, (Key)'é');
        Check(Speed == 0 && Workers.Count == 2, "Default group recall failed on alternate labels.");
        ClearSelection();
        GD.Print("Verified repeated key lookup, legal swaps, reserved keys, group and speed reload, focus loss and cancellation.");
        GD.Print("Control group remapping, alternate labels, classic speeds, text entry and reset verified.");
    }
}
