using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
using F=Sovereign.Core.ResearchField;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void EducationBoard(Nation n,SeatBoard b)=>Education(n,b);
    private void EducationDay(Nation n){AcademicReview(n);Education(n,null);}
    private void Education(Nation n,SeatBoard? b)
    {
        var s=n.Seat;
        int grade=ScienceGrade(n);
        int V(string key)=>s.Read(key);
        void Set(string key,int count)=>s.Set(key,count);
        void Add(string key,int amount=1)=>s.Add(key,amount);
        void Cool(string key){if(V(key)>0)Add(key,-1);}
        Building? Site(int id)=>InstitutionSite(n,id);
        IEnumerable<Building> Sites()=>ReviewSites(n.Id).Where(x=>x.Nation==n.Id && Site(x.Id)!=null);
        IEnumerable<Building> Schools()=>Sites().Where(x=>x.Kind is B.MeetingHouse or B.EldersCircle or B.School or B.University or B.TownHall);
        List<Citizen>? pool=null;
        List<Citizen> People()=>pool??=Trials(n).Where(ScienceWilling).ToList();
        Citizen? Person(string key)=>ScienceFellow(n,V(key));
        string Name(string key)=>State.Citizens.GetValueOrDefault(V(key))?.PersonalName??"unassigned";
        // Short courses use the same career book as community classes and district projects.
        void Teach(Citizen pupil,F field,int work)
        {
            if(!HasAges)
            {
                // Timeless saves prohibit Age-specific careers. Keep a bounded alumni roll.
                int next=V("roll");
                Set("learner"+next,pupil.Id);Set("subject"+next,1+(int)field);Set("roll",(next+1)%8);
                Add("credits",work);Morale(pupil,Math.Max(1,work/4));return;
            }
            var career=pupil.CareerStudy??=new(){Field=field};
            career.Work=Math.Min(1000000,career.Work+work);career.TrainedDay=Day;
        }
        void Morale(Citizen c,int value)=>c.Happiness=Math.Clamp(c.Happiness+value,0,100);
        void Head(string title,string text,string badge,bool won,string? warning=null)
        {
            string form=!HasAges?"Timeless · "+V("credits")+" study credits":grade switch {0=>"Oral instruction",1=>"Manuscript study",2=>"Printed courses",3=>"Broadcast learning",_=>"Connected education"};
            b!.Describe(title,$"{form} · {n.Leader?.Name}\n{text}");b.Badge(badge,won);
            if(warning!=null)b.Warn(warning);
        }
        void Act(string id,string name,string description,int cost,int priority,string? reason,Action callback)=>
            b!.Offer(id,name,description,cost,reason,priority,()=>{callback();return description;});
        void Finish(string title,string student,string key,int score=3)
        {
            Minute(n,title,student,score);Add(key);
        }
        switch(s.Number)
        {
            case 267:
            {
                if(b==null)
                {
                    if(V("session")!=0 && Day>V("session"))
                    {Set("session",0);Add("walkouts");Minute(n,"Faculty walkout","The departments adjourned without an allocation.",-2);}
                    break;
                }
                var lecturers=People().OrderByDescending(c=>c.CareerStudy?.Work??0).ThenByDescending(c=>c.Age).Take(3).ToArray();
                var delegates=Enumerable.Range(0,3).Select(i=>Person("faculty"+i)).Where(c=>c!=null).ToArray();
                int field=delegates.Count(c=>c!.LastTrade is "Farmer" or "Herder" || Aptitude(c.Id)>Creativity(c.Id));
                int arts=delegates.Length-field;
                Head("The faculty division",$"Councillors {delegates.Length}/3 · field science {field} · humanities {arts} · closes day {V("session")} · resolutions {V("resolutions")}\nA majority chooses the funded department. A joint grant costs more and reconciles both faculties.",
                    "Fund each faculty through three votes",V("resolutions")>=3 && V("arts")>0 && V("field")>0,V("walkouts")>0?"Negotiate a joint grant after the walkout.":null);
                Act("senate","Convene faculty senate",$"Call up to three senior educators for {3+grade} days. The panel votes by trade and aptitude.",4,13,
                    V("session")!=0 || lecturers.Length<2?"Need two willing educators and an open session.":null,()=>{
                        for(int i=0;i<3;i++)Set("faculty"+i,lecturers.ElementAtOrDefault(i)?.Id??0);
                        Set("session",Day+3+grade);Set("rotated",0);});
                void Pass(int choice)
                {
                    Set("focus",choice);Set("session",0);Add("resolutions");
                    if(choice!=1)Add("arts");if(choice!=2)Add("field");if(choice==3)Cool("walkouts");
                    foreach(var c in delegates)Teach(c!,choice==2?F.Culture:F.Scholarship,2+grade);
                }
                string? vote=V("session")==0 || delegates.Length<2?"No quorum.":null;
                Act("majority","Ratify the faculty majority","Increase the winning faculty by 14%. The other loses 5%.",1,10,vote??(field==arts?"Tied vote.":null),()=>Pass(field>arts?1:2));
                Act("joint","Negotiate a joint grant","Support both research and culture by 7%. Heal one walkout.",5,V("walkouts")>0 || field==arts?15:6,vote,()=>Pass(3));
                Act("adjourn","Reconstitute the senate","End a deadlocked session at two trust cost.",0,delegates.Length<2?8:0,V("session")==0?"No sitting.":null,
                    ()=>{Set("session",0);s.Trust=Math.Max(0,s.Trust-2);});
                break;
            }
            case 268:
            {
                var school=Site(V("school"));
                int reach=20+grade*7+V("route")*20;
                if(b==null)
                {
                    if(V("school")==0)break;
                    if(school==null){Set("school",0);Set("closed",1);Set("annex",0);Set("within",0);Set("route",0);break;}
                    var annex=Site(V("annex"));
                    if(V("annex")>0&&(annex==null||!InstitutionalHost(n,annex)))
                    {annex=null;Set("annex",0);Set("countDay",Day);Minute(n,"Satellite closed","The second host is unavailable.");}
                    if(Day<V("countDay"))break;
                    int total=0,within=0,additional=0;
                    foreach(var c in ReviewRoster(n.Id))
                    {
                        if(c.Nation!=n.Id || c.Health<=0 || c.Age>=25)continue;
                        total++;
                        var home=Site(c.Home);
                        if(home!=null && home.Position.DistanceTo(school.Position)<=reach &&
                            (!State.World.SeparateShores || SameShore(home.Position,school.Position)))within++;
                        else if(annex!=null&&home!=null&&home.Position.DistanceTo(annex.Position)<=reach&&
                            (!State.World.SeparateShores||SameShore(home.Position,annex.Position))){within++;additional++;}
                    }
                    Set("extraHomes",additional);Set("eligible",total);Set("within",within);Set("countDay",Day+4);
                    if(within>0 && within*4>=3*total){Add("terms");Set("closed",0);}
                    break;
                }
                var target=Schools().Where(x=>x!=school).OrderByDescending(x=>x.Kind==B.School).FirstOrDefault();
                Head("School district boundaries",$"School #{V("school")} · radius {reach} · under 25 with local access {V("within")}/{V("eligible")} · next census {V("countDay")}\nReach is measured from actual homes on the same shore. A school or community hall anchors each survey. Extended routes cost hauling capacity.",
                    "Reach three quarters of learners for four censuses",V("terms")>=4,V("closed")>0?"The district lost its host. Redraw the boundary.":V("eligible")>V("within")*2?"More than half of learners are beyond reach.":null);
                Act("district","Survey catchments","Prepare two district surveys.",3,11,V("surveys")>0?"Surveys available.":null,()=>Set("surveys",2));
                Act("zone","Designate a school district",$"Use {target?.Kind} #{target?.Id}. Recount residents tomorrow.",0,school==null?15:0,target==null || V("surveys")==0?"Need another school or hall and a survey.":null,()=>{
                    Cool("surveys");Set("school",target!.Id);Set("annex",0);Set("extraHomes",0);Set("countDay",Day+1);Set("closed",0);Add("districts");});
                Act("bus","Extend the school route","Gain 20 range at 7% lower hauling capacity.",2,V("within")<V("eligible")?13:0,school==null || V("route")!=0?"Need an unextended district.":null,
                    ()=>{Set("route",1);Set("countDay",Day+1);});
                Act("local","End the extended route","Restore hauling capacity and request a fresh census.",0,0,V("route")==0?"No route.":null,
                    ()=>{Set("route",0);Set("countDay",Day+1);});
                break;
            }
            case 269:
            {
                var pupil=Person("student");
                if(b==null)
                {
                    if(V("end")==0)break;
                    if(pupil==null){Set("end",0);Cool("prestige");Add("attrition");break;}
                    if(Day>=V("end"))
                    {
                        Teach(pupil,F.Scholarship,8+grade);Set("end",0);Set("prestige",Math.Min(8,V("prestige")+1));Cool("attrition");
                        if(V("funded")==1)Add("bursaries");Finish("Academy graduation",pupil.PersonalName,"graduates");
                    }
                    break;
                }
                var applicants=People().Where(c=>c.Id!=V("student")).OrderByDescending(c=>Aptitude(c.Id)).ToArray();
                int fee=2+V("prestige")/2;
                var payer=applicants.FirstOrDefault(c=>c.Wealth>=fee+5);
                var poor=applicants.MinBy(c=>c.Wealth);
                Head("Admissions and bursaries",$"Prestige {V("prestige")}/8 · fee {fee} · learner {Name("student")} · final day {V("end")} · graduates {V("graduates")}\nWealthy applicants pay the treasury. A bursary protects household funds. Learners can withdraw if conditions deteriorate.",
                    "Graduate four students including two bursary recipients",V("graduates")>=4 && V("bursaries")>=2,V("attrition")>0?"An applicant withdrew. Support a new learner.":null);
                Act("intake","Open admissions","Authorise three student places.",4,13,V("places")>0?"Places remain.":null,()=>Set("places",3));
                string? block=V("end")!=0 || V("places")==0?"Need an open place.":null;
                void Admit(Citizen student){Set("student",student.Id);Set("sponsor",0);Set("end",Day+7-grade);Cool("places");}
                Act("fees","Offer a fee-paying place",$"{payer?.PersonalName} pays {fee} gold and keeps at least five.",0,10,
                    block??(payer==null || Storage(n.Id,Resource.Gold)-n.Treasury<fee?"No eligible payer or treasury room.":null),
                    ()=>{payer!.Wealth-=n.Store(Resource.Gold,fee,Storage(n.Id,Resource.Gold));Set("funded",0);Admit(payer);});
                Act("bursary","Offer a bursary",$"Waive tuition for {poor?.PersonalName}, the least wealthy eligible applicant.",5,V("attrition")>0?16:8,
                    block??(poor==null?"No applicant.":null),()=>{Set("funded",1);Admit(poor!);});
                Act("tutorial","Hold a private tutorial","Support the learner with four happiness.",1,pupil?.Happiness<60?12:0,
                    pupil==null || V("end")==0?"No active learner.":null,()=>Morale(pupil!,4));
                break;
            }
            case 270:
            {
                var pupil=Person("boarder");var hall=Site(V("hall"));
                if(b==null)
                {
                    if(V("term")==0)break;
                    if(pupil==null || hall==null || pupil.Home!=hall.Id)
                    {Set("term",0);Add("concerns");Minute(n,"Residential withdrawal","The pupil or residence is no longer available.",-2);break;}
                    if(pupil.Hunger>=12 || pupil.Fatigue>60){Add("concerns");break;}
                    Cool("term");
                    if(V("term")==0)
                    {
                        Teach(pupil,F.Scholarship,9);Set("former",pupil.Id);Cool("concerns");
                        Finish("Residential alumni",pupil.PersonalName,"alumni");
                    }
                    break;
                }
                var applicant=People().Where(c=>Site(c.Home)!=null && c.Id!=V("former")).MinBy(c=>c.Age);
                var former=Person("former");
                Head("Residential houses",$"Boarder {Name("boarder")} · house #{V("hall")} · days left {V("term")} · alumni {V("alumni")} · welfare concerns {V("concerns")}\nThe attached residence must remain inhabited by the pupil. Fatigue or hunger interrupts study. Alumni can mentor a later boarder.",
                    "Complete two terms with an alumni visit",V("alumni")>=2 && V("visits")>0,V("concerns")>0?"Resolve the welfare concern before continuing.":null);
                Act("house","Establish boarding house","Prepare a residential programme with room for three enrolments.",6,12,V("spaces")>0?"Places remain.":null,()=>Set("spaces",3));
                Act("enrol","Attach a residence",$"Admit {applicant?.PersonalName} at their actual residence for {8-grade} days.",1,11,
                    applicant==null || V("spaces")==0 || V("term")>0?"Requires a housed learner and a place.":null,()=>{
                        Set("boarder",applicant!.Id);Set("tutor",0);Set("support",0);Set("hall",applicant.Home);Set("term",8-grade);Set("visit",0);Cool("spaces");});
                Act("care","Arrange residential support","Help the enrolled boarder rest. Hungry pupils receive one local serving above protected reserves. Settle concerns.",2,15,
                    V("concerns")==0?"No welfare concern.":null,()=>{
                        if(pupil!=null){pupil.Fatigue=Math.Max(0,pupil.Fatigue-25);if(pupil.Hunger>=12){var meal=CollectiveMeal(n,pupil,3);
                        if(meal.Reason==null)CollectiveServe(n,pupil,meal.Store,meal.Kind,"meals");}}
                        Set("concerns",0);});
                Act("mentor","Arrange an alumni visit",$"{former?.PersonalName} helps the current boarder. Gain one study day.",0,14,
                    former==null || pupil==null || pupil==former || V("term")<=1 || V("visit")>0?"Need a returning graduate and a fresh term.":null,()=>{
                        Teach(pupil!,F.Culture,2);Add("visits");Cool("term");Set("visit",1);});
                break;
            }
            case 271:
            case 280:
            {
                bool retrain=s.Number==280;
                string key=retrain?"careers":"placements";
                var site=Site(V("site"));var learner=Person("worker");
                bool Vacancy(Building job)=>Workers(job.Id)<StaffingLimit(job) && AutomaticJob(n,job) && job.Design?.Paused!=true &&
                    job.Factory is not ({OperatorPause:true} or {AirPause:true}) && TradeAt(job.Kind)!="Laborer";
                bool Idle(Citizen c,Building job)=>CanOrder(c,n.Id) && ReadyToBuild(c) && !ReturningForRest(n,c) &&
                    (!State.World.SeparateShores || SameShore(c.Position,job.Position)) &&
                    (!retrain || c.LastTrade!=null && c.LastTrade!=TradeAt(job.Kind));
                if(b==null)
                {
                    if(V("worker")==0)break;
                    // Automatic staffing may place the trainee at the agreed workplace during the course.
                    if(learner!=null && site!=null && learner.Workplace==site.Id && V("assigned")==0)
                    {
                        if(V("classes")>0){Cool("classes");break;}
                        Set("assigned",1);
                    }
                    if(learner==null || site==null || V("assigned")==0 && (!Vacancy(site)||!Idle(learner,site)) ||
                        V("assigned")!=0 && learner.Workplace!=site.Id || Day>V("expiry"))
                    {Set("worker",0);Set("assigned",0);Add("loss");Minute(n,"Interrupted course","The candidate or vacancy changed. No existing work order was replaced.",-2);break;}
                    if(V("assigned")==0)Cool("classes");
                    else if(learner.LastTrade==TradeAt(site.Kind) && learner.Activity==Activity.Working)
                    {
                        Teach(learner,retrain?F.Administration:F.Industry,retrain?12:7);Set("worker",0);Set("assigned",0);Cool("loss");
                        Finish(retrain?"New profession":"Practical certificate",learner.PersonalName+" · "+learner.LastTrade,key);
                    }
                    break;
                }
                var student=People().Where(c=>ReadyToBuild(c) && (!retrain || c.LastTrade!=null)).OrderByDescending(c=>retrain?c.Age:Aptitude(c.Id)).FirstOrDefault();
                var post=student==null?null:Sites().Where(x=>Vacancy(x) && Idle(student,x)).OrderByDescending(x=>x.MinimumWorkers-Workers(x.Id)).ThenBy(x=>x.Position.DistanceTo(student.Position)).FirstOrDefault();
                Head(retrain?"Second careers":"Workshop qualifications",$"Candidate {Name("worker")} · post {site?.Kind} · lessons left {V("classes")} · deadline {V("expiry")} · placements {V(key)}\n"+
                    (retrain?"Only experienced adults changing trade can enrol. A career change requires an actual shift in a new profession.":
                    "Train an idle civilian in an available occupation. Certification requires an actual shift after placement.")+" Manual orders take priority.",
                    retrain?"Support four changes of profession":"Certify five workplace placements",V(key)>=(retrain?4:5),V("loss")>0?"The employer or student left. Review the vacancy.":null);
                Act(retrain?"retrain":"course",retrain?"Open retraining centre":"Design a training course","Prepare two training places.",4,post!=null?10:0,V("seats")>0?"Training places remain.":null,()=>Set("seats",2));
                Act(retrain?"switch":"practice",retrain?"Propose a career change":"Match a trainee",$"{student?.PersonalName} · {student?.LastTrade??"new entrant"} to {(post==null?"vacancy":TradeAt(post.Kind))} · {6-grade-(retrain?0:V("kits"))} lessons.",0,12,
                    post==null || V("worker")>0 || V("seats")==0?"Requires an idle applicant, training place and eligible automatic vacancy.":null,()=>{
                        Set("site",post!.Id);Set("worker",student!.Id);Set("classes",6-grade-(retrain?0:V("kits")));Set("expiry",Day+18+(retrain&&Person("adviser")!=null?4:0));
                        if(retrain)Set("adviser",0);else Set("kits",0);Set("assigned",0);Cool("seats");});
                Act("place","Begin a supervised shift","Place the trained civilian at the agreed workplace and pay a one-gold start bonus.",1,18,
                    learner==null || site==null || V("classes")+V("assigned")>0 || !Vacancy(site) || !Idle(learner,site)?"Finish classes and keep the trainee and post available.":null,()=>{
                        Assign(learner!,site!);learner!.Wealth+=1;Set("assigned",1);});
                Act(retrain?"displaced":"retender","Review the placement","Clear one interruption and refund a study place.",1,14,V("loss")==0?"No failed placement.":null,
                    ()=>{Cool("loss");Set("seats",Math.Min(2,V("seats")+1));});
                if(retrain)Act("credit","Recognise prior experience","Credit two lessons to an experienced worker switching trade. One award per learner.",1,13,
                    learner?.LastTrade==null || V("credit")==V("worker") || V("classes")<2 || V("assigned")>0?"Need an experienced worker with at least two lessons remaining.":null,
                    ()=>{Set("credit",learner!.Id);Add("classes",-2);Add("recognitions");});
                else Act("orientation","Arrange a site induction","A working colleague teaches one lesson. This shortens the course without displacing workers.",1,13,
                    learner==null||site==null||Workers(site.Id)==0||V("inducted")==V("worker")||V("classes")==0?"Need a trainee and a staffed site.":null,
                    ()=>{Set("inducted",learner!.Id);Cool("classes");Teach(learner,F.Industry,2);});
                if(retrain)Act("evening","Offer evening study","An experienced learner may spend two extra days on a scholarship module before placement.",2,0,
                    learner==null || V("optional")==V("worker") || V("assigned")>0?"One optional module per learner.":null,()=>{
                        Set("optional",learner!.Id);Add("classes",2);Add("expiry",2);Teach(learner,F.Scholarship,4);});
                break;
            }
            case 272:
            {
                var cadet=Person("cadet");
                if(b==null)
                {
                    if(V("cadet")!=0 && cadet==null){Set("cadet",0);Set("course",0);Set("rest",1);}
                    Cool("pause");break;
                }
                var candidate=People().Where(c=>c.Age>=18 && c.Id!=V("graduate")).MaxBy(c=>Aptitude(c.Id)+Math.Min(8,c.ServiceDays));
                Head("Cadet leadership exercises",$"Cadet {Name("cadet")} · drills {V("exercises")} · command credits {V("course")}/3 · rest {V("pause")} days\nAdult volunteers study leadership between rest days. An exhausted or withdrawn cadet suspends exercises. Training never enlists a civilian.",
                    "Graduate three commanders",V("commanders")>=3,V("rest")>0?"Reorganise the course after withdrawal.":null);
                Act("cadre","Open cadet training",$"Invite {candidate?.PersonalName} for three exercises.",5,11,candidate==null || cadet!=null || V("rest")>0?"Requires a willing adult and a vacant course.":null,
                    ()=>{Set("cadet",candidate!.Id);Set("partner",0);});
                Act("drill","Run a leadership exercise",$"Gain a command credit and {2+grade} military study. Costs eight fatigue.",0,12,
                    cadet==null || V("pause")>0 || cadet.Fatigue>55 || V("course")>=3?"Allow rest or complete graduation.":null,()=>{
                        cadet!.Fatigue+=8;Teach(cadet,F.Military,2+grade);Add("exercises");Add("course");Set("pause",2);});
                Act("shore","Grant a rest period","Reduce fatigue by 16 and clear suspensions.",1,V("rest")>0 || cadet?.Fatigue>55?18:2,
                    cadet==null && V("rest")==0?"No cadet or suspension.":null,()=>{if(cadet!=null)cadet.Fatigue=Math.Max(0,cadet.Fatigue-16);Set("rest",0);Set("pause",0);});
                Act("commission","Award a command diploma","Give the graduate a personal commendation and release the place.",1,16,
                    cadet==null || V("course")<3?"Complete three exercises.":null,()=>{
                        Morale(cadet!,6);Set("graduate",cadet!.Id);Set("cadet",0);Set("course",0);Finish("Command diploma",cadet.PersonalName,"commanders");});
                break;
            }
            case 273:
            {
                var town=MissionStop(n,V("campus"));
                if(b==null)
                {
                    if(V("deadline")==0)break;
                    if(town!=null)
                        for(int i=0;i<4;i++)
                            if(Person("distance"+i) is {} trainee && trainee.Fatigue<65 && V("credit"+i)<3)
                            {Add("credit"+i);Teach(trainee,F.Scholarship,1+grade);}
                    if(Day>=V("deadline") || town==null)
                    {
                        int qualified=Enumerable.Range(0,4).Count(i=>V("credit"+i)>=3);
                        if(qualified>0){Add("completions",qualified);Cool("missed");}else Add("missed");
                        Minute(n,"Open course",$"{qualified} adults finished the course.",qualified>0?2:-3);Set("deadline",0);
                    }
                    break;
                }
                var host=State.Settlements.Values.Where(t=>MissionStop(n,t.Id)!=null).OrderBy(t=>t.Id==V("campus")).FirstOrDefault();
                var group=People().Where(c=>c.Age>=18 && host!=null && c.Position.DistanceTo(host.Center)<=30+grade*20).OrderBy(c=>c.CareerStudy?.Work??0).Take(4).ToArray();
                Head("Open learning centres",$"Host {town?.Name} · registered {V("enrolled")} · deadline {V("deadline")} · completions {V("completions")}\nEach adult can study without leaving their job. Three rested days earn a certificate. Rotate the host between available settlements.",
                    "Reach a dozen adult completions",V("completions")>=12,V("missed")!=0?"Extend the next cohort or arrange a tutorial.":null);
                Act("distance","Launch a distance course",$"Open a five-day course in {host?.Name} for {group.Length} adults.",4,12,
                    host==null || group.Length==0 || V("deadline")!=0?"No eligible cohort or already open.":null,()=>{
                        Set("campus",host!.Id);Set("deadline",Day+5);Set("peer",0);Set("extended",0);Set("enrolled",group.Length);
                        for(int i=0;i<4;i++){Set("distance"+i,group.ElementAtOrDefault(i)?.Id??0);Set("credit"+i,0);}});
                Act("grace","Offer flexible deadlines","Extend the current cohort by three days once.",2,V("missed")>0?13:0,V("deadline")==0 || V("extended")!=0?"No available extension.":null,()=>{Set("extended",1);Add("deadline",3);});
                Act("study","Hold a local tutorial","Reduce fatigue by twelve among those still participating.",2,V("missed")>0?11:0,V("deadline")==0?"No course running.":null,()=>{
                    for(int i=0;i<4;i++)if(Person("distance"+i) is {} c)c.Fatigue=Math.Max(0,c.Fatigue-12);});
                Act("archive","Review failed delivery","Settle a missed cohort after updating the syllabus.",1,14,V("missed")==0?"No failed delivery.":null,()=>Cool("missed"));
                break;
            }
            case 274:
            {
                var master=Person("master");var novice=Person("apprentice");
                if(b==null)
                {
                    if(V("master")==0)break;
                    if(master==null || novice==null || master.LastTrade==null)
                    {Set("master",0);Set("apprentice",0);Set("broken",1);break;}
                    if(V("visits")<4 && master.Position.DistanceTo(novice.Position)<=18+grade*4 && master.Fatigue<60 && novice.Fatigue<60)
                    {Add("visits");Teach(novice,master.CareerStudy?.Field??F.Industry,2+grade);}
                    break;
                }
                var expert=People().Where(c=>c.LastTrade!=null).MaxBy(c=>c.CareerStudy?.Work??c.Age);
                var apprentice=People().Where(c=>c!=expert && c.LastTrade!=expert?.LastTrade).MinBy(c=>c.Age);
                Head("Letters of apprenticeship",$"Master {Name("master")} · apprentice {Name("apprentice")} · meetings {V("visits")}/4 · masters {V("masters")}\nFour rested days within {18+grade*4} tiles transmit the mentor's professional knowledge. A master needs a recorded trade.",
                    "Complete three apprenticeships",V("masters")>=3,V("broken")!=0?"A partnership dissolved. Reopen the register.":null);
                Act("register","Open apprenticeship register","Recruit two pairs and resolve abandoned contracts.",3,11,V("contracts")>0 && V("broken")==0?"Contracts available.":null,()=>{Set("contracts",2);Set("broken",0);});
                Act("bind","Bind the pair",$"{expert?.PersonalName} instructs {apprentice?.PersonalName} in {expert?.LastTrade}.",0,14,expert==null || apprentice==null || master!=null || V("contracts")==0?"Requires a master and separate novice.":null,
                    ()=>{Set("master",expert!.Id);Set("workpiece",0);Set("apprentice",apprentice!.Id);Set("visits",0);Cool("contracts");});
                Act("letters","Issue guild letters","Record the mentor and award the apprentice a qualification. The next real job still determines their occupation.",1,17,
                    master==null || novice==null || V("visits")<4?"Four meetings required.":null,()=>{
                        Teach(novice!,master!.CareerStudy?.Field??F.Industry,6);if(HasAges)novice!.CareerStudy!.Mentor=master.Id;
                        else {Set("alumnus",novice!.Id);Set("tutor",master.Id);}
                        Finish("Guild letters",novice.PersonalName+" trained with "+master.PersonalName,"masters");Set("master",0);Set("apprentice",0);});
                Act("unbind","End an apprenticeship","Release both participants without changing their orders.",0,0,master==null?"No pair.":null,
                    ()=>{Set("master",0);Set("apprentice",0);Set("visits",0);});
                break;
            }
            case 275:
            {
                var first=Site(V("first"));var second=Site(V("second"));
                if(b==null)
                {
                    if(V("first")==0)break;
                    if(first==null || V("second")!=0 && second==null){Set("lost",1);Set("due",0);break;}
                    if(V("due")!=0 && Day>=V("due"))
                    {
                        Set("due",0);
                        if(Person("reader") is {} reader){Teach(reader,F.Scholarship,3+grade);Add("loans");Add("copies");}
                        else Set("lost",1);
                    }
                    break;
                }
                var hall=Schools().FirstOrDefault(x=>x!=first && x!=second);
                var visitor=People().Where(c=>c.Id!=V("reader")).MinBy(c=>c.CareerStudy?.Work??0);
                int newTitles=n.Research.Completed.Count-V("printed");
                Head("The circulating catalogue",$"Main library #{V("first")} · branch #{V("second")} · available books {V("copies")} · return {V("due")} · loans {V("loans")}\nA second site cuts delivery time and grants wider access. New national discoveries can enter the collection. A missing borrower or host requires an inventory.",
                    "Share eight books across two libraries",V("loans")>=8 && second!=null,V("lost")!=0?"Audit missing books and reconnect the branch.":null);
                Act("shelves","Open the first library",$"Install three loan copies at {hall?.Kind} #{hall?.Id}.",5,12,hall==null || first!=null?"Requires a vacant hall.":null,
                    ()=>{Set("first",hall!.Id);Set("copies",3);Set("lost",0);});
                Act("branch","Connect a branch",$"Link {hall?.Kind} #{hall?.Id} to the catalogue.",4,14,hall==null || first==null || second!=null?"Build another school or hall.":null,()=>Set("second",hall!.Id));
                Act("loan","Lend a volume",$"{visitor?.PersonalName} returns the volume in {(second==null?4:2)} days.",0,10,
                    first==null || visitor==null || V("copies")==0 || V("due")+V("lost")>0?"Need a book, reader and no pending return.":null,()=>{
                        Set("reader",visitor!.Id);Set("due",Day+(second==null?4:2));Cool("copies");});
                Act("catalogue","Publish a discovery","Bind a volume from a completed national discovery.",1,9,first==null || newTitles<=0?"No new discovery or library.":null,()=>{Add("printed");Add("copies");});
                Act("audit","Reconcile collections","Remove missing hosts and replace a lost book.",2,16,V("lost")==0?"Catalogue complete.":null,()=>{
                    if(first==null)Set("first",0);if(second==null)Set("second",0);Set("lost",0);Set("copies",Math.Max(1,V("copies")));});
                break;
            }
            case 276:
            {
                var teacher=Person("teacher");var school=MissionStop(n,V("town"));
                if(b==null)
                {
                    if(V("end")==0)break;
                    if(school==null || teacher==null || Day>V("end"))
                    {Set("end",0);Add("misses");Minute(n,"Missed lesson","The teacher could not attend the district.",-2);break;}
                    if(teacher.Position.DistanceTo(school.Center)>24)break;
                    int lessons=0;
                    foreach(var c in ReviewRoster(n.Id))
                    {
                        if(c.Nation!=n.Id || !ScienceWilling(c) || c==teacher || c.Position.DistanceTo(school.Center)>24)continue;
                        Teach(c,F.Scholarship,3+grade);
                        if(++lessons==4+grade)break;
                    }
                    if(lessons>0){Set("end",0);Add("taught",lessons);Cool("misses");Finish("District lesson",$"{teacher.PersonalName} taught {lessons} residents at {school.Name}.","visits");}
                    break;
                }
                var lecturer=People().OrderByDescending(c=>c.CareerStudy?.Work??0).ThenByDescending(c=>c.Age).FirstOrDefault();
                var stops=State.Settlements.Values.Where(t=>MissionStop(n,t.Id)!=null);
                var target=stops.OrderBy(t=>t.Id==V("town")).ThenByDescending(t=>t.Residents-
                    Schools().Count(x=>x.Settlement==t.Id)*6).FirstOrDefault();
                Head("Travelling teachers",$"Teacher {Name("teacher")} · district {school?.Name} · last day {V("end")} · taught {V("taught")}\nLessons require the teacher and learners within 24 tiles of the district centre. Move the teacher through ordinary orders. Districts with the fewest school places take priority.",
                    "Deliver six district visits",V("visits")>=6,V("misses")>0?"A district missed instruction. Arrange a new visit.":null);
                Act("circuit","Plan a teaching circuit",$"Fund three visits with {lecturer?.PersonalName}.",3,12,lecturer==null || V("end")!=0 || teacher!=null && V("tickets")>0?"Need a lecturer and a vacant assignment.":null,
                    ()=>{Set("teacher",lecturer!.Id);Set("relief",0);Set("tickets",3);});
                Act("lesson","Schedule a district lesson",$"Arrange a visit to {target?.Name} within {8+grade} days.",0,teacher!=null && target!=null && teacher.Position.DistanceTo(target.Center)<=24?11:0,
                    teacher==null || V("end")>0 || V("tickets")==0 || target==null?"Need a district, a teacher and travel funding.":null,
                    ()=>{Set("town",target!.Id);Set("end",Day+8+grade);Cool("tickets");Set("extra",0);});
                Act("travel","Extend travel time","Grant four days to reach the class.",2,V("end")-Day<=2?12:0,V("end")==0 || V("extra")!=0?"One extension per visit.":null,
                    ()=>{Add("end",4);Set("extra",1);});
                Act("recall","Recall a teaching circuit","Cancel a visit and release the teacher without changing movement orders.",0,0,teacher==null?"No teacher.":null,()=>{Set("end",0);Set("teacher",0);});
                break;
            }
            case 277:
            {
                bool Partner(int id)=>HasDiplomacy && ValidParties(n.Id,id) && !MayFight(n.Id,id) &&
                    LiveTreaties(n.Id,id,TreatyKind.ResearchPact).Any() && !TradeRestricted(n.Id,id);
                int partner=V("partner")-1;
                var host=Person("host");
                if(b==null)
                {
                    if(V("term")==0)break;
                    if(!Partner(partner) || host==null)
                    {Set("term",0);Add("suspended");Minute(n,"Exchange suspended","The research agreement or local host lapsed.",-2);break;}
                    Cool("term");
                    if(V("term")==0)
                    {
                        Teach(host,F.Communications,8+grade);
                        ChangeRelation(partner,n.Id,3,-1,"Completed university exchange");Cool("suspended");
                        Finish("Bilateral seminar",host.PersonalName+" · "+State.Nations[partner].Name,"exchanges");
                    }
                    break;
                }
                var other=State.Nations.Where(x=>Partner(x.Id)).MinBy(x=>Attitude(x.Id,n.Id).Trust);
                var scholar=People().MaxBy(c=>c.CareerStudy?.Work??0);
                var guest=ReviewRoster(n.Id).FirstOrDefault(c=>c.Nation==n.Id && ScienceWilling(c) && c.CareerStudy?.VisitEnd>Day && c.BirthNation!=null && c.BirthNation!=n.Id && c.Id!=V("guest"));
                Head("Visiting scholar agreements",$"Local host {Name("host")} · days {V("term")} · exchanges {V("exchanges")} · visiting lectures {V("lectures")}\nJoint seminars require a live research pact. Overseas fellows use existing visiting posts, consent and travel rules. Welcome the guest once they arrive.",
                    "Complete three exchanges and host a visiting lecture",V("exchanges")>=3 && V("lectures")>0,V("suspended")>0?"Renew the partnership or reconcile the suspension.":null);
                Act("exchange","Establish exchange office","Reserve three bilateral teaching terms.",V("glossary")==1?3:6,other!=null?12:0,V("agreements")>0?"Teaching terms available.":null,()=>{Set("agreements",3);Set("glossary",0);});
                Act("seminar","Arrange a joint seminar",$"{scholar?.PersonalName} hosts a {7-grade}-day course with {other?.Name}.",2,13,
                    other==null || V("term")>0 || V("agreements")==0 || scholar==null?"Need a research partner, local host and available term.":null,()=>{
                        Set("host",scholar!.Id);Set("partner",other!.Id+1);Set("term",7-grade);Cool("agreements");});
                Act("welcome","Host a visiting lecture",$"Pay {guest?.PersonalName} two gold for a public lecture. Train the local seminar group.",2,15,
                    guest==null || V("term")==0?"Requires an arrived overseas fellow and active seminar.":null,
                    ()=>{guest!.Wealth+=2;Set("guest",guest.Id);foreach(var c in People())if(c!=guest)Teach(c,F.Communications,3);Add("lectures");});
                Act("repair","Reconcile a suspension","Remove one unresolved exchange obligation.",2,14,V("suspended")==0?"No suspended exchange.":null,()=>Cool("suspended"));
                break;
            }
            case 278:
            {
                var pupil=Person("pupil");
                if(b==null)
                {
                    if(V("end")==0)break;
                    if(pupil==null){Set("end",0);Add("dropouts");break;}
                    if(Day>=V("end")){Set("end",0);Teach(pupil,F.Scholarship,12+grade);Cool("dropouts");Finish("Scholarship completed",pupil.PersonalName,"graduates");}
                    break;
                }
                var applicants=People().Where(c=>c.Wealth<12 && c.Id!=V("pupil")).ToArray();
                var talented=applicants.OrderByDescending(c=>Aptitude(c.Id)).ThenBy(c=>c.Wealth).FirstOrDefault();
                var poorest=applicants.OrderBy(c=>c.Wealth).ThenByDescending(c=>Creativity(c.Id)).FirstOrDefault();
                Head("Means-tested grants",$"Applications {applicants.Length} · recipient {Name("pupil")} · completes day {V("end")} · awards {V("awards")} · graduates {V("graduates")}\nApplicants need fewer than twelve personal gold. Pay a scholarship directly to the learner. Choose academic merit or financial need.",
                    "Graduate five scholarship recipients",V("graduates")>=5,V("dropouts")>0?"Fund a new student or arrange an appeal.":null);
                Act("foundation","Open scholarship applications","Prepare three award rounds.",4,applicants.Length>0?13:0,V("rounds")>0?"Applications still open.":null,()=>Set("rounds",3));
                foreach(bool merit in new[]{true,false})
                {
                    var choice=merit?talented:poorest;
                    Act(merit?"merit":"need",merit?"Prioritise aptitude":"Prioritise need",$"Pay {choice?.PersonalName} six gold for {7-grade} days of support.",6,
                        merit?10:poorest?.Wealth<3?12:8,V("end")>0 || V("rounds")==0 || choice==null?"Requires a qualifying applicant and a free award round.":null,()=>{
                            choice!.Wealth+=6;Set("pupil",choice.Id);Set("maintenance",0);Set("end",Day+7-grade);Cool("rounds");Add("awards");});
                }
                Act("appeal","Hear a withdrawal appeal","Settle one dropout case and recover a round.",2,15,
                    V("dropouts")==0 || V("rounds")>=3?"No appeal available.":null,()=>{Cool("dropouts");Add("rounds");});
                break;
            }
            case 279:
            {
                if(b==null)
                {
                    if(V("close")!=0 && Day>V("close")){Set("close",0);Add("disputes");Minute(n,"Student boycott","The vote closed before the count.",-2);}
                    Cool("term");break;
                }
                var members=People().Where(c=>c.Age<=35 || c.CareerStudy!=null).ToArray();
                int access=members.Count(c=>c.Wealth<=8 || c.Home==0),study=members.Length-access;
                Head("Student assembly",$"Affordability {access} · advanced study {study} · polls close {V("close")} · policy days {V("term")} · ballots {V("ballots")}\nYoung adults and enrolled scholars vote on housing or advanced research. Count the ballot on time. A tie requires a coalition.",
                    "Hold four student ballots",V("ballots")>=4 && V("disputes")==0,V("disputes")>0?"The election was boycotted. Support a coalition.":null);
                Act("union","Register student societies","Organise an affordability society and a research society for three elections.",3,12,V("elections")>0?"Societies already registered.":null,()=>Set("elections",3));
                Act("poll","Open voting","Call a vote among eligible learners. Count within four days.",1,V("term")==0?14:0,V("close")!=0 || V("elections")==0 || members.Length<2?"Needs two students and registered societies.":null,
                    ()=>{Set("close",Day+4);Cool("elections");});
                void Mandate(int choice){Set("policy",choice);Set("spent",0);Set("term",6+grade);Set("close",0);Add("ballots");Cool("disputes");}
                Act("count","Count the votes","Grant the majority six to ten days of influence according to your Age.",0,15,
                    V("close")==0 || access==study?"Open a vote with a clear majority.":null,()=>Mandate(access>study?1:2));
                Act("coalition","Form a student coalition","Split the public grant equally between both societies.",2,access==study || V("disputes")>0?17:0,
                    V("close")==0 || members.Length<2?"Requires an open vote and two students.":null,()=>Mandate(3));
                break;
            }
        }
        if(b!=null)AcademicBoard(n,b,grade,Teach);
    }
}

internal static class SeatEducationRules
{
    internal static void Validate(SeatState s)
    {
        int R(string key)=>s.Read(key);
        bool valid=R("roll")<8 && s.Accounts.Values.All(v=>v>=0) && (s.Number switch
        {
            267=>R("focus")<=3 && (R("session")==0 || R("faculty0")>0 && R("faculty1")>0 && R("faculty0")!=R("faculty1")),
            268=>R("route")<=1 && R("within")<=R("eligible") && R("surveys")<=2,
            269=>R("places")<=3 && R("prestige")<=8 && R("funded")<=1,
            270=>R("spaces")<=3 && R("term")<=8 && R("visit")<=1,
            271 or 280=>R("classes")<=8 && R("seats")<=2 && R("assigned")<=1 && (R("assigned")==0 || R("worker")>0 && R("site")>0),
            272=>R("course")<=3 && R("pause")<=2,
            273=>R("enrolled")<=4 && Enumerable.Range(0,4).All(i=>R("credit"+i)<=3),
            274=>R("visits")<=4 && R("contracts")<=2 && (R("master")==0 || R("master")!=R("apprentice")),
            275=>R("first")==0 || R("first")!=R("second"),
            276=>R("tickets")<=3 && R("extra")<=1,
            277=>R("partner")<=WorldSettings.MaximumNations && R("term")<=7 && R("agreements")<=3,
            278=>R("rounds")<=3,
            279=>R("elections")<=3 && R("term")<=10 && R("policy")<=3,
            _=>false
        });
        valid &= s.Number switch
        {
            267=>R("rotated")<=1,
            268=>R("annex")==0||R("school")>0&&R("annex")!=R("school"),
            270=>R("support")<=2&&(R("support")==0||R("tutor")>0&&R("tutor")!=R("boarder")),
            271=>R("kits")<=1,
            274=>R("workpiece")<=1,
            277=>R("glossary")<=1&&(R("glossary")==0||R("translator")>0),
            278=>R("maintenance")<=1,
            279=>R("spent")<=1,
            _=>true
        };
        if(!valid)throw new InvalidDataException($"Invalid academic record {s.Number}.");
    }
}

public sealed partial class NationPolicy
{
    private static void EducationEffects(SeatState s,Action<E,float> change)
    {
        int V(string k)=>s.Read(k);
        switch(s.Number)
        {
            case 267:change(E.Research,V("focus") switch {1=>.14f,2=>-.05f,3=>.07f,_=>0});
                change(E.Influence,V("focus") switch {2=>.14f,1=>-.05f,3=>.07f,_=>0});break;
            case 268:change(E.Hauling,-.07f*V("route")-(V("annex")>0?.04f:0));change(E.Research,.12f*V("within")/Math.Max(1,V("eligible")));break;
            case 269:change(E.Influence,.02f*V("prestige"));change(E.Happiness,-Math.Min(4,V("attrition")));break;
            case 270:change(E.Happiness,Math.Clamp(V("alumni")-V("concerns"),-5,5));break;
            case 271:change(E.Industry,.035f*Math.Clamp(V("placements")-V("loss"),-4,4));break;
            case 272:change(E.Training,V("rest")>0?-.06f:.04f*Math.Min(4,V("commanders")));break;
            case 273:change(E.Research,.01f*Math.Clamp(V("completions")-V("missed"),-8,12));break;
            case 274:change(E.Repairs,V("broken")>0?-.08f:.04f*Math.Min(4,V("masters")));break;
            case 275:change(E.Research,V("lost")>0?-.08f:.015f*Math.Min(V("loans"),V("second")>0?10:4));break;
            case 276:change(E.CivicBuilding,.025f*Math.Clamp(V("visits")-V("misses"),-6,6));break;
            case 277:change(E.Trade,.03f*Math.Clamp(V("exchanges")-V("suspended"),-4,5));break;
            case 278:change(E.Growth,.025f*Math.Clamp(V("graduates")-V("dropouts"),-4,5));break;
            case 279:if(V("term")>0)
                {change(E.Housebuilding,V("policy")==1?.14f:V("policy")==3?.07f:0);change(E.Research,V("policy")==2?.14f:V("policy")==3?.07f:0);}
                change(E.Happiness,-Math.Min(4,V("disputes")));break;
            case 280:change(E.Training,.035f*Math.Clamp(V("careers")-V("loss"),-4,4));break;
        }
    }
}
