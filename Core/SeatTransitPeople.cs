using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;
public sealed partial class Simulation
{
    private sealed partial class TransitOffice
    {
        void Couriers()
        {
            var c=Person("carrier");var dest=Site("to");
            if(b==null)
            {
                if(!Active)return;
                bool ok=AtDoor(c,dest);
                if(!ok&&!Due&&dest!=null&&Ours(c))return;
                if(ok){sim.EarnMarketIncome(n,2+R("rush"));c!.Happiness=Math.Min(100,c.Happiness+3);}
                ReleaseDispatch();Finish(ok,"contracts","The courier delivered the sealed order.","The destination, route or delivery slot was lost.");return;
            }
            var runner=Volunteers().FirstOrDefault();
            int duration=R("rush")==1?1:5-era/2;
            Show("Courier dispatch",$"Seals {R("seals")} · runner {c?.PersonalName??"vacant"} · address #{R("to")} · punctual deliveries {R("contracts")}\nAppoint an idle, unassigned volunteer. Only physical arrival earns payment. Express work has one day and earns one additional market gold.",
                "Right on time",R("contracts")>=5,"A delivery failed. Reopen the dispatch desk.");
            Choice("dispatch","Prepare courier seals",$"Print {3+era} new seals and clear six disruption.",3,Crisis||R("seals")==0?13:0,
                ()=>{Set("seals",3+era);Risk(-6);},Active||R("seals")>0&&!Crisis?"Existing seals or active work.":null);
            Choice("speed","Switch delivery class","Alternate standard and next-day delivery.",0,0,()=>Set("rush",1-R("rush")),Active?"The current contract has fixed terms.":null);
            foreach(var site in Sites().Where(x=>x.Kind is not (B.Wall or B.Road or B.Gate)).Take(12))
                Choice("send"+site.Id,"Deliver to "+site.Kind+" #"+site.Id,$"Send {runner?.PersonalName??"a volunteer"} within {duration} days. No seal is spent if no route exists.",0,
                    runner!=null&&runner.Position.DistanceTo(site.Position)<40?10:0,()=>{
                        if(!Send(runner!,site,duration)){Report("Dispatch delayed","No clear route to this door.");return;}
                        Add("seals",-1);
                    },Active||runner==null||R("seals")==0||runner.Position.DistanceTo(sim.BuildingEntrance(site))<5?"Needs a free courier, seal and a distinct address at least five metres away.":null);
            Choice("withdraw","Withdraw the order","Abandon payment and release the office appointment. Preserve any subsequent assignment.",0,0,
                ()=>{ReleaseDispatch();Set("until",0);Risk(3);},!Active?"No current order.":null);
        }

        void Taxi()
        {
            var driver=Person("carrier");var rider=Person("rider");var stop=Site("to");
            if(b==null)
            {
                if(!Active)return;
                bool met=AtDoor(driver,stop)&&AtDoor(rider,stop)&&rider!.Wealth>R("fare");
                if(!met&&!Due&&stop!=null&&Ours(driver)&&Ours(rider))return;
                if(met)
                {
                    rider!.Wealth-=R("fare");driver!.Wealth+=R("fare");
                    rider.Happiness=Math.Min(100,rider.Happiness+4);Set("last",rider.Id);
                }
                ReleaseDispatch();Finish(met,"fares","The household paid its driver on arrival.","The rider, driver or destination was unavailable.");return;
            }
            int fare=s.Read("price",2);
            var waiting=Volunteers().ToArray();
            var customer=waiting.Where(c=>c.Home>0&&c.Id!=R("last")&&c.Wealth>fare&&
                Site(c.Home) is {} home&&c.Position.DistanceTo(home.Position)<15).MaxBy(c=>c.Wealth);
            var operator_=waiting.FirstOrDefault(c=>c!=customer&&customer!=null&&c.Position.DistanceTo(customer.Position)<12);
            Show("Household taxi rank",$"Vehicle permits {R("permits")} · fare {fare} · driver {driver?.PersonalName??operator_?.PersonalName??"vacant"} · rider {rider?.PersonalName??customer?.PersonalName??"vacant"} · fares {R("fares")}\nA nearby driver and a different resident travel to the same address with a hired cart. The rider pays the driver only after both arrive. The treasury funds cart hire.",
                "Neighbourhood service",R("fares")>=4,"A household was stranded. Renew operating permits.");
            Choice("licence","License a vehicle",$"Authorise {3+era} cart hires and clear six disruption.",3,Crisis||R("permits")==0?14:0,
                ()=>{Set("permits",3+era);Risk(-6);},Active||R("permits")>0&&!Crisis?"Outstanding licences or active trip.":null);
            Choice("price","Change household fare",$"Set future fares to {fare%3+1} gold. Each household keeps one gold.",0,
                customer==null&&fare!=1?9:0,()=>Set("price",fare%3+1),Active?"Current fare fixed.":null);
            foreach(var site in Sites().Where(x=>x.Kind is B.Marketplace or B.MeetingHouse or B.School or B.Clinic or B.TownHall).Take(10))
                Choice("ride"+site.Id,"Ride to "+site.Kind+" #"+site.Id,$"Hire one cart for {customer?.PersonalName??"a passenger"}. Both occupants must arrive in three days.",CartFee,10,
                    ()=>{
                        if(!Send(operator_!,site,3,customer)){n.Store(Resource.Gold,CartFee,float.PositiveInfinity);Report("Hire refunded","No route to the stop.");return;}
                        Set("fare",fare);Add("permits",-1);
                    },Active||R("permits")==0||customer==null||operator_==null||site.Id==customer.Home||
                    customer.Position.DistanceTo(sim.BuildingEntrance(site))<5||operator_.Position.DistanceTo(sim.BuildingEntrance(site))<5||
                    !sim.CanHireCart(n.Id,true)?"Need a licence, a cart, two available residents and a distinct destination.":null);
            Choice("cancel","Cancel the hire","Release both appointments without transferring the fare. Vehicle hire is spent.",0,0,
                ()=>{ReleaseDispatch();Set("until",0);Risk(3);},!Active?"No hire in progress.":null);
        }

        void Commute()
        {
            var passenger=Person("commuter");var home=Site("home");var work=Site("work");
            int interval=s.Read("interval",2);
            if(b==null)
            {
                if(!Active)return;
                if(passenger==null||work==null||home==null||passenger.Workplace!=work.Id||passenger.Home!=home.Id)
                {Finish(false,"commutes","","The commuter changed home or workplace.");return;}
                if(Day>=R("next"))
                {
                    Set("next",Day+interval);
                    bool attendance=passenger.Worked>0 || passenger.Position.DistanceTo(sim.BuildingEntrance(work))<=5;
                    var path=sim.TravelRoute(sim.BuildingEntrance(home),sim.BuildingEntrance(work),n.Id);
                    if(attendance&&path.Count>0&&n.Treasury>s.Reserve)
                    {
                        n.Spend(Resource.Gold,1);Add("served");passenger.Happiness=Math.Min(100,passenger.Happiness+2);
                    }
                    else Risk(2);
                }
                if(Due)Finish(R("served")>=2,"commutes","A resident reached two supported shifts.","Two funded arrivals were required.");
                return;
            }
            Show("Workplace service timetable",$"Commuter {passenger?.PersonalName??"vacant"} · home #{R("home")} → job #{R("work")} · interval {interval} days · attended {R("served")}/2\nFund a real commute without interrupting the worker. Each scheduled attendance costs one gold above the treasury floor. Both terminals and the land route must stay open.",
                "Rush hour",R("commutes")>=4,"A scheduled connection was lost. Redraw the timetable.");
            Choice("timetable","Publish service timetable","Open the commuter programme and clear six disruption.",3,Crisis||R("ready")==0?13:0,
                ()=>{Set("ready",1);Risk(-6);},Active||R("ready")>0&&!Crisis?"Existing timetable.":null);
            Choice("frequency","Change service frequency","Alternate daily and alternate-day service. Shorter intervals cost more.",0,0,
                ()=>Set("interval",3-interval),Active?"In service.":null);
            foreach(var worker in sim.Trials(n).Where(c=>MandateCivilian(c)&&c.Migration==null&&c.Home>0&&c.Workplace>0))
            {
                var source=Site(worker.Home);var target=Site(worker.Workplace);
                if(source==null||target==null||source==target)continue;
                Choice("route"+worker.Id,worker.PersonalName+" · "+source.Id+" → "+target.Id,
                    $"Support a {source.Position.DistanceTo(target.Position):0} m commute for {5+era} days. Existing work orders remain unchanged.",0,
                    source.Position.DistanceTo(target.Position)>12?12:9,()=>{
                        Set("home",source.Id);Set("work",target.Id);Set("commuter",worker.Id);Set("served",0);
                        Set("until",Day+5+era);Set("next",Day+interval);
                    },Active||R("ready")==0||worker.Happiness<45?"Requires a willing worker and free timetable.":null);
            }
            Choice("end","Close the timetable","End the subsidy. No commuter is reassigned.",0,0,()=>{Set("until",0);Set("ready",0);},R("ready")==0?"No timetable.":null);
        }

        void Postal()
        {
            var courier=Person("carrier");var resident=Person("sender");var dest=Site("to");
            if(b==null)
            {
                if(!Active)return;
                bool ok=AtDoor(courier,dest)&&resident!=null&&resident.Home==R("from")&&Site("from")!=null;
                if(!ok&&!Due&&dest!=null&&Ours(courier))return;
                if(ok)
                {
                    resident!.Happiness=Math.Min(100,resident.Happiness+4);
                    MandateRelation(s,(int)(dest!.Kind==B.School?PoliticalInterest.Scholarship:PoliticalInterest.Regional),4);
                    Set("served",resident.Id);
                }
                ReleaseDispatch();Finish(ok,"letters","An addressed household letter arrived at the institution.","The letter was undeliverable.");
                Set("sender",0);return;
            }
            var households=sim.Trials(n).Where(x=>MandateCivilian(x)&&x.Home>0&&Site(x.Home)!=null&&x.Happiness>=40).ToArray();
            var origin=Site("from");
            var runner=Volunteers().FirstOrDefault(c=>resident!=null&&c.Id!=resident.Id&&origin!=null&&c.Position.DistanceTo(origin.Position)<=15);
            Show("Addressed post",$"Stamps {R("stamps")} · sender {resident?.PersonalName??"vacant"} · address #{R("from")} → #{R("to")} · letters {R("letters")}\nCollect correspondence from a real household. A volunteer at the home carries it to a public building. School mail helps Scholarship. Other post supports Regional interests.",
                "Universal post",R("letters")>=5,"Undeliverable letters. Renew the postage issue.");
            Choice("stamps","Issue postage",$"Prepare {4+era} stamps for two local wood and clear six disruption.",3,
                Crisis||R("stamps")==0?15:0,()=>{Use(Resource.Wood,2);Set("stamps",4+era);Risk(-6);},
                Active||R("stamps")>0&&!Crisis||!Have(Resource.Wood,2)?"Need two timber and a new issue.":null);
            foreach(var sender in households)
                Choice("letter"+sender.Id,"Collect · "+sender.PersonalName,"Address a letter from household #"+sender.Home+".",0,
                    resident==null?8:0,()=>{Set("sender",sender.Id);Set("from",sender.Home);},
                    Active||R("stamps")==0||sender.Id==R("served")||sender==resident?"Collect from another household member after the previous dispatch.":null);
            foreach(var institution in Sites().Where(x=>x.Kind is B.TownHall or B.School or B.CivicOffice or B.MeetingHouse or B.University).Take(10))
                Choice("post"+institution.Id,"Address · "+institution.Kind+" #"+institution.Id,$"Dispatch {runner?.PersonalName??"a nearby courier"} within {4+era} days.",0,12,()=>{
                    if(Send(runner!,institution,4+era))Add("stamps",-1);else Report("Postal delay","No viable route. Stamp retained.");
                },Active||runner==null||origin==institution||R("stamps")==0||runner.Position.DistanceTo(sim.BuildingEntrance(institution))<5?
                    "Needs a household letter, free nearby courier and distinct delivery address.":null);
            Choice("void","Return to sender","Withdraw the current letter. Posted stamps cannot be reused.",0,0,
                ()=>{ReleaseDispatch();Set("sender",0);Set("until",0);},R("sender")==0?"No letter.":null);
        }
    }
}
