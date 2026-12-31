namespace Sovereign.Core;

public enum DecisionControl { Manual, Assisted, Delegated, Automatic }
public sealed record SeatTask(string Id,string Name,string Detail,int Price,int Term,int Day,bool Approved)
{
    // Zero is the original one-time approval. A batch keeps its expiry even
    // when it reaches its final use.
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int BatchLeft {get;init;}
    [System.Text.Json.Serialization.JsonIgnore]
    public string ApprovalLabel=>!Approved?"Manual review":BatchLeft==0?"Approved once":
        $"{BatchLeft} remaining · through day {Day+29}";
}
public sealed record ReservedChoice(string Id,string Name);
public sealed record SeatRecommendation(string? Action,string Reason,int Gold);
public sealed class DecisionOrders
{
    public const int Limit=12;
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public List<ReservedChoice>? ManualOnly {get;set;}
    public bool Reserved(string id)=>ManualOnly?.Exists(c=>c.Id==id)==true;
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public List<SeatStandingOrder>? Standing {get;set;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int MaterialReserve {get;set;}
    public List<SeatTask> Queue {get;set;}=[];
    public bool Advice {get;set;}
    public bool SuspendInWar {get;set;}
    public int Ceiling {get;set;}=10000;
    public int Interval {get;set;}=1;
    public void Validate(int day)
    {
        if(ManualOnly is { } choices && (choices.Count>64 ||
            choices.Any(c=>c==null||c.Id is not {Length:>0 and <=256}||c.Name is not {Length:>0 and <=512}) ||
            choices.Select(c=>c.Id).Distinct().Count()!=choices.Count))
            throw new InvalidDataException("Invalid list of decisions reserved for personal approval.");
        if(MaterialReserve is <0 or >10000 || Standing is {Count:>4} ||
            Standing!=null && (Standing.Any(j=>j==null)||Standing.Select(j=>j.Kind).Distinct().Count()!=Standing.Count) ||
            Ceiling is <0 or >10000 || Interval is <1 or >30 || Queue==null || Queue.Count>Limit ||
            Queue.Any(t=>t==null || t.Id is not {Length:>0 and <=256} || t.Name is not {Length:>0 and <=512} ||
                t.Detail is not {Length:<=4096} || t.Price<0 || t.BatchLeft is <0 or >3 || t.BatchLeft>0&&!t.Approved || Reserved(t.Id) || t.Term<1 || t.Day<1 || t.Day>day) ||
            Queue.Select(t=>t.Id).Distinct().Count()!=Queue.Count)
            throw new InvalidDataException("Invalid government task queue.");
        if(Standing!=null)foreach(var order in Standing)order.Validate(day);
    }
}

public sealed partial class Simulation
{
    // Existing saves continue to use their separate switches. Presets never
    // place an order or authorise a constitutional change.
    public void SetDecisionControl(int nation,DecisionControl level)
    {
        if(!Enum.IsDefined(level))throw new ArgumentOutOfRangeException(nameof(level));
        var n=State.Nations[nation];var s=n.Seat;
        var orders=s.Orders??=new();
        orders.Advice=level!=DecisionControl.Manual;
        s.DelegateActions=level>=DecisionControl.Delegated;
        if(level!=DecisionControl.Automatic)s.DelegateProgrammes=false;
        s.DelegateLaws=n.Ministry.Automatic=n.Agenda.DelegateMinor=level==DecisionControl.Automatic;
        if(level<DecisionControl.Delegated && orders.Standing is {} jobs)
            for(int i=0;i<jobs.Count;i++)jobs[i]=jobs[i] with {Approved=false};
        if(level<DecisionControl.Delegated && s.WorksOrder is {} order)s.WorksOrder=order with {Approved=false};
        if(level<DecisionControl.Delegated)
            for(int i=0;i<orders.Queue.Count;i++)orders.Queue[i]=orders.Queue[i] with {Approved=false,BatchLeft=0};
    }

    public string? ReserveChoice(int nation,string id,bool reserve)
    {
        var n=State.Nations[nation];
        var settings=n.Seat.Orders;
        if(!reserve)
        {
            if(settings?.ManualOnly is not {} items||items.RemoveAll(c=>c.Id==id)==0)
                return "This decision is no longer reserved.";
            if(items.Count==0)settings.ManualOnly=null;
        }
        else
        {
            if(settings?.Reserved(id)==true)return "Already reserved for personal decisions.";
            if(settings?.ManualOnly?.Count>=64)return "Release a reserved decision to make space.";
            var offer=SeatOptions(nation).Choices.Find(c=>c.Id==id);
            var pending=settings?.Queue.Find(c=>c.Id==id);
            if(offer==null&&pending==null)return "This choice has left the agenda.";
            settings=n.Seat.Orders??=new();
            settings.Queue.RemoveAll(c=>c.Id==id);
            (settings.ManualOnly??=[]).Add(new(id,offer?.Name??pending!.Name));
        }
        if(nation==0)_playerBrief=null;
        return null;
    }

    public string? QueueDecision(int nation,string id)
    {
        var n=State.Nations[nation];
        if(n.Leader==null)return "Wait for an accession before scheduling decisions.";
        if(n.Seat.Orders?.Reserved(id)==true)return "Release the manual restriction in Automation before queuing this decision.";
        if(n.Seat.Orders?.Queue.Count>=DecisionOrders.Limit)return "Remove or finish a task to make space.";
        if(n.Seat.Orders?.Queue.Any(q=>q.Id==id)==true)return "Already in the queue.";
        var a=SeatOptions(nation).Choices.Find(a=>a.Id==id);
        if(a==null)return "That action is no longer offered.";
        var orders=n.Seat.Orders??=new();
        orders.Queue.Add(new(a.Id,a.Name,a.Detail,a.Gold,n.Leader.Sequence,Day,false));
        return null;
    }

    public string? ConfirmDecision(int nation,string id,bool approved,bool threeUses=false)
    {
        var n=State.Nations[nation];
        var tasks=n.Seat.Orders?.Queue;
        int index=tasks?.FindIndex(q=>q.Id==id)??-1;
        if(tasks==null || index<0)return "Task already removed.";
        if(nation==0)_playerBrief=null;
        if(!approved){tasks[index]=tasks[index] with {Approved=false,BatchLeft=0};return null;}
        if(n.Leader==null)return "Wait for a leader.";
        var a=SeatOptions(nation).Choices.Find(a=>a.Id==id);
        if(a==null)return "This action has left the agenda.";
        if(threeUses && a.Priority<=0)return "Only routine decisions can be repeated. Wait until the government recommends this action.";
        tasks[index]=new(a.Id,a.Name,a.Detail,a.Gold,n.Leader.Sequence,Day,true){BatchLeft=threeUses?3:0};
        return null;
    }

    private string? DelegationHold(Nation n,SeatOption a)
    {
        var s=n.Seat;
        if(a.Problem!=null)return a.Problem;
        if(a.Gold>0 && n.Treasury-a.Gold<s.Reserve)
            return $"Treasury reserve protected. Accumulate {a.Gold+s.Reserve} gold or lower the reserve.";
        if(a.Gold>0 && s.ProtectedPaydays!=0 && n.Treasury-a.Gold<OrderedReserve(n))
            return $"Protecting {s.ProtectedPaydays} payday(s). Leave {OrderedReserve(n):N0} gold or change Automation.";
        if(s.Orders is {} o)
        {
            if(o.Reserved(a.Id))return "Reserved for personal control. Release it in Automation to permit delegation.";
            if(a.Gold>o.Ceiling)return "Above the decision price limit. Increase the limit or act manually.";
            if(s.Acted>0 && Day-s.Acted<o.Interval)return $"Next review on {new CampaignDate(s.Acted+o.Interval)}. Change the interval to act sooner.";
            if(o.SuspendInWar && State.Wars.Values.Any(w=>w.Ended==null && (w.Attackers.Contains(n.Id)||w.Defenders.Contains(n.Id))))
                return "Wartime hold. Disable the hold or decide manually.";
        }
        return null;
    }

    public string? TaskProblem(int nation,SeatTask task,SeatBoard board)
    {
        var n=State.Nations[nation];
        var a=board.Choices.Find(x=>x.Id==task.Id);
        if(a==null)return "The target or opportunity is no longer available. Remove this task or select another decision.";
        if(n.Leader?.Sequence!=task.Term)return "A new term has begun. Review the decision with the new leader.";
        if(task.BatchLeft>0&&Day-task.Day>=30)return "The 30-day approval expired. Review the current offer or withdraw the task.";
        if(a.Priority<=0)return "This choice requires a personal decision under current conditions. Review it in Decisions.";
        if(a.Name!=task.Name || a.Detail!=task.Detail || a.Gold>task.Price || task.BatchLeft>0&&a.Gold!=task.Price)
            return "The terms changed. Review the new offer before approving it.";
        if(DelegationHold(n,a) is {} hold)return hold;
        if(task.BatchLeft>0&&a.Gold>0&&n.Treasury-a.Gold<RoutineReserve(n))
            return "Protecting wages and upkeep. Save more gold before repeating this decision.";
        if(n.Seat.Orders?.Queue.FirstOrDefault()!=task)return "Waiting for an earlier task. Move this one to the front to prioritise it.";
        if(!task.Approved)return "Ready for review. Decide manually or approve one execution.";
        if(n.Seat.Founded+1>=Day)return "Delegation starts at the first review after the founding period.";
        if(n.MissedPay is {Count:>0} || n.MealCoverage<.95f || n.SeatLostDay>0)
            return "Emergency hold. Restore wages, meals and the seat of government or decide manually.";
        return null;
    }

    // Government authors set eligibility and priorities. During shortages,
    // keep the strategic cash buffer intact and prefer cheaper near-ties.
    private SeatOption? RecommendDecision(Nation n,SeatBoard board,out string why)
    {
        bool crisis=board.Crisis!=null;
        bool strain=n.MealCoverage<.95f || n.MissedPay is {Count:>0} || n.SeatLostDay>0 ||
            n.Strategy?.Goal is StrategicGoal.Survival or StrategicGoal.FoodSecurity or StrategicGoal.Rebuilding;
        bool frugal=n.Ministry.Current is {} term && SeatPersonalities.ByName.TryGetValue(term.Personality,out var p) &&
            (p.Preference==CabinetPreference.Austerity || p.Priority==Portfolio.Finance);
        int cushion=strain && !crisis && n.Computer?(int)Math.Ceiling(n.Strategy?.GoldReserve??0):0;
        double payroll=crisis?0:RoutineReserve(n);
        // An automatic office may still take a free action while its
        // first merchants are travelling. Keep two full paydays in cash.
        if(!crisis && n.Computer && !HasAges && Day-n.Seat.Founded<CampaignDate.DaysPerYear)
            payroll=Math.Max(payroll,2*PreviousPayday(n));
        SeatOption? best=null;
        string? blocked=null;
        int score=int.MinValue,blockedPriority=-1;
        foreach(var a in board.Choices)
        {
            if(a.Priority<=0)continue;
            string? issue=DelegationHold(n,a);
            if(issue==null && a.Gold>0 && n.Treasury-a.Gold<cushion)
                issue=$"Maintaining a strategic reserve of {cushion} gold.";
            if(issue==null && a.Gold>0 && n.Treasury-a.Gold<payroll)
                issue=$"Protecting {payroll:0} gold for wages and upkeep.";
            if(issue!=null)
            {
                if(a.Priority>blockedPriority){blockedPriority=a.Priority;blocked=issue;}
                continue;
            }
            int value=a.Priority*10-(crisis?0:Math.Min(20,a.Gold)*(strain?2:frugal?1:0));
            if(value>score || value==score && (strain || frugal) && a.Gold<best!.Gold)
            {score=value;best=a;}
        }
        why=best==null?blocked??"No routine decision is recommended. Review manual choices.":
            crisis?"Crisis response takes precedence over savings.":
            strain?"Food, wages or reconstruction put a premium on conserving cash.":
            frugal?"The current leader favours lower fees among close choices.":
            "Highest available institutional priority within the budget.";
        return best;
    }

    public SeatRecommendation DecisionAdvice(int nation,SeatBoard board)
    {
        var n=State.Nations[nation];
        if(n.Seat.Orders?.Queue.FirstOrDefault() is {} job)
            return new(job.Name,TaskProblem(nation,job,board)??job.ApprovalLabel+" · next execution at the next review.",job.Price);
        var best=RecommendDecision(n,board,out string why);
        return new(best?.Name,why,best?.Gold??0);
    }

    // The simulation test runner samples the exact board used for AI decisions.
    // The partial call is omitted from game builds.
    partial void ObserveDelegation(Nation n,SeatBoard board);

    private void RunDelegation(Nation n,SeatBoard board)
    {
        ObserveDelegation(n,board);
        var s=n.Seat;
        if(!n.Computer && s.Orders?.Queue.FirstOrDefault() is {} task)
        {
            if(TaskProblem(n.Id,task,board)==null)
                ApplySeat(n,board.Choices.First(a=>a.Id==task.Id),task);
            return; // A blocked task never falls through to discretionary spending.
        }
        if((n.Computer||s.DelegateActions) && RecommendDecision(n,board,out _) is {} action)
            ApplySeat(n,action);
    }
}
