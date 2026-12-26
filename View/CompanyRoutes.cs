using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void ShowCompanyRoute(Company company, int depot)
    {
        if (Spectating || company.Nation != 0) return;
        if (Sim.ReviewSupplyRoute(0, company.Id, depot) is not { } plan) { ShowCompanySupply(company); return; }
        var soldier = Sim.State.Citizens[plan.Recipient];
        var site = Sim.State.Buildings[depot];
        var body = CampaignPanel("Supply route", 370, 241);
        var rows = AdministrationRows(body);
        NationText.Paragraph(rows, $"{company.Name}   ·   {Sim.Rules.Buildings[site.Kind].Name} #{depot}", 18, Ui.Gold);
        NationText.Paragraph(rows, $"{plan.Stock:0.##} available food after reservations and {company.CivilianFoodReserve:0.##} protected for civilians.", 15);
        NationText.Paragraph(rows, $"Lowest supply   ·   {soldier.PersonalName}   ·   {Sim.FieldDays(soldier):0.##} days", 15);
        if (plan.Problem != null) NationText.Paragraph(rows, $"!   {plan.Problem}", 15, Ui.Red);
        if (plan.Path.Length > 0)
        {
            NationText.Paragraph(rows, $"Outbound walk ~{plan.Seconds:0.#} s   ·   Round trip ~{plan.Seconds * 2 + 2:0.#} s", 16, Ui.Gold);
            NationText.Paragraph(rows, plan.Exposed ? "!   Enemy fire may reach this route. Consider another depot or an escort." :
                plan.Detour ? "Detour around visible enemy positions." : "No visible firing positions on the route.",
                15, plan.Exposed ? Ui.Red : Ui.Green);
            NationText.Paragraph(rows, "Estimates include roads at walking speed. Delays, movement and hidden enemies can change the trip. Trace plan shows this snapshot until you change selection.", 14, Ui.Muted);
        }
        var actions = Ui.Row(body, 6);
        MenuButton(actions, "Back", () => ShowCompanySupply(company));
        MenuButton(actions, "Locate depot", () => Locate(site));
        MenuButton(actions, "Trace plan", () =>
        {
            CloseOverlay();
            ClearSelection();
            Soldiers.Add(soldier.Id);
            _view.TracedSupply = plan;
            Camera.Focus(Point.Lerp(plan.Path[0], plan.Path[^1], .5f));
            _hud?.Refresh();
            _hud?.Log(plan.Exposed ? "Supply plan · exposed route. Consider an escort." : "Supply plan · dashed route from depot to soldier.");
        }, true).Disabled = plan.Path.Length == 0;
    }
}
