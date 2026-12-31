namespace Sovereign.Core;

public sealed record CareerResult(int Charter,int Owner,int Term,int Start,int End,int Trust,bool Won,string Reason);
public sealed partial class SeatState
{
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public List<CareerResult>? Careers {get;set;}
}

public sealed partial class Simulation
{
    public string? PersonalGoalProblem(int nation)
    {
        var n=State.Nations[nation];
        var s=n.Seat;
        if(s.Number is <656 or >695 || s.Read("personalState") is 1 or 2 || n.Computer)
            return "No personal challenge is available.";
        if(n.Leader is not {} leader || PersonalLoss(n,leader.Citizen,leader.Sequence)!=null)
            return "A serving, healthy leader and an active nation are required.";
        if(s.Number is >=669 and <=681 && s.Read("owner")>0 && s.Read("owner")!=leader.Citizen)
            return "Wait for the first daily review under the successor.";
        if(s.Number==659 && (s.Read("captain")>0 ? s.Read("captain")!=leader.Citizen :
            leader.Sequence!=1 || n.Ministry.History.Count!=0))return "Only the original founder can attempt this vigil.";
        if(s.Number is 674 or 675 && State.Nations.Count(x=>x.AbsorbedBy==null)<2)
            return "Another independent nation is required for this goal.";
        if(s.Number is 683 or 684 or 691 && (!HasDiplomacy || State.Nations.Count<2))
            return "This goal requires diplomacy with other nations.";
        if(s.Number==691 && State.Nations.Count(x=>x.AbsorbedBy==null)<5)return "A four-partner congress needs at least five nations.";
        return null;
    }

    public string? BeginPersonalGoal(int nation)
    {
        if(PersonalGoalProblem(nation) is {} reason)return reason;
        var n=State.Nations[nation];
        var s=n.Seat;
        var leader=n.Leader!;
        s.Set("personalState",1);
        s.Set("personalOwner",leader.Citizen);
        s.Set("personalTerm",leader.Sequence);
        s.Set("personalStart",Day);
        s.Set("personalEnd",0);
        Minute(n,"Personal challenge",leader.Name+" undertakes "+Institution(n).Achievement+".");
        return null;
    }

    private string? PersonalLoss(Nation n,int owner,int term)
    {
        if(n.AbsorbedBy!=null || State.VictoryOutcome is {} outcome && !outcome.Winners.Contains(n.Id))
            return "National defeat";
        if(!State.Citizens.TryGetValue(owner,out var c) || c.Health<=0)return "Leader died";
        if(c.Health<25 || !CanServe(c,n.Id))return "Leader incapacitated or unavailable";
        if(n.Leader?.Citizen!=owner || n.Leader.Sequence!=term)return "Leadership changed";
        return null;
    }

    private void RecordCareer(SeatState seat,bool won,string reason)
    {
        var log=seat.Careers??=new();
        if(log.Count==12)log.RemoveAt(0);
        log.Add(new(seat.Number,seat.Read("personalOwner"),seat.Read("personalTerm"),seat.Read("personalStart"),
            Day,seat.Trust,won,reason));
    }

    private void ReviewPersonalGoal(Nation n,SeatBoard? board=null)
    {
        var s=n.Seat;
        if(s.Read("personalState")!=1)return;
        var loss=PersonalLoss(n,s.Read("personalOwner"),s.Read("personalTerm"));
        if(loss==null && (board?.Earned!=true || s.Trust<50 || Day-s.Read("personalStart")<3))return;
        RecordCareer(s,loss==null,loss??board!.Achievement??"Achievement earned");
        s.Set("personalState",loss==null?2:3);
        s.Set("personalEnd",Day);
        string result=loss==null?$"Personal victory · {n.Leader!.Name} · {board!.Achievement}":$"Personal challenge ended · {loss}.";
        Minute(n,"Personal challenge",result);
        Tell(n.Id,result);
    }
}

internal static class SeatGoalRules
{
    internal static void Validate(SeatState s,int day)
    {
        if(s.Careers is {} history)
        {
            if(history.Count>12)throw new InvalidDataException("Too many personal results.");
            int prior=0;
            foreach(var result in history)
            {
                if(result==null || result.Charter is <656 or >695 || result.Owner<1 || result.Term<1 ||
                    result.Start<1 || result.Start<prior || result.End<result.Start || result.End>day ||
                    result.Trust is <0 or >100 || result.Won && (result.Trust<50 || result.End-result.Start<3) ||
                    result.Reason is not {Length:>0 and <=512})
                    throw new InvalidDataException("Invalid personal result.");
                prior=result.End;
            }
        }
        int status=s.Read("personalState"),start=s.Read("personalStart"),end=s.Read("personalEnd"),
            owner=s.Read("personalOwner"),term=s.Read("personalTerm");
        if(status==0 && start==0 && end==0 && owner==0 && term==0)return;
        if(s.Number is <656 or >695 || status is <1 or >3 || start<1 || start>day || owner<=0 || term<=0 ||
            (status==1?end!=0:end<start || end>day) || status==2 && end-start<3)
            throw new InvalidDataException("Invalid character challenge.");
    }
}
