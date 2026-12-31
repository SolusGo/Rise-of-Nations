using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void StellarBoard(Nation n,SeatBoard b)=>Stellar(n,b);
    private void StellarDay(Nation n)=>Stellar(n,null);
    private void Stellar(Nation n,SeatBoard? b)
    {
        var s=n.Seat;
        int grade=ScienceGrade(n);
        int V(string key)=>s.Read(key);
        void Set(string key,int value)=>s.Set(key,value);
        void Add(string key,int value=1)=>s.Add(key,value);
        void Cool(string key){if(V(key)>0)Add(key,-1);}
        Building? Site(int id)=>InstitutionSite(n,id);
        IEnumerable<Building> Sites()=>ReviewSites(n.Id).Where(x=>x.Nation==n.Id && Site(x.Id)!=null);
        bool Partner(Nation other)=>HasDiplomacy && ValidParties(n.Id,other.Id) && !MayFight(n.Id,other.Id) && !TradeRestricted(n.Id,other.Id);
        bool Pact(Nation other)=>Partner(other)&&LiveTreaties(n.Id,other.Id,TreatyKind.ResearchPact).Any();
        bool Have(Resource good,int count)=>CanPayNearby(n.Id,new(){[good]=count},n.Capital);
        void Use(Resource good,int count)=>SpendNear(n.Id,good,count,n.Capital);
        Citizen? Person(string key)=>ScienceFellow(n,V(key));
        List<Citizen>? pool=null;
        List<Citizen> People()=>pool??=Trials(n).Where(ScienceWilling).ToList();
        string Name(Citizen? c)=>c?.PersonalName??"Vacant";
        void Head(string title,string text,string badge,bool done,string? warning=null)
        {
            b!.Describe(title,$"{(grade switch {0=>"Founding vision",1=>"Mechanical models",2=>"Prototype programme",3=>"Control systems",_=>"Advanced projects"})} · {CurrentSeason} · {n.Leader?.Name}\n{text}");
            b.Badge(badge,done);if(warning!=null)b.Warn(warning);
        }
        void Act(string id,string name,string description,int cost,int priority,string? reason,Action callback)=>
            b!.Offer(id,name,description,cost,reason,priority,()=>{callback();return description;});
        switch(s.Number)
        {
            case 626:
            {
                var wearer=Person("wearer");
                if(b==null)
                {
                    if(wearer==null){Set("wearer",0);Set("service",0);Set("type",0);break;}
                    if(V("service")>0){Cool("service");if(V("type")==1)wearer.Fatigue=Math.Max(0,wearer.Fatigue-2);else wearer.Happiness=Math.Min(100,wearer.Happiness+1);}
                    break;
                }
                var volunteer=People().Where(c=>c.Happiness>=60&&c.Fatigue<65).OrderByDescending(c=>c.Happiness).FirstOrDefault();
                Head("The voluntary programme",$"Participant {Name(wearer)} · type {V("type")} · remaining service {V("service")} days · fittings {V("upgrades")}.",
                    "Ten maintenance visits",V("visits")>=10,wearer!=null&&V("service")==0?"The participant needs maintenance or release.":null);
                Act("programme","Propose an augmentation programme","Offer voluntary assistive equipment to willing adults.",5,7,V("office")>0?"Programme approved.":null,()=>Set("office",1));
                foreach(int i in new[]{1,2})
                    Act("fit"+i,i==1?"Fit a mobility aid":"Fit a communication aid","Invite "+Name(volunteer)+" for a supported fitting. Use two iron.",2,8,V("office")==0||wearer!=null||volunteer==null?"Require an active programme and willing participant.":!Have(Resource.Iron,2)?"Deliver two iron.":null,()=>{
                        Use(Resource.Iron,2);Set("refit",0);Set("wearer",volunteer!.Id);Set("type",i);Set("service",6+grade);Add("upgrades");
                    });
                Act("visit","Perform maintenance","Restore the full service interval.",2,9,wearer==null||V("service")>2?"Wait until the last two days of service.":null,()=>{Set("service",6+grade);Add("visits");});
                Act("release","End participation","Return all equipment without penalty.",0,0,wearer==null?"No participant.":null,()=>{Set("wearer",0);Set("service",0);Set("type",0);});break;
            }
            case 627:
            {
                if(b==null)
                {
                    if(V("flight")>0){Cool("flight");if(V("flight")==0)Set("data",1);}
                    break;
                }
                int stage=V("stage"),cost=4+Math.Min(V("missions"),5);
                Head("The exploration programme",$"Stage {stage}/3 · flight {V("flight")} days · data {V("data")} · missions {V("missions")}. Early missions use scale models. Later Ages extend the survey range.",
                    "Three exploration milestones",V("missions")>=3);
                Act("launch","Open a launch programme","Authorise a new long-range observation mission.",6,7,stage>0?"Complete the current mission.":null,()=>Set("stage",1));
                Act("frame","Assemble a vehicle",$"Use {cost} wood and two iron.",3,8,stage!=1?"Approve a mission.":!Have(Resource.Wood,cost)||!Have(Resource.Iron,2)?"Supply wood and iron.":null,()=>{
                    Use(Resource.Wood,cost);Use(Resource.Iron,2);Set("stage",2);
                });
                Act("fly","Start the mission","Commit to the flight and wait for the observations.",3,8,stage!=2?"Complete assembly.":null,()=>{Set("observer",0);Set("stage",3);Set("flight",Math.Max(3,7-grade));});
                Act("analyse","Analyse the observations","Publish a scientific milestone for the national record.",2,9,V("data")==0?"Wait for the vehicle to report.":null,()=>{
                    if(Person("observer") is {} analyst)
                    {
                        Add("study",4+grade);analyst.Happiness=Math.Min(100,analyst.Happiness+3);
                        if(HasAges){var book=analyst.CareerStudy??=new(){Field=ResearchField.Scholarship};book.Work=Math.Min(1000000,book.Work+4+grade);book.TrainedDay=Day;}
                    }
                    Add("missions");Set("data",0);Set("stage",0);
                    Record(HistoricalEventKind.Technology,n.Id,n.SeatBuilding,"Survey mission "+V("missions"),n.Capital,"Range class "+(grade+1));
                });break;
            }
            case 628:
            {
                if(b==null)
                {
                    if(V("core")==0)break;
                    int load=V("factory")+V("registry");
                    if(load>V("core")){Add("outage");Set("factory",0);Set("registry",0);}
                    else if(load>0)Add("tasks",load);
                    break;
                }
                Head("The processing queue",$"Capacity {V("core")} · factory load {V("factory")} · registry load {V("registry")} · tasks {V("tasks")} · outages {V("outage")}.",
                    "Forty tasks",V("tasks")>=40,V("outage")>0?"Review overloads before committing the next cycle.":null);
                Act("core","Install a processing core","Supply two units of capacity plus one per development tier.",5,7,V("core")>0?"Core installed.":null,()=>Set("core",2+grade));
                foreach(string key in new[]{"factory","registry"})
                    Act(key,"Allocate to the "+key,"Cycle through zero to three processing units. Overload suspends all tasks.",1,V("factory")+V("registry")<V("core")&&V(key)<3?7:0,V("core")==0?"Install a core.":null,()=>Set(key,(V(key)+1)%4));
                Act("recover","Review the interruption","Resolve the emergency and expand capacity by one, up to six.",3,9,V("outage")==0?"No interruption.":null,()=>{Cool("outage");Set("core",Math.Min(6,V("core")+1));});break;
            }
            case 629:
            {
                if(b==null){Cool("link");if(V("link")==0){Set("first",0);Set("second",0);}break;}
                var first=Person("first");var second=Person("second");
                var pair=People().OrderBy(c=>c.Id).Take(2).ToArray();
                Head("The collective pulse",$"Linked delegates {Name(first)} and {Name(second)} · remaining {V("link")} days · agreements {V("consensus")} · disagreements {V("split")}.",
                    "Three synchronised decisions",V("consensus")>=3,V("split")>1?"Seek agreement between the delegates.":null);
                Act("pulse","Establish the first link","Invite two delegates to coordinate a development decision within four days.",4,7,V("link")>0||pair.Length<2?"Require two free delegates.":null,()=>{
                    Set("first",pair[0].Id);Set("second",pair[1].Id);Set("heard",0);Set("link",4);Set("vote",0);
                });
                foreach(int i in new[]{1,2})
                    Act("vote"+i,i==1?"Propose building":"Propose research","Record the first delegate’s proposal.",1,8,first==null||second==null||V("vote")>0?"Need an open link with two active delegates.":null,()=>Set("vote",i));
                Act("sync","Synchronise the votes","Align the delegates. Distant representatives need additional support.",first!=null&&second!=null&&first.Position.DistanceTo(second.Position)>30?4:1,9,
                    V("vote")==0||first==null||second==null?"Record a proposal first.":null,()=>{
                        if(Math.Abs(first!.Happiness-second!.Happiness)>20){Add("split");second.Happiness=(first.Happiness+second.Happiness)*.5f;}
                        else{Add("consensus");Set("focus",V("vote"));Cool("split");}Set("link",0);Set("first",0);Set("second",0);
                    });break;
            }
            case 630:
            {
                int count=V("members");
                var partner=State.Nations.Where(Pact).FirstOrDefault(x=>!Enumerable.Range(0,count).Any(i=>V("member"+i)==x.Id+1));
                int present=State.Nations.Count(x=>Pact(x)&&Enumerable.Range(0,count).Any(i=>V("member"+i)==x.Id+1));
                if(b==null)
                {
                    if(V("work")>0&&present>0){Cool("work");if(V("work")==0){Add("projects");foreach(var other in State.Nations.Where(Pact))
                        if(Enumerable.Range(0,count).Any(i=>V("member"+i)==other.Id+1))ChangeRelation(other.Id,n.Id,2,0,"Joint federation research");}}
                    break;
                }
                Head("The federation compact",$"Participating partners {present}/{count} · days to objective {V("work")} · projects {V("projects")}. The federation connects consenting research partners.",
                    "Three federation projects",V("projects")>=3,count>0&&present==0?"Renew a research pact to resume shared work.":null);
                Act("council","Convene the founding council","Open a voluntary council of research partners.",5,7,V("council")>0?"Council established.":null,()=>Set("council",1));
                Act("admit","Invite "+(partner?.Name??"a new partner"),"Admit a live research partner to the development council.",2,8,V("council")==0||partner==null||count>=6?"Requires a new research pact and room on the council.":null,()=>{
                    Set("member"+count,partner!.Id+1);Add("members");
                });
                Act("share","Launch a shared objective","Contribute four stone. A larger coalition finishes sooner.",3,7,present==0||V("work")>0||!Have(Resource.Stone,4)?"Need an active partner, a free project and four stone.":null,()=>{
                    Use(Resource.Stone,4);Set("work",8-present);
                });break;
            }
            case 631:
            {
                var town=MissionStop(n,V("region"));
                if(b==null){Cool("term");break;}
                var target=VotingTowns(n).Where(x=>x.Id!=V("last")||V("term")==0).OrderByDescending(x=>x.Center.DistanceTo(n.Capital)).ThenBy(x=>x.Id).FirstOrDefault();
                Head("The territorial directorate",$"Surveyed region {town?.Name??"none"} · districts served {V("plans")} · local mandate {V("term")} days.",
                    "Three regional mandates",V("plans")>=3);
                Act("survey","Survey regional needs","Allocate three regional surveys.",3,7,V("surveys")>0?"Surveys available.":null,()=>Set("surveys",3));
                Act("select","Select "+(target?.Name??"a district"),"Prioritise the most distant unserved territory.",1,8,V("surveys")==0||town!=null||target==null?"Find a free survey and an eligible region.":null,()=>{
                    Set("region",target!.Id);Cool("surveys");
                });
                foreach(int k in new[]{1,2})
                    Act("plan"+k,k==1?"Invest in settlement":"Invest in logistics","Strengthen local loyalty for a fixed development mandate.",3,8,town==null?"Survey a region first.":null,()=>{
                        MandateLoyalty(town!,3);Set("redirected",0);Set("term",6);Set("focus",k);Set("last",town!.Id);Set("region",0);Add("plans");
                    });break;
            }
            case 632:
            {
                var captain=Person("captain");
                if(b==null)
                {
                    if(V("crew")==0)break;
                    if(V("rations")>0&&captain!=null){Cool("rations");Add("journey");}
                    else Add("short");break;
                }
                var successor=Person("heir")??People().Where(c=>c!=captain).OrderBy(c=>c.Age).ThenBy(c=>c.Id).FirstOrDefault();
                Head("The generation vessel",$"Steward {Name(captain)} · supplied days {V("rations")} · voyage {V("journey")} days · handovers {V("generations")}.",
                    "Three cohorts",V("generations")>=3,V("short")>1?"Replace the steward or restock the closed community.":null);
                Act("manifest","Admit the founding crew","Enrol a founding steward for a multigenerational voyage.",5,8,V("crew")>0||successor==null?"Need an eligible founding steward.":null,()=>{Set("captain",successor!.Id);Set("crew",1);});
                int store=HasFood?FoodStoreNear(n.Id,n.Capital):0;
                var provision=HasFood&&store>=0?CollectiveFoods.FirstOrDefault(f=>FoodStock(n.Id,store,f)>=6):FoodKind.Provisions;
                bool surplus=n.Amount(Resource.Food)-6>=Math.Max(LockedReserve(n.Id),Rules.Meal*5*Math.Max(1,Population(n.Id))) &&
                    (HasFood?store>=0 && FoodStock(n.Id,store,provision)>=6:Have(Resource.Food,6));
                Act("stock","Restock the vessel","Reserve six food for six days of crew supplies.",1,9,V("crew")==0||V("rations")>6||!surplus?"Need spare reserves and room aboard.":null,()=>{
                    if(HasFood){TakeFood(n.Id,store,provision,6);n.UsedToday[(int)Resource.Food]+=6;}else Use(Resource.Food,6);Add("rations",6);Set("short",0);
                });
                Act("relay","Transfer stewardship","Pass the log to another volunteer after six supplied days.",2,10,successor==null||V("crew")==0||captain!=null&&V("journey")<6?"Require a fresh candidate and six supplied days or a vacancy.":null,()=>{
                    if(V("journey")>=6){Add("generations");if(V("heir")==successor!.Id){AddExperience(successor,2);Add("trained");}}Set("heir",0);Set("captain",successor!.Id);Set("journey",0);
                });break;
            }
            case 633:
            {
                var site=Site(V("plot"));
                if(b==null)
                {
                    if(V("days")==0)break;
                    if(site==null){Set("days",0);Set("plot",0);Add("lost");break;}
                    Cool("days");site.CropStock=Math.Min(Rules.Buildings[B.Farm].Crops,site.CropStock+1+grade);
                    if(V("days")==0){Add("restored");Set("last",site.Id);Set("plot",0);}
                    break;
                }
                var farm=Sites().Where(x=>x.Kind==B.Farm&&x.CropStock<Rules.Buildings[B.Farm].Crops).OrderBy(x=>x.CropStock).ThenBy(x=>x.Id).FirstOrDefault();
                Head("Controlled land recovery",$"Field #{V("plot")} · remaining days {V("days")} · restored {V("restored")} · abandoned {V("lost")}.",
                    "Three recovered plots",V("restored")>=3);
                Act("plot","Survey a restoration plot","Prepare two adaptation permits for depleted cropland.",4,8,V("permits")>0?"Permits available.":null,()=>Set("permits",2));
                Act("adapt","Begin adaptation","Deliver three stone to rehabilitate the most depleted working plot over six days.",2,8,farm==null||V("permits")==0||site!=null?"Need depleted cropland and a survey.":!Have(Resource.Stone,3)?"Deliver three stone.":null,()=>{
                    Use(Resource.Stone,3);Set("beds",0);Set("plot",farm!.Id);Set("days",6);Cool("permits");
                });
                Act("guard","Stabilise the field","Use two wood to reinforce the active planting and add up to three crop units.",2,4,site==null||V("days")<2||!Have(Resource.Wood,2)?"Need two wood and an active planting.":null,()=>{
                    Use(Resource.Wood,2);site!.CropStock=Math.Min(Rules.Buildings[B.Farm].Crops,site.CropStock+3);
                });break;
            }
            case 634:
            {
                var control=Site(V("base"));bool online=control!=null&&SiteOperational(control);
                if(b==null)
                {
                    if(V("days")==0)break;
                    Set("offline",online?0:1);if(!online){Add("missed");break;}
                    Cool("days");if(V("days")==0){Add("services");Cool("missed");}
                    break;
                }
                var host=Sites().FirstOrDefault(x=>x.Kind is B.School or B.ResearchInstitute or B.University && SiteOperational(x));
                Head("Orbital ground control",$"Station #{V("base")} · {(online?"online":"offline")} · service days remaining {V("days")} · missed {V("missed")}.",
                    "Five operational cycles",V("services")>=5,V("missed")>=2?"Restaff the ground station to resume the project.":null);
                Act("base","Commission ground control","Procure three service windows for a surface control station.",6,8,V("windows")>0?"Windows remain.":null,()=>Set("windows",3));
                Act("link","Link station #"+(host?.Id??0),"Select a staffed school, university or research institute.",2,8,host==null||online?"Need a staffed replacement station.":null,()=>{Set("base",host!.Id);Set("offline",0);});
                foreach(int i in new[]{1,2})
                    Act("service"+i,i==1?"Map the frontier":"Relay signals","Reserve four staffed days for this service.",2,7,!online||V("days")>0||V("windows")==0?"Require a staffed link and open window.":null,()=>{Set("mode",i);Set("days",4);Cool("windows");});
                break;
            }
            case 635:
            {
                int previous=V("founder"),ambition=V("ventures");
                if(b==null){Cool("survey");break;}
                Head("The celestial succession",$"Founder #{previous} · current house {n.Leader?.Name} · projects {ambition} · preparation {V("survey")} days.",
                    "A venture across reigns",V("inheritance")>0);
                Act("house","Announce a dynastic ambition","Dedicate a project to the current ruler. A successor can finish it.",5,8,previous>0?"Finish the outstanding ambition.":null,()=>{Set("witness",0);Set("founder",n.Leader!.Citizen);Set("survey",2+Math.Min(8,ambition));});
                int cost=3+Math.Min(15,ambition*2);
                Act("works","Build the observatory stage",$"Deliver {cost} stone. Each subsequent stage grows more ambitious.",3,8,previous==0||V("survey")>0||V("funded")>0||!Have(Resource.Stone,cost)?"Complete preparation and deliver stone.":null,()=>{
                    Use(Resource.Stone,cost);Set("funded",1);
                });
                Act("dedicate","Dedicate the observatory","Record both the sponsor and the presiding ruler.",2,9,V("funded")==0?"Construct a new stage first.":null,()=>{
                    if(n.Leader!.Citizen!=previous)Add("inheritance");Add("ventures");Set("founder",0);Set("funded",0);
                    Minute(n,"Dynastic venture",$"Sponsor #{previous} · presiding ruler {n.Leader.Name}",3);
                });break;
            }
            case 636:
            {
                if(b==null){Cool("heat");break;}
                Head("The computation council",$"Capacity {V("pool")} · modelling {V("models")} · planning {V("planning")} · heat {V("heat")} · solutions {V("solutions")}.",
                    "Balanced research",V("solutions")>=3,V("heat")>5?"Wait for the installation to cool.":null);
                Act("compute","Reserve computation time","Book four processing blocks plus development capacity.",4,8,V("pool")>0?"Use the remaining blocks.":null,()=>Set("pool",4+grade));
                foreach(string key in new[]{"models","planning"})
                    Act(key,"Allocate to "+key,"Spend one block. Each block generates heat.",1,V(key)<2?8:4,V("pool")==0||V("heat")>5?"Wait for cooling and reserve time.":null,()=>{Cool("pool");Add(key);Add("heat",2);});
                Act("resolve","Combine programmes","Spend two blocks of each type on a joint solution.",2,9,V("models")<2||V("planning")<2?"Assign two blocks to each programme.":null,()=>{Add("models",-2);Add("planning",-2);Add("solutions");});break;
            }
            case 637:
            {
                var delegateA=Person("worker");var host=Site(V("office"));
                if(b==null)
                {
                    if(V("term")>0&&(delegateA==null||delegateA.Happiness<50||host==null))
                    {Set("term",0);Add("lapses");Minute(n,"Convention lapsed","The host or the citizen delegate ceased to be available.",-1);}
                    else Cool("term");
                    break;
                }
                var volunteer=People().Where(c=>c.Happiness>=50).OrderByDescending(c=>c.Experience).FirstOrDefault();
                var building=Sites().FirstOrDefault(x=>x.Kind is B.CivicOffice or B.TownHall);
                Head("The participation convention",$"Citizen delegate {Name(delegateA)} · institution #{V("office")} · automation share {V("share")*25}% · review in {V("term")} days.",
                    "Three negotiated charters",V("charters")>=3,V("share")>2?"The delegate requests a lower automation share.":null);
                Act("convention","Open a participation convention","Pair a willing citizen with a public office.",4,8,delegateA!=null&&host!=null||building==null||volunteer==null?"Require a vacant convention and two participants.":null,()=>{
                    Set("worker",volunteer!.Id);Set("office",building!.Id);Set("share",1);
                });
                Act("expand","Propose greater automation","Increase the share by one quarter.",2,V("share")<2?8:0,V("term")>0||V("share")>=3||delegateA==null?"Review the charter first.":null,()=>Add("share"));
                Act("reduce","Preserve a citizen seat","Reduce the institutional share by one quarter.",1,V("share")>2?9:0,V("term")>0||V("share")<2?"No extra share to withdraw.":null,()=>Cool("share"));
                Act("ratify","Ratify participation","Delegate consent requires happiness of fifty and at least half the votes for citizens.",1,7,delegateA==null||host==null||delegateA.Happiness<50||V("share")>2||V("term")>0?"Negotiate an acceptable share.":null,()=>{Set("term",7);Add("charters");});break;
            }
            case 638:
            {
                if(b==null){Cool("run");break;}
                int product=V("template");
                Head("The fabrication cooperative",$"Template {(product==1?"housing":product==2?"industry":"none")} · queued days {V("run")} · components {V("stock")}/8 · batches {V("batches")}.",
                    "Four precision batches",V("batches")>=4);
                Act("line","Commission a microfactory","Open an abstract manufacturing project, consuming existing metal stocks.",6,7,V("open")>0?"Project authorised.":null,()=>Set("open",1));
                foreach(int i in new[]{1,2})
                    Act("make"+i,i==1?"Form housing parts":"Form industrial parts","Reserve two iron and one stone. Processing takes three days.",2,V("active")==i?5:8,
                        V("open")==0||product!=0||!Have(Resource.Iron,2)||!Have(Resource.Stone,1)?"Need an open line, two iron and one stone.":null,()=>{
                            Use(Resource.Iron,2);Use(Resource.Stone,1);Set("template",i);Set("run",3);
                        });
                Act("use","Fit the parts","Switch production priorities and credit one finished batch.",1,9,product==0||V("run")>0?"Wait for fabrication.":null,()=>{
                    Set("active",product);Set("template",0);Set("stock",Math.Min(8,V("stock")+1));Add("batches");
                });break;
            }
            case 639:
            {
                if(b==null)
                {
                    if(V("travel")==0)break;
                    Cool("travel");if(V("travel")==0)
                    {
                        int income=V("cargo")+(V("long")==1?5:2);
                        n.Store(Resource.Gold,income,float.PositiveInfinity);Set("cargo",0);Add("returns");Minute(n,"Expedition returned",income+" gold from long-distance trade.",2);
                    }
                    break;
                }
                Head("The expedition syndicate",$"Fund {V("cargo")}/10 gold · expected return in {V("travel")} days · trade voyages {V("returns")}.",
                    "Three future markets",V("returns")>=3);
                Act("consortium","Form a trading consortium","Establish a fund for abstract long-distance trade.",5,7,V("firm")>0?"Fund established.":null,()=>Set("firm",1));
                Act("fund","Reserve five gold","Commit treasury capital to the next voyage.",5,7,V("firm")==0||V("cargo")>=10||V("travel")>0?"Need an open fund and an idle expedition.":null,()=>Add("cargo",5));
                foreach(int i in new[]{1,2})
                    Act("trip"+i,i==1?"Send a short expedition":"Commit to a distant market",i==1?"Five gold for six days, return seven.":"Ten gold for fifteen days, return fifteen.",1,8,
                        V("travel")>0||V("cargo")!=5*i?"Match the exact funding target first.":null,()=>{Set("travel",i==1?6:15);Set("long",i-1);});break;
            }
            case 640:
            {
                var province=MissionStop(n,V("region"));
                if(b==null)
                {
                    if(V("term")>0)
                    {
                        if(province==null){Set("term",0);Add("lost");break;}
                        if(V("autonomy")>0&&V("governor")!=0&&(Person("governor") is not {} governor||!AtHomeIn(governor,province)))
                        {Set("autonomy",0);Add("vacancies");Minute(n,"Provincial vacancy","The governor left office and direct rule resumed.",-1);}
                        Cool("term");if(V("term")==0){MandateLoyalty(province,V("autonomy")>0?4:-2);Add("regions");}
                    }
                    break;
                }
                var district=VotingTowns(n).OrderByDescending(x=>x.Center.DistanceTo(n.Capital)).ThenBy(x=>x.Id).FirstOrDefault();
                int distance=district==null?0:(int)district.Center.DistanceTo(n.Capital);
                Head("The distant provinces",$"Region {district?.Name??"none"} · distance {distance} m · remaining mandate {V("term")} · completed terms {V("regions")}.",
                    "Three provincial terms",V("regions")>=3,V("lost")>0?"Re-establish the provincial office.":null);
                Act("centre","Establish a central office","Enable provincial mandates.",4,8,V("open")>0?"Central office active.":null,()=>Set("open",1));
                foreach(int i in new[]{1,2})
                    Act("rule"+i,i==1?"Delegate regional powers":"Direct the province",i==1?"Trade some central influence for loyalty.":"Administer directly. Costs increase with distance.",i==1?2:3+Math.Min(12,distance/25),i==1?8:6,
                        V("open")==0||district==null||V("term")>0?"Require a regional seat and a free mandate.":null,()=>{
                            Set("governor",0);Set("region",district!.Id);Set("autonomy",2-i);Set("term",6);Cool("lost");
                        });break;
            }
        }
        if(b!=null)StellarChoices(n,b,grade);
    }
}

internal static class SeatStellarRules
{
    internal static void Validate(SeatState s)
    {
        int V(string k)=>s.Read(k);
        bool ok=s.Accounts.Values.All(value=>value>=0)&&(s.Number switch
        {
            626=>V("refit")<=1&&V("type")<=2&&V("service")<=10,
            627=>V("stage")<=3&&V("flight")<=7&&V("data")<=1,
            628=>V("core")<=6&&V("factory")<=3&&V("registry")<=3,
            629=>V("vote")<=2&&V("link")<=4&&(V("first")==0||V("first")!=V("second")),
            630=>V("members")<=6&&V("work")<=7&&Enumerable.Range(0,V("members")).All(i=>V("member"+i) is >0 and <=WorldSettings.MaximumNations),
            631=>V("redirected")<=1&&V("term")<=6&&V("focus")<=2&&V("surveys")<=3,
            632=>(V("heir")==0||V("heir")!=V("captain"))&&V("rations")<=12&&V("crew")<=1,
            633=>V("days")<=6&&V("permits")<=2,
            634=>V("offline")<=1&&V("days")<=4&&V("mode")<=2&&V("windows")<=3,
            635=>V("survey")<=10&&V("funded")<=1,
            636=>V("pool")<=8&&V("heat")<=7,
            637=>V("share")<=3&&V("term")<=7,
            638=>V("stock")<=8&&V("run")<=3&&V("template")<=2,
            639=>V("cargo") is 0 or 5 or 10&&V("travel")<=15&&V("long")<=1&&(V("travel")==0||V("cargo")==5+5*V("long")),
            640=>V("term")<=6&&V("autonomy")<=1,
            _=>false
        });
        if(!ok)throw new InvalidDataException("Invalid advanced project.");
    }
}

public sealed partial class NationPolicy
{
    private static void StellarEffects(SeatState s,Action<E,float> change)
    {
        int V(string k)=>s.Read(k);
        switch(s.Number)
        {
            case 626:if(V("service")>0)change(V("type")==1?E.March:E.Influence,.10f);break;
            case 627:change(E.Research,.035f*Math.Min(4,V("missions")));break;
            case 628:change(E.Industry,.045f*V("factory"));change(E.CivicBuilding,.045f*V("registry"));break;
            case 629:change(V("focus")==1?E.Construction:E.Research,.025f*Math.Clamp(V("consensus")-V("split"),-5,5));break;
            case 630:change(E.Influence,.03f*Math.Min(5,V("projects")));break;
            case 631:if(V("term")>0)change(V("focus")==1?E.Housebuilding:E.Hauling,.14f);break;
            case 632:change(E.Growth,.02f*Math.Clamp(V("generations")-V("short"),-5,5));break;
            case 633:change(E.Harvest,.03f*Math.Min(4,V("restored")));break;
            case 634:if(V("days")>0&&V("offline")==0)change(V("mode")==1?E.Scouting:E.Influence,.12f);break;
            case 635:change(E.Influence,.03f*Math.Min(5,V("ventures")));break;
            case 636:change(E.Research,.025f*Math.Min(6,V("solutions")));break;
            case 637:if(V("term")>0)change(E.Industry,.05f*V("share"));break;
            case 638:change(V("active")==1?E.Housebuilding:E.Industry,.018f*V("stock"));break;
            case 639:change(E.Trade,.02f*Math.Min(6,V("returns")));break;
            case 640:if(V("term")>0)change(E.Influence,V("autonomy")==1?-.05f:.14f);break;
        }
    }
}
