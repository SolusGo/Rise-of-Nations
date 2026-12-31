namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static void CollectiveDetail(SeatBoard b,string detail)=>b.Describe(b.Title,b.Briefing+"\n"+detail);
    private void CollectiveRecord(Nation n,Citizen? actor,string title,string detail,int trust=0)
    {
        Minute(n,title,detail,trust);
        if(actor==null)actor=State.Citizens.GetValueOrDefault(n.Leader?.Citizen??0);
        if(actor!=null)Record(HistoricalEventKind.Organisation,n.Id,actor.Id,actor.PersonalName,actor.Position,title+" · "+detail);
    }
    private static bool CollectiveVolunteer(Citizen c)=>MandateCivilian(c)&&c.Health>=45&&c.Happiness>=45&&
        c.Hunger<20&&c.Court==null&&c.Migration==null&&c.ShortMeals==0;

    private void CollectiveBargains(Nation n,SeatBoard b,Citizen[] local,int grade)
    {
        var s=n.Seat;
        int R(string key)=>s.Read(key);
        int days=R("days"),pressure=R("pressure");
        switch(s.Number)
        {
            case 81:
            {
                int total=0;
                for(int i=0;i<8;i++)
                {
                    int due=R("arrears"+i);
                    if(due==0)continue;
                    total+=due;
                    int group=i;
                    var payee=CollectiveWorker(n,R("rep"+group));
                    b.Offer("backpay-"+i,"Settle "+(PoliticalInterest)i+" arrears",
                        $"Transfer {due} unpaid wages to {payee?.PersonalName??"the steward"}. Arbitration alone cannot cancel wage claims. Preserve the treasury reserve.",due,
                        payee==null?"A missing steward’s case closes at the next review.":n.Treasury<s.Reserve+due?"Restore funds above the reserve.":null,105,()=>{
                            payee!.Wealth+=due;payee.Happiness=Math.Min(100,payee.Happiness+due*2);
                            s.Set("arrears"+group,0);s.Add("paid",due);s.Set("pressure",Math.Max(0,pressure-due));
                            CollectiveSide(s,(PoliticalInterest)group,5);
                            return $"{payee.PersonalName} received {due} gold in back pay.";
                        });
                }
                CollectiveDetail(b,$"Outstanding wages {total} gold · {R("unclaimed")} claims closed on departure.");
                break;
            }
            case 82:
            {
                var voters=local.Where(c=>c.Unit==null).OrderBy(c=>c.Wealth).ThenBy(c=>c.Id).ToArray();
                var backers=voters.Where(c=>c.Happiness>=50||c.Workplace>0).ToArray();
                var beneficiaries=voters.DistinctBy(HouseholdAccount).Take(2).ToArray();
                string names=string.Join(" and ",beneficiaries.Select(c=>c.PersonalName));
                b.Offer("splitVote","Put a split budget to members",
                    $"{backers.Length}/{voters.Length} support. With a strict majority, use four retained gold for one equipment level and one gold each for {names}. Clear discontent.",
                    4,R("mandate")==0?"Call a distribution ballot first.":R("surplus")<4?"Wait for four retained gold.":R("capital")>=5?"No further investment needed.":
                    beneficiaries.Length<2||backers.Length*2<=voters.Length?"Two households and a member majority are required.":null,
                    R("capital")<2||pressure>=2?99:65,()=>{
                        s.Add("surplus",-4);s.Add("capital",1);s.Add("dividends",2);s.Set("mandate",0);s.Set("pressure",0);
                        foreach(var member in beneficiaries)member.Wealth++;
                        s.Add("jointBudgets",1);
                        return "The members bought equipment and distributed two gold.";
                    });
                break;
            }
            case 83:
            {
                if(R("deadline")==0)break;
                int half=R("deadline")-CampaignDate.DaysPerYear;
                CollectiveDetail(b,Day<half?$"Year-one audit due day {half}.":R("annual")==2?"Behind schedule at the year-one audit.":"The first year has closed.");
                b.Offer("catchUp","Redirect industry to the harvest",
                    $"Once after a failed audit, add 12% harvest and lose another 12% industry for {4+grade} days. Lose three authority. The quota and deadline stay fixed.",2,
                    R("annual")!=2?"The first-year audit must find a shortfall.":R("exception")>0?"Emergency allocation already used.":null,
                    R("output")*2<R("quota")?94:0,()=>{
                        s.Set("exception",1);s.Set("mobilised",4+grade);s.Legitimacy=Math.Max(0,s.Legitimacy-3);
                        return "Industry has released capacity for the next harvest.";
                    });
                break;
            }
            case 84:
            {
                int stake=s.Read("stake",2);
                var current=CollectiveWorker(n,R("tenant"));
                var candidate=local.Where(c=>CollectiveVolunteer(c)&&c.Id!=n.Leader?.Citizen).MinBy(c=>c.Wealth);
                if(current!=null)CollectiveDetail(b,$"{current.PersonalName} shares profits through day {R("leaseEnd")} · earnings {R("leasePaid")}.");
                b.Offer("enterpriseLease","Offer a shared enterprise lease",
                    $"{candidate?.PersonalName??"A willing household"} receives one treasury gold on each profitable day for {3+grade} days. Keep public shares between one and four. Cancelling at either extreme adds three grievances.",1,
                    candidate==null?"No willing civilian.":days==0?"Charter the household sector first.":stake is 0 or 5?"Retain independent and public ownership.":R("tenant")>0?"A lease is active.":null,
                    CollectiveNet(n,Resource.Gold)>0?90:0,()=>{
                        s.Set("tenant",candidate!.Id);s.Set("leaseEnd",Day+3+grade);s.Set("leasePaid",0);
                        return candidate.PersonalName+" signed a mixed ownership lease.";
                    });
                break;
            }
            case 85:
            {
                if(R("missing")==0||pressure==0)break;
                var resource=(Resource)R("missing");
                int units=resource==Resource.Wood?2:1;
                b.Offer("warehouseCall","Draw on the union depot",
                    $"Use {units} local {resource} to meet the last one-sided delivery. Resolve three shortfalls and improve relations with Industry. This cannot count as new production.",0,
                    !CanPayNearby(n.Id,new(){[resource]=units},n.Capital)?"No accessible supply at the capital.":null,
                    n.Amount(resource)>=units*3?102:0,()=>{
                        SpendNear(n.Id,resource,units,n.Capital);s.Set("pressure",Math.Max(0,pressure-3));s.Set("missing",0);s.Add("loads",1);
                        CollectiveSide(s,PoliticalInterest.Industry,5);return "The depot met a delivery obligation.";
                    });
                break;
            }
            case 86:
            {
                var host=CollectiveTown(n,R("lastCouncil"));var speaker=CollectiveWorker(n,R("delegate"));
                int reach=16+grade*6;
                bool output=R("focus")==1?CollectiveNet(n,Resource.Food)>0:CollectiveNet(n,Resource.Wood)>0;
                b.Offer("ratifyLocal","Ratify district production",
                    $"The delegate must remain within {reach} tiles of {host?.Name??"the host"} after agreement. Verify local employment and net {(R("focus")==1?"food":"timber")} output for five loyalty and three trust.",0,
                    days>0||R("ratified")==R("agreements")?"Conclude a new council agreement first.":host==null||speaker==null||speaker.Position.DistanceTo(host.Center)>reach?"The delegate must attend the host.":host.ResidentsEmployed==0||!output?"Wait for employment and a matching net surplus.":null,
                    93,()=>{
                        s.Set("ratified",R("agreements"));MandateLoyalty(host!,5);CollectiveRecord(n,speaker,"Regional accord",host!.Name+" ratified the agreement.",3);
                        return speaker!.PersonalName+" confirmed local participation.";
                    });
                break;
            }
            case 87:
            {
                if(R("shares")==0)break;
                int slot=-1;
                Citizen? recipient=null;
                for(int i=0;i<R("shares");i++)
                {
                    var c=CollectiveWorker(n,R("share"+i));
                    if(c==null||!Enumerable.Range(0,R("plots")).Any(k=>R("farmer"+k)==c.Id))continue;
                    if(recipient==null||c.Hunger>recipient.Hunger){recipient=c;slot=i;}
                }
                var meal=CollectiveMeal(n,recipient,2);
                b.Offer("allotmentMeal","Distribute the common harvest",
                    $"Issue one serving to {recipient?.PersonalName??"an eligible holder"} from reachable food. Reserve two days of supply. Each allotment receives one share per harvest.",0,
                    meal.Reason,recipient?.Hunger>0?90:54,()=>{
                        string result=CollectiveServe(n,recipient!,meal.Store,meal.Kind,"sharedMeals");
                        s.Set("share"+slot,0);return result;
                    });
                break;
            }
        }
    }
}
