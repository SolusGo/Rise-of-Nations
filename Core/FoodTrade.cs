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
    private sealed record Shipment(Citizen Porter, Building Source, Building Target,
        FoodContract Contract,float Freshness,float Days,float SeasonFactor);

    private float SeasonalFoodPrice(FoodDefinition d)
    {
        if(!State.World.Seasons || d.Group==FoodGroup.Materials)return 1;
        bool harvest=d.Group is FoodGroup.Wild or FoodGroup.Farm;
        float change=CurrentSeason switch
        {
            Season.Winter=>harvest?.24f:.12f,
            Season.Spring=>harvest?.08f:.04f,
            Season.Summer=>d.Life<=15?-.10f:0,
            _=>harvest?-.18f:-.06f
        };
        return 1+change*Math.Clamp(FoodRules.Seasons,0,2);
    }

    public string FoodQuote(int seller,int buyer,FoodKind kind,float quantity)
    {
        string? error=PlanShipment(seller,buyer,kind,quantity,false,out var offer);
        if(offer==null)return error!;
        var c=offer.Contract;
        string season=State.World.Seasons && FoodRules.Seasons>0 ?
            $"{CurrentSeason} {offer.SeasonFactor:0.##}×" : "No seasonal adjustment";
        return $"{c.Quantity*c.Price:0.00} gold on delivery · {c.Price:0.00} per unit · {season} · {offer.Freshness:P0} fresh · ~{offer.Days:0.0} days"+
            (error==null ? "" : $" · {error}");
    }

    // One seller and buyer, across several goods and progressively smaller
    // bids. No order is placed until every offer has been compared.
    private sealed class ImportQuotes(Citizen[] crew)
    {
        public readonly Citizen[] Crew = crew;
        public Building[]? Sources, Targets;
    }

    private string? PlanShipment(int seller,int buyer,FoodKind kind,float quantity,bool gift,out Shipment? offer,
        ImportQuotes? quotes=null)
    {
        offer=null;
        if(!HasFood||!HasDiplomacy||!ValidParties(seller,buyer)||!KnowsNation(seller,buyer)||
            State.Nations[seller].AbsorbedBy!=null||State.Nations[buyer].AbsorbedBy!=null||
            MayFight(seller,buyer)||TradeRestricted(seller,buyer))
            return "Open peaceful trade relations first.";
        if(!float.IsFinite(quantity)||quantity<=0||!Enum.IsDefined(kind))return "Select a valid commodity and amount.";
        if(HasLocalInventories&&!CommercialPassage(seller,buyer))return "Negotiate freight passage first.";
        var from=State.Nations[seller];
        var to=State.Nations[buyer];
        var d=FoodCatalog.Get(kind);
        if(quantity>10/d.Weight)return $"A carrier can take at most {MathF.Floor(10/d.Weight)} whole units of {d.Name}.";
        if(FoodPlan(seller).Trade==FoodTrade.ExportBan||d.Edible&&from.Amount(Resource.Food)-quantity<FoodFloor(seller))
            return "The export policy protects this supply.";
        // The automatic search already rejected outstanding contracts to
        // this buyer, including those from other sellers.
        if(quotes==null&&State.Citizens.Values.Any(c=>c.Nation==seller&&c.Freight?.Contract?.Buyer==buyer))return "A shipment is already on its way.";
        var crew=quotes?.Crew??KitchenCandidates(from).ToArray();
        if(crew.Length==0)return "An idle carrier is required.";
        Building[] Depots(int owner)=>ReviewSites(owner).Where(b=>b.Nation==owner&&b.Complete&&
            b.Health>0&&DepotCapacity(b,Resource.Food)>0).OrderBy(b=>b.Position.DistanceTo(to.Capital)).ToArray();
        var destinations=quotes==null ? Depots(buyer) : (quotes.Targets??=Depots(buyer));
        var targets=destinations.Where(b=>FoodSpace(buyer,b.Id)>=quantity).ToArray();
        if(targets.Length==0)return "The destination needs more storage.";
        string problem="No single accessible store holds enough of that commodity.";
        float seasonal=SeasonalFoodPrice(d);
        var sources=quotes==null ? Depots(seller) : (quotes.Sources??=Depots(seller));
        foreach(var source in sources)
        {
            var (available,freshness)=InspectFood(seller,source.Id,kind);
            if(available<quantity)continue;
            var porter=crew.Where(c=>SameShore(c.Position,source.Position))
                .MinBy(c=>(c.Workplace!=0,c.Position.DistanceTo(source.Position)));
            var target=targets.FirstOrDefault(t=>SameShore(source.Position,t.Position));
            if(porter==null||target==null){problem="Use a sea supply agreement for islands.";continue;}
            float distance=source.Position.DistanceTo(target.Position);
            float days=distance/Rules.WalkingSpeed/Rules.SecondsPerDay*1.4f;
            float decay=ClimateDecay(seller)*(ColdChain(seller,source.Id)?.45f:1);
            if(d.Life>0 && d.Life*freshness<days*decay)
            {problem="Preserve this shipment before attempting a long journey.";continue;}
            float scarcity=d.Edible ? Math.Max(0,10-FoodRisk(buyer))*.025f : 0;
            float surplus=Math.Min(available-quantity,40)*.003f;
            float retail=d.Edible && target.Retail?.Conditions is {GrainPrice:>0} market ?
                Math.Clamp((market.GrainPrice-1.5f)*.12f,-.1f,.15f):0;
            float price=gift?0:d.Price*seasonal*(.6f+.4f*freshness)*(1+scarcity+retail-surplus+distance*d.Weight/500);
            if(offer!=null && offer.Contract.Price<=price)continue;
            offer=new(porter,source,target,new(buyer,kind,quantity,price,gift),freshness,days,seasonal);
            if(to.Amount(Resource.Gold)>=quantity*price)return null;
        }
        return offer==null?problem:"The buyer cannot afford this shipment.";
    }

    private string DispatchShipment(Shipment s)
    {
        if(s.Porter.Workplace!=0)Release(s.Porter);
        s.Porter.WorkOrder=WorkerOrder.Freight;
        s.Porter.Freight=new(){Origin=s.Source.Id,Destination=s.Target.Id,Material=Resource.Food,Contract=s.Contract};
        return s.Contract.Gift?"Carrier dispatched with food aid. No payment is due.":"Carrier dispatched. The buyer pays when the shipment arrives.";
    }

    public string SendFood(int seller,int buyer,FoodKind kind,float quantity,bool gift=false)
    {
        return PlanShipment(seller,buyer,kind,quantity,gift,out var offer) ?? DispatchShipment(offer!);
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
            Reconcile(store);
            c.CargoLots=DrawLots(store,contract.Quantity,kind);
            c.Cargo=c.CargoLots.Sum(l=>l.Amount);
            if(FoodCatalog.Get(kind).Edible)ChangeProjection(store,-c.Cargo);
            c.CargoKind=Resource.Food;
            c.CargoAlreadyCounted=true;
            order.Loaded=true;
            order.LoadedTick=Tick;
            c.Activity=Activity.Hauling;
            return;
        }
        if(c.CargoLots==null||FoodSpace(buyer,to.Id)<c.Cargo||State.Nations[buyer].Amount(Resource.Gold)<c.Cargo*contract.Price)
        {UnassignFreight(c,"No payment or storage at destination");return;}
        float total=c.Cargo;
        foreach(var lot in c.CargoLots)CreditFood(buyer,to.Id,lot.Kind,lot.Amount,lot.Freshness,lot.Origin,false);
        if(FoodCatalog.Get(contract.Kind).Edible)RecordMarketFreight(to,order,total,total);
        State.Nations[buyer].Spend(Resource.Gold,total*contract.Price);
        State.Nations[seller].Store(Resource.Gold,total*contract.Price,float.PositiveInfinity);
        FoodPlan(seller).Exports+=total;
        FoodPlan(buyer).Imports+=total;
        FoodNotice(State.Nations[buyer],$"{(contract.Gift?"Food aid":"Import")} · {total:0.#} {FoodCatalog.Get(contract.Kind).Name} from {State.Nations[seller].Name}");
        c.Cargo=0;c.CargoLots=null;c.CargoAlreadyCounted=false;
        Release(c);c.WorkOrder=WorkerOrder.Automatic;
    }

    public string RequestFoodImport(int buyer) => RequestFoodImport(buyer,null);

    private string RequestFoodImport(int buyer,List<Citizen>? carriers)
    {
        if(!HasFood||!HasDiplomacy||buyer<0||buyer>=State.Nations.Count)return "Open peaceful trade relations first.";
        IEnumerable<Citizen> incoming = carriers is null ? State.Citizens.Values : carriers;
        if(incoming.Any(c=>c.Freight?.Contract?.Buyer==buyer))
            return "Food is already on its way.";
        Shipment? best=null;
        float score=float.NegativeInfinity;
        foreach(var n in State.Nations.Where(n=>n.Computer&&n.Id!=buyer&&n.AbsorbedBy==null&&
            !n.Administration.Paused&&KnowsNation(buyer,n.Id)&&!MayFight(n.Id,buyer)&&FoodRisk(n.Id)>10))
        {
            float spare=n.Amount(Resource.Food)-Math.Max(FoodFloor(n.Id),Population(n.Id)*Rules.Meal*10);
            if(spare<1)continue;
            var crew=KitchenCandidates(n).ToArray();
            if(crew.Length==0 || HasLocalInventories&&!CommercialPassage(n.Id,buyer))continue;
            var quotes=new ImportQuotes(crew);
            // Group compatible lots at one depot. A rejected or unaffordable
            // offer should not conceal smaller loads or cheaper staples.
            var goods=Food.Stores.Values.Where(s=>s.Nation==n.Id).SelectMany(s=>s.Lots
                .Where(l=>FoodCatalog.Get(l.Kind).Edible).GroupBy(l=>l.Kind)
                .Select(g=>(Kind:g.Key,Stock:g.Sum(l=>l.Amount))))
                .GroupBy(p=>p.Kind).Select(g=>(Kind:g.Key,Stock:g.Max(p=>p.Stock)));
            foreach(var g in goods)
            {
                float amount=MathF.Floor(Math.Min(Math.Min(g.Stock,spare),8));
                while(amount>=1)
                {
                    if(PlanShipment(n.Id,buyer,g.Kind,amount,false,out var candidate,quotes)==null)
                    {
                        var bid=candidate!;
                        float rating=amount*bid.Freshness/(bid.Contract.Price*(1+bid.Days*.25f));
                        if(rating>score){score=rating;best=bid;}
                        break;
                    }
                    amount=MathF.Floor(amount/2);
                }
            }
        }
        if(best!=null)
        {
            string result=DispatchShipment(best);
            carriers?.Add(best.Porter);
            return result;
        }
        return "No nearby trade partner can supply a carrier and surplus food. Try a grain agreement.";
    }
}
