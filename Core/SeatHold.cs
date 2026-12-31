namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class FeudalCourt
    {
        private static readonly string[] Hearths=["Provisions","Mines","Guard"];
        private static readonly string[] HearthKeys=["house0","house1","house2"];

        private bool HoldReady(int role)=>role switch
        {
            0=>n.Production[(int)Resource.Food]>=1,
            1=>n.Production[(int)Resource.Stone]+n.Production[(int)Resource.Iron]>=1,
            _=>SoldierNear(n.Capital)!=null
        };

        // Two appointed families may have moved in together. Resolve all
        // overlapping accounts before the first household can draw from stores.
        private bool AlreadyServing(Citizen person,int before)
        {
            for(int i=0;i<before;i++)
                if(Lord(HearthKeys[i]) is {} other && HouseholdAccount(person)==HouseholdAccount(other))return true;
            return false;
        }

        private void ReviewHearths()
        {
            var relief=Lord("holdStandby");
            if(R("holdStandby")!=0 && (relief==null || AlreadyServing(relief,3)))
            {
                Record("Relief household stood down","The relief speaker is no longer available as an independent household.");
                relief=null;Set("holdStandby",0);
            }
            int served=0,covered=0,missed=0;
            for(int job=0;job<3;job++)
            {
                var key=HearthKeys[job];
                if(R(key)==0)continue;
                var speaker=Lord(key);
                if(speaker!=null&&!AlreadyServing(speaker,job))continue;
                Set(key,relief?.Id??0);
                if(relief!=null)
                {
                    Record("Relief household called",$"{relief.PersonalName} took over {Hearths[job]} before the morning review.");
                    Set("holdStandby",0);Add("holdSuccessions");relief=null;
                }
                else
                {
                    Move("strain",2);
                    Record("A hearth fell vacant",$"{Hearths[job]} needs an independent household. Strain rose by up to two.");
                }
            }
            for(int i=0;i<3;i++)
            {
                int job=(i+R("holdFirst"))%3,bit=1<<job;
                if(Lord(HearthKeys[job]) is not {} speaker)continue;
                if(HoldReady(job)){served|=bit;Add("supplied");}
                else if(R("stores")>0){covered|=bit;Move("stores",-1,10);}
                else
                {
                    missed|=bit;Move("strain",1);speaker.Happiness=Math.Max(0,speaker.Happiness-2);
                }
            }
            Set("duty",served);Set("holdCovered",covered);Set("holdMissed",missed);
            if(served==7){Add("complete");Move("strain",-2);}
        }

        private void Hold()
        {
            string Assignment(int i)
            {
                var person=Lord(HearthKeys[i]);
                if(person==null)return Hearths[i]+(R(HearthKeys[i])==0?" · vacant":" · replacement due");
                int bit=1<<i;
                string result=(R("duty")&bit)!=0?"served":(R("holdCovered")&bit)!=0?"compensated":
                    (R("holdMissed")&bit)!=0?"unpaid":"awaiting review";
                return $"{Hearths[i]} · {person.PersonalName} · {result}";
            }
            var relief=Lord("holdStandby");
            int lead=R("holdFirst"),strain=R("strain");
            Show("Household duty wheel",$"{Assignment(0)}\n{Assignment(1)}\n{Assignment(2)}\n"+
                $"Reserve {R("stores")}/10 · {Hearths[lead]} first · strain {strain}/12 · complete days {R("complete")}/4\n"+
                $"Relief speaker · {relief?.PersonalName??"none"}\nProduce one food and one combined stone or iron daily. Keep a paid soldier within {16+era*3} of the capital. A failed shift consumes one reserve or adds one strain and costs its speaker two happiness.",
                "Three hearths, one hold",R("complete")>=4 && strain<4,strain>=6?"Household refusal. Duty bonuses are suspended and national happiness falls by three. Subsidise the reserve or relieve a household.":null);
            var next=Peers().FirstOrDefault(c=>!AlreadyServing(c,3)&&(relief==null||HouseholdAccount(c)!=HouseholdAccount(relief)));
            int active=0;
            for(int i=0;i<3;i++)
            {
                int job=i;string key=HearthKeys[i];
                bool occupied=R(key)>0;
                if(occupied)active++;
                string impact=i==0?"Food":i==1?"Quarrying":"Fortification";
                bool ready=HoldReady(job);
                Offer(key,(occupied?"Relieve · ":"Assign · ")+Hearths[i],
                    occupied?"End the obligation and clear two strain.":$"Assign {next?.PersonalName??"a different household"}. {impact} +8% after a successful review while strain is below six.",0,
                    occupied?strain>=6&&!ready?13:0:ready?9:i==0&&strain<4?5:0,
                    ()=>{
                        Set(key,occupied?0:next!.Id);
                        if(!occupied)return;
                        Move("strain",-2);
                        int clear=~(1<<job);
                        Set("duty",R("duty")&clear);Set("holdCovered",R("holdCovered")&clear);Set("holdMissed",R("holdMissed")&clear);
                    },!occupied && next==null?"Another independent household must be available.":null);
            }
            int capacity=Math.Min(10-R("stores"),4+era);
            Offer("granary","Subsidise the household reserve",$"Cover {capacity} more missed duties and reduce strain by three. Compensation creates no food and earns no service credit.",5,strain>=3?12:0,
                ()=>{Move("stores",capacity,10);Move("strain",-3);},capacity==0?"Fully funded.":null);
            if(active>=2)
                for(int i=0;i<3;i++)
                {
                    int job=i;
                    if(i==lead||Lord(HearthKeys[i]) is not {} speaker)continue;
                    Offer("priority"+i,"First claim · "+Hearths[i],
                        $"Compensate {speaker.PersonalName} first when stores run low. Continue in rotation through the other two duties. This order stays in force until you change it.",
                        0,R("stores")==1&&speaker.Happiness<40&&!HoldReady(i)&&Lord(HearthKeys[lead]) is {} current&&current.Happiness>speaker.Happiness?10:0,
                        ()=>Set("holdFirst",job));
                }
            if(R("holdStandby")>0)
                Offer("release-relief","Release the relief household","End the appointment without a refund. The speaker can accept a regular assignment tomorrow.",0,active==0?7:0,()=>Set("holdStandby",0));
            else if(active>0)
            {
                int fee=sim.Policy(n.Id).ActionGold("relief-family",2);
                Offer("relief-family","Swear a relief household",
                    $"Pay {next?.PersonalName??"an independent speaker"} {fee} gold. They take the first vacant duty after a death, change of ruler or household merger. Production and guard requirements still apply.",
                    2,active==3&&strain<3?6:0,()=>{Set("holdStandby",next!.Id);next.Wealth+=fee;},
                    next==null?"An independent household must be free to stand by.":null);
            }
        }
    }
}
