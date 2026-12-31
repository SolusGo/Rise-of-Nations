namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class Enterprise
    {
        // Inland trade uses the same sponsor, deadline and endorsements as
        // a voyage. An unrelated export can never settle a market contract.
        private void MarketExpeditions(Citizen? a,Citizen? z,bool connected)
        {
            int fair=R("fair"),family=R("house");
            var market=fair>0?Site("fair"):Sites().FirstOrDefault(x=>OpenMarket(x) && NearbyMarket(x));
            // A sponsored market day borrows the hall until permanent trade
            // unlocks. Keep a booked stand tied to that site after an Age change.
            bool temporary=R("stand")!=0;
            bool early=fair==0 && market==null && n.Knowledge!=null && sim.BuildLock(n.Id,BuildingKind.Marketplace)!=null;
            if(early && n.Research.Completed.Contains("market-days"))
                market=Sites().FirstOrDefault(x=>x.Kind==BuildingKind.TownHall && NearbyMarket(x) && sim.SiteOpen(x));
            bool open=temporary || early ? market is {Kind:BuildingKind.TownHall} && sim.SiteOpen(market) : OpenMarket(market);
            bool NearbyMarket(Building site)=>site.Position.DistanceTo(n.Capital)<=30+era*4;
            var buyers=market==null?Array.Empty<Citizen>():Customers().Where(c=>
                c.Id!=a?.Id && c.Id!=z?.Id && c.Id!=R("firstClient") && c.Wealth>=2 &&
                Nearby(c,market.Position) && sim.CareResident(n,c.Id)!=null)
                .OrderByDescending(c=>c.Wealth).ThenBy(c=>c.Id).Take(2).ToArray();
            if(fair==0)
            {
                var stock=new Dictionary<Resource,float>{{Resource.Wood,early?3:2}};
                bool ready=market!=null && Stock(stock,market.Position);
                for(int i=1;i<=2;i++)
                {
                    int index=i;
                    var sponsor=i==1?a:z;
                    int score=connected || R("vote"+i)>0 || R("debate")>0 ||
                        (early?n.MealCoverage<.99f || n.Amount(Resource.Wood)<sim.Rules.Buildings[BuildingKind.House].Cost.GetValueOrDefault(Resource.Wood)+3:
                            n.MissedPay is {Count:>0} || n.Treasury<RoutineReserve(n)+7) ? 0 :
                        R("backed"+i)==0?9:R("businessDays")==0?6:0;
                    int duration=early?4:5+era;
                    string place=early?$"The house funds one gold of setup and pays one to the treasury for a permit. Build a stand and load two bundles for three wood at hall #{market?.Id}. Each house can complete one temporary fair.":
                        $"The house invests one gold. Load two wood at market #{market?.Id}.";
                    Offer((early?"stand":"fair")+i,(early?"Market day · ":"Market expedition · ")+(sponsor?.Family??"vacant"),
                        $"{place} Serve two different residents over {duration} days. Each pays the sponsor one gold.",early?0:2,score,()=>{
                            Pay(stock,market!.Position);sponsor!.Wealth-=early?2:1;
                            Set("house",index);Set("investment",1);Set("caravan",duration);Set("fair",market.Id);
                            if(early){Credit(1);Set("stand",index);Add("permits");}
                            Add("fairs");
                        },R("caravan")!=0?"Finish the current expedition first.":sponsor==null || sponsor.Wealth<(early?3:2)?
                            (early?"Register a sponsor with at least three gold.":"Register a sponsor with at least two gold."):
                            early && !n.Research.Completed.Contains("market-days")?"Study Market days to use a temporary stand.":
                            early && R("standDone"+i)>0?"This house already completed a market day.":
                            !open?(early?"Reopen a town hall near the capital.":"Staff a market near the capital."):
                            !ready?(early?"Supply three wood near the hall.":"Supply two wood near the market."):buyers.Length<2?"Need two nearby buyers outside the delegation.":null);
                }
                return;
            }
            var owner=family==1?a:z;
            var buyer=buyers.FirstOrDefault();
            bool last=R("firstClient")!=0;
            string venue=temporary?"Hall stand":"Market";
            b!.Describe(b.Title,b.Briefing+$"\n{venue} #{fair} · {owner?.Family??"sponsor absent"} · {(last?1:2)} bundles left · last day {Day+R("caravan")-1}");
            Offer("stall","Deliver · "+(buyer?.PersonalName??"local resident"),
                "One wood bundle brings two happiness. The buyer pays the sponsor one gold and keeps at least one."+
                (last?" Complete the expedition and earn the endorsement.":" Return with a different buyer."),0,16,()=>{
                    buyer!.Wealth-=1;owner!.Wealth+=1;
                    buyer.Happiness=Math.Min(100,buyer.Happiness+2);
                    Add("fairSales");
                    if(!last){Set("firstClient",buyer.Id);return;}
                    Add("journeys");Add("completedFairs");Add("vote"+family);Risk(-2);
                    if(temporary)Set("standDone"+family,1);
                    CloseFair();
                    Report("Market expedition",$"{owner.Family} sold both bundles at {venue} #{fair} and earned a legislative endorsement.",3);
                },owner==null?"The original sponsor is unavailable.":!open?(temporary?"Restore the original hall.":"Restore the original market and staff it."):
                buyer==null?"A different local customer needs two gold.":null);
        }

        private void CloseFair()
        {
            Set("house",0);Set("investment",0);Set("caravan",0);Set("fair",0);Set("firstClient",0);Set("stand",0);
        }

        private void ReviewFair()
        {
            Move("caravan",-1,10);
            if(Person("family"+R("house"))!=null && R("caravan")>0)return;
            Add("lostBundles",R("firstClient")==0?2:1);
            CloseFair();Risk(6);
            Report("Market expedition failed","The house lost its stake and unsold wood. Reconcile the houses to restore confidence.",-3);
        }
    }
}
