namespace Sovereign.Core;
public sealed partial class Simulation
{
    private sealed partial class AthleticsClub
    {
        void Rugby()
        {
            int pack=(Pair(0,0,3)+Pair(1,0,3))/2,backs=(Pair(2,1,2)+Pair(3,1,2))/2;
            int defence=Opponent,shape=Day%2;
            Show("Forward pack and backline",$"Pack {pack} · backs {backs} · defence {defence} · rival protects {(shape==0?"the middle":"the wings")} · tries {R("tries")}\nForwards secure possession. Backs must finish the move. Train both units before facing a coordinated defence.",
                "Try of the season",R("tries")>=5&&R("wide")>0&&R("close")>0,"The units are losing shape. Recover and train the weaker line.",
                ["Prop","Hooker","Centre","Wing"]);
            Action("scrum","Train the scrum","Forwards gain power and stamina. Repeated contact increases load.",3,pack<defence+3?78:0,
                ()=>{for(int i=0;i<2;i++){Train(i,0,5);Train(i,3,3,4);}});
            Action("overlap","Train the overlap","Backs develop speed and handling.",2,backs<defence+3?76:0,
                ()=>{for(int i=2;i<4;i++){Train(i,1,5);Train(i,2,3,4);}});
            foreach(bool width in new[]{false,true})
            {
                int possession=pack+(width?0:5),finish=backs+(width?6:0);
                int target=defence+((width?1:0)==shape?4:0);
                Action(width?"wing":"drive",width?"Attack wide":"Drive through contact",$"Possession {possession} and finish {finish} must both reach {target}.",1,
                    Math.Min(possession,finish)>=target?85:31,()=>{
                        bool score=possession>=target&&finish>=target;
                        if(score){Add("tries");Add(width?"wide":"close");}
                        Result(score,"Rugby fixture",score?"A coordinated try.":possession<target?"Possession lost in the scrum.":"The backline was stopped.");
                    });
            }
        }
        void Wrestling()
        {
            int rivalry=R("heat"),champ=R("champion");
            int left=Pair(0,0,2),right=Pair(1,0,2);
            Show("Championship lineage",$"Champion #{champ} · prior holder #{R("former")} · defences {R("defences")} · rivalry {rivalry}/10 · cards {R("cards")}\nPromote a pairing, then stage a technical or theatrical title match. Close contests draw stronger crowds. Repeated cards without promotion lose support.",
                "Defender of the belt",R("defences")>=3&&Fans>=60,"The audience is turning away. Rest and rebuild the rivalry.",["First challenger","Second challenger"]);
            Action("promo","Promote a rivalry","Increase audience anticipation by four and add five support.",3,rivalry<5?80:0,
                ()=>{Set("heat",Math.Min(10,rivalry+4));Crowd(5);},rivalry==10?"Promotion sold out.":null);
            for(int j=0;j<2;j++)
            {
                int i=j;
                Action("drill"+i,"Coach "+Name(i),"Develop power and technique before challenging for the belt.",2,(i==0?left:right)<45?65:0,
                    ()=>{Train(i,0,4);Train(i,2,4,6);});
            }
            foreach(bool theatre in new[]{false,true})
                Action(theatre?"show":"card",theatre?"Stage a showcase":"Wrestle for the title",
                    theatre?"Charisma and stamina drive the bout. High anticipation rewards the audience.":"Power and technique determine the champion.",1,
                    rivalry>=4?(theatre?59:67):0,()=>{
                        int x=theatre?Pair(0,1,3):left,y=theatre?Pair(1,1,3):right;
                        int winner=x==y?Day%2:x>y?0:1;int citizen=team[winner]!.Id;
                        if(champ==citizen)Add("defences");
                        else{Set("former",champ);Set("champion",citizen);Set("defences",0);Add("reigns");}
                        bool hit=rivalry>=3&&Math.Abs(x-y)<=14+rivalry;
                        Add("cards");Set("heat",Math.Max(0,rivalry-5));
                        Result(hit,"Championship bout",$"{Name(winner)} secured the belt, {x}–{y}. "+(hit?"The crowd cheered.":"Attendance disappointed."));
                        if(hit)sim.EarnMarketIncome(n,1+Fans/30);
                    });
        }
        void Lead()
        {
            int pump=Ability(0,3),foot=Ability(0,2),standard=49+era;
            Show("Lead climbing qualifying ladder",$"Endurance {pump} · footwork {foot} · qualifying standard {standard} · final entry expires {R("ticket")} · tops {R("finals")}\nPass both technical and endurance gates to secure a final. An entry expires after four days. Choose a sustained or intricate route.",
                "Two summits",R("technical")>0&&R("endurance")>0,"Qualification lapsed or falls accumulated. Rest and requalify.",["Lead climber"]);
            Action("belay","Roped endurance course","Practise sustained movement and recoveries between clips.",3,pump<standard+12?75:0,()=>Train(0,3,8));
            Action("feet","Technical slabs","Practise precise footholds, improving technique.",2,foot<standard+12?74:0,()=>Train(0,2,8));
            Action("qualify","Climb the qualifier","Meet the standard in both disciplines for a four-day entry.",1,
                Math.Min(pump,foot)>=standard+7?82:26,()=>{
                    bool pass=Math.Min(pump,foot)>=standard;
                    if(pass){Set("qualified",1);Set("ticket",Day+4);}
                    Result(pass,"Lead qualifier",pass?"Both gates passed.":"One gate was missed.");
                },R("qualified")>0?"Qualified already.":null);
            foreach(bool tech in new[]{false,true})
            {
                int score=tech?(2*foot+pump)/3:(foot+2*pump)/3;
                Action(tech?"slab":"roof",tech?"Technical final":"Endurance final",$"Route score {score} against {standard+5}. Spend the entry.",2,
                    score>=standard+5?92:50,()=>{
                        bool top=score>=standard+5;
                        if(top){Add("finals");Add(tech?"technical":"endurance");}
                        Set("ticket",0);Set("qualified",0);
                        Result(top,"Lead final",top?"The climber reached the final hold.":"A protected fall ended the attempt.");
                    },R("qualified")==0?"Pass the qualifier first.":null);
            }
        }
        void Track()
        {
            string[] events=["Sprint","Javelin","Distance"];
            int[] skills=[1,0,3];
            Show("Track and field trials",$"Sprint {R("best0")/100f:0.00} s · throw {R("best1")/100f:0.00} m · distance {R("best2")/100f:0.00} s · medals {R("medals")}\nEach event has a different athlete and personal record. Technique contributes one third to every event. Higher speed and stamina shorten race times.",
                "Three podiums",R("podiums")==7,"The squad is exhausted or missing qualifying standards. Recover before the next meet.",events);
            Action("clinic","Technical clinic","Improve all competitors’ technique by five or more.",3,Mean(2)<54?72:0,()=>{foreach(int i in slots)Train(i,2,5);});
            foreach(int i in slots)
            {
                int stat=skills[i],score=(2*Ability(i,stat)+Ability(i,2))/3;
                int measure=i switch{0=>1550-6*score,1=>1800+65*score,_=>20000-105*score};
                Action("train"+i,"Train "+events[i],"Improve "+Name(i)+"’s "+Skills[stat]+".",2,score<Opponent+2?74:0,()=>Train(i,stat,8));
                Action("meet"+i,"Enter "+events[i],$"Rating {score}. Medal threshold {Opponent}. Track personal bests separately.",1,
                    score>=Opponent?80+(R("podiums")>>i&1)*-4:30,()=>{
                        bool medal=score>=Opponent;
                        if(medal){Add("medals");Set("podiums",R("podiums")|1<<i);}
                        int prior=R("best"+i);
                        if(prior==0||(i==1?measure>prior:measure<prior))Set("best"+i,measure);
                        Result(medal,events[i],$"{Name(i)} recorded {measure/100f:0.00} {(i==1?"m":"s")}. "+(medal?"Podium finish.":"Outside the medals."),i);
                    });
            }
        }
        void Swimming()
        {
            int pool=R("water"),changes=R("exchanges");
            int pace=(Pair(0,2,3)+Pair(1,0,3)+Pair(2,0,1)+Pair(3,1,3))/4;
            int time=24500-85*pace-60*changes;
            Show("Medley relay academy",$"Pool days {pool} · exchanges {changes}/10 · projected relay {time/100f:0.00} s · qualification 201 s · relays {R("relays")}\nFour different strokes require an equipped pool. Train leg specialists and refine exchanges before qualifying.",
                "Clean exchanges",R("relays")>=3&&changes>=7,"Pool readiness or qualification failed. Recuperate and reopen the lanes.",
                ["Backstroke","Breaststroke","Butterfly","Freestyle"]);
            bool paid=sim.CanPayNearby(n.Id,new(){[Resource.Stone]=4,[Resource.Wood]=4},n.Capital);
            Action("lanes","Build and service lanes",$"Use four stone and four timber. Supply {6+era} pool credits. One expires every third day.",4,pool<2?86:0,
                ()=>{sim.SpendNear(n.Id,Resource.Stone,4,n.Capital);sim.SpendNear(n.Id,Resource.Wood,4,n.Capital);Set("water",6+era);},
                !paid||pool>2?"Needs four stone, four wood and lanes due for service.":null,false);
            Action("legs","Coach stroke specialists","Train each swimmer’s strongest leg requirement. Use one pool credit.",2,pace<55?78:0,()=>{
                int[] first=[2,0,0,1],next=[3,3,1,3];
                foreach(int i in slots){Train(i,first[i],5);Train(i,next[i],4,4);}Add("water",-1);
            },pool==0?"Service the lanes first.":null);
            Action("baton","Practise changeovers","Improve exchanges by three. Use one pool credit.",1,changes<7?80:0,
                ()=>{Set("exchanges",Math.Min(10,changes+3));foreach(int i in slots)Load(i,8);Add("water",-1);},pool==0||changes==10?"Requires pool time and untrained changes.":null);
            Action("relay","Race the medley","Use one pool credit. Swim 201 seconds or faster for qualification.",2,time<=20100?82:35,()=>{
                Add("water",-1);if(time<=20100)Add("relays");
                if(R("best")==0||time<R("best"))Set("best",time);
                Result(time<=20100,"Medley",$"Four legs completed in {time/100f:0.00} seconds.");
            },pool==0?"Open the lanes.":null);
        }
    }
}
