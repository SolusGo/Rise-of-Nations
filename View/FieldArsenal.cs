using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private FieldWeapon _fieldWeapon=FieldWeapon.ShortSpear;
    private int _openArsenal;

    private void FieldArsenal(Node section,Wing wing)
    {
        var people=Sim.Ranks(wing).ToArray();
        if(people.Length==0)return;
        var line=Flow(section);
        Chip(line,"Weapons & supply",()=>{_openArsenal=_openArsenal==wing.Id?0:wing.Id;ArmyDesk();},
            "Inspect equipment, issue specialist weapons at barracks and manage supply routes",_openArsenal==wing.Id);
        Pick(line,"Pace",wing.PaceOrder,pace=>
        {
            if(pace==FieldPaceOrder.Rest)
            {
                var orders=Sim.Deploy(wing,new(wing.Plan,wing.Centre,Manoeuvre.Stop));
                if(!orders.Any(r=>r.Accepted)){ArmyDesk("Unable to halt this formation");return;}
                wing.Exercising=false;
                wing.Brace=false;
            }
            wing.PaceOrder=pace;
        });
        Ui.Text(line,$"{100-people.Average(c=>c.Fatigue):0}% stamina   ·   {people.Average(Simulation.EquipmentCondition):P0} kit",14,Ui.Muted);
        if(wing.Plan.Shape is Formation.ShieldWall or Formation.Testudo or Formation.Square or Formation.PikeSquare)
        {
            var front=people.Where(c=>c.Field!.Slot>=0 && c.Field.Slot<wing.Front.Count).ToArray();
            int shields=people.Count(Simulation.Shield);
            var coverage=front.Length>0?$"   ·   Front {front.Count(Simulation.Shield)}/{wing.Front.Count}":"";
            Ui.Text(section,$"{(shields<people.Length?"Partial shield coverage":"Shield coverage")}   ·   {shields}/{people.Length}{coverage}   ·   {people.Count(c=>c.Field!.ShieldUp)} raised",13,Ui.Gold);
        }
        if(_openArsenal!=wing.Id)return;
        NationText.Paragraph(section,Sim.FieldSummary(wing),14,Ui.Muted);
        if(people.Any(person=>Simulation.ArmGroup(person)==7))
        {
            Pick(Flow(section),"Battery drill",wing.DrillMode,v=>{wing.DrillMode=v;ArmyDesk();});
            NationText.Paragraph(section,"Add foot soldiers to this group and halt them within 3.25 m of the gun. Each available loader cuts reload time by 16% and cannot fight while assisting. Full crew requires two loaders per gun. Gunner only leaves the escort free.",13,Ui.Muted);
        }
        var choices=Flow(section);
        Pick(choices,"Weapon",_fieldWeapon,v=>{_fieldWeapon=v;ArmyDesk();});
        Chip(choices,"Issue to eligible ranks",()=>
        {
            var changes=people.Select(c=>Sim.IssueWeapon(c,_fieldWeapon)).GroupBy(r=>r??"training");
            ArmyDesk(string.Join("   ·   ",changes.Select(group=>$"{group.Count()} {group.Key}")));
        },"Each soldier pays the listed cost separately. Halt within 12 m of friendly barracks for half a day.");
        NationText.Paragraph(section,Sim.WeaponDescription(_fieldWeapon),14,Ui.Gold);
        NationText.Paragraph(section,"Equipped   ·   "+string.Join("   /   ",people.GroupBy(c=>Simulation.Weapon(c) is FieldWeapon.Standard?
            Simulation.Arm(c)?.Name??Words(c.Unit!.Value):Words(Simulation.Weapon(c))).Select(g=>$"{g.Key} × {g.Count()}")),13,Ui.Muted);
        foreach(var company in people.Select(c=>c.Company).Where(id=>id>0).Distinct().Select(id=>Sim.State.Companies.GetValueOrDefault(id)).OfType<Company>())
        {
            if(company.Nation!=0 || company.Archived)continue;
            var supply=Flow(section);
            Ui.Text(supply,company.Name,14,Ui.Gold);
            if(Sim.HasLocalInventories)
            {
                Check(supply,"Automatic carriers",company.AutoResupply,on=>Sim.SetAutomaticSupply(company,on));
                Chip(supply,"Depot & reserves",()=>ShowCompanySupply(company));
                if(company.SupplyDepot>0)
                    Chip(supply,$"Route #{company.SupplyDepot}  ·  {(company.LastRouteExposed?"Exposed":"Review")}",()=>ShowCompanyRoute(company,company.SupplyDepot));
            }
            Chip(supply,"Replacements",()=>ShowReplacements(company));
            if(company.SupplyBlocker is {} issue)NationText.Paragraph(section,issue,13,Ui.Gold);
        }
    }
}
