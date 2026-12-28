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

    private void TickFood()
    {
        if(Food.Drives.Count>0)MoveStockDrives();
        // These subsystems all run once per simulated second.
        if(Tick%Rules.TickRate!=0 && Food.Plans.Count==State.Nations.Count)return;
        var start=ProfileTicks==null?0:System.Diagnostics.Stopwatch.GetTimestamp();
        if(Food.Plans.Count<State.Nations.Count)
            foreach(var n in State.Nations)if(!Food.Plans.ContainsKey(n.Id))AddFoodPlan(n);
        TickWild();
        if(start!=0) WildlifeMicroseconds+=(long)System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMicroseconds;
        TickHusbandry();
        TickIndustry();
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
        foreach(var c in State.Citizens.Values)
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
    private void BeginFoodDay()
    {
        var start=ProfileTicks==null?0:System.Diagnostics.Stopwatch.GetTimestamp();
        foreach(var n in State.Nations)
        {
            if(!Food.Plans.ContainsKey(n.Id))AddFoodPlan(n);
            FoodPlan(n.Id).Waste=FoodPlan(n.Id).Preserved=FoodPlan(n.Id).Service=0;
        }
        foreach(var (id,store) in Food.Stores.ToArray())
        {
            if(id>0)
            {
                if(!State.Buildings.TryGetValue(id,out var site)||site.Health<=0){Food.Stores.Remove(id);continue;}
                store.Nation=site.Nation;
            }
            Reconcile(store);
            Deteriorate(store);
        }
        AgeFreight();
        AgeFoodTransport();
        var wildStart=start==0?0:System.Diagnostics.Stopwatch.GetTimestamp();
        DayWild();
        if(start!=0)WildlifeMicroseconds+=(long)System.Diagnostics.Stopwatch.GetElapsedTime(wildStart).TotalMicroseconds;
        ReviewFieldFood();
        DayHusbandry();
        DayIndustry();
        if(start!=0)FoodMicroseconds+=(long)System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMicroseconds;
    }
    private void EndFoodDay()
    {
        var start=ProfileTicks==null?0:System.Diagnostics.Stopwatch.GetTimestamp();
        foreach(var store in Food.Stores.Values)
            if(store.Site==0||State.Buildings.ContainsKey(store.Site))Reconcile(store);
        foreach(var n in State.Nations)
        {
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
            if(p.Build && p.Farm && (n.Id+Day)%3==0 && n.Amount(Resource.Wood)>40 &&
                (days<p.ReserveDays||people>10)&&(!n.Computer||days<8)&&people>=5)
            {
                var sites=State.Buildings.Values.Where(b=>b.Nation==n.Id).ToArray();
                if(!sites.Any(b=>!b.Complete))
                {
                    if(!sites.Any(b=>b.Kind==BuildingKind.Farmhouse))Plan(n,BuildingKind.Farmhouse,n.Capital,true);
                    else if(sites.Count(b=>b.Kind==BuildingKind.Farm)<DesiredFields(n,people,days))Plan(n,BuildingKind.Farm,n.Capital,true);
                    else if(people>=20&&days>7&&!sites.Any(b=>b.Kind==BuildingKind.Granary))Plan(n,BuildingKind.Granary,n.Capital,true);
                }
            }
            if(HasLocalInventories&&p.Distribute && Day>p.LastRelief+1)RequestFoodRelief(n.Id);
            if((n.Computer||p.Trade==FoodTrade.Import)&&days< Math.Min(10,p.ReserveDays)&&HasDiplomacy)RequestFoodImport(n.Id);
        }
        if(start!=0)FoodMicroseconds+=(long)System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMicroseconds;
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

    public string RequestFoodRelief(int nation)
    {
        var p=FoodPlan(nation);
        if(!HasLocalInventories)return "The national stockpile already serves all households.";
        var n=State.Nations[nation];
        var porter=IdleWorkers(nation).Where(ReadyToBuild).Where(c=>c.Wild==null).Skip(n.Administration.FreeWorkers).FirstOrDefault();
        if(porter==null)return "No free carrier. Release a worker or lower the workforce reserve.";
        var stores=DeliverySites(nation).Where(b=>DepotCapacity(b,Resource.Food)>0).ToArray();
        float Need(Building site)=>Math.Max(3,_people.Around(site.Position,20).Count(c=>c.Nation==nation)*Rules.Meal);
        var routes=stores.Select(s=>(Site:s,Daily:Need(s),Stock:LocalStock(s,Resource.Food))).ToArray();
        foreach(var dest in routes.Where(r=>r.Stock<2*r.Daily && !r.Site.BlockAutomaticCrew).OrderBy(r=>r.Stock/r.Daily))
        {
            if(!_people.Around(dest.Site.Position,20).Any(c=>c.Nation==nation&&c.Home!=0)||
                State.Citizens.Values.Any(c=>c.Freight?.Destination==dest.Site.Id&&c.Freight.Material==Resource.Food))continue;
            var source=routes.Where(r=>r.Stock>r.Daily*5+5&&SameShore(r.Site.Position,dest.Site.Position))
                .OrderBy(r=>r.Site.Position.DistanceTo(dest.Site.Position)).FirstOrDefault();
            if(source.Site==null)continue;
            if(AssignFreight(nation,[porter.Id],source.Site.Id,dest.Site.Id,Resource.Food,source.Daily*4,dest.Daily*5,true)==0)continue;
            porter.Freight!.ReliefSupply=true;
            p.LastRelief=Day;
            return $"Food dispatched to {dest.Site.Kind} #{dest.Site.Id}.";
        }
        return "No accessible depot has both spare food and a nearby shortage.";
    }
}
