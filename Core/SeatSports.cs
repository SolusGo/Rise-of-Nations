using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void SportsBoard(Nation n,SeatBoard b)=>Sports(n,b);
    private void SportsDay(Nation n)=>Sports(n,null);
    private void Sports(Nation n,SeatBoard? b)
    {
        var s=n.Seat;
        int grade=ScienceGrade(n);
        int V(string key)=>s.Read(key);
        void Set(string key,int value)=>s.Set(key,value);
        void Add(string key,int value=1)=>s.Add(key,value);
        void Cool(string key){if(V(key)>0)Add(key,-1);}
        Building? Site(int id)=>InstitutionSite(n,id);
        IEnumerable<Building> Sites()=>ReviewSites(n.Id).Where(x=>x.Nation==n.Id && Site(x.Id)!=null);
        Citizen? Person(string key)=>ScienceFellow(n,V(key));
        List<Citizen>? pool=null;
        List<Citizen> People()=>pool??=Trials(n).Where(ScienceWilling).OrderBy(c=>c.Fatigue).ThenBy(c=>c.Id).ToList();
        var athlete=Person("athlete");
        string Name(Citizen? c)=>c?.PersonalName??"Vacant";
        void Compete(Citizen c,int effort){c.Fatigue=Math.Min(100,c.Fatigue+effort);c.Happiness=Math.Min(100,c.Happiness+3);}
        void Head(string title,string text,string badge,bool done,string? warning=null)
        {
            b!.Describe(title,$"{CircuitEras[CurrentAge(n.Id)]} · {CurrentSeason} · {n.Leader?.Name}\n{text}");
            b.Badge(badge,done);if(warning!=null)b.Warn(warning);
        }
        void Act(string id,string name,string description,int cost,int priority,string? reason,Action callback)=>
            b!.Offer(id,name,description,cost,reason,priority,()=>{callback();return description;});
        void Recruit(string id,string label,int price,Action setup)
        {
            var c=People().FirstOrDefault();
            Act(id,label,$"Select {Name(c)} for training.",price,9,athlete!=null?"An athlete is enrolled.":c==null?"No one is available.":null,()=>{Set("athlete",c!.Id);setup();});
        }
        switch(s.Number)
        {
            case 371:
            {
                if(b==null){Cool("rest");break;}
                int d=V("difficulty"),execution=Math.Clamp(10+V("practice")-d*2-(int)(athlete?.Fatigue??0)/15,0,10);
                Head("The floor final",$"{Name(athlete)} · difficulty {d}/6 · execution {execution}/10 · projected score {d+execution} · medals {V("medals")}.",
                    "A perfect landing",V("best")>=14,V("falls")>1?"Repeated falls require a safer routine.":null);
                Recruit("routine","Create a routine",4,()=>{Set("difficulty",2);Set("practice",0);});
                Act("twist","Add a twist","Gain difficulty but lose two points of execution.",1,execution>=9&&d<4?8:0,athlete==null||d>=6?"Require an open routine below difficulty six.":null,()=>Add("difficulty"));
                Act("land","Drill the landing","Add three execution points, up to nine in training.",2,execution<10?7:0,athlete==null||V("practice")>=9?"Training unavailable.":null,()=>Add("practice",3));
                Act("simplify","Remove a twist","Reduce risk and clear the fall review.",1,V("falls")>0?9:0,d<2?"Already at minimum difficulty.":null,()=>{Cool("difficulty");Set("falls",0);});
                Act("final","Enter the final","Medal at twelve. Execution below five risks a fall.",2,8,athlete==null||V("rest")>0?"Need a rested gymnast.":null,()=>{
                    Set("best",Math.Max(V("best"),d+execution));if(d+execution>=12)Add("medals");if(execution<5)Add("falls");
                    Set("rest",3);Set("practice",0);Compete(athlete!,10);
                });break;
            }
            case 372:
            {
                if(b==null){Cool("retest");break;}
                var teacher=Person("teacher");
                int belt=V("belt");
                Head("The grading hall",$"Instructor {Name(teacher)} · pupil {Name(athlete)} · grade {belt}/5 · forms {V("form")} · sparring {V("spar")} · threshold {belt+1} each.",
                    "A new instructor",V("teachers")>0,V("retest")>0?"Rest after the failed examination.":null);
                var instructor=People().Where(c=>c!=athlete).MaxBy(c=>c.Experience);
                Act("dojo","Open a dojo",$"Appoint {Name(instructor)} to teach.",5,9,teacher!=null||instructor==null?"Requires a vacancy and instructor.":null,()=>Set("teacher",instructor!.Id));
                var pupil=People().FirstOrDefault(c=>c!=teacher);
                Act("pupil","Admit a student",$"Enrol {Name(pupil)}.",1,8,athlete!=null||pupil==null||teacher==null?"Requires a teacher and open place.":null,()=>{Set("athlete",pupil!.Id);Set("belt",0);Set("spar",0);Set("form",0);});
                foreach(string key in new[]{"form","spar"})
                    Act(key,key=="form"?"Practise forms":"Spar in pairs","Learn two marks under supervision.",1,V(key)<=belt?8:0,athlete==null||teacher==null||V(key)>=5?"Requires student, instructor and room to improve.":null,()=>Set(key,Math.Min(5,V(key)+2)));
                bool pass=V("form")>belt&&V("spar")>belt;
                Act("grade","Examine the student","Pass both sections. At fifth grade the pupil takes over.",2,pass?10:0,athlete==null||teacher==null||V("retest")>0?"Need both participants and a cleared exam date.":null,()=>{
                    if(!pass){Set("retest",2);return;}
                    Add("belt");Add("promotions");Set("form",0);Set("spar",0);Compete(athlete!,4);
                    if(belt==4){Add("teachers");Set("teacher",athlete!.Id);Set("athlete",0);}
                });break;
            }
            case 373:
            {
                if(b==null){Cool("recovery");break;}
                int category=V("class"),best=V("record"+category),limit=50+category*20+grade*2+V("strength")-(int)(athlete?.Fatigue??0)/5;
                Head("The lifting platform",$"{Name(athlete)} · {(category==1?"light":"heavy")} · best {best} kg · capacity {limit} kg · recovery {V("recovery")} days.",
                    "Records in both classes",V("record1")>0 && V("record2")>0,V("missed")>1?"Return to strength training before the next attempt.":null);
                Recruit("scales","Certify the scales",3,()=>{Set("class",1);Set("strength",0);Set("record1",0);Set("record2",0);});
                Act("class","Change weight class","Take three days to adjust and keep separate records.",2,best>0&&V("record"+(3-category))==0?8:0,athlete==null||V("recovery")>0?"Wait for recovery.":null,()=>{Set("class",3-category);Set("recovery",3);});
                Act("power","Train strength","Add five kilograms of capacity.",2,limit<best+3?8:0,athlete==null||V("strength")>=50||V("recovery")>0?"Require a recovered developing lifter.":null,()=>Add("strength",5));
                int attempt=Math.Max(45+category*20,best+3);
                Act("lift","Attempt "+attempt+" kg","Set a new personal record or lose four days to recovery.",2,6,athlete==null||V("recovery")>0?"Need a recovered lifter.":null,()=>{
                    if(limit>=attempt){Set("record"+category,attempt);Add("records");Set("missed",0);}else Add("missed");
                    Set("recovery",limit>=attempt?2:4);Compete(athlete!,8);
                });break;
            }
            case 374:
            {
                if(b==null){Cool("rest");break;}
                int hills=V("hills"),length=V("legs"),water=length+hills+(CurrentSeason==Season.Summer?1:0);
                Head("The endurance route",$"Runner {Name(athlete)} · {length} loops · climbs {hills} · water stops {V("stops")}/{water} · finishes {V("finishes")}.",
                    "A full marathon",V("long")>0,V("dnf")>0?"A runner withdrew. Complete the support network.":null);
                Recruit("route","Survey a marathon route",5,()=>{Set("legs",1);Set("hills",0);});
                Act("loop","Extend the route","Survey another loop over the capital hinterland.",2,length<3?7:0,length==0||length>=3?"Select a short route first.":null,()=>{
                    var finish=n.Capital+new Point(6*length,4*length);
                    if(Terrain.Height(finish)>Terrain.Height(n.Capital)+1)Add("hills");Add("legs");
                });
                Act("station","Staff water stops","Establish two more aid stations.",2,8,length==0||V("stops")>=water?"No additional staff needed.":null,()=>Add("stops",2));
                Act("run","Start the race","Unsupported runners will withdraw. Running consumes the water supply.",2,V("stops")>=water?6:0,athlete==null||V("rest")>0?"Rest or enrol a runner.":null,()=>{
                    if(V("stops")<water)Add("dnf");else{Add("finishes");Set("dnf",0);if(length==3)Add("long");}
                    Set("stops",0);Set("rest",length);Compete(athlete!,5*length);
                });break;
            }
            case 375:
            {
                if(b==null){Cool("closed");break;}
                var port=Site(V("port"));
                var next=Sites().Where(x=>x.Kind==B.Dock&&x.Id!=V("port")).OrderBy(x=>x.Id<V("port")).ThenBy(x=>x.Id).FirstOrDefault();
                int Wave(Building? dock,int side)
                {
                    if(dock==null || Berth(dock.Position) is not {} sea)return 0;
                    float depth=-Terrain.Height(sea+Point.Polar(side==1?.4f:3.54f,3));
                    return Math.Clamp(2+(int)depth+(CurrentSeason==Season.Winter?2:0)+(Day+side)%3,1,9);
                }
                int swell=V("break")==0?0:Wave(port,V("break"));
                bool storm=port!=null && State.Weather.Values.Any(h=>h.Kind==WeatherHazard.Storm && h.Starts<=Day && h.Ends>Day && port.Position.DistanceTo(h.Center)<25);
                Head("The coastal heats",$"Dock #{port?.Id??0} · west {Wave(port,2)} · east {Wave(port,1)} · chosen swell {swell}/9 · events {V("contests")}.",
                    "Both breaks ridden",V("east")>0&&V("west")>0,storm?"Storm closure at the host port.":null);
                Act("beach","Inspect the breaks","Chart the coast for sanctioned heats.",4,8,V("chart")>0?"Charts prepared.":null,()=>Set("chart",1));
                Act("port","Select dock #"+(next?.Id??0),"Survey the two breaks around the next home dock.",2,port==null?9:0,V("chart")==0||next==null?"Chart the coast and build a dock.":null,()=>{Set("port",next!.Id);Set("break",0);});
                for(int i=1;i<=2;i++)
                {
                    int side=i;
                    Act("shore"+i,i==1?"Choose east":"Choose west","Move the judging team and rescue boat.",1,V("break")==0||swell>7?7:0,port==null||V("break")==side?"Select another available break.":null,()=>Set("break",side));
                }
                Act("heat","Host a surfing heat","Swell of one to seven is safe outside storms.",2,9,storm||swell is <1 or >7||V("closed")>0?"Wait for safe conditions and a free beach.":null,()=>{
                    Add("contests");Add(V("break")==1?"east":"west");Set("closed",2);
                });break;
            }
            case 376:
            {
                bool snow=CurrentSeason==Season.Winter||V("snow")>0;
                if(b==null)
                {
                    if(snow&&V("run")>0)
                    {
                        int guests=Math.Min(V("beds"),2*V("run")+grade);
                        Add("visitors",guests);if(guests==V("beds")&&V("run")>1)Add("crowding");
                    }
                    Cool("snow");break;
                }
                Head("The mountain lodge",$"Snow {(snow?"open":"absent")} · beds {V("beds")}/12 · run {V("run")}/3 · visitors {V("visitors")}.",
                    "A full season",V("visitors")>=36,V("crowding")>3?"Open more beds or choose an easier run.":null);
                Act("lodge","Open a ski lodge","Open four beds beside a beginner run.",6,8,V("beds")>0?"The lodge is open.":null,()=>{Set("beds",4);Set("run",1);});
                Act("trail","Change the run","Cycle beginner, intermediate and expert slopes. Harder runs attract more guests.",2,V("beds")>=8&&V("run")<3?5:0,V("beds")==0?"Open a lodge first.":null,()=>{Set("run",V("run")%3+1);Set("crowding",0);});
                Act("beds","Extend the lodge","Add four beds and disperse queues.",5,6,V("beds") is 0 or 12?"Need an open lodge below capacity.":null,()=>{Add("beds",4);Set("crowding",0);});
                Act("snow","Preserve winter snow","Keep the route open for three off-season days.",3,7,snow||V("beds")==0?"Need closed slopes.":null,()=>Set("snow",3));break;
            }
            case 377:
            {
                if(b==null){Cool("permit");break;}
                int diversity=Enumerable.Range(1,3).Count(i=>V("feature"+i)>0);
                Head("Public park jam",$"Public park {V("slots")}/4 features · variety {diversity} · last score {V("score")} · festivals {V("festivals")}.",
                    "Every line in the park",V("best")>=12,V("wear")>2?"Close the park for resurfacing.":null);
                Act("park","Plan a skate park","Reserve a public square and four feature slots.",5,8,V("park")>0?"Park reserved.":null,()=>Set("park",1));
                foreach(int i in new[]{1,2,3})
                    Act("feature"+i,i==1?"Build rails":i==2?"Build a bowl":"Add a street gap","New combinations score more than repeats.",2,V("feature"+i)==0?8:3,V("park")==0||V("slots")==4?"Need an open feature slot.":null,()=>{Add("slots");Add("feature"+i);});
                Act("jam","Hold a creative jam","Score the combination of features and new lines.",2,6,V("slots")<2||V("permit")>0||V("wear")>2?"Need two features, a permit and safe surfaces.":null,()=>{
                    int score=diversity*3+V("slots")-V("wear");
                    Set("score",score);Set("best",Math.Max(score,V("best")));Add("wear");Add("festivals");Set("permit",3);
                });
                Act("surface","Resurface the park","Clear wear and restore safe landings.",3,9,V("wear")==0?"Surfaces in good repair.":null,()=>Set("wear",0));break;
            }
            case 378:
            {
                if(b==null){Cool("rest");break;}
                int holes=V("holes");
                Head("The championship links",$"Holes {holes}/18 · par {V("par")} · hazards {V("hazards")} · prestige {V("prestige")}.",
                    "Host the open",V("major")>0);
                Act("course","Lay out a golf course","Survey two potential directions from the capital.",5,8,V("map")>0?"Ground mapped.":null,()=>Set("map",1));
                for(int i=0;i<2;i++)
                {
                    var point=n.Capital+Point.Polar(holes*.3f+i*3.14f,10+holes);
                    int rough=Math.Clamp((int)(Terrain.Slope(point)*8)+ (Terrain.Height(point)<=0?2:0),0,3);
                    Act("fair"+i,i==0?"Lay the outward loop":"Lay the inward loop",$"Three holes, {rough} hazards. Par {11+rough}.",2+rough,7+rough,V("map")==0||holes==18?"Need surveyed ground and space.":null,()=>{
                        Add("holes",3);Add("par",11+rough);Add("hazards",rough);
                    });
                }
                Act("open","Host a tournament","Nine holes allow invitationals. Eighteen allow majors.",4,6,holes<9||V("rest")>0?"Need at least nine holes and rested greens.":null,()=>{
                    Add("prestige",holes/3+V("hazards"));Add("tournaments");if(holes==18)Add("major");Set("rest",4);
                });break;
            }
            case 379:
            {
                if(b==null){Cool("pause");break;}
                int range=V("leg")+1;
                Head("The national bow circuit",$"Standard {V("standard")} · verified sets {V("sets")} · next range {range*20} m · circuits {V("circuits")}.",
                    "All three ranges",V("circuits")>0,V("faults")>1?"Inspect warped limbs and restring the bows.":null);
                Act("bows","Approve a bow standard","Certify the national draw weight.",4,8,V("standard")>0?"Standard adopted.":null,()=>Set("standard",1));
                Act("check","Inspect the equipment","Certify three sets and remove damaged equipment.",2,V("sets")<range?8:0,V("standard")==0||V("sets")>3?"Need a standard and room on the rack.":null,()=>{Add("sets",3);Set("faults",0);});
                Act("shoot","Shoot at "+range*20+" metres",$"Use {range} matched sets or forfeit the round.",2,V("sets")>=range?9:0,V("standard")==0||V("pause")>0?"Wait for a sanctioned meet.":null,()=>{
                    if(V("sets")<range){Add("faults");Set("leg",0);return;}
                    Add("sets",-range);Set("leg",range%3);if(range==3){Add("circuits");Set("pause",4);}
                });break;
            }
            case 380:
            {
                if(b==null){Cool("travel");break;}
                string[] fields=["Track","Swimming","Archery"];
                string Key(int i)=>"entry"+i;
                var team=Enumerable.Range(0,3).Select(i=>Person(Key(i))).ToArray();
                string list=string.Join(" · ",fields.Select((label,i)=>label+" "+Name(team[i])));
                Head("National selection trials",$"{list}\nDelegations {V("delegations")} · return in {V("travel")} days.",
                    "Three colours abroad",V("delegations")>0);
                Act("committee","Convene the committee","Invite candidates to three qualifying events.",5,9,V("sitting")>0?"Trials authorised.":null,()=>Set("sitting",1));
                for(int i=0;i<3;i++)
                {
                    int k=i;
                    var candidate=People().Where(c=>!team.Contains(c)).MaxBy(c=>k==0?100-c.Fatigue:k==1?c.Health:c.Experience);
                    Act("qualify"+i,"Qualify for "+fields[i],"Nominate "+Name(candidate)+" after trials.",2,8,V("sitting")==0||V("travel")>0?"Open the selection trials.":team[i]!=null||candidate==null?"Requires a vacancy and a fresh athlete.":null,()=>Set(Key(k),candidate!.Id));
                }
                Act("travel","Send the team","Compete in three disciplines. Allow four days before new trials.",5,10,team.Any(c=>c==null)?"Qualify three different competitors.":null,()=>{
                    for(int i=0;i<3;i++){Compete(team[i]!,8);Set(Key(i),0);}
                    Add("delegations");Set("travel",4);
                });break;
            }
        }
        if(b!=null)SportsOutreach(n,b);
    }
}

internal static class SeatSportsRules
{
    internal static int Opportunities(SeatState s)=>s.Number switch
    {
        371=>s.Read("medals"),372=>s.Read("promotions"),373=>s.Read("records"),374=>s.Read("finishes"),
        375=>s.Read("contests"),376=>s.Read("visitors")/12,377=>s.Read("festivals"),378=>s.Read("major"),
        379=>s.Read("circuits"),380=>s.Read("delegations"),_=>0
    };
    internal static void Validate(SeatState s)
    {
        int V(string key)=>s.Read(key);
        bool ok=V("outreach")<=Opportunities(s) && s.Accounts.Values.All(x=>x>=0) && (s.Number switch
        {
            371=>V("practice")<=9 && V("difficulty")<=6 && V("best")<=16,
            372=>V("form")<=5 && V("spar")<=5 && V("belt")<=5 && (V("teacher")==0||V("teacher")!=V("athlete")),
            373=>V("class")<=2 && V("strength")<=50 && V("recovery")<=4,
            374=>V("legs")<=3 && V("hills")<=2 && V("stops")<=6,
            375=>V("break")<=2 && V("chart")<=1,
            376=>V("run")<=3 && V("snow")<=3 && V("beds")<=12,
            377=>V("slots")<=4 && V("slots")==V("feature1")+V("feature2")+V("feature3") && V("wear")<=3,
            378=>V("holes")<=18 && V("holes")%3==0 && V("hazards")<=18 && V("par")<=84,
            379=>V("leg")<=2 && V("sets")<=6 && V("pause")<=4,
            380=>V("travel")<=4 && Enumerable.Range(0,3).Select(i=>V("entry"+i)).Where(i=>i!=0).Distinct().Count()==Enumerable.Range(0,3).Count(i=>V("entry"+i)!=0),
            _=>false
        });
        if(!ok)throw new InvalidDataException("Invalid sporting record.");
    }
}

public sealed partial class NationPolicy
{
    private static void SportsEffects(SeatState s,Action<E,float> change)
    {
        int V(string key)=>s.Read(key);
        switch(s.Number)
        {
            case 371:change(E.Influence,.03f*Math.Clamp(V("medals")-V("falls"),-4,5));break;
            case 372:change(E.Training,.02f*Math.Min(7,V("promotions")));break;
            case 373:change(E.Recovery,.025f*Math.Clamp(V("records")-V("missed"),-5,5));break;
            case 374:change(E.March,.02f*Math.Clamp(V("finishes")-V("dnf"),-4,6));break;
            case 375:change(E.Sailing,.02f*Math.Min(6,V("contests")));break;
            case 376:change(E.Trade,.002f*Math.Min(75,V("visitors")));change(E.Happiness,-Math.Min(5,V("crowding")));break;
            case 377:change(E.Happiness,Math.Min(5,V("score")/2)-V("wear"));break;
            case 378:change(E.Influence,.004f*Math.Min(36,V("prestige")));break;
            case 379:change(E.Archery,.03f*Math.Clamp(V("circuits")-V("faults"),-4,5));break;
            case 380:change(E.Influence,.04f*Math.Min(4,V("delegations")));break;
        }
    }
}
