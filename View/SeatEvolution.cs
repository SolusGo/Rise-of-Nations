using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private bool HistoricalSeat(Nation n)=>_options.OverrideFounderPresentation?_options.HistoricInstitutions:n.Profile?.Anachronistic!=true;

    private void SeatEraTag(VBoxContainer panel,Nation n)
    {
        var rule=Sim.Policy(n.Id).Government;
        int age=Sim.CurrentAge(n.Id);
        string period=age==0?"Classic":AgeBook.Name(age);
        SeatLine(panel,$"{period}   ·   {InstitutionalHistory.Form(rule,age,HistoricalSeat(n))}",Ui.Gold);
    }

    private void SeatEvolution(VBoxContainer panel,Nation n)
    {
        var rule=Sim.Policy(n.Id).Government;
        var display=Ui.Column(panel,4);
        var follow=new OptionButton {Name="HistoricInstitutions",TooltipText="Set the presentation across campaigns. The founder’s preference is stored in the nation profile."};
        follow.AddItem("Follow founder   ·   "+(n.Profile?.Anachronistic==true?"Anachronistic":"Historical"));
        follow.AddItem("Always historical");
        follow.AddItem("Always anachronistic");
        follow.Select(!_options.OverrideFounderPresentation?0:_options.HistoricInstitutions?1:2);
        display.AddChild(follow);
        var content=Ui.Column(display,4);
        follow.ItemSelected+=choice=>
        {
            _options.OverrideFounderPresentation=choice!=0;
            _options.HistoricInstitutions=choice!=2;
            SaveCommandOptions();
            Refresh();
        };
        void Refresh()
        {
            Ui.Clear(content);
            InstitutionDisplay.Preview(content,n.Profile!.Government,rule,Sim.State.World.Ages,Sim.CurrentAge(n.Id),HistoricalSeat(n),Sim,n.Id);
        }
        Refresh();
    }
}

// Created only when a player opens the current government or inspects a
// browser result. Evaluating all sixteen periods is deferred until expanded.
internal static class InstitutionDisplay
{
    public static void Preview(Node parent,Government id,GovernmentRule rule,AgesSettings? bounds,int age,
        bool historic,Simulation? sim=null,int nation=0)
    {
        void Line(Node root,string text,Color color)=>NationText.Paragraph(root,text,14,color);
        string Period(int i)=>i==0?"Classic":AgeBook.Name(i);
        string Form(int i)=>InstitutionalHistory.Form(rule,i,true);
        string mode=historic?"Historical":"Anachronistic";
        string name=InstitutionalHistory.Form(rule,age,historic);
        Line(parent,$"{mode}   ·   {Period(age)}   ·   {name}",Ui.Gold);
        if(historic)
            Line(parent,InstitutionalHistory.Interpretation(rule,age,true),Ui.Paper);
        else
            Line(parent,"The government keeps its chosen identity in every Age. Research and construction still follow campaign rules.",Ui.Muted);

        if(bounds==null)
            Line(parent,"Ages are disabled. The timeline shows how a new campaign could develop.",Ui.Muted);
        else if(age==bounds.Ceiling)
            Line(parent,"This campaign has reached its Age ceiling.",Ui.Muted);
        else
        {
            int next=age+1;
            if(rule.CatalogueNumber!=381)
                while(next<bounds.Ceiling && Form(next)==Form(age))next++;
            string variation=Form(next)==Form(age)?InstitutionalHistory.Interpretation(rule,next,true):Form(next);
            Line(parent,$"Historical preview   ·   {Period(next)}   ·   {variation}",Ui.Green);
        }
        var toggle=new Button{Name="ReviewAges",Text="Age timeline",ToggleMode=true,TooltipText="Inspect all sixteen historical interpretations and actual requirements."};
        parent.AddChild(toggle);
        var body=Ui.Column(parent,5);
        body.Visible=false;
        toggle.Toggled+=shown=>
        {
            body.Visible=shown;
            toggle.Text=shown?"Hide timeline":"Age timeline";
            if(!shown || body.GetChildCount()>0)return;
            Line(body,"Historical interpretations describe the institution. They grant no technology, equipment, travel or production.",Ui.Gold);
            if(SeatFacilities.All.TryGetValue(rule.CatalogueNumber,out var site))
            {
                Line(body,$"{site.Name}   ·   {site.Activity}",Ui.Paper);
                var building=sim?.Rules.Buildings.GetValueOrDefault(site.Host);
                string host=building?.Name ?? System.Text.RegularExpressions.Regex.Replace(site.Host.ToString(),"([a-z])([A-Z])","$1 $2");
                string shared="Start in your national hall with a serving leader. A dedicated workplace needs staff.";
                if(sim is {} world && world.State.Nations[nation].Seat.Project is {} p && p.Number==site.Number)
                    shared=p.Status+$"   ·   Strength {p.Strength}/8";
                Line(body,shared,Ui.Muted);
                if(sim!=null && building==null)
                    Line(body,$"{host} is unavailable under these rules. Use the national hall.",Ui.Muted);
                else if(bounds!=null && InstitutionalHistory.ResearchFor(site) is {} study)
                {
                    string gate=study.Age>bounds.Ceiling?"Beyond this campaign’s ceiling":
                        sim!=null?sim.Availability(nation,"",site.Host).Problem??"Research requirement met":
                        study.Common && study.Age<bounds.Start?"Included in the starting discoveries":"Research required";
                    Line(body,$"{host}   ·   {study.Name} ({Period(study.Age)})   ·   {gate}",Ui.Paper);
                }
                else Line(body,$"Dedicated workplace   ·   {host}",Ui.Paper);
            }

            var studies=InstitutionalHistory.StudiesFor(id,rule).ToArray();
            for(int i=1;i<=16;i++)
            {
                string status=i==age?"Current":InstitutionalHistory.Range(i,bounds);
                if(status.Length>0)status="   ·   "+status;
                Line(body,$"{i:00}   {Period(i)}   ·   {Form(i)}{status}",i==age?Ui.Green:Ui.Gold);
                Line(body,InstitutionalHistory.Interpretation(rule,i,true),Ui.Paper);
                if(bounds==null || i>bounds.Ceiling)continue;
                string publication=ReportReceipt.Preview(i);
                if(publication.Length>0)Line(body,publication,Ui.Green);
                string design=InstitutionalHistory.DesignPreview(i);
                if(design.Length>0)Line(body,design,Ui.Green);
                foreach(var study in studies.Where(d=>d.Age==i))
                {
                    string state="Optional study";
                    if(sim!=null)
                    {
                        var decision=sim.Availability(nation,study.Id);
                        state=decision.Problem??(decision.State==AccessState.Known?"Researched":"Research route open");
                    }
                    Line(body,$"{study.Name}   ·   {state}\n{study.Outcome}",Ui.Muted);
                }
            }
        };
    }
}
