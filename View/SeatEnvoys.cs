using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void VisitEmbassy(int host,string? status=null)
    {
        if(!Sim.HasDiplomacy || host<=0 || host>=Sim.State.Nations.Count || !Sim.KnowsNation(0,host))return;
        var home=Sim.State.Nations[0];var partner=Sim.State.Nations[host];
        var body=CampaignPanel("State visits",460,285);
        var title=Ui.Row(body,9);
        NationFlags.Add(title,new(42,28),_view.Nations.Flag(host));
        SeatEmblems.Add(title,partner.Seat.Number);
        NationText.Paragraph(title,partner.Name+"   ·   "+Sim.Policy(host).Government.Name,18,Ui.Gold).SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        MenuButton(title,"Embassy",()=>ShowEmbassy(host));
        MenuButton(title,"Close",CloseOverlay);
        var scroll=new ScrollContainer{HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled,
            SizeFlagsVertical=Control.SizeFlags.ExpandFill,FollowFocus=true};
        body.AddChild(scroll);
        var page=Ui.Column(scroll,8);
        page.Name="ForeignOffice";
        page.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        if(status!=null)SeatLine(page,status,Ui.Gold);
        var (score,reasons)=Sim.VisitReception(0,host);
        SeatLine(page,$"Reception   {score}/100   ·   {partner.Leader?.Name??"Vacancy"}   ·   Treasury {home.Treasury:0.#}   ·   Reserve {home.Seat.Reserve}",Ui.Paper,16);
        SeatLine(page,reasons,Ui.Muted,14);
        SeatLine(page,"Computer hosts normally accept at 45. Each visit needs two serving leaders and peace. AI hosts also protect wages and meals when funding asylum. On completion, each side gains four trust. A cancelled signed visit costs two trust and one grievance. Paid fees are final.",Ui.Muted,14);
        foreach(string tie in Sim.ForeignHouseholds(0,host))SeatLine(page,tie,Ui.Gold,15);
        void Current(StateVisit v,bool inbound)
        {
            var card=Ui.Column(Ui.PanelCard(page),5);
            SeatLine(card,(inbound?"Incoming   ·   ":"Outgoing   ·   ")+StateVisitRules.Name(v.Kind),Ui.Gold,17);
            SeatLine(card,StateVisitRules.Terms(v.Kind));
            if(v.Kind==VisitKind.CharterExchange)ExchangeTerms(card);
            SeatLine(card,v.Accepted==0?$"Respond before {new CampaignDate(v.Deadline)}. {(v.Kind==VisitKind.RequestAsylum?"The recipient":"The sender")} pays {StateVisitRules.Fee(v.Kind)} gold on acceptance.":
                $"Signed   ·   Due {new CampaignDate(v.Deadline)}",Ui.Muted,14);
            if(Spectating)return;
            var row=Ui.Row(card,8);
            if(inbound && v.Accepted==0)
            {
                MenuButton(row,"Welcome delegation",()=>VisitEmbassy(host,Sim.RespondVisit(0,host,v.Sent,true)??"Visit approved."),true);
                MenuButton(row,"Decline invitation",()=>VisitEmbassy(host,Sim.RespondVisit(0,host,v.Sent,false)??"Invitation declined."));
            }
            if(!inbound)MenuButton(row,"Recall delegation",()=>VisitEmbassy(host,Sim.RecallVisit(0,host,v.Sent)?"Delegation recalled.":"No matching mission."));
        }
        void ExchangeTerms(Node card)
        {
            SeatLine(card,home.Name+" · "+CharterAccord.Offer(home.Seat.Number),Ui.Paper,14);
            SeatLine(card,partner.Name+" · "+CharterAccord.Offer(partner.Seat.Number),Ui.Paper,14);
        }
        if(home.Seat.Office?.Accord is {} accord && accord.Partner==host)
        {
            var box=Ui.Column(Ui.PanelCard(page),4);
            SeatLine(box,$"Charter exchange · {accord.Reviews}/8 reviews",Ui.Gold,16);
            ExchangeTerms(box);
            SeatLine(box,$"Days supplied {accord.Supplied} · received {accord.Received} · "+
                (accord.Getting?CharterAccord.Benefit(accord.PartnerCharter):"No benefit today"),Ui.Paper,14);
            if(!Spectating)MenuButton(box,"Withdraw   ·   −4 relations",()=>VisitEmbassy(host,Sim.WithdrawExchange(0,host,accord.Signed)));
        }
        if(partner.Seat.Office?.Outgoing is {Host:0} incoming)Current(incoming,true);
        if(home.Seat.Office?.Outgoing is {} outgoing)
        {
            if(outgoing.Host==host)Current(outgoing,false);
            else MenuButton(page,"Review the active mission",()=>VisitEmbassy(outgoing.Host));
        }
        if(home.Seat.Office is {} office)
        {
            foreach(var item in office.Record.AsEnumerable().Reverse().Where(x=>x.Partner==host).Take(6))
                SeatLine(page,$"{new CampaignDate(item.Day)}   ·   {item.Detail}",item.Success?Ui.Green:Ui.Muted,14);
        }
        if(Spectating || home.Seat.Office?.Outgoing!=null || partner.Seat.Office?.Outgoing?.Host==0)return;
        if(home.Seat.Office?.Next>Sim.Day)
        {
            SeatLine(page,$"Next departure from {new CampaignDate(home.Seat.Office.Next)}.",Ui.Gold);return;
        }
        foreach(var kind in Enum.GetValues<VisitKind>())
        {
            var (plan,problem)=Sim.PlanVisit(0,host,kind);
            var card=Ui.Column(Ui.PanelCard(page),4);
            var row=Ui.Row(card,8);
            var button=MenuButton(row,StateVisitRules.Name(kind),()=>VisitEmbassy(host,Sim.SendVisit(0,host,kind)??"Invitation sent."));
            button.Disabled=problem!=null;
            button.TooltipText=problem??StateVisitRules.Terms(kind);
            Ui.Text(row,$"{StateVisitRules.Fee(kind)} gold   ·   {StateVisitRules.Duration(kind)} d",15,Ui.Gold);
            SeatLine(card,StateVisitRules.Terms(kind));
            if(kind==VisitKind.CharterExchange)ExchangeTerms(card);
            if(problem!=null)SeatLine(card,problem,Ui.Muted,14);
            else if(plan!=null)
            {
                SeatLine(card,"Representative   ·   "+Sim.State.Citizens[plan.Envoy].PersonalName+
                    (plan.Third<0?"":"   ·   Recipient   "+Sim.State.Nations[plan.Third].Name),Ui.Green,14);
            }
        }
    }
}
