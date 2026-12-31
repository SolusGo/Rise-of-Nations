using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void AbsurdBoard(Nation n,SeatBoard b)
    {
        AbsurdInstitution(n,b);
        new CivicObligation(this,n,b).Absurd();
    }
    private void AbsurdDay(Nation n)
    {
        AbsurdInstitution(n,null);
        if(n.Seat.Read("pledgeDays")>0)new CivicObligation(this,n,null).Absurd();
    }
    private void AbsurdInstitution(Nation n,SeatBoard? b)
    {
        var s=n.Seat;
        int grade=HasAges?ScienceGrade(n):2;
        int V(string k)=>s.Read(k);
        void Set(string k,int value)=>s.Set(k,value);
        void Add(string k,int value=1)=>s.Add(k,value);
        void Cool(string k){if(V(k)>0)Add(k,-1);}
        void Trust(int gain)=>s.Trust=Math.Clamp(s.Trust+gain,0,100);
        static void Cheer(Citizen c,int gain)=>c.Happiness=Math.Clamp(c.Happiness+gain,0,100);
        static string Name(Citizen? c)=>c?.PersonalName??"vacant";
        Citizen? Person(string k)=>Competitor(n,V(k));
        List<Citizen>? pool=null;
        List<Citizen> People()=>pool??=Trials(n);
        bool Have(R good,int qty)=>CanPayNearby(n.Id,new(){[good]=qty},n.Capital);
        void Spend(R good,int qty)=>SpendNear(n.Id,good,qty,n.Capital);
        IEnumerable<Building> Sites()=>ReviewSites(n.Id).Where(x=>x.Nation==n.Id&&InstitutionSite(n,x.Id)!=null);
        void Head(string title,string body,string badge,bool done,string? warning=null)
        {
            string age=grade switch{0=>"Village custom",1=>"Town charter",2=>"Public register",3=>"National service",_=>"Connected districts"};
            b!.Describe(title,$"{age} · {CurrentSeason} · {n.Leader?.Name}\n{body}");
            b.Badge(badge,done);if(warning!=null)b.Warn(warning);
        }
        void Act(string id,string label,string text,int cost,int priority,string? problem,Action run)=>
            b!.Offer(id,label,text,cost,problem,priority,()=>{run();return text;});
        switch(s.Number)
        {
            case 751:
            {
                if(b==null){Cool("valid");break;}
                int mask=V("forms");
                Head("Permission to issue permissions",$"Forms {(mask&1)}A · {(mask>>1&1)}B · {(mask>>2&1)}C. Permits granted {V("permits")} · active service {V("valid")} days.\nA permits B and C. B authorises repairs, C authorises teaching. Filing both earns an extra two days.",
                    "Issue both classes of permit",V("issued")==3);
                Act("form","Fill in form A","Request the right to request a permit.",2,7,mask!=0||V("valid")>0?"A form or permit is active.":null,()=>Set("forms",1));
                foreach(int k in new[]{1,2})
                {
                    int bit=k==1?2:4;
                    Act("file"+k,k==1?"File B for repairs":"File C for teaching","Attach this authorisation to form A.",1,7,
                        mask==0||(mask&bit)!=0?"Need form A without this attachment.":null,()=>Set("forms",mask|bit));
                    Act("issue"+k,k==1?"Permit repairs":"Permit teaching","Consume the file and enable this service for four days, or six with both attachments.",0,mask==7?12:5,
                        (mask&bit)==0?"File the corresponding attachment first.":null,()=>{
                            Set("forms",0);Set("service",k);Set("issued",V("issued")|k);Set("valid",mask==7?6:4);Add("permits");
                        });
                }
                break;
            }
            case 752:
            {
                var person=Person("claim");
                if(b==null)
                {
                    if(V("claim")==0)break;
                    if(person==null){Set("claim",0);Add("closed");}
                    else if(Day-V("filed")==5){Cheer(person,-5);Trust(-3);Add("overdue");}
                    break;
                }
                var candidate=People().Where(c=>c.Happiness<65||c.Fatigue>=25).OrderBy(c=>c.Happiness-c.Fatigue).ThenBy(c=>c.Id).FirstOrDefault();
                Head("Public complaint docket",$"Applicant {Name(candidate)} · registered {Name(person)} · {(person==null?0:Day-V("filed"))} days · resolved {V("settled")} · overdue {V("overdue")} · unavailable {V("closed")}.\nAn unanswered complaint costs five happiness and three trust on day five.",
                    "Resolve five complaints",V("settled")>=5,person!=null&&Day-V("filed")>=4?"Decide the registered case. A public explanation is always available.":null);
                Act("desk","Open a complaints desk","Accept cases from residents below 65 happiness or at 25 fatigue.",3,7,V("open")!=0?"Desk open.":null,()=>Set("open",1));
                Act("file","Register "+Name(candidate),"Open a public case for the most dissatisfied eligible applicant.",0,8,
                    V("open")==0||candidate==null||person!=null?"Need a desk, an eligible applicant and no outstanding case.":null,()=>{Set("claim",candidate!.Id);Set("filed",Day);});
                Act("remedy","Fund a remedy","Reduce fatigue by 25, restore eight happiness and gain two trust.",3,12,person==null?"No current case.":null,()=>{
                    person!.Fatigue=Math.Max(0,person.Fatigue-25);Cheer(person,8);Trust(2);Set("remedied",person.Id);Set("late",Day-V("filed")>=5?1:0);Set("claim",0);Add("settled");
                });
                Act("explain","Issue a public explanation","Close without a remedy. Lose two trust and record a refusal.",0,1,person==null?"No current case.":null,()=>{Set("claim",0);Trust(-2);Add("refused");});
                break;
            }
            case 753:
            {
                int active=V("active");
                if(b==null)
                {
                    for(int i=0;i<3;i++)if((active&(1<<i))!=0&&InstitutionSite(n,V("site"+i))==null)active&=~(1<<i);
                    Set("active",active);Cool("quiet");
                    if(active>0&&V("quiet")>0)Add("served");
                    break;
                }
                var next=Sites().FirstOrDefault(x=>(x.Kind is B.House or B.TownHall or B.CivicOffice or B.School)&&
                    !Enumerable.Range(0,3).Any(i=>(active&(1<<i))!=0&&V("site"+i)==x.Id));
                int count=System.Numerics.BitOperations.PopCount((uint)active);
                Head("Quiet public service",$"Local counters {count}/3 · service days {V("quiet")} · days served {V("served")} · letters sent {V("letters")}.\nHouseholds may use a home, school or civic desk without gathering in one place.",
                    "Operate three counters together",active==7&&V("quiet")>0);
                Act("mail","Publish a postal charter","Authorise three local collection points.",3,7,V("open")>0?"Charter published.":null,()=>Set("open",1));
                Act("link","Connect "+(next?.Kind.ToString()??"a local counter"),"Use a separate working building for each desk.",2,8,V("open")==0||active==7||next==null?"Need an unassigned eligible building and a free slot.":null,()=>{
                    int index=Enumerable.Range(0,3).First(i=>(active&(1<<i))==0);Set("site"+index,next!.Id);Set("active",active|(1<<index));
                });
                Act("post","Send a written consultation",$"Deliver a separate letter at each counter and enable {5+grade} days of service.",1,10,count==0||V("quiet")>0?"Need an idle connected counter.":null,()=>{Set("quiet",5+grade);Add("letters",count);});
                break;
            }
            case 754:
            {
                if(b==null){Cool("rest");break;}
                int size=V("members");
                var candidate=People().Where(ScienceWilling).FirstOrDefault(c=>!Enumerable.Range(0,size).Any(i=>V("guest"+i)==c.Id));
                string name(int i)=>Name(ScienceFellow(n,V("guest"+i)));
                Head("Meet somebody new",$"Volunteers {string.Join(", ",Enumerable.Range(0,size).Select(name))} · distinct introductions {V("links")}/6 · rest {V("rest")} days.\nEach unintroduced pair may attend once. Meetings cost both four fatigue and restore three happiness.",
                    "Complete a circle of four",V("links")==6);
                Act("club","Found a social club","Create space for four willing residents.",3,9,V("open")>0?"Club founded.":null,()=>Set("open",1));
                Act("invite","Invite "+Name(candidate),"Add a willing local resident to the next event.",1,7,V("open")==0||candidate==null||size>=4?"Need the club, a free place and a willing guest.":null,()=>{Set("guest"+size,candidate!.Id);Add("members");});
                for(int i=0;i<size;i++)for(int j=0;j<i;j++)
                {
                    int bit=1<<(i*(i-1)/2+j);
                    var a=ScienceFellow(n,V("guest"+i));var guest=ScienceFellow(n,V("guest"+j));
                    Act("pair"+i+j,"Introduce "+Name(a)+" and "+Name(guest),"Record a new friendship. Allow two days between events.",1,11,
                        a==null||guest==null||a.Fatigue>75||guest.Fatigue>75||V("rest")>0||(V("mask")&bit)!=0?"Need two rested volunteers who have not met here.":null,()=>{
                            Set("newA",a!.Id);Set("newB",guest!.Id);Cheer(a,3);Cheer(guest,3);a!.Fatigue+=4;guest!.Fatigue+=4;Set("mask",V("mask")|bit);Add("links");Set("rest",2);
                        });
                }
                Act("renew","Open a new circle","Retire this guest list and its current benefits. Keep the number of introductions on record.",0,size==4&&(V("links")==6||Enumerable.Range(0,size).Any(i=>Person("guest"+i)==null))?9:0,
                    size==0?"No guests registered.":null,()=>{Add("retired",V("links"));Set("links",0);Set("mask",0);Set("members",0);});
                break;
            }
            case 755:
            {
                var town=MissionStop(n,V("town"));
                int Built(Settlement t,B kind)=>Sites().Count(x=>x.Settlement==t.Id&&x.Kind==kind);
                if(b==null)
                {
                    if(V("days")==0)break;
                    Cool("days");
                    if(town!=null&&Built(town,B.House)>V("homes")&&Built(town,B.Road)>V("roads"))
                    {MandateLoyalty(town,4);Add("wins");Set("last",town.Id);Set("days",0);}
                    else if(town==null||V("days")==0){Set("days",0);Add("missed");}
                    break;
                }
                var target=VotingTowns(n).OrderBy(t=>t.Id==V("last")).ThenBy(t=>t.Id).FirstOrDefault();
                Head("The infrastructure queue",$"Next {target?.Name??"vacant"} · current {town?.Name??"none"} · {V("days")} days · wins {V("wins")} · missed {V("missed")}.\nComplete one more home and one more road than the registered baseline in the same district. Baseline {V("homes")} homes and {V("roads")} roads.",
                    "Complete three district challenges",V("wins")>=3);
                Act("queue","Open the district queue","Invite the next town, giving priority to settlements other than the last winner.",3,8,V("open")>0?"Queue open.":null,()=>Set("open",1));
                Act("enter","Enter "+(target?.Name??"a town"),"A winning town receives four loyalty.",0,9,V("open")==0||target==null||V("days")>0?"Need an open queue, a district and a free slot.":null,()=>{
                    Set("town",target!.Id);Set("homes",Built(target,B.House));Set("roads",Built(target,B.Road));Set("days",10+grade);Set("extended",0);
                });
                Act("extend","Buy four extra days","Extend this district's deadline once.",3,V("days")<=2?11:0,V("days")==0||V("extended")>0?"Need an active unextended challenge.":null,()=>{Add("days",4);Set("extended",1);});
                break;
            }
            case 756:
            {
                if(b==null)
                {
                    for(int i=1;i<=3;i++)if(V("seat"+i)>0&&MissionStop(n,V("seat"+i))==null)Set("seat"+i,0);
                    if(V("seat1")>0&&V("seat2")>0&&V("seat3")!=0)Add("rounds");
                    break;
                }
                var next=VotingTowns(n).Where(t=>t.Id!=V("seat1")&&t.Id!=V("seat2")&&t.Id!=V("seat3")).OrderBy(t=>t.Id).FirstOrDefault();
                string Host(int i)=>MissionStop(n,V("seat"+i))?.Name??"vacant";
                Head("A different town for every office",$"Archives · {Host(1)}. Works · {Host(2)}. Trade · {Host(3)}. Shared service days {V("rounds")}.\nEach office needs a separate district. The existing capital remains the logistical origin.",
                    "Ten days across three districts",V("rounds")>=10);
                Act("compact","Adopt the distributed compact","Let three distinct districts host the national offices.",3,8,V("open")>0?"Compact active.":null,()=>Set("open",1));
                foreach(int i in new[]{1,2,3})
                {
                    string office=i==1?"archives":i==2?"works":"trade";
                    Act("appoint"+i,"Assign "+office+" to "+(next?.Name??"a district"),"Improve local loyalty by two and activate the national office.",2,8,
                        V("open")==0||V("seat"+i)>0||next==null?"Open the compact and establish another unassigned district.":null,()=>{
                            Set("seat"+i,next!.Id);MandateLoyalty(next,2);Add("appointments");
                        });
                    Act("release"+i,"Relocate "+office,"Vacate the office. Lose one trust.",0,0,V("seat"+i)==0?"Office vacant.":null,()=>{Set("seat"+i,0);Trust(-1);});
                }
                break;
            }
            case 757:
            {
                if(b==null)
                {
                    if(V("span")==0)break;
                    Cool("left");
                    if(V("left")==0)
                    {
                        Set("current",1+V("current")%3);Set("left",V("span"));Add("rotations");
                        if(V("ready")==0){Trust(-2);Add("misses");}else Trust(1);
                        Set("ready",0);
                    }
                    break;
                }
                string Office(int i)=>i switch{1=>"Public works",2=>"The growers",3=>"The schools",_=>"Unscheduled"};
                Head("The public calendar",$"{Office(V("current"))} · {V("left")} days left · next {Office(V("current")%3+1)} · handovers {V("rotations")} · missed {V("misses")}.\nWorks improve construction, growers improve harvest, schools improve training. An unprepared handover costs two trust.",
                    "Prepare six handovers",V("rotations")-V("misses")>=6,V("left")==1&&V("ready")==0?"Tomorrow's handover is unprepared.":null);
                Act("rotation","Publish a four-day schedule","Start with public works, then growers, then schools.",3,8,V("span")>0?"Schedule published.":null,()=>{Set("span",4);Set("current",1);Set("left",4);});
                Act("handover","Prepare the next office","Gain one trust on the next scheduled transfer.",1,10,V("span")==0||V("ready")>0?"Need an unprepared schedule.":null,()=>Set("ready",1));
                Act("tempo","Change future terms","Alternate between four and seven days. The current deadline stays unchanged.",1,0,V("span")==0?"Publish a schedule.":null,()=>Set("span",11-V("span")));
                break;
            }
            case 758:
            {
                // An inspection follows existing road links, with a hard cap on the work per day.
                int Connected()
                {
                    if(InstitutionSite(n,V("start")) is not {Kind:B.Road} first)return 0;
                    var seen=new HashSet<int>{first.Id};var pending=new Queue<Building>();pending.Enqueue(first);
                    while(pending.TryDequeue(out var step))
                        foreach(var road in RoadNeighbors(step))
                            if(road.Complete&&InstitutionSite(n,road.Id)!=null&&seen.Add(road.Id))
                            {
                                if(seen.Count==24)return 24;
                                pending.Enqueue(road);
                            }
                    return seen.Count;
                }
                if(b==null)
                {
                    if(V("start")==0)break;
                    int links=Connected();Set("chain",links);
                    if(links>=V("target") && V("certified")<8){Add("streak");if(V("streak")==3){Add("certified");Set("target",Math.Min(24,V("target")+3));Set("streak",0);}}
                    else Set("streak",0);
                    if(links==0)Set("start",0);
                    break;
                }
                var roads=Sites().Where(x=>x.Kind==B.Road);
                var next=roads.FirstOrDefault(x=>x.Id>V("start"))??roads.FirstOrDefault();
                Head("The continuous road",$"Start #{V("start")} · connected at last inspection {V("chain")}/24 · target {V("target")} · streak {V("streak")}/3 · certificates {V("certified")}.\nOnly finished, adjoining domestic roads count. Each certificate raises the target by three, up to 24.",
                    "Certify five networks",V("certified")>=5);
                Act("route","Charter a road inspector","Start with a target of three connected roads.",3,8,V("target")>0?"Inspector active.":null,()=>Set("target",3));
                Act("mark","Mark road #"+(next?.Id??0),"Start or move the inspection. Reset the three-day streak.",0,V("start")==0?10:0,
                    V("target")==0||next==null||next.Id==V("start")?"Need an inspector and another completed road.":null,()=>{Set("start",next!.Id);Set("chain",0);Set("streak",0);});
                Act("repair","Repair the marked road","Use one stone to restore up to 30 health.",0,7,
                    InstitutionSite(n,V("start")) is not {} road||road.Health>=MaxStructureHealth(road)||!Have(R.Stone,1)?"Need a damaged marked road and one stone.":null,()=>{
                        var segment=InstitutionSite(n,V("start"))!;Spend(R.Stone,1);segment.Health=Math.Min(MaxStructureHealth(segment),segment.Health+30);
                    });
                break;
            }
            case 759:
            {
                if(b==null)
                {
                    if(V("open")==0)break;
                    int units=(int)Math.Min(30,MathF.Floor(n.Production[(int)R.Food]+n.Production[(int)R.Wood]+n.Production[(int)R.Stone]));
                    int work=People().Count(c=>c.Workplace>0&&c.Activity==Activity.Working);
                    int today=V("mode")==1?Math.Min(40,work*4):units;
                    Set("today",today);Set("total",Math.Min(10000,V("total")+today));
                    break;
                }
                Head("Small things ledger",$"Yesterday {V("today")} · lifetime {V("total")}/10000 · celebrations {V("celebrations")}.\n{(V("mode")==1?"Four per working resident in the daily civic sample, at most forty.":"One per food, wood or stone produced, at most thirty per day.")} Milestones never spend the total.",
                    "Ten thousand small things",V("total")==10000);
                Act("ledger","Register the little things","Count ordinary production at the next daily close.",2,8,V("open")==1?"Already counting.":null,()=>Set("open",1));
                Act("mode","Switch counting rules","Count workshop shifts instead of production or switch back. No retroactive credit.",0,0,V("open")==0?"Open the ledger first.":null,()=>Set("mode",1-V("mode")));
                Act("celebrate","Celebrate another hundred","Gain one trust for the next uncelebrated hundred.",1,8,V("total")<100*(V("celebrations")+1)?"Earn another hundred.":null,()=>{Add("celebrations");Trust(1);});
                break;
            }
            case 760:
            {
                if(b==null)
                {
                    for(int i=0;i<4;i++)if(V("person"+i)>0&&Person("person"+i)==null){Set("person"+i,0);Set("arrival"+i,0);Add("departed");}
                    break;
                }
                var slots=Enumerable.Range(0,4).Where(i=>V("person"+i)>0).OrderBy(i=>V("arrival"+i)).ThenBy(i=>i).ToArray();
                int oldest=slots.FirstOrDefault(-1),age=oldest<0?0:Math.Max(0,Day-V("arrival"+oldest));
                var next=People().FirstOrDefault(c=>!slots.Any(i=>c.Id==V("person"+i))&&c.Id!=V("last"));
                string line=string.Join(", ",slots.Select(i=>$"{Name(Person("person"+i))} ({Day-V("arrival"+i)}d)"));
                Head("Take a number",$"Waiting {slots.Length}/4 · {line}\nServed {V("served")} · total wait {V("wait")} days · left {V("departed")}. The oldest valid request must be served first.",
                    "Serve ten requests",V("served")>=10,age>=6?"The first household has waited six days. Open a counter.":null);
                Act("tickets","Install a ticket dispenser","Number requests in order of arrival.",2,7,V("open")>0?"Already installed.":null,()=>Set("open",1));
                Act("join","Register "+Name(next),"Record the actual arrival day in one of four seats.",0,6,V("open")==0||slots.Length==4||next==null?"Need an open desk, a spare seat and an eligible applicant.":null,()=>{
                    int i=Enumerable.Range(0,4).First(k=>V("person"+k)==0);Set("person"+i,next!.Id);Set("arrival"+i,Day);
                });
                foreach(int slot in slots.Concat(Enumerable.Range(0,4).Where(i=>V("person"+i)==0)))
                {
                    var person=Person("person"+slot);
                    Act("serve"+slot,person==null?$"Serve seat {slot+1}":"Serve "+Name(person),"Gain up to six happiness according to time waited. A wait of six days costs one trust.",1,age>=2?12:4,
                        person==null?"Register a request in this seat first.":slot!=oldest||age<1?"Serve the oldest valid request after at least one day.":null,()=>{
                            Cheer(person!,Math.Min(6,age+1));if(age>=6)Trust(-1);Set("lastWait",age);Add("wait",age);Add("served");Set("last",person!.Id);Set("person"+slot,0);Set("arrival"+slot,0);
                        });
                }
                break;
            }
            case 761:
            {
                var subject=Person("subject");
                int kind=V("need");
                if(b==null)
                {
                    if(kind==0)break;
                    Cool("left");
                    if(subject==null||V("left")==0){Add("abandoned");Set("need",0);Set("left",0);Set("subject",0);}
                    break;
                }
                var applicant=People().Where(c=>c.Fatigue>=20||c.Happiness<70||c.Hunger>5).OrderByDescending(c=>c.Fatigue+c.Hunger-c.Happiness).ThenBy(c=>c.Id).FirstOrDefault();
                string need=kind==1?"a rest":kind==2?"company":kind==3?"a meal":"no active request";
                var helper=People().FirstOrDefault(c=>c!=subject&&ScienceWilling(c)&&c.Fatigue<55);
                Head("One more small favour",$"Next applicant {Name(applicant)} · current {Name(subject)} · {need} · {V("left")} days left · favours {V("favours")} · abandoned {V("abandoned")}.\nAnswer with personal attention or recruit a helper. A meal costs one local food either way.",
                    "Help with all three needs",V("types")==7);
                Act("board","Open a notice board","List optional tasks from residents with real unmet needs.",3,9,V("open")==1?"Board open.":null,()=>Set("open",1));
                Act("accept","Accept a favour","Select a resident with hunger, fatigue or low happiness, in that order of need.",0,8,
                    V("open")==0||kind!=0||applicant==null?"Need an empty board and an applicant.":null,()=>{
                        Set("subject",applicant!.Id);Set("need",applicant.Hunger>5?3:applicant.Fatigue>=20?1:2);Set("left",5);
                    });
                foreach(int route in new[]{1,2})
                    Act("help"+route,route==1?"Handle it personally":"Ask "+Name(helper),route==1?"Resolve the need and gain one trust.":"Resolve the need. The helper gains eight fatigue and three happiness.",route==1?2:0,route==2?11:9,
                        subject==null||kind==0||route==2&&helper==null||kind==3&&!Have(R.Food,1)?"Need an active favour, supplies for a meal and a rested volunteer for shared work.":null,()=>{
                            if(kind==3){Spend(R.Food,1);subject!.Hunger=Math.Max(0,subject.Hunger-15);}
                            if(kind==1)subject!.Fatigue=Math.Max(0,subject.Fatigue-22);
                            if(kind==2)Cheer(subject!,7);
                            if(route==2){helper!.Fatigue+=8;Cheer(helper,3);}else Trust(1);
                            Set("helped",subject!.Id);Set("assisted",route==2?helper!.Id:0);Add("favours");Set("types",V("types")|(1<<(kind-1)));Set("subject",0);Set("left",0);Set("need",0);
                        });
                Act("pass","Decline the favour","Free the board without credit or penalty.",0,0,kind==0?"No active favour.":null,()=>{Set("subject",0);Set("left",0);Set("need",0);});
                break;
            }
            case 762:
            {
                var first=Person("a");var second=Person("b");
                int Score(Citizen c)=>Math.Clamp((int)(c.Experience*10)+c.ServiceDays+(c.LastTrade==null?0:2),0,999999);
                if(b==null)
                {
                    if(V("days")==0)break;
                    Cool("days");
                    if(first==null||second==null){Set("days",0);Add("withdrawn");}
                    else if(V("days")==0)
                    {
                        int a=Score(first)-V("baseA"),other=Score(second)-V("baseB");
                        if(a==other||Math.Max(a,other)<=0)Add("draws");
                        else
                        {
                            var winner=a>other?first:second;Cheer(winner,6);Set("runner",a>other?second.Id:first.Id);Set("winner",winner.Id);Add("wins");
                            Record(HistoricalEventKind.Honour,n.Id,winner.Id,winner.PersonalName,winner.Position,"Won the national spotlight through personal achievement");
                        }
                    }
                    break;
                }
                var roster=People().OrderBy(c=>c.Id).ToArray();
                Head("Whose story is it?",$"{Name(first)} and {Name(second)} · {V("days")} days · winner {Name(Person("winner"))} · titles {V("wins")} · draws {V("draws")}.\nOnly new trade experience, a first trade and time in service count. A tie awards no title.",
                    "Celebrate five personal titles",V("wins")>=5);
                Act("stage","Open the national stage","Let two residents compete for a place in the chronicle.",3,9,V("open")==1?"Stage open.":null,()=>Set("open",1));
                Act("enter","Enter two residents","Rotate pairs and compare achievement gains over five days.",1,8,
                    V("open")==0||V("days")>0||roster.Length<2?"Need two eligible residents and an idle stage.":null,()=>{
                        int i=V("round")%roster.Length;
                        var x=roster[i];var y=roster[(i+1)%roster.Length];
                        Set("a",x.Id);Set("b",y.Id);Set("baseA",Score(x));Set("baseB",Score(y));Set("days",5);Add("round");
                    });
                Act("coach","Coach both contestants","Reduce both contestants’ fatigue by ten. Practice alone never adds points.",1,0,V("days")==0||first==null||second==null?"No live contest.":null,()=>{
                    first!.Fatigue=Math.Max(0,first.Fatigue-10);second!.Fatigue=Math.Max(0,second.Fatigue-10);
                });
                break;
            }
            case 763:
            {
                int course=V("step");
                if(b==null){Cool("lesson");break;}
                bool complete=course switch
                {
                    1=>Sites().Any(x=>x.Kind==B.House),
                    2=>n.Production[(int)R.Wood]>=3,
                    3=>Sites().Count(x=>x.Kind==B.Road)>=3&&Sites().Any(x=>x.Kind==B.School),
                    _=>false
                };
                string task=course switch
                {
                    1=>"Finish a house in your territory.",2=>"Produce three wood in one day. Existing stock does not count.",
                    3=>"Finish three roads and a school.",4=>"Course complete.",_=>"Enrol to begin."
                };
                Head("The national tutorial",$"Lesson {Math.Min(3,course)} · {task}\nCompleted {V("lessons")}/3 · {(complete?"Ready for review.":V("hint")>0?course==1?"Use construction and assign a builder.":course==2?"Staff a lumber camp and wait for day close.":"Lay short road segments and unlock the school in the technology tree.":"Ask the guide for help.")}",
                    "Graduate the nation",V("lessons")==3);
                Act("guide","Enrol with a guide","Unlock guided development. Complete lessons in order.",2,9,course!=0?"Already enrolled.":null,()=>Set("step",1));
                Act("hint","Ask for guidance","Reveal a practical hint for the current lesson.",0,2,course is 0 or 4||V("hint")>0?"No new guidance available.":null,()=>Set("hint",1));
                Act("review","Submit for review","Check actual buildings and output. Each pass brings six days of faster training.",0,10,!complete?"Complete the current lesson first.":null,
                    ()=>{Add("lessons");Set("lesson",6);Set("hint",0);Add("step");});
                break;
            }
            case 764:
            {
                int level=1+Math.Min(5,V("waves")+Population(n.Id)/40+V("claims"));
                if(b==null)
                {
                    if(V("days")==0)break;
                    Cool("days");
                    if(V("days")==0)
                    {
                        if(V("ready")>=V("pressure")){Add("waves");Trust(2);}
                        else{Add("losses");Trust(-4);Set("strain",1);}
                        Set("ready",0);
                    }
                    break;
                }
                var rival=HasDiplomacy?State.Nations.Where(x=>x.Id!=n.Id&&x.AbsorbedBy==null&&KnowsNation(n.Id,x.Id))
                    .OrderByDescending(x=>Attitude(x.Id,n.Id).Grievance).ThenBy(x=>x.Id).FirstOrDefault():null;
                int grievance=rival==null?0:Math.Clamp((int)Attitude(rival.Id,n.Id).Grievance/25,0,3);
                Head("The rising opposition",$"Dominance {level}/6 · opposition {rival?.Name??"domestic coalition"} · next pressure {level+grievance+2}. Prepared {V("ready")}/{V("pressure")} · days {V("days")} · survived {V("waves")} · setbacks {V("losses")}.\nEach successful defence, territory claim or forty residents raises pressure, as do known grievances.",
                    "Weather five confrontations",V("waves")>=5,V("strain")==1?"Reconcile after a failed defence. Industry suffers in the meantime.":null);
                Act("challenge","Face the opposition","Open a five-day confrontation. Lose four trust on failure.",3,8,
                    V("days")>0||V("strain")>0?"Resolve the previous confrontation.":null,()=>{
                        Set("pressure",level+grievance+2);Set("days",5);Set("ready",0);
                    });
                Act("build","Prepare local defences","Spend two stone for three readiness.",0,10,V("days")==0||V("ready")>=V("pressure")||!Have(R.Stone,2)?"Need an active threat and two stone.":null,()=>{
                    Spend(R.Stone,2);Add("ready",3);
                });
                Act("claim","Assert dominance","Gain four readiness and one permanent claim. A known rival loses trust and gains fear.",2,6,
                    V("days")==0||V("ready")>=V("pressure")||V("claims")>=5?"Requires an unresolved threat and fewer than five claims.":null,()=>{
                        Add("claims");Add("ready",4);if(rival!=null)ChangeRelation(rival.Id,n.Id,-3,3,"A claim of dominance",4);
                    });
                Act("talk","Offer reconciliation","Clear strain and increase trust with the most aggrieved known rival.",2,12,V("strain")==0?"No outstanding setback.":null,()=>{
                    Set("strain",0);if(rival!=null)ChangeRelation(rival.Id,n.Id,3,-1,"Reconciliation after a confrontation",0);
                });
                break;
            }
            case 765:
            {
                int oddity=V("oddity"),level=Math.Min(5,1+V("normal")/2);
                string Mystery(int k)=>k switch
                {
                    1=>"A spare Tuesday appears on every calendar",2=>"All town clocks insist it is lunchtime",
                    3=>"The capital has received its own forwarding address",4=>"An invisible museum reports record attendance",
                    5=>"A committee has elected tomorrow as its chair",_=>"An ordinary day"
                };
                if(b==null)
                {
                    if(V("open")==0)break;
                    Cool("days");
                    if(V("days")==0)
                    {
                        if(oddity>0){Trust(-2);Add("unexplained");}
                        int draw=1+RandomInt(n.Id*67+Day*11+V("normal"),level);
                        if(level>1&&draw==oddity)draw=draw%level+1;
                        Set("oddity",draw);Set("days",5);
                        Minute(n,"A routine incident",Mystery(draw),0);
                    }
                    break;
                }
                int answer=1+(oddity-1)%3;
                Head("Everything is in order",$"{Mystery(oddity)}.\nLevel {level}/5 · {V("days")} days · explanations {V("normal")} · unresolved {V("unexplained")}. Match dates to the calendar office, lunch and meetings to the canteen, and addresses to the post. Unexplained incidents cost two trust.",
                    "Explain ten incidents",V("normal")>=10,oddity==0?null:"An entirely routine explanation is due.");
                Act("routine","Open an ordinary office","Record one unusual event every five days.",2,9,V("open")>0?"Office already open.":null,()=>{Set("open",1);Set("days",1);});
                foreach(int k in new[]{1,2,3})
                    Act("answer"+k,k==1?"Consult the calendar office":k==2?"Ask the canteen":"Read the post",
                        k==1?"Check dates and museum booking lists.":k==2?"Review lunches and committee meetings.":"Check address changes.",
                        1,answer==k?10:0,oddity==0?"Nothing unusual to explain.":null,()=>{
                            if(answer==k){Set("explained",oddity);Add("normal");Trust(1);Set("oddity",0);}
                            else {Trust(-1);Add("wrong");}
                        });
                Act("ignore","Declare a bank holiday","End the incident without credit. Lose one trust.",0,1,oddity==0?"Normal service.":null,()=>{Set("oddity",0);Trust(-1);Add("unexplained");});
                break;
            }
        }
    }
}

public sealed partial class NationPolicy
{
    internal static void AbsurdEffects(SeatState s,Action<E,float> change)
    {
        int V(string k)=>s.Read(k);
        switch(s.Number)
        {
            case 751:if(V("valid")>0)change(V("service")==1?E.Repairs:E.Training,.15f);break;
            case 752:change(E.Influence,.03f*Math.Min(4,V("settled")));break;
            case 753:if(V("quiet")>0)change(E.Recovery,.05f*System.Numerics.BitOperations.PopCount((uint)V("active")));break;
            case 754:change(E.Influence,.025f*V("links"));break;
            case 755:change(E.Construction,.03f*Math.Min(5,V("wins")));break;
            case 756:
                if(V("seat1")>0)change(E.Research,.08f);
                if(V("seat2")>0)change(E.Construction,.08f);
                if(V("seat3")>0)change(E.Trade,.08f);break;
            case 757:if(V("current")>0)change(V("current")==1?E.Construction:V("current")==2?E.Harvest:E.Training,.14f);break;
            case 758:change(E.Hauling,.007f*V("chain"));break;
            case 759:change(E.Industry,.015f*Math.Min(10,V("total")/1000));break;
            case 760:change(E.CivicBuilding,.02f*Math.Min(V("served"),6));break;
            case 761:change(E.Recovery,.04f*System.Numerics.BitOperations.PopCount((uint)V("types")));break;
            case 762:change(E.Training,.03f*Math.Min(V("wins"),5));break;
            case 763:if(V("lesson")>0)change(E.Training,.14f);break;
            case 764:if(V("strain")>0)change(E.Industry,-.12f);change(E.Fortification,.03f*Math.Min(5,V("waves")));break;
            case 765:change(E.Influence,.012f*Math.Min(V("normal"),10));break;
        }
    }
}

internal static class SeatAbsurdRules
{
    internal static void Validate(SeatState s)
    {
        SeatCivicObligation.ValidateExperiment(s);
        int V(string k)=>s.Read(k);
        bool ok=s.Accounts.Values.All(v=>v is >=0 and <=1000000)&&V("open")<=1&&(s.Number switch
        {
            751=>V("forms") is 0 or 1 or 3 or 5 or 7&&V("issued")<=3&&V("valid")<=6&&V("service")<=2&&(V("valid")==0||V("service")>0&&V("forms")==0),
            752=>V("claim")==0||V("filed")>0,
            753=>V("active")<=7&&V("quiet")<=9&&Enumerable.Range(0,3).All(i=>(V("active")&(1<<i))==0||V("site"+i)>0),
            754=>V("members")<=4&&V("rest")<=2&&V("mask")<(1<<(V("members")*(V("members")-1)/2))&&
                V("links")==System.Numerics.BitOperations.PopCount((uint)V("mask"))&&Enumerable.Range(0,V("members")).All(i=>V("guest"+i)>0),
            755=>V("extended")<=1&&V("days")<=18&&(V("days")==0||V("town")>0),
            756=>new[]{V("seat1"),V("seat2"),V("seat3")}.Where(x=>x!=0).GroupBy(x=>x).All(g=>g.Count()==1),
            757=>V("span") is 0 or 4 or 7&&V("current")<=3&&V("ready")<=1&&V("left")<=7&&V("misses")<=V("rotations"),
            758=>V("target")<=24&&V("target")%3==0&&V("chain")<=24&&V("streak")<=2,
            759=>V("mode")<=1&&V("today")<=40&&V("total")<=10000&&V("celebrations")<=V("total")/100,
            760=>Enumerable.Range(0,4).All(i=>(V("person"+i)==0)==(V("arrival"+i)==0)),
            761=>V("need")<=3&&V("types")<=7&&V("left")<=5&&(V("need")==0?V("left")==0&&V("subject")==0:V("left")>0&&V("subject")>0),
            762=>V("days")<=5&&(V("days")==0||V("a")>0&&V("b")>0&&V("a")!=V("b")),
            763=>V("step")<=4&&V("hint")<=1&&V("lesson")<=6&&V("lessons")==Math.Max(0,V("step")-1),
            764=>V("claims")<=5&&V("days")<=5&&V("ready")<=14&&V("pressure")<=11&&V("strain")<=1,
            765=>V("oddity")<=5&&V("days")<=5&&(V("oddity")==0||V("open")==1&&V("days")>0),
            _=>false
        });
        if(!ok)throw new InvalidDataException($"Invalid experimental institution #{s.Number}.");
    }
}
