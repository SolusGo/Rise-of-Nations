namespace Sovereign.Core;

public sealed class RetailMarket
{
    public float TextilePrice { get; set; } = 2.2f;
    public float Sold { get; set; }
    public float Revenue { get; set; }
    public int Customers { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public float TapestryRevenue { get; set; }
}

public sealed partial class Simulation
{
    // Outside customers pay for merchant labour while the treasury builds
    // a working reserve. Domestic sales and treaty transfers never use this
    // allowance. A market cannot sell its own receipts back to the state.
    private float MarketReserve(int population) =>
        Math.Max(600, CampaignDate.DaysPerYear * Rules.DailyWage * population);

    public float MarketReserve(Nation nation) => nation.Money.MarketReserve > 0
        ? nation.Money.MarketReserve : MarketReserve(Population(nation.Id));

    public float MarketRate(Nation nation) => (float)Math.Clamp(4 * (1 - nation.Treasury / MarketReserve(nation)), 0, 1);

    internal void EarnMarketIncome(Nation nation, float work)
    {
        if (nation.Money.MarketReserve <= 0) nation.Money.MarketReserve = MarketReserve(Population(nation.Id));
        double room = nation.Money.MarketReserve - nation.Treasury;
        if (room <= 0 || work <= 0) return;
        float earned = (float)Math.Min(room, work * MarketRate(nation));
        nation.Money.MarketIncomeToday += nation.Store(Resource.Gold, earned, float.PositiveInfinity);
    }

    // One trip per request. The next decision can use the hauler elsewhere
    // if food or industry needs attention or the market has lost its staff.
    private void SupplyTextileShops(Nation nation, Building[] sites, Citizen[] people)
    {
        if (!nation.Computer || !HasLocalInventories || nation.Amount(Resource.Textiles) < 1 ||
            FoodPressure(nation, people.Length)) return;
        const Resource cloth = Resource.Textiles;
        float target = Math.Min(70, 8 + people.Length * .2f);
        foreach (var shop in sites.Where(b => b.Kind == BuildingKind.Marketplace && b.Complete && b.Health > 0 &&
                     b.Retail is { Customers: > 0 } && b.LastStaffedDay >= Day - 1 && LocalStock(b, cloth) < target - .5f)
                     .OrderBy(b => LocalStock(b, cloth)).ThenBy(b => b.Id))
        {
            if (people.Any(c => c.Freight is { Material: cloth } delivery && delivery.Destination == shop.Id))
                continue;
            foreach (var mill in sites.Where(b => b.Kind == BuildingKind.TextileMill && b.Complete && b.Health > 0 &&
                         LocalStock(b, cloth) - ReservedAt(b.Id, cloth) >= 1)
                         .OrderBy(b => b.Position.DistanceTo(shop.Position)).ThenBy(b => b.Id))
            {
                var carrier = IndustrialHauler(nation, people, mill, shop);
                if (carrier is null || TravelRoute(carrier.Position, Entrance(mill, carrier.Id), nation.Id).Count == 0 ||
                    AssignFreight(nation.Id, [carrier.Id], mill.Id, shop.Id, cloth, 0, target) == 0) continue;
                carrier.Freight!.RetailDelivery = true;
                return;
            }
        }
    }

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
            shop.Sold = shop.Revenue = shop.TapestryRevenue = 0;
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
        FurnishHomes(faction, population, shops);
    }

    public const float TapestryCloth = 2.5f;
    public int TapestryDays(Building house) => house.TapestryDay == 0 ? 0 :
        Math.Max(0, CampaignDate.DaysPerYear - (Day - house.TapestryDay));

    // A staffed market can finish one commission after clothing sales.
    // Receipts are separate so the price of necessities remains comparable.
    private void FurnishHomes(Nation nation, Citizen[] people, Building[] shops)
    {
        if (nation.MealCoverage < .99f || PolicyActive(nation.Id, CivicPolicy.Rationing) ||
            nation.Amount(Resource.Textiles) < TapestryCloth + 3) return;
        var eligible = shops.Where(s => s.LastStaffedDay > 0 && s.LastStaffedDay >= Day - 1 &&
            FactoryStock(s, Resource.Textiles) >= TapestryCloth + 3).ToArray();
        if (eligible.Length == 0) return;
        int left = eligible.Length;
        float pressure = HasMonetaryEconomy ? nation.Money.PricePressure : 1;
        foreach (var group in people.Where(p => p.Home != 0 && p.Embarked == 0).GroupBy(p => p.Home))
        {
            if (!State.Buildings.TryGetValue(group.Key, out var house) || house.Nation != nation.Id ||
                house.Kind != BuildingKind.House || !house.Complete || house.Health <= 0 || TapestryDays(house) > 0 ||
                group.Any(p => p.Hunger > 0 || p.LastClothedDay == 0 || Day - p.LastClothedDay > 4)) continue;
            var buyer = group.Where(p => p.Adult).OrderByDescending(p => p.Wealth).ThenBy(p => p.Id).FirstOrDefault();
            if (buyer is null) continue;
            Point door = BuildingEntrance(house);
            foreach (var shop in eligible.Where(b => b.Retail!.TapestryRevenue == 0 && b.Position.DistanceTo(door) <= 30)
                         .OrderBy(b => b.Position.DistanceTo(door)).ThenBy(b => b.Id))
            {
                var market = shop.Retail!;
                float price = (TapestryCloth * market.TextilePrice + 1.5f) * pressure;
                if (buyer.Wealth < price + 4 * Rules.DailyWage * pressure ||
                    TravelRoute(door, BuildingEntrance(shop), nation.Id).Count == 0) continue;
                buyer.Wealth -= price;
                nation.Store(Resource.Gold, price, float.PositiveInfinity);
                shop.Inventory![(int)Resource.Textiles] -= TapestryCloth;
                nation.Spend(Resource.Textiles, TapestryCloth);
                house.TapestryDay = Day;
                market.TapestryRevenue = price;
                if (--left == 0) return;
                break;
            }
        }
    }
}
