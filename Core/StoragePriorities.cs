namespace Sovereign.Core;

public enum StoragePriority { Disabled, Low, Normal, High, Critical }

public sealed record StockRule(bool Accept = true, float Minimum = 0, float? Maximum = null);

public sealed class StoragePolicy
{
    public StoragePriority Priority { get; init; } = StoragePriority.Normal;
    public SortedDictionary<Resource, StockRule> Rules { get; init; } = [];
    public bool Redistribute { get; init; }
    public int Haulers { get; init; }
}

public sealed partial class Simulation
{
    public const int MaxWarehouseHaulers = 8;
    private readonly HashSet<int> _storageOrders;
    private bool _warehouseService;
    private static readonly Resource[] StoredGoods = Enum.GetValues<Resource>().Where(r => r != Resource.Gold).ToArray();

    public bool StorageSite(Building b, Resource material) => material != Resource.Gold && b.Complete && b.Health > 0 &&
        (HasLocalInventories ? DepotCapacity(b, material) > 0 :
            Rules.Buildings[b.Kind].Storage > 0 || Rules.Buildings[b.Kind].DropOff == material ||
            material == Resource.Food && Rules.Buildings[b.Kind].FoodStorage > 0);

    public bool StorageSite(Building b) => StoredGoods.Any(r => StorageSite(b, r));

    public int AssignedHaulers(int site) => State.Citizens.Values.Count(c => c.WarehousePost == site && c.Health > 0);

    public static StoragePriority StorageRank(Building b) => b.StoragePolicy?.Priority ?? StoragePriority.Normal;
    private static StockRule? StockSettings(Building b, Resource r) => b.StoragePolicy?.Rules.GetValueOrDefault(r);
    private static bool AcceptsHarvest(Building b, Resource r) => b.StoragePolicy is not { } p ||
        p.Priority != StoragePriority.Disabled && p.Rules.GetValueOrDefault(r)?.Accept != false;

    private bool NeedsStock(Building b, Resource r) => HasLocalInventories && StockSettings(b, r) is { Minimum: > 0 } rule &&
        LocalStock(b, r) < rule.Minimum - .001f;

    // The physical capacity still belongs to the economy. Changing an intake
    // limit cannot destroy stock, shrink the treasury or interrupt consumption.
    public float StorageUsed(Building b, Resource r)
    {
        float used = LocalStock(b, r);
        if (HasFood && HasLocalInventories && r == Resource.Food && Food.Stores.TryGetValue(b.Id, out var pantry))
            used += Math.Max(0, pantry.Bulk - pantry.Edible);
        return used;
    }

    private float DeliveryRoom(Building b, Resource r)
    {
        if (!AcceptsHarvest(b, r)) return 0;
        float stock = LocalStock(b, r);
        float space = HasFood && r == Resource.Food ? FoodSpace(b.Nation, b.Id) : DepotCapacity(b, r) - stock;
        if (StockSettings(b, r)?.Maximum is float max) space = Math.Min(space, max - StorageUsed(b, r));
        return Math.Max(0, space);
    }

    private static bool MayStage(Building b, Citizen c) => AcceptsHarvest(b, c.CargoKind) &&
        StockSettings(b, c.CargoKind)?.Maximum == null && PlatformRoom(b, c);

    // Validate and copy the whole draft before touching workers or their routes.
    public string? ConfigureStorage(int nation, int site, StoragePolicy policy)
    {
        if (!State.Buildings.TryGetValue(site, out var b) || b.Nation != nation || !StorageSite(b))
            return "Select a completed depot you own.";
        if (!Enum.IsDefined(policy.Priority) || policy.Haulers is < 0 or > MaxWarehouseHaulers ||
            policy.Haulers > 0 && !policy.Redistribute)
            return "Choose a priority and enable redistribution before assigning haulers.";
        if (!HasLocalInventories && policy.Redistribute)
            return "Redistribution requires Local inventories.";
        var rules = new SortedDictionary<Resource, StockRule>();
        foreach (var (good, rule) in policy.Rules)
        {
            if (!Enum.IsDefined(good) || !StorageSite(b, good) || rule == null)
                return "This store cannot take that resource.";
            if (!float.IsFinite(rule.Minimum) || rule.Minimum < 0 ||
                rule.Maximum is float max && (!float.IsFinite(max) || max <= 0 || max < rule.Minimum) ||
                !HasLocalInventories && (rule.Minimum > 0 || rule.Maximum != null) ||
                HasLocalInventories && (rule.Maximum ?? rule.Minimum) > DepotCapacity(b, good) + .001f)
                return $"Check {good}. Minimum and maximum must fit the depot, with minimum no higher than maximum.";
            if (!rule.Accept || rule.Minimum > 0 || rule.Maximum.HasValue) rules.Add(good, rule);
        }
        b.StoragePolicy = policy.Priority == StoragePriority.Normal && !policy.Redistribute && rules.Count == 0 ? null :
            new StoragePolicy { Priority = policy.Priority, Rules = rules, Haulers = policy.Haulers, Redistribute = policy.Redistribute };
        if (b.StoragePolicy != null) _storageOrders.Add(nation);
        else if (!State.Buildings.Values.Any(s => s.Nation == nation && s.StoragePolicy != null))
            _storageOrders.Remove(nation);
        _warehouseService |= policy.Redistribute;
        int keep = policy.Haulers;
        foreach (var c in State.Citizens.Values)
        {
            if (c.Nation != nation || c.Health <= 0) continue;
            if (c.WarehousePost == site && keep-- <= 0)
            {
                c.WarehousePost = 0;
                if (c.Freight == null) c.WorkOrder = WorkerOrder.Automatic;
            }
            if (c.Freight is { StorageMove: true } trip)
            {
                if (!trip.Loaded || trip.Destination == site && DeliveryRoom(b, c.CargoKind) <= .001f)
                    FinishStorageMove(c);
                continue;
            }
            // Do not clear manual freight, construction, rest or military orders.
            if (c.Cargo <= 0 || c.WorkOrder is not (WorkerOrder.Automatic or WorkerOrder.Workplace or WorkerOrder.Gather) ||
                c.Unit != null || c.Freight != null || c.Resupply != null || c.Supply != null || c.Migration != null ||
                c.Embarked != 0 || c.Reserved || c.Activity != Activity.Hauling) continue;
            c.Storehouse = 0;
            c.Path.Clear();
            c.Waypoint = c.RouteFailures = 0;
            c.TrafficWait = 0;
            c.RouteDeferredAt = c.RetryRouteAt = 0;
            c.NextAction = 0;
        }
        return null;
    }
}
