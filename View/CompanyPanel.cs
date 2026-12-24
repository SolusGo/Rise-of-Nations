using Godot;
using Sovereign.Core;
using Resource = Sovereign.Core.Resource;

namespace Sovereign.View;

public sealed partial class Game
{
    internal void ShowCompanies()
    {
        if (!_playing) return;
        var body = CampaignPanel("Field companies", 404, 246);
        var scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        body.AddChild(scroll);
        var rows = Ui.Column(scroll, 9);
        rows.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        var companies = Sim.State.Companies.Values.Where(force => force.Nation == 0 && force.Members.Length > 0).ToArray();
        if (Sim.HasLocalInventories)
            Ui.Text(rows, "Select civilians, then assign them to carry rations to a company. Soldiers also refill when near a food depot.", 14,
                Ui.Muted).AutowrapMode = TextServer.AutowrapMode.WordSmart;
        if (companies.Length == 0)
            Ui.Text(rows, "Select soldiers to form your first company.", 15, Ui.Muted);
        foreach (var force in companies)
        {
            var row = Ui.Row(rows, 8);
            NationFlags.Add(row, new Vector2(40, 25), _view.Nations.Flag(0));
            var identity = Ui.Column(row, 2);
            identity.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            Ui.Text(identity, force.Name, 20, Ui.Paper, true);
            string commander = Sim.State.Citizens.TryGetValue(force.Commander, out var officer) ? officer.PersonalName : "No commander";
            Ui.Text(identity, $"{force.Members.Length} soldiers · {commander} · {force.Casualties} casualties", 14, Ui.Muted);
            if (Sim.HasLocalInventories)
            {
                float rations = force.Members.Sum(id => Sim.State.Citizens.GetValueOrDefault(id)?.Rations ?? 0);
                Ui.Text(identity, $"{rations / Math.Max(1, force.Members.Length) / Sim.Rules.Meal:0.0} days of rations per soldier", 13, Ui.Muted);
                if (Workers.Count > 0) MenuButton(row, "Assign supply carriers", () => ShowCompanySupply(force));
            }
            MenuButton(row, "Select", () => SelectCompany(force), true);
            MenuButton(row, "Rally at camera", () =>
            {
                bool adjusted = Sim.SetCompanyRally(0, force.Id, Camera.FocusPoint);
                CloseOverlay();
                _hud?.Log(adjusted ? $"{force.Name} has a new rally point." : "Choose walkable ground for the rally point.");
            });
        }
        var action = Ui.Row(body, 8);
        if (Soldiers.Count > 0)
        {
            MenuButton(action, "Form company", FormSelectedCompany, true);
            MenuButton(action, "Demobilise selected", ConfirmDemobilisation);
        }
        MenuButton(action, "Return to campaign", CloseOverlay);
    }

    private void ShowCompanySupply(Company company)
    {
        var body = CampaignPanel($"Supply {company.Name}", 315, 126);
        var depots = FreightPicker(body, "Food depot");
        foreach (var building in Sim.State.Buildings.Values.Where(b => b.Nation == 0 && Sim.DepotCapacity(b, Resource.Food) > 0))
            depots.AddItem($"{Sim.Rules.Buildings[building.Kind].Name} #{building.Id} · {Sim.LocalStock(building, Resource.Food):0.#} food", building.Id);
        if (depots.ItemCount > 0) depots.Select(0);
        var status = Ui.Text(body, $"{Workers.Count} selected workers", 14, Ui.Muted);
        var buttons = Ui.Row(body, 7);
        MenuButton(buttons, "Start supply runs", () =>
        {
            int count = Sim.AssignCompanySupply(0, Workers, depots.GetSelectedId(), company.Id);
            status.Text = count > 0 ? $"{count} carriers assigned to {company.Name}." : "Choose a reachable food depot and workers with empty hands.";
        }, true).Disabled = depots.ItemCount == 0;
        MenuButton(buttons, "Back", ShowCompanies);
    }

    private void FormSelectedCompany()
    {
        var body = CampaignPanel("Form a company", 258, 107);
        var name = new LineEdit { Text = $"Company {Sim.State.NextCompanyId}", MaxLength = 36 };
        body.AddChild(name);
        var status = Ui.Text(body, "", 14, Ui.Red);
        var actions = Ui.Row(body, 8);
        void Create()
        {
            var company = Sim.FormCompany(0, Soldiers, name.Text);
            if (company is null) status.Text = "Select active soldiers and enter a unique company name.";
            else SelectCompany(company);
        }
        MenuButton(actions, "Muster", Create, true);
        MenuButton(actions, "Back", ShowCompanies);
        name.TextSubmitted += _ => Create();
        name.GrabFocus();
        name.SelectAll();
    }

    private void SelectCompany(Company force)
    {
        CloseOverlay();
        ClearSelection();
        foreach (int id in force.Members)
            if (Sim.State.Citizens.TryGetValue(id, out var soldier) && soldier.Nation == 0 && soldier.Unit is not null && soldier.Health > 0)
                Soldiers.Add(id);
        if (Soldiers.Count > 0)
        {
            var selected = Soldiers.Select(id => Sim.State.Citizens[id]).ToArray();
            Camera.Focus(new Point(selected.Average(p => p.Position.X), selected.Average(p => p.Position.Y)));
        }
        _hud?.Refresh();
    }

    private void ConfirmDemobilisation()
    {
        var body = CampaignPanel("Demobilise selected soldiers?", 271, 111);
        Ui.Text(body, "Eligible soldiers return to civilian work with the same identity and experience. Soldiers in combat stay in service.", 14)
            .AutowrapMode = TextServer.AutowrapMode.WordSmart;
        var actions = Ui.Row(body);
        MenuButton(actions, "Back", ShowCompanies, true);
        MenuButton(actions, "Demobilise", () =>
        {
            int count = Sim.Demobilise(0, Soldiers);
            Soldiers.RemoveWhere(id => Sim.State.Citizens[id].Unit is null);
            CloseOverlay();
            _hud?.Log($"{count} soldiers returned to civilian life.");
            _hud?.Refresh();
        });
    }

    internal void ChangeStance(SoldierStance stance)
    {
        int count = Sim.SetStance(0, Soldiers, stance);
        _hud?.Log($"{count} soldiers set to {stance.ToString().ToLowerInvariant()}.");
        _hud?.Refresh();
    }

    internal void RetreatSelected()
    {
        int count = Sim.Retreat(0, Soldiers);
        _hud?.Log(count > 0 ? $"{count} soldiers recalled to a rally point." : "No reachable rally point.");
        _hud?.Refresh();
    }
}
