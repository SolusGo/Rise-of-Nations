using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class Enterprise
    {
        private void Hospitality()
        {
            var main=Site("hotel0");var annex=Site("hotel1");
            int price=s.Read("tariff",2);
            int room=Spare(main)>0?0:1;
            bool space=Spare(main)+Spare(annex)>0;
            var patron=Buyer(price);
            var visitors=World.Nations.Where(Available).Where(x=>x.MealCoverage>=.9f && x.Seat.Census.Adults>0).OrderByDescending(x=>x.Ministry.Approval).ToArray();
            bool registered=R("desk")>0;
            string? blocked=!registered?"Open reception first.":!space?"No spare bed in a registered property.":
                R("stay")>0?"Booking in progress.":n.MealCoverage<.9f?"Restore local meals before booking.":null;
            Show("Visitor accommodation register",$"Reception {(registered?"open":"closed")} · spare beds {Spare(main)} + {Spare(annex)} · tariff {price} · stay {R("stay")} days · international {R("international")}\nResidents retain first claim on rooms. A lost bed, missing guest, food shortage or conflict cancels the booking. Foreign visitors use the external market income limit.",
                "Guest of every nation",R("international")>=4 && main!=null && annex!=null,
                "Cancelled reservations have harmed confidence. Settle claims before reopening the guest list.");
            Offer("reception","Open the visitors’ register","License two properties. Designate qualifying houses or halls separately.",5,9,
                ()=>{Set("desk",1);Set("tariff",2);},registered?"Register open.":null);
            foreach(var property in Sites().Where(x=>x.Kind is B.House or B.TownHall && sim.Capacity(x)>0)
                .OrderByDescending(x=>x==main || x==annex).ThenByDescending(x=>Spare(x)).ThenBy(x=>x.Id).Take(8))
            {
                int installed=property==main?0:property==annex?1:-1;
                int vacancy=main==null?0:1;
                Offer("property-"+property.Id,(installed>=0?"Deregister · ":"Register · ")+property.Kind+" #"+property.Id,
                    $"Current spare beds {Spare(property)}. No eviction or alteration of homes.",0,installed<0 && Spare(property)>0?9:0,
                    ()=>Set("hotel"+(installed>=0?installed:vacancy),installed>=0?0:property.Id),
                    !registered || R("stay")>0 || installed<0 && annex!=null && main!=null?"Requires a free licence outside an active stay.":null);
            }
            Offer("rate","Change room rate",$"Set the tariff to {price%4+1} gold. Premium prices reduce affordability.",0,
                price>2 && patron==null?6:0,()=>Set("tariff",price%4+1),R("stay")>0?"Booking rate fixed until departure.":null);
            Offer("local","Host · "+(patron?.PersonalName??"domestic guest"),"Book two days. The guest pays from personal wealth and gains four happiness after departure.",0,8,
                ()=>{Set("room",room);Set("guest",patron!.Id);Set("stay",2);Set("origin",0);},blocked??(patron==null?"No eligible patron.":null));
            foreach(var host in visitors)
                Offer("foreign-"+host.Id,"Attract visitors · "+host.Name,$"Host a three-day delegation. The tariff is limited to {Math.Min(4,1+era+(sim.HasDiplomacy && sim.Agreements(n.Id,host.Id).Any()?1:0))} gold by access and development.",1,
                    host.Ministry.Approval>=40?11:5,
                    ()=>{Set("room",room);Set("origin",host.Id+1);Set("guest",0);Set("stay",3);},
                    blocked??(price>1+era+(sim.HasDiplomacy && sim.Agreements(n.Id,host.Id).Any()?1:0)?"Lower the tariff or improve access.":null));
            Offer("apology","Reimburse cancelled stays","Clear six risk. Recover two public trust.",4,14,
                ()=>{Risk(-6);Trust(2);},R("risk")==0?"No outstanding claims.":null);
        }
        private void Devices()
        {
            int grade=R("grade"),batch=R("batch");
            string[] names=["No blueprint","Mechanical teaching aid","Signal receiver","Portable instrument","Adaptive controller"];
            var bill=grade switch
            {
                2=>new Dictionary<Resource,float>{{Resource.Wood,2},{Resource.Iron,1}},
                3=>new Dictionary<Resource,float>{{Resource.Iron,2},{Resource.Tools,1}},
                4=>new Dictionary<Resource,float>{{Resource.Steel,2},{Resource.Tools,2},{Resource.Fuel,1}},
                _=>new Dictionary<Resource,float>{{Resource.Wood,2},{Resource.Stone,1}}
            };
            int price=grade+1;var patron=Buyer(price);
            Show("Device certification bench",$"{names[grade]} · available through {names[Technology]} · batch {batch} · test days {R("testing")} · warranty {R("warranty")} days\nLaunch a small batch after testing, or expedite production at the risk of faults. A six-day sales delay makes parts obsolete. Keep one gold available to each buyer.",
                "A trusted device maker",R("devices")>=8 && grade>=Technology && R("risk")==0,
                "Faults or obsolete models have damaged the brand. Recall the batch or sponsor a warranty.");
            Offer("circuit","Design the next device",$"Prepare {names[Math.Min(4,grade+1)]}. Higher grades need more advanced inputs and a completed sale at the current grade.",6,
                grade==0 || R("devices")>=grade?9:0,
                ()=>{Set("grade",grade+1);Set("proven",0);},grade>=Technology || grade!=0 && R("proven")==0 || batch>0?"Requires the next production era, a proven model and empty inventory.":null);
            Offer("assemble","Assemble and test",$"Use {Cost(bill)} to build two devices. Testing requires {Math.Max(1,grade+1-era/2)} days.",0,
                patron!=null?8:0,()=>{
                    Pay(bill);Set("batch",2);Set("built",Day);Set("testing",Math.Max(1,grade+1-era/2));Set("rushed",0);
                },grade==0 || batch!=0 || !Stock(bill)?"Needs an empty bench, a model and real materials.":null);
            Offer("rush","Skip the remaining tests","Release the batch immediately. Gain six risk or two under warranty.",0,0,
                ()=>{Set("testing",0);Set("rushed",1);Risk(R("warranty")>0?2:6);},R("testing")==0?"No active test.":null);
            Offer("deliver","Sell · "+(patron?.PersonalName??"no buyer"),$"Collect {price} gold and award {grade+1} happiness on delivery.",0,11,
                ()=>{Sale(patron!,price,grade+1);Add("devices");Set("proven",1);Move("batch",-1,8);Risk(-1);},
                batch==0 || R("testing")>0 || patron==null?"Needs an affordable unit cleared for sale.":null);
            Offer("warranty","Sponsor a warranty",$"Cover {5+era} days of product faults and clear six risk.",5,R("risk")>=6?12:0,
                ()=>{Set("warranty",5+era);Risk(-6);},R("warranty")>0?"Warranty active.":null);
            Offer("recall","Recall unsold stock","Scrap the remaining batch, clear eight risk and lose three trust.",0,R("risk")>=7?15:0,
                ()=>{Set("testing",0);Set("batch",0);Risk(-8);Trust(-3);},batch==0?"No unsold batch.":null);
        }
    }
}
