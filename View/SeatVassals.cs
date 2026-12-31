using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void VassalPanel(Node panel,Nation n)
    {
        var roll=Ui.Column(panel,5);
        roll.Name="ImperialService";
        SeatLine(roll,"Vassals and military service",Ui.Gold,17);
        var grants=Sim.VassalRoll(n.Id).OrderBy(x=>x.Muster).ToArray();
        if(grants.Length==0)
            SeatLine(roll,"Grant a district to an eligible subject. The first muster follows three days later.",Ui.Muted);
        foreach(var fief in grants)
        {
            var entry=Ui.Column(Ui.PanelCard(roll),3);
            SeatLine(entry,$"{fief.Name}   ·   {fief.Lord}   ·   {fief.Loyalty:0}% loyalty",Ui.Paper,16);
            SeatLine(entry,$"{fief.Status}   ·   Muster on {new CampaignDate(fief.Muster)}   ·   {fief.Retainer}",
                fief.Arrears>0 || fief.OathDeadline>0?Ui.Red:Ui.Gold);
            SeatLine(entry,$"Levies met {fief.Fulfilled}   ·   Missed service outstanding {fief.Arrears}",Ui.Muted);
            if(fief.OathDeadline>0)
                SeatLine(entry,$"Receive homage by {new CampaignDate(fief.OathDeadline-1)} or lose the grant.",Ui.Red);
        }
        SeatLine(roll,"The eldest eligible adult child inherits the original duties. Confirm renewed oaths after succession. A different soldier must attend each simultaneous muster.",Ui.Muted,13);
    }
}
