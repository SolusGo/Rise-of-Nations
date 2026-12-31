namespace Sovereign.Core;

internal static class SeatTasksChecks
{
    public static void Run(Balance rules)
    {
        Simulation.CheckTaskQueue(rules);
        Simulation.CheckStandingProposals(rules);
        Simulation.CheckPersonalDecisions(rules);
    }
}

public sealed partial class Simulation
{
    internal static void CheckTaskQueue(Balance rules)
    {
        static void Need(bool condition,string error)
        {
            if(!condition)throw new InvalidOperationException(error);
        }
        var profiles=rules.Nations.CampaignProfiles(3,42);
        profiles[0]=profiles[0] with {Government=Government.Monarchy,Traits=[]};
        var g=New(rules,42,profiles,new WorldSettings(Diplomacy:true));
        var n=g.State.Nations[0];n.SetTreasury(200);
        Need(g.QueueDecision(0,"bad")!=null && n.Seat.Orders==null,"Unknown task changed state.");
        Need(g.QueueDecision(0,"grant")==null && g.QueueDecision(0,"grant")!=null &&
            g.QueueDecision(0,"peers")==null,"Task insertion or duplicate handling failed.");
        var orders=n.Seat.Orders!;
        Need(g.NationalBulletins().Any(i=>i.Route==BulletinRoute.Tasks),"No task alert.");
        g.SetDecisionControl(0,DecisionControl.Automatic);
        Need(n.Seat.DelegateActions && n.Seat.DelegateLaws && n.Ministry.Automatic && n.Agenda.DelegateMinor,
            "Automation preset incomplete.");
        Need(g.ConfirmDecision(0,"grant",true)==null,"Could not approve the task.");
        g.SetDecisionControl(0,DecisionControl.Assisted);
        Need(orders.Advice && !orders.Queue[0].Approved && !n.Seat.DelegateActions && !n.Ministry.Automatic &&
            !n.Seat.DelegateLaws && !n.Agenda.DelegateMinor,"Assisted did not withdraw approvals.");
        g.SetDecisionControl(0,DecisionControl.Delegated);
        int until=g.Day+3;
        while(n.Seat.Reviewed<until)g.Advance();
        Need(n.Seat.Acted==0,"Blocked queue fell through to discretionary spending.");
        Need(g.ConfirmDecision(0,"grant",true)==null,"Could not authorise estate.");
        n.Seat.Reserve=300;
        string? Issue()=>g.TaskProblem(0,orders.Queue[0],g.SeatOptions(0));
        Need(Issue()?.Contains("reserve")==true,"Reserve could be violated.");
        n.Seat.Reserve=20;
        var lastPay=n.Money.LastPayroll;
        n.Money.LastPayroll=200;
        Need(g.ProtectPaydays(0,2)==null && Issue()?.Contains("payday")==true,"Queue bypassed payroll protection.");
        n.Money.LastPayroll=lastPay;
        g.ProtectPaydays(0,0);
        orders.Ceiling=5;
        Need(Issue()?.Contains("price limit")==true,"Decision fee ceiling failed.");
        orders.Ceiling=50;
        var original=orders.Queue[0];
        orders.Queue[0]=original with {Term=original.Term+1};
        Need(Issue()?.Contains("new term")==true,"Term change ignored.");
        orders.Queue[0]=original with {Price=0};
        Need(Issue()?.Contains("terms")==true,"Price increase ignored.");
        orders.Queue[0]=original with {Detail="Former policy"};
        Need(Issue()?.Contains("terms")==true,"Terms change ignored.");
        orders.Queue[0]=original;
        n.MealCoverage=.2f;
        Need(Issue()?.Contains("Emergency")==true,"A famine allowed discretionary queue spending.");
        n.MealCoverage=1;n.MissedPay=null;
        var war=new War{Id=1};war.Attackers.Add(0);war.Defenders.Add(1);g.State.Wars.Add(1,war);
        orders.SuspendInWar=true;
        Need(Issue()?.Contains("Wartime")==true,"War hold ignored.");
        g.State.Wars.Remove(1);
        Need(Issue()==null,Issue()??"Unexpected task blocker.");
        var replay=Load(rules,g.Save());
        int next=g.Day+1;
        foreach(var sim in new[]{g,replay})
        {
            var nation=sim.State.Nations[0];
            while(nation.Seat.Reviewed<next)sim.Advance();
            Need(nation.Seat.Read("estates")==1 && nation.Seat.Orders?.Queue.Single().Id=="peers",
                "Approved decision was lost or repeated.");
            while(nation.Seat.Reviewed<next+2)sim.Advance();
            Need(nation.Seat.Acted==next,"An unapproved task or fallback was executed.");
        }
        Need(g.Save()==replay.Save(),"Queue reload diverged.");
        n.Ministry.Approval=65;
        Need(g.AdoptCharter(0,Government.Meritocracy)==null && orders.Queue.Count==0,"New charter inherited an incompatible queue.");
        orders.Queue.Add(original);orders.Queue.Add(original);
        try{orders.Validate(g.Day);throw new InvalidOperationException("Corrupt queue accepted.");}
        catch(InvalidDataException){}
        Console.WriteLine("Task queue passed manual review, delegation, thresholds, term and price changes, war, hardship, charter and deterministic reload.");
    }
}
