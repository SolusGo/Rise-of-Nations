namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifyHouseholdMarkets(Balance rules)
    {
        var sim = New(rules, 42, world: new WorldSettings(LocalStores: true, MonetaryEconomy: true));
        var nation = sim.State.Nations[0];
        var citizens = sim.State.Citizens.Values.Where(c => c.Nation == 0).ToArray();
        var house = sim.State.Buildings[citizens[0].Home];
        var origin = sim.BuildingEntrance(house);
        var near = sim.AddBuilding(0, BuildingKind.Marketplace, nation.Capital + new Point(10, 0), 1);
        var far = sim.AddBuilding(0, BuildingKind.Marketplace, nation.Capital + new Point(-16, 0), 1);
        var sources = new MealStores();
        foreach (var site in new[] { near, far })
        {
            site.Inventory = new float[Nation.ResourceCount];
            site.LastStaffedDay = sim.Day;
            site.Retail = new RetailMarket();
            sources.Sources.Add((site, sim.BuildingEntrance(site)));
        }
        var adults = citizens.Take(2).ToArray();
        foreach (var c in citizens) { c.Wealth = 0; c.LastClothedDay = sim.Day; }
        if (HouseholdAccount(new Citizen { Id = 3 }) == HouseholdAccount(new Citizen { Household = 3 }) ||
            HouseholdAccount(new Citizen { Id = 3 }) == HouseholdAccount(new Citizen { Id = 4 }))
            throw new InvalidOperationException("Unrelated residents shared a legacy account.");
        foreach (var member in adults) { member.Wealth = .8f; member.Household = 9; }
        const int food = (int)Resource.Food, cloth = (int)Resource.Textiles;
        near.Inventory![food] = 1;
        far.Inventory![food] = 5;
        nation.Stock[food] += 6;
        double gold = nation.Treasury;
        float stock = nation.Amount(Resource.Food);
        float bought = sim.PurchaseGrain(nation, adults, origin, 1, sources);
        if (bought != 1 || near.Inventory[food] != 1 || far.Inventory[food] != 4 ||
            Math.Abs(adults.Sum(p => p.Wealth) - .1f) > .0001f || nation.Money.GrainRevenue != 1.5f ||
            Math.Abs(nation.Treasury - gold - 1.5) > .0001 || nation.Amount(Resource.Food) != stock - 1)
            throw new InvalidOperationException("Two earners should share payment at the cheaper reachable seller.");
        foreach (var member in adults) member.Wealth = 10;
        citizens[2].Supply = new SupplyAssignment { Source = far.Id, Material = Resource.Food, Quantity = 3.5f };
        bought = sim.PurchaseGrain(nation, adults, origin, 3, sources);
        if (bought != 1.5f || near.Inventory[food] != 0 || far.Inventory[food] != 3.5f)
            throw new InvalidOperationException("Partial sales must leave construction stock reserved.");
        citizens[2].Supply = null;
        far.LastStaffedDay = 0;
        if (sim.PurchaseGrain(nation, adults, origin, 1, sources) != 0)
            throw new InvalidOperationException("A closed seller traded grain.");
        far.LastStaffedDay = sim.Day;
        near.Inventory[cloth] = .1f;
        far.Inventory[cloth] = 2;
        nation.Stock[cloth] = 2.1f;
        foreach (var member in adults) member.LastClothedDay = 0;
        var copy = Load(rules, sim.Save());
        foreach (var game in new[] { sim, copy })
        {
            var world = game.State;
            game.ReviewRetail(world.Nations[0], world.Citizens.Values.Where(c => c.Nation == 0).ToArray());
            if (world.Buildings[near.Id].Retail!.Customers != 0 ||
                world.Buildings[far.Id].Retail is not { Sold: .4f, Customers: 1 } ||
                world.Citizens[adults[0].Id].LastClothedDay != game.Day ||
                world.Citizens[adults[1].Id].LastClothedDay != game.Day)
                throw new InvalidOperationException("An empty first seller stopped a household clothing order.");
        }
        if (sim.Save() != copy.Save()) throw new InvalidOperationException("Household purchases diverged after a reload.");
    }
}
