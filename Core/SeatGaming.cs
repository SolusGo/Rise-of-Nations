using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    // Stable catalogue codes fit ordinary institution accounts. They never advance the campaign RNG.
    internal static int GamingOriginal(int nation,int day,int serial)=>
        1+(int)(((uint)nation*104729UL+(uint)day*7393UL+(uint)serial*65537UL)%1000000);
    private static readonly string[] GamingPlace=["Rain","Linen","Jade","Amber","Orchard","Ash","Paper","Copper","Marble","Frost","Willow","Quarry","Violet","Oak","Cinder","Tide"];
    private static readonly string[] GamingObject=["Couriers","Parade","Beacon","Towers","Crossing","Garden","Market","Regatta","Voyage","Workshop","Frontier","Harbour","Expedition","Summit","Compass","Bridges"];
    internal static string GamingTitle(int code)=>code<=0?"Unassigned":
        $"{GamingPlace[code%16]} {GamingObject[code/16%16]} · {code:D6}";

    private void GamingBoard(Nation n,SeatBoard b)
    {
        GamingOffice(n,b);
        new CulturalWork(this,n,b).Gaming();
    }
    private void GamingDay(Nation n)
    {
        GamingOffice(n,null);
        if(n.Seat.Read("encoreDays")>0)new CulturalWork(this,n,null).Gaming();
    }

    private void GamingOffice(Nation n,SeatBoard? board)
    {
        var s=n.Seat;
        int grade=HasAges?ScienceGrade(n):2;
        int V(string key)=>s.Read(key);
        void Set(string key,int value)=>s.Set(key,value);
        void Add(string key,int amount=1)=>s.Add(key,amount);
        void Cool(string key){if(V(key)>0)Add(key,-1);}
        Citizen? Person(string key)=>ScienceFellow(n,V(key));
        List<Citizen>? local=null;
        List<Citizen> People()=>local??=Trials(n).Where(ScienceWilling).ToList();
        static void Enjoy(Citizen c,int mood)=>c.Happiness=Math.Clamp(c.Happiness+mood,0,100);
        static void Work(Citizen c,int load)=>c.Fatigue=Math.Clamp(c.Fatigue+load,0,100);
        string Name(string key)=>State.Citizens.GetValueOrDefault(V(key))?.PersonalName??"vacant";
        void Status(string title,string text,string goal,bool won,string? warning=null)
        {
            string medium=!HasAges?"Open play":grade switch
            {
                0=>"Carved pieces",1=>"Table games",2=>"Mechanical cabinets",3=>"Broadcast play",_=>"Connected games"
            };
            board!.Describe(title,$"{medium} · {n.Leader?.Name}\n{text}");
            board.Badge(goal,won);
            if(warning!=null)board.Warn(warning);
        }
        void Offer(string key,string label,string detail,int cost,int priority,string? reason,Action apply)=>
            board!.Offer(key,label,detail,cost,reason,priority,()=>{apply();return detail;});
        void Issue(Citizen maker)
        {
            int serial=V("releases");
            int title=V("title");
            Set("game"+serial%6,title);
            Set("lastAuthor",maker.Id);
            Add("releases");Enjoy(maker,3);
            Minute(n,"Original release",$"{GamingTitle(title)} by {maker.PersonalName}.",3);
            Set("title",0);
        }
        switch(s.Number)
        {
            case 382:
            {
                var maker=Person("designer");
                int plan=V("plan"),work=V("work"),target=plan==2?8:5;
                if(board==null)
                {
                    if(plan==0 || work>=target)return;
                    if(maker==null || maker.Fatigue>=75)
                    {
                        if(V("delay")<3)Add("delay");
                        if(V("delay")==3 && V("blocked")==0){Set("blocked",1);Minute(n,"Production stalled","Replace the designer or schedule rest.",-2);}
                        return;
                    }
                    Set("work",Math.Min(target,work+1+(grade+Creativity(maker.Id)/8)/3));
                    Work(maker,3);Set("delay",0);Set("blocked",0);return;
                }
                var recruit=People().Where(c=>c!=maker).MaxBy(c=>Creativity(c.Id));
                var reviewer=People().Where(c=>c!=maker).MaxBy(c=>Aptitude(c.Id));
                string label=plan switch{1=>"Pattern puzzle",2=>"Trading campaign",_=>"Choose a brief"};
                Status("Original game workshop",$"{GamingTitle(V("title"))} · {label} · {Name("designer")}\nDevelopment {work}/{target} · tested {V("tested")} · defects {V("bugs")} · released {V("releases")}\nLatest {GamingTitle(V("releases")>0?V("game"+(V("releases")-1)%6):0)}. Campaigns earn more trade but take longer to test.",
                    "Release both designs",V("formats")==3,V("blocked")!=0 || plan>0 && maker==null?"Replace or rest the designer.":null);
                void Begin(int style)
                {
                    Set("designer",recruit!.Id);Set("plan",style);
                    Set("title",GamingOriginal(n.Id,Day,V("releases")+style));
                }
                string? blocked=plan!=0?"Finish the current title.":recruit==null?"No willing designer.":null;
                Offer("puzzle","Design a puzzle",$"Assign {recruit?.PersonalName} to five points of development.",4,12,blocked,()=>Begin(1));
                Offer("campaign","Design a trading campaign","Eight development points. A successful campaign also improves national commerce.",6,V("formats")==1?15:9,blocked,()=>Begin(2));
                Offer("staff","Change designer",$"Hand the design to {recruit?.PersonalName}. Keep completed work.",2,14,
                    plan==0 || maker!=null || recruit==null?"Needs a vacant project and a willing replacement.":null,()=>{Set("designer",recruit!.Id);Set("blocked",0);});
                Offer("rest","Schedule a break","Remove 25 fatigue from the designer.",0,maker?.Fatigue>=70?15:0,
                    maker==null || maker.Fatigue<20?"No tired designer.":null,()=>Work(maker!,-25));
                Offer("test","Test independently",$"{reviewer?.PersonalName} reviews the design before release.",2,14,
                    work<target || maker==null || reviewer==null || V("tested")!=0?"Requires completed work and two available residents.":null,()=>{
                        Set("tested",1);Set("bugs",Math.Max(1,plan+1-Aptitude(reviewer!.Id)/12));Work(reviewer,4);
                    });
                Offer("fix","Resolve defects","Correct two defects before release.",1,14,
                    V("bugs")==0 || maker==null?"No active defect or designer.":null,()=>Set("bugs",Math.Max(0,V("bugs")-2)));
                Offer("release","Release the game","Publish the reviewed title and retain it in a six-release catalogue.",0,17,
                    V("tested")==0 || V("bugs")>0 || maker==null?"Complete testing and all repairs first.":null,()=>{
                        Issue(maker!);Set("formats",V("formats")|plan);Set("plan",0);Set("work",0);Set("designer",0);Set("tested",0);Set("blocked",0);
                    });
                break;
            }
            case 383:
            {
                var trainee=Person("trainee");
                int slots=V("count");
                if(board==null)
                {
                    if(V("trainee")>0 && trainee==null){Set("trainee",0);Add("withdrawals");Minute(n,"Academy withdrawal","Open trials to recruit a replacement.",-2);}
                    for(int i=0;i<slots;i++)
                        if(Person("pro"+i)==null){Set("pro"+i,V("pro"+(slots-1)));Set("pro"+(slots-1),0);Set("count",--slots);i--;}
                    return;
                }
                var junior=People().Where(c=>!Enumerable.Range(0,slots).Any(i=>V("pro"+i)==c.Id))
                    .OrderBy(c=>c.Age>=25).ThenByDescending(c=>Aptitude(c.Id)+Creativity(c.Id)).ThenBy(c=>c.Age).FirstOrDefault();
                bool tired=trainee?.Fatigue>=65;
                string team=slots==0?"No graduates":string.Join(", ",Enumerable.Range(0,slots).Select(i=>Name("pro"+i)));
                Status("Academy selection trials",$"Candidate {Name("trainee")} · precision {V("aim")}/4 · teamwork {V("pair")}/4 · fatigue {trainee?.Fatigue??0:0}\nProfessional team {slots}/3 · {team}\nYoung adults under 25 have priority. Admit a returning adult if no younger candidate is available.",
                    "Fill the professional team",slots==3,tired?"Rest the candidate before the next drill.":null);
                Offer("scout","Hold an academy trial",$"{junior?.PersonalName} · age {junior?.Age:0} · initial ability comes from aptitude and creativity.",3,12,
                    junior==null || trainee!=null || slots==3?"Need a vacant place and an eligible adult.":null,()=>{
                        Set("trainee",junior!.Id);Set("aim",Aptitude(junior.Id)/8);Set("pair",Creativity(junior.Id)/8);
                    });
                foreach(bool teamDrill in new[]{false,true})
                {
                    string key=teamDrill?"pair":"aim";
                    Offer(key,teamDrill?"Practise team calls":"Train precision",$"Gain {2+grade/3} skill and twelve fatigue.",1,9-V(key),
                        trainee==null || tired || V(key)==4?"Need a rested trainee below the skill cap.":null,
                        ()=>{Set(key,Math.Min(4,V(key)+2+grade/3));Work(trainee!,12);});
                }
                Offer("break","Grant a rest day","Remove 30 fatigue.",0,tired?15:0,trainee==null || trainee.Fatigue<20?"No rest required.":null,()=>Work(trainee!,-30));
                Offer("promote","Sign to the professional team","Each retained graduate improves national training.",0,16,
                    trainee==null || slots>=3 || V("aim")<4 || V("pair")<4?"Both skills must reach four.":null,
                    ()=>{Set("pro"+slots,trainee!.Id);Add("count");Add("promotions");Set("trainee",0);Enjoy(trainee,4);});
                Offer("mentor","Retire the senior player","Free one team place and retain the promotion record.",0,0,
                    slots==0?"No signed players.":null,()=>{for(int i=1;i<slots;i++)Set("pro"+(i-1),V("pro"+i));Set("pro"+(slots-1),0);Add("count",-1);});
                break;
            }
            case 384:
            {
                var left=Person("first");var right=Person("second");
                if(board==null){Cool("repeat");if(V("repeat")==0)Cool("noise");return;}
                var volunteers=People().OrderByDescending(c=>Creativity(c.Id)).Take(2).ToArray();
                int a=left==null?0:6+Creativity(left.Id)+grade*2;
                int z=right==null?0:6+Aptitude(right.Id)+grade*2;
                int shared=Math.Min(a,z)*(V("format")==0?3:1)/4;
                int both=Math.Max(1,a+z-shared-V("noise"));
                bool active=left!=null && right!=null;
                string? reason=!active?"Recruit two active creators.":V("repeat")>0?"Audience resting.":null;
                Status("Creator programme schedule",$"{Name("first")} · {a} followers / {Name("second")} · {z} followers\nOverlap {shared} · repeated viewers {V("noise")} · next collaboration {both} unique viewers · peak {V("peak")}\nSolo shows build a host's reputation. Complementary formats reduce overlap.",
                    "Three collaborations and 20 unique viewers",V("joint")>=3 && V("peak")>=20,!active && V("first")>0?"A creator left. Reopen guild auditions.":null);
                Offer("guild","Recruit two creators","Pair two residents for solo shows or a joint programme.",4,13,
                    active || volunteers.Length<2?"Need a vacant partnership and two volunteers.":null,()=>{Set("first",volunteers[0].Id);Set("second",volunteers[1].Id);Set("format",0);});
                Offer("split","Separate programme formats","Use different subjects. Shared audience falls from three quarters to one quarter.",2,12,
                    !active || V("format")>0?"Separate formats already active or creators absent.":null,()=>Set("format",1));
                Offer("solo","Run a solo programme","Feature the next host. Improve morale and clear four repeat viewers.",0,V("noise")>=5?14:6,reason,()=>{
                    var host=V("solo")%2==0?left:right;Enjoy(host!,2);Add("solo");Set("noise",Math.Max(0,V("noise")-4));Set("repeat",1);
                });
                Offer("joint","Broadcast together",$"Reach {both} unique viewers. Repeat audiences need two days off.",1,11,reason,()=>{
                    Set("peak",Math.Max(both,V("peak")));Set("noise",Math.Min(10,V("noise")+5));Set("repeat",2);Add("joint");
                });
                break;
            }
            case 385:
            {
                int kind=V("run");
                int limit=V("limit");
                if(board==null)
                {
                    if(kind==0)return;
                    bool campaign=kind==2;
                    int day=V("elapsed")+1;
                    Set("elapsed",day);
                    // Production is the last closed day's output. Existing stock and imports never count.
                    int timber=(int)Math.Clamp(Math.Floor(n.Production[(int)R.Wood]),0,50);
                    int meals=(int)Math.Clamp(Math.Floor(n.Production[(int)R.Food]),0,50);
                    if(!campaign)Add("score",timber);
                    else if(V("score")==0 && meals>=2)Set("score",1);
                    else if(V("score")==1 && timber>=2)Set("score",2);
                    else if(V("score")==2 && meals>=2 && timber>=2)Set("score",3);
                    if(V("score")>=V("target"))
                    {
                        string record=campaign?"relay":"best";
                        if(V(record)==0 || day<V(record))Set(record,day);
                        Set("run",0);Add("finishes");Minute(n,"Verified finish",$"Completed in {day} days.",3);
                    }
                    else if(day>=limit){Set("run",0);Add("misses");Minute(n,"Clock expired","Reschedule after improving production.",-2);}
                    return;
                }
                Status("Production time trials",$"Elapsed {V("elapsed")}/{limit} days · progress {V("score")}/{V("target")} · sprint best {V("best")} · campaign best {V("relay")}\nOnly newly produced goods count. Campaign legs require two food, then two wood, then both on the same day.",
                    "Verify both courses",V("best")>0 && V("relay")>0,V("misses")>0 && kind==0?"A deadline passed. Rehearse to extend your next clock.":null);
                int target=4+grade;
                void Start(int course)
                {
                    Set("run",course);Set("elapsed",0);Set("score",0);Set("target",course==1?target:3);
                    Set("limit",course+2+V("practice"));Set("practice",0);Set("misses",0);
                }
                Offer("clock","Start the timber sprint",$"Produce {target} wood in {3+V("practice")} days.",3,10,kind==0?null:"Already timing a run.",()=>Start(1));
                Offer("relay","Begin a three-leg campaign",$"Complete the sequence in {4+V("practice")} days.",4,V("best")>0?12:7,kind==0?null:"Finish the active run.",()=>Start(2));
                Offer("practice","Rehearse the course","Add two days to the next time limit.",2,V("misses")>0?16:0,
                    kind!=0 || V("practice")>0?"Only once before a run.":null,()=>Set("practice",2));
                Offer("stop","Forfeit the attempt","Keep previous records. Forfeit the entry fee and lose one trust.",0,0,kind==0?"No active run.":null,
                    ()=>{Set("run",0);s.Trust=Math.Max(0,s.Trust-1);});
                break;
            }
            case 386:
            {
                int round=V("round");
                string Player(int index)=>"side"+index;
                if(board==null)
                {
                    if(round>0 && Enumerable.Range(0,4).Any(i=>Person(Player(i))==null))
                    {Set("round",0);Add("defaults");Minute(n,"League vacancy","A player withdrew. Reopen division entries.",-2);}
                    return;
                }
                var four=People().OrderByDescending(c=>Aptitude(c.Id)).ThenBy(c=>c.Id).Take(4).ToArray();
                int Power(int i)
                {
                    var c=Person(Player(i));
                    return c==null?0:10+Aptitude(c.Id)+Creativity(c.Id)/2+V("bonus"+i)-(int)c.Fatigue/12;
                }
                string Pair(int p)=>V(Player(p))==0?"awaiting entrants":$"{Name(Player(p))} {Power(p)} vs {Name(Player(p+1))} {Power(p+1)}";
                bool present=Enumerable.Range(0,4).All(i=>Person(Player(i))!=null);
                Status("Two-division championship",$"Premier · {Pair(0)}\nChallenger · {Pair(2)}\nSeasons {V("seasons")} · promotions {V("up")} · {(round==2?"playoff pending":round==1?"regular fixtures":"registration open")}\nThe weaker premier faces the winning challenger. Ties favour the current seed.",
                    "Finish three seasons with promotion",V("seasons")>=3 && V("up")>0,V("defaults")>0?"Reopen entries after a withdrawal.":null);
                Offer("draw","Seed two divisions","Select four willing players by aptitude. Future seasons retain league places.",4,13,
                    four.Length<4 || round>0 || present?"Need four players and an incomplete league.":null,()=>{
                        for(int i=0;i<4;i++){Set(Player(i),four[i].Id);Set("bonus"+i,0);}
                        Set("round",1);Set("defaults",0);
                    });
                Offer("season","Open another season","Keep last season's division membership.",2,11,!present || round!=0?"Finish the current season or seed the league.":null,()=>Set("round",1));
                Offer("camp","Coach the challengers",$"Increase both challenger ratings by {6+grade}, up to 30.",2,V("bonus2")<10?13:0,
                    round==0 || !present || V("bonus2")>=30?"No active challengers or training complete.":null,
                    ()=>{for(int i=2;i<4;i++)Set("bonus"+i,Math.Min(30,V("bonus"+i)+6+grade));});
                Offer("fixtures","Play both fixtures","Select one challenger and the premier at risk of relegation.",0,11,
                    round!=1 || !present?"Need four seeded players.":null,()=>{
                        Set("lower",Power(0)>=Power(1)?1:0);Set("upper",Power(2)>=Power(3)?2:3);Set("round",2);
                    });
                int lo=V("lower"),hi=V("upper");
                Offer("playoff","Resolve promotion",round!=2?"Play the fixtures first.":$"{Name(Player(hi))} ({Power(hi)}) challenges {Name(Player(lo))} ({Power(lo)}).",
                    0,16,round!=2 || !present?"No playoff available.":null,()=>{
                        if(Power(hi)>Power(lo))
                        {
                            int id=V(Player(lo));Set(Player(lo),V(Player(hi)));Set(Player(hi),id);
                            Add("up");Minute(n,"Promotion",$"{Name(Player(lo))} entered the premier division. {Name(Player(hi))} went down.",3);
                        }
                        else Minute(n,"Division retained",Name(Player(lo))+" held the premier place.",1);
                        Set("bonus2",0);Set("bonus3",0);Set("round",0);Add("seasons");
                    });
                break;
            }
            case 387:
            {
                int problem=V("problem"),answer=problem==0?0:problem%3+1;
                if(board==null)
                {
                    Cool("duration");
                    if(problem>0 && Day>=V("expires"))
                    {Set("problem",0);Add("losses");Minute(n,"Study expired","The opposing plan took effect before a response.",-2);}
                    return;
                }
                string[] plans=["none","harvest","mobility","fortification"];
                int next=1+(V("studies")+V("losses")+n.Id)%3;
                Status("Strategy study table",$"Opposition · {plans[problem]} · deadline day {V("expires")} · solved {V("studies")}\nMobility disrupts a harvest. Fortification checks mobility. Harvest sustains a siege.\nDoctrine · {plans[V("doctrine")]} · {V("duration")} days. A new victory replaces the current doctrine.",
                    "Demonstrate all three doctrines",V("learned")==7,V("losses")>0?"Review the matchup before committing.":null);
                Offer("study","Set up a challenge",$"Prepare for an opponent using {plans[next]}. Answer within four days.",3,12,
                    problem!=0?"A challenge is active.":null,()=>{Set("problem",next);Set("expires",Day+4);});
                foreach(int choice in new[]{1,2,3})
                {
                    string detail=choice switch {1=>"Harvest +15%, march −7%.",2=>"March +15%, fortification −7%.",_=>"Fortification +15%, harvest −7%."};
                    Offer("answer"+choice,"Commit to "+plans[choice],detail+$" A win applies for {5+grade} days.",0,choice==answer?14:2,
                        problem==0?"Set a challenge first.":null,()=>{
                            Set("problem",0);
                            if(choice!=answer){Add("losses");Minute(n,"Countered",plans[choice]+" failed against "+plans[problem]+".",-2);return;}
                            Set("doctrine",choice);Set("duration",5+grade);Set("learned",V("learned")|1<<(choice-1));Add("studies");Set("losses",0);
                            Minute(n,"Strategic study",plans[choice]+" prevailed against "+plans[problem]+".",2);
                        });
                }
                Offer("standdown","Suspend the doctrine","End both its benefit and its drawback.",0,0,V("duration")==0?"No active doctrine.":null,()=>Set("duration",0));
                break;
            }
            case 388:
            {
                var site=InstitutionSite(n,V("venue"));
                int exhibits=V("games");
                if(board==null)
                {
                    Cool("crowd");
                    if(exhibits!=0 && site==null)
                    {Set("games",0);Set("venue",0);Set("crowd",0);Minute(n,"Arcade closed","The host building is unavailable. Reopen at a working hall.",-2);}
                    return;
                }
                var host=exhibits==0?ReviewSites(n.Id).FirstOrDefault(x=>x.Nation==n.Id &&
                    x.Kind is B.TownHall or B.Marketplace or B.MeetingHouse && InstitutionSite(n,x.Id)!=null):null;
                int visitors=Math.Max(0,People().Count-V("crowd"));
                int skill=exhibits==1?visitors:Math.Min(visitors,(visitors+1)/2+V("feature"));
                int social=visitors-skill;
                Status("Public arcade floor",$"Venue #{V("venue")} · attractions {exhibits}/2 · sessions {V("sessions")} · wear {V("wear")}/4\nAvailable audience {visitors} · skill tables {skill} · social games {social}. Both attractions share one audience. A featured table draws one extra visitor from its rival.",
                    "Welcome five visitors to each attraction",V("skill")>=5 && V("social")>=5,V("wear")>=4?"Service the floor before admitting visitors.":null);
                Offer("venue","Open a games gallery",$"Equip {host?.Kind} #{host?.Id} with a skill table and public seating.",5,14,
                    host==null?"Requires an available town hall, meeting house or market.":null,()=>{Set("venue",host!.Id);Set("games",1);Set("wear",0);});
                Offer("social","Add a social game","Divide the audience between two competing attractions. Both can improve public happiness.",3,13,
                    exhibits!=1 || site==null?"Requires an operating single attraction.":null,()=>Set("games",2));
                Offer("feature",V("feature")==0?"Feature the skill table":"Restore equal billing","Change which attraction draws excess visitors.",0,0,
                    exhibits!=2?"Need both attractions.":null,()=>Set("feature",1-V("feature")));
                Offer("session","Open the doors",$"{visitors} visitors. Each visit raises the guest’s happiness. Add one wear.",0,11,
                    site==null || visitors==0 || V("wear")>=4?"No operating gallery, audience or service capacity.":null,()=>{
                        foreach(var c in People().Take(visitors))Enjoy(c,1);
                        Add("skill",skill);Add("social",social);Add("sessions");Add("wear");
                        Set("crowd",Math.Max(1,4-grade/2));
                    });
                Offer("service","Service both attractions","Clear wear and refresh the audience.",2,V("wear")>=4?18:0,
                    site==null || V("wear")==0?"Nothing to repair.":null,()=>{Set("wear",0);Set("crowd",0);});
                break;
            }
            case 389:
            {
                int spec=V("spec"),generation=V("generations");
                int power=spec==2?3:1;
                int wood=spec==2?5:2;
                int stone=spec==2?2:1;
                if(board==null){Cool("heat");return;}
                var parts=new Dictionary<R,float>{{R.Wood,wood},{R.Stone,stone}};
                Status("Hardware generation bench",$"Generation {generation+1} · {(spec==2?"performance":spec==1?"efficient":"unassigned")} · output {V("output")}/6 · heat {V("heat")}/4\nEfficient batches use less stock. Performance batches finish sooner but run hotter. Last model {(V("shipped")==2?"performance":V("shipped")==1?"efficient":"none")}.",
                    "Ship both product lines",V("models")==3,V("heat")>=3?"Cool the bench before another performance run.":null);
                int fee=4+Math.Min(3,generation);
                Offer("chip","Design an efficient unit","Two timber and one stone per batch. Two output per run.",fee,V("models")==1?6:12,
                    spec!=0?"Complete the current design.":null,()=>Set("spec",1));
                Offer("performance","Design a performance unit","Five timber and two stone per batch. Three output per run.",fee+2,V("models")==1?14:10,
                    spec!=0?"Complete the current design.":null,()=>Set("spec",2));
                Offer("batch","Run a production batch",$"Spend {wood} wood and {stone} stone. Add {power} heat.",0,14,
                    spec==0 || V("output")>=6 || V("heat")+power>4 || !CanPayNearby(n.Id,parts,n.Capital)?
                    "Select an unfinished design with enough local stock and heat capacity.":null,()=>{
                        SpendNear(n.Id,R.Wood,wood,n.Capital);SpendNear(n.Id,R.Stone,stone,n.Capital);
                        Add("heat",power);Add("output",spec==2?3:2);
                    });
                Offer("cool","Install cooling","Remove heat immediately.",2,V("heat")>=2?16:0,V("heat")==0?"The bench is cool.":null,()=>Set("heat",0));
                Offer("ship","Ship this generation","Efficient units improve industry. Performance units boost research but slow production.",0,18,
                    V("output")!=6?"Complete six output first.":null,()=>{
                        Set("shipped",spec);Set("models",V("models")|spec);Add("generations");Set("spec",0);Set("output",0);
                    });
                Offer("retire","Scrap the prototype","Discard unfinished batches. No materials are refunded.",0,0,spec==0?"No active design.":null,
                    ()=>{Set("output",0);Set("spec",0);});
                break;
            }
            case 390:
            {
                var maker=Person("developer");
                int terms=V("terms"),required=terms==1?4:6;
                if(board==null)
                {
                    if(terms==0)return;
                    if(maker==null || Day>V("due"))
                    {
                        Set("developer",0);Set("terms",0);Set("title",0);Set("work",0);Add("defaults");
                        Minute(n,"Contract closed","The author left or the contract expired. Paid advances stay with the author.",-2);
                    }
                    else if(maker.Fatigue<75 && V("work")<required)
                    {
                        Set("work",Math.Min(required,V("work")+1+(Creativity(maker.Id)+grade*2)/16));Work(maker,3);
                    }
                    return;
                }
                var author=People().Where(c=>c.Id!=V("previous")).MaxBy(c=>Creativity(c.Id));
                int royalty=terms==1?2:5;
                Status("Independent publishing list",$"{GamingTitle(V("title"))} · {Name("developer")} · progress {V("work")}/{required} · due day {V("due")}\nProposals {V("offers")} · published {V("releases")} · failures {V("defaults")}\nCommission a different resident each time. An advance and a release payment go directly to the maker.",
                    "Publish under both agreements",V("formats")==3,maker?.Fatigue>=75?"Grant leave before the deadline.":null);
                Offer("call","Advertise an open call","Recruit independent projects for two contracts. This pays for publicity only.",3,10,
                    terms!=0 || V("offers")>0?"Complete current offers first.":null,()=>Set("offers",2));
                foreach(bool shared in new[]{false,true})
                {
                    int advance=shared?4:6;
                    Offer(shared?"share":"buy",shared?"Agree shared royalties":"Buy a short licence",
                        $"Pay {author?.PersonalName} {advance} now and {(shared?5:2)} at release. "+(shared?"Six work, more public influence.":"Four work, stronger trade."),
                        advance,shared && V("formats")==1?14:shared?8:11,
                        terms>0 || author==null || V("offers")==0?"No suitable independent proposal.":null,()=>{
                            author!.Wealth+=advance;Set("developer",author.Id);Set("terms",shared?2:1);Cool("offers");
                            Set("due",Day+(shared?8:6)+grade);Set("title",GamingOriginal(n.Id,Day,V("releases")+10));
                        });
                }
                Offer("leave","Allow creative leave","Reduce creator fatigue by 25. The deadline stays fixed.",0,15,
                    maker==null || maker.Fatigue<40?"No tired creator.":null,()=>Work(maker!,-25));
                Offer("publish","Publish the title",$"Pay {royalty} gold to the creator. Record a release in the six-title catalogue.",royalty,18,
                    terms==0 || maker==null || V("work")<required || Day>V("due")?"No completed contract within its deadline.":null,()=>{
                        maker!.Wealth+=royalty;Issue(maker);Set("previous",maker.Id);Set("developer",0);Set("work",0);
                    Set("formats",V("formats")|terms);Set("imprint",terms);Set("terms",0);
                    });
                break;
            }
        }
    }
}

internal static class SeatGamingRules
{
    internal static void Validate(SeatState s)
    {
        SeatCulturalWork.Validate(s);
        int V(string key)=>s.Read(key);
        bool ok=s.Accounts.Values.All(value=>value is >=0 and <=1000000) && (s.Number switch
        {
            382=>V("plan")<=2 && V("work")<=(V("plan")==2?8:5) && V("tested")<=1 && V("bugs")<=3 &&
                V("formats")<=3 && (V("plan")==0)==(V("designer")==0) && (V("plan")==0)==(V("title")==0) &&
                (V("tested")==0?V("bugs")==0:V("plan")>0 && V("work")== (V("plan")==2?8:5)),
            383=>V("count")<=3 && V("aim")<=4 && V("pair")<=4 &&
                Enumerable.Range(0,V("count")).Select(i=>V("pro"+i)).All(id=>id>0 && id!=V("trainee")) &&
                Enumerable.Range(0,V("count")).Select(i=>V("pro"+i)).Distinct().Count()==V("count"),
            384=>V("noise")<=10 && V("repeat")<=2 && V("format")<=1 && (V("first")==0 && V("second")==0 ||
                V("first")!=0 && V("second")!=0 && V("first")!=V("second")),
            385=>V("run")<=2 && V("practice") is 0 or 2 && V("elapsed")<=V("limit") && V("limit")<=6 &&
                (V("run") switch {1=>V("target") is >=4 and <=8,2=>V("target")==3,_=>true}),
            386=>V("round")<=2 && V("lower")<=1 && V("upper")<=3 && V("bonus2")<=30 && V("bonus3")<=30 &&
                (V("round")!=2 || V("upper")>=2) && (V("round")==0 ||
                Enumerable.Range(0,4).Select(i=>V("side"+i)).Where(id=>id>0).Distinct().Count()==4),
            387=>V("problem")<=3 && V("doctrine")<=3 && V("learned")<=7 && V("duration")<=9,
            388=>V("games")<=2 && V("feature")<=1 && V("wear")<=4 && V("crowd")<=4 && (V("games")==0)==(V("venue")==0),
            389=>V("models")<=3 && V("heat")<=4 && V("shipped")<=2 && (V("spec") switch
                {0=>V("output")==0,1=>V("output") is 0 or 2 or 4 or 6,2=>V("output") is 0 or 3 or 6,_=>false}),
            390=>V("offers")<=2 && V("terms")<=2 && V("formats")<=3 && V("work")<=(V("terms")==1?4:6) &&
                (V("terms")==0)==(V("developer")==0) && (V("terms")==0)==(V("title")==0),
            _=>false
        });
        if(!ok)throw new InvalidDataException($"Invalid gaming register {s.Number}.");
    }
}

public sealed partial class NationPolicy
{
    private static void GamingEffects(SeatState s,Action<E,float> change)
    {
        int V(string key)=>s.Read(key);
        switch(s.Number)
        {
            case 382:change(E.Research,.02f*Math.Min(5,V("releases")));if((V("formats")&2)!=0)change(E.Trade,.05f);break;
            case 383:change(E.Training,.04f*V("count"));break;
            case 384:change(E.Influence,.002f*Math.Min(60,V("peak")));break;
            case 385:change(E.Industry,.02f*Math.Min(5,V("finishes")));break;
            case 386:change(E.Happiness,Math.Min(5,V("seasons")));break;
            case 387:
                if(V("duration")==0)break;
                change(V("doctrine") switch{1=>E.Harvest,2=>E.March,_=>E.Fortification},.15f);
                change(V("doctrine") switch{1=>E.March,2=>E.Fortification,_=>E.Harvest},-.07f);
                break;
            case 388:
                change(E.Trade,.01f*Math.Min(10,V("skill")));change(E.Happiness,Math.Min(5,V("social")/2));break;
            case 389:
                if(V("shipped")==1)change(E.Industry,.09f);
                if(V("shipped")==2){change(E.Research,.15f);change(E.Industry,-.05f);}
                break;
            case 390:
                if((V("formats")&1)!=0)change(E.Trade,.08f);
                if((V("formats")&2)!=0)change(E.Influence,.1f);
                break;
        }
    }
}
