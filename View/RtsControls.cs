using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private const string SpeedSettingsFile = "user://speed-keys.json";
    private Key _slowerKey = Key.Minus, _fasterKey = Key.Equal;
    private bool _legacySpeedKeys;
    private int _lastGroup, _lastIdleWorker;
    private ulong _lastGroupTap;
    private sealed record SpeedSettings(bool Legacy, Key Slower, Key Faster);

    private void ReadSpeedKeys()
    {
        string path = ProjectSettings.GlobalizePath(SpeedSettingsFile);
        if (!File.Exists(path)) return;
        try
        {
            var keys = System.Text.Json.JsonSerializer.Deserialize<SpeedSettings>(File.ReadAllText(path), Balance.Json);
            if (keys is null) return;
            _legacySpeedKeys = keys.Legacy;
            _slowerKey = keys.Slower;
            _fasterKey = keys.Faster;
        }
        catch (Exception error) when (error is IOException or System.Text.Json.JsonException)
        {
            GD.PushWarning($"Speed key preferences could not be read. {error.Message}");
        }
    }

    private bool HandleRtsShortcut(InputEventKey input)
    {
        Key key = input.PhysicalKeycode;
        if (key is >= Key.Key1 and <= Key.Key9)
        {
            int group = 1 + (int)(key - Key.Key1);
            if (input.CtrlPressed || input.ShiftPressed)
            {
                if (Sim.AssignGroup(0, group, Workers.Concat(Soldiers), input.ShiftPressed && !input.CtrlPressed))
                    _hud?.Log($"Group {group} holds {Sim.GroupMembers(0, group).Count} units.");
                _hud?.Refresh();
            }
            else if (_legacySpeedKeys && group <= 4)
                SetSpeed(group >= 3 ? 4 : group);
            else
                RecallGroup(group);
            return true;
        }
        if (input.CtrlPressed || input.AltPressed || input.MetaPressed)
            return false;
        if (key == _slowerKey || key == _fasterKey)
        {
            int[] steps = [0, 1, 2, 4];
            int current = Array.IndexOf(steps, Speed);
            SetSpeed(steps[Math.Clamp(current + (key == _fasterKey ? 1 : -1), 0, steps.Length - 1)]);
            return true;
        }
        if (key == Key.I)
        {
            CycleIdleWorker();
            return true;
        }
        return false;
    }

    internal void RecallGroup(int number)
    {
        var units = Sim.GroupMembers(0, number);
        if (units.Count == 0) return;
        ClearSelection();
        Placement = null;
        DrawingHousing = false;
        _housingStart = null;
        foreach (int id in units)
        {
            if (Sim.State.Citizens[id].Unit is not null) Soldiers.Add(id);
            else Workers.Add(id);
        }
        ulong now = Godot.Time.GetTicksMsec();
        if (_lastGroup == number && now - _lastGroupTap <= 400)
        {
            var people = units.Select(id => Sim.State.Citizens[id]).ToArray();
            Camera.Focus(new Point(people.Average(p => p.Position.X), people.Average(p => p.Position.Y)));
            _lastGroup = 0;
        }
        else
        {
            _lastGroup = number;
            _lastGroupTap = now;
        }
        _hud?.Refresh();
    }

    internal void CycleIdleWorker()
    {
        var idle = Sim.IdleWorkers(0).ToArray();
        if (idle.Length == 0) return;
        var next = idle.FirstOrDefault(p => p.Id > _lastIdleWorker) ?? idle[0];
        _lastIdleWorker = next.Id;
        ClearSelection();
        Workers.Add(next.Id);
        Person = next.Id;
        Camera.Focus(next.Position);
        _hud?.Refresh();
    }

    private void ShowSpeedKeys()
    {
        CloseOverlay();
        _overlay = Ui.Layer(_canvas);
        AddScrim(_overlay, new Color("#0b131bcc"));
        var card = Ui.Card(_overlay, .5f, .5f, .5f, .5f, -228, -160, 228, 160);
        var body = Ui.Column(card, 8);
        Ui.Text(body, "Simulation speed keys", 23, Ui.Gold, true);
        Ui.Text(body, "Space pauses or resumes in both layouts.", 14, Ui.Muted);
        var layout = new OptionButton();
        layout.AddItem("Control groups on number keys");
        layout.AddItem("Classic speeds on 1–4");
        layout.Select(_legacySpeedKeys ? 1 : 0);
        body.AddChild(layout);
        var slower = SpeedKeyOptions(body, "Slower", _slowerKey);
        var faster = SpeedKeyOptions(body, "Faster", _fasterKey);
        var status = Ui.Text(body, "", 13, Ui.Muted);
        Ui.Button(body, "Apply", () =>
        {
            Key slow = (Key)slower.GetSelectedId();
            Key fast = (Key)faster.GetSelectedId();
            if (slow == fast)
            {
                status.Text = "Choose a different key for each direction.";
                return;
            }
            var keys = new SpeedSettings(layout.Selected == 1, slow, fast);
            try
            {
                LocalJson.Write(ProjectSettings.GlobalizePath(SpeedSettingsFile),
                    System.Text.Json.JsonSerializer.Serialize(keys, Balance.Json));
                _legacySpeedKeys = keys.Legacy;
                _slowerKey = slow;
                _fasterKey = fast;
                ShowPause();
            }
            catch (IOException error)
            {
                status.Text = error.Message;
            }
        }, primary: true);
        Ui.Button(body, "Back", () => ShowPause());
    }

    private static OptionButton SpeedKeyOptions(Node parent, string label, Key selected)
    {
        var row = Ui.Row(parent, 8);
        Ui.Text(row, label, 14);
        Ui.Space(row);
        var options = new OptionButton();
        row.AddChild(options);
        Key[] available = [Key.Minus, Key.Equal, Key.Bracketleft, Key.Bracketright, Key.Pageup, Key.Pagedown];
        foreach (var key in available)
        {
            options.AddItem(OS.GetKeycodeString(key), (int)key);
            if (key == selected) options.Select(options.ItemCount - 1);
        }
        return options;
    }
}
