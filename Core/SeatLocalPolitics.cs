using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void FleetBallotPrize(Vessel raider,Vessel prize,Citizen[] sailors)
    {
        var n=State.Nations[raider.Nation];
        var s=n.Seat;
        if(s.Number!=49 || s.Read("flag")!=raider.Id || s.Read("commission")<Day || prize.Hold.Sum()<=.001f ||
            prize.Nation!=n.Id || prize.Id==s.Read("lastPrize"))return;
        var eligible=sailors.Where(x=>CanServe(x,n.Id) && (x.Embarked==raider.Id || x.Embarked==prize.Id)).DistinctBy(x=>x.Id).ToArray();
        if(eligible.Length==0)return;
        // A mutual-aid vote pays from the pre-funded purse. Captured freight
        // remains on the new ship, with no duplicate credit at the port.
        int fund=s.Read("purse");
        var beneficiaries=s.Read("shares")==1?eligible:eligible.Where(c=>c.Embarked==prize.Id).ToArray();
        int coins=beneficiaries.Length==0?0:Math.Min(3,fund/beneficiaries.Length);
        foreach(var member in beneficiaries)member.Wealth+=coins;
        s.Add("purse",-coins*beneficiaries.Length);
        s.Add("captures",1);s.Set("lastPrize",prize.Id);
        if(coins>0)s.Add("distributed",coins*beneficiaries.Length);
        Minute(n,"Prize vote",$"Capture #{prize.Id}. Paid {coins} gold to each of {beneficiaries.Length} sailors. All cargo stays aboard.",coins>0?3:-2);
    }

    private void LocalDay(Nation n)
    {
        var s=n.Seat;
        int age=CollectiveEra(n);
        bool pending=s.Read("rcDays")>0;
        RepublicReview(n);
        int V(string key)=>s.Read(key);
        void Set(string key,int value)=>s.Set(key,value);
        void Trust(int change)=>s.Trust=Math.Clamp(s.Trust+change,0,100);
        void Side(int bloc,int points)
        {
            if ((uint)bloc<8)s.Relations[bloc]=Math.Clamp(s.Relations[bloc]+points,-30,30);
        }
        switch(s.Number)
        {
            case 46:
                if(pending)
                {
                    var baseSite=CollectiveSite(n,V("forest"));
                    bool healthy=baseSite!=null && Terrain.NearDeposit(baseSite.Position,DepositKind.Forest,30) &&
                        V("budget")>0 && V("reserveDays")>0 && n.Production[(int)Resource.Wood]<=V("cutLimit");
                    if(!healthy)RepublicOutcome(n,false,"groves","The monitoring office, funding or timber ceiling lapsed.");
                    else if(V("rcDays")==0)RepublicOutcome(n,true,"groves","A woodland at the edge of town met its three-day conservation target.");
                }
                if(V("reserveDays")==0)break;
                if(V("budget")<=0){s.Add("clearance",1);Trust(-2);break;}
                s.Add("reserveDays",-1);s.Add("budget",-1);s.Add("protectedDays",1);
                if(V("reserveDays")==0)Minute(n,"Conservation term","The voters’ full commitment was honoured.",4);
                break;
            case 47 when V("compact")>0:
                int failures=(n.MealCoverage<.95f?1:0)+(s.Census.Unhoused>0?1:0)+
                    (n.MissedPay is {Count:>0} || EffectiveWageTax(n.Id)>(V("compact")==1?.14f:.21f)?1:0);
                bool delivered=failures==0;
                if(failures>0 && V("fund")>0){s.Add("fund",-1);failures--;}
                Set("breaches",Math.Clamp(V("breaches")+failures-(failures==0?1:0),0,10));
                if(delivered)s.Add("kept",1);
                else Trust(-failures);
                break;
            case 48 when V("delegate")!=0:
                if(!State.Citizens.TryGetValue(V("delegate"),out var rep)||!CanServe(rep,n.Id)||rep.Workplace!=V("works") || rep.Embarked!=0 || rep.WorkOrder==WorkerOrder.Build || rep.AgentMission!=0 ||
                    !State.Buildings.TryGetValue(V("works"),out var plant)||plant.Nation!=n.Id||!SiteOperational(plant))
                {Set("delegate",0);Set("seats",0);Minute(n,"Works council","The workplace lost its elected delegate.",-2);}
                else if(Day>=V("renewal")){Set("delegate",0);Set("seats",0);}
                else if(Day%3==0) Side((int)Interest(rep),V("seats"));
                break;
            case 49 when V("flag")>0:
                var ship=State.Vessels.GetValueOrDefault(V("flag"));
                if(ship!=null && ship.Nation==n.Id && ship.Health>0 && V("commission")>=Day)break;
                if(ship!=null && ship.Nation==n.Id && V("wasTaking")==0)ship.TakePrizes=false;
                if(V("captures")==V("atSea")){Trust(-4);s.Add("failedVoyages",1);}
                Set("flag",0);
                break;
            case 50 when V("settlement")>0:
                if(CollectiveTown(n,V("settlement")) is not {} town || town.Capital)
                {Set("settlement",0);Set("seats",0);break;}
                int qualified=town.Residents>=5?1+(int)town.Tier:0;
                if(qualified>0 && V("promised")>0 && town.ResidentsEmployed>=V("jobs"))
                {town.Loyalty=Math.Min(100,town.Loyalty+3+age);s.Add("delivered",V("promised"));Set("promised",0);}
                if(qualified>V("seats"))Minute(n,"Representation",$"{town.Name} earned {qualified} frontier seats.",3);
                Set("seats",qualified);
                if(qualified>0)Side((int)PoliticalInterest.Regional,qualified);
                else if(Day-V("chartered")>6+age)Trust(-1);
                break;
            case 51:
                if((V("relay")>0||V("prepaid")>0) && Day%4==0)
                {
                    int owed=Math.Max(0,V("relay")-V("prepaid"));
                    Set("prepaid",0);
                    if(owed==0) s.Add("settled",1);
                    else if(n.Treasury>=s.Reserve+owed)n.Spend(Resource.Gold,owed);
                    else{s.Add("relay",-1);s.Add("outages",1);}
                }
                Set("online",Math.Min(V("relay"),RepublicCapacity(n,age,out _)));
                if(V("returns")>0 && Day>=V("returns"))
                {
                    bool carried=V("remoteYes")*2>V("remoteTotal") && V("online")>0 && V("online")>=V("links");
                    if(V("online")<V("links"))s.Add("outages",1);
                    if(carried){s.Add("passed",1);Side(V("channel"),9);}
                    Set("returns",0);
                    Minute(n,"Remote vote",carried?"The remote caucus received a mandate.":"The poll failed to return a majority or lost its link.",carried?3:-3);
                }
                break;
            case 52 when V("bill")>0:
                if(s.Statutes.ContainsKey(V("bill"))){Set("bill",0);Minute(n,"Initiative overtaken","The legislature enacted the measure through its own procedure.");}
                else if(Day>V("deadline")){Set("bill",0);s.Add("lapsed",1);Trust(-3);}
                break;
            case 53 when V("host")>0:
                if(Day-V("meeting")>5+age+V("grace") && V("accord")>0)s.Add("accord",-1);
                break;
            case 54:
                if(V("mandate")!=n.Leader?.Sequence){Set("mandate",n.Leader?.Sequence??0);Set("signers",0);Set("heard",0);}
                int total=0,dissent=0;
                var heard=V("heard")>0?Enumerable.Range(0,Math.Min(12,V("heard"))).Select(i=>V("listener"+i)).ToHashSet():null;
                foreach(var voter in ReviewRoster(n.Id))
                {
                    if(!CanServe(voter,n.Id))continue;
                    total++;
                    if(RecallDissent(n,voter) && heard?.Contains(voter.Id)!=true)dissent++;
                }

                Set("signers",dissent);Set("voters",total);
                if(dissent*2>total && n.Leader is {} incumbent && Day>incumbent.SinceDay+1 && V("recalledTerm")!=incumbent.Sequence)
                {
                    n.Leader=incumbent with {NextDay=Day+1};
                    Set("signers",0);Set("recalledTerm",incumbent.Sequence);s.Add("recalls",1);
                    Minute(n,"Binding recall",$"{dissent} of {total} petitioners demanded an early election.",-3);
                }
                break;
            case 55 when V("deal")!=0:
                int a=V("blocA"),b=V("blocB");
                if((uint)a>=8 || (uint)b>=8 || s.Census.Members[a]==0 || s.Census.Members[b]==0 ||
                    V("balance") is < -2 or > 2)
                {Set("deal",0);s.Add("collapses",1);Minute(n,"Walkout","A caucus left the commonwealth agreement.",-6);break;}
                Side(a,2);Side(b,2);
                if(Day>=V("treatyEnd"))
                {
                    bool both=V("left")>0 && V("right")>0;
                    if(both)
                    {
                        s.Add("accords",1);
                        if(V("programme")>0 && s.Statutes.ContainsKey(V("programme")))
                        {s.Legitimacy=Math.Min(100,s.Legitimacy+4+age);s.Add("platforms",1);}
                    }
                    else s.Add("collapses",1);
                    Set("deal",0);
                    Minute(n,"Coalition review",both?"Both sides received concessions.":"One side left without a concession.",both?6:-6);
                }
                break;
        }
    }

    private void LocalBoard(Nation n,SeatBoard b)
    {
        var s=n.Seat;var c=s.Census;
        int age=CollectiveEra(n);
        int V(string key)=>s.Read(key);
        void Set(string key,int value)=>s.Set(key,value);
        void Add(string key,int amount=1)=>s.Add(key,amount);
        void Trust(int change)=>s.Trust=Math.Clamp(s.Trust+change,0,100);
        void Leg(int change)=>s.Legitimacy=Math.Clamp(s.Legitimacy+change,0,100);
        void Title(string title,string details,string goal,bool won,string? warning=null)
        {
            b.Describe(title,details);b.Badge(goal,won);
            if(warning!=null)b.Warn(warning);
        }
        void Offer(string id,string label,string text,int cost,int priority,Action apply,string? blocked=null)
            =>b.Offer(id,label,text,cost,blocked,priority,()=>{apply();return text;});
        bool Available(Settlement t)=>t.Nation==n.Id && t.AbandonedDay==null && t.OccupyingNation==null;
        switch(s.Number)
        {
            case 46:
            {
                int yes=0,total=0;
                foreach(var person in ReviewRoster(n.Id))
                {
                    if(!CanServe(person,n.Id))continue;
                    total++;
                    if(person.Happiness+V("campaign")*10+(Interest(person) is PoliticalInterest.Regional or PoliticalInterest.Scholarship?12:0)
                        -person.Hunger-(person.Home==0?12:0)>=58)yes++;
                }
                Title("Conservation referendum",$"{yes} of {total} adults favour protection. Housing, hunger and public hearings affect the vote.\nDays left {V("reserveDays")} · prepaid days {V("budget")} · completed {V("protectedDays")}",
                    "A protected generation",V("protectedDays")>=24,V("reserveDays")>0 && V("budget")==0?"The conservation budget has run out. Fund the commitment.":null);
                Offer("reserve","Call the referendum","A strict majority sets an eight-day pledge. Funded days improve harvest by 10% but cut timber by 12%.",4,8,
                    ()=>{Set("compensation",0);Set("reserveDays",8);Set("campaign",0);Add("budget",3);},V("reserveDays")>0?"Commitment active.":yes*2<=total?"Needs an adult majority.":null);
                Offer("hear","Hold conservation hearings","Increase voter willingness by 10 points for this poll.",3,yes*2<=total?9:0,()=>Add("campaign"),V("campaign")>=4?"All hearings held.":null);
                Offer("budget","Prepay five days","Protect the reserve from an interruption in cash flow.",7,10,()=>Add("budget",5),V("budget")>=V("reserveDays")?"No outstanding obligation.":null);
                Offer("logging","End protection early","Release timber production immediately. Lose eight trust and all prepaid days.",0,0,()=>{Set("reserveDays",0);Set("budget",0);Trust(-8);},V("reserveDays")==0?"No pledge.":null);
                break;
            }
            case 47:
                Title("Negotiated social contract",$"Unhoused {c.Unhoused} · meals {n.MealCoverage:P0} · effective wage tax {EffectiveWageTax(n.Id):P0}\nContract {V("compact")} · safeguards {V("fund")} · breaches {V("breaches")} · kept days {V("kept")}",
                    "Security for every family",V("kept")>=12 && V("breaches")==0,V("breaches")>=4?"Broken guarantees undermine the contract. Reduce taxes and restore food and housing.":null);
                foreach(int pact in new[]{1,2})
                    Offer("social"+pact,pact==1?"Workers’ pact":"Minimum guarantees",
                        $"Keep everyone housed and fed, pay wages and keep taxes at {(pact==1?14:21)}% or less. Happiness +{(pact==1?4:2)} before breaches.",
                        pact==1?7:3,n.Tax<=.14f?pact==1?9:2:pact==2?9:1,()=>Set("compact",pact),V("compact")==pact?"Already agreed.":null);
                Offer("bond","Fund three safeguards","Soften one political penalty per safeguard. Only real provision counts toward kept days.",8,V("breaches")>0?12:2,()=>Set("fund",Math.Min(3,V("fund")+3)),V("fund")>0?"Already protected.":null);
                Offer("renegotiate","Renegotiate after a breach","Suspend the pact and clear breaches at a cost of four legitimacy.",0,4,()=>{Set("compact",0);Set("breaches",0);Leg(-4);},V("breaches")==0?"No breach.":null);
                break;
            case 48:
            {
                Title("Employee delegation",$"Representative #{V("delegate")} · workplace #{V("works")} · seats {V("seats")} · ballots held {V("terms")}\nEach pair of participating employees earns another seat. The delegate must remain employed.",
                    "Workplace democracy",V("seats")>=2 && V("terms")>=2,V("terms")>0 && V("delegate")==0?"The mandate expired or lost its workplace. Elect a successor.":null);
                Offer("organise","Open a works register",$"Enable worker ballots in staffed enterprises for {8+age} days.",3,7,()=>Set("register",Day+8+age),V("register")>=Day?"Register open.":null);
                Offer("dues","Fund paid meeting time",$"{2+age} additional employees may participate during their shift.",4,5,()=>Set("dues",2+age),V("dues")>0?"Meeting time funded.":null);
                Offer("returnSeat","Recall the delegate","Give up current seats to call another ballot.",0,0,()=>{Set("delegate",0);Set("seats",0);},V("delegate")==0?"No sitting delegate.":null);
                var groups=ReviewRoster(n.Id).Where(p=>CanServe(p,n.Id) && p.Workplace>0 && p.Embarked==0 && p.AgentMission==0 && p.WorkOrder!=WorkerOrder.Build)
                    .GroupBy(p=>p.Workplace).OrderByDescending(g=>g.Count()).ThenBy(g=>g.Key);
                int shown=0;
                foreach(var g in groups)
                {
                    if(!State.Buildings.TryGetValue(g.Key,out var plant)||plant.Nation!=n.Id||!SiteOperational(plant))continue;
                    var voters=g.Where(p=>p.Happiness>=50 && p.Hunger<20).Concat(g.Where(p=>p.Happiness<50||p.Hunger>=20).Take(V("dues"))).ToArray();
                    if(voters.Length==0)continue;
                    var winner=Ballot(voters.OrderByDescending(p=>p.Happiness).ThenBy(p=>p.Id).Take(5),voters);
                    int seats=Math.Min(5,1+(voters.Length-1)/2);
                    Offer("works"+plant.Id,$"{Rules.Buildings[plant.Kind].Name} #{plant.Id} · elect {winner.PersonalName}",
                        $"{voters.Length}/{g.Count()} workers voting. {seats} seats for six days, each adds 3% industrial output.",0,12+seats,
                        ()=>{Set("delegate",winner.Id);Set("works",plant.Id);Set("seats",seats);Set("renewal",Day+6);Set("dues",0);Add("terms");},
                        V("delegate")!=0?"Recall the existing delegate.":V("register")<Day?"Open a register first.":null);
                    if(++shown>=6)break;
                }
                break;
            }
            case 49:
            {
                Title("National articles of voyage",$"Prize purse {V("purse")} gold · captures {V("captures")} · paid to sailors {V("distributed")}\nShip #{V("flag")} · through day {V("commission")}. Commission a crewed warship in Fleet. Cargo must still be unloaded.",
                    "Every hand paid",V("distributed")>=12,V("failedVoyages")>0?"An expedition returned without prizes. Hold a review before a fresh commission.":null);
                Offer("purse","Endow the prize purse","Move 12 treasury gold into the crew’s restricted purse.",12,V("purse")<12?8:1,()=>Add("purse",12),V("purse")>36?"Purse full.":null);
                Offer("refund","Return six gold","Return unspent gold while no ship is commissioned. Lose two trust.",0,0,()=>{Add("purse",-6);n.Store(Resource.Gold,6,float.PositiveInfinity);Trust(-2);},V("purse")<6||V("flag")>0?"Six free coins required.":null);
                Offer("inquest","Review a failed voyage","Settle the crew’s objections and restore authority to vote.",5,20,()=>Set("failedVoyages",0),V("failedVoyages")==0?"No outstanding loss.":null);
                foreach(var vessel in State.Vessels.Values.Where(v=>v.Nation==n.Id && v.Kind==VesselKind.Warship && v.Health>0).Take(6))
                {
                    var crew=LivingCrew(vessel);
                    foreach(int method in new[]{1,2})
                    {
                        int votes=crew.Count(p=>p.Happiness+(method==1?10:p.ServiceDays/2)>=55);
                        int needed=Rules.Vessels[VesselKind.CargoShip].Crew+Math.Max(1,(Rules.Vessels[vessel.Kind].Crew+1)/2);
                        Offer($"articles{vessel.Id}-{method}",$"Ship #{vessel.Id} · {(method==1?"All hands":"Prize crew only")}",
                            $"{votes}/{crew.Length} in favour. {8+age} days of boarding rights. Divide up to three purse coins per eligible sailor on a laden capture.",
                            0,12+votes,()=>{Set("flag",vessel.Id);Set("commission",Day+7+age);Set("wasTaking",vessel.TakePrizes?1:0);Set("shares",method);Set("atSea",V("captures"));vessel.TakePrizes=true;},
                            V("flag")!=0||V("failedVoyages")>0?"Review the last commission first.":crew.Length<needed?"Insufficient crew to board.":votes*2<=crew.Length?"A crew majority must approve.":V("purse")<crew.Length?"Endow the purse first.":null);
                    }
                }
                break;
            }
            case 50:
            {
                Title("Frontier representation",$"Chartered district #{V("settlement")} · delegates {V("seats")} · settlement grants {V("grants")}\nFive residents earn the first seat. Each new settlement tier adds one. Seats improve road building and regional support.",
                    "A city with a voice",V("seats")>=4,V("settlement")>0 && V("seats")==0 && Day-V("chartered")>6+age?"The district is too small. Build homes and attract residents.":null);
                Offer("grant","Prepare settlement grants","Set aside a local housing grant for the next charter. Each grant speeds new houses by 3%.",7,6,()=>Add("grants"),V("grants")>=3?"All grants prepared.":null);
                Offer("rescind","Centralise the chamber","Withdraw frontier delegates and recover three legitimacy at a cost of six trust.",0,0,()=>{Set("settlement",0);Set("seats",0);Trust(-6);Leg(3);},V("settlement")==0?"No charter.":null);
                Offer("route","Prioritise access","Turn a grant into five days of faster roads.",0,3,()=>{Add("grants",-1);Set("roads",Day+5);},V("grants")==0||V("roads")>Day?"Prepare an unused grant.":null);
                foreach(var place in State.Settlements.Values.Where(t=>Available(t)&&!t.Capital).OrderByDescending(t=>t.FoundedDay).Take(8))
                    Offer("front"+place.Id,"Charter "+place.Name,$"{place.Residents} residents · {place.Tier}. Set a target of two spare beds per grant and recognise its delegation tomorrow.",4,12+(int)place.Tier,
                        ()=>{Set("settlement",place.Id);Set("chartered",Day);Set("seats",0);place.SpareBedTarget=Math.Max(place.SpareBedTarget,2*V("grants"));Set("promised",V("grants"));Set("jobs",2+V("grants"));Set("grants",0);},
                        place.Id==V("settlement")?"Already represented.":null);
                break;
            }
            case 51:
            {
                int maximum=RepublicCapacity(n,age,out int offices);
                int speed=Math.Min(maximum,V("relay"));
                Title("Remote assembly",$"Relay links {V("relay")}/{maximum} · {offices} service points · next return day {V("returns")} · carried {V("passed")}\nEvery fourth day each relay needs one gold above reserve. Staff civic offices, printing houses or computing centres to expand coverage.",
                    "Connected electorate",V("passed")>=4 && speed>=3,V("outages")>0?"Unpaid links went offline. Restore the network.":null);
                Offer("relay","Connect another relay","Reduce the next polling delay by one day. Repair one outage.",7,8,()=>{Add("relay");Set("online",Math.Min(maximum,V("relay")));Set("outages",Math.Max(0,V("outages")-1));},V("relay")>=maximum?"Develop communication infrastructure first.":null);
                Offer("decommission","Retire a relay","Reduce future upkeep but slow the next poll.",0,0,()=>{Add("relay",-1);Set("online",Math.Min(maximum,V("relay")));},V("relay")==0?"No links.":null);
                Offer("backup","Underwrite the network","Clear outage concerns and restore two trust.",4,10,()=>{Set("outages",0);Trust(2);},V("outages")==0?"No outages.":null);
                var support = new int[8];
                var eligible = new int[8];
                foreach(var voter in ReviewRoster(n.Id))
                {
                    if(!CanServe(voter,n.Id))continue;
                    int bloc=(int)Interest(voter);
                    eligible[bloc]++;
                    if(voter.Happiness-voter.Hunger+speed*2+age>=55)support[bloc]++;
                }
                foreach(int i in Enumerable.Range(0,8).Where(i=>eligible[i]>0))
                {
                    int yes=support[i];
                    Offer("remote"+i,"Consult "+(PoliticalInterest)i,$"Support {yes}/{eligible[i]} from members’ happiness, hunger and coverage. Return in {6-speed} days. A majority earns 9 caucus support and three trust.",1,11,
                        ()=>{Set("links",speed);Set("channel",i);Set("remoteYes",yes);Set("remoteTotal",eligible[i]);Set("returns",Day+6-speed);},speed==0?"Build a relay.":V("returns")>0?"A poll is in transit.":null);
                }
                break;
            }
            case 52:
            {
                int id=V("bill");
                var current=SeatLaw.Book.GetValueOrDefault(id);
                Title("Popular initiative register",$"{current?.Name??"No active petition"} · {V("signatures")} signatures · deadline day {V("deadline")} · enacted {V("won")}\nGather endorsements from adult residents. A third of the electorate puts a proposal on the floor. Ratification still requires normal funding and a majority.",
                    "From street to statute",V("won")>=3,V("lapsed")>0?"An initiative lapsed. Reopen the register with a public hearing.":null);
                foreach(int code in new[]{11,23,41,51,71})
                {
                    var law=SeatLaw.Book[code];
                    Offer("petition"+code,"Petition for "+law.Name,$"{law.Supporter} backs it. {law.Description}. Opens a {7+age}-day campaign.",2,4+c.Members[(int)law.Supporter],
                        ()=>{Set("extension",0);Set("sponsorDay",0);Set("bill",code);Set("deadline",Day+7+age);Set("signatures",0);Set("petitionThreshold",0);Set("lapsed",0);Set("canvass",0);},
                        current!=null?"A petition is active.":s.Statutes.ContainsKey(code)?"Already in force.":null);
                }
                if(current==null)break;
                int signed=0,total=0;
                foreach(var person in ReviewRoster(n.Id))
                {
                    if(!CanServe(person,n.Id))continue;
                    total++;
                    if(Interest(person)==current.Supporter || person.Happiness+V("canvass")*10-person.Hunger>=65)signed++;
                }
                Offer("gather","Gather signatures",$"{signed}/{total} residents currently support this bill. Record each eligible adult once. The next hearing adds ten willingness points.",3,10,
                    ()=>{Set("signatures",signed);Add("canvass");
                        if(3*signed>=total && V("petitionThreshold")==0)
                        {Set("petitionThreshold",1);CollectiveSide(s,current.Supporter,8);}},
                    total==0 || V("canvass")>=4?"No eligible signers or hearing limit reached.":null);
                var division=PredictAct(n.Id,id);
                Offer("initiative","Submit for ratification",$"{division.Gold} gold paid by the legislature. {division.Forecast}",0,n.Treasury-division.Gold>=s.Reserve?16:0,
                    ()=>{if(RatifyAct(n.Id,id,false)==null){Set("bill",0);Add("won");Trust(4);}},Math.Min(V("signatures"),signed)*3<Math.Max(1,total)?"More signatures required.":division.Block);
                Offer("withdraw","Withdraw the bill","Close the campaign at a cost of two trust.",0,0,()=>{Set("bill",0);Trust(-2);});
                break;
            }
            case 53:
            {
                var towns=State.Settlements.Values.Where(Available).OrderBy(t=>t.Id).ToArray();
                int index=Array.FindIndex(towns,t=>t.Id==V("host"));
                var next=towns.Length>0?towns[(index+1)%towns.Length]:null;
                Title("Circuit of town meetings",$"Next host · {next?.Name??"No available host"} · completed rotations {V("rotations")} · accord {V("accord")}\nMeet in settlement order. New hosts earn two accord. A gap beyond {5+age+V("grace")} days costs one accord per day.",
                    "A full circuit",V("rotations")>=3 && V("accord")>=4,V("host")>0 && V("accord")==0?"The federation has drifted apart. Convene a town meeting.":null);
                Offer("meeting","Convene at "+(next?.Name??"the next town"),"Meet the local governor and raise local loyalty by three. Returning to the same host yields one accord.",5,
                    Day-V("meeting")>=3?10:4,()=>{
                        if(next==null)return;
                        bool rotated=V("host")!=0 && V("host")!=next.Id;
                        if(rotated)Add("rotations");
                        Set("previousHost",V("host"));
                        Set("accord",Math.Min(6,V("accord")+(rotated?2:1)));
                        Set("meeting",Day);Set("grace",0);Set("host",next.Id);next.Loyalty=Math.Min(100,next.Loyalty+3);
                    },next==null?"No free host.":V("meeting")>0 && Day-V("meeting")<2?"Delegates are travelling.":null);
                Offer("resolutions","Adopt local resolutions","Spend two accord to gain five trust and five legitimacy.",0,V("accord")>=5?14:3,
                    ()=>{Add("accord",-2);Trust(5);Leg(5);},V("accord")<2?"Needs two accord.":null);
                Offer("postpone","Fund couriers","Buy three days of grace before the next meeting without adding accord.",3,1,()=>Set("grace",3),V("host")==0 || V("grace")>0?"Once between meetings.":null);
                break;
            }
            case 54:
            {
                int voters=s.Read("voters",c.Adults);
                int needed=Math.Max(1,voters/3+1);
                Title("Mid-term recall petitions",$"Petitioners {V("signers")}/{voters} · hearing threshold {needed} · successful recalls {V("recalls")}\nHunger, housing and approval affect signatures. An absolute majority after the first two days forces an early election.",
                    "Confidence restored",V("hearings")>=2 && V("signers")==0 && n.Ministry.Approval>=65,
                    V("signers")>=needed?"The threshold for an early hearing has been reached.":null);
                int heard=V("mandate")==n.Leader?.Sequence?Math.Min(V("heard"),12):0;
                var petitioners=Trials(n).Where(p=>RecallDissent(n,p) && Enumerable.Range(0,heard).All(i=>V("listener"+i)!=p.Id)).Take(Math.Min(2+age,12-heard)).ToArray();
                Offer("audience","Receive the petitioners",$"{string.Join(", ",petitioners.Select(p=>p.PersonalName))} · Hear each actual dissenter once this term and raise trust by two.",4,8,
                    ()=>{Set("mandate",n.Leader?.Sequence??0);Set("heard",heard);foreach(var p in petitioners){Set("listener"+V("heard"),p.Id);Add("heard");}Add("hearings");Trust(2);},
                    petitioners.Length==0?"No unrepresented petitioners available.":null);
                Offer("refer","Refer to the electorate","Schedule a binding election tomorrow and clear the petition.",0,13,()=>{
                    n.Leader=n.Leader! with {NextDay=Day+1};Set("recalledTerm",n.Leader.Sequence);Set("signers",0);Add("recalls");
                },V("signers")<needed || V("recalledTerm")==n.Leader?.Sequence?"Insufficient signatures or term already recalled.":null);
                Offer("publish","Publish a confidence report","Reveal grievances publicly. Gain three trust but lose two legitimacy.",0,s.Trust<45?9:1,()=>{Trust(3);Leg(-2);});
                break;
            }
            case 55:
            {
                int a=Math.Clamp(V("blocA"),0,7),d=Math.Clamp(V("blocB"),0,7);
                bool active=V("deal")!=0;
                var groups=Enumerable.Range(0,8).Where(i=>c.Members[i]>0).OrderByDescending(i=>c.Members[i]).ToArray();
                string sides=active?$"{(PoliticalInterest)a} and {(PoliticalInterest)d} · expires day {V("treatyEnd")}":"No agreement";
                Title("Bargaining across the aisle",$"{sides} · balance {V("balance")} · kept agreements {V("accords")}\nGive each side at least one concession in six days. A balance beyond ±2 or loss of representation dissolves the agreement.",
                    "Two durable compromises",V("accords")>=2,V("collapses")>0?"A faction walked out. Restore confidence with a new agreement.":null);
                Offer("congress","Convene an open congress","Raise every represented bloc’s relations by four. Hear which new workplaces would broaden representation.",4,groups.Length<2 && s.Trust<60?7:1,()=>{
                    foreach(int bloc in groups)s.Relations[bloc]=Math.Min(30,s.Relations[bloc]+4);
                    Trust(1);
                });
                foreach(int partner in groups.Skip(1))
                {
                    int senior=groups[0];
                    Offer("pact"+partner,$"{(PoliticalInterest)senior} + {(PoliticalInterest)partner}","Gain two relations per day with both caucuses. Six trust if each receives at least one concession.",5,9,()=>{
                        Set("blocA",senior);Set("blocB",partner);Set("balance",0);Set("left",0);Set("right",0);Set("deal",1);Set("treatyEnd",Day+6);Set("programme",0);Set("collapses",0);
                    },active?"Agreement in force.":null);
                }
                Offer("largest","Back the largest caucus","Add one to the balance. Improve its legislative support by six at the expense of the partner.",2,V("balance")<=0?8:1,
                    ()=>{Add("balance");Add("left");s.Relations[a]=Math.Min(30,s.Relations[a]+6);s.Relations[d]=Math.Max(-30,s.Relations[d]-3);},active?null:"Two represented groups required. Employ people in different sectors.");
                Offer("minority","Guarantee the partner’s programme","Subtract one from the balance. Improve its support by six at the expense of the larger bloc.",2,V("balance")>0?8:1,
                    ()=>{Add("balance",-1);Add("right");s.Relations[d]=Math.Min(30,s.Relations[d]+6);s.Relations[a]=Math.Max(-30,s.Relations[a]-3);},active?null:"No coalition partner.");
                break;
            }
        }
        LocalOptions(n,b,age);
        DistrictMandates(n,b,age);
    }
}

public sealed partial class NationPolicy
{
    internal static void LocalEffects(SeatState s,Action<NationEffect,float> change)
    {
        int V(string key)=>s.Read(key);
        switch(s.Number)
        {
            case 46:
                if(V("reserveDays")>0 && V("budget")>0){change(E.Harvest,.10f);change(E.Timber,-.12f);}
                if(V("rcAid")>0)change(E.Influence,.09f);
                if(V("rcRisk")>0)change(E.Influence,-.09f);
                break;
            case 47 when V("compact")>0:change(E.Happiness,(V("compact")==1?4:2)-V("breaches"));break;
            case 48:change(E.Industry,.03f*V("seats"));break;
            case 49 when V("flag")>0:change(E.Sailing,.07f);break;
            case 50:change(E.Roadworks,.04f*V("seats")+(V("roads")>s.Reviewed?.12f:0));change(E.Housebuilding,.03f*V("grants"));break;
            case 51:change(E.Research,.015f*s.Read("online",V("relay")));break;
            case 52:change(E.Influence,.02f*Math.Min(5,V("won")));break;
            case 53:change(E.CivicBuilding,.025f*V("accord"));break;
            case 54:change(E.TaxDiscontent,.02f*Math.Min(8,V("signers")));break;
            case 55 when V("deal")!=0:change(E.Trade,.08f);change(E.Happiness,-Math.Abs(V("balance")));break;
        }
    }
}
