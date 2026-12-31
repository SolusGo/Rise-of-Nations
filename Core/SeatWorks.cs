using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void WorksBrief(Nation n,SeatBoard b,string title,string status,string goal,bool earned,string? crisis=null)
    {
        string era=CollectiveEra(n) switch{0=>"Hand tools",1=>"Guild workshops",2=>"Mechanised workshops",3=>"Power networks",_=>"Automated industry"};
        b.Describe(title,$"{n.Leader?.Name??"Vacancy"} · {era}\n{status}\nGoal · {goal}");
        b.Badge(goal,earned);if(crisis!=null)b.Warn(crisis);
    }
    private Building? WorksTarget(Nation n,int id)=>State.Buildings.TryGetValue(id,out var site) && site.Nation==n.Id &&
        site.Health>0 && (SettlementOf(site) is not {} town || Occupant(town)==null)?site:null;
    private static bool WorksDeposit(Building site)=>site.Kind is B.IronMine or B.Quarry;
    private bool WorksLocal(Building site,R r,int value)=>HasLocalInventories?
        AvailableNearby(site.Nation,r,BuildingEntrance(site))>=value:State.Nations[site.Nation].Amount(r)>=value;
    private int WorksMaterials(Building site)=>site.Complete?100:!HasLocalInventories?100:
        (int)Math.Clamp(100*(site.SiteMaterials?.Sum()??0)/Math.Max(1,Rules.Buildings[site.Kind].Cost.Where(p=>p.Key!=R.Gold).Sum(p=>p.Value)),0,100);
    private IEnumerable<Building> WorksLoads(Nation n)=>ReviewSites(n.Id).Where(site=>site.Nation==n.Id && GridLoad(site) &&
        site.Kind!=B.Substation && !Connected(site) && site.Design!.Paused==false && WorksTarget(n,site.Id)!=null);
    private void WorksBoard(Nation n,SeatBoard b)
    {
        var s=n.Seat;
        int grade=CollectiveEra(n);
        if(s.Number>=316){WorksPlants(n,b,grade);WorksPledges(n,b);return;}
        int V(string k)=>s.Read(k);
        void Set(string k,int v)=>s.Set(k,v);
        void Add(string k,int d=1)=>s.Add(k,d);
        int days=V("days"),risk=V("risk");
        var site=CollectiveSite(n,V("site"));
        switch(s.Number)
        {
            case 311:
            {
                var clerk=CareVolunteer(n,V("clerk"));
                var nominee=Trials(n).FirstOrDefault(c=>CareVolunteer(n,c.Id)!=null);
                var mines=CommerceHosts(n).Where(WorksDeposit).OrderBy(x=>x.Id==V("last")).Take(4).ToArray();
                WorksBrief(n,b,"The competing claims register",$"Registrar {clerk?.PersonalName??"vacant"} · Active #{site?.Id??0} · Reviews {days} · Productive shifts {V("shifts")}/2 · Claims honoured {V("concessions")} · Disputes {risk}/3\n"+
                    "Back one extractive trade at the other's expense. Two staffed reviews with matching national output close the contract. Repeating a claim invites a dispute.",
                    "Serve both stone and iron",V("metals")==3,risk>=2?"Disputed licences. Settle the claim or appoint a new registrar.":null);
                b.Offer("rights","Register mining rights",$"Appoint {nominee?.PersonalName??"a willing registrar"} to oversee extraction rights.",3,
                    clerk!=null || nominee==null?"No vacancy or willing registrar.":null,85,()=>
                {Set("clerk",nominee!.Id);Set("risk",0);return $"{nominee.PersonalName} opened the claims office.";});
                foreach(var mine in mines)
                {
                    int kind=mine.Kind==B.IronMine?2:1;
                    b.Offer("claim-"+mine.Id,$"License {mine.Kind} #{mine.Id}",$"{4+grade} days. +16% for this trade, −7% for the rival. {(mine.Id==V("last")?"A repeat raises disputes.":"Fresh claim.")}",1,
                        clerk==null || days>0 || risk>=2?"Open a clear register before issuing a licence.":null,mine.Id==V("last")?45:72,()=>
                    {
                        if(mine.Id==V("last"))Add("risk");
                        Set("site",mine.Id);Set("trade",kind);Set("days",4+grade);Set("shifts",0);
                        return $"Granted exclusive rights to #{mine.Id}.";
                    });
                }
                b.Offer("publish","Publish competing claims","List completed, staffed quarries and iron mines, reducing disputes by one.",0,
                    risk==0?"No disputed claims.":null,84,()=>{Add("risk",-1);return $"The register listed {mines.Length} bidders.";});
                b.Offer("settle","Arbitrate the licence","Close the active claim, clear disputes and open the next round to all bidders.",1,
                    risk==0 && days==0?"No disputed or active licence.":null,risk>=2 || days>0 && site==null?98:0,()=>
                {Set("days",0);Set("site",0);Set("last",0);Set("risk",0);Set("shifts",0);return "Claims reopened after arbitration.";});
                break;
            }
            case 312:
            {
                var project=WorksTarget(n,V("site"));
                var bids=ReviewSites(n.Id).Where(t=>t.Nation==n.Id && !t.Complete && WorksTarget(n,t.Id)!=null)
                    .OrderByDescending(t=>Builders(t)).ThenBy(t=>t.Progress).Take(4).ToArray();
                WorksBrief(n,b,"The development tender book",$"Bids authorised {V("bids")} · Site #{project?.Id??0} · Deadline {days} · Crew {(project==null?0:Builders(project))} · Materials {(project==null?0:WorksMaterials(project))}% · Completed {V("contracts")}\n"+
                    "Accept a live building site. Existing crews and haulers retain their orders. Finish before the deadline to build confidence. Unstaffed sites lose the speed bonus.",
                    "Complete three contracts on time",V("contracts")>=3,risk>0?"A contract failed. Settle the loss before bidding.":null);
                b.Offer("development","Authorise development tenders","Fund two bids. Construction still requires the usual local materials and builders.",4,
                    V("bids")>0?"Use existing tenders.":null,73,()=>{Set("bids",2);return "Two tenders authorised.";});
                foreach(var bid in bids)
                    b.Offer("bid-"+bid.Id,$"Contract {bid.Kind} #{bid.Id}",$"{Builders(bid)} builders · {WorksMaterials(bid)}% delivered · {5+grade} days · +12% construction while staffed.",0,
                        V("bids")==0 || days>0 || risk>0?"Need a tender and a clear schedule.":null,Builders(bid)>0?81:0,()=>
                    {Add("bids",-1);Set("site",bid.Id);Set("days",5+grade);Set("crews",Builders(bid)>0?1:0);Set("extended",0);return $"Contract accepted for #{bid.Id}.";});
                b.Offer("extend","Renegotiate a deadline","Buy three days once per site when deliveries stall or the crew needs more time.",2,
                    days==0 || V("extended")>0 || project==null || project.Complete?"No eligible open contract.":null,days<=2?88:0,()=>
                {Add("days",3);Set("extended",1);return "The deadline was extended.";});
                b.Offer("reconcile","Resolve a default","Close the failed contract and publish the loss. Construction can continue independently.",0,
                    risk==0?"No failed tender.":null,97,()=>{Set("risk",0);Set("site",0);Set("days",0);Set("crews",0);return "The dispute was resolved.";});
                break;
            }
            case 313:
            {
                var loads=WorksLoads(n).OrderByDescending(x=>x.Kind==B.Hospital).Take(4).ToArray();
                var stations=CommerceHosts(n).Where(x=>x.Kind==B.PowerStation).ToArray();
                int capacity=stations.Sum(st=>st.Design==null?GridCapacity:ServiceCapacity(st));
                WorksBrief(n,b,"The electricity dispatch desk",$"Network survey {V("grid")} · Generator capacity {capacity} · Open calls {loads.Length}{(loads.Length==4?"+":"")} · Fuel reserve {V("reserve")}/6 · Restorations {V("restored")} · Outage days {risk}\n"+
                    "Buy emergency fuel at a staffed generator. Choose an interrupted service in reach. Fuel is committed once and supplies only that site's current service day.",
                    "Restore three interrupted services",V("restored")>=3,risk>=3?"Prolonged outage. Restore a service or publish a rationing timetable.":null);
                b.Offer("grid","Survey the power network","Establish a dispatch register and identify unserved loads when electrical facilities exist.",3,
                    V("grid")>0?"Survey complete.":null,82,()=>{Set("grid",1);return "A grid register opened.";});
                var plant=stations.FirstOrDefault(t=>WorksLocal(t,R.Fuel,2));
                b.Offer("reserve","Stock an emergency generator","Commit two fuel beside a staffed power station to two emergency calls.",1,
                    V("grid")==0 || plant==null || V("reserve")>4?"Need register, two local fuel and space.":null,V("reserve")==0 && loads.Length>0?83:0,()=>
                {
                    SpendNear(n.Id,R.Fuel,2,BuildingEntrance(plant!));Add("reserve",2);
                    return $"Fuel from #{plant!.Id} committed to dispatch.";
                });
                foreach(var load in loads)
                {
                    var source=stations.FirstOrDefault(x=>x.Position.DistanceTo(load.Position)<=GridReach(x));
                    b.Offer("serve-"+load.Id,$"Restore {load.Kind} #{load.Id}","Spend one fuel reserve through a staffed station for power today.",0,
                        source==null || V("reserve")==0?"Need a staffed station within reach and emergency fuel.":null,load.Kind==B.Hospital?98:90,()=>
                    {
                        Add("reserve",-1);Add("restored");Set("risk",0);
                        load.Design!.PoweredUntil=Day;load.Design.FedBy=source!.Id;
                        return $"Service restored at {load.Kind} #{load.Id}.";
                    });
                }
                b.Offer("ration","Publish a rationing timetable","Acknowledge the outage. Clear public complaints at the cost of two days of lower industry.",0,
                    risk==0?"No unresolved outage.":null,risk>=3?78:0,()=>{Set("days",2);Set("risk",0);return "Rationing announced. Loads still need fuel.";});
                break;
            }
            case 314:
            {
                var stone=CommerceStock(n,R.Stone,4);var wood=CommerceStock(n,R.Wood,3);
                int batch=3+grade;
                WorksBrief(n,b,"The glass kilns",$"Cooling days {days} · Panes in store {V("stock")} · Finished {V("panes")} · Glazing {V("windows")} days · Optics {V("lenses")} days · Kiln wear {risk}/4\n"+
                    "Fire mineral glass from stone and timber near the national seat. Choose between glazing and optical instruments. Repeated firings require a refit.",
                    "Supply both windows and optics",V("uses")==3,risk>=4?"The kiln is closed until refitted.":null);
                b.Offer("glass","Fire a glass batch",$"Spend four stone and three wood to produce {batch} panes after two reviews.",4,
                    days>0 || risk>=4 || V("stock")+batch>20?"Wait for cooling, repair or clear stock.":stone.Problem??wood.Problem,V("stock")<4?74:0,()=>
                {stone.Debit();wood.Debit();Set("pending",batch);Set("days",2);return "The kiln was fired.";});
                b.Offer("windows","Glaze buildings","Use two panes for four days of faster house construction.",0,
                    V("stock")<2 || V("windows")>0?"Need two panes and an open glazing team.":null,63,()=>
                {Add("stock",-2);Set("windows",4);Set("uses",V("uses")|1);return "Glazing teams equipped.";});
                b.Offer("optics","Grind research lenses","Use three panes for five days of faster research.",1,
                    V("stock")<3 || V("lenses")>0?"Need three panes and an open workshop.":null,V("uses")==1?85:68,()=>
                {Add("stock",-3);Set("lenses",5);Set("uses",V("uses")|2);return "Optics delivered.";});
                b.Offer("refit","Refit the kiln","Remove all wear once the batch cools.",1,risk==0 || days>0?"The kiln is sound or cooling.":null,risk>=3?94:0,()=>
                {Set("risk",0);return "The kiln was refitted.";});
                break;
            }
            case 315:
            {
                var foundries=CommerceHosts(n).Where(t=>t.Kind==B.Foundry).Take(4).ToArray();
                bool ready=site is {Kind:B.Foundry} && (site.Factory?.Batches??0)>V("start") && WorksLocal(site,R.Steel,2);
                WorksBrief(n,b,"Steel delivery warrants",$"Contracts available {V("warrants")} · Foundry #{site?.Id??0} · Deadline {days} · Fresh batch {(ready?"available":"awaited")} · Deliveries {V("deliveries")} · Structural works {V("supply")} days\n"+
                    "Commission a staffed foundry. It must finish a new batch with real inputs, then deliver two local steel to structural works. Reserved freight remains protected.",
                    "Fulfil three steel deliveries",V("deliveries")>=3,risk>0?"Steel delivery missed. Cancel the penalty before signing again.":null);
                b.Offer("steel","Issue steel contracts","Authorise two foundry contracts. Normal iron, fuel and workforce costs still apply.",4,
                    V("warrants")>0?"Use existing contracts.":null,75,()=>{Set("warrants",2);return "Two steel contracts issued.";});
                foreach(var furnace in foundries)
                    b.Offer("forge-"+furnace.Id,$"Contract foundry #{furnace.Id}",$"Require a new steel batch and local delivery within {6+grade} days.",0,
                        V("warrants")==0 || days>0 || risk>0?"Clear the schedule and issue contracts.":null,75,()=>
                    {
                        Add("warrants",-1);Set("site",furnace.Id);Set("start",furnace.Factory?.Batches??0);Set("days",6+grade);
                        return $"Foundry #{furnace.Id} took the order.";
                    });
                b.Offer("deliver","Deliver structural steel","Spend two local steel for five days of faster construction and repairs.",0,
                    days==0 || !ready?"Need a new foundry batch and two nearby steel.":null,99,()=>
                {SpendNear(n.Id,R.Steel,2,BuildingEntrance(site!));Add("deliveries");Set("days",0);Set("supply",5);return "Steel delivered and installed.";});
                b.Offer("penalty","Accept late penalties","Terminate the failed order and resume bidding.",1,risk==0?"No late delivery.":null,93,()=>
                {Set("site",0);Set("risk",0);return "Penalty paid.";});
                break;
            }
        }
        WorksPledges(n,b);
    }
}
