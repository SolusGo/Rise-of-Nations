namespace Sovereign.Core;

public sealed record CoalitionPledge(PoliticalInterest Group,int Bill,int Day,int Passed=0,bool Extended=false);
public sealed record CaucusMinute(int Day,PoliticalInterest Group,string Name,string Result);
public sealed record CaucusBallot(int Day,int Term,int Votes,int Total,int Seats,int Districts,bool Won);

/// <summary>National promises survive changes of charter. A caucus can dissolve without cancelling its agreement.</summary>
public sealed class CoalitionRecord
{
    public CoalitionPledge? Pledge {get;set;}
    public CoalitionPledge? Breach {get;set;}
    public int GraceEnd {get;set;}
    public List<CaucusMinute> History {get;set;}=[];
    public int Kept {get;set;}
    public int Broken {get;set;}
    public int Repaired {get;set;}
    internal static void Validate(SeatState s,int day)
    {
        if(s.Factions!=null&&s.Factions.Values.Any(f=>f==null||f.Ballots==null||f.Ballots.Count>6||
            f.Ballots.Any(b=>b==null||b.Day<f.Since||b.Day>day||b.Term<1||b.Votes<0||b.Votes>b.Total||
                b.Seats<0||b.Seats>b.Districts)))throw new InvalidDataException("Invalid faction ballot register.");
        if(s.Parties is not {} p)return;
        bool Invalid(CoalitionPledge? pledge)=>pledge!=null&&(!Enum.IsDefined(pledge.Group)||pledge.Day<1||pledge.Day>day||
            pledge.Bill!=0&&(!SeatLaw.Book.TryGetValue(pledge.Bill,out var law)||law.Supporter!=pledge.Group)||
            pledge.Passed!=0&&(!SeatLaw.Book.TryGetValue(pledge.Passed,out var act)||act.Supporter!=pledge.Group||
                pledge.Bill!=0&&pledge.Bill!=pledge.Passed));
        if(Invalid(p.Pledge)||Invalid(p.Breach)||p.History==null||p.History.Count>24||
            p.History.Any(h=>h==null||h.Day<1||h.Day>day||h.Name==null||!Enum.IsDefined(h.Group)||h.Result is not {Length:>0 and <=256})||
            p.Kept<0||p.Broken<0||p.Repaired<0||p.Repaired>p.Broken||p.GraceEnd<0||
            (p.Breach==null)!=(p.GraceEnd==0)||p.Breach is {Passed:not 0}||
            p.Pledge!=null&&s.Coalition>=0&&((int)p.Pledge.Group!=s.Coalition||s.CoalitionEnd!=p.Pledge.Day+(p.Pledge.Extended?12:8)))
            throw new InvalidDataException("Invalid coalition register.");
    }
}

public sealed partial class Simulation
{
    private void CaucusHistory(Nation n,PoliticalInterest group,string result,string? name=null)
    {
        var s=n.Seat;
        var history=(s.Parties??=new()).History;
        if(history.Count==24)history.RemoveAt(0);
        history.Add(new(Day,group,name??s.Factions.GetValueOrDefault((int)group)?.Name??group.ToString(),result));
    }

    public static string PledgeName(CoalitionPledge p)=>p.Bill==0?$"a new {p.Group} measure":SeatLaw.Book[p.Bill].Name;
    public string? FormAlliance(int nation,PoliticalInterest group,int? priority)
    {
        var n=State.Nations[nation];var s=n.Seat;
        if(!Enum.IsDefined(group)||s.Census.Members[(int)group]==0||s.Coalition>=0||n.Leader==null)
            return "A represented group and an uncommitted leader are required.";
        if(s.Parties?.Breach is {} breach&&Day<s.Parties.GraceEnd)
            return $"First repair the agreement with {breach.Group} or wait until day {s.Parties.GraceEnd}.";
        if(priority is {} id&&(!s.Factions.TryGetValue((int)group,out var faction)||faction.Priority!=id||
            SeatLaw.Book[id].Supporter!=group||s.Statutes.ContainsKey(id)||
            HasAges&&CurrentAge(nation)<SeatLaw.Book[id].Age))
            return "This priority must be proposed by the caucus, available in this age and still awaiting enactment.";
        var p=s.Parties??=new();
        s.Coalition=(int)group;s.CoalitionEnd=Day+8;
        p.Pledge=new(group,priority??0,Day);
        string detail=$"Pass {PledgeName(p.Pledge)} before day {s.CoalitionEnd}.";
        CaucusHistory(n,group,detail);
        Minute(n,group+" coalition",detail);
        return null;
    }

    public string? ExtendAlliance(int nation)
    {
        var n=State.Nations[nation];var s=n.Seat;
        if(s.Coalition<0||s.Parties?.Pledge is not {Extended:false,Passed:0} promise||Day>=s.CoalitionEnd||
            n.Leader==null||s.Census.Members[(int)promise.Group]==0||s.Legitimacy<5)
            return "Only an outstanding first deadline can be extended. Keep representation and five authority.";
        s.Legitimacy-=5;s.CoalitionEnd+=4;s.Parties.Pledge=promise with{Extended=true};
        string detail=$"Negotiated until day {s.CoalitionEnd} at the cost of five authority.";
        Minute(n,promise.Group+" coalition",detail);
        CaucusHistory(n,promise.Group,detail);
        return null;
    }

    private static bool Fulfils(CoalitionPledge pledge,SeatLaw law)=>law.Supporter==pledge.Group&&(pledge.Bill==0||pledge.Bill==law.Id);
    private static void AdjustCaucus(SeatState s,PoliticalInterest group,int delta)
        =>s.Relations[(int)group]=Math.Clamp(s.Relations[(int)group]+delta,-30,30);

    private void CoalitionAct(Nation n,SeatLaw bill,bool repeal)
    {
        var s=n.Seat;
        if(s.Parties is not {} p)return;
        if(p.Breach is {} breach&&Day<p.GraceEnd&&!repeal&&Fulfils(breach,bill))
        {
            p.Breach=null;p.GraceEnd=0;p.Repaired++;
            // A successor can settle a breach left by the previous cabinet.
            if(OutcomesToday(n) is {} ledger)ledger.AgreementsRepaired++;
            AdjustCaucus(s,breach.Group,6);
            string renewed=$"{bill.Name} repaired the broken agreement. Relations +6.";
            Minute(n,breach.Group+" settlement",renewed,3);
            CaucusHistory(n,breach.Group,renewed);
        }
        if(p.Pledge is not {} promise||s.Coalition!=(int)promise.Group||Day>=s.CoalitionEnd)return;
        if(promise.Passed>0&&SeatLaw.Book[promise.Passed].Domain==bill.Domain)
        {
            promise=promise with {Passed=0};p.Pledge=promise;
            CaucusHistory(n,promise.Group,"A repeal or replacement reopened the promise.");
        }
        if(!repeal&&Fulfils(promise,bill))
        {
            p.Pledge=promise with {Passed=bill.Id};
            CaucusHistory(n,promise.Group,bill.Name+" fulfilled the legislative promise pending final review.");
        }
    }

    private void CoalitionReview(Nation n)
    {
        var s=n.Seat;
        if(s.Parties is {Breach:{} breach} p&&p.GraceEnd<=Day)
        {
            CaucusHistory(n,breach.Group,"The settlement window closed without legislation.");
            p.Breach=null;p.GraceEnd=0;
        }
        if(s.Coalition<0)
        {
            if(s.Parties!=null)s.Parties.Pledge=null;
            return;
        }
        if(s.CoalitionEnd>Day)return;
        var data=s.Parties??=new();
        var partner=(PoliticalInterest)s.Coalition;
        // Existing saves promised support, with no bill or opening date stored.
        bool kept=data.Pledge!=null?data.Pledge.Passed>0:s.Statutes.Keys.Any(k=>SeatLaw.Book[k].Supporter==partner);
        if(OutcomesToday(n) is {} accounts)
        {
            if(kept)accounts.AgreementsKept++;
            else accounts.AgreementsBroken++;
        }
        if(kept)data.Kept++;
        else
        {
            data.Broken++;
            data.Breach=data.Pledge??new(partner,0,Math.Max(1,Day-8));
            data.GraceEnd=Day+6;
        }
        AdjustCaucus(s,partner,kept?5:-9);
        string result=kept?"Agreement honoured. Relations +5.":$"Agreement broken. Relations −9. Pass {PledgeName(data.Breach!)} before day {data.GraceEnd} to reconcile.";
        Minute(n,partner+" coalition",result,kept?4:-7);
        CaucusHistory(n,partner,result);
        data.Pledge=null;s.Coalition=-1;s.CoalitionEnd=0;
    }

    private static int OppositionVote(SeatState s,int i,int id,bool repeal)
    {
        if(!s.Factions.TryGetValue(i,out var f)||i==s.Coalition||f.Support<30)return 0;
        var law=SeatLaw.Book[id];
        if(f.Priority==id||law.Supporter!=f.Rival||law.Opponent!=f.Group)return 0;
        return (repeal?1:-1)*Math.Min(12,f.Support/7);
    }

    private static string CoalitionForecast(SeatState s,int id,bool repeal)
    {
        var bill=SeatLaw.Book[id];
        var pledge=s.Parties?.Pledge??s.Parties?.Breach;
        string text="";
        if(pledge!=null&&!repeal&&Fulfils(pledge,bill))
            text=s.Parties!.Breach!=null?" Repairs the broken agreement.":" Meets the coalition promise.";
        else if(pledge is {Passed:>0}&&SeatLaw.Book[pledge.Passed].Domain==bill.Domain)
            text=" Reopens the coalition promise.";
        int shift=OppositionVote(s,(int)bill.Opponent,id,repeal);
        if(shift!=0)text+=$" Organised {bill.Opponent} vote {shift:+0;-0} points.";
        return text;
    }

    private bool ConsiderCoalition(Nation n,double reserve)
    {
        var s=n.Seat;
        var promise=s.Parties?.Breach??s.Parties?.Pledge;
        if(promise!=null)
        {
            if(promise.Passed>0)return true;
            if(promise.Bill>0)
            {
                if(Attempt(SeatLaw.Book[promise.Bill]))return true;
            }
            else
            {
                // An open compact offers a small ordinary-law docket.
                foreach(var law in CoalitionDocket(promise.Group))if(Attempt(law))return true;
            }
            if(s.Parties?.Pledge is {Extended:false}&&s.CoalitionEnd-Day<=7&&s.Legitimacy>=60)
                ExtendAlliance(n.Id);
            return true;
        }
        if(s.Coalition>=0)return false;
        // Negotiate a bill with a narrow shortfall only. Routine automated
        // votes never replace an existing statute or change a constitution.
        foreach(var faction in s.Factions.Values)
        {
            var law=SeatLaw.Book[faction.Priority];
            if(faction.Quiet>0||faction.Support<45||law.Reform||law.Supporter!=faction.Group||
                n.Treasury-law.Gold<reserve||HasAges&&CurrentAge(n.Id)<law.Age)continue;
            var forecast=PredictAct(n.Id,law.Id);
            if(forecast.Replaces>0||forecast.Support>=forecast.Threshold||forecast.Support+8<forecast.Threshold)continue;
            if(FormAlliance(n.Id,faction.Group,law.Id)==null)return Attempt(law);
        }
        return false;

        bool Attempt(SeatLaw law)
        {
            if(law.Reform||n.Treasury-law.Gold<reserve||PredictAct(n.Id,law.Id) is not {Block:null,Replaces:0})return false;
            return RatifyAct(n.Id,law.Id,false)==null;
        }
    }

    public static IEnumerable<SeatLaw> CoalitionDocket(PoliticalInterest group)
    {
        int[] ids=group switch
        {
            PoliticalInterest.Labour=>[47,11,23,1], PoliticalInterest.Commerce=>[2,26,61,89],
            PoliticalInterest.Officers=>[32,34,52,65], PoliticalInterest.Scholarship=>[51,8,54,59],
            PoliticalInterest.Regional=>[41,13,69,55], PoliticalInterest.Clergy=>[82,7,21,45],
            PoliticalInterest.Property=>[12,44,62,14], _=>[22,39,91,9]
        };
        foreach(int id in ids)yield return SeatLaw.Book[id];
    }
}
