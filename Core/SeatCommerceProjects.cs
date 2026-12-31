using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void CommerceProjects(Nation n,SeatBoard b,Citizen[] people,int grade)
    {
        var s=n.Seat;
        int V(string k)=>s.Read(k);
        void Set(string k,int value)=>s.Set(k,value);
        void Add(string k,int value=1)=>s.Add(k,value);
        int days=V("days"),risk=V("risk");
        switch(s.Number)
        {
            case 209:
            {
                int fund=V("fund"),claim=V("claim"),fee=Policy(n.Id).ActionGold("capitalise",6);
                var recipient=Competitor(n,V("recipient"));
                var alternate=people.Where(c=>c.Home==V("site") || c.Workplace==V("site") ||
                    State.Buildings.TryGetValue(V("site"),out var site) && site.Nation==n.Id && c.Position.DistanceTo(site.Position)<24).MinBy(c=>c.Wealth);
                var due=recipient??alternate;
                CommerceReport(n,b,"The mutual assurance fund",$"Reserve {fund}/30 gold · Cover {days} days · Claim {claim} gold · Recipient {due?.PersonalName??"none"} · Claims settled {V("settled")}\n"+
                    "Coverage begins before official forecasts. Only a real active weather incident opens a claim. Affected workers and households receive the reserve directly.",
                    "Settle two insured weather claims",V("settled")>=2,
                    claim>0 && (fund<claim || risk>=3)?"A claim is outstanding. Recapitalise the fund, then compensate the household.":null);
                b.Offer("capitalise","Capitalise the assurance fund",$"Place {fee} paid gold into a ring-fenced reserve for claims.",6,
                    fund+fee>30?"Reserve limit reached.":null,fund<8?90:0,()=>
                {Add("fund",fee);return $"{fee} gold assigned to the claims reserve.";});
                b.Offer("cover","Underwrite seasonal risk",$"Insure affected households for {24+grade*4} days. Exclude incidents forecast on or before today.",1,
                    days>0 || claim>0?"Complete the previous policy.":fund<4?"Reserve at least four gold.":null,82,()=>
                {Set("days",24+grade*4);Set("insured",Day);Add("policies");return "Weather protection opened for future risks.";});
                b.Offer("pay","Pay the verified claim",$"Transfer {claim} reserve gold to {due?.PersonalName??"an affected household"} without a second treasury debit.",0,
                    claim==0?"No eligible claim.":due==null?"No affected household remains available.":fund<claim?"Replenish the fund.":null,98,()=>
                {Add("fund",-claim);due!.Wealth+=claim;Set("repairLoss",V("loss"));Set("claim",0);Set("recipient",0);Set("risk",0);Add("settled");return $"{due.PersonalName} received {claim} gold.";});
                b.Offer("appeal","Review an abandoned claim","After three days without a recipient, return an abandoned claim to the pool. Lose three authority.",0,
                    claim==0 || risk<3 || due!=null?"Only abandoned claims qualify.":null,90,()=>
                {Set("claim",0);Set("recipient",0);Set("risk",0);s.Legitimacy=Math.Max(0,s.Legitimacy-3);return "The claim was released without payment.";});
                break;
            }
            case 210:
            {
                int count=V("houses"),beds=0,occupied=0;
                for(int i=0;i<count;i++)
                    if(CollectiveSite(n,V("house"+i)) is {} home){beds+=Capacity(home);occupied+=Residents(home.Id);}
                var next=CommerceHosts(n).Where(t=>t.Kind==B.House && Capacity(t)>0 && Enumerable.Range(0,count).All(i=>V("house"+i)!=t.Id))
                    .OrderByDescending(t=>Residents(t.Id)).FirstOrDefault();
                var tenant=count==0?null:ReviewRoster(n.Id).Where(c=>CanServe(c,n.Id) && c.Home!=0 && c.Embarked==0 &&
                    Enumerable.Range(0,count).Any(i=>V("house"+i)==c.Home)).MinBy(c=>c.Wealth);
                CommerceReport(n,b,"Residential estates",$"Charter {V("estate")} · Houses {count}/5 · Occupancy {occupied}/{beds} · Unhoused adults {s.Census.Unhoused} · Vacancy risk {risk}/6\n"+
                    "Register completed homes without displacing occupants. A half-full estate gains trade. Persistent vacancies lower confidence. Housing grants target the poorest resident.",
                    "Maintain eight occupied reviews in a three-house estate",V("stable")>=8 && count>=3,
                    risk>=4?"Persistent vacancies. Release an estate or offer a tenant grant.":null);
                b.Offer("estate","Charter a residential estate",$"Support new housing for {6+grade} days at the expense of industrial construction.",4,
                    days>0?"Construction grant in force.":null,V("estate")==0 || s.Census.Unhoused>0?78:0,()=>
                {Set("estate",1);Set("days",6+grade);return "Residential works chartered.";});
                b.Offer("register","Register a completed house",$"Include house #{next?.Id??0} and survey its occupied beds.",1,
                    V("estate")==0?"Charter an estate.":next==null || count>=5?"No free estate or habitable house.":null,84,()=>
                {Set("house"+count,next!.Id);Add("houses");return $"House #{next.Id} entered the estate.";});
                b.Offer("grant","Offer a tenant grant",$"Pay {tenant?.PersonalName??"a tenant"} two gold towards living costs and reduce vacancy concern.",2,
                    tenant==null?"No resident.":tenant.Wealth>=5?"No low-wealth tenant.":null,risk>0?94:64,()=>
                {tenant!.Wealth+=Policy(n.Id).ActionGold("grant",2);tenant.Happiness=Math.Min(100,tenant.Happiness+4);Set("risk",Math.Max(0,risk-2));return $"The estate assisted {tenant.PersonalName}.";});
                b.Offer("release","Release the newest estate house","End the concession. Occupants and ownership remain unchanged.",0,count==0?"No registered house.":null,risk>=4 && tenant==null?95:0,()=>
                {Add("houses",-1);Set("house"+(count-1),0);Set("risk",0);Set("occupied",0);return "The estate released the property.";});
                break;
            }
            case 211:
            {
                var open=ReviewSites(n.Id).Where(t=>t.Nation==n.Id && t.Health>0 && !t.Complete && t.Kind is not (B.Road or B.Wall or B.Gate))
                    .OrderByDescending(t=>Rules.Buildings[t.Kind].Seconds).ThenBy(t=>t.Id).FirstOrDefault();
                var project=State.Buildings.GetValueOrDefault(V("site"));
                CommerceReport(n,b,"Competing building divisions",$"Tender {days} days · Site {(project==null?"none":project.Kind+" #"+project.Id)} · Civic wins {V("civic")} · Works wins {V("works")} · Delays {risk}/3\n"+
                    "Allocate an existing construction site to a division. Finish before the deadline. Favouring one division slows the other. Builders keep their assignments.",
                    "Complete two contracts for each division",V("works")>=2 && V("civic")>=2,risk>=2?"Repeated delays have suspended tenders. Review division targets.":null);
                foreach(bool civic in new[]{true,false})
                {
                    bool match=open!=null && civic==(open.Kind is B.House or B.Clinic or B.Hospital or B.School or B.University or B.MeetingHouse or B.CivicOffice or B.TownHall);
                    int length=7+grade+(match?3:0);
                    b.Offer(civic?"tender":"works",civic?"Invite civic bids":"Invite industrial bids",$"Open a {length}-day contract. The largest available construction site joins first. {open?.Kind.ToString()??"Awaiting new construction"}.",3,
                        days>0?"A contract is running.":risk>=2?"Review the delays.":null,open!=null?match?85:63:V("tenders")==0?32:0,()=>
                    {Set("days",length);Set("division",civic?1:2);Set("site",open?.Id??0);Add("tenders");return "The tender opened.";});
                }
                b.Offer("extend","Extend the current build","Allow three extra days at a cost of political authority, once per contract.",1,
                    days==0 || V("extended")>0?"Requires a contract without extension.":null,days<=2 && project!=null?90:0,()=>
                {Set("extended",1);Add("days",3);s.Legitimacy=Math.Max(0,s.Legitimacy-2);return "The delivery date moved back three days.";});
                b.Offer("reset","Review division targets","Clear documented delays and surrender one win from the leading division if possible.",0,
                    risk==0?"No failed contracts.":null,risk>=2?99:0,()=>
                {string top=V("civic")>V("works")?"civic":"works";if(V(top)>0)Add(top,-1);Set("risk",0);return "An independent review resolved outstanding delays.";});
                break;
            }
            case 212:
            {
                int fund=V("finance"),fee=Policy(n.Id).ActionGold("finance",6);
                var available=HasAges && HasDiplomacy?CivilianLaunches(n.Id).FirstOrDefault():null;
                var booking=n.Knowledge?.Booked;
                int laboratory=Math.Max(0,(n.Knowledge?.LabUntil??0)-Day);
                CommerceReport(n,b,"Orbital services",$"Project finance {fund}/24 gold · Research days {days} · Booking {(booking==null?"none":$"pad #{booking.Site}, {booking.Shifts}/3 shifts")} · Laboratory {laboratory} days · Completed {V("launches")}\n"+
                    "Early grants fund astronomy. For orbital service, a research partner must advertise a staffed, powered launchpad. Eight gold from project finance enters the existing charter escrow.",
                    "Complete an international launch service",V("launches")>0,risk>0?"The charter was interrupted. Audit the refunded fare.":null);
                b.Offer("finance","Finance a commercial launch project",$"Set aside {fee} gold for observation grants or orbital service.",6,
                    fund+fee>24?"Project account full.":null,fund<8 && (days==0 || available!=null)?74:0,()=>
                {Add("finance",fee);Add("rounds");return "Project finance secured.";});
                b.Offer("observe","Sponsor public astronomy",$"Use four project gold to accelerate research for {5+grade} days.",0,fund<4 || days>0?"Needs four project gold and an open grant slot.":null,
                    available==null?82:0,()=>{Add("finance",-4);Set("days",5+grade);return "Astronomy grant released.";});
                b.Offer("book","Book a partner’s launch service","Commit eight reserved gold. Payment and refunds follow the partner agreement.",0,
                    risk>0?"Audit the previous charter.":V("booked")>0 || booking!=null || laboratory>0?"A booking or laboratory is active.":available==null?"No advertised launch under an active research pact.":fund<8?"Reserve eight gold.":null,96,()=>
                {
                    // BookLaunch owns the single escrow debit. Move exactly
                    // the prepaid fare into its account and restore on refusal.
                    double original=n.Treasury;
                    float recorded=n.UsedToday[(int)R.Gold];
                    n.SetTreasury(original+8);
                    if(BookLaunch(n.Id,available!.Id) is {} problem){n.SetTreasury(original);return problem;}
                    n.UsedToday[(int)R.Gold]=recorded;
                    Add("finance",-8);Set("booked",available.Id);return $"Booked launchpad #{available.Id}.";
                });
                b.Offer("audit","Audit the refunded fare","Acknowledge the charter refund already made to the treasury. The project account receives no duplicate credit.",0,risk==0?"No refund pending.":null,99,()=>
                {Set("risk",0);return "Refund acknowledged.";});
                break;
            }
            case 213:
            {
                int volume=V("volume"),media=V("media");
                var author=people.Where(c=>c.Id!=V("author")).MaxBy(c=>c.Happiness-c.Fatigue);
                var artist=people.Where(c=>c.Id!=V("author") && c.Fatigue<60).MinBy(c=>c.Fatigue);
                CommerceReport(n,b,"The story divisions",$"Original {(volume>0?CommerceTitle(n,volume-1):"none")} · Rights {days} days · Stage {(media&1)} · Print {((media&2)/2)} · Audience fatigue {risk}/6\n"+
                    "Give an original work to the theatre and publishing divisions. A joint release needs both adaptations and a meeting house or school. Each repeat draws a smaller audience.",
                    "Present two joint releases",V("joint")>=2,risk>=4?"The audience needs a break. Pause promotion.":null);
                b.Offer("rights","Commission an original story",$"Pay {author?.PersonalName??"an author"} for {CommerceTitle(n,volume)} and license both adaptations for {8+grade} days.",4,
                    days>0 || author==null?"Needs an available writer and no current licence.":null,76,()=>
                {author!.Wealth+=Policy(n.Id).ActionGold("rights",4);Add("volume");Set("author",author.Id);Set("days",8+grade);Set("media",0);Set("premiere",0);return $"{author.PersonalName} licensed {CommerceTitle(n,volume)}.";});
                foreach(bool stage in new[]{true,false})
                {
                    int bit=stage?1:2;
                    b.Offer(stage?"stage":"print",stage?"Adapt for the stage":"Prepare the illustrated edition",$"{artist?.PersonalName??"A second artist"} gains eight fatigue. The adaptation earns {(stage?"influence":"research")}.",2,
                        artist==null || days==0 || (media&bit)!=0?"Requires a licence, rested artist and free division.":risk>=4?"Pause promotion.":null,82,()=>
                    {artist!.Fatigue+=8;Set("media",media|bit);Add("risk");return $"{artist.PersonalName} completed the adaptation.";});
                }
                bool Nearby(Citizen c,Building t)=>c.Position.DistanceTo(t.Position)<=28 && SameShore(c.Position,t.Position);
                var hall=CommerceHosts(n).FirstOrDefault(t=>t.Kind is B.MeetingHouse or B.School && people.Any(c=>Nearby(c,t)));
                b.Offer("premiere","Stage a joint premiere","A staffed venue rewards the local audience. One premiere per original.",2,
                    days==0 || media!=3 || V("premiere")>0?"Prepare both divisions and an unperformed premiere.":hall==null?"Staff a meeting house or school near the audience.":risk>=4?"Pause promotion.":null,92,()=>
                {
                    int attended=0;
                    foreach(var c in people.Where(c=>Nearby(c,hall!)))
                    {c.Happiness=Math.Min(100,c.Happiness+6-risk);attended++;}
                    Add("joint");Set("premiere",1);Add("risk",2);return $"Joint premiere reached {attended} nearby volunteers.";
                });
                b.Offer("pause","Pause promotion","Clear fatigue. Licensing time continues to run.",0,risk==0?"No fatigue.":null,risk>=4?98:0,()=>
                {Set("risk",0);return "Promotional work paused.";});
                break;
            }
            case 214:
            {
                var athlete=CommerceWorker(n,V("athlete"));
                var runner=people.Where(c=>c.Health>=80 && c.Fatigue<45).MaxBy(c=>c.Health-c.Fatigue);
                int design=V("design"),data=V("data");
                var supplies=CommerceStock(n,design>=2?R.Textiles:R.Wood,1);
                CommerceReport(n,b,"The sponsored circuit",$"Athlete {athlete?.PersonalName??"vacant"} · Contract {days} days · Design {design}/5 · Feedback {data}/10 · Wins {V("wins")} · Strain {risk}/6\n"+
                    "Equipment development uses trial feedback and real materials. Fatigue affects results. Give athletes recovery time between appearances.",
                    "Win three races with a third-generation design",V("advancedWins")>=3,risk>=4?"Sponsor pressure is too high. Schedule a recovery day.":null);
                b.Offer("sponsor","Sign a voluntary sponsorship",$"Pay {runner?.PersonalName??"an athlete"} for a {9+grade}-day trial programme.",4,
                    days>0 || runner==null?"Requires a rested volunteer and an open contract.":null,74,()=>
                {runner!.Wealth+=Policy(n.Id).ActionGold("sponsor",4);Set("athlete",runner.Id);Set("days",9+grade);Add("contracts");return $"{runner.PersonalName} signed a sponsorship.";});
                b.Offer("race","Enter the product trial","A timed race adds 14 fatigue and returns two feedback points. A loss returns one extra point.",1,
                    athlete==null || days==0 || athlete.Fatigue>65 || athlete.Health<70 || risk>=4?"Requires a healthy, rested athlete and active sponsorship.":null,77,()=>
                {
                    int score=(int)(athlete!.Health/2-athlete.Fatigue/3)+design*6+RandomInt(athlete.Id+Day*47,20);
                    if(V("fitted")==athlete.Id){score+=6+grade;Set("fitted",0);Add("customRaces");}
                    int target=55+RandomInt(Day+61*n.Id,12);
                    athlete.Fatigue+=14;Add("risk",2);Add("races");
                    if(score>=target){Add("wins");if(design>=3)Add("advancedWins");}
                    Set("data",Math.Min(10,data+(score>=target?2:3)));
                    return $"{athlete.PersonalName} · {score} against {target}. {(score>=target?"Victory":"More testing required")}.";
                });
                b.Offer("prototype","Develop the next prototype",$"Use two feedback and one local {(design>=2?"textile":"wood")} to improve the design.",1,
                    design>=5 || data<2?"Need two feedback and an unfinished design.":supplies.Problem,84,()=>
                {if(!supplies.Debit())return "Supply interrupted.";Add("data",-2);Add("design");return "A new equipment prototype entered testing.";});
                b.Offer("rest","Allow a recovery day","Clear strain and relieve up to 18 fatigue for the current athlete.",0,
                    risk==0?"No strain.":null,risk>=4?97:0,()=>{Set("risk",0);if(athlete!=null)athlete.Fatigue=Math.Max(0,athlete.Fatigue-18);return "Recovery day completed.";});
                break;
            }
        }
    }
}
