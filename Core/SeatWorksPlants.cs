using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private bool WorksFactory(Building b)=>b.Kind!=B.PowerStation && Rules.Buildings[b.Kind].Recipe?.Product!=null;
    private int WorksGradient(Building site)
    {
        float height=Terrain.Height(site.Position);
        float range=0;
        for(int i=0;i<6;i++)
        {
            Point edge=site.Position+Point.Polar(i*MathF.Tau/6,7);
            if(VisibilityAt(site.Nation,edge)!=Sight.Unexplored && Terrain.Walkable(edge))
                range=Math.Max(range,Math.Abs(Terrain.Height(edge)-height));
        }
        return Math.Clamp(1+(int)(range*.65f),1,4);
    }
    // Retirement is strictly opt-in. Merely surveying the yard must never cancel
    // repairs, ferry bookings, queued orders, assignments or an escort's duty.
    private Building? WorksBerth(Nation n,Vessel ship)
    {
        if(ship.Nation!=n.Id || ship.Health<=0 || ship.Repair!=null || ship.Passengers.Length!=0 ||
            ship.Hold.Any(x=>x!=0) || ship.CargoLots is {Count:>0} || ship.MedicalStores>0 ||
            ship.PauseSeaOrders || ship.SeaBlock!=null || !FreeForRepairs(ship) || HasAges && Wing(n.Id,-ship.Id)!=null ||
            State.Vessels.Values.Any(v=>v.Escort?.Ship==ship.Id) ||
            Docked(ship,ship.HomePort) is not {} port || !SiteOperational(port) || port.VesselWork!=null)return null;
        foreach(int id in ship.Crew)
        {
            if(!State.Citizens.TryGetValue(id,out var c) || c.Health<=0 || c.Embarked!=ship.Id || c.Nation!=n.Id)return null;
            Point landing=Entrance(port,id);
            if(!Terrain.Walkable(landing) || BlocksMovement(n.Id,landing))return null;
        }
        return port;
    }
    private int WorksSalvage(Vessel ship,int grade)
    {
        var rule=Rules.Vessels[ship.Kind];
        return (int)MathF.Floor(rule.Cost.GetValueOrDefault(R.Wood)*(.25f+grade*.04f)*Math.Min(1,ship.Health/rule.Health));
    }
    private void WorksPlants(Nation n,SeatBoard b,int grade)
    {
        var s=n.Seat;
        int V(string k)=>s.Read(k);
        void Set(string k,int v)=>s.Set(k,v);
        void Add(string k,int d=1)=>s.Add(k,d);
        int days=V("days"),risk=V("risk");
        var site=CollectiveSite(n,V("site"));
        switch(s.Number)
        {
            case 316:
            {
                int forest=s.Read("cover",10);
                var camps=CommerceHosts(n).Where(x=>x.Kind==B.LumberCamp && Terrain.NearDeposit(x.Position,DepositKind.Forest)).Take(3).ToArray();
                int demand=ReviewSites(n.Id).Count(x=>x.Nation==n.Id && !x.Complete && x.Health>0 && Rules.Buildings[x.Kind].Cost.ContainsKey(R.Wood));
                WorksBrief(n,b,"The forest rotation",$"Permits {V("permits")} · Forest cover {forest}/10 · Timber sites waiting {demand} · Camp #{site?.Id??0} · Reviews {days} · Fulfilled {V("harvests")}\n"+
                    "A managed cut costs three cover. Intensive cutting costs five and helps active construction. Each idle review restores one cover. Only working camps with recorded timber production count.",
                    "Fulfil four concessions and recover to eight cover",V("harvests")>=4 && forest>=8,forest<3 || risk>0?"The concession needs time to regrow or a new planting.":null);
                b.Offer("concession","Award forestry concessions","Issue two permits. Staff a lumber camp near woodland to begin cutting.",3,
                    V("permits")>0?"Outstanding permits remain.":null,75,()=>{Set("permits",2);return "Two concessions issued.";});
                b.Offer("rotation",V("rotation")==1?"Resume ordinary rotation":"Protect woodland corridors",
                    "Protection doubles idle regrowth and reduces timber efficiency by 6%. Change between cuts.",0,
                    days>0 || V("permits")==0?"Need an unused permit and no active cut.":null,V("rotation")==0 && forest<5?80:0,()=>
                {Set("rotation",1-V("rotation"));return V("rotation")==1?"Woodland corridors now protected.":"Ordinary rotation resumed.";});
                foreach(var camp in camps)
                foreach(int cost in new[]{3,5})
                {
                    bool heavy=cost==5;
                    b.Offer($"cut-{cost}-{camp.Id}",$"{(heavy?"Intensive":"Managed")} cut #{camp.Id}",$"Spend {cost} cover for three reviews. {(heavy?"Accelerate timber and construction.":"Accelerate timber alone.")}",0,
                        V("permits")==0 || forest<cost || days>0 || risk>0?"Need a permit, sufficient cover and a clear rotation.":null,
                        V("fallow")>0?0:heavy && demand>0 && forest>=8?83:!heavy && forest>=6?72:0,()=>
                    {Set("cover",forest-cost);Add("permits",-1);Set("site",camp.Id);Set("cut",cost);Set("days",3);Set("shifts",0);return $"Work authorised at #{camp.Id}.";});
                }
                b.Offer("plant","Finance replanting",$"End any cut, recover {3+grade} cover and settle failed harvests.",1,
                    forest==10 && risk==0?"Woodland fully recovered.":null,risk>0 || forest<3?99:0,()=>
                {Set("cover",Math.Min(10,forest+3+grade));Set("days",0);Set("risk",0);Set("site",0);return "The new forest rotation began.";});
                break;
            }
            case 317:
            {
                var options=CommerceHosts(n).Where(t=>t.Kind is B.TownHall or B.Quarry or B.IronMine or B.PowerStation)
                    .Take(8).Select(x=>(Site:x,Heat:WorksGradient(x))).OrderByDescending(x=>x.Heat).Take(3).ToArray();
                var evacuees=site==null?[]:CareNeighbours(n,site.Position,15).Where(c=>HealthAvailable(n,c)).Take(4).ToArray();
                var shelter=site==null?null:CommerceHosts(n).Where(t=>t.Kind is B.MeetingHouse or B.TownHall or B.House &&
                    t.Position.DistanceTo(site.Position)>18 && SameShore(site.Position,t.Position)).MinBy(t=>t.Position.DistanceTo(site.Position));
                WorksBrief(n,b,"The geothermal survey",$"Survey {V("survey")} · Site #{site?.Id??0} · Gradient {V("heat")}/4 · Pressure {risk}/12 · Reviews {days} · Completed cycles {V("cycles")}\n"+
                    "Local relief determines heat yield. Higher ground variation boosts industry but builds pressure faster. Pressure ten forces a shutdown. Choose venting or send willing idle residents to a safe shelter.",
                    "Finish three cycles with a relief plan",V("cycles")>=3 && V("plans")>0,risk>=8?"Pressure warning. Vent or evacuate before resuming extraction.":null);
                b.Offer("geology","Map geothermal potential","Survey visible terrain near working mines, quarries, generators and the capital.",3,
                    V("survey")>0?"Survey complete.":null,75,()=>{Set("survey",1);return "Heat gradients mapped.";});
                foreach(var option in options)
                    b.Offer("heat-"+option.Site.Id,$"Draw heat at #{option.Site.Id}",$"Three reviews. Industry +{option.Heat*4}%. Pressure +{option.Heat} each day.",0,
                        V("survey")==0 || days>0 || risk>=8?"Survey first and vent any excess pressure.":null,risk+option.Heat*3<10?66+option.Heat:0,()=>
                    {Set("site",option.Site.Id);Set("heat",option.Heat);Set("days",3);return "The geothermal cycle started.";});
                b.Offer("plan","Draw up a relief plan","Reduce pressure gain by one each day of the next cycle.",1,
                    V("survey")==0 || V("plan")>0 || days>0?"Survey first and wait between cycles.":null,78,()=>
                {Set("plan",1);Add("plans");return "Emergency relief was funded.";});
                b.Offer("vent","Vent the field","Stop the cycle and bring pressure down to zero. No workers are reassigned.",0,
                    risk==0 && days==0?"No active pressure.":null,risk>=7?96:0,()=>
                {Set("days",0);Set("risk",0);Set("plan",0);return "The field was vented.";});
                b.Offer("evacuate","Evacuate volunteers",$"Shut down and move {evacuees.Length} free residents to shelter #{shelter?.Id??0}. No queued or manual orders change.",0,
                    risk<6 || shelter==null || evacuees.Length==0?"Need elevated pressure, a shelter and willing idle residents.":null,risk>=9?99:0,()=>
                {
                    if(!HealthJourney(n,shelter!.Position,evacuees))return "No safe evacuation route. Venting is available.";
                    Set("risk",0);Set("days",0);Set("plan",0);Add("evacuated",evacuees.Length);
                    return $"Sent {evacuees.Length} volunteers towards #{shelter.Id}.";
                });
                break;
            }
            case 318:
            {
                var lines=CommerceHosts(n).Where(WorksFactory).Take(4).ToArray();
                string shift=V("shift")==2?"Double":"Single";
                WorksBrief(n,b,"The production rota",$"Production office {V("line")} · Plant #{site?.Id??0} · {shift} shift · Service threshold {s.Read("limit",6)} · Wear {risk}/10 · Finished runs {V("runs")}\n"+
                    "Single shifts add 6% industry, doubles add 15% and triple wear. Automatic maintenance consumes a local tool at the chosen threshold. Factory orders and pause controls are preserved.",
                    "Record six runs and two scheduled services",V("runs")>=6 && V("serviced")>=2,risk>=8?"Line bonus suspended. Supply tools or service the line manually.":null);
                b.Offer("line","Fund a production line","Establish a rota. Assign it to an operating factory when ready.",4,
                    V("line")>0?"Production office is open.":null,77,()=>{Set("line",1);Set("limit",6);return "Production office opened.";});
                foreach(var factory in lines)
                    b.Offer("line-"+factory.Id,$"Schedule {factory.Kind} #{factory.Id}","Start single shifts. Only new batches count, and wear carries over.",0,
                        V("line")==0 || site==factory?"Need a production office and a different line.":null,site==null?76:0,()=>
                    {Set("site",factory.Id);Set("start",factory.Factory?.Batches??0);Set("shift",1);Set("shield",0);return "The new line entered rotation.";});
                b.Offer("shift",V("shift")==2?"Return to single shift":"Adopt double shifts","Faster operation raises maintenance expense.",0,
                    site==null || risk>=8?"Need a working, serviced line.":null,V("shift")==1 && risk<3?61:0,()=>
                {Set("shift",3-V("shift"));return "Shift schedule updated.";});
                b.Offer("schedule","Change the service interval","Alternate between preventive service at four wear and economy service at six wear.",0,
                    V("line")==0?"Fund the line first.":null,0,()=>{Set("limit",10-V("limit"));return $"Maintenance set for {V("limit")} wear.";});
                b.Offer("service","Hire a maintenance crew","Clear all wear using paid outside labour.",2,
                    risk==0?"No service needed.":null,risk>=7?95:0,()=>{Set("risk",0);return "The line was serviced.";});
                break;
            }
            case 319:
            {
                var second=CollectiveSite(n,V("second"));
                int span=45+grade*15;
                var sources=CommerceHosts(n).Where(x=>x.Kind==B.Foundry).Take(4).ToArray();
                var users=CommerceHosts(n).Where(x=>x.Kind==B.Toolworks && site!=null && x.Position.DistanceTo(site.Position)<=span).Take(4).ToArray();
                WorksBrief(n,b,"The manufacturing federation",$"Charter {V("district")} · Steel #{site?.Id??0} → tools #{second?.Id??0} · Stage {V("stage")}/2 · Deadline {days} · Chains {V("chains")}\n"+
                    $"Pair a foundry and toolworks within {span} m. Each must complete a new batch in sequence. Ordinary freight moves all inputs. Completed chains speed hauling for five days.",
                    "Complete three production chains",V("chains")>=3,risk>0?"Production chain stalled. Reopen the district and restore the freight connection.":null);
                b.Offer("district","Charter a manufacturing district","Fund a steel and tools supply district.",4,V("district")>0?"Charter active.":null,79,()=>
                {Set("district",1);return "Industry charter approved.";});
                b.Offer("priority",V("priority")==1?"Prioritise normal output":"Prioritise district freight",
                    "Prioritising freight during a contract adds 8% hauling at a cost of 4% industry.",0,
                    V("district")==0?"Charter a district first.":null,V("priority")==0 && V("stage")==2?51:0,()=>
                {Set("priority",1-V("priority"));return V("priority")==1?"Freight now has priority.":"Normal production restored.";});
                foreach(var source in sources)
                    b.Offer("source-"+source.Id,$"Appoint foundry #{source.Id}","Select the steel supplier. Existing unfinished production remains at the plant.",0,
                        V("district")==0 || source==site || days>0 || risk>0?"Need an open charter and a new supplier.":null,site==null?76:0,()=>
                    {Set("site",source.Id);Set("second",0);return "The foundry joined the district.";});
                foreach(var user in users)
                    b.Offer("link-"+user.Id,$"Contract toolworks #{user.Id}",$"Record steel and tool output in that order within {7+grade} reviews.",0,
                        days>0 || risk>0?"Resolve the existing contract.":null,80,()=>
                    {Set("second",user.Id);Set("start",site!.Factory?.Batches??0);Set("stage",1);Set("days",7+grade);return "Production began with the foundry.";});
                b.Offer("reset","Reopen the district","Release the agreement without changing factory queues or freight orders.",0,
                    V("site")==0 && risk==0?"No active district.":null,risk>0?93:0,()=>
                {Set("site",0);Set("second",0);Set("stage",0);Set("days",0);Set("risk",0);return "District ready for new partners.";});
                break;
            }
            case 320:
            {
                var hull=State.Vessels.GetValueOrDefault(V("hull"));
                var yard=hull==null?null:WorksBerth(n,hull);
                int wood=yard==null?0:WorksSalvage(hull!,grade);
                var available=s.Read("yard")==0?[]:State.Vessels.Values.Where(x=>WorksBerth(n,x)!=null && WorksSalvage(x,grade)>0)
                    .OrderBy(x=>x.Health/Rules.Vessels[x.Kind].Health).Take(4).ToArray();
                WorksBrief(n,b,"The retirement register",$"Yard licence {V("yard")} · Proposal #{V("hull")} · Recoverable timber {wood} · Retired {V("retired")} · Reclaimed wood {V("wood")}\n"+
                    "Only empty, idle vessels at their working home port qualify. Two separate approvals are required. Live orders, bookings, patrols, repairs and escorts block retirement. Crew return ashore.",
                    "Reclaim thirty wood from retired hulls",V("wood")>=30,risk>0?"Retirement conditions changed. Withdraw the proposal or bring the vessel back into compliance.":null);
                b.Offer("yard","License a breakers’ yard","Authorise retirement inspections in working home ports.",4,V("yard")>0?"Licence issued.":null,76,()=>
                {Set("yard",1);return "Retirement inspections authorised.";});
                foreach(var candidate in available)
                    b.Offer("mark-"+candidate.Id,$"Inspect {candidate.Kind} #{candidate.Id}",$"Propose retirement for {WorksSalvage(candidate,grade)} wood. No orders change.",0,
                        V("hull")>0?"Resolve the open proposal.":null,n.Computer && candidate.Health<Rules.Vessels[candidate.Kind].Health*.25f?55:0,()=>
                    {Set("hull",candidate.Id);return $"Retirement proposed for #{candidate.Id}. Final approval required.";});
                b.Offer("break","Permanently dismantle this vessel",$"Remove ship #{V("hull")}, land {hull?.Crew.Length??0} crew and put {wood} wood into port #{yard?.Id??0}. Irreversible.",0,
                    yard==null || wood<=0?"Inspect an eligible vessel first.":CargoSpace(yard,R.Wood)<wood?"Make room for timber at the port.":null,n.Computer?80:0,()=>
                {
                    hull!.Passengers=hull.Crew;hull.Crew=[];
                    LandPassengers(hull,yard!,false);
                    if(HasLocalInventories)(yard!.Inventory??=new float[Nation.ResourceCount])[(int)R.Wood]+=wood;
                    n.Stock[(int)R.Wood]+=wood;
                    Set("landing",yard!.Id);Set("lot",wood);
                    State.Vessels.Remove(hull.Id);Add("retired");Add("wood",wood);Set("hull",0);Set("risk",0);
                    return $"{hull.Kind} #{hull.Id} retired. Recovered {wood} wood at #{yard!.Id}.";
                });
                b.Offer("withdraw","Withdraw a retirement proposal","Release the register entry without touching the ship.",0,V("hull")==0?"No proposal.":null,risk>0?99:0,()=>
                {Set("hull",0);Set("risk",0);return "Retirement proposal withdrawn.";});
                break;
            }
        }
    }
}
