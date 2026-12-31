namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void HouseBoard(Nation n,SeatBoard b)
    {
        var s=n.Seat;
        if(n.Leader is {} ruler&&(s.Read("reign")>0&&s.Read("reign")!=ruler.Sequence||
            s.Read("houseHolder")!=0&&s.Read("houseHolder")!=ruler.Citizen))
        {
            b.Describe("Change of reign","The accession register will settle at the next court review. The outgoing sovereign’s commitments are closed to amendment.");
            return;
        }
        int stage=RoyalStage(n);
        if(s.Number==14)MaternalBoard(n,b,stage);
        else CircuitBoard(n,b,stage);
        string period=stage switch{0=>"Early",1=>"Middle",2=>HasAges?"Industrial":"Timeless",3=>"Modern",_=>"Future"};
        b.Describe(b.Title,b.Briefing+$"\nAuthority {s.Legitimacy}   ·   Trust {s.Trust}   ·   {n.Leader?.Name??"Vacant"}   ·   {period} · {Policy(n.Id).Government.Succession}");
    }

    private void HouseAccession(Nation n)
    {
        if(n.Leader is not {} incoming)return;
        var s=n.Seat;
        if(s.Number==14)MaternalAccession(n,incoming);
        else CircuitAccession(n,incoming);
        s.Set("houseHolder",incoming.Citizen);
    }

    private void HouseDay(Nation n)
    {
        var s=n.Seat;
        if(n.Leader is {} ruler)
        {
            // Term numbers may restart after a vacancy.
            if(s.Read("houseHolder")>0&&s.Read("houseHolder")!=ruler.Citizen)HouseAccession(n);
            s.Set("houseHolder",ruler.Citizen);
        }
        if(s.Number==14)MaternalDay(n);
        else CrownCircuitDay(n);
    }

    private void CloseHouse(Nation n)
    {
        var s=n.Seat;
        if(s.Number==15&&s.Read("partner")>0)
        {
            ReleaseCircuitDeputy(n);
            n.Ministry.Note(Day,"Rotation rights expired with the charter. The prior deputy returns if still eligible.");
        }
        if(s.Number==14&&s.Read("line")>0)
            n.Ministry.Note(Day,"The maternal register closed. The new succession law governs any named heir.");
    }
}

public sealed partial class NationPolicy
{
    private static void HouseEffects(SeatState s,Action<NationEffect,float> change)
    {
        if(s.Number==14)
        {
            change(NationEffect.Growth,.03f*s.Read("alliances"));
            if(s.Read("claims")>0)return;
            if(s.Read("inheritRight")==1)change(NationEffect.Housebuilding,.1f);
            if(s.Read("inheritRight")==2)change(NationEffect.Trade,.09f);
        }
        else
        {
            change(NationEffect.TaxDiscontent,-.03f*Math.Min(6,s.Read("turn")));
            if(s.Read("reneged")!=0||s.Read("extensions")>1)return;
            if(s.Read("houseOffice")==1)change(NationEffect.Roadworks,.13f);
            if(s.Read("houseOffice")==2)change(NationEffect.Research,.11f);
        }
    }
}
