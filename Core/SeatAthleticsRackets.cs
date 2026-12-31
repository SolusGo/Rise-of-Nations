namespace Sovereign.Core;
public sealed partial class Simulation
{
    private sealed partial class AthleticsClub
    {
        void Tennis()
        {
            int round=R("round"),surface=R("surface"),ranking=R("ranking");
            string[] names=["No entry","Grass","Clay","Hard court"];
            int score=Pair(0,surface==1?1:surface==2?3:0,2);
            int opponent=44+round*3+era+Math.Min(5,ranking/20);
            Show("Professional tennis calendar",$"{names[surface]} · round {round}/3 · fixture day {R("event")} · ranking points {ranking} · titles {R("titles")}\nGrass rewards speed, clay stamina and hard courts power. Win three rounds two days apart. Missing a date ends the tournament.",
                "Complete career",R("surfaces")==7,"A missed fixture or early exit upset supporters. Rest and select a suitable surface.",["Professional"]);
            Action("coach","Individual coaching","Improve technique and the current surface attribute.",3,round==0&&Ability(0,2)<65?76:0,
                ()=>{Train(0,2,7);Train(0,surface==2?3:surface==3?0:1,5,4);});
            foreach(int kind in new[]{1,2,3})
                Action("enter"+kind,"Enter · "+names[kind],"The first match takes place tomorrow. Entry is non-refundable.",2,
                    51+Ability(0,kind==1?1:kind==2?3:0)/5,()=>{Set("round",1);Set("surface",kind);Set("event",Day+1);},
                    round>0?"Finish the current tournament.":null);
            Action("play","Play the scheduled match",$"Surface rating {score} vs {opponent}. Earn ranking points for each win.",0,99,()=>{
                bool win=score>=opponent;
                if(win)Add("ranking",round*3);
                if(win&&round==3){Add("titles");Set("surfaces",R("surfaces")|1<<(surface-1));sim.EarnMarketIncome(n,4+era);}
                if(win&&round<3){Add("round");Set("event",Day+2);}else Set("round",0);
                Result(win,names[surface],win?round==3?"Tournament title secured.":"Advanced to the next round.":"Eliminated from the draw.");
            },round==0||R("event")!=Day?"Return on the scheduled day.":null);
        }
        void Badminton()
        {
            int front=R("front"),rear=1-front;
            int net=Pair(front,1,2),attack=Pair(rear,0,3),sync=R("sync");
            int score=(net+attack)/2+sync-Math.Abs(net-attack)/6;
            Show("Doubles partnership",$"Net {Name(front)} {net} · rear {Name(rear)} {attack} · coordination {sync}/12 · opponent {Opponent}\nQuick hands guard the net. Power and stamina drive rear-court attacks. Singles use one player’s ability and workload. An unbalanced pair loses court coverage.",
                "All-court champions",R("solo0")>0&&R("solo1")>0&&R("doubles")>0,"Partnership breakdown. Recover and adjust positions.",["Partner A","Partner B"]);
            Action("pairs","Drill the pairing","Build coordination and complementary net and rear-court techniques.",3,sync<9?78:0,
                ()=>{Train(front,2,5);Train(rear,0,5);Set("sync",Math.Min(12,sync+3));});
            Action("swap","Switch net and rear","Exchange partners’ roles. Lose two coordination.",0,0,
                ()=>{Set("front",rear);Set("sync",Math.Max(0,sync-2));});
            foreach(int i in slots)
            {
                int singles=Pair(i,1,3);
                Action("single"+i,"Singles · "+Name(i),$"Solo rating {singles} against {Opponent}. Only this athlete takes load.",1,
                    singles>=Opponent&&R("solo"+i)==0?81:30,()=>{
                        if(singles>=Opponent)Add("solo"+i);
                        Result(singles>=Opponent,"Singles",$"{Name(i)} scored {singles} against {Opponent}.",i);
                    });
            }
            Action("double","Enter doubles",$"Pair rating {score} against {Opponent+3}.",1,score>=Opponent+3?79:25,()=>{
                if(score>=Opponent+3)Add("doubles");
                Result(score>=Opponent+3,"Doubles",$"Net and rear combined for {score} against {Opponent+3}.");
            });
        }
        void Volleyball()
        {
            int rotation=R("rotation"),chemistry=R("chemistry");
            string[] roles=["Setter","Outside hitter","Blocker","Libero"];
            string[] current=slots.Select(i=>roles[(i+4-rotation)%4]).ToArray();
            int setter=Ability(rotation,2),hitter=Ability((rotation+1)%4,0),block=Ability((rotation+2)%4,3),receive=Ability((rotation+3)%4,1);
            int rating=(setter+hitter+block+receive)/4+chemistry;
            Show("Rotational volleyball",$"Four-a-side · rotation {rotation+1} · chemistry {chemistry}/10 · passing {receive} · block {block}\nThe setter’s technique enables the hitter. The libero covers serves and the blocker covers the net. Every completed set advances the rotation.",
                "Full rotation",R("rotationWins")==15,"The rotation lost cohesion. Rest and retrain reception.",current);
            Action("receive","Train the current rotation","Practise specialist roles and build three chemistry.",3,chemistry<8?80:0,
                ()=>{int[] skills=[2,0,3,1];foreach(int i in slots)Train((i+rotation)%4,skills[i],6);Set("chemistry",Math.Min(10,chemistry+3));});
            Action("rotate","Rotate early","Advance one position before the set. Lose one chemistry.",0,0,
                ()=>{Set("rotation",(rotation+1)%4);Set("chemistry",Math.Max(0,chemistry-1));});
            foreach(bool fast in new[]{false,true})
            {
                int value=rating+(fast?Math.Min(setter,hitter):Math.Min(block,receive))/6-7;
                Action(fast?"quick":"cover",fast?"Quick attack":"Cover the block",$"Rating {value} versus {Opponent}. Rotate after play.",1,
                    value>=Opponent?78:36,()=>{
                        if(value>=Opponent){Add("sets");Set("rotationWins",R("rotationWins")|1<<rotation);}
                        Set("rotation",(rotation+1)%4);
                        Result(value>=Opponent,"Volleyball",$"Rotation {rotation+1} rated {value} against {Opponent}.");
                    });
            }
        }
        void Table()
        {
            string[] styles=["Loop","Block","Chop"];
            int rival=(Day+n.Id+R("rubbers"))%3;
            Show("Technical table tennis",$"Opponent {styles[rival]} · standard {Opponent} · rubbers {R("rubbers")}\nLoop beats chop, block beats loop and chop beats block. A favourable style adds eight. A poor matchup costs eight. Rival styles rotate daily.",
                "Three-way mastery",R("mastery")==7,"The opponent has read your game. Rest and change technical focus.",["Player"]);
            Action("spin","Practise spin","Improve spin technique for loops and chops.",3,Ability(0,2)<60?82:0,()=>Train(0,2,7));
            Action("return","Practise returns","Improve reaction speed and endurance for blocks.",2,Ability(0,1)<55?76:0,
                ()=>{Train(0,1,6);Train(0,3,5,4);});
            foreach(int style in new[]{0,1,2})
            {
                int rating=Pair(0,style==0?0:style==1?1:3,style==1?3:2)+(style==rival?0:style==(rival+1)%3?8:-8);
                Action("style"+style,"Play · "+styles[style],$"Matchup rating {rating} against {Opponent}.",1,rating,()=>{
                    if(rating>=Opponent){Add("rubbers");Set("mastery",R("mastery")|1<<style);}
                    Result(rating>=Opponent,"Table tennis",$"{styles[style]} against {styles[rival]} · {rating} to {Opponent}.");
                });
            }
        }
    }
}
