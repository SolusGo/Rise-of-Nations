using Skill=Sovereign.Core.LeadershipSkill;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class PersonaOffice
    {
        private void ShareLegacy()
        {
            int count=SeatPersonaRules.Completed(S);
            if(!Free || count<=V("shared") || Leader is not {} actor)return;
            void ExtendRecord(string id,string label,string details,int price,int ai,Action action,string? block=null)
            {
                Offer(id,label,details,price,block,ai,()=>{
                    action();Set("shared",count);return details;
                });
            }
            void Teach(Skill key,int amount)
            {
                if(n.Ministry.Current is {} office)
                    office.Skills[(int)key]=Math.Min(100,office.Skills[(int)key]+amount);
            }
            switch(S.Number)
            {
                case 682:
                    ExtendRecord("replay","Host a cross-discipline exhibition","Give up two days of the current benefit to share two medal disciplines. Restore four trust and take ten fatigue.",1,67,()=>{
                        Add("benefit",-2);S.Trust=Math.Min(100,S.Trust+4);actor.Fatigue=Math.Min(100,actor.Fatigue+10);
                    },V("benefit")<2 || System.Numerics.BitOperations.PopCount((uint)V("mask"))<2?"Need two different medals and two days of benefits.":null);
                    break;
                case 683:
                    ExtendRecord("moment","Hold a welcome assembly","Spend one momentum on the new population. Gain four Labour support and two trust rather than saving for the next housing campaign.",1,S.Trust<55?89:0,()=>{
                        Add("momentum",-1);MandateRelation(S,0,4);S.Trust=Math.Min(100,S.Trust+2);
                    },V("momentum")<1?"Earn momentum first.":null);
                    break;
                case 684:
                    ExtendRecord("exchange","Host the rival for a rematch review","Pay two gold to the opposing nation and repair four trust with the same rival. The result and win streak stand.",2,61,()=>{
                        var peer=sim.State.Nations[Other];peer.SetTreasury(peer.Treasury+sim.Policy(Id).ActionGold("exchange",2));
                        sim.ChangeRelation(Other,Id,4,-2,"Joint review of the contest");Set("guest",V("rival"));
                    },!Contact(Other) || sim.State.Nations[Other].Leader?.Citizen!=V("rival")?"Requires contact with the same serving rival.":null);
                    break;
                case 685:
                    int student=V("pupil"+((V("alumni")-1)%4));
                    var pupil=sim.Competitor(n,student);
                    ExtendRecord("fellow","Invite the graduate back",$"Pay {pupil?.PersonalName??"the graduate"} two gold to teach an open class. Add four experience and eight fatigue. A class is not an appointment.",2,66,()=>{
                        pupil!.Wealth+=sim.Policy(Id).ActionGold("fellow",2);pupil.Experience=Math.Min(100,pupil.Experience+4);
                        pupil.Fatigue+=8;Set("lecturer",student);
                    },pupil==null || pupil.Fatigue>70?"The latest graduate must be present and rested.":null);
                    break;
                case 686:
                    ExtendRecord("license","Publish workshop drawings","Release the latest patent at its working site. Lose two benefit days and gain four industrial support. No additional patent is filed.",0,55,()=>{
                        Add("benefit",-2);Set("licensed",V("site"));MandateRelation(S,(int)PoliticalInterest.Labour,4);
                    },Site()==null || V("benefit")<2?"Requires the original commissioned site and two days of benefit.":null);
                    break;
                case 687:
                    var archivist=Member("reader");
                    ExtendRecord("reading","Hold an annotated reading",$"Pay {archivist?.PersonalName??"the reader"} one gold to present the latest volume. Convert annotations into up to five public trust.",1,72,()=>{
                        archivist!.Wealth+=1;S.Trust=Math.Min(100,S.Trust+Math.Min(5,V("notes")));Set("presented",V("event"));
                    },archivist==null || V("notes")==0?"Requires notes and a willing reader.":null);
                    break;
                case 688:
                    ExtendRecord("tour","Open the completed vision",$"Hold an inaugural tour at site #{V("completed")}. Exchange two personal happiness for five public authority.",2,S.Legitimacy<60?87:0,()=>{
                        actor.Happiness-=2;S.Legitimacy=Math.Min(100,S.Legitimacy+5);Set("opened",V("completed"));
                    },Site("completed")==null || actor.Happiness<45?"Requires the completed site and a willing founder.":null);
                    break;
                case 689:
                    ExtendRecord("drill","Run a recovery drill","Preserve the recovery skill and teach a drill. Gain three Resilience and twelve fatigue. No crisis is recorded.",1,60,()=>{
                        actor.Fatigue+=12;Teach(Skill.Resilience,3);Set("manual",V("skills"));
                    },actor.Fatigue>65 || n.MealCoverage<.95f?"Need a rested leader and meal coverage.":null);
                    break;
                case 690:
                    ExtendRecord("dissent","Admit a dissenting opinion","Preserve the latest ruling. Exchange two authority for four public trust and two Integrity.",0,S.Trust<50?82:0,()=>{
                        S.Legitimacy-=2;S.Trust=Math.Min(100,S.Trust+4);Teach(Skill.Integrity,2);Set("dissent",V("precedents"));
                    },S.Legitimacy<2?"Need two authority.":null);
                    break;
                case 691:
                    int[] delegates=Enumerable.Range(0,V("last")).Select(i=>V("member"+i)-1).ToArray();
                    ExtendRecord("minutes","Ratify the congress minutes","Improve relations with each returning signatory. Costs one gold per nation and cannot credit another summit.",delegates.Length,73,()=>{
                        foreach(int peer in delegates)sim.ChangeRelation(peer,Id,2,-2,"Ratified congress minutes");
                        Set("signed",delegates.Length);
                    },delegates.Length<2 || delegates.Distinct().Count()!=delegates.Length || !delegates.All(Contact)?"All signatories must still be in contact and at peace.":null);
                    break;
                case 692:
                    var recipient=Member("last");
                    ExtendRecord("stipend","Commit a second personal stipend","Give the same citizen one gold from the leader’s own funds, leaving a two-gold reserve. This cannot count as a separate cause.",0,0,()=>{
                        actor.Wealth--;recipient!.Wealth++;Set("stipend",recipient.Id);
                    },recipient==null || recipient==actor || actor.Wealth<3?"Requires the same recipient and three personal gold.":null);
                    break;
                case 693:
                    var gardener=Member("grower");
                    ExtendRecord("seeds","Fund a neighbourhood seed exchange","Pay the gardener two gold and restore up to 15 fatigue. Preserve the link between the original plots.",2,59,()=>{
                        gardener!.Wealth+=sim.Policy(Id).ActionGold("seeds",2);gardener.Fatigue=Math.Max(0,gardener.Fatigue-15);Set("nursery",V("site"));
                    },Site()==null || Site("start")==null || gardener==null?"Requires both garden sites and their grower.":null);
                    break;
                case 694:
                    ExtendRecord("assembly","Reconvene the founding assembly","After the legislation passes, give Labour four support at a cost of two Commerce support and one authority.",0,0,()=>{
                        S.Legitimacy--;MandateRelation(S,0,4);MandateRelation(S,1,-2);Set("ratification",S.Legislated);
                    },V("phases")<3 || S.Legislated<=0 || S.Legitimacy<1?"Pass the reform before calling the assembly.":null);
                    break;
                case 695:
                    ExtendRecord("name","Sign the memoir in public","Reveal the current chapter under the leader’s own name. Gain three Speaking, with ten fatigue. Existing achievements stay unchanged.",2,62,()=>{
                        Set("signed",V("story"));Teach(Skill.Speaking,3);actor.Fatigue+=10;
                    },actor.Fatigue>70?"Rest before the reading.":null);
                    break;
            }
        }
    }
}
