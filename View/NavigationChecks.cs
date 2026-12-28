using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    // Called on a disposable opening map before the rendered command tests.
    // Stand-ins use the IDs of two founders only for this synchronous test.
    private void NavigationChecks()
    {
        static void Require(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException("Navigation check · " + message);
        }
        var state = Sim.State;
        var owner = state.Nations[0];
        var oldChart = owner.Chart;
        var oldGroups = owner.ControlGroups;
        var oldOptions = _options;
        var initial = Camera.CaptureView("Start", true);
        var founders = state.Citizens.Values.Where(c => Sim.CanOrder(c, 0)).Take(2).ToArray();
        Require(founders.Length == 2, "Need two free founders");
        var company = new Company { Id = state.NextCompanyId, Name = "Navigation check", Nation = 0, Rally = owner.Capital,
            Members = founders.Select(c => c.Id).ToArray(), Commander = founders[0].Id };
        long sequence = state.TacticalSequence;
        var at = founders[0].Position;
        var positions = Enumerable.Range(0, 24).Select(i => at + Point.Polar(i * MathF.PI / 12, 9))
            .Where(p => Sim.Terrain.Walkable(p) && !Sim.BlocksMovement(0, p) && Sim.TravelRoute(at, p, 0).Count > 0)
            .Take(2).ToArray();
        Require(positions.Length == 2, "No walkable test positions");
        try
        {
            _options = new CommandOptions { WarnFood = false };
            _navigation.Smooth = false;
            ShowCommandKeys();
            var editor = _overlay!;
            var search = (LineEdit)editor.FindChild("CommandSearch", true, false);
            var hint = (Label)editor.FindChild("CommandKeyHint", true, false);
            void Search(string value)
            {
                search.Text = value;
                search.EmitSignal(LineEdit.SignalName.TextChanged, value);
            }
            Search("filter the original selection to military");
            Button Military() => (Button)editor.FindChild("CommandKeyMilitary", true, false);
            Military().EmitSignal(BaseButton.SignalName.Pressed);
            using var collision = new InputEventKey { PhysicalKeycode = Key.Tab, ShiftPressed = true, Pressed = true };
            _Input(collision);
            Require(_shortcutCapture != null && hint.Text.StartsWith("Conflict"), "Duplicate shortcut accepted");
            using var chord = new InputEventKey { PhysicalKeycode = Key.L, ShiftPressed = true, CtrlPressed = true, Pressed = true };
            _Input(chord);
            Require(_shortcutCapture == null && Military().Text == $"Ctrl+Shift+{KeyName(Key.L)}" &&
                StrokeFor("Military") == Bindings["Military"], "Binding modified outside draft");
            Press(editor, "Reset");
            Require(Military().Text == KeyLabel("Military"), "Reset did not restore binding");
            Search("left-drag military");
            var gesture = (OptionButton)editor.FindChild("GestureMilitary", true, false);
            gesture.EmitSignal(OptionButton.SignalName.ItemSelected, 0L);
            Require(hint.Text.StartsWith("Conflict"), "Two left-drag actions accepted the same modifier");
            CloseOverlay();
            GD.Print("PASS command search, duplicate keyboard / mouse conflicts, modifier capture, isolated draft and reset");
            owner.Chart = null;
            owner.ControlGroups = [];
            state.Companies.Add(company.Id, company);
            foreach (var c in founders) state.Citizens[c.Id] = new Citizen
            {
                Id = c.Id, Name = c.Name, Age = 24, Nation = 0, Position = c.Position,
                Unit = UnitKind.Infantry, Company = company.Id, Activity = Activity.Guarding, Rations = 2
            };
            var leader = state.Citizens[company.Commander];
            RefreshNavigation();
            Navigate("SaveView9");
            Require(ViewAt(9)?.Position == initial.Position, "View not captured");
            Navigate("RenameView");
            ((LineEdit)_overlay!.FindChild("ViewName", true, false)).Text = "South pass";
            Press(_overlay!, "Rename");
            Require(ViewAt(9)?.Name == "South pass", "View rename failed");
            CloseOverlay();
            Camera.Focus(positions[0], true);
            Camera.Zoom(1);
            Camera.Animate(1, Vector2.Zero, .3f);
            Navigate("View9");
            Require(Camera.CaptureView("Start", true) == initial, "Position, zoom or bearing not restored");
            Navigate("ClearView");
            Require(!ViewAt(9).HasValue, "Cannot clear bookmark");
            Sim.SetGroupSource(0, 9, GroupSource.Company, company.Id);
            ShowGroupManager(9);
            CloseOverlay();
            _lastGroup = 0;
            RecallGroup(9);
            RecallGroup(9);
            Require(Soldiers.SetEquals(company.Members) && Camera.FocusPoint.DistanceTo(SelectionCentre()) < .01f,
                "Double recall failed");
            CompanyDesk();
            Press(_overlay!, "Hold");
            Require(company.Members.All(id => state.Citizens[id].Tactics?.Action == Tactic.Hold), "Hold did not reach all members");
            Navigate("FollowView");
            Require(_followCompany == company.Id && Camera.FocusTarget == leader.Position, "Company not followed");
            var start = System.Diagnostics.Stopwatch.GetTimestamp();
            for (int i = 0; i < 100; i++) UpdateCameraTracking(Vector2.Zero);
            GD.Print($"Company camera follow · {System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMicroseconds / 100:0.##} µs/update, " +
                $"{state.Citizens.Count} citizens, 100 paused camera updates");
            UpdateCameraTracking(Vector2.Right);
            Require(!_tracking, "Pan did not stop follow");
            ChooseUnits([leader.Id]);
            Navigate("FollowView");
            Require(_followCitizen == leader.Id, "Individual follow failed");
            Camera.Drag(Vector2.Up);
            Require(!_tracking, "Drag did not stop follow");
            MapAlert(positions[1], "Test alert");
            Navigate("LastAlert");
            Require(Camera.FocusTarget == positions[1], "Cannot locate the latest alert");
            var map = _chartMap;
            if (map.Size.X < 1 || map.Size.Y < 1) map.Size = new(212, 212);
            void Click(Point point, bool queue = false)
            {
                using var input = new InputEventMouseButton { ButtonIndex = MouseButton.Right, Pressed = true,
                    Position = map.Pixel(point), ShiftPressed = queue };
                map._GuiInput(input);
            }
            Click(positions[0]);
            Require(leader.Moving && leader.Destination.DistanceTo(positions[0]) < .2f, "Minimap order missed");
            Click(positions[1], true);
            Require(leader.Orders.Count == 1 && leader.Orders[0].Destination.DistanceTo(positions[1]) < .2f,
                "Minimap queue missed");
            AttackArmed = true;
            Click(positions[1]);
            Require(leader.Order == Order.AttackMove && leader.Orders.Count == 0, "Armed minimap attack-move missed");
            Require(state.Citizens[founders[1].Id].Tactics?.Action == Tactic.Hold, "Individual order moved a second soldier");
            GD.Print("PASS camera bookmark, group recall, company desk, camera tracking, interruption, alerts, minimap move / queue / attack-move");
        }
        finally
        {
            EndTracking();
            CloseOverlay();
            state.Companies.Remove(company.Id);
            foreach (var c in founders) state.Citizens[c.Id] = c;
            state.TacticalSequence = sequence;
            owner.Chart = oldChart;
            owner.ControlGroups = oldGroups;
            Camera.InstantNavigation = true;
            Camera.RecallView(initial);
            _options = oldOptions;
            _lastGroup = _followCompany = 0;
            _viewSlot = 1;
            _memory = new SelectionMemory(Sim);
            ClearSelection();
            _history.Clear();
            _signals.Clear();
            _pulseAt = -100;
            _chartMap.ClearTestSignals();
            _hud?.Refresh(true);
        }
    }
}
