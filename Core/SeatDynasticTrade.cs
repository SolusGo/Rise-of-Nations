using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    public static string RoyalLicenceName(int route)=>route switch
    {
        1=>"Timber franchise",2=>"District stone licence",3=>"Guild supply contract",
        4=>"Fair wage franchise",5=>"Alternating cargo licence",_=>"No bonded licence"
    };
    private static int RoyalDeposit(int route)=>route switch{1=>2,2=>3,3=>4,4=>4,5=>5,_=>0};
    private static (R Item,int Amount) CrownCargo(int route,int delivered)=>route switch
    {
        1=>(R.Wood,3),2=>(R.Stone,2),3=>(R.Wood,2),4=>(R.Wood,1),
        _=>delivered==0?(R.Wood,2):(R.Stone,2)
    };

    private static void EndRoyalBond(SeatState s)
    {
        foreach(string key in new[]{"bondStake","bondStart","bondDue","bondPerson","bondRoute","bondTown","bondLots","bondTerm","bondSales"})
            s.Accounts.Remove(key);
    }
    private void ReturnRoyalBond(Nation n,string reason,bool broken)
    {
        var s=n.Seat;
        int amount=s.Read("bondStake"),id=s.Read("bondPerson");
        if(amount==0)return;
        // A surviving trader keeps the deposit even after migration or enlistment.
        // Resolve a deceased trader's estate once, on closure, in census order.
        Citizen? owner=State.Citizens.GetValueOrDefault(id);
        if(owner is not {Health:>0})owner=State.Citizens.Values.FirstOrDefault(c=>c.Health>0&&c.Parent==id);
        if(owner!=null)owner.Wealth+=amount;
        else n.SetTreasury(n.Treasury+amount);
        if(broken)
        {
            s.Set("bondStrike",1);s.Add("failedBonds",1);RoyalMood(owner,-4);
        }
        EndRoyalBond(s);
        Minute(n,reason,owner==null?$"No living trader or child remained. {amount} gold passed to the treasury.":
            $"{owner.PersonalName} received the {amount} gold deposit. Delivered goods stay with the public works.",broken?-4:0);
    }

    private void MerchantBondDay(Nation n)
    {
        var s=n.Seat;
        if(s.Read("fairDays")>0)s.Add("fairDays",-1);
        if(s.Read("bondStake")==0)return;
        if(s.Read("charters")==0||Day>=s.Read("bondDue"))
        {
            ReturnRoyalBond(n,"Franchise lapsed",true);
            return;
        }
        if(Competitor(n,s.Read("bondPerson"))==null)
        {
            ReturnRoyalBond(n,"Franchise holder lost",true);
            return;
        }
        if(n.Leader is {} office&&office.Sequence!=s.Read("bondTerm"))
        {
            s.Set("bondTerm",office.Sequence);
            Minute(n,"Outstanding royal bond",$"{office.Name} inherited the licence. Settlement remains due before day {s.Read("bondDue")}.");
        }
    }

    private void MerchantBonds(Nation n,SeatBoard b)
    {
        var s=n.Seat;
        int V(string k)=>s.Read(k);
        int stake=V("bondStake"),lots=V("bondLots"),due=V("bondDue"),charters=V("charters");
        bool conflict=V("bondStrike")>0;
        int form=stake==0?MandateEra(n)+1:V("bondRoute");
        bool lean=n.Treasury<Math.Max(20,RoutineReserve(n)+8);
        // Waiting for expiry is often better than renewing a nearly completed
        // series and buying it back every third day. Manual auction terms stand.
        for(int i=0;i<b.Choices.Count;i++)
        {
            var choice=b.Choices[i];
            if(choice.Id is "patent" or "house")
            {
                if(stake>0||conflict||charters>=2||!lean&&(V("receipts")>=45||charters>0))
                    b.Choices[i]=choice with {Priority=0};
            }
            if(stake>0&&choice.Id is ("cancel" or "buyout")&&(choice.Id=="cancel"||charters==1))
            {
                b.Choices[i]=choice with {Detail=choice.Detail+" Return the outstanding deposit. The broken bond causes a boycott."};
                RoyalAfter(b,i,()=>ReturnRoyalBond(n,"Licence withdrawn",true));
            }
        }
        b.Describe(b.Title,b.Briefing+$"\n{RoyalLicenceName(form)} · deposit {stake} · orders {lots}/2 · settled {V("settledBonds")} · public routes {V("fairDays")} days"+
            (stake>0?$" · last settlement day {due-1}":""));
        if(conflict)
        {
            b.Warn("Unsettled franchise. The boycott cuts trade by 8% and happiness by two. Hear the merchants.");
            b.Offer("bondHearing","Hear the merchants","End the boycott and restore three trust. No gold changes hands. Lose four authority.",0,null,21,()=>{
                s.Set("bondStrike",0);s.Legitimacy=Math.Max(0,s.Legitimacy-4);s.Trust=Math.Min(100,s.Trust+3);
                return "The merchants accepted a public censure of the Crown.";
            });
            b.Offer("bondCourt","Convene a commercial tribunal","End the boycott and restore six loyalty in an independent home district.",3,
                VotingTowns(n).Any(t=>MandateTown(n,t.Id)!=null)?null:"No independent district.",!lean?22:0,()=>{
                    var town=VotingTowns(n).Where(t=>MandateTown(n,t.Id)!=null).MinBy(t=>t.Loyalty)!;
                    MandateLoyalty(town,6);s.Set("bondStrike",0);return $"{town.Name} accepted the settlement.";
                });
            return;
        }
        var (item,quantity)=CrownCargo(form,lots);
        bool Available(R resource,int count)=>CanPayNearby(n.Id,new(){[resource]=count},n.Capital);
        if(stake==0)
        {
            int bond=RoyalDeposit(form);
            var applicant=Trials(n).Where(c=>c.Id!=n.Leader?.Citizen&&DynasticVolunteer(n,c)&&c.Wealth>=bond+2)
                .OrderByDescending(c=>c.Id==V("factor")).ThenByDescending(c=>c.Wealth).ThenBy(c=>c.Id).FirstOrDefault();
            var town=form==2?VotingTowns(n).FirstOrDefault(t=>MandateTown(n,t.Id)!=null&&t.Residents>0&&t.Loyalty>=40):null;
            string requirement=form switch{
                1=>"Two deliveries of three timber.",
                2=>$"Deliver two stone twice for {town?.Name??"a loyal district"}.",
                3=>"Two deliveries of two timber. Working markets can substitute sales.",
                4=>"Two single timber lots. Pay all wages and keep 95% meal coverage.",
                _=>"Deliver two timber then two stone, or certify staffed market sales."};
            bool ready=charters>0&&n.MealCoverage>=.95f&&n.MissedPay is not {Count:>0}&&n.Amount(item)>=quantity*2+25&&
                (form!=5||n.Amount(R.Stone)>=27);
            b.Offer("bond","Register a "+RoyalLicenceName(form),
                $"{applicant?.PersonalName??"A willing merchant"} deposits {bond} personal gold. {requirement} Complete both and settle before day {Math.Min(V("until"),Day+5)}. Failure returns the deposit and triggers a boycott.",0,
                charters==0?"Sell a franchise first.":V("receipts")<=V("pledgedSale")?"Sell a new franchise before inviting another deposit.":
                V("until")<Day+4?"Fewer than three decision days remain.":form==2&&town==null?"Need an inhabited, independent district at 40 loyalty.":
                applicant==null?$"A willing merchant must own at least {bond+2} gold.":null,ready?12:0,()=>{
                    applicant!.Wealth-=bond;s.Set("bondPerson",applicant.Id);s.Set("bondStake",bond);s.Set("bondRoute",form);
                    s.Set("bondStart",Day);s.Set("bondDue",Math.Min(V("until"),Day+5));s.Set("bondTerm",n.Leader!.Sequence);
                    s.Set("bondTown",town?.Id??0);s.Set("pledgedSale",V("receipts"));
                    RoyalHonour(n,applicant,"Posted security for a royal franchise.");
                    return $"{applicant.PersonalName} posted {bond} gold in trust. {requirement}";
                });
            return;
        }
        var trader=Competitor(n,V("bondPerson"));
        var district=form==2?MandateTown(n,V("bondTown")):null;
        string? stop=Day>=due||charters==0?"The term expired.":trader==null||!DynasticVolunteer(n,trader)?"The merchant cannot serve.":
            n.SeatLostDay>0?"Restore the national seat.":form==2&&district is not {Residents:>0,Loyalty:>=40}?"Restore the district to 40 loyalty.":
            form==4&&(n.MissedPay is {Count:>0}||n.MealCoverage<.95f)?"Pay wages and restore 95% of meals.":null;
        bool urgent=due-Day<=3-lots;
        if((stop!=null||urgent)&&b.Crisis==null)b.Warn(stop??"Only enough time remains to deliver the outstanding lots and settle the licence.");
        if(lots<2)
        {
            b.Offer("bondCargo","Supply the royal works",$"Spend {quantity} {item} near the capital for order {lots+1}/2. "+
                (form==2?"Raise district loyalty by two.":"Goods are consumed immediately."),0,stop??(!Available(item,quantity)?$"Bring {quantity} {item} to the capital.":null),
                n.Amount(item)>=quantity+10?16:0,()=>{
                    SpendNear(n.Id,item,quantity,n.Capital);s.Add("bondLots",1);s.Add("publicLots",1);
                    if(district!=null)MandateLoyalty(district,2);
                    return $"The works received {quantity} {item} under {trader!.PersonalName}’s licence.";
                });
            if(form>=3)
            {
                // Use a live merchant shift and a sale from this day. Dawn's
                // emergency stock sale has already closed with the prior book.
                var shop=n.Money.MarketIncomeToday>=1?ReviewSites(n.Id).FirstOrDefault(t=>t.Nation==n.Id&&t.Kind==BuildingKind.Marketplace&&
                    SiteOpen(t)&&Workers(t.Id)>0&&OnDuty(t)):null;
                b.Offer("bondSales","Certify the market shift","Use today’s outside receipts and a staffed marketplace instead of one material lot. This brings no new revenue.",0,
                    stop??(shop==null?"Need at least one gold in outside receipts today and a merchant on duty.":null),18,()=>{
                        s.Add("bondLots",1);s.Add("bondSales",1);s.Add("saleOrders",1);
                        return $"Market #{shop!.Id} certified one order. The original sale stays in the ledger.";
                    });
            }
        }
        else
        {
            b.Offer("bondFee","Collect the household fee",$"Move the {stake} gold deposit to treasury receipts. Keep the monopoly and give the licensee four happiness.",0,stop,lean?20:14,()=>{
                n.SetTreasury(n.Treasury+stake);s.Add("receipts",stake);s.Set("pledgedSale",V("receipts"));
                s.Add("royalFees",stake);s.Add("settledBonds",1);RoyalMood(trader,4);EndRoyalBond(s);
                RoyalHonour(n,trader,"Completed a bonded royal concession.");return $"The court received {stake} gold from {trader!.PersonalName}.";
            });
            b.Offer("bondFair","Open the route to competition",$"Return {stake} gold, release one charter, gain four trust and improve hauling by 10% for {3+form} days.",0,stop,
                lean&&charters<3?15:21,()=>{
                    if(charters==1){s.Set("until",0);s.Set("factor",0);}
                    s.Add("charters",-1);s.Set("fairDays",3+form);s.Trust=Math.Min(100,s.Trust+4);s.Add("settledBonds",1);
                    ReturnRoyalBond(n,"Free competition",false);
                    return "The Crown waived its fee to open the route.";
                });
        }
        b.Offer("withdrawBond","Release the merchant","Return the deposit, lose four authority and keep unfinished goods spent. The charter remains valid.",0,null,
            stop!=null||due-Day<3-lots||lots<2&&n.Amount(item)<quantity+10?17:0,()=>{
                s.Legitimacy=Math.Max(0,s.Legitimacy-4);ReturnRoyalBond(n,"Deposit released",false);return "The holder was released without a boycott.";
            });
    }
}
