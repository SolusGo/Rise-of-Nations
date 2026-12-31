namespace Sovereign.Core;

public sealed class TradeReceipts
{
    public float Imports { get; set; }
    public float Exports { get; set; }
    public float DomesticCost { get; set; }
    public float DomesticRevenue { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public float ImportDuties { get; set; }
}

public sealed class MonetaryAccount
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int BudgetDay { get; set; }
    public float UnitsPerGold { get; set; } = 1;
    public float PricePressure { get; set; } = 1;
    public float MoneySupply { get; set; }
    public float Issued { get; set; }
    public int LastIssueDay { get; set; }
    public int? Creditor { get; set; }
    public float Principal { get; set; }
    public float UnpaidInterest { get; set; }
    public float LastInterestPaid { get; set; }
    public float GrainVolume { get; set; }
    public float GrainRevenue { get; set; }
    public float? BasketIndex { get; set; }
    public float? PriceChange { get; set; }
    public float LastImportCost { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public TradeReceipts? Receipts { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public TradeReceipts? LastTrade { get; set; }
    // The ledger also applies to campaigns using the standard treasury.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public float MarketReserve { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int PaySaleLimit {get;set;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public PaydayNotes? Notes {get;set;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool AllowCollection {get;set;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public PaydayCollection? Collection {get;set;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool AllowNotes {get;set;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public float? TradeTaxBase {get;set;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public PaySale? LastPaySale {get;set;}
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public float MarketIncomeToday { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public float LastMarketIncome { get; set; }
    // Older standard campaigns saved zeroes in the payroll fields, even
    // on days when wages were paid. Wait for a real close before using them.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool StandardPayRecorded { get; set; }
    public float LastPayroll { get; set; }
    public float LastTax { get; set; }
    public float LastUpkeep { get; set; }
    public float? GrainPrice { get; set; }
    public float? TextilePrice { get; set; }
}

public readonly record struct TreasuryStatement(double Balance, double Received, double Spent,
    double OpenReceipts, double OpenSpending, bool Closed, bool Itemised, double WageTax,
    double OutsideSales, double Payroll, double Upkeep)
{
    public double Net => Received - Spent;
    public double OtherReceipts => Math.Max(0, Received - WageTax - OutsideSales);
    public double OtherSpending => Math.Max(0, Spent - Payroll - Upkeep);
}

public sealed partial class Simulation
{
    public bool HasMonetaryEconomy => State.World.MonetaryEconomy;

    // Keep the open day separate. Transactions after the close, including
    // interest, will enter the next statement through the usual gold counters.
    public TreasuryStatement? InspectTreasury(int viewer, int nation)
    {
        if ((uint)nation >= State.Nations.Count || viewer != -1 && viewer != nation) return null;
        var country = State.Nations[nation];
        var account = country.Money;
        const int gold = (int)Resource.Gold;
        bool closed = account.BudgetDay == Day && Day > 1;
        bool detail = closed && (HasMonetaryEconomy || account.StandardPayRecorded);
        return new TreasuryStatement(country.Treasury, closed ? country.Production[gold] : 0,
            closed ? country.Consumption[gold] : 0, country.ProducedToday[gold], country.UsedToday[gold],
            closed, detail, detail ? account.LastTax : 0, detail ? account.LastMarketIncome : 0,
            detail ? account.LastPayroll : 0, detail ? account.LastUpkeep : 0);
    }

    public string? IssueEmergencyCurrency(int nation)
    {
        if (!HasMonetaryEconomy) return "This campaign uses the standard treasury";
        var faction = State.Nations[nation];
        var account = faction.Money;
        int population = Population(nation);
        if (population == 0 || account.LastIssueDay > 0 && Day - account.LastIssueDay < 12 || account.PricePressure >= 1.45f)
            return "Issuance is unavailable while prices are under pressure or the previous issue is recent";
        float amount = Math.Clamp(population * .75f, 8, 40);
        float circulation = faction.Amount(Resource.Gold) + State.Citizens.Values.Where(person => person.Nation == nation).Sum(person => person.Wealth);
        faction.Store(Resource.Gold, amount, float.PositiveInfinity);
        account.LastIssueDay = Day;
        account.Issued += amount;
        account.PricePressure = Math.Min(2, account.PricePressure + amount / Math.Max(30, circulation) * .42f);
        Record(HistoricalEventKind.Fiscal, nation, nation, faction.Name, faction.Capital,
            $"Emergency currency issue expanded the treasury by {amount:0.#} gold-equivalent");
        return null;
    }

    public string? RequestReserveLoan(int borrower, int lender)
    {
        if (!HasMonetaryEconomy || !HasDiplomacy || !ValidParties(borrower, lender) || !KnowsNation(borrower, lender) ||
            MayFight(borrower, lender)) return "A reserve loan requires a known peaceful partner";
        const float amount = 20;
        var debtor = State.Nations[borrower];
        var creditor = State.Nations[lender];
        if (!creditor.Computer || debtor.Money.Principal + debtor.Money.UnpaidInterest > .001f ||
            creditor.Amount(Resource.Gold) < 45 || Attitude(lender, borrower).Trust < 5 ||
            creditor.Money.Creditor == borrower)
            return "No willing AI lender can fund these terms";
        creditor.Spend(Resource.Gold, amount);
        debtor.Store(Resource.Gold, amount, float.PositiveInfinity);
        debtor.Money.Creditor = lender;
        debtor.Money.Principal = amount;
        Record(HistoricalEventKind.Fiscal, borrower, borrower, debtor.Name, debtor.Capital,
            $"Borrowed {amount:0} gold-equivalent from {creditor.Name} at 0.5% daily simple interest", lender,
            witnesses: [borrower, lender]);
        return null;
    }

    public string? RepayReserveLoan(int nation)
    {
        var debtor = State.Nations[nation];
        var account = debtor.Money;
        float due = account.Principal + account.UnpaidInterest;
        if (!HasMonetaryEconomy || account.Creditor is not int lender || due <= 0)
            return "There is no outstanding reserve loan";
        if (debtor.Amount(Resource.Gold) < due) return "The treasury cannot repay the loan in full";
        debtor.Spend(Resource.Gold, due);
        State.Nations[lender].Store(Resource.Gold, due, float.PositiveInfinity);
        account.Principal = account.UnpaidInterest = 0;
        account.Creditor = null;
        Record(HistoricalEventKind.Fiscal, nation, nation, debtor.Name, debtor.Capital, "Paid the reserve loan and accrued interest", lender,
            witnesses: [nation, lender]);
        return null;
    }

    // Old campaigns only stored the most recent delivery on each treaty. Carry that day's
    // paid receipts forward once, before the treaty can change or receive another load.
    private TradeReceipts ReadReceipts(Nation nation, int day)
    {
        var account = nation.Money;
        if (account.Receipts is not null) return account.Receipts;
        var book = new TradeReceipts();
        if (day > 0)
            foreach (var treaty in State.Treaties.Values)
            {
                if (!IsSupplyTreaty(treaty.Kind) || treaty.LastDeliveryDay != day) continue;
                if (treaty.Proposer == nation.Id)
                {
                    book.Imports += treaty.NetPrice;
                    book.ImportDuties += treaty.Tribute - treaty.NetPrice;
                }
                if (treaty.Receiver == nation.Id) book.Exports += treaty.NetPrice;
            }
        book.DomesticCost = book.Imports * account.UnitsPerGold;
        book.DomesticRevenue = book.Exports * account.UnitsPerGold;
        return account.Receipts = book;
    }

    private void PayForShipment(Treaty treaty)
    {
        var buyer = State.Nations[treaty.Proposer];
        var seller = State.Nations[treaty.Receiver];
        float gold = treaty.NetPrice;
        if (gold <= 0) return;
        float duty = treaty.Tribute - gold;
        treaty.DutiesRetained += duty;
        buyer.Spend(Resource.Gold, treaty.BalanceDue);
        treaty.AdvancePayment=0;treaty.BondDay=0;treaty.DepositDay=0;
        seller.Store(Resource.Gold, gold, float.PositiveInfinity);
        if (!HasMonetaryEconomy) return;
        var imports = ReadReceipts(buyer, Day);
        var exports = ReadReceipts(seller, Day);
        imports.Imports += gold;
        imports.ImportDuties += duty;
        imports.DomesticCost += gold * buyer.Money.UnitsPerGold;
        exports.Exports += gold;
        exports.DomesticRevenue += gold * seller.Money.UnitsPerGold;
    }

    private void ReviewMoney(Nation faction, Citizen[] people, float dinnerCoverage, List<Building> sites)
    {
        var account = faction.Money;
        var retail = sites.Where(site => site.Nation == faction.Id && site.Complete && site.Health > 0 && site.Retail is not null)
            .Select(site => site.Retail!).ToArray();
        float textileUnits = retail.Sum(shop => shop.Sold);
        float grainPrice = account.GrainVolume > .001f ? account.GrainRevenue / account.GrainVolume : 0;
        float textilePrice = textileUnits > .001f ? retail.Sum(shop => shop.Revenue) / textileUnits : 0;
        float? lastGrain = account.GrainPrice, lastCloth = account.TextilePrice;
        account.GrainPrice = grainPrice > 0 ? grainPrice : null;
        account.TextilePrice = textilePrice > 0 ? textilePrice : null;
        float? previous = account.BasketIndex;
        account.BasketIndex = grainPrice > 0 && textilePrice > 0 ? 100 * (.8f * grainPrice / 1.5f + .2f * textilePrice / 2.2f) : null;
        account.PriceChange = previous > 0 && account.BasketIndex.HasValue ? (account.BasketIndex.Value / previous.Value - 1) * 100 : null;
        if (account.PriceChange is float change && Math.Abs(change) >= 5 && lastGrain.HasValue && lastCloth.HasValue)
            Record(HistoricalEventKind.MarketPrices, faction.Id, faction.Id, faction.Name, faction.Capital,
                $"Basket {change:+0.0;-0.0}% since yesterday. Grain {lastGrain:0.00} → {grainPrice:0.00} (80% weight). " +
                $"Textiles {lastCloth:0.00} → {textilePrice:0.00} (20% weight).", value: change);
        account.MoneySupply = faction.Amount(Resource.Gold) + people.Sum(person => person.Wealth);
        float priceTarget = 1 + Math.Clamp((account.PricePressure - 1) * .7f - .015f, 0, 1);
        account.PricePressure += (priceTarget - account.PricePressure) * .25f;
        var trade = ReadReceipts(faction, Day - 1);
        account.LastTrade = trade;
        account.Receipts = new TradeReceipts();
        account.LastImportCost = trade.Imports;
        float reserves = faction.Amount(Resource.Gold) / Math.Max(1, people.Length * Rules.DailyWage);
        float reservePressure = Math.Clamp((3 - reserves) * .008f, -.025f, .024f);
        float exchangeTarget = account.PricePressure + reservePressure + Math.Clamp((trade.Imports - trade.Exports) / 40, -.20f, .30f);
        account.UnitsPerGold = Math.Clamp(account.UnitsPerGold + Math.Clamp(exchangeTarget - account.UnitsPerGold, -.025f, .025f), .5f, 3);
        account.LastInterestPaid = 0;
        if (account.Creditor is int lender)
        {
            float due = account.Principal * .005f + account.UnpaidInterest;
            float payment = Math.Min(Math.Max(0, faction.Amount(Resource.Gold) - 4), due);
            faction.Spend(Resource.Gold, payment);
            State.Nations[lender].Store(Resource.Gold, payment, float.PositiveInfinity);
            account.LastInterestPaid = payment;
            account.UnpaidInterest = due - payment;
        }
        if (!faction.Computer || people.Length == 0) return;
        if (account.Principal > 0 && faction.Amount(Resource.Gold) > account.Principal + account.UnpaidInterest + 35)
            RepayReserveLoan(faction.Id);
        if (faction.Amount(Resource.Gold) >= 8 || dinnerCoverage < .9f) return;
        if (faction.Strategy?.Partner is int partner && RequestReserveLoan(faction.Id, partner) is null) return;
        IssueEmergencyCurrency(faction.Id);
    }

    private float PurchaseGrain(Nation faction, IEnumerable<Citizen> household, Point home, float amount, MealStores stores)
    {
        if (amount <= 0) return 0;
        var buyers = stores.Buyers;
        PayingAdults(household, .10f, buyers);
        if (buyers.Count == 0) return 0;
        var offers = stores.Grain;
        offers.Clear();
        foreach (var (site, door) in stores.Markets)
        {
            if (site.Kind != BuildingKind.Marketplace || site.LastStaffedDay <= 0 || site.LastStaffedDay < Day - 1) continue;
            float distance = site.Position.DistanceTo(home);
            if (distance > 24) continue;
            float stock = FactoryStock(site, Resource.Food);
            offers.Add((site, door, GrainAsk(faction, stock, site.Retail), distance));
        }
        offers.Sort(static (a, b) => CompareOffers(a.Price, a.Distance, a.Site.Id, b.Price, b.Distance, b.Site.Id));
        float purchased = 0;
        foreach (var (market, entrance, price, _) in offers)
        {
            float funds = buyers.Sum(b => b.Wealth);
            if (funds <= .0001f || amount - purchased <= .0001f) break;
            float available = FactoryStock(market, Resource.Food);
            if (price <= 0 || available <= .001f || !CanShop(home,entrance,faction.Id)) continue;
            float bought = Math.Min(amount - purchased, Math.Min(available, funds / price));
            float cost = CollectPayment(buyers, bought * price, Resource.Food);
            market.Inventory![(int)Resource.Food] -= bought;
            faction.Spend(Resource.Food, bought);
            faction.Store(Resource.Gold, cost, float.PositiveInfinity);
            faction.Money.GrainVolume += bought;
            faction.Money.GrainRevenue += cost;
            var conditions = (market.Retail ??= new()).Conditions ??= new();
            conditions.GrainSold += bought;
            conditions.GrainRevenue += cost;
            purchased += bought;
        }
        if (amount - purchased > .0001f && offers.Count > 0)
        {
            float cash = buyers.Sum(b => b.Wealth);
            if (cash > .0001f)
                foreach (var offer in offers)
                {
                    if (offer.Price <= 0 || !CanShop(home,offer.Door,faction.Id)) continue;
                    var quote = (offer.Site.Retail ??= new()).Conditions ??= new();
                    quote.GrainWanted += Math.Min(amount - purchased, cash / offer.Price);
                    break;
                }
        }
        return purchased;
    }
}
