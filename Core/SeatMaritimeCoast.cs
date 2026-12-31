using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class MaritimeOffice
    {
        bool IsIsland(Settlement t)=>!t.Capital && W.World.SeparateShores && !sim.SameShore(n.Capital,t.Center);
        IEnumerable<Settlement> Islands()=>sim.HealthTowns(n).Where(IsIsland);
        IEnumerable<Citizen> Residents(Settlement town)=>sim.CareNeighbours(n,town.Center,32+3*Grade)
            .Where(c=>sim.AtHomeIn(c,town));
        void IslandsAssembly()
        {
            var town=sim.CollectiveTown(n,V("island"));
            var delegateMember=sim.CareVolunteer(n,V("member"));
            if(Review)
            {
                if(!Busy)return;
                if(town==null || !IsIsland(town) || delegateMember==null || !sim.AtHomeIn(delegateMember,town))
                {Finish(false,"votes","An island lost its representation.");return;}
                if(!Last)return;
                var electorate=Residents(town).Take(20).ToArray();
                int threshold=V("policy")==1?50:62;
                int support=electorate.Count(p=>p.Happiness>=threshold && p.Hunger<30);
                bool accepted=support*2>electorate.Length;
                if(accepted)
                {
                    Set("last",town.Id);Set("benefit",5);Set("policies",V("policies")|(V("policy")==1?1:2));
                    town.Loyalty=Math.Min(100,town.Loyalty+(V("policy")==1?7:3));
                }
                Finish(accepted,"votes",$"{town.Name} returned {support} votes from {electorate.Length} local participants.");
                return;
            }
            Show("The inter-island assembly",$"Delegate {delegateMember?.PersonalName??"vacant"} · Island {town?.Name??"none"} · Votes carried {V("votes")} · Mandate {V("benefit")} days\n"+
                "An island resident must represent the district. Local autonomy needs 50 happiness per supporter, common trade needs 62. A majority decides. A local mandate strengthens loyalty, shared trade boosts commerce.",
                "Pass both island mandates",V("policies")==3,"The island withdrew its mandate. Reopen the assembly.");
            Charter("federation","Charter an island assembly","Seat a willing adult from a settlement separated by water from the capital.",3);
            foreach(var district in Islands().OrderBy(x=>x.Id==V("last")).Take(5))
            {
                var resident=Residents(district).FirstOrDefault(c=>sim.CareVolunteer(n,c.Id)!=null);
                Offer("seat-"+district.Id,$"Seat {district.Name}",$"Invite {resident?.PersonalName??"a local resident"} to represent the island.",0,
                    !OpenBook || resident==null || resident==delegateMember?"Need a different resident and open assembly.":null,
                    delegateMember==null || V("last")==V("island") && district.Id!=V("last")?81:0,()=>
                {Set("island",district.Id);Set("member",resident!.Id);return "A delegate was seated.";});
            }
            foreach(int policy in new[]{1,2})
                Offer("vote-"+policy,policy==1?"Seek local autonomy":"Vote on shared trade","Count willing adult votes on the second review.",0,
                    !OpenBook || town==null || delegateMember==null || V("benefit")>0?"Need an island delegate without an active mandate.":null,
                    policy==2 && V("policies")==1?80:76,()=>{Set("policy",policy);Set("days",2);return "A local ballot was announced.";});
            Release("End the island session");
        }

        void Lights()
        {
            var tower=Port();int fuel=V("oil"),range=32+Grade*6;
            if(Review)
            {
                if(!Busy)return;
                var vessel=Ship;
                if(tower==null || vessel==null || fuel==0 || !Clear(tower))
                {Finish(false,"passages","The light went out, its harbour closed or the ship was lost.");return;}
                Add("oil",-1);
                if(vessel.Position.DistanceTo(tower.Position)>range)Set("outside",1);
                if(V("outside")>0 && At(vessel,tower))
                {
                    if(V("storm")>0)Add("stormPassages");
                    Finish(true,"passages",$"{Label(vessel)} reached the marked harbour.");
                }
                else if(Last)Finish(false,"passages","The ship did not arrive inside the light window.");
                else if(Storm(vessel.Position))Set("storm",1);
                return;
            }
            Show("The harbour lights",$"Light #{V("port")} · Radius {range} m · Lamp stock {fuel} nights · Vessel #{V("ship")} · Arrivals {V("passages")}\n"+
                "Fit a staffed port with a navigation light and register a ship. The ship must leave the coverage radius and return to the berth during the funded nights. Storm exposure is recorded.",
                "Guide three inbound passages",V("passages")>=3,"Light coverage failed. Renew lamp stores and commission a fresh passage.");
            Charter("beacon","Charter harbour lights","Register harbour lights and supply them from local stores.",4);
            SelectPort("Light the approach");
            Offer("oil","Refill the lamps",$"Use two local timber to fund {6+Grade} nights.",0,
                tower==null || fuel>5 || !sim.WorksLocal(tower,R.Wood,2)?"Select an understocked light with two nearby timber.":null,fuel<4?89:0,()=>
            {sim.SpendNear(Id,R.Wood,2,sim.BuildingEntrance(tower!));Add("oil",6+Grade);return "Lamps refilled.";});
            foreach(var ship in Fleet().Take(5))
                Offer("guide-"+ship.Id,"Guide "+Label(ship),"Track this ship for eight nights. The captain keeps all navigation orders.",0,
                    !OpenBook || tower==null || fuel<1?"Need a funded light.":null,
                    tower!=null && ship.Moving && ship.Position.DistanceTo(tower.Position)>range?74:0,()=>
                {
                    Set("outside",ship.Position.DistanceTo(tower!.Position)>range?1:0);Set("storm",0);Set("ship",ship.Id);Set("days",8);
                    return "The light watch opened.";
                });
            Release("End the light watch");
        }

        void Arsenal()
        {
            var yard=Port();int reserve=V("reserve");
            if(Review)
            {
                if(!Busy)return;
                var hull=Fleet().FirstOrDefault(x=>x.HomePort==V("port") && x.Id>=V("first") && (int)x.Kind==V("kind"));
                if(hull!=null){Set("delivered",hull.Id);Finish(true,"launches",$"Reserve construction completed for {Label(hull)}.");return;}
                if(yard?.VesselWork is not {} job || (int)job.Kind!=V("kind") || job.Crew.FirstOrDefault()!=V("crew") || Last)
                {Finish(false,"launches","The dockyard contract was interrupted or missed its launch.");return;}
                if(reserve>0 && job.Progress>0 && sim.OnDuty(yard))
                {
                    job.Progress=Math.Min(sim.Rules.Vessels[job.Kind].Work,job.Progress+1+Grade*.5f);
                    Add("reserve",-1);Add("used");
                }
                return;
            }
            bool military=V("branch")==1;
            Show("Naval construction reserves",$"Dockyard #{V("port")} · {(military?"Military":"Civilian")} branch · Kits {reserve}/10 · Kits used {V("used")} · Launches {V("launches")}\n"+
                "Commit local timber to a naval or commercial yard. Kits accelerate an already active project with real crew and shipwrights. The normal hull bill remains due.",
                "Complete three reserve launches",V("launches")>=3,"The project lapsed. Keep unused kits and review the slipway.");
            Charter("arsenal","Specialise a naval arsenal","Create a reserve of construction kits at a nominated port.",4);
            SelectPort("Select dockyard",x=>reserve==0);
            Offer("branch","Change the dockyard branch","Switch between commercial and military projects when idle.",0,!OpenBook?"Charter the arsenal between projects.":null,
                yard?.VesselWork is {} plan && Military(plan.Kind)!=military?83:0,()=>{Set("branch",military?0:1);return "Specialisation changed.";});
            Offer("stock","Prepare reserve kits","Use six local timber to prepare five construction kits at this port.",0,
                yard==null || reserve>5 || !sim.WorksLocal(yard,R.Wood,6)?"Need a yard, room and six timber.":null,reserve==0 && yard?.VesselWork!=null?86:0,()=>
            {sim.SpendNear(Id,R.Wood,6,sim.BuildingEntrance(yard!));Add("reserve",5);return "Kits prepared.";});
            var project=yard?.VesselWork;
            Offer("allocate","Allocate reserve kits","Use at most one kit per working review on the current keel. Normal launch processing still applies.",0,
                !OpenBook || project==null || project.Crew.Length==0 || Military(project.Kind)!=military || reserve==0?
                "Match a live keel to the branch and stock kits.":null,80,()=>
            {
                Set("first",W.NextId);Set("kind",(int)project!.Kind);Set("crew",project.Crew[0]);Set("days",9+Grade);
                return "The current hull received priority.";
            });
            Offer("discard","Release unused kits","Dispose of idle reserve kits before moving to a new dockyard. Timber cannot be recovered.",0,
                reserve==0 || Busy?"No idle kits.":null,yard==null?75:0,()=>{Set("reserve",0);return "Reserve cleared.";});
            Release("Close the arsenal review");
        }
        static bool Military(VesselKind kind)=>kind is VesselKind.Escort or VesselKind.Warship or VesselKind.TroopTransport;

        void Pearls()
        {
            int health=V("bed",100);var host=Port();
            if(Review)
            {
                if(host==null && V("port")!=0){Set("risk",1);return;}
                if(V("closed")>0){Set("bed",Math.Min(100,health+9+Grade));Add("closed",-1);}
                else if(health<100 && !Busy)Set("bed",health+1);
                if(Busy && Last)sim.Minute(n,"Pearl season closed","The licensed bed can now be rested.");
                return;
            }
            var tender=host==null?null:Fleet().FirstOrDefault(x=>!Military(x.Kind) && At(x,host) && Idle(x));
            Show("The pearl beds",$"Coast #{V("port")} · Bed health {health}/100 · Closure {V("closed")} days · Harvests {V("harvests")} · Collections {V("pearls")}\n"+
                "License a coastal bed beside one staffed port. A crewed civilian vessel must be present for each harvest. Large collections buy influence at the cost of long recovery. These are civic collection records, separate from edible shellfish.",
                "Recover a licensed bed after five harvests",V("harvests")>=5 && health>=90,"The bed is exhausted or its harbour was lost. Close the area for recovery.");
            Charter("pearl","License pearl beds","Authorise a managed coastal resource at a staffed civilian port.",3);
            SelectPort("License coast",p=>V("port")==0 || host==null);
            foreach(int amount in new[]{1,2})
                Offer("collect-"+amount,amount==1?"Take a small collection":"Take a large collection",$"Register {amount} pearl collections. Lose {amount*22} bed health.",0,
                    host==null || tender==null || V("closed")>0 || Blocked || Busy || health<amount*22 || Storm(host.Position)?
                    "Need a rested bed, calm weather and an idle civilian vessel.":null,amount==1 && health>=42?78:0,()=>
                {
                    Add("harvests");Add("pearls",amount);Set("bed",health-amount*22);Set("days",2);Receipt();
                    if(V("bed")<25)Set("risk",1);return $"{Label(tender)} returned with a licensed collection.";
                });
            Offer("protect","Close the beds for recovery","Stop collection for five days. Recover nine or more points per day.",0,
                V("closed")>0 || health==100 && !Blocked?"No recovery needed.":null,Blocked || health<42?93:0,()=>
            {Set("closed",5);Set("days",0);Set("risk",0);if(host==null)Set("port",0);return "The beds entered recovery.";});
        }

        void River()
        {
            var up=Port();var down=Port("lower");var ship=Ship;
            if(Review)
            {
                if(!Busy)return;
                if(up==null || down==null || ship==null){Finish(false,"legs","A terminal or carrier became unavailable.");return;}
                var destination=V("direction")==0?down:up;
                if(At(ship,destination))
                {
                    Set("direction",1-V("direction"));
                    if(V("direction")==0)Add("cycles");Finish(true,"legs",$"{Label(ship)} reached terminal #{destination.Id}.");
                }
                else if(Last)Finish(false,"legs","The scheduled leg was missed.");
                return;
            }
            var origin=V("direction")==0?up:down;
            Show("Upstream and downstream obligations",$"Upper terminal #{V("port")} · Lower #{V("lower")} · Next {(V("direction")==0?"downstream":"upstream")} · Legs {V("legs")} · Cycles {V("cycles")}\n"+
                "Chart a corridor over navigable water, assigning the higher shore as the upper terminal. Alternate inhabited passenger or freight runs. Upstream trips receive a longer window. Use fleet controls to sail.",
                "Complete two return cycles",V("cycles")>=2,"The transport obligation lapsed. Restore a route or renegotiate the terminals.");
            Charter("river","Establish waterway obligations","Use paired terminals on navigable water. Inland landlocked settlements cannot participate.",3);
            SelectPort("Choose upper terminal",p=>down==null || p!=down && sim.Terrain.Height(p.Position)>=sim.Terrain.Height(down.Position));
            foreach(var candidate in Ports().Where(x=>x!=up && x!=down).Take(5))
                Offer("lower-"+candidate.Id,$"Chart to terminal #{candidate.Id}","Check relative elevation and chart a route between the two berths.",0,
                    !OpenBook || up==null || sim.Terrain.Height(candidate.Position)>sim.Terrain.Height(up.Position)?"Select a lower shore than the first terminal.":null,
                    down==null?77:0,()=>
                {
                    if(sim.Berth(up!.Position) is not Point a || sim.Berth(candidate.Position) is not Point z || a.DistanceTo(z)<12 ||
                        sim.Water.Route(a,z).Count==0)return "The route needs two distinct connected berths.";
                    Set("lower",candidate.Id);Set("direction",0);return "Waterway charted.";
                });
            if(origin!=null)
            foreach(var boat in Fleet().Where(v=>At(v,origin)).Take(5))
                Offer("leg-"+boat.Id,"Register "+Label(boat),"Begin one transport obligation with real passengers or cargo. No navigation orders change.",0,
                    !OpenBook || up==null || down==null || boat.Passengers.Length==0 && boat.Hold.Sum()<1?"Need paired terminals and an occupied or loaded vessel.":null,71,()=>
                {Set("ship",boat.Id);Set("days",7+3*V("direction")+Grade);Set("extended",0);return "Transport obligation accepted.";});
            Offer("tide","Arrange a later arrival","Pay the receiving terminal to allow two more days on this leg. Available once per voyage.",2,
                !Busy || V("extended")>0 || up==null || down==null?"Need a current leg between two active terminals with no previous extension.":null,
                V("days")<=2?82:0,()=>{Set("extended",1);Add("days",2);return "Arrival window extended by two days.";});
            Release("Reopen waterway obligations");
        }
    }
}
