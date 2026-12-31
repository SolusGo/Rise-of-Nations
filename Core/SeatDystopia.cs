using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void DystopiaBoard(Nation n,SeatBoard b)
    {
        Dystopia(n,b);
        new CivicObligation(this,n,b).Dystopia();
    }
    private void DystopiaDay(Nation n)
    {
        Dystopia(n,null);
        if(n.Seat.Read("pledgeDays")>0)new CivicObligation(this,n,null).Dystopia();
    }
    private void Dystopia(Nation n,SeatBoard? b)
    {
        var s=n.Seat;
        int grade=ScienceGrade(n);
        int V(string key)=>s.Read(key);
        void Set(string key,int value)=>s.Set(key,value);
        void Add(string key,int value=1)=>s.Add(key,value);
        void Cool(string key){if(V(key)>0)Add(key,-1);}
        Building? Site(int id)=>InstitutionSite(n,id);
        IEnumerable<Building> Sites()=>ReviewSites(n.Id).Where(x=>x.Nation==n.Id && Site(x.Id)!=null);
        Citizen? Person(string key)=>ScienceFellow(n,V(key));
        List<Citizen>? pool=null;
        List<Citizen> People()=>pool??=Trials(n).Where(ScienceWilling).ToList();
        string Name(Citizen? c)=>c?.PersonalName??"Vacant";
        void Head(string title,string text,string badge,bool done,string? warning=null)
        {
            b!.Describe(title,$"{(grade switch {0=>"Clerks",1=>"Registers",2=>"Printed orders",3=>"Central offices",_=>"Automated administration"})} · {CurrentSeason} · {n.Leader?.Name}\n{text}");
            b.Badge(badge,done);if(warning!=null)b.Warn(warning);
        }
        void Act(string id,string name,string description,int cost,int priority,string? reason,Action callback)=>
            b!.Offer(id,name,description,cost,reason,priority,()=>{callback();return description;});
        switch(s.Number)
        {
            case 581:
            {
                if(b==null){Cool("term");break;}
                int first=V("industry"),second=V("civic");
                Head("Ministerial estimates",$"Industry {first} · civic offices {second} · pending {V("votes")} · portfolios {n.Ministry.Cabinet.Count} · rivalries {V("feuds")}.",
                    "Two unified budgets",V("joint")>=2,V("feuds")>0?"Allocate at least one grant to each ministry to settle the feud.":null);
                Act("departments","Establish departments","Give three grants to the competing ministries.",4,7,V("votes")+V("term")>0?"Wait for the budget to close.":null,()=>{Set("votes",3);Set("industry",0);Set("civic",0);});
                foreach(string key in new[]{"industry","civic"})
                    Act(key,"Back "+key,"Choose a department to receive the next grant.",1,V(key)==Math.Min(first,second)?8:5,V("votes")==0?"Start a new budget.":null,()=>{Add(key);Cool("votes");});
                Act("budget","Pass the estimates","The majority controls five days of policy. An excluded department protests.",1,9,V("votes")+V("term")!=0||first+second!=3?"Allocate all three grants.":null,()=>{
                    if(Math.Min(first,second)==0)Add("feuds");else{Cool("feuds");Add("joint");}Set("term",5);Add("budgets");Set("industry",0);Set("civic",0);Set("office",first>second?1:2);
                });break;
            }
            case 582:
            {
                if(b==null)
                {
                    if(V("desk")>0){Set("queue",Math.Min(80,V("queue")+1+V("forms")));Cool("strike");}break;
                }
                int work=4+grade+V("staff")*2;
                Head("The endless queue",$"Cases {V("queue")}/80 · forms per application {V("forms")} · staff {V("staff")} · capacity {work} · cleared {V("cleared")}.",
                    "Thirty applications resolved",V("cleared")>=30,V("queue")>24?"Shorten forms or hire a relief clerk.":null);
                Act("desk","Register the first desk","Open a paperwork queue and five cases.",3,7,V("desk")>0?"Registry open.":null,()=>{Set("desk",1);Set("queue",5);});
                Act("process","Process a batch","Clear up to capacity. Every batch adds a reporting form.",1,7,V("queue")==0?"No pending cases.":null,()=>{
                    int resolved=Math.Min(work,V("queue"));Add("queue",-resolved);Add("cleared",resolved);Set("forms",Math.Min(8,V("forms")+1));
                });
                Act("clerk","Recruit a relief clerk","Permanently increase capacity by two.",3,V("queue")>8?8:0,V("desk")==0||V("staff")>=3?"Open a desk with less than three clerks.":null,()=>Add("staff"));
                Act("simplify","Merge duplicate forms","Eliminate three reporting requirements.",2,V("forms")>=4?9:0,V("forms")==0?"No forms to combine.":null,()=>Set("forms",Math.Max(0,V("forms")-3)));break;
            }
            case 583:
            {
                if(b==null){Cool("cycle");break;}
                var residents=People().OrderBy(x=>x.Wealth).ToArray();
                float gap=residents.Length<2?0:residents[^1].Wealth-residents[0].Wealth;
                int homes=Sites().Count(x=>x.Kind==B.House);
                Head("The corporate district",$"Housing sites {homes} · projects {V("projects")} · sampled wealth gap {gap:0.0} · employees housed {V("supported")}.",
                    "A district with shared gains",V("projects")>=3 && V("supported")>=3,gap>20?"The founders’ gains have outrun worker income.":null);
                Act("tower","Approve corporate development","Open the district to investors.",6,8,V("open")>0?"District open.":null,()=>Set("open",1));
                Act("invest","Finance a corporate block","Pay the wealthiest founder five gold and develop one housing site.",5,6,V("open")==0||homes<=V("projects")||residents.Length<2||V("cycle")>0?"Need a new home and a free investment cycle.":null,()=>{
                    Set("parcel",Sites().Where(t=>t.Kind==B.House).ElementAt(V("projects")).Id);Set("owner",residents[^1].Id);residents[^1].Wealth+=5;Add("projects");Set("cycle",3);
                });
                Act("share","Fund worker housing","Pay the poorest resident a housing allowance of three gold.",3,gap>8?9:5,residents.Length<2||V("supported")>=V("projects")?"One benefit per developed block.":null,()=>{Set("tenant",residents[0].Id);residents[0].Wealth+=3;Add("supported");});break;
            }
            case 584:
            {
                if(b==null)
                {
                    if(V("observe")>0){Cool("observe");if(V("observe")==0)
                    {
                        bool success=V("policy")==1?n.Production[(int)Resource.Food]>0:n.Production[(int)Resource.Wood]>0;
                        Add(success?"hits":"errors");Add("forecasts");Set("predicted",V("policy"));Set("policy",0);
                    }}
                    break;
                }
                int model=V("model");
                Head("The forecast engine",$"Recommendation {(model==1?"farming":model==2?"timber":"none")} · field trial {V("observe")} days · successful forecasts {V("hits")} · misses {V("errors")}.",
                    "Three correct forecasts",V("hits")>=3,V("errors")>V("hits")+1?"Audit recent errors before commissioning further forecasts.":null);
                Act("model","Train a policy model","Recommend a productive sector from current output and an imperfect sample.",5,8,model>0||V("observe")>0?"Finish the previous trial.":null,()=>{
                    bool farm=n.Production[(int)Resource.Food]>=n.Production[(int)Resource.Wood];if(RandomInt(Day*93+n.Id,4)==0)farm=!farm;Set("model",farm?1:2);
                });
                foreach(int k in new[]{1,2})
                    Act("forecast"+k,k==1?"Accept the recommendation":"Override the model","Boost the selected sector for three days. Evidence of production determines success.",1,k==1?8:1,model==0?"Train a model.":null,()=>{
                        Set("observe",3);Set("policy",k==1?model:3-model);Set("model",0);
                    });
                Act("audit","Audit the forecasts","Clear two recorded model errors.",2,9,V("errors")==0?"No errors recorded.":null,()=>Set("errors",Math.Max(0,V("errors")-2)));break;
            }
            case 585:
            {
                var holder=Person("holder");
                if(b==null){Cool("days");if(V("days")==0)Set("holder",0);break;}
                var applicant=People().Where(c=>c.Id!=V("last")).OrderByDescending(c=>c.Hunger).ThenBy(c=>c.Wealth).FirstOrDefault();
                var meal=holder==null?default:CollectiveMeal(n,holder,3);
                Head("The ration book",$"Cards {V("stock")} · holder {Name(holder)} · expires in {V("days")} days · meals {V("redemptions")}.",
                    "Five ration cards honoured",V("redemptions")>=5);
                Act("cards","Issue ration cards","Print four single-use cards for the neediest applicants.",4,7,V("stock")>0?"Cards remain.":null,()=>Set("stock",4));
                Act("stamp","Stamp a card for "+Name(applicant),"One card per applicant in a three-day window.",0,7,V("stock")==0||holder!=null||applicant==null?"Need a fresh applicant and an unclaimed card.":null,()=>{
                    Set("holder",applicant!.Id);Set("days",3);Cool("stock");
                });
                Act("redeem","Redeem a ration","Supply one real serving above reserves.",0,9,holder==null?"Issue a card first.":meal.Reason,()=>{
                    CollectiveServe(n,holder!,meal.Store,meal.Kind,"redemptions");Set("last",holder!.Id);Set("holder",0);Set("days",0);
                });break;
            }
            case 586:
            {
                if(b==null){Cool("concrete");break;}
                int houses=Sites().Count(x=>x.Kind==B.House&&x.Position.DistanceTo(n.Capital)<26);
                int strain=V("blocks")*2-V("parks");
                Head("Concrete zoning",$"Inner homes {houses} · blocks {V("blocks")} · green space {V("parks")} · density pressure {strain}.",
                    "Three balanced blocks",V("blocks")>=3&&strain<=1,strain>=4?"Add green spaces to reduce pressure.":null);
                Act("plan","Approve a density plan","Zone homes within twenty-six metres of the capital.",5,7,V("map")>0?"Plan approved.":null,()=>Set("map",1));
                Act("block","Consolidate a block","Spend 4 stone on a dense residential block.",2,7,V("map")==0||houses<=V("blocks")?"Build another inner house.":!CanPayNearby(n.Id,new(){[Resource.Stone]=4},n.Capital)?"Deliver four stone.":null,()=>{
                    SpendNear(n.Id,Resource.Stone,4,n.Capital);Set("parcel",Sites().Where(t=>t.Kind==B.House&&t.Position.DistanceTo(n.Capital)<26).ElementAt(V("blocks")).Id);Add("blocks");Set("concrete",6);
                });
                Act("park","Build a courtyard","Offset two points of density pressure.",3,strain>=2?8:0,strain<2?"No unmitigated block.":null,()=>Add("parks",2));break;
            }
            case 587:
            {
                if(b==null)
                {
                    if(V("duration")>0){Cool("duration");if(V("duration")==0)Add("terms");}
                    else Cool("fatigue");break;
                }
                Head("Emergency renewals",$"Mandate {V("duration")} days · public fatigue {V("fatigue")}/12 · expired terms {V("terms")}.",
                    "Three orderly stand-downs",V("terms")>=3,V("fatigue")>=7?"The public is resisting further renewals.":null);
                Act("order","Declare emergency powers","Begin a four-day mandate with two fatigue.",3,V("fatigue")<4?7:0,V("duration")>0?"Mandate active.":null,()=>{Set("duration",4);Set("fatigue",Math.Min(12,V("fatigue")+2));});
                Act("renew","Extend restrictions","Extend by three days and add three public fatigue.",2,0,V("duration") is 0 or >2||V("fatigue")>9?"Need a mandate in its last two days and public compliance.":null,()=>{Add("duration",3);Add("fatigue",3);});
                Act("ease","Restore ordinary law","End the emergency early and reduce fatigue.",1,9,V("duration")==0||V("fatigue")<4?"Require a fatigued population under emergency law.":null,()=>{Set("duration",0);Add("fatigue",-4);});break;
            }
            case 588:
            {
                if(b==null){Cool("valid");break;}
                var sample=People();int actual=sample.Count==0?0:(int)sample.Average(c=>c.Happiness);
                int gap=Math.Abs(V("reported")-actual);
                Head("The public happiness index",$"Last publication {V("reported")}% · observed {actual}% · discrepancy {gap} · audited {V("audits")}.",
                    "Three accurate surveys",V("honest")>=3,gap>12&&V("valid")>0?"Published claims conflict with resident reports.":null);
                Act("poll","Commission a poll","Gather fresh satisfaction figures. Results remain current for six days.",3,7,V("valid")>0||sample.Count==0?"Wait for a fresh sample.":null,()=>{Set("snapshot",actual);Set("valid",6);Set("released",0);});
                foreach(int k in new[]{1,2})
                    Act("publish"+k,k==1?"Publish raw figures":"Round up the report",k==1?"Report the original sample.":"Raise reported satisfaction by fifteen at the cost of credibility.",1,k==1?8:0,V("valid")==0||V("released")>0?"Commission an unpublished poll.":null,()=>{
                        Set("reported",Math.Min(100,V("snapshot")+(k==1?0:15)));Set("released",1);
                    });
                Act("audit","Compare the report","A gap exceeding five points triggers a correction.",1,9,V("valid")==0||V("released")==0?"Publish a current report.":null,()=>{
                    Add("audits");if(gap<=5)Add("honest");else{Add("errors");Set("reported",actual);}Set("valid",0);
                });break;
            }
            case 589:
            {
                var member=Person("worker");
                if(b==null)
                {
                    if(V("time")==0)break;
                    if(member==null){Set("time",0);Set("worker",0);Add("resistance");break;}
                    Cool("time");
                    if(V("intense")>0){member.Fatigue=Math.Min(100,member.Fatigue+6);Add("resistance");}
                    else{member.Fatigue=Math.Max(0,member.Fatigue-3);Cool("resistance");}
                    if(V("time")==0)Add("shifts");break;
                }
                var worker=People().OrderBy(c=>c.Fatigue).FirstOrDefault();
                Head("The timetable office",$"Participant {Name(member)} · scheduled days {V("time")} · public resistance {V("resistance")} · runs {V("shifts")}.",
                    "A sustainable schedule",V("shifts")>=3&&V("resistance")==0,V("resistance")>4?"A flexible shift would allow recovery.":null);
                Act("roster","Set a schedule","Enrol "+Name(worker)+" without replacing a work order.",3,7,member!=null||worker==null?"Need a willing participant.":null,()=>Set("worker",worker!.Id));
                for(int i=0;i<=1;i++)
                {
                    int strict=i;
                    Act("shift"+i,i==0?"Include rest periods":"Assign an intensive shift",i==0?"Three days with time for recovery.":"Three days of faster work and rising fatigue.",1,V("resistance")==0?7+i:8-i,V("time")>0||member==null?"Wait for a free participant.":null,()=>{Set("time",3);Set("intense",strict);});
                }break;
            }
            case 590:
            {
                if(b==null){Cool("term");Cool("fresh");break;}
                var list=People().Where(c=>c.LastTrade!=null).OrderByDescending(c=>c.Experience+(c.Activity==Activity.Working?10:0)-c.Fatigue/8).ThenBy(c=>c.Id).ToArray();
                var nominee=Person("top");
                Head("The occupational merit roll",$"Top performer {Name(nominee)} · next in live ranking {Name(list.FirstOrDefault())} · privilege {V("term")} days · promotions {V("promotions")}.",
                    "Three merit awards",V("promotions")>=3);
                Act("rank","Open the rankings","Approve reviews of workers with a recorded occupation.",4,7,V("open")>0?"Rankings open.":null,()=>Set("open",1));
                Act("review","Rank current workers","Score experience, actual attendance and fatigue.",1,8,V("open")==0||list.Length==0||V("term")>0?"Need an open review and a recorded occupation.":null,()=>{
                    Set("runner",list.Length>1?list[1].Id:0);Set("top",list[0].Id);Set("fresh",4);
                });
                Act("promote","Grant a merit premium","Pay four gold to the current top performer.",4,9,nominee==null||nominee!=list.FirstOrDefault()||V("fresh")==0||V("term")>0?"Recheck the current ranking.":null,()=>{
                    nominee!.Wealth+=4;Set("term",6);Set("fresh",0);Add("promotions");
                });break;
            }
            case 591:
            {
                var home=Site(V("house"));
                if(b==null)
                {
                    if(home==null&&V("house")>0){Set("tiers",0);Set("braced",0);Set("house",0);Set("build",0);Add("loss");}
                    if(V("build")>0){Cool("build");if(V("build")==0){Add("tiers");Add("layers");}}
                    break;
                }
                var house=Sites().FirstOrDefault(x=>x.Kind==B.House);
                int level=V("tiers"),stone=6+level*3-(home!=null && V("braced")==home.Id?2:0);
                Head("The stacked district",$"Residential site #{V("house")} · tiers {level}/4 · work {V("build")} days · maintenance due {V("debt")}.",
                    "Four residential tiers",level==4&&V("debt")==0,V("debt")>=3?"Residents require maintenance before expansion.":null);
                Act("foundation","Order a foundation study","Prepare a house for up to four district tiers.",6,8,V("survey")>0?"Study complete.":null,()=>Set("survey",1));
                Act("site","Designate house #"+(house?.Id??0),"Concentrate development on a completed home.",2,7,V("survey")==0||house==null||home!=null?"Need an approved study and an available home.":null,()=>Set("house",house!.Id));
                Act("tier","Add a tier",$"Spend {stone} stone and work for three days. Each tier adds a maintenance obligation.",4+level*2,7,
                    home==null||level>=4||V("build")>0||V("debt")>=3?"Need a maintained district with room to expand.":!CanPayNearby(n.Id,new(){[Resource.Stone]=stone},home.Position)?"Deliver stone to the district.":null,()=>{
                        SpendNear(n.Id,Resource.Stone,stone,home!.Position);Set("braced",0);Set("build",3);Add("debt");
                    });
                Act("repair","Maintain the district","Clear outstanding maintenance.",3,V("debt")>=3||level==4?9:0,V("debt")==0?"Maintenance current.":null,()=>Set("debt",0));break;
            }
            case 592:
            {
                int need=V("need");
                if(b==null){if(need>0&&Day%4==0)Add("pressure");break;}
                var good=V("sales")%2==0?Resource.Wood:Resource.Stone;
                Head("The consumption exchange",$"Expected order {need} {good} · sales {V("sales")} · pressure {V("pressure")}. Orders alternate home supplies.",
                    "Five consecutive orders",V("streak")>=5,V("pressure")>=3?"Reset demand or deliver the next order.":null);
                Act("market","Establish a consumer market","Open with a two-unit order.",4,8,need>0?"Market open.":null,()=>Set("need",2));
                Act("sell","Fulfil household demand",$"Use {need} {good} from physical stores. Expectations rise after each sale.",1,8,
                    need==0||!CanPayNearby(n.Id,new(){[good]=need},n.Capital)?"Open the market and supply the current order.":null,()=>{
                        SpendNear(n.Id,good,need,n.Capital);Set("need",Math.Min(12,need+2));Cool("pressure");Add("sales");Add("streak");
                    });
                Act("reset","Reset expectations","Reduce demand to two and break the sales streak.",2,need>8?9:0,need<=2&&V("pressure")==0||need==0?"Demand already minimal.":null,()=>{
                    Set("need",2);Set("pressure",0);Set("streak",0);Minute(n,"Consumption reset","Households revised their expectations.",-2);
                });break;
            }
            case 593:
            {
                var borrower=Person("borrower");
                if(b==null)
                {
                    if(V("principal")==0)break;
                    if(borrower==null){Set("principal",0);Set("borrower",0);Add("loss");break;}
                    if(Day%3==0)Set("principal",Math.Min(12,V("principal")+1));break;
                }
                var applicant=People().MinBy(c=>c.Wealth);
                int owed=V("principal");
                Head("Household debt office",$"Borrower {Name(borrower)} · principal and interest {owed} · settlements {V("settlements")} · unpaid accounts {V("loss")}.",
                    "Three debt settlements",V("settlements")>=3,owed>8?"Debt is rising. Restructure the household loan.":null);
                Act("credit","Open household credit","Establish one revolving credit account.",4,7,V("bank")>0?"Office open.":null,()=>Set("bank",1));
                Act("lend","Offer a household advance","Transfer four gold to the poorest willing applicant.",4,8,V("bank")==0||applicant==null||owed>0?"Need a vacant credit account.":null,()=>{
                    Set("borrower",applicant!.Id);applicant.Wealth+=4;Set("principal",4);
                });
                Act("restructure","Restructure the loan","Forgive up to three gold while retaining one due.",1,owed>4?10:0,owed<2?"Need a larger loan balance.":null,()=>{Set("principal",Math.Max(1,owed-3));Add("writtenOff",Math.Min(3,owed-1));});
                Act("repay","Close the account","Return the debt to the treasury while protecting two household gold.",0,9,borrower==null||owed==0||borrower.Wealth<owed+2?"Restructure or wait for household income.":null,()=>{
                    Set("settledBy",borrower!.Id);borrower.Wealth-=owed;n.Store(Resource.Gold,owed,float.PositiveInfinity);Set("principal",0);Set("borrower",0);Add("settlements");
                });break;
            }
            case 594:
            {
                var petitioner=Person("petitioner");
                if(b==null)
                {
                    if(V("power")>0){Cool("power");Add("cases",1+grade);}
                    if(petitioner!=null)Add("delay");else if(V("petitioner")>0){Set("petitioner",0);Set("delay",0);}break;
                }
                var next=People().OrderByDescending(c=>c.Hunger).ThenBy(c=>c.Happiness).FirstOrDefault();
                Head("The mechanical desk",$"Routine cases {V("cases")} · operating days {V("power")} · exceptional request {Name(petitioner)} · waiting {V("delay")} days.",
                    "A desk that listens",V("exceptions")>=3&&V("cases")>=12,V("delay")>3?"The automated desk cannot resolve this case.":null);
                Act("intake","Open automatic intake","Power the routine desk for four days.",5,7,V("power")>0?"Intake open.":null,()=>Set("power",4));
                Act("appeal","Route an exceptional request","Send the most pressing case to a human reviewer.",1,8,V("cases")<=V("exceptions")||petitioner!=null||next==null?"Require a processed case and an available reviewer.":null,()=>{
                    Set("petitioner",next!.Id);Set("delay",0);
                });
                Act("review","Hear the petitioner","Pay two gold directly to the petitioner.",2,9,petitioner==null?"No active petitioner.":null,()=>{
                    Set("heard",petitioner!.Id);Set("waited",V("delay"));petitioner.Wealth+=2;petitioner.Happiness=Math.Min(100,petitioner.Happiness+4);Add("exceptions");Set("delay",0);Set("petitioner",0);
                });break;
            }
            case 595:
            {
                int step=V("stage");
                if(b==null)
                {
                    if(step>0){Cool("due");if(V("due")==0){Add("failures");Set("stage",0);Set("grace",0);}}
                    break;
                }
                Resource input=step==1?Resource.Wood:step==2?Resource.Stone:Resource.Iron;
                int units=step==3?2:5;
                Head("The immutable sequence",$"Stage {step}/3 · {(step==0?"no plan":units+" "+input)} · days left {V("due")} · completed plans {V("plans")} · failures {V("failures")}.",
                    "Three plans on time",V("plans")>=3,V("failures")>0?"Complete a plan to clear a missed target.":null);
                Act("plan","Publish the plan",$"Commit five wood, then five stone, then two iron. Allow {3+V("buffer")} days per stage.",5,7,step!=0?"Finish the current sequence first.":null,()=>{Set("stage",1);Set("due",3+V("buffer"));Set("grace",V("buffer"));Set("buffer",0);});
                foreach(int k in new[]{1,2,3})
                    Act("step"+k,k==1?"Deliver wood":k==2?"Deliver stone":"Deliver iron","Commit physical materials in sequence.",1,9,step!=k?"Complete the preceding stage.":!CanPayNearby(n.Id,new(){[input]=units},n.Capital)?"Missing scheduled materials.":null,()=>{
                        SpendNear(n.Id,input,units,n.Capital);
                        if(k<3){Add("stage");Set("due",3+V("grace"));}else{Set("grace",0);Set("stage",0);Set("due",0);Add("plans");Cool("failures");}
                    });break;
            }
        }
    }
}

internal static class SeatDystopiaRules
{
    internal static void Validate(SeatState s)
    {
        SeatCivicObligation.Validate(s);
        int V(string k)=>s.Read(k);
        bool ok=s.Accounts.Values.All(value=>value>=0)&&(s.Number switch
        {
            581=>V("votes")+V("industry")+V("civic")<=3&&V("office")<=2&&V("term")<=5,
            582=>V("forms")<=8&&V("queue")<=80&&V("staff")<=3,
            583=>V("cycle")<=3&&V("supported")<=V("projects"),
            584=>V("observe")<=3&&V("policy")<=2&&V("model")<=2,
            585=>V("stock")<=4&&V("days")<=3,
            586=>V("parks")<=V("blocks")*2&&V("concrete")<=6,
            587=>V("duration")<=5&&V("fatigue")<=12,
            588=>V("reported")<=100&&V("snapshot")<=100&&V("valid")<=6,
            589=>V("time")<=3&&V("intense")<=1,
            590=>V("term")<=6&&V("fresh")<=4,
            591=>V("tiers")<=4&&V("build")<=3&&V("debt")<=3,
            592=>V("need")<=12,
            593=>V("principal")<=12,
            594=>V("power")<=4,
            595=>V("stage")<=3&&V("grace")<=1&&V("buffer")<=1&&V("due")<=3+V("grace"),
            _=>false
        });
        if(!ok)throw new InvalidDataException("Invalid administrative ledger.");
    }
}

public sealed partial class NationPolicy
{
    private static void DystopiaEffects(SeatState s,Action<E,float> change)
    {
        int V(string k)=>s.Read(k);
        switch(s.Number)
        {
            case 581:if(V("term")>0)change(V("office")==1?E.Industry:E.CivicBuilding,.14f);change(E.Happiness,-Math.Min(5,V("feuds")));break;
            case 582:change(E.CivicBuilding,Math.Clamp(.004f*V("cleared")-.006f*V("queue"),-.14f,.14f));break;
            case 583:change(E.Trade,.025f*Math.Min(6,V("projects")));change(E.Happiness,-Math.Min(5,V("projects")-V("supported")));break;
            case 584:if(V("observe")>0)change(V("policy")==1?E.Food:E.Timber,.14f);break;
            case 585:change(E.Recovery,.025f*Math.Min(5,V("redemptions")));break;
            case 586:if(V("concrete")>0)change(E.Housebuilding,.15f);change(E.Happiness,-Math.Min(6,V("blocks")*2-V("parks")));break;
            case 587:if(V("duration")>0)change(E.Fortification,.12f);change(E.Happiness,-V("fatigue")/2);break;
            case 588:change(E.Influence,.025f*Math.Clamp(V("honest")-V("errors"),-6,6));break;
            case 589:if(V("time")>0&&V("intense")>0)change(E.Materials,.12f);change(E.Happiness,-Math.Min(6,V("resistance")));break;
            case 590:if(V("term")>0)change(E.Industry,.13f);break;
            case 591:change(E.Growth,.04f*V("tiers"));change(E.Happiness,-V("debt"));break;
            case 592:change(E.Trade,.02f*Math.Clamp(V("streak")-V("pressure"),-6,7));break;
            case 593:change(E.TaxDiscontent,.01f*V("principal"));break;
            case 594:if(V("power")>0)change(E.CivicBuilding,.12f);change(E.Happiness,-Math.Min(5,V("delay")));break;
            case 595:change(E.Construction,.03f*Math.Clamp(V("plans")-V("failures"),-5,5));break;
        }
    }
}
