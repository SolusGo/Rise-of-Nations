using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void ShowSeatEvents() => ShowDocket(null);

    private void ShowDocket(string? message)
    {
        if (!_playing || Spectating) return;
        var n=Sim.State.Nations[0];
        var a=n.Agenda;
        var body=CampaignPanel("Petitions and political events",467,286);
        var top=Ui.Row(body,9);
        NationFlags.Add(top,new Vector2(46,30),_view.Nations.Flag(0));
        Ui.Text(top,$"{n.Name}   ·   {n.Treasury:0} gold",17,Ui.Gold);
        Ui.Space(top);
        MenuButton(top,a.DelegateMinor?"Minor matters delegated":"Delegate minor matters",()=>{a.DelegateMinor=!a.DelegateMinor;ShowSeatEvents();});
        if(message!=null)SeatLine(body,message,Ui.Gold);
        var scroll=new ScrollContainer { SizeFlagsVertical=Control.SizeFlags.ExpandFill, HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled };
        body.AddChild(scroll);
        var page=Ui.Column(scroll,8);
        page.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        if(a.Pending is {} open)
        {
            var item=SeatDebates.Book[open.Id];
            SeatLine(page,item.Title,Ui.Gold,21);
            SeatLine(page,open.Reason);
            SeatLine(page,item.Question);
            if(item.Law>0)
            {
                var vote=Sim.PredictAct(0,item.Law);
                SeatLine(page,vote.Forecast+" "+vote.Block,Ui.Gold);
            }
            SeatLine(page,$"Decide by {new CampaignDate(open.Deadline)}. The council takes over at the deadline.",Ui.Muted);
            void Choice(SeatReply r,bool second)
            {
                var panel=Ui.Column(Ui.PanelCard(page),5);
                SeatLine(panel,r.Forecast(item.Side,item.Other),Ui.Paper);
                MenuButton(panel,r.Name,()=>ShowDocket(Sim.ResolveDocket(0,item.Id,second))).Disabled=
                    n.Treasury<r.Cost || r.Repeal && Sim.PredictAct(0,item.Law).Block!=null;
            }
            Choice(item.First,false);
            Choice(item.Second,true);
        }
        else SeatLine(page,"There are no outstanding petitions.",Ui.Muted);
        if(a.FollowUp is {} due)SeatLine(page,$"{SeatDebates.Book[due.Id].Title}   ·   Review on {new CampaignDate(due.Due)}",Ui.Green);
        SeatLine(page,"RECENT RESOLUTIONS",Ui.Gold);
        foreach(var decision in a.Closed.AsEnumerable().Reverse())
            SeatLine(page,$"{new CampaignDate(decision.Day)}   ·   {SeatDebates.Book[decision.Id].Title}   ·   {decision.Resolution}");
        var buttons=Ui.Row(body,7);
        MenuButton(buttons,"Government",()=>ShowGovernment());
        MenuButton(buttons,"Cabinet",ShowMinistry);
        MenuButton(buttons,"Continue campaign",CloseOverlay);
    }
}
