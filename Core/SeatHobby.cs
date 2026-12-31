using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void HobbyBoard(Nation n,SeatBoard b)=>new HobbyOffice(this,n,b).Open();
    private void HobbyDay(Nation n)=>new HobbyOffice(this,n,null).Open();

    private sealed partial class HobbyOffice(Simulation sim,Nation n,SeatBoard? board)
    {
        SeatState S=>n.Seat;
        int Id=>n.Id;
        int Grade=>sim.CollectiveEra(n);
        int V(string k,int d=0)=>S.Read(k,d);
        void Set(string k,int v)=>S.Set(k,v);
        void Add(string k,int delta=1)=>S.Add(k,delta);
        bool Review=>board==null;
        bool Busy=>V("days")>0;
        bool Last=>V("days")==1;
        bool Free=>V("charter")==1 && !Busy && V("risk")==0;
        IEnumerable<Citizen> Pool()=>sim.Trials(n).Where(c=>sim.CareVolunteer(n,c.Id)!=null);
        Citizen? Member(string key)=>sim.CareVolunteer(n,V(key));
        IEnumerable<Building> Sites()=>sim.CommerceHosts(n);
        Building? Site(string key="site")=>sim.CollectiveSite(n,V(key));
        void Offer(string key,string name,string detail,int fee,string? issue,int ai,Func<string> apply)=>
            board!.Offer(key,name,detail,fee,issue,ai,apply);
        void Charter(string key,string label,string text,int price)=>Offer(key,label,text,price,V("charter")>0?"Already established.":null,91,()=>
        {Set("charter",1);return label+" approved.";});
        void Show(string title,string details,string goal,bool earned,string crisis)
        {
            board!.Describe(title,$"{n.Leader?.Name??"Vacancy"} · {Era} · {V("days")} days remaining\n{details}\nGoal · {goal}");
            board.Badge(goal,earned);if(V("risk")>0)board.Warn(crisis);
        }
        void Finish(bool ok,string metric,string detail)
        {
            Set("days",0);Set("risk",ok?0:1);if(ok)Add(metric);
            sim.Minute(n,ok?"Hobby goal achieved":"Hobby goal interrupted",detail,ok?2:-2);
        }
        void Reset(string title,Action? onReset=null)=>Offer("review",title,"Close the current commitment or resolve the setback. Spent resources remain committed.",0,
            !Busy && V("risk")==0?"No current commitment.":null,V("risk")>0?98:0,()=>
        {Set("days",0);Set("risk",0);onReset?.Invoke();return "Ready for a fresh attempt.";});
        void Begin(int days){Set("days",days);Set("extra",0);}
        void Extend(string label)=>Offer("extend",label,"Grant two additional days once per commitment.",1,!Busy || V("extra")>0?"Need an unextended commitment.":null,Last?84:0,()=>
        {Set("extra",1);Add("days",2);return "Two more days granted.";});
        string Era=>Grade switch{0=>"Village clubs",1=>"Regional guilds",2=>"Public exhibitions",3=>"National associations",_=>"Connected societies"};
        bool Night=>MathF.Sin((sim.Calendar%1-.25f)*MathF.Tau)<.027f;
        Building? Hall=>Sites().FirstOrDefault(x=>x.Kind is B.MeetingHouse or B.TownHall or B.School);
        Citizen? Host=>Member("host");
        void Session(Citizen c,Building b,int days){Set("host",c.Id);Set("site",b.Id);Set("visits",0);Begin(days);}
        bool Nearby(Citizen a,Building b)=>a.Position.DistanceTo(b.Position)<=22+4*Grade && sim.SameShore(a.Position,b.Position);
        void Award(Citizen c){c.Happiness=Math.Min(100,c.Happiness+4);Set("benefit",4+Grade);}
        void Invite(string key,string title,string description,int days,int cost,Building? site,Action<Citizen>? select=null)
        {
            var member=Pool().Where(c=>site!=null && Nearby(c,site)).FirstOrDefault();
            Offer(key,title,description+" Host · "+(member?.PersonalName??"vacant"),cost,!Free || member==null || site==null?"Need a free club and a nearby willing host.":null,74,()=>
            {Session(member!,site!,days);select?.Invoke(member!);return title+" began.";});
        }
        WildGroup? Wildlife()=>sim.HasFood?sim.Food.Wildlife.FirstOrDefault(g=>g.Id==V("wild") && sim.CanTrack(Id,g)):null;
        IEnumerable<WildGroup> Visible()=>sim.HasFood?sim.Food.Wildlife.Where(g=>g.Count>0 && sim.CanTrack(Id,g)):[];
        bool StoneFace(Point p)=>sim.Terrain.NearDeposit(p,DepositKind.Stone,14) || sim.Terrain.Height(p)>=8;
        string[] PetNames=>["Mallow","Thistle","Rye","Hazel","Marble","Sorrel","Clover","Bracken"];
        public void Open()
        {
            if(Review && V("charter")==0)return;
            int days=V("days");
            if(Review && V("benefit")>0)Add("benefit",-1);

            switch(S.Number)
            {
                case 716:Ants();break;
                case 717:Climbing();break;
                case 718:Aquarium();break;
                case 719:Birds();break;
                case 720:Gardening();break;
                case 721:Railway();break;
                case 722:Astronomy();break;
                case 723:Hiking();break;
                case 724:Reenactment();break;
                case 725:Collecting();break;
                case 726:Camping();break;
                case 727:Fishing();break;
                case 728:Cooking();break;
                case 729:Photography();break;
                case 730:BoardGames();break;
                case 731:Reading();break;
                case 732:Cats();break;
                case 733:Dogs();break;
                case 734:Exercise();break;
                case 735:Crafts();break;
            }
            if(!Review)ClubInvitation();
            if(Review && days>0 && Busy)Add("days",-1);
        }

        void Ants()
        {
            int calm=V("calm",75);
            if(Review)
            {
                if(!Busy){Set("calm",Math.Min(100,calm+6));return;}
                if(Host==null || Site()==null || calm<45){Finish(false,"displays","The teaching display closed to protect its colony.");return;}
                Set("calm",calm-6);
                if(Last)
                {
                    bool ok=V("notes")>=2;
                    if(ok){Award(Host!);Add("audience",4+Grade);}
                    Finish(ok,"displays",ok?"Two non-invasive observations were shown to the class.":"The educator lacked sufficient observations.");
                }
                return;
            }
            Show("The quiet colony classroom",$"Simulated colony calm {calm}/100 · Observation notes {V("notes")}/2 · Displays {V("displays")} · Visitors {V("audience")}\n"+
                "Host four-day educational displays. Record two observations without contact. Calm falls six daily during display and recovers six while closed. Keep calm above 45.",
                "Host three protected displays",V("displays")>=3,"The display closed. Rest the colony before a new class.");
            Charter("colony","Open a colony classroom","Keep a simulated teaching colony separate from wild populations.",3);
            var hall=Hall;var teacher=Pool().FirstOrDefault();
            Offer("display","Schedule a display","Four days with a volunteer educator. Require 70 calm to begin.",0,
                !Free || calm<70 || teacher==null || hall==null?"Need a rested colony, hall and educator.":null,75,()=>
            {Session(teacher!,hall!,4);Set("notes",0);return "The observation window opened.";});
            Offer("note","Record a quiet observation","Record one observation per day without handling the colony.",0,
                !Busy || V("notes")>=2?"No current observation slot.":null,85,()=>{Add("notes");return "Observation recorded.";});
            Reset("Rest the colony");
        }

        void Climbing()
        {
            if(Review)
            {
                if(!Busy)return;
                var c=Host;var basecamp=Site();
                if(c==null || basecamp==null || !StoneFace(basecamp.Position)){Finish(false,"ascents","The climbing community lost access.");return;}
                if(Nearby(c,basecamp) && c.Fatigue<65 && !sim.PredatorRisk(Id,basecamp.Position))
                {Add("visits");c.Fatigue=Math.Min(100,c.Fatigue+5);}
                if(Last)
                {
                    bool ok=V("visits")>=3 && V("access")>0;
                    if(ok){Set("access",0);Award(c);Set("last",basecamp.Id);}
                    Finish(ok,"ascents",ok?$"{c.PersonalName} surveyed the natural route at #{basecamp.Id}.":"The route lacked access approval or three attended days.");
                }
                return;
            }
            Show("Natural climbing access",$"Volunteer {Host?.PersonalName??"vacant"} · Route #{V("site")} · Access permit {V("access")}/1 · Days {V("visits")}/3 · Ascents {V("ascents")}\n"+
                "Choose a base near stone or elevation eight. Protect access, maintain safe conditions and attend three of five days. Rest climbers between attempts.",
                "Document four natural routes",V("ascents")>=4,"Close the route until access and the volunteer recover.");
            Charter("climb","Charter the climbing community","Survey accessible rock faces from operating buildings.",3);
            Offer("access","Protect route access","Issue one access permit for an attended route.",1,V("charter")==0 || V("access")>0?"Need a registered club with an empty permit.":null,82,()=>
            {Set("access",1);return "Access protected.";});
            foreach(var host in Sites().Where(x=>x.Id!=V("last") && StoneFace(x.Position)).Take(5))
                Invite("climb-"+host.Id,"Survey near "+host.Kind+" #"+host.Id,"Nearby climber with fatigue below 65.",5,0,host);
            Reset("Rest the climbing community");
        }

        void Aquarium()
        {
            int quality=V("water",85);
            if(Review)
            {
                if(!Busy){Set("water",Math.Min(100,quality+5));return;}
                if(Site()==null || Host==null || quality<55){Finish(false,"habitats","The habitat closed for a welfare review.");return;}
                Set("water",Math.Max(0,quality-V("load")));
                if(Last)
                {
                    bool ok=V("water")>=55;
                    if(ok){Add("visitors",V("load"));Award(Host!);}
                    Finish(ok,"habitats",ok?"The exhibit passed its welfare review.":"Water quality fell below the exhibit minimum.");
                }
                return;
            }
            Show("Aquatic habitat federation",$"Water quality {quality}/100 · Daily load {V("load")} · Habitats {V("habitats")} · Visitors {V("visitors")}\n"+
                "Run a simulated four-day exhibit. Maintain water quality at 55 or better. Large exhibits host more people and require more frequent servicing. No wild fish are removed.",
                "Welcome 32 visitors",V("visitors")>=32,"The exhibit closed. Service the habitat before opening again.");
            Charter("aquarium","Found the habitat federation","Set welfare limits for public aquatic displays.",4);
            foreach(int load in new[]{8,13})
                Invite("tank-"+load,load==8?"Stream habitat":"Tidal gallery",$"Quality falls by {load} daily.",4,1,quality>=75?Hall:null,_=>Set("load",load));
            Offer("filter","Service filtration","Restore 30 quality up to 100.",1,V("charter")==0 || quality>80?"Service at 80 or lower.":null,quality<=74?80:0,()=>
            {Set("water",Math.Min(100,quality+30));return "Filtration serviced.";});
            Reset("Close the exhibit");
        }

        void Birds()
        {
            int season=(int)sim.CurrentSeason;
            bool Avian(WildGroup g)=>g.Species is WildSpecies.WildBird or WildSpecies.Duck or WildSpecies.Goose;
            if(!sim.HasFood)
            {
                if(Review)
                {
                    if(!Busy)return;
                    var field=Site();var scout=Host;
                    if(field==null || scout==null || V("season")!=season){Finish(false,"surveys","The station closed or the season ended.");return;}
                    if(Nearby(scout,field))Add("visits");
                    if(!Last)return;
                    bool ok=V("visits")>=2;
                    if(ok){Set("map",V("map")|(1<<season));Award(scout);}
                    Finish(ok,"surveys",ok?"A seasonal habitat map was filed. No sightings were claimed.":"There were too few observations at the station.");
                    return;
                }
                Show("Seasonal habitat survey",$"{sim.CurrentSeason} · Station #{V("site")} · Observations {V("visits")}/2 · Maps {V("surveys")}\n"+
                    "Wildlife is disabled. Survey wooded, elevated or developed habitats in each season without recording bird sightings. Stay near the station for two of three days.",
                    "Survey habitats in all four seasons",V("map")==15,"The survey lost its station or season. Plan the next survey after reopening.");
                Charter("bird","Establish an observation society","Document seasonal habitat at local survey points.",3);
                foreach(var point in Sites().Where(b=>b.Kind==B.TownHall || StoneFace(b.Position) || sim.Terrain.NearDeposit(b.Position,DepositKind.Forest,24)).Take(5))
                    Invite("habitat-"+point.Id,$"Survey {point.Kind} #{point.Id}",$"Season · {sim.CurrentSeason}.",3,0,(V("map")&(1<<season))==0?point:null,_=>Set("season",season));
                Reset("Close the habitat survey");
                return;
            }
            if(Review)
            {
                if(!Busy)return;
                var site=Site();var bird=Wildlife();var watcher=Host;
                if(site==null || watcher==null || V("season")!=season){Finish(false,"sightings","The station closed or the season changed.");return;}
                if(bird!=null && Avian(bird) && bird.Count>0 && Nearby(watcher,site) && bird.Position.DistanceTo(site.Position)<=42+Grade*6)
                {
                    Set("seen"+season,bird.Id);Set("species"+season,(int)bird.Species);Set("mask",V("mask")|(1<<season));Award(watcher);
                    Finish(true,"sightings",$"{watcher.PersonalName} observed {bird.Name} during {sim.CurrentSeason}.");
                }
                else if(Last)Finish(false,"sightings","No visible bird flock visited the observation station.");
                return;
            }
            Show("Four-season bird atlas",$"{sim.CurrentSeason} · Station #{V("station")} · Flock #{V("wild")} · Sightings {V("sightings")}\n"+
                string.Join(" · ",Enumerable.Range(0,4).Where(i=>V("seen"+i)>0).Select(i=>$"{(Season)i} · {(WildSpecies)V("species"+i)}"))+
                "\nEstablish a viewing station. Observe a different visible flock each season with a volunteer nearby. Requires wildlife.",
                "Observe birds in every season",V("mask")==15,"The observation window closed. Review the station and seasonal timing.");
            Charter("bird","Establish an observation society","Document real wild bird sightings by location and season.",3);
            foreach(var b in Sites().Take(6))
                Offer("station-"+b.Id,$"Station at {b.Kind} #{b.Id}","Designate a birdwatching point at an existing site.",0,
                    !Free || V("station")==b.Id?"Choose a different station between watches.":null,Site("station")==null?75:0,()=>
                {Set("station",b.Id);return "Observation point registered.";});
            var station=Site("station");
            if(station!=null)
            foreach(var bird in Visible().Where(g=>Avian(g) && g.Id!=V("seen"+season) && g.Position.DistanceTo(station.Position)<=42+Grade*6).Take(5))
                Invite("watch-"+bird.Id,$"{bird.Name} #{bird.Id}","Record a sighting before the season changes.",3,0,station,_=>{Set("season",season);Set("wild",bird.Id);});
            Extend("Allow a longer watch");Reset("Close the seasonal watch");
        }

        void Gardening()
        {
            var a=Host;var z=Member("rival");
            if(Review)
            {
                if(!Busy)return;
                var plot=Site();
                if(a==null || z==null || plot==null){Finish(false,"prizes","The garden lost a volunteer or its plot.");return;}
                if(n.Production[(int)R.Food]>0 && sim.OnDuty(plot))
                {
                    if(Nearby(a,plot))Add("first",1+sim.RandomInt(a.Id+V("days")*137,5));
                    if(Nearby(z,plot))Add("second",1+sim.RandomInt(z.Id+V("days")*233,5));
                }
                if(Last)
                {
                    bool ok=V("first")>0 && V("second")>0;var winner=V("first")>=V("second")?a:z;
                    if(ok){Set("winner",winner.Id);Award(winner);}
                    Finish(ok,"prizes",ok?$"{winner.PersonalName} won the community garden prize.":"Both entries need productive attendance.");
                }
                return;
            }
            Show("Community garden prizes",$"{a?.PersonalName??"First"} {V("first")} · {z?.PersonalName??"Second"} {V("second")} · Plot #{V("site")} · Prizes {V("prizes")}\n"+
                "Pair two gardeners near a productive farm. During four days every attended harvest earns one to five points for each present volunteer. The first entrant wins ties.",
                "Award four garden prizes",V("prizes")>=4,"Both gardeners must attend. Review staffing and transport.");
            Charter("garden","Open community garden prizes","Organise a local garden contest with two volunteers.",3);
            foreach(var farm in Sites().Where(x=>x.Kind==B.Farm).Take(5))
            {
                var pair=Pool().Where(c=>Nearby(c,farm)).Take(2).ToArray();
                Offer("garden-"+farm.Id,"Contest at farm #"+farm.Id,string.Join(" · ",pair.Select(c=>c.PersonalName)),1,
                    !Free || pair.Length!=2?"Need two nearby volunteers.":null,71,()=>
                {Session(pair[0],farm,4);Set("rival",pair[1].Id);Set("first",0);Set("second",0);return "Community contest opened.";});
            }
            Extend("Allow further judging");Reset("End the contest");
        }

    }
}
