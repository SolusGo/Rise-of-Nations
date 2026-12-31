using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class Finance
    {
        void Bank()
        {
            int held=R("deposit"),term=7-era;
            if(b==null)
            {
                if(!Due())return;
                var debtor=Local("borrower");
                bool work=Output(Resource.Wood)||Output(Resource.Stone);
                int due=(work?5:4)-R("early");
                int payment=debtor==null?0:(int)Math.Clamp(debtor.Wealth-1,0,due);
                if(debtor!=null)debtor.Wealth-=payment;
                Deposit(payment);
                Set("early",0);
                ProcessDay(payment==due && work?1:0,"Loan maturity","Principal and interest recovered.",$"Development missed. Recovered {payment} of {due}.","repaid");
                return;
            }
            var saver=Members().Where(c=>c.Id!=R("approved")&&c.Id!=R("borrower")).MaxBy(c=>c.Wealth);
            var client=Members().Where(c=>c.Id!=R("saver")).MinBy(c=>c.Wealth);
            Show("Secured development credit",$"Deposit {held} · free reserves {Pool-held} · loan due day {R("due")} · early credit {R("early")} · repaid {R("repaid")}\nDeposits remain fully backed. A four-gold loan improves material production by 10%. Timber or stone output at maturity triggers one gold interest.",
                "Reliable credit",R("repaid")>=3,"Poor recovery. Reappraise the next borrower.");
            Open();
            Choice("save","Accept a household deposit","Hold two gold on call from "+saver?.PersonalName+".",0,12,()=>{saver!.Wealth-=2;Set("deposit",2);Set("saver",saver.Id);Deposit(2);},
                saver==null||saver.Wealth<4||held>0?"Needs an uncommitted saver with four gold.":null);
            Choice("return","Return the deposit","Release two gold from the protected reserve.",0,0,()=>{ResolveClaim("saver",held);Set("deposit",0);Set("saver",0);},held==0?"No deposit.":null);
            Choice("appraise","Appraise the borrower","Approve a borrower and clear six risk.",3,Crisis?16:held>0?9:0,
                ()=>{Set("approved",client!.Id);Risk(-6);},client==null||R("due")>0||Local("approved")!=null&&!Crisis?"No new candidate.":null);
            Choice("lend","Lend to "+Local("approved")?.PersonalName,$"Advance four gold for {term} days. Recovery leaves one gold for living expenses.",0,14,
                ()=>{var c=Local("approved")!;c.Wealth+=4;Set("borrower",c.Id);Set("approved",0);Set("due",Day+term);Deposit(-4);},
                Local("approved")==null||held==0||Pool-held<4||R("due")>0?"Needs a deposit, an approved debtor and four free gold.":null);
        }

        void Auction()
        {
            if(b==null){if(R("fair")>0)Add("fair",-1);return;}
            int floor=s.Read("floor",2);
            Show("Second-price auction",$"Reserve {floor} · promotion {R("fair")} days · last price {R("price")} · lots {R("auctions")}\nTwo distinct solvent residents are required. The highest bidder pays the runner-up bid or the reserve, whichever is greater. An unsold lot stays in stores.",
                "A liquid exchange",R("auctions")>=5,"Repeated failed auctions. Promote the next sale.");
            Choice("catalogue","Publish the catalogue",$"Raise bid limits for {3+era} days and clear six risk.",3,Crisis?16:0,
                ()=>{Set("fair",3+era);Risk(-6);});
            Choice("reserve","Set reserve","Rotate the minimum price to "+(floor%6+1)+" gold.",0,0,()=>Set("floor",floor%6+1));
            foreach(var item in new[]{Resource.Wood,Resource.Textiles,Resource.Stone})
            {
                var bids=Members().Where(c=>c.Wealth>=2&&c.Id!=R("last")).Select(c=>(c,price:(int)Math.Min(c.Wealth-1,
                    1+(c.Id+Day+(int)item)%3+era/2+(R("fair")>0?2:0)))).OrderByDescending(x=>x.price).ToArray();
                int price=bids.Length<2?0:Math.Max(floor,bids[1].price);
                bool sold=price>0&&bids[0].price>=floor;
                Choice("lot"+item,"Offer two "+item,sold?$"{bids[0].c.PersonalName} wins at {price} from {bids.Length} bids. The goods enter domestic use.":"No matching pair at this reserve. Six risk.",0,
                    sold&&n.Amount(item)>20&&R("caseDays")==0?8:0,()=>{
                        if(!sold){Risk(6);return;}
                        var winner=bids[0].c;Use(item,2);winner.Wealth-=price;Credit(price);Set("price",price);Set("last",winner.Id);
                        winner.Happiness=Math.Min(100,winner.Happiness+2);Add("auctions");Risk(-3);
                    },Has(item,2)?null:"Two nearby units required.");
            }
        }

        void Mint()
        {
            int notes=R("notes"),pressure=R("pressure"),amount=12+era;
            if(b==null)
            {
                int excess=notes-2*s.Census.Adults-era*2;
                int delta=excess>0?3:Output(Resource.Food)?-3:-1;
                Set("pressure",Math.Clamp(pressure+delta,0,50));
                if(R("pressure")>10 || n.Money.PricePressure>1.4f)Risk(2);
                else{Risk(-1);if(notes>0)Add("stable");}
                return;
            }
            bool eligible=sim.HasMonetaryEconomy && n.Money.PricePressure<1.45f && (n.Money.LastIssueDay==0 || Day-n.Money.LastIssueDay>=12) && s.Census.Adults>0;
            Show("Currency and price corridor",$"Abstract notes {notes}/60 · absorption {2*s.Census.Adults+era*2} · pressure {pressure}/50 · national prices ×{n.Money.PricePressure:0.00}\nNotes improve industry 0.2% each, less 0.4% per pressure. Household demand absorbs notes. Only emergency issues expand gold.",
                "Stable tender",R("stable")>=12,"Prices are destabilising. Retire notes or audit reserves.");
            Choice("print","Issue operating notes",$"Add {amount} abstract notes. Excess circulation raises price pressure by three daily.",0,notes+amount<=2*s.Census.Adults+era*2?9:0,
                ()=>Add("notes",amount),notes+amount>60?"Issue limit.":null);
            Choice("retire","Cancel a note issue","Retire up to sixteen notes and ease pressure by six.",0,pressure>=7?13:0,
                ()=>{Set("notes",Math.Max(0,notes-16));Set("pressure",Math.Max(0,pressure-6));},notes==0?"Nothing circulating.":null);
            Choice("audit","Audit monetary reserves","Reset domestic pressure to zero and clear eight risk. Existing exchange rates remain in force.",4,Crisis?16:0,()=>{Set("pressure",0);Risk(-8);});
            Choice("emergency","Issue emergency currency","Use the campaign’s emergency issuance rules and raise domestic pressure by ten.",0,n.Treasury<6?12:0,
                ()=>{if(sim.IssueEmergencyCurrency(n.Id)==null)Set("pressure",Math.Min(50,pressure+10));},eligible?null:"Needs a monetary campaign, stable prices and twelve days between issues.");
        }

        void Portfolio()
        {
            int total=R("units1")+R("units2")+R("units3");
            int roads=R("units3")>0?Buildings().Count(x=>x.Kind==B.Road):0;
            if(b==null)
            {
                if(total==0)return;
                bool hit=Output(Resource.Wood)&&R("units1")>0 || Output(Resource.Food)&&R("units2")>0 || roads>R("roads");
                Set("roads",roads);
                if(hit){Add("yields");Risk(-2);if(Day%3==0)Income(1+era/2);}else Risk(2);
                return;
            }
            Show("Three-sector portfolio",$"Timber {R("units1")} · crops {R("units2")} · roads {R("units3")} · productive days {R("yields")}\nUnits add 3% to their sector. Positive output or new roads attract outside sales every third day. Idle holdings add two risk daily.",
                "Diversified capital",R("yields")>=6&&R("units1")*R("units2")*R("units3")>0,"Idle capital. Rebalance or divest.");
            foreach(int k in new[]{1,2,3})
            {
                string key="units"+k;
                Choice("buy"+k,k==1?"Back sawmills":k==2?"Invest in farms":"Fund roads","Buy one unit. Liquidation returns two of four gold.",4,
                    (k==2&&Output(Resource.Food)||k==1&&Output(Resource.Wood))?10-R(key):0,
                    ()=>{if(k==3)Set("roads",Buildings().Count(x=>x.Kind==B.Road));Add(key);},
                    total>=4+era||R(key)>=4?"Investment limit.":null);
                Choice("exit"+k,"Liquidate sector "+k,"Sell one unit at a two-gold loss and clear four risk.",0,Crisis&&n.Treasury<6?12:0,
                    ()=>{Add(key,-1);Credit(2);Risk(-4);},R(key)==0?"No holdings.":null);
            }
            Choice("rebalance","Rotate the largest holding","Move one unit from the largest position to the smallest and clear six risk.",3,Crisis?14:0,()=>{
                int[] ids=[1,2,3];int a=ids.MaxBy(x=>R("units"+x)),d=ids.MinBy(x=>R("units"+x));
                Add("units"+a,-1);Add("units"+d);Set("roads",Buildings().Count(x=>x.Kind==B.Road));Risk(-6);
            },total==0?"Acquire an asset.":null);
        }
    }
}
