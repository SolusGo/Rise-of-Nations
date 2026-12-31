using Godot;

namespace Sovereign.View;

public sealed partial class Game
{
    private const string WaitingForUpdate = "Order queued until the current update finishes";
    private bool _clockFeedback, _holdAim, _inputFrame, _gaveInputFrame, _discreteInput, _gaveMotionFrame;

    // Compile these dispatch paths during the first campaign load. Preparing
    // delegates has no input side effects and does not run any game actions.
    private static bool _preparedDispatch;
    private void PrepareDispatch()
    {
        if (_preparedDispatch) return;
        static void Prepare(Delegate handler) => System.Runtime.CompilerServices.RuntimeHelpers.PrepareDelegate(handler);
        Prepare((Action<InputEvent>)_Input);
        Prepare((Action<InputEvent>)_UnhandledInput);
        Prepare((Action<InputEvent>)HoldInput);
        Prepare((Func<InputEvent, bool>)TryClockInput);
        Prepare((Func<InputEvent, bool>)TryCameraInput);
        Prepare((Action)DeliverHeldInput);
        Prepare((Action<InputEventMouseButton>)MouseButtonInput);
        _preparedDispatch = true;
    }

    // A coalesced hover may still be waiting for GUI dispatch. It must not
    // turn into a pan when a middle-button press overtakes it.
    private bool OnlyMotionPending => _heldInput.Count == 0 ||
        _heldInput.Count == 1 && _heldInput[0] is InputEventMouseMotion;

    private bool FreePointer => !_dragSelection && _rightStart == null && _battleStart == null &&
        _waypointDrag == null && !DraggingCourse && _housingStart == null && _lastRoad == null;

    // Pause is a clock operation. No world queries or HUD refresh until the
    // current job commits. Yield to the normal event path for GUI focus,
    // chorded shortcuts, field numbers (including 0) and earlier commands.
    private bool TryClockInput(InputEvent input)
    {
        if (input is not InputEventKey { Pressed: true, Echo: false } key ||
            key.CtrlPressed || key.AltPressed || key.MetaPressed || key.ShiftPressed ||
            _shortcutCapture != null || _pendingMarch != null || WorldInputBlocked ||
            GetViewport().GuiGetFocusOwner() != null || !OnlyMotionPending) return false;
        var code = key.PhysicalKeycode;
        var action = BoundAction(code);
        if (action is not (WorldAction.Pause or WorldAction.Stop)) return false;
        bool fieldKey = _battle && code is >= Key.Key0 and <= Key.Key9 or >= Key.F1 and <= Key.F11;
        if (code == FieldPrefs.Toggle || fieldKey || _groupKeys.Contains(code) ||
            _legacySpeedKeys && ClassicSpeed(code) != 0) return false;
        ChangeClock(action == WorldAction.Pause && Speed == 0 ? _resumeSpeed : 0);
        _clockFeedback = true;
        if (_orderReceipt != null)
        {
            _orderReceipt.Text = Speed == 0 ? "Paused · finishing current update" : "Resuming after current update";
            _orderReceipt.Visible = true;
        }
        return true;
    }

    // _Input can consume motion before Godot updates GUI hover. While the
    // world is busy, conservatively give panels the normal queued dispatch
    // path. Transparent layout containers can still hold a scrolling child.
    private static bool OverPanel(Control root, Vector2 cursor)
    {
        if (!root.Visible) return false;
        bool inside = root.GetGlobalRect().HasPoint(cursor);
        if (inside && root.MouseFilter != Control.MouseFilterEnum.Ignore) return true;
        if (!inside && root.ClipContents) return false;
        int count = root.GetChildCount();
        for (int i = 0; i < count; i++)
            if (root.GetChild(i) is Control child && OverPanel(child, cursor)) return true;
        return false;
    }

    private bool TryCameraInput(InputEvent input)
    {
        if (!OnlyMotionPending || WorldInputBlocked || !FreePointer) return false;
        if (input is InputEventMouseMotion pan && _dragCamera)
        {
            Camera.Drag(pan.Relative);
            return true;
        }
        if (input is not InputEventMouseButton button ||
            button.ButtonIndex is not (MouseButton.Middle or MouseButton.WheelUp or MouseButton.WheelDown) ||
            button.CtrlPressed || button.ShiftPressed || button.AltPressed || button.MetaPressed ||
            !_dragCamera && (DragBlocked(button.Position) || _hud != null && OverPanel(_hud.Root, button.Position))) return false;
        if (button.ButtonIndex == MouseButton.Middle)
        {
            _dragCamera = button.Pressed;
            if (_dragCamera)
            {
                _heldInput.Clear();
                EndTracking();
            }
        }
        else if (button.Pressed) Camera.Zoom(button.ButtonIndex == MouseButton.WheelUp ? button.Factor : -button.Factor);
        return true;
    }

    // Show a provisional rectangle only for an unambiguous terrain drag.
    // With a prior selection, a left press could be editing a waypoint.
    // Never pick a unit or change the selection on a partial tick.
    private Vector2? _pendingBoxStart;
    private bool CanPreviewBox(Vector2 at) =>
        OnlyMotionPending && FreePointer && !_dragCamera && !_battle && !DrawingHousing &&
        Placement == null && _coastalLanding == 0 && !_choosingFieldTarget && !AttackArmed &&
        !PatrolArmed && _armed == null && !_rallyArmed && _insertStop == null &&
        _selectedVessel == 0 && CountSelected == 0 && _pendingMarch == null &&
        !Spectating && !DragBlocked(at) && (_hud == null || !OverPanel(_hud.Root, at));

    private void ClearBoxPreview()
    {
        if (_pendingBoxStart == null) return;
        _pendingBoxStart = null;
        _marquee.Visible = false;
    }

    private void ShowSelectionBox(Vector2 cursor, Vector2? origin = null)
    {
        Vector2 start = origin ?? _mouseStart;
        var area = new Rect2(start, cursor - start).Abs();
        _marquee.Position = area.Position;
        _marquee.Size = area.Size;
        _marquee.Visible = true;
    }

    private void HoldInput(InputEvent input)
    {
        if (TryClockInput(input) || TryCameraInput(input)) return;
        if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true, DoubleClick: false } press &&
            CanPreviewBox(press.Position))
            _pendingBoxStart = press.Position;
        else if (input is InputEventMouseButton or InputEventKey { Pressed: true, Echo: false })
            ClearBoxPreview();
        if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left or MouseButton.Right })
            _holdAim = true;
        if (input is InputEventKey { Pressed: true, Echo: false } or InputEventMouseButton { Pressed: true } &&
            _orderReceipt != null)
            _orderReceipt.Visible = true;
        if (input is InputEventMouseMotion motion)
        {
            // Screen geometry is safe immediately. PreviewBox still queries
            // citizens and therefore runs only on the committed state.
            if (_pendingBoxStart is Vector2 start && !WorldInputBlocked)
            {
                if (start.DistanceTo(motion.Position) > _options.Threshold) ShowSelectionBox(motion.Position, start);
                else _marquee.Visible = false;
            }
            else if (_dragSelection && OnlyMotionPending && !WorldInputBlocked &&
                _mouseStart.DistanceTo(motion.Position) > _options.Threshold)
                ShowSelectionBox(motion.Position);
            if (_heldInput.LastOrDefault() is InputEventMouseMotion previous)
            {
                motion.Relative += previous.Relative;
                _heldInput[^1] = motion;
                return;
            }
        }
        _heldInput.Add(input);
    }

    private void UpdateViewCamera(float dt)
    {
        // A queued click belongs to the view the player saw when pressing.
        // In particular, stop any easing toward an earlier camera target.
        if (_holdAim) return;
        var (pan, rotation) = CameraInput();
        if (!Sim.TickInProgress && _fieldWork == null) UpdateCameraTracking(pan);
        else if (pan != Vector2.Zero || _dragCamera) EndTracking();
        Camera.Animate(dt, pan, rotation);
    }

    // Give a delivered event one presentation before starting another tick.
    // A hover can defer one tick by a frame. If the player clicks or
    // presses a key in the very next frame, do not let the earlier hover
    // consume the command's opportunity to draw. A third frame always
    // makes progress, even with alternating clicks and moves.
    private bool PresentInputFirst()
    {
        bool due = Speed < 0 || _accumulator >= Sim.Step;
        bool canPresent = !_gaveInputFrame || (_gaveMotionFrame && _discreteInput);
        bool defer = _inputFrame && canPresent && due && Speed != 0 &&
            (_discreteInput || Speed > 0 && _accumulator < 1.5 * Sim.Step) && !Sim.TickInProgress && _fieldWork == null;
        _gaveMotionFrame = defer && !_discreteInput;
        _gaveInputFrame = defer;
        _inputFrame = _discreteInput = false;
        return defer;
    }
}
