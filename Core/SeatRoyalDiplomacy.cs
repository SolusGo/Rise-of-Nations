namespace Sovereign.Core;

// A cross-border union keeps both citizens in their own households. Each
// foreign office records its own signatory and a link to the other register.
public sealed record RoyalBond(int Person,int Nation,int Spouse,int Signed);
public sealed record AsylumGrant(int Host,int Holder,int Since)
{
    public int Until=>Since+CampaignDate.DaysPerYear;
}

public sealed partial class Simulation
{
    private bool RoyalCourt(Nation n)=>n.Seat.Number is 1 or 2 or 3 or 5 or 6 or 7 or 9 or 10 or 11 or 12 or 13 or 14 or 15 or 121 ||
        Policy(n.Id).Government.Succession==SuccessionMode.Hereditary;

    private bool LivingBond(Nation n,RoyalBond pair)=>
        State.Citizens.TryGetValue(pair.Person,out var here) && here.Nation==n.Id && here.Health>0 &&
        State.Citizens.TryGetValue(pair.Spouse,out var there) && there.Nation==pair.Nation && there.Health>0;

    private Citizen? ForeignConsort(Nation n,int person)
    {
        if(n.Seat.Office?.Bonds is not {} pairs)return null;
        foreach(var bond in pairs)
            if(bond.Person==person && LivingBond(n,bond))return State.Citizens[bond.Spouse];
        return null;
    }

    private string? CourtshipIssue(Nation n,Citizen c)
    {
        if(!RoyalCourt(n) || n.Ministry.RegentFor!=0)return "Both parties need serving monarchs without a regency.";
        if(!WillSign(c) || !MandateCivilian(c))return $"{c.PersonalName} must be a willing adult, healthy and free of duties.";
        int spouse=n.Seat.Number==14?MaternalPartner(n.Seat,c.Id):CrownPartner(n.Seat,c.Id);
        if(spouse!=0 || n.Seat.Number==1 && n.Seat.Read("consort")!=0 ||
            ForeignConsort(n,c.Id)!=null)return $"{c.PersonalName} already has a spouse.";
        if(n.Seat.Office?.Bonds is {Count:>=12})return "All twelve foreign household places are occupied.";
        return null;
    }

    private string? RoyalVisitIssue(Nation a,Nation b,Citizen left,Citizen right)
    {
        if((CourtshipIssue(a,left)??CourtshipIssue(b,right)) is {} problem)return problem;
        if(Lineage(left.Id).Intersect(Lineage(right.Id)).Any())return "The proposed spouses share an ancestor.";
        return null;
    }

    private void ConcludeMarriage(Nation n,Nation peer,Citizen here,Citizen there)
    {
        var office=n.Seat.Office??=new();
        (office.Bonds??=[]).Add(new(here.Id,peer.Id,there.Id,Day));
        n.Seat.Legitimacy=Math.Min(100,n.Seat.Legitimacy+4);
        if(n.Seat.Number==1)
        {
            n.Seat.Set("nobles",Math.Min(100,n.Seat.Read("nobles",50)+8));
            n.Seat.Set("courtMatch",0);
        }
        RoyalRecord(n,$"{here.PersonalName} married {there.PersonalName} of {peer.Name}. Both retain their own crowns.",there.Id);
    }

    private int MarriageAffinity(Nation a,Nation b)
    {
        if(a.Seat.Office?.Bonds is not {} pairs || a.Leader==null || b.Leader==null)return 0;
        int best=0;
        foreach(var bond in pairs)
        {
            if(bond.Nation!=b.Id || !LivingBond(a,bond))continue;
            if(bond.Person==a.Leader.Citizen && bond.Spouse==b.Leader.Citizen)return 12;
            best=6;
        }
        return best;
    }

    private bool ProtectedCourt(Nation guest,int host)=>guest.Seat.Office?.Asylum is {} grant &&
        grant.Host==host && grant.Holder==guest.Leader?.Citizen && grant.Until>Day &&
        guest.SeatLostDay!=0 && guest.AbsorbedBy==null && State.Nations[host].AbsorbedBy==null &&
        State.Nations[host].SeatLostDay==0 && State.Nations[host].Leader!=null;

    private string? AsylumIssue(Nation guest,Nation host)
    {
        if(guest.SeatLostDay==0 || guest.Exile!=null || guest.Seat.Office?.Asylum!=null)
            return "One government must have lost its seat and still need a host.";
        if(host.SeatLostDay!=0 || host.Exile!=null || CourtSeat(host) is not {} seat ||
            SettlementOf(seat) is not { Residents:>0,AbandonedDay:null } town || Occupant(town)!=null)
            return "A safe, inhabited host capital is required.";
        return null;
    }

    // The invitation finances recognition. The court still has to use the
    // existing route, transport and occupation rules to reach the host.
    private void GrantAsylum(Nation guest,Nation host)
    {
        var grant=new AsylumGrant(host.Id,guest.Leader!.Citizen,Day);
        (guest.Seat.Office??=new()).Asylum=grant;
        ReviewExile(guest,false);
        Minute(guest,"Political asylum",$"{host.Name} offers refuge until {new CampaignDate(grant.Until)}. Evacuation still needs an open route.");
    }

    private void EndAsylum(Nation guest,string reason)
    {
        if(guest.Seat.Office?.Asylum is not {} grant)return;
        guest.Seat.Office.Asylum=null;
        var host=State.Nations[grant.Host];
        Minute(guest,"Political asylum",$"{host.Name} · {reason}");
        Minute(host,"Political asylum",$"{guest.Name} · {reason}");
    }

    private void ReviewForeignHouseholds(Nation n,ForeignOffice office)
    {
        if(office.Asylum is {} grant)
        {
            if(!ProtectedCourt(n,grant.Host) || MayFight(n.Id,grant.Host))
            {
                EndAsylum(n,Day>=grant.Until?"Period of refuge ended.":"The protection conditions changed.");
                if(n.Exile?.Host==grant.Host)ReviewExile(n,n.SeatLostDay==0);
            }
        }
        if(office.Bonds is not {} pairs)return;
        for(int i=pairs.Count-1;i>=0;i--)
        {
            var bond=pairs[i];
            if(LivingBond(n,bond))continue;
            pairs.RemoveAt(i);
            var peer=State.Nations[bond.Nation];
            peer.Seat.Office?.Bonds?.RemoveAll(p=>p.Person==bond.Spouse && p.Nation==n.Id && p.Spouse==bond.Person);
            Minute(n,"Royal household",$"The union with {peer.Name} ended.");
            Minute(peer,"Royal household",$"The union with {n.Name} ended.");
        }
    }

    internal void ValidateForeignHouseholds(Nation n)
    {
        if(n.Seat.Office?.Bonds is not {} pairs)return;
        foreach(var bond in pairs)
        {
            var other=State.Nations[bond.Nation].Seat.Office;
            if(other?.Bonds?.Any(p=>p!=null && p.Person==bond.Spouse && p.Nation==n.Id && p.Spouse==bond.Person && p.Signed==bond.Signed)!=true)
                throw new InvalidDataException("Unmatched foreign marriage register.");
        }
    }

    public IEnumerable<string> ForeignHouseholds(int source,int host)
    {
        if(!ValidParties(source,host))yield break;
        var a=State.Nations[source];var b=State.Nations[host];
        if(a.Seat.Office?.Bonds is {} pairs)
            foreach(var bond in pairs)
                if(bond.Nation==host && LivingBond(a,bond))
                    yield return $"Royal marriage · {State.Citizens[bond.Person].PersonalName} and {State.Citizens[bond.Spouse].PersonalName} · {new CampaignDate(bond.Signed)}";
        foreach(var guest in new[]{a,b})
        {
            int refuge=guest==a?host:source;
            if(ProtectedCourt(guest,refuge) && guest.Seat.Office?.Asylum is {} grant)
                yield return $"{guest.Name} · refuge in {State.Nations[refuge].Name} until {new CampaignDate(grant.Until)}. Evacuation requires safe passage.";
        }
    }
}
