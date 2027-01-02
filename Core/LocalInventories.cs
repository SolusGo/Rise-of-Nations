namespace Sovereign.Core;

public sealed class SupplyAssignment
{
    public int Site { get; set; }
    public int Source { get; set; }
    public Resource Material { get; set; }
    public float Quantity { get; set; }
    public bool Collected { get; set; }
}

public sealed partial class Simulation
{
    public bool HasLocalInventories => State.World.LocalStores;
    private const float LocalReach = 37;

    public float DepotCapacity(Building store, Resource material) => ReceivingCapacity(store, material, 0);

    // Research only adds completed technologies within a tick. A completed
    // project or a merger changes the count, even before the next tick.
    private readonly Dictionary<int, (int Count, float Factor)> _storageResearch = [];
    private float StorageResearch(int nation)
    {
        if (!_inLocalTick||HasAges) return ResearchFactor(nation, NationEffect.Storage);
        int count = State.Nations[nation].Research.Completed.Count;
        if (_storageResearch.TryGetValue(nation, out var cached) && cached.Count == count)
            return cached.Factor;
        float factor = ResearchFactor(nation, NationEffect.Storage);
        _storageResearch[nation] = (count, factor);
        return factor;
    }

    private float ReceivingCapacity(Building store, Resource material, int unloadingShip)
    {
        if (material == Resource.Gold || !store.Complete || store.Health <= 0) return 0;
        if (store.Kind == BuildingKind.Marketplace && material == Resource.Textiles) return 70;
        if (HasMonetaryEconomy && store.Kind == BuildingKind.Marketplace && material == Resource.Food) return 60;
        var rule = Rules.Buildings[store.Kind];
        float dedicated = material == Resource.Food ? rule.FoodStorage : 0;
        if (rule.DropOff == material && dedicated == 0) dedicated = 120;
        float space = rule.Storage + dedicated + (LevelOf(store)?.Storage ?? 0)+ExtraStorage(store);
        if (space == 0) return 0;
        float capacity = space * Policy(store.Nation).Factor(NationEffect.Storage) * StorageResearch(store.Nation);
        // Keep the departure slots free until the settlers land. A crew loss
        // must not strand the passengers because a lumberjack filled the pier.
        // Derive the claim from the live hold so recalls and reloads agree.
        if (HasLocalInventories && IsPort(store.Kind) &&
            State.Nations[store.Nation].Expedition is { Ship: > 0, Landing: 0 } plan &&
            plan.Origin == store.Id && plan.Ship != unloadingShip &&
            State.Vessels.TryGetValue(plan.Ship, out var ship) && ship.Health > 0 && ship.Nation == store.Nation)
            return Math.Max(0, capacity - ship.Hold[(int)material]);
        return capacity;
    }

    public float LocalStock(Building store, Resource material) =>
        store.Inventory is { } stock && (uint)material < stock.Length ? stock[(int)material] : 0;

    // Each store changes by a handful of units at a time. Re-sum once
    // per day so differently rounded additions to the national overview
    // cannot accumulate through generations of meals and deliveries.
    private void RecountLocalStocks()
    {
        const int width = Nation.ResourceCount;
        Span<double> totals = stackalloc double[State.Nations.Count * width];
        totals.Clear();
        foreach (var site in State.Buildings.Values)
        {
            if (site.Health <= 0 || site.Inventory is null) continue;
            int start = site.Nation * width;
            for (int i = 0; i < site.Inventory.Length && i < width; i++)
                totals[start + i] += site.Inventory[i];
        }
        foreach (var nation in State.Nations)
        for (int i = 0; i < width; i++)
        {
            if (i == (int)Resource.Gold) continue;
            double actual = totals[nation.Id * width + i] + nation.LegacyReserve[i];
            double drift = Math.Abs(actual - nation.Stock[i]);
            // Leave substantive accounting discrepancies visible to the
            // invariant checks. Only correct small floating point residue.
            // A quarter of the audit tolerance avoids repeatedly nudging
            // valid balances around affordability boundaries.
            if (drift is >= .0125 and <= .05) nation.Stock[i] = (float)actual;
        }
    }

    // Call after moving goods out of their physical store. The stock summary
    // adds deliveries in a different order from the individual depot ledgers.
    // Recount a nearly empty ledger to remove any accumulated float residue.
    private void TransferFromStores(int nation, Resource material, float quantity)
    {
        var country = State.Nations[nation];
        int index = (int)material;
        float remaining = country.Stock[index] - quantity;
        if (HasLocalInventories && quantity > 0 && remaining < .001f)
        {
            double physical = country.LegacyReserve[index];
            foreach (var store in State.Buildings.Values)
                if (store.Nation == nation && store.Inventory is not null)
                    physical += store.Inventory[index];
            System.Diagnostics.Debug.Assert(Math.Abs(remaining - physical) <= .05, "Unexpected cargo ledger discrepancy");
            remaining = (float)physical;
        }
        country.Stock[index] = remaining;
    }

    public float ConstructionMaterials(Building site, Resource material) => site.SiteMaterials?.ElementAtOrDefault((int)material) ?? 0;

    // A drag may follow another before any builder has picked up stone.
    // Count only undelivered commitments, once per drag and again on release.
    public float UncommittedStock(int nation, Resource material)
    {
        float stock = State.Nations[nation].Amount(material);
        if (!HasLocalInventories || material == Resource.Gold) return stock;
        float due = 0;
        foreach (var b in State.Buildings.Values)
            if (b.Nation == nation && b.Health > 0 && b.Progress == 0 &&
                Rules.Buildings[b.Kind].Cost.TryGetValue(material, out float needed))
                due += Math.Max(0, needed - ConstructionMaterials(b, material));
        if (due <= 0) return stock;
        foreach (var c in State.Citizens.Values)
            if (c.Nation == nation && c.Health > 0 && c.Supply is { Collected: true } trip &&
                trip.Material == material && State.Buildings.TryGetValue(trip.Site, out var site) && site.Progress == 0)
                due -= c.Cargo;
        return Math.Clamp(stock - due, 0, stock);
    }

    private void SeedInventories(bool existingConstruction = false)
    {
        foreach (var faction in State.Nations)
        {
            var stores = State.Buildings.Values.Where(b => b.Nation == faction.Id && b.Complete && b.Health > 0)
                .OrderBy(b => b.Position.DistanceTo(faction.Capital)).ThenBy(b => b.Id).ToArray();
            foreach (var material in Enum.GetValues<Resource>().Where(r => r != Resource.Gold))
            {
                int index = (int)material;
                float left = faction.Amount(material);
                foreach (var store in stores)
                {
                    float moved = Math.Min(left, DepotCapacity(store, material));
                    if (moved <= 0) continue;
                    store.Inventory ??= new float[Nation.ResourceCount];
                    store.Inventory[index] += moved;
                    left -= moved;
                }
                faction.LegacyReserve[index] = left;
            }
        }
        if (existingConstruction)
            foreach (var site in State.Buildings.Values.Where(b => !b.Complete))
            {
                site.SiteMaterials = new float[Nation.ResourceCount];
                foreach (var (material, funded) in Rules.Buildings[site.Kind].Cost)
                    if (material != Resource.Gold) site.SiteMaterials[(int)material] = funded * (1 - site.Progress);
            }
    }

    private float AcceptDelivery(Citizen hauler, Building store)
    {
        var faction = State.Nations[hauler.Nation];
        var material = hauler.CargoKind;
        // Explicit freight keeps its own contract. Harvest and warehouse
        // transfers recheck the receiver at the door, even on a partial load.
        float limit = hauler.Cargo;
        if (store.StoragePolicy != null && (hauler.Freight == null || hauler.Freight.StorageMove || hauler.Freight.ReliefSupply))
        {
            if (!AcceptsHarvest(store, material)) return 0;
            if (HasLocalInventories && StockSettings(store, material)?.Maximum is float max)
                limit = Math.Min(limit, max - StorageUsed(store, material));
            if (limit <= 0) return 0;
        }
        if (HasFood && material == Resource.Food) return DepositHarvest(hauler, store, limit);
        if (!HasLocalInventories) return faction.Store(material, hauler.Cargo, Storage(hauler.Nation, material));
        float received = Math.Min(limit, Math.Max(0, DepotCapacity(store, material) - LocalStock(store, material)));
        if (received <= 0) return 0;
        store.Inventory ??= new float[Nation.ResourceCount];
        store.Inventory[(int)material] += received;
        faction.Stock[(int)material] += received;
        if (!hauler.CargoAlreadyCounted) faction.ProducedToday[(int)material] += received;
        return received;
    }

    private IEnumerable<Building> StoresNear(int nation, Resource material, Point from, float range)
    {
        // Take the same stock snapshot before yielding (the caller can
        // spend it). The common case has only one usable store. Defer
        // sorting the alternatives until the first one actually falls short.
        (Building Store, Point Entry, float Distance)? first = null;
        List<(Building Store, Point Entry, float Distance)>? others = null;
        foreach (var site in ReviewSites(nation))
        {
            if (site.Nation != nation || LocalStock(site, material) <= .001f || DepotCapacity(site, material) <= 0) continue;
            Point entry = BuildingEntrance(site);
            float distance = entry.DistanceTo(from);
            if (distance > range) continue;
            var current = (site, entry, distance);
            if (first is not { } previous) first = current;
            else if (distance < previous.Distance || distance == previous.Distance && site.Id < previous.Store.Id)
            {
                (others ??= []).Add(previous);
                first = current;
            }
            else (others ??= []).Add(current);
        }
        if (first is { } near && StoreReachable(nation, from, near.Entry, range)) yield return near.Store;
        if (others == null) yield break;
        others.Sort(static (a,b) => a.Distance != b.Distance ? a.Distance.CompareTo(b.Distance) : a.Store.Id.CompareTo(b.Store.Id));
        foreach (var candidate in others)
            if (StoreReachable(nation, from, candidate.Entry, range)) yield return candidate.Store;
    }

    // The last leg and courtyard fallback can be much more expensive than
    // a cached path. Only remember access for the fixed local walking range.
    // Stock, prices and reservations must always be checked separately.
    private readonly Dictionary<(int Nation, Point From, Point Door, ulong Passage), bool> _localAccess = [];
    private int _localAccessRevision = -1;

    private bool StoreReachable(int nation, Point from, Point entry, float range, MealStores? meal = null)
    {
        if (from.DistanceTo(entry) > range) return false;
        if (range != LocalReach || !ReuseRoutes)
            return MeasureStoreAccess(nation, from, entry, range);
        // One country's serving pass has no transfers, weather or treaty
        // changes. Keep the passage key only until that pass finishes.
        if (meal != null && meal.Revision != State.RoadRevision)
        {
            meal.Passage = TravelBarrier(nation).Passage;
            meal.Revision = State.RoadRevision;
        }
        if ((meal == null ? TravelBarrier(nation).Passage : meal.Passage) is not ulong passage)
            return MeasureStoreAccess(nation, from, entry, range);
        if (_localAccessRevision != State.RoadRevision)
        {
            _localAccess.Clear();
            _localAccessRevision = State.RoadRevision;
        }
        if(_recordVisits)RememberVisit(new(nation,from,entry,true));
        var key = (nation, from, entry, passage);
        if (_localAccess.TryGetValue(key, out bool known))
        {
            if (ProfileTicks is not null) ProfileTicks.StoreAccessHits++;
            return known;
        }
        bool accessible = MeasureStoreAccess(nation, from, entry, range);
        if (_localAccess.Count < RouteCapacity) _localAccess.Add(key, accessible);
        return accessible;
    }

    private bool MeasureStoreAccess(int nation, Point from, Point entry, float range)
    {
        var path = QueryTravelRoute(from, entry, nation, nameof(StoresNear));
        if (path.Count > 0 && TravelCost(from, path) <= range) return true;
        // Only a short, range-limited purchase needs a second opinion.
        // A longer grid route is still fine for workers crossing town.
        if (range != LocalReach) return false;
        var barrier = TravelBarrier(nation);
        if (!Terrain.Walkable(entry) || barrier.Blocks(entry) || !barrier.CrossesBuilding(from, entry)) return false;
        long begin = ProfileTicks is null ? 0 : System.Diagnostics.Stopwatch.GetTimestamp();
        bool reachable = CourtyardAccess(from, entry, barrier);
        if (ProfileTicks is not null) ProfileTicks.Detail("Access.Courtyard", begin);
        return reachable;
    }

    public IEnumerable<(Building Depot, float Available)> ProjectSources(Building site, Resource material)
    {
        if (!HasLocalInventories || site.Complete || material == Resource.Gold) yield break;
        foreach (var store in StoresNear(site.Nation, material, BuildingEntrance(site), float.PositiveInfinity))
        {
            float free = LocalStock(store, material) - ReservedAt(store.Id, material);
            if (free > .001f) yield return (store, free);
        }
    }

    // Meals, rations, factory inputs and construction query the same few
    // haulers thousands of times. Keep references in census order, never
    // quantities. Collection, injury and cancellation remain visible at once.
    private readonly List<Citizen> _projectCarriers = [];
    private bool _inLocalTick, _projectCarriersCurrent;

    private IEnumerable<Citizen> ProjectCarriers()
    {
        return _inLocalTick ? ActiveCarriers() : State.Citizens.Values;
    }

    private List<Citizen> ActiveCarriers()
    {
        if (!_projectCarriersCurrent)
        {
            _projectCarriers.Clear();
            foreach (var person in State.Citizens.Values)
                if (person.Supply is not null) _projectCarriers.Add(person);
            _projectCarriersCurrent = true;
        }
        return _projectCarriers;
    }

    private float ReservedAt(int store, Resource material, int except = 0)
    {
        double total = 0;
        // Keep the concrete enumerator on this per-purchase path. Always
        // read live orders, including changed quantities and cancellations.
        if (_inLocalTick)
        {
            foreach (var person in ActiveCarriers()) Count(person);
        }
        else
        {
            foreach (var person in State.Citizens.Values) Count(person);
        }
        void Count(Citizen person)
        {
            if (person.Id != except && person.Health > 0 && person.Supply is { Collected: false } trip &&
                trip.Source == store && trip.Material == material)
                total += trip.Quantity;
        }
        return (float)total;
    }

    private float SpendNear(int nation, Resource material, float amount, Point from,
        MealStores? meals = null, List<MealDraw>? draws = null)
    {
        var faction = State.Nations[nation];
        if (!HasLocalInventories || material == Resource.Gold)
        {
            float paid = Math.Min(amount, faction.Amount(material));
            faction.Spend(material, amount);
            return paid;
        }
        float left = amount;
        var candidates = meals is null ? StoresNear(nation, material, from, LocalReach) : MealStoresNear(nation, from, meals);
        foreach (var depot in candidates)
        {
            float taken = Math.Min(left, Math.Max(0, LocalStock(depot, material) - ReservedAt(depot.Id, material)));
            if (taken <= 0) continue;
            draws?.Add(new MealDraw(from, depot, taken));
            if(HasAges&&material==Resource.Food&&depot.Design!=null&&depot.Kind is BuildingKind.Warehouse or BuildingKind.Farmhouse or BuildingKind.Dock)
                TrackDemand(depot,taken);
            depot.Inventory![(int)material] -= taken;
            faction.Spend(material, taken);
            left -= taken;
            if (left <= .001f) break;
        }
        if (from.DistanceTo(faction.Capital) <= LocalReach)
        {
            float reserved = Math.Min(left, faction.LegacyReserve[(int)material]);
            faction.LegacyReserve[(int)material] -= reserved;
            faction.Spend(material, reserved);
            left -= reserved;
        }
        return amount - left;
    }

    private bool CanPayNearby(int nation, Dictionary<Resource, float> cost, Point here)
    {
        if (!HasLocalInventories) return State.Nations[nation].CanAfford(cost);
        // FactoryStock is non-negative. Once a reachable prefix covers the
        // bill, farther depots cannot change the answer. Use the same double
        // accumulation and final float addition as AvailableNearby.
        var owner = State.Nations[nation];
        bool nearSeat = owner.Capital.DistanceTo(here) <= LocalReach;
        foreach (var (material, amount) in cost)
        {
            if (material == Resource.Gold)
            {
                if (owner.Amount(material) < amount) return false;
                continue;
            }
            float due = amount - .001f;
            float reserve = nearSeat ? owner.LegacyReserve[(int)material] : 0;
            if (reserve >= due) continue;
            double stock = 0;
            foreach (var store in StoresNear(nation, material, here, LocalReach))
            {
                stock += FactoryStock(store, material);
                if ((float)stock + reserve >= due) break;
            }
            if ((float)stock + reserve < due) return false;
        }
        return true;
    }

    private float AvailableNearby(int nation, Resource material, Point here)
    {
        var faction = State.Nations[nation];
        return StoresNear(nation, material, here, LocalReach).Sum(store => FactoryStock(store, material)) +
            (faction.Capital.DistanceTo(here) <= LocalReach ? faction.LegacyReserve[(int)material] : 0);
    }

    private void RestoreMaterials(int nation, Resource material, float amount, Point position)
    {
        if (amount <= 0) return;
        if (!HasLocalInventories || material == Resource.Gold)
        {
            State.Nations[nation].Refund(material, amount, Storage(nation, material));
            return;
        }
        var faction = State.Nations[nation];
        foreach (var store in State.Buildings.Values.Where(b => b.Nation == nation && DepotCapacity(b, material) >
            LocalStock(b, material)).OrderBy(b => b.Position.DistanceTo(position)).ThenBy(b => b.Id))
        {
            float transfer = Math.Min(amount, DepotCapacity(store, material) - LocalStock(store, material));
            store.Inventory ??= new float[Nation.ResourceCount];
            store.Inventory[(int)material] += transfer;
            faction.Stock[(int)material] += transfer;
            amount -= transfer;
            if (amount <= .001f) return;
        }
        faction.LegacyReserve[(int)material] += amount;
        faction.Stock[(int)material] += amount;
    }

    private void LoseInventory(Building store)
    {
        if (!HasLocalInventories || store.Inventory is null) return;
        var stock = State.Nations[store.Nation].Stock;
        for (int i = 0; i < stock.Length; i++) stock[i] = Math.Max(0, stock[i] - store.Inventory[i]);
    }

    private void TrackConstructionUse(Building site, float progress)
    {
        if (!HasLocalInventories || site.SiteMaterials is null) return;
        foreach (var (material, amount) in Rules.Buildings[site.Kind].Cost)
        {
            if (material == Resource.Gold) continue;
            int index = (int)material;
            float used = Math.Min(site.SiteMaterials[index], amount * progress);
            site.SiteMaterials[index] -= used;
            State.Nations[site.Nation].UsedToday[index] += used;
        }
    }

    // One automatic builder per review. Retain the site, the order and
    // the quantity. Stock changes hands only on a real visit to the depot.
    private bool RecoverMarketPickup(Nation owner, List<Citizen> workers)
    {
        if (!HasLocalInventories || !owner.ConstructionAutomation || owner.Administration.Paused ||
            owner.SeatLostDay != 0 || owner.AbsorbedBy != null || owner.Exile != null) return false;
        foreach (var c in workers)
        {
            if (c.Supply is not { Collected: false, Source: > 0, Quantity: > 0 } trip ||
                c.TrafficWait < 8 || c.Activity != Activity.Hauling || !c.Moving ||
                c.WorkOrder != WorkerOrder.Automatic || c.Workplace != trip.Site || c.Cargo != 0 ||
                c.Freight != null || c.Resupply != null || c.PausedDelivery != null ||
                c.PendingTasks is { Count: > 0 } || c.Migration != null || c.Court != null ||
                c.StrikeUntilDay > Day || c.AgentMission != 0 || !CanOrder(c, owner.Id)) continue;
            if (!State.Buildings.TryGetValue(trip.Site, out var site) || site.Kind != BuildingKind.Marketplace ||
                site.Nation != owner.Id || site.Complete || site.Health <= 0 || !site.AutoStaffConstruction ||
                !CanAutoStaff(site) || SettlementOf(site)?.OccupyingNation != null ||
                !State.Buildings.TryGetValue(trip.Source, out var old) ||
                old.Nation != owner.Id || c.Position.DistanceTo(old.Position)>9 ||
                c.Destination != Entrance(old,c.Id)) continue;

            // Try the producer first. Two doors on the same congested
            // square often share a queue, even when both hold enough stock.
            Point work = WorkPosition(site, c);
            var stores = ReviewSites(owner.Id).Where(b => b.Nation == owner.Id && b.Id != trip.Source &&
                    SiteOpen(b) && LocalStock(b, trip.Material) >= trip.Quantity && DepotCapacity(b, trip.Material) > 0)
                .OrderByDescending(b => Rules.Buildings[b.Kind].Product == trip.Material)
                .ThenBy(b => b.Position.DistanceTo(work)).ThenBy(b => b.Id);
            foreach (var store in stores)
            {
                if (LocalStock(store, trip.Material) - ReservedAt(store.Id, trip.Material) < trip.Quantity) continue;
                Point door = Entrance(store, c.Id);
                if (door.DistanceTo(c.Destination) < 1 || !SameShore(c.Position, door)) continue;
                var approach = TravelRoute(c.Position, door, owner.Id);
                if (approach.Count == 0 || TravelRoute(door, work, owner.Id).Count == 0) continue;
                trip.Source = store.Id;
                FollowRoute(c, door, approach);
                return true;
            }
        }
        return false;
    }

    private bool BringSupplies(Citizen builder, Building site)
    {
        var cost = Rules.Buildings[site.Kind].Cost;
        if (!HasLocalInventories || site.Improvement is not null || site.Progress > 0 ||
            cost.All(item => item.Key == Resource.Gold || ConstructionMaterials(site, item.Key) >= item.Value - .001f))
            return true;
        if (builder.Supply is null)
        {
            if (builder.Cargo > .001f)
            {
                Deliver(builder);
                return false;
            }
            foreach (var (material, required) in cost)
            {
                if (material == Resource.Gold) continue;
                float incoming = ProjectCarriers().Where(p => p.Health > 0 &&
                        p.Supply is { } trip && trip.Site == site.Id && trip.Material == material)
                    .Sum(p => p.Supply!.Collected ? p.Cargo : p.Supply.Quantity);
                float missing = required - ConstructionMaterials(site, material) - incoming;
                if (missing <= .001f) continue;
                foreach (var store in StoresNear(builder.Nation, material, builder.Position, float.PositiveInfinity))
                {
                    float quantity = Math.Min(8, Math.Min(missing, LocalStock(store, material) - ReservedAt(store.Id, material)));
                    if (quantity <= .001f) continue;
                    _projectCarriersCurrent = false;
                    builder.Supply = new SupplyAssignment { Site = site.Id, Source = store.Id, Material = material, Quantity = quantity };
                    break;
                }
                var faction = State.Nations[builder.Nation];
                int reserve = -1 - builder.Nation;
                float available = faction.LegacyReserve[(int)material] - ReservedAt(reserve, material);
                if (builder.Supply is null && available > .001f)
                {
                    _projectCarriersCurrent = false;
                    builder.Supply = new SupplyAssignment { Site = site.Id, Source = reserve, Material = material,
                        Quantity = Math.Min(8, Math.Min(missing, available)) };
                }
                if (builder.Supply is not null) break;
            }
        }
        if (builder.Supply is not SupplyAssignment supply)
        {
            builder.NextAction = Time + 2;
            return false;
        }
        if (supply.Collected)
        {
            if (!ReachWork(builder, site)) return false;
            site.SiteMaterials ??= new float[Nation.ResourceCount];
            float missing = cost[supply.Material] - ConstructionMaterials(site, supply.Material);
            float delivered = Math.Clamp(builder.Cargo, 0, Math.Max(0, missing));
            site.SiteMaterials[(int)supply.Material] += delivered;
            builder.Cargo -= delivered;
            builder.Supply = null;
            Sound?.Invoke(GameCue.Delivery, site.Position, builder.Nation);
            return false;
        }
        var owner = State.Nations[builder.Nation];
        float[] stock;
        Point entrance;
        if (supply.Source == -1 - builder.Nation)
        {
            stock = owner.LegacyReserve;
            entrance = AccessiblePoint(builder.Nation, owner.Capital, 6, site.Position);
        }
        else if (State.Buildings.TryGetValue(supply.Source, out var depot) && depot.Nation == builder.Nation &&
            depot.Health > 0 && depot.Inventory is not null)
        {
            stock = depot.Inventory;
            entrance = Entrance(depot, builder.Id);
        }
        else
        {
            builder.Supply = null;
            return false;
        }
        if (!ReachSupply(builder, entrance))
        {
            if (!builder.Moving) builder.Supply = null;
            return false;
        }
        float picked = Math.Min(supply.Quantity, stock[(int)supply.Material]);
        if (picked <= .001f)
        {
            builder.Supply = null;
            return false;
        }
        stock[(int)supply.Material] -= picked;
        TransferFromStores(owner.Id, supply.Material, picked);
        supply.Collected = true;
        builder.Cargo = picked;
        builder.CargoKind = supply.Material;
        builder.CargoAlreadyCounted = true;
        builder.Activity = Activity.Hauling;
        return false;
    }

    private const float SupplyReach = .75f;

    private bool ReachSupply(Citizen carrier, Point work)
    {
        if (carrier.Position.DistanceTo(work) <= SupplyReach) return true;
        carrier.Activity = Activity.Hauling;
        if (!(carrier.Resupply is { Automatic: true } ? CarrierTravel(carrier, work) : Travel(carrier, work)))
            carrier.NextAction = Time + 2;
        return false;
    }
}
