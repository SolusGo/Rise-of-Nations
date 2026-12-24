using Godot;
using Sovereign.Core;
using Resource = Sovereign.Core.Resource;

namespace Sovereign.View;

public sealed partial class Game
{
    private void ShowEconomy(string? message = null)
    {
        var body = CampaignPanel("National economy", 373, 242);
        int viewer = Sim.ObservationNation;
        var nations = Sim.State.Nations.Where(nation => viewer < 0 || nation.Id == viewer).ToArray();
        var picker = new OptionButton();
        foreach (var nation in nations) picker.AddItem(nation.Name, nation.Id);
        body.AddChild(picker);
        var figures = Ui.Column(body, 7);
        bool mayChange = !Spectating && viewer == 0;
        var actions = Ui.Row(body, 6);
        if (mayChange)
        {
            MenuButton(actions, "Issue currency", () => ShowEconomy(Sim.IssueEmergencyCurrency(0) ?? "Emergency issue received."));
            var partner = Sim.State.Nations.Where(nation => nation.Id != 0 && Sim.KnowsNation(0, nation.Id) && !Sim.MayFight(0, nation.Id))
                .OrderByDescending(nation => Sim.Attitude(nation.Id, 0).Trust).ThenBy(nation => nation.Id).FirstOrDefault();
            if (partner is not null)
                MenuButton(actions, $"Request loan from {partner.Name}", () =>
                    ShowEconomy(Sim.RequestReserveLoan(0, partner.Id) ?? "Reserve loan received."));
            if (Sim.State.Nations[0].Money.Creditor.HasValue)
                MenuButton(actions, "Repay loan", () => ShowEconomy(Sim.RepayReserveLoan(0) ?? "Reserve loan repaid."));
        }
        if (message is not null) NationText.Paragraph(body, message, 14, Ui.Gold);
        MenuButton(body, "Back", () => ShowPause(), true);
        picker.ItemSelected += _ => Refresh();
        Refresh();

        void Refresh()
        {
            Ui.Clear(figures);
            if (picker.Selected < 0) return;
            var nation = Sim.State.Nations[picker.GetSelectedId()];
            var money = nation.Money;
            float rate = money.UnitsPerGold;
            float wage = Sim.Rules.DailyWage * money.PricePressure * rate;
            Ui.Text(figures, $"Treasury {nation.Amount(Resource.Gold) * rate:0.##} domestic units", 18, Ui.Gold, true);
            float circulation = nation.Amount(Resource.Gold) + Sim.State.Citizens.Values
                .Where(person => person.Nation == nation.Id && person.Health > 0).Sum(person => person.Wealth);
            Ui.Text(figures, $"Exchange {rate:0.00} domestic units per settlement gold · Money supply {circulation * rate:0.##}", 14);
            Ui.Text(figures, $"Daily wage reference {wage:0.##} · Wage tax {nation.Tax:P0} · Import cost {money.LastImportCost * rate:0.##}", 14);
            float owed = (money.Principal + money.UnpaidInterest) * rate;
            Ui.Text(figures, $"Debt {owed:0.##} · Interest paid last day {money.LastInterestPaid * rate:0.##}", 14);
            string change = money.PriceChange is float daily ? $"{daily:+0.0;-0.0;0.0}% daily" : "First recorded basket";
            string basket = money.BasketIndex is float index
                ? $"Staple basket {index:0.0} · {change} · Real wage {wage / rate * 100 / index:0.##} at base prices"
                : "Staple index unavailable. The index needs both grain and textile sales at staffed local markets.";
            NationText.Paragraph(figures, basket, 14);
            NationText.Paragraph(figures, "The basket uses 80% grain and 20% textiles. Grain shortages can raise grain prices on their own. " +
                "Currency issuance puts pressure on both goods and on wages. Agreements settle in common gold.", 13);
        }
    }
}
