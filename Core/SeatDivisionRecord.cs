using System.Text.Json.Serialization;

namespace Sovereign.Core;

// Store the constituencies at the vote, before relations and offices change.
// These are weighted positions, never a count of individual ballots.
public sealed record InterestPosition(PoliticalInterest Group,int Adults,int Weight,int Support,
    int Priority,int Speaker,string? Organisation);
public sealed record DivisionRecord(int Day,int Charter,int Citizen,int Term,int Bill,bool Repeal,
    int Replaced,int Gold,int Support,int Threshold,int SponsorBonus,int Coalition,
    InterestPosition[] Positions)
{
    public const int Capacity=16;
    public string Outcome => Repeal ? "Repealed" : Replaced>0 ? "Replaced "+SeatLaw.Book[Replaced].Name :
        SeatLaw.Book[Bill].Reform ? "Adopted" : "Enacted";
    internal static void Validate(List<DivisionRecord>? rows,int today)
    {
        if(rows==null)return;
        int last=0;
        if(rows.Count>Capacity)throw new InvalidDataException("Legislative record too large.");
        foreach(var row in rows)
        {
            if(row==null || row.Day<last || row.Day<1 || row.Day>today || row.Charter is <1 or >765 ||
                row.Citizen<1 || row.Term<1 || !SeatLaw.Book.TryGetValue(row.Bill,out var bill) ||
                row.Support<row.Threshold || row.Support>100 || row.Threshold<1 || row.SponsorBonus<0 ||
                row.Coalition is < -1 or >7 || row.Gold!=(row.Repeal?(bill.Gold+2)/3:bill.Gold) ||
                row.Repeal && row.Replaced!=0 || row.Replaced!=0 && (row.Replaced==row.Bill ||
                    !SeatLaw.Book.TryGetValue(row.Replaced,out var old) || old.Domain!=bill.Domain) ||
                row.Positions is not {Length:<=8})
                throw new InvalidDataException("Invalid legislation history.");
            int mask=0;
            foreach(var position in row.Positions)
            {
                if(position==null || !Enum.IsDefined(position.Group) || (mask & (1<<(int)position.Group))!=0 ||
                    position.Support is <0 or >100 || position.Adults<1 || position.Weight<1 ||
                    position.Speaker<0 || position.Organisation is {Length:>256} ||
                    position.Priority!=0 && !SeatLaw.Book.ContainsKey(position.Priority))
                    throw new InvalidDataException("Invalid legislative constituency.");
                mask |= 1<<(int)position.Group;
            }
            last=row.Day;
        }
    }
}

public sealed partial class SeatState
{
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)]
    public List<DivisionRecord>? Divisions {get;set;}

    internal SeatState WithAct(int bill,int replaces,bool repeal)
    {
        var copy=(SeatState)MemberwiseClone();
        copy.Statutes=new(Statutes);
        if(replaces!=0)
        {
            copy.Statutes.Remove(replaces);
            if(Programme?.Order.Bill==replaces)copy.Programme=null;
        }
        if(!repeal)copy.Statutes.Add(bill,0);
        return copy;
    }
}

public sealed record ActEffect(NationEffect Effect,float Before,float After,float FromSynergy);

public sealed partial class NationPolicy
{
    // Use the actual statutory stacking order and caps without modifying the
    // live policy. This isolates today's modifiers from later public reactions.
    internal IEnumerable<ActEffect> CompareAct(SeatState proposed)
    {
        var next=(NationPolicy)MemberwiseClone();
        next._legislation=null;
        next.UpdateLegislation(proposed);
        foreach(var effect in Enum.GetValues<NationEffect>())
        {
            float before=Adjustment(effect),after=next.Adjustment(effect);
            if(Math.Abs(after-before)<.00001f)continue;
            float fromPair=0;
            foreach(var pairing in ActiveSynergies)
                if(pairing.Effect==effect)fromPair+=pairing.Amount;
            yield return new(effect,before,after,fromPair);
        }
    }
}

public sealed partial class Simulation
{
    public sealed record ActReview(SeatDivision Division,InterestPosition[] Positions,ActEffect[] Changes);
    public ActReview ReviewAct(int nation,int bill)
    {
        var positions=new List<InterestPosition>(8);
        var vote=PredictDivision(nation,bill,0,positions);
        var s=State.Nations[nation].Seat;
        var proposed=s.WithAct(bill,vote.Replaces,s.Statutes.ContainsKey(bill));
        return new(vote,positions.ToArray(),Policy(nation).CompareAct(proposed).ToArray());
    }
}
