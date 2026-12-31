using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
using H=Sovereign.Core.HistoricalEventKind;
namespace Sovereign.Core;
public sealed partial class Simulation
{
    private sealed partial class PersonaOffice
    {

        void Historian()
        {
            var log=sim.State.History;
            HistoricalEvent? Entry(int key)=>key>0 && key<=log.Count && log[key-1].Nation==Id?log[key-1]:null;
            var source=Entry(V("event"));
            if(Review)
            {
                if(!Busy)return;
                if(source==null || Member("reader")==null || Site()==null){Finish(false,"records","An archive, researcher or source was lost.");return;}
                if(Last)
                {
                    bool ok=V("notes")>0;
                    if(ok){Set("volume"+(V("records")%8),V("event"));Reward();}
                    Finish(ok,"records",ok?$"Day {source.Day} · {source.Kind} · {source.Name} preserved.":"No investigation was completed.");
                }
                return;
            }
            var recorded=Enumerable.Range(0,8).Select(i=>V("volume"+i)).Where(x=>x>0).ToHashSet();
            var reader=Pool().FirstOrDefault(c=>c.Id!=n.Leader?.Citizen);
            var hall=Sites().FirstOrDefault(b=>b.Kind is B.TownHall or B.School or B.University);
            Show("The historian’s volumes",$"Source {source?.Name??"vacant"} · Research notes {V("notes")} · Volumes {V("records")}\n"+
                string.Join(" · ",recorded.Select(i=>Entry(i)).Where(x=>x!=null).Select(x=>$"D{x!.Day} {x.Name}"))+
                "\nSelect a national event and investigate related records before the fourth day. Keep eight recent volumes.",
                "Preserve five distinct accounts",recorded.Count>=5,"The record was incomplete. Restore the archive and investigate before the next deadline.");
            Charter("chronicle","Found a history office","Research documented campaign events without inventing a past.",3);
            int choices=0;
            for(int i=log.Count;i>Math.Max(0,log.Count-256) && choices<6;i--)
            {
                if(recorded.Contains(i) || Entry(i) is not {} entry || entry.Kind is H.Command or H.Employment)continue;
                int key=i;choices++;
                Offer("event-"+i,$"Day {entry.Day} · {entry.Kind}",entry.Name+" · "+entry.Cause,0,!Free || hall==null || reader==null?"Need a scribe and an open hall.":null,72,()=>
                {Set("event",key);Set("notes",0);Set("reader",reader!.Id);Set("site",hall!.Id);Begin(4);return "Research commissioned.";});
            }
            Offer("annotate","Investigate the source","Examine the campaign record and related accounts for evidence.",1,
                !Busy || source==null || V("notes")!=0?"Need an unexamined source.":null,86,()=>
            {Set("notes",1+sim.RelatedHistory(Id,source!).Count);return $"{V("notes")} source notes recorded.";});
            Reset("Close the incomplete record");
        }

        void Vision()
        {
            if(Review)
            {
                if(!Busy)return;
                var built=Sites().FirstOrDefault(x=>x.Kind==(B)V("kind") && x.Id>=V("first"));
                if(built!=null){Set("completed",built.Id);Reward();Finish(true,"visions",$"The promised {built.Kind} opened at #{built.Id}.");}
                else if(Last)Finish(false,"visions","The pre-funded vision expired. Timber remained committed to planning.");
                return;
            }
            Show("Beyond the horizon",$"Vision {(Busy?((B)V("kind")).ToString():"vacant")} · Last fulfilment #{V("completed")} · Visions {V("visions")}\n"+
                "Commit six timber to plans before the first facility exists. Boost construction but suppress trade. Unlock, pay and staff the actual building normally within the deadline.",
                "Complete three early visions",V("visions")>=3,"Plans expired. Verify technological and staffing requirements before recommitting.");
            Charter("vision","Establish a vision office","Plan a public facility before it is available.",4);
            var timber=sim.CommerceStock(n,R.Wood,6);
            foreach(var kind in new[]{B.School,B.University,B.Windmill,B.Marketplace,B.Foundry})
                Offer("vision-"+kind,"Imagine a "+kind,$"Spend six timber on plans. Open the first active facility in {13+Grade} days.",0,
                    !Free || sim.ReviewSites(Id).Any(x=>x.Nation==Id && x.Health>0 && x.Kind==kind)?"Plan before the first construction site exists.":timber.Problem,
                    V("personalState")==1 ? sim.CareerBuildable(n,kind)?kind==B.Marketplace?75:71:0 :
                        kind==B.Marketplace?71:0,()=>
                {
                    if(!timber.Debit())return "Planning materials were unavailable.";
                    Set("kind",(int)kind);Set("first",sim.State.NextId);Begin(13+Grade);return "Planning grant committed.";
                });
            Offer("extend","Reopen the design brief","Fund one extra day of design work.",1,!Busy || V("extra")>0?"Requires a new plan.":null,Last?71:0,()=>
            {Set("extra",1);Add("days");return "One extra day granted.";});
            Reset("Archive the abandoned plan");
        }

        void Survivor()
        {
            bool food=n.MealCoverage<.85f,confidence=S.Trust<40,injured=Leader is {Health:<70};
            int type=V("type"),skills=V("skills");
            if(Review)
            {
                // An active field school is accountable for actual missed meals.
                // Bound the daily loss and never lift already lower trust.
                if(food && S.Trust>30)
                    sim.Minute(n,"Food emergency","The field school could not feed 85% of the population.",-Math.Min(5,S.Trust-30));
                if(!Busy)return;
                bool ok=type switch{1=>n.MealCoverage>=.95f,2=>S.Trust>=52,_=>Leader!.Health>=85};
                Set("stable",ok?V("stable")+1:0);
                if(V("stable")>=2)
                {
                    Set("skills",skills|(1<<(type-1)));Reward();
                    Finish(true,"crises","Two successive reviews confirmed a recovery. The leader learned an adaptive skill.");
                }
                else if(Last)Finish(false,"crises","Recovery was not sustained.");
                return;
            }
            Show("Skills earned in adversity",$"Meals {n.MealCoverage:P0} · Trust {S.Trust} · Health {Leader?.Health:0} · Stable days {V("stable")} · Crises survived {V("crises")}\n"+
                $"Skills · Provisioning {((skills&1)>0?"learned":"untried")} · Confidence {((skills&2)>0?"learned":"untried")} · Recuperation {((skills&4)>0?"learned":"untried")}. Hold recovery for two reviews. Days below 85% meals cost up to five trust, down to 30.",
                "Recover from three different crises",skills==7,"Recovery failed. Reassess the crisis and focus resources on the threatened service.");
            Charter("endurance","Establish a resilience course","Develop adaptive skills through recovery. The school risks up to five trust per day below 85% meal coverage.",3);
            string[] goals=["Raise meals from below 85% to 95%","Restore trust from below 40 to 52","Restore health from below 70 to 85"];
            for(int i=1;i<=3;i++)
            {
                int crisis=i;bool active=i==1?food:i==2?confidence:injured;
                Offer("recover-"+crisis,goals[i-1],$"Sustain recovery within {9+Grade} days.",0,!Free || !active?"Need this active crisis.":null,(skills&(1<<(i-1)))==0?82:65,()=>
                {Set("type",crisis);Set("stable",0);Begin(9+Grade);return "Recovery plan launched.";});
            }
            if(Busy && type==2)
                Offer("account","Hold a public accounting","Report a fully paid, fed shift. Spend two authority and four gold to restore up to five trust, capped at 52.",4,
                    S.Trust>=52?"Maintain trust until the second review.":S.Legitimacy<2?"Need two authority.":
                    n.MealCoverage<.95f || n.MissedPay is {Count:>0}?"First restore 95% meals and pay everyone.":null,86,()=>
                    {S.Legitimacy-=2;S.Trust=Math.Min(52,S.Trust+5);return "The public accounts were accepted.";});
            if(Busy && type==3 && Leader is {} patient)
            {
                var helper=Pool().FirstOrDefault(c=>c.Id!=patient.Id && c.Fatigue<=70 && c.Health>=75);
                Offer("nurse","Arrange a recovery shift",(helper==null?"A rested volunteer":helper.Name)+" takes on twelve fatigue. Restore up to eight health, capped at 85. Two healthy reviews are still required.",5,
                    patient.Health>=85?"Maintain health until the second review.":n.MealCoverage<.95f || patient.Hunger>40?"Feed the leader and restore 95% meals.":
                    helper==null?"Need another volunteer with 75 health and at most 70 fatigue.":null,86,()=>
                    {helper!.Fatigue+=12;patient.Health=Math.Min(85,patient.Health+8);return helper.Name+" tended the leader.";});
            }
            Extend("Request a longer recovery");Reset("Reassess the crisis");
        }

        void Judge()
        {
            int domain=V("verdict");
            if(Review)
            {
                if(!Busy)return;
                bool held=domain switch{1=>n.MealCoverage>=.9f,2=>S.Census.Unhoused==0,_=>n.Treasury>=S.Reserve};
                if(held)Add("upheld");
                if(!Last)return;
                bool ok=V("upheld")>=4;
                if(ok)
                {
                    Set("ruling"+(V("precedents")%6),domain);
                    var group=domain==1?PoliticalInterest.Labour:domain==2?PoliticalInterest.Regional:PoliticalInterest.Commerce;
                    CollectiveSide(S,group,5);Reward();
                }
                Finish(ok,"precedents",ok?"The ruling entered the permanent casebook.":"The case was overturned on compliance review.");
                return;
            }
            string[] laws=["Meals","Housing","Reserves"];
            string ledger=string.Join(" · ",Enumerable.Range(0,6).Select(i=>V("ruling"+i)).Where(i=>i>0).Select(i=>laws[i-1]));
            Show("Six binding precedents",$"Casebook {ledger} · Rulings {V("precedents")} · Compliant days {V("upheld")}/4\n"+
                "Issue a binding ruling. Meet the standard on four of five days. The six latest upheld precedents confer lasting tradeoffs between food, housing and commerce.",
                "Uphold all three kinds of ruling",Enumerable.Range(0,6).Select(i=>V("ruling"+i)).Where(x=>x>0).Distinct().Count()==3,"The court overturned an unworkable ruling. Review services before rehearing.");
            Charter("court","Establish a rulings register","Assess a decision against measurable national obligations.",3);
            foreach(int code in new[]{1,2,3})
            {
                bool recorded=Enumerable.Range(0,6).Any(i=>V("ruling"+i)==code);
                bool ready=code switch{1=>n.MealCoverage>.95f,2=>S.Census.Unhoused==0,_=>n.Treasury>=S.Reserve};
                Offer("rule-"+code,laws[code-1]+(recorded?" · on record":""),code==1?"Feed 90% of residents. Favour food over trade.":code==2?"House all adults. Favour housing over industry.":"Hold the treasury reserve. Favour commerce over influence.",0,
                    !Free?"Await compliance review.":null,ready && (!recorded || V("personalState")!=1)?73:0,()=>
                {Set("verdict",code);Set("upheld",0);Begin(5);return "A public ruling was issued.";});
            }
            Reset("Hear the appeal");
        }

        void Diplomacy()
        {
            int target=Math.Min(4,2+V("summits"));
            bool Signed(int p)=>Contact(p) && (sim.LiveTreaties(Id,p,TreatyKind.NonAggression).Any() || sim.LiveTreaties(Id,p,TreatyKind.ResearchPact).Any());
            int[] partners=sim.State.Nations.Where(x=>Signed(x.Id)).Select(x=>x.Id).Take(4).ToArray();
            if(Review)
            {
                if(V("wait")>0)Add("wait",-1);
                if(!Busy)return;
                if(Enumerable.Range(0,target).Any(i=>!Signed(V("member"+i)-1)))
                {Finish(false,"summits","A participating government left its agreement.");return;}
                if(!Last)return;
                for(int i=0;i<target;i++)sim.ChangeRelation(V("member"+i)-1,Id,3,-2,"Shared congress");
                Reward();Set("last",target);Finish(true,"summits",$"{target} partners maintained the congress throughout the session.");
                return;
            }
            Show("The expanding congress",$"Signatories {partners.Length}/{target} · Summits {V("summits")} · Last attendance {V("last")}\n"+
                "Invite independent partners through normal diplomacy. Maintain non-aggression or research agreements for the entire session. Each summit adds a required participant up to four.",
                "Convene four partners",V("last")>=4,"The congress lost a signatory. Rebuild a coalition before convening again.");
            Charter("congress","Found a joint congress","Build multilateral cooperation from independently approved agreements.",4);
            int term=V("personalState")==1?36:16;
            foreach(var nation in sim.State.Nations.Where(x=>Contact(x.Id) && !Signed(x.Id)).Take(6))
                Offer("invite-"+nation.Id,"Invite "+nation.Name,$"Propose a {term}-day non-aggression agreement. Acceptance remains voluntary.",0,
                    !Free || V("wait")>0?"Need an available diplomatic office.":
                    sim.MayFight(Id,nation.Id)?"Sign peace before inviting this partner.":
                    sim.RecentOffers.Any(o=>o.Status==OfferState.Pending && o.Kind==TreatyKind.NonAggression &&
                        SameParties(Id,nation.Id,o.Proposer,o.Receiver))?"An invitation is awaiting a reply.":null,
                    n.Computer || V("personalState")==1?70:0,()=>
                {
                    var proposal=sim.ProposeTreaty(Id,nation.Id,TreatyKind.NonAggression,term);
                    if(proposal.Problem!=null)return proposal.Problem;
                    Set("wait",2);return "A proposal was sent.";
                });
            Offer("hold","Convene the signatories",$"Maintain the same {target} partners through {target+2} days of sessions.",1,
                !Free || partners.Length<target?"Need the required number of active signatories.":null,85,()=>
            {for(int i=0;i<target;i++)Set("member"+i,partners[i]+1);Begin(target+2);return "The congress convened.";});
            Practice("Rehearse a local congress","Maintain 50 trust and 55 facilitator happiness for local influence.",partners.Length<target);
            Reset("Adjourn the congress");
        }
    }
}
