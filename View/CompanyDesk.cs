using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private string RationChange(int[] members)
    {
        var group = members.Select(id => Sim.State.Citizens[id]).ToArray();
        return Sim.HasLocalInventories ?
            $"They carry {group.Sum(c => c.Rations):0.#} food and need {group.Sum(Sim.FieldMeal):0.#} for the next meal." :
            $"Standard daily meals use {group.Length * Sim.Rules.Meal:0.#} food.";
    }

    internal void CompanyDesk()
    {
        if (Spectating) return;
        var company = SelectedForce() ?? Sim.State.Companies.Values.FirstOrDefault(c => c.Nation == 0 && !c.Archived);
        if (company != null) CompanyDesk(company);
        else if (Soldiers.Count > 0) FormSelectedCompany();
        else ShowCompanies();
    }

    // Every company-wide order is an explicit action. Inspecting a company
    // does not change selection, and split/remove always use the selected subset.
    private void CompanyDesk(Company company)
    {
        if (Spectating || company.Nation != 0 || company.Archived) return;
        var body = CampaignPanel("Company orders", 360, 261);
        var header = Ui.Row(body);
        var force = new OptionButton { FitToLongestItem = false, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        header.AddChild(force);
        foreach (var item in Sim.State.Companies.Values)
        {
            if (item.Nation != 0 || item.Archived) continue;
            force.AddItem(item.Name, item.Id);
            if (company.Id == item.Id) force.Select(force.ItemCount - 1);
        }
        force.ItemSelected += _ => CompanyDesk(Sim.State.Companies[force.GetSelectedId()]);
        Chip(header,"Battlefield",()=>{CloseOverlay(); ChooseUnits(company.Members); OpenBattle();});
        Chip(header, "Manage", () => ManageCompany(company), "Set barracks, targets, budgets, garrisons and defensive policies");
        Chip(header, "Companies", ShowCompanies, "Open the full list of companies");
        Chip(header, "Resume", CloseOverlay);
        var rows = AdministrationRows(body);
        var current = People(company.Members).Where(c => c.Company == company.Id && c.Unit != null).ToArray();
        var ids = current.Select(c => c.Id).ToArray();
        var marked = ids.Where(Soldiers.Contains).ToArray();
        var position = CompanyLocation(company) ?? company.Rally;
        var plan = current.Where(c => c.Tactics != null).GroupBy(c => c.Tactics!.Plan)
            .MaxBy(g => g.Count())?.Key ?? company.PreferredFormation;
        int target = company.Targets.Values.Sum();
        var targets = company.Targets.Keys.Select(k => Sim.StrengthOf(company, k)).ToArray();
        int missing = targets.Sum(t => t.Missing);
        string strength = $"{company.Members.Length} enlisted  ·  {current.Length} available  ·  " +
            (target == 0 ? "No target set" : $"Target {target}  ·  {missing} needed  ·  {targets.Sum(t => t.Training + t.Travelling)} joining");
        var wounded = current.Where(c => Match(c, UnitFilter.Wounded)).ToArray();
        var shortages = current.Where(c => Match(c, UnitFilter.Undersupplied)).ToArray();
        var separated = current.Where(c => Match(c, UnitFilter.Stragglers) || Match(c, UnitFilter.Blocked)).ToArray();
        var carriers = Sim.State.Citizens.Values.Where(c => c.Nation == 0 && c.Resupply?.Company == company.Id && Sim.CanOrder(c, 0)).ToArray();
        var team = Ui.Row(rows);
        NationFlags.Add(team, new(40, 25), _view.Nations.Flag(0));
        Ui.Text(team, strength, 15, Ui.Paper);
        if (current.Length > 0)
        {
            NationText.Paragraph(rows, $"Health {current.Average(Sim.HealthRatio):P0}   ·   Morale {current.Average(Sim.Morale):0}%   ·   " +
                $"{wounded.Length} wounded   ·   {separated.Length} separated or blocked   ·   Position {position.X:0}, {position.Y:0}", 14, Ui.Muted);
            NationText.Paragraph(rows, $"{OrderSummary(current)}   ·   " +
                (plan == null ? "No active formation" : $"{Words(plan.Shape)}   ·   {Words(plan.Cohesion)} cohesion"), 14, Ui.Gold);
        }
        if (Sim.HasLocalInventories)
        {
            var supply = Sim.FieldSupply(company);
            NationText.Paragraph(rows, $"Food {supply.AverageDays:0.#} days on average  ·  {supply.LowestDays:0.#} lowest  ·  " +
                $"{supply.Assigned} carriers / {company.EstimatedCarriers} estimated" +
                (company.SupplyBlocker == null ? "" : $"\n{company.SupplyBlocker}"), 14,
                supply.AtRisk == 0 && company.SupplyBlocker == null ? Ui.Muted : Ui.Gold);
        }
        Ui.Text(rows, "SELECT", 12, Ui.Gold);
        var select = Flow(rows);
        void Select(string text, IEnumerable<Citizen> group, string hint)
        {
            var selection = group.Select(c => c.Id).ToArray();
            Chip(select, $"{text} {selection.Length}", () => { CloseOverlay(); ChooseUnits(selection); },
                selection.Length == 0 ? "No available members match this filter" : hint).Disabled = selection.Length == 0;
        }
        Select("All", current, "Select all available members without moving them");
        Select("Combat", current.Where(c => Match(c, UnitFilter.Combat)), "Select combat troops");
        Select("Support", current.Where(c => Match(c, UnitFilter.Support)).Concat(carriers), "Select standards and the company's available supply carriers");
        Select("Wounded", wounded, $"Select soldiers below {_options.Wounded}% health");
        Select("Low supply", shortages, "Select troops with inadequate food, ammunition or supply access");
        Select("Separated", separated, "Select soldiers away from their commander or with blocked routes");

        Ui.Text(rows, $"ORDER THE COMPANY    ·    {ids.Length} AVAILABLE", 12, Ui.Gold);
        var orders = Flow(rows);
        void Send(string label, Tactic action, string hint, bool aim = false, Point? destination = null, int[]? subset = null)
        {
            var members = subset ?? ids;
            Chip(orders, label, () =>
            {
                CloseOverlay();
                ChooseUnits(members);
                if (aim) Arm(action);
                else Direct(action, destination);
            }, members.Length == 0 ? "No eligible soldiers for this order" : hint).Disabled = members.Length == 0;
        }
        Send("Regroup", Tactic.Regroup, "Reform near the commander", destination: position);
        Send("Return home", Tactic.Home, "Use reachable home destinations");
        Send("Hold", Tactic.Hold, "Hold present positions");
        Send("Defend", Tactic.Defend, "Choose the centre of a defended area", aim: true);
        Send("Patrol", Tactic.Patrol, "Choose the opposite patrol endpoint", aim: true);
        Send("Retreat", Tactic.Retreat, $"Withdraw toward {Words(_options.Refuge)}", aim: _options.Refuge == RetreatTo.Selected);
        if (Sim.HasLocalInventories)
            Send("Resupply", Tactic.Resupply, "Seek stocked and accessible depots for the company's soldiers");
        if (separated.Length > 0)
        {
            int[] stragglers = separated.Select(c => c.Id).ToArray();
            Send("Bring stragglers", Tactic.Regroup, "Only the separated soldiers move to their commander's position",
                destination: position, subset: stragglers);
            Chip(orders, "Find stragglers", () => { CloseOverlay(); ChooseUnits(stragglers, locate: true); },
                "Centre on the largest cluster of separated members");
            var nearest = Sim.State.Buildings.Values.Where(site => site.Nation == 0 && site.Complete && site.Health > 0 &&
                Simulation.IsPort(site.Kind)).MinBy(site => (site.Position - separated[0].Position).LengthSquared);
            Chip(orders, "Transport", () =>
            {
                ChooseUnits(stragglers);
                ShowFleet(nearest!.Id, "Choose a transport for the selected soldiers. Use Board at port or Pick up soldiers near a beach.");
            }, nearest == null ? "Build a friendly port first" : "Select stragglers and open transport orders at the nearest port")
                .Disabled = nearest == null;
        }

        Ui.Text(rows, $"MEMBERSHIP    ·    {marked.Length} SELECTED IN THIS COMPANY", 12, Ui.Gold);
        var actions = Flow(rows);
        var joining = Sim.CompanyCandidates(0, Soldiers).Where(id => Sim.State.Citizens[id].Company != company.Id).ToArray();
        Chip(actions, $"Add {joining.Length}", () => AddSelectedToCompany(company),
            joining.Length == 0 ? "Select soldiers from outside this company" : RationChange(joining)).Disabled = joining.Length == 0;
        Chip(actions, $"Remove {marked.Length}", () =>
        {
            Sim.RemoveCompanyMembers(0, company.Id, marked);
            CompanyReport("Leave company",company,marked,0);
            CompanyDesk(company);
        }, marked.Length == 0 ? "Select members of this company first" : "Return selected soldiers to independent service. " + RationChange(marked))
            .Disabled = marked.Length == 0;
        Chip(actions, "Split", () => FormSelectedCompany(marked), "Select some members and review their transfer to a new company")
            .Disabled = marked.Length == 0 || marked.Length == ids.Length;
        Chip(actions, "Merge", () => ConfirmCompanyChange(company, true), "Review transfer of members, paid recruits and supplies")
            .Disabled = force.ItemCount < 2;
        Chip(actions, "Form company", FormSelectedCompany, "Muster all selected soldiers into a new company").Disabled = Soldiers.Count == 0;
        Chip(actions, "Control group", () => ShowGroupManager(companyId: company.Id), "Choose a slot and replace its rule with this company");

        Ui.Text(rows, "SUPPORT & RALLY", 12, Ui.Gold);
        var facilities = Flow(rows);
        Chip(facilities, "Reinforce", () => ShowReplacements(company), "Review missing roles, available training and costs");
        if (Sim.HasLocalInventories)
            Chip(facilities, "Supply", () => ShowCompanySupply(company), "Inspect logistics and assign carriers");
        Chip(facilities, "Formation", () => { CloseOverlay(); ChooseUnits(ids); ShowFormation(); },
            "Select this company and review its formation").Disabled = ids.Length == 0;
        Chip(facilities, "Locate HQ", () =>
        {
            CloseOverlay();
            var barracks = Sim.State.Buildings.GetValueOrDefault(company.ReinforcementBarracks);
            Camera.Focus(barracks is { Nation: 0, Complete: true, Health: > 0 } ? barracks.Position : company.Rally);
        }, "Locate the assigned barracks or the company rally point");
        Chip(facilities, "Rally here", () =>
        {
            var point = Camera.FocusPoint;
            bool applied = Sim.SetCompanyRally(0, company.Id, point);
            CloseOverlay();
            CompanyReport("Company rally",company,ids,company.Id,point,applied?null:"Centre the camera on walkable ground clear of buildings.");
            Pulse(point, applied ? "Rally" : "Invalid");
            if (applied) PulseMap(point);
        }, "Set this company's rally point at the camera centre");
        Chip(facilities, "Rally at flag", () =>
        {
            var flag = current.First(c => c.Unit == UnitKind.FlagBearer);
            CloseOverlay();
            ChooseUnits(ids);
            Direct(Tactic.Regroup, flag.Position);
        }, "Regroup the company around its first available flag bearer").Disabled = current.All(c => c.Unit != UnitKind.FlagBearer);
    }
}
