using B=Sovereign.Core.BuildingKind;
using E=Sovereign.Core.NationEffect;
using F=Sovereign.Core.FoodKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void CulinaryBoard(Nation n,SeatBoard b)=>new Stewardship(this,n,b).Culinary();
    private void CulinaryDay(Nation n)=>new Stewardship(this,n,null).Culinary();

    // Extra quotas apply only to the licensed shoal. Normal protection,
    // safety floors, seasonal closures and individual work orders still apply.
    private int FishingRight(SeatState s,WildGroup group)
    {
        if(s.Read("shoal")!=group.Id)return group.Count;
        if(s.Read("closed")>Day)return 0;
        if(s.Read("due")==0)return group.Count;
        int used=s.Read("lastCatch")==Day?s.Read("today"):0;
        return Math.Max(0,Math.Min(s.Read("quota")-used,group.Count-Math.Max(2,group.Capacity/3)));
    }
    private void RegisterCatch(SeatState s,WildGroup group,int count)
    {
        if(s.Read("shoal")!=group.Id||s.Read("due")==0)return;
        if(s.Read("lastCatch")!=Day){s.Set("lastCatch",Day);s.Set("today",0);}
        s.Add("today",count);s.Add("landed",count);
    }

    private sealed partial class Stewardship
    {
        bool Booked=>R("due")>0;
        int Pantry=>sim.HasLocalInventories?Site("store")?.Id??sim.FoodStoreNear(n.Id,n.Capital):0;
        bool Ingredients(params F[] ingredients)
        {
            int depot=Pantry;
            if(depot<0||!Meals||n.Amount(Resource.Food)-ingredients.Length<
                Math.Max(sim.LockedReserve(n.Id),sim.Rules.Meal*4*Math.Max(1,s.Census.Adults)))return false;
            if(!sim.HasFood)return Surplus(ingredients.Length,4,Site("store"));
            // Each kind can pass its own check against the same unreserved pantry balance.
            // Reserve the complete edible bill together before any lot is drawn.
            if(depot>0&&sim.State.Buildings.TryGetValue(depot,out var store)&&
                sim.FactoryStock(store,Resource.Food)<ingredients.Count(x=>FoodCatalog.Get(x).Edible))return false;
            foreach(var item in ingredients.Distinct())
                if(sim.FoodStock(n.Id,depot,item)<ingredients.Count(x=>x==item))return false;
            return true;
        }
        void Cook(params F[] ingredients)
        {
            int depot=Pantry;
            if(!sim.HasFood){Pay(Resource.Food,ingredients.Length,Site("store"));return;}
            foreach(var item in ingredients)
            {
                float quantity=sim.TakeFood(n.Id,depot,item,1);
                if(FoodCatalog.Get(item).Edible)n.UsedToday[(int)Resource.Food]+=quantity;
            }
        }
        void Serve(IEnumerable<Citizen> guests,int happiness=3)
        {
            foreach(var person in guests){Thank(person,happiness);person.Hunger=Math.Max(0,person.Hunger-3);}
        }
        string Contents(params F[] ingredients)=>sim.HasFood?
            string.Join(" + ",ingredients.GroupBy(k=>k).Select(group=>$"{group.Count()} {FoodCatalog.Get(group.Key).Name}")):
            $"{ingredients.Length} food";
        void Kitchen(string title,string text,string award,bool achieved,string trouble,bool storage=true)
        {
            string stage=sim.HasAges?era switch{0=>"Hearth",1=>"Guild kitchens",2=>"Industrial kitchens",3=>"Cold chains",_=>"Precision kitchens"}:"Culinary council";
            string food=storage?(sim.HasLocalInventories?" · store #"+Pantry:" · national stores")+
                (sim.HasFood?" · named ingredients":" · classic food equivalents"):"";
            b!.Describe(title,$"{stage} · {SeasonNow} · pressure {R("stress")}/12 · deadline {(Booked?R("due").ToString():"none")}{food}\n"+text);
            b.Badge(award,achieved);
            if(Crisis)b.Warn(trouble+" Six pressure or more reduces trade by 8%.");
            if(!storage||!sim.HasLocalInventories)return;
            foreach(var depot in Sites().Where(x=>sim.DepotCapacity(x,Resource.Food)>0).Take(8))
                Choice("store"+depot.Id,"Source from "+depot.Kind+" #"+depot.Id,"Select the food depot for the next preparation.",0,0,
                    ()=>Set("store",depot.Id),Booked||Pantry==depot.Id?"Already selected or a service is running.":null);
        }
        void Remedy(string id,string title,string detail,Action? apply=null)
        {
            Choice(id,title,detail+" Clear six pressure.",2,Crisis?18:0,()=>{apply?.Invoke();Set("due",0);Risk(-6);},
                !Booked&&!Crisis?"No active commitment or failure.":null);
        }
        public void Culinary()
        {
            switch(s.Number)
            {
                case 442:Bakers();break;case 443:Coffee();break;case 444:Chefs();break;case 445:Milk();break;
                case 446:Fisherfolk();break;case 447:Spices();break;case 448:Tea();break;case 449:Cellar();break;
                case 450:FastFood();break;case 451:Dining();break;case 452:Vendors();break;case 453:MobileKitchen();break;
            }
            if(b!=null)
            {
                KitchenDecisions();
            }
        }
    }
}

public sealed partial class NationPolicy
{
    internal static void CulinaryEffects(SeatState s,Action<E,float> change)
    {
        int R(string key)=>s.Read(key);
        if(R("stress")>=6)change(E.Trade,-.08f);
        switch(s.Number)
        {
            case 442:change(E.Food,.02f*Math.Min(5,R("batches")));break;
            case 443:change(E.Trade,.025f*Math.Min(4,R("cafes")));break;
            case 444:change(E.Research,.035f*Math.Min(3,R("recipes")));break;
            case 445:change(E.Storage,.025f*Math.Min(4,R("dairies")));break;
            case 446:change(E.Foraging,.025f*Math.Min(4,R("hauls")));break;
            case 447:change(E.Trade,.02f*Math.Min(6,R("routes")));break;
            case 448:change(E.Happiness,Math.Min(4,R("sessions")));break;
            case 449:change(E.Influence,.02f*Math.Min(5,R("vintages")));break;
            case 450:change(E.Hauling,.015f*Math.Min(6,R("orders")));break;
            case 451:change(E.Influence,.03f*Math.Min(4,R("stars")));break;
            case 452:change(E.Trade,.02f*Math.Min(5,R("stalls")));break;
            case 453:change(E.Recovery,.025f*Math.Min(4,R("stops")));break;
        }
    }
}
