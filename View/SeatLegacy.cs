using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void LegacyPanel(Node panel,Nation n)
    {
        if(!Sim.State.World.RoyalLegacy)return;
        var objective=Sim.LegacyProgress(n.Id);
        var ledger=n.Seat.Legacy;
        if(objective==null&&ledger?.Victories.Count is not >0)return;

        var box=Ui.Column(panel,5);
        box.Name="RoyalLegacyProgress";
        box.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        if(ledger!=null)
        foreach(var win in ledger.Victories)
        {
            SeatLine(box,$"Government victory   ·   {SeatLegacy.Title(win.Government)}   ·   day {win.Day}",Ui.Green,17);
            SeatLine(box,string.Join("   →   ",win.Reigns),Ui.Paper,14);
            if(win.Qualified>0)SeatLine(box,$"{win.Qualified} qualifying days   ·   {win.FinalReign} in the final reign   ·   {win.Streak} uninterrupted",Ui.Muted,13);
            SeatLine(box,"The campaign continues with the original victory conditions.",Ui.Muted,13);
        }
        if(objective==null||objective.Complete)return;

        SeatLine(box,"Dynastic victory   ·   "+objective.Title,Ui.Gold,17);
        SeatLine(box,objective.Description,Ui.Paper,14);
        Meter("Rulers recognised",objective.Count,3);
        Meter("Days in good standing",objective.Days,SeatLegacy.MinimumDays);
        Meter("Current reign",objective.ReignDays,SeatLegacy.MinimumReign);
        Meter("Uninterrupted days",objective.Streak,SeatLegacy.FinalStreak);
        SeatLine(box,objective.Milestones,Ui.Paper,14);
        SeatLine(box,$"Trust {n.Seat.Trust}/50   ·   Authority {n.Seat.Legitimacy}/55   ·   Approval {n.Ministry.Approval}%/40%",Ui.Muted,13);
        if(objective.Roll.Length!=0)SeatLine(box,string.Join("   →   ",objective.Roll),Ui.Green,14);
        if(objective.Obstacle!=null)SeatLine(box,objective.Obstacle,Ui.Red,14);
        if(ledger?.LastObstacle!=null)
            SeatLine(box,$"Latest interruption · day {ledger.Interrupted} · {ledger.LastObstacle}",Ui.Muted,13);
        if(ledger!=null)
        foreach(var prior in ledger.Transfers.TakeLast(3).Reverse())
        {
            string name=n.Ministry.History.LastOrDefault(h=>h.Citizen==prior.Citizen&&h.Term==prior.Term)?.Name??"Former sovereign";
            SeatLine(box,$"{name} · term {prior.Term} ended day {prior.Day} · {prior.Qualified} qualifying days, {prior.Missed} missed. {prior.Outcome}",Ui.Muted,13);
        }
        if(!objective.Certified)
            SeatLine(box,n.Seat.Number switch
            {
                1=>"This sovereign needs a working royal estate.",
                2=>"Ratify a diet in this reign.",
                _=>"Complete a building, technology, monument or settlement this reign. Inscribe or annotate the annals after the work."
            },Ui.Gold,14);
        SeatLine(box,"Keep the capital, 50 trust, 55 authority and 40% approval. Each ruler needs eight qualifying days. Finish with ten consecutive days under one ruler. A change of charter resets unfinished progress.",Ui.Muted,13);
        void Meter(string label,int value,int goal)
        {
            var row=Ui.Row(box,8);
            Ui.Text(row,label,13,Ui.Muted).CustomMinimumSize=new Vector2(150,0);
            row.AddChild(new ProgressBar{MaxValue=goal,Value=Math.Min(value,goal),ShowPercentage=false,
                CustomMinimumSize=new Vector2(60,8),SizeFlagsHorizontal=Control.SizeFlags.ExpandFill,
                SizeFlagsVertical=Control.SizeFlags.ShrinkCenter,TooltipText=$"{label}   ·   {value} / {goal}"});
            Ui.Text(row,$"{value} / {goal}",13,value>=goal?Ui.Green:Ui.Paper).CustomMinimumSize=new Vector2(58,0);
        }
    }
}
