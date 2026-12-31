using E=Sovereign.Core.NationEffect;
using H=Sovereign.Core.HistoricalEventKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void ExperimentBoard(Nation n,SeatBoard b)
    {
        new Stewardship(this,n,b).Experiment();
        new CivicObligation(this,n,b).Experiment();
    }
    private void ExperimentDay(Nation n)
    {
        new Stewardship(this,n,null).Experiment();
        if(n.Seat.Read("pledgeDays")>0)new CivicObligation(this,n,null).Experiment();
    }
    private sealed partial class Stewardship
    {
        public void Experiment()
        {
            void Fade(string key){if(R(key)>0)Add(key,-1);}
            void Head(string name,string detail,string medal,bool earned,string? warning=null)
            {
                b!.Describe(name,$"{SeasonNow} · {n.Leader?.Name} · day {Day}\n"+detail);
                b.Badge(medal,earned);
                if(warning!=null)b.Warn(warning);
            }
            int Latest(Func<HistoricalEvent,bool> filter)
            {
                var log=sim.State.History;
                for(int i=log.Count;i>Math.Max(R("marker"),log.Count-512);i--)
                    if(log[i-1].Nation==n.Id && filter(log[i-1]))return i;
                return 0;
            }
            int deadline=R("due"),active=R("active");
            if(b==null)Fade("active");
            switch(s.Number)
            {
                case 737:
                {
                    int age=sim.CurrentAge(n.Id),past=R("past");
                    string from=past>0?AgeBook.Name(past):"founding customs";
                    if(b==null)
                    {
                        if(active==1)Set("technique",0);
                        break;
                    }
                    int revivals=R("revivals");
                    Head("A day behind",$"Preserving {from} · {R("copies")} copies · {active} days left · {revivals} revivals\nEach revival diverts researchers from modern discoveries.",
                        "Old hands",revivals>=3&&R("craft")>0&&R("store")>0);
                    Choice("archive","Copy yesterday’s records","Save two copies from the preceding Age, or founding customs in the first Age.",3,6,
                        ()=>{Set("past",Math.Max(0,age-1));Set("copies",2);},R("copies")>0?"Use the surviving copies first.":null);
                    string? block=active>0?"A revival is active.":R("copies")==0?"Archive a practice first.":null;
                    void Revive(int technique)
                    {
                        Add("copies",-1);Set("active",4);Set("technique",technique);
                        Add("revivals");Add(technique==1?"craft":"store");
                    }
                    Choice("craft","Restore old joinery","Improve construction for four days at the expense of research.",1,R("craft")<=R("store")?7:4,()=>Revive(1),block);
                    Choice("store","Restore traditional granaries","Increase harvests for four days at the expense of research.",1,Meals?5:10,()=>Revive(2),block);
                    break;
                }
                case 738:
                {
                    int stage=R("stages"),plan=R("plan");
                    Resource resource=(plan+stage)%2==1?Resource.Wood:Resource.Stone;
                    int cost=2+(stage%4)+era;
                    if(b==null)
                    {
                        if(Due){Add("delays");Set("due",0);Report("The unfinished hall","The plans expired. Survey another wing.",-2);}
                        break;
                    }
                    Head("The unfinished hall",$"Completed wings {stage} · abandoned plans {R("delays")} · crews active {active} days\n"+
                        (deadline==0?"Survey a wing. Costs and materials change after every delivery.":$"Deliver {cost} {resource} near the capital before day {deadline}."),
                        "No end in sight",stage>=5,deadline>0&&deadline-Day<=2?"Plans expire in two days or less.":null);
                    Choice("ground","Survey the next wing","Set a seven-day building deadline.",5,4,()=>{Set("plan",1);Set("due",Day+7);},deadline>0?"Plans already drawn.":null);
                    Choice("deliver","Supply the builders",$"Use {cost} {resource} for this wing and commission the next. Crews improve civic construction for three days.",0,9,
                        ()=>{Pay(resource,cost);Add("stages");Set("due",Day+7);Set("active",3);},
                        deadline==0||!Has(resource,cost)?"Requires active plans and local materials.":null);
                    Choice("swap","Redraw the blueprints","Switch between wood and stone without extending the deadline.",2,Has(resource,cost)?0:6,
                        ()=>Set("plan",3-plan),deadline==0?"No plans to revise.":null);
                    break;
                }
                case 739:
                {
                    int delays=R("postpone");
                    if(b==null)
                    {
                        if(Due){Report("Unanswered petitions","The deadline passed. The backlog grows.",-2-delays);Add("backlog");Set("due",0);}
                        break;
                    }
                    Head("Tomorrow’s business",$"Resolved {R("settled")} · backlog {R("backlog")} · deferrals {delays} · preparation bonus {active} days\n"+
                        (deadline==0?"Take a two-day petition.":$"Decide before day {deadline}. Waiting earns extra time for public works."),
                        "Just in time",R("lastMinute")>=3,deadline==Day+1?"Last day to sign.":null);
                    Choice("docket","Open the docket","Read a new petition or the oldest outstanding case.",2,5,
                        ()=>{Set("due",Day+2);Set("postpone",0);},deadline>0?"One issue at a time.":null);
                    Choice("delay","Leave it until tomorrow","Gain two days of benefits if resolved. Add one day to the deadline and lose one trust.",0,s.Trust>55&&delays<2?8:0,
                        ()=>{Add("postpone");Add("due");Report("Deferral","The petitioner must wait another day.",-1);},deadline==0||delays>=3?"Up to three deferrals per case.":null);
                    Choice("sign","Sign the resolution","Resolve one case and put the planning time to use.",1,7,
                        ()=>{Add("settled");if(delays>0&&deadline==Day+1)Add("lastMinute");Fade("backlog");Set("active",2+2*delays);Set("due",0);},
                        deadline==0?"Nothing awaiting signature.":null);
                    break;
                }
                case 740:
                {
                    string[] ideas=["","The square wheel festival","A bridge for clouds","The backwards clock","The portable moat"];
                    int idea=R("idea"),risk=R("risk");
                    if(b==null)
                    {
                        if(!Due)break;
                        int roll=sim.RandomInt(147*n.Id+R("draw")*71+idea,100);
                        bool success=roll>=(risk==2?48:22);
                        Set("active",success?risk*4:2);Set("result",success?risk:3);Set("due",0);Set("idea",0);Add("findings");
                        if(success)Add("useful");
                        Report(ideas[idea],success?"A surprising success speeds research.":"The demonstration failed. Repairs slow for two days.",success?2:-2);
                        break;
                    }
                    Head("Dubious inventions",$"{ideas[idea]} · findings {R("findings")} · useful {R("useful")} · effects {active} days\n"+
                        (deadline==0?"Choose a trial budget before seeing the outcome.":$"Demonstration scheduled on day {deadline}."),
                        "Surprisingly useful",R("useful")>=3);
                    Choice("idea","Commission a strange idea","Draw a proposal for public testing.",3,5,
                        ()=>{Add("draw");Set("idea",1+sim.RandomInt(n.Id*91+R("draw"),4));},idea>0||active>0?"Finish the previous trial and its effects.":null);
                    string? pending=idea==0||deadline>0?"A fresh proposal is needed.":null;
                    Choice("pilot","Test a model","78% chance of a four-day research gain. Failure slows repairs for two days.",2,7,()=>{Set("risk",1);Set("due",Day+2);},pending);
                    Choice("show","Stage a demonstration","52% chance of an eight-day research gain. Failure slows repairs for two days.",4,s.Trust>=70?8:4,
                        ()=>{Set("risk",2);Set("due",Day+3);},pending);
                    break;
                }
                case 741:
                {
                    var chair=Worker("chair");var clerk=Worker("clerk");
                    if(b==null)
                    {
                        if(deadline==0)break;
                        if(chair==null||clerk==null){Add("lost");Set("due",0);Report("Quorum lost","A member is unavailable. Reconvene the committee.",-2);}
                        else if(Due)
                        {
                            int days=Day-R("opened");
                            Set("active",days+1);Set("due",0);Add("minutes");Thank(chair);Thank(clerk);
                            Report("Minutes approved","The committee agreed a public works schedule.",days);
                        }
                        break;
                    }
                    var pair=Willing().OrderBy(c=>c.Fatigue).ThenBy(c=>c.Id).Take(3).ToArray();
                    Head("Standing committee",$"Reports {R("minutes")} · lost quorums {R("lost")} · works schedule {active} days\n"+
                        (deadline==0?"Select two willing residents for a three-day meeting.":$"{chair?.PersonalName} and {clerk?.PersonalName} report on day {deadline}."),
                        "Motion carried",R("minutes")>=3);
                    Choice("convene","Convene two members","Appoint the two least tired volunteers. Both must remain available.",4,6,
                        ()=>{Set("chair",pair[0].Id);Set("clerk",pair[1].Id);Set("due",Day+3);Set("opened",Day);},
                        deadline>0||pair.Length<2?"Needs two volunteers and no active meeting.":null);
                    var substitute=pair.FirstOrDefault(c=>c!=clerk&&c!=chair);
                    Choice("replace","Rotate the clerk","Appoint "+substitute?.PersonalName+" without moving the deadline.",1,clerk==null?9:0,()=>Set("clerk",substitute!.Id),
                        deadline==0||substitute==null?"No session or substitute.":null);
                    Choice("extend","Call another hearing","Extend the report and its eventual bonus by one day.",1,s.Trust<50?7:0,()=>Add("due"),
                        deadline==0||deadline-R("opened")>=5?"Sessions last at most five days.":null);
                    break;
                }
                case 742:
                {
                    int cats=R("cats"),care=R("care");
                    if(b==null)
                    {
                        if(cats==0)break;
                        if(care>0){Fade("care");if(Day%3==0&&cats<36)Add("cats");}
                        else if(cats>1){Add("cats",-1);Set("active",0);}
                        if(R("cats")<R("court"))Set("court",R("cats"));
                        break;
                    }
                    Head("The whiskered court",$"Cats {cats} · feed remaining {care} days · ceremonial court {R("court")} · ceremonies {R("ceremonies")}\n"+
                        "Fed cats join the court every third day. Unfed cats leave for other homes.",
                        "Nine chairs",R("court")>=9&&R("ceremonies")>=2,cats>0&&care==0?"The court needs provisions.":null);
                    Choice("census","Count the palace cats","Register six cats with four days of provisions.",2,6,()=>{Set("cats",6);Set("care",4);},
                        cats>0?"The census is complete.":null);
                    int units=1+cats/10;
                    Choice("feed","Supply the court",$"Spend {units} surplus food for five days of care.",0,care<3?10:1,()=>{Pay(Resource.Food,units);Add("care",5);},
                        cats==0||care>5||!Surplus(units)?"Requires cats, room for feed and food above citizen reserves.":null);
                    Choice("crown","Award ceremonial seats","Give up to twelve cats a title. Larger courts increase influence for three days.",2,7,
                        ()=>{Set("court",Math.Min(12,cats));Set("active",3);Add("ceremonies");},care==0||active>0?"Requires a fed court and no current ceremony.":null);
                    break;
                }
                case 743:
                {
                    int count=R("count"),first=R("q0");
                    string[] tasks=["","construction","research","public service"];
                    if(b==null)break;
                    int proof=first==0?0:Latest(e=>first switch
                    {
                        1=>e.Kind is H.StructureCompleted or H.StructureImproved,
                        2=>e.Kind is H.Technology,
                        _=>e.Kind is H.CivicPolicy or H.Relief or H.Rescue
                    });
                    Head("The national line",$"Completed {R("delivered")} · waiting {count}/3\n"+(count==0?"Create a line with construction at its head.":
                        string.Join(" → ",Enumerable.Range(0,count).Select(i=>tasks[R("q"+i)]))+". Only the head receives priority and takes credit for new work."),
                        "First come, first served",R("delivered")>=3&&R("skipped")==0);
                    void Enqueue(int job){Set("q"+count,job);if(count==0)Set("marker",sim.State.History.Count);Add("count");}
                    void Pop()
                    {
                        Set("q0",R("q1"));Set("q1",R("q2"));Set("q2",0);
                        Add("count",-1);Set("marker",sim.State.History.Count);
                    }
                    Choice("queue","Open the queue","Authorize a construction drive for the next completed or improved building.",3,7,()=>Enqueue(1),count>0?"Queue already active.":null);
                    for(int j=1;j<=3;j++)
                    {
                        int next=j;
                        Choice("join"+j,"Enqueue "+tasks[j],"Add one undertaking behind the current priority.",1,count==1&&next!=first?4:0,()=>Enqueue(next),
                            count is 0 or 3?"Requires an existing queue with room.":null);
                    }
                    Choice("serve","Call the next number",proof>0?"Enter "+sim.State.History[proof-1].Name+" in the completion book.":"Construction, discovery or civic relief must match the head.",
                            0,10,()=>{Set("proof",proof);Set("task",first);Add("delivered");Pop();},proof==0?"No matching achievement since this priority began.":null);
                    Choice("skip","Withdraw the first request","Lose two trust and move the next item up.",0,0,
                        ()=>{Add("skipped");Pop();Report("Queue withdrawn","A national priority has been cancelled.",-2);},count==0?"No queue.":null);
                    break;
                }
                case 744:
                {
                    var chosen=Worker("chosen");
                    if(b==null)
                    {
                        if(chosen==null){Set("chosen",0);Set("active",0);Set("duty",0);break;}
                        if(active==1){Add("tours");Set("duty",0);Set("rest",2);Thank(chosen);}
                        else if(active>0)chosen.Fatigue=Math.Min(100,chosen.Fatigue+5);
                        else Fade("rest");
                        break;
                    }
                    var nominee=Willing().Where(c=>c.Fatigue<50&&c.Id!=R("chosen")).OrderByDescending(c=>c.Happiness).ThenBy(c=>c.Id).FirstOrDefault();
                    Head("One indispensable citizen",$"{chosen?.PersonalName??"Vacant"} · fatigue {chosen?.Fatigue??0:0} · duty {active} days · rest {R("rest")} days · tours {R("tours")}",
                        "In many places",R("tours")>=4);
                    Choice("appoint","Name a national champion","Appoint "+nominee?.PersonalName+" to represent public interests.",4,chosen==null?8:0,
                        ()=>{Set("chosen",nominee!.Id);Set("rest",0);},nominee==null||active>0?"Needs a fresh volunteer and no active tour.":null);
                    string? block=chosen==null||active>0||R("rest")>0||chosen.Fatigue>=65?"Needs an available champion under 65 fatigue.":null;
                    Choice("work","Direct construction","Three days of faster construction, then two days of rest.",1,7,()=>{Set("duty",1);Set("active",3);},block);
                    Choice("markets","Visit the markets","A two-day trade tour with a shorter workload.",1,n.Treasury<40?10:5,()=>{Set("duty",2);Set("active",2);},block);
                    Choice("rest","Grant leave","Release the champion for a day and relieve fifteen fatigue.",2,chosen?.Fatigue>55?9:0,
                        ()=>{chosen!.Fatigue=Math.Max(0,chosen.Fatigue-15);Set("rest",1);},chosen==null||active>0?"No champion on leave.":null);
                    break;
                }
                case 745:
                {
                    int roll=R("roll"),tokens=R("tokens");
                    if(b==null)
                    {
                        if(Day%4==0&&tokens<3)Add("tokens");
                        break;
                    }
                    Head("The lucky draw",$"Chances {tokens}/3 · throws {R("throws")} · wins {R("wins")} · festival {active} days\n"+
                        (roll==0?"Draw a festival number. A four or better wins. Earn one extra chance every fourth day.":$"Your result is {roll}/6. Reroll or accept."),
                        "Fortune favours patience",R("wins")>=3);
                    void Throw(){Add("throws");Set("roll",1+sim.RandomInt(7+n.Id*181+R("throws")*73,6));}
                    Choice("chance","Try a festival draw","Draw from one to six. Success grants a four-day happiness festival.",2,5,Throw,
                        roll!=0||active>0?"Resolve the current draw or festival.":null);
                    Choice("reroll","Use a second chance","Spend one chance to replace a result below four.",0,8,()=>{Add("tokens",-1);Throw();},
                        tokens<1||roll is <1 or >=4?"Requires a chance and a losing result.":null);
                    Choice("accept","Accept the result",roll>=4?"Begin four days of festivities.":"Close the draw with no reward.",0,6,
                            ()=>{Set("accepted",roll);if(roll>=4){Add("wins");Set("active",4);}Set("roll",0);},roll==0?"Draw a number first.":null);
                    break;
                }
                case 746:
                {
                    int target=R("target");
                    if(b==null)
                    {
                        if(!Due)break;
                        bool won=target==1?R("outlay")>=9&&Meals:n.Treasury>=R("start")+6;
                        if(won){Set("inverted",R("target"));Add("reversals");Set("active",5);}
                        Report("Opposite day",won?"The contrary target has earned a public celebration.":"The inverted policy expired without a reward.",won?3:-2);
                        Set("due",0);Set("target",0);Set("outlay",0);
                        break;
                    }
                    Head("Opposite day",$"Reversals {R("reversals")} · celebrations {active} days\n"+
                        (target==0?"Adopt spending as the national goal.":target==1?$"Spend nine on outreach and keep meals above 95% by day {deadline}. Spent {R("outlay")}. Trade is 8% slower.":
                            $"Reach {R("start")+6} treasury by day {deadline}. Trade is 8% faster. Construction is 8% slower."),
                        "Contrary by design",R("reversals")>=3);
                    Choice("invert","Turn thrift on its head","For five days, trade slows and public expenditure becomes the goal.",3,5,
                        ()=>{Set("target",1);Set("due",Day+5);},deadline!=0||active>0?"Finish the previous policy cycle.":null);
                    Choice("outreach","Spend on outreach","Spend three gold toward the nine required. Households welcome the visit.",3,Meals?7:1,
                        ()=>{Add("outlay",3);Thank(Willing().OrderBy(c=>c.Happiness).FirstOrDefault());},
                        target!=1||R("outlay")>=9?"No outstanding outreach.":null);
                    Choice("reverse","Reverse the goal","Instead accumulate six more gold. End outreach and divert construction effort into trade.",0,n.Treasury<35?9:0,
                        ()=>{Set("target",2);Set("start",(int)Math.Min(n.Treasury,999994));},
                        target!=1||R("outlay")>0||n.Treasury>=999994?"Choose before spending, below the register limit.":null);
                    break;
                }
                case 747:
                {
                    var dawn=Worker("dawn");var dusk=Worker("dusk");
                    if(b==null)
                    {
                        if(deadline==0)break;
                        var on=R("shift")==1?dawn:dusk;var off=on==dawn?dusk:dawn;
                        if(on==null||off==null||on.Fatigue>=65)
                        {
                            Set("due",0);Set("active",0);Report("Closed overnight","No rested replacement. A new roster is needed.",-1);break;
                        }
                        on.Fatigue=Math.Min(100,on.Fatigue+8);off.Fatigue=Math.Max(0,off.Fatigue-8);
                        Set("shift",3-R("shift"));Add("rotations");Set("active",2);
                        if(Due)Set("due",0);
                        break;
                    }
                    var team=Willing().Where(c=>c.Fatigue<45).OrderBy(c=>c.Fatigue).ThenBy(c=>c.Id).Take(3).ToArray();
                    var relief=team.FirstOrDefault(c=>c!=dawn&&c!=dusk);
                    Head("Around the clock",$"Day {dawn?.PersonalName??"vacant"} · night {dusk?.PersonalName??"vacant"} · rotations {R("rotations")}\n"+
                        (deadline>0?$"Next duty {(R("shift")==1?"day":"night")} · last shift on day {deadline}. The rota stops at 65 fatigue.":"Pair two rested volunteers to keep services running."),
                        "Never dark",R("rotations")>=12);
                    Choice("roster","Post the shift roster","Alternate two volunteers for six days. Each active shift adds eight fatigue while the other rests.",4,7,
                        ()=>{Set("dawn",team[0].Id);Set("dusk",team[1].Id);Set("shift",1);Set("due",Day+6);},
                        deadline>0||team.Length<2?"Requires two available residents under 45 fatigue.":null);
                    Choice("relief","Bring in a relief worker","Replace the next volunteer with "+relief?.PersonalName+".",1,Math.Max(dawn?.Fatigue??0,dusk?.Fatigue??0)>55?9:0,
                        ()=>Set(R("shift")==1?"dawn":"dusk",relief!.Id),deadline==0||relief==null?"No active roster or replacement.":null);
                    Choice("pause","Close the night desk","End the rota early and cancel the production bonus.",0,0,()=>{Set("due",0);Set("active",0);},deadline==0?"No active roster.":null);
                    break;
                }
                case 748:
                {
                    int size=R("tables"),food=R("kitchen"),units=size*2;
                    if(b==null)
                    {
                        if(size==0)break;
                        if(!Meals||food<units)
                        {
                            if(food<units)Add("short");
                            Set("active",0);if(R("short")>=3){Set("tables",0);Set("short",0);Report("Restaurant closed","Three missed services closed the network.",-2);}
                            break;
                        }
                        Add("kitchen",-units);Add("covers",size*8);Set("short",0);Set("active",2);
                        foreach(var guest in Willing().OrderBy(c=>c.Happiness).Take(2*size))Thank(guest,1);
                        break;
                    }
                    Head("A table for everyone",$"Dining rooms {size}/6 · servings {R("covers")} · pantry {food}/48 · missed services {R("short")}/3\n"+
                        "Each room uses two food per day and serves eight guests. Service stops during household shortages.",
                        "House full",R("covers")>=144&&size>=3,size>0&&food<units?"Send supplies before the next service.":null);
                    Choice("menu","Plan the national menu","Open the first dining room and start daily service tomorrow.",4,Surplus(6)?6:0,()=>Set("tables",1),
                        size>0?"A menu is already in service.":null);
                    int batch=Math.Min(48-food,Math.Max(6,units*2));
                    Choice("supply","Stock the kitchens",$"Deliver {batch} surplus food. Leave four days of meals for residents.",0,food<=units*2?10:2,
                        ()=>{Pay(Resource.Food,batch);Add("kitchen",batch);},size==0||batch==0||!Surplus(batch)?"Needs a menu, storage and surplus above reserves.":null);
                    Choice("expand","Add another dining room","Increase daily food use by two and capacity by eight covers.",4,food>=units*3?7:0,()=>Add("tables"),
                        size is 0 or >=6||food<units+2||R("covers")<8*size?"Serve each room and stock tomorrow’s service before expanding.":null);
                    Choice("reduce","Close one room","Shrink the network and retain its provisions.",0,food<units?8:0,()=>Add("tables",-1),size<=1?"Only one or fewer rooms.":null);
                    break;
                }
                case 749:
                {
                    int questions=R("length"),fatigue=R("fatigue");
                    if(b==null)
                    {
                        if(deadline==0){Fade("fatigue");break;}
                        int invited=Math.Max(0,9+questions-fatigue);
                        foreach(var c in Willing().OrderBy(c=>sim.RandomInt(c.Id*101+Day,997)).Take(invited))
                        {
                            Add("responses");Add("total",(int)Math.Clamp(c.Happiness,0,100));
                        }
                        Set("fatigue",Math.Min(15,fatigue+questions));
                        if(!Due)break;
                        if(R("responses")>=questions*2)
                        {
                            Add("reports");Set("recordLength",questions);Set("opinion",R("total")/R("responses"));Set("active",questions+2);
                            Report("Public survey",$"{R("responses")} responses · mean happiness {R("opinion")}/100.",1);
                        }
                        else Report("Public survey","Too few answers. Allow respondents to recover.",-2);
                        Set("due",0);
                        break;
                    }
                    Head("How was your day?",$"Questionnaire {questions}/5 · responses {R("responses")} · fatigue {fatigue}/15 · reports {R("reports")} · last mean {R("opinion")}/100\n"+
                        (deadline>0?$"Closes on day {deadline}. Needs {questions*2} responses.":"One point of survey fatigue clears each quiet day."),
                        "Every question answered",questions==5&&R("reports")>=4,fatigue>=10?"Survey fatigue reduces participation.":null);
                    Choice("design","Draft the questionnaire","Begin with one question. Add one question for each successful report.",3,questions==0?8:0,()=>Set("length",1),
                        questions>0?"The questionnaire is drafted.":null);
                    Choice("extend","Add a question","Ask more of each respondent for a longer public benefit.",2,6,()=>Add("length"),
                        questions is 0 or >=5||deadline>0||R("reports")<questions?"Requires a report from this length and no open survey.":null);
                    Choice("survey","Interview residents","Sample willing residents on two mornings. Each question adds one point of fatigue per day.",1,fatigue<6?5:0,
                        ()=>{Set("responses",0);Set("total",0);Set("due",Day+2);},deadline>0||questions==0?"Requires an idle questionnaire.":null);
                    break;
                }
                case 750:
                {
                    int reserve=R("reserve");
                    if(b==null)
                    {
                        if(deadline==0)break;
                        if(Meals && reserve>0){Fade("reserve");Add("unbroken");}
                        else Set("unbroken",0);
                        if(!Due)break;
                        int term=n.Leader?.Sequence??0;
                        string? issue;
                        Set("calling",1);
                        try{issue=sim.RetireLeader(n.Id);}
                        finally{s.Accounts.Remove("calling");}
                        bool voted=issue==null&&n.Leader?.Sequence>term;
                        if(voted)Add("votes");
                        if(voted&&R("unbroken")>=4){Add("smooth");Set("active",4);}
                        Report("Election day",issue??(R("unbroken")>=4?"A new term began without interrupted service.":"Voters experienced a gap in services."),
                            voted&&R("unbroken")>=4?3:-2);
                        Set("due",0);
                        break;
                    }
                    Head("Back to the polls",$"Ballots {R("votes")} · uninterrupted terms {R("smooth")} · cover {reserve} days · service streak {R("unbroken")}\n"+
                        (deadline>0?$"Next popular vote on day {deadline} using {n.Ministry.Voting}.":"Call a vote four days ahead. Protect food and staff daily services until polling day."),
                        "Without missing a day",R("smooth")>=3,deadline>0&&reserve<deadline-Day?"Staff cover ends before the ballot.":null);
                    Choice("ballot","Schedule a popular ballot","Call a one-off election in four days with two days of public service cover. Normal succession resumes afterwards.",4,6,
                        ()=>{Set("due",Day+4);Set("reserve",2);Set("unbroken",0);},deadline>0?"Election already scheduled.":null);
                    Choice("cover","Extend public services","Secure two more days of public service cover.",2,10,()=>Add("reserve",2),
                        deadline==0||reserve>=deadline-Day?"No uncovered days.":null);
                    Choice("method","Change the voting procedure","Cycle through plurality, runoff, ranked choice and regional college.",1,0,
                        ()=>n.Ministry.Voting=(SeatVote)(((int)n.Ministry.Voting+1)%4),deadline<=Day+1?"Set procedures before the final day of campaigning.":null);
                    break;
                }
            }
        }
    }
}

internal static class SeatExperimentRules
{
    internal static void Validate(SeatState s)
    {
        SeatCivicObligation.ValidateExperiment(s);
        int R(string key)=>s.Read(key);
        bool queue=true;
        if(s.Number==743)for(int i=0;i<3;i++)
        {
            int item=R("q"+i);
            if(i<R("count")?item is <1 or >3:item!=0)queue=false;
        }
        bool ok=s.Accounts.Values.All(v=>v>=0) && R("active")<=8 && (s.Number switch
        {
            737=>R("past")<=15&&R("copies")<=2&&R("technique")<=2,
            738=>R("plan")<=2&&(R("due")==0||R("plan")>0),
            739=>R("postpone")<=3,
            740=>R("idea")<=4&&R("risk")<=2&&R("result")<=3&&(R("due")==0||R("idea")>0&&R("risk")>0),
            741=>R("due")==0||R("chair")>0&&R("clerk")>0&&R("chair")!=R("clerk")&&R("due")>R("opened")&&R("due")-R("opened")<=5,
            742=>R("cats")<=36&&R("care")<=10&&R("court")<=12&&R("court")<=R("cats"),
            743=>R("count")<=3&&queue,
            744=>R("duty")<=2&&R("rest")<=2,
            745=>R("roll")<=6&&R("tokens")<=3,
            746=>R("target")<=2&&R("outlay")<=9&&R("outlay")%3==0,
            747=>R("shift")<=2&&(R("due")==0||R("shift")>0&&R("dawn")!=R("dusk")&&R("dawn")>0&&R("dusk")>0),
            748=>R("tables")<=6&&R("kitchen")<=48&&R("short")<3,
            749=>R("length")<=5&&R("fatigue")<=15&&R("opinion")<=100&&R("responses")<=28&&R("total")<=R("responses")*100,
            750=>R("reserve")<=4&&R("unbroken")<=4&&R("calling")==0,
            _=>false
        });
        if(!ok)throw new InvalidDataException($"Invalid experimental government {s.Number}.");
    }
}

public sealed partial class NationPolicy
{
    private static void ExperimentEffects(SeatState s,Action<E,float> change)
    {
        int R(string key)=>s.Read(key);
        bool active=R("active")>0;
        switch(s.Number)
        {
            case 737 when active:change(R("technique")==1?E.Construction:E.Harvest,.08f+.005f*R("past"));change(E.Research,-.05f);break;
            case 738 when active:change(E.CivicBuilding,.10f);break;
            case 739:if(active)change(E.CivicBuilding,.12f);change(E.Influence,-.02f*Math.Min(5,R("backlog")));break;
            case 740 when active:if(R("result")==3)change(E.Repairs,-.08f);else change(E.Research,.12f);break;
            case 741 when active:change(E.Roadworks,.15f);break;
            case 742 when active:change(E.Influence,.01f*R("court"));break;
            case 743 when R("count")>0:change(R("q0") switch{1=>E.Construction,2=>E.Research,_=>E.Influence},.10f);break;
            case 744 when active:change(R("duty")==1?E.Construction:E.Trade,.18f);break;
            case 745 when active:change(E.Happiness,.08f);break;
            case 746:
                if(active)change(E.Happiness,.07f);
                if(R("target")==1)change(E.Trade,-.08f);
                if(R("target")==2){change(E.Trade,.08f);change(E.Construction,-.08f);}
                break;
            case 747 when active:change(E.Industry,.10f);break;
            case 748 when active:change(E.Trade,.02f*R("tables"));break;
            case 749 when active:change(E.Influence,.02f*R("length"));break;
            case 750 when active:change(E.CivicBuilding,.08f);break;
        }
    }
}
