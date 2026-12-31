namespace Sovereign.Core;

public sealed partial class Simulation
{
    // A second decision on a live case always uses today's assignments, costs and deadline.
    // Never retain a reference to a person or a site in the saved accounts.
    private void MinistryRemedies(Nation n,SeatBoard b)
    {
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        void Set(string key,int value)=>s.Set(key,value);
        void Shift(string key,int amount,int ceiling)=>Set(key,Math.Clamp(V(key)+amount,0,ceiling));
        void Legitimacy(int amount)=>s.Legitimacy=Math.Clamp(s.Legitimacy+amount,0,100);
        void Trust(int amount)=>s.Trust=Math.Clamp(s.Trust+amount,0,100);
        void Offer(string key,string title,string detail,int price,int priority,Action act,string? problem=null)
            =>b.Offer(key,title,detail,price,problem,priority,()=>{act();return detail;});
        switch(s.Number)
        {
            case 57 when V("exerciseDay")>Day:
            {
                var field=ServingDirector(n,V("operations"));
                var supply=ServingDirector(n,V("logistics"));
                bool danger=field==null||supply==null||!StaffConnected(n,field,supply)||field.UnpaidServiceDays>0||supply.UnpaidServiceDays>0;
                Offer("cancel-muster","Stand down the rehearsal",
                    "Forego the combined muster before it fails. The equipment is spent. Lose four field loyalty instead of risking eight supply loyalty and two trust.",
                    0,danger&&V("exerciseDay")==Day+1?26:0,()=>{
                        Set("exerciseDay",0);Shift("fieldLoyalty",-4,100);s.Add("withdrawnMusters",1);
                    });
                break;
            }
            case 58 when V("watch")>0:
            {
                var witness=ServingDirector(n,V("counter"));
                Offer("unseal-orders","Restore a single signature",
                    "End the second officer’s oversight. Recover four allegiance at the cost of eight rival power. Existing wing orders continue unchanged.",
                    0,V("allegiance")<45&&V("power")<40?16:0,()=>{
                        Set("watch",0);Set("counter",0);Shift("allegiance",4,100);Shift("power",8,100);
                    },witness==null?"The second officer is no longer serving.":null);
                break;
            }
            case 59 when V("warrants")>0:
                Offer("destroy-warrants","Recall the signed warrants",
                    "Destroy every unused warrant in open audience. Recover one trust per warrant, up to three. The deputy loses the power to cover your absence.",
                    0,V("warrantEnd")==Day?12:0,()=>{
                        Trust(Math.Min(3,V("warrants")));s.Add("recalled",V("warrants"));Set("warrants",0);Set("warrantEnd",0);
                    },!HoldsAudience(n)||V("sealHolder")!=n.Leader?.Citizen?"The issuing ruler must hold audience.":null);
                break;
            case 60 when V("rider")>0&&V("convened")>=Day:
            {
                var sponsor=ExecutiveMember(n,V("speaker"));
                Offer("adjourn-congress","Extend the minority hearing",
                    "Keep the amendment and give the chamber one more day. Spend three authority and add one dissent. Each congress can sit late once.",
                    0,V("convened")==Day&&n.Treasury<5&&V("dissent")<6?85:0,()=>{
                        Set("lateSitting",1);s.Add("convened",1);Legitimacy(-3);Shift("dissent",1,10);
                    },sponsor==null?"The minority speaker has left.":V("lateSitting")!=0?"The sitting was already extended.":
                        s.Legitimacy<3?"Requires three authority.":null);
                break;
            }
            case 61 when V("powers")!=0&&V("expires")>Day+1:
                Offer("early-sunset","Bring the sunset forward",
                    "End extraordinary powers at the next dawn. Reduce strain by two. Normal expiry still costs two trust and earns no resolution.",
                    0,V("strain")>=5&&(ExecutiveNeeds(n)&V("powers"))!=0?70:0,()=>{
                        Set("expires",Day+1);Shift("strain",-2,10);
                    },V("strain")<2?"No substantial emergency strain.":null);
                break;
            case 62 when V("patrolEnd")>Day:
                Offer("suspend-visit","Cancel the oversight visit",
                    "Return the detail without a finding. Record one complaint and remove two workload. The town receives no loyalty bonus.",
                    0,V("strain")>=9?95:0,()=>{
                        Set("patrolEnd",0);Set("warden",0);Set("examiner",0);Set("district",0);
                        Shift("strain",-2,10);Shift("backlog",1,10);
                    });
                break;
            case 63 when V("arrival")>Day&&V("foodOrder")==0:
            {
                var town=MandateTown(n,V("destination"));
                Offer("countermand","Redirect the courier to food supply",
                    "Replace public works with a food instruction for the same town. Sending a rider adds one day to the original journey.",
                    1,n.MealCoverage<.90f?20:0,()=>{
                        Set("foodOrder",1);s.Add("arrival",1);s.Add("countermands",1);
                    },town==null?"The destination has left your control.":null);
                break;
            }
            case 64 when V("plan")>0&&V("examiner")>0:
                Offer("publish-delay","Publish a revised deadline",
                    "Retain the examiner and the full target. Allow two more days in return for two dissent and three authority. One revision per plan.",
                    2,V("deadline")==Day+1&&V("dissent")<=5?18:0,()=>{
                        Set("revised",1);s.Add("deadline",2);Shift("dissent",2,12);Legitimacy(-3);
                    },V("revised")>0?"Already revised.":V("deadline")<=Day||ExecutiveMember(n,V("examiner"))==null?
                        "A serving examiner and an active deadline are required.":s.Legitimacy<3?"Requires three authority.":null);
                break;
            case 65 when V("sponsor")>0:
            {
                int slot=V("member0")==V("sponsor")?0:V("member1")==V("sponsor")?1:-1;
                Offer("cross-bench","Buy time with a council seal",
                    "Give one presidential vote to the other councillor to gain two days for the sponsored motion. The new distribution survives the motion.",
                    0,V("voteEnd")==Day+1&&V("rivalry")<5?12:0,()=>{
                        s.Add("seal"+(1-slot),1);Set("extendedMotion",1);s.Add("voteEnd",2);
                    },slot<0||V("councillors")<2||ExecutiveMember(n,V("member"+(1-slot)))==null||ExecutiveMember(n,V("sponsor"))==null?
                        "Both councillors must be in office.":V("extendedMotion")>0?"This motion already received an extension.":
                        V("seal0")+V("seal1")>=5?"The president must retain a vote.":null);
                break;
            }
            case 66 when V("bidSlot")>0:
            {
                var representative=ExecutiveMember(n,V("trust"+(V("bidSlot")-1)));
                int payout=Policy(n.Id).ActionGold("worker-option",4);
                Offer("worker-option","Settle with the workers’ trustee",
                    $"Close the tender and refund the buyer. Pay the trustee {payout} gold from the treasury, remove four opposition and keep the original owner’s vote.",
                    4,V("opposition")>=6?35:0,()=>{
                        RefundTender(n,"Workplace settlement.");representative!.Wealth+=payout;
                        Shift("opposition",-4,12);s.Add("settlements",1);
                    },TenderProblem(n)??(representative==null?"A serving trustee must represent this workplace.":V("opposition")<4?"Requires four opposition.":null));
                break;
            }
        }
    }
}
