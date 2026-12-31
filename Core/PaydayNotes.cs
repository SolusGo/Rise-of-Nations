namespace Sovereign.Core;

// Resident-held one-gold notes. Only principal changes hands on issue. At
// redemption the treasury also pays a fixed premium, with no compounding.
public sealed class PaydayNotes
{
    public SortedDictionary<int,int> Holdings {get;set;}=new();
    public int LastReview {get;set;}
    public int Borrowed {get;set;}
    public int Redeemed {get;set;}
    public long Issued {get;set;}
    public long Repaid {get;set;}
    [System.Text.Json.Serialization.JsonIgnore]
    public int Principal=>Holdings.Values.Sum();
    public const int MaxHolders=64,IndividualLimit=16,DailyLimit=4;
    public const float Redemption=1.05f;

    internal void Validate(int day,int nextId)
    {
        if(LastReview<1 || LastReview>day || Holdings==null || Holdings.Count>MaxHolders ||
            Holdings.Any(x=>x.Key<=0 || x.Key>=nextId || x.Value is <1 or >IndividualLimit) ||
            Issued<0 || Repaid<0 || Repaid>Issued || Issued-Repaid!=Principal ||
            Issued>(long)day*DailyLimit*MaxHolders ||
            Borrowed<0 || Borrowed>DailyLimit*MaxHolders || Borrowed>Principal ||
            Redeemed<0 || Redeemed>IndividualLimit*MaxHolders || Redeemed>Repaid ||
            Borrowed!=0 && Redeemed!=0)throw new InvalidDataException("Invalid resident payroll notes.");
    }
}

public sealed partial class Simulation
{
    public string? SetPaydayNotes(int id,bool enable)
    {
        if((uint)id>=State.Nations.Count || State.Nations[id].Computer)return "Select your own treasury.";
        var n=State.Nations[id];
        if(enable && (!HasAges || CurrentAge(id)>6 || !n.Research.Completed.Contains("market-days")))
            return "Research Market days in Ages 1–6 to open subscriptions.";
        n.Money.AllowNotes=enable;
        return null;
    }

    private void ReviewPaydayNotes(Nation n,Citizen[] people,ref WageEstimate? estimate)
    {
        var m=n.Money;
        var fund=m.Notes;
        if(fund?.LastReview==Day)return;
        bool issue=n.Computer ? HasLocalInventories && (Policy(n.Id).Government.Group==GovernmentGroup.Business ||
            n.Seat.Number==195) : m.AllowNotes;
        issue=issue && HasAges && CurrentAge(n.Id)<=6 && n.Research.Completed.Contains("market-days") &&
            n.MealCoverage>=.99f && n.Seat.Trust>=40;
        if(!issue && (fund==null || fund.Holdings.Count==0 && fund.Redeemed==0))return;
        if(fund!=null){fund.LastReview=Day;fund.Borrowed=fund.Redeemed=0;}
        if(n.Administration.Paused || n.Exile!=null || n.AbsorbedBy!=null || n.SeatLostDay!=0 || people.Length==0)return;
        if(!issue && n.Treasury<=OrderedReserve(n))return;
        if(fund is not {Holdings.Count:>0} && (!issue || n.Treasury>Math.Max(80,2*m.LastPayroll+2*m.LastUpkeep)))return;
        var bill=estimate??=EstimateWages(n,people);
        double due=bill.Net+bill.Margin;
        if(fund is {Holdings.Count:>0} && n.Treasury>2*due+OrderedReserve(n))
        {
            double room=n.Treasury-2*due-OrderedReserve(n);
            // Claims follow emigrants. Unclaimed estates go to the poorest
            // surviving local resident, never back to the treasury.
            Citizen? beneficiary=null;
            foreach(var id in fund.Holdings.Keys.ToArray())
            {
                int units=Math.Min(fund.Holdings[id],(int)Math.Min(PaydayNotes.IndividualLimit,Math.Floor(room/1.05)));
                if(units<1)break;
                var holder=State.Citizens.GetValueOrDefault(id);
                if(holder==null || holder.Health<=0)holder=beneficiary??=people.MinBy(c=>c.Wealth)!;
                float cost=units*PaydayNotes.Redemption;
                n.Spend(Resource.Gold,cost);holder.Wealth+=cost;room-=cost;
                if(fund.Holdings[id]==units)fund.Holdings.Remove(id);else fund.Holdings[id]-=units;
                fund.Redeemed+=units;fund.Repaid+=units;
            }
            return;
        }
        if(!issue || bill.Gross<=0 || due<=n.Treasury)return;
        int requested=(int)Math.Min(Math.Ceiling(bill.Gross),Math.Ceiling(due-n.Treasury));
        foreach(var c in people)
        {
            if(c.Nation!=n.Id || c.Health<=0 || !c.Adult || c.Unit!=null || c.Wealth<16 || c.Happiness<65 || c.Hunger>=10 || c.StrikeUntilDay>Day)continue;
            int held=fund?.Holdings.GetValueOrDefault(c.Id)??0;
            if(held==0 && fund is {Holdings.Count:>=PaydayNotes.MaxHolders})continue;
            int units=Math.Min(requested,Math.Min(PaydayNotes.IndividualLimit-held,(int)Math.Min(PaydayNotes.DailyLimit,c.Wealth-15)));
            if(units<=0)continue;
            fund??=m.Notes=new(){LastReview=Day};
            c.Wealth-=units;n.Store(Resource.Gold,units,float.PositiveInfinity);
            fund.Holdings[c.Id]=held+units;fund.Borrowed+=units;fund.Issued+=units;
            if((requested-=units)==0)break;
        }
    }
}
