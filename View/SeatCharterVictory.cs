using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void CharterPanel(Control panel,Nation n)
    {
        var record=n.Seat.Distinctions;
        string? title=CharterRecord.Title(n.Seat.Number);
        if(title==null && record?.Awards.Count is not >0)return;
        var box=Ui.Column(Ui.PanelCard(panel),4);
        box.Name="CharterProgress";
        if(record!=null)
            foreach(var award in record.Awards)
            {
                var honour=Ui.Row(box,9);
                SeatEmblems.Add(honour,award.Number,true);
                NationText.Paragraph(honour,$"Charter victory   ·   {CharterRecord.Title(award.Number)}   ·   {award.Name}   ·   {new CampaignDate(award.Day)}",15,Ui.Green)
                    .SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
            }
        if(title==null || record?.Awards.Any(x=>x.Number==n.Seat.Number)==true)return;
        SeatLine(box,title,Ui.Gold,17);
        int standing=record?.Standing??0,streak=record?.Streak??0;
        SeatLine(box,$"Good standing   {standing} / {CharterRecord.RequiredDays} days     ·     Final run   {streak} / {CharterRecord.FinalDays}",Ui.Paper,14);
        foreach(var target in Sim.CharterTargets(n.Id))
        {
            string result=target.Needed==1?(target.Met?"Met":"Pending"):$"{target.Current} / {target.Needed}";
            SeatLine(box,$"{result}   ·   {target.Label}",target.Met?Ui.Green:Ui.Paper,14);
        }
        if(Sim.CharterObstacle(n.Id) is {} obstacle)SeatLine(box,obstacle,Ui.Red,14);
        SeatLine(box,"After 28 qualifying days, hold all objectives for eight consecutive days. Maintain control of the capital, a serving leader, 45 trust, 50 authority, 40% approval, 95% meals and a paid workforce. A change of charter ends unfinished progress. The campaign continues after victory.",Ui.Muted,13);
    }
}
