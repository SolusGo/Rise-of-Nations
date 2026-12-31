namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class Enterprise
    {
        private void Architecture()
        {
            var district=Town();int jury=R("jury"),plan=R("plan");
            var a=InspectPlan();
            string due=plan==0?"No commission":$"{a.Contract} · {a.Delivered}/{a.Required} by day {a.Deadline}"+(a.Legacy?" · original net count":"");
            Show("Masterplan competition",$"{a.District} · presentation {jury}/12 · threshold {R("threshold")} · accepted {R("commissions")}/3\n{due}\nUnderway here · {a.Houses} homes · {a.Roads} road segments · {a.Civic} civic buildings. Selected works build 12% faster. Finish after the award and keep the works available until review.",
                "A portfolio of cities",R("commissions")>=3,"A missed deadline damaged the guild. Submit revised drawings.");
            // Keep a viable brief, but don't leave the delegate waiting at an
            // idle jury while another town is actually building. Never switch
            // an awarded contract or charge for a new drawing on a site visit.
            bool seek=plan==0 && a.Houses==0 && a.Roads<2 && a.Civic==0;
            foreach(var t in sim.VotingTowns(n))
            {
                int priority=district==null?10:0;
                if(seek && district!=t)
                {
                    var jobs=Pending(t);
                    if(jobs.Houses>0 || jobs.Roads>=2 || jobs.Civic>0)priority=16;
                }
                Offer("site-"+t.Id,"Invite bids · "+t.Name,"Select this district. The local jury considers loyalty and the scale of the settlement.",0,priority,
                    ()=>{Set("town",t.Id);Set("threshold",5+(int)t.Tier+(t.Loyalty<55?2:0));Set("jury",Math.Min(4,era));},
                    district==t || plan>0?"Finish the current competition first.":null);
            }
            Offer("blueprint","Draft a masterplan",$"Add {3+era} presentation points. Early plans use more rounds of review.",4,seek && era<2?6:12,
                ()=>Move("jury",3+era),district==null || jury>=R("threshold") || plan>0?"Choose an unqualified district.":null);
            foreach(int kind in new[]{1,2,3})
            {
                string label=kind==1?"housing":kind==2?"roads":"civic works";
                int required=kind==2?2:1;
                // Prefer real jobs over speculative tenders. A forthcoming
                // housing shortage or the first market can justify an early bid.
                int score=kind switch
                {
                    1 when a.Houses>0=>s.Census.Unhoused>0?20:13,
                    2 when a.Roads>=2=>15,
                    3 when a.Civic>0=>14,
                    // After a refusal, require an actual job before risking
                    // another advance bid. A successful delivery restores it.
                    1 when s.Census.Unhoused>0 && R("rejectedDay")<=R("acceptedDay")=>10,
                    3 when district!=null && R("commissions")==0 && R("rejected")==0 &&
                        !Sites().Any(x=>x.Kind==BuildingKind.Marketplace)=>6,
                    _=>0
                };
                Offer("bid"+kind,"Bid for "+label,$"Complete {required} new {(kind==1?"house":kind==2?"roads":"school, office, market or meeting house")} in {8+era} days. Success gives four local loyalty.",0,
                    score,
                    ()=>{Award(kind,8+era);Set("modelShown",0);},
                    district==null || plan!=0 || jury<R("threshold")?"Win the jury’s approval first.":null);
            }
            if(plan is 2 or 3)
                Offer("amend","Petition for emergency housing",
                    $"Replace the {a.Contract.ToLowerInvariant()} plan with one home. Lose three trust. Only a home finished after this vote counts. Keep day {a.Deadline} and any consultation already used.",0,
                    a.Houses>0 && (plan==2?a.Roads<2:a.Civic==0)?18:0,
                    ()=>{Award(1,R("days"));Trust(-3);Add("amendments");},
                    district==null || a.Delivered>0 || s.Census.Unhoused==0?
                        "Requires an accessible district, no deliveries and at least one unhoused resident.":null);
            Offer("revise","Submit revised drawings","Clear six risk at the cost of three trust. An active commission still has its original deadline.",0,15,
                ()=>{Risk(-6);Trust(-3);},R("risk")==0?"No outstanding objections.":null);
        }

        private void Families()
        {
            var first=Person("family1");var second=Person("family2");
            var choices=Customers().Where(c=>c.Id!=n.Leader?.Citizen).OrderByDescending(c=>c.Wealth).ToArray();
            var senior=first??choices.FirstOrDefault(c=>second==null || c.Family!=second.Family);
            var rival=second??choices.FirstOrDefault(c=>senior!=null && c.Family!=senior.Family);
            bool journey=R("caravan")>0,connected=Connected();
            Show("Houses of the exchange",$"{first?.Family??"Vacant"} · endorsements {R("vote1")}    {second?.Family??"Vacant"} · endorsements {R("vote2")}\nExpedition days {R("caravan")} · family investment {R("investment")} gold. For voyages, export goods, supply another town or send a crewed laden ship over 36 tiles. For local trade, deliver two bundles at the original market or temporary hall stand. Winning families influence legislation.",
                "Two houses afloat",R("backed1")>0 && R("backed2")>0,"A financed voyage failed. Reconcile the rival houses or complete another expedition.");
            Offer("houses","Recognise merchant households",$"Register {senior?.PersonalName??"a sponsor"} and {rival?.PersonalName??"a future rival"} as sponsors with separate votes.",0,10,
                ()=>{Set("family1",senior!.Id);Set("family2",rival?.Id??0);},
                journey || senior==null || first!=null && (second!=null || rival==null)?"No new merchant house is available.":null);
            MarketExpeditions(first,second,connected);
            for(int i=1;i<=2;i++)
            {
                int index=i;
                var sponsor=Person("family"+i);var group=i==1?PoliticalInterest.Commerce:PoliticalInterest.Regional;
                Offer(i==1?"voyage":"rival","Fund expedition · "+(sponsor?.Family??"vacant"),$"The house invests one gold in addition to state costs. Meet a trade objective within {6+era} days.",5,
                    connected?9-R("vote"+i):0,()=>{sponsor!.Wealth-=1;Set("house",index);Set("investment",1);Set("caravan",6+era);},
                    journey || sponsor==null || sponsor.Wealth<2?"Needs a registered sponsor with two gold and no current expedition.":null);
                bool canShare=R("backed"+i)>0 && first?.Wealth>=2 && second?.Wealth>=2 && R("businessDays")==0;
                Offer("endorse"+i,"Endorse · "+group,$"Spend one family endorsement. Improve {group} standing by 12, cut the rival caucus by five.",0,canShare?4:11,()=>{
                    Add("vote"+index,-1);Add("backed"+index);MandateRelation(s,(int)group,12);
                    MandateRelation(s,(int)(index==1?PoliticalInterest.Regional:PoliticalInterest.Commerce),-5);
                },R("vote"+i)==0?"No successful expedition to cite.":null);
            }
            Offer("mediate","Reconcile merchant houses","Clear six risk. Unspent endorsements are surrendered.",3,13,
                ()=>{Risk(-6);Set("vote1",0);Set("vote2",0);},R("risk")==0?"No outstanding loss.":null);
        }

        private void Software()
        {
            int modules=R("modules");
            Show("Administrative programme registry",$"Installed {Modules()}/3 · maintenance {R("credit")} · compatibility cover {R("bridge")} days · uptime {R("uptime")} days\nEach programme costs one credit daily. Freight and construction records conflict without a bridge, disabling the whole suite and adding two daily costs. Templates, printed procedures and digital tools use the same register.",
                "Compatible by design",R("active")==7 && R("uptime")>=8,"Administration is offline. Resolve conflicting records and fund maintenance.");
            foreach(int bit in new[]{1,2,4})
            {
                bool on=(modules&bit)!=0;
                string module=bit==1?"Freight (+10%)":bit==2?"Research (+8%)":"Construction (+10%)";
                Offer(bit==1?"module":"module"+bit,(on?"Uninstall · ":"Install · ")+module,
                    on?"Remove the operating cost and this benefit.":"Supply two credits with installation. Pending modules activate at dawn.",on?0:4,
                    on?Clash() && bit==4?10:0:bit!=4 || R("bridge")>0?7:0,
                    ()=>{Set("modules",modules^bit);Set("active",R("active")&~bit);if(!on)Move("credit",2,20);});
            }
            Offer("support","Fund support shifts",$"Add {8+2*era} maintenance credits up to twenty and clear five risk.",5,R("credit")<Modules()*2 || R("risk")>=5?14:0,
                ()=>{Move("credit",8+2*era,20);Risk(-5);},R("credit")==20?"Fully funded.":null);
            RepairShift();
            Offer("bridge","Build a compatibility bridge",$"Unify freight and construction records for {6+era} days. Clear three risk.",4,Clash()?15:Modules()>=2?8:0,
                ()=>{Set("bridge",6+era);Risk(-3);},R("bridge")>0?"Bridge operational.":null);
        }

        // A support budget can be out of reach while the whole suite is down.
        // Two local contributors can cover a short repair without public gold.
        private void RepairShift()
        {
            if(R("modules")==0)return;
            int wait=R("rest"),credit=R("credit"),amount=6+era;
            var bill=new Dictionary<Resource,float>{{Resource.Wood,4}};
            var first=Representative(n.Capital);
            var second=first==null?null:Representative(n.Capital,first.Id);
            bool room=n.Amount(Resource.Wood)>=4+sim.Rules.Buildings[BuildingKind.House].Cost.GetValueOrDefault(Resource.Wood);
            bool broke=n.Treasury<5+RoutineReserve(n) || n.MissedPay is {Count:>0};
            bool urgent=credit<Modules()*2 || R("risk")>=5;
            string last=sim.State.Citizens.TryGetValue(R("repairA"),out var a) && sim.State.Citizens.TryGetValue(R("repairB"),out var d)
                ? $" · last shift by {a.PersonalName} and {d.PersonalName}" : "";
            b!.Describe(b.Title,b.Briefing+$"\nPeer repairs {R("repairs")} · next shift in {wait} days{last}.");
            Offer("peer","Peer repair shift",$"Use four nearby wood and the help of {first?.PersonalName??"a volunteer"} and {second?.PersonalName??"a second volunteer"}. Add {amount} credits up to twenty, clear three risk and rest for three reviews. Incompatible modules still need a bridge.",0,
                room && broke && urgent && n.MealCoverage>=.99f?15:0,()=>{
                    Pay(bill);Set("rest",3);Add("repairs");Move("credit",amount,20);Risk(-3);
                    Set("repairA",first!.Id);Set("repairB",second!.Id);
                },wait>0?"Let the contributors finish their rest.":credit>=20?"Fully funded.":
                    second==null?"Two willing residents near the capital are required.":!Stock(bill)?"Reserve four wood near the capital.":null);
        }

        private void Subsidiaries()
        {
            string Statement(int slot)=>Host(slot) is {} host?$"{host.Name} · cash {R("cash"+slot)} · stock {R("goods"+slot)} · sales {R("turnover"+slot)} · expenses {R("cost"+slot)} · distributed {R("paid"+slot)}":"Open branch slot";
            Show("Foreign branch accounts",$"{Statement(0)}\n{Statement(1)}\nOpen a branch with four working gold from its setup fee. Two timber make one local consignment. Overseas customers buy one daily for {2+era/2} gold, plus one under an agreement. A branch costs one every second day. Conflict suspends sales.",
                "Two profitable markets",R("profit0")>0 && R("profit1")>0,"A subsidiary is illiquid or cut off. Recapitalise it or close the branch.");
            // Favour the branch that has not returned a dividend, then the
            // one with the smaller working balance. Either may be blockaded.
            int ShipmentRank(int branch)
            {
                int other=1-branch;
                if(Host(other)==null)return 10;
                bool behind=R("profit"+branch)==0 && R("profit"+other)>0;
                bool equal=(R("profit"+branch)>0)==(R("profit"+other)>0);
                return behind || equal && R("cash"+branch)<R("cash"+other)?11:10;
            }
            int open=Host(0)==null?0:1;
            var firstHost=World.Nations.FirstOrDefault(Available);
            foreach(var host in World.Nations.Where(Available))
                Offer(host==firstHost?"office":"office-"+host.Id,"Establish · "+host.Name,
                    "Open a separate account with four working gold and no inventory.",6,n.Amount(Resource.Wood)>20?(Host(0)!=null || Host(1)!=null?11:8):0,
                    ()=>{Set("host"+open,host.Id+1);Set("cash"+open,4);Set("turnover"+open,0);Set("cost"+open,0);Set("paid"+open,0);Set("profit"+open,0);},
                    Host(open)!=null || host==Host(0) || host==Host(1)?"Two separate host countries maximum.":null);
            for(int i=0;i<2;i++)
            {
                int branch=i;var host=Host(i);string cash="cash"+i,goods="goods"+i;
                bool connected=host!=null && Available(host);
                Offer("ship"+i,"Consign · "+(host?.Name??"unassigned"),"Consume two nearby wood to produce one saleable export lot.",0,
                    R(goods)<2 && n.Amount(Resource.Wood)>=12?ShipmentRank(branch):0,
                    ()=>{Pay(new(){[Resource.Wood]=2});Move(goods,1,20);},
                    !connected || R(goods)>=20 || !Stock(new(){[Resource.Wood]=2})?"Needs a connected branch, two wood and space.":null);
                Offer("dividend"+i,"Repatriate · branch "+(i+1),"Move three gold to the treasury, leaving a minimum four working balance.",0,R("profit"+i)==0?13:12,
                    ()=>{Move(cash,-3,10000);Credit(3);Add("dividends",3);Add("profit"+branch);Add("paid"+branch,3);},
                    !connected || R(cash)<7 || R("turnover"+i)<3?"Needs sales and seven gold in an accessible branch.":null);
                Offer("close"+i,"Close · branch "+(i+1),"Recover accessible cash only. Write off inventory and clear six risk.",0,!connected || R(cash)==0?14:0,
                    ()=>{if(connected)Credit(R(cash));Set(cash,0);Set(goods,0);Set("host"+branch,0);Risk(-6);},host==null?"Vacant branch.":null);
            }
            Offer("rescue","Provide working capital","Add three capital to every occupied branch and clear six risk.",7,R("risk")>=6?13:0,
                ()=>{for(int i=0;i<2;i++)if(Host(i)!=null)Move("cash"+i,3,10000);Risk(-6);},Host(0)==null && Host(1)==null?"No subsidiary.":null);
            int contacts=World.Nations.Count(Available);
            Offer("research","Survey foreign markets","Prepare a directory of participating nations and improve Commerce standing by two. National intelligence still governs available contacts.",2,
                Host(0)==null && s.Read("contacts",-1)!=contacts?2:0,
                ()=>{Set("contacts",contacts);MandateRelation(s,(int)PoliticalInterest.Commerce,2);});
        }

        private void Roadmap()
        {
            int track=R("track"),gen=R("generation");
            var bill=new Dictionary<Resource,float>{{Resource.Wood,2+Math.Min(5,gen)}};
            if(gen>=2)bill[Resource.Stone]=2;
            if(gen>=4 && era>=2)bill[Resource.Iron]=2;
            Show("Product development roadmap",$"Generation {gen} · track {track} · lab {R("lab")} days · trials {R("trials")}/3\nTest prototypes against real timber, agriculture or research. Each new product focuses the entire programme on its sector for a 3% improvement per generation up to 15%. Production of previous models stops.",
                "A research legacy",gen>=5 && R("risk")==0,"A product missed launch. Commission an independent review or deliver a replacement.");
            foreach(int mode in new[]{1,2,3})
                Offer(mode==1?"roadmap":"roadmap"+mode,mode==1?"Forestry tools":mode==2?"Farm equipment":"Research instruments",
                    $"Open a {8+era} day lab. Test on days with "+(mode==1?"timber output.":mode==2?"food production.":"an active scholar or new discovery."),5,
                    mode==2 && n.Production[0]>0?10:mode==1 && n.Production[(int)Resource.Wood]>0?8:mode==3 && s.Census.Members[2]>0?7:0,
                    ()=>{Set("track",mode);Set("lab",8+era);Set("research",n.Research.Completed.Count);Set("trials",0);Set("tested",0);},track!=0?"Current programme unfinished.":null);
            Offer("sample","Build a prototype",$"Pay {Cost(bill)} in materials. Actual production tests begin tomorrow.",0,12,
                ()=>{Pay(bill);Set("prototype",1);},track==0 || R("prototype")>0 || !Stock(bill)?"Choose a roadmap and secure materials.":null);
            Offer("launch","Launch the next generation","Replace the previous line, close the lab and clear six risk.",2,14,
                ()=>{Add("generation");Set("released",track);Set("track",0);Set("prototype",0);Set("lab",0);Risk(-6);},
                track==0 || R("trials")<3 || R("replicate")>0?"Needs three real trial days and completion of any independent trial.":null);
            Offer("refocus","Review the failed programme","Close the lab without a refund and clear seven risk.",3,R("risk")>=6?15:0,
                ()=>{Set("track",0);Set("prototype",0);Set("lab",0);Set("replicate",0);Risk(-7);},track==0 && R("risk")==0?"No programme or risk.":null);
        }
    }
}
