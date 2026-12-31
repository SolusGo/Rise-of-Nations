namespace Sovereign.Core;

public sealed partial class Simulation
{
    public readonly record struct MarketPlan(int Nation, Point Capital, Point Plot, int Minimum, int Jobs);

    // Search only on explicit request. Recheck the same plot and the current
    // budget on confirmation. A second click cannot place another market.
    private string? MarketOpeningBlock(Nation n)
    {
        if (n.Computer || n.AbsorbedBy!=null || n.Exile!=null || n.SeatLostDay!=0)
            return "The capital must be under your control.";
        if (n.Administration.Paused) return "Resume administration to request builders.";
        if (State.Buildings.Values.Any(b=>b.Nation==n.Id && b.Kind==BuildingKind.Marketplace && b.Health>0))
            return "A market already exists. Review that site and its crew.";
        const BuildingKind kind=BuildingKind.Marketplace;
        if (BuildLock(n.Id,kind) is {} reason) return reason;
        var rule=Rules.Buildings[kind];
        if (rule.Technology is string tech && !n.Research.Completed.Contains(tech))
            return $"Research {Rules.Technologies[tech].Name} first.";
        if (rule.Jobs<1 || !n.CanAfford(rule.Cost))
            return "Check construction materials and treasury funds.";
        return null;
    }

    public string? ProposeFirstMarket(int nation,out MarketPlan plan)
    {
        plan=default;
        var n=State.Nations[nation];
        if (MarketOpeningBlock(n) is {} problem) return problem;
        const BuildingKind kind=BuildingKind.Marketplace;
        int jobs=Rules.Buildings[kind].Jobs;
        for (int i=0;i<120;i++)
        {
            var plot=n.Capital+Point.Polar(i*2.399963f,6+2*MathF.Sqrt(i));
            if (PlacementProblem(nation,kind,plot)!=null || !CanReachConstruction(nation,kind,plot)) continue;
            plan=new(nation,n.Capital,plot,Math.Min(2,jobs),jobs);
            return null;
        }
        return "No reachable site near the capital. Use the construction menu to choose a site.";
    }

    public string? ConfirmFirstMarket(MarketPlan plan,out int siteId)
    {
        siteId=0;
        if ((uint)plan.Nation>=State.Nations.Count) return "Unknown nation.";
        var n=State.Nations[plan.Nation];
        if (MarketOpeningBlock(n) is {} problem) return problem;
        const BuildingKind kind=BuildingKind.Marketplace;
        int jobs=Rules.Buildings[kind].Jobs;
        if (plan.Capital!=n.Capital || !float.IsFinite(plan.Plot.DistanceTo(n.Capital)) ||
            plan.Plot.DistanceTo(n.Capital)>28 || plan.Jobs!=jobs || plan.Minimum!=Math.Min(2,jobs))
            return "The market plan has changed. Request a new site.";
        int next=State.NextId;
        if (!Place(n.Id,kind,plan.Plot,out string reason)) return reason;
        var site=State.Buildings[next];
        site.OnCompletion=new OpeningCrew(plan.Minimum,jobs) { StaffSite=true };
        siteId=site.Id;
        DispatchIdleBuilders(n,site.Id);
        return null;
    }

    public int TradersAtWork(int nation) => State.Citizens.Values.Count(c=>c.Nation==nation && c.Health>0 &&
        c.Activity==Activity.Working && State.Buildings.TryGetValue(c.Workplace,out var b) &&
        b.Nation==nation && b.Kind==BuildingKind.Marketplace && SiteOpen(b));

    // After sales and resident loans are settled, only withhold the part
    // needed to close an immediate funding gap. Never charge a higher rate
    // if even the maximum would still leave the account unpaid.
    private void ClosePayrollGap(Nation n,Citizen[] people,ref WageEstimate? estimate)
    {
        if(!n.Computer || !HasLocalInventories || n.Knowledge is not {Age:>6} || n.Money.TradeTaxBase!=null ||
            n.Money.LastMarketIncome<=0 ||
            n.Treasury>=Math.Max(20,2*(n.Money.LastPayroll+n.Money.LastUpkeep)) ||
            n.Administration.Paused || n.Exile!=null || n.AbsorbedBy!=null || n.SeatLostDay!=0 ||
            n.MealCoverage<.99f || PolicyActive(n.Id,CivicPolicy.WageRelief))return;
        var charter=Policy(n.Id).Government;
        if(charter.Group!=GovernmentGroup.Business || n.Tax!=Math.Min(charter.StartingTax??Rules.BaseTax,charter.MaxTax))return;
        var bill=estimate??=EstimateWages(n,people);
        if(bill.Gross<=0 || n.Treasury>=bill.Net)return;
        double required=bill.Net+bill.Margin-n.Treasury;
        float rate=n.Tax+(float)(required/bill.Gross);
        if(rate>Math.Min(.30f,charter.MaxTax) || rate<=n.Tax)return;
        n.Money.TradeTaxBase=n.Tax;
        n.Tax=rate;
    }
}
