using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private enum CourseGesture { Drag, Insert, Replace }
    // A stop can become active while the player is still dragging its number.
    // Refuse a stale edit rather than mutating a different leg at the same index.
    private sealed record CourseEdit(int Ship, int Index, CourseGesture Mode, Point[] Stops, Vector2 Start);
    private CourseEdit? _courseEdit;
    private bool DraggingCourse => _courseEdit?.Mode == CourseGesture.Drag;
    internal Vessel? CommandVessel => !Spectating && _selectedVessel != 0 &&
        Sim.State.Vessels.GetValueOrDefault(_selectedVessel) is { Nation:0, Health:>0 } ship ? ship : null;

    internal string CourseLabel(Vessel ship)
    {
        string state = _planningSeaPatrol ? "Choose patrol" : _courseEdit != null ? "Choose stop" :
            ship.SeaBlock != null ? "Blocked" : ship.PauseSeaOrders ? "Queue paused" :
            ship.Moving ? "Under way" : "Stationary";
        return $"{Sim.Rules.Vessels[ship.Kind].Name} #{ship.Id}   ·   {state}   ·   {ship.SeaOrders?.Count ?? 0} queued";
    }

    private void SelectVessel(Vessel ship)
    {
        ClearSelection();
        _selectedVessel = ship.Id;
        Placement = null;
        _coastalLanding = 0;
        RememberSelection();
        _hud?.Refresh(true);
    }

    private void CourseResult(Vessel ship, Point point, string action, string? problem, string message)
    {
        string note = problem ?? message;
        RememberReport(new(++_serial, _clock, Sim.Date.ToString(), new(action, point, Ship:ship.Id),
            [new(ship.Id, point, problem)], $"#{ship.Id} · {note}", Participants.Vessel));
        Pulse(point, problem == null ? action : "Invalid");
        _pulseCaption = note;
        if (problem == null) PulseMap(point);
        if (CanHear) _audio?.Survey(problem == null ? SurveyCue.Save : SurveyCue.Cancel);
        _hud?.Log(note);
        _hud?.Refresh(true);
    }

    private void ConfirmSailing(Vessel ship, Point at)
    {
        var previous = (ship.Commerce, ship.Repair, ship.Escort, ship.Patrolling);
        var panel = CampaignPanel("Take command of this ship?", 285, 147);
        string duty = ship.Commerce != null ? "cargo voyage" : ship.Repair != null ? "hull repairs" :
            ship.Escort != null ? "escort" : "patrol";
        NationText.Paragraph(panel, $"Sailing to {MapPoint(at)} will end the {duty} of {Sim.Rules.Vessels[ship.Kind].Name} #{ship.Id}. " +
            "Passengers and cargo stay aboard. If the route is unsafe or unreachable, the original orders remain in place.");
        MenuButton(panel, "Take command and sail", () =>
        {
            CloseOverlay();
            string? issue = CommandVessel != ship || previous != (ship.Commerce, ship.Repair, ship.Escort, ship.Patrolling)
                ? "The assignment changed. Select the vessel again." : Sim.ReplaceSeaDuty(0, ship.Id, at);
            CourseResult(ship, at, "Sail", issue, "Vessel under way.");
        }, true);
        MenuButton(panel, "Keep current orders", CloseOverlay);
    }

    private string SailingLeg(Vessel ship)
    {
        if (!ship.Moving) return "No active leg";
        Point from = ship.Position;
        float distance = 0;
        for (int i = ship.Waypoint; i < ship.Path.Count; i++)
        {
            distance += from.DistanceTo(ship.Path[i]);
            from = ship.Path[i];
        }
        float speed = Sim.SailingSpeed(ship);
        string eta = speed > .01f ? $"   ·   ~{distance/speed:0}s at current speed" : "   ·   waiting";
        return $"Sailing to {MapPoint(from)}   ·   {distance:0} m remaining{eta}";
    }

    private void CoursePanel(Vessel ship, string? note = null, bool failed = false)
    {
        if (CommandVessel != ship) return;
        _courseEdit = null;
        _planningSeaPatrol = false;
        int count = ship.SeaOrders?.Count ?? 0;
        string? blocked = Sim.SeaOrderProblem(0, ship.Id);
        var body = CampaignPanel($"Sailing orders   ·   {Sim.Rules.Vessels[ship.Kind].Name} #{ship.Id}", 405, 254);
        Ui.Text(body, $"{ship.Crew.Length} crew   ·   {ship.Passengers.Length} passengers   ·   {ship.Hold.Sum():0.#} cargo   ·   {count} pending", 15, Ui.Muted);
        Ui.Text(body, SailingLeg(ship), 16, Ui.Gold);
        var actions = Flow(body);
        void Change(string action, string? problem, string message, Point? at = null)
        {
            CourseResult(ship, at ?? ship.Position, action, problem, message);
            CoursePanel(ship, problem ?? message, problem != null);
        }
        void ArmStop(int index, CourseGesture mode)
        {
            CloseOverlay();
            _courseEdit = new(ship.Id, index, mode, ship.SeaOrders?.ToArray() ?? [], default);
            _hud?.Log("Click open water or a friendly port. Esc cancels.");
        }
        void SwitchPause()
        {
            bool pause = !ship.PauseSeaOrders;
            Change(pause ? "Pause" : "Resume", Sim.PauseSeaQueue(0, ship.Id, pause),
                pause ? "Paused after the active leg." : "Queue resumed.");
        }
        Chip(actions, "Append stop", () => ArmStop(count, CourseGesture.Insert),
            blocked ?? "Choose open water or a friendly port. Stops do not transfer cargo or passengers.")
            .Disabled = blocked != null || count >= Simulation.MaxSeaOrders;
        Chip(actions, ship.PauseSeaOrders ? "Resume queue" : "Pause queue", SwitchPause,
            blocked ?? "Pausing lets the active leg finish. Resume retries a blocked leg.")
            .Disabled = blocked != null || count == 0;
        Chip(actions, "Cancel current", () => Change("Stop", Sim.CancelSeaOrder(0, ship.Id), "Current leg cancelled."),
            blocked ?? "Advance to the next pending stop unless the queue is paused.").Disabled = blocked != null || !ship.Moving;
        Chip(actions, "Clear queue", () => Change("Clear queue", Sim.ClearSeaQueue(0, ship.Id), "Pending stops cleared."),
            blocked ?? "Keep the active leg and remove all pending destinations.").Disabled = blocked != null || count == 0;
        Chip(actions, "Stop vessel", () => Change("Stop", Sim.CancelSeaOrder(0, ship.Id, clear:true), "Vessel stopped."),
            blocked ?? "Stop sailing and remove every pending stop.").Disabled = blocked != null || (!ship.Moving && count == 0);
        var rows = AdministrationRows(body);
        void Note(string text, Color tint) => Ui.Text(rows,text,14,tint).AutowrapMode = TextServer.AutowrapMode.WordSmart;
        if (note != null) Note(note, failed ? Ui.Red : Ui.Green);
        if (Sim.CanReplaceSeaDuty(0, ship.Id))
            Note($"{blocked}. Right-click open water to review taking command.", Ui.Gold);
        else if (blocked != null || ship.SeaBlock != null) Note(blocked ?? ship.SeaBlock!, Ui.Red);
        else if (ship.PauseSeaOrders) Note("Queue paused. The next leg waits for your order.", Ui.Gold);
        if (blocked == null)
            Note($"Right-click water to replace the course. {ModText(Mod("Queue"))}right-click adds a stop. " +
                "Drag a numbered stop to move it, or right-click it to remove it. Routes resolve at departure.", Ui.Muted);
        if (count == 0) Note("No pending stops.", Ui.Paper);
        for (int i = 0; i < count; i++)
        {
            int index = i;
            Point at = ship.SeaOrders![index];
            var row = Ui.Row(rows, 5);
            void MoveTo(int to) => Change("Queue", Sim.EditSeaOrder(0,ship.Id,index,to),
                to < 0 ? $"Stop {index+1} removed." : $"Stop {index+1} moved to {to+1}.", at);
            Chip(row, $"{index+1}   {MapPoint(at)}", () => { CloseOverlay(); Camera.Focus(at); Pulse(at,"Sail"); },
                "Locate this stop on the map").SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            Chip(row, "Up", () => MoveTo(index-1)).Disabled = index == 0 || blocked != null;
            Chip(row, "Down", () => MoveTo(index+1)).Disabled = index+1 == count || blocked != null;
            Chip(row, "Insert before", () => ArmStop(index, CourseGesture.Insert)).Disabled = count >= Simulation.MaxSeaOrders || blocked != null;
            Chip(row, "Replace", () => ArmStop(index, CourseGesture.Replace)).Disabled = blocked != null;
            Chip(row, "Remove", () => MoveTo(-1)).Disabled = blocked != null;
        }
        var foot = Ui.Row(body);
        Chip(foot, "Fleet", () => ShowFleet(ship.HomePort));
        Chip(foot, "Locate vessel", () => { CloseOverlay(); Camera.Focus(ship.Position); });
        Chip(foot, "Command history", Reports);
        Ui.Space(foot);
        Chip(foot, "Return to map", CloseOverlay);
    }

    // Ship destinations are on the water surface, not the seabed.
    private Vector2 SeaScreen(Point at) => Camera.UnprojectPosition(new Vector3(at.X, .18f, at.Y));
    private bool ShowSeaStops => _options.Waypoints && (Tactical ? _options.ShowOrders : _options.Paths != RouteStyle.Off);

    private int CourseHit(Vessel ship, Vector2 cursor)
    {
        if (!ShowSeaStops || ship.SeaOrders == null) return -1;
        for (int i = ship.SeaOrders.Count - 1; i >= 0; i--)
            if (SeaScreen(ship.SeaOrders[i]).DistanceSquaredTo(cursor) <= 144) return i;
        return -1;
    }

    private Point BerthOrWater(Point at) =>
        Sim.At(at) is { Nation:0, Complete:true, Health:>0 } port && Simulation.IsPort(port.Kind) &&
        Sim.Berth(port.Position) is Point berth ? berth : at;

    private void CommitCourseEdit(Vessel ship, CourseEdit edit, Point? point)
    {
        _courseEdit = null;
        Point at = point is Point target ? BerthOrWater(target) : ship.Position;
        string? error = edit.Ship != ship.Id || !edit.Stops.SequenceEqual(ship.SeaOrders ?? []) ?
            "The course changed. Choose a stop again." :
            point == null ? "Choose water inside the map." :
            edit.Mode == CourseGesture.Insert ? Sim.InsertSeaOrder(0,ship.Id,edit.Index,at) :
            Sim.EditSeaOrder(0,ship.Id,edit.Index,edit.Index,at);
        string message = edit.Mode != CourseGesture.Insert ? $"Stop {edit.Index+1} updated." :
            ship.SeaOrders == null ? "Vessel under way." : $"Stop {edit.Index+1} added to course.";
        CourseResult(ship,at,"Queue",error,message);
    }

    private bool CourseClick(InputEventMouseButton click, Vessel ship)
    {
        if (click.ButtonIndex is not (MouseButton.Left or MouseButton.Right) || _planningSeaPatrol) return false;
        if (_courseEdit is {} edit)
        {
            bool drag = edit.Mode == CourseGesture.Drag;
            if (drag && click.Pressed && click.ButtonIndex == MouseButton.Right) return CancelCommand();
            if (click.Pressed == drag || drag && click.ButtonIndex != MouseButton.Left) return true;
            if (drag && click.Position.DistanceTo(edit.Start) < _options.Threshold) CoursePanel(ship);
            else CommitCourseEdit(ship, edit, Camera.PickGround(click.Position));
            return true;
        }
        if (!click.Pressed || Modified(click,"Queue")) return false;
        int index = CourseHit(ship,click.Position);
        if (index < 0) return false;
        if (click.ButtonIndex == MouseButton.Right)
        {
            Point at = ship.SeaOrders![index];
            CourseResult(ship,at,"Queue",Sim.EditSeaOrder(0,ship.Id,index,-1),$"Stop {index+1} removed.");
        }
        else _courseEdit = new(ship.Id,index,CourseGesture.Drag,ship.SeaOrders!.ToArray(),click.Position);
        return true;
    }
}
