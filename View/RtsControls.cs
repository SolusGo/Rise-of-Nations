using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private const string SpeedSettingsFile = "user://speed-keys.json";
    private string _shortcutFile = SpeedSettingsFile;
    private Key _slowerKey = Key.Minus, _fasterKey = Key.Equal, _railwaysKey = Key.C;
    private bool _legacySpeedKeys;
    private int _lastGroup, _lastIdleWorker;
    private ulong _lastGroupTap;
    private sealed record SpeedSettings(bool Legacy, Key Slower, Key Faster, Key Railways = Key.C,
        Key Housing = Key.F2, Key Overview = Key.F3, Key Orders = Key.F4,
        Dictionary<WorldAction, Key>? Commands = null, Key[]? Groups = null);
    private static readonly Key[] NumberKeys = [Key.Key1, Key.Key2, Key.Key3, Key.Key4, Key.Key5, Key.Key6, Key.Key7, Key.Key8, Key.Key9];
    private Key[] _groupKeys = [.. NumberKeys];
    private readonly Dictionary<WorldAction, Key> _panelBindings = new()
    {
        [WorldAction.Housing] = Key.F2, [WorldAction.Overview] = Key.F3, [WorldAction.Orders] = Key.F4
    };
    // The saved IDs and input polling use physical keys. Only the label
    // changes with the keyboard. Special keys keep their platform names.
    internal static string KeyName(Key physical)
    {
        var label = DisplayServer.GetName() == "headless" || (long)physical > 126
            ? physical : DisplayServer.KeyboardGetLabelFromPhysical(physical);
        return PrintedKey(physical, label);
    }

    private static string PrintedKey(Key physical, Key label)
    {
        long value = (long)label;
        if (value is > 32 and <= 0x10ffff && System.Text.Rune.TryCreate((int)value, out var rune) &&
            !System.Text.Rune.IsControl(rune) && !System.Text.Rune.IsWhiteSpace(rune))
            return rune.ToString();
        return OS.GetKeycodeString(physical);
    }

    internal string HousingShortcut => KeyName(_panelBindings[WorldAction.Housing]);
    internal string OverviewShortcut => KeyName(_panelBindings[WorldAction.Overview]);
    internal string OrdersShortcut => KeyName(_panelBindings[WorldAction.Orders]);

    private void ApplyPanelBindings(SpeedSettings keys)
    {
        _groupKeys = [.. keys.Groups ?? NumberKeys];
        _lastGroup = 0;
        _panelBindings[WorldAction.Housing] = keys.Housing;
        _panelBindings[WorldAction.Overview] = keys.Overview;
        _panelBindings[WorldAction.Orders] = keys.Orders;
        foreach (var (action, key) in Defaults)
            _commands[action] = keys.Commands?.GetValueOrDefault(action, key) ?? key;
        _hud?.RefreshShortcuts();
        _hud?.Refresh();
    }

    internal enum WorldAction
    {
        PanLeft, PanRight, PanUp, PanDown, TurnLeft, TurnRight, Back, Pause, Stop, Political, Nations, Towns,
        Companies, Railways, Fleet, Industry, Victory, Chronicle, Research, Council, Freight, Attack,
        Explore, Patrol, Formation, Hold, Release, Capital, Save, Idle, Slower, Faster, Housing, Overview, Orders
    }

    private static readonly Dictionary<WorldAction, Key> Defaults = new()
    {
        [WorldAction.PanLeft] = Key.A, [WorldAction.PanRight] = Key.D, [WorldAction.PanUp] = Key.W, [WorldAction.PanDown] = Key.S,
        [WorldAction.TurnLeft] = Key.Q, [WorldAction.TurnRight] = Key.E, [WorldAction.Back] = Key.Escape,
        [WorldAction.Pause] = Key.Space, [WorldAction.Stop] = Key.Key0, [WorldAction.Political] = Key.M,
        [WorldAction.Nations] = Key.N, [WorldAction.Towns] = Key.J, [WorldAction.Companies] = Key.K,
        [WorldAction.Fleet] = Key.G, [WorldAction.Industry] = Key.O, [WorldAction.Victory] = Key.Z,
        [WorldAction.Chronicle] = Key.Y, [WorldAction.Research] = Key.R, [WorldAction.Council] = Key.V,
        [WorldAction.Freight] = Key.L, [WorldAction.Attack] = Key.T, [WorldAction.Explore] = Key.U,
        [WorldAction.Patrol] = Key.P, [WorldAction.Formation] = Key.F, [WorldAction.Hold] = Key.H,
        [WorldAction.Release] = Key.X, [WorldAction.Capital] = Key.B, [WorldAction.Save] = Key.F5, [WorldAction.Idle] = Key.I
    };
    private static readonly Key[] SpeedChoices = [Key.Minus, Key.Equal, Key.Bracketleft, Key.Bracketright, Key.Pageup, Key.Pagedown];
    private static readonly Key[] RailChoices = [Key.C, Key.F6, Key.F7, Key.F8, ..SpeedChoices];
    private static readonly Key[] PanelChoices = [Key.F2, Key.F3, Key.F4, Key.F6, Key.F7, Key.F8, Key.F9, Key.F10, ..SpeedChoices];
    private static readonly Key[] CommandChoices = Defaults.Values.Where(key => key != Key.Escape)
        .Concat(PanelChoices).Concat([Key.C, Key.F1, Key.F11, Key.F12, Key.Up, Key.Down, Key.Left, Key.Right])
        .Distinct().OrderBy(key => key).ToArray();
    private static readonly Key[] GroupChoices = [.. NumberKeys, .. CommandChoices];
    private readonly Dictionary<WorldAction, Key> _commands = new(Defaults);
    internal string Shortcut(WorldAction action) => KeyName(_commands[action]);
    private readonly HashSet<Key> _suppressedCameraKeys = [];
    private bool EditingText => GetViewport().GuiGetFocusOwner() is LineEdit or TextEdit;
    private bool WorldInputBlocked => !_playing || _overlay is not null || EditingText;
    internal string RailwaysShortcut => KeyName(_railwaysKey);

    private WorldAction? BoundAction(Key key)
    {
        if (key == _railwaysKey) return WorldAction.Railways;
        if (key == _slowerKey) return WorldAction.Slower;
        if (key == _fasterKey) return WorldAction.Faster;
        foreach (var (action, binding) in _panelBindings)
            if (binding == key) return action;
        foreach (var (action, binding) in _commands)
            if (binding == key) return action;
        return null;
    }

    private static bool ValidBindings(SpeedSettings keys)
    {
        if (!SpeedChoices.Contains(keys.Slower) || !SpeedChoices.Contains(keys.Faster) || !RailChoices.Contains(keys.Railways) ||
            !PanelChoices.Contains(keys.Housing) || !PanelChoices.Contains(keys.Overview) || !PanelChoices.Contains(keys.Orders) ||
            keys.Commands?.Keys.Any(action => !Defaults.ContainsKey(action) || action == WorldAction.Back) == true) return false;
        HashSet<Key> occupied = [keys.Slower, keys.Faster, keys.Railways, keys.Housing, keys.Overview, keys.Orders];
        if (occupied.Count != 6 || keys.Groups is { Length: not 9 }) return false;
        foreach (Key binding in keys.Groups ?? NumberKeys)
            if (!GroupChoices.Contains(binding) || !occupied.Add(binding)) return false;
        foreach (var (action, fallback) in Defaults)
        {
            if (action == WorldAction.Back) continue;
            var binding = keys.Commands?.GetValueOrDefault(action, fallback) ?? fallback;
            if (!CommandChoices.Contains(binding) || !occupied.Add(binding)) return false;
        }
        return true;
    }

    private void CancelWorldGestures()
    {
        _dragCamera = false;
        if (_dragSelection) StopMarquee();
        ResetInfrastructure();
        _housingStart = null;
        SuppressHeldCameraKeys();
    }

    private void SuppressHeldCameraKeys()
    {
        foreach (var (action, key) in _commands)
            if (action <= WorldAction.TurnRight && Input.IsPhysicalKeyPressed(key))
                _suppressedCameraKeys.Add(key);
    }

    private (Vector2 Pan, float Rotation) CameraInput()
    {
        _suppressedCameraKeys.RemoveWhere(key => !Input.IsPhysicalKeyPressed(key));
        if (WorldInputBlocked)
        {
            SuppressHeldCameraKeys();
            return default;
        }
        if (Input.IsPhysicalKeyPressed(Key.Ctrl) || Input.IsPhysicalKeyPressed(Key.Alt) || Input.IsPhysicalKeyPressed(Key.Meta))
            return default;
        return (new Vector2(Held(WorldAction.PanRight) - Held(WorldAction.PanLeft), Held(WorldAction.PanDown) - Held(WorldAction.PanUp)),
            Held(WorldAction.TurnRight) - Held(WorldAction.TurnLeft));

        int Held(WorldAction action)
        {
            Key key = _commands[action];
            return !_suppressedCameraKeys.Contains(key) && Input.IsPhysicalKeyPressed(key) ? 1 : 0;
        }
    }

    private void ReadSpeedKeys()
    {
        string path = ProjectSettings.GlobalizePath(_shortcutFile);
        if (!File.Exists(path)) return;
        try
        {
            var keys = System.Text.Json.JsonSerializer.Deserialize<SpeedSettings>(File.ReadAllText(path), Balance.Json);
            if (keys is null || !ValidBindings(keys)) return;
            _legacySpeedKeys = keys.Legacy;
            _slowerKey = keys.Slower;
            _fasterKey = keys.Faster;
            _railwaysKey = keys.Railways;
            ApplyPanelBindings(keys);
        }
        catch (Exception error) when (error is IOException or System.Text.Json.JsonException)
        {
            GD.PushWarning($"Speed key preferences could not be read. {error.Message}");
        }
    }

    private static int ClassicSpeed(Key key) => key switch
    {
        Key.Key1 => 1, Key.Key2 => 2, Key.Key3 or Key.Key4 => 4, _ => 0
    };

    internal string GroupHint(int number)
    {
        var binding = _groupKeys[number - 1];
        string key = KeyName(binding);
        string recall = _legacySpeedKeys && ClassicSpeed(binding) != 0 ? $"Alt+{key}" : key;
        return $"Recall group {number} with {recall}. Ctrl+{key} replaces it, Shift+{key} adds the selection. Recall twice to centre.";
    }

    internal string SpeedHint(int speed)
    {
        string keys = _legacySpeedKeys ? string.Join(" or ", NumberKeys.Where(k => ClassicSpeed(k) == speed).Select(KeyName)) : "";
        string direct = keys.Length == 0 ? "" : $" [{keys}]";
        return $"Set speed to {speed}×{direct}. Slower [{KeyName(_slowerKey)}] · Faster [{KeyName(_fasterKey)}]";
    }

    private bool HandleRtsShortcut(InputEventKey input)
    {
        Key key = input.PhysicalKeycode;
        if (input.MetaPressed || input.AltPressed && (input.CtrlPressed || input.ShiftPressed)) return false;
        int group = Array.IndexOf(_groupKeys, key) + 1;
        int preset = _legacySpeedKeys ? ClassicSpeed(key) : 0;
        if (group != 0 && (input.CtrlPressed || input.ShiftPressed))
        {
            if (Sim.AssignGroup(0, group, Workers.Concat(Soldiers), input.ShiftPressed && !input.CtrlPressed))
                _hud?.Log($"Group {group} holds {Sim.GroupMembers(0, group).Count} units.");
            _hud?.Refresh();
            return true;
        }
        if (input.CtrlPressed || input.AltPressed && preset == 0) return false;
        if (preset != 0 && !input.AltPressed && !input.ShiftPressed)
        {
            SetSpeed(preset);
            return true;
        }
        if (group != 0)
        {
            RecallGroup(group);
            return true;
        }
        if (input.AltPressed) return false;
        var action = BoundAction(key);
        if (action is WorldAction.Slower or WorldAction.Faster)
        {
            int[] steps = [0, 1, 2, 4];
            int current = Array.IndexOf(steps, Speed);
            SetSpeed(steps[Math.Clamp(current + (action == WorldAction.Faster ? 1 : -1), 0, steps.Length - 1)]);
            return true;
        }
        if (action == WorldAction.Idle)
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
            MilitaryVoice(MilitaryReply.Select);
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
        var card = Ui.Card(_overlay, .5f, .5f, .5f, .5f, -228, -250, 228, 250);
        var panel = Ui.Column(card, 8);
        Ui.Text(panel, "Keyboard shortcuts", 23, Ui.Gold, true);
        Ui.Text(panel, "Keys keep their positions. Labels follow your keyboard.", 14, Ui.Muted);
        var tabs = Ui.Row(panel, 5);
        var body = AdministrationRows(panel);
        var groups = AdministrationRows(panel);
        var controls = body.GetParent<ScrollContainer>();
        var bindings = groups.GetParent<ScrollContainer>();
        var controlTab = Ui.Button(tabs, "Commands and speed", () => { });
        var groupTab = Ui.Button(tabs, "Control groups", () => { });
        controlTab.ToggleMode = groupTab.ToggleMode = true;
        void Page(bool showGroups)
        {
            controlTab.ButtonPressed = controls.Visible = !showGroups;
            groupTab.ButtonPressed = bindings.Visible = showGroups;
        }
        controlTab.Pressed += () => Page(false);
        groupTab.Pressed += () => Page(true);
        Page(false);
        var layout = new OptionButton { Name = "NumberLayout" };
        layout.AddItem("Control groups first");
        string presetKeys = $"{KeyName(Key.Key1)}–{KeyName(Key.Key4)}";
        layout.AddItem($"Classic speeds on {presetKeys}");
        layout.Select(_legacySpeedKeys ? 1 : 0);
        body.AddChild(layout);
        NationText.Paragraph(groups, $"Ctrl replaces a group. Shift adds units. Tap twice to centre. In classic mode, hold Alt to recall groups on {presetKeys}.", 14, Ui.Muted);
        var columns = Ui.Row(groups, 18);
        var left = Ui.Column(columns, 6);
        var right = Ui.Column(columns, 6);
        left.SizeFlagsHorizontal = right.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        var groupPickers = new OptionButton[NumberKeys.Length];
        for (int i = 0; i < groupPickers.Length; i++)
        {
            groupPickers[i] = KeyOptions(i < 5 ? left : right, $"Group {i + 1}", _groupKeys[i], GroupChoices);
            groupPickers[i].Name = $"Group{i + 1}Key";
        }
        var slower = KeyOptions(body, "Slower", _slowerKey, SpeedChoices);
        var faster = KeyOptions(body, "Faster", _fasterKey, SpeedChoices);
        var railways = KeyOptions(body, "Railways", _railwaysKey, RailChoices);
        railways.Name = "RailwaysKey";
        var housing = KeyOptions(body, "Housing", _panelBindings[WorldAction.Housing], PanelChoices);
        var overview = KeyOptions(body, "Overview", _panelBindings[WorldAction.Overview], PanelChoices);
        var orders = KeyOptions(body, "Orders", _panelBindings[WorldAction.Orders], PanelChoices);
        var commands = new Dictionary<WorldAction, OptionButton>();
        foreach (var (action, key) in _commands)
        {
            if (action == WorldAction.Back) continue;
            string title = action switch
            {
                WorldAction.PanLeft => "Pan left", WorldAction.PanRight => "Pan right", WorldAction.PanUp => "Pan up",
                WorldAction.PanDown => "Pan down", WorldAction.TurnRight => "Rotate right", WorldAction.TurnLeft => "Rotate left",
                WorldAction.Stop => "Stop time", WorldAction.Idle => "Idle workers", WorldAction.Release => "Release workers",
                WorldAction.Save => "Quicksave", WorldAction.Attack => "Attack-move", _ => action.ToString()
            };
            commands[action] = KeyOptions(body, title, key, CommandChoices);
            commands[action].Name = action + "Key";
        }
        var status = Ui.Text(panel, "", 13, Ui.Muted);
        status.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        Ui.Button(panel, "Apply", () =>
        {
            Key slow = (Key)slower.GetSelectedId();
            Key fast = (Key)faster.GetSelectedId();
            var keys = new SpeedSettings(layout.Selected == 1, slow, fast, (Key)railways.GetSelectedId(),
                (Key)housing.GetSelectedId(), (Key)overview.GetSelectedId(), (Key)orders.GetSelectedId(),
                commands.ToDictionary(pair => pair.Key, pair => (Key)pair.Value.GetSelectedId()),
                groupPickers.Select(p => (Key)p.GetSelectedId()).ToArray());
            if (!ValidBindings(keys))
            {
                var duplicate = commands.Select(pair => (Key)pair.Value.GetSelectedId())
                    .Concat([slow, fast, keys.Railways, keys.Housing, keys.Overview, keys.Orders]).Concat(keys.Groups ?? NumberKeys)
                    .GroupBy(key => key).FirstOrDefault(group => group.Count() > 1);
                status.Text = duplicate is null ? "Invalid key." : $"{KeyName(duplicate.Key)} is assigned more than once.";
                return;
            }
            try
            {
                LocalJson.Write(ProjectSettings.GlobalizePath(_shortcutFile),
                    System.Text.Json.JsonSerializer.Serialize(keys, Balance.Json));
                _legacySpeedKeys = keys.Legacy;
                _slowerKey = slow;
                _fasterKey = fast;
                _railwaysKey = keys.Railways;
                ApplyPanelBindings(keys);
                ShowPause();
            }
            catch (Exception error) when (CampaignSaves.IsSaveError(error))
            {
                status.Text = error.Message;
            }
        }, primary: true);
        var footer = Ui.Row(panel, 8);
        Ui.Button(footer, "Restore defaults", () =>
        {
            layout.Select(0);
            for (int i = 0; i < groupPickers.Length; i++)
                groupPickers[i].Select(groupPickers[i].GetItemIndex((int)NumberKeys[i]));
            foreach (var (action, picker) in commands) picker.Select(picker.GetItemIndex((int)Defaults[action]));
            foreach (var (picker, key) in new[] { (slower, Key.Minus), (faster, Key.Equal), (railways, Key.C),
                (housing, Key.F2), (overview, Key.F3), (orders, Key.F4) })
                picker.Select(picker.GetItemIndex((int)key));
            status.Text = "Apply to save the default keys.";
        });
        Ui.Button(footer, "Back", () => ShowPause());
    }

    private static OptionButton KeyOptions(Node parent, string label, Key selected, Key[] available)
    {
        var row = Ui.Row(parent, 8);
        Ui.Text(row, label, 14);
        Ui.Space(row);
        var options = new OptionButton();
        row.AddChild(options);
        foreach (var key in available)
        {
            options.AddItem(KeyName(key), (int)key);
            if (key == selected) options.Select(options.ItemCount - 1);
        }
        return options;
    }
}
