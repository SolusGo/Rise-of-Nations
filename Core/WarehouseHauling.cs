namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void FinishStorageMove(Citizen c)
    {
        int post = c.WarehousePost;
        Release(c);
        c.Storehouse = 0;
        c.WorkOrder = WorkerOrder.Automatic;
        // A partial load stays in the same hands. Ordinary delivery will
        // find another destination without counting the goods as production.
        if (c.Cargo > 0 || c.PendingTasks is { Count: > 0 } || post == 0 ||
            !State.Buildings.TryGetValue(post, out var home) || home.Nation != c.Nation ||
            !home.Complete || home.Health <= 0 || home.StoragePolicy is not { Redistribute: true, Haulers: > 0 }) return;
        c.WarehousePost = post;
        c.WorkOrder = WorkerOrder.Hold;
    }

    private bool CanJoinWarehouse(Citizen c)
    {
        var n = State.Nations[c.Nation];
        if (c.Id == n.Leader?.Citizen || n.Expedition?.Settlers.Contains(c.Id) == true ||
            c.PausedWorkQueue || c.PausedDelivery != null || c.Orders.Count > 0 || c.GuardDestination != 0) return false;
        if (FreeForRally(c)) return true;
        // Dedicated posts can draw a spare automatic hand from a staffed
        // workplace. Never interrupt a manual job, builder, courier or load.
        return c.WorkOrder == WorkerOrder.Automatic && c.Workplace != 0 && c.Cargo <= 0 &&
            c.Activity is Activity.Idle or Activity.Working or Activity.Gathering && !c.Moving &&
            c.Wild == null && c.PendingTasks is not { Count: > 0 } && c.Court == null && c.Migration == null &&
            c.Supply == null && c.Resupply == null && c.Freight == null && c.StrikeUntilDay <= Day &&
            c.IslandCamp == 0 && c.AgentMission == 0 && c.RescuedFrom == 0 && CanOrder(c, c.Nation) &&
            WorkSite(c.Workplace) is { Complete: true, BlockAutomaticCrew: false, Priority: <= 0 } b &&
            Workers(b.Id) > Math.Max(1, b.MinimumWorkers);
    }

    private readonly record struct Transfer(Building From, Building To, Resource Good, float Reserve, float Target,
        bool Shortage, bool Excess, float Distance);

    // Only stores with a distribution order initiate moves. Specialised
    // logistics sites (ports, factories, shops) must explicitly opt in.
    private static bool WarehousePartner(Building b) => b.StoragePolicy?.Redistribute == true ||
        b.Kind is BuildingKind.TownHall or BuildingKind.Warehouse or BuildingKind.Granary or BuildingKind.Farmhouse or
            BuildingKind.LumberCamp or BuildingKind.Quarry or BuildingKind.IronMine;

    private void ReviewStorage()
    {
        var hubs = State.Buildings.Values.Where(b => b.StoragePolicy?.Redistribute == true && b.Complete && b.Health > 0)
            .OrderByDescending(StorageRank).ThenBy(b => b.Id).ToArray();
        var active = hubs.Select(b => b.Nation).ToHashSet();
        var crew = new List<Citizen>();
        var incoming = new Dictionary<(int, Resource), float>();
        var outgoing = new Dictionary<(int, Resource), float>();
        foreach (var c in State.Citizens.Values)
        {
            if (c.Health <= 0) continue;
            if (c.WarehousePost != 0)
            {
                if (c.WorkOrder != WorkerOrder.Hold && c.Freight?.StorageMove != true) c.WarehousePost = 0;
                else if (WorkSite(c.WarehousePost) is not { Complete: true, Health: > 0, StoragePolicy.Haulers: > 0 } home ||
                    home.Nation != c.Nation || !CanOrder(c, c.Nation))
                {
                    c.WarehousePost = 0;
                    if (c.WorkOrder == WorkerOrder.Hold) c.WorkOrder = WorkerOrder.Automatic;
                }
            }
            if (!active.Contains(c.Nation)) continue;
            if (c.Freight is { } f && (f.Loaded || f.StorageMove))
            {
                float amount = f.Loaded ? c.Cargo : PackCapacity(c.Nation);
                Add(incoming, f.Destination, f.Material, amount);
                if (!f.Loaded) Add(outgoing, f.Origin, f.Material, amount);
            }
            else if (c.Storehouse != 0 && c.Cargo > 0) Add(incoming, c.Storehouse, c.CargoKind, c.Cargo);
            if (c.Supply is { Collected: false } supply) Add(outgoing, supply.Source, supply.Material, supply.Quantity);
            if (c.WarehousePost != 0 || c.WorkOrder == WorkerOrder.Automatic && CanJoinWarehouse(c))
                crew.Add(c);
        }
        if (hubs.Length == 0) { _warehouseService = false; return; }

        static void Add(Dictionary<(int, Resource), float> ledger, int site, Resource good, float amount) =>
            ledger[(site, good)] = ledger.GetValueOrDefault((site, good)) + amount;

        foreach (var hub in hubs)
        {
            int nation = hub.Nation;
            if (State.Nations[nation].Administration.Paused) continue;
            int wanted = hub.StoragePolicy!.Haulers;
            int missing = wanted - crew.Count(c => c.WarehousePost == hub.Id);
            if (missing <= 0) continue;
            foreach (var c in crew.Where(c => c.Nation == nation && c.WarehousePost == 0)
                .OrderBy(c => c.Workplace != 0).ThenBy(c => c.Position.DistanceTo(hub.Position)).ThenBy(c => c.Id))
            {
                if (!CanJoinWarehouse(c) || !SameShore(c.Position, hub.Position) ||
                    TravelRoute(c.Position, Entrance(hub, c.Id), nation).Count == 0) continue;
                Release(c);
                c.GatherTarget = null;
                c.WorkOrder = WorkerOrder.Hold;
                c.WarehousePost = hub.Id;
                if (--missing <= 0) break;
            }
        }

        // Plan once per nation, then account for each dispatch before the
        // next. At pickup FreightDemand rechecks live claims and stock.
        foreach (var group in hubs.GroupBy(b => b.Nation))
        {
            int nation = group.Key;
            var admin = State.Nations[nation].Administration;
            if (admin.Paused) continue;
            var available = crew.Where(c => c.Nation == nation && c.WarehousePost != 0 && !c.Moving &&
                c.WorkOrder == WorkerOrder.Hold && c.StrikeUntilDay <= Day && c.PendingTasks is not { Count: > 0 }).ToList();
            if (group.Any(b => b.StoragePolicy!.Haulers == 0))
                available.AddRange(crew.Where(c => c.Nation == nation && c.WarehousePost == 0 && FreeForRally(c))
                    .Skip(admin.FreeWorkers + admin.DedicatedBuilders));
            if (available.Count == 0) continue;
            var stores = NationalSites(nation).Where(b => b.Complete && b.Health > 0 && WarehousePartner(b) &&
                SettlementOf(b)?.OccupyingNation == null).ToArray();
            var moves = new List<Transfer>();
            foreach (var hub in group)
            foreach (var other in stores)
            {
                if (hub == other || SettlementOf(hub)?.OccupyingNation != null ||
                    other.StoragePolicy?.Redistribute == true && other.Id < hub.Id) continue;
                if (!SameShore(hub.Position, other.Position)) continue;
                foreach (var good in StoredGoods)
                {
                    Consider(other, hub, good);
                    Consider(hub, other, good);
                }
            }

            void Consider(Building from, Building to, Resource good)
            {
                float stock = LocalStock(from, good);
                if (stock <= .05f || !AcceptsHarvest(to, good)) return;
                var rule = StockSettings(from, good);
                float reserve = rule?.Minimum ?? 0;
                float target = StockSettings(to, good)?.Minimum ?? 0;
                bool shortage = LocalStock(to, good) + incoming.GetValueOrDefault((to.Id, good)) < target - .05f;
                float ceiling = AcceptsHarvest(from, good) ? rule?.Maximum ?? float.PositiveInfinity : 0;
                if (HasFood && good == Resource.Food)
                    ceiling = Math.Max(0, ceiling - (StorageUsed(from, good) - stock));
                bool excess = from.StoragePolicy?.Redistribute == true && stock > ceiling + .05f;
                bool preferred = to.StoragePolicy?.Redistribute == true && StorageRank(to) > StorageRank(from);
                if (!shortage && !preferred && !excess) return;
                if (!shortage && !preferred) reserve = Math.Max(reserve, ceiling);
                if (stock - reserve - outgoing.GetValueOrDefault((from.Id, good)) <= .05f) return;
                float room = DeliveryRoom(to, good);
                if (room <= incoming.GetValueOrDefault((to.Id, good)) + .05f || DepotCapacity(from, good) <= 0) return;
                if (!shortage) target = LocalStock(to, good) + room;
                moves.Add(new(from, to, good, reserve, target, shortage, excess, from.Position.DistanceTo(to.Position)));
            }

            int checks = 0;
            foreach (var m in moves.OrderByDescending(m => m.Shortage).ThenByDescending(m => StorageRank(m.To))
                .ThenByDescending(m => m.Excess).ThenBy(m => m.Distance).ThenBy(m => m.From.Id).ThenBy(m => m.To.Id))
            {
                if (available.Count == 0 || checks >= 32) break;
                float amount = Math.Min(PackCapacity(nation), Math.Min(
                    LocalStock(m.From, m.Good) - m.Reserve - outgoing.GetValueOrDefault((m.From.Id, m.Good)),
                    m.Target - LocalStock(m.To, m.Good) - incoming.GetValueOrDefault((m.To.Id, m.Good))));
                if (amount <= .05f) continue;
                foreach (var c in available.Where(c => c.WarehousePost == m.From.Id || c.WarehousePost == m.To.Id ||
                    c.WarehousePost == 0 && (m.From.StoragePolicy is { Redistribute: true, Haulers: 0 } ||
                        m.To.StoragePolicy is { Redistribute: true, Haulers: 0 }))
                    .OrderBy(c => c.WarehousePost == 0).ThenBy(c => c.Position.DistanceTo(m.From.Position)).ThenBy(c => c.Id))
                {
                    Point pickup = Entrance(m.From, c.Id);
                    if (!SameShore(c.Position, pickup)) continue;
                    if (++checks > 32) break;
                    if (TravelRoute(c.Position, pickup, nation).Count == 0 ||
                        TravelRoute(pickup, Entrance(m.To, c.Id), nation).Count == 0) continue;
                    int post = c.WarehousePost;
                    Release(c);
                    c.WarehousePost = post;
                    c.GatherTarget = null;
                    c.WorkOrder = WorkerOrder.Freight;
                    c.Freight = new FreightOrder { StorageMove = true, Origin = m.From.Id, Destination = m.To.Id,
                        Reserve = m.Reserve, Target = m.Target, Material = m.Good };
                    Add(incoming, m.To.Id, m.Good, amount);
                    Add(outgoing, m.From.Id, m.Good, amount);
                    available.Remove(c);
                    break;
                }
            }
        }
    }
}
