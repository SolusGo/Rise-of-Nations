namespace Sovereign.Core;

public sealed class RetailMarket
{
    public float TextilePrice { get; set; } = 2.2f;
    public float Sold { get; set; }
    public float Revenue { get; set; }
    public int Customers { get; set; }
}

public sealed partial class Simulation
{
    private void StaffMarkets()
    {
        if (!HasLocalInventories) return;
        foreach (var market in State.Buildings.Values.Where(b => b.Kind == BuildingKind.Marketplace && b.Complete && b.Health > 0))
            if (OnDuty(market)) market.LastStaffedDay = Day;
    }

    private void ReviewRetail(Nation faction, Citizen[] population)
    {
        if (!HasLocalInventories) return;
        var shops = State.Buildings.Values.Where(b => b.Nation == faction.Id && b.Kind == BuildingKind.Marketplace &&
            b.Complete && b.Health > 0 && (b.Retail is not null || b.LastStaffedDay > 0 && b.LastStaffedDay >= Day - 1)).ToArray();
        foreach (var site in shops)
        {
            site.Retail ??= new RetailMarket();
            var shop = site.Retail;
            float stock = LocalStock(site, Resource.Textiles);
            if (shop.Customers > 0 || stock > 0)
            {
                float target = 1.25f + Math.Min(shop.Customers, 30) * .10f + (stock < 3 ? 1.65f : 0) - Math.Min(stock, 35) * .018f;
                shop.TextilePrice = Math.Clamp(shop.TextilePrice * .80f + target * .20f, .7f, 5);
            }
            shop.Sold = shop.Revenue = 0;
            shop.Customers = 0;
        }
        if (!shops.Any(m => m.LastStaffedDay > 0 && m.LastStaffedDay >= Day - 1)) return;
        foreach (var household in population.Where(c => c.Embarked == 0 && (c.LastClothedDay == 0 || Day - c.LastClothedDay > 4))
                     .GroupBy(c => c.Household == 0 ? c.Id : c.Household))
        {
            var buyers = household.Where(c => c.Adult && c.Wealth > .30f).OrderByDescending(c => c.Wealth).ThenBy(c => c.Id).ToArray();
            if (buyers.Length == 0) continue;
            var buyer = buyers[0];
            Point home = State.Buildings.TryGetValue(buyer.Home, out var house) ? BuildingEntrance(house) : buyer.Position;
            var store = shops.Where(m => m.LastStaffedDay > 0 && m.LastStaffedDay >= Day - 1 && m.Position.DistanceTo(home) <= 30)
                .OrderBy(m => m.Position.DistanceTo(home)).ThenBy(m => m.Id).FirstOrDefault();
            if (store is null) continue;
            var trade = store.Retail!;
            trade.Customers++;
            float amount = household.Count() * .20f;
            float price = amount * trade.TextilePrice * (HasMonetaryEconomy ? faction.Money.PricePressure : 1);
            if (buyers.Sum(c => c.Wealth) < price || FactoryStock(store, Resource.Textiles) < amount ||
                TravelRoute(home, BuildingEntrance(store), faction.Id).Count == 0) continue;
            float remaining = price;
            foreach (var adult in buyers)
            {
                float contributed = Math.Min(remaining, adult.Wealth);
                adult.Wealth -= contributed;
                remaining -= contributed;
                if (remaining <= 0) break;
            }
            store.Inventory![(int)Resource.Textiles] -= amount;
            faction.Spend(Resource.Textiles, amount);
            faction.Store(Resource.Gold, price, float.PositiveInfinity);
            trade.Sold += amount;
            trade.Revenue += price;
            foreach (var resident in household) resident.LastClothedDay = Day;
        }
    }
}
