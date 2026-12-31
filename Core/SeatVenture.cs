using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void VentureBoard(Nation n,SeatBoard b)=>Venture(n,b);
    private void VentureDay(Nation n)=>Venture(n,null);
    private void Venture(Nation n,SeatBoard? board)
    {
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        void Set(string key,int value)=>s.Set(key,value);
        void Add(string key,int value=1)=>s.Add(key,value);
        void Cool(string key){if(V(key)>0)Add(key,-1);}
        int stage=CurrentAge(n.Id) switch {0=>2,<=3=>0,<=7=>1,<=10=>2,<=13=>3,_=>4};
        bool Stock(Resource r,int qty)=>CanPayNearby(n.Id,new(){[r]=qty},n.Capital);
        void Pay(Resource r,int qty)=>SpendNear(n.Id,r,qty,n.Capital);
        void Head(string name,string detail,string goal,bool complete,string? crisis=null)
        {
            board!.Describe(name,$"{n.Leader?.Name} · {detail}");
            board.Badge(goal,complete);
            if(crisis!=null)board.Warn(crisis);
        }
        void Act(string id,string label,string info,int price,int priority,string? reason,Action commit)=>
            board!.Offer(id,label,info,price,reason,priority,()=>{commit();return info;});
        Building? Site(int id)=>InstitutionSite(n,id);
        IEnumerable<Building> Sites()=>ReviewSites(n.Id).Where(x=>Site(x.Id)!=null);
        List<Citizen>? residents=null;
        List<Citizen> People()=>residents??=Trials(n);
        // Private sales can only draw from discretionary funds. Full treasuries stop transfers.
        bool Room(int price)=>Storage(n.Id,Resource.Gold)-n.Treasury>=price;
        Citizen? Buyer(int price)=>People().Where(x=>x.Wealth>=price+4 && x.Hunger<24 && x.Happiness>=50 && CareReceiver(n,x)).MaxBy(x=>x.Wealth);
        void Sell(Citizen customer,int price)
        {
            customer.Wealth-=n.Store(Resource.Gold,price,Storage(n.Id,Resource.Gold));
            customer.Happiness=Math.Min(100,customer.Happiness+3);
        }
        switch(s.Number)
        {
            case 215:
            {
                if(board==null)
                {
                    Cool("embargo");
                    if(V("pieces")>0 && Day>V("vintage")+6){Add("pieces",-1);Add("stale");Set("vintage",Day);}
                    break;
                }
                int price=3+Math.Min(4,V("prestige"));
                var buyer=Buyer(price);
                Head("Limited editions",$"Stock {V("pieces")}/4 · prestige {V("prestige")} · releases {V("sales")} · embargo {V("embargo")} days\nSmall batches fetch higher prices. A finished piece goes out of fashion after six unsold days. Buyers retain four gold for necessities.",
                    "Sell four exclusive editions",V("prestige")>=4,V("stale")>=2?"Old collections are crowding the market.":null);
                Act("atelier","Open an atelier","Hire artisans for a run of six pieces.",6,14,V("run")>0?"Commission still active.":null,()=>Set("run",6));
                Act("carve","Carve a limited piece","Use two local wood and one commission. A new design refreshes the collection.",0,V("pieces")<2?11:0,
                    !Stock(Resource.Wood,2) || V("run")==0 || V("pieces")>=4?"Need two wood, a commission and shelf space.":null,
                    ()=>{Pay(Resource.Wood,2);Add("pieces");Cool("run");Set("vintage",Day);});
                Act("release","Release an exclusive edition",$"{buyer?.PersonalName} pays {price} gold. Build prestige and wait {5-stage} days for the next release.",0,16,
                    V("embargo")>0 || V("pieces")==0 || buyer==null || !Room(price)?"Need a stocked collection, an open market, a buyer and treasury space.":null,()=>{
                        Sell(buyer!,price);Cool("pieces");Add("sales");Set("prestige",Math.Min(6,V("prestige")+1));Set("embargo",5-stage);Cool("stale");});
                Act("exhibit","Open a public exhibition","Donate one piece for four trust. Lose one prestige and clear stale stock complaints.",0,V("stale")>0?15:1,
                    V("pieces")==0?"No piece on display.":null,()=>{Cool("pieces");Cool("prestige");Set("stale",0);s.Trust=Math.Min(100,s.Trust+4);});
                break;
            }
            case 216:
            {
                var farm=Site(V("farm"));
                if(board==null)
                {
                    if(V("running")==0)break;
                    if(farm==null || !SiteOperational(farm)){Add("idle");break;}
                    Cool("running");Cool("idle");Add("hours");Add(V("kit")==1?"reaper":"cart");
                    if(V("running")==0){Set("worn",1);Minute(n,"Maintenance due","The trial machine needs a replacement part.");}
                    break;
                }
                var host=Sites().Where(x=>x.Kind==B.Farm).OrderByDescending(x=>Workers(x.Id)).FirstOrDefault();
                Head("Field trials",$"Farm #{V("farm")} · prototype {V("prototype")} · attachment {V("kit")} · operating days left {V("running")} · service {V("hours")}\nChoose a reaper for yield or a cart for hauling. Staff the farm and replace worn parts between tests.",
                    "Run both attachments in the field",V("reaper")>0 && V("cart")>0 && V("hours")>=8,V("idle")>=3?"The trial farm has stopped working.":null);
                Act("prototype","Design a prototype","Prepare a modular frame. No inputs are taken from working farms.",5,12,
                    V("prototype")>0?"Frame already available.":null,()=>Set("prototype",1));
                foreach(int type in new[]{1,2})
                {
                    string key=type==1?"reaper":"cart";
                    Act(key,type==1?"Fit a reaper":"Fit a hauling cart",$"Use three wood to run a {5+stage}-day trial at farm #{host?.Id}.",0,
                        (type==1)==(n.MealCoverage<.98f)?12:10,V("prototype")==0 || host==null || !Stock(Resource.Wood,3) || V("running")>0 && farm!=null?
                        "Requires a frame, a farm, three wood and no active test.":null,()=>{
                            Pay(Resource.Wood,3);Set("kit",type);Set("farm",host!.Id);Set("running",5+stage);Set("idle",0);Set("worn",0);});
                }
                Act("repair","Replace a worn axle","Use one wood to extend the current design for four working days.",1,9,
                    V("worn")==0 || farm==null || !Stock(Resource.Wood,1)?"A worn machine at a valid farm and one wood required.":null,
                    ()=>{Pay(Resource.Wood,1);Set("worn",0);Set("running",4);});
                Act("recall","Recall the machine","End an idle trial and recover the frame.",0,18,V("idle")==0?"No stalled trial.":null,
                    ()=>{Set("idle",0);Set("running",0);Set("kit",0);});
                break;
            }
            case 217:
            {
                var operatorTown=MissionStop(n,V("region"));
                var operatorPerson=Competitor(n,V("operator"));
                if(board==null)
                {
                    if(V("region")==0)break;
                    if(operatorTown==null || operatorPerson==null || operatorPerson.Unit!=null || operatorPerson.Happiness<45 || Day>=V("expiry"))
                    {Set("region",0);Set("format",0);Set("classes",0);Minute(n,"Licence ended","The regional licence returned to the franchisor.");break;}
                    if(V("format")==0)break;
                    var guest=People().Where(c=>c!=operatorPerson && CareReceiver(n,c) && c.Hunger>=4 && c.Position.DistanceTo(operatorTown.Center)<35).MaxBy(c=>c.Hunger);
                    if(guest==null)break;
                    int cost=V("format")==1?0:1;
                    var meal=CollectiveMeal(n,guest,3);
                    if(meal.Reason!=null || cost>0 && guest.Wealth<5){Add("complaints");break;}
                    int served=V("served");
                    CollectiveServe(n,guest,meal.Store,meal.Kind,"served");
                    if(served!=V("served"))
                    {
                        guest.Wealth-=cost;operatorPerson.Wealth+=cost;Cool("complaints");
                        if(V("classes")>0){Cool("classes");Add("trained");guest.Happiness=Math.Min(100,guest.Happiness+4+stage);}
                    }
                    break;
                }
                var host=State.Settlements.Values.Where(x=>MissionStop(n,x.Id)!=null).OrderBy(t=>t.Id==V("last")).ThenBy(t=>t.Loyalty).FirstOrDefault();
                var applicant=People().Where(c=>c.Happiness>=45 && c.Unit==null && host!=null && c.Position.DistanceTo(host.Center)<35).MaxBy(c=>c.Happiness);
                Head("Regional kitchens",$"{operatorTown?.Name??"Unlicensed"} · {operatorPerson?.PersonalName} · format {V("format")} · expires {V("expiry")} · guests {V("served")}\nServe nearby customers from local food above a three-day reserve. The licence lapses on withdrawal or change of control.",
                    "Serve ten regional meals",V("served")>=10,V("complaints")>=3?"The operator cannot meet orders.":null);
                Act("licence","Grant a licence",$"Offer {applicant?.PersonalName} exclusive rights in {host?.Name} for {9+stage} days.",6,14,
                    applicant==null || V("region")!=0?"Requires a local civilian and a vacant licence.":null,()=>{
                        Set("region",host!.Id);Set("last",host.Id);Set("operator",applicant!.Id);Set("expiry",Day+9+stage);});
                Act("canteen","Approve a community canteen","Serve meals at no charge and settle complaints.",2,V("complaints")>0?15:8,
                    V("region")==0 || V("format")==1?"Requires a licence and change of format.":null,()=>{Set("format",1);Set("complaints",0);});
                Act("bistro","Approve a bistro","Customers with at least five gold pay one to the operator per meal.",0,V("format")==0?10:0,
                    V("region")==0 || V("format")==2?"Requires a licence and change of format.":null,()=>Set("format",2));
                Act("revoke","Withdraw the rights","End the operator agreement. Lose two trust.",0,0,V("region")==0?"No agreement.":null,
                    ()=>{Set("region",0);Set("format",0);Set("classes",0);s.Trust=Math.Max(0,s.Trust-2);});
                break;
            }
            case 218:
            {
                if(board==null)
                {
                    if(V("hammer")==0 || Day<V("hammer"))break;
                    int bid=V("reserve");bool guaranteed=false;
                    var buyer=Buyer(bid);
                    if(V("sealed")>0)
                    {
                        var named=CareResident(n,V("sealed"));
                        if(named!=null && named.Wealth>=V("amount")+4 && named.Happiness>=50 && named.Hunger<24 && V("amount")>=bid && Room(V("amount")))
                        {buyer=named;bid=V("amount");Add("bidWins");guaranteed=true;}
                        else{Add("withdrawn");Minute(n,"Private bid withdrawn","The registered buyer could no longer meet the terms. The open auction resumed.",-1);}
                        Set("sealed",0);Set("amount",0);
                    }
                    if(!guaranteed && V("tools")>0 && buyer!=null && Room(bid+1) && buyer.Wealth>=bid+5)bid++;
                    if(buyer!=null && Room(bid))
                    {
                        Sell(buyer,bid);Set("winner",buyer.Id);Add("proceeds",bid);Add("auctions");Set("lot",0);Cool("passed");
                        Minute(n,"Hammer price",$"{buyer.PersonalName} bought the workshop lot for {bid} gold.",2);
                    }
                    else {Add("passed");Minute(n,"Lot withdrawn","No qualified bid cleared the reserve.",-2);}
                    Set("hammer",0);Set("next",Day+2);break;
                }
                Head("Workshop exchange",$"Reserve {V("reserve")} · hammer day {V("hammer")} · next listing day {V("next")} · auctions {V("auctions")} · receipts {V("proceeds")}\nList one local tool or four timber. A failed lot stays in custody for relisting. Bidders keep four gold.",
                    "Clear three auctions",V("auctions")>=3,V("passed")>=2?"High reserves have stalled the market.":null);
                bool tool=Stock(Resource.Tools,1);
                Act("lot","List an auction lot",V("lot")>0?"Relist the unsold lot.":tool?"Consign one local tool.":"Consign four local wood.",3,14,
                    V("hammer")>0 || Day<V("next") || V("lot")==0 && !tool && !Stock(Resource.Wood,4)?"Wait for the next sale and supply tools or timber.":null,()=>{
                        if(V("lot")==0){if(tool)Pay(Resource.Tools,1);else Pay(Resource.Wood,4);Set("tools",tool?1:0);Set("lot",1);}
                        Set("hammer",Day+3);Set("reserve",5);});
                Act("premium","Raise the reserve","Require nine gold. Risk a failed sale.",0,Buyer(9)!=null?10:0,
                    V("hammer")==0 || V("reserve")>=9?"No standard listing.":null,()=>Set("reserve",9));
                Act("clear","Lower the reserve","Accept two gold at the hammer.",0,Buyer(5)==null?11:0,V("hammer")==0 || V("reserve")<=2?"No active premium listing.":null,()=>Set("reserve",2));
                Act("donate","Donate a passed lot","Release the unsold goods to trainees. Clear failed bids and gain three trust.",0,V("passed")>=2?15:0,
                    V("lot")==0 || V("hammer")>0?"Requires an unsold lot.":null,()=>{Set("passed",0);Set("lot",0);s.Trust=Math.Min(100,s.Trust+3);});
                break;
            }
            case 219:
            {
                int Problem(int which)=>which switch {1=>s.Census.Unhoused,2=>s.Census.Hungry,_=>n.MissedPay?.Count??0};
                int issue=V("issue");
                if(board==null)
                {
                    if(issue==0 || Day<V("deadline"))break;
                    bool resolved=Problem(issue)<=Math.Max(0,V("baseline")-1) && V("plan")>0;
                    if(resolved){Add("resolved");Cool("penalty");}else Add("penalty");
                    Set("issue",0);Set("plan",0);
                    Minute(n,"Client review",resolved?"The service target was met.":"The firm missed its service target.",resolved?3:-3);break;
                }
                string[] names=["No client","Housing backlog","Hunger","Missed payments"];
                int worst=Enumerable.Range(1,3).MaxBy(Problem);
                Head("Advisory mandate",$"{names[issue]} · baseline {V("baseline")} · now {(issue==0?0:Problem(issue))} · due day {V("deadline")} · resolved {V("resolved")}\nDeliver a plan and reduce the largest backlog by one. A clean audit must stay clean until expiry. Reports cover adults and missed payments.",
                    "Close four verified mandates",V("resolved")>=4 && V("penalty")==0,V("penalty")>0?"Clients are disputing the last report.":null);
                Act("audit","Commission an audit",$"Take on {names[worst].ToLowerInvariant()} for {7+stage} days.",3,13,issue!=0?"Contract in progress.":null,()=>{
                    Set("extended",0);Set("issue",worst);Set("baseline",Problem(worst));Set("deadline",Day+7+stage);});
                Act("plan","Present recommendations","Improve housebuilding, food or trade by 15% for the remaining contract.",2,14,issue==0 || V("plan")!=0?"Needs an audit without a plan.":null,()=>Set("plan",1));
                Act("extend","Negotiate an extension","Gain three days once per contract. Costs two trust.",0,issue>0 && Day>=V("deadline")-1 && Problem(issue)>0?11:0,
                    issue==0 || V("extended")==V("deadline")?"No extension available.":null,()=>{Add("deadline",3);Set("extended",V("deadline"));s.Trust=Math.Max(0,s.Trust-2);});
                Act("refund","Refund a disputed fee","Resolve one client complaint.",3,16,V("penalty")==0?"No complaint.":null,()=>Cool("penalty"));
                break;
            }
            case 220:
            {
                var post=Site(V("post"));
                var hire=Competitor(n,V("hire"));
                bool Open(Building site)=>site.Design?.Paused!=true && site.Factory is not ({OperatorPause:true} or {AirPause:true}) &&
                    Workers(site.Id)<StaffingLimit(site) && AutomaticJob(n,site);
                if(board==null)
                {
                    if(V("offer")==0)break;
                    if(V("hire")>0)
                    {
                        if(hire==null || post==null || hire.Workplace!=post.Id)
                        {Set("hire",0);Set("offer",0);Add("turnover");break;}
                        if(Day>=V("probation"))
                        {Set("hire",0);Set("offer",0);Add("placements");Cool("turnover");Minute(n,"Probation completed",hire.PersonalName+" retained the post.",3);}
                    }
                    else if(Day>V("offer")){Set("offer",0);Add("turnover");}
                    break;
                }
                var vacancy=Sites().Where(Open).OrderByDescending(x=>x.MinimumWorkers-Workers(x.Id)).FirstOrDefault();
                var candidate=post==null?null:People().Where(c=>CanOrder(c,n.Id) && ReadyToBuild(c) && !ReturningForRest(n,c) &&
                    (!State.World.SeparateShores || SameShore(c.Position,post.Position))).MinBy(c=>c.Position.DistanceTo(post.Position));
                Head("Placement bureau",$"Worksite #{V("post")} · applicant {candidate?.PersonalName??"none"} · hire {hire?.PersonalName??"none"} · expiry {V("offer")} · placements {V("placements")}\nAdvertise, match an idle worker to an automatic vacancy and keep them employed through probation. Manual orders always take precedence.",
                    "Retain four placements",V("placements")>=4,V("turnover")>=2?"Vacancies are expiring or workers are leaving.":null);
                Act("vacancy","Advertise a vacancy",$"Open a {6+stage}-day search. Select an eligible site now or during the search.",3,13,
                    V("offer")!=0?"Search already active.":null,()=>{Set("post",vacancy?.Id??0);Set("offer",Day+6+stage);Set("hire",0);});
                Act("refresh","Update the listing",$"Advertise {vacancy?.Kind} #{vacancy?.Id} under the national staffing policy.",0,12,
                    vacancy==null || post==vacancy || V("offer")==0 || hire!=null?"Need another open position and an active search.":null,()=>Set("post",vacancy!.Id));
                Act("place","Commission a placement",$"Assign {candidate?.PersonalName} to site #{post?.Id}. Pay the worker a two-gold start bonus. Three days of probation.",2,16,
                    V("offer")==0 || hire!=null || post==null || !Open(post) || candidate==null?"Requires an idle candidate and eligible listed position.":null,()=>{
                        Assign(candidate!,post!);candidate!.Wealth+=2;Set("hire",candidate.Id);Set("probation",Day+3);});
                Act("withdraw","Close the search","Withdraw an unfilled listing without further cost.",0,vacancy==null && V("offer")-Day<=1?10:0,
                    V("offer")==0 || hire!=null?"No outstanding vacancy.":null,()=>{Set("offer",0);Set("post",0);Cool("turnover");});
                break;
            }
            case 221:
            {
                var client=MissionStop(n,V("client"));
                bool Guard(Citizen c)=>CanServe(c,n.Id) && c.Unit!=null && c.Health>=50 && c.Embarked==0 && c.AgentMission==0;
                var officer=Competitor(n,V("guard"));
                if(board==null)
                {
                    if(V("client")==0)break;
                    if(client==null){Set("client",0);Set("guard",0);Add("claims");break;}
                    bool near=officer!=null && Guard(officer) && officer.Position.DistanceTo(client.Center)<=20;
                    if(near){Add("covered");Cool("lapse");}else Add("lapse");
                    if(Day>=V("end"))
                    {
                        bool kept=V("covered")>=V("minimum");
                        if(kept){Add("contracts");Cool("claims");}else Add("claims");
                        client.Loyalty=Math.Clamp(client.Loyalty+(kept?5:-4),0,100);
                        Minute(n,"Protection review",client.Name+(kept?" renewed its confidence.":" filed a claim."),kept?4:-4);
                        Set("client",0);Set("guard",0);Set("lapse",0);
                    }
                    break;
                }
                var town=State.Settlements.Values.Where(x=>MissionStop(n,x.Id)!=null).MinBy(x=>x.Loyalty);
                var soldier=client==null?null:ReviewRoster(n.Id).Where(c=>Guard(c) && c.Id!=V("guard")).MinBy(c=>c.Position.DistanceTo(client.Center));
                Head("Settlement protection",$"Client {client?.Name??"vacant"} · officer {officer?.PersonalName??"vacant"} · coverage {V("covered")}/{V("minimum")} · due {V("end")} · claims {V("claims")}\nAssign a soldier and keep them within 20 tiles of the client. Existing orders stay in force. A successful contract raises local loyalty.",
                    "Fulfil three protection contracts",V("contracts")>=3,V("lapse")>=3 || V("claims")>0?"Coverage has fallen short.":null);
                Act("contract","Negotiate a contract",$"Protect {town?.Name} on {4+stage} out of {7+stage} days.",6,
                    town!=null && _people.Around(town.Center,20).Any(c=>Guard(c) && c.Position.DistanceTo(town.Center)<=20)?12:0,
                    town==null || client!=null || V("watch")!=0?"Need an available client and no civic watch contract.":null,()=>{
                        Set("grace",0);Set("client",town!.Id);Set("covered",0);Set("lapse",0);Set("end",Day+7+stage);Set("minimum",4+stage);});
                Act("guard","Assign the closest guard",$"Name {soldier?.PersonalName} to the duty register. Move them through normal orders.",0,
                    client!=null && soldier!=null && soldier.Position.DistanceTo(client.Center)<=20 &&
                        (officer==null || !Guard(officer) || officer.Position.DistanceTo(client.Center)>20)?14:0,
                    soldier==null?"Requires a client and a fit soldier.":null,()=>Set("guard",soldier!.Id));
                Act("grace","Negotiate a grace period","Extend the current term by two days once after a lapse.",2,11,
                    V("lapse")==0 || client==null || V("end")==V("grace")?"Requires a lapse under the original terms.":null,()=>{Add("end",2);Set("grace",V("end"));});
                Act("settle","Settle a claim","Clear one failed contract.",4,17,V("claims")==0?"No outstanding claim.":null,()=>Cool("claims"));
                break;
            }
            case 222:
            {
                if(board==null)
                {
                    if(V("assembly")==0)break;
                    Cool("assembly");
                    if(V("assembly")==0){Add("airframes");Cool("faults");Minute(n,"Flight trials","The completed airframe entered the civil research programme.",3);}
                    break;
                }
                bool advanced=CurrentAge(n.Id)>=11;
                Resource stock=advanced?Resource.Steel:Resource.Wood;
                Head("Aeronautical works",$"{(advanced?"Powered airframe":"Glider experiments")} · wings {V("wings")} · controls {V("controls")} · assembly {V("assembly")} days · tested {V("airframes")}\nA matched wing and control set are required for each test aircraft. Excess batches incur inspection costs. Trials improve research and scouting.",
                    "Complete three flight trials",V("airframes")>=3 && V("faults")==0,V("faults")>0?"Unmatched parts need inspection.":null);
                Act("tooling","Equip assembly line","Tool a bench for three experimental aircraft.",8,15,V("benches")>0?"Benches already tooled.":null,()=>Set("benches",3));
                foreach(string part in new[]{"wings","controls"})
                {
                    int qty=part=="wings"?4:2;
                    Act(part,"Produce "+part,$"Consume {qty} local {stock}. A second unmatched batch needs inspection.",0,V(part)==0?12:0,
                        V("benches")==0 || V(part)>=2 || !Stock(stock,qty)?"Need benches, available capacity and local materials.":null,
                        ()=>{Pay(stock,qty);if(V(part)==1)Add("faults");Add(part);});
                }
                Act("assemble","Authorise flight testing",$"Combine inspected parts for a {6-stage}-day trial programme.",1,18,
                    V("benches")==0 || V("wings")==0 || V("controls")==0 || V("assembly")!=0 || V("faults")!=0?"Need both inspected parts and a free line.":null,()=>{
                        Cool("wings");Cool("controls");Cool("benches");Set("assembly",6-stage);});
                Act("inspect","Inspect surplus parts","Clear one inspection requirement.",2,20,V("faults")==0?"All parts approved.":null,()=>Cool("faults"));
                break;
            }
            case 223:
            {
                bool Eligible(Treaty t)=>HasLocalInventories && t.Receiver==n.Id && t.Ended==null && t.Expires>Day &&
                    t.Kind is TreatyKind.IronSupply or TreatyKind.GrainSupply;
                var cargo=State.Treaties.GetValueOrDefault(V("cargo"));
                if(board==null)
                {
                    if(V("window")==0)break;
                    if(cargo!=null && cargo.SeaDeliveries>V("baseline"))
                    {
                        Set("window",0);Set("cargo",0);Add("landings");Cool("late");
                        Minute(n,"Bill of lading","The customer received a scheduled sea delivery.",3);
                    }
                    else if(Day>V("window") || V("cargo")!=0 && (cargo==null || !Eligible(cargo)))
                    {Set("window",0);Set("cargo",0);Add("late");Minute(n,"Missed sailing","The delivery window closed without a landing.",-3);}
                    break;
                }
                var available=State.Treaties.Values.Where(Eligible).OrderBy(t=>t.Expires).FirstOrDefault();
                Head("Shipping timetable",$"Window ends {V("window")} · supply agreement #{V("cargo")} · on time {V("landings")} · missed {V("late")}\nBook a grain or iron export with local inventories. A completed sea delivery is required. A land delivery or a returning empty ship cannot clear a booking.",
                    "Keep four sailing commitments",V("landings")>=4 && V("late")==0,V("late")>0?"Late cargo is damaging trade.":null);
                Act("schedule","Publish a schedule",$"Reserve {10+stage*2} days to deliver an export by sea.",4,
                    available!=null && Sites().Any(x=>IsPort(x.Kind))?13:0,
                    V("window")!=0?"An arrival window is open.":null,()=>{Set("window",Day+10+stage*2);Set("moved",0);});
                Act("book","Book a supply agreement",$"Prefer sea freight for {available?.Kind} #{available?.Id}. The treaty retains that route preference.",1,15,
                    available==null || V("window")==0 || cargo!=null?"Need a supply treaty, local inventories and an open window.":null,()=>{
                        SetSeaPreference(n.Id,available!.Id,true);Set("cargo",available.Id);Set("baseline",available.SeaDeliveries);});
                Act("reschedule","Notify the customer","Buy four extra days once per window.",2,V("window")-Day<=2?10:0,
                    V("window")==0 || V("moved")!=0?"No further extension available.":null,()=>{Add("window",4);Set("moved",1);});
                Act("credit","Issue freight credit","Clear a missed sailing from the claims register.",3,16,V("late")==0?"No delayed shipment.":null,()=>Cool("late"));
                break;
            }
            case 224:
            {
                string[] projects=["No commission","The Paper Harbour","Three Clouds at Noon","The Last Tin Heron"];
                if(board==null)
                {
                    if(V("project")==0)break;
                    if(Day>V("premiere")){Add("overruns");Set("premiere",Day+3);Minute(n,"Premiere postponed","The crew needs another three days.",-3);}
                    if(CareResident(n,V("artist"))==null || CareResident(n,V("director"))==null)Set("vacant",1);
                    break;
                }
                var artist=People().Where(c=>CareReceiver(n,c)).MaxBy(c=>c.Happiness);
                var director=People().Where(c=>CareReceiver(n,c) && c!=artist).MaxBy(c=>c.Age);
                int pitch=1+(V("films")+V("shelved"))%3;
                int art=pitch==1?4:2, motion=pitch==2?4:2;
                if(pitch==3){art=3;motion=3;}
                bool stalled=V("project")==0 || V("vacant")!=0;
                Head("The animation slate",$"{projects[V("project")]} · backgrounds {V("art")}/{art} · movement {V("motion")}/{motion} · opening day {V("premiere")} · films {V("films")}\nAlternate departments to avoid creative disputes. Each release has its own production balance. Choose one crew to fund per day.",
                    "Premiere three original productions",V("films")>=3 && V("overruns")==0,V("vacant")>0?"Replace the missing creative team.":V("friction")>=2?"The departments need mediation.":null);
                void Appoint(){Set("artist",artist!.Id);Set("director",director!.Id);Set("vacant",0);}
                Act("pitch","Approve a pitch",$"Commission {projects[pitch]} with {artist?.PersonalName} and {director?.PersonalName}.",5,13,
                    director==null || artist==null || V("project")>0?"Requires two civilians and an open slate.":null,()=>{
                        Appoint();Set("project",pitch);Set("art",0);Set("motion",0);Set("friction",0);Set("last",0);Set("premiere",Day+7+stage);});
                foreach(int unit in new[]{1,2})
                {
                    string line=unit==1?"art":"motion";
                    int need=unit==1?art:motion;
                    Act(line,unit==1?"Fund backgrounds":"Fund movement","Produce two sequences. Repeated funding of one crew raises tension.",2,V("last")==unit?9:12,
                        stalled || V(line)>=need || V("friction")>=2?"Needs a staffed project, unmade sequences and a working relationship.":null,()=>{
                            Add(line,2);if(V("last")==unit)Add("friction");else Cool("friction");Set("last",unit);});
                }
                Act("recast","Hold a joint workshop","Replace missing staff and clear creative tensions.",3,16,
                    artist==null || director==null || V("project")==0 || V("friction")+V("vacant")==0?"No dispute or replacements unavailable.":null,()=>{Appoint();Set("friction",0);});
                Act("premiere","Screen the finished film","Build cultural influence and resolve one overrun.",1,17,
                    stalled || V("art")<art || V("motion")<motion || V("friction")>=2?"Finish both departments and resolve disputes.":null,
                    ()=>{Set("project",0);Set("art",0);Set("motion",0);Add("films");Cool("overruns");Set("premiere",0);});
                Act("shelve","Shelve this production","Release the crew, lose the invested work and take a three-trust loss.",0,0,
                    V("project")==0?"Nothing on the slate.":null,()=>{Set("project",0);Set("art",0);Set("motion",0);Set("premiere",0);Set("vacant",0);Set("friction",0);Add("shelved");s.Trust=Math.Max(0,s.Trust-3);});
                break;
            }
            case 225:
            {
                int occupied=0,working=0,lost=0,empty=-1,divest=-1;
                for(int i=0;i<3;i++)
                {
                    if(V("unit"+i)==0){if(empty<0)empty=i;continue;}
                    occupied++;
                    var operation=Site(V("unit"+i));
                    if(operation==null){lost++;divest=i;}
                    else
                    {
                        if(divest<0)divest=i;
                        if(SiteOperational(operation) || operation.Kind==B.TownHall && operation.Design?.Paused!=true)working++;
                    }
                }
                if(board==null)
                {
                    Set("lost",lost);Set("working",working);
                    if(V("integration")==0 && working>=2 && lost==0){Add("joint");Cool("friction");}
                    else if(lost>0 || Day>V("due") && V("integration")>0)Set("friction",Math.Min(10,V("friction")+1));
                    break;
                }
                var target=Sites().Where(x=>(x.Kind is B.TownHall or B.Marketplace or B.Farm or B.Quarry or B.LumberCamp or B.Toolworks) &&
                    x.Id!=V("unit0") && x.Id!=V("unit1") && x.Id!=V("unit2")).OrderByDescending(x=>Workers(x.Id)).FirstOrDefault();
                Head("Group balance sheet",$"Subsidiaries {occupied}/3 · operating {working} · lost {lost} · integration debt {V("integration")} · review day {V("due")} · joint days {V("joint")}\nAcquire operating rights at existing sites. Additional subsidiaries cost more to integrate. Divestment leaves the physical workplace intact.",
                    "Run three integrated subsidiaries together",working==3 && V("integration")==0 && V("joint")>=6,V("friction")>=3?"Overdue integration or a lost site is straining operations.":null);
                Act("acquire","Acquire a subsidiary",$"Take operating rights at {target?.Kind} #{target?.Id}. Add {3+occupied*2} integration debt.",10,
                    V("integration")==0?11:1,empty<0 || target==null || lost>0?"Need space, an eligible site and no lost interests.":null,()=>{
                        if(V("integration")==0)Set("due",Day+6+stage);
                        Set("unit"+empty,target!.Id);Add("integration",3+occupied*2);});
                Act("integrate","Consolidate accounts","Retire four integration debt and reduce internal friction.",4,14,V("integration")==0?"No integration debt.":null,
                    ()=>{Set("integration",Math.Max(0,V("integration")-4));Cool("friction");});
                Act("divest","Return operating rights",$"Release site #{V("unit"+divest)} and reduce debt by two. No building is demolished.",0,lost>0?18:0,
                    divest<0?"No subsidiary.":null,()=>{Set("unit"+divest,0);Set("integration",occupied==1?0:Math.Max(0,V("integration")-2));Set("working",0);Cool("friction");});
                Act("mediate","Convene subsidiary directors","Remove up to four friction.",2,V("friction")>=3?13:0,V("friction")==0?"No dispute.":null,()=>Set("friction",Math.Max(0,V("friction")-4)));
                break;
            }
        }
        if(board==null)VentureReview(n,stage);
        else VentureProjects(n,board,stage);
    }
}

internal static class SeatVentureRules
{
    internal static void Validate(SeatState s)
    {
        VentureRecords.Validate(s);
        foreach(var (key,value) in s.Accounts)
        {
            int cap=key switch
            {
                "atelier" or "prototype" or "worn" or "lot" or "tools" or "plan" or "moved" or "vacant"=>1,
                "wings" or "controls" or "format" or "kit" or "last" when s.Number==224 || key!="last"=>2,
                "project" or "benches" or "issue" or "working" or "lost"=>3,
                "pieces"=>4,"run" or "prestige"=>6,_=>int.MaxValue
            };
            if(value<0 || value>cap)throw new InvalidDataException($"Invalid {key} for firm {s.Number}.");
        }
        if(s.Number==225 && Enumerable.Range(0,3).Select(i=>s.Read("unit"+i)).Where(id=>id!=0).GroupBy(id=>id).Any(g=>g.Count()>1))
            throw new InvalidDataException("Duplicate subsidiary.");
    }
}

public sealed partial class NationPolicy
{
    private static void VentureEffects(SeatState s,Action<E,float> change)
    {
        int V(string key)=>s.Read(key);
        if(V("operation")>0)change(s.Number switch
        {
            215=>E.Influence,216=>E.FarmBuilding,219=>E.CivicBuilding,221=>E.Repairs,222=>E.Research,
            223=>E.Hauling,224=>E.Happiness,225=>E.Industry,_=>E.Trade
        },s.Number==224?3:.08f);
        switch(s.Number)
        {
            case 215:change(E.Trade,.02f*(V("prestige")-Math.Min(5,V("stale"))));break;
            case 216:if(V("running")>0 && V("idle")==0)change(V("kit")==1?E.Harvest:E.Hauling,.14f);break;
            case 217:change(E.Happiness,Math.Clamp(V("served")/3-V("complaints"),-6,5));break;
            case 218:change(E.Training,.02f*Math.Clamp(V("auctions")-V("passed"),-5,6));break;
            case 219:if(V("plan")==1)change(V("issue") switch {1=>E.Housebuilding,2=>E.Food,_=>E.Trade},.15f);
                change(E.Influence,-.03f*Math.Min(5,V("penalty")));break;
            case 220:change(E.Industry,.03f*Math.Clamp(V("placements")-V("turnover"),-4,4));break;
            case 221:change(E.Fortification,.03f*Math.Clamp(V("contracts")-V("claims"),-4,4));break;
            case 222:change(E.Research,.03f*Math.Min(5,V("airframes")));change(E.Scouting,.02f*Math.Min(5,V("airframes")));break;
            case 223:change(E.Sailing,.04f*Math.Clamp(V("landings")-V("late"),-4,4));break;
            case 224:change(E.Influence,.03f*Math.Clamp(V("films")-V("overruns"),-4,5));break;
            case 225:change(E.Trade,V("integration")==0?.05f*V("working"):-.06f);change(E.Industry,-.015f*Math.Min(10,V("friction")));break;
        }
    }
}
