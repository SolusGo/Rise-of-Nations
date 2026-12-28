namespace Sovereign.Core;

public enum AfterBuild { Hold, Automation, ReturnToWorkplace }

public sealed partial class Simulation
{
    private void FinishConstructionDuty(Citizen builder)
    {
        var requested=builder.AfterBuilding;
        int former=builder.PreviousWorkplace;
        if (requested==AfterBuild.Hold)
        {
            Release(builder);
            return;
        }
        Release(builder);
        // Explicit waypoints always take precedence over the fallback preference.
        if (builder.PendingTasks is { Count:>0 } || builder.WorkOrder!=WorkerOrder.Hold) return;
        if (requested==AfterBuild.Automation)
        {
            builder.WorkOrder=WorkerOrder.Automatic;
            return;
        }
        if (former==0) return;
        if (!State.Buildings.TryGetValue(former,out var office) || !office.Complete || office.Nation!=builder.Nation ||
            office.Health<=0 || NeedsConstruction(office))
        {
            Tell(builder.Nation,$"{builder.PersonalName} finished building. The former workplace is unavailable.");
            return;
        }
        var job=AssignWorkplace(builder.Nation,[builder.Id],former);
        if (job.Accepted==0)
            Tell(builder.Nation,$"{builder.PersonalName} could not return to work. {job.Results[0].Reason}");
    }

    // UI release never discards a loaded domestic delivery, a military supply
    // reservation, a passenger booking, or materials for an active construction.
    public List<OrderReceipt> ReturnToAutomation(int nation,IEnumerable<int> selection)
    {
        var results=new List<OrderReceipt>();
        foreach(int id in selection.Distinct())
        {
            if (!State.Citizens.TryGetValue(id,out var worker) || !CanOrder(worker,nation))
            {
                results.Add(new(id,default,"Worker unavailable"));
                continue;
            }
            var blocked=WorkerBlock(worker,nation);
            if (worker.Freight is {Loaded:false, Stops.Length:>0} && worker.Cargo==0 &&
                worker.Supply==null && worker.Resupply==null && worker.PausedDelivery==null &&
                worker.Migration==null && worker.Court==null)
                blocked=null;
            if (blocked==null)
            {
                BeginWorkOrder(worker,WorkerOrder.Automatic,false);
                worker.Destination=worker.Position;
            }
            results.Add(new(id,worker.Position,blocked));
        }
        return results;
    }

    private string? DeliveryProblem(int nation, FreightStop item, Citizen? carrier=null, bool loading=false)
    {
        if (!HasLocalInventories || !Enum.IsDefined(item.Material) || item.Material==Resource.Gold ||
            !float.IsFinite(item.Reserve) || item.Reserve<0 || !float.IsFinite(item.Target) || item.Target<=0 ||
            item.Priority is <0 or >2 || !OpenFreightStop(nation,item,out var source,out var receiver) ||
            !source.Complete || !receiver.Complete)
            return "Choose two compatible completed depots";
        if (loading)
        {
            if (FreightDemand(source,receiver,item.Material,item.Reserve,item.Target)<=.05f)
                return "No shipment available · check stock, reserves and incoming cargo";
            if (carrier==null || WorkerBlock(carrier,nation)!=null)
                return "Carrier unavailable or still carrying goods";
            var pickup=Entrance(source,carrier.Id);
            if (TravelRoute(carrier.Position,pickup,nation).Count==0 ||
                TravelRoute(pickup,Entrance(receiver,carrier.Id),nation).Count==0)
                return "No route to pickup or delivery";
        }
        return null;
    }

    // The queue stores only the request. Stock, capacity, travel and cart costs
    // remain under the same rules as a regular freight route at pickup.
    public List<OrderReceipt> QueueDelivery(int nation,IEnumerable<int> ids,FreightStop item,bool hireCarts)
    {
        var results=new List<OrderReceipt>();
        string? problem=DeliveryProblem(nation,item);
        var target=State.Buildings.GetValueOrDefault(item.Destination);
        Point point=target?.Position ?? default;
        if (problem==null && TravelRoute(BuildingEntrance(State.Buildings[item.Origin]),BuildingEntrance(target!),nation).Count==0)
            problem="No freight route between depots";
        WorkerTask task=new(point){Delivery=item,HireCarts=hireCarts};
        foreach (int id in ids.Distinct())
        {
            var worker=State.Citizens.GetValueOrDefault(id);
            string? why=problem ?? (worker==null || !CanOrder(worker,nation) ? "No available worker" :
                worker.PendingTasks?.Count>=8 ? "Queue full" : null);
            if (why==null && worker!=null && worker.PendingTasks is not {Count:>0} &&
                worker.WorkOrder==WorkerOrder.Automatic && worker.Cargo<=0 && !worker.PausedWorkQueue)
                why=DeliveryProblem(nation,item,worker,true);
            if (why==null && QueueWorkerTask(nation,[id],task)==0)
                why="Already committed to another route or mission";
            results.Add(new(id,point,why,why==null ? worker?.PendingTasks?.Count ?? 0 : 0));
        }
        return results;
    }

    private int BeginDelivery(Citizen carrier,FreightStop item,bool carts)
    {
        if (DeliveryProblem(carrier.Nation,item,carrier,true) is { } reason)
        {
            Tell(carrier.Nation,$"{carrier.PersonalName} skipped delivery. {reason}");
            return 0;
        }
        var stop=item with { Target=Math.Min(item.Target,DepotCapacity(State.Buildings[item.Destination],item.Material)) };
        return AssignFreightCrew(carrier.Nation,[carrier.Id],stop,carts,[stop],oneTrip:true);
    }
}
