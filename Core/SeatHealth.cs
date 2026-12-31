using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private int HealthGrade(Nation n)=>CurrentAge(n.Id) switch{>=14=>4,>=11=>3,>=8=>2,>=5=>1,_=>0};
    private static bool CareReceiver(Nation n,Citizen c)=>CanServe(c,n.Id) && c.Unit==null && c.Embarked==0 &&
        c.AgentMission==0 && c.Court==null && c.Migration==null && c.Happiness>=25 && !c.Reserved;
    private Citizen? CareResident(Nation n,int id)=>State.Citizens.TryGetValue(id,out var c) && CareReceiver(n,c)?c:null;
    private Citizen? CareVolunteer(Nation n,int id)=>CareResident(n,id) is {Health:>=65,Happiness:>=50,Fatigue:<85,Hunger:<35} c?c:null;
    private static bool HealthSite(Building b)=>b.Kind is B.TownHall or B.Clinic or B.Hospital or B.MeetingHouse or B.School;
    private Building? HealthCentre(Nation n,int id)=>CollectiveSite(n,id) is {} site && HealthSite(site)?site:null;
    private bool HealthAvailable(Nation n,Citizen c)=>ReadyToBuild(c) && !c.PausedWorkQueue && c.ManualGround==0 &&
        WorkerBlock(c,n.Id)==null && c.Id!=n.Leader?.Citizen && FreeToRelocate(c);
    private static void CareBenefit(Citizen c,int points,int rest)
    {
        c.Health=Math.Min(100,c.Health+points);
        c.Fatigue=Math.Max(0,c.Fatigue-rest);
    }
    private void HealthBrief(Nation n,SeatBoard b,string title,string status,string goal,bool earned,string? problem=null)
    {
        string era=HealthGrade(n) switch{0=>"Local services",1=>"District registers",2=>"Public clinics",3=>"Regional services",_=>"Connected care"};
        b.Describe(title,$"{n.Leader?.Name??"Vacancy"} · {era}\n{status}\nGoal · {goal}");
        b.Badge(goal,earned);
        if(problem!=null)b.Warn(problem);
    }
    private IEnumerable<Settlement> HealthTowns(Nation n)=>State.Settlements.Values.Where(t=>t.Nation==n.Id &&
        t.AbandonedDay==null && Occupant(t)==null);
    private IEnumerable<Citizen> CareNeighbours(Nation n,Point centre,float reach)=>
        _people.Around(centre,reach).Where(c=>CareReceiver(n,c) && c.Position.DistanceTo(centre)<=reach && SameShore(c.Position,centre));
    private static float CareNeed(Settlement town)
    {
        var day=town.Life?.Days.LastOrDefault();
        return (day?.ShortMeals??0)*6+(day?.SeekingRefuge??0)*3+Math.Max(0,70-town.Happiness)+Math.Max(0,60-town.Loyalty);
    }

    private void HealthBoard(Nation n,SeatBoard b)
    {
        var s=n.Seat;
        int grade=HealthGrade(n);
        var pool=Trials(n).Where(c=>CareVolunteer(n,c.Id)!=null).ToArray();
        if(s.Number>=286){HealthOutreach(n,b,pool,grade);CareSupport(n,b,pool,grade);return;}
        int V(string key)=>s.Read(key);
        void Set(string k,int v)=>s.Set(k,v);
        void Add(string k,int d=1)=>s.Add(k,d);
        int days=V("days"),risk=V("risk");
        switch(s.Number)
        {
            case 281:
            {
                var tutor=CareVolunteer(n,V("tutor"));
                var trainee=CareVolunteer(n,V("student"));
                var teacher=pool.Where(c=>c.Id!=V("student")).OrderByDescending(c=>c.LastTrade=="Medic").ThenByDescending(c=>c.Age).FirstOrDefault();
                var student=pool.FirstOrDefault(c=>c.Id!=V("tutor") && c.Id!=V("alumnus"));
                var faculty=CommerceHosts(n).FirstOrDefault(t=>t.Kind is B.Clinic or B.Hospital or B.School or B.University);
                HealthBrief(n,b,"Supervised clinical education",$"Tutor {tutor?.PersonalName??"vacant"} · Student {trainee?.PersonalName??"vacant"} · Practical credits {V("credits")}/8 · Graduates {V("graduates")} · Supervision gaps {risk}/3\n"+
                    "A willing tutor and student near the seat earn credits together. A working teaching facility doubles progress. Supervision adds fatigue. Graduation improves public recovery.",
                    "Graduate three physicians",V("graduates")>=3,risk>=2?"Supervision has broken down. Defer the student or replace the tutor.":null);
                b.Offer("tutor","Invite a supervising tutor",$"Ask {teacher?.PersonalName??"a volunteer"} to supervise the college. Experienced care workers have priority.",1,
                    tutor!=null || teacher==null?"No vacancy or candidate.":null,89,()=>
                {Set("tutor",teacher!.Id);Set("risk",0);return $"{teacher.PersonalName} joined the faculty.";});
                b.Offer("enrol","Enrol a trainee",$"{student?.PersonalName??"A trainee"} studies for {10+grade} days. Credits accrue within {25+6*grade} m of the capital. {(faculty==null?"One":"Two")} per review.",3,
                    tutor==null || student==null || days>0?"Need an available tutor and a free clinical place.":null,77,()=>
                {Set("student",student!.Id);Set("days",10+grade);Set("credits",0);Set("round",0);return $"{student.PersonalName} began supervised learning.";});
                b.Offer("graduate","Award a supervised qualification","Requires eight credits and a final review by the tutor. Give both participants a rest day.",1,
                    V("credits")<8 || tutor==null || trainee==null || risk>0?"Finish a supervised term.":null,99,()=>
                {
                    Set("alumnus",trainee!.Id);Set("student",0);Set("days",0);Set("credits",0);Add("graduates");
                    CareBenefit(tutor!,0,12);CareBenefit(trainee,0,12);return $"{trainee.PersonalName} qualified under {tutor!.PersonalName}.";
                });
                b.Offer("defer","Defer this placement","Release the student, clear disputed credits and rest the tutor.",0,
                    days==0 && risk==0?"No placement to defer.":null,risk>=2?96:0,()=>
                {if(tutor!=null)CareBenefit(tutor,0,12);Set("student",0);Set("days",0);Set("credits",0);Set("risk",0);return "The placement was deferred.";});
                break;
            }
            case 282:
            {
                var source=HealthCentre(n,V("source"));var specialist=HealthCentre(n,V("specialist"));
                var intake=CommerceHosts(n).Where(HealthSite).OrderByDescending(t=>t.Kind==B.TownHall).FirstOrDefault(t=>t.Id!=V("specialist"));
                var second=CommerceHosts(n).Where(t=>HealthSite(t) && t.Id!=V("source") && t.Kind!=B.TownHall)
                    .OrderByDescending(t=>t.Kind is B.Clinic or B.Hospital).FirstOrDefault();
                int radius=30+grade*6;
                var patient=source==null || specialist==null?null:CareNeighbours(n,source.Position,radius)
                    .Where(c=>c.Health<95 && c.Position.DistanceTo(specialist.Position)<=radius && SameShore(c.Position,specialist.Position))
                    .MinBy(c=>c.Health);
                HealthBrief(n,b,"The referral register",$"Intake #{source?.Id??0} · Specialist {specialist?.Kind.ToString()??"vacant"} #{specialist?.Id??0} · Patient {CareResident(n,V("patient"))?.PersonalName??"none"} · Reviews {days} · Completed {V("referrals")}\n"+
                    $"Both facilities must stay open within {radius} m of the patient for two reviews. Hospitals and clinics provide extra recovery. Schools and meeting houses prioritise rest.",
                    "Complete four referrals",V("referrals")>=4,risk>0?"A patient or facility became unavailable. Review the interrupted referral.":null);
                b.Offer("register","Register an intake facility",$"Open an intake desk at {intake?.Kind.ToString()??"a working site"}.",4,source!=null || intake==null?"Need a vacant intake site.":null,77,()=>
                {Set("source",intake!.Id);return $"Intake desk opened at #{intake.Id}.";});
                b.Offer("specialist","Register a specialist",$"Use a staffed {second?.Kind.ToString()??"school, meeting house or care facility"} for onward referrals.",2,
                    source==null || second==null || specialist!=null?"Needs a distinct specialist and a functioning intake site.":null,81,()=>
                {Set("specialist",second!.Id);return $"{second.Kind} #{second.Id} joined the network.";});
                b.Offer("refer","Offer a two-site referral",$"Reserve space for {patient?.PersonalName??"an eligible patient"} for two reviews. No job or travel order changes.",1,
                    patient==null || days>0 || risk>0?"Need a willing injured patient in both service areas and an open referral.":null,89,()=>
                {Set("patient",patient!.Id);Set("days",2);return $"{patient.PersonalName} accepted the referral.";});
                b.Offer("review","Review the interrupted referral","Release the patient and reopen the specialist register.",0,risk==0?"No interruption.":null,98,()=>
                {Set("risk",0);Set("patient",0);Set("days",0);Set("specialist",0);return "The referral register reopened.";});
                break;
            }
            case 283:
            {
                var districts=HealthTowns(n).OrderByDescending(CareNeed).ThenBy(t=>t.Id).Take(4).ToArray();
                var officer=CareVolunteer(n,V("officer"));var nominee=pool.FirstOrDefault();
                int stock=V("visits");
                HealthBrief(n,b,"Preventative district rounds",$"Officer {officer?.PersonalName??"vacant"} · Visits {stock}/12 · Completed rounds {V("rounds")} · Overlooked needs {risk}/5\n"+
                    "Compare missed meals, displaced residents, confidence and loyalty. Prioritise an underserved district. A round reaches only residents in its local service area.",
                    "Conduct six priority rounds",V("priority")>=6,risk>=3?"High-need districts were passed over. Arrange their next round or review priorities.":null);
                b.Offer("prevention","Commission district visits",$"Appoint {nominee?.PersonalName??"a volunteer"} and provide up to {4+grade} preventive visits.",3,
                    nominee==null || stock>=12 && officer!=null?"No available volunteer or capacity.":null,stock==0 || officer==null?84:0,()=>
                {Set("officer",officer?.Id??nominee!.Id);Set("visits",Math.Min(12,stock+4+grade));return "District appointments funded.";});
                foreach(var district in districts)
                {
                    bool priority=CareNeed(district)>=CareNeed(districts[0]);
                    var clients=CareNeighbours(n,district.Center,25+grade*4).OrderByDescending(c=>c.Fatigue+c.Hunger).Take(3+grade).ToArray();
                    b.Offer("round-"+district.Id,$"Visit {district.Name}",$"Need {CareNeed(district):0.0} · {clients.Length} residents. Use one visit to ease fatigue and support loyalty.",0,
                        stock==0 || officer==null || clients.Length==0?"Need a staffed round and willing residents.":null,priority?88:46,()=>
                    {
                        Add("visits",-1);Add("rounds");Set("risk",priority?Math.Max(0,risk-2):Math.Min(5,risk+1));
                        if(priority)Add("priority");
                        foreach(var c in clients){CareBenefit(c,0,5+grade);c.Happiness=Math.Min(100,c.Happiness+1);}
                        district.Loyalty=Math.Min(100,district.Loyalty+2);
                        return $"{officer!.PersonalName} supported {clients.Length} residents in {district.Name}.";
                    });
                }
                b.Offer("audit","Review priorities","Reset neglected needs and cede three authority to local representatives.",0,risk==0?"No outstanding concern.":null,risk>=3?95:0,()=>
                {Set("risk",0);s.Legitimacy=Math.Max(0,s.Legitimacy-3);return "District priorities reviewed.";});
                break;
            }
            case 284:
            {
                var chief=CareVolunteer(n,V("chief"));var nominee=pool.OrderBy(c=>c.Fatigue).FirstOrDefault();
                var casualty=chief==null?null:CareNeighbours(n,chief.Position,24+6*grade).Where(c=>c!=chief && c.Health<70).MinBy(c=>c.Health);
                var alert=State.World.LivingPopulation?State.Weather.Values.FirstOrDefault(h=>h.Nation==n.Id && h.WarnedDay<=Day &&
                    h.Ends>Day && h.Kind!=WeatherHazard.Drought && V("warning")!=h.Id):null;
                HealthBrief(n,b,"The incident room",$"Coordinator {chief?.PersonalName??"vacant"} · Teams funded {V("teams")}/6 · Local injury {casualty?.PersonalName??"none"} · Warning {alert?.Kind.ToString()??"none"} · Responses {V("responses")} · Strain {risk}/6\n"+
                    "Dispatch to actual local injuries or a public weather warning. Shelter journeys require eligible households and reserved beds. Two responses require a stand-down.",
                    "Complete three real responses",V("responses")>=3,risk>=4?"Overextended teams need a stand-down before the next call.":null);
                b.Offer("readiness","Staff a response team",$"Appoint {nominee?.PersonalName??"a volunteer"} and fund two calls.",3,
                    nominee==null || V("teams")>4 && chief!=null?"No willing coordinator or available capacity.":null,chief==null || V("teams")==0?74:0,()=>
                {Set("chief",chief?.Id??nominee!.Id);Set("teams",Math.Min(6,V("teams")+2));return "Two response shifts funded.";});
                b.Offer("rescue","Dispatch to a local casualty",$"Help {casualty?.PersonalName??"an injured resident"} within {24+6*grade} m. One call increases team strain by two.",0,
                    casualty==null || V("teams")==0 || risk>=4?"No eligible casualty or rested team in range.":null,93,()=>
                {
                    CareBenefit(casualty!,14+grade,10);chief!.Fatigue=Math.Min(100,chief.Fatigue+7);
                    Add("responses");Add("teams",-1);Add("risk",2);return $"{chief.PersonalName} reached {casualty!.PersonalName}.";
                });
                b.Offer("shelter","Dispatch to the warning","Request the usual safe weather shelter journeys. Only a successful departure uses a funded response.",0,
                    alert==null || chief==null || V("teams")==0 || risk>=4?"Need an active weather threat, living households and a ready team.":null,95,()=>
                {
                    int moved=EvacuateWeather(n.Id,alert!.Id);
                    if(moved==0)return "No eligible household could reach shelter.";
                    Set("warning",alert.Id);Add("responses");Add("teams",-1);Add("risk",2);Add("evacuated",moved);
                    return $"{moved} residents set out for safe accommodation.";
                });
                b.Offer("rest","Stand the team down","Clear accumulated strain. The coordinator recovers ten fatigue.",0,risk==0?"No recent responses.":null,risk>=4?99:0,()=>
                {Set("risk",0);if(chief!=null)CareBenefit(chief,0,10);return "Response staff took leave.";});
                break;
            }
            case 285:
            {
                var client=CareResident(n,V("client"));
                var nominee=V("client")!=0?null:ReviewRoster(n.Id).Where(c=>CareReceiver(n,c) && c.Age<Rules.RetirementAge &&
                    c.Health<90 && c.Id!=n.Leader?.Citizen).MinBy(c=>c.Health);
                var job=client==null?null:ReviewSites(n.Id).Where(t=>t.Nation==n.Id && t.Complete && t.Health>0 &&
                    t.Kind is B.Farm or B.School or B.CivicOffice or B.MeetingHouse or B.Marketplace && t.Improvement==null &&
                    t.Design?.Paused!=true && !t.BlockAutomaticCrew && Workers(t.Id)<StaffingLimit(t) &&
                    t.Position.DistanceTo(client.Position)<=32+grade*5 && SameShore(t.Position,client.Position))
                    .OrderByDescending(t=>client.LastTrade==TradeAt(t.Kind)).ThenBy(t=>client.Position.DistanceTo(t.Position)).FirstOrDefault();
                HealthBrief(n,b,"Supported return to work",$"Programme {V("programme")} · Participant {client?.PersonalName??"vacancy"} · Health {client?.Health??0:0} · Funding {days} days · Returns {V("returns")}\n"+
                    "Participants recover during a funded placement. At 85 health, recognise real work in an existing job or offer an idle participant a local vacancy. Existing orders take precedence.",
                    "Support three returns to employment",V("returns")>=3,risk>0?"The placement lapsed. Extend available support or close the file.":null);
                b.Offer("programme","Fund a return programme","Prepare a supported placement and invite injured adults of working age.",3,V("programme")>0?"Programme funded.":null,75,()=>
                {Set("programme",1);return "The institute opened one supported placement.";});
                b.Offer("admit","Invite an injured resident",$"Offer {nominee?.PersonalName??"a volunteer"} eight funded reviews. A resident may withdraw.",2,
                    V("programme")==0 || nominee==null?"Need an open place and an eligible injured resident.":null,83,()=>
                {Set("client",nominee!.Id);Set("days",8);Set("risk",0);Set("mentor",0);return $"{nominee.PersonalName} accepted support.";});
                b.Offer("place","Offer a suitable job",$"Offer an idle participant a vacancy at {job?.Kind.ToString()??"a local workplace"}. A return counts only after starting real work.",0,
                    client==null || !HealthAvailable(n,client) || client.Health<85 || days==0 || job==null?"Needs an available participant at 85 health and a local vacancy.":null,90,()=>
                {
                    var report=AssignWorkplace(n.Id,[client!.Id],job!.Id);
                    return report.Accepted==1?$"{client.PersonalName} accepted work at {job.Kind} #{job.Id}.":report.Summary;
                });
                b.Offer("extend","Extend the placement","Fund four more reviews for a current participant.",2,client==null || days>2?"No placement approaching expiry.":null,days==0?90:0,()=>
                {Add("days",4);Set("risk",0);return "The institute extended available support.";});
                b.Offer("close","Close a placement","Release the place without dismissing a worker or clearing orders.",0,V("client")==0?"No placement.":null,client==null?98:0,()=>
                {Set("risk",0);Set("client",0);Set("days",0);return "Placement closed.";});
                break;
            }
        }
        CareSupport(n,b,pool,grade);
    }
}
