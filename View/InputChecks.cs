using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void VerifyIndoorShifts()
    {
        static void Require(bool ok,string message)
        {
            if(!ok)throw new InvalidOperationException("Indoor work check · "+message);
        }
        Mount(Simulation.New(_rules,42,world:new(MapSize.Small,1,Ages:new())),true);
        Sim.CancelStudyPlan(0);
        ShowAges("stone-tools");
        var ui=_overlay!;
        var diagram=ui.FindChildren("*","Control",true,false).OfType<DiscoveryMap>().Single();
        var button=ui.FindChildren("*","Button",true,false).OfType<Button>()
            .Single(b=>b.Text=="Research all technology");
        diagram.SelectCard(AgeBook.Current.Technologies.First(t=>t.Age==2));
        Require(button.Disabled,"Locked age offered an order");
        diagram.SelectCard(AgeBook.Current.ById["stone-tools"]);
        Press(ui,"Research all technology");
        var programme=Sim.State.Nations[0].Research;
        Require(button.Disabled && programme.Queue.Count==8 && Sim.Studies(0).Plan.Count>0 &&
            programme.Queue.Concat(Sim.Studies(0).Plan).All(key=>AgeBook.Current.ById[key].Age==1),
            "Wrong age or duplicate order");
        Press(ui,"Cancel plan");
        Require(!button.Disabled,"Cancel failed to restore the age order");
        CloseOverlay();
        var hall=Sim.State.Buildings.Values.First(b=>b.Nation==0&&b.Kind==BuildingKind.TownHall);
        Require(Sim.AppointLearner(0,building:hall.Id)==null,"No hearth appointment");
        var person=Sim.State.Citizens[Sim.Studies(0).Lead];
        Camera.Focus(hall.Position,true);
        void Draw(float seconds,int speed=1)=>_view.Render(seconds,speed,false,Soldiers,Workers,0,hall.Id,null,null,true,null);
        Draw(.016f);
        Require(_view.CanPickPerson(person) && _view.Units.TryPosition(person.Id,out _),"Commuter missing");
        for(int i=0;i<360 && Sim.IndoorWorkplace(person)==null;i++)Sim.Advance();
        Require(Sim.IndoorWorkplace(person)==hall,"Worker never arrived");
        var before=Sim.Save();
        Draw(.1f);
        Draw(1.2f);
        Draw(.016f);
        Require(!_view.Units.TryPosition(person.Id,out _) && !_view.CanPickPerson(person) &&
            _view.Units.Occupied.GetValueOrDefault(hall)==1 && Sim.WorkingInside(hall)==1,"Indoor pose or lamp");
        var lamp=_view.FirstShiftLamp;
        Require(lamp.HasValue,"No lamp in the draw buffer");
        Draw(.15f,0);
        Require(lamp==_view.FirstShiftLamp,"A paused shift animated");
        Draw(.15f);
        Require(lamp!=_view.FirstShiftLamp,"Lantern did not swing");
        ClothFlags.SetReducedMotion(true);
        try
        {
            Draw(.15f);
            lamp=_view.FirstShiftLamp;
            Draw(.15f);
            Require(lamp.HasValue && lamp==_view.FirstShiftLamp,"Reduced motion removed the cue or kept swinging");
        }
        finally { ClothFlags.SetReducedMotion(false); }
        Require(Sim.Save()==before,"Drawing changed the simulation");
        Sim.ReleaseWorkers(0,[person.Id]);
        Draw(.016f);
        Require(_view.Units.TryPosition(person.Id,out _) && _view.CanPickPerson(person) &&
            !_view.Units.Occupied.ContainsKey(hall) && _view.FirstShiftLamp==null,"Released worker or stale light");
        GD.Print("Indoor work and age research passed · tree, queue, commute, shift, pause, picking and release.");
    }

    // Runs on the smoke-test viewport only. No OS input injection, timeouts
    // based on the host frame rate, or access to a player's campaign.
    private void VerifyResponsiveInput()
    {
        var game = Simulation.New(_rules, DefaultSeed);
        while (game.Tick + 1 < game.Rules.SecondsPerDay * game.Rules.TickRate) game.Advance();
        Mount(game, true);
        var viewport = GetViewport();
        viewport.GuiReleaseFocus();
        var centre = viewport.GetVisibleRect().Size / 2;
        void Send(InputEvent e) => viewport.PushInput(e, true);
        void PressKey(Key code) => Send(new InputEventKey { PhysicalKeycode = code, Keycode = code, Pressed = true });
        void Motion(Vector2 delta) => Send(new InputEventMouseMotion { Position = centre + delta, Relative = delta });
        void Click(MouseButton b, bool down, Vector2 position) =>
            Send(new InputEventMouseButton { ButtonIndex = b, Pressed = down, Position = position, Factor = 1 });
        static void Check(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException("Input regression · " + message);
        }

        void Suspend()
        {
            _startingDay = Sim.Day;
            _tickSpectating = Spectating;
            _tickCpu = 0;
            _accumulator = 3 * Sim.Step;
            Check(!Sim.AdvanceSlice(0) && Sim.TickInProgress, "expected a suspended tick");
        }
        void Finish()
        {
            for (int i = 0; i < 100 && Sim.TickInProgress; i++) _Process(.016);
            Check(!Sim.TickInProgress && _heldInput.Count == 0 && !_holdAim &&
                _orderReceipt?.Visible == false, "input did not drain at commit");
        }

        // Start one tick before dawn with substantial 4x debt. Give the
        // accepted hover a frame, then make progress even with more motion.
        SetSpeed(4);
        _accumulator = 5 * Sim.Step;
        Motion(Vector2.One);
        Check(PresentInputFirst() && _gaveMotionFrame, "catch-up buried a hover behind dawn");
        Motion(Vector2.One);
        Check(!PresentInputFirst(), "motion deferred the same dawn twice");
        _accumulator = 0;
        SetSpeed(1);

        // Collect a burst on a completed tick. Only the final pointer
        // position should survive, and must precede the discrete key.
        _collectingAtCommit=true;
        try
        {
            Motion(new(2,1));
            Motion(new(3,2));
            PressKey(_commands[WorldAction.Political]);
            Check(_heldInput.Count==2 && _heldInput[0] is InputEventMouseMotion &&
                _heldInput[1] is InputEventKey && !Political,"completed tick input reordered");
        }
        finally { _collectingAtCommit=false; }
        DeliverHeldInput();
        Check(Political && _heldInput.Count==0,"completed tick missed command");
        PressKey(_commands[WorldAction.Political]);
        _inputFrame=_discreteInput=false;
        var savedOptions = _autosaves;
        _autosaves = new(true, 1, 2);
        _refresh = 0;
        Check(ThumbnailDue(), "last quiet tick missed the autosave window");
        Check(ThumbnailTarget(108,112,4,1,2)==112 && ThumbnailTarget(107,112,4,1,2)==0 &&
              ThumbnailTarget(108,112,1,1,2)==0 && ThumbnailTarget(109,112.25,4,1,2)==113 &&
              ThumbnailTarget(112,112,4,1,2)==0 && ThumbnailTarget(108,112,4,10,2)==0,
              "autosave preview window or rotation drifted");
        foreach (var rate in new[] { 2, 4 })
        {
            SetSpeed(rate);
            Check(ThumbnailDue(), "accelerated quiet tick missed the autosave window");
            _accumulator = Sim.Step;
            Check(!ThumbnailDue(), "thumbnail delayed an overdue update");
            _accumulator = 0;
        }
        SetSpeed(1);
        _inputFrame = true;
        Check(!ThumbnailDue(), "thumbnail competed with an input frame");
        _inputFrame = false;
        _readyThumbnail = [1];
        _readyThumbnailTick = Sim.Tick + 1;
        Check(!ThumbnailDue(), "repeated thumbnail capture");
        SetSpeed(0);
        Check(_readyThumbnail == null && !ThumbnailDue(), "pause kept a prepared thumbnail");
        SetSpeed(1);
        _autosaves = savedOptions;

        _inputDelay = new SampleWindow();
        Suspend();
        long dawn = Sim.Tick;
        Check(Sim.Day == _startingDay + 1 && !ThumbnailDue(), "wrong day boundary or premature capture");
        float initial = Camera.Size;
        Motion(Vector2.One);
        Motion(new Vector2(2, 3));
        var panel = new ScrollContainer { MouseFilter = Control.MouseFilterEnum.Stop,
            Position = centre - Vector2.One * 50, Size = Vector2.One * 100 };
        _hud!.Root.AddChild(panel);
        Check(!TryCameraInput(new InputEventMouseButton { ButtonIndex = MouseButton.WheelUp,
            Pressed = true, Position = centre, Factor = 1 }), "zoom stole HUD scrolling after motion");
        _hud.Root.RemoveChild(panel);
        panel.QueueFree();
        Click(MouseButton.WheelUp, true, centre);
        UpdateViewCamera(.016f);
        Check(Camera.Size < initial && _heldInput.Count == 1 &&
            _heldInput[0] is InputEventMouseMotion m && m.Relative == new Vector2(3, 4),
            "a pending hover blocked wheel zoom or lost motion");
        Click(MouseButton.Middle, true, centre);
        Point focus = Camera.FocusTarget;
        Motion(new Vector2(18, 3));
        Click(MouseButton.Middle, false, centre);
        Check(!_dragCamera && _heldInput.Count == 0 && Camera.FocusTarget != focus, "middle drag waited for dawn");
        PressKey(_fasterKey);
        Check(Speed == 2 && Sim.TickInProgress && _clockFeedback && _heldInput.Count == 0 &&
            _orderReceipt?.Visible == true, "speed-up waited for dawn");
        PressKey(_slowerKey);
        Check(Speed == 1 && _heldInput.Count == 0, "slow-down waited for dawn");
        bool legacy = _legacySpeedKeys, field = _battle;
        _legacySpeedKeys = true;
        _battle = true;
        Check(!TryClockInput(new InputEventKey { PhysicalKeycode=Key.Key3, Pressed=true }),
            "speed preset took a formation number");
        _battle = false;
        Check(!TryClockInput(new InputEventKey { PhysicalKeycode=Key.Key3, Pressed=true, CtrlPressed=true }),
            "speed preset took a group assignment");
        PressKey(Key.Key3);
        Check(Speed == 4 && _heldInput.Count == 0, "classic speed key queued");
        PressKey(Key.Key1);
        _legacySpeedKeys = legacy;
        _battle = field;
        PressKey(_commands[WorldAction.Pause]);
        Check(Speed == 0 && _clockFeedback && Sim.TickInProgress && _orderReceipt?.Visible == true &&
            _inputDelay.Count == 0, "pause feedback or premature completed-update timing");
        Finish();
        Check(Sim.Tick == dawn && Speed == 0 && _inputDelay.Count == 1, "extra tick after pause or missing timing");

        // The entire gesture can begin during an unfinished tick. Only the
        // screen rectangle is provisional. Replay still owns both buttons.
        Suspend();
        var box = new Vector2(41, 29);
        Click(MouseButton.Left, true, centre);
        Motion(box);
        Check(_pendingBoxStart == centre && _marquee.Visible && _marquee.Size == box &&
            !_dragSelection && _heldInput.Count == 2, "late-start marquee waited for commit or affected selection");
        Click(MouseButton.Left, false, centre + box);
        Check(!_marquee.Visible && _pendingBoxStart == null && _heldInput.Count == 3,
            "provisional marquee survived release or lost its buttons");
        Finish();
        Check(!_dragSelection && !_marquee.Visible, "replayed gesture left a selection rectangle");

        // Start a real drag on a committed scene. Motion can update the
        // rectangle immediately but the release and following key must wait.
        Click(MouseButton.Left, true, centre);
        Check(_dragSelection, "left press was not delivered");
        Suspend();
        var drag = new Vector2(55, 39);
        Motion(drag);
        Check(_marquee.Visible && _marquee.Size == drag, "selection rectangle waited for simulation");
        Click(MouseButton.Left, false, centre + drag);
        PressKey(_commands[WorldAction.Political]);
        PressKey(_commands[WorldAction.Pause]);
        var frozen = Camera.GlobalTransform;
        UpdateViewCamera(.12f);
        Check(_holdAim && frozen == Camera.GlobalTransform && !Political && Speed == 0 && _dragSelection,
            "a queued click drifted or a later command passed it");
        Finish();
        Check(Political && !_dragSelection && !_marquee.Visible && Speed == 1,
            "queued release or shortcut replayed out of order");

        // A fresh pointer event should get its frame before unrelated work.
        // A stream of such events must still allow the next tick to start.
        long before = Sim.Tick;
        _priorSpeed = 0;
        _accumulator = 1.1 * Sim.Step;
        Motion(Vector2.One);
        _Process(.016);
        Check(Sim.Tick == before && _gaveInputFrame, "new tick stole the input frame");
        Motion(Vector2.One);
        _Process(.016);
        Check(Sim.Tick > before, "pointer motion starved a due tick");
        Finish();
        before = Sim.Tick;
        _priorSpeed = 0;
        _accumulator = 2.1 * Sim.Step;
        PressKey(_commands[WorldAction.Political]);
        Motion(Vector2.One);
        _Process(.016);
        Check(Sim.Tick == before && _gaveInputFrame && !Political, "catch-up delayed a discrete command");
        Motion(Vector2.One);
        _Process(.016);
        Check(Sim.Tick > before, "catch-up failed to resume");
        Finish();
        before = Sim.Tick;
        _priorSpeed = 0;
        _accumulator = 1.1 * Sim.Step;
        Motion(Vector2.One);
        _Process(.016);
        Check(Sim.Tick == before && _gaveMotionFrame, "motion did not receive a frame");
        PressKey(_commands[WorldAction.Political]);
        _Process(.016);
        Check(Sim.Tick == before && Political && !_gaveMotionFrame, "hover delayed a following key");
        PressKey(_commands[WorldAction.Political]);
        _Process(.016);
        Check(Sim.Tick > before && !Political, "repeated keys starved a due tick");
        Finish();
        // If input arrives during a catch-up burst, a single completed
        // tick must be published before the next one can hold the view.
        SetSpeed(4);
        // Reproduce the measured 635.6 ms stall on top of existing debt.
        // One motion frame may precede catch-up, but never two in a row.
        _priorSpeed = 4;
        _accumulator = 9.5 * Sim.Step;
        double expected = _accumulator + .6356 * 4;
        double throttled = _throttledSeconds;
        ScheduleTicks(.6356, true);
        Check(_accumulator == expected && _throttledSeconds == throttled, "short render stall lost time");
        Motion(Vector2.One);
        Check(PresentInputFirst(afterHitch: true) && _gaveMotionFrame, "late frame buried the pointer");
        Motion(Vector2.One);
        Check(!PresentInputFirst(afterHitch: true), "stall recovery starved the clock");
        SetSpeed(1);
        ScheduleTicks(0, true);
        ScheduleTicks(0, true);
        Check(_accumulator == expected, "slowing down discarded admitted ticks");
        SetSpeed(4);
        _priorSpeed = 0;
        _accumulator = 2.1 * Sim.Step;
        before = Sim.Tick;
        Motion(Vector2.One);
        _Process(.016);
        Check(Sim.Tick == before && _gaveMotionFrame, "moderate 4x debt hid a fresh hover");
        Motion(Vector2.One);
        _Process(.016);
        Finish();
        Check(Sim.Tick > before, "continuous 4x motion blocked catch-up");
        _priorSpeed = 0;
        _accumulator = 5 * Sim.Step;
        before = Sim.Tick;
        Motion(Vector2.One);
        _Process(.016);
        Finish();
        Check(Sim.Tick == before + 1 && _accumulator >= 3 * Sim.Step,
            "an accepted pointer waited behind several catch-up ticks or lost clock debt");
        SetSpeed(1);

        // Model a long formation order taking a final slice while a tick
        // is due. The result must have a committed frame of its own.
        _priorSpeed = 0;
        _accumulator = 1.1 * Sim.Step;
        before = Sim.Tick;
        _fieldWork = Enumerable.Empty<byte>().GetEnumerator();
        _Process(.016);
        Check(_fieldWork == null && Sim.Tick == before, "completed order buried by an unrelated tick");
        _Process(.016);
        Check(Sim.Tick > before, "simulation did not resume after the order");
        Finish();
        _inputDelay = null;
        // Unlimited spectators normally batch scene work for 130 ms.
        // A key must still get a prompt frame, then the clock makes progress.
        _observeAfterVictory = true;
        SetSpeed(-1);
        before = Sim.Tick;
        _renderWindow = 0;
        PressKey(_commands[WorldAction.Political]);
        _Process(.016);
        Check(Sim.Tick == before && _gaveInputFrame && Political && _renderWindow == 0,
            "unlimited mode batched the map command");
        _Process(.016);
        Check(Sim.Tick > before, "unlimited clock stalled after input");
        SetSpeed(0);
        Finish();
        _observeAfterVictory = false;
        // Replacing a member without changing roles should rebind the
        // existing portrait. Exercise its actual click handler as well.
        var portraits = Sim.State.Citizens.Values.Where(c => _memory.Eligible(c.Id))
            .GroupBy(Simulation.UnitRole).First(g => g.Count() >= 3).Take(3).Select(c => c.Id).ToArray();
        ChooseUnits(portraits.Take(2));
        Check(_tiles.Count == 1, "missing group portrait");
        var portrait = _tiles[0].Button;
        ChooseUnits(portraits.Skip(1));
        Check(_tiles.Count == 1 && _tiles[0].Button == portrait &&
            _tiles[0].Members.ToHashSet().SetEquals(portraits.Skip(1)), "stale group after membership change");
        using (var removeGroup = new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, ShiftPressed = true })
            portrait.EmitSignal(Control.SignalName.GuiInput, removeGroup);
        Check(CountSelected == 0, "portrait click used stale membership");
        GD.Print("Viewport input passed · roster rebinding, thumbnail scheduling, dawn pause, camera, coalescing, both marquee start times, formation completion, queued release, aim, hover followed by key, ordering, unlimited spectator feedback and tick fairness.");

        Check(TownBudget(5, 16.7, false, false) == 7 && TownBudget(7, 16.7, true, false) == 11 &&
            Math.Abs(TownBudget(20, 16.7, true, true)-15.45)<.001 && TownBudget(20,17.4,true,true)==15.5 && TownBudget(16, 33.3, true, true) == 14 &&
            TownBudget(20, 25, true, true) == 20 && TownBudget(5, 8.3, false, false) == 5 &&
            TownBudget(15, 16.7, true, false) == 15 && TownBudget(12, 16.7, false, false) == 12 &&
            TownBudget(12, 14.5, false, false) == 12 && TownBudget(20, 14.5, true, true) == 14, "town slice missed the input window or changed another cadence");
        Check(TownSceneBudget(7,16.5,3) == 11.5 && TownSceneBudget(7,16.5,1) == 12 &&
            TownSceneBudget(11,16,6) == 11 && TownSceneBudget(7,16,8) == 7 &&
            TownSceneBudget(7,16,0) == 7 && TownSceneBudget(7,33,2) == 7 &&
            TownSceneBudget(7,8,2) == 7, "town budget borrowed from a busy or unmeasured scene");
        Check(FastBattleBudget(6, 1, false) == 10 && FastBattleBudget(9, 1.5, false) == 8 &&
            FastBattleBudget(6, 2, false) == 14 && FastBattleBudget(9, 1.5, true) == 15 &&
            FastBattleBudget(6, 4, false) == 18 && FastBattleBudget(6, 4, true) == 18,
            "accelerated formation did not leave drawing time or recover the clock");
        Check(FreshBattleBudget(11, 5, 16.7) == 6.5 && FreshBattleBudget(8, 9, 16.7) == 6 &&
            FreshBattleBudget(11, 2, 16) == 8.5 && FreshBattleBudget(11, 5, 25) == 11 &&
            FreshBattleBudget(11, 0, 16.7) == 11, "fresh battle ignored measured refresh or pose cost");
        Check(CrowdBudget(5, false) == 11 && CrowdBudget(5, true) == 12 &&
            CrowdBudget(0, false) == 12 && CrowdBudget(19, true) == 8, "crowd frame budget outside bounds");

        Check(PublishBeforeNext(4,6,.125,.125) && !PublishBeforeNext(9,45,.125,.125) &&
            !PublishBeforeNext(1.5,6,.375,.125) && !PublishBeforeNext(5,3,.25,.125),
            "started a stranded partial tick or blocked catch-up");
        Check(PublishBattleTick(4, true, .05f) && PublishBattleTick(2, true, .016f) &&
            !PublishBattleTick(4, true, 0) && !PublishBattleTick(2, false, .05f) &&
            !PublishBattleTick(1, true, .05f) && !PublishBattleTick(-1, true, .05f) &&
            !PublishBattleTick(4, true, .017f, 2) && PublishBattleTick(4, true, .017f, 1.99) &&
            PublishBattleTick(4, true, .040f, 5) && PublishBattleTick(2, true, .017f, 3),
            "accelerated battle failed to publish a held tick or prevented ordinary batching");
        Check(ResumeBattleBudget(9,6,.03f)==14 && ResumeBattleBudget(11,8,.03f)==12 &&
            ResumeBattleBudget(10,6,.016f)==10 && ResumeBattleBudget(10,10,.05f)==10 &&
            ResumeBattleBudget(16,6,.04f)==16 && ResumeBattleBudget(11,5,.03f)==14 &&
            ResumeBattleBudget(20,4,.03f)==20,"held battle overran its scene or cut a queued input budget");
        Check(InputWindow(20,true)==4 && InputWindow(5,true)==5 && InputWindow(20,false)==20 &&
            InputWindow(14,true,3)==1 && InputWindow(6,true,2.5)==1.5 && InputWindow(14,false,4)==14 &&
            ContinuationBudget(12,16.75,true,false,3)==15.5 && ContinuationBudget(12,33,true,false,3)==12 &&
            ContinuationBudget(14,25,false,true,5)==18 && ContinuationBudget(14,25,false,true,12)==14 &&
            ContinuationBudget(14,16.7,false,true,5)==14 && ContinuationBudget(20,25,false,true,6)==20,
            "input checkpoints or frame allowances ignored the time left");
        Check(CrowdSceneCost(16,4,2)==13 && CrowdSceneCost(16,4,1)>14 &&
            CrowdSceneCost(5,10,4)==10 && CrowdSceneCost(5,7,4)==7 &&
            CrowdSceneCost(16,48,4)==16,"a single crowd upload poisoned recovery or hid an expensive draw");
        Check(ShowDawn(4,512,.016f,.25,.125) && ShowDawn(2,2500,.04f,0,.125) &&
            !ShowDawn(4,512,.016f,.375,.125) && !ShowDawn(2,511,.04f,0,.125) &&
            !ShowDawn(1,512,0,0,.125) && !ShowDawn(-1,5000,.05f,0,.125),
            "held dawn ignored world size, accumulated time or the playback mode");
        Check(ReserveBattleDraw(15, 1, .1f) == 12 && ReserveBattleDraw(15, 2, .23f) == 8 &&
            ReserveBattleDraw(18, 3, .25f) == 18 && ReserveBattleDraw(6, 1, .23f) == 6,
            "a periodic refresh erased catch-up time or increased the slice");
        Check(ReserveDrawTime(13, 1, 6, 14) == 9 && ReserveDrawTime(13, 1, 8, 20) == 7 &&
            ReserveDrawTime(18, 2, 8, 20) == 18 && ReserveDrawTime(8, 1, 6, 10) == 8 &&
            ReserveDrawTime(13, 1, 4, 5) == 13, "draw reservation ignored load or prevented catch-up");
        int paced = 0;
        for (int i = 0; i < 4; i++) paced = CrowdCadence(paced, 25, 6);
        Check(CrowdBudget(3, false, paced,25)==20 && CrowdBudget(4, false, paced,25)==19 &&
            CrowdBudget(6, false, paced,25) == 17 && CrowdBudget(8, true, paced,25) == 15 &&
            CrowdBudget(6, false, paced-1,25) == 17 && CrowdBudget(6, false, paced-2,25) == 15 &&
            CrowdBudget(6, false, paced-1,30) == 15 && CrowdBudget(13, false, paced,25) == 8 &&
            CrowdBudget(6, false, 1,25) == 10 && CrowdBudget(6, false, paced,16.7)==10 &&
            CrowdBudget(5, false, paced,22)==15 && CrowdBudget(3, false, paced,33)==18 &&
            CrowdCadence(paced, 16.7, 6) == 0 && CrowdCadence(paced, 25, 10) == 0 &&
            CrowdCadence(paced, 60, 6) == 0, "crowd pacing ignored the frame or presentation cost");

        // A player can replace the HUD without unmounting the campaign.
        // The spectator strip must release both the old Log and portraits.
        ChooseUnits(portraits.Take(2));
        Check(_dispatchButton != null && _tiles.Count == 1, "missing player strip");
        _observeAfterVictory = true;
        var playerHud = _hud!.Root;
        MountSpectatorHud();
        Check(!playerHud.IsInsideTree(), "player minimap survived the HUD change");
        Check(_dispatchButton == null && _tiles.Count == 0 && _rosterKey == "", "spectator retained player controls");
        _hud!.Refresh();
        GD.Print("Verified spectator HUD replacement without stale player controls.");

        // Exercise the CPU pose and instance-buffer paths even on a dummy
        // display. This does not measure GPU time or presentation latency.
        Mount(Simulation.StagedEngagement(_rules, 2500), true);
        Camera.Focus(Sim.State.Nations[0].Capital + new Point(0, 18), true);
        var units = _view.Units;
        for (int i = 0; i < 3; i++)
        {
            if (i == 1) Camera.Focus(Sim.State.Nations[0].Capital + new Point(8, 17), true);
            var projection = new StrategyCamera.MapProjection(Camera);
            foreach (var soldier in Sim.State.Citizens.Values)
            {
                var pos = _view.PersonPoint(soldier);
                Check(projection.Pixel(pos).DistanceTo(Camera.UnprojectPosition(pos)) < .01f,
                    "batched unit projection drifted from the displayed camera");
            }
            units.Render(.016f, 1, Camera, 3, true, false);
            Check(LargeFormationView && units.DrawnCount >= 2000 && units.SimplifiedCount > 0 && units.FullDetailCount > 0 &&
                units.DrawnCount == units.FullDetailCount + units.SimplifiedCount + units.DistantCount &&
                units.UploadedBytes > 0, "incomplete formation pose buffers");
            units.CheckCrowdPass();
            units.CheckHeldRank();
        }
        GD.Print($"Formation buffers passed · {units.DrawnCount} visible, {units.SimplifiedCount} simplified, {units.FullDetailCount} full detail.");
        SetSpeed(0);
        var wing = Sim.FieldArmy.Wings.Values.First(w => w.Nation == 0 && w.Members.Count >= 64);
        int completed = 0;
        long tick = Sim.Tick;
        long priorDispatch = _dispatchStart;
        SendRanks([new FieldRequest(wing, new(wing.Plan, wing.Centre, Manoeuvre.Stop))], () => completed++);
        Check(_fieldWork != null && completed == 0 && _dispatchStart == priorDispatch && _orderReceipt?.Visible == true,
            "formation routes ran inside the input event or missed their receipt");
        for (int i = 0; i < 100 && _fieldWork != null; i++) _Process(.016);
        Check(_fieldWork == null && completed == 1 && Sim.Tick == tick && _orderReceipt?.Visible == false,
            "deferred formation order did not finish exactly once on the command tick");
        GD.Print("Large formation verified immediate receipt and deferred route assignment.");
    }
}

internal sealed partial class UnitView
{
    internal void CheckHeldRank()
    {
        int vertices = 0, triangles = 0;
        for (int i = 0; i < (int)Rig.Articulated; i++)
        {
            using var model = UnitModels.Ranker((Rig)i);
            using var data = model.SurfaceGetArrays(0);
            int vertexCount = data[(int)Mesh.ArrayType.Vertex].AsVector3Array().Length;
            int[] indices = data[(int)Mesh.ArrayType.Index].AsInt32Array();
            if (vertexCount < 8 || indices.Length % 3 != 0 || indices.Length == 0 ||
                indices.Any(v => (uint)v >= (uint)vertexCount) ||
                data[(int)Mesh.ArrayType.TexUV].AsVector2Array().Length != vertexCount ||
                data[(int)Mesh.ArrayType.TexUV2].AsVector2Array().Length != vertexCount)
                throw new InvalidOperationException("Invalid animated rank vertices, joints or indices.");
            vertices += vertexCount;
            triangles += indices.Length / 3;
        }
        GD.Print($"Verified four rank meshes with {vertices} vertices and {triangles} triangles.");
        var rank = _presentedRanks[^1];
        var batch = _rankBodies[(int)rank.Model];
        var m = rank.Pose;
        int count = batch.Count;
        var prior = (m.Last, m.Next, m.Blend);
        Point from = m.Position;
        Point end = from + new Point(.5f,-.25f);
        (m.Last,m.Next,m.Blend) = (from,end,0f);
        if (PresentHeldRanks(.5f / _rankRate) < 1 ||
            batch.RankPosition(rank.Slot) != Point.Lerp(from,end,.5f) ||
            PresentHeldRanks(.5f / _rankRate) != 0 ||
            PresentHeldRanks(2 / _rankRate) < 1 || batch.RankPosition(rank.Slot) != end ||
            m.Position != from || m.Blend != 0 || batch.Count != count)
            throw new InvalidOperationException("Suspended rank exceeded or changed its published motion");
        (m.Last,m.Next,m.Blend) = prior;
        WriteRank(m,rank.Model,rank.Stature,rank.Tint,from,m.Stride,m.StrikeAge,m.HitAge,rank.Slot);
        batch.UploadRanks();
    }

    internal void CheckCrowdPass()
    {
        var motion = new Motion(default, 0f);
        foreach (var face in new Point[] { new(1, 0), new(1, 0), new(-.7f, .6f), default, new(-.7f, .6f) })
        foreach (var heading in new[] { 0f, 0f, -3.12f, 1.73f, 1.73f })
        {
            motion.Heading = heading;
            float expected = face.LengthSquared > .00001f ? Mathf.AngleDifference(heading, MathF.Atan2(face.X, face.Y)) : 0;
            if (motion.TurnError(face) != expected) throw new InvalidOperationException("Stale formation facing");
        }
        foreach (float angle in new[] { -.5f, 0f, .1f, Mathf.Tau, 1.93f * Mathf.Tau, 2 * Mathf.Tau, 89f })
            if (WrapTurn(angle) != angle % Mathf.Tau) throw new InvalidOperationException("Incorrect wheel or stride phase");
        foreach (float lean in new[] { -.23f, 0f, .68f })
        foreach (float turn in new[] { -3.1f, -.43f, 0f, 1.62f, 3.07f })
        foreach (float bank in new[] { -.12f, 0f, .09f })
        {
            float s = 1.06f;
            var full = Basis.FromEuler(new Vector3(lean, turn, bank)).Scaled(Vector3.One * s);
            if (!RankBasis(lean, motion.Yaw(turn), bank, s).IsEqualApprox(full))
                throw new InvalidOperationException("Formation rotation differs from the articulated pose");
        }
        if (!_crowd || _rigs.Count != _drawnCitizens.Count || _rigs.All(r => r.Model == Rig.Articulated))
            throw new InvalidOperationException("Missing rank instances");
        if (_motion.Count != _drawnCitizens.Count || _drawnMotion.Count != _drawnCitizens.Count)
            throw new InvalidOperationException("Visible formation and pose counts differ");
        for (int i = 0; i < _rigs.Count; i++)
        {
            var c = _drawnCitizens[i];
            if (!_motion.TryGetValue(c.Id, out var current) || current.Frame != _frame ||
                !ReferenceEquals(_drawnMotion[i], current))
                throw new InvalidOperationException($"Stale formation pose for citizen {c.Id} at slot {i}");
            var entry = _rigs[i];
            if (!ReferenceEquals(entry.Formation, _sim.InWing(c)) ||
                entry.Simplified && (entry.Formation?.Officer == c.Id || c.Unit == UnitKind.FlagBearer))
                throw new InvalidOperationException("Crowd formation mismatch");
            if (entry.Model == Rig.Articulated) continue;
            var livery = _liveries[c.Nation];
            var expected = new Color(livery.Cloth[c.Id%5].Lerp(_nations.Color(c.Nation), .16f).SrgbToLinear(),
                (livery.Age + 32*(int)livery.Family)/1024f);
            if (RankTint(c.Nation,c.Id) != expected)
                throw new InvalidOperationException("Uniform tint mismatch");
        }
    }
}
