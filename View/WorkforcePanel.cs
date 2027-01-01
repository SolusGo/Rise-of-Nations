using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void ShowWorkforce(string? occupation = null, int worksite = 0)
    {
        if (!_playing || Spectating) return;
        var body = CampaignPanel("Workforce", 420, 260);
        var admin = Sim.State.Nations[0].Administration;
        var summary = Ui.Text(body, "", 14, Ui.Gold);
        var tools = Ui.Row(body);
        var search = new LineEdit { PlaceholderText = "Name, #ID, job, town or workplace",
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        tools.AddChild(search);
        var filter = new OptionButton();
        foreach (string item in new[] { "All residents", "Free workers", "On hold", "Carrying goods", "Queued orders", "At a worksite" })
            filter.AddItem(item);
        tools.AddChild(filter);
        if (worksite != 0 || occupation != null)
            MenuButton(tools, "Clear group", () => ShowWorkforce());

        var results = AdministrationRows(body);
        var actions = Ui.Row(body, 8);
        var pageBar = Ui.Row(body);
        var count = Ui.Text(pageBar, "", 14, Ui.Muted);
        count.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        int page = 0;
        const int perPage = 16;
        var people = Sim.State.Citizens.Values.Where(c => c.Nation == 0 && c.Health > 0 &&
            (occupation == null || Sim.Occupation(c) == occupation) && (worksite == 0 || c.Workplace == worksite))
            .OrderBy(c => c.PersonalName, StringComparer.OrdinalIgnoreCase).ThenBy(c => c.Id).ToArray();
        Button previous = null!, next = null!;
        previous = MenuButton(pageBar, "Previous", () => { page--; Draw(); });
        next = MenuButton(pageBar, "Next", () => { page++; Draw(); });
        if (Sim.State.Buildings.TryGetValue(worksite, out var site) && site.Nation == 0)
            MenuButton(pageBar, "Staffing", () => ShowStaffing(site));
        MenuButton(pageBar, "Automation", ShowAutomation);
        MenuButton(pageBar, "Overview", ShowOverview);
        MenuButton(pageBar, "Close", CloseOverlay);

        void SelectPeople(Citizen[] selection)
        {
            if (selection.Length == 0) return;
            CloseOverlay();
            ClearSelection();
            foreach (var c in selection) Workers.Add(c.Id);
            Camera.Focus(selection[0].Position);
            _hud?.Refresh();
        }
        string Description(Citizen person)
        {
            string role = Sim.Occupation(person);
            if (Sim.State.Buildings.TryGetValue(person.Workplace, out var job) && job.Nation == 0)
                role += $" · {Sim.Rules.Buildings[job.Kind].Name} #{job.Id}";
            if (Sim.State.Buildings.TryGetValue(person.Home, out var home) && home.Nation == 0 &&
                Sim.SettlementOf(home) is { Nation: 0 } town) role += $" · {town.Name}";
            if (person.Cargo > 0) role += $" · {person.Cargo:0.#} {person.CargoKind}";
            if (person.PendingTasks is { Count: > 0 } tasks) role += $" · {tasks.Count} queued";
            return role;
        }
        void Draw()
        {
            Ui.Clear(actions);
            Ui.Clear(results);
            ((ScrollContainer)results.GetParent()).ScrollVertical = 0;
            string query = search.Text.Trim();
            bool byId = query.StartsWith('#') && int.TryParse(query.AsSpan(1), out _);
            var idle = Sim.IdleWorkers(0).Where(c => c.WorkOrder == WorkerOrder.Automatic &&
                c.PendingTasks is not { Count: > 0 } && c.Migration is null && c.Court is null &&
                c.Freight is null && c.Supply is null && c.Resupply is null && c.StrikeUntilDay <= Sim.Day &&
                c.IslandCamp == 0 && c.AgentMission == 0 && c.RescuedFrom == 0).Select(c => c.Id).ToHashSet();
            var matches = people.Where(c => (filter.Selected switch
            {
                1 => idle.Contains(c.Id), 2 => Sim.CanResumeWork(0, c), 3 => c.Cargo > 0,
                4 => c.PendingTasks is { Count: > 0 }, 5 => c.Workplace != 0, _ => true
            }) && (byId ? query == $"#{c.Id}" : c.PersonalName.Contains(query, StringComparison.OrdinalIgnoreCase) ||
                Description(c).Contains(query, StringComparison.OrdinalIgnoreCase))).ToArray();
            var ready = matches.Where(c => idle.Contains(c.Id)).ToArray();
            var held = matches.Where(c => Sim.CanResumeWork(0, c)).Select(c => c.Id).ToArray();
            int pages = Math.Max(1, (matches.Length + perPage - 1) / perPage);
            page = Math.Clamp(page, 0, pages - 1);
            previous.Disabled = page == 0;
            next.Disabled = page == pages - 1;
            count.Text = $"{matches.Length:N0} records · {page + 1} / {pages}";
            string scope = occupation ?? (worksite == 0 ? "Nationwide" : $"Workplace #{worksite}");
            summary.Text = $"{scope}   ·   {(admin.Paused ? "Automation paused" : "Automation active")}   ·   " +
                $"{admin.FreeWorkers} kept free   ·   {admin.DedicatedBuilders} reserved for building";
            MenuButton(actions, $"Select free workers ({ready.Length})", () => SelectPeople(ready), true).Disabled = ready.Length == 0;
            MenuButton(actions, $"Return to automation ({held.Length})", () =>
            {
                Ui.Clear(actions);
                var prompt = Ui.Text(actions, $"Release {held.Length} matching holds across all pages?", 14, Ui.Gold);
                prompt.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                prompt.AutowrapMode = TextServer.AutowrapMode.WordSmart;
                MenuButton(actions, "Confirm", () =>
                {
                    int changed = Sim.ResumeHeldWorkers(0, held);
                    Draw();
                    summary.Text = $"Returned {changed} to automatic assignments. " +
                        (admin.Paused ? "Automation remains paused." : "Staffing rules and reserves still apply.");
                }, true);
                MenuButton(actions, "Cancel", Draw);
            }).Disabled = held.Length == 0;
            Ui.Text(actions, "All matching pages", 13, Ui.Muted);
            if (matches.Length == 0) Ui.Text(results, "No residents match these filters.", 15, Ui.Muted);
            foreach (var person in matches.Skip(page * perPage).Take(perPage))
            {
                bool free = idle.Contains(person.Id);
                string state = Sim.CanResumeWork(0, person) ? "On hold" : free ? "Free" :
                    person.StrikeUntilDay > Sim.Day ? "On strike" : person.Moving ? "Travelling" :
                    person.Activity switch
                    {
                        Activity.GoingHome => "Going home", Activity.GoingToWork => "Going to work",
                        Activity.Working when Sim.IndoorWorkplace(person) != null => "Working inside",
                        Activity.Idle when person.Reserved => "Reserved", _ => person.Activity.ToString()
                    };
                var row = Ui.Row(results, 8);
                var text = Ui.Column(row, 1);
                text.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                Ui.Text(text, $"{person.PersonalName}  #{person.Id}   ·   {state}", 15,
                    free ? Ui.Green : state == "On hold" ? Ui.Gold : Ui.Paper).AutowrapMode = TextServer.AutowrapMode.WordSmart;
                Ui.Text(text, Description(person), 13, Ui.Muted).AutowrapMode = TextServer.AutowrapMode.WordSmart;
                if (Sim.CanOrder(person, 0))
                    MenuButton(row, "Select", () => SelectPeople([person]));
                MenuButton(row, "Biography", () => ShowBiography(person.Id));
            }
        }
        search.TextChanged += _ => { page = 0; Draw(); };
        filter.ItemSelected += _ => { page = 0; Draw(); };
        Draw();
    }
}
