using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class NetworkOffice
    {
        void Caravans()
        {
            var town=sim.CollectiveTown(n,V("town"));
            var merchant=Person(V("merchant"));var guide=Person(V("guide"));
            if(Review)
            {
                if(!Busy)return;
                if(town==null || merchant==null || guide==null)
                {Finish(false,"convoys","The escort or destination became unavailable.");return;}
                if(V("stage")==1)
                {
                    if(V("delay")>0){Set("delay",0);return;}
                    if(!Free(merchant) || !Free(guide) || merchant.Position.DistanceTo(guide.Position)>18 ||
                        !sim.HealthJourney(n,town.Center,merchant,guide))
                    {Finish(false,"convoys","The party could not depart together. No orders were replaced.");return;}
                    Set("stage",2);sim.Minute(n,"Caravan departed",$"{merchant.PersonalName} and {guide.PersonalName} left for {town.Name}.");
                    return;
                }
                bool Reached(Citizen c)=>c.Unit==null && c.Embarked==0 && c.Position.DistanceTo(town.Center)<=12 && sim.SameShore(c.Position,town.Center);
                if(Reached(merchant) && Reached(guide))
                {
                    town.Loyalty=Math.Min(100,town.Loyalty+4);merchant.Fatigue=Math.Min(100,merchant.Fatigue+8);
                    guide.Fatigue=Math.Min(100,guide.Fatigue+10);
                    Finish(true,"convoys",$"The escorted merchants reached {town.Name}.");
                }
                else if(Late)Finish(false,"convoys","The caravan missed its arrival deadline.");
                return;
            }
            var willing=sim.Trials(n).Where(Free).Take(6).ToArray();
            var lead=willing.FirstOrDefault();
            var escort=willing.FirstOrDefault(c=>lead!=null && c!=lead && c.Position.DistanceTo(lead.Position)<=18);
            var stops=sim.HealthTowns(n).Where(t=>lead!=null && t.Center.DistanceTo(lead.Position)>=20 && sim.SameShore(lead.Position,t.Center))
                .OrderBy(t=>t.Loyalty).Take(4).ToArray();
            Show("Escorted merchant departures",$"Caravan permits {V("permits")} · Merchant {merchant?.PersonalName??"vacant"} · Civilian escort {guide?.PersonalName??"vacant"} · Stage {V("stage")}/2 · Completed {V("convoys")}\n"+
                "Schedule a departure for tomorrow. Both volunteers must still be free and together then. They travel overland to a district market and improve local loyalty only if both arrive.",
                "Complete three escorted caravans",V("convoys")>=3,"The caravan was interrupted. Close the schedule and check the route.");
            Offer("caravan","Fund a merchant caravan","Fund two escorted departures. No merchandise is credited automatically.",4,
                V("permits")>0?"Use the remaining permits.":null,71,()=>{Set("permits",2);return "Two caravan permits issued.";});
            foreach(var target in stops)
                Offer("stop-"+target.Id,$"Visit {target.Name}",$"{lead?.PersonalName} and {escort?.PersonalName??"a free escort"} depart next review.",0,
                    Busy || Blocked || V("permits")==0 || escort==null?"Need two willing neighbours and an open permit.":null,80,()=>
                {
                    Add("permits",-1);Set("merchant",lead!.Id);Set("guide",escort!.Id);Set("town",target.Id);Set("stage",1);Set("delay",0);
                    Set("days",6+Grade);return $"Departure scheduled to {target.Name}.";
                });
            Offer("delay","Postpone departure","Wait one further day for the volunteers. Preserve the original delivery deadline.",0,
                V("stage")!=1 || !Busy || Late || V("delay")!=0?"Need a pending departure and time to spare.":null,0,()=>
            {Set("delay",1);return "The departure will wait one more review.";});
            Cancel("Close the itinerary","Close the service register without redirecting travellers.");
        }

        bool IdleBoat(Vessel ship)=>sim.FreeForRepairs(ship) && ship.Repair==null && !ship.PauseSeaOrders && ship.SeaBlock==null &&
            !W.Vessels.Values.Any(v=>v.Escort?.Ship==ship.Id);
        void Ferries()
        {
            if(Review)
            {
                if(!Busy)return;
                var destination=Site(V("to"));var c=Person(V("passenger"));
                if(!W.Vessels.TryGetValue(V("ship"),out var boat) || boat.Health<=0 || boat.Nation!=Id || c==null || destination==null)
                {Finish(false,"crossings","The boat, traveller or destination was lost.");return;}
                if(IdleBoat(boat) && boat.Passengers.Length==1 && boat.Passengers[0]==c.Id && c.Embarked==boat.Id &&
                    sim.Docked(boat,destination.Id)!=null && sim.Disembark(Id,boat.Id,destination.Id)==1)
                {
                    if(V("previous")==destination.Id)Add("returns");
                    Set("previous",V("from"));
                    Finish(true,"crossings",$"{c.PersonalName} came ashore at #{destination.Id}.");
                }
                else if(Late || c.Embarked!=boat.Id || boat.SeaOrders!=null || boat.ReservedForPassage)
                    Finish(false,"crossings","The crossing was interrupted. Check passengers in the fleet panel.");
                return;
            }
            var ports=Sites().Where(x=>IsPort(x.Kind) && sim.SiteOperational(x)).Take(8).ToArray();
            var boatReady=Busy?null:W.Vessels.Values.FirstOrDefault(v=>sim.EmptyTransport(v,Id,1) && IdleBoat(v) &&
                ports.Any(p=>sim.Docked(v,p.Id)!=null));
            var origin=boatReady==null?null:ports.First(p=>sim.Docked(boatReady,p.Id)!=null);
            var traveller=origin==null?null:sim._people.Around(sim.BuildingEntrance(origin),7)
                .FirstOrDefault(c=>c.Nation==Id && Free(c) && c.Position.DistanceTo(sim.BuildingEntrance(origin))<=7);
            Show("Civilian ferry services",$"Charter {V("charter")} · Boat #{(Busy?V("ship"):boatReady?.Id??0)} · Passenger {Person(V("passenger"))?.PersonalName??"none"} · Crossings {V("crossings")} · Returns {V("returns")}\n"+
                "Bring an empty, idle troop transport to a staffed port with a willing idle civilian within seven metres. Choose the opposite shore. Confirm each new sailing separately.",
                "Complete an outward and return crossing",V("returns")>0,"Crossing interrupted. Check the passenger and clear the record.");
            Licence("ferry","Fund a civilian ferry charter","License crossings between separate shores with existing vessels.",4,"charter");
            if(origin!=null)
            foreach(var dest in ports.Where(p=>p.Id!=origin.Id && !sim.SameShore(origin.Position,p.Position)).Take(4))
                Offer("sail-"+dest.Id,$"Cross from #{origin.Id} to #{dest.Id}",$"Embark {traveller?.PersonalName??"a volunteer"} on #{boatReady!.Id}. Normal coastal navigation applies.",0,
                    Blocked || V("charter")==0 || traveller==null?"Require a charter and a nearby willing passenger.":null,n.Computer?77:0,()=>
                {
                    if(sim.Berth(dest.Position) is not Point berth || sim.NavalBlockade(Id,berth))return "Destination berth unavailable.";
                    var path=boatReady.AvoidPatrols?sim.ConvoyRoute(Id,boatReady.Position,berth):sim.Water.Route(boatReady.Position,berth);
                    if(path.Count==0 || sim.Embark(Id,boatReady.Id,origin.Id,[traveller!.Id])!=1)return "No safe route or passenger.";
                    boatReady.Path=path;boatReady.Waypoint=0;
                    Set("from",origin.Id);Set("to",dest.Id);Set("ship",boatReady.Id);Set("passenger",traveller.Id);Set("days",9+Grade);
                    return $"Civilian sailing for port #{dest.Id}.";
                });
            Offer("inspect","Inspect ferry readiness","Report embarkation limits at the departure port without moving crew or ships.",0,
                origin==null?"No idle transport at a working port.":null,0,()=>traveller==null?"No available passenger within seven metres.":$"{traveller.PersonalName} can board #{boatReady!.Id}.");
            Cancel("End crossing supervision","The fleet retains control of passengers and underway vessels.");
        }

        void Engineering()
        {
            if(Review)
            {
                if(!Busy)return;
                if(!W.Railways.TryGetValue(V("track"),out var line) || line.Nation!=Id || line.Health<=0 || Site(line.From)==null || Site(line.To)==null)
                {Finish(false,"projects","The surveyed railway was lost.");return;}
                if(line.Construction>=1 && !line.Closed && !sim.RailFlooded(line))Finish(true,"projects",$"Track #{line.Id} entered service.");
                else if(Late)Finish(false,"projects","The railway was not operational by handover.");
                return;
            }
            var from=Site(V("from"));var to=Site(V("to"));
            var stations=Sites().Where(t=>t.Kind==B.FreightStation).Take(6).ToArray();
            Show("The route engineering office",$"Origin #{from?.Id??0} · Destination #{to?.Id??0} · Length {V("length")} m · Track #{V("track")} · Opened {V("projects")}\n"+
                $"Current estimate · {V("steel")} steel, {V("stone")} stone, {V("wood")} wood, {V("tools")} tools. Survey dry, gentle ground. Inspect the costs before approval. Track crews still have to build it.",
                "Hand over two rail projects",V("projects")>=2,"The track missed handover. Clear the schedule and check construction.");
            Licence("survey","Charter railway surveyors","Survey two completed freight stations using local inventories and Rail Engineering.",3,"office");
            foreach(var station in stations)
            {
                if(station==from)continue;
                Offer("origin-"+station.Id,$"Start at station #{station.Id}","Select the supply depot for construction. Any previous estimate is discarded.",0,
                    V("office")==0 || Busy || Blocked?"Resolve the previous project and charter the surveyors.":null,from==null && stations.Length>=2?74:0,()=>
                {Set("from",station.Id);ClearSurvey();return $"Supply station #{station.Id} selected.";});
                if(from==null)continue;
                Offer("trace-"+station.Id,$"Survey to #{station.Id}","Check slope, visibility, water, distance and material quantities. Authorise separately.",0,
                    Busy || Blocked || !sim.HasLocalInventories || !n.Research.Completed.Contains("rail-engineering")?"Need local inventories and Rail Engineering.":null,
                    to==null && V("rejected")!=station.Id?66:0,()=>
                {
                    var plan=sim.SurveyRail(Id,from.Id,station.Id);ClearSurvey();
                    if(plan.Problem!=null){Set("rejected",station.Id);return plan.Problem;}
                    Set("to",station.Id);Set("length",(int)Math.Ceiling(plan.Length));
                    foreach(var (material,amount) in plan.Cost)Set(material.ToString().ToLowerInvariant(),(int)amount);
                    return $"Survey approved for {plan.Length:0} metres. Check the bill before building.";
                });
            }
            bool budget=from!=null && to!=null && sim.CanPayNearby(Id,new(){{R.Steel,V("steel")},{R.Stone,V("stone")},{R.Tools,V("tools")},{R.Wood,V("wood")}},sim.BuildingEntrance(from));
            Offer("lay","Authorise track construction","Spend the listed local costs only if a fresh survey confirms the bill.",0,
                Busy || Blocked || !budget?"Need a valid survey and supplies beside the start station.":null,89,()=>
            {
                var fresh=sim.SurveyRail(Id,from!.Id,to!.Id);
                if(fresh.Problem!=null || fresh.Cost.Any(x=>V(x.Key.ToString().ToLowerInvariant())!=(int)x.Value))
                {ClearSurvey();return "The alignment changed. Survey again.";}
                if(sim.BuildRail(Id,from.Id,to.Id) is {} error)return error;
                Set("track",W.Railways.Values.First(x=>x.From==from.Id && x.To==to.Id).Id);Set("days",12+Grade);ClearSurvey();
                return "Track funded. Both stations need staff for construction.";
            });
            Cancel("Close project oversight","Keep laid track and its crew orders. Close only the handover agreement.");
        }
        void ClearSurvey()
        {
            Set("to",0);Set("length",0);Set("steel",0);Set("stone",0);Set("tools",0);Set("wood",0);
        }
    }
}
