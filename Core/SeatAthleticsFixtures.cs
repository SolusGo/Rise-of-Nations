namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class AthleticsClub
    {
        // A match opens a specific coaching opportunity. The credit belongs to
        // this side, not to individual start counts which reset on withdrawal.
        private void AfterFixture()
        {
            int matches=R("wins")+R("losses");
            if(matches<=R("debrief") || !Full)return;
            void Meeting(string id,string title,string details,int fee,int priority,Action session,string? hold=null)
            {
                Action(id,title,details,fee,priority,()=>{
                    Set("debrief",matches);session();
                },hold);
            }
            switch(s.Number)
            {
                case 361:
                    Meeting("restart","Rehearse the opposite restart",R("wide")<R("close")?
                        "The forwards teach the backs to take contact. Both backs gain power. Each forward rests by ten.":
                        "The backline teaches the pack to break wide. Both forwards gain speed. Each back rests by ten.",2,70,()=>{
                            int target=R("wide")<R("close")?2:0;
                            for(int i=0;i<2;i++){Train(target+i,target==2?0:1,4,14);Load(2-target+i,-10);}
                        },R("tries")==0?"Score a try first.":null);
                    break;
                case 362:
                {
                    int champion=R("champion")==R("athlete0")?0:1;
                    Meeting("contender","Award the challenger a purse",$"Pay {Name(1-champion)} three gold. The challenger gains technique, the rivalry loses two heat and the champion keeps the belt.",3,
                        Trouble>2?79:35,()=>{
                            team[1-champion]!.Wealth+=3;Train(1-champion,2,5);Set("heat",Math.Max(0,R("heat")-2));Pressure(-2);
                        },R("cards")==0 || R("athlete"+champion)!=R("champion")?"Bring the reigning champion to the hearing.":null);
                    break;
                }
                case 364:
                    Meeting("reset-wall","Demonstrate the final route","A finalist demonstrates the winning sequence. Gain eight supporters and 18 exertion. This gives no entry to the next final.",1,58,()=>{
                        Add("clinics");Crowd(8);Load(0,18);team[0]!.Experience=Math.Min(100,team[0]!.Experience+2);
                    },R("finals")<=R("clinics") || R("qualified")!=0?"Win another final and return between entries.":null);
                    break;
                case 365:
                    Meeting("relay-camp","Cross-train the three finalists","After all three record an event, train the sprinter in stamina, the jumper in speed and the endurance runner in power. Fifteen exertion each.",3,70,()=>{
                        Train(0,3,4,15);Train(1,1,4,15);Train(2,0,4,15);
                    },slots.Any(i=>R("best"+i)==0)?"Record a performance in every discipline.":null);
                    break;
                case 366:
                    Meeting("lifeguard","Hold a public swimming session","Spend one lane session. Pay one gold to each swimmer, gain six supporters and reduce public pressure by two.",4,
                        Trouble>0?80:30,()=>{
                            Add("water",-1);foreach(var c in team)c!.Wealth+=1;Crowd(6);Pressure(-2);
                        },R("best")==0 || R("water")==0?"Need a timed relay and a remaining lane session.":null);
                    break;
                case 367:
                    Meeting("wildcard","Sponsor a community wildcard",$"Pay {Name(0)} two gold for a public exhibition between tournaments. Gain ten supporters, three stamina and 20 exertion. Preserve the rankings.",2,
                        Fans<60?73:0,()=>{Add("exhibitions");team[0]!.Wealth+=2;Crowd(10);Train(0,3,3,20);},R("round")>0 || R("titles")<=R("exhibitions")?
                        "Complete another winning draw.":null);
                    break;
                case 368:
                    Meeting("rally","Study a doubles exchange","Spend two synchronisation to drill the front player’s speed and rear player’s technique. Four training points and ten exertion each.",1,62,()=>{
                        int lead=R("front");Train(lead,1,4,10);Train(1-lead,2,4,10);Add("sync",-2);
                    },R("sync")<2 || R("starts0")==0 || R("starts1")==0?"Need two synchronisation and match experience for each partner.":null);
                    break;
                case 369:
                    Meeting("call","Take a captain’s timeout",$"{Name(R("rotation"))} gives up one cohesion to rest the other three players by 20 exertion. The rotation stands.",0,
                        Worst>40?88:0,()=>{
                            Add("chemistry",-1);foreach(int i in slots)Load(i,i==R("rotation")?10:-20);
                        },R("chemistry")==0 || Worst==0?"Need a tired side and one cohesion.":null);
                    break;
                case 370:
                    Meeting("return-board","Study the opponent’s return","Practise the unfamiliar side after a rubber. Improve the weaker of speed and technique by five with twelve exertion. Spend two supporter confidence.",0,61,()=>{
                        Train(0,R("speed0")<R("technique0")?1:2,5,12);Crowd(-2);
                    },Fans<2?"Need two supporters.":null);
                    break;
            }
        }
    }
}
