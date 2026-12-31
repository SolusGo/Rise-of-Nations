namespace Sovereign.Core;

// Constitutional changes can be rarer than hundreds of daily minutes. Keep a
// separate compact record of the outgoing office and the obligations it closed.
public sealed record CharterChange(int Day,int From,int To,int Citizen,string Leader,string PriorTitle,
    string NewTitle,int Term,int Charges,int Orders,int Project,int Ministers,int Heir,int Consort)
{
    internal static void Validate(List<CharterChange>? history,int today,int current)
    {
        if(history==null)return;
        if(history.Count is 0 or >24)throw new InvalidDataException("Invalid constitutional register length.");
        int date=0,previous=0;
        foreach(var entry in history)
        {
            if(entry==null || entry.Day<1 || entry.Day>today || entry.Day<date || entry.Citizen<=0 || entry.Term<=0 ||
                entry.From is <1 or >765 || entry.To is <1 or >765 || entry.To==entry.From || previous>0 && previous!=entry.From ||
                string.IsNullOrWhiteSpace(entry.Leader) || string.IsNullOrWhiteSpace(entry.PriorTitle) || string.IsNullOrWhiteSpace(entry.NewTitle) ||
                entry.Orders<0 || entry.Project<0 || entry.Charges<0 || entry.Ministers is <0 or >25 || entry.Heir<0 || entry.Consort<0)
                throw new InvalidDataException("Invalid constitutional change.");
            previous=entry.To;date=entry.Day;
        }
        if(previous!=current)throw new InvalidDataException("Constitutional register does not match the current government.");
    }
}

public sealed partial class Simulation
{
    private void RegisterCharterChange(Nation n,GovernmentRule old,GovernmentRule next,Citizen? elected=null)
    {
        var s=n.Seat;
        var history=s.Transitions??=[];
        if(history.Count==24)history.RemoveAt(0);
        int id=elected?.Id??n.Leader!.Citizen;
        string name=elected?.PersonalName??n.Leader!.Name;
        int termNumber=(n.Leader?.Sequence??0)+(elected==null?0:1);
        history.Add(new(Day,s.Number,next.CatalogueNumber,id,name,old.LeaderTitle,next.LeaderTitle,
            termNumber,elected==null?TransitionGold:0,(s.Orders?.Queue.Count??0)+(s.WorksOrder==null?0:1),s.Project?.Host??0,
            n.Ministry.Cabinet.Count,n.Ministry.CrownHeir,s.Number==1?s.Read("consort"):0));
        if(elected==null && n.Ministry.Current is {} term)n.Ministry.Current=term with {Title=next.LeaderTitle};
        if(s.Project is {} rooms && rooms.Number!=next.CatalogueNumber)
        {
            rooms.Strength=0;rooms.Active=false;
            rooms.Status="Historic rooms · dormant under the present government";
        }
        Record(HistoricalEventKind.Honour,n.Id,id,name,n.Capital,
            $"Constitution · {old.Name} → {next.Name}. {next.LeaderTitle} confirmed in office.");
    }
}
