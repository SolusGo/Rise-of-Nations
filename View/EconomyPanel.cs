using Godot;
using Sovereign.Core;
using Resource = Sovereign.Core.Resource;

namespace Sovereign.View;

public sealed partial class Game
{
    private void ShowEconomy(string? message = null, int? selectedNation = null)
    {
        var body = CampaignPanel("National economy", 373, 242);
        int viewer = Sim.ObservationNation;
        var nations = Sim.State.Nations.Where(nation => viewer < 0 || nation.Id == viewer).ToArray();
        var picker = new OptionButton();
        foreach (var nation in nations) picker.AddItem(nation.Name, nation.Id);
        if (selectedNation is int selected && picker.GetItemIndex(selected) >= 0) picker.Select(picker.GetItemIndex(selected));
        body.AddChild(picker);
        var scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        body.AddChild(scroll);
        var figures = Ui.Column(scroll, 7);
        figures.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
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
        var navigation = Ui.Row(body);
        MenuButton(navigation, "Households", () =>
        {
            int id = picker.GetSelectedId();
            ShowHouseholds(id, () => ShowEconomy(selectedNation: id));
        });
        MenuButton(navigation, "Supply", () =>
        {
            int id = picker.GetSelectedId();
            ShowSupplyTrace(id, Resource.Food, () => ShowEconomy(selectedNation: id));
        });
        Ui.Space(navigation);
        MenuButton(navigation, "Back", () => ShowPause(), true);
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
            Ui.Text(figures, $"Daily wage reference {wage:0.##} · Wage tax {nation.Tax:P0}", 14);
            NationText.Paragraph(figures, $"Last day at current rates · Payroll {money.LastPayroll * rate:0.##} · Tax collected {money.LastTax * rate:0.##} · Military upkeep {money.LastUpkeep * rate:0.##}", 14);
            NationText.Paragraph(figures, $"Outside market earnings last day {money.LastMarketIncome:0.##} gold · Current rate {Sim.MarketRate(nation):P0}. " +
                $"The rate falls above 75% of the {Sim.MarketReserve(nation):N0} gold reserve and stops at 100%. Sales, taxes and exports continue.", 14);
            if (money.LastTrade is { } trade)
                NationText.Paragraph(figures, $"At delivery · Imports {trade.DomesticCost:0.##} · Exports {trade.DomesticRevenue:0.##} · Balance {trade.Exports - trade.Imports:+0.##;-0.##;0} gold", 14);
            else Ui.Text(figures, "Trade accounts close at the next daily review.", 14, Ui.Muted);
            if (money.LastTrade is { ImportDuties: > 0 } customs)
                NationText.Paragraph(figures, $"Customs retained {customs.ImportDuties:0.####} gold. Import costs already exclude this amount.", 14);
            float owed = (money.Principal + money.UnpaidInterest) * rate;
            Ui.Text(figures, $"Debt {owed:0.##} · Interest paid last day {money.LastInterestPaid * rate:0.##}", 14);
            string change = money.PriceChange is float daily ? $"{daily:+0.0;-0.0;0.0}% daily" : "First recorded basket";
            string basket = money.BasketIndex is float index
                ? $"Staple basket {index:0.0} · {change} · Real wage {wage / rate * 100 / index:0.##} at base prices"
                : "Staple index unavailable. The index needs both grain and textile sales at staffed local markets.";
            NationText.Paragraph(figures, basket, 14);
            string Price(float? price) => price is float p ? $"{p * rate:0.##}" : "no sales";
            if (Sim.HasLocalInventories)
                Ui.Text(figures, $"Observed unit prices at current rates · Grain {Price(money.GrainPrice)} · Textiles {Price(money.TextilePrice)}", 14);
            if (Sim.HasLocalInventories)
            {
                var counters = Sim.State.Buildings.Values.Where(b => b.Nation == nation.Id && b.Complete &&
                    b.Health > 0 && b.Retail?.Conditions is not null).Select(b => b.Retail!.Conditions!).ToArray();
                NationText.Paragraph(figures, $"Unfilled orders   ·   Grain {counters.Sum(m => m.GrainWanted):0.#}   ·   " +
                    $"Textiles {counters.Sum(m => m.ClothWanted):0.#}   ·   Sales commissions {counters.Sum(m => m.Commission) * rate:0.00}", 14);
                NationText.Paragraph(figures, $"Staff at the counter share {Simulation.SalesCommission:P0} of completed sales. " +
                    "Local prices adjust gradually to available stock, funded orders, labour and freight time.", 13);
            }
            NationText.Paragraph(figures, "The basket uses 80% grain and 20% textiles. Grain shortages can raise grain prices on their own. " +
                "Currency issuance puts pressure on both goods and on wages. Trade settles in common gold. Imports and low treasury reserves can weaken the domestic currency.", 13);
        }
    }
}
