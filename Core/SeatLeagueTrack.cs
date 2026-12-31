using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;
public sealed partial class Simulation
{
    private sealed partial class LeagueOffice
    {
        void Hockey()
        {
            int line=V("line"),period=V("period"),ice=V("ice");bool winter=sim.CurrentSeason==Season.Winter;
            if(Review)
            {
                if(winter)Set("ice",Math.Max(ice,4));
                else if(ice>0 && sim.Day%3==0)Add("ice",-1);
                if(V("lock")>0)Add("lock",-1);
                return;
            }
            Show("The seasonal rink",$"{Names("A forward","A defender","B forward","B defender")}\n{sim.CurrentSeason} · Ice {ice}/9 · Active line {(line==0?"A":"B")} · Period {period}/3 · Score {V("home")}–{V("away")} · Fixtures {V("fixtures")}\n"+
                "Play three periods, changing lines to manage physical exertion. Winter restores ice. Out-of-season ice needs resurfacing. Two successive shifts with the same line cost extra exertion.",
                "Win matches both in and out of winter",V("calendar")==3,period>0 && ice==0?"The rink closed during a match. Resurface it or wait for winter.":null);
            Found("rink","Charter a seasonal rink","Establish two lines of adult players. Prepare ice before the first period.",3,4);
            Recruit("hockey player",4);
            Offer("ice","Resurface the rink","Renew six periods of ice. Winter maintenance costs less.",winter?0:2,
                V("founded")==0 || ice>3?"Need an open rink and room for fresh ice.":null,ice<=1?88:0,()=>
            {Set("ice",ice+6);return "Ice resurfaced.";});
            Offer("line","Call a line change","Swap the forward and defender pair before the next period.",0,
                !Ready(4,101)?"Need two full lines.":null,Load(line*2)>45?90:0,()=>{Set("line",1-line);Set("lock",0);return "Fresh line on the ice.";});
            Offer("period","Play one period","Attack and defence resolve separately. The third period includes sudden death when needed.",0,
                ice==0 || !Ready(4,101) || Load(line*2)>=75 || Load(line*2+1)>=75?"Prepare the ice and select rested players.":null,74,()=>
            {
                int first=2*line;
                for(int i=0;i<3;i++)
                {
                    if(Dice(11+i+period*9,100)<Ability(first,3)-15)Add("home");
                    if(Dice(15+i+period*9,100)>Ability(first+1,1)+15)Add("away");
                }
                int cost=V("lock")>0?42:27;Fatigue(first,cost);Fatigue(first+1,cost);Set("lock",3);Add("ice",-1);
                if(period<2){Add("period");return $"Period {period+1} ended {V("home")}–{V("away")}.";}
                if(V("home")==V("away"))Add(Dice(41,100)<Ability(first,3)?"home":"away");
                bool win=V("home")>V("away");string result=$"{sim.CurrentSeason} final · {V("home")}–{V("away")}.";
                Result(win,result);if(win)Set("calendar",V("calendar")|(winter?1:2));
                Set("home",0);Set("away",0);Set("timeout",0);Set("period",0);Add("fixtures");return result;
            });
            Rest("break","Take a training break",4,50);
        }

        void Motorsport()
        {
            int wear=V("wear"),build=V("build"),lap=V("lap");
            string[] setups=["Prototype","Low drag","Endurance","Cornering"];
            if(Review)
            {
                if(lap>0 && Member(0)==null){Set("risk",1);Set("telemetry",0);Set("lap",0);}
                return;
            }
            var parts=sim.CommerceStock(n,Grade>=2?R.Tools:R.Wood,Grade>=2?1:4);
            string bill=Grade>=2?"one tool":"four timber";
            Show("The race engineering team",$"{Names("Driver")} · {setups[build]} · Wear {wear}/100 · Laps {lap}/4 · Time {V("time")} s · Rival {V("rival")} s · Races {V("races")}\n"+
                "Set up a chassis and choose pace on every lap. Odd laps favour low drag, even laps favour cornering. Endurance reduces wear. Pit stops add time. A breakdown ends the race.",
                "Win with two chassis designs",System.Numerics.BitOperations.PopCount((uint)V("models"))>=2,V("risk")>0?"Mechanical failure. Rebuild the vehicle before racing.":null);
            Found("chassis","Fund a prototype chassis","Appoint a willing adult driver. Tune the chassis before competition.",4,1);
            Recruit("driver",1);
            for(int i=1;i<=3;i++)
            {
                int model=i;
                Offer("build-"+i,$"Build for {setups[i]}",$"Consume {bill} near the national seat. Reset wear and clear breakdowns.",1,
                    V("founded")==0 || lap>0?"Need a funded team between races.":parts.Problem,build==0 || V("risk")>0?87:0,()=>
                {parts.Debit();Set("build",model);Set("wear",0);Set("risk",0);Set("time",0);Set("rival",0);return "Vehicle prepared.";});
            }
            foreach(bool push in new[]{false,true})
                Offer(push?"push":"pace",push?"Push for lap time":"Run at steady pace",push?"Save ten seconds at the cost of 34 wear.":"Save the tyres with 18 wear.",0,
                    build==0 || V("risk")>0 || !Ready(1)?"Fit a sound chassis and a rested driver.":null,push && wear<50?80:68,()=>
                {
                    int damage=(push?34:18)-(build==2?8:0);Set("wear",Math.Min(100,wear+damage));Fatigue(0,push?18:10);
                    if(V("wear")>=100){Set("risk",1);Set("telemetry",0);Set("lap",0);Add("failures");Result(false,"Vehicle retired with mechanical failure.");return "Mechanical retirement.";}
                    int time=112+Dice(40+lap,11)-Ability(0,1)/4-(push?10:0)-(build==(lap%2==0?1:3)?8:0);
                    Add("time",time);Add("rival",88+Dice(50+lap,10));
                    if(lap<3){Add("lap");return $"Lap {lap+1} · {time} seconds.";}
                    bool win=V("time")<V("rival");string result=$"Finish · {V("time")} s to {V("rival")} s.";
                    Result(win,result);if(win)Set("models",V("models")|(1<<build));
                    Add("races");Train(0,2);Set("telemetry",0);Set("lap",0);Set("time",0);Set("rival",0);return result;
                });
            Offer("pit","Make a pit stop","Clear tyre wear. Add fourteen seconds during a race.",1,
                wear==0 || V("risk")>0?"Pit only for a running vehicle with wear.":null,wear>=66?92:0,()=>
            {Set("wear",0);if(lap>0)Add("time",14);return "Tyres replaced.";});
            Rest("rest","Rest the driver",1,50);
        }

        void Stable()
        {
            var pasture=sim.CollectiveSite(n,V("pasture"));
            Herd? HerdAt(Building? site)=>site?.Kind==B.Pasture && sim.HasFood && sim.Food.Herds.TryGetValue(site.Id,out var herd) &&
                herd.Nation==n.Id && herd.Species==StockKind.Horses && herd.Adults>0?herd:null;
            var herd=HerdAt(pasture);
            bool fit=pasture?.Kind==B.Pasture && (!sim.HasFood || herd is {Health:>=.75f,Resting:>=.45f,Pasture:>=.3f});
            int strain=V("strain"),form=V("form");
            if(Review)
            {
                Set("strain",Math.Max(0,strain-7));
                if(V("pasture")>0 && !fit)Set("welfare",1);
                return;
            }
            string[] names=["Hazel","Copper","Lark","Briar","Pebble","Sorrel"];
            string horse=pasture==null?"No registration":names[sim.RandomInt(pasture.Id,6)];
            Show("The racing stable",$"{Names("Trainer")} · {horse} · Pasture #{V("pasture")} · Form {form}/20 · Strain {strain}/100 · Starts {V("starts")}\n"+
                (sim.HasFood?"A healthy adult horse herd, grazing and rest are required. Racing does not remove an animal from the herd.":"A staffed pasture hosts the stable’s contracted racehorse.")+
                " Training adds strain. A welfare hold stops all races until rest and inspection.",
                "Win three races while protecting welfare",V("wins")>=3 && V("welfare")==0,V("welfare")>0?"Welfare hold. Restore grazing, rest and staffing before inspection.":null);
            Found("stable","Charter a racing stable","Invite a trainer. Register a staffed pasture separately.",4,1);
            Recruit("trainer",1);
            foreach(var site in sim.CommerceHosts(n).Where(t=>t.Kind==B.Pasture && t!=pasture && (!sim.HasFood || HerdAt(t)!=null)).Take(4))
                Offer("horse-"+site.Id,$"Register {names[sim.RandomInt(site.Id,6)]} at #{site.Id}","Start a fresh training record. Leave the livestock herd and its management unchanged.",1,
                    V("founded")==0?"Charter the stable first.":null,!fit?87:0,()=>
                {Set("pasture",site.Id);Set("form",0);Set("strain",0);return "New horse registered.";});
            Offer("train","School the horse","Add four form and 24 strain. Requires a fit animal and rested trainer.",0,
                !fit || !Ready(1) || V("welfare")>0 || form>=20 || strain>60?"Check health, training limit and strain.":null,form<12?79:0,()=>
            {Set("form",Math.Min(20,form+4));Add("strain",24);Fatigue(0,13);if(herd!=null)herd.Resting-=.06f;return "Training completed.";});
            Offer("race","Enter a race","The race costs 40 strain. High strain triggers a welfare hold.",1,
                !fit || !Ready(1) || V("welfare")>0 || strain>55 || form<4?"Need sound condition, a trainer and four form.":null,68,()=>
            {
                int time=105-form-Ability(0,2)/5+strain/6+Dice(22,11);int rival=80+Dice(21,15);
                Add("starts");Add("strain",40);Fatigue(0,18);if(herd!=null)herd.Resting-=.12f;
                if(V("strain")>=75)Set("welfare",1);
                string result=$"{horse} · {time} s against {rival} s.";Result(time<rival,result);return result;
            });
            Offer("rest","Rest horse and trainer","Reduce strain by 45. Actual herd conditions still depend on pasture management.",0,
                strain==0 && Load(0)==0?"No exertion to clear.":null,strain>45 || V("welfare")>0?92:0,()=>
            {Set("strain",Math.Max(0,strain-45));Fatigue(0,-Math.Min(Load(0),35));return "Rest day completed.";});
            Offer("inspect","Request a welfare inspection","Lift the hold only with a healthy pasture and strain below 30.",0,
                V("welfare")==0 || strain>=30 || !fit?"Check welfare conditions.":null,99,()=>{Set("welfare",0);return "Stable cleared to compete.";});
            Offer("withdraw","Withdraw the registration","Close a failed registration. Lose form and leave all animals in their pasture.",0,
                V("pasture")==0?"No horse registered.":null,!fit?51:0,()=>
            {Set("pasture",0);Set("form",0);Set("strain",0);Set("welfare",0);return "Horse retired.";});
        }
    }
}
