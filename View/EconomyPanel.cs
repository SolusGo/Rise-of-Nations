using Godot;
using Sovereign.Core;
using Resource = Sovereign.Core.Resource;

namespace Sovereign.View;

public sealed partial class Game
{
    private void TreasuryFigures(VBoxContainer figures, Nation nation, TreasuryStatement account)
    {
        var header = Ui.Row(figures, 10);
        NationFlags.Add(header, new Vector2(48, 30), _view.Nations.Flag(nation.Id));
        Ui.Text(header, $"{account.Balance:N2} gold on hand", 21, Ui.Gold, true);
        Ui.Space(header);
        Ui.Text(header, Sim.Date.ToString(), 14, Ui.Muted);

        if (account.Closed)
        {
            var net = Ui.Row(figures, 8);
            Ui.Text(net, "LAST COMPLETED DAY", 13, Ui.Muted);
            Ui.Space(net);
            Ui.Text(net, $"Net   {account.Net:+#,##0.00;-#,##0.00;0.00} gold", 17, account.Net < 0 ? Ui.Red : Ui.Green);
            var columns = Ui.Row(figures, 10);
            var income = LedgerColumn(columns, "Receipts", account.Received, Ui.Green);
            var expenses = LedgerColumn(columns, "Spending", account.Spent, Ui.Paper);
            if (account.Itemised)
            {
                Line(income, "Wage tax", account.WageTax);
                Line(income, "Outside customers", account.OutsideSales);
                Line(income, "Other receipts", account.OtherReceipts);
                Line(expenses, "Gross wages", account.Payroll);
                Line(expenses, "Military upkeep", account.Upkeep);
                Line(expenses, "Other spending", account.OtherSpending);
            }
            else NationText.Paragraph(figures, "This save has totals only. The next daily review will record the breakdown.", 14, Ui.Muted);
        }
        else NationText.Paragraph(figures, "Your first statement will appear after the next daily review.", 15);

        var today = Ui.Row(figures, 10);
        Ui.Text(today, "TODAY SO FAR", 13, Ui.Muted);
        Ui.Space(today);
        Ui.Text(today, $"Received   {account.OpenReceipts:N2}       Spent   {account.OpenSpending:N2}", 15);
        NationText.Paragraph(figures, $"Outside customers currently pay {Sim.MarketRate(nation):P0} of the market rate. " +
            $"Their payments taper above 75% of the {Sim.MarketReserve(nation):N0} gold reserve and stop at the target.", 14);
        if (account.Itemised)
            NationText.Paragraph(figures, "Other receipts include sales and refunds. Other spending includes construction and maintenance. " +
                "Transfers appear in the period when gold changes hands.", 13, Ui.Muted);

        static VBoxContainer LedgerColumn(HBoxContainer parent, string title, double total, Color color)
        {
            var card = Ui.PanelCard(parent);
            card.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            var column = Ui.Column(card, 4);
            Line(column, title, total, color, 17);
            return column;
        }

        static void Line(VBoxContainer parent, string title, double amount, Color? color = null, int size = 14)
        {
            var row = Ui.Row(parent, 8);
            Ui.Text(row, title, size, color ?? Ui.Muted);
            Ui.Space(row);
            Ui.Text(row, $"{amount:N2}", size, color ?? Ui.Paper);
        }
    }

    private void ShowEconomy(string? message = null, int? selectedNation = null, bool ledger = false)
    {
        ledger |= !Sim.HasMonetaryEconomy;
        var body = CampaignPanel(ledger ? "Treasury" : "National economy", 373, 242);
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
        if (!ledger && !Spectating && viewer == 0)
        {
            var actions = Ui.Row(body, 6);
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
        if (Sim.HasMonetaryEconomy)
            MenuButton(navigation, ledger ? "Currency" : "Treasury",
                () => ShowEconomy(selectedNation: picker.GetSelectedId(), ledger: !ledger));
        MenuButton(navigation, "Households", () =>
        {
            int id = picker.GetSelectedId();
            ShowHouseholds(id, () => ShowEconomy(selectedNation: id, ledger: ledger));
        });
        MenuButton(navigation, "Supply", () =>
        {
            int id = picker.GetSelectedId();
            ShowSupplyTrace(id, Resource.Food, () => ShowEconomy(selectedNation: id, ledger: ledger));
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
            if (ledger)
            {
                if (Sim.InspectTreasury(viewer, nation.Id) is { } account) TreasuryFigures(figures, nation, account);
                return;
            }
            var money = nation.Money;
            float rate = money.UnitsPerGold;
            float wage = Sim.Rules.DailyWage * money.PricePressure * rate;
            Ui.Text(figures, $"Treasury {nation.Treasury * rate:0.##} domestic units", 18, Ui.Gold, true);
            double circulation = nation.Treasury + Sim.State.Citizens.Values
                .Where(person => person.Nation == nation.Id && person.Health > 0).Sum(person => person.Wealth);
            Ui.Text(figures, $"Exchange {rate:0.00} domestic units per settlement gold · Money supply {circulation * rate:0.##}", 14);
            Ui.Text(figures, $"Daily wage reference {wage:0.##} · Wage tax {Sim.EffectiveWageTax(nation.Id):P1}", 14);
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
