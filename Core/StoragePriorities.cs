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
    private static bool AllowsDelivery(Building b, Resource r) => b.StoragePolicy is not { } p ||
        p.Priority != StoragePriority.Disabled && p.Rules.GetValueOrDefault(r)?.Accept != false;

    // Match the existing industrial supply runs. Never shrink physical bins:
    // they also hold output, manual freight and goods from older campaigns.
    private const int SupplyBatches = 5, RefillBatches = 2;

    // Built once, after the works catalogue is initialised. Look up only the
    // orders that could consume this item, including newly unlocked orders.
    private static class WorksInputs
    {
        internal static readonly Dictionary<(BuildingKind, Resource), WorksOrder[]> ByMaterial =
            Works.SelectMany(order => order.Price.Keys.Select(r => (order, r)))
                .GroupBy(x => (x.order.Site, x.r))
                .ToDictionary(g => g.Key, g => g.Select(x => x.order).ToArray());
    }

    // Infinity means ordinary storage. Zero means no automatic intake.
    // In shared-stock games the limit filters destinations only.
    public float AutomaticIntakeLimit(Building b, Resource r)
    {
        if (r == Resource.Gold) return 0;
        if (Rules.Buildings[b.Kind].Recipe != null)
            return SupplyBatches * Line(b)!.Inputs.GetValueOrDefault(r);
        switch (b.Kind)
        {
            case BuildingKind.Granary when r == Resource.Food:
            case BuildingKind.Farmhouse when r == Resource.Food:
                return float.PositiveInfinity;
            case BuildingKind.Granary:
            case BuildingKind.Farmhouse:
            case BuildingKind.Forge:
            case BuildingKind.Spaceport:
                float need = 0;
                if (HasAges && WorksInputs.ByMaterial.TryGetValue((b.Kind, r), out var orders))
                    foreach (var job in orders)
                        if (State.Nations[b.Nation].Research.Completed.Contains(job.Study))
                            need = Math.Max(need, job.Price[r]);
                return need;
            case BuildingKind.Airfield:
                return r switch
                {
                    Resource.Fuel => 2 * SupplyBatches,
                    Resource.Steel => 2,
                    Resource.Tools => State.Nations[b.Nation].Research.Completed.Contains("air-mail") ? 7 : 1,
                    _ => 0
                };
            default:
                // Resource camps already have a dedicated drop-off. Ports,
                // rail stations and general stores can handle mixed cargo.
                return Rules.Buildings[b.Kind].DropOff is {} only && only != r ? 0 : float.PositiveInfinity;
        }
    }

    private float DeliveryCeiling(Building b, Resource r) => !AllowsDelivery(b, r) ? 0 :
        Math.Min(AutomaticIntakeLimit(b, r), StockSettings(b, r)?.Maximum ?? float.PositiveInfinity);

    private bool AcceptsHarvest(Building b, Resource r) => DeliveryCeiling(b, r) > 0;

    private float RefillTarget(Building b, Resource r)
    {
        float minimum = StockSettings(b, r)?.Minimum ?? 0;
        if (b.StoragePolicy?.Redistribute == true && Rules.Buildings[b.Kind].Recipe != null)
            minimum = Math.Max(minimum, RefillBatches * Line(b)!.Inputs.GetValueOrDefault(r));
        return minimum > 0 ? Math.Min(minimum, DeliveryCeiling(b, r)) : 0;
    }

    private float TransferReserve(Building b, Resource r)
    {
        float limit = AutomaticIntakeLimit(b, r);
        // A high-priority warehouse should take the mill's output without
        // taking back the inputs just delivered for its next shifts.
        float working = float.IsFinite(limit) && AllowsDelivery(b, r)
            ? Math.Min(limit, StockSettings(b, r)?.Maximum ?? float.PositiveInfinity) : 0;
        return Math.Max(working, StockSettings(b, r)?.Minimum ?? 0);
    }

    private bool NeedsStock(Building b, Resource r) => HasLocalInventories &&
        LocalStock(b, r) < RefillTarget(b, r) - .001f;

    // The physical capacity still belongs to the economy. Changing an intake
    // limit cannot destroy stock, shrink the treasury or interrupt consumption.
    public float StorageUsed(Building b, Resource r)
    {
        float used = LocalStock(b, r);
        if (HasFood && HasLocalInventories && r == Resource.Food && Food.Stores.TryGetValue(b.Id, out var pantry))
            used += Math.Max(0, pantry.Bulk - pantry.Edible);
        return used;
    }

    private float DeliveryRoom(Building b, Resource r) => RoomUnderLimit(b, r, DeliveryCeiling(b, r));

    private float RoomUnderLimit(Building b, Resource r, float ceiling)
    {
        if (ceiling <= 0) return 0;
        float stock = LocalStock(b, r);
        float space = HasFood && r == Resource.Food ? FoodSpace(b.Nation, b.Id) : DepotCapacity(b, r) - stock;
        if (float.IsFinite(ceiling)) space = Math.Min(space, ceiling - StorageUsed(b, r));
        return Math.Max(0, space);
    }

    private bool MayStage(Building b, Citizen c) =>
        float.IsPositiveInfinity(DeliveryCeiling(b, c.CargoKind)) && PlatformRoom(b, c);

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
