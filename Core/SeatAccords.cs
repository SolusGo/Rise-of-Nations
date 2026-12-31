namespace Sovereign.Core;

// Each signatory has a mirrored ledger. Office holders may change after
// ratification. The contract belongs to the two national charters.
public sealed record CharterAccord(int Partner,int PartnerCharter,int Signed,int Baseline,int Reviews=0,
    int Supplied=0,int Received=0,bool Giving=false,bool Getting=false)
{
    public static NationEffect Service(int charter)=>SeatLaw.Book[SeatPlatform.For(charter).Primary].Gain;
    public static string Benefit(int charter)=>PublicProgramme.BonusText(Service(charter));
    public static string Offer(int charter)
    {
        var scheme=SeatPlatform.For(charter);
        return $"{scheme.Name} · {SeatPlatform.Requirement(scheme.Goal)}. Partner receives {Benefit(charter)}.";
    }
    internal void Validate(int day,int nation,int total)
    {
        if(Partner<0 || Partner>=total || Partner==nation || PartnerCharter is <1 or >765 ||
           Signed<1 || Signed>day || Baseline is <0 or >100 || Reviews is <0 or >8 ||
           Reviews>day-Signed || day-Signed>9 || Supplied<0 || Received<0 || Supplied>Reviews || Received>Reviews ||
           Giving && Supplied==0 || Getting && Received==0 ||
           Reviews>0 && (Supplied==Reviews && !Giving || Received==Reviews && !Getting))
            throw new InvalidDataException("Invalid charter exchange account.");
    }
}

public sealed partial class Simulation
{
    private void ValidateExchange(Nation n)
    {
        if(n.Seat.Office?.Accord is not {} p)return;
        var other=State.Nations[p.Partner];
        if(!HasDiplomacy || other.Seat?.Office?.Accord is not {} mirror || mirror.Partner!=n.Id ||
           p.Signed<n.Seat.Founded || mirror.PartnerCharter!=n.Seat.Number || other.Seat.Number!=p.PartnerCharter ||
           p.Signed!=mirror.Signed || mirror.Reviews!=p.Reviews || p.Giving!=mirror.Getting || p.Getting!=mirror.Giving ||
           p.Supplied!=mirror.Received || p.Received!=mirror.Supplied ||
           p.Reviews!=Math.Clamp(Math.Min(n.Seat.Reviewed,other.Seat.Reviewed)-p.Signed,0,8))
            throw new InvalidDataException("Missing or unequal charter exchange records.");
    }

    private bool ExchangePartners(int a,int b)=>
        LiveTreaties(a,b,TreatyKind.ResearchPact).Any() || LiveTreaties(a,b,TreatyKind.DefensiveAlliance).Any();

    private string? ExchangeProblem(Nation a,Nation b)
    {
        if(a.Seat.Office?.Accord!=null || b.Seat.Office?.Accord!=null)return "A charter exchange is already active.";
        if(!ExchangePartners(a.Id,b.Id))return "Maintain a research pact or defensive alliance.";
        // Pending invitations do not reserve a partner. A signed visit does.
        if(State.Nations.Any(other=>other.Id!=a.Id &&
           other.Seat.Office?.Outgoing is {Kind:VisitKind.CharterExchange,Accepted:>0} signed &&
           (other.Id==b.Id || signed.Host==a.Id || signed.Host==b.Id)))
            return "One partner already committed to another exchange.";
        return null;
    }

    private void SignExchange(Nation a,Nation b)
    {
        (a.Seat.Office??=new()).Accord=new(b.Id,b.Seat.Number,Day,a.Seat.Trust);
        (b.Seat.Office??=new()).Accord=new(a.Id,a.Seat.Number,Day,b.Seat.Trust);
    }

    public string? WithdrawExchange(int nation,int partner,int signed)
    {
        var n=State.Nations[nation];
        if(n.Seat.Office?.Accord is not {} pact || pact.Partner!=partner || pact.Signed!=signed)
            return "This agreement is no longer in force.";
        EndExchange(n,n.Name+" withdrew from the exchange.",true);
        return null;
    }

    private void EndExchange(Nation n,string reason,bool withdrawal=false)
    {
        if(n.Seat.Office?.Accord is not {} pact)return;
        var peer=State.Nations[pact.Partner];
        string outcome=$"{reason} {n.Name} supplied {pact.Supplied} days and {peer.Name} supplied {pact.Received}.";
        bool delivered=pact.Reviews==8 && pact.Supplied>=4 && pact.Received>=4 && !withdrawal;
        foreach(var party in new[]{n,peer})
        {
            party.Seat.Office!.Accord=null;
            Minute(party,"Charter exchange",outcome,delivered?2:0);
            Policy(party.Id).UpdateLegislation(party.Seat);
        }
        if(withdrawal)ChangeRelation(peer.Id,n.Id,-4,2,outcome);
        if(delivered)
        {
            ChangeRelation(peer.Id,n.Id,3,-1,outcome);
            ChangeRelation(n.Id,peer.Id,3,-1,outcome);
        }
    }

    // Run once after both partners have closed their daily political accounts.
    // Both offers use the same snapshot even when one of them falls short.
    private void ExchangeDay(Nation n)
    {
        if(n.Seat.Office?.Accord is not {} p)return;
        var b=State.Nations[p.Partner];
        if(n.AbsorbedBy!=null || b.AbsorbedBy!=null || n.Exile!=null || b.Exile!=null ||
           n.SeatLostDay>0 || b.SeatLostDay>0 || MayFight(n.Id,b.Id) || !ExchangePartners(n.Id,b.Id))
        {EndExchange(n,"Diplomatic conditions ended the exchange.");return;}
        if(b.Seat.Reviewed<Day || Day<=p.Signed+p.Reviews)return;
        if(p.Reviews==8){EndExchange(n,"Exchange completed.");return;}
        var q=b.Seat.Office!.Accord!;
        bool left=GoalMet(n,SeatPlatform.For(n.Seat.Number).Goal,p.Baseline);
        bool right=GoalMet(b,SeatPlatform.For(b.Seat.Number).Goal,q.Baseline);
        Apply(n,p,left,right);Apply(b,q,right,left);
        void Apply(Nation party,CharterAccord prior,bool giving,bool getting)
        {
            party.Seat.Office!.Accord=prior with {Reviews=prior.Reviews+1,
                Supplied=prior.Supplied+(giving?1:0),Received=prior.Received+(getting?1:0),
                Giving=giving,Getting=getting};
            if(getting!=prior.Getting)Policy(party.Id).UpdateLegislation(party.Seat);
        }
    }
}
