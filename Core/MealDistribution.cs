namespace Sovereign.Core;

public sealed partial class Simulation
{
    private readonly record struct MealDraw(Point Home, Building Store, float Quantity);

    // During one nation's meal pass food can only leave the stores. Cache
    // the possible sources and their doors, never the available quantities.
    private sealed class MealStores
    {
        public float Buffer;
        public int Revision;
        public ulong? Passage;
        public readonly Dictionary<int,float> Portions=[];
        public readonly List<MealDraw> Draws=[];
        public readonly List<(int Home,Point Source,float Need,float Given,int Group)> Pending=[];
        public (int Index,float Hunger,int Favoured)[] Order=[];

        public void Clear()
        {
            Buffer=0;
            Revision=-1;
            Passage=null;
            Sources.Clear();Markets.Clear();Nearby.Clear();Grain.Clear();Buyers.Clear();
            Portions.Clear();Draws.Clear();Pending.Clear();
        }
        public readonly List<(Building Site, Point Door)> Sources = [];
        public readonly List<(Building Site, Point Door)> Markets = [];
        public readonly List<(Building Site, Point Door, float Distance)> Nearby = [];
        public readonly List<(Building Site, Point Door, float Price, float Distance)> Grain = [];
        public readonly List<Citizen> Buyers = [];
    }

    // CloseAccounts consumes the previous nation's portions before serving
    // another. Ad hoc checks receive independent tables that they can retain.
    private readonly MealStores _dailyMeals=new();

    private IEnumerable<Building> MealStoresNear(int nation, Point home, MealStores stores)
    {
        static int Compare((Building Site, Point Door, float Distance) a, (Building Site, Point Door, float Distance) b)
        {
            int order = a.Distance.CompareTo(b.Distance);
            return order != 0 ? order : a.Site.Id.CompareTo(b.Site.Id);
        }

        var candidates = stores.Nearby;
        candidates.Clear();
        int nearest = 0;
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
            if (candidates.Count > 1 && Compare(candidates[^1], candidates[nearest]) < 0)
                nearest = candidates.Count - 1;
        }
        // Most orders stop at the first door. Sort the remaining offers
        // only if the caller needs another one, using the original distances.
        if (candidates.Count == 0) yield break;
        var first = candidates[nearest];
        if (StoreReachable(nation, home, first.Door, LocalReach, stores)) yield return first.Site;
        if (candidates.Count == 1) yield break;
        candidates[nearest] = candidates[^1];
        candidates.RemoveAt(candidates.Count - 1);
        if (candidates.Count > 1) candidates.Sort(Compare);
        foreach (var candidate in candidates)
            if (StoreReachable(nation, home, candidate.Door, LocalReach, stores)) yield return candidate.Site;
    }

    // A shortage used to exhaust shared depots in citizen enumeration order.
    // Give each home a first share, then try to redistribute unclaimed food.
    // The fraction is only a spending limit. Every meal still needs actual
    // stock and a route from that home to a store within local reach.
    private Dictionary<int, float> ServeLocalMeals(Nation nation, Citizen[] population, float size,
        IEnumerable<Building>? sites = null, DailyGroups? groups = null) =>
        ServeLocalMeals(nation,population,size,sites,groups,out _);

    private Dictionary<int, float> ServeLocalMeals(Nation nation, Citizen[] population, float size,
        IEnumerable<Building>? sites, DailyGroups? groups, out HashSet<int>? sent)
    {
        sent = null;
        groups ??= new();
        groups.Clear();
        int diners = 0;
        foreach (var c in population)
        {
            if (EatsProvisions(c)) continue;
            groups.Add(MealLocation(c), c);
            diners++;
        }
        var stores = ReferenceEquals(groups,_dayGroups) ? _dailyMeals : new MealStores();
        stores.Clear();
        var portions=stores.Portions;
        if (diners == 0) return portions;
        portions.EnsureCapacity(groups.Count);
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
        bool prioritise = share < 1 && SplitMeals(nation.Id);
        int favoured = 0;
        if(stores.Order.Length<groups.Count)Array.Resize(ref stores.Order,Math.Max(groups.Count,stores.Order.Length*2));
        var mealOrder=stores.Order.AsSpan(0,groups.Count);
        bool ordered=true;
        for (int i = 0; i < groups.Count; i++)
        {
            var members = groups[i];
            float hunger = members[0].Hunger;
            int priority = 0;
            foreach (var c in members)
            {
                if (c.Hunger.CompareTo(hunger) > 0) hunger = c.Hunger;
                if (prioritise && Favoured(c, mode)) priority++;
            }
            favoured += priority;
            if(i>0 && hunger.CompareTo(mealOrder[i-1].Hunger)>0)ordered=false;
            mealOrder[i] = (i, hunger, priority);
        }
        var split = prioritise ? MealShares(diners, favoured, share) : (Regular: share, Priority: share);
        List<MealDraw>? draws = (share == 1 || HasFood && share > 0) && groups.Count > 1 ? stores.Draws : null;
        List<(int Home, Point Source, float Need, float Given, int Group)>? pending = null;
        // Equal hunger always settles in first-seen order, including ties
        // between homes drawing from the last accessible stock.
        if(!ordered)mealOrder.Sort(static (a, b) =>
        {
            int comparison = b.Hunger.CompareTo(a.Hunger);
            return comparison != 0 ? comparison : a.Index.CompareTo(b.Index);
        });
        foreach (var entry in mealOrder)
        {
            var home = groups[entry.Index];
            int location = MealLocation(home[0]);
            Point source = ReviewWorkplace(location) is { } residence ? BuildingEntrance(residence) :
                AccessiblePoint(nation.Id, nation.Capital, 6, nation.Capital + new Point(0, 5));
            float need = home.Count * size;
            float target = split.Regular == split.Priority ? share :
                split.Regular + (split.Priority - split.Regular) * entry.Favoured / home.Count;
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
            portions[location] = given / need;
            if (given < need - .001f)
                (pending ??= stores.Pending).Add((location, source, need, given, entry.Index));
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
        // A commuter can collect a small parcel for their own household.
        // Finish normal meals and swaps first. Both walks use the same
        // path test as a local meal. No new stock or order is created.
        if (pending != null && share == 1 && HasFood && !nation.Administration.Paused &&
            FoodPlan(nation.Id) is { Automation:true, Distribute:true, PausedByPlayer:false })
        {
            foreach (var home in pending)
            {
                float left = Math.Min(home.Need * (1 - portions[home.Home]), nation.Amount(Resource.Food) - protectedStock);
                if (left <= .001f || home.Home == 0 || ReviewWorkplace(home.Home) is not { } house ||
                    house.Kind != BuildingKind.House || house.Nation != nation.Id || !house.Complete || house.Health <= 0) continue;
                foreach (var member in groups[home.Group])
                {
                    if (!CanOrder(member,nation.Id) || member.WorkOrder != WorkerOrder.Automatic || member.Cargo > 0 ||
                        member.Freight != null || member.Supply != null || member.Resupply != null || member.Wild != null ||
                        member.PendingTasks is {Count:>0} || member.Migration != null || member.IslandCamp != 0 ||
                        member.AgentMission != 0 || member.Court != null || member.StrikeUntilDay > Day ||
                        member.Activity is not (Activity.Working or Activity.GoingToWork or Activity.Idle or Activity.Gathering) ||
                        !StoreReachable(nation.Id,home.Source,member.Position,LocalReach)) continue;
                    float collected = SpendNear(nation.Id,Resource.Food,Math.Min(left,5),member.Position,stores);
                    if (collected <= 0) continue;
                    (sent??=[]).Add(member.Id);
                    portions[home.Home] = Math.Min(1,portions[home.Home] + collected / home.Need);
                    left -= collected;
                    if (left <= .001f) break;
                }
            }

            // An idle neighbour can carry one parcel when a family has no
            // available commuter. Households needing help cannot supply it.
            HashSet<int>? excluded=null;
            // Finish unassigned neighbour deliveries first. When ordinary
            // service fails, a staffed market or warehouse can put one load
            // per available clerk on its regular distribution round.
            for(int pass=0;pass<2;pass++)
            foreach(var home in pending)
            {
                float gap=Math.Min(home.Need*(1-portions[home.Home]),nation.Amount(Resource.Food)-protectedStock);
                if(gap<=.001f || ReviewWorkplace(home.Home) is not { } house ||
                    house.Kind!=BuildingKind.House || house.Nation!=nation.Id || !house.Complete ||
                    house.Health<=0 || SettlementOf(house)?.OccupyingNation!=null)continue;
                excluded??=pending.Select(h=>h.Home).ToHashSet();
                foreach(var helper in population)
                {
                    if(excluded.Contains(helper.Home) || sent?.Contains(helper.Id)==true ||
                        !CanCarryMeal(helper,nation.Id,pass==1) ||
                        !StoreReachable(nation.Id,home.Source,helper.Position,LocalReach))continue;
                    float parcel=SpendNear(nation.Id,Resource.Food,Math.Min(gap,pass==0?5:10),helper.Position,stores);
                    if(parcel<=0)continue;
                    (sent??=[]).Add(helper.Id);
                    portions[home.Home]=Math.Min(1,portions[home.Home]+parcel/home.Need);
                    gap-=parcel;
                    if(gap<=.001f)break;
                }
            }

            // An outlying home may be more than one collection trip from
            // every stocked depot. Give two available carriers a handoff
            // only after every direct delivery. Every leg must be walkable.
            // Neither household can be waiting for food. Reserve both
            // workers for the day, including the later field ration round.
            if(excluded!=null && !FoodPlan(nation.Id).PausedByPlayer)
            {
                List<Citizen>? carriers=null;
                foreach(var home in pending)
                {
                    float gap=Math.Min(home.Need*(1-portions[home.Home]),nation.Amount(Resource.Food)-protectedStock);
                    if(gap<=.001f || ReviewWorkplace(home.Home) is not { } house ||
                        house.Kind!=BuildingKind.House || house.Nation!=nation.Id || !house.Complete ||
                        house.Health<=0 || SettlementOf(house)?.OccupyingNation!=null)continue;
                    if(carriers==null)
                    {
                        carriers=[];
                        foreach(var c in population)
                            if(!excluded.Contains(c.Home) && sent?.Contains(c.Id)!=true &&
                                CanCarryMeal(c,nation.Id,c.Workplace!=0))carriers.Add(c);
                    }
                    if(carriers.Count<2)break;
                    foreach(var last in carriers)
                    {
                        if(sent?.Contains(last.Id)==true ||
                            !StoreReachable(nation.Id,home.Source,last.Position,LocalReach,stores))continue;
                        foreach(var first in carriers)
                        {
                            if(first==last || sent?.Contains(first.Id)==true ||
                                !StoreReachable(nation.Id,last.Position,first.Position,LocalReach,stores))continue;
                            int limit=first.Workplace!=0 && last.Workplace!=0 ? 10 : 5;
                            float parcel=SpendNear(nation.Id,Resource.Food,Math.Min(gap,limit),first.Position,stores);
                            if(parcel<=0)continue;
                            (sent??=[]).Add(first.Id);
                            sent.Add(last.Id);
                            portions[home.Home]=Math.Min(1,portions[home.Home]+parcel/home.Need);
                            gap-=parcel;
                            break;
                        }
                        if(gap<=.001f)break;
                    }
                }
                // Keep the normal delivery order, including scarce clerk and
                // relay capacity. Only then let a resident on the way back
                // to this house collect one parcel for their own household.
                foreach(var home in pending)
                {
                    float gap=Math.Min(home.Need*(1-portions[home.Home]),nation.Amount(Resource.Food)-protectedStock);
                    if(gap<=.001f || ReviewWorkplace(home.Home) is not { } house ||
                        house.Kind!=BuildingKind.House || house.Nation!=nation.Id || !house.Complete ||
                        house.Health<=0 || SettlementOf(house)?.OccupyingNation!=null)continue;
                    foreach(var member in groups[home.Group])
                    {
                        if(member.Activity!=Activity.GoingHome || member.Home!=home.Home || member.ManualGround!=0 ||
                            !FreeMealCarrier(member,nation.Id) || sent?.Contains(member.Id)==true ||
                            !StoreReachable(nation.Id,home.Source,member.Position,LocalReach,stores))continue;
                        float parcel=SpendNear(nation.Id,Resource.Food,Math.Min(gap,5),member.Position,stores);
                        if(parcel<=0)continue;
                        (sent??=[]).Add(member.Id);
                        portions[home.Home]=Math.Min(1,portions[home.Home]+parcel/home.Need);
                        gap-=parcel;
                        if(gap<=.001f)break;
                    }
                }
                // Busy districts sometimes have no idle couriers. An empty-
                // handed commuter can take a parcel on the regular walk, or
                // pass it to a neighbour who can reach the outlying house.
                // Only stock declines during this pass. Once a collection
                // point is empty it cannot become useful again today.
                List<Citizen>? walkers=null;
                List<Citizen>? suppliers=null;
                foreach(var home in pending)
                {
                    float gap=Math.Min(home.Need*(1-portions[home.Home]),nation.Amount(Resource.Food)-protectedStock);
                    if(gap<=.001f || ReviewWorkplace(home.Home) is not { } house ||
                        house.Kind!=BuildingKind.House || house.Nation!=nation.Id || !house.Complete ||
                        house.Health<=0 || SettlementOf(house)?.OccupyingNation!=null)continue;
                    if(walkers==null)
                    {
                        walkers=[];
                        suppliers=[];
                        foreach(var c in population)
                        {
                            if(sent?.Contains(c.Id)==true || !CanPassMeal(c,nation.Id))continue;
                            walkers.Add(c);
                            if(MealStoresNear(nation.Id,c.Position,stores).Any())suppliers.Add(c);
                        }
                    }
                    // Direct trips first. A family waiting for dinner can
                    // still receive its own parcel at the last handoff.
                    foreach(var c in suppliers!)
                    {
                        if(sent?.Contains(c.Id)==true || c.Home!=home.Home && portions.GetValueOrDefault(c.Home)<.999f ||
                            !StoreReachable(nation.Id,home.Source,c.Position,LocalReach,stores))continue;
                        float parcel=SpendNear(nation.Id,Resource.Food,Math.Min(5,gap),c.Position,stores);
                        if(parcel<=0)continue;
                        (sent??=[]).Add(c.Id);
                        portions[home.Home]=Math.Min(1,portions[home.Home]+parcel/home.Need);
                        gap-=parcel;
                        if(gap<=.001f)break;
                    }
                    if(gap<=.001f)continue;
                    foreach(var last in walkers)
                    {
                        if(sent?.Contains(last.Id)==true || last.Home!=home.Home && portions.GetValueOrDefault(last.Home)<.999f ||
                            !StoreReachable(nation.Id,home.Source,last.Position,LocalReach,stores))continue;
                        foreach(var first in suppliers)
                        {
                            if(first==last || sent?.Contains(first.Id)==true || portions.GetValueOrDefault(first.Home)<.999f ||
                                !StoreReachable(nation.Id,last.Position,first.Position,LocalReach,stores))continue;
                            float parcel=SpendNear(nation.Id,Resource.Food,Math.Min(5,gap),first.Position,stores);
                            if(parcel<=0)continue;
                            (sent??=[]).Add(first.Id);
                            sent.Add(last.Id);
                            portions[home.Home]=Math.Min(1,portions[home.Home]+parcel/home.Need);
                            gap-=parcel;
                            break;
                        }
                        if(gap<=.001f)break;
                    }
                }
            }
        }
        return portions;
    }

    private bool CanPassMeal(Citizen c,int nation)
    {
        if(c.ManualGround!=0 || !FreeMealCarrier(c,nation))return false;
        if(c.Activity is Activity.GoingHome or Activity.GoingToWork)return true;
        if(c.Moving)return false;
        if(c.Activity==Activity.Idle)return true;
        return c.Activity==Activity.Working && State.Buildings.TryGetValue(c.Workplace,out var site) &&
            site.Nation==nation && (FoodWork(site) || site.Kind is BuildingKind.Marketplace or BuildingKind.Warehouse) &&
            SiteOperational(site);
    }

    private bool CanCarryMeal(Citizen helper, int nation, bool clerk)
    {
        if (clerk)
        {
            if (helper.Activity != Activity.Working || !State.Buildings.TryGetValue(helper.Workplace,out var post) ||
                post.Kind is not (BuildingKind.Warehouse or BuildingKind.Marketplace) ||
                post.Nation != nation || !SiteOperational(post)) return false;
        }
        else if (helper.Activity != Activity.Idle || helper.Workplace != 0) return false;
        return !helper.Moving && FreeMealCarrier(helper,nation);
    }

    private bool FreeMealCarrier(Citizen helper,int nation)
    {
        return helper.Unit == null && helper.Adult && helper.Home != 0 && CanOrder(helper,nation) &&
            helper.WorkOrder == WorkerOrder.Automatic && helper.Freight == null && helper.Cargo <= 0 &&
            helper.PausedDelivery == null && !helper.PausedWorkQueue && helper.Supply == null &&
            helper.Resupply == null && helper.Migration == null && helper.Wild == null &&
            helper.PendingTasks is not {Count:>0} && helper.IslandCamp == 0 && helper.AgentMission == 0 &&
            helper.Court == null && helper.StrikeUntilDay <= Day && !helper.Reserved && helper.Embarked == 0;
    }

    // Most homes have one account. Preserve the order of first appearance
    // and the original per-account rounding in shared homes and town halls.
    private float PurchaseForHome(Nation nation, IEnumerable<Citizen> members, Point door, float size, MealStores stores)
    {
        var residents = members as List<Citizen> ?? members.ToList();
        var account = HouseholdAccount(residents[0]);
        foreach (var person in residents)
            if (HouseholdAccount(person) != account)
                return residents.GroupBy(HouseholdAccount).Sum(family =>
                    PurchaseGrain(nation, family, door, family.Count() * size * .30f, stores));
        return PurchaseGrain(nation, residents, door, residents.Count * size * .30f, stores);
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
