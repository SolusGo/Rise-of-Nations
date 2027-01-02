namespace Sovereign.Core;

public sealed partial class Simulation
{
    public long FoodMicroseconds {get;private set;}
    public long WildlifeMicroseconds {get;private set;}
    public float FoodReserved(int site)=>site==0?0:ReservedAt(site,Resource.Food);
    private float LockedReserve(int id) => !HasFood||FoodPlan(id).ReleaseReserve ? 0 :
        FoodPlan(id).EmergencyDays*Rules.Meal*Population(id);
    private float CivilianMealReserve(int nation) => Rules.Meal * Population(nation) *
        (FoodPlan(nation).Distribution switch
        {
            FoodDistribution.MilitaryFirst => 0,
            FoodDistribution.CiviliansFirst => 4,
            FoodDistribution.EqualRations => .5f,
            _ => 1
        });

    public void SetFoodDistribution(int id,FoodDistribution distribution)
    {
        var p=FoodPlan(id);
        p.Distribution=distribution;
        foreach(var c in State.Companies.Values.Where(c=>c.Nation==id&&!c.Archived))
        {
            c.CivilianFoodReserve=CivilianMealReserve(id);
            c.SupplyReviewTick=0;
        }
    }

    // Pause timing with the enumerator. Neither profiling nor the food
    // workload should charge the frames spent waiting for input and drawing.
    private IEnumerable<byte> FoodPass(IEnumerable<byte> work, string phase, bool wildlife = false)
    {
        long start = ProfileTicks == null ? 0 : System.Diagnostics.Stopwatch.GetTimestamp();
        foreach (var step in work)
        {
            if (start != 0)
            {
                ProfileTicks?.Detail(phase,start);
                if (wildlife) WildlifeMicroseconds+=(long)System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMicroseconds;
            }
            yield return step;
            start = ProfileTicks == null ? 0 : System.Diagnostics.Stopwatch.GetTimestamp();
        }
        if (start != 0)
        {
            ProfileTicks?.Detail(phase,start);
            if (wildlife) WildlifeMicroseconds+=(long)System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMicroseconds;
        }
        if (SliceDue) yield return 0;
    }

    private IEnumerable<byte> FoodSteps()
    {
        if(Food.Drives.Count>0)MoveStockDrives();
        // These subsystems all run once per simulated second.
        if(Tick%Rules.TickRate!=0 && Food.Plans.Count==State.Nations.Count)yield break;
        var start=ProfileTicks==null?0:System.Diagnostics.Stopwatch.GetTimestamp();
        if(Food.Plans.Count<State.Nations.Count)
            foreach(var n in State.Nations)if(!Food.Plans.ContainsKey(n.Id))AddFoodPlan(n);
        _inFoodReview=true;
        foreach (var step in FoodPass(TickWild(), "Food.TickWild", wildlife:true))
        {
            if(start!=0) FoodMicroseconds+=(long)System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMicroseconds;
            yield return step;
            start=ProfileTicks==null?0:System.Diagnostics.Stopwatch.GetTimestamp();
        }
        foreach (var step in FoodPass(TickHusbandry(), "Food.TickHusbandry"))
        {
            if(start!=0) FoodMicroseconds+=(long)System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMicroseconds;
            yield return step;
            start=ProfileTicks==null?0:System.Diagnostics.Stopwatch.GetTimestamp();
        }
        long industry=ProfileTicks==null?0:System.Diagnostics.Stopwatch.GetTimestamp();
        foreach(var step in TickIndustrySteps())
        {
            ProfileTicks?.Detail("Food.TickIndustry",industry);
            if(start!=0) FoodMicroseconds+=(long)System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMicroseconds;
            yield return step;
            industry=start=ProfileTicks==null?0:System.Diagnostics.Stopwatch.GetTimestamp();
        }
        ProfileTicks?.Detail("Food.TickIndustry",industry);
        FinishFoodReview();
        if(start!=0)FoodMicroseconds+=(long)System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMicroseconds;
    }

    public float FoodPortion(int n)
    {
        if(!HasFood)return 1;
        return FoodPlan(n).Distribution switch
        {
            FoodDistribution.Emergency=>.78f,
            FoodDistribution.MilitaryFirst when HasLocalInventories=>.92f,
            _=>1
        };
    }

    public string Nutrition(int n)
    {
        float coverage=State.Nations[n].MealCoverage;
        return coverage<.4f?"Starvation":coverage<.7f?"Severe food shortage":coverage<.98f?"Malnourished":
            FoodPlan(n).Variety switch { >=.94f=>"Exceptional diet",>=.72f=>"Abundant diet",>=.48f=>"Balanced diet",_=>"Adequately fed" };
    }

    public float FoodRisk(int n) => FoodDays(n,Population(n)) * State.Nations[n].MealCoverage;
    private float ClimateDecay(int n)
    {
        float intensity=FoodRules.Seasons;
        float climate=State.World.Seasons?CurrentSeason switch {Season.Summer=>.25f, Season.Winter=>-.25f,_=>0}:0;
        float level=FoodRules.Complexity switch {FoodComplexity.Simplified=>.6f,FoodComplexity.Realistic=>1.2f,_=>1f};
        return level*FoodRules.Spoilage*Math.Max(.25f,1+climate*intensity)*
            (FoodPlan(n).CrisisUntil>=Day&&FoodPlan(n).Crisis=="Warehouse infestation"?1+.5f*FoodRules.Severity:1);
    }
    public float DaysLeft(FoodStore store,FoodLot lot)
    {
        float rate=ClimateDecay(store.Nation);
        if(rate<=0||FoodCatalog.Get(lot.Kind).Life<=0)return float.PositiveInfinity;
        return Remaining(lot)*Preservation(store.Nation,store.Site,lot.Kind)/rate;
    }

    private void Deteriorate(FoodStore store)
    {
        var p=FoodPlan(store.Nation);
        float lost=0;
        float climate=ClimateDecay(store.Nation);
        foreach(var lot in store.Lots)
        {
            var d=FoodCatalog.Get(lot.Kind);
            if(d.Life<=0)continue;
            float decay=climate/d.Life;
            float protection=Preservation(store.Nation,store.Site,lot.Kind);
            if(lot.Freshness<=decay&&lot.Freshness>decay/protection)p.Preserved+=lot.Amount;
            lot.Freshness-=decay/protection;
            if(lot.Freshness>0)continue;
            if(d.Edible)
            {
                ChangeProjection(store,-lot.Amount);
                store.Edible=Math.Max(0,store.Edible-lot.Amount);
            }
            store.Bulk=Math.Max(0,store.Bulk-lot.Amount);
            lost+=lot.Amount;
        }
        if(lost<=0)return;
        store.Lots.RemoveAll(l=>l.Freshness<=0);
        p.Waste+=lost;
        // Composters can recover a fraction. Remove most of the waste to avoid
        // filling a settlement's only food cache with inedible material.
        float compost=Math.Min(lost*.2f,Math.Max(0,12-store.Lots.Where(x=>x.Kind==FoodKind.OrganicWaste).Sum(x=>x.Amount)));
        Append(store,FoodKind.OrganicWaste,compost,1,store.Nation);
    }

    private void AgeFreight()
    {
        foreach(var c in MovementRoster())
        {
            if(c.Cargo<=0||c.CargoKind!=Resource.Food)continue;
            float decay=ClimateDecay(c.Nation);
            if(c.CargoLots is {Count:>0} freight)
            {
                if(c.Freight is {} run&&ColdChain(c.Nation,run.Origin))decay*=.45f;
                foreach(var l in freight)
                {
                    float life=FoodCatalog.Get(l.Kind).Life;
                    if(life>0)l.Freshness-=decay/life;
                    if(l.Freshness>0)continue;
                    FoodPlan(c.Nation).Waste+=l.Amount;
                    c.Cargo=Math.Max(0,c.Cargo-l.Amount);
                }
                freight.RemoveAll(l=>l.Freshness<=0);
                if(freight.Count==0)
                {
                    c.CargoLots=null;
                    c.CargoAlreadyCounted=false;
                    c.Cargo=0;
                    if(c.Freight!=null) UnassignFreight(c,"Shipment expired in transit");
                }
            }
            else if(c.FoodLoad is FoodKind kind&&FoodCatalog.Get(kind).Life>0)
            {
                c.FoodFreshness=(c.FoodFreshness<=0?1:c.FoodFreshness)-decay/FoodCatalog.Get(kind).Life;
                if(c.FoodFreshness>0)continue;
                FoodPlan(c.Nation).Waste+=c.Cargo;
                c.Cargo=0;c.FoodLoad=null;c.FoodFreshness=0;c.CargoAlreadyCounted=false;
            }
        }
    }
    // Keep the morning store order stable across removals and yields.
    private readonly List<KeyValuePair<int,FoodStore>> _morningStores = [];
    private IEnumerable<byte> BeginFoodDay()
    {
        var start=ProfileTicks==null?0:System.Diagnostics.Stopwatch.GetTimestamp();
        foreach(var n in State.Nations)
        {
            if(!Food.Plans.ContainsKey(n.Id))AddFoodPlan(n);
            FoodPlan(n.Id).Waste=FoodPlan(n.Id).Preserved=FoodPlan(n.Id).Service=0;
        }
        int visited=0;
        _morningStores.Clear();
        foreach(var pair in Food.Stores)_morningStores.Add(pair);
        foreach(var (id,store) in _morningStores)
        {
            if(++visited%32==0 && SliceDue)
            {
                if(start!=0) FoodMicroseconds+=(long)System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMicroseconds;
                yield return 0;
                start=ProfileTicks==null?0:System.Diagnostics.Stopwatch.GetTimestamp();
            }
            if(id>0)
            {
                if(ReviewWorkplace(id) is not { } site||site.Health<=0){Food.Stores.Remove(id);continue;}
                store.Nation=site.Nation;
            }
            Reconcile(store);
            Deteriorate(store);
        }
        _morningStores.Clear();
        AgeFreight();
        AgeFoodTransport();
        _inFoodReview=true;
        foreach (var step in FoodPass(DayWild(), "Food.DayWild", wildlife:true))
        {
            if(start!=0) FoodMicroseconds+=(long)System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMicroseconds;
            yield return step;
            start=ProfileTicks==null?0:System.Diagnostics.Stopwatch.GetTimestamp();
        }
        using (ProfileTicks?.Track("Food.ReviewFieldFood")) ReviewFieldFood();
        if (SliceDue)
        {
            if(start!=0) FoodMicroseconds+=(long)System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMicroseconds;
            yield return 0;
            start=ProfileTicks==null?0:System.Diagnostics.Stopwatch.GetTimestamp();
        }
        foreach (var step in FoodPass(DayHusbandry(), "Food.DayHusbandry"))
        {
            if(start!=0) FoodMicroseconds+=(long)System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMicroseconds;
            yield return step;
            start=ProfileTicks==null?0:System.Diagnostics.Stopwatch.GetTimestamp();
        }
        long industry=ProfileTicks==null?0:System.Diagnostics.Stopwatch.GetTimestamp();
        foreach(var step in DayIndustrySteps())
        {
            ProfileTicks?.Detail("Food.DayIndustry",industry);
            if(start!=0) FoodMicroseconds+=(long)System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMicroseconds;
            yield return step;
            industry=start=ProfileTicks==null?0:System.Diagnostics.Stopwatch.GetTimestamp();
        }
        ProfileTicks?.Detail("Food.DayIndustry",industry);
        FinishFoodReview();
        if(start!=0)FoodMicroseconds+=(long)System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMicroseconds;
    }
    private IEnumerable<byte> EndFoodDay()
    {
        _inFoodReview=true;
        var start=ProfileTicks==null?0:System.Diagnostics.Stopwatch.GetTimestamp();
        // Relief may be coming from another nation. Index every current
        // carrier once and append each successful dispatch below. Reading
        // the live orders also honours cancellation or reassignment.
        List<Citizen>? carriers = null;
        List<Citizen> Carriers() => carriers ??= MovementRoster().FindAll(static c => c.Freight != null);
        int checkedStores = 0;
        foreach(var store in Food.Stores.Values)
        {
            if(store.Site==0||ReviewWorkplace(store.Site)!=null)Reconcile(store);
            if (++checkedStores % 32 != 0 || !SliceDue) continue;
            if (start != 0) FoodMicroseconds += (long)System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMicroseconds;
            yield return 0;
            start = ProfileTicks == null ? 0 : System.Diagnostics.Stopwatch.GetTimestamp();
        }
        foreach(var n in State.Nations)
        {
            if (SliceDue)
            {
                if(start!=0) FoodMicroseconds+=(long)System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMicroseconds;
                yield return 0;
                start=ProfileTicks==null?0:System.Diagnostics.Stopwatch.GetTimestamp();
            }
            if(n.AbsorbedBy.HasValue)continue;
            if(!Food.Plans.ContainsKey(n.Id))AddFoodPlan(n);
            var p=FoodPlan(n.Id);
            int people=Population(n.Id);
            if(people==0)continue;
            var diversity=Math.Max(0,System.Numerics.BitOperations.PopCount((uint)p.Served)-1)/3f;
            p.Variety=Math.Clamp(p.Variety*.65f+diversity*.35f*n.MealCoverage,0,1);
            p.LastMenu=p.Served;
            p.Served=Diet.None;
            p.History.Add(new(Day,n.Amount(Resource.Food),people,n.Production[0],n.Consumption[0],
                p.Waste,p.Imports,p.Exports,p.Variety));
            p.Imports=p.Exports=0;
            if(p.History.Count>72)p.History.RemoveAt(0);
            float days=FoodDays(n.Id,people);
            if(p.Crisis!=""&&p.CrisisUntil<Day)
            {
                if(p.Crisis=="Famine"&&n.MealCoverage>=.99f)FoodNotice(n,"Emergency relief restored regular meals.");
                p.Crisis="";
            }
            if(FoodRules.Disasters>0&&Day>p.CrisisUntil+4&&(!FoodRules.Protection||Day>6))
            {
                if(n.MealCoverage<.7f&&p.History.TakeLast(2).All(d=>d.Eaten<d.People*Rules.Meal*.8f))
                    Crisis(n,"Famine","Release reserve food, request imports or assign foragers.",3);
                else if(p.Waste>people*Rules.Meal*2&&RandomInt(n.Id+Day*811,100)<FoodRules.Disasters*15)
                    Crisis(n,"Warehouse infestation","Food decays faster for two days. Cook or preserve excess stock.",2);
                else if(State.World.Seasons&&CurrentSeason==Season.Autumn&&DaysToNextSeason==1&&days<6&&FoodRules.Seasons>0)
                    Crisis(n,"Winter shortage","Winter arrives tomorrow. Check stored food and grazing capacity.",5);
            }
            ReviewFoodRisks(n,p);
            if(n.Administration.Paused||!p.Automation)continue;
            RestoreMealAccess(n,p,days);
            // If crops have not matured yet, pay a staffed gathering camp for
            // an extra delivery. EmergencyHarvest removes a real wild lot.
            if(n.Computer && p.Farm && p.Distribute && HasLocalInventories && n.Knowledge is {Age:2 or 3} &&
                n.SeatLostDay==0 && n.Exile==null && days<4 && people>=8)
                SupplementForaging(n,days);
            if(p.Build && p.Farm && (n.Id+Day)%3==0 && n.Amount(Resource.Wood)>40 &&
                (days<p.ReserveDays||people>10)&&(!n.Computer||days<8)&&people>=5)
            {
                var sites=NationalSites(n.Id);
                if(!sites.Any(b=>!b.Complete))
                {
                    if(!sites.Any(b=>b.Kind==BuildingKind.Farmhouse))Plan(n,BuildingKind.Farmhouse,n.Capital,true);
                    else if(sites.Count(b=>b.Kind==BuildingKind.Farm)<DesiredFields(n,people,days))Plan(n,BuildingKind.Farm,n.Capital,true);
                    else if(people>=20&&days>7&&!sites.Any(b=>b.Kind==BuildingKind.Granary))Plan(n,BuildingKind.Granary,n.Capital,true);
                }
            }
            if(HasLocalInventories&&p.Distribute && Day>p.LastRelief+1)
            {
                foreach (var step in PlanFoodRelief(n.Id,Carriers()))
                {
                    if (step != null) break;
                    if(start!=0) FoodMicroseconds+=(long)System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMicroseconds;
                    yield return 0;
                    start=ProfileTicks==null?0:System.Diagnostics.Stopwatch.GetTimestamp();
                }
            }
            if((n.Computer||p.Trade==FoodTrade.Import)&&days< Math.Min(10,p.ReserveDays)&&HasDiplomacy)RequestFoodImport(n.Id,Carriers());
        }
        FinishFoodReview();
        if(start!=0)FoodMicroseconds+=(long)System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMicroseconds;
    }

    private bool SupplementForaging(Nation n,float days)
    {
        const int timber=5;
        bool cash=n.Treasury>=RoutineReserve(n)+2;
        if(!cash && (days>=2 || n.Amount(Resource.Wood)<PayrollStockFloor(n,Resource.Wood)+timber))return false;
        var sites=ReviewSites(n.Id);
        var hall=sites.FirstOrDefault(s=>s.Kind==BuildingKind.TownHall && s.Nation==n.Id &&
            s.Position.DistanceTo(n.Capital)<10 && s.Complete && SiteOpen(s) && !s.BlockAutomaticCrew);
        if(hall==null)return false;
        // When there is less than one meal left per person, let distinct
        // staffed camps help. Each pays for its own trip and harvests a
        // real patch. Stop at a day and a half or three trips, whichever
        // comes first. Ordinary reserve building still gets one trip.
        float target=days<1 ? (1.5f-days)*Population(n.Id)*Rules.Meal : 0;
        float gathered=0;
        int trips=0;
        foreach(var camp in sites)
        {
            if(camp.Kind!=BuildingKind.GatheringCamp || camp.Nation!=n.Id || !camp.Complete ||
                !SiteOpen(camp) || camp.BlockAutomaticCrew || Workers(camp.Id)<2 || !SameShore(camp.Position,hall.Position))continue;
            cash=n.Treasury>=RoutineReserve(n)+2;
            if(!cash && (n.Amount(Resource.Wood)<PayrollStockFloor(n,Resource.Wood)+timber ||
                LocalStock(hall,Resource.Wood)-ReservedAt(hall.Id,Resource.Wood)<timber))break;
            float load=EmergencyHarvest(n,hall,days<1?camp:null);
            if(load<=0)break;
            if(cash)n.Spend(Resource.Gold,2);
            else
            {
                hall.Inventory![(int)Resource.Wood]-=timber;
                n.Spend(Resource.Wood,timber);
            }
            gathered+=load;
            if(++trips>=3 || gathered>=target)break;
        }
        return trips>0;
    }

    private int DesiredFields(Nation n,int people,float days)
    {
        var p=FoodPlan(n.Id);
        // Avoid treating a short dip before a harvest as a permanent deficit.
        int perField=p.Focus==FoodFocus.Crops?11:15;
        int normal=(people+perField-1)/perField;
        bool shortage=days<Math.Min(15,p.ReserveDays*.65f)&&people>=20&&
            p.History.TakeLast(6).Count(d=>d.Edible<people*Rules.Meal*12)>=4;
        return Math.Min(45,normal+(shortage?1:0));
    }
    private void FoodNotice(Nation n,string reason)
    {
        Tell(n.Id,reason);
        Record(HistoricalEventKind.FoodSupply,n.Id,n.Id,n.Name,n.Capital,reason);
    }
    private void Crisis(Nation n,string title,string help,int length)
    {
        var p=FoodPlan(n.Id);
        p.Crisis=title;
        p.CrisisUntil=Day+length-1;
        FoodNotice(n,title+" · "+help);
    }

    public string RequestFoodRelief(int nation) => PlanFoodRelief(nation,null).Last()!;

    // Null is a safe suspension point. A manual order drains the same job
    // synchronously, and the final item is always the player-facing result.
    private IEnumerable<string?> PlanFoodRelief(int nation,List<Citizen>? carriers)
    {
        if(!HasFood || !HasLocalInventories) { yield return "The national stockpile already serves all households."; yield break; }
        if (SliceDue) yield return null;
        var p=FoodPlan(nation);
        var n=State.Nations[nation];
        var porters=IdleWorkers(nation).Where(ReadyToBuild).Skip(n.Administration.FreeWorkers).ToArray();
        // When a remote household missed a meal despite stock elsewhere,
        // try a spare automatic hand for the same single relief delivery.
        if(porters.Length==0 && n.Computer && n.MealCoverage<.98f && n.ConstructionAutomation &&
            !n.Administration.Paused && p.Automation && p.Distribute && n.SeatLostDay==0 && n.Exile==null &&
            FoodDays(n.Id,Math.Max(1,Population(n.Id)))>=2)
            porters=ReviewRoster(nation).Where(c=>c.Nation==nation && c.Workplace!=0 &&
                c.WorkOrder==WorkerOrder.Automatic && c.Wild==null && c.Cargo<=0 && c.Court==null &&
                c.Activity is Activity.Working or Activity.Idle or Activity.Gathering && c.PendingTasks is not {Count:>0} &&
                c.Supply==null && c.Resupply==null && c.Freight==null && c.PausedDelivery==null && c.HarvestShiftEnds==0 &&
                c.Migration==null && c.IslandCamp==0 && c.AgentMission==0 && c.RescuedFrom==0 && c.StrikeUntilDay<=Day &&
                c.Id!=n.Leader?.Citizen && n.Expedition?.Settlers.Contains(c.Id)!=true && CanOrder(c,nation) &&
                State.Buildings.TryGetValue(c.Workplace,out var b) && b.Complete && !b.BlockAutomaticCrew &&
                b.Priority<=0 && Workers(b.Id)>Math.Max(2,b.MinimumWorkers)).Take(6).ToArray();
        if(porters.Length==0) { yield return "No free carrier. Release a worker or lower the workforce reserve."; yield break; }
        var stores=DeliverySites(nation).Where(b=>b.Health>0 && b.Complete && DepotCapacity(b,Resource.Food)>0 &&
            SettlementOf(b)?.OccupyingNation==null).Select(b=>(Site:b,Door:BuildingEntrance(b),
                Free:LocalStock(b,Resource.Food)-ReservedAt(b.Id,Resource.Food),Room:DeliveryRoom(b,Resource.Food))).ToArray();
        // Count residents at their meal location, including workers away at
        // their jobs. A household with several depots contributes demand once.
        var demand=new Dictionary<int,float>();
        HashSet<int>? missed=null;
        // Aggregate just the two facts needed per home in first-seen
        // order. Do not keep any citizen references between reviews.
        bool needHistory=n.Computer && n.MealCoverage<.999f;
        var counts=new Dictionary<int,(int People,bool Missed)>();
        foreach(var c in ReviewRoster(nation))
        {
            if(c.Nation!=nation || c.Health<=0 || EatsProvisions(c))continue;
            int key=MealLocation(c);
            var prior=counts.GetValueOrDefault(key);
            counts[key]=(prior.People+1,prior.Missed || needHistory && c.MealDeficit>.01f);
        }
        foreach(var (key,home) in counts)
        {
            if (SliceDue) yield return null;
            Point door=ReviewWorkplace(key) is { } b?BuildingEntrance(b):n.Capital;
            int after=0;
            float afterDistance=-1;
            // Most homes can use their nearest store. Only repeat the
            // search if a wall, water or a detour rules out that door.
            while(true)
            {
                int best=0;
                Point entrance=default;
                float distance=float.PositiveInfinity;
                foreach(var store in stores)
                {
                    if(store.Free<=0 && store.Room<1)continue;
                    float d=store.Door.DistanceTo(door);
                    if(d>LocalReach || d<afterDistance || d==afterDistance && store.Site.Id<=after ||
                        d>distance || d==distance && store.Site.Id>=best)continue;
                    best=store.Site.Id;
                    entrance=store.Door;
                    distance=d;
                }
                if(best==0)break;
                if(StoreReachable(nation,door,entrance,LocalReach))
                {
                    demand[best]=demand.GetValueOrDefault(best)+home.People*Rules.Meal;
                    if(home.Missed)(missed??=[]).Add(best);
                    break;
                }
                after=best;
                afterDistance=distance;
            }
        }
        var routes=stores.Select(s=>(s.Site,s.Door,s.Free,s.Room,Daily:demand.GetValueOrDefault(s.Site.Id))).ToArray();
        foreach(var dest in routes.Where(r=>r.Daily>0 && r.Free<2*r.Daily && r.Room>=1 && !r.Site.BlockAutomaticCrew)
            .OrderByDescending(r=>missed?.Contains(r.Site.Id)==true).ThenBy(r=>r.Free/r.Daily).ThenBy(r=>r.Site.Id))
        {
            IEnumerable<Citizen> incoming = carriers is null ? State.Citizens.Values : carriers;
            if(incoming.Any(c=>c.Freight?.Destination==dest.Site.Id&&c.Freight.Material==Resource.Food))continue;
            foreach(var source in routes.Where(r=>r.Free>Math.Max(Math.Max(3,r.Daily)*5+5,
                    StockSettings(r.Site,Resource.Food)?.Minimum ?? 0) && SameShore(r.Door,dest.Door))
                .OrderBy(r=>r.Door.DistanceTo(dest.Door)).ThenBy(r=>r.Site.Id))
            {
                if (SliceDue) yield return null;
                if(QueryTravelRoute(source.Door,dest.Door,nation,nameof(RequestFoodRelief)).Count==0)continue;
                var porter=porters.OrderBy(c=>c.Position.DistanceTo(source.Door)).ThenBy(c=>c.Id)
                    .FirstOrDefault(c=>SameShore(c.Position,source.Door)&&QueryTravelRoute(c.Position,Entrance(source.Site,c.Id),nation,nameof(RequestFoodRelief)).Count>0);
                float target=Math.Min(dest.Daily*5+ReservedAt(dest.Site.Id,Resource.Food),
                    LocalStock(dest.Site,Resource.Food)+dest.Room);
                if(porter==null || AssignFreight(nation,[porter.Id],source.Site.Id,dest.Site.Id,Resource.Food,
                    Math.Max(Math.Max(3,source.Daily)*4,StockSettings(source.Site,Resource.Food)?.Minimum ?? 0),target,true)==0)continue;
                porter.Freight!.ReliefSupply=true;
                carriers?.Add(porter);
                p.LastRelief=Day;
                yield return $"Food dispatched to {dest.Site.Kind} #{dest.Site.Id}.";
                yield break;
            }
        }
        yield return "No accessible depot has both spare food and a nearby shortage.";
    }
}
