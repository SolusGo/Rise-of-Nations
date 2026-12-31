using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;
public sealed partial class Simulation
{
    private sealed partial class Stewardship
    {
        void Auditors()
        {
            var auditor=Worker("auditor");var agent=Worker("agent");
            if(b==null)
            {
                if(!Booked)return;
                if(auditor!=null&&agent!=null&&R("paid")>0)
                {
                    if(Meals&&n.MissedPay is not {Count:>0})Move("receipts",1,3);
                    Add("days");
                }
                if(Due)Outcome(false,"Unresolved account","","No public hearing was held before the deadline.","cases");
                return;
            }
            var panel=Willing().Where(c=>c.Id!=n.Leader?.Citizen).Take(2).ToArray();
            int gap=R("paid")-R("receipts");
            MovementBoard("Public funds inspectorate",$"Auditor {auditor?.PersonalName??"vacant"} · grant holder {agent?.PersonalName??"vacant"} · grant {R("paid")} · receipts {R("receipts")}\nCommission a three-gold public service grant. Each reliable, fully paid day earns a receipt. Unexplained expenditure may be returned under the original agreement. Hearings require separate parties and three days of evidence.",
                "Transparent accounts",R("cases")>=3,"Reconstitute the oversight panel.");
            Choice("audit","Appoint an oversight panel",$"Convene an independent review over {8+era} days.",3,10,()=>{
                Set("auditor",panel[0].Id);Set("agent",panel[1].Id);Set("days",0);Set("paid",0);Set("receipts",0);Set("due",Day+8+era);
            },Booked||panel.Length<2?"Requires two independent participants.":null);
            Choice("fund","Approve the service grant","Pay three gold to the contractor. Unsupported expenses are repayable at the hearing.",3,12,
                ()=>{agent!.Wealth+=3;Set("paid",3);},!Booked||agent==null||R("paid")!=0?"Select an unfunded service panel.":null);
            string? closed=!Booked||auditor==null||agent==null||R("days")<3?"Need a panel and three days of evidence.":null;
            Choice("hear","Hold a public hearing",$"The contractor returns {gap} unsupported gold. A documented account closes without repayment.",0,15,()=>{
                agent!.Wealth-=gap;n.Store(Resource.Gold,gap,float.PositiveInfinity);Add("returned",gap);Legitimacy(3);
                Outcome(true,"Public audit",gap+" gold returned against unsupported expenses.","","cases");
            },closed??(agent!.Wealth<gap?"The contractor lacks the money. Extend the review or publish the shortfall.":null));
            Choice("disclose","Disclose the shortfall","Publish the unresolved balance without charging a private resident. Lose two legitimacy.",0,agent?.Wealth<gap?12:0,
                ()=>{Legitimacy(-2);Set("due",0);Add("unpaid",gap);Risk(2);},closed??(gap==0?"No missing receipts.":null));
            ResetOffice("review","Reconstitute oversight","End the review. Any previously disbursed grant remains with its recipient.");
        }

        void LocalAuthority()
        {
            var host=Town();var governor=Worker("governor");
            if(b==null)
            {
                if(!Booked)return;
                if(host?.Governor?.Citizen==R("governor")&&governor!=null&&(int)host.Priority==R("priority"))Add("local");
                else{Outcome(false,"Local mandate withdrawn","","The host or its governing priority changed.","councils");return;}
                if(!Due)return;
                MandateLoyalty(host,6);MandateRelation(s,6,4);Set("previous",host.Id);
                Outcome(true,"Authority devolved",host.Name+" retained its elected priority.","","councils");
                return;
            }
            MovementBoard("Regional authority transfer",$"Town {host?.Name??"none"} · governor {governor?.PersonalName??"vacant"} · priority {(LocalPriority)R("priority")} · local days {R("local")}\nA noncapital governor selects food, trade or public works from local needs. Respect the governor’s decision throughout the mandate. An override or loss of office suspends the transfer.",
                "Regional autonomy",R("councils")>=2,"Review the withdrawn mandate.");
            Choice("devolve","Ratify a devolution framework","Allow chartered regional governors to choose their own development priorities.",3,11,
                ()=>Set("framework",1),R("framework")>0?"Framework approved.":null);
            foreach(var town in sim.VotingTowns(n).Where(t=>!t.Capital&&t.Governor!=null).Take(10))
            {
                int id=town.Governor!.Citizen;
                var priority=!Meals||town.FoodCharterDay>0||town.Speciality==SettlementSpeciality.Agriculture?LocalPriority.Food:
                    town.Speciality==SettlementSpeciality.Trade?LocalPriority.Trade:LocalPriority.PublicWorks;
                Choice("town"+town.Id,"Devolve authority to "+town.Name,$"The governor selects {priority} for {4+era} days. Local priority persists afterward.",2,12,()=>{
                    if(!sim.SetLocalPriority(n.Id,town.Id,priority))return;
                    Set("priority",(int)priority);Set("governor",id);Set("local",0);Set("town",town.Id);Set("due",Day+4+era);
                },Booked||R("framework")==0||R("previous")==town.Id||sim.Competitor(n,id) is not {} member||!Consents(member)?
                    "Requires a willing noncapital governor and another eligible region.":null);
            }
            Choice("brief","Brief the regional caucus","Improve Regional standing by two during preparations.",2,0,
                ()=>MandateRelation(s,6,2),Booked||R("framework")==0?"Ratify a framework first.":null);
            ResetOffice("review","Review the local mandate","Release oversight without replacing the local priority.");
        }

        void Reconciliation()
        {
            int a=R("left")-1,z=R("right")-1;
            bool Present(int index)=>index>=0&&s.Census.Members[index]>0;
            if(b==null)
            {
                if(!Booked)return;
                if(a>=0&&(!Present(a)||!Present(z))||Due)
                {Outcome(false,"Dialogue ended","","A caucus lost representation or the settlement expired.","accords");return;}
                if(a>=0&&R("heard")==3&&Meals)Add("quiet");
                return;
            }
            string label=a<0?"No parties":(PoliticalInterest)a+" and "+(PoliticalInterest)z;
            MovementBoard("Reconciliation table",$"{label} · parties heard {System.Numerics.BitOperations.PopCount((uint)R("heard"))}/2 · calm days {R("quiet")}/2\nInvite competing represented factions after an actual grievance or party rivalry. Hear each position, then maintain two days of reliable provisions. Both sides gain standing from a settlement.",
                "Common ground",R("accords")>=3,"Reopen mediation.");
            Choice("table","Open the reconciliation table",$"Offer {8+era} days of independent mediation.",3,10,()=>{
                Set("left",0);Set("right",0);Set("heard",0);Set("quiet",0);Set("due",Day+8+era);
            },Booked?"Table already convened.":null);
            var groups=Enumerable.Range(0,8).Where(Present).ToArray();
            bool Rival(int i,int j)=>s.Relations[i]<0||s.Relations[j]<0||s.Factions.GetValueOrDefault(i)?.Rival==(PoliticalInterest)j||
                s.Factions.GetValueOrDefault(j)?.Rival==(PoliticalInterest)i;
            foreach(int i in groups)
                foreach(int j in groups.Where(k=>k>i&&Rival(i,k)))
                    Choice("pair"+i+j,(PoliticalInterest)i+" and "+(PoliticalInterest)j,"Both constituencies must remain represented.",0,12,
                        ()=>{Set("left",i+1);Set("right",j+1);},a>=0||!Booked?"Select one dispute per session.":null);
            foreach(int i in new[]{0,1})
            {
                int group=i==0?a:z;
                Choice("hear"+i,group<0?"Hear a caucus":"Hear "+(PoliticalInterest)group,"Award a hearing and add three standing.",1,13,
                    ()=>{Set("heard",R("heard")|1<<i);MandateRelation(s,group,3);},!Booked||!Present(group)||(R("heard")&1<<i)!=0?"Needs an unheard party at the table.":null);
            }
            Choice("sign","Sign the joint settlement","Raise each side’s standing by eight and add four legitimacy.",2,16,()=>{
                MandateRelation(s,a,8);MandateRelation(s,z,8);Legitimacy(4);
                Outcome(true,"Factions reconciled",label+" accepted joint terms.","","accords");
            },!Booked||!Present(a)||!Present(z)||R("heard")!=3||R("quiet")<2?"Requires both hearings and two calm days.":null);
            ResetOffice("mediate","Reopen mediation","Release both parties.");
        }
    }
}
