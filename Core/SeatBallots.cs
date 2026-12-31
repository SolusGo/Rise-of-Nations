using E = Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    // Districts use persisted settlement and census records. Candidates come
    // from the bounded civic sample, never a second scan of every citizen.
    private IEnumerable<Settlement> VotingTowns(Nation n) => State.Settlements.Values.Where(t =>
        t.Nation == n.Id && t.AbandonedDay == null && t.OccupyingNation == null);

    private static int BallotSupport(Nation n) =>
        Math.Clamp((n.Ministry.Approval + n.Seat.Trust + n.Seat.Legitimacy)/3,0,100);

    private static int AmendmentVote(Nation n) =>
        Math.Clamp(BallotSupport(n) + n.Seat.Read("endorsements")*8,0,100);

    private static string BudgetProposal(int issue) => issue switch
    {
        1 => "Housing cooperative", 2 => "Community kitchen", _ => "Public freight exchange"
    };

    private static int WinningProposal(SeatState s)
    {
        int winner=1;
        for (int i=2;i<=3;i++)
            if (s.Read("votes"+i)>s.Read("votes"+winner)) winner=i;
        return winner;
    }

    private void BallotDay(Nation n)
    {
        var s=n.Seat;
        int age=CollectiveEra(n);
        RepublicReview(n);
        int R(string key)=>s.Read(key);
        void Set(string key,int value)=>s.Set(key,value);
        switch (s.Number)
        {
            case 36:
                if (R("term")==0) Set("term",n.Leader?.Sequence??0);
                else if (R("term")!=(n.Leader?.Sequence??0))
                {
                    Set("term",n.Leader?.Sequence??0);
                    Set("mandate",0);
                    Set("vetoed",0);Set("agenda",0);Set("rally",0);
                }
                if(R("rally")>0 && Day>=R("rally"))
                {
                    var host=CollectiveTown(n,R("rallyTown"));var chair=RepublicCitizen(n,R("chair"));
                    int result=host==null || chair==null?0:(int)(host.Loyalty+chair.Happiness+n.Ministry.Approval)/3+age;
                    if(result>=60){Set("mandate",Math.Min(3,R("mandate")+2));s.Add("rallies",1);}
                    else if(host!=null)host.Loyalty=Math.Max(0,host.Loyalty-5);
                    Minute(n,"Executive rally",$"{result} support against 60 needed for two mandates.",result>=60?2:-3);
                    Set("rally",0);
                }
                if (R("bill")>0 && Day>=R("bill"))
                {
                    Set("bill",0);
                    Set("levy",Day+4);
                    Minute(n,"Appropriation enacted","A four-day military levy raises training and tax discontent.");
                }
                if (R("levy")>0 && Day>=R("levy")) Set("levy",0);
                if (R("agenda")>0 && Day>=R("agenda")) Set("agenda",0);
                if (R("bill")==0 && R("levy")==0 && (Day-s.Founded)%6==2) Set("bill",Day+2);
                break;
            case 37:
                if (R("premier")>0 && (CareVolunteer(n,R("premier"))==null || R("premier")==n.Leader?.Citizen))
                {
                    Set("premier",0); Set("division",0); Set("accord",0);
                    Minute(n,"Cabinet vacancy","The premier left office. Appoint another to resume domestic work.",-2);
                }
                if (R("division")==2 && R("accord")==0) Set("rift",Math.Min(6,R("rift")+1));
                if (R("accord")>0) s.Add("accord",-1);
                if(R("delegation")>0 && Day>=R("delegation"))
                {
                    int other=R("foreign")-1;
                    bool accepted=R("premier")>0 && R("division")==2 && R("rift")<5 && RepublicPartner(n,other) &&
                        LiveTreaties(n.Id,other,TreatyKind.ResearchPact).Any(x=>x.Id==R("pact"));
                    if(accepted)
                    {
                        ChangeRelation(other,n.Id,3+age,-2,"Joint executive visit");
                        Set("lastPact",R("pact"));Set("rift",0);s.Add("visits",1);
                    }
                    else Set("rift",Math.Min(6,R("rift")+2));
                    Minute(n,"Joint executive visit",accepted?"The partner renewed its confidence in joint research.":"The premier or the research partner withdrew.",accepted?2:-2);
                    Set("delegation",0);
                }
                break;
            case 38 when R("election")>0 && Day>=R("election"):
            {
                int contested=0,won=0;
                foreach (var t in VotingTowns(n))
                {
                    int seats=R("equal")>0 ? 1 : Math.Clamp(1+t.Residents/8,1,6);
                    contested+=seats;
                    int outreach=R("canvassed")==t.Id ? 12+2*age : 0;
                    bool observed=outreach>0&&RepublicCitizen(n,R("observer")) is {} observer&&
                        observer.Position.DistanceTo(t.Center)<=28+6*age&&observer.Id!=R("organiser");
                    if(observed)outreach/=2;
                    if(R("organised")==t.Id && RepublicCitizen(n,R("organiser")) is {} organiser &&
                        organiser.Position.DistanceTo(t.Center)<=28+age*6)outreach+=8;
                    if ((t.Loyalty+BallotSupport(n))/2+outreach>=55) won+=seats;
                    if(observed){s.Add("certified",1);MandateLoyalty(t,5);Set("certifier",R("observer"));Set("observedTown",t.Id);}
                }
                bool majority=2*won>contested;
                Set("majority",majority?1:0);Set("contested",contested);Set("wonSeats",won);Set("organised",0);Set("organiser",0);
                if (majority) s.Add("victories",1);
                Set("election",0); Set("canvassed",0);Set("observer",0);
                Minute(n,"District results",$"{won} of {contested} seats won. "+(majority?"A majority authorises public works.":"The opposition controls the budget."),majority?3:-3);
                break;
            }
            case 39 when R("close")>0 && Day>=R("close"):
            {
                int winner=WinningProposal(s);
                var sponsor=RepublicCitizen(n,R("sponsor"+winner));
                if(sponsor!=null)
                {
                    sponsor.Happiness=Math.Min(100,sponsor.Happiness+3);
                    CollectiveSide(s,Interest(sponsor),3+age);
                }
                Set("close",0); Set("winner",winner);
                Minute(n,"Budget result",$"{BudgetProposal(winner)} won. Release the budget to begin work.");
                break;
            }
            case 40:
                foreach (string office in new[]{"registry","civil","security"})
                    if (R(office)>0 && (CareVolunteer(n,R(office))==null ||
                        R("until"+office)>0 && Day>=R("until"+office)))
                    {
                        Set(office,0);Set("until"+office,0);
                        Minute(n,"Delegation lapsed",$"The {office} delegate became unavailable. Votes returned to residents.");
                    }
                if (R("civil")>0 && R("civil")==R("security")) Set("control",Math.Min(6,R("control")+1));
                else Set("control",Math.Max(0,R("control")-1));
                break;
            case 41 when R("negotiating")>0:
                if (Day>=R("expires") && R("objections")>0)
                {
                    Set("negotiating",0); Set("objections",0);
                    Minute(n,"Settlement failed","The negotiating window closed with unresolved objections.",-4);
                }
                break;
            case 42 when R("hearings")>0 && Day>=R("hearings"):
            {
                int available=0;
                for (int i=0;i<3;i++) if (RepublicCitizen(n,R("juror"+i))!=null) available++;
                bool quorum=available>=2;
                Set("hearings",0);
                int issue=n.MealCoverage<.98f || s.Census.Hungry>0 ? 1 : s.Census.Unhoused>0 ? 2 : 3;
                var witness=RepublicCitizen(n,R("witness"));
                if(witness!=null && (witness.Hunger>=15 || witness.Home==0))
                    issue=witness.Hunger>=15?1:2;
                Set("report",quorum?issue:0);Set("quorum",quorum?1:0);
                if(!quorum)s.Add("incomplete",1);else Set("incomplete",0);
                Minute(n,"Inquiry closed",quorum?"The panel delivered its recommendation.":"Too few panellists remained to deliver a report.",quorum?2:-2);
                break;
            }
            case 43:
                if (R("town")>0 && (!VotingTowns(n).Any(t=>t.Id==R("town")) || RepublicCitizen(n,R("delegate"))==null))
                {
                    Set("town",0); Set("tier",0); Set("delegate",0);
                    Minute(n,"Delegation recalled","The constituency or its representative is unavailable.",-2);
                }
                break;
            case 44 when R("deadline")>0 && Day>=R("deadline"):
                s.Add("expired",1);Set("deadline",0); Set("people",0); Set("land",0); Set("conference",0);
                Minute(n,"Bill expired","The houses failed to agree within six days.",-3);
                break;
            case 45:
                if(R("draft")>0 && R("conventionEnd")>0 && Day>=R("conventionEnd"))
                {
                    Set("draft",0);Set("endorsements",0);Set("signers",0);Minute(n,"Convention adjourned","The amendment failed to secure ratification.",-3);
                }
                bool breach=R("article")==1 && n.Tax>.20f || R("article")==2 && n.MealCoverage<.90f;
                Set("breach",breach?1:0);
                if (breach) Set("kept",0);
                else if (R("article")>0) s.Add("kept",1);
                break;
        }
    }

    private void BallotBoard(Nation n,SeatBoard b)
    {
        var s=n.Seat;
        int age=CollectiveEra(n);
        int R(string key)=>s.Read(key);
        void Set(string key,int value)=>s.Set(key,value);
        void Add(string key,int delta=1)=>s.Add(key,delta);
        void Trust(int delta)=>s.Trust=Math.Clamp(s.Trust+delta,0,100);
        void Offer(string id,string label,string explanation,int cost,int rank,Action accept,string? block=null) =>
            b.Offer(id,label,explanation,cost,block,rank,()=>{accept();return explanation;});
        string Name(int id)=>Competitor(n,id)?.PersonalName??"Vacant";
        switch (s.Number)
        {
            case 36:
            {
                bool sameTerm=R("term")==0 || R("term")==n.Leader?.Sequence;
                int mandate=sameTerm?R("mandate"):0;
                string bill=R("bill")>0 ? $"Levy passes day {R("bill")}" : R("levy")>0 ? $"Levy in force until day {R("levy")}" : "No pending bill";
                b.Describe("The executive mandate",$"Mandate {mandate}/3   ·   Veto {(R("vetoed")==0?"available":"used this term")}\n{bill}. Levy grants 12% training and 10% tax discontent. Mandates expire on succession.");
                b.Badge("A decisive presidency",R("vetoes")>0 && R("orders")>0);
                if (R("bill")>0 && mandate==0) b.Warn("The military levy awaits a decision. Campaign to secure a veto.");
                Offer("campaign","Campaign for a mandate","Win one mandate, or two at 60% approval.",7,8,
                    ()=>{if(!sameTerm)Set("vetoed",0);Set("term",n.Leader?.Sequence??0);Set("mandate",Math.Min(3,mandate+(n.Ministry.Approval>=60?2:1)));},mandate==3?"The mandate is full.":null);
                Offer("veto","Veto the levy","Use one mandate and this term's veto to stop the military levy.",0,n.Tax>.15f?14:5,
                    ()=>{Add("mandate",-1);Set("vetoed",1);Set("bill",0);Add("vetoes");},
                    R("bill")==0?"No measure before the president.":R("vetoed")>0?"Veto already used.":mandate==0?"Campaign first.":null);
                Offer("order","Sign a works order",$"Spend two mandates for 15% faster construction for {5+age} days.",5,9,
                    ()=>{Add("mandate",-2);Set("agenda",Day+5+age);Add("orders");},
                    mandate<2?"Needs two mandates.":R("agenda")>0?"Work already authorised.":null);
                break;
            }
            case 37:
            {
                int premier=R("premier");
                var nominee=RepublicVolunteers(n).FirstOrDefault(c=>c.Id!=premier&&c.Id!=R("retired"));
                b.Describe("The two executives",$"President {n.Leader?.Name}   ·   Premier {Name(premier)}\nCabinet tension {R("rift")}/6   ·   Truce {R("accord")} days   ·   {(R("division")==2?"Presidential control":"Domestic portfolio")}");
                b.Badge("A working cohabitation",R("agreements")>=2 && R("rift")==0);
                if (R("rift")>=4) b.Warn("A power struggle costs one happiness per tension. Negotiate an accord.");
                Offer("appoint","Appoint a premier",nominee==null?"Find another adult.":$"{nominee.PersonalName} takes domestic affairs. Housing +12%.",5,10,
                    ()=>{Set("premier",nominee!.Id);Set("division",1);},premier>0?"Premier already appointed.":nominee==null?"No eligible candidate.":null);
                Offer("executive","Reserve foreign affairs","Switch from housing to 14% influence. Tension grows daily without an accord.",0,6,
                    ()=>Set("division",2),premier==0?"Appoint a premier.":R("division")==2?"Already reserved.":R("accord")>0?"Respect the current accord.":null);
                Offer("accord","Share the portfolios",$"Both bonuses for {4+age} days. Resolve all accumulated tension.",7,R("rift")>=2?14:3,
                    ()=>{Set("accord",4+age);Set("rift",0);Set("division",1);Add("agreements");},
                    premier==0?"Appoint a premier.":R("delegation")>0?"Complete the diplomatic visit.":R("accord")>0?"An accord remains active.":null);
                break;
            }
            case 38:
            {
                var target=VotingTowns(n).MinBy(t=>t.Loyalty);
                int vote=R("election");
                b.Describe("Constituency boundaries",$"{(R("equal")==1?"One seat per town":"One seat plus one per eight residents, up to six")}   ·   Majorities {R("victories")}\n{(vote==0?"Call a district election.":$"Vote on day {vote}.")} Local loyalty and national support must average 55. Majority grants 12% civic building.");
                b.Badge("Two district mandates",R("victories")>=2);
                if (target?.Loyalty<35) b.Warn($"{target.Name} may reject the ruling party. Canvass the district.");
                Offer("redraw","Redraw constituencies","Switch between population seats and equal town seats.",4,target?.Capital==false?7:2,
                    ()=>Set("equal",1-R("equal")),vote>0?"The map is frozen until polling.":null);
                Offer("elect","Call district elections","Count seats in three days. A defeat removes the majority bonus.",5,8,
                    ()=>Set("election",Day+3),vote>0?"An election is pending.":target==null?"No represented town.":null);
                Offer("canvass","Canvass the weakest seat",$"{target?.Name} gains {12+age*2} support points for this election.",3,10,
                    ()=>Set("canvassed",target!.Id),vote==0||target==null?"Call elections first.":R("canvassed")!=0?"Campaign already assigned.":null);
                break;
            }
            case 39:
            {
                int close=R("close"),winner=R("winner");
                string result=winner>0 ? BudgetProposal(winner)+" won." : close==0 ? "Open a public budget." : $"Voting ends day {close}. Ties favour housing, then food.";
                b.Describe("Residents' budget",$"Projects funded {R("grants")}   ·   {result}\nProposals receive votes from unhoused residents, hungry households and workers. Fund a proposal to replace the current 14% bonus.");
                b.Badge("Three public budgets",R("grants")>=3);
                if (winner>0 && n.Treasury<10) b.Warn("The winning project still needs funding.");
                Offer("invite","Invite proposals","Open a three-day ballot on housing, food and hauling.",3,7,()=>{
                    for(int i=1;i<=3;i++)Set("sponsor"+i,0);
                    Set("close",Day+3);Set("votes1",s.Census.Unhoused);Set("votes2",s.Census.Hungry);
                    Set("votes3",Math.Max(1,(s.Census.Adults-s.Census.Hungry-s.Census.Unhoused)/3));
                },close>0||winner!=0?"Complete the previous budget.":null);
                for (int i=1;i<=3;i++)
                {
                    int proposal=i;
                    var sponsor=RepublicVolunteers(n).FirstOrDefault(v=>Enumerable.Range(1,3).All(k=>R("sponsor"+k)!=v.Id));
                    Offer("rally"+i,BudgetProposal(i)+$" · {R("votes"+i)} votes",$"{sponsor?.PersonalName??"Vacancy"} sponsors this project for {2+age} more votes.",2,
                        (i==2 && s.Census.Hungry>0 || i==1 && s.Census.Unhoused>0)?9:3,
                        ()=>{Set("sponsor"+proposal,sponsor!.Id);Add("votes"+proposal,2+age);},close==0?"No open ballot.":sponsor==null || R("sponsor"+proposal)>0?"Need an uncommitted sponsor and proposal.":null);
                }
                Offer("fund","Fund the winner","Activate the winning proposal's bonus until the next funded budget.",10,11,
                    ()=>{Set("programme",winner);Set("winner",0);Add("grants");},winner==0?"No winning proposal.":null);
                break;
            }
            case 40:
            {
                int civil=R("civil"), security=R("security"), registry=R("registry");
                var nominee=RepublicVolunteers(n).FirstOrDefault(c=>c.Id!=registry && c.Id!=civil && c.Id!=security);
                bool eligible=CareVolunteer(n,registry)!=null;
                b.Describe("Delegated votes",$"Registered proxy {Name(registry)}\nCivic works {Name(civil)}   ·   Defence {Name(security)}   ·   Concentration {R("control")}/6");
                b.Badge("Two independent proxies",civil>0 && security>0 && civil!=security);
                if (R("control")>=3) b.Warn("One proxy controls both issues. Register someone new or recall both votes.");
                Offer("register","Register a proxy",nominee==null?"No available candidate.":$"Authorise {nominee.Name} to receive a delegation.",3,
                    civil!=0 && security!=0 && civil!=security ? 0 : !eligible || registry==civil || registry==security ? 10 : 0,()=>Set("registry",nominee!.Id),nominee==null?"No new candidate.":null);
                Offer("civil","Delegate civic works","The registered proxy directs civic construction for +12%.",0,civil==0 ? 9 : 0,
                    ()=>{Set("civil",registry);Set("untilcivil",Day+6+age);},!eligible || civil==registry?"Register another proxy.":null);
                Offer("security","Delegate defence","The registered proxy funds 12% faster training. Concentrating power adds tax discontent.",0,security==0 ? 8 : 0,
                    ()=>{Set("security",registry);Set("untilsecurity",Day+6+age);},!eligible || security==registry?"Register another proxy.":null);
                Offer("recall","Revoke both delegations","Return both votes and remove the concentration penalty.",0,R("control")>=3?14:0,
                    ()=>{Set("civil",0);Set("security",0);Set("untilcivil",0);Set("untilsecurity",0);Set("control",0);},civil==0 && security==0?"No active delegation.":null);
                break;
            }
            case 41:
            {
                int objections=R("objections");
                bool meeting=R("negotiating")>0;
                string[] interests=["Labour","Commerce","Scholarship","Officers","Clergy","Property","Regional","Industry"];
                var pending=Enumerable.Range(0,8).Where(i=>(objections&(1<<i))!=0).ToArray();
                string remaining=pending.Length==0 ? "No objections" : string.Join(", ",pending.Select(i=>interests[i]));
                b.Describe("The settlement table",$"{remaining}   ·   Agreements {R("compromises")}/4\n"+(meeting?$"Resolve objections before day {R("expires")}." : "Bring represented groups to the table."));
                b.Badge("Two unanimous settlements",R("compromises")>=2);
                if (meeting && pending.Length>0 && Day+2>=R("expires")) b.Warn("Time is running out to resolve objections.");
                Offer("table","Table a social compact","Ask each represented interest to accept new housing obligations. Groups without a positive relationship object.",3,7,()=>{
                    int concerns=0;
                    for (int i=0;i<8;i++)
                        if (s.Census.Members[i]>0 && s.Relations[i]<=0) concerns|=1<<i;
                    Set("negotiating",1);Set("objections",concerns);Set("expires",Day+10+age);
                },meeting?"Negotiations in progress.":R("compromises")>=4?"All compact articles agreed.":null);
                Offer("mediate","Mediate an objection",pending.Length==0?"No current objection.":$"Reach agreement with {interests[pending[0]]} and improve relations.",4,8,
                    ()=>{int i=pending[0];Set("objections",objections&~(1<<i));s.Relations[i]=Math.Min(30,s.Relations[i]+6);},
                    pending.Length==0?"Nobody objects.":null);
                Offer("accept","Adopt by consensus","Enact a housing article. Each agreement adds 4% housebuilding and two trust.",0,12,
                    ()=>{Set("negotiating",0);Add("compromises");Trust(2);},!meeting?"Open negotiations first.":objections!=0?"Every objection must be resolved.":null);
                break;
            }
            case 42:
            {
                int report=R("report");
                var jury=RepublicVolunteers(n).Take(3).ToArray();
                string findings=report switch {1=>"Food distribution",2=>"Affordable homes",3=>"Practical research",_=>"Pending"};
                string members=string.Join(", ",Enumerable.Range(0,3).Select(i=>Name(R("juror"+i))));
                b.Describe("The citizens' inquiry",$"Reports adopted {R("adopted")}   ·   Recommendation {findings}\n"+
                    (R("hearings")!=0?$"{members} report on day {R("hearings")}." : "Invite three citizens to investigate food and housing needs."));
                b.Badge("Evidence in government",R("adopted")>=2);
                if (R("hearings")!=0 && Enumerable.Range(0,3).Count(i=>RepublicCitizen(n,R("juror"+i))!=null)<2)
                    b.Warn("The panel has lost its quorum. At least two members must return.");
                Offer("panel","Commission a panel","Three residents investigate for three days. If basic needs are met, they recommend research.",7,8,
                    ()=>{for(int i=0;i<3;i++) Set("juror"+i,jury[i].Id);Set("hearings",Day+3);Set("witness",0);},
                    R("hearings")!=0 || report!=0?"Resolve the current inquiry.":jury.Length<3?"Needs three eligible adult residents.":null);
                Offer("adopt","Adopt recommendations","Apply 15% to the recommended activity, replacing any previous grant.",8,10,
                    ()=>{Set("advice",report);Set("report",0);Add("adopted");},report==0?"Await a report.":null);
                Offer("reject","Publish a dissent","Reject the findings at a cost of two trust and keep the previous policy.",0,0,
                    ()=>{Set("report",0);Trust(-2);},report==0?"Await a report.":null);
                break;
            }
            case 43:
            {
                int tier=R("tier");
                var town=VotingTowns(n).FirstOrDefault(t=>t.Id==R("preferred")) ?? VotingTowns(n).MinBy(t=>t.Loyalty);
                var host=VotingTowns(n).FirstOrDefault(t=>t.Id==R("town"));
                var candidates=RepublicVolunteers(n).Where(x=>town!=null && x.Position.DistanceTo(town.Center)<=26+age*6).OrderByDescending(x=>x.Happiness).ToArray();
                var nominee=candidates.FirstOrDefault(c=>c.Id==town?.Governor?.Citizen) ?? candidates.FirstOrDefault(c=>c.Id!=n.Leader?.Citizen);
                bool valid=host!=null && RepublicCitizen(n,R("delegate"))!=null;
                b.Describe("The ascending councils",$"Host {host?.Name??"Unassigned"}   ·   Delegate {Name(R("delegate"))}   ·   Council tier {tier}/2\nNational motions {R("motions")}/5   ·   Nominee from {town?.Name??"no town"}. Choose another ward before polling.");
                b.Badge("Two national motions",R("motions")>=2);
                if (host?.Loyalty<35) b.Warn("The host may withdraw its delegate. Regional recognition improves local loyalty.");
                Offer("local","Elect a local representative",$"{town?.Name} sends {nominee?.PersonalName} to the settlement council.",3,7,
                    ()=>{Set("town",town!.Id);Set("delegate",nominee!.Id);Set("tier",1);Set("preferred",0);},
                    tier!=0?"The current delegation is serving.":R("motions")>=5?"Council programme complete.":town==null || nominee==null?"Needs a settlement and available representative.":null);
                Offer("region","Convene the regional council",$"Recognise the local delegate and add {4+age} loyalty to the host town.",5,9,
                    ()=>{Set("tier",2);host!.Loyalty=Math.Min(100,host.Loyalty+4+age);},tier!=1 || !valid?"Elect a local delegate first.":null);
                Offer("national","Send the motion to the national council","Adopt a regional road motion for +3% roadworks. The delegate returns home.",6,10,
                    ()=>{Add("motions");Set("tier",0);Set("town",0);Set("delegate",0);},tier!=2 || !valid?"A regional delegate must attend.":null);
                break;
            }
            case 44:
            {
                bool open=R("deadline")>0;
                bool people=R("people")>0, land=R("land")>0, compromise=R("conference")>0;
                int support=BallotSupport(n);
                int regions=(int)VotingTowns(n).Select(t=>t.Loyalty).DefaultIfEmpty(50f).Average();
                b.Describe("The two chambers",$"Popular house {support}% {(people?"approved":"pending")}   ·   Territories {regions}% {(land?"approved":"pending")}\n"+
                    (open?$"Pass the transport bill before day {R("deadline")}." : "Each house needs 55% support, or 35% under a compromise."));
                b.Badge("Two transport acts",R("acts")>=2);
                if (open && Day+2>=R("deadline")) b.Warn("The transport bill is about to expire. Secure both readings.");
                string? blocked=R("acts")>=4?"Network complete.":null;
                void Read(string chamber)
                {
                    if (!open) Set("deadline",Day+6+age);
                    Set(chamber,1);
                }
                Offer("people","Read in the popular house","National approval, trust and legitimacy determine support.",2,8,
                    ()=>Read("people"),blocked??(people?"Already passed.":support<(compromise?35:55)?"Insufficient support.":null));
                Offer("land","Read in the territorial house","Each settlement's loyalty has equal weight.",2,8,
                    ()=>Read("land"),blocked??(land?"Already passed.":regions<(compromise?35:55)?"Insufficient loyalty.":null));
                Offer("conference","Convene a conference","Accept regional concessions to lower both thresholds. Freight gain falls from 5% to 3%.",4,
                    support<55 || regions<55?10:0,()=>Read("conference"),blocked??(compromise?"Terms already agreed.":people && land?"No differences remain.":null));
                Offer("ratify","Ratify the bill","Record a permanent transport act and apply the negotiated freight gain.",5,12,()=>{
                    Set("expired",0);Add("acts");Add("freight",compromise?3:5);Set("conference",0);Set("people",0);Set("land",0);Set("deadline",0);
                },!people || !land?"Both houses must approve.":null);
                break;
            }
            case 45:
            {
                int article=R("article"),votes=AmendmentVote(n);
                bool drafting=R("draft")>0;
                string articleName=article switch {1=>"20% tax ceiling",2=>"90% meal guarantee",_=>"No entrenched article"};
                b.Describe("The amendment convention",$"{articleName}   ·   Days upheld {R("kept")}\nSupport {votes}% of 67% required. A replacement needs another supermajority.");
                b.Badge("Five days under the charter",R("kept")>=5);
                if (R("breach")>0) b.Warn("A broken article suspends its benefit and costs public trust. Restore compliance or pass an amendment.");
                Offer("convention","Call a convention","Open debate to replace the existing charter article.",7,article==0 || R("breach")>0?8:0,
                    ()=>{Set("draft",1);Set("conventionEnd",Day+8+age);Set("signers",0);},drafting?"Already sitting.":null);
                var endorser=RepublicVolunteers(n).FirstOrDefault(c=>!Enumerable.Range(0,R("endorsements")).Any(i=>R("signer"+i)==c.Id));
                Offer("endorse","Secure a public endorsement",$"{endorser?.PersonalName??"Vacancy"} grants eight support points once this convention.",3,votes<67?9:0,
                    ()=>{Set("signer"+R("endorsements"),endorser!.Id);Add("endorsements");},
                    !drafting?"Call a convention.":R("endorsements")>=5 || endorser==null?"No other willing endorsers.":null);
                string? blocked=!drafting?"Call a convention.":votes<67?"Requires a two-thirds majority.":null;
                void Ratify(int clause)
                {
                    Set("article",clause);Set("draft",0);Set("endorsements",0);Set("kept",0);Set("conventionEnd",0);
                    Set("breach",clause==1 && n.Tax>.20f || clause==2 && n.MealCoverage<.90f ? 1 : 0);
                }
                Offer("ceiling","Ratify a tax ceiling","At or below 20% tax, gain 12% trade. Non-compliance suspends the benefit.",0,n.Tax<=.2f?10:0,
                    ()=>Ratify(1),blocked??(article==1?"Already entrenched.":null));
                Offer("meals","Ratify a meal guarantee","Maintain at least 90% meal coverage for three points of happiness.",0,n.MealCoverage>=.9f?9:0,
                    ()=>Ratify(2),blocked??(article==2?"Already entrenched.":null));
                break;
            }
        }
        BallotOptions(n,b,age);
        BallotRemedies(n,b,age);
    }
}

public sealed partial class NationPolicy
{
    internal static void BallotEffects(SeatState s,Action<E,float> change)
    {
        int R(string key)=>s.Read(key);
        switch (s.Number)
        {
            case 36:
                if (R("agenda")>0) change(E.Construction,.15f);
                if (R("levy")>0) {change(E.Training,.12f);change(E.TaxDiscontent,.10f);}
                break;
            case 37:
                if (R("division")==1) change(E.Housebuilding,.12f);
                if (R("division")==2 || R("accord")>0) change(E.Influence,.14f);
                change(E.Happiness,-R("rift"));
                break;
            case 38:
                if (R("majority")>0) change(E.CivicBuilding,.12f);
                break;
            case 39:
                if (R("programme")>0) change(R("programme") switch {1=>E.Housebuilding,2=>E.Food,_=>E.Hauling},.14f);
                break;
            case 40:
                if (R("civil")>0) change(E.CivicBuilding,.12f);
                if (R("security")>0) change(E.Training,.12f);
                change(E.TaxDiscontent,.03f*R("control"));
                break;
            case 41: change(E.Housebuilding,.04f*R("compromises"));break;
            case 42:
                if (R("advice")>0) change(R("advice") switch {1=>E.Food,2=>E.Housebuilding,_=>E.Research},.15f);
                break;
            case 43: change(E.Roadworks,.03f*R("motions"));break;
            case 44: change(E.Hauling,.01f*R("freight"));break;
            case 45:
                if (R("breach")==0 && R("article")==1) change(E.Trade,.12f);
                if (R("breach")==0 && R("article")==2) change(E.Happiness,3);
                break;
        }
    }
}
