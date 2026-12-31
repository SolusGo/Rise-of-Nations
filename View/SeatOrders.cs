using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void StandingOffice(string? note=null)
    {
        if(!_playing||Spectating)return;
        var n=Sim.State.Nations[0];
        var seat=n.Seat;
        var jobs=seat.Orders?.Standing??[];
        var body=CampaignPanel("Research and supply",498,293);
        var links=Flow(body);
        Chip(links,"Automation",()=>GovernmentPage(15));
        Chip(links,"Research",()=>ShowResearch());
        Chip(links,"Administration",ShowAutomation);
        Chip(links,"Workplaces",()=>DispatchPage(3));
        if(Sim.HasLocalInventories)Chip(links,"Companies",ShowCompanies);
        var scroll=new ScrollContainer{FollowFocus=true,SizeFlagsVertical=Control.SizeFlags.ExpandFill,HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled};
        body.AddChild(scroll);
        var panel=Ui.Column(scroll,7);
        panel.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        if(note!=null)SeatLine(panel,note,Ui.Gold);
        SeatLine(panel,"Each proposal needs approval. The cabinet checks it independently at dawn for up to fourteen days. A new term requires approval again.",Ui.Paper,14);
        SeatLine(panel,$"Treasury {n.Treasury:0.##} gold   ·   Reserve {seat.Reserve}   ·   Fee limit {seat.Orders?.Ceiling??10000}   ·   "+
            (seat.Orders?.SuspendInWar==true?"Hold during war":"Wartime orders permitted"),Ui.Gold,14);
        int floor=seat.Orders?.MaterialReserve??0;
        var limits=Flow(panel);
        Chip(limits,$"Material reserve · {floor}",()=>{
            (seat.Orders??=new()).MaterialReserve=floor switch{0=>5,5=>10,10=>20,20=>50,50=>100,_=>0};
            StandingOffice();
        },"Each paid study or research grant must leave this national amount of every material it uses. Food safeguards still apply.");
        Chip(limits,"Review budget",()=>GovernmentPage(15),"Change the treasury reserve, fee limit or wartime hold.");
        foreach(var job in jobs)
        {
            var report=Sim.ReviewStanding(0,job);
            var card=Ui.Column(Ui.PanelCard(panel),5);
            SeatLine(card,report.Title,Ui.Gold,17);
            SeatLine(card,report.Detail,Ui.Paper,14);
            SeatLine(card,$"{(job.Approved?"Approved":"Review required")} · final dawn {new CampaignDate(job.Expiry)}",Ui.Muted,14);
            SeatLine(card,report.Hold??"Ready for the next dawn.",report.Hold==null?Ui.Green:Ui.Gold,14);
            var actions=Flow(card);
            Chip(actions,job.Approved?"Withdraw approval":"Approve proposal",()=>StandingOffice(Sim.ConfirmStanding(0,job,!job.Approved)),
                "Authorise the quoted terms until execution or expiry. Research freight may need several trips.");
            Chip(actions,"Remove",()=>{Sim.RemoveStanding(0,job);StandingOffice();},"Stop future dispatches. Work already started continues.");
            if(report.Site>0&&Sim.State.Buildings.TryGetValue(report.Site,out var site))
                Chip(actions,"Locate #"+site.Id,()=>Locate(site));
            if(report.Destination>0&&Sim.State.Buildings.TryGetValue(report.Destination,out var receiving))
                Chip(actions,"Destination #"+receiving.Id,()=>Locate(receiving));
            if(report.Worker>0&&Sim.State.Citizens.TryGetValue(report.Worker,out var carrier))
                Chip(actions,"Locate "+carrier.PersonalName,()=>{CloseOverlay();Camera.Focus(carrier.Position);},"Likely carrier. Availability is checked again at dawn.");
        }

        bool Open(StandingKind kind)=>!jobs.Any(j=>j.Kind==kind);
        void Offer<T>(string heading,T[] rows,Func<T,string> name,Func<T,string> terms,Func<T,string?> select)
        {
            var card=Ui.Column(Ui.PanelCard(panel),4);
            SeatLine(card,heading,Ui.Gold);
            var list=new OptionButton{SizeFlagsHorizontal=Control.SizeFlags.ExpandFill,FitToLongestItem=false};
            foreach(var row in rows)list.AddItem(name(row));
            card.AddChild(list);list.Select(0);
            var quote=Ui.Text(card,terms(rows[0]),14,Ui.Paper);
            quote.AutowrapMode=TextServer.AutowrapMode.WordSmart;
            list.ItemSelected+=i=>quote.Text=terms(rows[(int)i]);
            Chip(Flow(card),"Schedule for review",()=>StandingOffice(select(rows[list.Selected])),"Create an unsigned proposal. No payment or assignment yet.");
        }
        if(Open(StandingKind.Grant))
        {
            var studies=Sim.Rules.Technologies.Where(t=>!n.Research.Completed.Contains(t.Key)&&!n.Research.Funded.Contains(t.Key)&&
                !n.Research.Queue.Contains(t.Key)&&(!Sim.HasAges||Sim.Availability(0,t.Key).Blocks.All(b=>b.Code=="discovery")))
                .OrderBy(t=>t.Value.Requires.Count(p=>!n.Research.Completed.Contains(p)))
                .ThenBy(t=>t.Value.Field).ThenBy(t=>t.Value.Name,StringComparer.Ordinal).ToArray();
            if(studies.Length==0)SeatLine(panel,"No further unfunded studies available in this era.",Ui.Muted,14);
            else Offer("Study funding",studies,t=>t.Value.Field+" · "+t.Value.Name,t=>{
                string cost=Simulation.GrantBill(Sim.StudyCost(0,t.Key).Select(x=>new GrantItem(x.Key,x.Value)));
                string problem=Sim.ResearchStatus(0,t.Key);
                return "Queue and pay once after existing studies finish. "+cost+(problem.Length==0?"":"\n"+problem);
            },t=>Sim.ScheduleStanding(0,StandingKind.Grant,t.Key));
        }
        if(Sim.HasAges&&Open(StandingKind.Fellowship))
        {
            var grants=Sim.FellowshipSites(0).ToArray();
            if(grants.Length==0)SeatLine(panel,"Research grants require a matching discovery and site, such as Academies and a University.",Ui.Muted,14);
            else Offer("Research grant",grants,g=>Sim.Rules.Technologies[g.Work.Study].Name+" · #"+g.Site.Id,g=>
                $"{g.Work.Label} · {g.Work.Days} staffed shifts · "+Simulation.GrantBill(g.Work.Price.Select(x=>new GrantItem(x.Key,x.Value)))+
                "\n"+(Sim.WorksProblem(0,g.Site,g.Work)??"A completed grant increases research in its field by 18%."),
                g=>Sim.ScheduleStanding(0,StandingKind.Fellowship,g.Work.Study,campus:g.Site.Id));
        }
        if(!Sim.HasLocalInventories)SeatLine(panel,"Research freight and company deliveries require local stores.",Ui.Muted,14);
        else
        {
            if(Open(StandingKind.StudyDelivery))
            {
                if(n.Research.Queue.FirstOrDefault() is {} head&&!n.Research.Funded.Contains(head))
                {
                    SeatLine(panel,"Research freight · "+Sim.Rules.Technologies[head].Name,Ui.Gold);
                    SeatLine(panel,"Supply the first queued study using idle automatic workers. Changing the first study ends the proposal. The normal study budget still applies.",Ui.Paper,14);
                    Chip(Flow(panel),"Schedule freight",()=>StandingOffice(Sim.ScheduleStanding(0,StandingKind.StudyDelivery,head)));
                }
                else SeatLine(panel,"Queue an unfunded study to authorise deliveries of remote supplies.",Ui.Muted,14);
            }
            if(Open(StandingKind.FieldSupply))
            {
                var forces=Sim.State.Companies.Values.Where(c=>c.Nation==0&&!c.Archived&&!c.AutoResupply).ToArray();
                if(forces.Length==0)SeatLine(panel,"Only active companies with automatic supply off can request conditional relief.",Ui.Muted,14);
                else Offer("Company supply",forces,c=>c.Name+" · #"+c.Id,c=>
                    $"Start automatic supply below two days of rations. Preserve {c.CivilianFoodReserve:0.#} food at the depot. "+
                    "After activation, manage continuing deliveries and costs in Companies.",
                    c=>Sim.ScheduleStanding(0,StandingKind.FieldSupply,company:c.Id));
            }
        }
        MenuButton(body,"Return to campaign",CloseOverlay,true);
        foreach(var b in body.FindChildren("*","Button",true,false).OfType<Button>())b.FocusMode=Control.FocusModeEnum.All;
    }
}
