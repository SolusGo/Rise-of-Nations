namespace Sovereign.Core;
public sealed partial class Simulation
{
    internal static void CheckStudyShipment(Balance rules,int seed,Action<Simulation,string> evidence)
    {
        var w=New(rules,seed,world:new(Nations:1,LocalStores:true,Ages:new(6)));
        var n=w.State.Nations[0];
        var school=w.State.Buildings.Values.Single(b=>b.Kind==BuildingKind.School);
        Point start=w.BuildingEntrance(school);
        var point=Enumerable.Range(0,36).Select(i=>start+Point.Polar(i*MathF.PI/18,53))
            .First(p=>w.Terrain.Walkable(p)&&w.Terrain.Walkable(p+new Point(0,4))&&w.TravelRoute(start,p,0).Count>0);
        var source=w.AddBuilding(0,BuildingKind.Warehouse,point,1);
        const string id="universities";
        var professor=w.State.Citizens.Values.First(c=>c.Workplace==school.Id);
        professor.Position=school.Position;professor.Activity=Activity.Working;professor.Path.Clear();
        var worker=w.IdleWorkers(0).First(c=>c.Id!=n.Leader?.Citizen);
        worker.WorkOrder=WorkerOrder.Hold;
        const Resource stone=Resource.Stone;
        foreach(var store in w.State.Buildings.Values)
            if(store.Inventory!=null)store.Inventory[(int)stone]=0;
        n.LegacyReserve[(int)stone]=0;
        source.Inventory=new float[Nation.ResourceCount];source.Inventory[(int)stone]=n.Stock[(int)stone]=20;
        w.RefreshPeople();w.RefreshAssignments();
        var issue=w.QueueTechnology(0,id);
        if(issue!=null)throw new InvalidOperationException(issue);
        var offer=w.NextResearchLoad(0)??throw new InvalidOperationException("No remote stone offered "+w.ResearchStatus(0,id));
        evidence(w,"study-supply");
        if(offer.Material!=stone||offer.Origin!=source.Id||!w.SendResearchLoad(0,worker.Id,offer)||w.NextResearchLoad(0)!=null)
            throw new InvalidOperationException("Incorrect research shipment");
        worker.Position=w.Entrance(source,worker.Id);
        w.CarryFreight(worker,worker.Freight!);
        if(worker.Cargo<2||w.LocalStock(source,stone)+worker.Cargo!=20)throw new InvalidOperationException("No loaded stone");
        var second=Load(rules,w.Save());
        var courier=second.State.Citizens[worker.Id];
        second.CancelStudyPlan(0);
        courier.Position=second.Entrance(second.State.Buildings[offer.Destination],courier.Id);
        second.CarryFreight(courier,courier.Freight!);
        if(courier.Cargo!=0||courier.Freight!=null||second.State.Nations[0].Amount(stone)!=20)
            throw new InvalidOperationException("Recall lost research freight");
        worker.Position=w.Entrance(w.State.Buildings[offer.Destination],worker.Id);
        w.CarryFreight(worker,worker.Freight!);w.AdvanceResearch();
        if(!n.Research.Funded.Contains(id)||n.Amount(stone)!=18)throw new InvalidOperationException("No local funding "+w.ResearchStatus(0,id));
        Console.WriteLine("Ages research load delivered. Mid-haul cancellation after reload preserved the full stone ledger.");
    }
}
