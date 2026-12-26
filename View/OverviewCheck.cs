using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void StageWorkforceCheck()
    {
        var game = Simulation.New(_rules, 42);
        var people = game.State.Citizens.Values.Where(c => c.Nation == 0).ToArray();
        people[0].WorkOrder = people[1].WorkOrder = people[2].WorkOrder = WorkerOrder.Hold;
        people[2].PendingTasks = [new WorkerTask(game.State.Nations[0].Capital)];
        people[3].Cargo = 4;
        Mount(game, true);
        SetSpeed(0);
        var before = game.Save();
        ShowOverview();
        Press(_overlay!, "Workforce");
        var search = _overlay!.FindChildren("*", "LineEdit", true, false).OfType<LineEdit>().Single();
        search.Text = $"#{people[0].Id}";
        search.EmitSignal(LineEdit.SignalName.TextChanged, search.Text);
        Press(_overlay!, "Return to automation (1)");
        Press(_overlay!, "Cancel");
        if (game.Save() != before) throw new InvalidOperationException("Workforce preview changed orders.");
        Press(_overlay!, "Return to automation (1)");
        Press(_overlay!, "Confirm");
        if (people[1].WorkOrder != WorkerOrder.Hold || people[2].PendingTasks?.Count != 1 || people[3].Cargo != 4)
            throw new InvalidOperationException("The workforce action affected a hidden or busy worker.");
        Press(_overlay!, "Select free workers (1)");
        if (!Workers.SetEquals([people[0].Id])) throw new InvalidOperationException("The roster selected a hidden worker.");
        ShowAutomation();
        Press(_overlay!, "Workforce");
        GD.Print("Workforce verified filtered selection, cancel, return to automation, queues and protected cargo.");
    }

    private void StagePersonalSupplyCheck()
    {
        var game = Simulation.New(_rules, 42, world: new WorldSettings(LocalStores: true, Diplomacy: true));
        var guards = game.State.Citizens.Values.Where(p => p.Nation == 0).Take(2).ToArray();
        var hall = game.State.Buildings.Values.First(b => b.Nation == 0 && b.Kind == BuildingKind.TownHall);
        var door = game.BuildingEntrance(hall);
        for (int i = 0; i < guards.Length; i++)
        {
            var person = guards[i];
            person.Position = person.OrderPoint = door + new Point(i * 2, 14);
            person.Unit = i == 0 ? UnitKind.Infantry : UnitKind.FlagBearer;
            person.ShortMeals = 2 - i;
            person.Rations = i * .2f;
            person.Orders.Add(new(Order.Move, person.Position + new Point(6, 0), Formation.Line));
        }
        Mount(game, true);
        SetSpeed(0);
        Soldiers.Add(guards[1].Id);
        string before = game.Save();
        OrderAt(door, Order.Move);
        Press(_overlay!, "Find food for independent soldiers");
        Press(_overlay!, "Back");
        Press(_overlay!, "Cancel order");
        ShowOverview();
        Press(_overlay!, "Find food");
        Press(_overlay!, "Back");
        Press(_overlay!, "Companies");
        Press(_overlay!, "Independent soldiers · 2 low on rations");
        var picker = _overlay!.FindChildren("*", "OptionButton", true, false).OfType<OptionButton>().Single();
        if (picker.ItemCount != 2 || !picker.GetItemText(0).Contains($"#{guards[0].Id}") || game.Save() != before)
            throw new InvalidOperationException("Reviewing independent soldiers changed the march or sorted the wrong soldier first.");
        picker.EmitSignal(OptionButton.SignalName.ItemSelected, 1L);
        Press(_overlay!, "Send soldier");
        if (guards[0].Orders.Count != 1 || guards[1].Orders.Count != 0 || !guards[1].Moving ||
            guards[1].Rations != .2f || guards[1].Destination != door)
            throw new InvalidOperationException("The depot button changed another soldier or issued food remotely.");
        GD.Print("Personal supply verified warning, cancellation, overview, urgency order, soldier selection and confirmed dispatch.");
        ShowCompanies();
        Press(_overlay!, "Independent soldiers · 2 low on rations");
    }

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
