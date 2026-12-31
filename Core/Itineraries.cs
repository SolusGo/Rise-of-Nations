namespace Sovereign.Core;

public sealed record MarchIntent(Tactic Action, FormationPlan Plan, int Follow, float Radius, RetreatTo Refuge)
{
    public long Group { get; init; }
    public int Wing {get;init;}
    public Disposition? FieldOrder {get;init;}
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public Point Offset { get; init; }
}
public readonly record struct OrderReceipt(int Id, Point Destination, string? Problem = null, int Number = 0, bool Adjusted = false)
{
    public bool Accepted => string.IsNullOrEmpty(Problem);
}

public sealed partial class Simulation
{
    public bool PermittedTarget(int nation, Order order, FieldTarget target) =>
        ResolveFieldTarget(nation,order,target,out _,out _);

    private bool ValidStop(int nation, PlannedOrder entry)
    {
        if (!Enum.IsDefined(entry.Order) || !Enum.IsDefined(entry.Formation) || !float.IsFinite(entry.Destination.Length)) return false;
        if (entry.Objective != null) return PermittedTarget(nation,entry.Order,entry.Objective);
        if (entry.Intent is { } intent && !ValidMarch(nation, intent)) return false;
        return Terrain.Walkable(entry.Destination);
    }

    private bool ValidMarch(int nation, MarchIntent intent) =>
        Enum.IsDefined(intent.Action) && intent.Plan != null && Enum.IsDefined(intent.Plan.Shape) &&
        Enum.IsDefined(intent.Plan.Cohesion) && Enum.IsDefined(intent.Refuge) &&
        float.IsFinite(intent.Offset.Length) && (intent.Action is Tactic.Follow or Tactic.Escort
            ? FriendlyContact(nation,intent.Follow,out _) : intent.Follow == 0);

    private void ValidateItineraries()
    {
        foreach (var c in State.Citizens.Values)
        {
            if (c.SavedRoute is { } stops && (stops.Length is <1 or >8 || stops.Any(p => !float.IsFinite(p.Length) || !Terrain.Walkable(p))))
                c.SavedRoute=null;
            if (c.Orders.Count != 0)
            {
                c.Orders.RemoveAll(o => o == null || c.Unit == null || !ValidStop(c.Nation,o));
                if (c.Orders.Count > 8) c.Orders.RemoveRange(8,c.Orders.Count-8);
            }
            if (c.Orders.Count == 0) c.PauseOrders = false;
            if (c.Orders.Count < 2 || c.LoopRoute && !c.Orders.All(Reusable)) c.LoopRoute = false;
        }
    }

    public static bool Reusable(PlannedOrder entry) => entry.Order == Order.Move &&
        entry.Objective == null && entry.Intent?.Action is null or Tactic.Move;

    public bool EditStop(int nation, int id, int from, int to, Point? position = null)
    {
        if (!State.Citizens.TryGetValue(id,out var c) || c.Nation != nation || c.Embarked != 0 || c.Health <= 0) return false;
        if (c.Unit == null) return EditWorkerQueue(nation,id,from,to,position);
        if (from < 0 || from >= c.Orders.Count || to < -1 || to >= c.Orders.Count) return false;
        var entry = c.Orders[from];
        if (position is Point p)
        {
            if (!Reusable(entry) || to < 0 || !ValidStop(nation,entry with { Destination=p }) ||
                BlocksMovement(nation,p) || TravelRoute(c.Position,p,nation).Count == 0) return false;
            entry = entry with { Destination=p, Intent=null };
        }
        c.Orders.RemoveAt(from);
        if (to>=0) c.Orders.Insert(to,entry);
        if (c.Orders.Count==0) c.PauseOrders = false;
        if (c.Orders.Count<2) c.LoopRoute = false;
        return true;
    }

    public bool InsertStop(int nation,int id,int index, Point p,Formation formation)
    {
        if (!State.Citizens.TryGetValue(id,out var c) || c.Nation != nation || c.Embarked != 0 || c.Health <= 0 ||
            c.Reserved || index < 0 || !float.IsFinite(p.Length) || !Terrain.Walkable(p)) return false;
        if (BlocksMovement(nation,p) || TravelRoute(c.Position,p,nation).Count == 0) return false;
        if (c.Unit == null) return InsertWorkerTask(nation,id,index,new WorkerTask(p));
        if (c.Orders.Count>=8 || index>c.Orders.Count) return false;
        c.Orders.Insert(index,new PlannedOrder(Order.Move,p,formation));
        return true;
    }

    public List<OrderReceipt> DispatchTactic(int nation,IEnumerable<int> selection,Tactic tactic,Point p,
        FormationPlan plan,bool queue=false,int follow=0,float radius=12,RetreatTo refuge=RetreatTo.Settlement)
    {
        var slots = PlanOrder(nation, selection, tactic, p, plan, false, follow, radius, refuge, false, queue);
        var results = new List<OrderReceipt>(slots.Count);
        foreach (var slot in slots)
            results.Add(new(slot.Id, slot.Position, slot.Error, slot.Number, slot.Adjusted));
        return results;
    }

    private static bool NeedsQueue(Citizen c) => c.Moving || (c.Unit != null
        ? c.PauseOrders || c.Orders.Count != 0 || c.Order != Order.Hold || c.Activity == Activity.Fighting
        : c.PausedWorkQueue || c.PendingTasks is { Count: > 0 } ||
            c.WorkOrder is not (WorkerOrder.Automatic or WorkerOrder.Hold));

    private int EnqueueMarch(Citizen c, Point destination, MarchIntent intent)
    {
        if (c.Unit == null)
        {
            int index = c.PendingTasks?.Count ?? 0;
            return InsertWorkerTask(c.Nation, c.Id, index, new WorkerTask(destination) { March = intent }) ? index + 1 : 0;
        }
        var entry = new PlannedOrder(MilitaryAction(intent.Action), destination, intent.Plan.Shape) { Intent = intent };
        c.Orders.Add(entry);
        if (!Reusable(entry)) c.LoopRoute = false;
        c.ManualMilitaryOrder = true;
        c.AwaitingDeployment = false;
        c.JoiningCompany = c.RallySource = 0;
        c.DeploymentRally = null;
        EndRetreat(c);
        return c.Orders.Count;
    }

    private bool StartQueuedMarch(Citizen person, Point destination, MarchIntent order)
    {
        var wing=InWing(person);
        _fieldDispatch=wing!=null&&order.Wing==wing.Id&&order.FieldOrder!=null;
        try
        {
            bool accepted=PlanOrder(person.Nation,[person.Id],order.Action,destination,order.Plan,
                false,order.Follow,order.Radius,order.Refuge,true,false,order)[0].Accepted;
            if(accepted && _fieldDispatch && order.FieldOrder is {} field)
            {
                wing!.Plan=order.Plan;wing.Target=field.Target;wing.Action=field.Action;
                var f=person.Field!;
                f.UnderOrders=true; f.Post=person.OrderPoint;
                f.Aim=SlotFace(order.Plan,person.OrderPoint-wing.Target);
                f.Ready=Tick+Rules.TickRate;
            }
            return accepted;
        }
        finally{_fieldDispatch=false;}
    }
}
