using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;
public sealed partial class Simulation
{
    private sealed partial class TransitOffice
    {
        IEnumerable<Building> Ports()=>Sites().Where(x=>IsPort(x.Kind)).Take(8);
        IEnumerable<Vessel> Fleet()=>World.Vessels.Values.Where(x=>x.Nation==n.Id&&x.Health>0&&sim.HasCrew(x)).Take(10);
        Vessel? Ship()=>World.Vessels.TryGetValue(R("ship"),out var v)&&v.Nation==n.Id&&v.Health>0&&sim.HasCrew(v)?v:null;

        void Shipping()
        {
            var ship=Ship();var target=Site("to");int crates=s.Read("crates",1);
            if(b==null)
            {
                if(!Active)return;
                if(ship==null||target==null||Due)
                    Finish(false,"sailings","","The manifest expired. Remaining cargo is still aboard the ship.");
                return;
            }
            Show("Container manifests",$"Vessel #{R("ship")} · destination #{R("to")} · crates {crates} × four timber · clearances {R("sailings")}\nLoad a crewed cargo ship using the harbour controls. Register timber before reaching the destination. Navigate normally, then clear the manifest while docked. No automatic course changes.",
                "Port to port",R("sailings")>=3,"A ship missed the berth. Reissue the manifest.");
            Choice("manifest","Issue shipping papers",$"Authorise {2+era} voyages. Clear six disruption.",4,Crisis||R("permits")==0?14:0,
                ()=>{Set("permits",2+era);Risk(-6);},Active||R("permits")>0&&!Crisis?"Manifest active.":null);
            Choice("crates","Change container count",$"Set the shipment to {crates%4+1} four-timber crates.",0,0,
                ()=>Set("crates",crates%4+1),Active?"Manifest sealed.":null);
            foreach(var v in Fleet().Where(x=>x.Kind==VesselKind.CargoShip&&!x.ReservedForPassage&&x.Commerce==null))
                Choice("vessel"+v.Id,"Register ship #"+v.Id,$"Currently carrying {v.Hold[(int)Resource.Wood]:0.#} timber. No crew or navigation changes.",0,
                    ship==null&&v.Hold[(int)Resource.Wood]>=4*crates?9:0,()=>Set("ship",v.Id),
                    Active||v==ship||R("permits")==0?"Select a different ship under a valid permit.":null);
            foreach(var port in Ports())
                Choice("port"+port.Id,"Reserve berth #"+port.Id,$"Deliver {4*crates} loaded timber within {8+era} days. Unload before expiry.",0,
                    ship?.Moving==true&&ship.Path[^1].DistanceTo(port.Position)<15?12:0,()=>{
                        Set("to",port.Id);Add("permits",-1);Set("until",Day+8+era);
                    },ship==null||Active||R("permits")==0||ship.Hold[(int)Resource.Wood]<4*crates||ship.Position.DistanceTo(port.Position)<15?
                        "Need a loaded ship away from the receiving berth and a valid permit.":null);
            bool docked=ship!=null&&target!=null&&sim.Docked(ship,target.Id)!=null&&ship.Commerce==null&&!ship.ReservedForPassage;
            Choice("unload","Clear and unload the manifest","Transfer the entire pledged timber into the receiving store. Earn up to one market gold per crate.",0,16,()=>{
                float moved=sim.TransferShipCargo(n.Id,ship!.Id,target!.Id,Resource.Wood,4*crates,false);
                if(moved>=4*crates){sim.EarnMarketIncome(n,crates);Finish(true,"sailings",$"{moved} timber unloaded.","");}
            },!Active||!docked||ship!.Hold[(int)Resource.Wood]<4*crates||sim.CargoSpace(target!,Resource.Wood,ship.Id)<4*crates?
                "Requires the registered ship docked at its berth, promised cargo and receiving space.":null);
        }

        void Canal()
        {
            var first=Site("from");var second=Site("to");var ship=Ship();
            int depth=R("depth");
            if(b==null)
            {
                if(depth>0&&Day%4==0)Add("depth",-1);
                if(!Active)return;
                bool arrived=ship!=null&&second!=null&&depth>0&&sim.Docked(ship,second.Id)!=null;
                if(arrived||ship==null||first==null||second==null||Due||depth==0)
                {
                    if(arrived){Set("from",second!.Id);Set("to",first!.Id);Set("ship",0);}
                    Finish(arrived,"passages","The pilot cleared this passage. The return lane is open.","The dredged lane failed or the ship missed its slot.");
                }
                return;
            }
            Show("Pilotage and channel rights",$"Lock #{R("from")} → #{R("to")} · depth {depth}/5 · vessel #{R("ship")} · transits {R("passages")}\nSurvey an existing navigable waterway between owned ports. Dredging consumes stone and supports sailing. Authorise one crewed vessel at a time. A completed passage reverses the lane.",
                "Working waterway",R("passages")>=4,"A passage slot expired. Reopen pilotage or restore depth.");
            Choice("passage","Grant pilotage rights",$"Authorise {3+era} passages and clear six disruption.",3,Crisis||R("permits")==0?14:0,
                ()=>{Set("permits",3+era);Risk(-6);},Active||R("permits")>0&&!Crisis?"Pilotage active.":null);
            foreach(var port in Ports())
            {
                Choice("intake"+port.Id,"Set intake #"+port.Id,"Choose an origin for a new channel. Existing depth is lost.",0,first==null?10:0,
                    ()=>{Set("from",port.Id);Set("to",0);Set("depth",0);},Active||port==first||R("permits")==0?"Needs a new origin and no active transit.":null);
                if(first==null||port==first)continue;
                Choice("outlet"+port.Id,"Survey outlet #"+port.Id,"Survey navigable water. An open route costs six local stone for initial locks and five depth.",0,second==null?9:0,()=>{
                    if(sim.Berth(first.Position) is not {} a||sim.Berth(port.Position) is not {} z||a.DistanceTo(z)<8||sim.Water.Route(a,z).Count==0)
                    {Report("Survey rejected","No navigable connection between these berths.");return;}
                    Use(Resource.Stone,6,first);Set("to",port.Id);Set("depth",5);
                },Active||port==second||!Have(Resource.Stone,6,first)?"Needs a new terminus, stone and no booked vessel.":null);
            }
            foreach(var v in Fleet())
                Choice("permit"+v.Id,"Allocate passage to #"+v.Id,"Reserve a passage for this vessel. Sail to the opposite port under the existing navigation controls.",0,
                    n.Computer?0:8,()=>{Set("ship",v.Id);Set("until",Day+8+era);Add("permits",-1);},
                    Active||first==null||second==null||depth==0||R("permits")==0||sim.Docked(v,first.Id)==null?
                        "Requires a docked vessel at the intake and an open, licensed channel.":null);
            Choice("dredge","Dredge and repair","Restore five depth and clear six disruption for four local stone.",1,depth<=1?13:0,
                ()=>{Use(Resource.Stone,4,first);Set("depth",5);Risk(-6);},first==null||second==null||depth>=5||!Have(Resource.Stone,4,first)?"Requires a silting channel and four stone.":null);
            Choice("retire","Relinquish pilotage","Close the channel office without changing vessel orders.",0,0,
                ()=>{Set("depth",0);Set("permits",0);Set("from",0);Set("to",0);},Active||R("permits")==0?"Requires uncommitted rights.":null);
        }

        void Crossing()
        {
            var start=Site("from");var end=Site("to");
            int life=R("safe");
            var visitor=R("guest")>0?World.Nations.ElementAtOrDefault(R("guest")-1):null;
            if(b==null)
            {
                if(life==0)return;
                bool intact=start!=null&&end!=null&&(visitor==null||Known(visitor)&&sim.MayUseGate(visitor.Id,n.Id));
                for(int i=0;intact&&i<R("span");i++)
                    intact=Site("road"+i) is {Kind:B.Road} deck&&deck.Health>=sim.MaxStructureHealth(deck)*.5f;
                Set("safe",intact?life-1:0);
                if(R("safe")==0){Risk(6);Report("Bridge closure","The road span needs renewed access or structural repairs.",-3);}
                return;
            }
            Show("Crossing commission",$"Abutments #{R("from")} → #{R("to")} · road span {R("span")} · inspection in {life} days · access {visitor?.Name??"domestic"}\nReinforce a connected road crossing with 3–24 completed sections for ten timber and four stone. Damaged sections, lost passage rights or overdue inspections close the commission. Active crossings grant 10% roadworks.",
                "Master of crossings",R("crossings")>=2&&life>0,"Access has failed. Repair the road and renew the agreement.");
            Choice("plans","Prepare a crossing plan","Select a new span, ending previous maintenance, and clear six disruption.",4,
                Crisis||R("survey")==0&&life==0?14:0,
                ()=>{Set("survey",1);Set("from",0);Set("to",0);Set("span",0);Set("safe",0);Set("guest",0);Risk(-6);},
                R("survey")>0&&!Crisis?"Survey active.":null);
            foreach(var road in Sites().Where(x=>x.Kind==B.Road).Take(24))
            {
                Choice("pier"+road.Id,"Abutment #"+road.Id,"Choose this road section as the first or second abutment.",0,
                    start==null||end==null&&road.Position.DistanceTo(start.Position)>=4?9:0,
                    ()=>Set(start==null?"from":"to",road.Id),R("survey")==0||road==start||road==end||start!=null&&start.Position.DistanceTo(road.Position)<4?
                        "Need a survey and distinct abutments at least four metres apart.":null);
            }
            foreach(var host in World.Nations.Where(Known))
                Choice("access"+host.Id,"Recognise access · "+host.Name,"Recognise existing passage rights. If revoked, the crossing commission closes.",0,0,()=>Set("guest",host.Id+1),
                    R("survey")==0||!sim.MayUseGate(host.Id,n.Id)?"Needs a survey and active passage rights.":null);
            Choice("build","Reinforce the crossing",$"Consume ten timber and four stone after verifying each section. Inspect within {8+era} days.",0,12,()=>{
                var queue=new Queue<Building>();var parent=new Dictionary<int,int>{{start!.Id,0}};queue.Enqueue(start);
                while(queue.Count>0&&parent.Count<=128&&!parent.ContainsKey(end!.Id))
                {
                    var road=queue.Dequeue();
                    foreach(var next in sim.RoadNeighbors(road).Where(OpenSite).OrderBy(x=>x.Id))
                        if(parent.TryAdd(next.Id,road.Id))queue.Enqueue(next);
                }
                if(!parent.ContainsKey(end!.Id)){Report("Survey failed","No connected road corridor.");return;}
                var span=new List<int>();
                for(int i=end.Id;i!=0;i=parent[i])span.Add(i);
                if(span.Count is <3 or >24){Report("Span refused","Choose a crossing of 3–24 sections.");return;}
                Use(Resource.Wood,10,start);Use(Resource.Stone,4,start);
                for(int i=0;i<span.Count;i++)Set("road"+i,span[i]);
                Set("span",span.Count);Set("safe",8+era);Set("survey",0);Add("crossings");Risk(-6);
                Report("Crossing accepted",$"{span.Count} reinforced road sections.",2);
            },R("survey")==0||start==null||end==null||!Have(Resource.Wood,10,start)||!Have(Resource.Stone,4,start)?
                "Set the abutments and provide timber and stone near the first section.":null);
            Choice("maintain","Renew the deck","Spend three local timber to extend inspection cover and clear six disruption. Broken sections still need repairs.",0,
                life<=2?15:0,()=>{Use(Resource.Wood,3,start);Set("safe",8+era);Risk(-6);},
                start==null||end==null||R("span")==0||life>3||!Have(Resource.Wood,3,start)?"Need a due crossing and three timber.":null);
        }
    }
}
