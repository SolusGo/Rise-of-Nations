using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void ShowSeatProjects() => ProjectRegister(null);

    private void ProjectRegister(string? status)
    {
        if (!_playing || Spectating) return;
        var n=Sim.State.Nations[0];
        var state=n.Seat;
        var project=state.Project;
        var body=CampaignPanel("National institutions",469,285);
        var title=Ui.Row(body,8);
        NationFlags.Add(title,new Vector2(49,32),_view.Nations.Flag(0));
        SeatEmblems.Add(title,state.Number);
        NationText.Paragraph(title,Sim.Policy(0).Government.Name,18,Ui.Gold).SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        Ui.Text(title,$"Treasury   {n.Treasury:0} gold",16);
        if(status!=null)SeatLine(body,status,Ui.Gold);
        var scroll=new ScrollContainer {SizeFlagsVertical=Control.SizeFlags.ExpandFill,
            HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled};
        body.AddChild(scroll);
        var page=Ui.Column(scroll,8);
        page.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        var footer=Ui.Row(body,8);
        MenuButton(footer,"Government",()=>ShowGovernment());
        MenuButton(footer,"Continue campaign",CloseOverlay);
        void Line(string text,Color? colour=null,int size=15)=>SeatLine(page,text,colour,size);
        if(!SeatFacilities.All.TryGetValue(project?.Number??state.Number,out var plan))
        {
            Line("This charter has no dedicated construction project.");
            return;
        }
        Line(plan.Name,Ui.Gold,23);
        InstitutionPreviewButton(page,plan,project);
        Line($"{plan.Activity} for two extra points of {FoodCatalog.Label(plan.Effect)} and an extra point of work each day.");
        Line("The project shares its host’s workforce and storage. A paved entrance adds one point. Renovation adds another at design levels 5 and 10. Major damage or occupation suspends service.");
        void SiteActions(Building site)
        {
            var row=Ui.Row(page,6);
            MenuButton(row,"Locate",()=>{CloseOverlay();FocusSite(site.Id);});
            MenuButton(row,"Staffing",()=>ShowStaffing(site,ShowSeatProjects));
            if(Simulation.NeedsConstruction(site))
                MenuButton(row,"Assign idle builders",()=>ProjectRegister($"Assigned {Sim.AssignIdleCrew(site)} builders."));
            else
                foreach(var k in new[]{ImprovementKind.Repair,ImprovementKind.Renovate})
                    if(Sim.ImprovementProblem(0,site,k)==null)
                    {
                        var cost=string.Join(", ",Sim.ProjectCost(site,k).Select(x=>$"{x.Value:0} {x.Key}"));
                        MenuButton(row,$"{k} · {cost}",()=>ProjectRegister(Sim.StartImprovement(0,site.Id,k)));
                    }
        }
        if(project is {} p)
        {
            bool historic=state.Number!=p.Number;
            Line(historic?"Historic rooms · suspended under the present government":p.Status,Ui.Gold,17);
            if(Sim.State.Buildings.TryGetValue(p.Host,out var host) && host.Nation==0)
            {
                Line($"{Sim.Rules.Buildings[host.Kind].Name} #{p.Host}   ·   Health {host.Health:0}/{Sim.MaxStructureHealth(host):0}   ·   Workers {Sim.Workers(host.Id)}   ·   Builders {Sim.Builders(host)}");
                if(host.Improvement is {} work) Line($"{work.Kind}   ·   {work.Progress:P0}");
                SiteActions(host);
            }
            if(p.Ready && !historic)
            {
                Line($"Operating days {p.OpenDays}   ·   Public reports {p.Output}   ·   Next report {p.Work}/12   ·   Upkeep {(p.Dedicated?2:1)} gold per four days");
                if(p.Active) Line(p.PublicAccess?$"Happiness +{p.Strength*.5f:0.#}":$"{FoodCatalog.Label(plan.Effect)} +{p.Strength}%",Ui.Green);
                Line("At 12 work, specialist reports add 2 legitimacy. Public open days add 2 trust and replace the specialist bonus with happiness. A change suspends benefits until dawn.");
                if(p.Publication is {} used)Line($"Report {used.Report}   ·   {new CampaignDate(used.Day)}   ·   {used.Outcome}",Ui.Green);
                Line("Put the latest report into practice once. A new issue replaces an unused report. Your treasury reserve is protected.",Ui.Muted,14);
                if(p.Active && p.Output>0 && p.Publication?.Report!=p.Output)
                {
                    int edition=p.Output;
                    foreach(var offer in Sim.ReportUses(0))
                    {
                        var action=MenuButton(page,offer.Name+"   ·   "+offer.Gold+" gold",()=>
                            ProjectRegister(Sim.PublishReport(0,p.Host,edition,offer)??offer.Detail));
                        action.Disabled=offer.Issue!=null;
                        action.TooltipText=offer.Detail;
                        Line(offer.Issue??offer.Detail,offer.Issue==null?Ui.Paper:Ui.Muted,14);
                    }
                }
                MenuButton(page,p.PublicAccess?"Return to specialist work":"Open as a public gallery",()=>{Sim.SetPublicProject(0,!p.PublicAccess);ShowSeatProjects();});
            }
            Line(p.Ready?"Returning the rooms to civilian use preserves the workplace, inventory and building. The conversion cost is lost.":
                "Cancelling releases the crew and returns only unspent construction materials.",Ui.Muted);
            MenuButton(page,p.Ready?"Return rooms to civilian use":"Cancel conversion",()=>
            {
                var card=CampaignPanel("Release the institution",317,134);
                SeatLine(card,$"Release {plan.Name}? The host building remains. Work already completed is not refunded.");
                var row=Ui.Row(card,7);
                MenuButton(row,"Keep institution",ShowSeatProjects);
                MenuButton(row,"Release rooms",()=>ProjectRegister(Sim.CloseSeatProject(0)),true);
            });
            return;
        }
        var kind=plan.Host;
        string hostName=Sim.Rules.Buildings[kind].Name;
        Line($"Shared chamber   ·   A Town Hall hosts the leader. Upkeep 1 gold per four days, base bonus 1%.");
        Line($"Dedicated rooms   ·   A staffed {hostName} produces twice the base daily work and a 3% bonus. Upkeep 2 gold per four days.");
        var locked=Sim.BuildLock(0,kind);
        if (Sim.Rules.Buildings[kind].Technology is {} tech && !n.Research.Completed.Contains(tech))
            locked??="Requires "+Sim.Rules.Technologies[tech].Name;
        if(locked!=null)Line(locked,Ui.Muted);
        else MenuButton(page,"Place "+hostName,()=>{CloseOverlay();ChooseBuild(kind);});
        if(state.WorksOrder is {} job)
        {
            var card=Ui.Column(Ui.PanelCard(page),6);
            card.Name="ConversionOrder";
            SeatLine(card,$"{Sim.Rules.Buildings[job.Kind].Name} #{job.Host}   ·   {job.Wood} wood, {job.Stone} stone, {job.Gold} gold   ·   Last day {new CampaignDate(job.Expiry-1)}",Ui.Gold);
            SeatLine(card,Sim.RoomHold(0)??"Approved. Work can begin at the next dawn.",Ui.Paper);
            var controls=Ui.Row(card,7);
            MenuButton(controls,job.Approved?"Withdraw approval":"Approve conversion",()=>ProjectRegister(Sim.ApproveRooms(0,!job.Approved)));
            MenuButton(controls,"Cancel schedule",()=>{Sim.CancelRooms(0);ShowSeatProjects();});
            Line("Commissioning a site directly replaces this schedule.",Ui.Muted);
        }
        else Line("Schedule one conversion for up to 14 days. Approve it to pay at a later dawn when supplies and reserves allow. Assign builders separately.",Ui.Muted);
        foreach(var site in Sim.State.Buildings.Values.Where(s=>s.Nation==0 && s.Health>0 && (s.Kind==kind || s.Kind==BuildingKind.TownHall)))
        {
            var row=Ui.Row(page,7);
            Ui.Text(row,$"{Sim.Rules.Buildings[site.Kind].Name} #{site.Id}",16,Ui.Paper);
            Ui.Text(row,string.Join("  ·  ",plan.Materials(site.Kind==kind).Select(k=>$"{k.Value:0} {k.Key}")),15);
            row=Ui.Row(page,7);
            if(state.WorksOrder==null)MenuButton(row,"Schedule",()=>ProjectRegister(Sim.ScheduleRooms(0,site.Id)));
            var problem=Sim.SeatProjectProblem(0,site.Id);
            MenuButton(row,"Locate",()=>{CloseOverlay();FocusSite(site.Id);});
            MenuButton(row,"Commission",()=>ProjectRegister(Sim.CommissionSeatProject(0,site.Id)),true).Disabled=problem!=null;
            if(problem!=null)Line(problem,Ui.Muted,14);
        }
    }
}
