namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class CulturalWork
    {
        internal void Games()
        {
            if(board==null){ReviewGames(FinalReview());return;}
            switch(S.Number)
            {
                case 391:
                    Propose("sprint","Pair the creators","Earn one extra work on each of two funded days. Both creators take eight fatigue daily. Keep the full scope and avoid patronage until delivery.",1,
                        V("work")+V("budget")*(2+Grade)<10?12:0,V("scope")==2 && V("backed")==0 && V("budget")>=2 &&
                        Citizen(V("author")) is {Fatigue:<57} && Citizen(V("artist")) is {Fatigue:<57},
                        "Need two rested creators, two funded days and an independent full game.",2,V("author"),V("artist"),V("code"),V("code"),
                        incompatible:["patron","edit","launch","shelve"]);
                    break;
                case 392:
                    var tutor=People().FirstOrDefault(x=>x.Fatigue<60);
                    Propose("labbook","Measure simulator response",$"Let {tutor?.PersonalName} observe a two-day rehearsal. Gain {V("fidelity")+1} skill and one wear. Linked rigs need a working lab.",1,9,
                        V("wear")<=4 && V("skill") is >=2 and <=8 && tutor!=null && (V("fidelity")==1 || Site(V("lab")) is {} lab && sim.SiteOperational(lab)),
                        "Train first. Keep wear below five and retain a rested instructor.",2,V("fidelity"),tutor?.Id??0,V("finals")+V("losses")+1,V("lab"),
                        incompatible:["lab","train","final"]);
                    break;
                case 393:
                    Propose("house","Write a house supplement","Keep the last two hosts together for two days before changing rules. Carry one common or two rival counters into the next campaign.",1,10,
                        V("turn")==0 && Citizen(V("hostA"))!=null && Citizen(V("hostB"))!=null && V("variant")==V("lastRules"),
                        "Finish a campaign and retain its rules and hosts.",2,V("hostA"),V("hostB"),V("campaigns"),V("variant"),incompatible:["gather","rules"]);
                    break;
                case 394:
                    int guest=V("visitingTeam");
                    Propose("friendly","Offer a return exhibition","The finalists share the stage for two days. The runner-up gains morale, both take effort and a returning delegation improves relations.",2,10,
                        Citizen(V("winner"))!=null && Citizen(V("runnerUp"))!=null && (guest==0 || Partner(guest-1)),
                        "Retain both finalists and any participating foreign delegation.",2,V("winner"),V("runnerUp"),V("brackets"),guest);
                    break;
                case 395:
                    Propose("tutor","Hire the graduate","Commission a two-day teaching placement alongside the original coach. Both gain experience and the graduate earns two gold.",2,12,
                        Citizen(V("coach"))!=null && Citizen(V("alumnus"))!=null && V("coach")!=V("alumnus") && V("days")==0,
                        "Retain a graduate and the coach between courses.",2,V("coach"),V("alumnus"),V("graduates"),incompatible:["coach","discipline1","discipline2"]);
                    break;
                case 396:
                    var editor=People().FirstOrDefault();
                    Propose("edition","Print the convention report",$"Commit one timber and an editor to {GamingTitle(V("news"))}. Keep the editor for two days. Attendance determines Commerce support.",1,10,
                        V("news")>0 && V("booked")==0 && editor!=null && Nearby(Resource.Wood,1),
                        "Host a premiere and retain an editor and local timber.",2,editor?.Id??0,V("news"),V("conventions"),V("audience"),()=>Spend(Resource.Wood,1));
                    break;
                case 397:
                    int copy=V("archive"+Math.Max(0,V("restored")-1)%6);
                    var custodian=People().FirstOrDefault();
                    Propose("reading","Arrange a public playtest",$"Keep {GamingTitle(copy)} on display and its custodian available for two days. Earn Scholarship support and a historical entry.",2,11,
                        copy>0 && custodian!=null,"Restore a playable work and retain a custodian.",2,custodian?.Id??0,copy,V("restored"));
                    break;
                case 398:
                    Propose("plaque","Inspect the winning build","Retain the winning home or farm at 90% integrity or higher and the original designer for two days. The designer gains experience and regional support.",1,12,
                        Site(V("winner"))!=null && Citizen(V("winnerDesigner"))!=null,"Judge a completed building and retain its volunteer designer.",
                        2,V("winner"),V("winnerDesigner"),V("challenges"));
                    break;
                case 399:
                    Propose("monitor","Evaluate the house rule","Keep the contributor and reviewer working for two days. Both gain fatigue. Extend the rule and its trade-off by two days unless you revert.",1,12,
                        V("term")>=3 && Citizen(V("creator"))!=null && Citizen(V("tester"))!=null,
                        "Retain two contributors and at least three active days.",2,V("creator"),V("tester"),V("adoptions"),V("active"));
                    break;
                case 400:
                    int top=V("champion"),other=top==V("first")?V("second"):V("first");
                    Propose("defence","Defend the ladder title","Play two more matches in three days against the same challenger before reset. A close result within 60 rating earns three prestige, otherwise one.",1,11,
                        sim.DaysToNextSeason>3 && (top==V("first") || top==V("second")) && Citizen(top)!=null && Citizen(other)!=null,
                        "Keep both entrants and the last champion early in a new season.",3,top,other,V("seasons"),V("played"));
                    break;
            }
        }
        void ReviewGames(bool last)
        {
            switch(S.Number)
            {
                case 391:
                    if(V("code")!=C || V("scope")!=2 || V("backed")>0 || Citizen(A) is not {} designer ||
                        Citizen(B) is not {} artist || Math.Max(designer.Fatigue,artist.Fatigue)>=65)
                    {End(false,"Independent collaboration ended early.");break;}
                    Exert(designer,8);Exert(artist,8);S.Add("work",1);
                    if(last)End(true,"The two creators gained two work without a patron.");
                    break;
                case 392:
                    if(V("fidelity")!=A || V("wear")>=6 || V("skill")==0 || Citizen(B) is not {} tutor || tutor.Fatigue>=65 ||
                        A==2 && (V("lab")!=C || Site(C) is not {} lab || !sim.SiteOperational(lab)))
                        End(false,"The training environment changed before calibration.");
                    else if(last)
                    {
                        Set("skill",Math.Min(12,V("skill")+A+1));S.Add("wear",1);Exert(tutor,6);
                        End(true,"The calibrated trial added skill and wear.");
                    }
                    break;
                case 393:
                    if(V("turn")!=0 || V("variant")!=C || Citizen(A)==null || Citizen(B)==null)
                        End(false,"Table preparations interrupted the rules meeting.");
                    else if(last){Set("reserveCounters",C);End(true,$"The next table starts with {C} additional counters.");}
                    break;
                case 394:
                    if(Citizen(A) is not {} winner || Citizen(B) is not {} runner || C>0 && !Partner(C-1))
                        End(false,"The finalists or delegation could no longer attend.");
                    else if(last)
                    {
                        Cheer(runner,6);Exert(winner,6);Exert(runner,6);
                        if(C>0)sim.ChangeRelation(C-1,n.Id,2,0,"Return exhibition");
                        End(true,"The finalists closed the draw with a friendly exhibition.",2);
                    }
                    break;
                case 395:
                    if(Citizen(A) is not {} coach || Citizen(B) is not {} tutorPlayer || V("coach")!=A || V("days")>0 || V("pupil")!=0)
                        End(false,"Placement interrupted. Preparation absorbed the teaching fee.");
                    else if(last)
                    {
                        tutorPlayer.Wealth+=2;tutorPlayer.Experience=Math.Min(100,tutorPlayer.Experience+2);coach.Experience=Math.Min(100,coach.Experience+1);
                        End(true,"The graduate was paid for teaching.",1);
                    }
                    break;
                case 396:
                    if(Citizen(A)==null)End(false,"The editor withdrew before printing.");
                    else if(last)
                    {
                        Publish(GamingTitle(B),$"Convention report for {C} visitors.",n.Capital,A);
                        Support(PoliticalInterest.Commerce,1+C/6);End(true,"The print run reached local merchants.");
                    }
                    break;
                case 397:
                    if(Citizen(A)==null || !Enumerable.Range(0,6).Any(i=>V("archive"+i)==B))End(false,"The work or custodian left the collection.");
                    else if(last)
                    {
                        Publish(GamingTitle(B),"Public archive playtest",n.Capital,A);Support(PoliticalInterest.Scholarship,3+Grade);
                        End(true,"The restored work was demonstrated without adding another copy.");
                    }
                    break;
                case 398:
                    if(Site(A) is not {} work || work.Health<.9f*sim.MaxStructureHealth(work) || Citizen(B) is not {} builder)
                        End(false,"The inspection lost its designer or the build failed the integrity test.");
                    else if(last)
                    {
                        builder.Experience=Math.Min(100,builder.Experience+2);Support(PoliticalInterest.Regional,4);
                        End(true,$"{builder.PersonalName} earned recognition for the {work.Kind}.");
                    }
                    break;
                case 399:
                    if(V("active")!=C || Citizen(A) is not {} creator || Citizen(B) is not {} tester)
                    {End(false,"The rule or a contributor was withdrawn.");break;}
                    Exert(creator,4);Exert(tester,4);
                    if(last){Set("term",Math.Min(8,V("term")+2));End(true,"The experimental rule has been renewed.",1);}
                    break;
                case 400:
                    if(V("seasons")!=V("encoreSource") || Citizen(A)==null || Citizen(B)==null)
                        End(false,"The title defence did not survive the season or player withdrawal.");
                    else if(last)
                    {
                        bool met=V("played")>=C+2;
                        if(met)S.Add("prestige",Math.Abs(V("rating1")-V("rating2"))<=60?3:1);
                        End(met,met?"Two matches settled the championship exhibition.":"Too few matches for the announced defence.",met?1:-1);
                    }
                    break;
            }
        }
    }
}
