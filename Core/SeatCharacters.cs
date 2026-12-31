using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
using K=Sovereign.Core.LeadershipSkill;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    // The atlas uses ordinary civilian movement. Never reveal hidden
    // resources, commandeer a delivery or silently discard a work queue.
    public string? SurveyTravelProblem(int nation)
    {
        var n=State.Nations[nation];
        if(n.Computer || n.AbsorbedBy!=null || n.Seat.Number!=672 || n.Seat.Read("due")<=Day ||
            n.Seat.Read("lens")<=0 || n.Leader is not {} head || n.Seat.Read("owner")!=head.Citizen ||
            !State.Citizens.TryGetValue(head.Citizen,out var person) || person.Health<25 || !CanOrder(person,nation))
            return "Start a field survey with an available civilian leader.";
        if(WorkerBlock(person,nation) is {} block)return block;
        if(person.WorkOrder!=WorkerOrder.Automatic || person.PausedWorkQueue || person.PendingTasks is {Count:>0})
            return "Return the leader to automatic work before sending another expedition.";
        return null;
    }

    public string? TravelForSurvey(int nation)
    {
        if(SurveyTravelProblem(nation) is {} issue)return issue;
        var n=State.Nations[nation];
        var person=State.Citizens[n.Leader!.Citizen];
        int charted=n.Seat.Read("charted"),lens=n.Seat.Read("lens");
        foreach(var deposit in Terrain.Deposits.Where(d=>(charted & (1<<(int)d.Kind))==0 &&
            VisibilityAt(nation,d.Position)!=Sight.Unexplored).OrderBy(d=>d.Position.DistanceTo(person.Position)))
        {
            var site=deposit.Position;
            if(site.DistanceTo(n.Capital)<14 || site.DistanceTo(n.Capital)>100)continue;
            var goal=WorkDestination(person,nation,site,null);
            if(goal.DistanceTo(n.Capital)<14 || goal.DistanceTo(site)>deposit.Radius+lens ||
                VisibilityAt(nation,goal)==Sight.Unexplored)continue;
            if(OrderWorkers(nation,[person.Id],site)==1)return null;
        }
        return "No reachable, known landscape within 100 m of the capital. Scout further or give a manual order.";
    }

    private void CharactersBoard(Nation n,SeatBoard b)=>new Stewardship(this,n,b).PersonalStory();
    private void CharactersDay(Nation n)=>new Stewardship(this,n,null).PersonalStory();

    private sealed partial class Stewardship
    {
        Citizen? Protagonist=>n.Leader is {} head&&sim.State.Citizens.TryGetValue(head.Citizen,out var person)&&CanServe(person,n.Id)&&
            person.Health>=25&&n.AbsorbedBy==null?person:null;
        int Episodes=>R("personal");
        void Memoir(string title,string detail,string goal,bool met)
        {
            var term=n.Ministry.Current;
            string lead=term==null?n.Leader!.Name:$"{term.Title} {term.Name} · {term.Personality} · {term.Occupation}";
            string time=sim.HasAges?"Age "+sim.CurrentAge(n.Id):"Timeless";
            b!.Describe(title,$"{lead} · {time} · pressure {R("stress")}/12 · due {(Booked?R("due").ToString():"none")}\n{detail}\nLife goal · {goal} · {Episodes} achievements this term. A successor keeps civic works and starts a new personal record.");
            b.Badge(goal,met);
            if(Crisis)b.Warn("Review the setback before beginning another project. Six pressure reduces influence by 8%.");
            Choice("review","Review the setback","Close the current undertaking and clear six pressure. Committed resources remain spent.",s.Number==676?0:2,Crisis?22:0,
                ()=>{Set("due",0);Risk(-6);},!Booked&&!Crisis?"Nothing to review.":null);
        }
        void BeginLife(string id,string title,string note,Action? setup=null)
        {
            Choice(id,title,note,3,15,()=>{Set("founded",1);Set("owner",n.Leader!.Citizen);setup?.Invoke();},
                R("founded")>0?"Already established.":null);
        }
        bool Chapter=>R("founded")==1&&!Booked&&!Crisis;
        void Milestone(string key,K skill,string detail)
        {
            Add("personal");
            if(n.Ministry.Current is {} term)term.Skills[(int)skill]=Math.Min(100,term.Skills[(int)skill]+2);
            Outcome(true,n.Leader!.Name,detail+" +2 "+skill+".","",key);
        }
        void Setback(string reason)=>Outcome(false,n.Leader!.Name,"",reason,"personal");
        public void PersonalStory()
        {
            var actor=Protagonist;
            if(actor==null)
            {
                if(b!=null)b.Describe("Personal duties suspended","The serving leader must be free with at least 25 health. A vacancy, national defeat or loss of capacity ends unfinished personal projects. The national record remains.");
                else if(Booked){Set("due",0);Risk(3);Report("Personal duties suspended","The leader could not finish the project.");}
                return;
            }
            if(R("owner")!=0&&R("owner")!=actor.Id)
            {
                if(b!=null){b.Describe("New leadership","The incoming leader opens a new personal record at the next review.");return;}
                Report("Personal legacy",$"The previous leader completed {Episodes} milestones. {actor.PersonalName} inherits the national institutions.");
                Set("owner",actor.Id);Set("due",0);Set("personal",0);Set("commentary",0);Set("variety",0);Set("streak",0);
                switch(s.Number)
                {
                    case 670:Set("care",0);Set("duty",0);Set("issue",0);break;
                    case 671:Set("rivalry",0);break;
                    case 672:Set("charted",0);break;
                    case 676:Set("tokens",5);Set("rest",Day+2);break;
                    case 681:Set("grade",0);Set("practice",0);Set("strain",0);break;
                }
            }
            switch(s.Number)
            {
                case 669:Speedrun();break;case 670:Ethics();break;case 671:LifeStudy();break;case 672:Atlas(actor);break;
                case 673:TradeHouse(actor);break;case 674:WarMemoir();break;case 675:Mediation();break;case 676:RiskTable();break;
                case 677:Collection();break;case 678:Standards();break;case 679:Comedy();break;case 680:CityPlan();break;case 681:PersonalClimb(actor);break;
            }
            if(b!=null)ChapterReview(actor);
        }
        void Speedrun()
        {
            int goal=R("goal"),window=Math.Max(3,7+era-Math.Min(Episodes,8));
            if(b==null)
            {
                if(!Booked)return;
                bool match=goal switch{1=>Meals,2=>Production>=1,_=>n.Treasury>=R("base")+3};
                if(match)Add("pace");else Set("pace",0);
                if(R("pace")>=3)
                {
                    int elapsed=Day-R("start");
                    if(R("best")==0||elapsed<R("best"))Set("best",elapsed);
                    Set("previous",goal);Milestone("records",K.Organisation,"Completed a timed national objective in "+elapsed+" days.");
                }
                else if(Due)Setback("Missed the three-day streak.");
                return;
            }
            Memoir("National time trials",$"Next limit {window} days · current target {goal} · streak {R("pace")}/3 · best {R("best")} days\nEach record shortens the next deadline by one day to a three-day minimum. Change discipline after every success.",
                "Finish four timed objectives",Episodes>=4);
            BeginLife("clock","Set up the record book","Publish the first national time trial.");
            foreach(int i in new[]{1,2,3})
                Choice("run"+i,i==1?"1 · Full tables":i==2?"2 · Food output":"3 · Treasury growth",
                    (i==1?"Cover 95% of meals":i==2?"Produce one food daily":"Remain three gold above the opening balance")+$" for three days in a row within {window} days.",0,
                    i==1&&Meals||i==2&&Production>=1?13:6,()=>{Set("goal",i);Set("base",(int)Math.Clamp(Math.Ceiling(n.Treasury),0,999997));Set("pace",0);Set("start",Day);Set("due",Day+window);},
                    !Chapter||R("previous")==i||i==3&&n.Treasury>999997?"Open the book and alternate completed disciplines.":null);
        }
        void Ethics()
        {
            int issue=R("issue");
            if(b==null)
            {
                if(Due)Setback("A public dilemma went unanswered.");
                return;
            }
            string[] issues=["No question","Food reserve","Building priorities","Public spending"];
            string ethical=R("care")==R("duty")?"Balance":R("care")>R("duty")?"Mutual care":"Civic duty";
            Memoir("Journal of public ethics",$"{ethical} · care {R("care")} · duty {R("duty")} · {issues[issue]}\nResolve successive questions. Priorities shape public sympathy and national influence. A vote for care favours Labour, a vote for duty favours Commerce.",
                "Resolve five public dilemmas",Episodes>=5);
            BeginLife("journal","Open the journal","Begin a public record of political choices.");
            Choice("question","Seek a new dilemma","Rotate through food, construction and treasury questions.",0,10,
                ()=>{Set("issue",issue%3+1);Set("due",Day+4+era);},!Chapter?"Requires an open journal and no pending question.":null);
            string[] care=["","Share two surplus food with residents","Spend three timber on shelter repairs","Pay four gold for local relief"];
            string[] duty=["","Keep the reserve and lose two public trust","Spend three stone on a public works plan","Retain the funds and lose three popularity"];
            void Resolve(bool people)
            {
                if(people)
                {
                    if(issue==1)Pay(Resource.Food,2);if(issue==2)Pay(Resource.Wood,3);
                    foreach(var person in Willing().Take(4))Thank(person,3);
                }
                else if(issue==1)s.Trust=Math.Max(0,s.Trust-2);
                else if(issue==2)Pay(Resource.Stone,3);
                else if(n.Ministry.Current is {} current)current.Standing=Math.Max(0,current.Standing-3);
                Add(people?"care":"duty");MandateRelation(s,0,people?3:-2);MandateRelation(s,1,people?-2:3);
                Milestone("decisions",people?K.Compassion:K.Integrity,people?care[issue]:duty[issue]);
            }
            Choice("care","Choose mutual care",care[issue]+". Labour +3, Commerce −2.",issue==3?4:0,s.Relations[0]<=s.Relations[1]?14:10,()=>Resolve(true),
                !Booked||issue==1&&!Surplus(2)||issue==2&&!Has(Resource.Wood,3)?"Requires an open question and surplus materials.":null);
            Choice("duty","Choose civic duty",duty[issue]+". Commerce +3, Labour −2.",0,12,()=>Resolve(false),
                !Booked||issue==2&&!Has(Resource.Stone,3)?"Needs a question and the stated supplies.":null);
        }
        void LifeStudy()
        {
            int discipline=R("field");
            if(b==null)
            {
                if(!Booked)return;
                if(Worker("assistant")!=null&&Meals)
                    Add("notes",1+era+(discipline==1&&Production>0||discipline==2&&n.Production[(int)Resource.Wood]>0||discipline==3&&n.Ministry.Approval>=55?3:0));
                if(Due)Setback("The research period ended before publication.");
                return;
            }
            var aide=Willing().FirstOrDefault(c=>c.Id!=n.Leader?.Citizen);
            Memoir("Lifelong research programme",$"Notes {R("notes")}/10 · competing claims {R("rivalry")}/6 · assistant {Worker("assistant")?.PersonalName??"none"}\nFed researchers earn {1+era} notes daily, plus three under favourable conditions. Repeating a field adds four rivalry instead of two.",
                "Publish in three different fields",R("variety")==7);
            BeginLife("lab","Charter a laboratory","Begin the personal research programme.");
            foreach(int i in new[]{1,2,3})
                Choice("study"+i,i==1?"Agronomy":i==2?"Materials":"Public opinion",i==1?"Food output adds notes.":i==2?"Wood production adds notes.":"Approval of at least 55 adds notes.",1,
                    (R("variety")&1<<(i-1))==0?12:7,()=>{Set("field",i);Set("assistant",aide!.Id);Set("notes",0);Set("due",Day+12);},
                    !Chapter||aide==null||R("rivalry")>=6?"Needs a willing assistant, a laboratory and fewer than six competing claims.":null);
            Choice("publish","Publish the study","Give the research assistant a public acknowledgement.",1,16,()=>{
                Thank(Worker("assistant"));Move("rivalry",R("last")==discipline?4:2,6);Set("last",discipline);
                Set("variety",R("variety")|1<<(discipline-1));Milestone("papers",K.Intelligence,"Published a research paper.");
            },!Booked||Worker("assistant")==null||R("notes")<10?"Complete ten notes with an assistant.":null);
            Choice("share","Share laboratory time","Clear competing claims between studies.",2,R("rivalry")>=6?16:0,()=>Set("rivalry",0),
                Booked||R("rivalry")==0?"Finish the current study first.":null);
        }
        void Atlas(Citizen actor)
        {
            if(b==null)
            {
                if(!Booked)return;
                if(actor.Position.DistanceTo(n.Capital)>=14&&Meals)
                {
                    foreach(var kind in Enum.GetValues<DepositKind>())
                    {
                        int flag=1<<(int)kind;
                        if((R("charted")&flag)!=0||!sim.Terrain.NearDeposit(actor.Position,kind,R("lens")))continue;
                        Set("charted",R("charted")|flag);Set("lens",0);
                        sim.Record(HistoricalEventKind.Voyage,n.Id,actor.Id,actor.PersonalName,actor.Position,"Surveyed "+kind);
                        Milestone("discoveries",K.Foresight,"Mapped a "+kind+" landscape.");return;
                    }
                }
                if(Due)Setback("No new landscape reached before the survey ended.");
                return;
            }
            var known=Enum.GetValues<DepositKind>().Where(kind=>(R("charted")&1<<(int)kind)!=0);
            Memoir("Field atlas",$"Surveyed {string.Join(", ",known)} · range {R("lens")} m · distance from capital {actor.Position.DistanceTo(n.Capital):0} m\nVisit forest, forage, iron or stone deposits personally while well provisioned. Surveys take place at dawn at least 14 m from home. The leader keeps all existing orders.",
                "Map three different landscapes",Episodes>=3);
            BeginLife("atlas","Bind the atlas","Record the explorer’s own geographic discoveries.");
            Choice("survey","Begin a field survey",$"Use two surplus food. Reach a new landscape within {7+era} days.",0,actor.Position.DistanceTo(n.Capital)>=14?12:3,
                ()=>{Pay(Resource.Food,2);Set("lens",3);Set("due",Day+7+era);},!Chapter||!Surplus(2)||R("charted")==15?"Requires supplies and a new landscape.":null);
            Choice("lens","Prepare a field telescope","Commit two timber to increase observation range to nine metres.",0,14,
                ()=>{Pay(Resource.Wood,2);Set("lens",9);},!Booked||R("lens")!=3||!Has(Resource.Wood,2)?"Requires an active short-range survey.":null);
        }
    }
}
