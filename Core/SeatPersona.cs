using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    // Gatherers spend the end of a shift in transit. Remember a real load
    // from this assignment across ticks and saves, once per daily review.
    private static void RecordFieldTrial(SeatState s,int post,int worker,Resource product,int field)
    {
        if(s.Read("days")==0 || s.Read("fieldTrial")!=0)return;
        if(s.Number==686 && s.Read("site")==post && s.Read("product")== (int)product &&
            (product!=Resource.Food || field==post) ||
            s.Number==693 && product==Resource.Food && field==post && s.Read("start")==post && s.Read("grower")==worker)
            s.Set("fieldTrial",1);
    }

    private void PersonaBoard(Nation n,SeatBoard b)=>new PersonaOffice(this,n,b).Open();
    private void PersonaDay(Nation n)=>new PersonaOffice(this,n,null).Open();

    private sealed partial class PersonaOffice(Simulation sim,Nation n,SeatBoard? board)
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
            sim.Minute(n,ok?"Persona goal achieved":"Persona goal interrupted",detail,ok?2:-2);
        }
        void Reset(string title,Action? onReset=null)=>Offer("review",title,"Close the current commitment or resolve the setback. Spent resources remain committed.",0,
            !Busy && V("risk")==0?"No current commitment.":null,V("risk")>0?98:0,()=>
        {Set("days",0);Set("risk",0);onReset?.Invoke();return "Ready for a fresh attempt.";});
        void Begin(int days){Set("days",days);Set("extra",0);Set("practice",0);Set("leader",n.Leader?.Citizen??0);}
        void Extend(string label)=>Offer("extend",label,"Grant two additional days once per commitment.",1,!Busy || V("extra")>0?"Need an unextended commitment.":null,Last || S.Number==689 && V("days")<=3 && V("stable")==0?84:0,()=>
        {Set("extra",1);Add("days",2);return "Two more days granted.";});
        string Era=>Grade switch{0=>"Local ambitions",1=>"Regional standing",2=>"Public recognition",3=>"National acclaim",_=>"Global legacy"};
        Citizen? Leader=>sim.State.Citizens.GetValueOrDefault(n.Leader?.Citizen??0) is {} c && CanServe(c,Id)?c:null;
        bool Contact(int p)=>sim.HasDiplomacy && (uint)p<sim.State.Nations.Count && Id!=p && sim.ValidParties(Id,p) &&
            sim.KnowsNation(Id,p) && sim.KnowsNation(p,Id) && !sim.MayFight(Id,p);
        int Other=>V("country")-1;
        int Population=>sim.Population(Id);
        int NewSites=>Sites().Count(x=>x.Id>=V("base") && x.Kind is not (B.Road or B.Wall or B.Gate));
        void Reward(){Set("benefit",4+Grade);if(Leader is {} c)c.Happiness=Math.Min(100,c.Happiness+3);}
        public void Open()
        {
            if(Review && V("charter")==0)return;
            int days=V("days");
            if(Review && V("benefit")>0)Add("benefit",-1);
            if(Review && V("support")>0)Add("support",-1);
            if(Review && Busy && (V("leader")!=n.Leader?.Citizen || Leader==null))
            {Finish(false,"interrupted","The personal undertaking ended on a change of office.");return;}
            if(S.Number is 683 or 684 or 691 && V("practice")>0 && Busy)
            {
                if(Review){Rehearsal();if(Busy)Add("days",-1);return;}
                string standard=S.Number switch{683=>"House every adult with 95% meal coverage.",684=>$"Beat {V("practiceBase")} daily food production.",_=>"Maintain 50 trust and 55 facilitator happiness."};
                Show("Local practice",$"Facilitator {Member("facilitator")?.PersonalName??"vacant"} · Successful sessions {V("sessions")}/2. {standard} No foreign achievement credit.",
                    S.Number switch{683=>"Reach eight momentum",684=>"Win three consecutive contests",_=>"Convene four partners"},
                    S.Number switch{683=>V("momentum")>=8,684=>V("streak")>=3,_=>V("last")>=4},"");
                Extend("Give the group more time");Reset("End local practice");
                Offer("room","Fund a larger meeting room","Allow one more group to attend a session from up to 36 m away.",1,V("room")>0?"Already funded.":null,0,()=>
                {Set("room",1);return "Meeting capacity expanded.";});
                return;
            }
            switch(S.Number)
            {
                case 682:Games();break;
                case 683:Underdog();break;
                case 684:Rival();break;
                case 685:Teacher();break;
                case 686:Inventor();break;
                case 687:Historian();break;
                case 688:Vision();break;
                case 689:Survivor();break;
                case 690:Judge();break;
                case 691:Diplomacy();break;
                case 692:Giving();break;
                case 693:Gardener();break;
                case 694:Reform();break;
                case 695:Nobody();break;
            }
            if(!Review)ShareLegacy();
            if(Review && days>0 && Busy)Add("days",-1);
        }

        // Keep these governments useful while isolated. A rehearsal never
        // counts as beating an opponent, meeting a ruler or signing a treaty.
        void Rehearsal()
        {
            var guide=Member("facilitator");
            if(guide==null || Site()==null){Finish(false,"rehearsals","The local meeting lost its venue or facilitator.");return;}
            bool met=S.Number switch
            {
                683=>n.MealCoverage>=.95f && S.Census.Unhoused==0,
                684=>n.Production[(int)R.Food]>V("practiceBase"),
                _=>S.Trust>=50 && guide.Happiness>=55
            };
            if(met && guide.Position.DistanceTo(Site()!.Position)<=(V("room")>0?36:22))Add("sessions");
            if(V("sessions")>=2)
            {
                guide.Happiness=Math.Min(100,guide.Happiness+3);Set("practice",0);Set("support",4+Grade);
                Finish(true,"rehearsals","Local preparation completed. International records remain unchanged.");
            }
            else if(Last)Finish(false,"rehearsals","The local group failed to hold two qualifying sessions.");
        }
        void Practice(string purpose,string need,bool isolated)
        {
            var hall=Sites().FirstOrDefault(b=>b.Kind is B.TownHall or B.MeetingHouse);
            var voice=Pool().FirstOrDefault(c=>c.Id!=n.Leader?.Citizen);
            Offer("practice",purpose,need+" Meet twice in four days for local benefits only. No foreign credit.",1,
                !Free || V("support")>0 || hall==null || voice==null?"Need a local facilitator, hall and expired preparation benefits.":null,isolated?64:0,()=>
            {
                Begin(4);Set("practice",1);Set("sessions",0);Set("room",0);Set("facilitator",voice!.Id);Set("site",hall!.Id);
                Set("practiceBase",Math.Clamp((int)Math.Ceiling(n.Production[(int)R.Food]),0,999999));
                return "Local sessions opened.";
            });
        }

        void Games()
        {
            int discipline=V("event"),goal=V("goal"),round=V("disciplines");
            if(Review)
            {
                if(!Busy)return;
                int tally=discipline switch{1=>(int)n.Production[(int)R.Food],2=>NewSites,_=>n.Research.Completed.Count-V("base")};
                Set("tally",Math.Max(0,tally));
                if(tally>=goal)
                {
                    Set("mask",V("mask")|(1<<(discipline-1)));Set("last",discipline);Reward();
                    Finish(true,"disciplines",$"{n.Leader?.Name} beat the target of {goal} with {tally}.");
                }
                else if(Last)Finish(false,"disciplines","The target was missed before the final round.");
                return;
            }
            Show("The three-discipline circuit",$"Rounds won {round} · Event {discipline} · Latest {V("tally")}/{goal} · Medals {System.Numerics.BitOperations.PopCount((uint)V("mask"))}/3\n"+
                "Compete against evolving national targets. Alternate disciplines after winning. Each set of three victories raises the difficulty.",
                "Earn all three discipline medals",V("mask")==7,"A round was lost. Enter a different discipline after the review.");
            Charter("contest","Launch a competition calendar","Track actual harvests, civic openings and scientific milestones.",3);
            string[] names=["Food in one day","Additional operating sites","New discoveries"];
            for(int i=1;i<=3;i++)
            {
                int d=i,target=Math.Min(5,round/3)+(d==1?8:1);
                bool medal=(V("mask") & (1<<(d-1)))!=0;
                int priority=V("personalState")==1 ? medal?0:73 : d==3 && n.Research.Queue.Count==0?0:73;
                Offer("event-"+d,names[d-1]+(medal?" · medal earned":""),$"Reach {target} within {8+Grade} days.",0,
                    !Free || d==V("last")?"Need an available new discipline.":null,priority,()=>
                {Set("event",d);Set("goal",target);Set("base",d==2?sim.State.NextId:n.Research.Completed.Count);Set("tally",0);Begin(8+Grade);return "Competition entered.";});
            }
            Extend("Buy extra training time");Reset("Review the lost round");
        }

        // Only visible residents contribute to a foreign population benchmark.
        int Observed(int other)=>!sim.HasReconnaissance?sim.Population(other):sim.ReviewRoster(other)
            .Count(c=>c.Nation==other && c.Health>0 && c.Embarked==0 && sim.CanSeeCitizen(Id,c));
        void Underdog()
        {
            if(Review)
            {
                if(V("housing")>0)Add("housing",-1);
                if(!Busy)return;
                if(!Contact(Other)){Finish(false,"upsets","The rival delegation lost contact.");return;}
                if(Population>=V("target") && n.MealCoverage>=.95f)
                {
                    Add("momentum",Math.Min(5,V("target")-V("base")));Set("momentum",Math.Min(12,V("momentum")));Reward();
                    Finish(true,"upsets","The nation matched its stronger neighbour without sacrificing meal coverage.");
                }
                else if(Last){Set("momentum",Math.Max(0,V("momentum")-2));Finish(false,"upsets","The population challenge ended short of its goal.");}
                return;
            }
            Show("The small nation challenge",$"Population {Population} · Benchmark {V("target")} · Momentum {V("momentum")}/12 · Upsets {V("upsets")}\n"+
                "Match the observed population of a stronger nation while feeding at least 95% of residents. Greater gaps award more momentum. Misses cost two.",
                "Reach eight momentum",V("momentum")>=8,"Momentum slipped. Choose a closer competitor and prepare housing.");
            Charter("challenge","Open an underdog fund","Record stronger neighbours through public contact and observed residents.",3);
            int count=Population;
            foreach(var other in sim.State.Nations.Where(x=>Contact(x.Id)).Take(6))
            {
                int target=Observed(other.Id);
                Offer("challenge-"+other.Id,other.Name+" · "+target+" observed",$"Match this benchmark within {12+Grade} days.",0,
                    !Free || target<=count?"Need a larger observed population and an open challenge.":null,target-count<=4?71:0,()=>
                {Set("country",other.Id+1);Set("target",target);Set("base",count);Begin(12+Grade);return "The benchmark was fixed.";});
            }
            Offer("rally","Spend momentum on housing","Spend two momentum for six days of faster house construction.",0,
                V("momentum")<2 || V("housing")>0?"Need two momentum outside a housing campaign.":null,V("personalState")==1?0:64,()=>
            {Add("momentum",-2);Set("housing",6);return "Housing campaign opened.";});
            Practice("Local housing drill","House all adults with 95% meals to speed housing work.",!sim.HasDiplomacy || sim.State.Nations.Count==1);
            Reset("Review the population challenge");
        }

        void Rival()
        {
            Citizen? Counterpart(int other)=>Contact(other) && sim.State.Nations[other].Leader is {} ruler &&
                sim.Competitor(sim.State.Nations[other],ruler.Citizen) is {} c && sim.CanSeeCitizen(Id,c)?c:null;
            var rival=Counterpart(Other);
            if(Review)
            {
                if(V("rival")==0)return;
                if(!Contact(Other) || sim.State.Nations[Other].Leader?.Citizen!=V("rival") || n.Leader?.Citizen!=V("patron"))
                {Set("rival",0);Set("streak",0);Set("days",0);sim.Minute(n,"Rivalry ended","A reign ended or diplomatic contact broke off.",0);return;}
                if(!Busy)return;
                if(!Last)return;
                if(rival==null){Finish(false,"duels","The competing leader was out of sight at judging.");return;}
                int delta=Population-V("base"),theirs=Math.Max(0,Observed(Other)-V("foreign"));
                bool won=delta>0 && delta>theirs;
                if(won){Add("streak");Reward();sim.ChangeRelation(Other,Id,1,-1,"Respect after a peaceful rivalry");}
                else Set("streak",0);
                Finish(won,"duels",$"Growth contest ended {delta} to {theirs} against {rival.PersonalName}.");
                return;
            }
            string progress=Busy && rival!=null?$"Current gain {Population-V("base")} vs {Math.Max(0,Observed(Other)-V("foreign"))} observed"+(V("sponsor")==1?" · Family grants active":"")+"\n":"";
            Show("The lifelong rival",progress+$"Counterpart {rival?.PersonalName??"out of contact"} · Streak {V("streak")} · Victories {V("duels")}\n"+
                "Choose another visible leader and maintain the rivalry while both remain in office. Beat observed population growth over six days and finish with positive growth.",
                "Win three consecutive contests",V("streak")>=3,"The contest was lost. Review the result without ending the rivalry.");
            Charter("rival","Keep a rivalry register","Record the opposing leader by name and follow the two reigns.",3);
            foreach(var other in sim.State.Nations.Where(x=>Contact(x.Id)).Take(6))
            {
                if(Counterpart(other.Id) is not {} peer)continue;
                Offer("rival-"+peer.Id,$"Challenge {peer.PersonalName}",other.Name+" · Maintain this rivalry until a reign ends.",0,!Free || V("rival")>0?"Already committed or awaiting a review.":null,77,()=>
                {Set("rival",peer.Id);Set("country",other.Id+1);Set("patron",n.Leader!.Citizen);return "The rivalry began.";});
            }
            string? start=!Free || rival==null || rival.Id!=V("rival")?"Need the designated rival in sight.":null;
            string StartContest(bool support)
            {
                Set("base",Population);Set("foreign",Observed(Other));Set("sponsor",support?1:0);Begin(6);
                return support?"Both starting populations recorded. Family grants are active.":"Both starting populations recorded.";
            }
            Offer("meet","Hold a growth contest","Compare changes in publicly observed population over six days.",0,
                start,73,()=>StartContest(false));
            Offer("sponsor","Fund a family growth contest","Six days of family grants. Growth +25%, trade −8%. The normal housing, food and growth rules still apply.",9,
                start??(sim.Beds(Id)-Population<4 || n.MealCoverage<.99f || sim.FoodDays(Id,Population)<5?
                    "Need four free beds, 99% meals and five days of food.":null),
                V("personalState")==1?78:0,()=>StartContest(true));
            Practice("Compete with a local volunteer","Beat current daily food output to improve harvests.",V("rival")==0);
            Reset("Acknowledge the result");
        }

        void Teacher()
        {
            var student=Member("student");
            bool Office(int person)=>n.Ministry.Cabinet.Values.Any(m=>m.Citizen==person) || n.Leader?.Citizen==person ||
                sim.HealthTowns(n).Any(t=>t.Governor?.Citizen==person);
            if(Review)
            {
                for(int i=0;i<4;i++)
                    if(V("pupil"+i)>0 && V("rose"+i)==0 && Office(V("pupil"+i)))
                    {Set("rose"+i,1);Add("prominent");sim.Minute(n,"A pupil takes office","An alumnus entered public service.",3);}
                if(!Busy)return;
                if(student==null || Site()==null){Finish(false,"alumni","The lesson lost its pupil or venue.");return;}
                if(student.Position.DistanceTo(Leader!.Position)<=25+Grade*8)Add("lessons");
                if(!Last)return;
                bool ok=V("lessons")>=3;
                if(ok)
                {
                    int slot=V("alumni")%4;Set("pupil"+slot,student.Id);Set("rose"+slot,0);
                    if(sim.HasAges)
                    {
                        var career=student.CareerStudy??=new(){Field=ResearchField.Administration};
                        career.Work=Math.Min(1000000,career.Work+10+Grade);career.TrainedDay=sim.Day;
                    }
                    student.Happiness=Math.Min(100,student.Happiness+6);Reward();
                }
                Finish(ok,"alumni",$"{student.PersonalName} completed {V("lessons")} personal lessons.");
                return;
            }
            var school=Sites().FirstOrDefault(x=>x.Kind is B.TownHall or B.School or B.University);
            Show("A teacher in office",$"Pupil {student?.PersonalName??"vacant"} · Lessons {V("lessons")}/3 · Alumni {V("alumni")} · Entered office {V("prominent")}\n"+
                "Teach a local civilian personally for three of five days. Track the last four graduates through genuine cabinet, local or national appointments.",
                "See two graduates enter office",V("prominent")>=2,"The course was interrupted. Bring student and teacher closer before trying again.");
            Charter("lessons","Open personal tuition","Begin individual instruction in civic administration.",3);
            foreach(var c in Pool().Where(c=>c.Id!=n.Leader?.Citizen && !Office(c.Id) && Enumerable.Range(0,4).All(i=>V("pupil"+i)!=c.Id)).Take(5))
                Offer("teach-"+c.Id,"Teach "+c.PersonalName,$"Stay within {25+Grade*8} m of the leader for three lessons.",1,!Free || school==null?"Need an open hall and available teacher.":null,76,()=>
                {Set("student",c.Id);Set("site",school!.Id);Set("lessons",0);Begin(5);return "Personal tuition began.";});
            Extend("Schedule extra lessons");Reset("Review attendance");
        }

        void Inventor()
        {
            int model=V("model");
            if(Review)
            {
                if(!Busy)return;
                var site=Site();
                if(site==null){Finish(false,"patents","The testing site closed.");return;}
                if(V("fieldTrial")>0 || n.Production[V("product")]>0 && sim.OnDuty(site))Add("tests");
                Set("fieldTrial",0);
                if(V("tests")>=3)
                {
                    Set("portfolio",V("portfolio")|(1<<(model-1)));Reward();
                    Finish(true,"patents",$"Prototype {model} completed three staffed production trials.");
                }
                else if(Last)Finish(false,"patents","The prototype failed to find a practical use.");
                return;
            }
            Show("A portfolio of inventions",$"Model {model} · Test site #{V("site")} · Productive tests {V("tests")}/3 · Patents {V("patents")} · Portfolio {System.Numerics.BitOperations.PopCount((uint)V("portfolio"))}/3\n"+
                "Use three local timber to commission a prototype. Demonstrate it at a matching staffed workplace during three days of national output. Applications improve that trade.",
                "Register all three designs",V("portfolio")==7,"The model failed. Review staffing and production before building another.");
            Charter("workshop","Establish an inventor workshop","Test original designs for farms, timber camps and quarries.",4);
            foreach(var site in Sites().Where(x=>x.Kind is B.Farm or B.LumberCamp or B.Quarry)
                .OrderByDescending(x=>sim.Workers(x.Id)>0).ThenByDescending(sim.OnDuty)
                .GroupBy(x=>x.Kind).SelectMany(g=>g.Select((site,index)=>(site,index)))
                .OrderBy(x=>x.index).Take(7).Select(x=>x.site))
            {
                int type=site.Kind==B.Farm?1:site.Kind==B.LumberCamp?2:3;
                string title=type switch{1=>"Split-row marker",2=>"Timber arc gauge",_=>"Stone cradle"};
                Offer("prototype-"+site.Id,title+" · #"+site.Id,"Spend three timber. Complete trials within seven days.",0,
                    !Free || (V("portfolio")&(1<<(type-1)))!=0 || !sim.WorksLocal(site,R.Wood,3)?"Need an unregistered model and local timber.":null,73,()=>
                {
                    sim.SpendNear(Id,R.Wood,3,sim.BuildingEntrance(site));Set("model",type);Set("product",type-1);Set("site",site.Id);Set("tests",0);Set("fieldTrial",0);Begin(7);return title+" commissioned.";
                });
            }
            Extend("Grant extra trials");Reset("Review the test failure");
        }

    }
}
