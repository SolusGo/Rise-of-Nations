using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private int FaithStage(Nation n)=>CurrentAge(n.Id) switch {0=>2,<=4=>0,<=7=>1,<=10=>2,<=13=>3,_=>4};
    private static void FaithTrust(SeatState s,int change)=>s.Trust=Math.Clamp(s.Trust+change,0,100);
    private Building? InstitutionSite(Nation n,int id)=>State.Buildings.TryGetValue(id,out var site) && site.Nation==n.Id &&
        site.Health>0 && site.Complete && (SettlementOf(site) is not {} t || Occupant(t)==null)?site:null;
    private Settlement? MissionStop(Nation n,int id)=>State.Settlements.GetValueOrDefault(id) is {} town &&
        town.Nation==n.Id && town.AbandonedDay==null && Occupant(town)==null?town:null;
    private static int CommunityMask(IEnumerable<Citizen> people)
    {
        int mask=0;
        foreach(var person in people)mask|=1<<(int)person.Belief;
        return mask;
    }

    private void FaithDay(Nation n)
    {
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        void Set(string key,int amount)=>s.Set(key,amount);
        void Add(string key,int amount=1)=>s.Add(key,amount);
        void Cool(string key){if(V(key)>0)Add(key,-1);}
        int era=FaithStage(n);
        var head=n.Ministry.Current;
        var leader=n.Leader?.Citizen??0;
        bool worked=false,oathKept=false;
        int servedGuest=0;
        switch(s.Number)
        {
            case 151 when V("site")!=0 && V("dedicated")==0:
                var site=InstitutionSite(n,V("site"));
                if(site==null || V("fund")==0 || site.Design?.Paused==true)
                { Set("neglect",Math.Min(12,V("neglect")+1));break; }
                if(V("sponsor")!=leader && leader>0)
                {
                    Add("generations");Set("sponsor",leader);
                    Minute(n,"Patronage inherited",$"{head?.Name} took charge of the monument.",2);
                }
                if(V("stone")==0 || V("work")>=36)break;
                Add("fund",-1);Add("stone",-1);Add("work",2+era);Cool("neglect");worked=true;
                break;
            case 152 when V("end")>0:
                if(SynodVolunteer(n,V("guide"))==null){Set("end",0);Set("interrupted",1);break;}
                if(Day>=V("end"))
                {
                    Set("end",0);Add("insights",V("silent")>0?3:2);
                    Minute(n,"Retreat completed","A volunteer returned to the fellowship with new insights.",2);
                }
                break;
            case 153:
                Cool("term");
                if(V("term")==0 || SynodVolunteer(n,V("senior"))==null || Competitor(n,V("delegate"))==null)
                { Set("accord",0);Set("term",0); }
                break;
            case 154 when V("due")>0 && Day>=V("due"):
                bool fulfilled=V("claim")==1?n.MealCoverage>=.98f:V("claim")==2?
                    n.Research.Completed.Count>V("known"):s.Census.Unhoused<V("unhoused");
                if(fulfilled){Add("verified");Cool("doubt");}
                else Add("doubt",2);
                Set("due",0);
                Minute(n,"Public reckoning",fulfilled?"The public test confirmed the prediction.":"The prediction failed. The assembly demands an explanation.",fulfilled?4:-5);
                break;
            case 155 when V("meeting")>0:
                int consent=0;
                for(int i=0;i<4;i++)
                    if(SynodVolunteer(n,V("voice"+i)) is {} member && (int)member.Belief==i && member.Happiness>=60)
                        consent|=1<<i;
                Set("consent",consent);
                if(Day>V("meeting")){Set("meeting",0);Add("walkouts");Minute(n,"Council adjourned","The delegates left without an agreement.",-3);}
                break;
            case 156 when V("oath")>0:
                bool kept=V("oath")==1?EffectiveWageTax(n.Id)<=.15f:n.MealCoverage>=.95f;
                if(!kept){Set("oath",0);Set("breach",1);Minute(n,"Broken covenant","The promised standard was not met.",-5);}
                else if(Day>=V("renewal")){Set("oath",0);Add("terms");oathKept=true;Minute(n,"Covenant fulfilled","Renew or release the community from its promise.",3);}
                else Add("days");
                break;
            case 157 when V("vault")>0:
                var vault=InstitutionSite(n,V("vault"));
                if(vault==null){Set("vault",0);Set("atRisk",1);Minute(n,"Emergency custody","The collection was evacuated into temporary care.",-4);break;}
                bool danger=vault.Health<.75f*MaxStructureHealth(vault) || State.Weather.Values.Any(w=>w.Site==vault.Id && w.WarnedDay<=Day && w.Ends>Day);
                if(danger && V("guard")==0)Set("atRisk",1);
                else if(V("atRisk")==0)Add("safeDays");
                Cool("guard");break;
            case 158 when V("kitchen")>0:
                if(V("shift")==0 || SynodVolunteer(n,V("cook"))==null){Set("shift",0);break;}
                Cool("shift");
                var guest=Trials(n).Where(c=>c.Hunger>2 && c.Id!=V("cook")).MaxBy(c=>c.Hunger);
                if(guest==null)break;
                var meal=CollectiveMeal(n,guest,2);
                if(meal.Reason!=null){Set("shortage",1);break;}
                int before=V("meals");
                CollectiveServe(n,guest,meal.Store,meal.Kind,"meals");
                if(V("meals")>before){Set("shortage",0);servedGuest=guest.Id;}
                break;
            case 159 when V("arrival")>0:
                var stop=MissionStop(n,V("town"));
                if(stop==null || leader!=V("traveller"))
                {Set("arrival",0);Set("stranded",1);Minute(n,"Itinerary interrupted","The host or the officeholder changed.",-3);break;}
                if(V("packs")==0){Set("stranded",1);Add("arrival");break;}
                Add("packs",-1);
                if(Day>=V("arrival"))
                {
                    Set("arrival",0);Set("lastTown",stop.Id);Add("visits");
                    stop.Loyalty=Math.Min(100,stop.Loyalty+5);
                    Minute(n,"Travelling mission",$"{head?.Name} concluded a visit to {stop.Name}.",2);
                }
                break;
            case 160:
                if(V("figure")!=0 && V("figure")!=leader)
                {
                    Set("crisis",V("legacy")==0?1:0);Set("following",V("legacy")==0?0:V("following")/2);
                    Set("legacy",0);Set("figure",leader);
                    Minute(n,"Change of leadership","The movement faced a succession test.",V("crisis")>0?-6:0);
                }
                if(V("figure")!=0)Set("following",Math.Clamp(V("following")+Math.Clamp(((head?.Standing??0)+n.Ministry.Approval-105)/6,-6,5),0,100));
                Cool("fatigue");break;
            case 161 when V("deadline")>0 && Day>=V("deadline"):
                bool emergency=n.MealCoverage<.9f || n.SeatLostDay>0 || State.Weather.Values.Any(w=>w.Nation==n.Id && w.WarnedDay<=Day && w.Ends>Day);
                bool supplied=V("kits")>=2;
                if(supplied){Add("kits",-2);Add("drills");Set("response",emergency?6:2);}
                if(!emergency)Add("falseAlarms");
                if(emergency && !supplied)Set("panic",1);
                Set("deadline",0);
                Minute(n,"Preparedness review",!emergency?"False alarm. Supplies assigned to a drill.":supplied?"Kits deployed to the relief effort.":"Kits unavailable. Public confidence fell.",emergency?(supplied?6:-6):-2);
                break;
            case 161:Cool("response");break;
            case 162:
                if(V("festival")>0 && Day>V("festival"))
                {Set("festival",0);Add("misses");Minute(n,"Missed gathering","The calendar passed the chosen date.",-2);}
                Cool("seasonal");break;
            case 163 when V("reserve")>0:
                if(DaysToNextSeason==6)
                {
                    if(V("stewardship")==0){Add("harm");Minute(n,"Seasonal neglect","No steward served last season.",-3);}
                    else {Add("seasons");Cool("harm");}
                    Set("stewardship",0);
                }
                break;
            case 164 when V("record")>0:
                if(V("caretaker")!=0 && Competitor(n,V("caretaker"))==null)Set("caretaker",0);
                if(V("caretaker")==0 && Day>V("visit")+5)Set("neglect",1);
                else if(V("caretaker")>0 && Day>=V("visit")+6){Add("observances");Set("visit",Day);Set("neglect",0);}
                break;
            case 165 when V("institution")>0:
                if(SynodVolunteer(n,V("a")) is not {} first || SynodVolunteer(n,V("b")) is not {} second || first.Belief==second.Belief)
                {Set("institution",0);Add("disputes");Minute(n,"Shared charter","The co-chairs no longer represent distinct willing communities.",-2);break;}
                if(V("fund")>0){Add("fund",-1);Add("sharedDays");Cool("disputes");}
                else {Set("institution",0);Add("disputes");}
                break;
        }
        if(V("riteDays")>0)FaithServiceDay(n,era,worked,servedGuest,oathKept);
    }

    private void FaithBoard(Nation n,SeatBoard b)
    {
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        void Set(string key,int amount)=>s.Set(key,amount);
        void Add(string key,int amount=1)=>s.Add(key,amount);
        void Ease(string key){if(V(key)>0)Add(key,-1);}
        int era=FaithStage(n);
        var head=n.Ministry.Current;
        int leader=n.Leader?.Citizen??0;
        bool Stock(Resource r,int qty)=>CanPayNearby(n.Id,new(){[r]=qty},n.Capital);
        List<Citizen>? residents=null;
        List<Citizen> Pool()=>residents??=Trials(n);
        IEnumerable<Citizen> Volunteers()=>Pool().Where(SynodWilling);
        IEnumerable<Building> Sites()=>ReviewSites(n.Id).Where(x=>x.Nation==n.Id && x.Complete &&
            x.Kind is B.TownHall or B.MeetingHouse or B.School && InstitutionSite(n,x.Id)!=null);
        string Name(int id)=>State.Citizens.GetValueOrDefault(id)?.PersonalName??"vacant";
        void Present(string title,string text,string goal,bool achieved,string? crisis=null)
        {
            b.Describe(title,text);b.Badge(goal,achieved);if(crisis!=null)b.Warn(crisis);
        }
        void Act(string id,string label,string help,int gold,int priority,string? blocked,Action commit)=>
            b.Offer(id,label,help,gold,blocked,priority,()=>{commit();return help;});
        switch(s.Number)
        {
            case 151:
            {
                var site=InstitutionSite(n,V("site"));
                var host=Sites().OrderByDescending(t=>t.Kind==B.MeetingHouse).FirstOrDefault();
                int work=V("work");
                Present("Patrons of the cathedral",$"Site {site?.Id.ToString()??"vacant"} · work {work}/36 · patron fund {V("fund")} · cut stone {V("stone")} · successors {V("generations")}\nEach active day consumes one fund and one stone for {2+era} work. A new leader inherits the unfinished monument. Dedication raises civic construction.",
                    "An inheritance in stone",V("dedicated")>0 && V("generations")>0,V("neglect")>=3?"Restore the host and patronage to restart work.":null);
                Act("foundation","Lay foundations",$"Attach the monument to {host?.Kind} #{host?.Id}. Establish four days of patronage. Work survives loss of a former site.",8,14,
                    site!=null || host==null || V("dedicated")>0?"Needs a vacant commission and a national hall, meeting house or school.":null,
                    ()=>{Set("site",host!.Id);Set("sponsor",leader);Add("fund",4);Set("neglect",0);});
                Act("stone","Deliver cut stone","Commit four local stone to the building.",0,work<36 && V("stone")<3?10:0,
                    !Stock(Resource.Stone,4) || V("stone")>12 || work>=36?"Needs four stone near the capital and space in the unfinished works.":null,
                    ()=>{SpendNear(n.Id,Resource.Stone,4,n.Capital);Add("stone",4);});
                Act("patron","Invite a patron","Ask a willing resident with at least twelve gold to donate two gold for two work days.",0,V("fund")<=2?12:0,
                    Volunteers().All(c=>c.Wealth<12) || V("fund")>=10 || work>=36?"Needs a willing patron and an outstanding cost.":null,()=>{
                        var patron=Volunteers().First(c=>c.Wealth>=12);patron.Wealth-=2;Add("fund",2);Minute(n,"Patron",patron.PersonalName+" funded two work days.");});
                Act("grant","Renew public patronage","Provide six further work days.",6,V("fund")<2 && work<36?11:0,
                    V("fund")>8 || work>=36?"No further grant required.":null,()=>Add("fund",6));
                Act("dedicate","Dedicate the cathedral","Open the completed monument. Gain five trust.",2,20,work<36 || site==null || V("dedicated")!=0?"Complete the active monument first.":null,
                    ()=>{Set("dedicated",1);Set("neglect",0);FaithTrust(s,5);});
                break;
            }
            case 152:
            {
                var guide=Volunteers().OrderByDescending(c=>c.Happiness).FirstOrDefault();
                Present("Schools of contemplation",$"Guide {Name(V("guide"))} · return day {V("end")} · insights {V("insights")} · tradition {V("tradition")}\nRetreats need a willing guide throughout. Study improves research. Service improves recovery. Both occupy the same school.",
                    "Two ways of knowing",V("study")>0 && V("service")>0,V("interrupted")>0?"The guide withdrew. Invite another willing resident.":null);
                Act("retreat","Host a retreat",$"{guide?.PersonalName} leads a {6-era}-day retreat for two insights. Trade falls while the retreat is open.",4,V("insights")<2 && V("riteDays")==0?10:0,
                    guide==null || V("end")>0?"A willing free guide is required.":null,()=>{
                        Set("guide",guide!.Id);Set("end",Day+6-era);Set("silent",0);Set("interrupted",0);});
                Act("quiet","Extend the silence","Add two days and earn one more insight on completion.",0,2,V("end")==0 || V("silent")>0?"Available once per retreat.":null,
                    ()=>{Set("silent",1);Add("end",2);});
                foreach(int route in new[]{1,2})
                {
                    string key=route==1?"study":"service";
                    Act(key,route==1?"Establish a study circle":"Establish a service circle",route==1?"Spend two insights for 12% more research.":"Spend two insights for 12% faster recovery.",0,
                        route==2 && s.Census.Hungry>0?14:10,V("insights")<2 || V("tradition")==route?"Needs two insights and a change of school.":null,
                        ()=>{Set("tradition",route);Add("insights",-2);Add(key);});
                }
                Act("welcome","Welcome volunteers","Raise the morale of nearby civilian candidates by three.",1,guide==null?12:0,V("welcome")>Day?"Visitors are still arriving.":null,()=>{
                    Set("welcome",Day+5);foreach(var c in Pool().Where(c=>c.Unit==null))c.Happiness=Math.Min(100,c.Happiness+3);});
                break;
            }
            case 153:
            {
                var senior=Volunteers().MaxBy(c=>c.Age);
                var nominee=Pool().Where(c=>c.Id!=V("senior")).MaxBy(c=>c.Happiness);
                int opposition=V("division");
                Present("Clerical review bench",$"Senior {Name(V("senior"))} · elected delegate {Name(V("delegate"))} · sitting {V("term")} days · division {opposition}\nJoint assent lowers the threshold for ordinary acts by five. A divided bench raises it by five until mediation.",
                    "Mutual assent",V("joint")>=3 && opposition==0,opposition>=2?"The chambers refuse cooperation. Mediate or convene a new bench.":null);
                Act("bench","Convene the senior bench",$"Seat {senior?.PersonalName} and call a public election for the other seat.",5,V("term")==0?10:0,
                    senior==null || V("term")>0?"Requires a willing senior and an expired sitting.":null,
                    ()=>{Set("senior",senior!.Id);Set("delegate",0);Set("accord",0);});
                Act("election","Elect a delegate",$"The adult electorate votes among up to five residents. Sitting lasts {6+era} days.",2,12,
                    V("senior")==0 || V("term")>0 || nominee==null?"Convene the senior bench first.":null,()=>{
                        var slate=Pool().Where(c=>c.Id!=V("senior")).Take(5);
                        var winner=Ballot(slate,ReviewRoster(n.Id).Where(c=>CanServe(c,n.Id)));
                        Set("delegate",winner.Id);Set("term",6+era);Minute(n,"Elected delegate",winner.PersonalName+" won the public seat.");});
                Act("assent","Seek joint assent","Members agree at a combined 120 happiness. Failure adds a division.",0,9,V("term")==0 || V("accord")!=0?"Requires two sitting members without a compact.":null,()=>{
                    float combined=(Competitor(n,V("senior"))?.Happiness??0)+(Competitor(n,V("delegate"))?.Happiness??0);
                    if(combined>=120){Set("accord",1);Add("joint");Ease("division");}
                    else Add("division");});
                Act("mediate","Mediate differences","Remove one division and restore five happiness to both members.",3,14,opposition==0?"No active division.":null,()=>{
                    Ease("division");foreach(int seat in new[]{V("senior"),V("delegate")})if(Competitor(n,seat) is {} c)c.Happiness=Math.Min(100,c.Happiness+5);});
                break;
            }
            case 154:
            {
                bool active=V("due")!=0;
                Present("Book of predictions",$"Public test on day {V("due")} · predictions kept {V("verified")} · doubts {V("doubt")}\nThe result is checked against national conditions. Success adds trust and influence. A failure adds two doubts.",
                    "A fulfilled word",V("verified")>=4 && V("doubt")==0,V("doubt")>=2?"Public doubt is hurting influence. Acknowledge an error.":null);
                string[] claims=["Restore meal coverage to 98%","Complete a new discovery","Reduce the unhoused adult count"];
                for(int i=1;i<=3;i++)
                {
                    int choice=i;
                    Act(i==1?"proclaim":"claim"+i,claims[i-1],$"Public review in {7-era} days.",3,i==2 && n.Research.Queue.Count>0?11:8,
                        active?"A test is pending.":i==3 && s.Census.Unhoused==0?"No unhoused adults.":null,
                        ()=>{Set("claim",choice);Set("known",n.Research.Completed.Count);Set("unhoused",s.Census.Unhoused);Set("due",Day+7-era);});
                }
                Act("apology","Acknowledge error","Remove two doubts and lose three authority.",0,15,V("doubt")==0?"No outstanding doubt.":null,
                    ()=>{Set("doubt",Math.Max(0,V("doubt")-2));s.Legitimacy=Math.Max(0,s.Legitimacy-3);});
                break;
            }
            case 155:
            {
                var reps=Volunteers().GroupBy(c=>c.Belief).Select(g=>g.MaxBy(c=>c.Happiness)!).ToArray();
                int required=V("invited");
                Present("Council of communities",$"{string.Join(", ",reps.Select(c=>c.Belief+" · "+c.PersonalName))}\nSession until {V("meeting")} · approvals {System.Numerics.BitOperations.PopCount((uint)V("consent"))} · accords {V("accords")}\nEach represented community must freely assent at 60 happiness. Other groups cannot sign on their behalf.",
                    "Every voice heard",V("accords")>=3 && V("diverse")>=1,V("walkouts")>0?"Delegates walked out. Reopen talks and hear concerns.":null);
                Act("assembly","Bring communities together",$"Invite one willing voice per resident tradition for {4+era} days.",4,V("riteDays")==0?9:0,
                    V("meeting")!=0 || reps.Length==0?"Needs willing delegates and a free session.":null,()=>{
                        for(int i=0;i<4;i++)Set("voice"+i,0);
                        foreach(var c in reps)Set("voice"+(int)c.Belief,c.Id);
                        Set("invited",CommunityMask(reps));Set("meeting",Day+4+era);Set("consent",0);Set("sealedCouncil",0);});
                Act("assent","Record unanimous consent","Gain four trust. A multi-community agreement also builds influence.",0,18,
                    V("meeting")==0 || V("consent")!=required || required==0?"Await consent from all invited groups.":null,()=>{
                        Set("meeting",0);Add("accords");Set("sealedCouncil",V("accords"));if((required&(required-1))!=0)Add("diverse");Ease("walkouts");FaithTrust(s,4);});
                Act("consult","Hear concerns","Raise the morale of willing representatives by four. Release one walkout grievance.",2,7,null,()=>{
                    foreach(var c in reps)c.Happiness=Math.Min(100,c.Happiness+4);Ease("walkouts");});
                Act("adjourn","Close the sitting","End a meeting without ratification. Lose two authority.",0,0,V("meeting")==0?"No session.":null,
                    ()=>{Set("meeting",0);s.Legitimacy=Math.Max(0,s.Legitimacy-2);});
                break;
            }
            case 156:
            {
                Present("Renewal of promises",$"Promise {V("oath")} · review day {V("renewal")} · honoured terms {V("terms")}\nCheck the pledged standard every day. Fulfil a full term for three trust or pay five trust when the promise breaks.",
                    "A covenant renewed",V("terms")>=3 && V("breach")==0,V("breach")>0?"A promise was broken. Offer restitution.":null);
                string? blocked=V("oath")!=0?"An oath is active.":V("breach")>0?"Make restitution.":null;
                Act("renew","Renew covenant",$"Keep effective wage tax at or below 15% for {4+era} days. Increase household growth.",4,EffectiveWageTax(n.Id)<=.15f?14:0,blocked,
                    ()=>{Set("oath",1);Set("renewal",Day+4+era);});
                Act("bread","Pledge daily bread",$"Maintain at least 95% meal coverage for {4+era} days. Increase food production.",4,n.MealCoverage>=.95f?12:0,blocked,
                    ()=>{Set("oath",2);Set("renewal",Day+4+era);});
                Act("release","Seek release","End an active oath without breach at a cost of three authority.",0,0,V("oath")==0?"No oath.":null,
                    ()=>{Set("oath",0);s.Legitimacy=Math.Max(0,s.Legitimacy-3);});
                Act("repay","Offer restitution","Clear a breach by giving up four authority.",0,16,V("breach")==0?"No broken oath.":null,
                    ()=>{Set("breach",0);s.Legitimacy=Math.Max(0,s.Legitimacy-4);});
                break;
            }
            case 157:
            {
                var current=InstitutionSite(n,V("vault"));
                var host=Sites().Where(t=>t!=current).MaxBy(t=>t.Health/MaxStructureHealth(t));
                Present("Custody of the collection",$"Vault {current?.Kind} #{V("vault")} · guard days {V("guard")} · safe days {V("safeDays")}\nDamage, occupation and forecast disasters put the collection at risk. Transfer it to a safe site or recover it after repairs.",
                    "Guardians of memory",V("safeDays")>=12 && V("rescued")>0,V("atRisk")>0?"The collection needs a safe vault or an emergency rescue.":null);
                Act("vault","Prepare a vault",$"Secure the collection at {host?.Kind} #{host?.Id}. New custody includes three guard days.",6,13,
                    current!=null || host==null?"Requires a free hall, meeting house or school.":null,()=>{
                        Set("vault",host!.Id);Set("guard",3);if(V("atRisk")!=0)Add("rescued");Set("atRisk",0);});
                Act("guard","Assign a watch",$"Purchase {5+era} days of protection at the site.",3,V("guard")<=1?11:0,current==null || V("guard")>1?"Guard due at a standing site only.":null,
                    ()=>Set("guard",5+era));
                Act("transfer","Transfer artefacts",$"Move the collection to {host?.Kind} #{host?.Id} and lift the alarm.",4,V("atRisk")>0?17:0,
                    current==null || host==null || host.Health<MaxStructureHealth(host)*.75f?"Another safe host is needed.":null,
                    ()=>{Set("vault",host!.Id);if(V("atRisk")>0)Add("rescued");Set("atRisk",0);});
                Act("rescue","Recover the collection","Recover artefacts at the repaired original site. Provide three days of security.",2,16,
                    V("atRisk")==0 || current==null || current.Health<.75f*MaxStructureHealth(current)?"Repair the threatened site first.":null,()=>{
                        Set("atRisk",0);Set("guard",3);Add("rescued");});
                break;
            }
            case 158:
            {
                var volunteer=Volunteers().MaxBy(c=>c.Happiness);
                Present("Common table",$"Kitchens {V("kitchen")} · volunteer {Name(V("cook"))} · shifts {V("shift")} · meals {V("meals")}\nEach shift feeds one hungry guest from their reachable stock. The last two days of civilian food and higher national reserves are protected.",
                    "Room for everyone",V("meals")>=8,V("shortage")>0?"Serving stopped at the protected reserve. Resupply the pantry.":null);
                Act("kitchen","Open a charity kitchen","Create a volunteer rota. Maintain a working pantry separately.",6,16,V("kitchen")!=0?"Kitchen already open.":null,
                    ()=>Set("kitchen",1));
                Act("rota","Invite a volunteer",$"{volunteer?.PersonalName} offers up to {4+era} daily shifts. Service stops on withdrawal.",0,13,
                    volunteer==null || V("kitchen")==0 || V("shift")!=0?"Requires a kitchen, a vacancy and a willing civilian.":null,
                    ()=>{Set("cook",volunteer!.Id);Set("shift",4+era);});
                Act("fund","Provide shopping money","Transfer two gold to the poorest local candidate. Food still has to be bought normally.",2,V("shortage")>0?7:0,
                    Pool().Count==0?"No guest.":null,()=>{Pool().MinBy(c=>c.Wealth)!.Wealth+=2;Add("grants");});
                Act("rest","End the rota","Release the volunteer and suspend service.",0,0,V("shift")==0?"No active shifts.":null,()=>Set("shift",0));
                break;
            }
            case 159:
            {
                var target=State.Settlements.Values.Where(x=>x.Nation==n.Id && MissionStop(n,x.Id)!=null)
                    .OrderBy(x=>x.Id==V("lastTown")).ThenBy(x=>x.Loyalty).FirstOrDefault();
                int journey=target==null?0:Math.Clamp(1+(int)(target.Center.DistanceTo(n.Capital)/(25+10*era)),1,9);
                Present("Travelling court",$"Mission leader {head?.Name} · supplies {V("packs")} · arrival {V("arrival")} · visits {V("visits")}\nTravel consumes one pack per day. A completed visit grants five town loyalty. The office itinerary leaves player movement orders intact.",
                    "A welcome in every valley",V("visits")>=5 && V("stranded")==0,V("stranded")>0?"The mission needs supplies or a new destination.":null);
                Act("provisions","Equip the mission","Supply four travel days. Resume a stranded mission.",3,V("packs")<journey || V("stranded")>0?15:0,
                    V("packs")>8?"Packs full.":null,()=>{Add("packs",4);Set("stranded",0);});
                Act("depart","Visit "+target?.Name,$"Journey of {journey} days. A change of leader interrupts the itinerary.",1,10,
                    target==null || V("arrival")>0 || V("packs")==0?"Need a host, supplies and a free itinerary.":null,()=>{
                        Set("town",target!.Id);Set("arrival",Day+journey);Set("traveller",leader);Set("stranded",0);});
                Act("return","Return to the capital","Cancel the trip. Unspent packs remain. Lose two trust.",0,0,V("arrival")==0?"Already at headquarters.":null,
                    ()=>{Set("arrival",0);Set("stranded",0);FaithTrust(s,-2);});
                break;
            }
            case 160:
            {
                int reputation=(head?.Standing??0)+n.Ministry.Approval;
                int attendance=Math.Clamp(reputation/6+era-V("fatigue")*4,2,40);
                Present("The public platform",$"{head?.Name} · standing {head?.Standing} · approval {n.Ministry.Approval} · following {V("following")}/100 · fatigue {V("fatigue")}\nReputation below 105 erodes support. A movement without a succession plan collapses when its leader departs.",
                    "Sustain a following of eighty and arrange succession",V("following")>=80 && V("legacy")>0,V("crisis")>0?"The movement lost its figurehead.":null);
                Act("rally","Hold a rally",$"Gain up to {attendance} support. Repeated rallies reduce attendance.",5,attendance>10?12:1,
                    leader==0 || V("crisis")>0 || V("following")>=100?"Resolve any crisis and make room for new supporters.":null,()=>{
                        Set("figure",leader);Set("following",Math.Min(100,V("following")+attendance));Set("fatigue",Math.Min(8,V("fatigue")+3));});
                Act("heir","Announce a succession plan","Surrender ten support to preserve half the movement on succession.",2,14,
                    V("following")<35 || V("legacy")>0?"Requires 35 support and no existing plan.":null,()=>{Set("legacy",1);Add("following",-10);});
                Act("rebuild","Reorganise the movement","Abandon previous claims. Rebuild around the current leader at four trust cost.",0,18,
                    V("crisis")==0?"No leadership crisis.":null,()=>{Set("figure",leader);Set("fatigue",0);Set("crisis",0);FaithTrust(s,-4);});
                Act("rest","Suspend appearances","Remove three fatigue at a cost of two support.",0,V("fatigue")>=4?16:0,V("fatigue")==0?"No fatigue.":null,
                    ()=>{Set("fatigue",Math.Max(0,V("fatigue")-3));Set("following",Math.Max(0,V("following")-2));});
                break;
            }
            case 161:
            {
                bool warning=State.Weather.Values.Any(w=>w.Nation==n.Id && w.WarnedDay<=Day && w.Ends>Day);
                Present("The watch for calamity",$"Weather warning {(warning?"active":"none")} · kits {V("kits")}/8 · review day {V("deadline")} · drills {V("drills")} · false alarms {V("falseAlarms")} · relief days {V("response")}\nReviews check public weather warnings, food coverage and loss of the seat. Each response spends two kits.",
                    "Conduct three emergency deployments",V("drills")>=3,V("panic")>0?"Emergency supplies failed to arrive.":null);
                Act("cache","Prepare emergency stores","Pack two kits at a cost of two local wood.",5,V("kits")<2?16:5,
                    V("kits")>6 || !Stock(Resource.Wood,2)?"Need two local wood and space for two kits.":null,()=>{
                        SpendNear(n.Id,Resource.Wood,2,n.Capital);Add("kits",2);});
                Act("alarm","Announce a prediction","Public review in two days. A false alarm costs trust even when supplied.",0,warning||n.MealCoverage<.9f?10:1,
                    V("deadline")>0?"A review is pending.":null,()=>Set("deadline",Day+2));
                Act("relief","Distribute relief",$"Spend two kits to end panic and provide {4+era} days of faster recovery.",1,V("panic")>0?20:0,
                    V("kits")<2?"Need two kits.":null,()=>{Add("kits",-2);Set("panic",0);Set("response",4+era);});
                Act("retract","Retract the warning","Withdraw a prediction at a cost of one trust.",0,0,V("deadline")==0?"No prediction.":null,
                    ()=>{Set("deadline",0);FaithTrust(s,-1);});
                break;
            }
            case 162:
            {
                int alignment=Day+DaysToNextSeason;
                bool today=Day==V("festival");
                Present("Almanac of the night sky",$"Day of year {Date.DayOfYear} · next alignment day {alignment} · observations {V("charts")} · booked day {V("festival")} · gatherings {V("held")}\nThe equinoxes and solstices fall on days 1, 7, 13 and 19 of each 24-day year. Hold the observance on the exact day.",
                    "Observe four seasonal alignments",V("held")>=4);
                Act("observe","Organise an observation","Chart the sky. Spend a chart to set a date.",3,V("charts")==0?11:1,V("charts")>=4?"Archive full.":null,()=>Add("charts"));
                Act("appoint","Book the next alignment",$"Spend a chart for day {alignment}.",0,13,
                    V("festival")!=0 || V("charts")==0?"Needs a chart and an open date.":null,()=>{Add("charts",-1);Set("festival",alignment);});
                Act("gather","Hold the observance",$"Renew morale for {4+era} days. Remove one missed gathering.",1,20,!today?"Wait for the appointed day.":null,
                    ()=>{Set("festival",0);Set("seasonal",4+era);Ease("misses");Add("held");});
                Act("revise","Correct the calendar","Remove one missed gathering from the record at a cost of two charts.",1,12,
                    V("charts")<2 || V("misses")==0?"Needs two charts and a missed gathering.":null,()=>{Add("charts",-2);Ease("misses");});
                break;
            }
            case 163:
            {
                int radius=V("reserve");
                int known=radius>0?NearbyWild(n.Capital,radius).Count(g=>CanTrack(n.Id,g) && g.Position.DistanceTo(n.Capital)<=radius):0;
                Present("The seasonal sanctuary",$"Capital radius {radius} · visible wildlife groups {known} · steward {V("stewardship")} · season ends in {DaysToNextSeason} days · tended {V("seasons")}\nHunters and fishers leave the sanctuary undisturbed. Renew stewardship every season to avoid losses in public confidence.",
                    "Tend four seasons without outstanding harm",V("seasons")>=4 && V("harm")==0,V("harm")>0?"The reserve needs restoration.":null);
                Act("reserve","Establish a nature reserve",$"Protect all wildlife within {18+era*3} tiles of the capital. Steward the first season.",5,12,
                    radius>0?"Reserve already active.":null,()=>{Set("reserve",18+era*3);Set("stewardship",1);});
                Act("tend","Renew seasonal stewardship","Maintain the sanctuary until the next season.",2,15,radius==0 || V("stewardship")>0?"Need an untended reserve.":null,()=>Set("stewardship",1));
                Act("restore","Restore the habitat","Repair one neglected season and renew stewardship.",4,18,V("harm")==0?"No outstanding harm.":null,
                    ()=>{Ease("harm");Set("stewardship",1);});
                Act("lift","Release the sanctuary","Reopen hunting and fishing, losing four trust.",0,0,radius==0?"No reserve.":null,
                    ()=>{Set("reserve",0);Set("stewardship",0);FaithTrust(s,-4);});
                break;
            }
            case 164:
            {
                var ancestor=State.CitizenArchive.Values.LastOrDefault(x=>x.Nation==n.Id && !x.Emigrated && x.Id!=V("record"));
                var founder=Pool().Where(x=>x.Id!=V("record")).MaxBy(c=>c.Age);
                int record=ancestor?.Id??founder?.Id??0;
                string history=ancestor!=null?$"{ancestor.Name} · {ancestor.Occupation} · day {ancestor.LastDay}":$"the founding household of {founder?.PersonalName}";
                var past=State.CitizenArchive.GetValueOrDefault(V("record"));
                string family=past?.Family??State.Citizens.GetValueOrDefault(V("record"))?.Family??"";
                var keeper=Pool().Where(c=>c.Id!=V("record") && c.Id!=V("caretaker")).OrderByDescending(c=>c.Family==family).FirstOrDefault();
                Present("The family memorial",$"Record {past?.Name??Name(V("record"))} · family {family} · attendant {Name(V("caretaker"))} · last visit {V("visit")} · observances {V("observances")}\nAn attendant visits every six days. Family members take priority. An unattended memorial falls into neglect.",
                    "Keep a memorial for three observances",V("observances")>=3 && V("neglect")==0,V("neglect")>0?"The memorial has been neglected.":null);
                Act("memorial","Dedicate a memorial",$"Commemorate {history}. Begin a new cycle of visits.",6,V("record")==0?12:0,record==0?"No known family.":null,
                    ()=>{Set("record",record);Set("visit",Day);Set("caretaker",0);Set("observances",0);Set("neglect",0);});
                Act("keeper","Entrust the memorial",$"Appoint {keeper?.PersonalName} as attendant.",1,V("caretaker")==0?12:0,
                    keeper==null || V("record")==0?"Requires a memorial and another resident.":null,()=>Set("caretaker",keeper!.Id));
                Act("visit","Hold a family visit","Clear neglect and renew the visit date. Gain two trust after six days.",2,V("neglect")>0?15:0,
                    V("record")==0 || Day<V("visit")+6?"Wait six days after the last visit.":null,()=>{
                        Set("visit",Day);Set("neglect",0);Add("observances");FaithTrust(s,2);});
                break;
            }
            case 165:
            {
                var voices=Volunteers().GroupBy(c=>c.Belief).Select(g=>g.MaxBy(c=>c.Happiness)!).ToArray();
                Present("The common charter",$"Communities {string.Join(", ",voices.Select(c=>c.Belief))} · speakers {Name(V("a"))} and {Name(V("b"))} · fund {V("fund")} · days shared {V("sharedDays")}\nTwo willing co-chairs from different communities must remain in office. Choose either a clinic or a library and maintain its joint fund.",
                    "Fund twelve days of shared service",V("sharedDays")>=12,V("disputes")>0?"Reopen dialogue or restore joint service.":null);
                Act("forum","Open a dialogue","Invite two different communities when present. Lower unresolved disputes by one.",4,
                    voices.Length>=2 && (SynodVolunteer(n,V("a"))==null || SynodVolunteer(n,V("b"))==null) || V("disputes")>0?12:0,V("institution")!=0?"An institution is already open.":null,()=>{
                        Set("a",voices.FirstOrDefault()?.Id??0);Set("b",voices.Skip(1).FirstOrDefault()?.Id??0);Ease("disputes");Add("forums");});
                var one=SynodVolunteer(n,V("a"));var two=SynodVolunteer(n,V("b"));
                string? block=one==null || two==null || one.Belief==two.Belief || V("institution")!=0?"Requires two distinct willing communities and no active charter.":null;
                void Open(int type){Set("institution",type);Set("fund",6+era);}
                Act("clinic","Charter a clinic","Improve recovery while the joint fund lasts.",5,s.Census.Hungry>0?13:9,block,()=>Open(1));
                Act("library","Charter a library","Improve research while the joint fund lasts.",5,10,block,()=>Open(2));
                Act("subsidy","Renew joint funding","Add six days of service.",4,16,V("institution")==0 || V("fund")>3?"Requires an active charter with three days or less.":null,
                    ()=>Add("fund",6));
                break;
            }
        }
        FaithServiceBoard(n,b,Pool,era);
    }
}

internal static class SeatFaithRules
{
    internal static void Validate(SeatState s)
    {
        SeatSynodService.Validate(s);
        if(s.Number==155 && s.Read("sealedCouncil")>s.Read("accords"))
            throw new InvalidDataException("A council seal requires a ratified accord.");
        foreach(var (key,value) in s.Accounts)
        {
            int max=key switch
            {
                "dedicated" or "accord" or "interrupted" or "silent" or "breach" or "atRisk" or "kitchen" or "shortage" or "stranded" or "legacy" or "crisis" or "panic" or "stewardship"=>1,
                "tradition" or "oath" or "institution"=>2,
                "claim"=>3,"charts"=>4,"kits" or "fatigue"=>8,"consent" or "invited"=>15,
                "reserve"=>30,"following"=>100, _=>int.MaxValue
            };
            if(value<0 || value>max)throw new InvalidDataException($"Invalid {key} for government {s.Number}.");
        }
    }
}

public sealed partial class NationPolicy
{
    private static void FaithEffects(SeatState s,Action<E,float> change)
    {
        int V(string key)=>s.Read(key);
        switch(s.Number)
        {
            case 151:change(E.CivicBuilding,V("dedicated")>0?.15f:-.01f*V("neglect"));break;
            case 152:if(V("tradition")>0)change(V("tradition")==1?E.Research:E.Recovery,.12f);
                if(V("end")!=0)change(E.Trade,-.08f);break;
            case 153:change(E.Happiness,V("division")>0?-3:V("accord")>0?3:0);break;
            case 154:change(E.Influence,.03f*Math.Clamp(V("verified")-V("doubt"),-5,5));break;
            case 155:change(E.Happiness,Math.Clamp(V("diverse")-V("walkouts"),-5,5));break;
            case 156:if(V("breach")>0)change(E.Influence,-.12f);
                if(V("oath")!=0)change(V("oath")==1?E.Growth:E.Food,.08f);break;
            case 157:change(E.Influence,V("atRisk")>0?-.15f:V("vault")!=0?.07f:0);break;
            case 158:change(E.Recovery,V("shortage")>0?-.05f:V("shift")>0?.08f:0);break;
            case 159:change(E.Influence,V("stranded")>0?-.1f:.02f*Math.Min(6,V("visits")));break;
            case 160:change(E.Influence,V("crisis")>0?-.18f:V("following")*.0018f);break;
            case 161:change(E.Recovery,V("panic")>0?-.15f:V("response")>0?.15f:0);break;
            case 162:change(E.Happiness,V("seasonal")>0?5:-Math.Min(5,V("misses")));break;
            case 163:change(E.Happiness,V("harm")>0?-4:V("stewardship")>0?4:0);break;
            case 164:change(E.Happiness,V("neglect")>0?-3:Math.Min(5,V("observances")));break;
            case 165:if(V("institution")>0)change(V("institution")==1?E.Recovery:E.Research,.12f);
                change(E.Happiness,-Math.Min(5,V("disputes")));break;
        }
    }
}
