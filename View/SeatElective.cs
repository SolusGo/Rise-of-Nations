using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void ElectiveDesk(VBoxContainer panel,Nation n)
    {
        var roll=Sim.ElectiveRoll(n.Id);
        var box=Ui.Column(panel,4);
        box.Name="ElectiveRoll";
        box.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        SeatLine(box,roll.Law,Ui.Gold,17);
        SeatLine(box,roll.Timing+"   ·   "+roll.Standing,Ui.Paper,14);
        if(roll.LastReturn!=null)SeatLine(box,roll.LastReturn,Ui.Muted,14);
        var details=Ui.Column(box,4);
        details.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        details.Visible=n.Seat.Read("collegeTerm")>0;
        foreach(var house in roll.Houses)
        {
            string seats=house.Seats>0?$"   ·   {house.Seats} diet seat(s)":"";
            string pledge=house.Nominee!=null?$"   →   {house.Nominee}":"";
            SeatLine(details,$"{house.Name}   ·   {house.Interest}   ·   {house.Status}{seats}{pledge}",
                house.Nominee!=null?Ui.Green:Ui.Paper,14);
        }
        if(roll.Houses.Length==0)SeatLine(details,"No eligible adult petitioner is present.",Ui.Muted,14);
        SeatLine(details,"Ratification uses the oldest settled seats first. Each settled seat grants 2% influence until spent. The houses supplying those seats can nominate under a parliamentary succession law.",Ui.Muted,14);
        SeatLine(details,"An endorsement reserves a place on the slate and influences one household’s choice. Voters still weigh age, wealth, happiness, family and policy. A sponsor and nominee must remain available in separate households.",Ui.Muted,14);
        SeatLine(details,"New rulers inherit deadlines. They must win fresh support. Default withdraws the whole college and costs 4 trust and 6 personal happiness.",Ui.Muted,14);
        string Label()=>details.Visible?"Hide the electoral roll":"Show the electoral roll";
        var toggle=MenuButton(box,Label(),()=>{});
        toggle.Name="ElectiveRollToggle";
        toggle.TooltipText="Inspect actual speakers and rival nominations. A household has only one succession vote.";
        toggle.Pressed+=()=>{details.Visible=!details.Visible;toggle.Text=Label();};
        box.MoveChild(toggle,details.GetIndex());
    }
}
