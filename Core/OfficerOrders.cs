using System.Text.Json.Serialization;

namespace Sovereign.Core;

// Configuration travels with templates. Current contacts, timers and orders
// stay with their particular wing, including on a mid-action save.
public sealed record OfficerOrders
{
    public int Pursuit {get;init;}=25;
    public int Strength {get;init;}=25;
    public int Morale {get;init;}=30;
    public int Stamina {get;init;}=15;
    public int Rations {get;init;}=1;
    public int Aggression {get;init;}=50;
    public int Priority {get;init;}=50;
    public bool BreakRanks {get;init;}=true;
    public bool AskForHelp {get;init;}=true;
    public bool Withdraw {get;init;}=true;
    public bool Resume {get;init;}
}

public sealed partial class Wing
{
    public OfficerOrders Orders {get;set;}=new();
    public Delegation ResumeMode {get;set;}
    public long AssistanceUntil {get;set;}
    public int Relieving {get;set;}
    public Point? ReliefPost {get;set;}
    public long CommittedUntil {get;set;}
    public string LastRule {get;set;}="";
    public long LastRuleTick {get;set;}
    public long RuleHoldUntil {get;set;}
    public long LastOrder {get;set;}
    public long LastContact {get;set;}
    public long RecoverUntil {get;set;}
    public long HarassUntil {get;set;}
    public Point? MarkedReserve {get;set;}
    public FireRule? SavedFire {get;set;}
    public int ActingFor {get;set;}
    public long ActingUntil {get;set;}
}

public sealed partial class FieldService
{
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)]
    public int Appointments {get;set;}
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)]
    public int SignalsGiven {get;set;}
}

public sealed partial class Simulation
{
    private bool InCommand(Citizen c,Wing w) =>
        State.Citizens.TryGetValue(w.Officer,out var leader) && leader.Field is {Routed:false,Captor:<0} &&
        leader.Field.Wing==w.Id && FieldFit(leader,w.Nation) && c.Position.DistanceTo(leader.Position)<=CommandRange(leader);

    public string OfficerApproach(Wing w) => w.Trait switch
    {
        Temper.Cautious => "Withdraws 12 morale points earlier and avoids superior forces.",
        Temper.Bold => "Accepts 8 points less morale. More likely to press a charge.",
        Temper.Inspiring => "Recovers resolve faster within command range.",
        Temper.Methodical => "Regroups dispersed ranks before an attack.",
        Temper.Logistician => "Plans resupply one day earlier.",
        Temper.Horseman => "Turns around braced infantry from further away.",
        _ => ""
    };

    public bool AssignActingOfficer(Wing w,int id,int seconds)
    {
        if(id==w.Officer || !Ranks(w).Any(c=>c.Id==id && c.Field!.Routed==false))return false;
        int original=w.ActingFor==0?w.Officer:w.ActingFor;
        Appoint(w,id);
        w.ActingFor=original;
        w.ActingUntil=Tick+Rules.TickRate*Math.Clamp(seconds,5,300);
        return true;
    }

    public void RestoreOfficer(Wing w)
    {
        int original=w.ActingFor;
        w.ActingFor=0;
        w.ActingUntil=0;
        if(original!=0 && Ranks(w).Any(c=>c.Id==original && !c.Field!.Routed))Appoint(w,original);
    }

    public void MarkReserve(Wing w,Point point)
    {
        w.MarkedReserve=point;
        w.ReserveAt=point;
        w.Review=0;
    }

    private void ReclaimOrder(Wing w,bool temporary)
    {
        w.ResumeMode=temporary && w.Orders.Resume ? (w.Delegate==Delegation.Manual?w.ResumeMode:w.Delegate):Delegation.Manual;
        if(w.SavedFire is {} fire){SetFire(w,fire);w.SavedFire=null;}
        w.Delegate=Delegation.Manual;
        w.Relieving=0;
        w.ReliefPost=null;
        w.CommittedUntil=w.RecoverUntil=w.RuleHoldUntil=w.AssistanceUntil=w.HarassUntil=0;
        w.Decision=w.ResumeMode==Delegation.Manual?"Manual command":"Manual command · delegation resumes on arrival";
    }

    private void RequestRelief(Wing w)
    {
        w.AssistanceUntil=Tick+Rules.TickRate*12;
    }

    private void ReviewOrders(Wing w,Citizen[] ranks)
    {
        if(w.ActingUntil>0 && Tick>=w.ActingUntil)RestoreOfficer(w);
        if(w.ResumeMode!=Delegation.Manual && w.Delegate==Delegation.Manual &&
            Tick>=w.RuleReady && ranks.All(c=>!c.Moving && c.Orders.Count==0 && c.Activity!=Activity.Fighting))
        {
            var resume=w.ResumeMode;
            DelegateWing(w,resume);
            w.Decision="Resuming command";
        }
        if(w.Delegate!=Delegation.Manual && w.Orders.AskForHelp && Tick>=w.AssistanceUntil &&
            (w.StrengthPercent<50 || w.Morale<40 || w.DisorderedUntil>Tick) &&
            ranks.Any(c=>c.Field!.LastHit>0 && Tick-c.Field.LastHit<6*Rules.TickRate))
            RequestRelief(w);
    }

    public string? SignalProblem(Wing w,Signal signal)
    {
        if(!State.Citizens.TryGetValue(w.Officer,out var leader)||leader.Field is not {Routed:false} f ||
            f.Wing!=w.Id || !FieldFit(leader,w.Nation))return "No available commander";
        if(Tick<f.AbilityReady)return $"Command recovering · {Math.Ceiling((f.AbilityReady-Tick)*Step)} s";
        if(Tick<f.Stagger || leader.Fatigue>=92 || leader.Health<Rules.Units[leader.Unit!.Value].Health*.15f)
            return "Commander incapacitated or exhausted";
        if(signal==Signal.Commit && (!w.Reserve || !FieldArmy.Wings.TryGetValue(w.Link,out var link) ||
            link==w || link.Nation!=w.Nation))return "Choose a reserve and link its destination";
        bool Ready(Citizen c)=>!c.Field!.Routed && InCommand(c,w);
        if(signal==Signal.Standard && !Ranks(w).Any(c=>c.Unit==UnitKind.FlagBearer && Ready(c)))return "No standard in range";
        if(signal==Signal.Volley && !Ranks(w).Any(c=>CanShoot(c) && Ready(c)))return "No loaded missile troops in range";
        if(signal==Signal.Brace && !Ranks(w).Any(c=>Pole(c) && !Rider(c) && Ready(c)))return "No spears in range";
        if(signal==Signal.ForcedMarch && w.Stamina<25)return "Rest before forcing the march";
        if(signal is Signal.Reform or Signal.HoldFast or Signal.Standard or Signal.Withdraw or Signal.Commit)
            return FormationIssue(w,w.Plan.Shape);
        return null;
    }

    public string SignalSummary(Wing w,Signal signal)
    {
        if(!State.Citizens.TryGetValue(w.Officer,out var leader))return "No commander";
        float range=CommandRange(leader);
        int recipients=Ranks(w).Count(c=>InCommand(c,w) && (signal==Signal.Rally||!c.Field!.Routed) &&
            (signal!=Signal.Volley||CanShoot(c)) && (signal!=Signal.Brace||Pole(c)&&!Rider(c)));
        var effect=signal switch
        {
            Signal.Rally=>"Restore nearby resolve and regroup",
            Signal.HoldFast=>"Hold position and resist routing",
            Signal.Inspire=>"Recover confidence more quickly",
            Signal.ForcedMarch=>"Trade stamina for speed",
            Signal.Brace=>"Set spears against a charge",
            Signal.Volley=>"Prepare a coordinated release",
            Signal.Reform=>"Return to assigned ranks",
            Signal.Withdraw=>"Fall back to the marked point",
            Signal.Commit=>"Advance to the linked formation",
            _=>"Regroup at the standard bearer"
        };
        return $"{effect} · {recipients}/{w.Members.Count} in reach · {range:0.#} m · {SignalProblem(w,signal)??"Ready"}";
    }
}
