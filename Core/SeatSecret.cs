using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
using H=Sovereign.Core.HistoricalEventKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void SecretBoard(Nation n,SeatBoard b)=>Secret(n,b);
    private void SecretDay(Nation n)=>Secret(n,null);
    private void Secret(Nation n,SeatBoard? b)
    {
        var s=n.Seat;
        int grade=ScienceGrade(n);
        int V(string key)=>s.Read(key);
        void Set(string key,int value)=>s.Set(key,value);
        void Add(string key,int value=1)=>s.Add(key,value);
        void Cool(string key){if(V(key)>0)Add(key,-1);}
        Citizen? Person(string key)=>ScienceFellow(n,V(key));
        List<Citizen>? pool=null;
        List<Citizen> People()=>pool??=Trials(n).Where(ScienceWilling).ToList();
        string Name(Citizen? c)=>c?.PersonalName??"Vacant";
        HistoricalEvent? Event(int id)=>id>0&&id<=State.History.Count&&State.History[id-1].Nation==n.Id?State.History[id-1]:null;
        int Find(Func<HistoricalEvent,bool> filter)
        {
            for(int i=State.History.Count;i>Math.Max(0,State.History.Count-256);i--)
                if(Event(i) is {} entry && filter(entry))return i;
            return 0;
        }
        void Head(string title,string text,string badge,bool done,string? warning=null)
        {
            string age=grade switch{0=>"Oral tradition",1=>"Sealed rolls",2=>"Private editions",3=>"Recorded testimony",_=>"Digital archives"};
            b!.Describe(title,$"{age} · {n.Leader?.Name}\n{text}");
            b.Badge(badge,done);if(warning!=null)b.Warn(warning);
        }
        void Act(string id,string name,string description,int cost,int priority,string? reason,Action callback)=>
            b!.Offer(id,name,description,cost,reason,priority,()=>{callback();return description;});
        switch(s.Number)
        {
            case 486:
            {
                if(b==null){Cool("session");if(V("session")==0)Set("office",0);break;}
                int school=V("faculty"),town=V("council");
                Head("The private caucus",$"School faction {school} · council faction {town} · public programme {V("office")} · days {V("session")}.",
                    "A working coalition",V("coalitions")>0,Math.Abs(school-town)>3?"One caucus threatens a walkout.":null);
                Act("caucus","Convene the caucus","Allocate four private pledges between two public institutions.",4,7,V("pledges")>0||V("session")>0?"Use current pledges first.":null,()=>Set("pledges",4));
                foreach(string key in new[]{"faculty","council"})
                    Act(key,key=="faculty"?"Back the schools":"Back the civic offices","Commit one pledge. Balance support for a coalition.",1,V(key)==Math.Min(school,town)?8:5,V("pledges")==0?"Convene a caucus.":null,()=>{Add(key);Cool("pledges");});
                Act("motion","Bring a public motion","Enact the leading faction’s programme for six days.",2,10,school+town<4?"Allocate all four pledges.":null,()=>{
                    Set("office",school>town?1:town>school?2:3);if(school==town)Add("coalitions");Set("session",6);Add("motions");Set("faculty",0);Set("council",0);
                });break;
            }
            case 487:
            {
                if(b==null)break;
                int seed=V("seed"),step=V("step"),answer=(seed/Math.Max(1,1<<step))%2;
                string[] marks=["sun","moon"];
                string[] places=["well","tower","gate","bridge","garden"];
                Head("The illuminated fragments",$"{(seed==0?"No active scroll":$"At the {places[(seed+step)%5]}, the {marks[answer]} appears on fragment {step+1} of three.")} · errors {V("wrong")} · chains {V("solved")}.",
                    "Three fragments without error",V("perfect")>0,V("wrong")>2?"Return to the illustrated index for a fresh reading.":null);
                Act("clue","Seek the first clue","Draw a scroll from this nation’s fictional archive.",3,7,seed>0?"A scroll is open.":null,()=>{Set("seed",1+RandomInt(n.Id+Day*173,127));Set("step",0);Set("wrong",0);});
                for(int i=0;i<2;i++)
                {
                    int k=i;
                    Act("mark"+i,"Trace the "+marks[i],"Follow the mark on this fragment.",1,i==answer?9:0,seed==0?"Draw a scroll.":null,()=>{
                        if(k!=answer){Add("wrong");Set("step",0);return;}
                        if(step<2){Add("step");return;}
                        if(V("wrong")==0)Add("perfect");Set("folio",seed);Set("seed",0);Set("step",0);Add("solved");
                    });
                }break;
            }
            case 488:
            {
                if(b==null)
                {
                    if(V("nominee")>0&&Person("nominee")==null){Set("nominee",0);Set("sealed",0);Add("vacancies");}
                    break;
                }
                var candidate=People().Where(c=>c.Id!=n.Leader?.Citizen&&c.Id!=V("nominee")).OrderByDescending(c=>c.Happiness).FirstOrDefault();
                string mask=V("mask")==1?"The Reed":V("mask")==2?"The Oak":"Unchosen";
                Head("The succession mask",$"Public title {mask} · private reserve {(V("nominee")==0?"vacant":V("sealed")==0?Name(Person("nominee")):"sealed")} · successions {V("successions")}.",
                    "Two masks in service",V("successions")>=2,V("vacancies")>0?"Draw a replacement for the vacant mask.":null);
                Act("mask","Choose a public mask","Rotate the title while keeping the identity in the private register.",4,V("mask")==0?8:0,V("sealed")==1?"The next draw is sealed.":null,()=>Set("mask",V("mask")==1?2:1));
                Act("lot","Draw a private successor","Select an eligible reserve from the current draw.",2,V("nominee")==0?8:0,V("mask")==0||V("sealed")==1||candidate==null?"Choose a mask and find an eligible reserve.":null,()=>{
                    Set("nominee",candidate!.Id);Set("vacancies",0);
                });
                Act("seal","Seal the succession","The next succession uses this sealed lot if the candidate remains eligible.",2,9,Person("nominee")==null||V("sealed")==1?"Choose a reserve first.":null,()=>Set("sealed",1));
                Act("release","Release the nomination","Return the next term to ordinary sortition.",1,0,V("nominee")==0?"No nominee.":null,()=>{Set("nominee",0);Set("sealed",0);Set("sponsor",0);Set("caseDays",0);});break;
            }
            case 489:
            {
                if(b==null){Cool("study");break;}
                int place=Find(x=>x.Kind is H.StructureCompleted or H.SettlementFounded or H.Monument && x.Subject!=V("last") && ScienceVisible(n,x.Position));
                var doc=Event(V("record"));
                Head("The hidden library",$"Latest site {Event(place)?.Name??"none"} · studying {doc?.Name??"none"} · days {V("study")} · recovered {V("finds")}.",
                    "Three field archives",V("finds")>=3);
                Act("archive","Chart an archive","Prepare two surveys of recorded national sites.",4,7,V("charts")!=0?"Use current surveys.":null,()=>Set("charts",2));
                Act("survey","Survey a historic site",place>0?$"Search {ScienceLocation(Event(place)!.Position)}.":"Record a visible settlement or building first.",2,8,place==0||V("charts")==0||doc!=null?"Requires a visible recorded site and a free survey.":null,()=>{
                    Cool("charts");Set("record",place);Set("study",Math.Max(2,5-grade));
                });
                Act("recover","Recover the concealed volume","File the source site and its recorded date.",2,9,doc==null||V("study")>0?"Complete the survey.":null,()=>{
                    Add("finds");Set("last",doc!.Subject);Set("provenance",V("record"));Set("record",0);Minute(n,"Recovered volume",doc.Name+" · day "+doc.Day,2);
                });break;
            }
            case 490:
            {
                if(b==null)
                {
                    if(V("vow")>0&&Day>=V("meeting"))
                    {
                        if(Person("first")!=null&&Person("second")!=null&&V("ratified")==1){Add("ceremonies");Set("term",6);Set("work",V("vow"));Cool("broken");}
                        else Add("broken");
                        Set("vow",0);Set("ratified",0);
                    }
                    else Cool("term");break;
                }
                var pair=People().Take(2).ToArray();
                Head("The silent gathering",$"Meeting day {V("meeting")} · witnesses {Name(Person("first"))}, {Name(Person("second"))} · active agreement {V("term")} days.",
                    "Three witnessed ceremonies",V("ceremonies")>=3,V("broken")>0?"A vow failed. Complete the next ceremony.":null);
                Act("oath","Call a gathering","Invite two witnesses to an agreement in three days.",3,8,V("vow")>0||V("term")>0||pair.Length<2?"Need two witnesses and an open date.":null,()=>{
                    Set("first",pair[0].Id);Set("second",pair[1].Id);Set("vow",1);Set("meeting",Day+3);Set("since",State.History.Count+1);
                });
                for(int i=1;i<=2;i++)
                {
                    int kind=i;
                    Act("vow"+i,i==1?"Pledge road work":"Pledge home building","Ratify six days of coordinated construction.",1,8,V("vow")==0||V("ratified")==1?"Call an uncommitted gathering.":null,()=>{Set("vow",kind);Set("ratified",1);});
                }break;
            }
            case 491:
            {
                if(b==null)break;
                int bearing=V("bearing"),distance=V("range");
                Point point=n.Capital+Point.Polar(bearing*MathF.PI/4,distance);
                bool visible=distance>0&&ScienceVisible(n,point);
                Head("The survey compass",$"Bearing {bearing*45}° · {distance} m · point {ScienceLocation(point)} · {(visible?"in sight":"scout the site")} · discoveries {V("discoveries")}.",
                    "Four surveyed bearings",V("discoveries")>=4);
                Act("compass","Set a bearing","Start an eight-point expedition near the capital.",4,7,distance>0?"Expedition active.":null,()=>{Set("range",6);Set("bearing",0);});
                Act("rotate","Rotate the compass","Try the next bearing at this distance.",1,visible&&(V("mapped")&(1<<bearing))==0?0:8,distance==0?"Set a bearing first.":null,()=>Set("bearing",(bearing+1)%8));
                Act("survey","Interpret the terrain",visible?$"Record elevation {Terrain.Height(point):0.0} m and slope {Terrain.Slope(point):P0}.":"Reach the marked point with a scout.",2,9,!visible?"The point must be visible.":(V("mapped")&(1<<bearing))!=0?"Bearing already recorded.":null,()=>{
                    Set("angle",bearing);Set("radius",distance);Set("mapped",V("mapped")|(1<<bearing));Add("discoveries");Set("range",distance+4);Set("bearing",(bearing+1)%8);
                    if(V("mapped")==255){Set("mapped",0);Set("range",0);}
                });break;
            }
            case 492:
            {
                bool Eligible(int id)=>HasDiplomacy&&ValidParties(n.Id,id)&&KnowsNation(n.Id,id)&&!MayFight(n.Id,id)&&!TradeRestricted(n.Id,id);
                var foreign=State.Nations.Where(x=>Eligible(x.Id)).OrderByDescending(x=>Attitude(n.Id,x.Id).Trust).FirstOrDefault();
                if(b==null)
                {
                    if(V("private")>0 && !Eligible(V("partner")-1)){Set("private",0);Add("lost");}
                    break;
                }
                Head("The two diplomatic briefs",$"Public mandate {V("public")} · private priority {V("private")} · agreements {V("accords")} · conflicts {V("lost")}.",
                    "Three aligned agreements",V("accords")>=3,V("lost")>0?"Align public policy and private assurances.":null);
                Act("brief","Prepare a secret brief","Issue a public mandate for trade or scholarship on alternating rounds.",4,7,V("public")>0?"Complete the present brief.":null,()=>Set("public",1+V("accords")%2));
                foreach(int i in new[]{1,2})
                    Act("priority"+i,i==1?"Seek trade access":"Seek academic ties","Assign the private priority with "+(foreign?.Name??"a foreign court")+".",1,V("public")==i?9:0,foreign==null||V("public")==0||V("private")>0?"Require a brief and peaceful contact.":null,()=>{
                        Set("partner",foreign!.Id+1);Set("private",i);
                    });
                Act("accord","Disclose the priorities","If public and private commitments diverge, confidence falls.",1,10,V("private")==0||!Eligible(V("partner")-1)?"Select an eligible foreign partner.":null,()=>{
                    bool aligned=V("public")==V("private");ChangeRelation(V("partner")-1,n.Id,aligned?3:-3,0,"Diplomatic disclosure");
                    if(aligned){Set("counterparty",V("partner"));Set("agreed",V("private"));Add("accords");Cool("lost");}else Add("lost");Set("public",0);Set("private",0);
                });break;
            }
            case 493:
            {
                var writer=Person("author");
                if(b==null){Cool("term");if(writer!=null&&V("school")>0)Cool("draft");break;}
                var person=People().OrderByDescending(c=>c.Happiness).FirstOrDefault();
                Head("The competing manuscripts",$"Author {Name(writer)} · days to reading {V("draft")} · doctrine {V("active")} · days in force {V("term")} · readings {V("readings")}.",
                    "Two traditions of thought",V("practical")>0&&V("ideal")>0);
                Act("essay","Commission a manuscript","Invite "+Name(person)+" to write a national essay.",4,8,writer!=null||person==null?"Find an author for a new work.":null,()=>{
                    Set("author",person!.Id);Set("draft",Math.Max(2,5-grade));Set("school",0);
                });
                foreach(int i in new[]{1,2})
                    Act("school"+i,i==1?"Argue for practical work":"Argue for pure knowledge",i==1?"Favour industry over study.":"Favour study over industry.",1,V("active")==i?6:8,writer==null||V("school")>0?"Commission an undecided author.":null,()=>Set("school",i));
                Act("read","Hold a public reading","Replace the prevailing school of thought for eight days.",1,10,V("draft")>0||writer==null||V("school")==0?"Finish writing first.":null,()=>{
                    Set("reader",V("author"));Add("readings");Add(V("school")==1?"practical":"ideal");Set("active",V("school"));Set("term",8);Set("author",0);Set("school",0);
                });break;
            }
            case 494:
            {
                if(b==null){Cool("rest");break;}
                var student=Person("student");
                var candidate=People().Where(c=>c.Id!=V("last")).OrderBy(c=>c.Experience).FirstOrDefault();
                Head("The concealed examination",$"Student {Name(student)} · speciality {(V("field")==1?"medicine":V("field")==2?"engineering":"undeclared")} · study {V("study")}/10 · next exam in {V("rest")} days.",
                    "Both specialities",V("medical")>0 && V("technical")>0,V("failed")>1?"Add training before another sitting.":null);
                Act("recruit","Admit an apprentice","Enrol "+Name(candidate)+" in private tuition.",4,8,student!=null||candidate==null?"Need a fresh applicant and an open place.":null,()=>{
                    Set("student",candidate!.Id);Set("study",0);Set("field",0);Set("pass",4+RandomInt(candidate.Id*47+Day,5));
                });
                foreach(int i in new[]{1,2})
                    Act("study"+i,i==1?"Practise medicine":"Study engineering","Add three marks. Changing discipline restarts the course.",1,V("field")==i||V("field")==0?7:0,student==null||V("study")==10?"Require a developing apprentice.":null,()=>{
                        Set("study",V("field")==i?Math.Min(10,V("study")+3):3);Set("field",i);
                    });
                Act("exam","Sit the concealed examination","The required mark is between four and eight.",2,V("study")>=8?10:0,student==null||V("field")==0||V("rest")>0?"Select a speciality and wait for a sitting.":null,()=>{
                    if(V("study")<V("pass")){Set("rest",2);Add("failed");return;}
                    Set("licence",V("field"));Add(V("field")==1?"medical":"technical");Add("graduates");Set("failed",0);Set("last",student!.Id);Set("student",0);
                    AddExperience(student,2);
                });break;
            }
            case 495:
            {
                int age=CurrentAge(n.Id),source=V("source");
                if(b==null){Cool("study");break;}
                Head("The ancient order",$"Age {age} · source {(source==0?"founding tradition":"Age "+source)} · research {V("study")} days · recovered traditions {V("renewals")}.",
                    "A tradition from the past",V("renewals")>0);
                Act("tradition","Trace a lost tradition","Recover a tradition from an earlier Age or the founding generation.",3,7,V("traced")>0?"A tradition is under review.":null,()=>{
                    Set("traced",1);Set("source",Math.Max(0,age-1-V("renewals")));Set("study",4);
                });
                Act("oral","Interview an elder","Reduce research time by one day.",1,6,V("study")<2||!People().Any(c=>c.Age>=35)?"Require an elder and unfinished research.":null,()=>Cool("study"));
                Act("renew","Reinstate a custom","Restore a working custom and record its source.",2,9,V("traced")==0||V("study")>0?"Complete the research.":null,()=>{
                    Set("custom",1+source%3);Set("traced",0);Add("renewals");Minute(n,"Recovered custom",source==0?"Founding tradition":"Age "+source,3);
                });break;
            }
            case 496:
            {
                if(b==null)break;
                int first=V("record"),next=Find(x=>x.Subject>0);
                var source=Event(first);var witness=Person("witness");var speaker=People().MaxBy(c=>c.Age);
                Head("The society of witnesses",$"Witness {Name(witness)} · {(source==null?"No case":source.Name+" · day "+source.Day)} · recorded verdicts {V("verdicts")}.",
                    "Three substantiated rulings",V("correct")>=3,V("wrong")>1?"Compare each claim with the date of the record.":null);
                Act("witness","Appoint a witness","Choose "+Name(speaker)+" to hear conflicting accounts.",4,7,witness!=null||speaker==null?"Need a vacancy and a willing witness.":null,()=>Set("witness",speaker!.Id));
                Act("hear","Hear a conflicting account","Compare two reported dates with a genuine record.",1,8,witness==null||next==0||next==V("last")||source!=null?"Need a witness and new documented events.":null,()=>{
                    Set("record",next);Set("truth",1+RandomInt(Day+next,2));
                });
                for(int i=1;i<=2;i++)
                {
                    int claim=i;bool right=claim==V("truth");
                    Act("rule"+i,"Accept day "+((source?.Day??0)+(right?0:1)),"Enter a ruling in the minutes.",1,right?10:0,source==null||witness==null?"Hear the accounts first.":null,()=>{
                        Set("appeal",right?0:first);Set("juror",witness!.Id);Add("verdicts");Add(right?"correct":"wrong");Set("last",first);Set("record",0);Minute(n,"Witness ruling",source!.Name,right?2:-3);
                    });
                }break;
            }
            case 497:
            {
                if(b==null){Cool("term");if(V("term")==0)Set("keeper",0);break;}
                var election=People().OrderByDescending(c=>c.Happiness).ThenBy(c=>c.Id).Take(2).ToArray();
                var keeper=Person("keeper");
                int entry=Find(x=>x.Kind is H.Office or H.CivicPolicy or H.Independence or H.Monument or H.SettlementFounded);
                Head("The keeper’s seal",$"Custodian {Name(keeper)} · term {V("term")} days · votes {V("votes")} · latest record {Event(entry)?.Name??"none"}.",
                    "Open under two custodians",V("rotation")>0);
                Act("seal","Establish the archive","Seal the national collection. Access requires an elected keeper.",5,7,V("archive")>0?"Archive sealed.":null,()=>Set("archive",1));
                Act("elect","Hold a custodial vote","Members elect one of two candidates for seven days.",2,8,V("archive")==0||keeper!=null||election.Length<2?"Need an open term and two eligible candidates.":null,()=>{
                    int votes=People().Count(c=>Math.Abs(c.Age-election[0].Age)<=Math.Abs(c.Age-election[1].Age));
                    bool win=votes*2>=People().Count;Set("keeper",election[win?0:1].Id);Set("term",7);Set("votes",win?votes:People().Count-votes);
                });
                Act("open","Grant a reading","Record the elected custodian and the released historical entry.",1,9,keeper==null||entry==0||entry==V("last")?"Need an elected keeper and a new significant event.":null,()=>{
                    if(V("previous")>0&&V("previous")!=keeper!.Id)Add("rotation");
                    Set("last",entry);Set("previous",keeper!.Id);Add("openings");Minute(n,"Archive reading",Name(keeper)+" · "+Event(entry)!.Name,2);
                });break;
            }
            case 498:
            {
                if(b==null)
                {
                    if(V("days")==0)break;
                    Cool("days");
                    if(V("days")==0)
                    {
                        var official=Person("official");
                        if(official!=null){Minute(n,"Unmasked",official.PersonalName+" held mask "+V("role"),3);Add("reveals");Set("last",official.Id);}
                        else Add("vacancies");
                        Set("official",0);
                    }
                    break;
                }
                var candidate=People().Where(c=>c.Id!=V("last")).OrderByDescending(c=>c.Happiness).FirstOrDefault();
                Head("The rotating masks",$"Mask {V("role")} · days {V("days")} · previously revealed {Name(Person("last"))} · completed terms {V("reveals")}.",
                    "Three public revelations",V("reveals")>=3);
                Act("office","Create a masked office","Set aside two rotating anonymous public duties.",3,8,V("open")>0?"The offices exist.":null,()=>Set("open",1));
                for(int i=1;i<=2;i++)
                {
                    int role=i;
                    Act("post"+i,i==1?"Appoint the Lantern":"Appoint the Key","The appointee will be named at the end of the four-day term.",2,8,
                        V("open")==0||V("days")>0||candidate==null||V("role")==role?"Rotate to a different office with an eligible member.":null,()=>{
                            Set("role",role);Set("days",4);Set("official",candidate!.Id);
                        });
                }break;
            }
            case 499:
            {
                if(b==null){Cool("wait");break;}
                int entry=Find(x=>x.Subject!=V("last")&&x.Kind is H.Office or H.Enlistment or H.MilitaryService or H.Birth or H.Employment or H.Adulthood or H.Relocation &&
                    ScienceFellow(n,x.Subject)!=null);
                var member=Person("member");
                Head("The surviving register",$"Record {Event(V("source"))?.Name??"unread"} · member {Name(member)} · reply in {V("wait")} days · reunions {V("reunions")}.",
                    "Three recovered members",V("reunions")>=3);
                Act("register","Reassemble the register","Open the surviving roll of past offices, service and households.",4,8,V("roll")>0?"Register restored.":null,()=>Set("roll",1));
                Act("trace","Trace a recorded citizen","Send an invitation to "+(Event(entry)?.Name??"a former member")+".",2,8,V("roll")==0||entry==0||member!=null?"Need a living, consenting name in the national record.":null,()=>{
                    Set("source",entry);Set("member",Event(entry)!.Subject);Set("wait",Math.Max(2,6-grade));
                });
                Act("meet","Welcome the returning member","Confirm an arrived reply and preserve its provenance.",1,10,V("wait")>0||member==null?"Wait for a reply from a living member.":null,()=>{
                    Add("reunions");Set("last",member!.Id);Set("member",0);member.Happiness=Math.Min(100,member.Happiness+5);
                    Minute(n,"Reunion",member.PersonalName+" · "+Event(V("source"))?.Name,2);
                });break;
            }
            case 500:
            {
                if(b==null)break;
                int seed=V("seed"),path=V("path");
                string[] sites=["bells","oak","well","old quay","red arch","market cross","steps","lantern"];
                string[] symbols=["heron","star","crown","rose"];
                string destination=sites[seed%8],symbol=symbols[(seed/8+path)%4];
                Head("The society of the last door",seed==0?$"Mysteries resolved {V("endings")} · public {V("public")} · sealed {V("sealed")}.":
                    $"A fictional trail starts at the {destination}. "+(path==0?"Choose a guide.":$"The {symbol} marks the {(path==1?"keeper’s":"traveller’s")} door. Choose what happens to its story."),
                    "Both sides of the door",V("public")>0&&V("sealed")>0);
                Act("door","Approach the door","Draw a new trail from the national oral tradition.",5,8,seed!=0?"Finish the current mystery.":null,()=>{
                    Set("seed",1+RandomInt(n.Id*53+Day*91+V("endings"),1023));Set("path",0);
                });
                for(int i=1;i<=2;i++)
                {
                    int k=i;
                    Act("guide"+i,i==1?"Follow the keeper":"Follow the traveller","Choose a branch of the trail.",1,V("last")==i?5:8,seed==0||path>0?"Begin a new mystery.":null,()=>Set("path",k));
                    Act("resolve"+i,i==1?"Publish the discovery":"Keep the story sealed",i==1?"Build public influence.":"Protect the account for future research.",2,V("public")<V("sealed")== (i==1)?9:7,path==0?"Follow a guide first.":null,()=>{
                        string outcome=k==1?"revealed":"guarded";Minute(n,"The last door",$"At the {destination}, the {symbol} was {outcome}.",k==path?4:2);
                        Set("story",seed);Set("ending",k);Add("endings");Add(k==1?"public":"sealed");Set("last",path);Set("path",0);Set("seed",0);
                    });
                }break;
            }
        }
        SecretCases(n,b,grade);
    }
}

internal static class SeatSecretRules
{
    internal static void Validate(SeatState s)
    {
        int V(string key)=>s.Read(key);
        bool ok=s.Accounts.Values.All(x=>x>=0)&&SecretCaseRules.Valid(s)&&(s.Number switch
        {
            486=>V("faculty")+V("council")+V("pledges")<=4&&V("office")<=3&&V("session")<=6,
            487=>V("seed")<=127&&V("step")<=2,
            488=>V("sealed")<=1&&V("mask")<=2&&(V("sealed")==0||V("nominee")>0&&V("mask")>0),
            489=>V("charts")<=2&&V("study")<=5,
            490=>V("vow")<=2&&V("term")<=6&&(V("vow")==0||V("first")!=V("second")),
            491=>V("range")<=34&&V("bearing")<=7&&V("mapped")<=255,
            492=>V("partner")<=WorldSettings.MaximumNations&&V("private")<=2&&V("public")<=2,
            493=>V("school")<=2&&V("term")<=8&&V("draft")<=5,
            494=>V("study")<=10&&V("pass")<=8&&V("field")<=2,
            495=>V("source")<=15&&V("study")<=4&&V("custom")<=3,
            496=>V("truth")<=2,
            497=>V("term")<=7&&V("votes")<=10,
            498=>V("days")<=4&&V("role")<=2,
            499=>V("wait")<=6,
            500=>V("seed")<=1023&&V("path")<=2,
            _=>false
        });
        if(!ok)throw new InvalidDataException("Invalid private register.");
    }
}

public sealed partial class NationPolicy
{
    private static void SecretEffects(SeatState s,Action<E,float> change)
    {
        int V(string key)=>s.Read(key);
        if(V("caseDays")>0)change(SecretCaseRules.Benefit(s),.08f);
        switch(s.Number)
        {
            case 486:if(V("office")>0){change(E.CivicBuilding,V("office")==2?.15f:V("office")==3?.08f:-.04f);change(E.Research,V("office")==1?.15f:V("office")==3?.08f:-.04f);}break;
            case 487:change(E.Research,.03f*Math.Min(5,V("solved")));break;
            case 488:change(E.Influence,.03f*Math.Min(5,V("successions")));break;
            case 489:change(E.Research,.035f*Math.Min(4,V("finds")));break;
            case 490:if(V("term")>0)change(V("work")==1?E.Roadworks:E.Housebuilding,.15f);break;
            case 491:change(E.Scouting,.02f*Math.Min(7,V("discoveries")));break;
            case 492:change(E.Trade,.03f*Math.Clamp(V("accords")-V("lost"),-4,5));break;
            case 493:if(V("term")>0){change(E.Research,V("active")==2?.14f:-.06f);change(E.Industry,V("active")==1?.14f:-.06f);}break;
            case 494:change(E.Recovery,.03f*Math.Min(5,V("medical")));change(E.Repairs,.03f*Math.Min(5,V("technical")));break;
            case 495:if(V("custom")>0)change(V("custom")==1?E.Food:V("custom")==2?E.Repairs:E.Influence,.10f);break;
            case 496:change(E.Influence,.02f*Math.Clamp(V("correct")-V("wrong"),-7,7));break;
            case 497:change(E.Research,.03f*Math.Min(5,V("openings")));break;
            case 498:change(E.Happiness,Math.Clamp(V("reveals")-V("vacancies"),-5,5));break;
            case 499:change(E.Growth,.03f*Math.Min(5,V("reunions")));break;
            case 500:change(E.Influence,.04f*Math.Min(3,V("public")));change(E.Research,.04f*Math.Min(3,V("sealed")));break;
        }
    }
}
