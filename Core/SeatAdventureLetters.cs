namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void PersonalAppeal(Nation n,SeatBoard board)
    {
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        void Offer(string id,string name,string detail,int gold,int score,string? hold,Action apply)=>
            board.Offer(id,name,detail,gold,hold,score,()=>{apply();return detail;});
        switch(s.Number)
        {
            case 660:
            {
                var volunteer=ScienceFellow(n,V("responder"));
                if(volunteer==null)
                {
                    var neighbor=Trials(n).FirstOrDefault(c=>c.Id!=n.Leader?.Citizen && ScienceWilling(c));
                    Offer("watch","Recruit a relief volunteer",$"Pay {neighbor?.PersonalName??"a willing resident"} two gold to stand by. On the next injury case they can provide eight additional health. No emergency is counted for preparation.",2,38,
                        neighbor==null || V("relief")>0?"Requires a willing civilian before a new call.":null,()=>{
                            s.Set("responder",neighbor!.Id);neighbor.Wealth+=Policy(n.Id).ActionGold("watch",2);
                        });
                }
                if(V("rescues")>V("visits") && V("relief")==0 && Competitor(n,V("case")) is {} claimant)
                    Offer("aftercare","Visit a recovered citizen",$"{claimant.PersonalName} receives one household gold and rests up to 18 fatigue. This is a follow-up and earns no new rescue.",1,36,
                        V("recoveredCase")!=claimant.Id?"Wait for the current claimant to recover.":null,()=>{
                            claimant.Fatigue=Math.Max(0,claimant.Fatigue-18);claimant.Wealth+=1;s.Set("visits",V("rescues"));
                        });
                break;
            }
            case 661:
                Offer("truce","Set aside the mask","Relinquish eight notoriety for two authority and three foreign standing. Hold no further public challenge for three days.",0,
                    V("infamy")>=75?84:0,V("infamy")<8 || V("opposition")!=0 || V("peace")>Day || n.Ministry.Current==null?
                    "Reconcile the court and keep eight notoriety first.":null,()=>{
                        var term=n.Ministry.Current!;term.ForeignStanding=Math.Min(100,term.ForeignStanding+3);
                        s.Set("peace",Day+3);s.Add("infamy",-8);s.Legitimacy=Math.Min(100,s.Legitimacy+2);
                    });
                break;
            case 662:
            {
                var host=ScienceFellow(n,V("host"));
                Offer("benefit","Return for a local benefit",$"Pay {host?.PersonalName??"the previous host"} two gold, improve their happiness by eight and surrender eight popularity for four public trust. One benefit per tour.",2,
                    s.Trust<50?77:0,host==null || V("appearance")<=V("benefit") || V("popularity")<8 || V("scandal")>0?
                    "Return to a willing host after the controversy clears.":null,()=>{
                        host!.Wealth+=Policy(n.Id).ActionGold("benefit",2);host.Happiness=Math.Min(100,host.Happiness+8);
                        s.Add("popularity",-8);s.Trust=Math.Min(100,s.Trust+4);s.Set("benefit",V("appearance"));
                    });
                break;
            }
            case 663:
                Offer("publish-plan","Publish a forecast for scrutiny","Stake two trust on the next four-day forecast. A success earns eight trust. A failure costs six. Once published it cannot be withdrawn.",1,
                    s.Trust>=60?86:0,V("forecast")!=0 || V("committed")>0 || V("correct")<=V("publications") || s.Trust<10?
                    "Complete another correct prediction and close the current forecast.":null,()=>{
                        s.Set("committed",1);s.Set("publications",V("correct"));s.Trust-=2;
                    });
                break;
            case 664:
                var apprentice=Competitor(n,V("pupil"));
                Offer("teach-back","Have the pupil teach a lesson",$"{apprentice?.PersonalName??"A pupil"} receives two gold and three experience, with 12 fatigue. Add two administration skill at inheritance. No extra lesson credit.",2,73,
                    apprentice==null || V("lessons")==0 || apprentice.Fatigue>65 || V("practicum")>0?"Choose a rested apprentice after the first lesson. Once per course.":null,()=>{
                        apprentice!.Wealth+=Policy(n.Id).ActionGold("teach-back",2);apprentice.Experience=Math.Min(100,apprentice.Experience+3);
                        apprentice.Fatigue+=12;s.Add("lesson"+(int)LeadershipSkill.Administration,2);s.Set("practicum",1);
                    });
                break;
            case 665:
                Offer("witness","Ask for a public witness","Relinquish the next sacrifice in favour of service. Recover two authority now. A failed promise costs an extra two doubt.",0,0,
                    V("fulfilled")<=V("witnessed") || V("path")>0 || V("pledge")!=0?"Complete a vision before making another public pledge.":null,()=>{
                        s.Set("pledge",1);s.Set("witnessed",V("fulfilled"));s.Legitimacy=Math.Min(100,s.Legitimacy+2);
                    });
                break;
            case 666:
                var retired=Competitor(n,V("formerDeputy"));
                Offer("severance","Offer a departing deputy a settlement",$"Pay {retired?.PersonalName??"the former deputy"} four treasury gold. Resolve up to 20 remaining ambition and increase their happiness by six.",4,V("ambition")>15?95:0,
                    retired==null || V("delegate")>0?"Resume personal rule while the former deputy remains in the nation.":null,()=>{
                        retired!.Wealth+=Policy(n.Id).ActionGold("severance",4);retired.Happiness=Math.Min(100,retired.Happiness+6);
                        s.Set("ambition",Math.Max(0,V("ambition")-20));s.Set("formerDeputy",0);
                    });
                break;
            case 667:
                var tutor=Competitor(n,V("tutor"));
                Offer("honorarium","Compensate a field instructor",$"One gold goes to {tutor?.PersonalName??"the last instructor"}. Restore up to twelve fatigue without changing their work assignment.",1,tutor?.Fatigue>20?76:0,
                    tutor==null?"Finish another field visit.":null,()=>{
                        tutor!.Fatigue=Math.Max(0,tutor.Fatigue-12);tutor.Wealth+=1;s.Set("tutor",0);
                    });
                break;
            case 668:
                int file=Enumerable.Range(0,3).FirstOrDefault(i=>V("filed"+i)>0 && V("display"+i)==0,-1);
                Offer("exhibit","Lend a colony journal",file<0?"Publish a new journal for the public collection.":
                    $"Open {AntHouses[file]} to readers using the recorded census of {V("sample"+file)}. Gain three trust and record a permanent display without changing the colony.",2,69,
                    file<0?"Publish an unexhibited journal.":null,()=>{
                        s.Set("display"+file,V("sample"+file));s.Trust=Math.Min(100,s.Trust+3);
                    });
                break;
        }
    }
}
