using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void TaskSummary(VBoxContainer panel,Nation n,SeatBoard board)
    {
        var s=n.Seat;
        var links=Ui.Row(panel,6);
        int count=s.Orders?.Queue.Count??0;
        MenuButton(links,$"Task queue · {count}",()=>GovernmentPage(15));
        Ui.Text(links,s.DelegateActions?"Routine authority delegated":"Manual control",14,Ui.Muted);
        if(count==0 && s.Orders?.Advice!=true)return;
        var advice=Sim.DecisionAdvice(0,board);
        SeatLine(panel,(count>0?"Next task":"Advice")+(advice.Action==null?"":$"   ·   {advice.Action}   ·   {advice.Gold} gold")+
            "\n"+advice.Reason,Ui.Gold,14);
    }

    private void DecisionQueue(VBoxContainer panel,Nation n)
    {
        var s=n.Seat;
        void Refresh(string? text=null)=>GovernmentPage(15,0,text);
        var levels=Flow(panel);
        foreach(var preset in Enum.GetValues<DecisionControl>())
            Chip(levels,preset.ToString(),()=>{Sim.SetDecisionControl(0,preset);Refresh();},preset switch
            {
                DecisionControl.Manual=>"Withdraw all task approvals and disable the four routine switches.",
                DecisionControl.Assisted=>"Give advice only. Remove approvals and keep all routine decisions manual.",
                DecisionControl.Delegated=>"Automate institutional choices only, retaining explicit approvals.",
                _=>"Enable all four routine switches. Major petitions, constitutions and charters remain yours."
            });
        SeatLine(panel,"Manual and Assisted withdraw task approvals. Delegated covers institutional decisions. Automatic also covers ordinary laws, minor petitions and cabinet appointments.",Ui.Muted,14);
        var options=s.Orders;
        DecisionOrders Settings()=>s.Orders??=new();
        var controls=Flow(panel);
        bool wartime=options?.SuspendInWar==true;
        bool advice=options?.Advice==true;
        Chip(controls,"Advice",()=>{Settings().Advice=!advice;Refresh();},"Show a recommendation on the Decisions page.",advice);
        Chip(controls,"Hold during war",()=>{Settings().SuspendInWar=!wartime;Refresh();},"Pause new automatic institutional choices, conversions, study funding and carrier assignments during a declared war.",wartime);
        int limit=options?.Ceiling??10000,delay=options?.Interval??1;
        Chip(controls,limit==10000?"Fee limit · 10,000":$"Fee limit · {limit}",()=>
        {
            Settings().Ceiling=limit switch{10000=>0,0=>5,5=>10,10=>25,25=>50,50=>100,_=>10000};Refresh();
        },"Maximum fee for each automatic decision, conversion or research payment. Material costs and recurring commitments are separate.");
        Chip(controls,$"Interval · {delay}d",()=>{Settings().Interval=delay switch{1=>3,3=>7,7=>14,_=>1};Refresh();},
            "Minimum days between delegated actions, counting the most recent manual choice too.");
        var standing=options?.Standing?.Count??0;
        Chip(controls,$"Research and supply · {standing}",()=>StandingOffice(),"Schedule study funding, research freight or automatic company supply. Each proposal needs separate approval.");
        if(standing>0)SeatLine(panel,$"{standing} research and supply proposals · open for approvals and current holds.",Ui.Gold,14);
        var board=Sim.SeatOptions(0);
        var tasks=options?.Queue??[];
        SeatLine(panel,$"Government task queue   ·   {tasks.Count}/{DecisionOrders.Limit}",Ui.Gold,18);
        SeatLine(panel,"A queued decision waits for your approval. Only the first task can run. It blocks other automatic institutional choices until you decide, approve or remove it. Changes of leader, target, terms or a higher fee require review.",Ui.Paper,14);
        for(int i=0;i<tasks.Count;i++)
        {
            var task=tasks[i];
            int index=i;
            var card=Ui.Column(Ui.PanelCard(panel),4);
            SeatLine(card,$"{i+1}.  {task.Name}   ·   {task.Price} gold   ·   {task.ApprovalLabel}",Ui.Gold);
            SeatLine(card,task.Detail,Ui.Muted,14);
            var live=board.Choices.FirstOrDefault(o=>o.Id==task.Id);
            string? problem=Sim.TaskProblem(0,task,board);
            SeatLine(card,problem??"Ready for the next daily review.",problem==null?Ui.Green:Ui.Paper,14);
            if(live!=null && (live.Gold!=task.Price || live.Name!=task.Name || live.Detail!=task.Detail))
                SeatLine(card,$"Current offer   ·   {live.Name}   ·   {live.Gold} gold\n{live.Detail}",Ui.Gold,14);
            var buttons=Flow(card);
            Chip(buttons,task.Approved?"Withdraw approval":"Approve once",()=>Refresh(Sim.ConfirmDecision(0,task.Id,!task.Approved)),
                "Approve the current terms for one daily review, subject to the reserve, emergencies and eligibility. A stale approval can be withdrawn.").Disabled=!task.Approved && (live==null || n.Leader==null);
            if(!task.Approved&&live!=null&&live.Priority>0)
                Chip(buttons,"Approve up to 3",()=>Refresh(Sim.ConfirmDecision(0,task.Id,true,true)),
                    $"Up to three executions over 30 days at the current price, up to {3L*live.Gold} gold in fees. Each review checks the current term, offer, budget and emergencies. A blocked task holds the queue.").Disabled=n.Leader==null;
            Chip(buttons,"Keep manual",()=>Refresh(Sim.ReserveChoice(0,task.Id,true)),
                "Remove this task and reserve its decision for yourself, including under Automatic. Other choices can proceed.");
            if(i>0)Chip(buttons,"First",()=>{tasks.RemoveAt(index);tasks.Insert(0,task);Refresh();});
            Chip(buttons,"Remove",()=>{tasks.RemoveAt(index);Refresh();});
        }
        if(options?.ManualOnly is {Count:>0} manual)
        {
            SeatLine(panel,"Personal decisions",Ui.Gold,17);
            SeatLine(panel,"These choices remain yours under every preset. A release permits normal advice and delegation without restoring a cancelled task.",Ui.Muted,14);
            foreach(var item in manual)
            {
                var row=Ui.Row(panel,8);
                Chip(row,"Allow delegation",()=>Refresh(Sim.ReserveChoice(0,item.Id,false)),"Lift the manual restriction for "+item.Name+".");
                var offer=board.Choices.Find(a=>a.Id==item.Id);
                SeatLine(row,offer?.Name??item.Name+" · currently unavailable",Ui.Paper,14);
            }
        }
        var links=Flow(panel);
        Chip(links,"Choose decisions",()=>GovernmentPage(1));
        Chip(links,"Cabinet",ShowMinistry);
        Chip(links,"National overview",ShowOverview);
        Chip(links,"Workplaces",()=>DispatchPage(3));
        if(Sim.HasFood)Chip(links,"Food reserves",()=>ShowFood("Overview"));
        SeatLine(panel,"Individual settings",Ui.Gold,18);
    }
}
