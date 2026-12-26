using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void ShowClosingAccounts(VBoxContainer rows, int viewer, VictoryOutcome result)
    {
        var accounts = Sim.State.ClosingAccounts!.Where(a => viewer < 0 || viewer == a.Progress.Nation)
            .OrderByDescending(a => result.Winners.Contains(a.Progress.Nation))
            .ThenByDescending(a => a.Progress.Score).ThenBy(a => a.Progress.Nation);
        foreach (var account in accounts)
        {
            var progress = account.Progress;
            int id = progress.Nation;
            bool winner = result.Winners.Contains(id);
            var row = Ui.Row(rows, 8);
            if (id < Sim.State.Nations.Count) NationFlags.Add(row, new Vector2(42, 27), _view.Nations.Flag(id));
            var column = Ui.Column(row, 4);
            column.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            NationText.Paragraph(column, $"{account.Name}   ·   {(winner ? "Victor" : account.Standing.Status.ToString())}" +
                $"   ·   {account.Standing.Population} residents   ·   {progress.Score:0.#} points", 16, Ui.Gold);
            if (progress.Status != result.Reason) NationText.Paragraph(column, progress.Status, 14);
            if (progress.RequiredDays > 0)
                Ui.Text(column, $"Sustained {progress.SustainedDays}/{progress.RequiredDays} days", 14, Ui.Muted);
            if (account.Standing.LastLoss is { Length: > 0 } cause) NationText.Paragraph(column, cause, 14, Ui.Muted);
            if (account.Events.Length > 0) Ui.Text(column, "Key events through the deciding day", 14, Ui.Gold);
            foreach (var entry in account.Events)
            {
                var line = Ui.Row(column, 6);
                var note = Ui.Column(line, 2);
                note.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                NationText.Paragraph(note, $"{new CampaignDate(entry.Day)}   ·   {EventLabel(entry.Kind)}   ·   {entry.Name}", 14);
                NationText.Paragraph(note, entry.Cause, 14, Ui.Muted);
                MenuButton(line, "Report", () => ShowEventReport(entry, ShowCampaignResult, "Back to results"));
            }
            column.AddChild(new HSeparator());
        }
    }

    private void StageClosingCheck()
    {
        var game = Simulation.New(_rules, 42, world: WorldSettings.Standard with { Victory = VictoryMode.Endurance, EnduranceDay = 30 });
        game.State.Tick = (long)_rules.TickRate * (int)_rules.SecondsPerDay * 29 - 1;
        game.State.LastDay = 29;
        game.Advance();
        if (game.ClosingAccountFor(0, 0) is not { Events.Length: > 0 } || game.ClosingAccountFor(0, 1) != null)
            throw new InvalidOperationException("Could not prepare a closing review.");
        Mount(Simulation.Load(_rules, game.Save()), true);
        SetSpeed(0);
        string before = Sim.Save();
        ShowCampaignResult();
        Press(_overlay!, "Report");
        Press(_overlay!, "Back to results");
        Press(_overlay!, "Live conditions");
        Press(_overlay!, "Deciding day");
        if (before != Sim.Save()) throw new InvalidOperationException("Reviewing the result changed the campaign.");
        GD.Print("Verified closing day, event report, live view and return.");
    }
}
