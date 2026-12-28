using Godot;
using Sovereign.Core;
namespace Sovereign.View;
public sealed partial class Game
{
    private void ShowRefits(Company force,string? report=null)
    {
        var root=CampaignPanel(force.Name+"   /   Equipment",435,305);
        NationText.Paragraph(root,report??"Halt within 12 m of a barracks. Retraining pauses in transit. The previous kit stays in service until completion. A standing template funds one replacement per day.");
        var view=new ScrollContainer{SizeFlagsVertical=Control.SizeFlags.ExpandFill,HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled};
        root.AddChild(view);
        var body=Ui.Column(view,7);body.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        var soldiers=force.Members.Select(id=>Sim.State.Citizens.GetValueOrDefault(id)).OfType<Citizen>()
            .Where(c=>c.Nation==0&&c.Unit!=null&&c.Health>0).ToArray();
        if(Sim.State.Nations[0].Research.Completed.Contains("armoured-warfare"))
        {
            Ui.Text(body,"Armoured support",17,Ui.Gold);
            if(force.Armour is {} v)
            {
                NationText.Paragraph(body,$"{v.Shells}/12 shells    ·    {v.Fuel:0} m fuel    ·    {v.Integrity:0}% hull");
                string crew=Sim.Crewed(force)?Sim.State.Citizens[v.Driver].PersonalName+" and "+Sim.State.Citizens[v.Gunner].PersonalName:"Parked. Return two soldiers to the vehicle.";
                NationText.Paragraph(body,crew);
                MenuButton(body,"Locate vehicle",()=>{CloseOverlay();Camera.Focus(v.At,true);});
                MenuButton(body,"Field refuel   ·   2 fuel",()=>ShowRefits(force,Sim.FieldFuel(0,force.Id)??"Fuel delivered."));
            }
            var problem=Sim.MusterArmour(0,force.Id,true);
            bool vacant=force.Armour!=null&&!Sim.Crewed(force);
            if(!vacant)NationText.Paragraph(body,force.Armour==null?
                "Two soldiers near a Vehicle Plant. One chassis, 4 steel, 4 fuel and 1 tool. A parked vehicle from an archived company can instead be recovered on site.":
                "Return to a Vehicle Plant for a full service. 1 steel, 4 fuel and 1 tool.");
            if(problem!=null)NationText.Paragraph(body,problem);
            MenuButton(body,vacant?"Assign crew":force.Armour==null?"Commission or recover":"Service vehicle",
                ()=>ShowRefits(force,Sim.MusterArmour(0,force.Id)??"Crew assigned.")).Disabled=problem!=null;
        }
        foreach(var c in soldiers)
        {
            var label=Simulation.Arm(c)?.Name??Simulation.UnitName(c.Unit!.Value);
            if(c.Kit is { Seconds:>0 } kit)label+=$"   ·   training {kit.Seconds}s";
            if(c.Unit==UnitKind.Archer)label+=$"   ·   {Simulation.Arrows(c)} shots   ·   {Simulation.Ammunition(c)} supply";
            if(Sim.DeploymentProblem(c) is {} deployment)label+="   ·   "+deployment;
            NationText.Paragraph(body,$"{c.PersonalName}   ·   {label}",15,Ui.Paper);
        }
        if(soldiers.Any(c=>Simulation.IsLevy(c.Unit!.Value)))
            NationText.Paragraph(body,"Levies need food only. They carry their own weapons and do not use equipment templates or repair supplies.",14,Ui.Gold);
        if(force.Templates!=null||soldiers.Any(c=>!Simulation.IsLevy(c.Unit!.Value)))
            MenuButton(body,"Preserve all current equipment",()=>{force.Templates=null;ShowRefits(force);});
        foreach(var a in AgeBook.Current.Armaments.Where(a=>soldiers.Any(c=>c.Unit==a.Role)))
        {
            var group=soldiers.Where(c=>c.Unit==a.Role).ToArray();
            bool standing=force.Templates?.GetValueOrDefault(a.Role)==a.Id;
            Ui.Text(body,a.Name+"   ·   "+a.Role+(standing?"   ·   Standing template":""),17,Ui.Gold);
            NationText.Paragraph(body,$"{Ui.Cost(a.Cost)} per person   ·   {a.Days} days   ·   March {a.March:P0}   ·   Armour {a.Armour:P0}   ·   Reach +{a.Reach}");
            if(a.Id is "counterweights" or "industrial-artillery" or "field-cannons")
            {
                string instructions=a.Id switch
                {
                    "counterweights"=>"Halt for 4 seconds. Resupply wooden bolts.",
                    "industrial-artillery"=>"Halt for 3 seconds within 6 m of a friendly road or working rail station. Resupply steel shells.",
                    _=>"Halt for 2 seconds. Resupply steel shells."
                };
                NationText.Paragraph(body,instructions+$"  ·  {group.Count(c=>c.Kit?.Equipped==a.Id&&Sim.ArtilleryReady(c)&&Simulation.Arrows(c)>0)} ready to fire");
            }
            foreach(var blocked in group.GroupBy(c=>Sim.RefitProblem(0,c,a)))
                NationText.Paragraph(body,$"{blocked.Count()}   ·   {blocked.Key??"Ready"}");
            var row=Ui.Row(body);
            foreach(bool all in new[]{false,true})
                MenuButton(row,all?"All eligible":"Refit one",()=>
                {
                    int count=0;
                    foreach(var c in group)
                        if(Sim.BeginRefit(0,c,a)){count++;if(!all)break;}
                    ShowRefits(force,$"{count} soldiers began retraining.");
                });
            if(Sim.State.Nations[0].Research.Completed.Contains(a.Id))
                MenuButton(row,"Use as template",()=>{(force.Templates??=[])[a.Role]=a.Id;ShowRefits(force);});
            else MenuButton(row,"Research",()=>ShowAges(a.Id));
        }
        MenuButton(root,"Return to company",()=>ManageCompany(force),true);
    }
}
