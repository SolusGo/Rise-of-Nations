namespace Sovereign.Core;

internal static class CorporateTender
{
    internal static void Validate(SeatState s,int day)
    {
        int slot=s.Read("bidSlot")-1,buyer=s.Read("bidder"),cash=s.Read("bidCash"),term=s.Read("bidTerm");
        int end=s.Read("bidDue");
        if(slot==-1 && buyer==0 && cash==0 && term==0 && end==0)return;
        if(slot is <0 or >=5 || s.Read("site"+slot)<=0 || buyer<=0 || cash is <3 or >7 ||
            term<1 || end<1 || end>day+3 ||
            Enumerable.Range(0,5).Any(i=>s.Read("holder"+i)==buyer || s.Read("trust"+i)==buyer))
            throw new InvalidDataException("Invalid industrial transfer or reserved bid.");
    }
}

public sealed partial class Simulation
{
    private string? TenderProblem(Nation n)
    {
        var s=n.Seat;
        int slot=s.Read("bidSlot")-1;
        if(n.Leader?.Sequence!=s.Read("bidTerm"))return "The executive changed.";
        if(!ActiveConcession(n,slot,out _,out _))return "The concession is inactive.";
        if(!State.Citizens.TryGetValue(s.Read("bidder"),out var buyer) || !CanServe(buyer,n.Id) || buyer.Id==n.Leader.Citizen)
            return "The buyer is no longer independent and eligible.";
        return Day>=s.Read("bidDue")?"The hearing period expired.":null;
    }

    private static void ClearTender(SeatState s)
    {
        s.Set("bidSlot",0);s.Set("bidder",0);s.Set("bidTerm",0);s.Set("bidCash",0);s.Set("bidDue",0);
    }

    private void RefundTender(Nation n,string reason)
    {
        var s=n.Seat;
        if(s.Read("bidSlot")==0)return;
        int amount=s.Read("bidCash");
        string recipient;
        if(State.Citizens.TryGetValue(s.Read("bidder"),out var buyer) && buyer.Health>0)
        {
            buyer.Wealth+=amount;
            recipient=buyer.PersonalName;
        }
        else
        {
            n.SetTreasury(n.Treasury+amount);
            recipient="the public estate fund";
        }
        ClearTender(s);
        Minute(n,"Concession bid closed",$"{reason} {amount} gold returned to {recipient}.");
    }

    private void TenderOptions(Nation n,SeatBoard b,Citizen? buyer)
    {
        var s=n.Seat;
        int slot=s.Read("bidSlot")-1,opposition=s.Read("opposition");
        if(slot<0)
        {
            int price=2+RegisterLimit(n.Id);
            for(int i=0;i<MaxConcessions;i++)
            {
                if(!ActiveConcession(n,i,out var site,out var owner))continue;
                int index=i;
                string? issue=buyer==null || buyer.Wealth<price?$"Requires an independent buyer with {price} gold.":
                    opposition>=8?"End industrial action before opening a tender.":
                    s.Read("tenderNext")>Day?$"The next hearing can open on day {s.Read("tenderNext")}.":null;
                bool represented=s.Read("trust"+i)>0;
                b.Offer("tender-"+site!.Id,$"Invite a bid for #{site.Id}",
                    $"{buyer?.PersonalName??"An independent buyer"} reserves {price} personal gold for {owner!.PersonalName}’s vote. Complete a hearing in the next two days. The filing fee is non-refundable.",
                    2,issue,represented && owner.Happiness<45 && buyer?.Happiness>=60 && opposition<=4?13:0,()=>{
                        buyer!.Wealth-=price;
                        s.Set("bidSlot",index+1);s.Set("bidder",buyer.Id);s.Set("bidTerm",n.Leader!.Sequence);
                        s.Set("bidCash",price);s.Set("bidDue",Day+3);s.Set("tenderNext",Day+7);
                        return $"{buyer.PersonalName} deposited {price} gold. The existing holder retains the vote pending a decision before {new CampaignDate(Day+3)}.";});
            }
            return;
        }

        int id=s.Read("site"+slot),cash=s.Read("bidCash"),deadline=s.Read("bidDue");
        int buyerId=s.Read("bidder"),sellerId=s.Read("holder"+slot),trustId=s.Read("trust"+slot);
        var bidder=State.Citizens.GetValueOrDefault(buyerId);
        var seller=State.Citizens.GetValueOrDefault(sellerId);
        string? issueNow=TenderProblem(n);
        var trustee=State.Citizens.GetValueOrDefault(trustId);
        bool representedNow=trustee!=null && CanServe(trustee,n.Id);
        string quote=$"#{id} · {seller?.PersonalName} → {bidder?.PersonalName} · {cash} gold before {new CampaignDate(deadline)}.";
        string Transfer(bool overrideVote)
        {
            seller!.Wealth+=cash;
            s.Set("holder"+slot,buyerId);
            s.Set("opposition",Math.Clamp(opposition+(overrideVote?6:-2),0,12));
            if(overrideVote)
            {
                s.Trust=Math.Max(0,s.Trust-8);s.Legitimacy=Math.Max(0,s.Legitimacy-5);
                s.Set("accordDays",0);
            }
            else trustee!.Wealth+=Policy(n.Id).ActionGold("ratify-bid",2);
            ClearTender(s);s.Add("transfers",1);
            return $"{seller.PersonalName} received {cash} gold. {bidder!.PersonalName} now votes for site #{id}. The workplace and its stock stay public.";
        }
        string? objection=issueNow??(!representedNow?"Appoint a workers’ trustee to negotiate.":opposition>4?"Reduce opposition to four before ratification.":null);
        b.Offer("ratify-bid","Ratify the board transfer",quote+$" Pay trustee {trustee?.PersonalName??"(vacant)"} the hearing fee. Keep the trust and remove two opposition.",2,
            objection,32,()=>Transfer(false));
        b.Offer("impose-bid","Override the workers’ objection",quote+" Add six opposition, lose eight trust and five authority. Existing worker votes survive.",0,
            issueNow??(opposition>=8?"Industrial action blocks a forced sale.":null),0,()=>Transfer(true));
        b.Offer("cancel-bid","Withdraw the tender",quote+" Release the buyer’s deposit. The public filing fee is lost.",0,null,
            issueNow!=null || deadline<=Day+1 && objection!=null?30:0,()=>{
                RefundTender(n,"Tender withdrawn.");return $"No change to the vote at #{id}.";});
        if(deadline<=Day+1 || issueNow!=null)b.Warn(issueNow??$"Hearing for site #{id} closes on {new CampaignDate(deadline)}. Resolve or withdraw the bid.");
    }
}
