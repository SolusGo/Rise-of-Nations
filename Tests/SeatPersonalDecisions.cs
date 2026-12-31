namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void CheckPersonalDecisions(Balance rules)
    {
        var g=new RuralTrial(RuralStart(rules,122));
        g.Output(1);g.Act("house0");g.Next(2);
        g.S.Set("strain",5);g.S.Set("stores",0);
        var sim=g.Sim;
        sim.SetDecisionControl(0,DecisionControl.Delegated);
        g.Need(sim.QueueDecision(0,"granary")==null&&sim.ConfirmDecision(0,"granary",true,true)==null,"Batch approval.");
        g.Need(sim.ReserveChoice(0,"granary",true)==null&&g.S.Orders!.Queue.Count==0,"Pending task survived manual control.");
        sim.SetDecisionControl(0,DecisionControl.Automatic);
        g.Need(sim.QueueDecision(0,"granary")!=null&&g.S.Orders!.Reserved("granary"),"Preset bypassed a personal choice.");
        var copy=new RuralTrial(Load(rules,sim.Save()));
        foreach(var t in new[]{g,copy})
        {
            var game=t.Sim;var orders=t.S.Orders!;
            game.RunDelegation(t.N,game.SeatOptions(0));
            t.Need(t.R("stores")==0&&t.S.Acted<game.Day,"Automatic spending on a reserved decision.");
            t.Need(game.ReserveChoice(0,"granary",false)==null&&orders.ManualOnly==null&&orders.Queue.Count==0,
                "Release recreated an old approval.");
            t.Need(game.QueueDecision(0,"granary")==null&&game.ConfirmDecision(0,"granary",true,true)==null,"Batch grant failed.");
            var order=orders.Queue.Single();
            t.Need(order.BatchLeft==3,"Wrong execution limit.");
            string? Problem(SeatTask task)=>game.TaskProblem(0,task,game.SeatOptions(0));
            t.Need(Problem(order with{Day=game.Day-30})?.Contains("expired")==true&&
                Problem(order with{Price=order.Price+1})?.Contains("terms")==true,"Expired or altered terms remained valid.");
            t.S.Reserve=500;
            game.RunDelegation(t.N,game.SeatOptions(0));
            t.Need(orders.Queue.Single()==order&&t.R("stores")==0,"Blocked review consumed an approval.");
            t.S.Reserve=0;
            double gold=t.N.Treasury;
            for(int i=0;i<3;i++)
            {
                // Restore the identical need and capacity at each review.
                t.S.Set("strain",5);t.S.Set("stores",0);
                game.RunDelegation(t.N,game.SeatOptions(0));
                t.Need(t.R("stores")==6&&t.N.Treasury==gold-(i+1)*order.Price,"Batch debit or reserve wrong.");
                var remaining=orders.Queue.FirstOrDefault();
                t.Need(i==2?remaining==null:remaining?.BatchLeft==2-i,"Batch count wrong.");
                var save=game.Save();var resumed=Load(rules,save);
                t.Need(resumed.State.Nations[0].Seat.Orders!.Queue.SequenceEqual(orders.Queue),"Batch reload.");
                if(i==2)break;
                t.Next();t.S.Set("strain",5);
                t.Need(Problem(remaining!)?.Contains("terms")==true,"Changed granary capacity ignored.");
            }
            t.Next();t.S.Set("strain",5);t.S.Set("stores",0);
            game.QueueDecision(0,"granary");game.ConfirmDecision(0,"granary",true,true);
            game.SetDecisionControl(0,DecisionControl.Assisted);
            t.Need(orders.Queue.Single() is {Approved:false,BatchLeft:0},"Assisted retained authority.");
            game.ReserveChoice(0,"granary",true);t.Act("granary");
            t.Need(t.R("stores")==6&&orders.Reserved("granary"),"Manual control prevented a direct order.");
            t.N.Ministry.Approval=80;
            t.Need(game.AdoptCharter(0,Government.Parliamentary)==null&&orders.ManualOnly==null,"New constitution inherited veto.");
        }
        g.Need(g.Sim.Save()==copy.Sim.Save(),"Personal approval replay diverged.");
        var bad=new DecisionOrders {ManualOnly=[new("granary","Hold"),new("granary","Hold")]};
        bool rejected=false;
        try{bad.Validate(3);}catch(InvalidDataException){rejected=true;}
        g.Need(rejected,"Duplicate restrictions accepted.");
        bad.ManualOnly=null;
        bad.Queue.Add(new("fund","Fund","Now",2,1,3,true){BatchLeft=4});
        rejected=false;
        try{bad.Validate(3);}catch(InvalidDataException){rejected=true;}
        g.Need(rejected,"Unbounded delegation.");
        Console.WriteLine("Personal controls · manual overrides, reservations, price and expiry, three uses, reapproval, transfer and save replay passed.");
    }
}
