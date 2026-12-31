using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
using H=Sovereign.Core.HistoricalEventKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void MediaBoard(Nation n,SeatBoard b)=>Media(n,b);
    private void MediaDay(Nation n)=>Media(n,null);
    private void Media(Nation n,SeatBoard? b)
    {
        var s=n.Seat;
        int grade=ScienceGrade(n);
        int V(string key)=>s.Read(key);
        void Set(string key,int value)=>s.Set(key,value);
        void Add(string key,int value=1)=>s.Add(key,value);
        void Cool(string key){if(V(key)>0)Add(key,-1);}
        IEnumerable<Settlement> Towns()=>State.Settlements.Values.Where(x=>MissionStop(n,x.Id)!=null);
        Settlement? Town()=>MissionStop(n,V("town"));
        Citizen? Person(string key)=>ScienceFellow(n,V(key));
        List<Citizen>? pool=null;
        List<Citizen> People()=>pool??=Trials(n).Where(ScienceWilling).ToList();
        string Name(Citizen? c)=>c?.PersonalName??"Vacant";
        var history=State.History;
        // Keep stable history references. Avoid a scan through the campaign log each day.
        HistoricalEvent? Event(int id)=>id>0&&id<=history.Count&&history[id-1].Nation==n.Id?history[id-1]:null;
        int Find(int after=0,Func<HistoricalEvent,bool>? filter=null)
        {
            for(int i=history.Count;i>Math.Max(after,history.Count-256);i--)
                if(Event(i) is {} entry && (filter==null||filter(entry)))return i;
            return 0;
        }
        string Title(int id)=>Event(id) is {} item?$"Day {item.Day} · {item.Name} · {item.Cause}":"Awaiting a national event";
        void Head(string title,string text,string badge,bool done,string? warning=null)
        {
            string era=grade switch{0=>"Oral networks",1=>"Public readings",2=>"Print and wire",3=>"Broadcast",_=>"Digital editions"};
            b!.Describe(title,$"{era} · {n.Leader?.Name}\n{text}");
            b.Badge(badge,done);if(warning!=null)b.Warn(warning);
        }
        void Act(string id,string name,string description,int cost,int priority,string? reason,Action callback)=>
            b!.Offer(id,name,description,cost,reason,priority,()=>{callback();return description;});
        switch(s.Number)
        {
            case 426:
            {
                if(b==null){Cool("debate");break;}
                int lead=Find(V("last")),story=V("story");
                Head("The front page",$"{Title(story>0?story:lead)}\nVerified {V("checked")} · issues {V("issues")} · debate {V("debate")} days · corrections {V("errors")}.",
                    "Four issues on the record",V("verified")>=4,V("errors")>0?"Issue corrections for unchecked stories.":null);
                Act("press","Open a newsroom","Hire a desk to cover national events.",4,8,V("press")>0?"Press operating.":null,()=>Set("press",1));
                Act("lead","Assign the latest story",Title(lead),1,7,V("press")==0||story>0||lead==0?"Need a free desk and new event.":null,()=>Set("story",lead));
                Act("check","Check the account","Verify the event against national records.",2,9,story==0||V("checked")>0?"Need an unchecked story.":null,()=>Set("checked",1));
                Act("issue","Print the front page","Verified reports build trust. Unchecked reports require corrections.",1,8,Event(story)==null?"Assign a story first.":null,()=>{
                    bool check=V("checked")==1;Add(check?"verified":"errors");Add("issues");Set("debate",4+grade);
                    Minute(n,"Front page",Title(story),check?3:-2);Set("last",story);Set("story",0);Set("checked",0);
                });
                Act("correct","Run a correction","Resolve one disputed report.",1,10,V("errors")==0?"No corrections required.":null,()=>Cool("errors"));break;
            }
            case 427:
            {
                var creator=Person("creator");
                if(b==null)
                {
                    Cool("contract");Cool("slot");
                    if(V("contract")==0)Set("creator",0);
                    if(V("slot")==0)Cool("audience");
                    break;
                }
                var next=People().OrderByDescending(c=>c.Happiness).FirstOrDefault();
                Head("The live schedule",$"{Name(creator)} · contract {V("contract")} days · booked slots {V("booked")} · viewers {V("audience")} · shows {V("streams")}.",
                    "A loyal following",V("audience")>=20,V("booked")>0&&V("streams")>0&&creator==null?"Renew the creator contract before the next show.":null);
                Act("schedule","Book a schedule","Reserve four regular slots.",4,8,V("booked")>0?"Use outstanding slots first.":null,()=>Set("booked",4));
                Act("sign","Sign "+Name(next),"Transfer three gold to a creator for eight days.",3,9,creator!=null||next==null||V("booked")==0?"Book a slot and find a willing creator.":null,()=>{
                    Set("creator",next!.Id);Set("repeat",0);Set("contract",8);next.Wealth+=3;
                });
                foreach(int i in new[]{1,2})
                    Act("show"+i,i==1?"Run a short feature":"Run a double bill",i==1?"Use one slot and draw four viewers.":"Use two slots and draw eleven viewers.",i,6+i,V("slot")>0||creator==null||creator.Fatigue>=70||V("booked")<i?"Need a contracted creator below 70 fatigue and open slots.":null,()=>{
                        Add("booked",-i);Set("slot",i);creator!.Fatigue=Math.Min(100,creator.Fatigue+4*i);Add("streams");Add("audience",(i==1?4:11)+grade);
                    });break;
            }
            case 428:
            {
                if(b==null)
                {
                    if(V("hours")==0&&Day%4==0){Set("hours",4);Set("news",0);Set("arts",0);}
                    break;
                }
                Head("Public service schedule",$"Hours {V("hours")} · information {V("news")} · entertainment {V("arts")} · balanced cycles {V("balanced")}. Schedules refill every fourth day.",
                    "A public service balance",V("balanced")>=3,V("bias")>0?"Listeners demand both information and entertainment.":null);
                Act("charter","Adopt a broadcast charter","Commission four hours of public programming.",4,7,V("charter")>0?"Charter active.":null,()=>{Set("charter",1);Set("hours",4);});
                foreach(string key in new[]{"news","arts"})
                    Act(key,key=="news"?"Read the bulletin":"Stage a variety show","Allocate two hours and review the schedule at the end of the cycle.",1,8-V(key),V("charter")==0||V("hours")<2?"Wait for a fresh schedule.":null,()=>{
                        Add(key,2);Add("hours",-2);Add("broadcasts");
                        if(V("hours")==0)
                        {
                            if(V("news")==2){Add("balanced");Cool("bias");}else Add("bias");
                        }
                    });break;
            }
            case 429:
            {
                var tower=InstitutionSite(n,V("tower"));
                float range=24+grade*12+V("boost")*16;
                if(b==null)
                {
                    if(tower==null){Set("line",0);Set("regions",0);Set("tower",0);Set("boost",0);break;}
                    int link=V("line")>0?V("relayTown"):0;
                    Set("regions",Towns().Count(t=>t.Id==link||t.Center.DistanceTo(tower.Position)<=range));Cool("line");break;
                }
                var host=ReviewSites(n.Id).Where(x=>x.Nation==n.Id&&x.Kind is B.Watchtower or B.TownHall&&InstitutionSite(n,x.Id)!=null&&x.Id!=V("tower"))
                    .OrderByDescending(x=>Terrain.Height(x.Position)).ThenBy(x=>x.Id).FirstOrDefault();
                Head("The transmission service",$"Station #{V("tower")} · range {range} m · regions reached {V("regions")} · relays {V("boost")}/3.",
                    "Three towns on air",V("regions")>=3);
                Act("licence","Issue a radio licence","Approve a regional transmission service.",3,8,V("licence")>0?"Licence already issued.":null,()=>Set("licence",1));
                Act("mast","Mount transmitter #"+(host?.Id??0),"Move the mast to another high town hall or watchtower. Existing relays are lost.",3,tower==null?8:0,V("licence")==0||host==null?"Need a licence and an eligible structure.":null,()=>{Set("line",0);Set("tower",host!.Id);Set("regions",0);Set("boost",0);});
                Act("relay","Fit another relay","Extend coverage sixteen metres.",4,6,tower==null||V("boost")>=3?"Need a mast with a free relay socket.":null,()=>Add("boost"));break;
            }
            case 430:
            {
                if(b==null)break;
                int lead=Find(V("last"),x=>x.Kind is H.Unrest or H.Fiscal or H.Independence or H.Occupation or H.LeftOffice or H.IndustrialAir);
                int story=V("story");var record=Event(story);
                int corroboration=record==null?0:Find(0,x=>x!=record && x.Subject==record.Subject&&x.Kind==record.Kind);
                Head("The evidence desk",$"{Title(story>0?story:lead)}\nEvidence {V("evidence")}/2 · findings {V("inquiries")} · withdrawn claims {V("withdrawn")}.",
                    "Independent corroboration",V("confirmed")>0);
                Act("desk","Open the investigations desk","Authorise investigations of recorded public controversies.",4,9,V("desk")>0?"Desk established.":null,()=>Set("desk",1));
                Act("case","Open a case",Title(lead),1,8,lead==0||story>0||V("desk")==0?"Need a recorded controversy and a free investigator.":null,()=>{Set("story",lead);Set("response",0);Set("evidence",1);});
                Act("verify","Find a second record",Title(corroboration),2,9,corroboration==0||V("evidence")!=1?"Need another matching event for the subject.":null,()=>{Set("evidence",2);Set("source",corroboration);});
                Act("findings","File findings","Report corroborated events or withdraw an unproven claim.",1,6,record==null?"Open a case first.":null,()=>{
                    bool verified=V("evidence")==2;Add(verified?"confirmed":"withdrawn");Add("inquiries");Set("last",story);Set("story",0);Set("evidence",0);
                    Minute(n,verified?"Corroborated":"Inconclusive",Title(story),verified?4:1);
                });break;
            }
            case 431:
            {
                if(b==null){Cool("edit");break;}
                int topic=V("topic"),latest=Find(V("last"));
                var artist=People().MaxBy(x=>x.Experience);
                Head("The documentary cutting room",$"{Title(topic>0?topic:latest)}\nDirector {Name(Person("director"))} · editing {V("edit")} days · completed films {V("films")}.",
                    "Three historical premieres",V("films")>=3);
                Act("film","Commission a documentary","Open a commission for a historical film.",6,8,V("funded")>0?"Commission underway.":null,()=>Set("funded",1));
                Act("shoot","Record "+(topic>0?"replacement footage":"an account"),Title(topic>0?topic:latest),2,7,V("funded")==0||artist==null||topic==0&&latest==0||Person("director")!=null?"Require a funded project, new history and an available director.":null,()=>{
                    if(topic==0)Set("topic",latest);Set("editor",0);Set("director",artist!.Id);Set("edit",Math.Max(2,5-grade));
                });
                Act("screen","Screen the documentary","Record the director, event and cause in the public minutes.",2,9,V("edit")>0||Event(topic)==null||Person("director")==null?"Await an edited film and its director.":null,()=>{
                    Minute(n,Name(Person("director")),Title(topic),3);Set("last",topic);Set("topic",0);Set("director",0);Set("funded",0);Add("films");
                });break;
            }
            case 432:
            {
                bool Eligible(Nation other)=>HasDiplomacy && ValidParties(n.Id,other.Id)&&other.Computer&&!MayFight(n.Id,other.Id)&&
                    !TradeRestricted(n.Id,other.Id)&&LiveTreaties(n.Id,other.Id,TreatyKind.ResearchPact).Any()&&other.Treasury>=24&&other.Seat.Census.Hungry==0;
                var buyer=State.Nations.FirstOrDefault(x=>x.Id+1==V("buyer")&&Eligible(x));
                if(b==null)
                {
                    Cool("bid");
                    if(V("pending")>0)
                    {
                        Set("pending",0);
                        if(buyer!=null&&Attitude(buyer.Id,n.Id).Trust>=40&&Event(V("story"))!=null)
                        {
                            Set("bid",3);Minute(n,"Subscription offer",buyer.Name+" offered three gold for a verified dispatch.",1);
                        }
                        else{Set("buyer",0);Add("declined");}
                    }
                    break;
                }
                int lead=Find(V("last"),x=>x.Kind is H.StructureCompleted or H.Technology or H.Weather or H.MarketPrices);
                var partner=State.Nations.Where(Eligible).OrderByDescending(x=>Attitude(x.Id,n.Id).Trust).FirstOrDefault();
                Head("The international wire",$"{Title(V("story")>0?V("story"):lead)}\nBuyer {buyer?.Name??"none"} · offer {V("bid")} days · sales {V("sales")} · declined {V("declined")}.",
                    "Three licensed dispatches",V("sales")>=3);
                Act("agency","Register a news agency","Offer public records to research partners. Buyers decide independently.",4,8,V("agency")>0?"Agency open.":null,()=>Set("agency",1));
                Act("offer","Offer a verified report","Request a three-gold bid from "+(partner?.Name??"a partner")+".",1,7,V("agency")==0||partner==null||lead==0||V("bid")>0||V("pending")>0?"Need a new public event and a solvent research partner.":null,()=>{
                    Set("pending",1);Set("story",lead);Set("buyer",partner!.Id+1);
                });
                Act("sell","Accept the subscription","Collect three gold and deliver the verified report.",0,10,buyer==null||Attitude(buyer.Id,n.Id).Trust<40||V("bid")==0||Event(V("story"))==null?"Await a valid subscription offer.":null,()=>{
                    buyer!.Spend(Resource.Gold,3);n.Store(Resource.Gold,3,float.PositiveInfinity);Minute(buyer,"Foreign dispatch",Title(V("story")),1);
                    Add("sales");Set("last",V("story"));Set("buyer",0);Set("story",0);Set("bid",0);
                });break;
            }
            case 433:
            {
                if(b==null)
                {
                    if(V("topic")>0)
                    {
                        Add("posts",1+V("members")+grade);if(V("topic")==2)Add("heat",2);else Cool("heat");
                        if(Person("chair") is {} chair&&chair.Fatigue<60)
                        {Set("heat",Math.Max(0,V("heat")-2));chair.Fatigue+=6;Add("chaired");}
                        Cool("days");if(V("days")==0){if(V("heat")<=4)Add("debates");else Add("locked");Set("topic",0);}
                    }
                    break;
                }
                Head("The community forum",$"Members {V("members")}/8 · contributions {V("posts")} · heat {V("heat")} · days left {V("days")} · locked threads {V("locked")}.",
                    "An open discussion",V("debates")>=3,V("heat")>4?"Moderate the thread before it locks.":null);
                Act("forum","Open a forum","Invite an initial community of four.",4,7,V("members")!=0?"Forum active.":null,()=>Set("members",4));
                foreach(int i in new[]{1,2})
                    Act("thread"+i,i==1?"Discuss local crafts":"Debate national policy",i==1?"A calm three-day conversation.":"Active debate attracts members and raises heat.",1,V("heat")>1?8-i:6+i,V("members")==0||V("topic")>0?"Wait for an open discussion slot.":null,()=>{
                        Set("chair",0);Set("topic",i);Set("days",3);if(i==2)Set("members",Math.Min(8,V("members")+1));
                    });
                Act("moderate","Moderate replies","Reduce heat by four.",1,9,V("heat")<2?"Discussion is calm.":null,()=>Set("heat",Math.Max(0,V("heat")-4)));break;
            }
            case 434:
            {
                if(b==null){Cool("edit");break;}
                var host=Person("host");
                var candidate=People().FirstOrDefault(c=>c.Id!=n.Leader?.Citizen&&c.Id!=V("guest"));
                var guest=People().Where(c=>c!=host&&c.Id!=V("last")&&c.Id!=n.Leader?.Citizen).MaxBy(c=>c.Happiness);
                var leader=n.Leader;
                Head("The interview series",$"Host {Name(host)} · guest {Name(Person("guest"))} · editing {V("edit")} days · episodes {V("episodes")}.",
                    "Politics and culture",V("politics")>0&&V("culture")>0);
                Act("host","Appoint a host","Hire "+Name(candidate)+" as interviewer.",4,8,host!=null||candidate==null?"Need a vacant post and willing interviewer.":null,()=>Set("host",candidate!.Id));
                for(int i=1;i<=2;i++)
                {
                    int kind=i;var person=i==1?ScienceFellow(n,leader?.Citizen??0):guest;
                    Act("interview"+i,i==1?"Interview the leader":"Interview a local creator","Record with "+Name(person)+".",2,V(i==1?"politics":"culture")==0?8:6,
                        host==null||person==null||host==person||Person("guest")!=null||V("last")==person.Id?"Need a fresh guest and free host.":null,()=>{
                            Set("preview",0);Set("guest",person!.Id);Set("type",kind);Set("edit",2);
                        });
                }
                Act("air","Release the episode","Publish the interview and name both contributors.",1,10,V("edit")>0||Person("guest")==null||host==null?"Complete the edit with both participants available.":null,()=>{
                    Minute(n,"In conversation",Name(host)+" and "+Name(Person("guest")),2);Add("episodes");Add(V("type")==1?"politics":"culture");Set("last",V("guest"));Set("guest",0);
                });break;
            }
            case 435:
            {
                if(b==null)
                {
                    if(V("paper")>0&&Day%4==0)Cool("reserve");
                    break;
                }
                int reserve=V("reserve"),control=V("control");
                Head("The independent editorial board",$"Reserve {reserve}/16 · sponsor claims {control} · editions {V("editions")} · independent issues {V("free")}. One reserve pays rent every fourth day.",
                    "Free of sponsor obligations",V("free")>=4 && control==0,reserve==0&&V("paper")>0?"Rent has exhausted the publication fund.":null);
                Act("paper","Charter an independent paper","Set aside four operating credits.",4,9,V("paper")>0?"Already chartered.":null,()=>{Set("paper",1);Set("reserve",4);});
                Act("readers","Launch a reader appeal","Spend three gold for four independent credits.",3,reserve<2?9:0,V("paper")==0||reserve>12?"Need an operating paper and room in the reserve.":null,()=>Add("reserve",4));
                Act("sponsor","Accept sponsorship","Receive eight credits in exchange for two sponsor editions.",1,reserve==0?6:0,V("paper")==0||reserve>8||control>0?"Discharge prior claims before accepting new funds.":null,()=>{Add("reserve",8);Set("control",2);});
                Act("print","Release an edition","Spend two credits. Sponsored editions cost public trust.",0,7,reserve<2?"Need two credits.":null,()=>{
                    Add("editions");Add("reserve",-2);if(control>0){Cool("control");Minute(n,"Sponsor influence","The sponsor chose the lead.",-2);}else Add("free");
                });break;
            }
            case 436:
            {
                if(b==null)
                {
                    Cool("rights");if(V("rights")==0)Cool("subscribers");break;
                }
                var athlete=People().OrderByDescending(x=>x.Experience).FirstOrDefault();
                Head("Matchday broadcasting",$"Rights {V("rights")} days · contracted competitor {Name(Person("player"))} · subscribers {V("subscribers")} · covered matches {V("events")}.",
                    "Thirty subscribers",V("subscribers")>=30,V("rights")==0&&V("subscribers")>0?"Renew before more subscribers leave.":null);
                Act("rights","Bid for coverage rights","Acquire local exhibition rights for six days.",5,8,V("rights")>0?"Rights already held.":null,()=>Set("rights",6));
                Act("contract","Negotiate with "+Name(athlete),"Pay the competitor two gold for an appearance.",2,8,V("rights")==0||athlete==null||Person("player")!=null?"Need a licensed event and available competitor.":null,()=>{
                    Set("player",athlete!.Id);athlete.Wealth+=2;
                });
                Act("cover","Cover an exhibition","Fit players draw larger audiences.",1,9,Person("player")==null||V("rights")==0?"Need rights and a contracted competitor.":null,()=>{
                    var player=Person("player")!;int gain=Math.Max(1,8+grade-(int)(player.Fatigue/10));Add("subscribers",gain);Add("events");
                    player.Fatigue=Math.Min(100,player.Fatigue+7);Set("player",0);Minute(n,"Exhibition",player.PersonalName+" attracted "+gain+" new subscribers.",1);
                });break;
            }
            case 437:
            {
                var town=Town();
                if(b==null){Cool("class");break;}
                int Schools(Settlement region)=>ReviewSites(n.Id).Count(x=>x.Nation==n.Id&&x.Settlement==region.Id && x.Kind is B.School or B.University && SiteOperational(x));
                var target=Towns().OrderBy(Schools).ThenByDescending(x=>x.Residents).ThenBy(x=>x.Id).FirstOrDefault();
                var listeners=People().Where(c=>town!=null&&c.Position.DistanceTo(town.Center)<=28+grade*9).ToList();
                Head("Lessons beyond the classroom",$"District {town?.Name??"none"} · learners in range {listeners.Count} · lesson stock {V("stock")} · transmissions {V("lessons")}.",
                    "Reach learners without a school",V("access")>0);
                Act("class","Commission a lesson","Create three public lessons.",4,7,V("stock")>0?"Use existing lessons first.":null,()=>Set("stock",3));
                Act("route","Direct lessons to "+(target?.Name??"a district"),"Prioritise districts with the fewest staffed schools.",1,8,target==null||target==town?"No alternative district.":V("stock")==0?"Prepare a lesson.":null,()=>Set("town",target!.Id));
                Act("teach","Transmit a lesson","Teach nearby volunteers and record unmet school demand.",1,9,town==null||listeners.Count==0||V("stock")==0||V("class")>0?"Need listeners, a district and a free session.":null,()=>{
                    foreach(var c in listeners)c.Happiness=Math.Min(100,c.Happiness+3);if(Schools(town!)==0)Add("access");Set("class",2);Add("lessons");Cool("stock");
                });break;
            }
            case 438:
            {
                if(b==null){Cool("rotation");break;}
                var town=Town();var next=Towns().Where(x=>x!=town).OrderBy(x=>x.Id<V("town")).ThenBy(x=>x.Id).FirstOrDefault();
                Head("The local cooperative",$"Bureau {town?.Name??"vacant"} · residents {town?.Residents??0} · reports {V("reports")} · changes of region {V("moves")}.",
                    "Across district lines",V("moves")>=2&&V("reports")>=3);
                Act("local","Open a local bureau","Establish a desk for town correspondents.",4,8,V("office")>0?"Bureau established.":null,()=>Set("office",1));
                Act("post","Assign "+(next?.Name??"a district"),"Rotate editors between eligible towns.",1,town==null?10:5,V("office")==0||next==null||V("rotation")>0?"Need a bureau and an available district.":null,()=>{
                    if(town!=null)Add("moves");Set("byline",0);Set("town",next!.Id);Set("rotation",3);
                });
                for(int i=1;i<=2;i++)
                {
                    int k=i;
                    Act("report"+k,k==1?"Profile local employment":"Cover town development","Report actual district conditions.",1,V("topic")==k?0:7,town==null||V("topic")==k?"Assign a district and rotate topics.":null,()=>{
                        int jobs=ReviewSites(n.Id).Where(x=>x.Settlement==town!.Id&&x.Nation==n.Id&&x.Complete).Sum(x=>Workers(x.Id));
                        Minute(n,town!.Name,k==1?$"{jobs} jobs filled.":$"{town.Residents} residents, loyalty {town.Loyalty:0}.",2);
                        Set("topic",k);Add("reports");
                    });
                }break;
            }
            case 439:
            {
                bool crisis=s.Census.Hungry>0||State.Weather.Values.Any(h=>h.Nation==n.Id&&h.WarnedDay<=Day&&h.Ends>Day)||
                    s.Polls.LastOrDefault() is {Security:<35};
                if(b==null){Cool("live");if(crisis && V("live")==0 && V("bureau")>0)Add("delay");else Cool("delay");break;}
                Head("Emergency notices",$"Current conditions · {(crisis?"emergency":"routine")} · prepared messages {V("ready")}/3 · active notice {V("live")} days · late days {V("delay")}.",
                    "A timely warning",V("urgent")>0,V("delay")>1?"Residents await official information.":null);
                Act("office","Open an information bureau","Coordinate official emergency notices.",4,9,V("bureau")>0?"Bureau open.":null,()=>Set("bureau",1));
                Act("prepare","Draft emergency messages","Prepare up to three notices.",2,7,V("bureau")==0||V("ready")>0?"Need a bureau and empty reserve.":null,()=>Set("ready",3));
                Act("warn",crisis?"Issue a public warning":"Conduct a warning drill","Use one message to inform residents for three days.",1,crisis?10:3,V("ready")==0||V("live")>0?"Prepare a message and wait for current notices to expire.":null,()=>{
                    if(crisis)
                    {
                        if(V("delay")<=1)Add("urgent");Set("delay",0);
                        foreach(var c in People())c.Happiness=Math.Min(100,c.Happiness+3);
                    }
                    Set("urgentNotice",crisis?1:0);Cool("ready");Set("live",3);Add("advisories");
                });break;
            }
            case 440:
            {
                if(b==null)break;
                int first=V("first"),second=V("second"),latest=Find(V("last"));
                int earlier=0;
                for(int i=first-1;i>0&&i>first-256;i--)if(Event(i)!=null){earlier=i;break;}
                Head("The comparative chronicle",$"{Title(first)}\n{Title(second)}\nVolumes {V("histories")} · span {V("span")} days.",
                    "A chronicle across years",V("span")>=24);
                Act("chronicle","Establish the chronicle","Reserve a place for paired historical accounts.",5,9,V("book")>0?"Chronicle established.":null,()=>Set("book",1));
                Act("recent","Select the latest account",Title(latest),1,7,latest==0||first!=0||V("book")==0?"Require a new national record and an open book.":null,()=>Set("first",latest));
                Act("compare","Find an earlier account",Title(earlier),1,8,earlier==0||second>0?"Need two separate national records.":null,()=>Set("second",earlier));
                Act("volume","Bind the accounts","Enter both sources and their dates in the permanent volume.",2,9,Event(first)==null||Event(second)==null?"Compare two accounts first.":null,()=>{
                    int index=V("histories")%6;Set("start"+index,second);Set("end"+index,first);
                    Minute(n,"Chronicle",Title(second)+" → "+Title(first),3);
                    Set("span",Math.Max(V("span"),Event(first)!.Day-Event(second)!.Day));Set("last",first);Set("first",0);Set("second",0);Add("histories");
                });
                Act("release","Release the selected record","Wait for fresh accounts before comparing.",0,earlier==0?8:0,first==0?"No record held.":null,()=>{Set("last",first);Set("first",0);Set("second",0);});break;
            }
        }
        if(b!=null)EditorialDesk(n,b,grade);
    }
}

internal static class SeatMediaRules
{
    internal static void Validate(SeatState s)
    {
        int V(string key)=>s.Read(key);
        bool ok=s.Accounts.Values.All(x=>x>=0) && (s.Number switch
        {
            426=>V("checked")<=1 && V("debate")<=8,
            427=>V("repeat")<=1 && V("contract")<=8 && V("booked")<=4 && V("slot")<=2,
            428=>V("hours")+V("news")+V("arts")<=4 && V("charter")<=1,
            429=>V("line")<=8 && (V("line")==0||V("relayTown")>0) && V("licence")<=1 && V("boost")<=3,
            430=>V("evidence")<=2 && V("desk")<=1,
            431=>V("edit")<=5 && V("funded")<=1,
            432=>V("bid")<=3 && V("pending")<=1 && V("buyer")<=WorldSettings.MaximumNations,
            433=>V("topic")<=2 && V("days")<=3 && V("members")<=8,
            434=>V("preview")<=1 && V("edit")<=2 && V("type")<=2 && (V("host")==0||V("host")!=V("guest")),
            435=>V("reserve")<=16 && V("control")<=2,
            436=>V("rights")<=6,
            437=>V("stock")<=3 && V("class")<=2,
            438=>V("rotation")<=3 && V("topic")<=2 && V("rotation")<=3,
            439=>V("urgentNotice")<=1 && V("ready")<=3 && V("live")<=3,
            440=>V("shown")<=V("histories") && V("book")<=1 && (V("second")==0||V("second")<V("first")),
            _=>false
        });
        if(!ok)throw new InvalidDataException("Invalid media desk.");
    }
}
public sealed partial class NationPolicy
{
    private static void MediaEffects(SeatState s,Action<E,float> change)
    {
        int V(string key)=>s.Read(key);
        switch(s.Number)
        {
            case 426:if(V("debate")>0)change(E.Influence,V("errors")==0?.12f:-.08f);break;
            case 427:change(E.Trade,.004f*Math.Min(35,V("audience")));break;
            case 428:change(E.Happiness,V("arts")-Math.Min(5,V("bias")));change(E.Research,.03f*V("news"));break;
            case 429:change(E.Influence,.03f*Math.Min(5,V("regions")));break;
            case 430:change(E.TaxDiscontent,-.03f*Math.Min(5,V("confirmed")));break;
            case 431:change(E.Research,.035f*Math.Min(4,V("films")));break;
            case 432:change(E.Trade,.025f*Math.Min(6,V("sales")));break;
            case 433:change(E.Happiness,Math.Clamp(V("debates")-V("locked"),-5,5));break;
            case 434:change(E.Influence,.02f*Math.Min(7,V("episodes")));break;
            case 435:change(E.TaxDiscontent,.04f*V("control")-.02f*Math.Min(6,V("free")));break;
            case 436:change(E.Trade,.004f*Math.Min(35,V("subscribers")));break;
            case 437:change(E.Research,.02f*Math.Min(7,V("lessons")));break;
            case 438:change(E.CivicBuilding,.025f*Math.Min(6,V("reports")));break;
            case 439:change(E.Recovery,V("live")>0?.15f:-.015f*Math.Min(8,V("delay")));break;
            case 440:change(E.Influence,.025f*Math.Min(6,V("histories")));break;
        }
    }
}
