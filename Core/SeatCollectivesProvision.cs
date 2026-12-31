using B = Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void CollectiveProvision(Nation n,SeatBoard b,Citizen[] local,int grade,string era)
    {
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        void Set(string key,int value)=>s.Set(key,value);
        void Add(string key,int value=1)=>s.Add(key,value);
        int days=V("days"), pressure=V("pressure");
        void Describe(string title,string info,string goal,bool achieved,string? crisis=null)
        {
            b.Describe(title,$"{n.Leader?.Name??"Vacancy"} · {era}\n{info}\nGoal · {goal}");
            b.Badge(goal,achieved);
            if(crisis!=null)b.Warn(crisis);
        }
        void Act(string id,string title,string text,int cost,string? problem,int ai,Func<string> apply)=>
            b.Offer(id,title,text,cost,problem,ai,apply);
        IEnumerable<Building> Sites()=>ReviewSites(n.Id).Where(site=>InstitutionalHost(n,site));
        switch(s.Number)
        {
            case 95:
            {
                var proposer=CollectiveWorker(n,V("proposer"));
                int votes=local.Count(c=>CollectiveBallot(c,V("motion"))||c.Id==V("seconder")&&CollectiveVolunteer(c));
                bool carried=votes*2>local.Length;
                Describe("Citizen production ballot",$"Proposer {proposer?.Name??"none"} · {(V("motion")==1?"Food":"Timber")} target · {votes}/{local.Length} delegates support · {V("output")}/{V("quota")} output · {days} days left\n"+
                    "Citizens propose a local investment. A strict majority of the sampled assembly must back it before production counts.",
                    "Meet three citizen targets",V("met")>=3,pressure>=2?"Two proposals have failed. Hold a public review to reopen nominations.":null);
                foreach(bool food in new[]{true,false})
                {
                    var candidate=food?local.MaxBy(c=>c.Hunger):local.MaxBy(c=>c.Wealth);
                    Act(food?"food":"wood",food?"Nominate food project":"Nominate timber project",$"{candidate?.Name} requests {4+grade} units in four production days.",0,
                        days>0 || pressure>=2?"Complete the investment or review failed motions.":candidate==null?"No sponsor.":null,
                        proposer==null?(food?80:61):0,()=>
                        {Set("motion",food?1:2);Set("proposer",candidate!.Id);Set("quota",4+grade);Set("output",0);Set("seconder",0);return $"{candidate.Name} proposed a production target.";});
                }
                Act("ballot","Hold a production vote",$"A victory funds four days of {(V("seconder")>0?6:12)}% extra productivity. A defeat counts as a failed motion.",3,
                    days>0 || proposer==null?"Requires a current nomination.":null,86,()=>
                    {
                        if(carried)Set("days",4);
                        else{Set("proposer",0);Add("pressure");}
                        return $"{votes} of {local.Length} voted in favour. Motion {(carried?"carried":"defeated")}.";
                    });
                Act("review","Publish failed motions","Reset pressure and lose three authority. Permit new nominations.",0,pressure==0?"No failed motions.":null,pressure>=2?99:0,()=>
                {s.Legitimacy=Math.Max(0,s.Legitimacy-3);Set("pressure",0);return "The assembly reopened nominations.";});
                break;
            }
            case 96:
            {
                var source=CollectiveSite(n,V("origin"));
                var receiver=CollectiveSite(n,V("destination"));
                var first=Sites().Where(x=>Rules.Buildings[x.Kind].Storage>0 || x.Kind==B.TownHall).MinBy(x=>x.Id);
                var next=first==null?null:Sites().Where(x=>x.Id!=first.Id && x.Kind is B.Warehouse or B.Farmhouse or B.Marketplace or B.Farm or B.LumberCamp or B.Dock)
                    .Where(x=>SameShore(first.Position,x.Position)).MinBy(x=>x.Position.DistanceTo(first.Position));
                Describe("Independent freight contracts",$"Dispatch depot {source?.Id??0} · Receiving enterprise {receiver?.Id??0} · Shared dispatch {days} days · Successful days {V("linked")}\n"+
                    "A shared timetable accelerates actual haulers. It creates no cargo. Each partner retains a right to withdraw.",
                    "Maintain shared logistics for ten days",V("linked")>=10,pressure>0?"The freight contract lost a partner. Withdraw and renegotiate.":null);
                Act("negotiate","Negotiate a freight pact","Form a cooperative dispatch office. Authorise a depot to seek a partner.",3,
                    V("pact")>0?"Dispatch office established.":null,82,()=>
                    {Set("pact",1);CollectiveSide(s,PoliticalInterest.Commerce,6);return "Independent carriers adopted the freight pact.";});
                Act("link","Sign a joint timetable",$"Bind depot #{first?.Id} and enterprise #{next?.Id} for {6+grade} days. Hauling +14%, trade −3%.",1,
                    V("pact")==0?"Negotiate first.":days>0?"Timetable active.":next==null?"Requires a depot and a second enterprise on the same landmass.":null,89,()=>
                    {Set("origin",first!.Id);Set("destination",next!.Id);Set("days",6+grade);Set("pressure",0);Set("inspected",0);return "Shared dispatch started.";});
                Act("withdraw","Withdraw from dispatch","Restore independent logistics and release failed partners.",0,
                    V("pact")==0?"No pact.":null,pressure>0?98:0,()=>
                    {Set("pact",0);Set("days",0);Set("origin",0);Set("destination",0);Set("pressure",0);Set("witness",0);return "Both parties released.";});
                break;
            }
            case 97:
            {
                int spare=Beds(n.Id)-Population(n.Id), guarantee=V("guarantee");
                var town=State.Settlements.Values.FirstOrDefault(t=>t.Nation==n.Id && t.Capital && t.AbandonedDay==null);
                Describe("A guaranteed roof",$"Spare beds {spare} · Guaranteed margin {guarantee} · Shortfall days {pressure} · Stable days {V("stable")}\n"+
                    "Adequate housing encourages growth. A shortfall prioritises construction and slows growth until the margin is restored.",
                    "Keep the housing margin for ten days",V("stable")>=10,pressure>=5?"The waiting list has grown for five days. Build housing or reduce the guarantee.":null);
                Act("guarantee","Guarantee reserve homes",$"Pledge {2+grade} spare beds. Public building gains 12% housebuilding during a shortage.",4,
                    guarantee>0?"An existing pledge applies.":null,85,()=>{Set("guarantee",2+grade);return "A housing guarantee took effect.";});
                Act("district","Fund capital housing",$"Raise the capital housing target to at least {guarantee}. Add 10% housebuilding for five days.",3,
                    guarantee==0 || town==null?"A guarantee and capital are needed.":days>0?"Building grant active.":null,spare<guarantee?95:0,()=>
                    {town!.SpareBedTarget=Math.Max(town.SpareBedTarget,guarantee);Set("days",5);return $"{town.Name} received a housing grant.";});
                Act("reduce","Reduce the guarantee","Release one required bed and clear the waiting-list protest. Lose three trust.",0,
                    guarantee==0?"No pledge.":null,pressure>=6?92:0,()=>
                    {Add("guarantee",-1);Set("pressure",0);Set("stable",0);s.Trust=Math.Max(0,s.Trust-3);return "The guarantee was narrowed.";});
                break;
            }
            case 98:
            {
                var patient=local.MinBy(c=>c.Health);
                var resident=local.MaxBy(c=>c.Hunger);
                var meal=CollectiveMeal(n,resident,1);
                Describe("Minimum service guarantee",$"Food coverage {n.MealCoverage:P0} · Mobile care {days} days · Consecutive coverage {V("covered")} · Failures {pressure}\n"+
                    "Protect 95% meal coverage and access to staffed public care or a mobile clinic. Shortfalls reduce confidence.",
                    "Guarantee both services for fourteen days",V("covered")>=14,pressure>=3?"Essential services interrupted. Restore food and care or request a temporary exemption.":null);
                Act("clinic","Fund a mobile clinic",$"Treat {patient?.Name} and provide care for {5+grade} days.",4,
                    days>0?"Clinic funded.":patient==null?"Needs a resident.":null,91,()=>
                    {Set("days",5+grade);patient!.Health=Math.Min(100,patient.Health+8);return $"{patient.Name} received care.";});
                Act("meal","Issue an emergency serving",$"Use stock near {resident?.Name} for one meal. Protect tomorrow’s reserve.",0,meal.Reason,
                    resident?.Hunger>0?95:0,()=>CollectiveServe(n,resident!,meal.Store,meal.Kind,"served"));
                Act("waive","Request a service exemption","Clear accumulated failures at a cost of six authority. The guarantee restarts tomorrow.",0,
                    pressure==0?"No unmet obligations.":null,pressure>=3?89:0,()=>
                    {Set("pressure",0);s.Legitimacy=Math.Max(0,s.Legitimacy-6);return "A temporary exemption was granted.";});
                break;
            }
            case 99:
            {
                int level=V("automation");
                int limit=Math.Min(5,1+grade+Math.Min(2,Sites().Count(x=>x.Factory is {Batches:>0} || x.Kind==B.RoboticsWorks)));
                int threshold=Math.Max(0,5-level);
                int materials=(int)Math.Min(100,n.Amount(Resource.Tools));
                Describe("Automation and open access",$"Automation {level}/{limit} · Tool threshold for free workshops {threshold} · Tools available {materials} · Open days {V("free")}\n"+
                    "Better production methods lower the inventory gate for free workshop access. Physical construction materials are always required.",
                    "Maintain fully automated public workshops for five days",level==5 && V("autonomous")>=5,
                    pressure>0?"Access promises exceed productive capacity. Rebuild tools or close open access.":null);
                Act("automate","Automate a workshop","Lower the tools threshold by one. Further levels require later Ages or productive factories.",6,
                    level>=limit?"Technology or industrial capacity limits further automation.":null,86,()=>
                    {Add("automation");CollectiveSide(s,PoliticalInterest.Scholarship,5);return "Workshop access requires one fewer tool.";});
                Act("access","Open public workshops","Keep the tool threshold in stock. Gain 12% industry and three happiness at a 5% trade cost.",0,
                    level==0 || materials<threshold?"Upgrade automation or secure the required tool stock.":V("access")==1?"Workshops already open.":null,97,()=>
                    {Set("access",1);Set("pressure",0);return "Public access opened.";});
                Act("restrict","Restore restricted workshop access","Suspend benefits and clear capacity failures.",0,
                    V("access")==0?"Already restricted.":null,pressure>0?99:0,()=>{Set("access",0);Set("pressure",0);return "Capacity guarantees suspended.";});
                break;
            }
            case 100:
            {
                var recipient=local.MinBy(c=>c.Wealth);
                var donor=local.Where(c=>recipient!=null && HouseholdAccount(c)!=HouseholdAccount(recipient) &&
                    c.Happiness>=55 && c.Wealth>=recipient.Wealth+2).MaxBy(c=>c.Wealth);
                var towns=State.Settlements.Values.Where(t=>t.Nation==n.Id && t.AbandonedDay==null && Occupant(t)==null).ToArray();
                var destination=towns.MinBy(t=>t.Loyalty);
                var neighbour=towns.Where(t=>t!=destination && t.Loyalty>=60).MaxBy(t=>t.Loyalty);
                Describe("Voluntary aid circle",$"Coordination {days} days · Household gifts {V("gifts")} · Intertown agreements {V("pairs")} · Volunteer fatigue {pressure}\n"+
                    "A willing household with two more gold than the poorest household can give one gold directly. Volunteers need rest.",
                    "Complete four gifts and one intertown agreement",V("gifts")>=4 && V("pairs")>=1,
                    pressure>=5?"Volunteer burnout has halted assistance. Rest the network before requesting further help.":null);
                Act("coordinate","Coordinate volunteers",$"Schedule {6+grade} days of household and intertown aid.",3,
                    days>0?"Volunteers are active.":null,75,()=>{Set("days",6+grade);return "A voluntary aid roster opened.";});
                Act("gift","Match households",$"{donor?.Name} offers one personal gold to {recipient?.Name}. Both households gain happiness.",0,
                    days==0?"Coordinate first.":pressure>=5?"Volunteers need rest.":donor==null?"No willing donor with sufficient personal savings.":null,84,()=>
                    {
                        donor!.Wealth-=1;recipient!.Wealth+=1;Add("gifts");Add("pressure");
                        donor.Happiness=Math.Min(100,donor.Happiness+2);recipient.Happiness=Math.Min(100,recipient.Happiness+4);
                        return $"{donor.Name} gave one gold to {recipient.Name}.";
                    });
                Act("pair","Twin neighbouring communities",$"Volunteers from {neighbour?.Name} improve loyalty in {destination?.Name} by six. The sender loses two loyalty.",0,
                    days==0 || neighbour==null?"Coordinate two settlements, including a willing sender.":pressure>=5?"Volunteers need rest.":null,78,()=>
                    {neighbour!.Loyalty-=2;destination!.Loyalty=Math.Min(100,destination.Loyalty+6);Add("pairs");Add("pressure",2);return $"{destination.Name} welcomed a visiting team.";});
                Act("rest","Rest volunteers","End the current roster and remove all volunteer fatigue.",0,pressure==0?"No fatigue.":null,pressure>=4?97:0,()=>
                {Set("pressure",0);Set("days",0);Set("instalments",0);return "Volunteers returned home.";});
                break;
            }
        }
    }
}
