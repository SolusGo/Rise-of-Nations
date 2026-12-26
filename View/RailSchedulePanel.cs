using Godot;
using Sovereign.Core;
using Resource = Sovereign.Core.Resource;

namespace Sovereign.View;

public sealed partial class Game
{
    private void ShowRailSchedule(FreightTrain train)
    {
        if (Spectating || !Sim.State.Railways.TryGetValue(train.Line, out var line) || line.Nation != 0 ||
            !Sim.DomesticRail(line) || train.TreatyId != 0) return;
        var plan = train.Schedule ?? new RailSchedule(0, 0, 0, false);
        var source = Sim.State.Buildings[line.From];
        var target = Sim.State.Buildings[line.To];
        var frame = CampaignPanel($"Timetable  ·  Train #{train.Id}", 372, 267);
        var rows = AdministrationRows(frame);
        float capacity = Sim.DepotCapacity(target, train.Material);
        NationText.Paragraph(rows, $"{train.Material}    ·    #{line.From} → #{line.To}    ·    {train.Load:0.#}/42 aboard    ·    {train.Delivered:0.#} delivered", 16, Ui.Gold);
        float wait = Sim.FreightDelay(train);
        NationText.Paragraph(rows, train.Status + (wait > 0 ? $"    ·    Dispatch interval remaining {wait:0.#} s" : ""), 14);
        var priority = FreightPicker(rows, "Priority");
        priority.Name = "TrainPriority";
        foreach (string level in FreightPriority) priority.AddItem(level);
        priority.Select(plan.Priority + 1);
        NationText.Paragraph(rows, "Each priority level gives one day of preference for shared track. Older requests still get a turn.", 14, Ui.Muted);
        SpinBox Number(string label, string name, double value, double limit, double step)
        {
            var field = OptionNumber(rows, label, 1, 1);
            field.Name = name;
            field.MinValue = 0;
            field.MaxValue = limit;
            field.Step = step;
            field.Value = value;
            return field;
        }
        var reserve = Number($"Keep at origin   ·   {Sim.LocalStock(source, train.Material):0.#} available", "TrainReserve", train.Reserve, Math.Max(train.Reserve, 5000), .1);
        var stock = Number($"Destination target   ·   {Sim.LocalStock(target, train.Material):0.#}/{capacity:0.#} stored", "TrainTarget", plan.Target, capacity, .1);
        var days = Number("Days between loaded departures", "TrainInterval", plan.IntervalDays, 7, 1);
        var hold = new CheckButton { Text = "Pause new freight loads", ButtonPressed = plan.Hold };
        rows.AddChild(hold);
        NationText.Paragraph(rows, "Zero target fills available space. Zero days allows continuous service. Loaded trips, passenger journeys and returns can still run while freight is paused.", 14, Ui.Muted);
        var track = Sim.DispatchTrack(line);
        NationText.Paragraph(rows, track is null ? "No open track. Check the line and repairs." :
            $"Fuel each way {Simulation.RailFuel(track.Length):0.#}    ·    Origin {Sim.LocalStock(source, Resource.Fuel):0.#}    ·    Destination {Sim.LocalStock(target, Resource.Fuel):0.#}", 14, Ui.Gold);
        if (train.Receipts is { Length: > 0 } receipts)
        {
            Ui.Text(rows, "Recent deliveries", 15, Ui.Gold);
            foreach (var receipt in receipts)
                Ui.Text(rows, $"{new CampaignDate(receipt.Day)}   ·   {receipt.Quantity:0.#} {train.Material}   ·   {receipt.Seconds:0.#} s from pickup", 14);
        }
        var error = Ui.Text(frame, "", 14, Ui.Red);
        error.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        var commands = Ui.Row(frame, 6);
        MenuButton(commands, "Apply timetable", () =>
        {
            var update = new RailSchedule(priority.Selected - 1, (int)days.Value, (float)stock.Value, hold.ButtonPressed);
            string? reason = Sim.ScheduleTrain(0, train.Id, update, (float)reserve.Value);
            if (reason != null) error.Text = reason;
            else ShowRailways($"Train #{train.Id} updated. New settings take effect at the next loading opportunity.");
        }, true);
        MenuButton(commands, "Cancel", () => ShowRailways());
        MenuButton(commands, "Locate origin", () => { CloseOverlay(); FocusSite(source.Id); });
    }

    private void StageRailSchedule(FreightTrain train)
    {
        train.Distance = 0;
        ShowRailways();
        Press(_overlay!, "Timetable");
        ((OptionButton)_overlay!.FindChild("TrainPriority", true, false)).Select(2);
        ((SpinBox)_overlay!.FindChild("TrainTarget", true, false)).Value = 38;
        ((SpinBox)_overlay!.FindChild("TrainInterval", true, false)).Value = 2;
        Press(_overlay!, "Apply timetable");
        if (train.Schedule is not { Priority: 1, IntervalDays: 2, Target: 38 })
            throw new InvalidOperationException("Domestic timetable did not apply.");
        Press(_overlay!, "Timetable");
        Press(_overlay!, "Cancel");
        Press(_overlay!, "Timetable");
        GD.Print("Verified railway timetable, target, interval, priority and cancellation.");
    }
}
