namespace Sovereign.Core;

public sealed partial class Simulation
{
    private readonly record struct MealDraw(Point Home, Building Store, float Quantity);

    // A shortage used to exhaust shared depots in citizen enumeration order.
    // Give each home a first share, then try to redistribute unclaimed food.
    // The fraction is only a spending limit. Every meal still needs actual
    // stock and a route from that home to a store within local reach.
    private Dictionary<int, float> ServeLocalMeals(Nation nation, Citizen[] population, float size)
    {
        var groups = population.Where(c => !EatsProvisions(c)).ToLookup(MealLocation);
        int diners = groups.Sum(group => group.Count());
        var portions = new Dictionary<int, float>(groups.Count);
        if (diners == 0) return portions;
        float protectedStock = 0;
        foreach (var person in population)
            if (person.Supply is { Material: Resource.Food, Collected: false } order)
                protectedStock += order.Quantity;
        float share = Math.Clamp((nation.Amount(Resource.Food) - protectedStock) / (diners * size), 0, 1);
        List<MealDraw>? draws = share == 1 && groups.Count > 1 ? new(groups.Count) : null;
        List<(int Home, Point Source, float Need, float Given)>? pending = null;
        // Stable ties retain the old order when no household is hungry.
        foreach (var home in groups.OrderByDescending(group => group.Max(c => c.Hunger)))
        {
            Point source = State.Buildings.TryGetValue(home.Key, out var residence) ? BuildingEntrance(residence) :
                AccessiblePoint(nation.Id, nation.Capital, 6, nation.Capital + new Point(0, 5));
            float need = home.Count() * size;
            float purchased = HasMonetaryEconomy ? home.GroupBy(person => person.Household).Sum(household =>
                PurchaseGrain(nation, household, source, household.Count() * size * .30f)) : 0;
            float remaining = need * share - purchased;
            float given = purchased + (remaining > 0 ? SpendNear(nation.Id, Resource.Food, remaining, source, draws) : 0);
            portions[home.Key] = given / need;
            if (given < need - .001f)
                (pending ??= []).Add((home.Key, source, need, given));
        }
        if (pending is not null)
            foreach (var home in pending)
            {
                if (nation.Amount(Resource.Food) < .001f) break;
                float extra = draws is null
                    ? SpendNear(nation.Id, Resource.Food, home.Need - home.Given, home.Source)
                    : ReassignMeals(nation.Id, home.Source, home.Need - home.Given, draws);
                portions[home.Home] = (home.Given + extra) / home.Need;
            }
        return portions;
    }

    // An outlying household may share its only reachable depot with a
    // central household that has other options. Before serving, exchange
    // their allocations only as far as we can actually replace the food.
    // Purchases and field packs are separate from the public meal draws.
    private float ReassignMeals(int nation, Point home, float missing, List<MealDraw> draws)
    {
        float supplied = 0;
        var reachable = new Dictionary<int, bool>();
        for (int i = 0; i < draws.Count && missing - supplied > .001f; i++)
        {
            var draw = draws[i];
            if (draw.Quantity <= .001f || draw.Home == home) continue;
            if (!reachable.TryGetValue(draw.Store.Id, out bool access))
                reachable[draw.Store.Id] = access = StoreReachable(nation, home, BuildingEntrance(draw.Store), LocalReach);
            if (!access) continue;
            float replacement = SpendNear(nation, Resource.Food, Math.Min(draw.Quantity, missing - supplied), draw.Home);
            if (replacement <= 0) continue;
            draws[i] = draw with { Quantity = draw.Quantity - replacement };
            supplied += replacement;
        }
        return supplied;
    }
}
