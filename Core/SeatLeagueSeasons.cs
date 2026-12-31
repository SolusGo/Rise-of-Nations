namespace Sovereign.Core;
public sealed partial class Simulation
{
    private sealed partial class LeagueOffice
    {
        void Chess()
        {
            if(Review)
            {
                if(V("round")>0 && !Ready(4,101))Set("dispute",1);
                return;
            }
            int round=V("round");
            string ladder=string.Join(" · ",Enumerable.Range(0,4).OrderByDescending(i=>V("rating"+i)).Select(i=>
                $"{Member(i)?.PersonalName??"vacant"} {V("rating"+i)} ({V("score"+i)} points)"));
            Show("The four-board open",$"{ladder}\nRound {round}/3 · Tournaments {V("events")} · Preparation {(V("mode")==0?"Tactical":"Positional")}\n"+
                "Three rounds pair every competitor once. Two points for a win, one for a draw. Upsets move more rating points than expected wins. A withdrawal calls for a new draw.",
                "Produce a 1040-rated player",Enumerable.Range(0,4).Any(i=>V("rating"+i)>=1040),V("dispute")>0?"A seat is vacant. Annul the remaining pairings and recruit.":null);
            Found("open","Host a ranked open","Seat four willing competitors at an initial rating of 1000.",3,4);
            Recruit("chess player",4,round>0);
            Offer("study","Change the study programme","Tactical training favours calculation. Positional training favours patience. This also changes tournament time controls.",0,
                round>0 || V("founded")==0?"Change between tournaments.":null,0,()=>{Set("mode",1-V("mode"));return "Time controls amended.";});
            foreach(int i in Enumerable.Range(0,4))
                Offer("coach-"+i,$"Coach {Member(i)?.PersonalName??"a competitor"}","Prepare a lower-ranked player. Gain five skill and 15 exertion.",1,
                    Member(i)==null || V("practice"+i)>=24 || round>0?"Choose an eligible player before round one.":null,V("rating"+i)<980?82:0,()=>
                {Train(i,5);Fatigue(i,15);return "Study session complete.";});
            Offer("pair","Play the next two boards","Each game updates both ratings immediately.",0,
                !Ready(4) || V("dispute")>0?"Fill all four places and resolve disputes first.":null,78,()=>
            {
                int opponent=round+1;
                int[] pair=Enumerable.Range(1,3).Where(i=>i!=opponent).ToArray();
                foreach(var (a,b) in new[]{(0,opponent),(pair[0],pair[1])})
                {
                    int margin=Ability(a,V("mode"))-Ability(b,V("mode"))+Dice(a+12,31)-15;
                    int points=margin>4?2:margin< -4?0:1;
                    int delta=Math.Clamp(12*(points-1)+(V("rating"+b)-V("rating"+a))/20,-24,24);
                    delta=Math.Clamp(delta,Math.Max(600-V("rating"+a),2400-V("rating"+b)>0?V("rating"+b)-2400:0),Math.Min(2400-V("rating"+a),V("rating"+b)-600));
                    Add("rating"+a,delta);Add("rating"+b,-delta);Add("score"+a,points);Add("score"+b,2-points);Fatigue(a,14);Fatigue(b,14);
                }
                Add("played");Add("round");
                if(V("round")<3)return $"Round {V("round")} complete. Ratings updated.";
                int winner=Enumerable.Range(0,4).OrderByDescending(i=>V("score"+i)).ThenByDescending(i=>V("rating"+i)).First();
                Set("champion",V("member"+winner));Add("events");ResetDraw();
                return $"{Member(winner)!.PersonalName} won the tournament.";
            });
            void ResetDraw(){Set("round",0);Set("dispute",0);for(int i=0;i<4;i++)Set("score"+i,0);}
            Offer("redraw","Annul remaining pairings","Clear tournament points after a withdrawal. Played ratings stand.",0,
                V("dispute")==0?"No vacancy dispute.":null,97,()=>{ResetDraw();return "New draw requested.";});
            Rest("adjourn","Adjourn play",4,44);
        }

        void Cricket()
        {
            int leg=V("leg"),window=V("window");
            if(Review)
            {
                if(window>0){Add("window",-1);if(window==1){Set("leg",0);Set("late",1);sim.Minute(n,"Tour abandoned","The final innings missed the tour deadline.",-2);}}
                return;
            }
            Show("The touring XI",$"{Names("Batter","Bowler","All-rounder")}\nTour leg {leg}/3 · Days left {window} · Tests won {V("results")} · Series {V("series")}\n"+
                "Choose a short or extended three-match tour. Post a first innings, then defend it with a fresh bowler. Rotate the all-rounder to manage fatigue between tests.",
                "Complete an unbeaten tour",V("sweep")>0,V("late")>0?"Tour suspended. Publish a revised schedule.":null);
            Found("tour","Arrange a touring side","Recruit three adult team representatives and authorise the tour calendar.",4,3);
            Recruit("cricketer",3,window>0);
            foreach(int duration in new[]{8,13})
                Offer("schedule-"+duration,$"Schedule a {duration}-day tour","Three tests, two innings each. Longer tours allow more rest days.",duration==8?0:2,
                    !Ready(3) || window>0 || V("late")>0?"Need a clear calendar and three ready players.":null,duration==13?72:65,()=>
                {Set("rain",0);Set("window",duration);Set("leg",1);Set("results",0);Set("runs",0);return "Tour fixtures published.";});
            Offer("bat","Play a batting innings","Combine batting and all-round skill to set the target.",0,
                leg==0 || V("runs")>0 || !Ready(3)?"Check the schedule and previous score.":null,86,()=>
            {
                Set("runs",Ability(0,0)*2+Ability(2,0)+Dice(7,64));Fatigue(0,33);Fatigue(2,16);
                return $"The batting order set {V("runs")} runs.";
            });
            Offer("bowl","Defend the score","Use the bowler’s current form to limit the chase. The better total wins this test.",0,
                leg==0 || V("runs")==0 || Member(1)==null || Load(1)>=75?"Post a score and rest the bowler.":null,88,()=>
            {
                int chase=205+Dice(10,61)-Ability(1,2);bool win=V("runs")>chase;
                string result=$"Test {leg} · {V("runs")} to {chase}.";
                Fatigue(1,38);if(win)Add("results");Set("runs",0);Result(win,result);
                if(leg==3){Add("series");if(V("results")==3)Add("sweep");Set("window",0);Set("leg",0);result+=$" Tour won {V("results")} of three.";}
                else Add("leg");
                return result;
            });
            Offer("rotate","Rotate the bowling attack","Swap the bowler and all-rounder, including their exertion.",0,
                !Ready(3,101)?"Need three signed players.":null,Load(1)>60 && Load(2)<40?95:0,()=>{Swap(1,2);return "Bowling roles exchanged.";});
            Rest("break","Schedule a rest day",3,48);
            Offer("reschedule","Publish a revised schedule","Settle the failed tour and reopen bookings.",0,
                V("late")==0?"No abandoned tour.":null,99,()=>{Set("late",0);Set("runs",0);return "The schedule reopened.";});
        }

        void Cycling()
        {
            int stage=V("stage"),support=V("support");
            if(Review){if(V("gap")>0 && !Ready(3,101))Set("risk",1);return;}
            string[] terrain=["Flat sprint","Mountain pass","Time trial"];
            Show("The three-stage road race",$"{Names("Sprinter","Climber","Pace rider")}\nNext · {terrain[stage]} · Support {support}/6 · Elapsed {V("elapsed")} s · Rival {V("rival")} s · Stages {V("stages")}\n"+
                "Pick the specialist to lead each stage. A support crew can cut time at the cost of helper fatigue. The lowest combined time wins the tour.",
                "Win two stage races",V("tours")>=2,V("risk")>0?"The team has split. Regroup before starting the next stage.":null);
            Found("support","Organise rider support","Recruit three specialists and open the support station.",3,3);
            Recruit("rider",3);
            Offer("supply","Replenish team support","Prepare three service stops, each reducing the next stage by 18 seconds.",1,
                V("founded")==0 || support>3?"Open the station or use existing stops.":null,support==0?88:0,()=>
            {Add("support",3);return "The support car is ready.";});
            foreach(int i in Enumerable.Range(0,3))
                Offer("lead-"+i,$"Lead with {Member(i)?.PersonalName??"a specialist"}",$"{terrain[stage]} · {(stage==i?"Specialist saves 22 seconds.":"Off-specialty ride.")}",0,
                    !Ready(3) || V("risk")>0?"Need three rested riders in formation.":null,stage==i?80:55,()=>
                {
                    int time=320-Ability(i,stage)+Dice(21,38)-(stage==i?22:0)-(support>0?18:0);
                    int rival=244+Dice(31,42);
                    Add("elapsed",time);Add("rival",rival);Add("stages");Set("gap",Math.Max(0,V("elapsed")-V("rival")));
                    if(support>0)Add("support",-1);
                    for(int j=0;j<3;j++)Fatigue(j,j==i?34:support>0?17:9);
                    if(V("gap")>50)Set("risk",1);
                    string result=$"{terrain[stage]} · {time} s to {rival} s.";Result(time<rival,result);
                    if(stage==2)
                    {
                        if(V("elapsed")<V("rival")){Add("tours");result+=" Overall victory.";}
                        Set("stage",0);Set("elapsed",0);Set("rival",0);Set("gap",0);
                    }
                    else Add("stage");
                    return result;
                });
            Offer("regroup","Regroup the riders","Cost ten seconds on an active stage race to restore cohesion.",0,
                V("risk")==0?"The team remains together.":null,99,()=>{Set("risk",0);if(stage>0)Add("elapsed",10);return "The pack is back together.";});
            Rest("rest","Rest the riders",3,44);
        }
    }
}
