namespace Sovereign.Core;

public sealed class FieldOrders
{
    public bool Forage { get; set; }
    public bool Hunt { get; set; }
    public bool ReturnHungry { get; set; }
    public bool Conserve { get; set; }
    public bool SoonestExpiry { get; set; }
    public int LastDay { get; set; }
    public string? Status { get; set; }
}

public sealed partial class Simulation
{
    private bool Conserving(Citizen c) => HasFood && c.Company>0 &&
        State.Companies.TryGetValue(c.Company,out var unit) && unit.FieldFood?.Conserve==true;

    // At roll call an idle section can gather a single patch or field-dress
    // one small animal within camp. No movement, appropriation or stock credit.
    private void ReviewFieldFood()
    {
        if (!HasFood || !HasLocalInventories) return;
        foreach (var company in State.Companies.Values)
        {
            int n=company.Nation;
            if (company.Archived || company.FieldFood is not {} order || order.LastDay==Day ||
                State.Nations[n].Administration.Paused || !order.Forage && !order.Hunt) continue;
            order.LastDay=Day;
            order.Status=null;
            var idle=FieldMembers(company).Where(c=>c.Company==company.Id && c.Nation==n && !c.ManualMilitaryOrder &&
                !c.Moving && !c.Reserved && !c.ReturningToSafety && c.Orders.Count==0 && c.Objective==null &&
                c.Order==Order.Hold && c.Activity!=Activity.Fighting && c.GuardDestination==0 &&
                c.DeploymentRally==null && c.Rations<PackTarget(c)-.001f).OrderBy(FieldDays).ThenBy(c=>c.Id).ToArray();
            if (idle.Length==0) continue;
            var barrier=TravelBarrier(n);
            foreach(var scout in idle)
            {
                if (FindEnemy(n,scout.Position,16,true)!=null) continue;
                bool need=FieldDays(scout)<1;
                if (!need && !order.Hunt) break;
                var nearby=NearbyWild(scout.Position,5).Where(g=>
                        ((order.Forage && need && g.Plant is {} crop && FoodCatalog.Get(crop).Edible) ||
                         (order.Hunt && g.Role==WildRole.Hunt && !g.Traits.Dangerous && !g.Traits.Predator &&
                          g.Traits.Crew==1 && g.Traits.Meat>0)) &&
                        g.Position.DistanceTo(scout.Position)<=5 && g.Crew is not {Count:>0} &&
                        (Borders.OwnerAt(g.Position)<0 || Borders.OwnerAt(g.Position)==n) &&
                        Navigation.Clear(scout.Position,g.Position,barrier) &&
                        OpenSeason(n,g,DesignatedGround(n,g),true))
                    .OrderByDescending(g=>g.Plant.HasValue).ThenBy(g=>g.Position.DistanceTo(scout.Position)).ThenBy(g=>g.Id);
                foreach (var source in nearby)
                {
                    if (FindEnemy(n,source.Position,16,true)!=null) continue;
                    var section=idle.Where(p=>p.Position.DistanceTo(source.Position)<=5 &&
                        Navigation.Clear(p.Position,source.Position,barrier)).ToArray();
                    var zone=DesignatedGround(n,source);
                    var plan=FoodPlan(n);
                    float missing=section.Sum(p=>PackTarget(p)-p.Rations);
                    float received;
                    if (source.Plant.HasValue)
                    {
                        int amount=Math.Min((int)MathF.Ceiling(missing),Math.Min(2*section.Length,source.Count-SafeCount(n,source,zone)));
                        if (zone is {Quota:>0}) amount=Math.Min(amount,zone.Quota-zone.Today);
                        if (amount<=0) continue;
                        Lose(source,amount);
                        if (zone!=null) zone.Today+=amount;
                        plan.Foraged+=amount;
                        received=amount;
                    }
                    else
                    {
                        // Field dressing yields less than a staffed hearth. The
                        // uncarried carcass remains available to local hunters.
                        float meat=Math.Min(source.Traits.Meat,Math.Min(missing/.65f,section.Length*3));
                        received=meat*.65f;
                        Lose(source,1);
                        source.Claim=n;
                        source.KillDay=Day;
                        source.KillSite=source.Position;
                        source.Carrion=source.Traits.Meat-meat;
                        source.Action=WildAction.Fleeing;
                        if (zone!=null) zone.Today++;
                        plan.Hunts++;
                        Sound?.Invoke(GameCue.WildBow,source.Position,n);
                    }
                    float left=received;
                    for (int pass=0;pass<2 && left>.0001f;pass++)
                    foreach(var member in section)
                    {
                        float target=PackTarget(member);
                        if (pass==0) target=Math.Min(target,FieldMeal(member));
                        float issue=Math.Min(left,Math.Max(0,target-member.Rations));
                        member.Rations+=issue;
                        BattleDelivery(member,Resource.Food,issue);
                        left-=issue;
                    }
                    float served=received-left;
                    State.Nations[n].ProducedToday[(int)Resource.Food]+=served;
                    plan.Waste+=left;
                    order.Status=$"Day {Day} · {served:0.##} portions from {source.Name} #{source.Id}";
                    break;
                }
                if (order.Status!=null) break;
            }
            if (order.Status==null && FieldDays(idle[0])<1)
                order.Status="No safe permitted food within 5 m of an idle soldier";
        }
    }
}
