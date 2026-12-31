using K = Sovereign.Core.FoodKind;
using F = Sovereign.Core.FoodFacility;
namespace Sovereign.Core;

// A single journey. Null ingredient denotes a conventional material (fuel,
// tools, steel) on the same one-trip route, using the normal freight ledger.
public sealed record WorkshopRun(K? Ingredient);

public sealed partial class Simulation
{
    private float WorkshopDemand(Building from,Building to,FreightOrder order,WorkshopRun run)
    {
        if(RestaurantFreightDemand(from,to,order,run) is float meals)return meals;
        int n=to.Nation;
        if(!HasFood || !HasLocalInventories || !from.Complete || !to.Complete ||
            State.Nations[n].Administration.Paused || FoodPlan(n) is not {Automation:true,Process:true,Distribute:true} ||
            from.BlockAutomaticCrew || to.BlockAutomaticCrew) return 0;
        if(run.Ingredient is not {} kind)
            return FreightDemand(from,to,order.Material,order.Reserve,order.Target);
        if(!Enum.IsDefined(kind) || order.Material!=Resource.Food ||
            !Food.Workshops.TryGetValue(to.Id,out var w) || w.Order!=FoodOrder.Automatic || w.PowerOff)return 0;
        if(FoodCatalog.Get(kind).Edible && FoodRisk(n)<5)return 0;
        float available=FoodStock(n,from.Id,kind)-order.Reserve;
        float deficit=order.Target-FoodStock(n,to.Id,kind);
        float space=FoodSpace(n,to.Id)-InboundFreight(to.Id,Resource.Food);
        return Math.Min(available,Math.Min(deficit,space));
    }

    private static bool AdvancedLine(F f) => f is F.VerticalFarm or F.Cultures or F.Bioreactor or F.Fabricator;

    // A late shift or fuel cart can miss the morning dispatch. Once a
    // station has run, never give it another circuit or a second daily bill.
    private void RetryWorkshopPower()
    {
        foreach(var station in State.Buildings.Values)
        {
            if(station.Kind!=BuildingKind.PowerStation || !station.Complete || station.Health<=0 ||
                station.Design is not {Paused:false} design || design.LastActive>=Day ||
                station.Factory is { AirPause:true } or { OperatorPause:true })continue;
            var n=State.Nations[station.Nation];
            if(!n.Research.Completed.Contains("electricity") || !OnDuty(station))continue;
            int capacity=ServiceCapacity(station);
            var work=_sites.Around(station.Position,GridReach(station)).Where(b=>b.Nation==n.Id &&
                b.Design!=null && KitchenSite(b) && FoodGridLoad(b) && !Connected(b) &&
                b.Position.DistanceTo(station.Position)<=GridReach(station))
                .OrderByDescending(b=>b.Design!.Priority).ThenByDescending(OnDuty).ThenBy(b=>b.Id).Take(capacity).ToArray();
            if(work.Length==0 || !BuyDistrictPower(n,station,capacity))continue;
            design.LastActive=Day;
            design.Operations++;
            design.Block="";
            foreach(var b in work){b.Design!.PoweredUntil=Day;b.Design.FedBy=station.Id;}
        }
    }
    private bool InFoodGrid(Building b)
    {
        foreach (var cell in _sites.NearbyCells(b.Position, GridRadius))
        foreach (var s in cell)
            if (s.Nation == b.Nation && s.Kind is BuildingKind.PowerStation or BuildingKind.Substation &&
                s.Complete && s.Health > 0 && s.Position.DistanceTo(b.Position) <= GridReach(s)) return true;
        return false;
    }

    private void RunLocalFoodIndustry(Nation n)
    {
        if(!HasAges || !n.Computer || !HasLocalInventories || CurrentAge(n.Id)<10 ||
            n.Administration.Paused || FoodPlan(n.Id) is not { Automation:true, Process:true })return;
        int id=n.Id;
        var plants=ReviewSites(id).Where(b=>b.Nation==id && b.Kind==BuildingKind.PowerStation && b.Complete &&
            b.Health>0 && !b.BlockAutomaticCrew && b.Design is not {Paused:true} && b.Factory is not
            ({ AirPause:true } or { OperatorPause:true })).ToArray();
        if(plants.Length==0)return;
        var stores=ReviewSites(id).Where(b=>b.Nation==id && b.Complete && b.Health>0 && !b.BlockAutomaticCrew).ToArray();
        var sites=stores.Where(b=>KitchenSite(b)&&Food.Workshops.TryGetValue(b.Id,out var w) &&
            w.Order==FoodOrder.Automatic && !w.PowerOff && InFoodGrid(b))
            .OrderByDescending(b=>Food.Workshops[b.Id].Installed.Count(AdvancedLine))
            .ThenByDescending(b=>Installed(Food.Workshops[b.Id],F.FertiliserPlant))
            .ThenByDescending(b=>DepotCapacity(b,Resource.Food)).ThenBy(b=>b.Id).ToArray();
        if(sites.Length==0)return;

        // Staff the generator and the best equipped depot before borrowing
        // haulers. Never take an assigned farmer, a sole operator or a soldier.
        bool Staff(Building site)
        {
            if(Workers(site.Id)>0 || StaffingLimit(site)==0)return false;
            foreach(var worker in IndustrialReliefCrew(n).OrderBy(c=>c.Workplace!=0)
                .ThenBy(c=>c.Position.DistanceTo(site.Position)))
            {
                if(!SameShore(worker.Position,site.Position) ||
                    TravelRoute(worker.Position,WorkPosition(site,worker),id).Count==0)continue;
                Release(worker);
                Assign(worker,site);
                return true;
            }
            return false;
        }
        if(FoodRisk(id)<5)return;
        foreach(var plant in plants)if(Staff(plant))break;
        foreach(var site in sites)
            if((FoodGridLoad(site)||Installed(Food.Workshops[site.Id],F.FertiliserPlant))&&Staff(site))break;
        if(!FoodPlan(id).Distribute)return;
        var trips=ReviewRoster(id).Where(c=>c.Nation==id && c.Freight!=null).Select(c=>c.Freight!).ToArray();
        if(trips.Count(t=>t.Workshop!=null)>=2)return;
        Citizen[]? crew=null;
        bool Schedule(Building to,Resource material,float target,K? kind=null,Building? surplus=null)
        {
            if(trips.Any(t=>t.Destination==to.Id && t.Material==material &&
                (kind==null || t.Workshop?.Ingredient==kind)))return false;
            float keep=surplus==null ? (kind==K.Seeds?1:0) : 6;
            var stock=kind is {} k ? FoodStock(id,to.Id,k) : LocalStock(to,material);
            if(stock>=target-.05f || kind!=null && FoodSpace(id,to.Id)<1 ||
                DepotCapacity(to,material)<=0)return false;
            foreach(var from in stores.Where(b=>b.Id!=to.Id && (surplus==null||b==surplus) && DepotCapacity(b,material)>0)
                .OrderBy(b=>b.Position.DistanceTo(to.Position)))
            {
                if(kind==null)keep=FactoryPickupReserve(from,material);
                if((kind is {} ingredient?FoodStock(id,from.Id,ingredient):FactoryStock(from,material))<=keep+.05f ||
                    !SameShore(from.Position,to.Position))continue;
                if(kind!=null && surplus==null && Food.Workshops.TryGetValue(from.Id,out var w) &&
                    (w.Order!=FoodOrder.Automatic || w.Installed.Any(AdvancedLine)&&CanProcessFood(id,from.Id,kind.Value)))continue;
                crew??=IndustrialReliefCrew(n).OrderBy(c=>c.Workplace!=0).ToArray();
                foreach(var worker in crew.OrderBy(c=>c.Workplace!=0).ThenBy(c=>c.Position.DistanceTo(from.Position)).Take(4))
                {
                    if(!SameShore(worker.Position,from.Position) ||
                        TravelRoute(worker.Position,Entrance(from,worker.Id),id).Count==0 ||
                        AssignFreight(id,[worker.Id],from.Id,to.Id,material,keep,target)==0)continue;
                    worker.Freight!.Workshop=new(kind);
                    return true;
                }
            }
            return false;
        }

        // A district station burns fuel and at higher capacities also
        // consumes tools. Its industrial factory recipe lists fuel only.
        foreach(var plant in plants)
        {
            var door=BuildingEntrance(plant);
            if(AvailableNearby(id,Resource.Fuel,door)<2 && Schedule(plant,Resource.Fuel,8))return;
            if(ServiceCapacity(plant)>=8 && AvailableNearby(id,Resource.Tools,door)<.5f &&
                Schedule(plant,Resource.Tools,3))return;
        }
        foreach(var site in sites)
        {
            var w=Food.Workshops[site.Id];
            var door=BuildingEntrance(site);
            if(w.Installed.Any(AdvancedLine) && FoodSpace(id,site.Id)<36 &&
                Food.Stores.TryGetValue(site.Id,out var pantry) &&
                !trips.Any(t=>t.Workshop!=null && t.Origin==site.Id))
            {
                // Farmhouses have small bins. Evacuate surplus inventory
                // before opening another batch, protecting fabrication inputs.
                var spare=pantry.Lots.Where(l=>l.Kind is not (K.HydroponicProduce or K.Algae or K.SyntheticProtein or
                    K.NutrientConcentrates or K.Seeds)).GroupBy(l=>l.Kind)
                    .Select(group=>(Kind:group.Key,Count:group.Sum(l=>l.Amount)))
                    .Where(s=>s.Count>10).OrderByDescending(s=>s.Count).FirstOrDefault();
                if(spare.Count>10)
                    foreach(var dest in stores.Where(s=>s!=site && KitchenSite(s) && FoodSpace(id,s.Id)>80 &&
                        Food.Workshops.TryGetValue(s.Id,out var sw) && !sw.Installed.Any(AdvancedLine))
                        .OrderBy(x=>x.Position.DistanceTo(site.Position)))
                        if(Schedule(dest,Resource.Food,FoodStock(id,dest.Id,spare.Kind)+24,spare.Kind,site))return;
            }
            if(AvailableNearby(id,Resource.Tools,door)<.5f && Schedule(site,Resource.Tools,3))return;
            if(Installed(w,F.FertiliserPlant) && AvailableNearby(id,Resource.Fuel,door)<.5f && Schedule(site,Resource.Fuel,3))return;
            if(FoodPlan(id).Build && FoodUnlocked(id,F.VerticalFarm) && !Installed(w,F.Fabricator) &&
                AvailableNearby(id,Resource.Steel,door)<10 && Schedule(site,Resource.Steel,18))return;
            bool Need(K k,float level,float target) => FoodStock(id,site.Id,k)<level &&
                Schedule(site,Resource.Food,target,k);
            if(Installed(w,F.Fabricator) && (Need(K.SyntheticProtein,4,12) ||
                Need(K.NutrientConcentrates,20,20) || Need(K.HydroponicProduce,20,20)))return;
            if(Installed(w,F.Bioreactor) && Need(K.Algae,12,12))return;
            if((Installed(w,F.VerticalFarm)||Installed(w,F.Cultures)||Installed(w,F.FertiliserPlant)) &&
                (Need(K.Seeds,2,5)||Need(K.Fertiliser,2,6)))return;
            if(Installed(w,F.FertiliserPlant) && FoodStock(id,site.Id,K.Fertiliser)<4 &&
                (Need(K.Compost,3,6)||Need(K.Manure,6,6)))return;
        }
    }
}
