namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed partial class Finance
    {
        void Bonds()
        {
            int debt=R("debt"),remaining=debt-Pool;
            if(b==null)
            {
                if(debt==0)return;
                if(Day%3==0 && remaining>0 && n.Treasury>s.Reserve)
                {n.Spend(Resource.Gold,1);Deposit(1);}
                if(!Due())return;
                if(Pool==debt)
                {
                    ResolveClaim("bondholder",debt);Set("debt",0);
                    ProcessDay(1,"Bond redemption","The sinking fund redeemed principal and interest.","","redeemed");
                }
                else{Risk(3);if(R("due")==Day)Report("Arrears","A sovereign bond matured without sufficient funds.",-4);}
                return;
            }
            var investor=Members().Where(c=>c.Wealth>=8).MaxBy(c=>c.Wealth);
            Show("National sinking fund",$"Creditor {Owner("bondholder")?.PersonalName??"none"} · owed {debt} · unfunded {remaining} · maturity {R("due")}\nEvery third day set aside one gold above the treasury floor. Borrowing improves civic construction 10%. Constitutional change calls the debt immediately. Any uncovered default costs fifteen trust.",
                "Full faith and credit",R("redeemed")>=3,"Debt in arrears. Fund repayment or refinance.");
            Choice("issue","Issue a household bond",$"{investor?.PersonalName} invests six gold. Hold two in escrow. Receive four today and repay seven in {9+era+2*R("calendar")} days.",0,
                n.Treasury<s.Reserve+8?12:0,()=>{investor!.Wealth-=6;Credit(4);Deposit(2);Set("bondholder",investor.Id);Set("debt",7);Set("due",Day+9+era+2*R("calendar"));Set("calendar",0);},
                investor==null||debt>0?"A solvent lender and no outstanding debt are required.":null);
            Choice("registry","Publish the maturity calendar","Improve Commerce standing by three and extend the next bond by two days.",2,investor==null?8:0,
                ()=>{MandateRelation(s,(int)PoliticalInterest.Commerce,3);Set("calendar",1);},debt>0||R("calendar")>0?"Existing commitment.":null);
            Choice("sink","Fund repayment","Deposit exactly the uncovered amount. Payment occurs at maturity.",Math.Max(0,remaining),
                debt>0?14:0,()=>{Deposit(remaining);Risk(-8);},remaining<=0?"No unfunded amount.":null);
            Choice("refinance","Extend the bond","Delay maturity six days from today or the existing term. Add one interest and clear six risk.",4,Crisis?13:0,
                ()=>{Set("due",Math.Max(Day,R("due"))+6);Add("debt");Risk(-6);},debt==0||debt>=9?"No eligible bond. Two extensions maximum.":null);
        }

        void Union()
        {
            int count=R("members");
            int missing=Enumerable.Range(0,count).Count(i=>Local("member"+i)==null);
            if(b==null)
            {
                if(count>0 && (missing>0 || Day-R("joined")>=5+era))Risk(2);
                return;
            }
            var group=Members().Where(c=>c.Wealth>=2&&c.Position.DistanceTo(n.Capital)<24+era*4).OrderBy(c=>c.Id).Take(3).ToArray();
            Show("Rotating savings circle",$"Contributors {count}/3 · missing {missing} · prior recipient #{R("last")} · grants {R("grants")}\nEach member contributes one private gold. The circle collectively funds a different household each round. Delays beyond {5+era} days create risk.",
                "Mutual progress",R("grants")>=4,"A member left or the round stalled. Return the shares.");
            Choice("organise","Organise the next circle","Authorise a third member and clear six risk.",3,R("large")==0?8:0,
                ()=>{Set("large",1);Risk(-6);},count>0||R("large")>0&&!Crisis?"Finish the current round.":null);
            int target=2+R("large");
            Choice("collect","Collect savings",$"Collect one gold each from {target} eligible members near the capital.",0,10,()=>{
                for(int i=0;i<target;i++){group[i].Wealth--;Set("member"+i,group[i].Id);Set("share"+i,1);Deposit(1);}
                Set("members",target);Set("joined",Day);
            },count>0||group.Length<target?"Needs a fresh circle of solvent residents.":null);
            for(int i=0;i<count;i++)
            {
                var member=Local("member"+i);
                Choice("grant"+i,"Fund · "+member?.PersonalName,"Transfer the pot to this household and add five happiness. All members surrender their claim.",0,
                    R("caseDays")>0?0:member?.Home==0?13:10,()=>AwardCircle(member!),
                    member==null||missing>0||member.Id==R("last")?"Needs all members and a new recipient.":null);
            }
            Choice("refund","Return savings","Release every outstanding private share and clear eight risk.",0,missing>0||Crisis?16:0,()=>{
                for(int i=0;i<count;i++){ResolveClaim("member"+i,1);Set("share"+i,0);}Set("members",0);Risk(-8);
            },count==0?"No active circle.":null);
        }

        void Venture()
        {
            int ownership=R("stake");
            if(b==null)
            {
                if(R("due")==0)return;
                var inventor=Local("inventor");
                if(inventor!=null && (Output(Resource.Wood)||inventor.Worked>0))Add("proof");
                bool verified=inventor!=null&&(R("proof")>=5+ownership||n.Research.Completed.Count>R("base"));
                if(!verified && inventor!=null&&!Due())return;
                if(verified)Add("rights",ownership);
                ProcessDay(verified?1:0,"Prototype review","The invention passed. Retained licences improve research.","No working invention. Invested capital was lost.","patents");
                return;
            }
            var founder=Members().MaxBy(c=>c.Worked);
            Show("Patent partnership",$"Inventor {Local("inventor")?.PersonalName??"vacant"} · evidence {R("proof")}/{5+ownership} · review {R("due")} · licences {R("rights")}\nA discovery or sufficient productive days proves the invention. Higher equity requires more evidence. Retained rights grant 1.5% research each, capped at 12%.",
                "A portfolio of inventions",R("patents")>=3&&R("rights")>=4,"The prototype failed. Mentor the next inventor.");
            foreach(int stake in new[]{1,3})Choice("seed"+stake,stake==1?"Minority partnership":"Controlling investment",
                $"Pay {founder?.PersonalName} two gold, spend two wood on testing and retain {stake} licences on success within {6+era} days.",3+stake,
                Output(Resource.Wood)?8+Math.Min(era,stake):
                    stake==1 && founder is {Worked:>0} && n.Amount(Resource.Wood)>=30 && !Crisis?6:0,()=>{
                    founder!.Wealth+=2;Use(Resource.Wood,2);Set("inventor",founder.Id);Set("base",n.Research.Completed.Count);
                    Set("proof",0);Set("stake",stake);Set("due",Day+6+era);
                },founder==null||R("due")>0||!Has(Resource.Wood,2)?"Need an inventor, two timber and a free laboratory.":null);
            Choice("mentor","Mentor the inventor","Add three proof to an active venture or review a failure. Clear six risk.",4,Crisis||R("due")==Day+2?14:0,
                ()=>{if(R("due")>0)Add("proof",3);Risk(-6);},R("due")==0&&!Crisis?"No venture or outstanding risk.":null);
            Choice("licence","Sell one licence","Surrender one research right for up to three outside market gold.",0,R("rights")>8?10:0,
                ()=>{Add("rights",-1);Income(3);},R("rights")==0?"No retained rights.":null);
        }

        void Sovereign()
        {
            if(b==null)
            {
                if(R("due")==0)return;
                if(n.MealCoverage>=.95f&&Output(R("asset")==1?Resource.Food:Resource.Wood))Add("productive");
                if(!Due())return;
                bool hit=R("productive")>=5;
                Credit(hit?10:R("hedged")>0?9:4);
                if(hit){Income(3+era);Add("estate"+R("asset"));}
                ProcessDay(hit?1:0,"Asset maturity","Returned ten principal plus market proceeds.","Five productive days missed. Partial principal returned.","vested");return;
            }
            Show("Generational endowment",$"Asset {R("asset")} · productive days {R("productive")}/5 · maturity {R("due")} · hedge {R("hedged")} · vested {R("vested")}\nInvest above the reserve floor plus 20 gold. Assets require food security and sector output. Default returns four of ten gold, nine if hedged.",
                "National inheritance",R("vested")>=3,"Impaired assets. Review the loss or hedge the next holding.");
            foreach(int asset in new[]{1,2})Choice("asset"+asset,asset==1?"Agricultural estates":"Industrial timber lands",
                $"Lock ten gold for {12-era} days. Success returns principal and up to {3+era} market income.",10,
                Output(asset==1?Resource.Food:Resource.Wood)?9:0,()=>{Set("asset",asset);Set("productive",0);Set("due",Day+12-era);Set("hedged",0);},
                R("due")>0||n.Treasury<s.Reserve+30?"Needs an uncommitted ten-gold surplus above the cushion.":null);
            Choice("hedge","Review and hedge assets","Protect an active investment against default and clear six risk.",3,Crisis||R("due")==Day+2&&R("productive")<4?14:0,
                ()=>{if(R("due")>0)Set("hedged",1);Risk(-6);},!Crisis&&(R("due")==0||R("hedged")>0)?"No risk or uninsured asset.":null);
            Choice("liquidate","Liquidate early","Break the term and recover six of ten gold.",0,n.Treasury<5?15:0,
                ()=>{Set("due",0);Credit(6);},R("due")==0?"Nothing invested.":null);
        }

        void Pension()
        {
            float age=sim.Rules.RetirementAge;
            int period=5-era/2;
            var worker=Local("worker");
            var recipient=Local("retired");
            if(b==null)
            {
                if(worker!=null && worker.Age<age && worker.Wealth>=3 && worker.Worked>0 && Pool<30)
                {worker.Wealth--;Deposit(1);Add("contributions");}
                if(worker!=null && worker.Age>=age && recipient==null)
                {Set("retired",worker.Id);Set("worker",0);Set("next",Day);}
                recipient=Local("retired");
                if(recipient==null||recipient.Age<age||R("next")>Day)return;
                if(Pool<2){Risk(2);return;}
                ResolveClaim("retired",2);Set("next",Day+period);Add("pensions");Risk(-3);
                recipient.Happiness=Math.Min(100,recipient.Happiness+3);return;
            }
            var contributor=Members().Where(c=>c.Age<age&&c.Wealth>=3).MaxBy(c=>c.Worked);
            var retiree=Members().Where(c=>c.Age>=age).MinBy(c=>c.Wealth);
            Show("Intergenerational pension",$"Contributor {worker?.PersonalName??"vacant"} · pensioner {recipient?.PersonalName??"vacant"} · paid {R("pensions")} · next day {R("next")}\nA working contributor pays one non-refundable premium while retaining two gold. Pay two gold every {period} days after age {age}. The contributor can become the first pensioner.",
                "Lifetime provision",R("pensions")>=5&&R("contributions")>0,"Pension overdue. Replenish reserves and review entitlements.");
            Open();
            Choice("enrol","Enrol "+contributor?.PersonalName,"Appoint an eligible worker for ongoing contributions.",0,11,()=>Set("worker",contributor!.Id),
                contributor==null||worker!=null&&worker.Age<age?"Needs an eligible replacement.":null);
            Choice("review","Review pension eligibility","Register the least wealthy retiree for the next payment or clear six risk without delaying an active payment.",3,Crisis||recipient==null?13:0,
                ()=>{if(retiree!=null&&recipient==null){Set("retired",retiree.Id);Set("next",Day+1);}Risk(-6);},
                !Crisis&&(recipient!=null||retiree==null)?"No vacant pension with an eligible claimant.":null);
            Choice("stop","Suspend contributions","Release the contributor. Existing pension rights continue.",0,0,()=>Set("worker",0),worker==null?"No contributor.":null);
        }

        void Futures()
        {
            if(b==null)
            {
                if(Due()){Deposit(-3);Set("due",0);Risk(6);Report("Contract default","Margin forfeited for failure to deliver.",-4);}
                return;
            }
            int type=R("item"),size=R("size");
            Resource item=type==1?Resource.Wood:type==2?Resource.Stone:Resource.Iron;
            Show("Physical futures clearing",$"Contract {size} {item} · settlement {R("strike")} gold · deliver from day {R("from")} before {R("due")}\nPost three margin. Deliver actual nearby goods in the agreed window to recover margin plus outside market receipts. Missed terms forfeit margin.",
                "Dependable supplier",R("delivered")>=4,"Missed delivery. Renegotiate terms.");
            Choice("broker","Negotiate delivery terms","Add two days and one gold to the next contract. Clear six risk.",3,Crisis?15:0,
                ()=>{Risk(-6);Set("terms",1);},R("due")>0||R("terms")==1&&!Crisis?"Contract or negotiated terms already active.":null);
            foreach(int k in new[]{1,2,3})
            {
                Resource good=k==1?Resource.Wood:k==2?Resource.Stone:Resource.Iron;
                int quantity=10-2*k;
                int price=2+k+R("terms")+(Output(good)?0:1);
                Choice("future"+k,"Sell forward · "+good,$"Deliver {quantity} {good} for up to {price} gold. Post three refundable margin.",3,
                    n.Amount(good)>=quantity*3?8+k:0,()=>{
                        Deposit(3);Set("item",k);Set("size",quantity);Set("from",Day+2);Set("strike",price);
                        Set("due",Day+5+era+2*R("terms"));Set("terms",0);
                    },R("due")==0?null:"Outstanding contract.");
            }
            Choice("deliver","Settle in goods","Remove the agreed quantity from local stores, return posted margin and earn the locked price under market limits.",0,15,()=>{
                SettleGoods();
            },R("due")==0||Day<R("from")||Due()||!Has(item,size)?"Needs a contract inside its delivery window and nearby goods.":null);
        }
    }
}
