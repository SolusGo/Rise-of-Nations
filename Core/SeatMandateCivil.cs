namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void MandateCivilBoard(Nation n,SeatBoard b,string medium,int era)
    {
        var s=n.Seat;
        int R(string key)=>s.Read(key);
        void Set(string key,int value)=>s.Set(key,value);
        void Move(string key,int delta,int max)=>Set(key,Math.Clamp(R(key)+delta,0,max));
        void Trust(int amount)=>s.Trust=Math.Clamp(s.Trust+amount,0,100);
        void Leg(int amount)=>s.Legitimacy=Math.Clamp(s.Legitimacy+amount,0,100);
        void Show(string title,string details,string award,bool earned,string? crisis=null)
        {
            b.Describe(title,medium+" · "+details);
            b.Badge(award,earned);
            if(crisis!=null)b.Warn(crisis);
        }
        void Offer(string id,string label,string detail,int cost,int priority,Action apply,string? block=null)
            =>b.Offer(id,label,detail,cost,block,priority,()=>{apply();return detail;});
        switch(s.Number)
        {
            case 74:
            {
                int shift=R("shift"),next=R("nextShift"),strain=R("scarcity");
                string Name(int id)=>id==0?"Unassigned":MandateGoods[id].ToString();
                Show("Three-day distribution plan",$"Current {Name(shift)} · {R("days")} days left · {R("output")/100f:0.##} of {R("goal")} · next {Name(next)} · shortage {strain}/12\nA scheduled industry gains 15% output at the expense of 6% trade. Completed production counts at dawn. Each missed target adds three shortages and costs trust.",
                    "On time and in full",R("deliveries")>=5 && strain==0,
                    strain>=6?"Shortages are depressing household happiness. Lift controls or meet the next quota.":null);
                for(int i=1;i<=3;i++)
                {
                    int item=i;
                    Offer(i==1?"ration":i==2?"lumber":"stone","Schedule "+Name(i),
                        $"Reserve a three-day shift for {Name(i)}. Quota at today’s population {MandateQuota(n,i)}."+(i==1?" Labour standing +3.":""),
                        i==1?4:3,i==1 && n.MealCoverage<.98f?12:i==2?8:6,
                        ()=>{
                            if(shift==0){Set("shift",item);Set("days",3);Set("goal",MandateQuota(n,item));Set("output",0);}
                            else Set("nextShift",item);
                            if(item==1)MandateRelation(s,(int)PoliticalInterest.Labour,3);
                        },next!=0?"Two shifts already booked.":null);
                }
                Offer("release","Lift distribution controls","Stop the current and queued shifts. Clear five shortages at a cost of three legitimacy.",0,strain>=6?15:0,
                    ()=>{Set("shift",0);Set("nextShift",0);Set("days",0);Set("output",0);Set("goal",0);Set("reserveUnits",0);Move("scarcity",-5,12);Leg(-3);},shift==0 && strain==0?"No controls in effect.":null);
                Offer("dispatch","Fund regional deliveries",$"Clear {2+era} shortages without changing the production schedule.",6,strain>=3?13:0,
                    ()=>Move("scarcity",-2-era,12),strain==0?"No shortage.":null);
                break;
            }
            case 75:
            {
                int power=R("writs"),censure=R("censure"),hear=R("hearing");
                Show("Presidential order paper",$"Authority {power}/6 · hearings {hear} days · censure {censure}/12 · extra votes {R("expedited")}\nAfter an ordinary vote spend two authority for a second sitting today. Normal voting thresholds, constitutional intervals and costs still apply. Censure above seven drains legitimacy.",
                    "An active presidency",R("expedited")>=3 && censure<4,
                    censure>=8?"Legislators have withdrawn confidence. Suspend executive orders and seek a hearing.":null);
                Offer("consult","Consult the legislature",$"Gain one authority and clear one censure daily for {3+era} days.",5,power<=2 || censure>3?12:0,
                    ()=>Set("hearing",3+era),hear>0?"A hearing is already under way.":null);
                Offer("sitting","Call an additional sitting","Spend two authority and four trust. Unlock a second vote now. Gain four censure even if the sitting lapses.",0,16,
                    ()=>{Set("extraDay",Day);s.Legislated=0;Move("writs",-2,6);Move("censure",4,12);Trust(-4);},
                    R("mandateReader")>0?"Wait for the independent report.":s.Legislated!=Day?"Complete today’s regular vote first.":power<2 || censure>=8?"Needs two authority and confidence.":null);
                Offer("petition","Seek a public mandate","Gain two authority at a cost of four legitimacy and one censure.",0,power<2 && censure<4?6:0,
                    ()=>{Move("writs",2,6);Move("censure",1,12);Leg(-4);},power>4?"Already near full authority.":null);
                Offer("apology","Accept a parliamentary rebuke","Clear six censure and surrender all unspent authority.",0,censure>=6?14:0,
                    ()=>{Move("censure",-6,12);Set("writs",0);},censure==0?"No censure.":null);
                break;
            }
            case 76:
            {
                var officer=ServingDirector(n,R("mandateViceroy"));
                var town=MandateTown(n,R("mandateProvince"));
                bool seated=officer!=null && town!=null;
                int debt=R("arrears"),quota=R("quota");
                int audit=Math.Min(2+era,Math.Min(debt,(int)Math.Max(0,(officer?.Wealth??0)-1)));
                Show("Viceroy’s accounts",$"{officer?.PersonalName??"Vacant"} · {town?.Name??"no province"} · levy {quota} · arrears {debt} · remitted {R("receipts")} · respite {R("grace")} days\nTribute comes from the viceroy’s wealth with one gold protected. Missed or double levies cost two provincial loyalty a day.",
                    "An honest remittance",R("receipts")>=10 && debt==0 && R("audited")>0,
                    debt>=6?"Arrears drain legitimacy. Audit the estate or remit the debt.":null);
                var candidate=seated?null:Trials(n).Where(x=>x.Id!=n.Leader?.Citizen).MaxBy(x=>x.Wealth);
                foreach(var t in VotingTowns(n))
                    Offer("install-"+t.Id,"Appoint in "+t.Name,$"Commission {candidate?.PersonalName??"a provincial officer"} to remit one gold each day.",0,
                        6+(int)t.Tier,()=>{CloseMandateSurety(s);Set("mandateViceroy",candidate!.Id);Set("mandateProvince",t.Id);Set("quota",1);Set("grace",0);},
                        seated?"Recall the current viceroy first.":candidate==null?"Another adult is needed.":null);
                Offer("levy","Change the tribute rate",quota==1?"Double tribute and accept the loyalty cost.":"Resume the ordinary levy of one gold.",0,
                    quota==2 && debt>0?8:0,()=>Set("quota",quota==1?2:1),!seated?"Vacant commission.":null);
                Offer("audit","Audit the viceroy",$"Recover {audit} arrears from the estate. Record a public audit and recover three local loyalty.",4,
                    audit>=2 || R("audited")==0?9:0,()=>{
                        if(audit>0){officer!.Wealth-=audit;n.Store(Resource.Gold,audit,float.PositiveInfinity);s.Add("receipts",audit);}
                        Move("arrears",-audit,30);s.Add("audited",1);MandateLoyalty(town!,3);
                    },!seated?"Vacant commission.":null);
                Offer("remit","Remit provincial debt","Cancel arrears and suspend tribute for four days. Lose three legitimacy while the province recovers.",0,debt>=3?14:0,
                    ()=>{Set("arrears",0);Set("grace",4);Leg(-3);},debt==0?"No arrears.":null);
                Offer("recall","Recall the viceroy","End the commission. The next appointee inherits the provincial debts.",0,0,
                    ()=>{CloseMandateSurety(s);Set("mandateViceroy",0);Set("mandateProvince",0);Set("quota",0);Set("grace",0);},!seated?"No serving viceroy.":null);
                break;
            }
            case 77:
            {
                int days=R("election"),filter=R("filter"),unrest=R("unrest");
                var contender=days==0?Trials(n).Where(x=>x.Id!=n.Leader?.Citizen).MaxBy(x=>x.Happiness):ServingDirector(n,R("mandateRival"));
                Show("Controlled ballot",$"Challenger {contender?.PersonalName??"none"} · ballot in {days} days · restrictions {filter}/3 · reform pressure {unrest}/15 · contests {R("contests")}\nAdults vote by caucus mood, approval and relations. A challenger wins the deputyship unless the executive carries a majority. Delaying more than six days generates protests.",
                    "A competitive mandate",R("contests")>=3 && unrest==0,
                    unrest>=7?"Demands for reform are slowing civic work. Open debates and restore ballot access.":null);
                Offer("ballot","Register a challenger",$"Call a ballot in four days against {contender?.PersonalName??"a rival"}. The result can replace the current deputy.",0,
                    Day-s.Read("poll",s.Founded)>=3 || R("poll")==0?8:0,
                    ()=>{Set("mandateRival",contender!.Id);Set("reopened",0);Set("election",4);},days!=0?"Election pending.":contender==null?"No eligible challenger.":null);
                Offer("narrow","Restrict ballot access","Raise incumbent backing ten points and lose two trust. Each restriction adds two reform pressure at the count.",0,
                    n.Ministry.Approval<50 && unrest<4 && filter<2?9:0,()=>{Move("filter",1,3);Trust(-2);},days==0 || filter>=3?"Requires an active contest and room to restrict entry.":null);
                Offer("debate","Open a public debate",$"Reduce incumbent backing by five. Relieve {3+era} reform pressure including the count.",4,unrest>0?10:6,
                    ()=>{Set("debate",1);Move("unrest",-era,15);},days==0 || R("debate")>0?"One debate per contest.":null);
                Offer("access","Restore free access","Drop all restrictions, remove five reform pressure and surrender three legitimacy.",0,unrest>=6?15:0,
                    ()=>{Set("filter",0);Move("unrest",-5,15);Leg(-3);},filter==0 && unrest==0?"Open access already secured.":null);
                break;
            }
            case 78:
            {
                int pledge=R("pledge"),stakes=R("stakes"),scandal=R("stigma");
                Show("President’s pledge book",$"Sponsor {n.Leader?.Name??"none"} · kept {R("kept")} · expectations {stakes}/10 · lost face {scandal}/12\n"+
                    (pledge==0?"Choose a measurable promise. Targets rise with each success.":$"Due day {R("deadline")} · {MandateNeed(n,pledge)} of {R("target")} · {(pledge==1?"meal coverage %":pledge==2?"treasury":"housed adults")}.")+
                    " Failure or departure costs six legitimacy and five trust.",
                    "As good as their word",R("kept")>=5 && scandal==0,
                    scandal>=4?"A broken promise is damaging influence. Accept responsibility or deliver another pledge.":null);
                for(int i=1;i<=3;i++)
                {
                    int issue=i;
                    int target=i==1?Math.Min(100,80+stakes*3):MandateNeed(n,i)+(i==2?5+stakes*2:1+stakes/3);
                    string what=i==1?"meal coverage %":i==2?"gold in the treasury":"housed adults";
                    Offer("pledge"+i,"Pledge "+what,$"Demonstrate {target} {what} in four days. Success earns four trust and four legitimacy.",0,
                        i==1 && n.MealCoverage>=.85f?9:i==3 && s.Census.Unhoused>0?7:4,
                        ()=>{Set("pledge",issue);Set("mandateMaker",n.Leader!.Citizen);Set("deadline",Day+4);Set("target",target);},
                        pledge!=0?"A pledge is outstanding.":i==1 && stakes>=8?"The meal guarantee has reached its limit.":null);
                }
                Offer("tour","Tour the provinces",$"Extend the deadline by {2+era} days at a cost of three trust.",5,Day+1==R("deadline") && pledge>0 && MandateNeed(n,pledge)<R("target")?12:0,
                    ()=>{Set("tour",1);s.Add("deadline",2+era);Trust(-3);},pledge==0 || R("tour")>0?"One tour per pledge.":null);
                Offer("own","Accept responsibility","Withdraw from public life briefly. Clear five lost face and lower expectations by two at a cost of four legitimacy.",0,scandal>=4?15:0,
                    ()=>{Move("stigma",-5,12);Move("stakes",-2,10);Leg(-4);},scandal==0 || pledge!=0?"Resolve a broken promise first.":null);
                break;
            }
            case 79:
            {
                int strain=R("strain"),leave=R("leave");
                var trainee=Competitor(n,R("mandateTrainee"));
                var recruit=trainee!=null || leave>0?null:Trials(n).Where(x=>x.Id!=n.Leader?.Citizen && x.Id!=R("mandateVeteran") &&
                    MandateCivilian(x) && x.Hunger<30).MinBy(x=>x.Experience);
                Show("Citizen reserve rotation",$"{trainee?.PersonalName??"No current reservist"} · training days {R("tours")} · leave {leave} · fatigue pressure {strain}/12 · graduates {R("graduates")}\nTwo drills add three fatigue per day and cut material output 6%. Alternate recruits. Mobilisation pressure above five costs happiness.",
                    "Defence in depth",R("graduates")>=5 && strain<=3,
                    strain>=7?"Workers are exhausted. End drills and rotate the reserve onto leave.":null);
                Offer("drill","Begin civilian drills",$"Train {recruit?.PersonalName??"an eligible civilian"} for two days to gain {2+era} experience without enlisting.",4,
                    strain<6?9:0,()=>{Set("mandateTrainee",recruit!.Id);Set("tours",2);},recruit==null?"Needs a fresh, fed civilian and no ongoing drill or leave.":null);
                Offer("furlough","Grant civilian leave","End unfinished drills. Three days of leave clear two pressure each day and suspend training.",0,strain>=5?14:0,
                    ()=>{Set("mandateMentor",0);Set("mandateTrainee",0);Set("tours",0);Set("leave",3);Set("mandateVeteran",0);},leave>0?"Already on leave.":null);
                Offer("release","Return trainee early","Cancel training without experience. Clear two pressure and return immediately to production.",0,0,
                    ()=>{Set("mandateMentor",0);Set("mandateTrainee",0);Set("tours",0);Move("strain",-2,12);},trainee==null?"No active trainee.":null);
                Offer("substitute","Hire relief labour","Clear three pressure and let a former reservist train again.",5,strain>=4?8:0,
                    ()=>{Set("mandateVeteran",0);Move("strain",-3,12);},strain==0 && R("mandateVeteran")==0?"No prior rotation.":null);
                break;
            }
            case 80:
            {
                int grants=R("grants"),clerks=R("clerks"),gap=R("vacuum"),powers=MandatePowers(grants);
                Show("Provisional trusteeship",$"Powers transferred {powers}/3 · civil officers {clerks}/3 · vacuum {gap}/12 · standstill {R("pause")} days · civilian days {R("civilDays")}\nEvery transfer costs two legitimacy. Each power needs an administrator. Delaying the first handover beyond five days or transferring too rapidly creates a power vacuum.",
                    "The last absolute governor",R("civilDays")>=6 && powers==3 && gap==0,
                    gap>=7?"Executive functions are failing. Train officers, convene trustees or reclaim powers.":null);
                Offer("school","Train a civilian secretariat",$"Prepare one civil officer and clear {1+era} points of the power vacuum.",6,clerks<=powers?12:3,
                    ()=>{Move("clerks",1,3);Move("vacuum",-1-era,12);},clerks==3?"All three officers trained.":null);
                for(int i=0;i<3;i++)
                {
                    int bit=1<<i;
                    string title=i==0?"Budget assembly":i==1?"Citizen courts":"Defence committee";
                    string gain=i==0?"Trade +7%":i==1?"Happiness +3":"Fortification +8%";
                    int group=(int)(i==0?PoliticalInterest.Commerce:i==1?PoliticalInterest.Labour:PoliticalInterest.Officers);
                    bool held=(grants&bit)!=0;
                    Offer("power"+bit,(held?"Recall · ":"Transfer · ")+title,
                        held?"Lose four trust and eight caucus standing to clear four vacuum.":$"{gain}. Improve {(PoliticalInterest)group} standing by eight and lose two legitimacy.",0,
                        held?gap>=8 && powers>clerks?13:0:clerks>powers?11:2,()=>{
                            Set("grants",grants^bit);MandateRelation(s,group,held?-8:8);
                            if(held){Trust(-4);Move("vacuum",-4,12);}
                            else {Leg(-2);s.Add("transfers",1);}
                        });
                }
                Offer("trustees","Convene temporary trustees","Freeze administrative disruption for three days and clear five vacuum. Lose four trust.",0,gap>=6?15:0,
                    ()=>{Set("pause",3);Move("vacuum",-5,12);Trust(-4);},gap==0 || R("pause")>0?"Needs an unresolved vacuum and no standstill.":null);
                break;
            }
        }
    }
}
