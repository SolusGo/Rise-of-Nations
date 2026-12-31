namespace Sovereign.Core;

// An institution can put its newest report into practice. A second report
// supersedes an unread copy. Output remains the lifetime production statistic.
public enum ReportUse { Apprenticeship, Deputation, Study, Exchange, Cabinet }
public sealed record ReportPlan(ReportUse Use,int MinimumAge,int Gold,string Name,string Detail,string? Issue,
    int Target=0,string Key="",int Priority=0);
public sealed record ReportReceipt(int Report,int Day,int Age,ReportUse Use,string Outcome)
{
    public static int Minimum(ReportUse use)=>use switch
    {
        ReportUse.Apprenticeship=>1,ReportUse.Deputation=>5,ReportUse.Study=>9,ReportUse.Exchange=>11,ReportUse.Cabinet=>14,
        _=>throw new ArgumentOutOfRangeException(nameof(use))
    };
    public static string Preview(int age)=>age switch
    {
        1=>"Use a report to pay an apprentice and pass on experience.",
        5=>"Send a deputation to hear the least loyal town.",
        9=>"Contribute to a funded research programme with working scholars.",
        11=>"Publish findings with an existing research partner.",
        14=>"Use a proven charter practice to rehearse a cabinet decision.",
        _=>""
    };
    internal void Validate(int output,int now)
    {
        if(Report<1 || Report>output || Day<1 || Day>now || Age is <0 or >16 || !Enum.IsDefined(Use) ||
            Age>0 && Age<Minimum(Use) || Outcome is not {Length:>0 and <=2048})
            throw new InvalidDataException("Invalid institutional publication.");
    }
}

public sealed partial class Simulation
{
    public IEnumerable<ReportPlan> ReportUses(int nation)
    {
        var n=State.Nations[nation];
        if(n.Seat.Project is not {Ready:true} p || p.Number!=n.Seat.Number)yield break;
        foreach(var use in Enum.GetValues<ReportUse>())yield return AssessReport(n,p,use);
    }

    private ReportPlan AssessReport(Nation n,SeatProject p,ReportUse use)
    {
        int minimum=ReportReceipt.Minimum(use);
        int fee=use switch{ReportUse.Apprenticeship=>2,ReportUse.Deputation=>3,ReportUse.Study=>4,ReportUse.Exchange=>5,_=>6};
        int age=CurrentAge(n.Id);
        string? block=age>0 && age<minimum ? $"Opens in Age {minimum}." :
            !p.Active || p.Number!=n.Seat.Number || !State.Buildings.TryGetValue(p.Host,out var host) ||
            host.Health<MaxStructureHealth(host)*.7f || host.Improvement!=null || !InstitutionalHost(n,host) ||
            p.Dedicated && Workers(host.Id)==0 || n.SeatLostDay!=0 || n.Exile!=null || n.Leader==null ? "Restore the institution first." :
            p.Output<1 || p.Publication?.Report==p.Output ? "Wait for the next report." :
            n.Treasury-fee<n.Seat.Reserve ? $"Protect the reserve of {n.Seat.Reserve} gold." : null;
        ReportPlan Plan(string name,string text,string? issue=null,int target=0,string key="",int priority=0)=>
            new(use,minimum,fee,name,text,block??issue,target,key,priority);
        switch(use)
        {
            case ReportUse.Apprenticeship:
            {
                var pupil=Trials(n).Where(c=>c.Id!=n.Leader?.Citizen && c.Unit==null && c.Hunger<20 && c.Migration==null &&
                    c.Experience<154 && c.Happiness>=35 && c.Age is >=16 and <=28)
                    .MinBy(c=>c.Experience);
                return Plan("Sponsor an apprentice",pupil==null?"A young civilian learns a trade.":
                    $"{pupil.PersonalName} receives two gold and six experience.",
                    pupil==null?"Needs an available civilian aged 16–28.":null,pupil?.Id??0,priority:1);
            }
            case ReportUse.Deputation:
            {
                var town=State.Settlements.Values.Where(t=>t.Nation==n.Id && t.AbandonedDay==null &&
                    t.Loyalty<90 && Occupant(t)==null).MinBy(t=>t.Loyalty);
                return Plan("Hear a deputation",town==null?"Invite the least loyal free town.":
                    $"A hearing raises loyalty in {town.Name} from {town.Loyalty:0.#} to {town.Loyalty+4:0.#}.",
                    town==null?"No free town below 90 loyalty.":null,town?.Id??0,priority:town?.Loyalty<50?9:2);
            }
            case ReportUse.Study:
            {
                string? id=n.Research.Queue.FirstOrDefault();
                if(id==null || !n.Research.Funded.Contains(id) || ResearchProblem(n.Id,id)!="")
                    return Plan("Submit field notes","Advance the current study by up to 5% of its total work.",
                        "Requires a funded, staffed and unpaused study with prerequisites met.");
                var tech=Rules.Technologies[id];float progress=n.Research.Progress.GetValueOrDefault(id);
                return Plan("Submit field notes",$"{tech.Name} gains up to 5% of total work, capped at 90%. Scholars must finish the study.",
                    progress>=tech.Work*.9f?"The study is already at the final review.":null,key:id,priority:6);
            }
            case ReportUse.Exchange:
            {
                var other=HasDiplomacy?State.Nations.FirstOrDefault(b=>b.Id!=n.Id && b.Leader!=null && b.AbsorbedBy==null &&
                    b.Exile==null && b.SeatLostDay==0 && !MayFight(n.Id,b.Id) &&
                    LiveTreaties(n.Id,b.Id,TreatyKind.ResearchPact).Any()):null;
                return Plan("Publish joint findings",other==null?"Share a paper with a research partner.":
                    $"Send two gold to {other.Name}. Both governments gain three diplomatic trust.",
                    other==null?"An active research partner is required.":null,other?.Id??-1,priority:4);
            }
            default:
            {
                var seat=SeatFacilities.All[p.Number];
                var pair=n.Ministry.Cabinet.Where(m=>m.Value.Experience<19 && ServingDirector(n,m.Value.Citizen)!=null)
                    .OrderBy(m=>m.Value.Experience).FirstOrDefault();
                var holder=pair.Value;
                return Plan("Cabinet rehearsal",holder==null?"A serving minister rehearses a charter decision.":
                    $"{State.Citizens[holder.Citizen].PersonalName} gains two points of ministerial experience in {pair.Key}.",
                    n.Seat.Read(seat.Account)<=0?"First fulfil the charter practice · "+seat.Activity:
                    holder==null?"Requires a serving minister below 19 experience.":null,(int)pair.Key,priority:5);
            }
        }
    }

    public string? PublishReport(int nation,int host,int output,ReportPlan quote)
    {
        var n=State.Nations[nation];
        if(!Enum.IsDefined(quote.Use) || n.Seat.Project is not {Ready:true} p || p.Host!=host || p.Output!=output ||
            p.Number!=n.Seat.Number || quote!=AssessReport(n,p,quote.Use))return "The report or recipient changed. Review the options.";
        if(quote.Issue!=null)return quote.Issue;
        n.Spend(Resource.Gold,quote.Gold);
        switch(quote.Use)
        {
            case ReportUse.Apprenticeship:
                var c=State.Citizens[quote.Target];c.Wealth+=quote.Gold;AddExperience(c,6);break;
            case ReportUse.Deputation:
                State.Settlements[quote.Target].Loyalty+=4;break;
            case ReportUse.Study:
                float work=Rules.Technologies[quote.Key].Work;var research=n.Research.Progress;
                research[quote.Key]=Math.Min(work*.9f,research.GetValueOrDefault(quote.Key)+work*.05f);break;
            case ReportUse.Exchange:
                var other=State.Nations[quote.Target];other.SetTreasury(other.Treasury+2);
                ChangeRelation(n.Id,other.Id,3,0,"Joint publication");
                ChangeRelation(other.Id,n.Id,3,0,"Joint publication");
                Minute(other,"Joint publication",n.Name+" shared research and two gold.");break;
            case ReportUse.Cabinet:
                var key=(Portfolio)quote.Target;var m=n.Ministry.Cabinet[key];
                n.Ministry.Cabinet[key]=m with {Experience=m.Experience+2};break;
        }
        p.Publication=new(output,Day,CurrentAge(nation),quote.Use,quote.Detail);
        Minute(n,SeatFacilities.All[p.Number].Name,quote.Detail);
        return null;
    }

    private void UseNationalReport(Nation n,SeatProject p)
    {
        if(!n.Computer || n.Leader==null || n.MealCoverage<.98f || n.MissedPay is {Count:>0} ||
            n.Treasury<n.Seat.Reserve+50 || p.Publication?.Day+12>Day)return;
        var choice=ReportUses(n.Id).Where(r=>r.Issue==null).MaxBy(r=>r.Priority);
        if(choice!=null)PublishReport(n.Id,p.Host,p.Output,choice);
    }
}
