namespace Sovereign.Core;

public sealed partial class Simulation
{
    private readonly record struct MealDraw(Point Home, Building Store, float Quantity);

    // During one nation's meal pass food can only leave the stores. Cache
    // the possible sources and their doors, never the available quantities.
    private sealed class MealStores
    {
        public float Buffer;
        public readonly List<(Building Site, Point Door)> Sources = [];
        public readonly List<(Building Site, Point Door)> Markets = [];
        public readonly List<(Building Site, Point Door, float Distance)> Nearby = [];
        public readonly List<(Building Site, Point Door, float Price, float Distance)> Grain = [];
        public readonly List<Citizen> Buyers = [];
    }

    private IEnumerable<Building> MealStoresNear(int nation, Point home, MealStores stores)
    {
        var candidates = stores.Nearby;
        candidates.Clear();
        foreach (var (site, door) in stores.Sources)
        {
            float stock = LocalStock(site, Resource.Food);
            if (stock <= .001f) continue;
            float distance = home.DistanceTo(door);
            if (distance > LocalReach) continue;
            // Leave a few days at peripheral depots for families with fewer
            // choices. The buffer changes preference, never eligibility.
            if (stock < stores.Buffer) distance += LocalReach * (1 - stock / stores.Buffer);
            candidates.Add((site, door, distance));
        }
        candidates.Sort(static (a, b) =>
        {
            int order = a.Distance.CompareTo(b.Distance);
            return order != 0 ? order : a.Site.Id.CompareTo(b.Site.Id);
        });
        foreach (var candidate in candidates)
            if (StoreReachable(nation, home, candidate.Door, LocalReach)) yield return candidate.Site;
    }

    // A shortage used to exhaust shared depots in citizen enumeration order.
    // Give each home a first share, then try to redistribute unclaimed food.
    // The fraction is only a spending limit. Every meal still needs actual
    // stock and a route from that home to a store within local reach.
    private Dictionary<int, float> ServeLocalMeals(Nation nation, Citizen[] population, float size, IEnumerable<Building>? sites = null)
    {
        var groups = population.Where(c => !EatsProvisions(c)).ToLookup(MealLocation);
        int diners = groups.Sum(group => group.Count());
        var portions = new Dictionary<int, float>(groups.Count);
        if (diners == 0) return portions;
        var stores = new MealStores();
        foreach (var site in (sites ?? State.Buildings.Values))
        {
            if (site.Nation != nation.Id) continue;
            if (LocalStock(site, Resource.Food) > .001f && DepotCapacity(site, Resource.Food) > 0)
                stores.Sources.Add((site, BuildingEntrance(site)));
            // Empty shops can receive an order, never a sale.
            if (HasMonetaryEconomy && site.Kind == BuildingKind.Marketplace && site.Health > 0 && site.Complete &&
                site.LastStaffedDay > 0 && site.LastStaffedDay >= Day - 1)
                stores.Markets.Add((site, BuildingEntrance(site)));
        }
        if (HasFood && FoodPlan(nation.Id).Distribute && FoodPlan(nation.Id).Automation &&
            !nation.Administration.Paused && stores.Sources.Count > 1)
            stores.Buffer = Math.Min(60, 4 * diners * size / stores.Sources.Count);
        float floor = LockedReserve(nation.Id);
        float protectedStock = floor;
        foreach (var person in population)
            if (person.Supply is { Material: Resource.Food, Collected: false } order)
                protectedStock += order.Quantity;
        float share = Math.Clamp((nation.Amount(Resource.Food) - protectedStock) / (diners * size), 0, 1);
        var mode = HasFood ? FoodPlan(nation.Id).Distribution : FoodDistribution.Balanced;
        var split = share < 1 && SplitMeals(nation.Id)
            ? MealShares(diners, groups.Sum(g => g.Count(c => Favoured(c, mode))), share)
            : (Regular: share, Priority: share);
        List<MealDraw>? draws = (share == 1 || HasFood && share > 0) && groups.Count > 1 ? new(groups.Count) : null;
        List<(int Home, Point Source, float Need, float Given)>? pending = null;
        // Stable ties retain the old order when no household is hungry.
        foreach (var home in groups.OrderByDescending(group => group.Max(c => c.Hunger)))
        {
            Point source = State.Buildings.TryGetValue(home.Key, out var residence) ? BuildingEntrance(residence) :
                AccessiblePoint(nation.Id, nation.Capital, 6, nation.Capital + new Point(0, 5));
            float need = home.Count() * size;
            float target = split.Regular == split.Priority ? share :
                split.Regular + (split.Priority - split.Regular) * home.Count(c => Favoured(c, mode)) / home.Count();
            float purchased = HasMonetaryEconomy && stores.Markets.Count > 0
                ? PurchaseForHome(nation, home, source, HasFood ? size * Math.Min(1, target / .30f) : size, stores) : 0;
            float remaining = need * target - purchased;
            float given = purchased + (remaining > 0 ? SpendNear(nation.Id, Resource.Food, remaining, source, stores, draws) : 0);
            // Under rationing a home with two pantries can claim the only
            // reachable stock of a peripheral family. Replace its draw before
            // distributing leftovers, without increasing either allocation.
            if (share<1 && draws!=null && given+.001f<need*target)
            {
                float missing=Math.Min(need*target-given,nation.Amount(Resource.Food)-floor);
                if(missing>.001f)given+=ReassignMeals(nation.Id,source,missing,stores,draws);
            }
            portions[home.Key] = given / need;
            if (given < need - .001f)
                (pending ??= []).Add((home.Key, source, need, given));
        }
        if (pending is not null)
            foreach (var home in pending)
            {
                if (nation.Amount(Resource.Food) < floor+.001f) break;
                float extra = share<1 || draws is null
                    ? SpendNear(nation.Id, Resource.Food, Math.Min(home.Need-home.Given,nation.Amount(Resource.Food)-floor), home.Source, stores)
                    : ReassignMeals(nation.Id, home.Source, Math.Min(home.Need-home.Given,nation.Amount(Resource.Food)-floor), stores, draws);
                portions[home.Home] = (home.Given + extra) / home.Need;
            }
        return portions;
    }

    // Most homes have one account. Preserve the order of first appearance
    // and the original per-account rounding in shared homes and town halls.
    private float PurchaseForHome(Nation nation, IGrouping<int, Citizen> residents, Point door, float size, MealStores stores)
    {
        var account = HouseholdAccount(residents.First());
        foreach (var person in residents)
            if (HouseholdAccount(person) != account)
                return residents.GroupBy(HouseholdAccount).Sum(family =>
                    PurchaseGrain(nation, family, door, family.Count() * size * .30f, stores));
        return PurchaseGrain(nation, residents, door, residents.Count() * size * .30f, stores);
    }

    // An outlying household may share its only reachable depot with a
    // central household that has other options. Before serving, exchange
    // their allocations only as far as we can actually replace the food.
    // Purchases and field packs are separate from the public meal draws.
    private float ReassignMeals(int nation, Point home, float missing, MealStores stores, List<MealDraw> draws)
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
            float replacement = SpendNear(nation, Resource.Food, Math.Min(draw.Quantity, missing - supplied), draw.Home, stores);
            if (replacement <= 0) continue;
            draws[i] = draw with { Quantity = draw.Quantity - replacement };
            supplied += replacement;
        }
        // A direct swap may be impossible even when a second household
        // could give up its claim in turn. Try the shortest chains first.
        if (draws.Count < 2) return supplied;
        while (missing - supplied > .001f)
        {
            float extra = ExchangeMealChain(nation, home, missing - supplied, stores, draws);
            supplied += extra;
            if (extra <= .001f) break;
        }
        return supplied;
    }

    private readonly record struct MealLink(Point Home, int Parent, int Draw, float Limit);

    // A link reassigns a public allocation at an already debited store.
    // Only the last household takes additional food. Never move stock
    // between depots, undo a sale or take from a field or building order.
    private float ExchangeMealChain(int nation, Point home, float missing, MealStores stores, List<MealDraw> draws)
    {
        var queue = new List<MealLink> { new(home, -1, -1, missing) };
        var seen = new HashSet<Point> { home };
        for (int head = 0; head < queue.Count; head++)
        {
            var current = queue[head];
            for (int i = 0; i < draws.Count; i++)
            {
                var draw = draws[i];
                if (draw.Quantity <= .001f || seen.Contains(draw.Home) ||
                    !StoreReachable(nation, current.Home, BuildingEntrance(draw.Store), LocalReach)) continue;
                seen.Add(draw.Home);
                float limit = Math.Min(draw.Quantity, current.Limit);
                // The direct pass already tried every first neighbour.
                float taken = head == 0 ? 0 : SpendNear(nation, Resource.Food, limit, draw.Home, stores);
                if (taken <= 0)
                {
                    queue.Add(new(draw.Home, head, i, limit));
                    continue;
                }
                draws[i] = draw with { Quantity = draw.Quantity - taken };
                for (int link = head; link > 0; link = queue[link].Parent)
                {
                    int index = queue[link].Draw;
                    var previous = draws[index];
                    draws[index] = previous with { Quantity = previous.Quantity - taken };
                }
                return taken;
            }
        }
        return 0;
    }
}
