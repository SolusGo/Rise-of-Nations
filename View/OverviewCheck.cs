using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void StageOverviewCheck()
    {
        var game = Simulation.New(_rules, 42, world: new WorldSettings(LocalStores: true, Diplomacy: true));
        // Four thousand guards in 500 companies, one empty pack per company.
        // Identical names and casualty counts must not merge acknowledgements.
        for (int i = 0; i < 500; i++)
        {
            int force = game.State.NextCompanyId++;
            var group = new Company { Id = force, Nation = 0, Name = $"Watch {i / 2:000}", Members = new int[8] };
            game.State.Companies.Add(force, group);
            for (int j = 0; j < group.Members.Length; j++)
            {
                int id = game.State.NextId++;
                group.Members[j] = id;
                game.State.Citizens.Add(id, new Citizen
                {
                    Id = id, Nation = 0, Name = $"Sentry {id}", Unit = UnitKind.Infantry, Company = force,
                    Health = 100, Age = 25, Position = game.State.Nations[0].Capital + new Point(0, 17),
                    Rations = j == 0 ? 0 : game.RationCapacity
                });
            }
        }
        Mount(game, true);
        SetSpeed(0);
        ShowOverview();
        var trials = new double[5];
        for (int i = 0; i < trials.Length; i++)
        {
            long timer = System.Diagnostics.Stopwatch.GetTimestamp();
            ShowOverview();
            trials[i] = System.Diagnostics.Stopwatch.GetElapsedTime(timer).TotalMilliseconds;
        }
        var unread = _overlay!.FindChildren("*", "CheckButton", true, false).OfType<CheckButton>()
            .Single(b => b.Text == "Unread alerts");
        unread.ButtonPressed = true;
        long pages = System.Diagnostics.Stopwatch.GetTimestamp();
        for (int i = 0; i < 20; i++) Press(_overlay!, "Next");
        double ms = System.Diagnostics.Stopwatch.GetElapsedTime(pages).TotalMilliseconds;
        string Counter() => _overlay!.FindChildren("*", "Label", true, false).OfType<Label>()
            .Single(label => label.Text.Contains("reports · page")).Text;
        GD.Print($"Overview check opens {string.Join(", ", trials.Select(t => t.ToString("0.00")))} ms · 20 pages {ms:0.00} ms · {Counter()}");
        Press(_overlay!, "Acknowledge");
        if (Counter() != "499 reports · page 21 of 21")
            throw new InvalidOperationException($"A single acknowledgement affected another company. {Counter()}");
        Press(_overlay!, "Read page");
        if (Counter() != "480 reports · page 20 of 20")
            throw new InvalidOperationException("Reading the final page affected hidden alerts.");
        var search = _overlay!.FindChildren("*", "LineEdit", true, false).OfType<LineEdit>().First();
        search.Text = "Watch 018";
        search.EmitSignal(LineEdit.SignalName.TextChanged, search.Text);
        if (Counter() != "2 reports · page 1 of 1") throw new InvalidOperationException("Overview search lost a company.");
        Press(_overlay!, "Company");
        if (!_overlay!.FindChildren("*", "Label", true, false).OfType<Label>().Any(label => label.Text == "Supply Watch 018"))
            throw new InvalidOperationException("Reused rows opened stale company records.");
        ShowOverview();
        var warnings = _overlay!.FindChildren("*", "CheckButton", true, false).OfType<CheckButton>()
            .Single(b => b.Text == "Alerts only");
        warnings.ButtonPressed = true;
        for (int i = 0; i < 20; i++) Press(_overlay!, "Next");
        Press(_overlay!, "Mark unread");
        if (_readAlerts.Count != 19) throw new InvalidOperationException("Unable to restore an acknowledged report.");
        GD.Print("Overview verified independent duplicate names, final page, filtering, drill-down and undo.");
    }
}
