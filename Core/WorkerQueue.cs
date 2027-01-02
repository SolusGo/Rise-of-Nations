namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static void ClearWorkerQueue(Citizen worker)
    {
        worker.PendingTasks = null;
        worker.PausedWorkQueue = false;
    }

    // Queued intents own no cargo, construction funds, seats or job slots.
    // Jobs and resource targets are checked again when they reach the front.
    private bool WorkerTargetValid(int nation, WorkerTask task)
    {
        if (!OnMap(task.Destination) || task.Repair && task.Workplace <= 0) return false;
        if (!Enum.IsDefined(task.AfterBuilding)) return false;
        if (task.Ground != 0)
            return task.March == null && task.Delivery == null && task.Construction == 0 && task.Workplace == 0 &&
                task.Resource == null && QueuedGround(nation, task) != null;
        if (task.Delivery is { } shipment)
            return task.March == null && task.Construction == 0 && task.Workplace == 0 && task.Resource == null &&
                DeliveryProblem(nation, shipment) == null;
        if (task.March is { } march)
            return task.Resource == null && task.Workplace == 0 && task.Construction == 0 &&
                march.Action is Tactic.Move or Tactic.Hold or Tactic.Stop or Tactic.Regroup or Tactic.Home &&
                ValidMarch(nation, march) && Terrain.Walkable(task.Destination);
        if (task.Workplace != 0 || task.Construction != 0)
        {
            int target = task.Workplace != 0 ? task.Workplace : task.Construction;
            return task.Resource == null && (task.Workplace == 0 || task.Construction == 0) &&
                State.Buildings.TryGetValue(target, out var site) && site.Nation == nation && site.Health > 0 &&
                (task.Construction == 0 || NeedsConstruction(site) || IsRouteSegment(site.Kind));
        }
        if (task.Resource is not GatherSource source) return Terrain.Walkable(task.Destination);
        if (!OnMap(source.Position) || !float.IsFinite(source.Radius) || source.Radius <= 0) return false;
        if (source.Farm != 0) return State.Buildings.TryGetValue(source.Farm, out var field) &&
            field.Health > 0 && field.Nation == nation && Rules.Buildings[field.Kind].Crops > 0;
        if (source.WildGroup != 0) return WildById(source.WildGroup) != null;
        if (source.Ruin != 0) return State.Ruins.ContainsKey(source.Ruin);
        if (source.Resource == Resource.Wood)
            return source.Radius <= LoggingRange && TimberIn(source.Position, source.Radius).Trees > 0;
        return Terrain.Deposits.Any(d => d.Position == source.Position && DepositResource(d.Kind) == source.Resource);
    }

    public bool EditWorkerQueue(int nation, int id, int from, int to, Point? position = null)
    {
        if (!State.Citizens.TryGetValue(id, out var worker) || !CanOrder(worker, nation) ||
            worker.PendingTasks is not { } tasks || from < 0 || from >= tasks.Count || to < -1 || to >= tasks.Count)
            return false;
        WorkerTask task = tasks[from];
        if (position is Point goal)
        {
            if (to < 0 || task.Ground != 0 || task.Delivery != null || task.Workplace != 0 || task.Construction != 0 || task.Resource != null ||
                task.March?.Action is not (null or Tactic.Move) ||
                !OnMap(goal) || !Terrain.Walkable(goal) || BlocksMovement(nation, goal) ||
                TravelRoute(worker.Position, goal, nation).Count == 0) return false;
            task = task with { Destination = goal, March = null };
        }
        if (to >= 0 && !WorkerTargetValid(nation, task)) return false;
        tasks.RemoveAt(from);
        if (to >= 0) tasks.Insert(to, task);
        if (tasks.Count == 0) ClearWorkerQueue(worker);
        return true;
    }

    public bool InsertWorkerTask(int nation, int id, int index, WorkerTask task)
    {
        if (!State.Citizens.TryGetValue(id, out var worker) || !CanOrder(worker, nation) ||
            index < 0 || index > (worker.PendingTasks?.Count ?? 0) || worker.PendingTasks?.Count >= 8 ||
            worker.WorkOrder == WorkerOrder.Resupply || worker.WorkOrder == WorkerOrder.Freight && worker.Freight?.FinishTrip != true ||
            worker.Court != null || worker.Migration != null || !WorkerTargetValid(nation, task)) return false;
        (worker.PendingTasks ??= []).Insert(index, task);
        return true;
    }

    public bool PauseWorkerQueue(int nation, int id, bool paused)
    {
        if (!State.Citizens.TryGetValue(id, out var worker) || !CanOrder(worker, nation) ||
            worker.PendingTasks is not { Count: > 0 }) return false;
        worker.PausedWorkQueue = paused;
        return true;
    }

    public bool CancelWorkerTask(int nation, int id, bool clear = false)
    {
        if (!State.Citizens.TryGetValue(id, out var worker) || !CanOrder(worker, nation)) return false;
        if (worker.Freight is {FinishTrip:true, Loaded:false, Stops.Length:>0} && worker.Cargo==0)
            EndFreightRoute(nation,id);
        if (WorkerBlock(worker, nation) != null) return false;
        BeginWorkOrder(worker, WorkerOrder.Hold, preserveQueue: !clear);
        worker.Destination = worker.WorkPoint = worker.Position;
        if (!clear) AdvanceWorkerQueue(worker);
        return true;
    }

    private void RestoreWorkerOrders()
    {
        foreach (var worker in State.Citizens.Values)
        {
            if (worker.WorkOrder == WorkerOrder.Workplace && !ValidManualPost(worker))
                Release(worker);
            if (worker.WorkOrder != WorkerOrder.Workplace) worker.ManualGround = 0;
            if (worker.WorkOrder != WorkerOrder.Build || !Enum.IsDefined(worker.AfterBuilding))
                worker.AfterBuilding = AfterBuild.Hold;
            if (worker.AfterBuilding != AfterBuild.ReturnToWorkplace ||
                !State.Buildings.TryGetValue(worker.PreviousWorkplace,out var site) || site.Nation!=worker.Nation)
                worker.PreviousWorkplace = 0;
            if (worker.PendingTasks is { } tasks)
            {
                tasks.RemoveAll(t => t == null || !WorkerTargetValid(worker.Nation, t));
                if (tasks.Count > 8) tasks.RemoveRange(8, tasks.Count - 8);
            }
            if (worker.PendingTasks is not { Count: > 0 }) ClearWorkerQueue(worker);
        }
    }
}
