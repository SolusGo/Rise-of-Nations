namespace Sovereign.Core;

public sealed class RetailMarket
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public MarketConditions? Conditions { get; set; }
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

    private static float UnfilledOrders(Building market, Resource material) => material switch
    {
        Resource.Food => market.Retail?.Conditions?.GrainWanted ?? 0,
        Resource.Textiles => market.Retail?.Conditions?.ClothWanted ?? 0,
        _ => 0
    };

    // A single local trip can fill an affordable grain order without
    // competing with emergency meals or sending a cart across the map.
    private bool SupplyGrainShops(Nation nation, Building[] sites, Citizen[] people)
    {
        const Resource food = Resource.Food;
        if (!HasLocalInventories || !HasMonetaryEconomy || !nation.Computer || nation.MealCoverage < .999f ||
            FoodPressure(nation, people.Length) || people.Any(c => c.Freight is { RetailDelivery: true, Material: food }))
            return false;
        foreach (var shop in sites.Where(b => b.Kind == BuildingKind.Marketplace && b.Complete && b.Health > 0 &&
                     b.Nation == nation.Id && b.LastStaffedDay > 0 && b.LastStaffedDay >= Day - 1 &&
                     UnfilledOrders(b, food) >= 1 && LocalStock(b, food) < 10)
                 .OrderByDescending(b => UnfilledOrders(b, food)).ThenBy(b => b.Id))
        {
            if (people.Any(p => p.Freight is { Material: food } shipment && shipment.Destination == shop.Id)) continue;
            float target = Math.Min(20, Math.Max(4, 2 * UnfilledOrders(shop, food)));
            if (LocalStock(shop, food) >= target - .5f) continue;
            foreach (var source in sites.Where(s => s.Nation == nation.Id && s.Health > 0 && s.Complete &&
                         s.Kind is BuildingKind.Farmhouse or BuildingKind.Warehouse or BuildingKind.TownHall &&
                         s.Position.DistanceTo(shop.Position) <= LocalReach && LocalStock(s, food) >= 25)
                     .OrderBy(s => s.Position.DistanceTo(shop.Position)).ThenBy(s => s.Id))
            {
                float reserve = Math.Max(24, LocalStock(source, food) * .75f);
                if (FactoryStock(source, food) < reserve + 1 ||
                    !StoreReachable(nation.Id, BuildingEntrance(source), BuildingEntrance(shop), LocalReach)) continue;
                var carrier = IndustrialHauler(nation, people, source, shop);
                if (carrier is null || carrier.PendingTasks is { Count: > 0 } || carrier.IslandCamp > 0 ||
                    carrier.Court is not null || carrier.AgentMission != 0 ||
                    TravelRoute(carrier.Position, Entrance(source, carrier.Id), nation.Id).Count == 0 ||
                    AssignFreight(nation.Id, [carrier.Id], source.Id, shop.Id, food, reserve, target) != 1) continue;
                carrier.Freight!.RetailDelivery = true;
                return true;
            }
        }
        return false;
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

    // A missing household ID in a legacy save means that individual's own
    // account. It must not group all unrelated residents of a town hall.
    private static (bool Individual, int Id) HouseholdAccount(Citizen person) =>
        person.Household == 0 ? (true, person.Id) : (false, person.Household);

    private static int CompareOffers(float price, float distance, int id, float otherPrice, float otherDistance, int otherId)
    {
        int result = price.CompareTo(otherPrice);
        if (result == 0) result = distance.CompareTo(otherDistance);
        return result == 0 ? id.CompareTo(otherId) : result;
    }

    public static float GrainAsk(Nation nation, float unreservedStock, RetailMarket? shop = null) =>
        (shop?.Conditions is { GrainPrice: > 0 } market ? market.GrainPrice :
            unreservedStock < 3 ? 1.85f : 1.5f) * nation.Money.PricePressure;

    public float TextileAsk(Nation nation, RetailMarket market) =>
        market.TextilePrice * (HasMonetaryEconomy ? nation.Money.PricePressure : 1);

    // Reuse the buyer list within one shopping pass. Wealth may change
    // on every sale, so rebuild the order for each household and product.
    private static void PayingAdults(IEnumerable<Citizen> household, float threshold, List<Citizen> buyers)
    {
        buyers.Clear();
        foreach (var member in household)
            if (member.Adult && member.Wealth > threshold) buyers.Add(member);
        if (buyers.Count > 1)
            buyers.Sort(static (a, b) =>
            {
                int wealth = b.Wealth.CompareTo(a.Wealth);
                return wealth != 0 ? wealth : a.Id.CompareTo(b.Id);
            });
    }

    private static float CollectPayment(List<Citizen> buyers, float price, Resource material)
    {
        float remaining = price;
        foreach (var adult in buyers)
        {
            float contributed = Math.Min(remaining, adult.Wealth);
            adult.Wealth -= contributed;
            if (contributed > 0)
            {
                var book = adult.LastBudget;
                adult.LastBudget = material == Resource.Food
                    ? book with { Nation = adult.Nation, Grain = book.Grain + contributed }
                    : book with { Nation = adult.Nation, Clothes = book.Clothes + contributed };
            }
            remaining -= contributed;
            if (remaining <= 0) break;
        }
        return price - remaining;
    }

    private void ReviewRetail(Nation faction, Citizen[] population, IEnumerable<Building>? sites = null,
        DailyGroups? groups = null)
    {
        if (!HasLocalInventories) return;
        var shops = (sites ?? State.Buildings.Values).Where(b => b.Nation == faction.Id && b.Kind == BuildingKind.Marketplace &&
            b.Complete && b.Health > 0 && (b.Retail is not null || b.LastStaffedDay > 0 && b.LastStaffedDay >= Day - 1)).ToArray();
        foreach (var site in shops)
        {
            UpdateMarketPrices(site, site.Retail ??= new RetailMarket());
        }
        if (!shops.Any(m => m.LastStaffedDay > 0 && m.LastStaffedDay >= Day - 1)) return;
        var offers = new List<(Building Site, float Price, float Distance)>(shops.Length);
        var buyers = new List<Citizen>();
        var due = new List<Citizen>();
        // Match GroupBy's first-seen order, reusing the census workspace.
        // Legacy personal accounts must stay separate even when a household
        // happens to have the same number as the individual.
        groups ??= new();
        groups.Clear();
        foreach (var member in population)
        {
            if (member.Embarked != 0) continue;
            var account = HouseholdAccount(member);
            if (account.Id < 0)
            {
                // Only non-negative IDs can safely use the sign bit as a tag.
                // Preserve the original tuple semantics on unusual old saves.
                groups.Clear();
                foreach (var family in population.Where(c => c.Embarked == 0).GroupBy(HouseholdAccount))
                {
                    int key = groups.Count;
                    foreach (var person in family) groups.Add(key, person);
                }
                break;
            }
            groups.Add(account.Individual ? ~account.Id : account.Id, member);
        }
        for (int i = 0; i < groups.Count; i++)
        {
            var household = groups[i];
            // A parent can buy a child's clothing even if the parent was
            // clothed yesterday. Only the people due receive the goods.
            due.Clear();
            foreach (var member in household)
                if (member.LastClothedDay == 0 || Day - member.LastClothedDay > 4) due.Add(member);
            if (due.Count == 0) continue;
            PayingAdults(household, .30f, buyers);
            if (buyers.Count == 0) continue;
            var buyer = buyers[0];
            Point home = State.Buildings.TryGetValue(buyer.Home, out var house) ? BuildingEntrance(house) : buyer.Position;
            float amount = due.Count * .20f;
            float budget = buyers.Sum(c => c.Wealth);
            Building? unfilled = null;
            offers.Clear();
            foreach (var site in shops)
            {
                if (site.LastStaffedDay <= 0 || site.LastStaffedDay < Day - 1) continue;
                float distance = site.Position.DistanceTo(home);
                if (distance > 30) continue;
                float quote = amount * TextileAsk(faction, site.Retail!);
                if (quote <= budget)
                    offers.Add((site, quote, distance));
            }
            offers.Sort(static (a, b) => CompareOffers(a.Price, a.Distance, a.Site.Id, b.Price, b.Distance, b.Site.Id));
            foreach (var (store, quote, _) in offers)
            {
                bool available = FactoryStock(store, Resource.Textiles) >= amount;
                if (!available && unfilled is not null || !CanShop(home,BuildingEntrance(store),faction.Id)) continue;
                if (!available)
                {
                    unfilled = store;
                    continue;
                }
                float price = CollectPayment(buyers, quote, Resource.Textiles);
                store.Inventory![(int)Resource.Textiles] -= amount;
                faction.Spend(Resource.Textiles, amount);
                faction.Store(Resource.Gold, price, float.PositiveInfinity);
                store.Retail!.Sold += amount;
                store.Retail.Revenue += price;
                foreach (var resident in due) resident.LastClothedDay = Day;
                store.Retail.Customers++;
                unfilled = null;
                break;
            }
            // Count a funded request once, only if no seller fulfilled it.
            if (unfilled is not null)
            {
                unfilled.Retail!.Customers++;
                unfilled.Retail.Conditions!.ClothWanted += amount;
            }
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
                    !CanShop(door,BuildingEntrance(shop),nation.Id)) continue;
                buyer.Wealth -= price;
                buyer.LastBudget = buyer.LastBudget with { Nation = buyer.Nation, Furnishings = buyer.LastBudget.Furnishings + price };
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
