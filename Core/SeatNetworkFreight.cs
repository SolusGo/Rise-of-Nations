using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class NetworkOffice
    {
        void Couriers()
        {
            var rider=Person(V("rider"));var stop=Site(V("stop"));
            if(Review)
            {
                if(!Busy)return;
                if(rider!=null && stop!=null && rider.Unit==null && rider.Embarked==0 && rider.Position.DistanceTo(sim.BuildingEntrance(stop))<=9 &&
                    sim.SameShore(rider.Position,stop.Position))
                {
                    rider.Fatigue=Math.Min(100,rider.Fatigue+(V("express")==1?12:6));
                    var residents=sim.CareNeighbours(n,stop.Position,12).Where(c=>c!=rider).Take(4);
                    foreach(var person in residents)person.Happiness=Math.Min(100,person.Happiness+3);
                    Add("wear",V("express")==1?2:1);Set("last",stop.Id);Finish(true,"drops",$"{rider.PersonalName} delivered local mail at #{stop.Id}.");
                }
                else if(Late || rider==null || stop==null)Finish(false,"drops","Local mail did not arrive.");
                return;
            }
            int reach=24+Grade*4+(V("express")==1?12:0);
            var volunteer=sim.Trials(n).FirstOrDefault(Free);
            var stops=volunteer==null?[]:Sites().Where(x=>x.Kind is B.Marketplace or B.House or B.TownHall or B.School or B.CivicOffice &&
                x.Id!=V("last") && sim.SameShore(x.Position,volunteer.Position) &&
                sim.BuildingEntrance(x).DistanceTo(volunteer.Position) is >=9 and var d && d<=reach).Take(4).ToArray();
            Show("Bicycle courier rounds",$"Rider {rider?.PersonalName??"vacant"} · Stop #{V("stop")} · Range {reach} m · Wear {V("wear")}/6 · Deliveries {V("drops")}\n"+
                "Send a willing, idle rider to a different nearby building. Delivery cheers nearby residents. Express routes reach farther but double wear and fatigue.",
                "Deliver eight local rounds",V("drops")>=8,"A round failed. Release it without changing the rider’s current orders.");
            Licence("courier","Open a neighbourhood courier office","Provide one bicycle for local messages.",3,"office");
            foreach(var target in stops)
                Offer("ride-"+target.Id,$"Deliver to {target.Kind} #{target.Id}",$"{volunteer!.PersonalName} carries the neighbourhood mail.",0,
                    V("office")==0 || Busy || Blocked || V("wear")>=6?"Need a working bicycle and a clear route.":null,78,()=>
                {
                    if(!sim.HealthJourney(n,sim.BuildingEntrance(target),volunteer))return "No safe route for the rider.";
                    Set("rider",volunteer.Id);Set("stop",target.Id);Set("days",3+Grade);return "Mail left the office.";
                });
            Offer("express",V("express")==0?"Enable express rounds":"Return to local rounds","Trade extra wear and rider fatigue for 12 m of added reach.",0,
                V("office")==0 || Busy?"Open the office and finish the current round.":null,stops.Length==0 && V("express")==0?54:0,()=>
            {Set("express",1-V("express"));return "Courier radius updated.";});
            Offer("tune","Service the bicycle","Clear tyre and chain wear after the current round.",1,
                Busy || V("wear")==0?"Wait for a completed round.":null,V("wear")>=5?95:0,()=>{Set("wear",0);return "The bicycle is ready.";});
            Cancel("Release the round","Close the dispatch record. Do not recall the rider.");
        }

        bool Deal(Treaty t)=>IsSupplyTreaty(t.Kind) && t.Kind!=TreatyKind.GrainRelief && t.Ended==null && t.Expires>Day &&
            (t.Receiver==Id || t.Proposer==Id) && Known(t.Receiver==Id?t.Proposer:t.Receiver) && sim.CommercialPassage(t.Receiver,t.Proposer);
        void Brokers()
        {
            if(Review)
            {
                if(!Busy)return;
                if(!W.Treaties.TryGetValue(V("sale"),out var t) || t.Receiver!=Id || !Deal(t) || !t.PreferSea)
                {Finish(false,"matches","The commercial agreement or its access ended.");return;}
                if(t.SeaDeliveries>V("base"))Finish(true,"matches","The merchant vessel delivered the matched export.");
                else if(Late)Finish(false,"matches","The shipping deadline passed without delivery.");
                return;
            }
            var driver=sim.Trials(n).FirstOrDefault(Free);
            var port=Site(V("port"));
            Show("The commercial load board",$"Export port #{V("port")} · Carrier {Person(V("carrier"))?.PersonalName??"vacant"} · Agreement #{V("sale")} · Fulfilled loads {V("matches")}\n"+
                "Choose a staffed export port and match a willing driver to an outstanding seaborne grain or iron order. Hauling loads the quay. Only an actual overseas delivery counts. Normal customs and payment rules apply.",
                "Fulfil three maritime loads",V("matches")>=3,"The load contract failed. Close its record and restore commercial passage.");
            Licence("broker","License a freight brokerage","Authorise local carriers to stage export loads with normal freight orders.",3,"office");
            foreach(var landing in Sites().Where(t=>IsPort(t.Kind) && sim.SiteOperational(t) && t!=port).Take(3))
                Offer("port-"+landing.Id,$"Nominate export port #{landing.Id}","Choose a quay for collection by merchant ships.",0,
                    V("office")==0 || Busy || Blocked?"Need a free brokerage.":null,port==null?74:0,()=>{Set("port",landing.Id);return "Export quay selected.";});
            if(port!=null && sim.HasLocalInventories && !Busy && sim.SiteOperational(port))
            foreach(var sale in W.Treaties.Values.Where(t=>t.Receiver==Id && t.PreferSea && Deal(t)).Take(4))
            {
                var (goods,quantity)=SupplyCargo(sale);
                float reserve=goods==R.Food?18:3;
                var source=Sites().Where(x=>x!=port && sim.LocalStock(x,goods)-sim.ReservedAt(x.Id,goods)>=reserve+quantity)
                    .MinBy(x=>x.Position.DistanceTo(port.Position));
                bool engaged=sim.ReviewRoster(Id).Any(c=>c.Nation==Id && c.Freight is {} o &&
                    (o.ExportContract==sale.Id || o.TreatyId==sale.Id || o.Destination==port.Id && o.Material==goods)) ||
                    W.Vessels.Values.Any(v=>v.Commerce?.TreatyId==sale.Id) || W.Trains.Values.Any(t=>t.TreatyId==sale.Id || t.AwaitingSignal?.Treaty==sale.Id);
                Offer("match-"+sale.Id,$"Stage {goods} for #{sale.Id}",$"{driver?.PersonalName??"An available carrier"} collects from #{source?.Id??0} for {W.Nations[sale.Proposer].Name}.",0,
                    Blocked || engaged || driver==null || source==null || !sim.CommercialSurplus(Id,goods,quantity) ||
                    sim.LocalStock(port,goods)-sim.ReservedAt(port.Id,goods)>=quantity || sim.FactoryFreeSpace(port,goods)<quantity?
                    "Need an outstanding load, available freight and an idle carrier.":null,84,()=>
                {
                    if(sim.AssignFreight(Id,[driver!.Id],source!.Id,port.Id,goods,reserve,quantity+sim.ReservedAt(port.Id,goods))!=1)return "No usable route to the quay.";
                    driver.Freight!.ExportContract=sale.Id;Set("carrier",driver.Id);Set("sale",sale.Id);Set("base",sale.SeaDeliveries);Set("days",12+Grade);
                    return $"{driver.PersonalName} accepted the load.";
                });
            }
            Offer("renew","Extend the shipping window","Grant three more days to a delivery due within two days.",1,
                !Busy || V("days")>2?"No imminent delivery.":null,0,()=>{Add("days",3);return "Shipping deadline extended.";});
            Cancel("Close the booking","Stop monitoring without changing a loaded carrier or a commercial voyage.");
        }

        void Corridors()
        {
            if(Review)
            {
                if(V("wait")>0)Add("wait",-1);
                if(!Busy)return;
                int other=V("partner")-1;
                if(!Known(other) || !sim.CommercialPassage(other,Id))
                {Finish(false,"corridors","Commercial consent or access ended.");return;}
                var arrives=W.Treaties.Values.FirstOrDefault(t=>t.Proposer==Id && t.Receiver==other && Deal(t) && t.LastDeliveryDay>V("since"));
                if(arrives!=null)
                {
                    Set("shipment",arrives.Id);
                    sim.ChangeRelation(other,Id,2,-1,"Shared corridor served a buyer");
                    Finish(true,"corridors",$"A permitted delivery arrived from {W.Nations[other].Name} under agreement #{arrives.Id}.");
                }
                else if(Late)Finish(false,"corridors","No new permitted shipment arrived.");
                return;
            }
            var contacts=W.Nations.Where(p=>p.Id!=Id && Known(p.Id)).Take(6).ToArray();
            Show("International freight corridors",$"Partner {(V("partner")>0 && Known(V("partner")-1)?W.Nations[V("partner")-1].Name:"none")} · Trade windows fulfilled {V("corridors")}\n"+
                "Offer freight access through diplomacy. A partner must accept before deliveries count. Open a service window for an authorised partner and arrange an import through normal agreements.",
                "Fulfil three international corridors",V("corridors")>=3,"Passage lapsed or no shipment arrived. End oversight and renew the agreements.");
            Licence("corridor","Fund a corridor secretariat","Coordinate delivery windows with known peaceful governments.",4,"office");
            foreach(var country in contacts)
            {
                bool allowed=sim.CommercialPassage(country.Id,Id);
                if(!allowed)
                    Offer("invite-"+country.Id,$"Offer access to {country.Name}","Submit a normal sixteen-day Freight Access treaty. The other government decides.",0,
                        V("office")==0 || Blocked || Busy || V("wait")>0?"Open the secretariat or wait for the next invitation.":null,n.Computer?62:0,()=>
                    {var offer=sim.ProposeTreaty(Id,country.Id,TreatyKind.FreightAccess);Set("wait",4);return offer.Problem??"Freight offer submitted.";});
                else
                    Offer("open-"+country.Id,$"Open a corridor with {country.Name}",$"Monitor imports for {9+Grade} days. No diplomatic terms change.",0,
                        V("office")==0 || Busy || Blocked?"Fund the office and clear the current corridor.":null,
                        W.Treaties.Values.Any(t=>t.Proposer==Id && t.Receiver==country.Id && Deal(t))?80:0,()=>
                    {Set("partner",country.Id+1);Set("days",9+Grade);Set("since",Day);return "The joint delivery window opened.";});
            }
            Offer("adjust","Extend the corridor window","Add two days. Treaty expiry dates remain unchanged.",1,
                !Busy || V("days")>2?"No imminent corridor review.":null,0,()=>{Add("days",2);return "Window extended.";});
            Cancel("End oversight","Leave all treaties and shipments in force.");
        }

        void Orbital()
        {
            var source=Site(V("from"));var target=Site(V("to"));
            bool Payload(Building? port)=>port is {Kind:B.Spaceport,Design:{CargoUntil:>0} d} && d.CargoOwner==Id &&
                d.CargoUntil==V("expiry") && d.Order=="" && d.ReservedBy==0;
            bool FreePad(Building? port)=>port is {Kind:B.Spaceport,Design:{CargoUntil:0,Order:"",ReservedBy:0}} &&
                sim.Connected(port) && sim.OnDuty(port) && sim.FactoryFreeSpace(port,R.Iron)>=4;
            if(Review)
            {
                if(!Busy)return;
                if(!Payload(source) || target==null || Day>=V("expiry"))
                {Finish(false,"flights","The original pod, orbit or landing site became unavailable.");return;}
                if(V("days")<=2 && FreePad(target))
                {
                    // Bind the one existing payload to its destination for the
                    // normal recovery operation. Restore ownership on failure.
                    var from=source!.Design!;var to=target.Design!;
                    int oldOwner=to.CargoOwner;
                    from.CargoUntil=0;to.CargoOwner=Id;to.CargoUntil=V("expiry");
                    if(sim.RecoverPod(Id,target)==null)
                    {Finish(true,"flights",$"Four iron landed at spaceport #{target.Id}.");return;}
                    from.CargoUntil=V("expiry");to.CargoUntil=0;to.CargoOwner=oldOwner;
                }
                if(Late)Finish(false,"flights","Landing window missed. The pod remains at its original port.");
                return;
            }
            var ports=sim.HasAges?Sites().Where(x=>x.Kind==B.Spaceport && x.Design!=null).Take(8).ToArray():[];
            Show("Orbital cargo timetables",$"Launch #{V("from")} · Landing #{V("to")} · Pod expiry day {V("expiry")} · Completed flights {V("flights")}\n"+
                "Launch an orbital freight pod using the spaceport first. Schedule its existing four iron to land at a different powered and staffed port at least 35 m away. The landing window lasts two reviews.",
                "Recover three long-distance flights",V("flights")>=3,"Recovery failed. Check the pod’s original port before rebooking.");
            Licence("timetable","Publish orbital timetables","Coordinate civilian landing slots between spaceports.",4,"office");
            foreach(var origin in ports.Where(x=>x.Design!.CargoUntil>Day+2 && x.Design.CargoOwner==Id && x.Design.Order=="" && x.Design.ReservedBy==0))
                Offer("launch-"+origin.Id,$"Register pod #{origin.Id}","Reserve a timetable entry for a launched payload without touching its cargo.",0,
                    V("office")==0 || Busy || Blocked || origin==source && Payload(origin)?"Fund a timetable and clear the current booking.":null,!Payload(source)?75:0,()=>
                {Set("from",origin.Id);Set("expiry",origin.Design!.CargoUntil);return "Payload registered.";});
            if(Payload(source))
            foreach(var landing in ports.Where(x=>x!=source && source!.Position.DistanceTo(x.Position)>=35))
                Offer("land-"+landing.Id,$"Land at #{landing.Id}","Book a two-review approach. Keep four spaces free for iron and maintain power.",0,
                    Busy || Blocked || !FreePad(landing) || V("expiry")<=Day+2?"Check power, staffing, orbital time, storage and bookings.":null,80,()=>
                {Set("to",landing.Id);Set("days",3);return $"Approach to #{landing.Id} scheduled.";});
            Offer("defer","Delay the approach","Add one review to the approach before its final window.",0,
                V("days")!=2 || V("expiry")<=Day+4?"No eligible approach with sufficient orbital time.":null,0,()=>
            {Add("days");return "Arrival deferred.";});
            Cancel("Close the landing record","Leave normal pod recovery at the launch site available.");
        }
    }
}
