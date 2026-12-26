namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifyMarketConditions(Balance rules)
    {
        static void Check(bool ok, string reason)
        {
            if (!ok) throw new InvalidOperationException(reason);
        }
        var sim = New(rules, 42, world: new WorldSettings(LocalStores: true, MonetaryEconomy: true));
        var nation = sim.State.Nations[0];
        var people = sim.State.Citizens.Values.Where(c => c.Nation == 0).ToArray();
        var shop = sim.AddBuilding(0, BuildingKind.Marketplace, nation.Capital + new Point(10, 0), 1);
        var book = shop.Retail = new();
        var stock = shop.Inventory = new float[Nation.ResourceCount];
        int day = (int)(rules.TickRate * rules.SecondsPerDay);
        sim.State.Tick = day;
        shop.LastStaffedDay = sim.Day;
        nation.Money.BudgetDay = sim.Day;
        var buyer = people[0];
        buyer.Wealth = 9;
        buyer.Age = 30;
        var home = sim.BuildingEntrance(sim.State.Buildings[buyer.Home]);
        var stores = new MealStores();
        stores.Markets.Add((shop, sim.BuildingEntrance(shop)));
        double opening = nation.Treasury;
        sim.ReviewRetail(nation, [buyer]);
        var quote = book.Conditions!;
        Check(sim.PurchaseGrain(nation, [buyer], home, 1, stores) == 0 && quote.GrainWanted == 1 &&
            quote.ClothWanted == .2f && buyer.Wealth == 9 && nation.Treasury == opening && quote.Commission == 0,
            "An empty shop should register one funded request per good and take no money.");
        var sameStock = Load(rules, sim.Save());
        var control = sameStock.State.Buildings[shop.Id];
        control.Retail!.Conditions!.GrainWanted = control.Retail.Conditions.ClothWanted = 0;
        sim.UpdateMarketPrices(shop, book);
        sameStock.UpdateMarketPrices(control, control.Retail);
        Check(quote.GrainPrice > control.Retail.Conditions.GrainPrice && book.TextilePrice > control.Retail.TextilePrice &&
            quote.GrainWanted == 0 && quote.ClothWanted == 0, "Funded orders must affect exactly the next review.");
        float scarcity = quote.GrainPrice;
        stock[(int)Resource.Food] = 50;
        nation.Stock[(int)Resource.Food] += 50;
        sim.UpdateMarketPrices(shop, book);
        Check(quote.GrainPrice < scarcity && quote.GrainPrice > 1.2f, "Restocking should bring gradual price relief.");
        var cargo = new FreightOrder { Material = Resource.Food, Destination = shop.Id, Loaded = true, LoadedTick = day };
        sim.State.Tick += day;
        shop.LastStaffedDay = sim.Day;
        nation.Money.BudgetDay = sim.Day;
        sim.RecordMarketFreight(shop, cargo, 0, 5);
        Check(quote.FoodFreight == 0, "A rejected shipment must not add cost.");
        var withoutFreight = Load(rules, sim.Save());
        sim.RecordMarketFreight(shop, cargo, 5, 5);
        var previous = withoutFreight.State.Buildings[shop.Id];
        sim.UpdateMarketPrices(shop, book);
        withoutFreight.UpdateMarketPrices(previous, previous.Retail!);
        Check(quote.GrainPrice > previous.Retail!.Conditions!.GrainPrice && book.TextilePrice == previous.Retail.TextilePrice &&
            Math.Abs(quote.FoodFreight - rules.DailyWage / 50) < .0001f, "Freight should affect only the delivered share of its good.");

        var sellers = people.Skip(1).Take(2).ToArray();
        foreach (var clerk in sellers)
        {
            clerk.Workplace = shop.Id;
            clerk.Activity = Activity.Working;
            clerk.Position = sim.BuildingEntrance(shop);
            clerk.Wealth = 0;
        }
        Check(sim.PurchaseGrain(nation, [buyer], home, 1, stores) == 1 && quote.GrainSold == 1 &&
            Math.Abs(quote.GrainRevenue - buyer.LastBudget.Grain) < .0001f, "Sale and customer receipt must agree.");
        var snapshot = CampaignSnapshot.Capture(sim.State);
        var restored = Load(rules, sim.Save());
        foreach (var game in new[] { sim, restored })
        {
            var owner = game.State.Nations[0];
            var crew = game.State.Citizens.Values.Where(c => c.Nation == 0).ToArray();
            game.PayShopkeepers(owner, crew);
            game.PayShopkeepers(owner, crew);
            var receipts = game.InspectHouseholds(0, 0);
            float commissions = receipts.Sum(r => r.Commission);
            Check(Math.Abs(commissions - quote.GrainRevenue * SalesCommission) < .0001f &&
                sellers.All(c => Math.Abs(game.State.Citizens[c.Id].Wealth - commissions / 2) < .0001f) &&
                Math.Abs(owner.Treasury - opening - quote.GrainRevenue + commissions) < .0001 &&
                Math.Abs(9 - game.State.Citizens[buyer.Id].Wealth - quote.GrainRevenue) < .0001f,
                "Share retail proceeds exactly once and preserve buyer, merchant and treasury balances.");
        }
        Check(sim.Save() == restored.Save() && snapshot.Buildings[shop.Id].Retail!.Conditions!.Commission == 0,
            "The detached capture and mid-sale reload must be independent.");
        for (int i = 0; i < 100; i++)
        {
            quote.ClothWanted = quote.GrainWanted = 1000;
            quote.FoodFreight = quote.ClothFreight = 1;
            book.Customers = 999;
            sim.UpdateMarketPrices(shop, book);
            Check(quote.GrainPrice is >= 1.05f and <= 2.65f && book.TextilePrice is >= .7f and <= 5,
                "Sustained demand exceeded price limits.");
        }
        Console.WriteLine("Local grain and cloth orders, freight, commissions, price bounds and detached replay passed.");
    }
}
