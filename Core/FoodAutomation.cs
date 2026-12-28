namespace Sovereign.Core;

public sealed partial class Simulation
{
    // A temporary pause keeps the chosen services and each company's own
    // opt-out. Selecting a preset deliberately replaces the selections.
    public void SetFoodAutomation(int nation,bool enabled)
    {
        if(!HasFood)return;
        var p=FoodPlan(nation);
        if(p.Automation==enabled)return;
        p.Automation=enabled;
        p.PausedByPlayer=!enabled;
        foreach(var company in State.Companies.Values)
        {
            if(company.Nation!=nation || company.Archived)continue;
            if(!enabled && company.AutoResupply)
            {
                SetAutomaticSupply(company,false);
                company.ResumeFoodSupply=true;
            }
            else if(enabled && company.ResumeFoodSupply)
                SetAutomaticSupply(company,HasLocalInventories && p.Military);
        }
        ReconcileWorkforce(nation);
    }
}