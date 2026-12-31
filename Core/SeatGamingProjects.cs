namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class CulturalWork
    {
        internal void Gaming()
        {
            if(board==null){ReviewGaming(FinalReview());return;}
            int releases=V("releases"),title=releases>0?V("game"+((releases-1)%6)):0;
            switch(S.Number)
            {
                case 382:
                    var player=People().FirstOrDefault(c=>c.Id!=V("lastAuthor"));
                    Propose("revision","Open a community test",$"Invite {player?.PersonalName} to test {GamingTitle(title)} with its original designer. Two days of work cost both participants eight fatigue. A published revision earns Commerce support.",2,14,
                        title!=0 && player!=null && Citizen(V("lastAuthor"))!=null,"Release a title and retain a designer and independent player.",
                        2,V("lastAuthor"),player?.Id??0,releases,title);
                    break;
                case 383:
                    int junior=V("trainee"),senior=V("pro0");
                    Propose("scrimmage","Arrange a mentor match","A signed player coaches the current trainee for two days. Each spends ten fatigue. The trainee gains one point in both disciplines and the mentor earns experience.",2,16,
                        V("count")>0 && Citizen(junior)!=null && Citizen(senior)!=null && junior!=senior && (V("aim")<4 || V("pair")<4),
                        "Sign a professional and recruit an unfinished trainee.",2,senior,junior,junior,incompatible:["aim","pair","promote"]);
                    break;
                case 384:
                    Propose("intermission","Schedule two quiet days","Keep the same creator pair off air after a joint show. Clear repeat viewers, reduce fatigue and gain two trust. An unscheduled broadcast ends the break.",1,V("noise")>2?17:0,
                        V("joint")>0 && V("noise")>0 && Citizen(V("first"))!=null && Citizen(V("second"))!=null,
                        "Complete a joint broadcast with both creators still available.",2,V("first"),V("second"),V("joint"),V("solo"),incompatible:["joint","solo"]);
                    break;
                case 385:
                    Propose("rematch","Verify a repeat pace",$"Produce {4+Grade} new timber across two days after a finish, with at least two food each day. A verified repeat grants two practice days for the next run.",1,
                        n.Production[(int)Resource.Food]>=2?14:0,V("run")==0 && V("practice")==0,"Finish a run before buying extra practice.",2,4+Grade,0,V("finishes"),incompatible:["clock","relay","practice"]);
                    break;
                case 386:
                    int high=V("upper"),low=V("lower");
                    Propose("wildcard","Stage a challenger showcase",$"Keep both selected finalists for two days before the playoff. A rested challenger earns {4+Grade} extra training up to 30. The actual playoff remains decisive.",2,
                        V("bonus"+high)<20?17:0,V("round")==2 && high>=2 && V("bonus"+high)<30,"Complete the fixtures and leave room for further training.",
                        2,V("side"+low),V("side"+high),V("seasons")+1,high,incompatible:["camp","playoff"]);
                    break;
                case 387:
                    var analyst=People().FirstOrDefault();
                    int choice=V("doctrine");
                    string field=choice switch{1=>"provide two food daily",2=>"keep the analyst below 50 fatigue",_=>"maintain a capital hall at 90% integrity"};
                    Propose("exercise","Test the winning doctrine",$"Retain {analyst?.PersonalName} and {field} for two days. Extend the current doctrine and its trade-off by two days.",2,15,
                        V("duration")>2 && choice!=0 && analyst!=null,"Win a strategy challenge and retain at least three active days.",
                        2,choice,analyst?.Id??0,V("studies"),incompatible:["study"]);
                    break;
                case 388:
                    var marshal=People().FirstOrDefault();
                    Propose("rotation","Rotate the arcade floor",$"Commit one local wood and {marshal?.PersonalName} to separate entrance lines for two days. Close admissions to clear congestion and remove one wear.",1,
                        V("crowd")>0?14:0,V("games")==2 && V("wear")>0 && Site(V("venue"))!=null && marshal!=null && Nearby(Resource.Wood,1),
                        "Use both attractions, retain a host and commit one timber.",2,V("venue"),marshal?.Id??0,V("sessions"),
                        commit:()=>Spend(Resource.Wood,1),incompatible:["session","service"]);
                    break;
                case 389:
                    var technician=People().FirstOrDefault();
                    Propose("thermal","Run an endurance test","Commit a stone test block. Keep the shipped generation and technician available for two days at no more than two heat. Success cools the bench and earns Industry support.",1,15,
                        V("shipped")!=0 && V("heat")<=2 && technician!=null && Nearby(Resource.Stone,1),"Ship a model, cool the bench and retain one stone.",
                        2,V("shipped"),technician?.Id??0,V("generations"),commit:()=>Spend(Resource.Stone,1),incompatible:["batch"]);
                    break;
                case 390:
                    int fee=V("imprint")==2?4:2;
                    Propose("reprint","License a second edition",$"Keep the original author available for two production days. Pay {fee} gold from this fee to the author of {GamingTitle(title)}. A second edition never counts as a new title.",fee,13,
                        Citizen(V("previous"))!=null && V("imprint")>0 && title>0,"Complete a publication agreement and retain the author.",
                        2,V("previous"),title,releases,fee);
                    break;
            }
        }
        void ReviewGaming(bool last)
        {
            switch(S.Number)
            {
                case 382:
                    if(Citizen(A) is not {} author || Citizen(B) is not {} player || author.Fatigue>=75 || player.Fatigue>=75)
                    {End(false,"A participant became unavailable or exhausted.");break;}
                    Exert(author,4);Exert(player,4);
                    if(last)
                    {
                        Publish(GamingTitle(C),"Community-tested revision by "+author.PersonalName,n.Capital,A);
                        Support(PoliticalInterest.Commerce,3+Grade);Cheer(player,3);
                        End(true,"The original catalogue entry now has a community-tested edition.",2);
                    }
                    break;
                case 383:
                    if(V("trainee")!=B || !Enumerable.Range(0,V("count")).Any(i=>V("pro"+i)==A) || Citizen(A) is not {} mentor ||
                        Citizen(B) is not {} pupil || Math.Max(mentor.Fatigue,pupil.Fatigue)>=65)
                    {End(false,"The mentor match ended. Rest the players before further training.");break;}
                    Exert(mentor,5);Exert(pupil,5);
                    if(last)
                    {
                        Set("aim",Math.Min(4,V("aim")+1));Set("pair",Math.Min(4,V("pair")+1));mentor.Experience=Math.Min(100,mentor.Experience+1);
                        End(true,"The trainee worked on both disciplines under a signed player.");
                    }
                    break;
                case 384:
                    if(Citizen(A) is not {} first || Citizen(B) is not {} second || V("first")!=A || V("second")!=B || V("joint")!=V("encoreSource") || V("solo")!=C)
                        End(false,"The partnership or programme changed before the break ended.");
                    else if(last){Set("noise",0);Exert(first,-8);Exert(second,-8);End(true,"The collaboration can reconvene with a rested audience.",2);}
                    break;
                case 385:
                    if(V("run")!=0 || n.Production[(int)Resource.Food]<2)
                    {End(false,"The repeat lacked simultaneous food production or a separate run began.");break;}
                    Set("encoreC",Math.Min(A,C+(int)Math.Clamp(n.Production[(int)Resource.Wood],0,50)));
                    if(last)
                    {
                        if(C>=A)Set("practice",2);
                        End(C>=A,C>=A?"Verified pace earned two practice days.":"Timber output was below the verified target.");
                    }
                    break;
                case 386:
                    if(V("round")!=2 || V("side"+C)!=B || V("side"+V("lower"))!=A || Citizen(A)==null || Citizen(B) is not {} contender || contender.Fatigue>=65)
                        End(false,"The bracket changed or a finalist withdrew.");
                    else if(last)
                    {
                        Set("bonus"+C,Math.Min(30,V("bonus"+C)+4+Grade));Exert(contender,5);
                        End(true,"Challenger training completed. Settle promotion in the playoff.");
                    }
                    break;
                case 387:
                    if(V("duration")==0 || V("doctrine")!=A || Citizen(B) is not {} analyst ||
                        A==1 && n.Production[(int)Resource.Food]<2 || A==2 && analyst.Fatigue>=50 ||
                        A==3 && (sim.SitesForTemple(n) is not {} hall || hall.Health<.9f*sim.MaxStructureHealth(hall)))
                        End(false,"The current doctrine failed its field requirement.");
                    else if(last){Set("duration",Math.Min(9,V("duration")+2));End(true,"The exercise extended the active doctrine.",2);}
                    break;
                case 388:
                    if(Site(A)==null || Citizen(B)==null || V("venue")!=A || V("sessions")!=V("encoreSource"))
                        End(false,"Admissions resumed or the hall lost its marshal.");
                    else if(last){Set("crowd",0);Set("wear",Math.Max(0,V("wear")-1));End(true,"The entrance lines reopened safely.");}
                    break;
                case 389:
                    if(V("shipped")!=A || V("generations")!=V("encoreSource") || Citizen(B)==null || V("heat")>2)
                        End(false,"The test exceeded heat limits or the equipment changed.",-1);
                    else if(last){Set("heat",0);Support(PoliticalInterest.Industry,4+Grade);End(true,"Endurance verified on the shipped generation.");}
                    break;
                case 390:
                    if(Citizen(A) is not {} developer)End(false,"The licence lapsed. Preparation used the fee.");
                    else if(last)
                    {
                        developer.Wealth+=C;Publish(GamingTitle(B),"Second edition licensed by "+developer.PersonalName,n.Capital,A);
                        End(true,$"{developer.PersonalName} received {C} gold for the new edition.",2);
                    }
                    break;
            }
        }
    }
}
