using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void StandardDesk(VBoxContainer panel,Nation n)
    {
        var s=n.Seat;
        var roll=Ui.Column(panel,4);
        roll.Name="StandardRegister";
        roll.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        var attendant=Sim.State.Citizens.GetValueOrDefault(s.Read("campSurgeon"));
        var captain=Sim.State.Citizens.GetValueOrDefault(n.Leader?.Citizen??0);
        var defeat=Sim.State.Battles.GetValueOrDefault(s.Read("inquest"));
        string duty=captain?.Unit is {} kind?Simulation.UnitName(kind):"Civilian";
        string kit=s.Read("dressing")>0?"Ready":"Empty";
        SeatLine(roll,"Guard muster   ·   "+duty,Ui.Gold,17);
        SeatLine(roll,$"Attendant   {attendant?.PersonalName??"Vacant"}   ·   Field kit   {kit}   ·   Treated   {s.Read("dressingsUsed")}",Ui.Paper,14);
        if(defeat!=null)
        {
            var side=defeat.First.Nation==n.Id?defeat.First:defeat.Second;
            SeatLine(roll,$"{defeat.Name}   ·   {Simulation.BattleVerdict(defeat,side)}   ·   {side.MilitaryLosses} killed   ·   {side.PrisonersLost} captured",Ui.Red,14);
        }
        var more=Ui.Column(roll,4);
        more.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        more.Visible=s.Read("inquest")>0;
        if(attendant!=null&&captain!=null)
            SeatLine(more,$"{attendant.PersonalName} is {attendant.Position.DistanceTo(captain.Position):0.#} tiles from the ruler. Treatment requires a wounded guard within ten tiles.",Ui.Paper,14);
        SeatLine(more,"Confirm the ruler for service through the barracks. Raising the standard alone gives no command credit.",Ui.Muted,14);
        SeatLine(more,"After raising the standard, serve a fresh day to review the guard. A triumph requires personal combat in a new victory. A personal defeat prompts an inquiry.",Ui.Muted,14);
        SeatLine(more,"On succession the guard returns the standard. The new ruler must answer any unresolved defeat before taking command.",Ui.Muted,14);
        string Label()=>more.Visible?"Hide the service record":"Show the service record";
        var button=MenuButton(roll,Label(),()=>{});
        button.Name="StandardToggle";
        button.TooltipText="See personal command rules, medical range and the duties of a successor.";
        button.Pressed+=()=>{more.Visible=!more.Visible;button.Text=Label();};
        roll.MoveChild(button,more.GetIndex());
    }
}
