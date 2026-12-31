using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void GamesBoard(Nation n,SeatBoard b)
    {
        Games(n,b);
        new CulturalWork(this,n,b).Games();
    }
    private void GamesDay(Nation n)
    {
        Games(n,null);
        if(n.Seat.Read("encoreDays")>0)new CulturalWork(this,n,null).Games();
    }
    private void Games(Nation n,SeatBoard? b)
    {
        var s=n.Seat;
        int grade=ScienceGrade(n);
        int V(string key)=>s.Read(key);
        void Set(string key,int value)=>s.Set(key,value);
        void Add(string key,int value=1)=>s.Add(key,value);
        void Cool(string key){if(V(key)>0)Add(key,-1);}
        Building? Site(int id)=>InstitutionSite(n,id);
        IEnumerable<Building> Sites()=>ReviewSites(n.Id).Where(x=>x.Nation==n.Id && Site(x.Id)!=null);
        bool Partner(Nation other)=>HasDiplomacy && ValidParties(n.Id,other.Id) && other.AbsorbedBy==null &&
            KnowsNation(n.Id,other.Id) && KnowsNation(other.Id,n.Id) && !MayFight(n.Id,other.Id) && !TradeRestricted(n.Id,other.Id);
        Citizen? Person(string key)=>ScienceFellow(n,V(key));
        List<Citizen>? pool=null;
        List<Citizen> People()=>pool??=Trials(n).Where(ScienceWilling).ToList();
        string Name(Citizen? c)=>c?.PersonalName??"Vacant";
        void Head(string title,string text,string badge,bool done,string? warning=null)
        {
            b!.Describe(title,$"{CircuitEras[CurrentAge(n.Id)]} · {CurrentSeason} · {n.Leader?.Name}\n{text}");
            b.Badge(badge,done);if(warning!=null)b.Warn(warning);
        }
        void Act(string id,string name,string description,int cost,int priority,string? reason,Action callback)=>
            b!.Offer(id,name,description,cost,reason,priority,()=>{callback();return description;});
        switch(s.Number)
        {
            case 391:
            {
                var author=Person("author");var artist=Person("artist");
                if(b==null)
                {
                    if(V("code")>0 && V("budget")>0 && author!=null && artist!=null)
                    {
                        Cool("budget");Add("work",2+grade);
                    }
                    break;
                }
                var team=People().OrderByDescending(x=>x.Happiness).Take(2).ToArray();
                int goal=V("scope")*5;
                Head("The independent press",$"{Name(author)} and {Name(artist)} · {(V("code")>0?GamingTitle(V("code")):"No production")} · work {V("work")}/{goal} · funded days {V("budget")} · releases {V("launches")}.",
                    "Ambitious on a shoestring",V("grand")>0,V("code")>0 && (author==null||artist==null||V("budget")==0 && V("work")<goal)?"Replace a missing creator or reduce scope.":null);
                Act("team","Form an indie team","Fund four days for two local creators.",4,7,team.Length<2?"Need two willing creators.":V("code")>0?"A title is in production.":null,()=>{
                    Set("code",GamingOriginal(n.Id,Day,V("launches")+1));Set("author",team[0].Id);Set("artist",team[1].Id);Set("budget",4);Set("work",0);Set("scope",2);
                });
                Act("edit","Cut a chapter","Reduce the target to five work at the expense of reach.",0,V("budget")==0?8:0,V("scope")!=2?"No spare chapters.":null,()=>Set("scope",1));
                Act("patron","Secure a patron","Hire two available creators and two more days. Share billing with the patron.",3,6,team.Length<2||V("code")==0||V("backed")==1?"Only one patron per title.":null,()=>{
                    Set("author",team[0].Id);Set("artist",team[1].Id);Set("backed",1);Add("budget",2);
                });
                Act("shelve","Shelve an unfinished game","Release the team without a title.",0,V("backed")==1&&(author==null||artist==null)?10:0,V("code")==0?"No active title.":null,()=>{Set("code",0);Set("scope",0);Set("backed",0);});
                Act("launch","Self publish","Send the finished title to the national collection.",1,10,V("code")==0||V("work")<goal?"Finish production first.":null,()=>{
                    Set("game"+V("launches")%6,V("code"));Add("launches");if(V("scope")==2 && V("backed")==0)Add("grand");
                    Minute(n,"Indie release",GamingTitle(V("code")),V("scope")+1-V("backed"));Set("code",0);Set("backed",0);Set("scope",0);
                });break;
            }
            case 392:
            {
                if(b==null){Cool("break");break;}
                var operatorSite=Site(V("lab"));
                var lab=Sites().Where(x=>x.Kind is B.School or B.University or B.ResearchInstitute).FirstOrDefault(SiteOperational);
                bool advanced=operatorSite!=null && SiteOperational(operatorSite);
                Head("The immersion trials",$"{(grade<3?"Mechanical environment":"Immersive simulation")} · lab #{operatorSite?.Id??0} · fidelity {V("fidelity")} · skill {V("skill")} · wear {V("wear")}/6 · wins {V("finals")}.",
                    "Immersive champion",V("elite")>0,V("wear")>=6?"The simulator is offline for repairs.":null);
                Act("rig","Install a simulator","Give the capital a basic training rig.",6,8,V("fidelity")!=0?"Simulator installed.":null,()=>Set("fidelity",1));
                Act("lab","Connect a training lab","Link a staffed school or research facility for advanced sessions.",4,8,V("fidelity")==0||lab==null||advanced?"Need an unlinked simulator and a staffed school or lab.":null,()=>{Set("lab",lab!.Id);Set("fidelity",2);});
                Act("train","Rehearse a trial","Train twice as fast in a linked lab.",2,6,V("fidelity")==0||V("wear")>=6||V("skill")>=12?"Require a working simulator and unfinished training.":null,()=>{Add("wear");Set("skill",Math.Min(12,V("skill")+(advanced?4:2)));});
                Act("final","Host a virtual final","Six skill wins an open trial. Eight wins a linked final.",2,V("skill")>=(advanced?8:6)?8:0,V("fidelity")==0||V("break")>0||V("wear")>=6?"Rest or repair the simulator.":null,()=>{
                    if(V("skill")>=(advanced?8:6)){Add("finals");if(advanced)Add("elite");}else Add("losses");Set("skill",0);Set("break",2);Add("wear");
                });
                Act("service","Realign the rig","Restore the worn simulator.",3,9,V("wear")<4?"Alignment is sound.":null,()=>Set("wear",0));break;
            }
            case 393:
            {
                if(b==null){if(V("turn")>0 && Day>V("due")){Set("turn",0);Add("abandoned");}break;}
                Head("The campaign table",$"Rules · {(V("variant")==1?"Common cause":V("variant")==2?"Rival houses":"Undecided")} · players {V("players")} · turn {V("turn")}/3 · supplies {V("supplies")} · next meeting by day {V("due")}.",
                    "Two ways to play",V("common")>0 && V("rival")>0,V("abandoned")>0?"A table dissolved. Complete another campaign to regain trust.":null);
                Act("rules","Write a ruleset","Alternate shared resources and a competitive bidding game.",3,V("variant")==0||V("common")>0&&V("rival")==0&&V("variant")==1?8:1,V("turn")>0?"Finish the campaign first.":null,()=>Set("variant",V("variant")==1?2:1));
                Act("gather","Invite the community","Seat up to four people. Their contributions set starting supplies.",1,7,V("variant")==0||V("turn")>0||People().Count<2?"Need rules, two players and a free table.":null,()=>{
                    int count=Math.Min(4,People().Count);Set("players",count);Set("supplies",count+V("reserveCounters"));Set("reserveCounters",0);
                    Set("hostA",People()[0].Id);Set("hostB",People()[1].Id);Set("turn",1);Set("due",Day+4);
                });
                Act("pool","Pool supplies","Donate two counters before the next meeting.",1,V("supplies")<2?9:0,V("turn")==0||V("supplies")>4?"Need a running campaign with room in the pool.":null,()=>Add("supplies",2));
                int cost=V("variant");
                Act("round","Play a round",$"Spend {cost} counters. Reconvene within four days.",0,8,V("turn")==0||V("supplies")<cost?"Open a table and pool enough counters.":null,()=>{
                    Add("supplies",-cost);Set("due",Day+4);if(V("turn")==3){Set("lastRules",cost);Add("campaigns");Add(cost==1?"common":"rival");Set("turn",0);Cool("abandoned");}else Add("turn");
                });break;
            }
            case 394:
            {
                if(b==null)break;
                var guest=State.Nations.FirstOrDefault(Partner);
                string Slot(int i)=>"qualifier"+i;
                int entries=V("entries");
                var candidates=People().Where(c=>!Enumerable.Range(0,entries).Any(i=>c.Id==V(Slot(i)))).OrderByDescending(c=>c.Experience).ThenBy(c=>c.Id).ToList();
                var player=candidates.FirstOrDefault();
                int abroad=V("guest");
                bool away=abroad>0 && State.Nations.Any(x=>x.Id+1==abroad && Partner(x));
                bool valid=Enumerable.Range(0,entries).All(i=>Person(Slot(i))!=null);
                Head("The knockout draw",$"Qualifiers {entries}/4 · visiting nation {(abroad>0?(abroad-1).ToString():"none")} · champion {Name(Person("winner"))} · draws {V("brackets")}.",
                    "International champion",V("international")>0,!valid||abroad>0&&!away?"A qualifier withdrew. Reopen the field.":null);
                Act("entries","Open qualifying","Clear the draw and invite the strongest available players.",4,!valid||abroad>0&&!away?9:6,V("open")>0&&valid&&(abroad==0||away)?"A draw is open.":null,()=>{Set("open",1);Set("guest",0);Set("entries",0);});
                Act("seed","Seed a qualifier","Admit "+Name(player)+" on experience.",1,7,V("open")==0||entries>=4||player==null?"Open a draw with an available competitor.":null,()=>{Set(Slot(entries),player!.Id);Add("entries");});
                Act("invite","Invite overseas teams","Add a guest exhibition final with a peaceful partner.",3,8,V("open")==0||abroad>0||guest==null?"Need an open draw and an eligible foreign nation.":null,()=>Set("guest",guest!.Id+1));
                Act("draw","Resolve the bracket","Play two semifinals and a final. Experience and current fatigue count.",3,9,entries!=4||!valid||abroad>0&&!away?"Qualify four active competitors and confirm invitations.":null,()=>{
                    int Strength(int id){var c=State.Citizens[id];return (int)(c.Experience-c.Fatigue/4)+RandomInt(id*173+Day,15);}
                    int Better(int a,int z)=>Strength(a)>=Strength(z)?a:z;
                    int left=Better(V(Slot(0)),V(Slot(1))),right=Better(V(Slot(2)),V(Slot(3))),winner=Better(left,right);
                    Set("runnerUp",winner==left?right:left);Set("visitingTeam",away?abroad:0);
                    Set("winner",winner);Add("brackets");if(away && Strength(winner)>=abroad%9)Add("international");
                    Set("open",0);Set("entries",0);Set("guest",0);Minute(n,"Tournament champion",Name(State.Citizens[winner]),2);
                });break;
            }
            case 395:
            {
                var coach=Person("coach");var pupil=Person("pupil");
                if(b==null)
                {
                    if(V("days")>0)
                    {
                        if(coach==null||pupil==null){Set("days",0);Add("missed");break;}
                        Cool("days");Add(V("role")==1?"strategy":"execution",2+grade);
                    }
                    break;
                }
                var staff=People().OrderByDescending(c=>c.Experience).ThenBy(c=>c.Id).Take(2).ToArray();
                Head("The coaching exchange",$"{Name(coach)} trains {Name(pupil)} · strategy {V("strategy")} · execution {V("execution")} · sessions left {V("days")} · graduates {V("graduates")}.",
                    "Three complete players",V("graduates")>=3,V("missed")>0?"Rebuild the training pair after a withdrawal.":null);
                Act("coach","Recruit a coach","Match the most experienced available citizen with a student.",5,9,staff.Length<2||coach!=null&&pupil!=null?"Need two available people and an opening.":null,()=>{
                    Set("coach",staff[0].Id);Set("pupil",staff[1].Id);Set("strategy",0);Set("execution",0);Set("missed",0);
                });
                foreach(int k in new[]{1,2})
                    Act("discipline"+k,k==1?"Coach strategy":"Coach execution","Assign two one-on-one sessions.",2,V(k==1?"strategy":"execution")<4?7:0,coach==null||pupil==null||V("days")>0?"Need both participants and a free instructor.":null,()=>{Set("days",2);Set("role",k);});
                Act("graduate","Promote to competition","Four points per skill. The student earns career experience.",1,10,pupil==null||V("strategy")<4||V("execution")<4||V("days")>0?"Finish both disciplines.":null,()=>{
                    pupil!.Experience=Math.Min(100,pupil.Experience+2);Set("alumnus",pupil.Id);Set("pupil",0);Add("graduates");
                });break;
            }
            case 396:
            {
                int season=(Day-1)/6+1;
                if(b==null){if(V("booked")!=0&&V("booked")<season){Set("booked",0);Add("missed");}break;}
                int visitors=State.Nations.Count(Partner);
                Head("The seasonal expo",$"Season {season} · exhibits {V("booths")}/4 · announcements {V("news")} · overseas partners {visitors} · attendance {V("audience")}.",
                    "A world premiere",V("international")>0,V("missed")>0?"An unused venue booking has expired.":null);
                Act("hall","Book a venue","Reserve the hall for this season. Each booking expires at season end.",5,DaysToNextSeason>=3?8:0,V("booked")>0||V("last")==season?"One booking per season.":null,()=>{
                    Set("booked",season);Set("booths",0);Set("news",0);Set("invite",0);
                });
                Act("exhibit","Open two exhibition booths","Add eight local guests.",2,8,V("booked")==0||V("booths")==4?"Book a venue with space.":null,()=>Add("booths",2));
                Act("announce","Announce a new title","Draw an audience for an original game.",2,6,V("booked")==0||V("news")>0?"One announcement per convention.":null,()=>{
                    Set("news",GamingOriginal(n.Id,Day,season));Minute(n,"Premiere",GamingTitle(V("news")),1);
                });
                Act("invite","Send foreign invitations","Welcome up to six partner delegations.",2,6,V("booked")==0||visitors==0||V("invite")>0?"Need a hall and peaceful foreign contacts.":null,()=>Set("invite",1));
                Act("expo","Open the doors","Collect attendance and release the venue.",1,DaysToNextSeason==1?10:5,V("booked")==0||V("booths")==0?"Arrange exhibits first.":null,()=>{
                    int guests=Math.Min(6,visitors)*V("invite");Set("audience",V("booths")*4+guests*3+(V("news")>0?6:0));
                    if(guests>0 && V("news")>0)Add("international");Set("booked",0);Set("last",season);Add("conventions");Cool("missed");
                });break;
            }
            case 397:
            {
                if(b==null){if(V("item")>0)Cool("condition");break;}
                bool Held(int code)=>code>0&&Enumerable.Range(0,6).Any(k=>V("archive"+k)==code);
                int copy=0;
                foreach(var nation in State.Nations)
                {
                    if(nation.Seat.Number is not (382 or 390 or 391) || !Partner(nation))continue;
                    for(int i=0;i<6;i++)
                    {
                        int code=nation.Seat.Read("game"+i);
                        if(code!=0&&!Held(code)){copy=code;break;}
                    }
                    if(copy!=0)break;
                }
                int local=V("original");
                string collection=string.Join(", ",Enumerable.Range(0,6).Select(k=>V("archive"+k)).Where(code=>code!=0).Select(GamingTitle));
                Head("The playable archive",$"Current item {GamingTitle(V("item"))} · condition {V("condition")}/6 · restored {V("restored")}\n{collection}",
                    "Six playable originals",V("restored")>=6,V("item")>0&&V("condition")==0?"Fragile media require reconstruction.":null);
                Act("vault","Establish an archive","Open the vault and register a local game created today.",5,9,V("vault")==1?"Archive open.":null,()=>{Set("vault",1);Set("original",GamingOriginal(n.Id,Day,1));Set("year",Day);});
                Act("local","Record a community game","Register another original. Only past works may be restored.",1,5,V("vault")==0||local>0 && !Held(local)?"Restore the previous local work first.":null,()=>{Set("original",GamingOriginal(n.Id,Day,V("restored")+1));Set("year",Day);});
                bool foreign=copy>0;
                Act("collect","Acquire "+GamingTitle(foreign?copy:local),"Borrow a released original from a partner or retrieve a local record.",2,7,V("vault")==0||V("item")>0||!foreign&&(local==0||V("year")>=Day||Held(local))?"Need an older, unarchived original and a free desk.":null,()=>{
                    Set("item",foreign?copy:local);Set("condition",4);Set("verified",0);
                });
                Act("inspect","Reconstruct the game","Compare the recovered game to its registered title.",V("condition")==0?5:2,8,V("item")==0||V("verified")>0&&V("condition")>0?"Need unverified or damaged media.":null,()=>{Set("verified",1);Set("condition",6);});
                Act("archive","Deposit a playable copy","Keep the six most recent recoveries on display.",1,10,V("verified")==0||V("condition")==0?"Inspect the media before accession.":null,()=>{
                    Set("archive"+V("restored")%6,V("item"));Minute(n,"Recovered game",GamingTitle(V("item")),2);Add("restored");Set("item",0);Set("condition",0);Set("verified",0);
                });break;
            }
            case 398:
            {
                if(b==null)
                {
                    if(V("selected")>0 && Day>V("due")){Set("selected",0);Add("expired");}
                    break;
                }
                int kind=V("selected");B type=kind==1?B.House:B.Farm;
                var complete=kind==0?null:Sites().FirstOrDefault(x=>x.Kind==type && x.Id>=V("first"));
                var proposer=People().MaxBy(c=>c.Happiness);
                Head("Community build challenge",$"Sponsor {Name(Person("designer"))} · {(kind==0?"No brief":type+" by day "+V("due"))} · completed {V("challenges")}.",
                    "Homes and gardens",V("houses")>0 && V("farms")>0,V("expired")>0?"The build deadline has passed. Start a fresh challenge.":null);
                Act("brief","Issue a building brief","A volunteer proposes a new home or farm. Existing buildings do not count.",3,7,proposer==null||kind>0?"Find a volunteer and finish the active commission.":null,()=>{
                    Set("designer",proposer!.Id);Set("selected",1+(proposer.Id+V("challenges"))%2);Set("first",State.NextId);Set("due",Day+12);Set("altered",0);
                });
                Act("amend","Revise the brief","Swap housing and farming once. Restart the eligibility window.",1,0,kind==0||V("altered")>0?"One revision per brief.":null,()=>{Set("selected",3-kind);Set("first",State.NextId);Set("altered",1);});
                Act("judge","Judge the build",$"Inspect the new {type} #{complete?.Id??0}.",2,10,complete==null?"Complete a new building of the requested kind.":null,()=>{
                    Add(kind==1?"houses":"farms");Set("selected",0);Add("challenges");Cool("expired");Set("winner",complete!.Id);Set("winnerDesigner",V("designer"));
                });break;
            }
            case 399:
            {
                if(b==null){Cool("term");if(V("term")==0)Set("active",0);break;}
                var author=People().FirstOrDefault();var reviewer=People().FirstOrDefault(c=>c.Id!=V("author"));
                Head("The community rules desk",$"Author {Name(Person("author"))} · reviewer {Name(Person("reviewer"))} · active {(V("active")==1?"Fast builds":V("active")==2?"Shared learning":"Standard")} · {V("term")} days left.",
                    "Both house rules tested",V("fast")>0 && V("learn")>0);
                Act("proposal","Solicit proposals","Ask a citizen to contribute experimental rules.",3,8,V("author")>0&&Person("author")!=null||author==null||V("active")>0?"Need a vacant desk and willing author.":null,()=>{Set("author",author!.Id);Set("reviewer",0);});
                Act("peer","Request peer review","Ask a different citizen to test compatibility.",1,8,Person("author")==null||Person("reviewer")!=null||reviewer==null?"Need an author and a second contributor.":null,()=>Set("reviewer",reviewer!.Id));
                for(int i=1;i<=2;i++)
                {
                    int mode=i;
                    Act("mod"+i,i==1?"Enable fast builds":"Enable shared learning",i==1?"Faster construction at the expense of research.":"Faster research at the expense of construction.",2,i==1?6:7,Person("reviewer")==null||Person("author")==null?"Obtain independent review.":null,()=>{
                        Set("creator",V("author"));Set("tester",V("reviewer"));Set("active",mode);Set("term",8);Add("adoptions");Add(mode==1?"fast":"learn");Set("author",0);Set("reviewer",0);
                    });
                }
                Act("revert","Restore standard rules","Remove the variation before expiry.",0,0,V("active")==0?"Standard rules are active.":null,()=>{Set("active",0);Set("term",0);});break;
            }
            case 400:
            {
                int season=(Day-1)/6+1;
                var first=Person("first");var second=Person("second");
                if(b==null)
                {
                    if(V("season")>0&&V("season")<season)
                    {
                        if(first!=null && second!=null && V("played")>0)
                        {
                            var leader=V("rating1")>=V("rating2")?first:second;
                            Set("champion",leader.Id);leader.Happiness=Math.Min(100,leader.Happiness+5);
                            Add("seasons");Add("prestige",Math.Abs(V("rating1")-V("rating2"))/10);
                            Minute(n,"Ladder champion",leader.PersonalName,2);
                        }
                        Set("season",season);Set("played",0);
                        foreach(string key in new[]{"rating1","rating2"})Set(key,1000+(V(key)-1000)/2);
                    }
                    break;
                }
                var entrants=People().Take(2).ToArray();
                Head("The seasonal ladder",$"{Name(first)} {V("rating1")} · {Name(second)} {V("rating2")} · {DaysToNextSeason} days to reset · champion {Name(Person("champion"))} · prestige {V("prestige")}.",
                    "Three seasons ranked",V("seasons")>=3);
                Act("ladder","Open ranked play","Enter two local competitors with equal ratings.",4,8,entrants.Length<2||first!=null&&second!=null?"Requires two players and an unfilled ladder.":null,()=>{
                    Set("first",entrants[0].Id);Set("second",entrants[1].Id);Set("rating1",1000);Set("rating2",1000);Set("season",season);Set("played",0);
                });
                foreach(int i in new[]{1,2})
                    Act("match"+i,i==1?"Play rapid":"Play strategy",i==1?"Fresh players have an edge.":"Experience matters more.",1,i==1?6:7,first==null||second==null?"Fill both ladder places.":null,()=>{
                        int Score(Citizen c)=>RandomInt(c.Id*79+Day*7+i,40)+(int)(i==1?-c.Fatigue:c.Experience);
                        bool win=Score(first!)>=Score(second!);
                        int gap=V("rating1")-V("rating2");
                        int change=Math.Clamp(20-(win?gap:-gap)/20,3,36)*(win?1:-1);
                        Set("rating1",Math.Clamp(V("rating1")+change,100,1900));Set("rating2",2000-V("rating1"));Add("played");
                    });break;
            }
        }
    }
}

internal static class SeatGamesRules
{
    internal static void Validate(SeatState s)
    {
        SeatCulturalWork.Validate(s);
        int V(string key)=>s.Read(key);
        bool ok=s.Accounts.Values.All(x=>x>=0) && (s.Number switch
        {
            391=>V("scope")<=2&&V("budget")<=6&&V("backed")<=1&&(V("author")==0||V("author")!=V("artist")),
            392=>V("fidelity")<=2&&V("wear")<=6&&V("skill")<=12,
            393=>V("variant")<=2&&V("players")<=4&&V("turn")<=3&&V("supplies")<=6,
            394=>V("entries")<=4&&V("guest")<=WorldSettings.MaximumNations&&Enumerable.Range(0,V("entries")).Select(i=>V("qualifier"+i)).Where(x=>x>0).Distinct().Count()==V("entries"),
            395=>V("days")<=2&&V("role")<=2&&(V("coach")==0||V("coach")!=V("pupil")),
            396=>V("invite")<=1&&V("booths")<=4&&V("audience")<=40,
            397=>V("verified")<=1&&V("condition")<=6&&V("vault")<=1,
            398=>V("selected")<=2&&V("altered")<=1,
            399=>V("active")<=2&&V("term")<=8&&(V("author")==0||V("author")!=V("reviewer")),
            400=>V("first")==0&&V("second")==0||V("first")!=V("second")&&V("rating1")+V("rating2")==2000&&V("rating1") is >=100 and <=1900,
            _=>false
        });
        if(!ok)throw new InvalidDataException("Invalid competition record.");
    }
}

public sealed partial class NationPolicy
{
    private static void GamesEffects(SeatState s,Action<E,float> change)
    {
        int V(string key)=>s.Read(key);
        switch(s.Number)
        {
            case 391:change(E.Trade,.04f*Math.Min(4,V("launches")));break;
            case 392:change(E.Training,.025f*Math.Clamp(V("finals")-V("losses"),-5,6));break;
            case 393:change(E.Happiness,Math.Clamp(V("campaigns")-V("abandoned"),-5,5));break;
            case 394:change(E.Influence,.03f*Math.Min(5,V("brackets")+V("international")));break;
            case 395:change(E.Research,.025f*Math.Min(6,V("graduates")));break;
            case 396:change(E.Trade,.004f*V("audience"));break;
            case 397:change(E.Research,.02f*Math.Min(6,V("restored")));break;
            case 398:change(E.Construction,.03f*Math.Clamp(V("challenges")-V("expired"),-4,5));break;
            case 399:if(V("active")>0){change(E.Construction,V("active")==1?.15f:-.10f);change(E.Research,V("active")==2?.15f:-.10f);}break;
            case 400:change(E.Influence,.01f*Math.Min(14,V("prestige")));break;
        }
    }
}
