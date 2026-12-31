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
            NationText.Paragraph(figures, "Other receipts include sales, refunds and new payroll notes. Other spending includes construction, maintenance and note repayments. " +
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

    private void PaydayForecast(VBoxContainer parent,Nation n)
    {
        if(Spectating || n.Id!=0 || n.Computer)return;
        var funds=Simulation.InspectPayday(n);
        var card=Ui.Column(Ui.PanelCard(parent),5);
        card.Name="PaydayForecast";
        SeatLine(card,"Next payday   ·   Based on the last wage and upkeep bill",Ui.Gold,17);
        SeatLine(card,$"Net bill {funds.NetCost:N2} gold   ·   Includes {funds.Shortfall:N2} unpaid   ·   Cash after a similar bill {funds.AfterPay:N2}",
            funds.AfterPay<0?Ui.Red:Ui.Paper,14);
        SeatLine(card,$"Last outside receipts   ·   Market {funds.RegularIncome:N2}   ·   Emergency sales {funds.EmergencySales:N2}",Ui.Muted,14);
        SeatLine(card,$"Delegated fees   ·   Keep {funds.Protected:N0} gold   ·   Available now {funds.Available:N2}",Ui.Paper,14);
        SeatLine(card,"Estimate excludes future income and changes to jobs, tax and other spending.",Ui.Muted,13);
        var actions=Flow(card);
        MenuButton(actions,"Protect paydays",()=>GovernmentPage(15));
        if(!Sim.State.Buildings.Values.Any(b=>b.Nation==n.Id && b.Kind==BuildingKind.Marketplace && b.Health>0))
        {
            var proposal=Ui.Column(card,4);
            proposal.Name="FirstMarketPlan";
            MenuButton(actions,"Plan first market",()=>
            {
                foreach(Node child in proposal.GetChildren()){proposal.RemoveChild(child);child.QueueFree();}
                if(Sim.ProposeFirstMarket(n.Id,out var plan) is {} block)
                {
                    SeatLine(proposal,block,Ui.Muted,14);
                    return;
                }
                var rule=Sim.Rules.Buildings[BuildingKind.Marketplace];
                SeatLine(proposal,$"Marketplace   ·   {Ui.Cost(rule.Cost)}   ·   {plan.Plot.DistanceTo(plan.Capital):0.#} m from the capital",Ui.Gold,15);
                SeatLine(proposal,$"Request idle builders for this site and at least {plan.Minimum} traders when it opens. Local work limits still apply. Receipts begin when traders arrive.",Ui.Paper,14);
                if(Sim.HasLocalInventories)SeatLine(proposal,"Workers must deliver the materials from local stores.",Ui.Muted,13);
                MenuButton(proposal,"Confirm market construction",()=>
                {
                    if(Sim.ConfirmFirstMarket(plan,out int id) is {} problem){ShowEconomy(problem,ledger:true);return;}
                    CloseOverlay();EndTracking();FocusSite(id);
                });
            });
        }
        if(funds.NetCost>funds.RegularIncome+.01 && (funds.Shortfall>0 || n.Treasury<2*funds.NetCost))
        {
            var market=Sim.InspectMarkets(n.Id);
            var detail=Ui.Column(card,3);
            detail.Name="MarketPayroll";
            SeatLine(detail,$"Market receipts gap   ·   {funds.NetCost-funds.RegularIncome:N2} gold   ·   {market.Workers}/{market.Posts} traders assigned   ·   {Sim.TradersAtWork(n.Id)} at work   ·   {market.Trading} open markets",Ui.Gold,14);
            if(Sim.HasAges && Sim.CurrentAge(n.Id)>=6)
                SeatLine(detail,Sim.CurrentAge(n.Id)==6?"Emergency sales stop in Age 7. Prepare regular income now.":"Emergency payroll sales ended in Age 7.",Ui.Muted,14);
            SeatLine(detail,market.Advice,Ui.Paper,14);
            if(market.Target!=0)MenuButton(actions,"Locate market",()=>{
                if(!Sim.State.Buildings.TryGetValue(market.Target,out var site) || site.Health<=0 || site.Nation!=n.Id ||
                    site.Kind!=BuildingKind.Marketplace){ShowEconomy(ledger:true);return;}
                CloseOverlay();EndTracking();FocusSite(market.Target);
            });
        }
        SeatLine(card,"Voluntary payday collection",Ui.Gold,16);
        SeatLine(card,"After sales and loans, well-fed adult civilians with 65 happiness or more may give up to 2 gold and keep at least 15. At 55–64 happiness they may give up to 1 and keep 30.",Ui.Muted,14);
        SeatLine(card,"Gifts are permanent. They are collected only when they can close the gap, with at least 99% meals and an active administration.",Ui.Muted,14);
        if(n.Money.Collection is {} gift)
            SeatLine(card,$"Last collection on day {gift.Day}   ·   {gift.Donors} donors gave {gift.Gold:N2} gold   ·   {gift.Total:N2} collected to date",Ui.Paper,14);
        bool enabled=n.Money.AllowCollection;
        MenuButton(Flow(card),enabled?"Stop payday collections":"Allow payday collections",()=>{
            if(Sim.SetPaydayCollection(n.Id,!enabled) is {} problem)ShowEconomy(problem,ledger:true);
            else ShowEconomy(ledger:true);
        });
        var notes=n.Money.Notes;
        if(notes!=null || n.Money.AllowNotes || Sim.HasAges && Sim.CurrentAge(n.Id)<=6)
        {
            int outstanding=notes?.Principal??0;
            SeatLine(card,$"Resident payroll notes   ·   {outstanding:N0} gold borrowed   ·   {outstanding*PaydayNotes.Redemption:N2} due",Ui.Gold,16);
            if(notes!=null)
                SeatLine(card,$"Day {notes.LastReview}   ·   Raised {notes.Borrowed}   ·   Returned {notes.Redeemed*PaydayNotes.Redemption:N2}   ·   {notes.Holdings.Count} open accounts",Ui.Paper,14);
            var conditions=Ui.Column(card,3);
            conditions.Name="NoteConditions";
            var blocks=new List<string>();
            if(!Sim.HasAges || Sim.CurrentAge(n.Id)>6)blocks.Add("new subscriptions ended in Age 7");
            else if(!n.Research.Completed.Contains("market-days"))blocks.Add("research Market days");
            if(n.Administration.Paused)blocks.Add("resume administration");
            if(n.SeatLostDay!=0 || n.AbsorbedBy!=null || n.Exile!=null)blocks.Add("restore the government");
            if(n.Seat.Trust<40)blocks.Add($"restore {40-n.Seat.Trust} trust");
            if(n.MealCoverage<.99f)blocks.Add("restore meal coverage to 99%");
            SeatLine(conditions,$"Trust {n.Seat.Trust} (minimum 40)   ·   Meals {n.MealCoverage:P1} (minimum 99%)",
                blocks.Count>0?Ui.Gold:Ui.Muted,14);
            string readiness=blocks.Count>0?"New borrowing blocked · "+string.Join(" · ",blocks):
                n.Money.AllowNotes?"Open for the next payroll review":"Subscriptions are off";
            SeatLine(conditions,readiness,blocks.Count>0?Ui.Gold:Ui.Paper,14);
            SeatLine(card,"Only eligible residents with savings can lend after payroll sales. Each lender keeps at least 15 gold.",Ui.Muted,14);
            SeatLine(card,"Repay principal plus 5% once cash exceeds two bills and the protected reserve. Stopping new issues leaves existing debts in place.",Ui.Muted,14);
            bool open=n.Money.AllowNotes;
            if(open || Sim.HasAges && Sim.CurrentAge(n.Id)<=6)
            {
                var offer=MenuButton(Flow(card),open?"Stop new payroll notes":"Allow payroll notes",()=>{
                    if(Sim.SetPaydayNotes(n.Id,!open) is {} problem)ShowEconomy(problem,ledger:true);
                    else ShowEconomy(ledger:true);
                });
                offer.Disabled=!open && !n.Research.Completed.Contains("market-days");
                offer.TooltipText="Up to 64 residents may lend four gold a day each, with at most 16 outstanding per person. No gold changes hands until the daily review.";
            }
        }
    }

    private void PayrollOrder(VBoxContainer parent,Nation n,Action refresh)
    {
        if(!Sim.HasAges || Sim.CurrentAge(n.Id)>6 && n.Money.LastPaySale==null && !n.Money.TradeTaxBase.HasValue)return;
        var card=Ui.Column(Ui.PanelCard(parent),5);
        card.Name="PayrollOrder";
        int limit=Sim.PayrollLimit(n);
        SeatLine(card,"Payday sales   ·   "+(limit==0?"Off":$"Up to {limit} gold per day"),Ui.Gold,17);
        if(n.Money.TradeTaxBase is float normal)
            SeatLine(card,$"Temporary wage tax {n.Tax:P1} · ordinary rate {normal:P1}. Reviewed at the next payroll.",Ui.Gold,14);
        if(n.Money.LastPaySale is {} sale)
            SeatLine(card,$"Last close   ·   {sale.Wood:0.##} wood, {sale.Stone:0.##} stone{(sale.Food>0?$", {sale.Food:0.##} food":"")} sold for {sale.Gold:0.##} gold, included in outside sales.",Ui.Green,14);
        if(Sim.CurrentAge(n.Id)>6)return;
        SeatLine(card,$"Ages 1–6   ·   The capital Town Hall can sell surplus before wages fall due. Keep at least {Simulation.PayrollStockFloor(n,Resource.Wood)} wood and {Simulation.PayrollStockFloor(n,Resource.Stone)} stone.",Ui.Paper,14);
        if(Spectating || n.Id!=0 || n.Computer)return;
        var options=Flow(card);
        foreach(int cap in new[]{0,8,24,Simulation.PaySaleLimit})
        {
            var button=MenuButton(options,cap==0?"Stop sales":$"{cap} gold/day",()=>{
                if(Sim.SetPayrollLimit(n.Id,cap) is {} problem)ShowEconomy(problem,ledger:true);
                else refresh();
            });
            button.Disabled=cap==limit;
        }
        var (timber,rock,method)=Simulation.PayPrices(n);
        SeatLine(card,$"{method}   ·   Wood {timber:0.00} gold each   ·   Stone {rock:0.00} each. Sales stop at about 1½ paydays of cash. Unused allowance expires each day.",Ui.Muted,14);
        if(n.Administration.Paused)SeatLine(card,"Administration paused. No sales will take place.",Ui.Red,14);
        else if(Sim.HasLocalInventories)
            SeatLine(card,"Only reachable stores count. Project deliveries and freight sources stay protected.",Ui.Muted,14);
    }

    private void ShortfallOptions(VBoxContainer parent,Nation n)
    {
        if(Spectating || n.Id!=0 || n.MissedPay is not {Count:>0} missed)return;
        var card=Ui.Column(Ui.PanelCard(parent),6);
        card.Name="PaymentReview";
        float unpaid=missed.Sum(p=>p.Amount),military=missed.Where(p=>p.Upkeep).Sum(p=>p.Amount);
        SeatLine(card,$"{missed.Count} missed payments   ·   {unpaid:N2} gold short",Ui.Red,18);
        SeatLine(card,$"Wages {unpaid-military:N2}   ·   Military upkeep {military:N2}   ·   Last daily close",Ui.Paper,14);
        var actions=Flow(card);
        MenuButton(actions,"Review spending",()=>GovernmentPage(15));
        var sites=Sim.State.Buildings.Values.Where(b=>b.Nation==n.Id && b.Complete && b.Health>0).ToArray();
        var markets=sites.Where(b=>b.Kind==BuildingKind.Marketplace).ToArray();
        if(markets.Length!=0)
        {
            var idle=markets.MinBy(b=>Sim.Workers(b.Id))!;
            SeatLine(card,$"{markets.Length} markets   ·   {markets.Sum(b=>Sim.Workers(b.Id))} workers   ·   Last outside sales {n.Money.LastMarketIncome:N2}",Ui.Gold);
            MenuButton(actions,"Market staffing",()=>ShowStaffing(idle,()=>ShowEconomy(ledger:true)));
        }
        else
        {
            var gate=Sim.HasAges?Sim.Availability(0,"",BuildingKind.Marketplace).Problem:null;
            SeatLine(card,gate??"No completed market. Build and staff a Marketplace to bring in outside sales.",Ui.Gold);
            if(gate!=null)
            {
                SeatLine(card,Sim.StudySummary(0),Ui.Muted,14);
                MenuButton(actions,"Study plan",()=>ShowResearch());
            }
        }
        if(Sim.HasAges && sites.FirstOrDefault(b=>b.Kind==BuildingKind.TownHall && b.Design!=null) is {} hall)
        {
            var work=Simulation.Works.First(o=>o.Study=="barter");
            var blocked=Sim.WorksProblem(0,hall,work);
            SeatLine(card,"Sell surplus firewood   ·   5 wood for 2 gold after a staffed shift."+
                (blocked==null?"":"   ·   "+blocked),Ui.Muted,14);
            MenuButton(actions,"Town Hall orders",()=>ShowDesign(hall));
        }
        var details=Ui.Column(card,4);
        var list=MenuButton(card,"Missed payments by name",()=>details.Visible=!details.Visible);
        card.MoveChild(list,details.GetIndex());
        details.Visible=false;
        foreach(var debit in missed.OrderByDescending(p=>p.Amount).Take(20))
            SeatLine(details,$"{debit.Name}   ·   {debit.Job}   ·   {debit.Amount:N2} gold",Ui.Paper,14);
        if(missed.Count>20)SeatLine(details,$"Showing the 20 largest shortfalls of {missed.Count}.",Ui.Muted,14);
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
                PayrollOrder(figures,nation,Refresh);
                ShortfallOptions(figures,nation);
                PaydayForecast(figures,nation);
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
