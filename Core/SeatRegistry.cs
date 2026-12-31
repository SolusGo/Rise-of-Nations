using E = Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private int RegistryOffices(Nation n) => Math.Min(5,1+ReviewSites(n.Id).Count(b=>b.Nation==n.Id &&
        b.Kind==BuildingKind.CivicOffice && b.Complete && b.Health>0 && SiteOperational(b)));

    private int DevelopmentOutput(Nation n,int plan) => plan==1 ? n.Research.Completed.Count :
        ReviewSites(n.Id).Count(b=>b.Nation==n.Id && b.Complete && b.Health>0 &&
            b.Kind is not (BuildingKind.Wall or BuildingKind.Road));

    private void RegistryDay(Nation n)
    {
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        switch(s.Number)
        {
            case 56:
            {
                if(V("inspectionDays")>0)s.Add("inspectionDays",-1);
                var (offices,permits)=RegistryFilesDay(n);
                int claims=1+Math.Min(4,s.Census.Hungry/5+s.Census.Unhoused/10+(n.MissedPay is {Count:>0}?1:0));
                int capacity=1+offices*3;
                if(V("clerkDays")>0)
                {
                    capacity=Math.Max(0,capacity-2);
                    s.Add("clerkDays",-1);
                }
                void Route(string queue,int incoming)
                {
                    int work=V(queue)+incoming;
                    int done=Math.Min(capacity,work);
                    s.Set(queue,Math.Min(60,work-done));
                    capacity-=done;
                    s.Add("processed",done);
                }
                if(V("reliefFirst")==1){Route("claims",claims);Route("permits",permits);}
                else {Route("permits",permits);Route("claims",claims);}
                if(V("permits")+V("claims")==0&&RegistryOpen(s)==0)s.Add("clearDays",1);
                else s.Set("clearDays",0);
                break;
            }
            case 63:
            {
                CourierReceiptDay(n);
                if(V("arrival")==0)break;
                var town=State.Settlements.GetValueOrDefault(V("destination"));
                if(town==null || town.AbandonedDay!=null || town.Nation!=n.Id || Occupant(town)!=null)
                {
                    s.Set("arrival",0);
                    ExecutiveRecord(n,"Intercepted order","Jurisdiction lost. The courier has been recalled.",trust:-2);
                }
                else if(Day>=V("arrival"))
                {
                    bool supplies=V("foodOrder")==1;
                    bool directed=SetLocalPriority(n.Id,town.Id,supplies?LocalPriority.Food:LocalPriority.PublicWorks);
                    float gain=(supplies && n.MealCoverage<.95f?9:5) - V("expedited")*2;
                    town.Loyalty=Math.Min(100,town.Loyalty+gain);
                    s.Add("delivered",1);
                    s.Set("signedTown",town.Id);s.Set("signedPolicy",(int)town.Priority);
                    if(!town.Capital)s.Add("regional",1);
                    s.Set("arrival",0);
                    ExecutiveRecord(n,town.Name,directed?$"Governor adopted {town.Priority}. Loyalty +{gain}.":$"Residents received the order. Local priorities retained. Loyalty +{gain}.",trust:1);
                }
                break;
            }
            case 64 when V("plan")!=0:
            {
                if(V("examiner")>0&&ExecutiveMember(n,V("examiner"))==null)
                {
                    s.Set("examiner",0);s.Set("dissent",Math.Min(12,V("dissent")+2));
                    ExecutiveRecord(n,"Audit interrupted","The examiner left office. Dissent +2.",trust:-2);
                }
                bool success=DevelopmentOutput(n,V("plan"))>=V("target");
                if(success || Day>=V("deadline"))
                {
                    if(success)s.Add("targets",1);
                    else s.Set("dissent",Math.Min(12,V("dissent")+3));
                    var examiner=ExecutiveMember(n,V("examiner"));
                    if(examiner!=null)
                    {
                        examiner.Happiness=Math.Clamp(examiner.Happiness+(success?6:-8),0,100);
                        if(success){s.Add("certified",1);s.Set("dissent",Math.Max(0,V("dissent")-3));}
                        else s.Legitimacy=Math.Max(0,s.Legitimacy-4);
                    }
                    ExecutiveRecord(n,"Development plan",success?"Independent count confirms the target.":"The plan expired below quota.",examiner?.Id??0,success?4:-5);
                    s.Set("examiner",0);
                    s.Set("plan",0);
                }
                else if(V("consulted")<Day)s.Set("dissent",Math.Min(12,V("dissent")+(s.Census.Members[(int)PoliticalInterest.Scholarship]==0?2:1)));
                break;
            }
        }
    }

    private void RegistryBoard(Nation n,SeatBoard b)
    {
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        switch(s.Number)
        {
            case 56:
            {
                int cap=RegistryOffices(n);
                int offices=V("offices"),permits=V("permits"),claims=V("claims");
                bool relief=V("reliefFirst")==1;
                b.Describe("Imperial registry",$"Offices {offices} · space for {cap} · {Math.Max(0,1+3*Math.Min(offices,cap)-(V("clerkDays")>0?2:0))} routine cases next review · {V("processed")} resolved\nPermits {permits} · relief claims {claims} · {(relief?"claims":"permits")} first. Unfinished sites generate permits. Hunger, arrears and homelessness generate claims. Each pending permit slows building by 1% up to 20%. Every two claims cost one happiness up to eight.\n"+RegistryFilesBoard(n,b,Math.Min(offices,cap)));
                b.Offer("registry","Open an office","Process three more cases each day. Each working Civic Office unlocks space for one more registry.",6,
                    offices>=cap?"A new working Civic Office is required. Five registries maximum.":null,offices==0 || claims+permits>4?12:0,
                    ()=>{s.Add("offices",1);return "Three new desks entered service.";});
                b.Offer("route",relief?"Hear permits first":"Prioritise relief","Give the first places in tomorrow’s docket to the other queue.",0,null,
                    (relief?permits-claims:claims-permits)>1?10:0,()=>{s.Set("reliefFirst",relief?0:1);return relief?"Construction permits first.":"Families first.";});
                b.Offer("overtime","Pay for evening hearings","Resolve up to six cases in the larger queue.",3,
                    claims+permits==0?"Both queues are empty.":null,claims+permits>=9?14:0,()=>{
                        int count=Math.Min(6,Math.Max(claims,permits));
                        s.Add(claims>=permits?"claims":"permits",-count);s.Add("processed",count);
                        return $"{count} cases closed.";});
                b.Offer("waiver","Issue blanket permits","Clear all permits immediately. Lose four legitimacy for bypassing inspection.",0,permits==0?"No pending permits.":null,
                    permits>=14?15:0,()=>{s.Set("permits",0);s.Legitimacy=Math.Max(0,s.Legitimacy-4);return $"{permits} inspections waived.";});
                if(permits+claims>=12)b.Warn("The clerks are overwhelmed. Fund evening hearings or change the docket.");
                b.Badge("No petition unanswered",V("processed")>=20 && V("clearDays")>=3 && RegistryOpen(s)==0 && permits+claims==0);
                break;
            }
            case 63:
            {
                int posts=V("posts"),arrival=V("arrival");
                string route=arrival==0?"No order in transit":$"{State.Settlements.GetValueOrDefault(V("destination"))?.Name??"Lost jurisdiction"} · due day {arrival}";
                b.Describe("Capital courier service",$"{route} · {posts}/4 relay posts · {V("delivered")} deliveries · {V("receipts")} confirmed\nSend food instructions during shortages and public works orders at other times. Delivery raises loyalty by five, or nine for timely famine relief. A governor also adopts the priority if local charters allow it.");
                var towns=State.Settlements.Values.Where(t=>t.Nation==n.Id && t.AbandonedDay==null && Occupant(t)==null)
                    .OrderBy(t=>t.Loyalty).ThenBy(t=>t.Id);
                foreach(var town in towns)
                {
                    int delay=CourierDays(n,town,posts);
                    bool food=n.MealCoverage<.95f || town.FoodCharterDay>0;
                    b.Offer("send"+town.Id,$"Dispatch · {town.Name}",$"{(food?"Food":"Public works")} · {delay} day(s) · loyalty {town.Loyalty:0}%. Lost or occupied destinations forfeit delivery.",2,
                        arrival>0?"A sealed order is already in transit.":null,town.Loyalty<70?12:town.Loyalty<90?4:0,()=>{
                            s.Set("destination",town.Id);s.Set("arrival",Day+delay);s.Set("foodOrder",food?1:0);s.Set("expedited",0);
                            return $"Order sent to {town.Name}. Due day {Day+delay}.";});
                }
                b.Offer("post","Establish a relay post","Shorten future deliveries by one day, down to a minimum of one.",8,
                    posts>=4?"All routes are covered.":null,posts==0?7:arrival>Day+1?5:0,()=>{s.Add("posts",1);return "The new relay takes future traffic.";});
                b.Offer("express","Requisition fresh mounts","Deliver tomorrow at a cost of two points of the local loyalty gain.",1,
                    arrival<=Day+1 || V("expedited")!=0?"No delayed dispatch.":null,arrival>Day+2?9:0,()=>{
                        s.Set("arrival",Day+1);s.Set("expedited",1);return "The courier is travelling overnight.";});
                b.Offer("recall","Recall the courier","Abandon the order with no refund. Open the route for a more urgent town.",0,
                    arrival==0?"No courier away.":null,0,()=>{s.Set("arrival",0);return "Dispatch cancelled.";});
                if(arrival>Day+3)b.Warn("The route is too long for a timely response. Requisition fresh mounts.");
                CourierReceiptBoard(n,b);
                b.Badge("Every province heard",V("regional")>=4 && V("delivered")>=6);
                break;
            }
            case 64:
            {
                int plan=V("plan"),dissent=V("dissent");
                string status=plan==0?"No plan":$"{(plan==1?"Discoveries":"Buildings")} {DevelopmentOutput(n,plan)} / {V("target")} · due day {V("deadline")}";
                var examiner=ExecutiveMember(n,V("examiner"));
                int era=MandateEra(n);
                b.Describe("Development directorate",$"{status} · dissent {dissent}/12 · {V("targets")} targets met · {V("certified")} certified · examiner {examiner?.PersonalName??"none"}\nEach unfinished day adds one dissent, two without scholars. Every point costs half a point of happiness. A public review prevents two days of opposition. A missed goal costs five trust and adds three dissent.");
                void Plan(int kind,string label,string detail,int priority)
                {
                    int target=DevelopmentOutput(n,kind)+(kind==1?1:2);
                    b.Offer("plan"+kind,label,detail,3,plan!=0?"Resolve the current plan first.":dissent>=8?"Reduce dissent below eight.":null,
                        priority,()=>{s.Set("plan",kind);s.Set("revised",0);s.Set("auditUsed",0);s.Set("target",target);s.Set("deadline",Day+8);return $"{label}. Target {target} within eight days.";});
                }
                Plan(1,"Research mandate","Complete one new technology. Research +20%, construction −8%. Queue the discovery in Research.",(n.Research.Queue.Count>0||n.Knowledge?.Plan.Count>0) && !n.Research.Paused?10:0);
                Plan(2,"Construction mandate","Add two completed buildings, excluding roads and walls. Construction +18%, trade −8%.",7);
                b.Offer("symposium","Hold a public review","Reduce dissent by four and suspend new dissent for two days. Existing deadlines stand.",4,
                    dissent==0?"No outstanding opposition.":null,dissent>=4?12:0,()=>{s.Set("dissent",Math.Max(0,dissent-4));s.Set("consulted",Day+2);return "Expert witnesses heard the objections.";});
                b.Offer("release","Suspend compulsory targets","Cancel the plan and remove three dissent. Lose two legitimacy.",0,plan==0?"No plan is active.":null,
                    dissent>=9?10:0,()=>{s.Set("plan",0);s.Set("examiner",0);s.Set("dissent",Math.Max(0,dissent-3));s.Legitimacy=Math.Max(0,s.Legitimacy-2);return "Production compulsion lifted.";});
                if(plan!=0&&V("examiner")==0&&V("auditUsed")==0)
                {
                    foreach(var expert in Trials(n).Where(c=>ExecutiveMember(n,c.Id)!=null&&MandateCivilian(c)&&c.Happiness>=45&&c.Hunger<20)
                        .OrderByDescending(c=>Interest(c)==(plan==1?PoliticalInterest.Scholarship:PoliticalInterest.Industry)).Take(3))
                    {
                        bool trained=Interest(expert)==(plan==1?PoliticalInterest.Scholarship:PoliticalInterest.Industry);
                        int extension=1+era/2+(trained?1:0);
                        b.Offer("audit-"+expert.Id,"Commission "+expert.PersonalName,
                            $"Pay this {(trained?"specialist":"lay examiner")} two gold. Extend the audit by {extension} days. Success cuts three dissent and grants six happiness. Failure costs four authority and eight happiness. A vacant post adds two dissent.",
                            2,null,trained?9:6,()=>{
                                s.Set("examiner",expert.Id);s.Set("auditUsed",1);s.Add("deadline",extension);
                                expert.Wealth+=Policy(n.Id).ActionGold("audit-"+expert.Id,2);
                                return expert.PersonalName+" accepted the audit.";
                            });
                    }
                }
                b.Offer("hearing","Open the floor","Hear complaints in person. Reduce dissent by one while no mandate is active.",0,
                    plan!=0 || dissent==0?"Requires dissent and a free directorate.":null,dissent>=6?9:0,()=>{s.Add("dissent",-1);return "One grievance resolved.";});
                if(dissent>=8)b.Warn("Citizens refuse another mandate until opposition falls.");
                b.Badge("Proof by results",V("targets")>=3 && dissent<=2);
                break;
            }
        }
    }
}

public sealed partial class NationPolicy
{
    private static void RegistryEffects(SeatState s,Action<E,float> change)
    {
        if(s.Number==56)
        {
            change(E.Construction,-.01f*Math.Min(20,s.Read("permits")));
            if(s.Read("inspectionDays")>0)change(E.Construction,.05f);
            change(E.Happiness,-Math.Min(8,s.Read("claims")/2));
        }
        if(s.Number==64)
        {
            if(s.Read("plan")==1){change(E.Research,.20f);change(E.Construction,-.08f);}
            if(s.Read("plan")==2){change(E.Construction,.18f);change(E.Trade,-.08f);}
            change(E.Happiness,-.5f*s.Read("dissent"));
        }
    }
}
