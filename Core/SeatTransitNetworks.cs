using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;
public sealed partial class Simulation
{
    private sealed partial class TransitOffice
    {
        void Rail()
        {
            var train=World.Trains.GetValueOrDefault(R("train"));
            var line=train!=null?World.Railways.GetValueOrDefault(train.Line):null;
            if(b==null)
            {
                if(!Active)return;
                bool running=train!=null&&line!=null&&line.Nation==n.Id&&!line.Closed&&line.Health>0;
                bool passengers=R("coach")==1;
                bool arrived=running&&(passengers?train!.PassengerTrips>R("base"):train!.Delivered>=R("base")+4);
                if(arrived||!running||Due)
                {
                    if(arrived)Add(passengers?"passengers":"freight");
                    Finish(arrived,"services",passengers?"A scheduled passenger reached the station.":"Four or more freight units delivered.","The concession missed its train target.");
                }
                return;
            }
            Show("Railway franchise",$"Train #{R("train")} · passenger services {R("passengers")} · freight services {R("freight")} · target {(R("coach")==1?"passengers":"freight")}\nConcessions require real locomotives on domestic lines in local-inventory campaigns. Count new arrivals only. Ordinary passenger boarding stays under station control.",
                "Mixed operator",R("passengers")>=2&&R("freight")>=2,"The train service failed. Renew its concession.");
            Choice("concession","Issue a rail concession",$"Authorise {3+era} train targets and clear six disruption.",4,
                R("permits")==0||Crisis?14:0,()=>{Set("permits",3+era);Risk(-6);},Active||R("permits")>0&&!Crisis?"Existing concession.":null);
            Choice("class","Switch service class","Alternate passenger arrivals and freight tonnage. Passenger service needs a fitted coach.",0,0,
                ()=>Set("coach",1-R("coach")),Active?"Active commitment.":null);
            foreach(var loco in World.Trains.Values.Where(t=>t.TreatyId==0&&World.Railways.TryGetValue(t.Line,out var l)&&
                l.Nation==n.Id&&sim.DomesticRail(l)&&l.Construction>=1&&!l.Closed&&l.Health>0).Take(8))
            {
                var track=World.Railways[loco.Line];
                Choice("train"+loco.Id,$"Contract train #{loco.Id} · {track.From} → {track.To}",$"Meet the selected service target in {5+era} days. Active dispatch orders are unchanged.",0,
                    loco.Moving?13:8,()=>{
                        Set("train",loco.Id);Set("base",R("coach")==1?loco.PassengerTrips:(int)Math.Ceiling(loco.Delivered));
                        Set("until",Day+5+era);Add("permits",-1);
                    },Active||R("repeat")>0||R("permits")==0||R("coach")==1&&loco.Passengers==null?"Needs a free schedule, a concession and suitable rolling stock.":null);
                Choice("schedule"+loco.Id,"Set freight slots · #"+loco.Id,"Explicitly replace this train’s interval with two days and raise its scheduling priority. Keep reserve, target and hold orders.",0,0,()=>{
                    var timetable=new RailSchedule(1,2,loco.Schedule?.Target??0,loco.Schedule?.Hold??false);
                    if(sim.ScheduleTrain(n.Id,loco.Id,timetable,loco.Reserve) is {} issue)Report("Scheduling",issue);
                },R("permits")==0||!sim.HasLocalInventories?"Requires licence and local inventory.":null);
            }
            Choice("survey","Prepare terminal foundations","Use four stone to advance civic construction planning and improve Commerce standing by two.",0,0,
                ()=>{Use(Resource.Stone,4);MandateRelation(s,(int)PoliticalInterest.Commerce,2);},Have(Resource.Stone,4)?null:"Needs four stone.");
        }

        void Air()
        {
            int partner=R("partner")-1;
            var host=(uint)partner<World.Nations.Count?World.Nations[partner]:null;
            var arrival=Site("to");var passenger=Person("traveller");
            if(b==null)
            {
                if(!Active)return;
                bool valid=host!=null&&Known(host)&&arrival!=null&&passenger!=null;
                bool landed=valid&&passenger!.Embarked==0&&passenger.Position.DistanceTo(sim.BuildingEntrance(arrival!))<=8;
                if(!landed&&!Due&&valid)return;
                if(landed)
                {
                    passenger!.Happiness=Math.Min(100,passenger.Happiness+4);
                    if(R("flight")>0)Add("flights");
                    if(sim.HasDiplomacy&&sim.Agreements(n.Id,partner).Any()){Add("joint");MandateRelation(s,(int)PoliticalInterest.Commerce,4);}
                }
                ReleaseDispatch();Finish(landed,"connections","An outbound passenger reached the transfer hub.","The passenger missed the connection or the partner closed access.");return;
            }
            Show("Through-ticket alliance",$"Partner {host?.Name??"unassigned"} · traveller {passenger?.PersonalName??"vacant"} · hub #{R("to")} · connections {R("connections")} · flights {R("flights")}\nCoordinate a local feeder to an outbound hub. Ages flights use staffed airfields, real aircraft and fuel. Before aviation, dispatch travellers to a domestic market or port. Existing foreign agreements improve Commerce on arrival.",
                "International connections",R("joint")>=2,"The connection failed. Rebook the passenger.");
            var partners=World.Nations.Where(Known).ToArray();
            foreach(var x in partners)
                Choice(x==partners[0]?"alliance":"partner"+x.Id,"Partner · "+x.Name,"Open outbound bookings to this known peaceful partner and clear six disruption.",4,
                    host==null||!Known(host)||Crisis?14:0,()=>{Set("partner",x.Id+1);Risk(-6);},
                    Active||host==x&&!Crisis?"Current partner or transfer in progress.":null);
            var traveller=Volunteers().FirstOrDefault();
            foreach(var terminal in Sites().Where(x=>x.Kind is B.Marketplace or B.Dock or B.Airfield).Take(8))
            {
                Choice("feeder"+terminal.Id,"Ground connection to #"+terminal.Id,$"Bring {traveller?.PersonalName} to the transfer hub within {4+era} days.",1,8,()=>{
                    if(!Send(traveller!,terminal,4+era)){Report("Ground service","No route to the hub.");return;}
                    Set("traveller",traveller!.Id);Set("flight",0);
                },host==null||!Known(host)||Active||traveller==null||traveller.Position.DistanceTo(sim.BuildingEntrance(terminal))<8?"Needs a known partner, willing traveller and distinct hub.":null);
                if(!sim.HasAges||terminal.Kind!=B.Airfield)continue;
                var candidate=Volunteers().FirstOrDefault(c=>c.Position.DistanceTo(terminal.Position)<=10);
                foreach(var hub in Sites().Where(x=>x.Kind==B.Airfield&&x!=terminal).Take(5))
                    Choice($"flight{terminal.Id}-{hub.Id}",$"Flight #{terminal.Id} → #{hub.Id}","Dispatch this traveller through the normal aviation service. Standard aircraft readiness, range, fuel and runway rules apply.",0,
                        sim.Wing(n.Id,terminal.Id) is {Plane:true,Flight:null}?12:0,()=>{
                            var issue=sim.AirTransfer(n.Id,terminal.Id,hub.Id,[candidate!.Id]);
                            if(issue!=null){Report("Grounded connection",issue);return;}
                            Set("flight",1);Set("traveller",candidate.Id);Set("to",hub.Id);Set("until",Day+4+era);
                        },host==null||!Known(host)||Active||candidate==null||sim.FlightBase(n.Id,terminal.Id,true)==null||
                            sim.FlightBase(n.Id,hub.Id,true)==null?"Need a partner and waiting passenger at a staffed airport.":null);
            }
            Choice("rebook","Rebook missed arrivals","Clear eight disruption without altering flights already under way.",2,Crisis?15:0,
                ()=>Risk(-8),!Crisis?"No missed arrivals.":null);
            Choice("directory","Survey international links","Record available partners and raise Commerce standing by two.",1,0,
                ()=>{Set("partners",partners.Length);MandateRelation(s,(int)PoliticalInterest.Commerce,2);});
            Choice("priority","Train ground staff","Improve Labour standing by two and clear two disruption.",2,0,
                ()=>{MandateRelation(s,(int)PoliticalInterest.Labour,2);Risk(-2);});
        }

        void Truck()
        {
            var source=Site("from");var dest=Site("to");
            var hauler=Person("hauler");var route=hauler?.Freight;
            if(b==null)
            {
                if(!Active)return;
                var receipt=route?.Receipts?.FirstOrDefault(x=>x.Day>=R("start")&&x.Origin==R("from")&&
                    x.Destination==R("to")&&x.Cart&&x.Material==Resource.Wood&&x.Quantity>=10);
                if(receipt==null&&!Due&&source!=null&&dest!=null&&route!=null)return;
                if(receipt!=null)
                {
                    Add("timber",(int)receipt.Quantity);
                    if(route!.Motorised)Add("trucks");
                    if(hauler!=null)hauler.Happiness=Math.Min(100,hauler.Happiness+2);
                }
                Finish(receipt!=null,"hauls","A signed vehicle receipt cleared this haul.","No qualifying vehicle receipt arrived on time.");
                return;
            }
            var depots=Sites().Where(x=>sim.DepotCapacity(x,Resource.Wood)>0).Take(12).ToArray();
            Show("Long-haul routes",$"Depot #{R("from")} · stop #{R("to")} · driver {hauler?.PersonalName??"none"} · timber delivered {R("timber")} · motor trips {R("trucks")}\nUse local depots at least 18 m apart. Register a timber route with a standing carrier or hire a free one. Normal freight rules decide cart hire, truck kits, fuel and road speed. Require a new receipt of at least ten units.",
                "Long-haul network",R("hauls")>=4,"A vehicle missed the unloading slot. Review the route.");
            Choice("depot","Charter depot network",$"Authorise {3+era} long-haul contracts and clear six disruption.",4,
                Crisis||R("permits")==0?15:0,()=>{Set("permits",3+era);Risk(-6);},Active||R("permits")>0&&!Crisis?"Current licence.":null);
            var driver=Volunteers().FirstOrDefault();
            foreach(var station in depots)
            {
                Choice("source"+station.Id,"Load at #"+station.Id,"Set the origin for future standing haulage orders.",0,source==null&&sim.HasLocalInventories?9:0,
                    ()=>Set("from",station.Id),station==source||Active?"Already selected or in transit.":null);
                if(source==null||station==source)continue;
                float target=Math.Min(sim.DepotCapacity(station,Resource.Wood),sim.LocalStock(station,Resource.Wood)+24);
                Choice("hire"+station.Id,"Hire a driver to #"+station.Id,"Start a standing timber route with cart hire, keeping ten timber at origin. Route stays active in Freight after the contract. Requires an idle volunteer.",0,0,()=>{
                    var stop=new FreightStop(source.Id,station.Id,Resource.Wood,10,target);
                    if(sim.AssignFreightRoute(n.Id,[driver!.Id],[stop],true)!=1){Report("No route","The depots could not be connected.");return;}
                    Book(driver,source,station,Day);
                },!sim.HasLocalInventories||R("permits")==0||driver==null||Active||station.Position.DistanceTo(source.Position)<18||
                    target-sim.LocalStock(station,Resource.Wood)<12||sim.FactoryStock(source,Resource.Wood)<22||!sim.CanHireCart(n.Id,true)?
                    "Requires two local depots, stock, free storage, a cart and a driver.":null);
            }
            foreach(var c in sim.Trials(n))
            {
                if(c.Freight is not {Stops.Length:>0,HireCarts:true,Material:Resource.Wood} run||
                    Site(run.Origin) is not {} start||Site(run.Destination) is not {} end||start.Position.DistanceTo(end.Position)<18)continue;
                Choice("observe"+c.Id,"Contract · "+c.PersonalName,"Count future cart receipts on the driver’s existing timber route. No changes to their orders.",0,11,
                    ()=>Book(c,start,end,Day+1),Active||R("permits")==0?"An available licence is required.":null);
            }
            Choice("review","Review route failures","Reimburse disruption and clear eight. Standing freight routes remain unchanged.",2,Crisis?15:0,()=>Risk(-8),!Crisis?"No claim.":null);
            void Book(Citizen c,Building start,Building end,int after)
            {Set("from",start.Id);Set("to",end.Id);Set("hauler",c.Id);Set("start",after);Set("until",Day+5+era);Add("permits",-1);}
        }
    }
}
