namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class LeagueOffice
    {
        private void LeagueHearing()
        {
            switch(S.Number)
            {
                case 351:
                {
                    int starter=V("pitcher"),relief=(starter+2)%3;
                    var reserve=Member(relief);
                    Offer("bullpen","Call the relief pitcher",$"Pay {reserve?.PersonalName??"the reserve"} two gold. Rest the starter by 20 exertion. The reserve takes over with one arm strain and 12 exertion.",2,
                        V("arm")<3 || Member(starter)==null || reserve==null || Load(relief)>50?"Need a strained starter and a rested relief pitcher.":null,
                        Load(starter)>45?93:0,()=>{
                            reserve!.Wealth+=2;Fatigue(starter,-Math.Min(20,Load(starter)));Fatigue(relief,12);
                            Set("pitcher",relief);Set("arm",1);Add("saves");return $"{reserve.PersonalName} heads the new rotation.";
                        });
                    break;
                }
                case 352:
                {
                    int tired=Enumerable.Range(0,5).OrderByDescending(Load).First();
                    Offer("clinic","Run a sixth-player clinic","The most fatigued starter rests. The reserve learns four practice points, gains 16 exertion and earns one gold. Spend two cohesion.",1,
                        V("played")<=V("lastClinic") || V("chemistry")<2 || !Ready(6,101) || Load(5)>55?"Play a game with a full bench, a rested reserve and two cohesion.":null,
                        Load(tired)>42?84:0,()=>{
                            Member(5)!.Wealth+=1;Train(5,4);Fatigue(5,16);Fatigue(tired,-Math.Min(30,Load(tired)));
                            Add("chemistry",-2);Set("lastClinic",V("played"));return "The reserve studied the starting role.";
                        });
                    break;
                }
                case 353:
                {
                    int slot=V("corner");
                    int understudy=Enumerable.Range(0,3).FirstOrDefault(i=>i!=slot && Member(i)!=null && V("rest"+i)==0 && Load(i)<=45,-1);
                    Offer("film","Review the judges’ cards","While the boxer rests, a healthy teammate studies the last bout. Add three guard and ten exertion to the teammate. Recovery time stays mandatory.",1,
                        V("played")<=V("lastClinic") || V("rest"+slot)==0 || Member(slot)==null || understudy<0?"Review a completed bout during recovery with a rested teammate.":null,64,()=>{
                            Set("guard"+understudy,Math.Min(20,V("guard"+understudy)+3));Fatigue(understudy,10);Set("lastClinic",V("played"));
                            return $"{Member(understudy)!.PersonalName} studied the scorecards.";
                        });
                    break;
                }
                case 354:
                {
                    int champion=Enumerable.Range(0,4).FirstOrDefault(i=>V("member"+i)==V("champion"),-1);
                    int pupil=Enumerable.Range(0,4).Where(i=>i!=champion).OrderBy(i=>V("rating"+i)).First();
                    Offer("seminar","Analyse the final with the champion","Pay two gold to the champion to teach the lowest rated opponent. Add six practice without moving rating points. Both take twelve exertion.",2,
                        V("events")<=V("lastSeminar") || champion<0 || V("round")!=0 || !Ready(4)?"Complete an open and invite its champion between tournaments.":null,
                        V("practice"+pupil)<18?80:0,()=>{
                            Member(champion)!.Wealth+=2;Fatigue(champion,12);Train(pupil,6);Fatigue(pupil,12);
                            Set("lastSeminar",V("events"));return $"{Member(pupil)!.PersonalName} studied the decisive position.";
                        });
                    break;
                }
                case 355:
                    Offer("rain","Buy a reserve day","Add a day to the active test tour. The three players share three gold. One extension per tour.",3,
                        V("window") is <1 or >=13 || V("rain")>0 || !Ready(3,101)?"Need a live tour below thirteen days, three players and an unused extension.":null,
                        V("window")<=3?87:0,()=>{
                            for(int i=0;i<3;i++)Member(i)!.Wealth+=1;
                            Set("rain",1);Add("window");return "One reserve day confirmed.";
                        });
                    break;
                case 356:
                    Offer("bottle","Send a teammate back for water","Spend one service stop and eight seconds to rest the next specialist by 30 exertion. The helper takes 12 exertion.",0,
                        V("stage")==0 || V("support")==0 || V("risk")!=0 || !Ready(3,101) || Load(V("stage"))<7 || Load(0)>60?"Need an active tour, support and a tired next leader.":null,
                        Load(V("stage"))>52?91:0,()=>{
                            int rider=V("stage");Fatigue(rider,-Math.Min(30,Load(rider)));Fatigue(0,12);Add("support",-1);
                            Add("elapsed",8);Set("gap",Math.Max(0,V("elapsed")-V("rival")));return "The next leader recovered in the pack.";
                        });
                    break;
                case 357:
                {
                    int slot=Enumerable.Range(0,4).FirstOrDefault(i=>V("homegrown"+i)>0 && Member(i)!=null,-1);
                    Offer("parade","Host an academy open day","A graduate meets the supporters. Pay them two gold and add 12 exertion to recover 15 supporter confidence. Once per promotion.",2,
                        V("graduates")<=V("lastParade") || slot<0 || Load(slot)>55?"Promote a rested graduate into the starting side.":null,
                        V("fans")<60?88:0,()=>{
                            Member(slot)!.Wealth+=2;Fatigue(slot,12);Set("lastParade",V("graduates"));
                            Set("fans",Math.Min(100,V("fans",55)+15));return $"{Member(slot)!.PersonalName} welcomed local supporters.";
                        });
                    Offer("release","Close the transfer window",$"Return {V("budget")} unspent gold to the treasury. Signed players retain their fees.",0,
                        V("budget")==0?"There are no uncommitted fees.":null,0,()=>{
                            n.SetTreasury(n.Treasury+V("budget"));Set("budget",0);return "The unspent balance was returned.";
                        });
                    break;
                }
                case 358:
                {
                    int line=2*V("line");
                    Offer("timeout","Take a rink timeout","Consume one period of ice to rest the active line by 22 exertion. The score and clock stand. One timeout per game.",0,
                        V("period")==0 || V("ice")<2 || V("timeout")>0 || Member(line)==null || Member(line+1)==null?"Need a live game, both skaters, spare ice and an unused timeout.":null,
                        Load(line)>53 || Load(line+1)>53?82:0,()=>{
                            for(int i=line;i<line+2;i++)Fatigue(i,-Math.Min(22,Load(i)));
                            Add("ice",-1);Set("timeout",1);return "The same line will return to the ice.";
                        });
                    break;
                }
                case 359:
                    Offer("telemetry","Analyse the first split","Spend five race seconds and one gold on a driver briefing. Gain three practice and ten exertion. Tyre wear persists. Once per race.",1,
                        V("lap")==0 || !Ready(1) || V("risk")!=0 || V("telemetry")!=0?"Complete a lap in a running vehicle before the briefing.":null,
                        V("practice0")<9 && V("lap")==1?81:0,()=>{
                            Add("time",5);Train(0,3);Fatigue(0,10);Set("telemetry",1);return "The driver reviewed the opening split.";
                        });
                    break;
                case 360:
                {
                    int site=V("pasture");
                    var herd=sim.HasFood?sim.Food.Herds.GetValueOrDefault(site):null;
                    Offer("visit","Send a trainer to the paddock","Two gold to the trainer and one point of form for quiet herd recovery. Restore up to 12% rest. A welfare hold still needs inspection.",2,
                        V("starts")<=V("lastStableVisit") || !Ready(1) || V("form")==0 ||
                        sim.CollectiveSite(n,site)?.Kind!=BuildingKind.Pasture || herd is not {Species:StockKind.Horses,Adults:>0,Resting:<1} || herd.Nation!=n.Id?
                            "Need a registered racing herd that needs rest, a trainer and a completed race.":null,herd?.Resting<.6f?96:0,()=>{
                            Member(0)!.Wealth+=2;Fatigue(0,9);Add("form",-1);herd!.Resting=Math.Min(1,herd.Resting+.12f);
                            Set("lastStableVisit",V("starts"));return "The herd recovered under supervision.";
                        });
                    break;
                }
            }
        }
    }
}
