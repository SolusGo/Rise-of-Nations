using E = Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    // National output means goods actually credited on the last closed day.
    // Plans never create a second copy of the goods they count.
    private static int CollectiveNet(Nation n,Resource r) =>
        Math.Clamp((int)Math.Floor(n.Production[(int)r]-n.Consumption[(int)r]),0,10000);
    private int CollectiveEra(Nation n) => CurrentAge(n.Id) switch
    {
        >=14=>4, >=11=>3, >=8=>2, >=5=>1, _=>0
    };

    private Settlement? CollectiveTown(Nation n,int id) =>
        State.Settlements.TryGetValue(id,out var town) && town.Nation==n.Id && town.AbandonedDay==null &&
        Occupant(town)==null ? town : null;

    private Building? CollectiveSite(Nation n,int id) =>
        State.Buildings.TryGetValue(id,out var site) && InstitutionalHost(n,site) ? site : null;

    private Citizen? CollectiveWorker(Nation n,int id) => Competitor(n,id) is {AgentMission:0} c ? c : null;

    private static void CollectiveSide(SeatState s,PoliticalInterest interest,int points)
    {
        int i=(int)interest;
        s.Relations[i]=Math.Clamp(s.Relations[i]+points,-30,30);
    }

    // Check both the national civilian reserve and the household's reachable
    // unreserved supply. Use lot-aware debits when individual foods are active.
    private (string? Reason,int Store,FoodKind Kind) CollectiveMeal(Nation n,Citizen? recipient,int reserve)
    {
        if(recipient==null)return ("No eligible household is present.",0,default);
        if(n.Amount(Resource.Food)<Rules.Meal+Math.Max(LockedReserve(n.Id),Rules.Meal*reserve*Population(n.Id)))
            return ("The civilian food reserve is protected.",0,default);
        if(!HasFood)
            return (HasLocalInventories && AvailableNearby(n.Id,Resource.Food,recipient.Position)<Rules.Meal
                ?"No unreserved food within reach.":null,0,default);
        int store=FoodStoreNear(n.Id,recipient.Position);
        if(store<0 || store>0 && !StoresNear(n.Id,Resource.Food,recipient.Position,LocalReach).Any(site=>site.Id==store))
            return ("The pantry is unreachable.",0,default);
        foreach(var kind in CollectiveFoods)
            if(FoodStock(n.Id,store,kind)>=Rules.Meal)return (null,store,kind);
        return ("A full serving of one suitable food is required at the local pantry.",0,default);
    }
    private static readonly FoodKind[] CollectiveFoods =
        [FoodKind.Provisions,FoodKind.Bread,FoodKind.Berries,FoodKind.Roots,FoodKind.PreparedMeals,
         FoodKind.CookedMeat,FoodKind.Vegetables,FoodKind.Potatoes,FoodKind.Fruits,FoodKind.PackagedMeals,FoodKind.FabricatedMeals];

    private string CollectiveServe(Nation n,Citizen recipient,int store,FoodKind kind,string record)
    {
        float served=HasFood?TakeFood(n.Id,store,kind,Rules.Meal):SpendNear(n.Id,Resource.Food,Rules.Meal,recipient.Position);
        if(HasFood)n.UsedToday[(int)Resource.Food]+=served;
        if(served<=0)return "No food was available.";
        recipient.Hunger=Math.Max(0,recipient.Hunger-12*served/Rules.Meal);
        if(served+.001f>=Rules.Meal)
        {
            recipient.Happiness=Math.Min(100,recipient.Happiness+3);
            n.Seat.Add(record,1);
        }
        return $"{recipient.Name} received {served:0.##} food from local stock.";
    }

    private void CollectiveBoard(Nation n,SeatBoard b)
    {
        var s=n.Seat;
        int grade=CollectiveEra(n);
        string era=grade switch {0=>"Local records",1=>"Regional ledgers",2=>"Industrial accounts",3=>"National statistics",_=>"Automated planning"};
        var local=Trials(n).Where(c=>c.AgentMission==0).ToArray();
        var delegatePool=local.Where(c=>c.Id!=n.Leader?.Citizen).ToArray();
        var hungry=local.OrderByDescending(c=>c.Hunger).ThenBy(c=>c.Wealth).FirstOrDefault();
        int V(string key,int fallback=0)=>s.Read(key,fallback);
        void Set(string key,int value)=>s.Set(key,value);
        void Add(string key,int value=1)
        {
            if(key=="pressure")s.Set(key,Math.Clamp(V(key)+value,0,20));
            else s.Add(key,value);
        }
        void Describe(string name,string detail,string goal,bool achieved,string? crisis=null)
        {
            b.Describe(name,$"{n.Leader?.Name??"Vacancy"} · {era}\n{detail}\nGoal · {goal}");
            b.Badge(goal,achieved);
            if(crisis!=null)b.Warn(crisis);
        }
        void Act(string id,string title,string tooltip,int price,string? block,int priority,Func<string> action) =>
            b.Offer(id,title,tooltip,price,block,priority,action);
        IEnumerable<Settlement> Towns()=>State.Settlements.Values.Where(t=>t.Nation==n.Id && t.AbandonedDay==null && Occupant(t)==null);
        int days=V("days"), pressure=V("pressure");
        switch(s.Number)
        {
            case 81:
            {
                int agreements=0;
                for(int i=0;i<8;i++)if(V("contract"+i)>0)agreements++;
                Describe("Collective bargaining",$"Organised professions {agreements} · Unpaid settlements {pressure} · Wages transferred {V("paid")} gold\n"+
                    $"Each agreement lasts {5+grade} days. Pay a named shop steward one gold daily above the treasury reserve. Each profession adds 3% production.",
                    "Maintain three simultaneous profession agreements",agreements>=3 && pressure==0,
                    pressure>=3?"A strike has reduced production. Mediate or allow unfunded terms to lapse.":null);
                foreach(var group in local.GroupBy(Interest))
                {
                    int sector=(int)group.Key;
                    var rep=group.MinBy(c=>c.Wealth)!;
                    int remaining=V("contract"+sector);
                    Act("sign-"+sector,"Bargain · "+group.Key,$"{rep.Name} represents this profession. The agreement improves its legislative standing.",2,
                        remaining>0?$"{remaining} days left.":V("arrears"+sector)>0?"Settle the former steward’s arrears before signing again.":null,agreements<3?72:0,()=>
                        {
                            Set("contract"+sector,5+grade);Set("rep"+sector,rep.Id);
                            CollectiveSide(s,group.Key,9);return $"{rep.Name} signed for {group.Key}.";
                        });
                }
                Act("mediate","Arbitrate grievances","End a strike. Clear grievances without extending expiring contracts.",4,
                    pressure==0?"No unsettled claims.":null,97,()=>{Set("pressure",0);return "The arbitrator settled outstanding disputes.";});
                Act("release","Release the shortest contract","End a pay commitment immediately. Lose support among its members.",0,
                    agreements==0?"No current agreement.":null,n.Treasury<=s.Reserve?89:0,()=>
                    {
                        int i=Enumerable.Range(0,8).Where(j=>V("contract"+j)>0).MinBy(j=>V("contract"+j));
                        Set("contract"+i,0);CollectiveSide(s,(PoliticalInterest)i,-12);return $"{(PoliticalInterest)i} left the bargaining table.";
                    });
                break;
            }
            case 82:
            {
                var members=local.Where(c=>c.Unit==null).ToArray();
                int pool=V("surplus"), yes=members.Count(c=>c.Wealth>=5 || c.Happiness>=55 || c.Workplace>0);
                int payout=Math.Min(Math.Min(pool,(int)Math.Min(100,n.Treasury)),Math.Min(members.Length,2+grade));
                Describe("Members’ surplus ballot",$"{members.Length} civilian delegates · Investment {yes} votes · Dividend {members.Length-yes} votes\n"+
                    $"Retained surplus {pool} gold · Invested {V("capital")}/5 · Dividends {V("dividends")} gold. Only closed-day net receipts may be distributed.",
                    "Reinvest twice and distribute four gold",V("capital")>=2 && V("dividends")>=4,
                    pressure>=3?"Members are withholding cooperation. Share surplus or hold a new ballot.":null);
                Act("invest","Invest in the enterprise","A member majority funds equipment for +3% industry. Members expecting dividends lose patience.",4,
                    yes*2<members.Length || yes==0?"Needs support from half the members.":V("capital")>=5?"Fully equipped.":null,pool<3?72:30,()=>
                    {Add("capital");Add("pressure");return $"{yes} members backed the investment.";});
                Act("dividend","Vote a surplus dividend",$"Pay one retained gold each to the {payout} poorest members. A ballot can authorise a minority proposal.",0,
                    payout==0?"Wait for retained net revenue.":yes*2>members.Length && V("mandate")==0?"Call a distribution ballot first.":null,n.Treasury-payout>=s.Reserve?94:0,()=>
                    {
                        n.Spend(Resource.Gold,payout);
                        foreach(var c in members.OrderBy(c=>c.Wealth).Take(payout))c.Wealth++;
                        Add("surplus",-payout);Add("dividends",payout);Set("mandate",0);Set("pressure",0);
                        return $"{payout} members received a gold dividend.";
                    });
                Act("vote","Call a distribution ballot","The poorest members can secure a dividend vote. Settle two points of discontent.",0,
                    V("mandate")>0 && pressure==0?"A mandate already exists.":null,pool>0 || pressure>1?92:20,()=>
                    {Set("mandate",1);Set("pressure",Math.Max(0,pressure-2));return "A distribution vote is scheduled.";});
                Act("return","Release dividend claims","Withdraw the claim on treasury receipts. Members lose confidence.",0,
                    pool==0?"No retained receipts.":null,0,()=>{Set("surplus",0);Add("pressure",2);return $"Released claims on {pool} gold.";});
                break;
            }
            case 83:
            {
                int until=V("deadline"), quota=V("quota"), output=V("output");
                Describe("Two-year production plan",$"Net food {output}/{quota} · Review day {until} · Completed plans {V("plans")} · Rations redistributed {V("rations")}\n"+
                    "A fixed opening population sets the target. Surplus goes to an actual resident only when accessible food exceeds the reserve.",
                    "Finish a two-year plan and distribute five meals",V("plans")>0 && V("rations")>=5,
                    pressure>0?"The plan missed its quota. Rebase on current needs or review the shortfall.":null);
                Act("plan","Issue a two-year plan",$"Target {2*CampaignDate.DaysPerYear} days of net food. Harvest +{8+grade*2}%, industry −6%.",6,
                    until>0?"Plan in force.":null,85,()=>
                    {
                        Set("quota",Math.Max(1,Population(n.Id))*CampaignDate.DaysPerYear);
                        Set("deadline",Day+2*CampaignDate.DaysPerYear);Set("output",0);Set("issued",0);Set("pressure",0);Set("boost",8+grade*2);
                        Set("annual",0);Set("mobilised",0);Set("exception",0);
                        return $"Plan due day {V("deadline")}.";
                    });
                var meal=CollectiveMeal(n,hungry,3);
                Act("share","Redistribute a serving",$"{hungry?.Name} receives a meal from reachable stock. Preserve three days’ food.",0,
                    output<=V("issued")?"No unallocated plan output.":meal.Reason,82,()=>
                    {Add("issued",(int)Math.Ceiling(Rules.Meal));return CollectiveServe(n,hungry!,meal.Store,meal.Kind,"rations");});
                Act("revise","Review the planning bureau","End an active plan or close its shortfall. Lose five authority.",0,
                    until==0 && pressure==0?"No plan under review.":null,pressure>0?96:0,()=>
                    {Set("deadline",0);Set("pressure",0);Set("output",0);Set("issued",0);Set("mobilised",0);s.Legitimacy=Math.Max(0,s.Legitimacy-5);return "Planning targets withdrawn.";});
                break;
            }
            case 84:
            {
                int stake=V("stake",2);
                Describe("The mixed economy",$"Public shares {stake}/5 · Independent shares {5-stake}/5 · Household discontent {pressure}/10\n"+
                    $"Every public share favours civic construction. Independent shares favour trade. Extreme ownership strains the other sector. Municipal charters last {4+grade} days.",
                    "Balance ownership for twelve days",V("balance")>=12,pressure>=6?"The excluded sector is protesting. Restore balance or charter household enterprises.":null);
                Act("nationalise","Buy a public stake","Convert one independent share. Increase Labour support at the expense of Commerce.",4,
                    stake>=5?"Full public ownership.":null,stake<2?88:0,()=>
                    {Set("stake",stake+1);CollectiveSide(s,PoliticalInterest.Labour,6);CollectiveSide(s,PoliticalInterest.Commerce,-6);return "Added a public share.";});
                Act("license","License an independent enterprise","Shift one public share to independent operation. Commerce gains support.",2,
                    stake==0?"No public share remains.":null,stake>3?88:0,()=>
                    {Set("stake",stake-1);CollectiveSide(s,PoliticalInterest.Commerce,6);CollectiveSide(s,PoliticalInterest.Labour,-6);return "Independent licence issued.";});
                Act("charter","Charter household enterprises","Improve construction and trade together. Ease five points of discontent.",3,
                    days>0?$"{days} charter days left.":null,pressure>3?99:40,()=>
                    {Set("days",4+grade);Set("pressure",Math.Max(0,pressure-5));return "Households gained access to both sectors.";});
                break;
            }
            case 85:
            {
                int links=V("links"), deliveries=V("loads");
                Describe("Syndicate supply compact",$"Timber and ore pact {days} days · Matched production days {links} · Support deliveries {deliveries} · Shortfalls {pressure}\n"+
                    "Producers coordinate timber and iron. A timber-only day creates a claim on metal workers. Support from the other union clears a claim.",
                    "Match output on eight days",links>=8,pressure>=4?"The unions have stopped coordinating. Fund mutual support or renegotiate.":null);
                Act("pact","Sign an industrial compact",$"Connect timber and ore producers for {7+grade} days. Gain material productivity while obligations are met.",4,
                    days>0?"Compact in force.":null,82,()=>{Set("days",7+grade);CollectiveSide(s,PoliticalInterest.Industry,6);return "Industrial unions accepted joint scheduling.";});
                Act("assist","Fund a union support crew","Resolve two delivery shortfalls and improve labour relations.",2,
                    pressure==0?"No support calls.":null,96,()=>{Set("pressure",Math.Max(0,pressure-2));Set("missing",0);Add("loads");CollectiveSide(s,PoliticalInterest.Labour,4);return "Support crew dispatched.";});
                Act("chain","Prioritise ore carriers","Divert farm haulers towards industry. Hauling +10%, harvest −5%. Toggle again to restore.",0,
                    days==0?"A supply compact is required.":null,V("chain")==0 && pressure>0 && n.MealCoverage>=1?65:0,()=>
                    {Set("chain",1-V("chain"));return V("chain")==1?"Ore carriers prioritised.":"Normal distribution restored.";});
                break;
            }
            case 86:
            {
                var host=CollectiveTown(n,V("town"));
                var speaker=CollectiveWorker(n,V("delegate"));
                var next=Towns().OrderBy(t=>t.Id==V("town")).ThenBy(t=>t.Loyalty).FirstOrDefault();
                var candidate=delegatePool.FirstOrDefault(c=>c.Id!=V("delegate"))??local.FirstOrDefault();
                Describe("Regional workers’ councils",$"Host {host?.Name??"none"} · Delegate {speaker?.Name??"vacant"} · Mandate {days} days · Agreements {V("agreements")}\n"+
                    "A regional assembly can request a food or public works priority from the local governor. Unused mandates cost trust.",
                    "Coordinate four regional assemblies",V("agreements")>=4,pressure>0?"The assembly lost its delegate. Convene the council again.":null);
                Act("convene","Convene the workers’ council",$"{candidate?.Name} represents {next?.Name} for {4+grade} days. Rotate between settlements.",3,
                    candidate==null || next==null?"Needs a resident and a free settlement.":days>0?"Mandate active.":null,84,()=>
                    {Set("town",next!.Id);Set("delegate",candidate!.Id);Set("days",4+grade);Set("pressure",0);return $"{candidate.Name} took the floor in {next.Name}.";});
                foreach(bool food in new[]{true,false})
                    Act(food?"grain":"build",food?"Request grain production":"Request local works","Improve host loyalty and petition its governor. Governor restrictions still apply.",1,
                        days==0 || host==null || speaker==null?"A current delegation is required.":null,food==(n.MealCoverage<1)?80:60,()=>
                        {
                            bool changed=SetLocalPriority(n.Id,host!.Id,food?LocalPriority.Food:LocalPriority.PublicWorks);
                            host.Loyalty=Math.Min(100,host.Loyalty+3);speaker!.Happiness=Math.Min(100,speaker.Happiness+3);
                            Set("days",0);Add("agreements");Set("focus",food?1:2);Set("lastCouncil",host.Id);
                            return $"{host.Name} gained loyalty. "+(changed?"Governor accepted.":"Local priority unchanged.");
                        });
                break;
            }
            case 87:
            {
                int plots=V("plots");
                var household=local.Where(c=>Enumerable.Range(0,plots).All(i=>CollectiveWorker(n,V("farmer"+i)) is not {} old ||
                    HouseholdAccount(old)!=HouseholdAccount(c))).OrderBy(c=>c.Home!=0).ThenBy(c=>c.Wealth).FirstOrDefault();
                Describe("Household allotments",$"Assigned plots {plots}/{3+grade} · Collective harvests {V("harvests")} · Days without harvest {pressure}\n"+
                    "Give priority to unhoused and poor families. Each separate household adds 2% harvest and costs 1% industrial capacity.",
                    "Share three harvests among three households",plots>=3 && V("harvests")>=3,
                    pressure>=7?"A failed harvest threatens the allotments. Rotate plots or organise harvest labour.":null);
                Act("allot","Assign land by need",$"Give {household?.Name} a household allotment.",3,
                    plots>=3+grade?"No plots left.":household==null?"No unrepresented household.":null,73,()=>
                    {Set("farmer"+plots,household!.Id);Add("plots");household.Happiness=Math.Min(100,household.Happiness+4);return $"{household.Name} received land rights.";});
                Act("harvest","Organise common harvest labour","Add 10% harvest for four days and reduce missed-harvest pressure by three.",2,
                    days>0?"Labour already organised.":null,pressure>=3?98:50,()=>
                    {Set("days",4);Set("pressure",Math.Max(0,pressure-3));return "A four-day common harvest was arranged.";});
                Act("rotate","Return a plot to fallow","Release the newest plot and clear harvest pressure.",0,
                    plots==0?"No allocated plots.":null,pressure>=6?89:0,()=>
                    {Set("farmer"+(plots-1),0);Add("plots",-1);Set("pressure",0);return "A plot returned to fallow.";});
                break;
            }
            default: CollectiveServices(n,b,local,grade,era);break;
        }
        if(s.Number<=87)CollectiveBargains(n,b,local,grade);
        else if(s.Number<=94)CollectiveBenefits(n,b,local,grade);
        else CollectiveCommitments(n,b,local,grade);
    }
}
