using B=Sovereign.Core.BuildingKind;
using F=Sovereign.Core.ResearchField;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void AcademicBoard(Nation n,SeatBoard b,int grade,Action<Citizen,F,int> teach)
    {
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        Citizen? Person(string key)=>ScienceFellow(n,V(key));
        bool funded=n.MealCoverage>=.95f&&n.MissedPay is not {Count:>0}&&n.SeatLostDay==0;
        IEnumerable<Citizen> People()=>Trials(n).Where(ScienceWilling);
        void Note(string text)=>b.Describe(b.Title,b.Briefing+"\n"+text);
        switch(s.Number)
        {
            case 267:
            {
                if(V("session")==0)return;
                var panel=Enumerable.Range(0,3).Select(i=>Person("faculty"+i)).OfType<Citizen>().ToArray();
                var outsider=People().Where(c=>!panel.Contains(c)).MaxBy(c=>Creativity(c.Id));
                var outgoing=panel.MaxBy(c=>c.Age);
                int index=outgoing==null?-1:Array.IndexOf(Enumerable.Range(0,3).Select(i=>V("faculty"+i)).ToArray(),outgoing.Id);
                b.Offer("rotate","Invite an outside lecturer",
                    $"Replace {outgoing?.PersonalName} with {outsider?.PersonalName} for this vote. The incoming lecturer receives two gold. Recount the faculty division tomorrow. A retiring member loses four happiness.",2,
                    V("rotated")!=0||V("session")<=Day?"An unused rotation and another voting day are required.":index<0||outsider==null?"A willing outside lecturer is required.":null,
                    V("walkouts")>0&&funded?17:0,()=>{
                        s.Set("faculty"+index,outsider!.Id);outsider.Wealth+=2;outgoing!.Happiness=Math.Max(0,outgoing.Happiness-4);
                        s.Set("rotated",1);s.Add("rotations",1);return outsider.PersonalName+" took the vacant faculty vote.";
                    });
                break;
            }
            case 268:
            {
                if(V("school")==0)return;
                if(V("annex")>0)Note($"Satellite classroom #{V("annex")} · {V("extraHomes")} additional pupils at the last census.");
                var annex=ReviewSites(n.Id).Where(x=>x.Nation==n.Id&&x.Id!=V("school")&&x.Kind is B.School or B.MeetingHouse or B.TownHall or B.EldersCircle&&
                    InstitutionalHost(n,x)).OrderByDescending(x=>x.Position.DistanceTo(n.Capital)).FirstOrDefault();
                b.Offer("annex","Survey a satellite classroom",
                    $"Use one district survey to include the catchment of staffed classroom #{annex?.Id}. Count every learner once. Running both sites costs 4% hauling capacity.",2,
                    V("annex")>0||V("surveys")==0?"Requires one survey and a free annex slot.":annex==null?"Operate a second teaching host.":null,
                    V("within")<V("eligible")?16:0,()=>{
                        s.Set("annex",annex!.Id);s.Set("countDay",Day+1);s.Add("surveys",-1);return "A second catchment opens tomorrow.";
                    });
                if(V("annex")>0)b.Offer("closeAnnex","Close the satellite classroom","Restore hauling capacity. Recount coverage tomorrow.",0,null,
                    V("countDay")>Day+1&&V("extraHomes")==0?13:0,()=>{
                        s.Set("annex",0);s.Set("extraHomes",0);s.Set("countDay",Day+1);return "The satellite classroom closed.";
                    });
                break;
            }
            case 269:
            {
                if(V("end")==0)return;
                var pupil=Person("student");
                var sponsor=People().Where(c=>pupil!=null&&HouseholdAccount(pupil)!=HouseholdAccount(c)&&c.Happiness>=70&&c.Wealth>=12).MaxBy(c=>c.Wealth);
                b.Offer("patron","Arrange a private study award",
                    $"A willing supporter, {sponsor?.PersonalName}, gives three personal gold to {pupil?.PersonalName}. Bursary students under ten gold qualify. A funded award brings graduation forward one day.",0,
                    pupil==null||V("funded")==0||pupil.Wealth>=10?"Requires a low-income bursary student.":V("sponsor")>0||V("end")<=Day+1?"Award already made or too late.":
                    sponsor==null?"Needs a different household with 12 gold and 70 happiness.":null,17,()=>{
                        sponsor!.Wealth-=3;pupil!.Wealth+=3;s.Set("sponsor",sponsor.Id);s.Add("end",-1);s.Add("patrons",1);
                        return sponsor.PersonalName+" supported "+pupil.PersonalName+".";
                    });
                break;
            }
            case 270:
            {
                if(V("term")==0)return;
                var boarder=Person("boarder");
                var helper=People().Where(c=>c!=boarder&&c.Home==V("hall")&&c.Fatigue<50&&c.Hunger<12).MinBy(c=>c.Fatigue);
                if(V("support")>0)Note($"House tutor {Person("tutor")?.PersonalName??"absent"} · {V("support")} evenings left.");
                b.Offer("residentTutor","Hire a resident tutor",
                    $"Pay {helper?.PersonalName??"a housemate"} two gold. For two reviews the tutor takes four fatigue and reduces the boarder’s fatigue by twelve while sharing the residence.",2,
                    boarder==null||helper==null||boarder.Home!=V("hall")?"A rested willing housemate must be present.":V("tutor")!=0?"One tutor per residential term.":null,
                    boarder?.Fatigue>45?17:0,()=>{
                        helper!.Wealth+=2;s.Set("tutor",helper.Id);s.Set("support",2);return "The residential support rota opened.";
                    });
                break;
            }
            case 271:
            {
                if(V("kits")>0)Note("Workshop kit ready · one fewer lesson on the next placement.");
                b.Offer("workshop","Prepare a workshop kit",
                    "Use two local timber to prepare a practical kit. Reduce the next course by one lesson. A genuine vacancy and a completed shift are still required.",0,
                    V("kits")>0?"A kit is ready.":!CanPayNearby(n.Id,new(){[R.Wood]=2},n.Capital)?"Deliver two unreserved timber.":null,
                    funded&&n.Amount(R.Wood)>=10&&(V("prepared")==0||V("seats")>0)?9:0,()=>{
                        SpendNear(n.Id,R.Wood,2,n.Capital);s.Set("kits",1);s.Add("prepared",1);return "The workshop prepared one practical kit.";
                    });
                break;
            }
            case 272:
            {
                var cadet=Person("cadet");
                if(cadet==null)return;
                var partner=People().Where(c=>c!=cadet&&c.Age>=18&&c.Fatigue<55&&c.Position.DistanceTo(cadet.Position)<=16+grade*2)
                    .MaxBy(c=>c.ServiceDays);
                b.Offer("team","Run a paired leadership exercise",
                    $"{partner?.PersonalName} practises with {cadet.PersonalName}. Both earn military study. Each takes six fatigue. Award one command credit without military enlistment.",1,
                    partner==null||cadet.Fatigue>=55?"Two nearby rested adults required.":V("course")>=3||V("pause")>0||V("rest")>0||V("partner")>0?
                    "One paired exercise per class. Rest between exercises.":null,partner?.ServiceDays>0?15:8,()=>{
                        foreach(var c in new[]{cadet,partner!}){teach(c,F.Military,3+grade);c.Fatigue+=6;}
                        s.Set("partner",partner!.Id);s.Set("pause",2);s.Add("exercises",1);s.Add("course",1);s.Add("pairs",1);
                        return "The cadets completed a joint exercise.";
                    });
                break;
            }
            case 273:
            {
                if(V("deadline")==0)return;
                var group=Enumerable.Range(0,V("enrolled")).Where(i=>Person("distance"+i)!=null).ToArray();
                if(group.Length<2)return;
                int junior=group.MinBy(i=>V("credit"+i));
                int senior=group.MaxBy(i=>V("credit"+i));
                var student=Person("distance"+junior)!;var coach=Person("distance"+senior)!;
                b.Offer("peer","Arrange a catch-up tutorial",
                    $"{coach.PersonalName} offers a lesson to {student.PersonalName}. The tutor gains eight fatigue. The pupil gains one credit and study without leaving their job.",1,
                    V("peer")>0||V("credit"+junior)>=V("credit"+senior)?"A tutor must be ahead. One tutorial per cohort.":
                    coach.Fatigue>=50||student.Fatigue>=70||coach.Position.DistanceTo(student.Position)>20+grade*12?"Students need to be rested and within reach.":null,
                    V("deadline")-Day<3?16:9,()=>{
                        coach.Fatigue+=8;teach(student,F.Scholarship,1+grade);s.Add("credit"+junior,1);s.Set("peer",coach.Id);s.Add("tutorials",1);
                        return student.PersonalName+" caught up by one study credit.";
                    });
                break;
            }
            default:AcademicContinuation(n,b,grade,teach);break;
        }
    }
}
