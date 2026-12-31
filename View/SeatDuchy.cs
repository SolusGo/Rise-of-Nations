using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void DuchyDesk(VBoxContainer panel,Nation n)
    {
        var roll=Sim.DuchyRoll(n.Id);
        var box=Ui.Column(panel,4);
        box.Name="DuchyRoll";
        box.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        SeatLine(box,roll.Law,Ui.Gold,17);
        SeatLine(box,roll.Filing,Ui.Paper,14);
        if(roll.Dispute!=null)SeatLine(box,roll.Dispute,Ui.Red,14);
        var details=Ui.Column(box,4);
        details.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        details.Visible=roll.Titles.Length>0;
        foreach(var t in roll.Titles)
        {
            string status=t.Chartered?"Chartered · tax discontent +4%":"Unified";
            string duty=t.Custom!=""?" · "+t.Custom:"";
            SeatLine(details,$"{t.Number}   {t.District}   ·   {t.Steward}   ·   {status}{duty}"+
                (t.Vacant?" · Suspended":""),t.Vacant?Ui.Red:Ui.Paper,14);
        }
        SeatLine(details,"Each active estate contributes 2.5% hauling. Titles govern local rights within a district. The borders stay fixed.",Ui.Muted,14);
        SeatLine(details,"A second household can witness a probate through succession. When a steward leaves, look for a direct heir or a caretaker. If local control is lost, restore the district or relinquish the title.",Ui.Muted,14);
        string Label()=>details.Visible?"Hide the ducal patents":"Show the ducal patents";
        var toggle=MenuButton(box,Label(),()=>{});
        toggle.Name="DuchyRollToggle";
        toggle.TooltipText="Inspect stewards, tax privileges, works deadlines and customs exemptions.";
        toggle.Pressed+=()=>{details.Visible=!details.Visible;toggle.Text=Label();};
        box.MoveChild(toggle,details.GetIndex());
    }
}
