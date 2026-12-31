using E = Sovereign.Core.NationEffect;
using B = Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void CollectiveServices(Nation n,SeatBoard b,Citizen[] local,int grade,string era)
    {
        var s=n.Seat;
        int V(string k)=>s.Read(k);
        void Set(string k,int value)=>s.Set(k,value);
        void Add(string k,int value=1)=>s.Add(k,value);
        int days=V("days"), pressure=V("pressure");
        void Describe(string title,string info,string goal,bool achieved,string? crisis=null)
        {
            b.Describe(title,$"{n.Leader?.Name??"Vacancy"} · {era}\n{info}\nGoal · {goal}");
            b.Badge(goal,achieved);
            if(crisis!=null)b.Warn(crisis);
        }
        void Act(string id,string label,string tip,int cost,string? reason,int ai,Func<string> action)=>
            b.Offer(id,label,tip,cost,reason,ai,action);
        IEnumerable<Settlement> Towns()=>State.Settlements.Values.Where(t=>t.Nation==n.Id && t.AbandonedDay==null && Occupant(t)==null);
        IEnumerable<Building> Sites()=>ReviewSites(n.Id).Where(site=>InstitutionalHost(n,site));
        switch(s.Number)
        {
            case 88:
            {
                int profit=V("profit"), invest=V("services");
                Describe("Public enterprise exchange",$"Trading house {V("trade")} wins · Workshops {V("industry")} wins · Tender {days} days · Uncommitted profit {profit} gold\n"+
                    "Trade competes on net revenues. Workshops compete on net tools and textiles. Profits are claims on real treasury receipts, spent only once.",
                    "Fund four services from market profits",invest>=4,pressure>=3?"The enterprises are running at a loss. Suspend the tender or restructure.":null);
                Act("tender","Open enterprise tender",$"Compare daily output for {5+grade} days. The leading sector gains 8% productivity.",4,
                    days>0?"A tender is open.":null,72,()=>{Set("days",5+grade);Set("pressure",0);Set("trade",0);Set("industry",0);Set("backed",0);return "Competitive trading began.";});
                Act("services","Invest public profits","Spend two gold from realised earnings on public care. Recovery +3% per service.",0,
                    profit<2 || n.Treasury<2?"Requires two gold in realised profit and treasury.":invest>=5?"All services funded.":null,n.Treasury>=s.Reserve+2?82:0,()=>
                    {
                        n.Spend(Resource.Gold,2);Add("profit",-2);Add("services");
                        CollectiveSide(s,PoliticalInterest.Labour,4);return "Profits funded a care service.";
                    });
                Act("suspend","Suspend competition","Close the tender and clear enterprise losses. End sector bonuses.",0,
                    days==0 && pressure==0?"Exchange closed.":null,pressure>=3?97:0,()=>
                    {Set("days",0);Set("pressure",0);Set("industry",0);Set("trade",0);Set("challenge",0);return "Both enterprises accepted restructuring.";});
                break;
            }
            case 89:
            {
                var election=CurrentElection(n);
                int support=n.Ministry.Approval+V("canvas")+(election?.Coalition==true?8:0)+PoliticalIdentity.Weight(n,PoliticalAxis.Equality)*2;
                bool valid=days>0 && V("term")==n.Leader?.Sequence;
                Describe("The welfare mandate",$"Public backing {Math.Clamp(support,0,100)}% · Majority required · Mandate {days} days · Clinics {V("welfare")} · Public stakes {V("ownership")}\n"+
                    "The incumbent’s electoral coalition adds eight points. A change of leader ends the mandate. Each pledge requires a fresh campaign.",
                    "Deliver both welfare and public ownership pledges",V("welfare")>0 && V("ownership")>0,
                    pressure>0?"An electoral pledge lapsed. Rebuild support and deliver a new commitment.":null);
                Act("campaign","Campaign for a mandate",$"At 51% backing secure {3+grade} days to deliver. Otherwise build ten points of support.",3,
                    valid?"The current campaign won.":V("welfare")==4&&V("ownership")==4?"All campaign pledges funded.":null,79,()=>
                    {
                        if(support<51){Set("canvas",Math.Min(60,V("canvas")+10));return "Canvassing gained ten points.";}
                        Set("days",3+grade);Set("term",n.Leader!.Sequence);Set("canvas",0);return "A mandate was secured.";
                    });
                foreach(bool welfare in new[]{true,false})
                {
                    string key=welfare?"welfare":"ownership";
                    Act(key,welfare?"Expand public welfare":"Acquire public enterprise",welfare?"Gain 4% recovery.":"Gain 4% industry. Independent merchants object.",5,
                        !valid?"Win a current mandate.":V(key)>=4?"Fully funded.":null,V("pledge")== (welfare?1:2)?101:V(key)<=V(welfare?"ownership":"welfare")?83:43,()=>
                        {
                            ResolveSocialPledge(n,welfare?1:2);
                            Set("days",0);Add(key);Set("pressure",0);
                            CollectiveSide(s,welfare?PoliticalInterest.Labour:PoliticalInterest.Commerce,welfare?6:-5);
                            return "The electoral commitment was delivered.";
                        });
                }
                Act("apology","Withdraw a broken pledge","Clear the broken promise and lose six authority.",0,pressure==0?"No broken pledge.":null,93,()=>
                {s.Legitimacy=Math.Max(0,s.Legitimacy-6);Set("pressure",0);return "The premier withdrew the promise.";});
                break;
            }
            case 90:
            {
                var household=CollectiveWorker(n,V("family"));
                var prior=CollectiveWorker(n,V("servedFamily"));
                var next=local.Where(c=>household==null || HouseholdAccount(c)!=HouseholdAccount(household))
                    .OrderBy(c=>prior!=null&&HouseholdAccount(c)==HouseholdAccount(prior)).ThenByDescending(c=>c.Hunger).ThenBy(c=>c.Wealth).FirstOrDefault();
                int reserve=V("floor")+1;
                var meal=CollectiveMeal(n,household,reserve);
                Describe("Communal pantry agreements",$"Signer {household?.Name??"none"} · Minimum {reserve} days · Meals {V("served")} · Waiting {pressure} days\n"+
                    "Household agreements draw a single accessible serving. The national emergency reserve always takes priority.",
                    "Serve four household agreements",V("served")>=4,pressure>=4?"A household is still waiting. Deliver food or release the agreement.":null);
                Act("store","Charter the communal pantry",$"Improve storage by {8+grade*2}% and sign {next?.Name} for a household serving.",3,
                    V("store")!=0?"Pantry established.":next==null?"No eligible signer.":null,95,()=>
                    {Set("store",8+grade*2);Set("family",next!.Id);return $"{next.Name} signed the first agreement.";});
                Act("next","Sign another household",$"Offer the pantry agreement to {next?.Name}.",0,
                    V("store")==0 || household!=null?"Charter the pantry and close the current agreement.":next==null?"No eligible household.":null,74,()=>
                    {Set("family",next!.Id);Set("pressure",0);return $"{next.Name} signed a pantry agreement.";});
                Act("serve","Issue the household meal",$"Use {Rules.Meal:0.##} food on site. Reduce hunger and close the agreement.",0,meal.Reason,93,()=>
                {Set("servedFamily",household!.Id);Set("family",V("alternate"));Set("alternate",0);Set("pressure",0);return CollectiveServe(n,household,meal.Store,meal.Kind,"served");});
                Act("floor","Revise the local reserve","Cycle through one to five protected days of food.",0,null,0,()=>
                {Set("floor",reserve%5);return $"Reserve set at {V("floor")+1} days.";});
                Act("release","Release the agreement","Cancel the claim. Lose four trust.",0,household==null?"No agreement.":null,pressure>=4?88:0,()=>
                {Set("family",V("alternate"));Set("alternate",0);Set("pressure",0);s.Trust=Math.Max(0,s.Trust-4);return "Household consent withdrawn.";});
                break;
            }
            case 91:
            {
                int count=V("members");
                var site=Sites().Where(x=>Rules.Buildings[x.Kind].Recipe!=null && x.Id!=V("plant0") && x.Id!=V("plant1"))
                    .MinBy(x=>x.Id);
                Describe("Factory maintenance union",$"Plants {count}/2 · Shared batches {V("batches")} · Service reserve {V("spares")} · Overdue maintenance {pressure}\n"+
                    "Each completed factory batch consumes a service credit. An indebted network loses industrial productivity.",
                    "Service ten batches across two plants",count==2 && V("batches")>=10 && pressure==0,
                    pressure>=3?"The network is unable to service its factories. Buy maintenance credits or suspend the network.":null);
                Act("network","Organise maintenance union",$"Establish a maintenance reserve of {6+grade} service credits.",5,
                    V("network")>0?"Union established.":null,88,()=>{Set("network",1);Set("spares",6+grade);return "Maintenance union founded.";});
                Act("join","Admit a factory",site==null?"Complete a processing plant.":$"Add {Rules.Buildings[site.Kind].Name} #{site.Id}. Gain 6% industry while serviced.",1,
                    V("network")==0?"Organise the union.":count>=2?"Both seats filled.":site==null?"No eligible plant.":null,87,()=>
                    {Set("plant"+count,site!.Id);Set("baseline"+count,site.Factory?.Batches??0);Add("members");return $"Factory #{site.Id} joined.";});
                Act("maintain","Pool maintenance crews","Use six new credits to cover arrears first. Store the balance.",3,
                    V("network")==0 || V("spares")>=12?"Requires an active union and space for credits.":null,pressure>0 || V("spares")<2?99:0,()=>
                    {Set("pressure",Math.Max(0,pressure-6));Add("spares",Math.Max(0,6-pressure));CollectiveSide(s,PoliticalInterest.Industry,4);return "Maintenance crews were funded.";});
                Act("suspend","Suspend the network","Release member plants, clear obligations and surrender all service credits.",0,
                    V("network")==0?"No network.":null,pressure>=5?79:0,()=>
                    {Set("members",0);Set("network",0);Set("spares",0);Set("pressure",0);Set("plant0",0);Set("plant1",0);return "Factories resumed independent maintenance.";});
                break;
            }
            case 92:
            {
                int count=V("waiting"), head=V("applicant0");
                var first=CollectiveWorker(n,head);
                var applicant=local.Where(c=>Enumerable.Range(0,count).All(i=>CollectiveWorker(n,V("applicant"+i)) is not {} queued||HouseholdAccount(c)!=HouseholdAccount(queued)))
                    .OrderBy(c=>c.Home!=0).ThenBy(c=>c.Wealth).FirstOrDefault();
                string waiting=string.Join(" → ",Enumerable.Range(0,count).Select(i=>CollectiveWorker(n,V("applicant"+i))?.Name??"departed"));
                Describe("Public fuelwood queue",$"{count}/{3+grade} applicants · {V("issued")} grants · Head waiting {pressure} days\n{waiting}\n"+
                    "Applicants receive two units of reachable wood for household heating. The queue is public and priority changes cost authority.",
                    "Serve six households in order",V("issued")>=6,
                    pressure>=5?"The fuel queue has stalled. Restock locally or audit the waiting list.":null);
                Act("apply","Register a household",$"Place {applicant?.Name} at the back. Unhoused households register first.",0,
                    count>=3+grade?"Queue full.":applicant==null?"No new applicant.":null,62,()=>
                    {Set("applicant"+count,applicant!.Id);Add("waiting");return $"{applicant.Name} received ticket {count+1}.";});
                var reason=first==null?"No eligible applicant.":n.Amount(Resource.Wood)<2 || HasLocalInventories &&
                    AvailableNearby(n.Id,Resource.Wood,first.Position)<2?"Two units of local, unreserved wood required.":null;
                Act("issue","Grant fuelwood",$"Consume two wood and give {first?.Name} six happiness.",0,reason,n.Amount(Resource.Wood)>=12?78:0,()=>
                {
                    if(SpendNear(n.Id,Resource.Wood,2,first!.Position)<1.999f)return "Local stock was unavailable.";
                    first.Happiness=Math.Min(100,first.Happiness+6);CollectiveDequeue(s,0);Add("issued");return $"{first.Name} received fuelwood.";
                });
                Act("priority","Expedite the last ticket","Move the newest claim to the front. Lose four authority and restart the fairness record.",0,
                    count<2?"Need at least two tickets.":null,0,()=>
                    {int last=V("applicant"+(count-1));for(int i=count-1;i>=1;i--)Set("applicant"+i,V("applicant"+(i-1)));
                     Set("applicant0",last);Set("issued",0);s.Legitimacy=Math.Max(0,s.Legitimacy-4);return "Priority exception published.";});
                Act("audit","Audit the waiting list","Verify outstanding claims and reset the complaint clock. No stock is issued.",3,
                    pressure==0?"No waiting claims to review.":null,pressure>=4?92:0,()=>{Set("pressure",0);return "The queue passed public review.";});
                break;
            }
            case 93:
            {
                var owner=CollectiveWorker(n,V("holder"));int claims=V("credits");
                int transferable=Enumerable.Range(0,claims).Count(i=>s.Read("creditOwner"+i,V("holder"))==V("holder"));
                var recipient=local.Where(c=>c.Id!=owner?.Id && (owner==null || HouseholdAccount(owner)!=HouseholdAccount(c))).MinBy(c=>c.Wealth);
                Describe("Public labour service book",$"Registered builders {V("register")} · Holder {owner?.Name??"none"} · Service credits {claims}/{4+grade} · Redeemed {V("used")}\n"+
                    "The builder completing a public structure earns a credit. A registered holder may transfer their balance or redeem a public service.",
                    "Transfer service credits and redeem three",V("transfers")>0 && V("used")>=3,
                    pressure>0?"Completed work exceeded the credit limit. Redeem services or clear appeals.":null);
                Act("register","Open the builders’ register","Record the next completed public building, road or civic facility. Houses are excluded.",3,
                    V("register")>0?"Ledger active.":null,87,()=>
                    {Set("register",1);Set("cursor",State.History.Count);return "Future completions will earn entitlements.";});
                Act("transfer","Transfer the service book",$"Assign the selected holder’s {transferable} credits to {recipient?.Name} in a separate household. Other builders retain their credits.",0,
                    claims==0 || recipient==null?"Needs earned credits and another household.":null,owner==null || V("transfers")==0?82:0,()=>
                    {
                        for(int i=0;i<claims;i++)
                            if(s.Read("creditOwner"+i,V("holder"))==V("holder"))Set("creditOwner"+i,recipient!.Id);
                        Set("holder",recipient!.Id);Add("transfers");return $"{recipient.Name} received the balance.";
                    });
                Act("redeem","Redeem public care","Use one credit for +10 health and +5 happiness. Reduce outstanding appeals.",0,
                    claims==0 || owner==null?"No live holder with earned credits.":null,76,()=>
                    {owner!.Health=Math.Min(100,owner.Health+10);owner.Happiness=Math.Min(100,owner.Happiness+5);
                     int index=Enumerable.Range(0,claims).First(i=>s.Read("creditOwner"+i,V("holder"))==V("holder"));
                     for(int i=index;i<claims-1;i++)Set("creditOwner"+i,s.Read("creditOwner"+(i+1),V("holder")));
                     s.Accounts.Remove("creditOwner"+(claims-1));Add("credits",-1);Add("used");
                     if(claims>1)Set("holder",s.Read("creditOwner0",V("holder")));
                     Set("pressure",Math.Max(0,pressure-1));return $"{owner.Name} redeemed one service credit.";});
                Act("appeals","Hear service appeals","Resolve denied claims and restore labour relations.",2,pressure==0?"No appeals.":null,99,()=>
                    {Set("pressure",0);CollectiveSide(s,PoliticalInterest.Labour,5);return "The appeals panel compensated excluded workers.";});
                break;
            }
            case 94:
            {
                var next=Towns().OrderBy(t=>t.Id==V("region")).ThenBy(t=>t.Loyalty).FirstOrDefault();
                var town=CollectiveTown(n,V("region"));
                Describe("Federal supply schedules",$"Region {town?.Name??"unassigned"} · {days} days left · Qualified workdays {V("met")}/3 · Fulfilled schedules {V("fulfilled")}\n"+
                    "Credit requires local employment and matching national production. Store enough food before prioritising materials.",
                    "Deliver four regional schedules",V("fulfilled")>=4,pressure>0?"A regional plan failed. Negotiate reduced obligations before recommissioning.":null);
                Act("commission","Commission a regional plan",$"Ask {next?.Name} for three food-production days in {5+grade} days. Success improves regional loyalty.",3,
                    next==null?"No free region.":days>0?"Schedule active.":pressure>0?"Settle failed obligations.":null,86,()=>
                    {Set("region",next!.Id);Set("days",5+grade);Set("met",0);Set("materials",0);Set("shift",0);return $"{next.Name} accepted the food target.";});
                Act("materials","Substitute timber target","Replace food with timber, resetting qualified days. A local governor receives a request for public works.",0,
                    town==null || days<3 || V("materials")>0?"Requires at least three days on a food plan.":null,n.Production[1]>n.Production[0]?74:0,()=>
                    {Set("materials",1);Set("met",0);SetLocalPriority(n.Id,town!.Id,LocalPriority.PublicWorks);return "Timber substituted for food.";});
                Act("waiver","Negotiate regional relief","Settle failed quotas and restore four regional loyalty.",2,
                    pressure==0?"No missed quotas.":null,96,()=>{Set("pressure",0);if(town!=null)town.Loyalty=Math.Min(100,town.Loyalty+4);return "Regional obligations renegotiated.";});
                break;
            }
            default: CollectiveProvision(n,b,local,grade,era);break;
        }
    }

    private static void CollectiveDequeue(SeatState s,int index)
    {
        int size=s.Read("waiting");
        for(int i=index;i<size-1;i++)s.Set("applicant"+i,s.Read("applicant"+(i+1)));
        s.Set("applicant"+(size-1),0);s.Add("waiting",-1);
        if(index==0)s.Set("pressure",0);
    }
}
