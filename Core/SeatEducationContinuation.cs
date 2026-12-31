using F=Sovereign.Core.ResearchField;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void AcademicContinuation(Nation n,SeatBoard b,int grade,Action<Citizen,F,int> teach)
    {
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        Citizen? Person(string k)=>ScienceFellow(n,V(k));
        bool funded=n.MealCoverage>=.95f&&n.MissedPay is not {Count:>0}&&n.SeatLostDay==0;
        IEnumerable<Citizen> Students()=>Trials(n).Where(ScienceWilling);
        void Note(string text)=>b.Describe(b.Title,b.Briefing+"\n"+text);
        switch(s.Number)
        {
            case 274:
            {
                if(Person("master") is not {} master||Person("apprentice") is not {} apprentice)return;
                b.Offer("workpiece","Build a guild workpiece",
                    $"Use two timber near {master.PersonalName} and spend six fatigue each. {apprentice.PersonalName} receives one additional meeting and practical study after their first meeting.",0,
                    V("workpiece")>0||V("visits") is <1 or >=4?"One demonstration between the first and fourth meetings.":
                    master.LastTrade==null||master.Fatigue>=54||apprentice.Fatigue>=54||master.Position.DistanceTo(apprentice.Position)>12+grade*2||
                    !SameShore(master.Position,apprentice.Position)?"Both must attend together, rested, with a practising master.":
                    !CanPayNearby(n.Id,new(){[R.Wood]=2},master.Position)?"Two local timber needed.":null,
                    funded&&n.Amount(R.Wood)>=10?14:0,()=>{
                        SpendNear(n.Id,R.Wood,2,master.Position);master.Fatigue+=6;apprentice.Fatigue+=6;
                        s.Set("workpiece",1);s.Add("visits",1);s.Add("pieces",1);teach(apprentice,F.Industry,3+grade);
                        return "The guild accepted the workpiece.";
                    });
                break;
            }
            case 275:
            {
                if(InstitutionSite(n,V("first")) is not {} hall)return;
                var readers=Students().Where(c=>c.Id!=V("reader")&&c.Fatigue<60&&c.Position.DistanceTo(hall.Position)<=18+grade*3&&SameShore(c.Position,hall.Position))
                    .OrderBy(c=>c.CareerStudy?.Work??0).Take(2+grade).ToArray();
                b.Offer("circle","Open a reading circle",
                    $"Permanently bind one circulating volume for group use at #{hall.Id}. {readers.Length} rested attendees gain study. Keep at least one circulating copy.",0,
                    V("lost")!=0||V("copies")<2?"Needs a reconciled library with at least two available volumes.":readers.Length<2?"Bring two readers to the library.":null,
                    V("copies")>=3&&readers.Length>=2?12:0,()=>{
                        foreach(var reader in readers){teach(reader,F.Scholarship,3+grade);reader.Fatigue+=4;}
                        s.Add("copies",-1);s.Add("circles",1);s.Add("readers",readers.Length);return "The readers finished a shared session.";
                    });
                break;
            }
            case 276:
            {
                var teacher=Person("teacher");
                if(teacher==null||V("tickets")==0||V("end")>0)return;
                var relief=Students().Where(c=>c!=teacher&&c.Fatigue<50&&c.Position.DistanceTo(teacher.Position)<=20+grade*3).MaxBy(c=>c.Age);
                b.Offer("relief","Hand over the teaching circuit",
                    $"Pay {relief?.PersonalName??"a colleague"} two gold to take the remaining tickets. {teacher.PersonalName} rests for 16 fatigue. Orders and visit counts remain unchanged.",2,
                    relief==null?"A rested replacement must be nearby.":V("relief")>0?"Only one handover per circuit.":null,
                    teacher.Fatigue>=50?15:0,()=>{
                        teacher.Fatigue=Math.Max(0,teacher.Fatigue-16);relief!.Wealth+=2;
                        s.Set("teacher",relief.Id);s.Set("relief",teacher.Id);s.Add("handovers",1);
                        return relief.PersonalName+" took over the circuit.";
                    });
                break;
            }
            case 277:
            {
                var translator=Students().Where(c=>c.Fatigue<55).MaxBy(c=>c.CareerStudy?.Work??Aptitude(c.Id));
                if(V("glossary")>0)Note("Translated reading list available · next exchange office fee three gold.");
                b.Offer("translate","Commission a bilingual reading list",
                    $"Pay {translator?.PersonalName??"a local scholar"} two gold for communications study and six fatigue. Reduce the next office fee to three gold. Joint seminars still need a live research pact.",2,
                    V("glossary")!=0||V("agreements")>0?"A list is ready or prior teaching terms remain.":translator==null?"A willing, rested scholar is needed.":null,
                    funded?14:0,()=>{
                        translator!.Wealth+=2;translator.Fatigue+=6;teach(translator,F.Communications,2+grade);
                        s.Set("glossary",1);s.Set("translator",translator.Id);s.Add("translations",1);return translator.PersonalName+" filed a translated reading list.";
                    });
                break;
            }
            case 278:
            {
                if(V("end")==0||Person("pupil") is not {} scholar)return;
                var meal=CollectiveMeal(n,scholar,3);
                b.Offer("maintenance","Add a maintenance serving",
                    $"Serve {scholar.PersonalName} from reachable food beyond a three-day reserve and reduce fatigue by ten. Only hungry scholarship recipients may claim this award.",0,
                    V("maintenance")>0?"One maintenance award per scholarship.":scholar.Hunger<10?"The recipient has eaten.":meal.Reason,
                    scholar.Hunger>=15?18:0,()=>{
                        scholar.Fatigue=Math.Max(0,scholar.Fatigue-10);s.Set("maintenance",1);
                        return CollectiveServe(n,scholar,meal.Store,meal.Kind,"served");
                    });
                break;
            }
            case 279:
            {
                if(V("term")<2||V("policy")==0)return;
                var members=Students().Where(c=>c.Age<=35||c.CareerStudy!=null).ToArray();
                var poor=members.Where(c=>c.Wealth<=8||c.Home==0).MinBy(c=>c.Wealth);
                var scholar=members.Where(c=>c!=poor&&c.Fatigue<60).MaxBy(c=>Aptitude(c.Id));
                int policy=V("policy");
                b.Offer("budget","Implement the student budget",
                    policy==1?$"Pay three treasury gold to {poor?.PersonalName}. Spend one mandate day.":
                    policy==2?$"Fund advanced study for {scholar?.PersonalName}. Spend one mandate day.":
                    $"Pay two gold to {poor?.PersonalName} and offer study to {scholar?.PersonalName}. Spend one mandate day.",policy==3?4:3,
                    V("spent")>0?"Budget already used.":policy!=2&&poor==null||policy!=1&&scholar==null?"Needs eligible participants for each funded society.":null,
                    funded?16:0,()=>{
                        if(policy!=2)poor!.Wealth+=policy==3?2:3;
                        if(policy!=1)teach(scholar!,F.Scholarship,(policy==3?4:7)+grade);
                        s.Set("spent",1);s.Add("term",-1);s.Add("budgets",1);return "The student budget was distributed.";
                    });
                break;
            }
            case 280:
            {
                var adviser=Students().Where(c=>c.Age>=18&&c.Fatigue<60).MaxBy(c=>(c.LastTrade==null?0:100)+c.Age);
                if(V("adviser")>0)Note($"Career counsellor {Person("adviser")?.PersonalName??"unavailable"} · next placement deadline extended by four days.");
                b.Offer("adviser","Fund career counselling",
                    $"Pay {adviser?.PersonalName??"a local adult"} two gold to study administration. While still available, they extend the next retraining deadline by four days. The learner must have worked a different trade.",2,
                    adviser==null?"Find a rested adult.":V("adviser")!=0?"An adviser is already serving.":null,
                    funded&&(V("clinics")==0||V("loss")>0)?11:0,()=>{
                        adviser!.Wealth+=2;teach(adviser,F.Administration,2+grade);s.Set("adviser",adviser.Id);s.Add("clinics",1);
                        return "Career counselling opened without changing any employment order.";
                    });
                break;
            }
        }
    }

    private void AcademicReview(Nation n)
    {
        var s=n.Seat;
        if(s.Number==280&&s.Read("adviser")>0&&ScienceFellow(n,s.Read("adviser"))==null)
        {s.Set("adviser",0);Minute(n,"Career office","The adviser is no longer available.");}
        if(s.Number!=270||s.Read("support")==0)return;
        var tutor=ScienceFellow(n,s.Read("tutor"));var pupil=ScienceFellow(n,s.Read("boarder"));
        if(tutor==null||pupil==null||tutor.Home!=pupil.Home||tutor.Home!=s.Read("hall")||tutor.Hunger>=12||
            tutor.Fatigue>=60||InstitutionSite(n,tutor.Home)==null||s.Read("term")==0)
        {s.Set("support",0);Minute(n,"House tutorial","Residential support ended when conditions changed.");return;}
        tutor.Fatigue+=4;pupil.Fatigue=Math.Max(0,pupil.Fatigue-12);s.Add("support",-1);s.Add("evenings",1);
    }
}
