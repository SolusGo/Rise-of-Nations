using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;
public sealed partial class Simulation
{
    private sealed partial class TransitOffice
    {
        void Refuge()
        {
            if(b==null)
            {
                if(!Active)return;
                var resident=Person("carrier");var guide=Person("rider");
                if(!SecureMeals||resident==null||guide==null||resident.Position.DistanceTo(guide.Position)>18)MoveCamp(-15);
                else MoveCamp(3);
                TravelDay("arrivals","An unhoused resident reached safe lodging with a companion.","The party lost cohesion, housing access or consent.",home=>{
                    if(resident==null||resident.Home!=0||R("cohesion")<40||!SecureMeals)return false;
                    var reserved=sim.ReservedBedsByHome();
                    if(sim.Residents(home.Id)+reserved.GetValueOrDefault(home.Id)>=sim.Capacity(home))return false;
                    sim.FinishRelocation(resident,home,new ResidenceMove{Destination=home.Id,Reason="Voluntary shelter caravan",BeganDay=R("start")});
                    resident.SeekingHomeSince=0;MoveCamp(12);return true;
                },R("cohesion")<40);return;
            }
            var candidate=Volunteers().Where(c=>c.Home==0).OrderByDescending(c=>c.Refuge!=null).FirstOrDefault();
            var escort=Volunteers().Where(c=>c!=candidate).OrderByDescending(c=>c.Household>0&&candidate?.Household==c.Household).FirstOrDefault();
            CampBoard("Voluntary shelter caravan",$"Applicant {candidate?.PersonalName??"none awaiting shelter"} · cohesion {R("cohesion")}/100 · arrivals {R("arrivals")}\nAccompany an unhoused adult to a safe home with a spare bed. Keep the party within eighteen metres and maintain meals. Below forty cohesion, call off the move. Existing residents and bed reservations have priority.",
                "Safe shelter",R("arrivals")>=3,"shelter","Organise a shelter caravan",3,()=>Set("cohesion",65));
            Choice("share","Share a communal meal","Use two surplus food to restore twenty cohesion.",0,R("cohesion")<55?14:0,
                ()=>{Use(Resource.Food,2);MoveCamp(20);},Charter==0||R("cohesion")>90||!Spare(2,n.Capital)?"Need a party, surplus food and room to recover.":null);
            foreach(var site in Sites().Where(x=>x.Kind is B.House or B.TownHall).Take(12))
                Stage(site,"A companion escorts the unhoused applicant.",candidate==null||escort==null||R("cohesion")<40||sim.Capacity(site)<=sim.Residents(site.Id)?
                    "Needs an unhoused applicant, companion, cohesion and vacant bed.":null,3,8,pair:true,traveller:candidate,companion:escort);
        }

        void FishingCamp()
        {
            bool Available(Building place)
            {
                if(!sim.HasFood)return sim.CurrentSeason!=Season.Winter&&n.Production[(int)Resource.Food]>0;
                return sim.NearbyWild(place.Position,42).Any(g=>g.Role==WildRole.Fish&&g.Count>Math.Max(2,g.Capacity/3)&&sim.OpenSeason(n.Id,g,null,true));
            }
            if(b==null)
            {
                if(R("fishing")>0)
                {
                    var camp=Site("camp");
                    if(camp==null||!Available(camp)){Set("fishing",0);Risk(2);}
                    else Add("fishing",-1);
                }
                TravelDay("camps","The seasonal fishing camp opened near a working shore.","The seasonal catch or fishing ground was unavailable.",place=>{
                    if(!Available(place))return null;
                    if(sim.HasFood&&sim.FoodPlan(n.Id).Landings<=R("landings"))return null;
                    if(!sim.HasFood&&R("rest")<2)return null;
                    Set("season",SeasonCode);Set("fishing",4+era);return true;
                });return;
            }
            CampBoard("Seasonal fishing camps",$"Camp benefit {R("fishing")} days · camps {R("camps")}\n"+
                (sim.HasFood?"Move to a dock with open visible fish above a third of capacity and register a new real landing. Protection and seasonal closures apply.":
                    "Classic fishing requires a productive dock for two days outside winter.")+" Move at most once per season. Losing access suspends the camp.",
                "Four seasons at sea",R("camps")>=4,"nets","Register mobile fishing gear");
            Choice("mend","Mend the nets","Spend two timber on one extra service day at an active camp.",0,0,
                ()=>{Use(Resource.Wood,2);Add("fishing");Set("mended",1);},
                R("fishing")==0||R("mended")>0||!Have(Resource.Wood,2)?"Needs a working camp, timber and an unused repair.":null);
            foreach(var site in Sites().Where(x=>x.Kind==B.Dock).Take(10))
                Stage(site,"Set up at this dock for the next catch.",R("camp")==site.Id||R("season")==SeasonCode||!Available(site)?
                    "Needs a new season, a new dock and sustainable local supply.":null,2,8,
                    depart:()=>{Set("fishing",0);Set("mended",0);Set("landings",sim.HasFood?sim.FoodPlan(n.Id).Landings:0);});
        }

        void Pilgrims()
        {
            int leg=R("leg");
            if(b==null)
            {
                if(!Active)return;
                var pilgrim=Person("carrier");var host=Site("to");
                bool current=Ours(pilgrim)&&!pilgrim!.PausedWorkQueue&&pilgrim.PendingTasks is not {Count:>0}&&host!=null;
                if(current&&AtDoor(pilgrim,host))
                {
                    if(leg==3)
                    {
                        Encourage(pilgrim!,6);Set("camp",host!.Id);Add("visits");MandateRelation(s,4,5);
                        CampReceipt();ReleaseDispatch();Set("leg",0);Set("stops",0);Finish(true,"journeys","The pilgrim completed three distinct cultural visits.","");return;
                    }
                    var next=Site("stop"+leg);
                    if(next!=null&&next.Position.DistanceTo(host!.Position)>=14)
                    {
                        var goal=sim.BuildingEntrance(next);
                        var path=sim.TravelRoute(pilgrim!.Position,goal,n.Id);
                        if(path.Count>0&&path[^1].DistanceTo(goal)<=1)
                        {
                            pilgrim.WorkPoint=goal;sim.FollowRoute(pilgrim,goal,path);pilgrim.Activity=Activity.GoingToWork;
                            Set("x",500000+(int)MathF.Round(goal.X*1000));Set("y",500000+(int)MathF.Round(goal.Y*1000));
                            Set("camp",host.Id);Add("visits");Set("to",next.Id);Add("leg");Set("until",Day+5+era);
                            Report("Pilgrim visit","The guide reached "+host.Kind+" and departed for "+next.Kind+".");return;
                        }
                    }
                    current=false;
                }
                if(!current||Due)
                {
                    ReleaseDispatch();Set("leg",0);Finish(false,"journeys","","The pilgrim route closed or a newer order took priority.");
                }
                return;
            }
            int stops=R("stops");
            var previous=Site("stop"+(stops-1));
            CampBoard("Three-stop pilgrimage",$"Route #{R("stop0")} → #{R("stop1")} → #{R("stop2")} · active leg {leg}/3 · completed journeys {R("journeys")}\nChoose three different cultural sites at least fourteen metres apart. One volunteer carries supplies along all three stages. Each arrival renews the next leg’s deadline. A subsequent player order ends the itinerary.",
                "Way of the pilgrim",R("journeys")>=2,"map","Prepare the national journey register",4);
            foreach(var place in Sites().Where(x=>x.Kind is B.School or B.University or B.MeetingHouse or B.TownHall or B.HallOfRecords).Take(12))
                Choice("stop"+place.Id,"Add "+place.Kind+" #"+place.Id,"Append to the itinerary. Travel begins only after all sites are chosen.",0,11,
                    ()=>{Set("stop"+stops,place.Id);Add("stops");},
                    Charter==0||stops>=3||Active||Enumerable.Range(0,stops).Any(i=>R("stop"+i)==place.Id)||
                    previous!=null&&previous.Position.DistanceTo(place.Position)<14?"Needs a different distant destination and room on the route.":null);
            if(stops==3&&Site("stop0") is {} first)
                Stage(first,"Commit the full three-stop itinerary.",Site("stop1")==null||Site("stop2")==null?"Replace the lost route.":null,5,5,
                    depart:()=>Set("leg",1));
            Choice("clear","Redraw the itinerary","Remove all selected stops before a fresh departure.",0,
                stops>0&&Enumerable.Range(0,stops).Any(i=>Site("stop"+i)==null)?13:0,()=>{
                    Set("stops",0);Set("leg",0);for(int i=0;i<3;i++)Set("stop"+i,0);
                },Active||stops==0?"End the active journey before redrawing a route.":null);
        }
    }
}
