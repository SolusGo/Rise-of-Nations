using E=Sovereign.Core.NationEffect;
using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void AssemblyDay(Nation n)
    {
        var s=n.Seat;
        int R(string key)=>s.Read(key);
        int age=CollectiveEra(n);
        bool pending=R("rcDays")>0;
        RepublicReview(n);
        switch(s.Number)
        {
            case 26:
                if(s.Census.Unhoused>0 && R("homes")==0)s.Add("petition",1);
                if(pending)
                {
                    int ward=R("ward");
                    int seats=R(ward==1?"homes":ward==2?"yards":"market");
                    var speaker=RepublicCitizen(n,R("speaker"));
                    if(seats==0 || speaker==null)RepublicOutcome(n,false,"hearings","A represented ward lost its speaker or seat.");
                    else if(R("rcDays")==0)
                    {
                        int pressure=ward==1?s.Census.Unhoused:ward==2?s.Census.Members[7]:s.Census.Members[1];
                        var bloc=ward==1?PoliticalInterest.Labour:ward==2?PoliticalInterest.Industry:PoliticalInterest.Commerce;
                        int support=(int)speaker.Happiness+3*seats+Math.Min(8,pressure)+age;
                        bool won=support>=60;
                        if(won){CollectiveSide(s,bloc,6);speaker.Happiness=Math.Min(100,speaker.Happiness+4);}
                        RepublicOutcome(n,won,"hearings",$"{speaker.PersonalName} presented the {bloc} case with {support} support against a threshold of 60.");
                    }
                }
                break;
            case 27:
                if(Day>R("moratorium"))s.Set("moratorium",0);
                if(R("sponsorA")!=0&&(RepublicCitizen(n,R("sponsorA")) is not {} a||RepublicCitizen(n,R("sponsorB")) is not {} d||CommonHouse(a,d)))
                {s.Set("sponsorA",0);s.Set("sponsorB",0);Minute(n,"Guarantee withdrawn","The two signers can no longer speak for separate households.",-3);}
                if(pending)
                {
                    int other=R("neutral")-1;
                    bool partner=RepublicPartner(n,other);
                    if(!partner || R("compact")!=0 || !LiveTreaties(n.Id,other,TreatyKind.NonAggression).Any(t=>t.Id==R("guarantee")))
                        RepublicOutcome(n,false,"witnessed","Neutrality or the witness agreement lapsed.");
                    else if(R("rcDays")==0)
                    {
                        ChangeRelation(other,n.Id,3+age,-4,"Witnessed a neutral charter");
                        s.Set("witness",R("guarantee"));RepublicOutcome(n,true,"witnessed","A neutral charter was witnessed by "+State.Nations[other].Name+".");
                    }
                }
                break;
            case 28:
                if(R("convene")>0 && (Day>R("convene")+2+R("sitting")||R("square")>0&&MissionStop(n,R("square"))==null))
                {
                    s.Set("convene",0);s.Set("square",0);s.Add("missed",1);
                    Minute(n,"Empty benches","The assembly adjourned without a vote.",-4);
                }
                break;
            case 29:
                int labour=s.Census.Adults-s.Census.Members[(int)PoliticalInterest.Officers];
                s.Set("service",Math.Min(50,R("service")+Math.Min(6+age,labour/4)));
                break;
            case 30:
                if(R("issue")!=0 && Day>=R("ballotDay"))
                {
                    int yes=ReferendumSupport(n,R("issue"));
                    int turnout=ReferendumTurnout(n);
                    bool passed=yes>50 && turnout>=R("turnoutFloor");
                    s.Set("participation",turnout);s.Set("support",yes);
                    if(passed)CollectiveSide(s,R("issue")==1?PoliticalInterest.Labour:PoliticalInterest.Officers,R("repeal")==0?4+age:-4-age);
                    int motion=R("issue");
                    s.Set("lastMotion",motion);s.Set("lastBallot",Day);
                    if(passed)s.Set("binding",R("repeal")!=0?0:motion);
                    if(passed&&R("repeal")!=0)s.Add("rescinded",1);
                    s.Set("repeal",0);
                    s.Add(passed?"passed":"rejected",1);
                    Minute(n,"Referendum",$"{turnout}% turnout, {yes}% in support. "+(passed?"The result is binding.":"The status quo stands."),passed?3:-2);
                    s.Set("issue",0);s.Set("campaign",0);s.Set("outreach",0);s.Set("turnoutFloor",0);
                }
                break;
            case 31:
                if(R("share")>0 && Day%3==0)
                {
                    var town=CollectiveTown(n,R("member"));
                    if(town==null){s.Set("share",0);s.Set("autonomy",0);s.Set("variable",0);s.Set("vacant",0);}
                    else if(R("variable")!=0&&MemberDue(n)==0)
                        Minute(n,"Revenue sharing","No wage tax was collected. The proportional compact has no instalment due.");
                    else if(n.Treasury>=MemberDue(n))
                    {
                        var recipient=FederalRecipient(n,town);
                        if(recipient==null){s.Set("vacant",1);break;}
                        s.Set("vacant",0);
                        int due=MemberDue(n);s.Set("lastRecipient",recipient.Id);s.Set("lastTransfer",due);
                        n.Spend(Resource.Gold,due);recipient.Wealth+=due;
                        town.Loyalty=Math.Min(100,town.Loyalty+due+(R("autonomy")==1?2:0));s.Add("paid",due);
                    }
                    else s.Set("arrears",Math.Min(1000,R("arrears")+MemberDue(n)));
                }
                break;
            case 32:
                if(pending && R("rcDays")==0)
                {
                    var justice=RepublicCitizen(n,R("justice"));
                    bool ok=justice!=null && R("taxRuling")==R("reviewLaw") && R("writ")==0 && (R("taxRuling")!=1 || n.Tax<=.2f);
                    if(ok)
                    {
                        s.Set("precedent"+(R("cases")%4),R("taxRuling"));
                        CollectiveSide(s,R("taxRuling")==1?PoliticalInterest.Labour:PoliticalInterest.Property,4+age);
                    }
                    RepublicOutcome(n,ok,"cases",ok?$"{justice!.PersonalName} upheld the current precedent.":"The review lost the bench, the ruling or fiscal compliance.");
                }
                if(n.Tax>.2f && R("taxRuling")==1 && R("writ")==0)
                {s.Set("writ",1);Minute(n,"Contempt","Tax exceeds the ceiling set by the court.",-5);}
                break;
            case 33:
                if(R("due")>0 && Day>=R("due"))
                {
                    var town=CollectiveTown(n,R("delegate"));
                    var partner=CollectiveTown(n,R("partnerTown"));
                    bool built=town!=null && (R("startId")==0 || CommerceHosts(n).Any(x=>x.Kind==B.Road && x.Id>=R("startId") &&
                        x.Position.DistanceTo(town.Center)<=45+age*5));
                    if(!built || town==null || town.Loyalty<45 || R("partnerTown")>0 && (partner==null || partner.Loyalty<45))
                    {s.Add("failed",1);Minute(n,"League works","The route lacked a new road or the hosts withdrew before completion.",-4);}
                    else
                    {
                        s.Add("roads",1);
                        if(partner!=null){partner.Loyalty=Math.Min(100,partner.Loyalty+3);s.Add("joint",1);}
                        town.Loyalty=Math.Min(100,town.Loyalty+5);Minute(n,"League works",$"{town.Name} delivered its part of the route.",3);
                    }
                    s.Set("due",0);s.Set("crew",0);
                }
                break;
            case 34:
                if(R("confidence")>0 && Day>=R("confidence"))
                {
                    int support=Confidence(n);
                    if(support>=51){if(s.Coalition>=0)CollectiveSide(s,(PoliticalInterest)s.Coalition,3+age);s.Add("survived",1);s.Set("minority",0);Minute(n,"Confidence",$"{support}% retained the ministry.",5);}
                    else
                    {
                        s.Set("minority",1);
                        if(n.Leader is {} leader)n.Leader=leader with {NextDay=Day+1};
                        Minute(n,"Confidence",$"{support}% support. A new mandate is required tomorrow.",-5);
                    }
                    s.Set("lastConfidence",support);s.Set("divisionDay",Day);
                    if(R("surety")>0)
                    {
                        var guarantor=RepublicCitizen(n,R("surety"));
                        bool secured=support>=51&&guarantor is {Happiness:>=50}&&R("underwriter")==s.Coalition+1&&n.Ministry.Cabinet.Values.Any(a=>a.Citizen==guarantor.Id);
                        RoyalMood(guarantor,secured?6:-8);
                        if(!secured)s.Legitimacy=Math.Max(0,s.Legitimacy-6);
                        Minute(n,"Supply agreement",secured?"The minister secured the majority.":"The sponsor lost the floor and six authority.");
                    }
                    s.Set("surety",0);s.Set("underwriter",0);s.Set("confidence",0);s.Set("whips",0);s.Set("pledge",0);
                }
                break;
            case 35:
                if(R("senator")>0 && (Day>=R("term") || Competitor(n,R("senator"))==null))
                {
                    if(R("mandate")!=0 && Competitor(n,R("senator")) is {} retired)
                        CollectiveSide(s,(PoliticalInterest)(R("mandate")-1),3+age);
                    s.Set("lastLot",R("senator"));s.Set("senator",0);s.Set("mandate",0);Minute(n,"Civic lot","The senator returned to ordinary life.");}
                break;
        }
    }

    private static int ReferendumTurnout(Nation n)=>Math.Clamp(32+n.Seat.Trust/2+n.Seat.Read("outreach"),0,100);
    private static int ReferendumSupport(Nation n,int issue)
    {
        var s=n.Seat;
        var voters=s.Census;
        int needs=issue==1 ? voters.Unhoused : voters.Members[(int)PoliticalInterest.Officers];
        int support=19+n.Ministry.Approval/2+25*needs/Math.Max(1,voters.Adults);
        return Math.Clamp((s.Read("repeal")==issue?100-support:support)+s.Read("campaign"),0,100);
    }
    private static int MemberDue(Nation n)=>n.Seat.Read("variable")==0?n.Seat.Read("share"):
        Math.Clamp((int)Math.Floor(n.Money.LastTax*.5),0,n.Seat.Read("share"));

    private int Confidence(Nation n)
    {
        var s=n.Seat;
        int guarantee=s.Coalition>=0&&s.Read("underwriter")==s.Coalition+1&&RepublicCitizen(n,s.Read("surety")) is {} sponsor&&
            n.Ministry.Cabinet.Values.Any(a=>a.Citizen==sponsor.Id)&&sponsor.Happiness>=50?12:0;
        return Math.Clamp(n.Ministry.Approval-10+s.Read("whips")+guarantee+(s.Coalition>=0 && s.Read("pledge")==s.Coalition+1 && s.Statutes.Keys.Any(k=>(int)SeatLaw.Book[k].Supporter==s.Coalition)?8:0)+
            (s.Coalition<0 ? 0 : 35*s.Census.Members[s.Coalition]/Math.Max(1,s.Census.Adults)),0,100);
    }

    private void AssemblyBoard(Nation n,SeatBoard b)
    {
        var s=n.Seat;
        var c=s.Census;
        int age=CollectiveEra(n);
        int R(string key)=>s.Read(key);
        void Set(string key,int value)=>s.Set(key,value);
        void Add(string key,int value=1)=>s.Add(key,value);
        void Trust(int amount)=>s.Trust=Math.Clamp(s.Trust+amount,0,100);
        void Order(string key,string name,string effect,int amount,int rank,Action accept,string? reason=null)
            =>b.Offer(key,name,effect,amount,reason,rank,()=>{accept();return effect;});
        switch(s.Number)
        {
            case 26:
            {
                int houses=R("homes"),yards=R("yards"),market=R("market"),vacant=6-houses-yards-market;
                b.Describe("The six district seats",$"Vacancies {vacant}   ·   Housing {houses}   ·   Workshops {yards}   ·   Markets {market}\nEach district receives 4% faster work per assembly seat. A district with four seats controls the chamber.");
                b.Badge("Every district represented",Math.Min(houses,Math.Min(yards,market))==2);
                if(R("petition")>3 || Math.Max(houses,Math.Max(yards,market))>=4)b.Warn("Districts demand fair representation. Recall the largest delegation and assign seats to housing.");
                foreach(string code in new[]{"homes","yards","market"})
                {
                    string label=code=="homes"?"Housing":code=="yards"?"Workshop":"Market";
                    Order(code,label+" ward","Give one vacant seat to the "+label.ToLowerInvariant()+" district.",5,8-R(code)+(code=="homes"&&houses==0?5:0),
                        ()=>{Add(code);if(code=="homes")Set("petition",0);},vacant==0?"Recall a delegate first.":null);
                }
                Order("recall","Recall a delegate","Vacate the leading ward’s seat. Lose two trust.",0,Math.Max(houses,Math.Max(yards,market))>=4?12:0,
                    ()=>{Add(new[]{"market","yards","homes"}.MaxBy(R)!,-1);Trust(-2);},vacant==6?"No delegates elected.":null);
                break;
            }
            case 27:
            {
                int balance=R("compact");
                b.Describe("Equal guarantees",$"Charter position {balance}   ·   Agreements {R("accords")}   ·   Moratorium through day {R("moratorium")}\nPublic guarantees favour building. Private guarantees favour commerce. Balance the two to sign an accord.");
                b.Badge("An impartial charter",R("accords")>=3 && balance==0);
                if(Math.Abs(balance)>2)b.Warn("One side disputes the charter. Guarantee rights to the other side or call a cooling-off period.");
                foreach(int step in new[]{-1,1})
                    Order(step==1?"public":"private",step==1?"Public guarantee":"Private guarantee","Shift one step. Matching guarantees can be ratified together.",4,
                        balance*step<=0?6:1,()=>{Add("compact",step);Add("clauses");},R("moratorium")>0 || balance*step>=4?"No further guarantees today.":null);
                Order("accord","Ratify a neutral accord","Consume all paired guarantees for +6 trust and a permanent 2% influence gain.",3,9,
                    ()=>{Add("accords");Set("clauses",0);Trust(6);
                        var left=RepublicCitizen(n,R("sponsorA"));var right=RepublicCitizen(n,R("sponsorB"));
                        if(left!=null&&right!=null&&!CommonHouse(left,right))
                        {
                            RoyalMood(left,4);RoyalMood(right,4);Add("domestic");Trust(4);
                            RoyalHonour(n,left,"Co-signed the charter alongside "+right.PersonalName+".");
                        }
                        Set("sponsorA",0);Set("sponsorB",0);},balance!=0||R("clauses")==0?"Pair both kinds of guarantee.":null);
                Order("truce","Call a moratorium","Clear all guarantees and prohibit further changes for two days.",0,Math.Abs(balance)>2?11:0,
                    ()=>{Set("compact",0);Set("clauses",0);Set("sponsorA",0);Set("sponsorB",0);Set("moratorium",Day+2);},balance==0?"Neutrality restored.":null);
                break;
            }
            case 28:
            {
                int reach=18+3*age;
                var venue=R("square")==0?null:MissionStop(n,R("square"));
                var centre=venue?.Center??n.Capital;
                var present=_people.Around(centre,reach).Where(p=>CanServe(p,n.Id) && p.Embarked==0 &&
                    p.Position.DistanceTo(centre)<=reach).ToArray();
                int quorum=Math.Clamp((c.Adults+2)/3,1,30);
                bool open=R("convene")>0;
                string? need=!open?"Issue a summons.":R("square")>0&&venue==null?"The district is unavailable.":present.Length<quorum?"Bring adults near the meeting.":null;
                b.Describe("The public square",$"{present.Length} adults physically present within {reach} m   ·   Quorum {quorum}\n"+(open?$"Vote by day {R("convene")+2+R("sitting")}.":"Call a two-day sitting. Workers follow their existing orders."));
                b.Badge("A full house",R("turnout")>=Math.Max(5,c.Adults*3/4));
                if(R("missed")>0)b.Warn("An assembly failed to reach quorum. Convene again and carry a motion.");
                Order("summon","Ring the assembly bell","Open the square for two days. Only residents physically present may vote.",2,present.Length>=quorum?9:0,
                    ()=>{Set("convene",Day);Set("sitting",0);Set("square",0);},open?"Already in session.":null);
                foreach(int issue in new[]{1,2})
                {
                    int yes=present.Count(p=>issue==1?p.Home==0 || p.Happiness>=55:p.Unit!=null || p.Happiness>=65);
                    Order("session"+issue,issue==1?"Approve public housing":"Staff the watch",$"{yes} of {present.Length} support the motion. A majority directs a 10% bonus to this programme.",3,
                        yes*2>present.Length?10:1,()=>{
                            Set("convene",0);Set("turnout",present.Length);Set("attendedYes",yes);Set("lastSquare",R("square"));
                            if(venue!=null)MandateLoyalty(venue,yes*2>present.Length?4:-2);
                            Set("square",0);
                            if(yes*2>present.Length){Set("act",issue);Set("missed",0);Trust(4);}else Trust(-2);
                        },need);
                }
                Order("adjourn","Adjourn voluntarily","Avoid a missed sitting. Lose one trust.",0,present.Length<quorum?7:0,()=>{Set("convene",0);Set("square",0);Trust(-1);},!open?"No sitting.":null);
                break;
            }
            case 29:
            {
                int credits=R("service");
                b.Describe("Civic service ledger",$"{credits}/50 service days   ·   {c.Adults-c.Members[3]} civilian adults\nFor each four civilian adults receive one day of service daily, up to {6+age}. Redeem days to fund public works.");
                b.Badge("Common purpose",R("spent")>=40);
                if(credits>=45)b.Warn("Service liabilities are approaching the limit. Commission repairs or a clinic.");
                Order("volunteers","Hire civic volunteers","Purchase four service days.",5,credits<8?8:0,()=>Add("service",4),credits>46?"The ledger is full.":null);
                Order("repair","Dispatch a repair team","Invest six service days for 4% faster repairs.",0,7,()=>{Add("service",-6);Add("spent",6);Add("teams");},credits<6?"Needs six days.":R("teams")>=5?"All five teams are active.":null);
                Order("clinic","Open a community clinic","Spend ten days to improve recovery by 5% and gain 4 trust.",2,9,()=>{Add("service",-10);Add("spent",10);Add("clinics");Trust(4);},credits<10?"Needs ten days.":R("clinics")>=4?"All four clinics are active.":null);
                break;
            }
            case 30:
            {
                int issue=R("issue");
                b.Describe("Binding plebiscites",$"Active mandate {R("binding")}   ·   Adopted {R("passed")}   ·   Defeated {R("rejected")}\n"+(issue==0?"Place a national question on the ballot.":$"Day {R("ballotDay")} vote. Current estimate {ReferendumSupport(n,issue)}%."));
                b.Badge("The people have spoken",R("passed")>=3);
                if(R("rejected")>R("passed")+1)b.Warn("Voters distrust the initiative process. Win a vote by campaigning for a popular issue.");
                foreach(int code in new[]{1,2})Order("issue"+code,code==1?"1 · Build new homes":"2 · Recruit a guard",
                    $"{ReferendumSupport(n,code)}% in favour. A majority grants 15% {(code==1?"housing":"training")} and reduces the other by 5%.",4,6,
                    ()=>{Set("issue",code);Set("ballotDay",Day+3);Set("turnoutFloor",50);Set("outreach",0);},issue!=0||R("binding")==code?"Already pending or in force.":null);
                Order("campaign","Hold a public debate","Gain eight points for the current motion.",4,9,()=>Add("campaign",8),issue==0?"Set a ballot first.":R("campaign")>=16?"Debate slots are full.":null);
                break;
            }
            case 31:
            {
                var provinces=VotingTowns(n).OrderBy(t=>t.Loyalty).Take(5);
                b.Describe("Federal transfers",$"Contributions {R("paid")} gold   ·   Debt {R("arrears")}   ·   {(R("variable")==1?"Tax-linked estimate":"Revenue share")} {MemberDue(n)} every third day\nAssign the federal share to one member state. Transfers move actual gold to a governor or the poorest local household.");
                b.Badge("Reliable partner",R("paid")>=20 && R("arrears")==0);
                if(R("arrears")>0)b.Warn("Missed transfers. Clear arrears or renegotiate the compact.");
                foreach(var t in provinces) Order("share"+t.Id,"Fund "+t.Name,"Transfer two gold to this province every third day. Each transfer adds two local loyalty.",0,
                    t.Loyalty<70&&n.Treasury>=s.Reserve+2&&FederalRecipient(n,t)!=null?7:0,()=>{Set("member",t.Id);Set("share",2);Set("vacant",0);Set("variable",0);},R("share")>0 || R("arrears")>0?"Clear debt and end the previous compact first.":null);
                Order("devolve","Devolve another share","Double revenue sharing and loyalty growth.",1,n.Treasury>=s.Reserve+9?3:0,()=>Set("share",4),R("share")!=2?"Needs an ordinary compact.":null);
                var recipient=CollectiveTown(n,R("member")) is {} member?FederalRecipient(n,member):null;
                Order("repay","Pay outstanding grants","Transfer outstanding grants to the named local representative. Restore five trust.",R("arrears"),11,()=>
                {recipient!.Wealth+=R("arrears");Add("paid",R("arrears"));Set("arrears",0);Trust(5);},
                    R("arrears")==0?"No debt.":recipient==null?"The member needs a local recipient.":null);
                Order("withdraw","End the compact","Retain arrears. Ending the transfer costs six trust.",0,n.Treasury<s.Reserve+R("share")?10:0,()=>{Set("share",0);Set("autonomy",0);Set("variable",0);Set("vacant",0);Trust(-6);},R("share")==0?"No compact.":null);
                break;
            }
            case 32:
                b.Describe("Constitutional docket",$"Binding precedent {R("taxRuling")}   ·   Current tax {n.Tax:P0}   ·   Appeals {R("appeals")}\nPrecedent is binding until the bench hears an appeal.");
                b.Badge("Settled law",R("appeals")>=2 && R("writ")==0);
                if(R("writ")==1)b.Warn("Contempt order. Comply with the 20% ceiling or reverse the precedent.");
                Order("limit","Limit the taxing power","Establish a 20% ceiling in return for lower tax discontent.",6,n.Tax<=.2f?8:3,()=>Set("taxRuling",1),R("taxRuling")!=0?"Appeal first.":null);
                Order("defer","Defer to the treasury","Allow unrestricted fiscal policy. Increase public construction by 6%.",6,n.Tax>.2f?8:3,()=>Set("taxRuling",2),R("taxRuling")!=0?"Appeal first.":null);
                Order("appeal","Overturn the precedent","Reopen the docket. End contempt but lose 3 trust.",9,2,()=>{Add("appeals");Set("taxRuling",0);Set("writ",0);Trust(-3);},R("taxRuling")==0?"No precedent to appeal.":null);
                Order("comply","Accept the order","Lower taxes to 20% or less. End contempt.",0,15,()=>{SetTax(n.Id,Math.Min(n.Tax,.2f));Set("writ",0);},R("writ")==0?"No outstanding order.":null);
                break;
            case 33:
                b.Describe("Municipal works conference",$"Completed routes {R("roads")}   ·   Withdrawals {R("failed")}   ·   Delivery day {R("due")}\nRequire 45 loyalty and one newly completed road at the host.");
                b.Badge("Interlinked",R("roads")>=4);
                if(R("failed")>0)b.Warn("A host has withdrawn. Renegotiate the guarantee.");
                foreach(var town in VotingTowns(n).Take(6))
                    Order("host"+town.Id,"Invite "+town.Name, $"Build a new road within {45+age*5} m by day {Day+6+age} to earn +4% roadworks and five loyalty.",9,n.Computer && !n.ConstructionAutomation?0:7,
                        ()=>{Set("delegate",town.Id);Set("due",Day+6+age);Set("startId",State.NextId);Set("partnerTown",0);Set("advance",0);},R("due")>0?"An agreement is active.":null);
                Order("back","Advance local funding","Add eight host loyalty once per agreement.",4,R("due")>0 && CollectiveTown(n,R("delegate")) is {Loyalty:<45}?12:0,()=>{Set("advance",1);var host=State.Settlements[R("delegate")];host.Loyalty=Math.Min(100,host.Loyalty+8);},
                    R("due")==0 || R("advance")>0 || CollectiveTown(n,R("delegate"))==null?"Host a conference first.":null);
                Order("insure","Guarantee the agreement","Clear outstanding withdrawals and regain four trust.",8,10,()=>{Set("failed",0);Trust(4);},R("failed")==0?"No withdrawals.":null);
                break;
            case 34:
                b.Describe("House of confidence",$"Estimated support {Confidence(n)}%   ·   Confidence vote day {R("confidence")}   ·   Mandates won {R("survived")}\nA majority maintains the ministry. Defeat summons a leadership review the next day.");
                b.Badge("A durable majority",R("survived")>=3 && R("minority")==0);
                if(R("minority")>0)b.Warn("Minority ministry. Form a coalition and win confidence.");
                for(int i=0;i<8;i++)
                {
                    var interest=(PoliticalInterest)i;
                    if(c.Members[i]>0)Order("ally"+i,"Negotiate with "+interest,"Promise legislation within eight days to gain confidence votes.",0,8+Math.Min(7,c.Members[i]),
                        ()=>AllyInterest(n.Id,interest),s.Coalition>=0?"A coalition is already in force.":n.Leader==null?"A leader is required.":s.Parties?.Breach!=null&&Day<s.Parties.GraceEnd?"Resolve the broken agreement first.":null);
                }
                Order("confidence","Call confidence vote","Seek a binding mandate in two days. Wins improve parliamentary influence.",2,5,()=>Set("confidence",Day+2),R("confidence")>0?"Vote scheduled.":null);
                Order("whip","Whip the vote","Gain ten temporary points and lose two trust.",5,Confidence(n)<51?12:0,()=>{Add("whips",10);Trust(-2);},R("confidence")==0?"Call the vote first.":R("whips")>0?"The vote is already whipped.":null);
                break;
            case 35:
            {
                var pool=RepublicVolunteers(n).Where(x=>x.Id!=R("lastLot")).ToList();
                var senator=Competitor(n,R("senator"));
                b.Describe("The civic lot",$"Senator {senator?.PersonalName??"Vacant"}   ·   { (senator==null?"Awaiting draw":Interest(senator).ToString())}   ·   End day {R("term")}\nA serving senator can propose a programme based on their occupation.");
                b.Badge("Many voices",R("draws")>=5 && R("heard")>=3);
                if(R("draws")+R("handoffs")>R("heard")+R("pardons")+2)b.Warn("Residents distrust repeat draws. Hear the current senator’s proposal.");
                Order("draw","Draw a citizen",$"Draw a willing civilian outside the previous term for {6+age} days.",2,8,()=>{Set("senator",pool[RandomInt(n.Id*97+Day,pool.Count)].Id);Set("term",Day+6+age);Add("draws");},senator!=null||pool.Count==0?"Requires a vacancy and a resident.":null);
                Order("listen","Adopt the senator’s proposal","A 12% specialisation applies until the term ends. The senator gains happiness.",3,9,()=>{
                    Set("mandate",1+(int)Interest(senator!));Add("heard");senator!.Happiness=Math.Min(100,senator.Happiness+5);
                },senator==null||R("mandate")!=0?"Draw a new senator.":null);
                Order("dismiss","Excuse the senator","Clear the current mandate. Lose four trust.",0,0,()=>{Set("lastLot",R("senator"));Set("mandate",0);Set("senator",0);Trust(-4);},senator==null?"No senator in office.":null);
                break;
            }
        }
        AssemblyOptions(n,b,age);
        CivicMandates(n,b,age);
    }
}

public sealed partial class NationPolicy
{
    private static void AssemblyEffects(SeatState s,Action<E,float> change)
    {
        int V(string key)=>s.Read(key);
        if(V("rcRisk")>0)change(E.Influence,-.08f);
        if(V("rcAid")>0)change(s.Number switch{26=>E.CivicBuilding,27=>E.Trade,32=>E.Influence,_=>E.Recovery},.09f);
        switch(s.Number)
        {
            case 26:change(E.Housebuilding,.04f*V("homes"));change(E.Industry,.04f*V("yards"));change(E.Trade,.04f*V("market"));break;
            case 27:change(E.Construction,.03f*Math.Max(0,V("compact")));change(E.Trade,-.03f*Math.Min(0,V("compact")));change(E.Influence,.02f*Math.Min(8,V("accords")));break;
            case 28:if(V("act")>0)change(V("act")==1?E.Housebuilding:E.Training,.1f);break;
            case 29:change(E.Recovery,.05f*Math.Min(4,V("clinics")));change(E.Repairs,.04f*Math.Min(5,V("teams")));break;
            case 30:if(V("binding")>0){change(E.Housebuilding,V("binding")==1?.15f:-.05f);change(E.Training,V("binding")==2?.15f:-.05f);}break;
            case 31:if(V("share")>0 && V("autonomy")>0){change(E.Trade,V("autonomy")==1?-.06f:.08f);change(E.Happiness,V("autonomy")==1?2:-2);}break;
            case 32:if(V("taxRuling")==1)change(E.TaxDiscontent,V("writ")==0?-.15f:.1f);else if(V("taxRuling")==2)change(E.CivicBuilding,.06f);break;
            case 33:change(E.Roadworks,.04f*Math.Min(5,V("roads")));break;
            case 34:change(E.Influence,.04f*Math.Min(5,V("survived"))-.08f*V("minority"));break;
            case 35:
                E[] effects=[E.Housebuilding,E.Trade,E.Research,E.Training,E.Influence,E.Storage,E.Roadworks,E.Industry];
                if(V("mandate") is >=1 and <=8)change(effects[V("mandate")-1],.12f);
                break;
        }
    }
}
