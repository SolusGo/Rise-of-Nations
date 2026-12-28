namespace Sovereign.Core;

// National stores use negative keys. A physical store uses the permanent building ID.
// Stock and Inventory remain projections in meal units for existing supply and price APIs.
public sealed partial class Simulation
{
    public bool HasFood => State.Food != null;
    public FoodWorld Food => State.Food!;
    public FoodSettings FoodRules => State.World.Food!;
    public FoodPolicy FoodPlan(int nation) => Food.Plans[nation];
    public bool KnowsFood(int nation,int age,string? technology=null) =>
        !HasAges ? age<=8 : CurrentAge(nation)>=age &&
        (technology==null || State.Nations[nation].Research.Completed.Contains(technology));

    private void InitFood()
    {
        if(State.World.Food is null or { Complexity:FoodComplexity.Classic })return;
        State.Food=new();
        foreach(var owner in State.Nations)
        {
            AddFoodPlan(owner);
            var hall=State.Buildings.Values.First(b=>b.Nation==owner.Id&&b.Kind==BuildingKind.TownHall);
            int site=HasLocalInventories?hall.Id:0;
            float original=owner.Amount(Resource.Food);
            var target=original*Math.Clamp(FoodRules.StartingFood,0,10);
            owner.Stock[0]=target;
            if(HasLocalInventories) hall.Inventory![0]=target;
            var store=GetPantry(owner.Id,site);
            if(store!=null)
            {
                Append(store,FoodKind.Provisions,target*.6f,1,owner.Id);
                Append(store,FoodKind.Nuts,target*.2f,1,owner.Id);
                Append(store,FoodKind.Roots,target*.2f,1,owner.Id);
            }
        }
        InitWild();
        InitHusbandry();
        InitIndustry();
    }

    private void AddFoodPlan(Nation n)
    {
        bool auto=n.Computer||FoodRules.Automatic;
        Food.Plans[n.Id]=new(){ Automation=auto, Build=auto, AutoAnnexes=auto, Hunt=auto, Forage=auto, Farm=auto,
            Fish=auto,Herd=auto,Process=auto,Preserve=auto,Distribute=auto,Military=auto, Focus=n.Computer?FoodFocus.Balanced:FoodRules.Focus };
    }

    private void RestoreFood(bool convert)
    {
        if(!HasFood)return; // Old saves do not silently acquire wildlife or ageing.
        if(State.World.Food==null)throw new InvalidDataException("Missing food rules");
        foreach(var n in State.Nations)if(!Food.Plans.ContainsKey(n.Id))AddFoodPlan(n);
        foreach(var pantry in Food.Stores.Values.ToArray())
        {
            if(pantry.Lots.Any(l=>!float.IsFinite(l.Amount)||l.Amount<0||l.Freshness is <=0 or >1||!Enum.IsDefined(l.Kind)))
                throw new InvalidDataException("Invalid food batch");
            if(!convert||pantry.Site!=0)continue;
            Food.Stores.Remove(-1-pantry.Nation);
            var depots=State.Buildings.Values.Where(b=>b.Nation==pantry.Nation&&b.Inventory!=null).OrderByDescending(b=>b.Inventory![0]).ToArray();
            foreach(var b in depots)
            {
                var store=GetPantry(pantry.Nation,b.Id)!;
                foreach(var l in DrawLots(pantry,b.Inventory![0],null))
                    Append(store,l.Kind,l.Amount,l.Freshness,l.Origin);
            }
            if(depots.Length>0)
                foreach(var l in pantry.Lots.Where(l=>!FoodCatalog.Get(l.Kind).Edible))
                    Append(GetPantry(pantry.Nation,depots[0].Id)!,l.Kind,l.Amount,l.Freshness,l.Origin);
        }
    }

    public int FoodStoreNear(int nation,Point p)
    {
        if(!HasLocalInventories)return 0;
        int chosen=-1;
        float nearest=float.PositiveInfinity;
        foreach(var site in DeliverySites(nation))
        {
            float distance=(site.Position-p).LengthSquared;
            if(distance>=nearest||DepotCapacity(site,Resource.Food)<=0||!SameShore(site.Position,p))continue;
            nearest=distance;
            chosen=site.Id;
        }
        return chosen;
    }

    private FoodStore? GetPantry(int nation,int site)
    {
        if(!HasFood)return null;
        if(!HasLocalInventories)site=0;
        else if(!State.Buildings.TryGetValue(site,out var b)||b.Nation!=nation||b.Health<=0||!b.Complete)return null;
        int id=site==0?-1-nation:site;
        if(!Food.Stores.TryGetValue(id,out var store))
            Food.Stores.Add(id,store=new(){Nation=nation,Site=site});
        store.Nation=nation;
        return store;
    }
    private static void Append(FoodStore s,FoodKind kind,float amount,float freshness,int origin)
    {
        if(amount<=0)return;
        var batch=s.Lots.FirstOrDefault(l=>l.Kind==kind&&l.Origin==origin&&Math.Abs(l.Freshness-freshness)<.045f);
        if(batch==null)s.Lots.Add(new(){Kind=kind,Amount=amount,Freshness=freshness,Origin=origin});
        else
        {
            batch.Freshness=(batch.Amount*batch.Freshness+amount*freshness)/(batch.Amount+amount);
            batch.Amount+=amount;
        }
        s.Bulk+=amount;
        if(FoodCatalog.Get(kind).Edible)s.Edible+=amount;
    }
    private static float Remaining(FoodLot l)=>l.Freshness*FoodCatalog.Get(l.Kind).Life;
    private static List<FoodLot> DrawLots(FoodStore store,float amount,FoodKind? kind,bool military=false)
    {
        List<FoodLot> result=[];
        if(amount<=0)return result;
        var eligible=store.Lots.Where(l=>kind!=null?l.Kind==kind:FoodCatalog.Get(l.Kind).Edible)
            .OrderByDescending(l=>military && FoodCatalog.Get(l.Kind).Military).ThenBy(Remaining).ToArray();
        foreach(var lot in eligible)
        {
            float moved=Math.Min(lot.Amount,amount);
            result.Add(new(){Kind=lot.Kind,Freshness=lot.Freshness,Amount=moved,Origin=lot.Origin});
            lot.Amount-=moved;
            store.Bulk=Math.Max(0,store.Bulk-moved);
            if(FoodCatalog.Get(lot.Kind).Edible)store.Edible=Math.Max(0,store.Edible-moved);
            amount-=moved;
            if(amount<=0)break;
        }
        store.Lots.RemoveAll(l=>l.Amount<=0);
        return result;
    }
    // Adopt legacy debits (meals, wages, construction) exactly once, before a
    // typed operation can reserve or spend them again. No second pool of food.
    private void Reconcile(FoodStore store,bool meals=false)
    {
        float actual=store.Site==0?State.Nations[store.Nation].Amount(Resource.Food):LocalStock(State.Buildings[store.Site],Resource.Food);
        float difference=actual-store.Edible;
        if(difference>.0001f)Append(store,FoodKind.Provisions,difference,1,store.Nation);
        if(difference<-.0001f)
            foreach(var portion in DrawLots(store,-difference,null))
                if(meals)FoodPlan(store.Nation).Served|=FoodCatalog.Get(portion.Kind).Diet;
    }
    private void ChangeProjection(FoodStore s,float delta)
    {
        if(s.Site!=0)
        {
            var b=State.Buildings[s.Site];
            b.Inventory??=new float[Nation.ResourceCount];
            b.Inventory[0]=Math.Max(0,b.Inventory[0]+delta);
        }
        var owner=State.Nations[s.Nation];
        owner.Stock[0]=Math.Max(0,owner.Stock[0]+delta);
    }
    private float FreeSpace(FoodStore s)
    {
        float cap=s.Site==0?Storage(s.Nation,Resource.Food):DepotCapacity(State.Buildings[s.Site],Resource.Food);
        return Math.Max(0,cap-s.Bulk);
    }
    public float FoodSpace(int nation,int store)
    {
        // Reading capacity (including UI previews) must never create or debit a batch.
        if(!HasFood)return 0;
        bool local=HasLocalInventories;
        var owner=State.Nations[nation];
        float capacity,edible;
        if(local)
        {
            if(!State.Buildings.TryGetValue(store,out var b)||b.Nation!=nation||!b.Complete||b.Health<=0)return 0;
            capacity=DepotCapacity(b,Resource.Food);
            if(capacity<=0)return 0;
            edible=LocalStock(b,Resource.Food);
        }
        else {capacity=Storage(nation,Resource.Food);edible=owner.Amount(Resource.Food);}
        var pantry=Food.Stores.GetValueOrDefault(local?store:-1-nation);
        return Math.Max(0,capacity-edible-(pantry==null?0:Math.Max(0,pantry.Bulk-pantry.Edible)));
    }
    // UI queries must not reconcile a campaign early. Project any pending
    // generic debit on a private copy, in the same expiry order as a real draw.
    private (float Amount,float Freshness) InspectFood(int nation,int site,FoodKind kind)
    {
        if(!HasFood)return default;
        if(!HasLocalInventories)site=0;
        else if(!State.Buildings.TryGetValue(site,out var b)||b.Nation!=nation||!b.Complete||b.Health<=0)return default;
        var pantry=Food.Stores.GetValueOrDefault(site==0?-1-nation:site);
        bool edible=FoodCatalog.Get(kind).Edible;
        float actual=edible?(site==0?State.Nations[nation].Amount(Resource.Food):
            LocalStock(State.Buildings[site],Resource.Food)):0;
        float delta=edible?actual-(pantry?.Edible??0):0;
        float amount=kind==FoodKind.Provisions && delta>.0001f?delta:0;
        float freshness=1;
        if(pantry!=null)
        {
            if(delta<-.0001f)
            {
                var copy=new FoodStore{Nation=nation,Site=site,Edible=pantry.Edible,Bulk=pantry.Bulk};
                foreach(var l in pantry.Lots)
                    copy.Lots.Add(new(){Kind=l.Kind,Amount=l.Amount,Origin=l.Origin,Freshness=l.Freshness});
                DrawLots(copy,-delta,null);
                pantry=copy;
            }
            foreach(var lot in pantry.Lots)
            {
                if(lot.Kind!=kind)continue;
                amount+=lot.Amount;
                freshness=Math.Min(freshness,lot.Freshness);
            }
        }
        if(site!=0&&edible)amount=Math.Min(amount,Math.Max(0,actual-ReservedAt(site,Resource.Food)));
        return (amount,amount>0?freshness:0);
    }
    public float FoodStock(int nation,int store,FoodKind kind)=>InspectFood(nation,store,kind).Amount;
    public float FoodFreshness(int nation,int store,FoodKind kind)=>InspectFood(nation,store,kind).Freshness;
    public float PutFood(int nation,int store,FoodKind kind,float amount,float freshness=1) =>
        CreditFood(nation,store,kind,amount,freshness,nation,true);
    private float CreditFood(int nation,int store,FoodKind kind,float amount,float freshness,int source,bool production)
    {
        if(!float.IsFinite(amount)||amount<=0||freshness<=0||!float.IsFinite(freshness))return 0;
        var s=GetPantry(nation,store);
        if(s==null)return 0;
        Reconcile(s);
        float deposit=Math.Min(amount,FreeSpace(s));
        if(deposit<=0)return 0;
        Append(s,kind,deposit,Math.Min(1,freshness),source);
        if(FoodCatalog.Get(kind).Edible)
        {
            ChangeProjection(s,deposit);
            if(production)State.Nations[nation].ProducedToday[0]+=deposit;
        }
        return deposit;
    }
    public float TakeFood(int nation,int store,FoodKind kind,float amount)
    {
        if(!float.IsFinite(amount)||amount<=0)return 0;
        var s=GetPantry(nation,store);
        if(s==null)return 0;
        Reconcile(s);
        bool edible=FoodCatalog.Get(kind).Edible;
        if(edible && s.Site!=0)amount=Math.Min(amount,Math.Max(0,s.Edible-ReservedAt(s.Site,Resource.Food)));
        float taken=DrawLots(s,amount,kind).Sum(l=>l.Amount);
        if(edible)ChangeProjection(s,-taken);
        return taken;
    }

    private List<FoodLot> PackFood(int nation,int site,float amount,bool military=false)
    {
        var s=GetPantry(nation,site);
        if(s==null)return [];
        Reconcile(s);
        return DrawLots(s,amount,null,military);
    }
    private float DepositHarvest(Citizen c,Building store)
    {
        if(c.CargoLots is { Count:>0 } lots)
        {
            float unloaded=0;
            foreach(var l in lots)
            {
                float accepted=CreditFood(c.Nation,store.Id,l.Kind,Math.Min(l.Amount,c.Cargo-unloaded),l.Freshness,l.Origin,false);
                l.Amount-=accepted;
                unloaded+=accepted;
                if(l.Amount>0)break;
            }
            lots.RemoveAll(l=>l.Amount<=0);
            if(lots.Count==0)c.CargoLots=null;
            return unloaded;
        }
        return CreditFood(c.Nation,store.Id,c.FoodLoad??FoodKind.Berries,c.Cargo,c.FoodFreshness>0?c.FoodFreshness:1,c.Nation,!c.CargoAlreadyCounted);
    }
}
