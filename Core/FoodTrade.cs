namespace Sovereign.Core;

public sealed record FoodContract(int Buyer,FoodKind Kind,float Quantity,float Price,bool Gift);
public sealed partial class Simulation
{
    public float FoodFloor(int id)
    {
        var p=FoodPlan(id);
        float daily=Population(id)*Rules.Meal;
        return p.Trade switch { FoodTrade.Free=>0,FoodTrade.ExportBan=>float.MaxValue,
            FoodTrade.Protect=>daily*p.ReserveDays, _=>daily*Math.Max(5,p.EmergencyDays) };
    }
    public string SendFood(int seller,int buyer,FoodKind kind,float quantity,bool gift=false)
    {
        if(!HasFood||!HasDiplomacy||buyer==seller||MayFight(seller,buyer)||TradeRestricted(seller,buyer))
            return "Open peaceful trade relations first.";
        if(!float.IsFinite(quantity)||quantity<=0)return "Select a valid amount.";
        if(HasLocalInventories&&!CommercialPassage(seller,buyer))return "Negotiate freight passage first.";
        var from=State.Nations[seller];
        var to=State.Nations[buyer];
        var d=FoodCatalog.Get(kind);
        if(quantity>10/d.Weight)return $"A carrier can take at most {MathF.Floor(10/d.Weight)} whole units of {d.Name}.";
        if(FoodPlan(seller).Trade==FoodTrade.ExportBan||d.Edible&&from.Amount(Resource.Food)-quantity<FoodFloor(seller))
            return "The export policy protects this supply.";
        var source=State.Buildings.Values.Where(b=>b.Nation==seller&&b.Complete&&b.Health>0&&DepotCapacity(b,Resource.Food)>0&&
            FoodStock(seller,b.Id,kind)>=quantity).OrderBy(b=>b.Position.DistanceTo(to.Capital)).FirstOrDefault();
        if(source==null)return "No single accessible store holds enough of that commodity.";
        var target=State.Buildings.Values.Where(b=>b.Nation==buyer&&b.Complete&&b.Health>0&&DepotCapacity(b,Resource.Food)>0&&
            FoodSpace(buyer,b.Id)>=quantity).OrderBy(b=>b.Position.DistanceTo(to.Capital)).FirstOrDefault();
        if(target==null)return "The destination needs more storage.";
        float distance=source.Position.DistanceTo(target.Position);
        float freshness=FoodFreshness(seller,source.Id,kind);
        if(d.Life>0 && d.Life*freshness<distance/Rules.WalkingSpeed/Rules.SecondsPerDay*1.4f)
            return "Preserve this shipment before attempting a long journey.";
        float price=gift?0:d.Price*(.6f+.4f*freshness)*(1+distance*d.Weight/500+Math.Max(0,10-FoodRisk(buyer))*.025f);
        if(to.Amount(Resource.Gold)<quantity*price)return "The buyer cannot afford this shipment.";
        if(State.Citizens.Values.Any(c=>c.Nation==seller&&c.Freight?.Contract?.Buyer==buyer))return "A shipment is already on its way.";
        var porter=IdleWorkers(seller).Where(ReadyToBuild).Where(c=>c.Wild==null&&SameShore(c.Position,source.Position))
            .Skip(from.Administration.FreeWorkers).MinBy(c=>c.Position.DistanceTo(source.Position));
        if(porter==null||!SameShore(source.Position,target.Position))return "An idle carrier and land passage are required. Use a sea supply agreement for islands.";
        porter.WorkOrder=WorkerOrder.Freight;
        porter.Freight=new(){Origin=source.Id,Destination=target.Id,Material=Resource.Food,
            Contract=new(buyer,kind,quantity,price,gift)};
        return gift?"Carrier dispatched with food aid. No payment is due.":"Carrier dispatched. The buyer pays when the shipment arrives.";
    }

    private void DeliverContract(Citizen c,FreightOrder order,FoodContract contract)
    {
        int seller=c.Nation,buyer=contract.Buyer;
        if(!State.Buildings.TryGetValue(order.Origin,out var from)||!State.Buildings.TryGetValue(order.Destination,out var to)||
            from.Nation!=seller||to.Nation!=buyer||from.Health<=0||to.Health<=0||MayFight(seller,buyer)||
            TradeRestricted(seller,buyer)||HasLocalInventories&&!CommercialPassage(seller,buyer))
        { UnassignFreight(c,"Food route interrupted");return; }
        if(!ReachSupply(c,Entrance(order.Loaded?to:from,c.Id)))
        {
            if(c.RouteFailures>=3)UnassignFreight(c,"Food route blocked");
            return;
        }
        if(!order.Loaded)
        {
            var kind=contract.Kind;
            if(FoodStock(seller,from.Id,kind)<contract.Quantity||FoodPlan(seller).Trade==FoodTrade.ExportBan||
                FoodCatalog.Get(kind).Edible&&State.Nations[seller].Amount(Resource.Food)-contract.Quantity<FoodFloor(seller))
            {UnassignFreight(c,"Food is needed at home");return;}
            var store=GetPantry(seller,from.Id)!;
            c.CargoLots=DrawLots(store,contract.Quantity,kind);
            c.Cargo=c.CargoLots.Sum(l=>l.Amount);
            if(FoodCatalog.Get(kind).Edible)ChangeProjection(store,-c.Cargo);
            c.CargoKind=Resource.Food;
            c.CargoAlreadyCounted=true;
            order.Loaded=true;
            c.Activity=Activity.Hauling;
            return;
        }
        if(c.CargoLots==null||FoodSpace(buyer,to.Id)<c.Cargo||State.Nations[buyer].Amount(Resource.Gold)<c.Cargo*contract.Price)
        {UnassignFreight(c,"No payment or storage at destination");return;}
        float total=c.Cargo;
        foreach(var lot in c.CargoLots)CreditFood(buyer,to.Id,lot.Kind,lot.Amount,lot.Freshness,lot.Origin,false);
        State.Nations[buyer].Spend(Resource.Gold,total*contract.Price);
        State.Nations[seller].Store(Resource.Gold,total*contract.Price,float.PositiveInfinity);
        FoodPlan(seller).Exports+=total;
        FoodPlan(buyer).Imports+=total;
        FoodNotice(State.Nations[buyer],$"{(contract.Gift?"Food aid":"Import")} · {total:0.#} {FoodCatalog.Get(contract.Kind).Name} from {State.Nations[seller].Name}");
        c.Cargo=0;c.CargoLots=null;c.CargoAlreadyCounted=false;
        Release(c);c.WorkOrder=WorkerOrder.Automatic;
    }

    public string RequestFoodImport(int buyer)
    {
        foreach(var n in State.Nations.Where(n=>n.Computer&&n.Id!=buyer&&n.AbsorbedBy==null&&
            !MayFight(n.Id,buyer)&&FoodRisk(n.Id)>10).OrderBy(n=>n.Capital.DistanceTo(State.Nations[buyer].Capital)))
        {
            var goods=Food.Stores.Values.Where(s=>s.Nation==n.Id).SelectMany(s=>s.Lots)
                .Where(l=>l.Amount>=3&&FoodCatalog.Get(l.Kind).Edible).OrderByDescending(Remaining).FirstOrDefault();
            if(goods==null)continue;
            var result=SendFood(n.Id,buyer,goods.Kind,Math.Min(goods.Amount,8));
            if(result.StartsWith("Carrier dispatched"))return result;
        }
        return "No nearby trade partner can supply a carrier and surplus food. Try a grain agreement.";
    }
}
