using Godot;

namespace Sovereign.View;

public sealed partial class Game
{
    // Model the positions used by the check. No layout is installed, activated
    // or changed on the host. Key presses go only to this Godot viewport.
    private static KeyboardLabels AzertyExample() => KeyboardLabels.Create(KeyboardLabels.ActiveIndex,
        "AZERTY (test)", key => key switch
        {
            Key.Q => Key.A, Key.A => Key.Q, Key.W => Key.Z, Key.Z => Key.W,
            Key.Key1 => (Key)'&', Key.Key2 => (Key)'é', Key.Key3 => (Key)'"', Key.Key4 => (Key)'\'',
            Key.Key5 => (Key)'(', Key.Key6 => (Key)'-', Key.Key7 => (Key)'è', Key.Key8 => (Key)'_',
            Key.Key9 => (Key)'ç', Key.Key0 => (Key)'à', Key.Minus => (Key)')', Key.Apostrophe => (Key)'ù',
            Key.M => Key.Comma, Key.Comma => Key.Semicolon, Key.Semicolon => Key.M,
            _ => key
        });

    private void VerifyKeyboardLayouts()
    {
        if (_shortcutFile == SpeedSettingsFile) throw new InvalidOperationException("Use isolated preferences.");
        static void Check(bool ok, string issue)
        {
            if (!ok) throw new InvalidOperationException(issue);
        }
        static void Tap(Key physical, Key printed = 0, bool alt = false, bool ctrl = false, bool shift = false)
        {
            foreach (bool down in new[] { true, false })
            {
                var key = new InputEventKey
                {
                    Pressed = down, PhysicalKeycode = physical, Keycode = printed == 0 ? physical : printed,
                    KeyLabel = printed == 0 ? physical : printed, AltPressed = alt, CtrlPressed = ctrl, ShiftPressed = shift
                };
                Input.ParseInputEvent(key);
                Input.FlushBufferedEvents();
            }
        }
        void NavigateTo(string caption)
        {
            for (int i = 0; i < 100; i++)
            {
                if (GetViewport().GuiGetFocusOwner() is Button b && b.Text == caption) return;
                Tap(Key.Tab);
            }
            throw new InvalidOperationException($"Tab did not reach {caption}.");
        }
        OptionButton Picker(string name) => (OptionButton)_overlay!.FindChild(name, true, false);
        string Feedback() => ((Label)_overlay!.FindChild("KeyFeedback", true, false)).Text;
        void Mode(int index)
        {
            var choice = Picker("KeyLabels");
            choice.Select(index);
            choice.EmitSignal(OptionButton.SignalName.ItemSelected, index);
        }
        var original = KeyboardLabels.Read();
        var azerty = AzertyExample();
        var qwertz = KeyboardLabels.Create(original.Index, "QWERTZ (test)", key => key switch
        {
            Key.Z => Key.Y, Key.Y => Key.Z, Key.Minus => (Key)'ß', Key.Semicolon => (Key)'ö', _ => key
        });
        var ambiguous = KeyboardLabels.Create(original.Index, "Repeated labels", k => k == Key.Q ? Key.A : k);
        Check(ambiguous.Label(Key.A) != ambiguous.Label(Key.Q) && ambiguous.Label(Key.Q).Contains("Q"),
            "Two equal printed keys were indistinguishable.");
        string before = Sim.Save();
        ShowPause();
        NavigateTo("Keyboard shortcuts");
        Tap(Key.Enter);
        var editor = _overlay!;
        Check(Picker("KeyLabels").Text.Contains(original.Name), "Missing current Windows layout.");
        SetKeyboardLabels(azerty);
        Check(Picker("PanUpKey").Text == "Z" && Picker("TurnLeftKey").Text == "A" &&
            Picker("Group2Key").Text == "é" && Picker("NumberLayout").GetItemText(1).Contains("[é]"),
            "Open controls did not relabel after a layout change.");
        Picker("NumberLayout").Select(1);
        NavigateTo("Control groups");
        Tap(Key.Enter);
        NavigateTo("Bind");
        Tap(Key.Enter);
        Check(_shortcutCapture != null, "Enter did not start binding.");
        Tap(Key.Key2, (Key)'é');
        Check(_shortcutCapture == null && Feedback().Contains("[é]") && Feedback().Contains("Group 1"),
            $"A real viewport key did not enter the group draft. {Feedback()}");
        Press(editor, "Check key");
        Tap(Key.Key2, (Key)'é');
        Check(Feedback().Contains("Conflict") && Feedback().Contains("Group 1") && Feedback().Contains("Group 2"),
            "Checking an unresolved key did not show both owners.");
        Tap(Key.Escape);
        Check(Picker("Group1Key").Text == "é" && Feedback().Contains("Swap") &&
            editor.FindChild("ShortcutSwap", true, false) is Button { Visible: true },
            "Checking a key cancelled the proposed swap.");
        Press(editor, "Commands and speed");
        Press(editor, "Control groups");
        SetKeyboardLabels(qwertz);
        Check(_overlay == editor && Picker("NumberLayout").Selected == 1 && Picker("Group1Key").Text == "2" &&
            Picker("ChronicleKey").Text == "Z" && Feedback().Contains("[2]") && _groupKeys[0] == Key.Key1,
            "The draft, conflict or displayed position was lost during a layout switch.");
        Mode(1);
        Check(Picker("ChronicleKey").Text == "Y" && Shortcut(WorldAction.Chronicle) == "Z", "Draft leaked to the HUD.");
        Press(editor, "Swap keys");
        SetKeyboardLabels(azerty);
        Check(Picker("Group2Key").Text == "1" && Picker("Group1Key").Text == "2", "US position labels changed with the layout.");
        Mode(0);
        Check(Picker("Group2Key").Text == "&" && Picker("Group1Key").Text == "é", "Swap was lost when restoring labels.");
        Press(editor, "Check key");
        Tap(Key.Key2, (Key)'é');
        Check(Feedback().Contains("Alt for Group 1"), "Check key missed the swapped classic group.");
        foreach (var (ctrl, shift, alt, expected) in new[]
        {
            (true, false, false, "Replace Group 1"), (false, true, false, "Add to Group 1"),
            (false, false, true, "Recall Group 1"), (true, true, false, "Replace Group 1"),
            (true, false, true, "No command"), (false, true, true, "No command")
        })
        {
            Tap(Key.Key2, (Key)'é', alt, ctrl, shift);
            Check(Feedback().Contains(expected) && Speed == 0 && _shortcutCapture != null && Workers.Count == 0 &&
                Sim.Save() == before, $"Preview of {expected} issued an order or showed the wrong action.");
        }
        Tap(Key.Escape);
        Check(_shortcutCapture == null && _overlay == editor, "Escape issued a map command.");
        Press(editor, "Apply");
        Press(_overlay!, "Resume");
        ReadSpeedKeys();
        Check(Sim.Save() == before && _groupKeys[0] == Key.Key2 && GroupHint(1).Contains("Alt+é") &&
            _hud!.Root.FindChildren("*", "Button", true, false).OfType<Button>().Any(b => b.TooltipText == GroupHint(1)),
            "Saved group and HUD tooltip disagree.");
        Tap(Key.Key2, (Key)'é');
        Check(Speed == 2, "Classic speed did not reach the viewport.");
        Tap(Key.Key2, (Key)'é', ctrl: true, alt: true);
        Check(Sim.Save() == before && Workers.Count == 0, "AltGr changed the selection or a saved group.");
        Tap(Key.Key1, (Key)'&', alt: true);
        Check(Speed == 2 && Workers.Count == 2 && Sim.Save() == before, "Live Alt recall disagrees with the preview.");
        ClearSelection();
        SetSpeed(0);
        ShowSpeedKeys();
        Mode(1);
        Press(_overlay!, "Apply");
        Press(_overlay!, "Resume");
        _showPositions = false;
        ReadSpeedKeys();
        Check(_showPositions && GroupHint(1).Contains("Alt+2") && _groupKeys[0] == Key.Key2, "Position display was lost on reload.");
        // Backward compatibility with the original three-field speed file.
        LocalJson.Write(ProjectSettings.GlobalizePath(_shortcutFile),
            System.Text.Json.JsonSerializer.Serialize(new { Legacy = true, Slower = Key.KpSubtract, Faster = Key.KpAdd },
                Core.Balance.Json));
        ReadSpeedKeys();
        Check(!_showPositions && _legacySpeedKeys && _slowerKey == Key.KpSubtract && _fasterKey == Key.KpAdd &&
            _groupKeys.SequenceEqual(NumberKeys), "Old settings did not default to automatic labels.");
        Tap(Key.KpAdd);
        Check(Speed == 1, "Keypad plus did not step time forward.");
        Tap(Key.KpSubtract);
        Check(Speed == 0, "Keypad minus did not pause time.");
        ShowSpeedKeys();
        Press(_overlay!, "Restore defaults");
        Press(_overlay!, "Apply");
        Press(_overlay!, "Resume");
        SetKeyboardLabels(original);
        Check(!_showPositions && !_legacySpeedKeys && _groupKeys.SequenceEqual(NumberKeys) && Sim.Save() == before,
            "Restore did not return to system hints or changed the campaign.");
        GD.Print($"Verified {original.Name}, simulated AZERTY and QWERTZ, viewport navigation, draft, swap, modifier previews, live recall, speed and saved positions.");
    }
}
