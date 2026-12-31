namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class FeudalCourt
    {
        private bool Stock(Resource material,int count,Point site)=>sim.CanPayNearby(n.Id,new(){[material]=count},site);
        private void Detail(string line)=>board!.Describe(board.Title,board.Briefing+"\n"+line);

        private void FiefPetitions()
        {
            if(s.Number==121)return;
            var lord=Lord();
            var land=Town();
            switch(s.Number)
            {
                case 122:
                {
                    int duty=R("duty");
                    var elder=Lord("house1");
                    Offer("stonebank","Stock the winter vault",$"Assign three local stone to {elder?.PersonalName??"the mining household"} after a successful mining shift. Cover {2+era} missed duties. The vault holds ten reserves.",0,
                        R("stores")<=2?11:0,()=>{
                            sim.SpendNear(n.Id,Resource.Stone,3,n.Capital);Move("stores",2+era,10);Add("vaults");
                            elder!.Happiness=Math.Min(100,elder.Happiness+4);Set("stoneDay",Day+5);
                        },(duty&2)==0 || elder==null?"The mining household must have met its duty.":
                        R("stoneDay")>Day || R("stores")>=10?"Give the household five days to rest or use the reserve.":!Stock(Resource.Stone,3,n.Capital)?"Requires three local stone.":null);
                    break;
                }
                case 123:
                {
                    int missing=3-R("earned");
                    Offer("substitute","Commute military service",$"Convert {lord?.PersonalName}’s remaining service to works. Preserve earned days, extend by two days and lose two authority. One commutation per term.",2,
                        missing>=R("days") && SoldierNear(n.Capital)==null?16:0,()=>{
                            Set("contract",2);Move("days",2,8);Set("commuted",1);Leg(-2);
                        },lord==null || R("contract")!=1 || R("days")>3 || missing<=0?"Requires unfinished military service in the final three days.":null);
                    break;
                }
                case 124:
                {
                    Detail($"Frontier hearings {R("hearings")} · last census {R("heardAt")} residents.");
                    Offer("hearing","Return powers to the new residents",$"Have {lord?.PersonalName} relinquish exceptional powers after settlement growth in {land?.Name}. Gain five local loyalty, restore three trust and remove six overreach.",2,
                        R("overreach")>=3?19:0,()=>{
                            Set("heardAt",land!.Residents);Set("heardGrowth",R("grown"));Set("powers",0);Move("overreach",-6,15);MandateLoyalty(land,5);Trust(3);Add("hearings");
                        },land==null || lord==null || R("powers")==0 || R("grown")<=R("heardGrowth") || R("heardAt")>=land.Residents?"Needs new residents under a serving frontier commander.":null);
                    break;
                }
                case 125:
                {
                    var understudy=Peers().Where(p=>p!=lord && Soldier(p) && Equipped(p)).OrderByDescending(c=>c.Experience).FirstOrDefault();
                    Detail($"Successor in arms · {Lord("page")?.PersonalName??"none"} · handovers {R("handovers")}.");
                    Offer("page","Name a successor in arms",$"{understudy?.PersonalName??"An equipped soldier"} may assume the fief when the title falls vacant. The successor must still be equipped when called.",3,10,
                        ()=>Set("page",understudy!.Id),lord==null || R("retainer")<2 || understudy==null || Lord("page")!=null?
                        "Requires two consecutive inspections and a separate equipped successor.":null);
                    break;
                }
                case 126:
                {
                    var meal=sim.CollectiveMeal(n,lord,2);
                    Offer("glean","Concede household gleaning",$"{lord?.PersonalName??"The steward"} receives a real meal after a harvest. Cancel intensive work, clear three refusal and renew the fair for two days.",0,
                        R("refusal")>1?16:0,()=>{
                            sim.CollectiveServe(n,lord!,meal.Store,meal.Kind,"gleaned");
                            Set("load",1);Move("refusal",-3);Move("fair",2,10);Set("lastShare",R("harvests"));
                        },lord==null || R("load")==0 || R("lastShare")>=R("harvests")?"Requires a fresh completed rotation and an active household.":meal.Reason);
                    break;
                }
                case 127:
                {
                    Offer("reduce","Accept a shorter corridor",$"Accept one completed work in {land?.Name}. Reduce trade rights to the short concession and forfeit two authority. The bond clears at the next review only if that work still exists.",0,
                        R("lease")<=2?17:0,()=>{Set("scope",1);Leg(-2);Add("revised");},
                        R("scope")!=2 || R("lease")==0 || lord==null || land==null || Works(land)!=R("baseline")+1?
                        "Requires an active corridor with exactly one new work.":null);
                    break;
                }
                case 128:
                {
                    int office=R("deed");var prior=Lord("prior");var reeve=Lord("reeve");
                    Offer("concord","Seat the excluded council",$"Convert the remaining {R("term")} days to joint rule with {prior?.PersonalName} and {reeve?.PersonalName}. Concede a single council’s larger bonus to ease objections on both sides.",3,
                        R("chapter")+R("commons")>=2?12:0,()=>{
                            Set("deed",3);Move("chapter",-2);Move("commons",-2);Add("compromises");
                        },office is not (1 or 2) || prior==null || reeve==null?"Requires a sole administrator and two available representatives.":null);
                    break;
                }
                case 129:
                {
                    var leader=Lord("warden0");var end=Lord("warden1");
                    Offer("relay","Drill the beacon chain",$"Spend two nearby timber on a live exchange. {leader?.PersonalName} and {end?.PersonalName} must keep the chain connected for two dawns. They gain experience and extend range for {4+era} days.",1,
                        R("range")==0?11:0,()=>{
                            sim.SpendNear(n.Id,Resource.Wood,2,n.Capital);Set("signalA",leader!.Id);Set("signalB",end!.Id);Set("drill",2);
                        },R("drill")>0 || leader==null || end==null || Links(out int count)!=count-1 || count<2?"Requires an intact chain and the first two commanders.":!Stock(Resource.Wood,2,n.Capital)?"Requires two local timber.":null);
                    if(R("drill")>0)Detail($"Signal practice · {R("drill")} days remaining.");
                    break;
                }
                case 130:
                {
                    int charter=R("charter");
                    bool consent=charter>0 && Enumerable.Range(0,3).All(i=>Lord("baron"+i) is {} v && HouseVote(v,charter,i));
                    Offer("surrender","Buy back a privilege","One privilege expires by unanimous consent after three more days honouring the charter. Recover one point of lost influence and retain the charter.",5,
                        R("privilege")>0?12:0,()=>{
                            Move("privilege",-1,10);Set("lastBuy",R("honoured"));Add("redeemed");
                        },!consent || R("privilege")==0 || R("defiance")>0 || R("honoured")<R("lastBuy")+3?"Requires unanimous support, no defiance, an outstanding privilege and three new honoured days.":null);
                    break;
                }
                case 131:
                {
                    Offer("remit","Remit the next timber assessment",$"Waive one collection from {land?.Name}. Restore four loyalty, ease three separatism and surrender one authority. No tribute or repair credit is earned.",0,
                        R("revolt")>=5?13:0,()=>{Set("remission",1);Leg(-1);},
                        land==null || R("rate")==0 || R("remission")>0?"Needs a timber compact with no pending remission.":null);
                    if(R("remission")>0)Detail("The next timber assessment is waived.");
                    break;
                }
                case 132:
                {
                    int amount=Math.Min(2,R("loan"));
                    Offer("prepay","Tender early repayment",$"{lord?.PersonalName??"The debtor"} repays {amount} gold from personal savings. Leave at least two gold with the household and reduce missed instalments by two.",0,
                        R("missed")>0?17:0,()=>{
                            lord!.Wealth-=amount;n.SetTreasury(n.Treasury+amount);Move("loan",-amount,24);Move("missed",-2);
                            if(R("loan")==0){Add("redeemed");Set("holiday",0);Record("Debt discharged","The landholder prepaid the final instalment.",2);}
                        },lord==null || amount==0 || lord.Wealth<amount+2?"Requires principal outstanding and two gold left after payment.":null);
                    break;
                }
                case 133:
                {
                    var house=lord!=null && World.Buildings.TryGetValue(lord.Home,out var home) && home.Kind==BuildingKind.House &&
                        home.Nation==n.Id && home.Health>0 && home.Complete?home:null;
                    Offer("freehold","Register the occupied homestead",$"Record {lord?.PersonalName}’s home #{house?.Id} in {land?.Name}. Extend the patent by three days, add five loyalty and record a freehold.",3,
                        R("tenure")<=3?15:0,()=>{
                            Add("freeholds");Set("deeded",R("titles"));Move("tenure",3,12);MandateLoyalty(land!,5);
                        },land==null || lord==null || house==null || !Settled(lord,land) || R("tenure")<1 ||
                            R("titles")<=R("deeded") || R("settlers")<=R("grantedAt")?"Requires a lived-in local home and new settlement growth since this patent.":null);
                    break;
                }
                case 134:
                {
                    var remote=Marches().FirstOrDefault(t=>!t.Capital && SoldierNear(t.Center)!=null);
                    Offer("depot","Open a forward depot",$"Convert two timber and one stone near {remote?.Name??"a distant post"} into {3+era} convoy shares. Restore three local loyalty.",1,
                        R("supply")<=2?15:0,()=>{
                            sim.SpendNear(n.Id,Resource.Wood,2,remote!.Center);sim.SpendNear(n.Id,Resource.Stone,1,remote.Center);
                            Move("supply",3+era);MandateLoyalty(remote,3);Add("depots");
                        },remote==null || R("posture")==0 || R("supply")>5?"Needs a defended outpost, common command and at most five shares.":
                        !Stock(Resource.Wood,2,remote.Center)||!Stock(Resource.Stone,1,remote.Center)?"Requires two timber and one stone near the outpost.":null);
                    break;
                }
                case 135:
                {
                    bool emergency=Crisis();
                    Offer("mandate","Seek a limited extension",$"Extend {lord?.PersonalName}’s relief term by two days. At least three delegates must back continued service. Add three rivalry. Only once per mandate.",1,
                        emergency && R("term")==1?15:0,()=>{Move("term",2,10);Set("extended",1);Move("rivalry",3);Add("extensions");},
                        !emergency || lord==null || R("term")!=1 || R("full")==1 || R("extended")>0 || R("rivalry")>3 ||
                        Peers().Take(5).Count(c=>c.Happiness>=55 && c.Hunger<20)<3?
                        "Requires a continuing emergency, three supporters, low rivalry and the final day of a relief mandate.":null);
                    break;
                }
            }
        }
    }
}
