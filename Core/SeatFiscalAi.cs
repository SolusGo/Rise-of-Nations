namespace Sovereign.Core;

public sealed partial class Simulation
{
    // Timeless guilds have no early commodity sales. Keep enough market
    // posts to cover the last wage bill while crews compete for contracts.
    // Count existing posts across the whole town before opening another.
    private (int Market,int Hands,int Contract) GuildWork(Nation n,List<Building> sites,bool urgentFood)
    {
        if(n.Seat.Number!=191 || HasAges || !n.Computer || urgentFood || n.MealCoverage<.99f ||
            n.Administration.Paused || !n.ConstructionAutomation || n.SeatLostDay>0)return default;
        double due=PreviousPayday(n);
        int target=due>0 && (n.Treasury<due*5 || n.Money.LastMarketIncome<due)
            ? Math.Clamp((int)Math.Ceiling(due/4),1,5) : 0;
        int plan=n.Seat.Read("plan");
        var district=plan>0 && n.Seat.Read("days")>0 ? MandateTown(n,n.Seat.Read("town")) : null;
        if(target==0 && district==null)return default;
        Building? post=null;
        int staffed=0,contract=0;
        foreach(var site in sites)
        {
            if(district!=null && contract==0 && !site.Complete &&
                site.AutoStaffConstruction && CanAutoStaff(site) && GuildDistrict(site,district,plan) &&
                StaffingLimit(site)>0 && Workers(site.Id)==0)contract=site.Id;
            if(target==0 || site.Kind!=BuildingKind.Marketplace || !SiteOpen(site) ||
                !SameShore(n.Capital,site.Position))continue;
            int count=Workers(site.Id);
            staffed+=count;
            if(post==null && !site.BlockAutomaticCrew && count<StaffingLimit(site))post=site;
        }
        return (post?.Id??0,post==null ? 0 : Workers(post.Id)+Math.Max(0,target-staffed),contract);
    }

    // At the end of emergency commodity sales a single full market can
    // fall behind a growing payroll. Plan capacity before pulling workers
    // off food production. A second post must use normal materials and crews.
    private bool FullMarketNeedsRelief(Nation n, Building[] sites, int people)
    {
        if (!n.Computer || !HasLocalInventories || !HasFood || n.Knowledge is not { Age: >=6 } ||
            people < 50 || !n.ConstructionAutomation || n.Administration.Paused || n.SeatLostDay != 0 ||
            n.Exile != null || n.AbsorbedBy != null || n.MealCoverage < .99f || FoodDays(n.Id,people) < 6 ||
            n.Treasury >= 3 * PreviousPayday(n) || n.Money.LastMarketIncome >= PreviousPayday(n) ||
            BuildLock(n.Id, BuildingKind.Marketplace) != null) return false;
        int count = 0;
        foreach (var b in sites)
        {
            if (b.Kind != BuildingKind.Marketplace || b.Nation != n.Id) continue;
            if (!b.Complete || !SiteOpen(b) || b.BlockAutomaticCrew || Workers(b.Id) < StaffingLimit(b)) return false;
            count++;
        }
        int normal = Math.Min(6, (people + 39) / 40);
        if (count == 0 || count < normal) return count > 0;
        // Commodity sales end in Age 7. An industrial town with full
        // markets may outgrow its regular receipts before it adds another
        // forty residents. Permit one extra post, paid from surplus goods.
        if (count != normal || count >= 6 || n.Knowledge.Age <= 6 || n.Treasury >= 2 * PreviousPayday(n) ||
            n.Money.LastMarketIncome <= 0 || n.Money.LastMarketIncome >= .85 * PreviousPayday(n)) return false;
        var cost = Rules.Buildings[BuildingKind.Marketplace].Cost;
        return n.Amount(Resource.Wood) >= PayrollStockFloor(n,Resource.Wood) + cost.GetValueOrDefault(Resource.Wood) &&
            n.Amount(Resource.Stone) >= PayrollStockFloor(n,Resource.Stone) + cost.GetValueOrDefault(Resource.Stone);
    }

    // Before an industrial Guild loses its surplus sales, budget a shift
    // for existing market stalls. Avoid a rush to fill every vacancy when
    // the first wage payment fails.
    private int GuildTradeShift(Nation n,int residents,bool foodPressure)
    {
        if (n.Seat.Number != 191 || !n.Computer || n.Knowledge is not { Age: >= 6 } ||
            residents < 50 || !HasLocalInventories || !HasFood || foodPressure ||
            n.MealCoverage < .99f || n.Administration.Paused || !n.ConstructionAutomation ||
            n.Exile != null || n.AbsorbedBy != null || n.SeatLostDay != 0) return 0;
        double due = PreviousPayday(n);
        if (n.Treasury >= 4 * due || n.Money.LastMarketIncome >= due ||
            FoodDays(n.Id,residents) < 6) return 0;
        return Math.Clamp((int)Math.Ceiling(due / 5),2,18);
    }

    // A new trade post can stay empty until the treasury is exhausted. Give
    // the first merchants time to travel there, even in a small settlement.
    private bool BridgeMarket(Nation nation,int residents,bool foodPressure)
    {
        if(!nation.Computer || residents<7 || foodPressure || nation.MealCoverage<.99f ||
            nation.Administration.Paused || !nation.ConstructionAutomation || nation.Exile!=null ||
            nation.AbsorbedBy!=null || nation.SeatLostDay!=0 || HasAges)return false;
        double bill=PreviousPayday(nation);
        return bill>0 && nation.Treasury<5*bill && nation.Money.LastMarketIncome<bill;
    }

    // A Timeless town without early commodity sales can have full granaries
    // and no income. Move one spare hand per review.
    // Preserve at least two staff per food producer and every explicit order.
    private void ReopenMarketShift(Nation n,List<Building> sites,List<Citizen> people)
    {
        // A merchant's nominal yield excludes travel and rest. Budget
        // four gold of receipts per filled post before relying on it.
        bool expanded=!HasAges && people.Count>=18 && FoodDays(n.Id,people.Count)>=14;
        int target=expanded ? Math.Clamp((int)Math.Ceiling(PreviousPayday(n)/3),2,10) :
            Math.Clamp((int)Math.Ceiling(PreviousPayday(n)/4),2,5);
        Building? market=null;
        foreach(var b in sites)
        {
            if(b.Kind!=BuildingKind.Marketplace || !SiteOpen(b) || !SameShore(b.Position,n.Capital))continue;
            int staff=Workers(b.Id);
            if((target-=staff)<=0)return;
            if(market==null && !b.BlockAutomaticCrew && staff<StaffingLimit(b))market=b;
        }
        if(market==null)return;
        // Small towns often have only two farmers. When their pantries
        // are full, a second lumberjack can cover a vacant trading post
        // without taking the last hand off either food or building supplies.
        if(!HasAges && n.Treasury<3*PreviousPayday(n) &&
            TransferSpareWorker(n,people,market,1,true))return;
        TransferSpareWorker(n,people,market,2);
    }

    // Only move one automatic worker per review. During an early shortage
    // protect the sources of goods used for wages, even before markets unlock.
    private void RecoverPaydayShift(Nation n,List<Building> sites,List<Citizen> people,FiscalPosts posts)
    {
        if(!n.Computer || n.Administration.Paused || !n.ConstructionAutomation ||
            n.Knowledge is not {Age:<=6} ||
            (n.MissedPay is not {Count:>0} && (posts.Market!=0 || !EarlySupplyGap(n))) ||
            n.SeatLostDay>0 || n.MealCoverage<.99f || FoodDays(n.Id,people.Count)<8)return;
        if(posts.Market!=0)
        {
            ReopenMarketShift(n,sites,people);
            return;
        }
        if(!HasLocalInventories || PayrollLimit(n)==0)return;
        Building? target=null;
        int hands=0,limit=Math.Clamp((int)Math.Ceiling(PreviousPayday(n)/3),2,8);
        for(int slot=0;slot<2;slot++)
        {
            int id=slot==0?posts.Timber:posts.Stone;
            if(id==0 || !State.Buildings.TryGetValue(id,out var site))continue;
            int staff=Workers(id);
            hands+=staff;
            if(staff>=StaffingLimit(site) || !SameShore(site.Position,n.Capital))continue;
            var material=site.Kind==BuildingKind.LumberCamp?Resource.Wood:Resource.Stone;
            if(n.Amount(material)>PayrollStockFloor(n,material)+40)continue;
            if(target==null || staff<Workers(target.Id))target=site;
        }
        if(target!=null && hands<limit)TransferSpareWorker(n,people,target,1);
    }

    private bool TransferSpareWorker(Nation n,List<Citizen> people,Building destination,int minimum,bool materials=false)
    {
        foreach(var c in people)
        {
            if(c.WorkOrder!=WorkerOrder.Automatic || c.Workplace==0 || c.Cargo>0 || c.Supply!=null ||
                c.Resupply!=null || c.Freight!=null || c.PausedDelivery!=null || c.PendingTasks is {Count:>0} ||
                c.Activity is not (Activity.Gathering or Activity.Working or Activity.Idle or Activity.GoingToWork) ||
                c.Migration!=null || c.Court!=null || c.Wild!=null || c.HarvestShiftEnds>0 ||
                c.AgentMission!=0 || c.IslandCamp!=0 || c.Id==n.Leader?.Citizen || c.StrikeUntilDay>Day ||
                n.Expedition?.Settlers.Contains(c.Id)==true || !CanOrder(c,n.Id))continue;
            if(!State.Buildings.TryGetValue(c.Workplace,out var source) || !source.Complete ||
                source.BlockAutomaticCrew || source.Priority>0 ||
                (materials ? source.Kind is not (BuildingKind.LumberCamp or BuildingKind.Quarry) : !FoodWork(source)) ||
                Workers(source.Id)<=Math.Max(minimum,source.MinimumWorkers) || !SameShore(c.Position,destination.Position))continue;
            if(TravelRoute(c.Position,WorkPosition(destination,c),n.Id).Count==0)continue;
            Release(c);
            Assign(c,destination);
            return true;
        }
        return false;
    }

    // Only computer trade administrations adjust their ordinary wage rate.
    // A regular trader, a recovered reserve or a policy change ends the increase.
    private void ReviewPayrollRate(Nation n,List<PayShortfall>? previousShortfalls=null,Citizen[]? payroll=null)
    {
        var book=n.Money;
        // A single small consignment need not mean the market has recovered.
        // Recalculate from the ordinary rate so the increase cannot compound.
        bool bridge=book.TradeTaxBase.HasValue && n.Treasury<book.LastPayroll &&
            book.LastMarketIncome<=(book.LastPaySale?.Gold??0)+.01f;
        if(book.TradeTaxBase is float original)
        {
            book.TradeTaxBase=null;
            n.Tax=Math.Min(original,Policy(n.Id).Government.MaxTax);
        }
        if(!n.Computer || !HasLocalInventories || n.Knowledge==null ||
            n.Administration.Paused || n.SeatLostDay!=0 || n.AbsorbedBy!=null || n.Exile!=null ||
            n.MealCoverage<.99f || PolicyActive(n.Id,CivicPolicy.WageRelief))return;
        bool late=n.Knowledge.Age>6;
        bool factory=late && n.Seat.Number==202 && n.Seat.Read("devices")>=8 && payroll is {Length:>=50};
        if(late)
        {
            if(book.LastMarketIncome<=0 || book.LastPaySale!=null ||
                (!factory && previousShortfalls?.Any(item=>!item.Upkeep)!=true))return;
        }
        else if((!bridge && book.LastPaySale is not {Gold:>=40}) || book.LastMarketIncome>PaySaleLimit)return;
        var charter=Policy(n.Id).Government;
        if(charter.Group!=GovernmentGroup.Business || n.Tax!=Math.Min(charter.StartingTax??Rules.BaseTax,charter.MaxTax))return;
        // After eight deliveries, aim to carry half a payday into tomorrow.
        // Allow for the largest worker's gross wage as a settlement
        // margin, since the treasury only gets the tax back after paying.
        if(factory)
        {
            var bill=EstimateWages(n,payroll!);
            double gap=1.5*bill.Net+bill.Margin-n.Treasury;
            if(gap<=0 || bill.Gross<=0)return;
            float rate=Math.Min(Math.Min(.30f,charter.MaxTax),n.Tax+(float)(gap/bill.Gross));
            if(rate<=n.Tax)return;
            book.TradeTaxBase=n.Tax;
            n.Tax=rate;
            return;
        }
        // LastPayroll only counts wages that actually reached households.
        // Include yesterday's unpaid wages, excluding maintenance and today's bills.
        float gross=book.LastPayroll;
        if(previousShortfalls!=null)
            foreach(var shortfall in previousShortfalls)if(!shortfall.Upkeep)gross+=shortfall.Amount;
        if(n.Treasury>=2*gross)return;
        float available=late ? .9f*book.LastMarketIncome-book.LastUpkeep : PaySaleLimit-2;
        float target=Math.Min(Math.Min(.30f,charter.MaxTax),1-available/Math.Max(1,gross));
        if(target<=n.Tax)return;
        book.TradeTaxBase=n.Tax;
        n.Tax=target;
    }

    // Pay actually issued, less tax returned to the treasury, plus both sorts
    // of shortfall. A poor payday must not make the next one look cheaper.
    // Read the closed account instead of scanning the entire workforce for
    // every policy or action. Only the unpaid records need to be summed.
    private static double PreviousPayday(Nation n)
    {
        var ledger=n.Money;
        double due=ledger.LastPayroll-ledger.LastTax+ledger.LastUpkeep;
        if(n.MissedPay is {} outstanding)
            foreach(var item in outstanding)due+=item.Amount;
        return Math.Max(0,due);
    }

    // An explicit player floor also applies during crises and to pre-approved
    // choices. The separate automatic reserve can yield to an AI emergency.
    private static double OrderedReserve(Nation n)=>n.Seat.ProtectedPaydays==0 ? n.Seat.Reserve :
        Math.Max(n.Seat.Reserve,Math.Ceiling(n.Seat.ProtectedPaydays*PreviousPayday(n)));
    private static double RoutineReserve(Nation n)=>n.Computer&&n.Knowledge!=null
        ? Math.Max(OrderedReserve(n),Math.Ceiling(PreviousPayday(n))) : OrderedReserve(n);

    public string? ProtectPaydays(int nation,int paydays)
    {
        if((uint)nation>=State.Nations.Count || State.Nations[nation].Computer || paydays is not (0 or 1 or 2 or 4))
            return "Choose a player government and zero, one, two or four paydays.";
        State.Nations[nation].Seat.ProtectedPaydays=paydays;
        return null;
    }

    public readonly record struct PaydayReport(double NetCost,double Shortfall,double Outside,double EmergencySales,
        double Protected,double Available,double AfterPay,double ProgrammeFloor)
    {
        public double RegularIncome=>Math.Max(0,Outside-EmergencySales);
    }

    // Read only the closed account. Payoffs, future sales, construction and
    // unaccepted orders are not receipts and cannot fund a commitment.
    public static PaydayReport InspectPayday(Nation n)
    {
        double cost=PreviousPayday(n),floor=RoutineReserve(n);
        var book=n.Money;
        return new(cost,n.MissedPay?.Sum(p=>(double)p.Amount)??0,book.LastMarketIncome,
            book.LastPaySale?.Gold??0,floor,Math.Max(0,n.Treasury-floor),n.Treasury-cost,Math.Max(floor,2*cost));
    }

    public readonly record struct MarketStaffing(int Trading,int Workers,int Posts,int Building,int Target,string Advice);

    // Use the last closed accounts for the comparison. A crew assigned
    // today may still be walking to work and has not earned tomorrow's pay.
    public MarketStaffing InspectMarkets(int nation)
    {
        int active=0, workers=0, posts=0, construction=0;
        int vacancy=0, blocked=0, first=0;
        foreach(var site in State.Buildings.Values)
        {
            if(site.Nation!=nation || site.Kind!=BuildingKind.Marketplace || site.Health<=0)continue;
            if(!site.Complete){if(construction==0)construction=site.Id;continue;}
            int limit=StaffingLimit(site);
            if(!SiteOpen(site) || limit==0){if(blocked==0)blocked=site.Id;continue;}
            if(first==0)first=site.Id;
            int present=Workers(site.Id);
            active++;
            workers+=present;
            posts+=limit;
            if(present<limit && vacancy==0)vacancy=site.Id;
        }
        if(vacancy!=0)return new(active,workers,posts,construction,vacancy,"Assign workers to the open market posts. Income starts when traders arrive.");
        if(blocked!=0)return new(active,workers,posts,construction,blocked,"Review the closed market, its staffing limit and local control.");
        if(construction!=0)return new(active,workers,posts,construction,construction,"Check construction workers and supplies at the unfinished market.");
        return new(active,workers,posts,0,first,active==0 ? "Check Marketplace requirements and construction costs." :
            "Check trader attendance and consider another market if receipts stay low.");
    }

    private bool PayrollTransitionRisk(Nation n)
    {
        if(n.Computer || HasAges && CurrentAge(n.Id)<6 || n.MissedPay is {Count:>0})return false;
        var forecast=InspectPayday(n);
        return forecast.NetCost>0 && forecast.RegularIncome+.01<forecast.NetCost &&
            n.Treasury<1.5*forecast.NetCost && (!HasAges || CurrentAge(n.Id)>6 || forecast.EmergencySales>0);
    }

    // Check the cheaper signals before reading arrears. Only automatic
    // countries make structural changes to their work or research priorities.
    private static bool NeedsMarketIncome(Nation n)=>
        n.Computer&&n.Knowledge!=null&&!n.Administration.Paused&&
        (n.MissedPay is {Count:>0}||n.Treasury<2*PreviousPayday(n));

    // Start gathering before the last affordable payday. Existing inventory
    // can buy time, but stocks below a protected floor cannot be sold.
    private static bool EarlySupplyGap(Nation n)=>n.Computer&&n.Knowledge is {Age:<=6}&&!n.Administration.Paused&&
        (n.Amount(Resource.Wood)<PayrollStockFloor(n,Resource.Wood)+40||n.Amount(Resource.Stone)<PayrollStockFloor(n,Resource.Stone)+30)&&
        n.Treasury<4*PreviousPayday(n);

    // Age V opens commercial study. In Timeless shared stores there
    // are no emergency sales, so arrange a trading crew before arrears.
    private bool FoundingTrade(Nation n,int residents,bool foodPressure) =>
        HasFood && Day<=CampaignDate.DaysPerYear &&
        n.Computer && n.ConstructionAutomation &&
        (n.Knowledge is {Age:>=5} || !HasAges && !HasLocalInventories) &&
        residents>=5 && residents<24 && !foodPressure && n.MealCoverage>=.99f &&
        !n.Administration.Paused && n.AbsorbedBy==null && n.Exile==null && n.SeatLostDay==0 &&
        n.Money.LastMarketIncome<Math.Max(1,PreviousPayday(n)) && FoodDays(n.Id,residents)>=6;

    // Past the early surplus sale, a new market needs time for deliveries,
    // construction and the merchant's journey before the first receipt.
    private static bool LateMarketGap(Nation n)=>n.Computer&&n.Knowledge is {Age:>6}&&!n.Administration.Paused&&
        n.Money.LastMarketIncome<=0&&(n.MissedPay is {Count:>0}||n.Treasury<4*PreviousPayday(n));

    // Reserve a single job in each line of work, not a full crew in every
    // building of that kind. Prefer an existing worker to avoid churn.
    private readonly record struct FiscalPosts(int Timber,int Stone,int Campus,int Market)
    {
        public int Rank(int id)=>id==Market?5:id==Campus?4:id==Timber?3:id==Stone?2:0;
        public bool Active=>Timber!=0||Stone!=0||Campus!=0||Market!=0;
    }

    private FiscalPosts FiscalStaffing(Nation n,List<Building> sites,bool urgentFood)
    {
        if(urgentFood||n.MealCoverage<.99f||n.SeatLostDay>0||
            n.Knowledge is not {} study||(study.Age>6?!LateMarketGap(n):!NeedsMarketIncome(n)&&!EarlySupplyGap(n)))return default;
        int timber=0,stone=0,campus=0,market=0,tier=NeededTier(study.Age);
        void Prefer(ref int post,Building site)
        {
            if(site.BlockAutomaticCrew||StaffingLimit(site)==0||!SiteOpen(site))return;
            if(post==0||Workers(post)==0&&Workers(site.Id)>0)post=site.Id;
        }
        foreach(var site in sites)
        {
            if(!site.Complete||site.Health<=0)continue;
            if(study.Age>6&&site.Kind!=BuildingKind.Marketplace)continue;
            switch(site.Kind)
            {
                case BuildingKind.LumberCamp: Prefer(ref timber,site);break;
                case BuildingKind.Quarry: Prefer(ref stone,site);break;
                case BuildingKind.Marketplace: Prefer(ref market,site);break;
                default:
                    if(!n.Research.Paused&&TeachingTier(site)>=tier)Prefer(ref campus,site);
                    break;
            }
        }
        return new(timber,stone,campus,market);
    }
}
