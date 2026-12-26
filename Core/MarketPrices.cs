namespace Sovereign.Core;

// A landed cost is an estimate in base gold per unit. Wages have their
// own payroll entry. Posting a price never debits a second freight fee.
public sealed class MarketConditions
{
    public float GrainPrice { get; set; }
    public float GrainSold { get; set; }
    public float GrainRevenue { get; set; }
    public float GrainWanted { get; set; }
    public float ClothWanted { get; set; }
    public float FoodFreight { get; set; }
    public float ClothFreight { get; set; }
    public float Commission { get; set; }
}

public sealed partial class Simulation
{
    public const float SalesCommission = .03f;

    private void RecordMarketFreight(Building store, FreightOrder order, float delivered, float load)
    {
        if (!HasLocalInventories || store.Kind != BuildingKind.Marketplace || delivered <= 0 || load <= 0 ||
            order.Material is not (Resource.Food or Resource.Textiles) || order.Destination != store.Id ||
            order.LoadedTick <= 0 || order.LoadedTick > Tick) return;
        var market = (store.Retail ??= new()).Conditions ??= new();
        float days = (Tick - order.LoadedTick) / (Rules.TickRate * Rules.SecondsPerDay);
        float unitCost = Math.Clamp(days * Rules.DailyWage / load, 0, 1);
        // A partial unloading updates only its share of the receiving stock.
        float weight = delivered / Math.Max(delivered, LocalStock(store, order.Material));
        if (order.Material == Resource.Food) market.FoodFreight += (unitCost - market.FoodFreight) * weight;
        else market.ClothFreight += (unitCost - market.ClothFreight) * weight;
    }

    private void UpdateMarketPrices(Building site, RetailMarket shop)
    {
        var market = shop.Conditions ??= new();
        float cloth = FactoryStock(site, Resource.Textiles);
        if (shop.Customers > 0 || cloth > 0 || market.ClothWanted > 0)
        {
            var mill = Rules.Buildings[BuildingKind.TextileMill].Recipe!;
            float labour = Rules.DailyWage * mill.Work / (Rules.SecondsPerDay * mill.Output);
            float target = 1.25f + Math.Min(shop.Customers, 30) * .10f + (cloth < 3 ? 1.65f : 0) -
                Math.Min(cloth, 35) * .018f + Math.Min(market.ClothWanted, 5) * .10f + labour + market.ClothFreight;
            shop.TextilePrice = Math.Clamp(shop.TextilePrice * .8f + target * .2f, .7f, 5);
        }
        if (HasMonetaryEconomy)
        {
            float food = FactoryStock(site, Resource.Food);
            float labour = Rules.DailyWage * Rules.GatherSeconds / (Rules.SecondsPerDay * Rules.GatherLoads[Resource.Food]);
            float target = 1.45f + labour + market.FoodFreight + (food < 3 ? .35f : 0) -
                Math.Min(food, 60) * .004f + Math.Min(market.GrainWanted, 6) * .09f +
                Math.Min(market.GrainSold, 12) * .01f;
            float prior = market.GrainPrice > 0 ? market.GrainPrice : food < 3 ? 1.85f : 1.5f;
            market.GrainPrice = Math.Clamp(.8f * prior + .2f * target, 1.05f, 2.65f);
        }
        market.GrainWanted = market.ClothWanted = market.GrainRevenue = market.GrainSold = market.Commission = 0;
        shop.Sold = shop.Revenue = shop.TapestryRevenue = 0;
        shop.Customers = 0;
    }

    // Split a share of settled receipts among the staff physically working
    // the counter. Pay after shopping so commissions cannot buy today's goods.
    private void PayShopkeepers(Nation nation, Citizen[] population)
    {
        var staff = population.Where(c => c.Workplace > 0 && c.Activity == Activity.Working && c.Embarked == 0 &&
            c.Unit is null && !c.Reserved && c.StrikeUntilDay <= Day &&
            State.Buildings.TryGetValue(c.Workplace, out var place) && place.Nation == nation.Id &&
            place.Kind == BuildingKind.Marketplace && place.Complete && place.Health > 0 &&
            c.Position.DistanceTo(place.Position) <= Rules.Buildings[place.Kind].Radius + 1.5f).GroupBy(c => c.Workplace);
        foreach (var shifts in staff)
        {
            var shop = State.Buildings[shifts.Key].Retail;
            if (shop?.Conditions is not { Commission: 0 } market) continue;
            float share = Math.Min(nation.Amount(Resource.Gold), (shop.Revenue + market.GrainRevenue +
                shop.TapestryRevenue) * SalesCommission);
            if (share <= 0) continue;
            nation.Spend(Resource.Gold, share);
            market.Commission = share;
            int left = shifts.Count();
            float remaining = share;
            foreach (var seller in shifts)
            {
                float amount = remaining / left--;
                seller.Wealth += amount;
                seller.LastBudget = seller.LastBudget with { Nation = seller.Nation, Commission = amount };
                remaining -= amount;
            }
        }
    }
}
