using Godot;
using Sovereign.Core;
namespace Sovereign.View;

public sealed partial class Game
{
    private static string ActValue(NationEffect effect,float change) =>
        effect==NationEffect.Happiness ? change.ToString("+0.##;-0.##;0") : change.ToString("+0.#%;-0.#%;0%");

    private static void Constituencies(Node box,IEnumerable<InterestPosition> positions)
    {
        SeatLine(box,"Group backing before national priorities, sponsor and coalition adjustments",Ui.Muted,13);
        foreach(var p in positions)
        {
            string priority=p.Priority>0?"   ·   seeks "+SeatLaw.Book[p.Priority].Name:"";
            string heading=p.Organisation??p.Group.ToString();
            SeatLine(box,$"{heading}   ·   {p.Support}% in favour   ·   {p.Adults} represented   ·   weight {p.Weight}"+priority,
                p.Support>=50?Ui.Paper:Ui.Muted,14);
        }
    }

    private void DivisionPreview(VBoxContainer panel,Nation n,SeatLaw bill)
    {
        var area=Ui.Column(panel,3);
        var toggle=new CheckButton {Text="Review vote and effects",Name="ReviewAct"+bill.Id};
        area.AddChild(toggle);
        var rows=Ui.Column(area,3);
        rows.Name="ActDetail"+bill.Id;
        rows.Visible=false;
        toggle.Toggled+=show=>
        {
            rows.Visible=show;
            if(!show)return;
            foreach(Node child in rows.GetChildren()){rows.RemoveChild(child);child.QueueFree();}
            var review=Sim.ReviewAct(n.Id,bill.Id);
            var vote=review.Division;
            SeatLine(rows,vote.Forecast,Ui.Gold);
            if(vote.Replaces>0 && vote.Replaces!=bill.Id)
                SeatLine(rows,"Withdraws "+SeatLaw.Book[vote.Replaces].Name,Ui.Red);
            if(vote.Replaces>0 && n.Seat.Programme?.Order.Bill==vote.Replaces)
                SeatLine(rows,"Withdrawal also closes the linked public programme.",Ui.Red);
            SeatLine(rows,"Current → proposed national modifiers, including existing traits and statutory limits",Ui.Muted,13);
            if(review.Changes.Length==0)SeatLine(rows,"No immediate modifier change. Voting rules and commitments can still change.",Ui.Muted,14);
            foreach(var change in review.Changes)
            {
                var e=change.Effect;
                string pair=change.FromSynergy==0?"":"   ·   includes "+ActValue(e,change.FromSynergy)+" from paired traditions";
                SeatLine(rows,$"{NationText.EffectName(e)}   {ActValue(e,change.Before)} → {ActValue(e,change.After)}"+pair);
            }
            var pay=Simulation.InspectPayday(n);
            double free=n.Treasury-vote.Gold-Math.Max(pay.NetCost,pay.Protected);
            SeatLine(rows,$"After the fee and payroll reserve   ·   {free:N2} gold",free<0?Ui.Red:Ui.Paper,14);
            Constituencies(rows,review.Positions);
        };
    }

    private static void ShowDivisions(VBoxContainer panel,Nation nation)
    {
        if(nation.Seat.Divisions is not {Count:>0} entries)return;
        var toggle=new CheckButton {Text=$"Recorded votes ({entries.Count})",Name="DivisionHistory"};
        panel.AddChild(toggle);
        var area=Ui.Column(panel,4);
        area.Visible=false;
        toggle.Toggled+=on=>
        {
            area.Visible=on;
            if(!on || area.GetChildCount()!=0)return;
            SeatLine(area,"Most recent successful votes. Support reflects the rules and organised interests on that day.",Ui.Muted,13);
            foreach(var entry in entries.AsEnumerable().Reverse())
            {
                var law=SeatLaw.Book[entry.Bill];
                var box=Ui.Column(Ui.PanelCard(area),3);
                SeatLine(box,$"Day {entry.Day}   ·   {law.Name}   ·   {entry.Outcome}",Ui.Gold);
                string sponsor=entry.SponsorBonus==0?"":"   ·   sponsor +"+entry.SponsorBonus;
                string partner=entry.Coalition<0?"":"   ·   coalition with "+(PoliticalInterest)entry.Coalition;
                SeatLine(box,$"#{entry.Charter:D3}   ·   term {entry.Term}   ·   leader #{entry.Citizen}   ·   {entry.Support}% / {entry.Threshold}% needed   ·   {entry.Gold} gold"+sponsor+partner,Ui.Paper,14);
                Constituencies(box,entry.Positions);
            }
        };
    }
}
