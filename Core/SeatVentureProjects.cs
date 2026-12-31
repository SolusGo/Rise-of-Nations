using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

internal static class VentureRecords
{
    internal static void Validate(SeatState s)
    {
        int V(string k)=>s.Read(k);
        bool ok=V("operation") is >=0 and <=10 && s.Accounts.All(x=>x.Value is >=0 and <=1000000) && (s.Number switch
        {
            215=>V("embargo")<=5,
            216=>V("running")<=9 && V("test")<=3 && (V("test")==0 || V("pilot")>0 && V("field")>0),
            217=>V("classes")<=6 && (V("classes")==0 || V("region")>0 && V("operator")>0),
            218=>(V("sealed")==0?V("amount")==0:V("amount") is >=4 and <=15 && V("lot")==1 && V("hammer")>0),
            219=>V("check")<=1 && (V("check")==0 || V("plan")==1),
            220=>V("paidTerm")<=V("probation") || V("probation")==0,
            221=>V("shifts")<=3 && (V("watch")==0 || V("client")==0 && V("volunteer")>0 && V("district")>0 && V("radius") is >=25 and <=41),
            222=>V("assembly")<=6 && V("certificate")<=V("airframes"),
            223=>V("packing")<=3 && V("damaged")<=3 && (V("packing")==0 || V("packSite")>0 && V("packer")>0 && V("recipient")>0 && V("packer")!=V("recipient")),
            224=>V("art")<=4 && V("motion")<=4 && V("showing")<=V("films"),
            225=>V("board")<=4 && (V("board")==0 || V("mergeA")>0 && V("mergeB")>0 && V("mergeA")!=V("mergeB")),
            _=>false
        });
        if(!ok)throw new InvalidDataException($"Invalid venture records #{s.Number}.");
    }
}

public sealed partial class Simulation
{
    private void VentureReview(Nation n,int stage)
    {
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        void Set(string k,int amount)=>s.Set(k,amount);
        void Add(string k,int delta=1)=>s.Add(k,delta);
        if(V("operation")>0)Add("operation",-1);
        switch(s.Number)
        {
            case 216 when V("test")>0:
            {
                var worker=CareResident(n,V("pilot"));
                bool success=V("hours")>=V("dueHours") && V("farm")==V("field") && worker!=null && worker.Workplace==V("field");
                if(!success)
                {
                    Set("test",0);Add("idle");Minute(n,"Demonstration halted","The operator or equipment stopped working. Refit or recall the trial.",-2);
                }
                else if(V("test")==1)
                {
                    Set("test",0);Set("operation",3+stage);Add("demos");worker!.Happiness=Math.Min(100,worker.Happiness+5);
                    Minute(n,"Trial data",$"{worker.PersonalName} demonstrated a working attachment for three days.",3);
                }
                else{Add("test",-1);Add("dueHours");}
                break;
            }
            case 219 when V("check")>0 && V("issue")==0:
                if(V("resolved")>V("beforeCheck"))
                {
                    Set("operation",4+stage);Add("certified");Minute(n,"Verified audit","The independently reviewed plan met its target.",3);
                }
                else{Add("penalty");Minute(n,"Disputed audit","The certified client target failed and a second penalty is due.",-3);}
                Set("check",0);break;
            case 221 when V("watch")>0:
            {
                var town=MissionStop(n,V("district"));var person=CareVolunteer(n,V("volunteer"));
                if(town!=null && person!=null && person.Position.DistanceTo(town.Center)<=V("radius"))Add("shifts");
                if(town!=null && person!=null && Day<V("watch"))break;
                bool met=V("shifts")>=2 && town!=null && person!=null;
                if(met){Add("patrols");Set("operation",4+stage);town!.Loyalty=Math.Min(100,town.Loyalty+3);}
                else Add("claims");
                Set("watch",0);
                Minute(n,"Civil watch",met?"A household watch checked the district on two or more days.":"A civic lookout or its town was lost, or the agreed attendance was missed.",met?2:-3);
                break;
            }
            case 223 when V("packing")>0:
            {
                var site=CollectiveSite(n,V("packSite"));
                var handler=CareVolunteer(n,V("packer"));var buyer=CareResident(n,V("recipient"));
                bool present=site!=null && handler!=null && buyer!=null && handler.Position.DistanceTo(site.Position)<=25+stage*4 &&
                    buyer.Position.DistanceTo(site.Position)<=25+stage*4;
                if(!present)
                {
                    Set("packing",0);Set("damaged",Math.Min(3,V("damaged")+1));
                    Minute(n,"Consignment interrupted","The packing desk lost its staff or customer. Open a fresh contract to recover.",-2);
                }
                else
                {
                    Add("packing",-1);
                    if(V("packing")>0)break;
                    buyer!.Happiness=Math.Min(100,buyer.Happiness+5);
                    Set("damaged",Math.Max(0,V("damaged")-1));Add("localOrders");Set("operation",3+stage);
                    Minute(n,"Local freight",$"{handler!.PersonalName} prepared a timber crate for {buyer.PersonalName}. No sea delivery was recorded.",2);
                }
                break;
            }
            case 225 when V("board")>0:
            {
                bool active=V("integration")==0 && V("lost")==0 &&
                    CollectiveSite(n,V("mergeA"))!=null && CollectiveSite(n,V("mergeB"))!=null;
                for(int i=0;i<2;i++)
                {
                    int site=V(i==0?"mergeA":"mergeB");
                    active&=site==V("unit0") || site==V("unit1") || site==V("unit2");
                }
                if(!active)
                {
                    Set("board",0);Set("friction",Math.Min(10,V("friction")+3));
                    Minute(n,"Shared procurement failed","A participating subsidiary closed, was divested or took on more integration debt.",-3);
                }
                else
                {
                    Add("board",-1);
                    if(V("board")==0){Set("operation",4+stage);Add("pools");Minute(n,"Joint procurement","Two operating divisions completed the purchasing cycle.",3);}
                }
                break;
            }
        }
    }

    private void VentureProjects(Nation n,SeatBoard b,int stage)
    {
        var s=n.Seat;
        int V(string k)=>s.Read(k);
        void Set(string k,int v)=>s.Set(k,v);
        void Add(string k,int amount=1)=>s.Add(k,amount);
        void Describe(string text)=>b.Describe(b.Title,b.Briefing+"\n"+text);
        void Offer(string id,string label,string detail,int cost,int ai,string? reason,Action commit)=>
            b.Offer(id,label,detail,cost,reason,ai,()=>{commit();return detail;});
        string? waiting=V("operation")>0?"Wait for the current benefit to end.":null;
        IEnumerable<Citizen> Pool()=>Trials(n).Where(x=>CareVolunteer(n,x.Id)!=null);
        bool Wood(Point at,int cost)=>CanPayNearby(n.Id,new(){[R.Wood]=cost},at);
        void Use(Point at,int cost)=>SpendNear(n.Id,R.Wood,cost,at);
        switch(s.Number)
        {
            case 215:
            {
                var curator=Pool().Where(c=>c.Id!=V("curator")).MaxBy(c=>c.Age);
                Describe($"Preserved editions {V("archives")} · public influence {V("operation")} days.");
                Offer("collection","Endow a public collection",$"Entrust one piece to {curator?.PersonalName??"a new custodian"}. Forgo sale proceeds to gain 8% influence for {4+stage} days. Retire two stale complaints.",2,
                    V("pieces")>1 || V("stale")>0?17:0,waiting??(curator==null || V("pieces")==0?"Need a piece and a new willing custodian.":null),()=>
                {
                    Set("curator",curator!.Id);Add("pieces",-1);Set("stale",Math.Max(0,V("stale")-2));Set("operation",4+stage);Add("archives");
                    Record(HistoricalEventKind.Community,n.Id,curator.Id,curator.PersonalName,curator.Position,"Preserved a limited edition for public exhibition.");
                });
                break;
            }
            case 216:
            {
                var operatorNow=Pool().FirstOrDefault(c=>V("farm")>0 && c.Workplace==V("farm"));
                Describe($"Demonstrations {V("demos")} · required reviews {V("test")} · farm building support {V("operation")} days.");
                Offer("demonstrate","Demonstrate the attachment",$"Pay {operatorNow?.PersonalName??"a farm worker"} two gold to demonstrate three consecutive days of operation. Earn 8% faster farm construction for {3+stage} days.",2,13,
                    waiting??(V("test")!=0 || V("running")<3 || operatorNow==null?"Need a staffed trial with three working days left.":null),()=>
                {
                    operatorNow!.Wealth+=2;Set("pilot",operatorNow.Id);Set("test",3);Set("field",V("farm"));Set("dueHours",V("hours")+1);
                });
                break;
            }
            case 217:
            {
                var owner=CareResident(n,V("operator"));
                Describe($"Trained services {V("trained")} · remaining lessons {V("classes")}. Unused training expires with the licence.");
                Offer("teach","Train the regional operator",$"Pay two treasury gold to {owner?.PersonalName??"the licensee"}. The next {2+stage} actual meals give guests {4+stage} extra happiness. Standard food use and prices apply.",2,
                    V("expiry")>=Day+3?11:0,owner==null||V("region")==0||V("format")==0||V("classes")>0?"Needs a licensed operator, approved format and no pending training.":null,()=>
                {owner!.Wealth+=2;Set("classes",2+stage);});
                break;
            }
            case 218:
            {
                int price=V("reserve")+2+stage;
                var bidder=Pool().Where(c=>c.Hunger<24 && c.Wealth>=price+4).MaxBy(c=>c.Wealth);
                Describe($"Private bid {V("amount")} · accepted {V("bidWins")} · withdrawn {V("withdrawn")}. No payment occurs until the hammer falls.");
                Offer("seal","Register a guaranteed bid",$"Invite {bidder?.PersonalName??"a qualified buyer"} at {price} gold. Require four gold left after payment. A failed bid reopens the auction at the current reserve and costs one trust.",1,
                    n.Treasury+price<=Storage(n.Id,R.Gold)?14:0,V("hammer")==0||V("sealed")>0||bidder==null?"Need an open lot and a qualified private bidder.":null,()=>
                {Set("sealed",bidder!.Id);Set("amount",price);});
                break;
            }
            case 219:
            {
                Describe($"Independent reviews {V("certified")} · faster civic building {V("operation")} days.");
                Offer("certify","Undergo independent review",$"A successful plan yields 8% civic building for {4+stage} days. A missed target incurs a second penalty.",1,
                    V("baseline")>0?12:4,waiting??(V("plan")==0||V("check")!=0?"Present a plan before inviting a review.":null),
                    ()=>{Set("check",1);Set("beforeCheck",V("resolved"));});
                if(V("issue")!=2)break;
                var applicant=Trials(n).Where(x=>CareReceiver(n,x) && x.Hunger>=20).MaxBy(c=>c.Hunger);
                var meal=CollectiveMeal(n,applicant,2);
                b.Offer("case","Resolve a hunger case",$"Serve {applicant?.PersonalName??"a hungry resident"} from local reserves. The next census still determines the outcome.",0,
                    V("plan")==0?"Present recommendations first.":meal.Reason,16,()=>CollectiveServe(n,applicant!,meal.Store,meal.Kind,"relief"));
                break;
            }
            case 220:
            {
                var hire=CareResident(n,V("hire"));
                Describe($"Retention payments {V("bursaries")} · once per probation. Manual worker instructions continue to take priority.");
                Offer("bursary","Pay a retention allowance",$"Transfer two treasury gold to {hire?.PersonalName??"the trainee"} and improve happiness by {4+stage}. Losing the worker still counts as turnover.",2,13,
                    hire==null || hire.Workplace!=V("post") || V("paidTerm")==V("probation")?"Need a working trainee who has not received a grant this term.":null,()=>
                {hire!.Wealth+=2;hire.Happiness=Math.Min(100,hire.Happiness+4+stage);Set("paidTerm",V("probation"));Add("bursaries");});
                break;
            }
            case 221:
            {
                var residents=Pool().Where(c=>c.Id!=n.Leader?.Citizen).OrderBy(c=>c.Wealth).ToArray();
                var district=VotingTowns(n).Where(x=>residents.Any(c=>x.Center.DistanceTo(c.Position)<=25+stage*4)).MinBy(x=>x.Loyalty);
                var volunteer=district==null?null:residents.First(c=>district.Center.DistanceTo(c.Position)<=25+stage*4);
                Describe($"Civil patrols {V("patrols")} · current shifts {V("shifts")}/2 · day {V("watch")} · faster repairs {V("operation")} days. Military protection contracts are counted separately.");
                Offer("watch","Commission a civilian watch",$"Pay {volunteer?.PersonalName??"a volunteer"} two gold to attend {district?.Name??"a free district"} on two of three reviews. Stay within {25+stage*4} m. Success adds three loyalty and 8% repairs for {4+stage} days. Failure creates a claim.",2,9,
                    waiting??(V("watch")>0 || V("client")!=0 || district==null?"Need an available local volunteer and no active contract.":null),()=>
                {volunteer!.Wealth+=2;Set("watch",Day+3);Set("volunteer",volunteer.Id);Set("district",district!.Id);Set("shifts",0);Set("radius",25+stage*4);});
                break;
            }
            case 222:
            {
                var examiner=Pool().MaxBy(c=>c.Experience);
                Describe($"Last independently assessed airframe {V("certificate")} · research support {V("operation")} days.");
                Offer("assess","Publish the trial report",$"Pay {examiner?.PersonalName??"an assessor"} two gold for a civilian research review. Gain 8% research for {3+stage} days. Aircraft production still requires its own technology.",2,13,
                    waiting??(V("certificate")>=V("airframes")||examiner==null||V("faults")>0?"Finish an unreviewed airframe, clear unmatched parts and find an assessor.":null),()=>
                {examiner!.Wealth+=2;Set("certificate",V("airframes"));Set("operation",3+stage);CollectiveSide(s,PoliticalInterest.Scholarship,4);});
                break;
            }
            case 223:
            {
                var host=CommerceHosts(n).FirstOrDefault(x=>x.Kind==B.TownHall);
                var customers=Pool().Where(c=>host!=null && c.Position.DistanceTo(host.Position)<=25+stage*4).DistinctBy(HouseholdAccount).Take(2).ToArray();
                Describe($"Domestic orders {V("localOrders")} · packing days {V("packing")} · handling claims {V("damaged")} · faster hauling {V("operation")} days.");
                if(V("damaged")>0)b.Warn("A local order failed. Keep both households nearby while a new crate is prepared.");
                Offer("pack","Pack a local consignment",$"Consume two timber at the national hall. Keep two volunteer households within {25+stage*4} m for two reviews. The customer gains five happiness. Hauling improves by 8% for {3+stage} days. Local orders cannot count as sea deliveries.",1,8,
                    waiting??(V("packing")>0 || host==null || customers.Length<2 || !Wood(host.Position,2)?"Need an open hall, two nearby households and two local timber.":null),()=>
                {Use(host!.Position,2);Set("packSite",host.Id);Set("packer",customers[0].Id);Set("recipient",customers[1].Id);Set("packing",2);});
                break;
            }
            case 224:
            {
                var venue=CommerceHosts(n).FirstOrDefault(x=>x.Kind is B.TownHall or B.MeetingHouse or B.School);
                var audience=Pool().Where(c=>venue!=null && c.Position.DistanceTo(venue.Position)<=25+stage*3 && c.Id!=V("director") && c.Id!=V("artist")).Take(3+stage).ToArray();
                Describe($"Last public screening {V("showing")} · happiness benefit {V("operation")} days.");
                Offer("screen","Hold a community screening",$"Screen the last production to {audience.Length} local residents. Each gains four happiness. National happiness increases by three for {3+stage} days.",2,15,
                    waiting??(V("showing")>=V("films")||audience.Length<2?"Need an unscreened release and at least two independent audience members near a working venue.":null),()=>
                {
                    foreach(var guest in audience)guest.Happiness=Math.Min(100,guest.Happiness+4);
                    Set("showing",V("films"));Set("operation",3+stage);
                });
                break;
            }
            case 225:
            {
                var units=Enumerable.Range(0,3).Select(i=>V("unit"+i)).Where(id=>CollectiveSite(n,id)!=null).Take(2).ToArray();
                Describe($"Joint purchasing cycles {V("pools")} · reviews left {V("board")} · industrial benefit {V("operation")} days.");
                Offer("pool","Consolidate procurement",$"Maintain two staffed integrated subsidiaries for four days. A closure, divestment or new integration debt raises friction by three. Success brings 8% industry for {4+stage} days.",3,14,
                    waiting??(V("board")>0 || units.Length<2 || V("integration")>0 || V("lost")>0?"Need two integrated, operating subsidiaries without losses.":null),()=>
                {Set("mergeA",units[0]);Set("mergeB",units[1]);Set("board",4);});
                break;
            }
        }
    }
}
