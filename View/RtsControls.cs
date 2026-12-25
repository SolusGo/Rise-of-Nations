using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private const string SpeedSettingsFile = "user://speed-keys.json";
    private Key _slowerKey = Key.Minus, _fasterKey = Key.Equal, _railwaysKey = Key.C;
    private bool _legacySpeedKeys;
    private int _lastGroup, _lastIdleWorker;
    private ulong _lastGroupTap;
    private sealed record SpeedSettings(bool Legacy, Key Slower, Key Faster, Key Railways = Key.C,
        Key Housing = Key.F2, Key Overview = Key.F3, Key Orders = Key.F4);
    private readonly Dictionary<WorldAction, Key> _panelBindings = new()
    {
        [WorldAction.Housing] = Key.F2, [WorldAction.Overview] = Key.F3, [WorldAction.Orders] = Key.F4
    };
    internal string HousingShortcut => OS.GetKeycodeString(_panelBindings[WorldAction.Housing]);
    internal string OverviewShortcut => OS.GetKeycodeString(_panelBindings[WorldAction.Overview]);
    internal string OrdersShortcut => OS.GetKeycodeString(_panelBindings[WorldAction.Orders]);

    private void ApplyPanelBindings(SpeedSettings keys)
    {
        _panelBindings[WorldAction.Housing] = keys.Housing;
        _panelBindings[WorldAction.Overview] = keys.Overview;
        _panelBindings[WorldAction.Orders] = keys.Orders;
    }

    private enum WorldAction
    {
        PanLeft, PanRight, PanUp, PanDown, TurnLeft, TurnRight, Back, Pause, Stop, Political, Nations, Towns,
        Companies, Railways, Fleet, Industry, Victory, Chronicle, Research, Council, Freight, Attack,
        Explore, Patrol, Formation, Hold, Release, Capital, Save, Idle, Slower, Faster, Housing, Overview, Orders
    }

    private static readonly Dictionary<WorldAction, Key> FixedBindings = new()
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
    private readonly HashSet<Key> _suppressedCameraKeys = [];
    private bool EditingText => GetViewport().GuiGetFocusOwner() is LineEdit or TextEdit;
    private bool WorldInputBlocked => !_playing || _overlay is not null || EditingText;
    internal string RailwaysShortcut => OS.GetKeycodeString(_railwaysKey);

    private WorldAction? BoundAction(Key key)
    {
        if (key == _railwaysKey) return WorldAction.Railways;
        if (key == _slowerKey) return WorldAction.Slower;
        if (key == _fasterKey) return WorldAction.Faster;
        foreach (var (action, binding) in _panelBindings)
            if (binding == key) return action;
        foreach (var (action, binding) in FixedBindings)
            if (binding == key) return action;
        return null;
    }

    private static bool ValidBindings(SpeedSettings keys) =>
        SpeedChoices.Contains(keys.Slower) && SpeedChoices.Contains(keys.Faster) && RailChoices.Contains(keys.Railways) &&
        PanelChoices.Contains(keys.Housing) && PanelChoices.Contains(keys.Overview) && PanelChoices.Contains(keys.Orders) &&
        new[] { keys.Slower, keys.Faster, keys.Railways, keys.Housing, keys.Overview, keys.Orders }.Distinct().Count() == 6 &&
        !FixedBindings.Values.Any(binding => binding == keys.Slower || binding == keys.Faster || binding == keys.Railways);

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
        foreach (var (action, key) in FixedBindings)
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
            Key key = FixedBindings[action];
            return !_suppressedCameraKeys.Contains(key) && Input.IsPhysicalKeyPressed(key) ? 1 : 0;
        }
    }

    private void ReadSpeedKeys()
    {
        string path = ProjectSettings.GlobalizePath(SpeedSettingsFile);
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

    private bool HandleRtsShortcut(InputEventKey input)
    {
        Key key = input.PhysicalKeycode;
        if (key is >= Key.Key1 and <= Key.Key9)
        {
            int group = 1 + (int)(key - Key.Key1);
            if (input.AltPressed || input.MetaPressed) return false;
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
        var body = Ui.Column(card, 8);
        Ui.Text(body, "Keyboard shortcuts", 23, Ui.Gold, true);
        Ui.Text(body, "Space pauses or resumes in both layouts.", 14, Ui.Muted);
        var layout = new OptionButton();
        layout.AddItem("Control groups on number keys");
        layout.AddItem("Classic speeds on 1–4");
        layout.Select(_legacySpeedKeys ? 1 : 0);
        body.AddChild(layout);
        var slower = KeyOptions(body, "Slower", _slowerKey, SpeedChoices);
        var faster = KeyOptions(body, "Faster", _fasterKey, SpeedChoices);
        var railways = KeyOptions(body, "Railways", _railwaysKey, RailChoices);
        railways.Name = "RailwaysKey";
        var housing = KeyOptions(body, "Housing", _panelBindings[WorldAction.Housing], PanelChoices);
        var overview = KeyOptions(body, "Overview", _panelBindings[WorldAction.Overview], PanelChoices);
        var orders = KeyOptions(body, "Orders", _panelBindings[WorldAction.Orders], PanelChoices);
        var status = Ui.Text(body, "", 13, Ui.Muted);
        Ui.Button(body, "Apply", () =>
        {
            Key slow = (Key)slower.GetSelectedId();
            Key fast = (Key)faster.GetSelectedId();
            var keys = new SpeedSettings(layout.Selected == 1, slow, fast, (Key)railways.GetSelectedId(),
                (Key)housing.GetSelectedId(), (Key)overview.GetSelectedId(), (Key)orders.GetSelectedId());
            if (!ValidBindings(keys))
            {
                status.Text = "Each shortcut needs a different key.";
                return;
            }
            try
            {
                if (!OS.GetCmdlineUserArgs().Contains("--smoke"))
                    LocalJson.Write(ProjectSettings.GlobalizePath(SpeedSettingsFile),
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
        Ui.Button(body, "Back", () => ShowPause());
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
            options.AddItem(OS.GetKeycodeString(key), (int)key);
            if (key == selected) options.Select(options.ItemCount - 1);
        }
        return options;
    }
}
