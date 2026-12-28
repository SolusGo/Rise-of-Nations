namespace Sovereign.Core;

public sealed class StockDrive
{
    public int Seller { get; set; }
    public int Buyer { get; set; }
    public int Origin { get; set; }
    public int Destination { get; set; }
    public int Target { get; set; }
    public StockKind Species { get; set; }
    public int Count { get; set; }
    public float Health { get; set; }
    public float Price { get; set; }
    public Point Position { get; set; }
    public List<Point> Route { get; set; } = [];
    public int Next { get; set; }
    public bool Returning { get; set; }
    public int StrandedSince { get; set; }
}

public sealed partial class Simulation
{
    // Until handoff the animals belong to the sender. Reserve the space at
    // both ends so a birth, capture or concurrent sale cannot strand them.
    private int ReservedStalls(int pen)
    {
        foreach(var drive in Food.Drives)
            if(drive.Origin==pen || drive.Target==pen) return drive.Count;
        return 0;
    }

    private bool StockPassage(int seller,int buyer) => seller==buyer ||
        KnowsNation(seller,buyer) && KnowsNation(buyer,seller) && !MayFight(seller,buyer) &&
        !TradeRestricted(seller,buyer) && (!HasLocalInventories || CommercialPassage(seller,buyer)) &&
        FoodPlan(seller).Trade!=FoodTrade.ExportBan;

    public bool RecallStock(int nation,int origin)
    {
        if(!HasFood || Food.Drives.FirstOrDefault(d=>d.Origin==origin && !d.Returning &&
            (d.Seller==nation || d.Buyer==nation)) is not {} drive) return false;
        TurnStockBack(drive);
        return true;
    }

    private void TurnStockBack(StockDrive drive)
    {
        drive.Returning=true;
        drive.Target=drive.Origin;
        drive.Next=0;
        drive.Route.Clear();
        string news=$"{drive.Species} from pasture #{drive.Origin} turned back. No payment taken.";
        Tell(drive.Seller,news);
        if(drive.Seller!=drive.Buyer)Tell(drive.Buyer,news);
    }

    private bool PenCanReceive(StockDrive drive,int id,int owner) =>
        State.Buildings.TryGetValue(id,out var pen) && pen.Health>0 && pen.Complete &&
        pen.Kind==BuildingKind.Pasture && pen.Nation==owner &&
        Food.Herds.TryGetValue(id,out var h) && h.Nation==owner && h.Species==drive.Species &&
        h.Count+drive.Count<=h.Housing && h.Taming==0 && h.Guide==0;

    private void RouteStock(StockDrive drive)
    {
        int n=drive.Seller;
        drive.Next=0;
        if(!drive.Returning)
        {
            drive.Route=TravelRoute(drive.Position,BuildingEntrance(State.Buildings[drive.Target]),n);
            if(drive.Route.Count>0)return;
            TurnStockBack(drive);
        }
        // A razed pen or locked gate may cut the ordinary return route.
        foreach(int pen in Food.Herds.Keys.Where(id=>PenCanReceive(drive,id,n) &&
            (id==drive.Origin || id==drive.Target || ReservedStalls(id)==0))
            .OrderByDescending(id=>id==drive.Origin).ThenBy(id=>drive.Position.DistanceTo(State.Buildings[id].Position)))
        {
            var path=TravelRoute(drive.Position,BuildingEntrance(State.Buildings[pen]),n);
            if(path.Count==0)continue;
            drive.Route=path;
            drive.Target=pen;
            drive.StrandedSince=0;
            return;
        }
        drive.Route.Clear();
        if(drive.StrandedSince==0)
        {
            drive.StrandedSince=Day;
            Tell(n,$"Stranded {drive.Species}. Reopen a path to a compatible pasture within four days.");
        }
    }

    private void MoveStockDrives()
    {
        for(int i=Food.Drives.Count-1;i>=0;i--)
        {
            var d=Food.Drives[i];
            if(!d.Returning && (!PenCanReceive(d,d.Destination,d.Buyer) ||
                State.Nations[d.Buyer].Amount(Resource.Gold)<d.Price || !StockPassage(d.Seller,d.Buyer)))
                TurnStockBack(d);
            if(d.StrandedSince!=0 && Tick%Rules.TickRate!=0)continue;
            var barrier=TravelBarrier(d.Seller);
            if(d.Next>=d.Route.Count || d.Returning && !PenCanReceive(d,d.Target,d.Seller) ||
                !Navigation.Clear(d.Position,d.Route[d.Next],barrier)) RouteStock(d);
            if(d.Route.Count==0)
            {
                if(Day>=d.StrandedSince+4)
                {
                    Tell(d.Seller,$"Lost {d.Count} stranded {d.Species}, unable to reach shelter. No payment taken.");
                    FoodPlan(d.Seller).WildLosses+=d.Count;
                    Food.Drives.RemoveAt(i);
                }
                continue;
            }
            float walk=Rules.WalkingSpeed*.57f*Paving.SpeedAt(d.Position)/Rules.TickRate;
            while(d.Next<d.Route.Count && walk>0)
            {
                var goal=d.Route[d.Next];
                if(!Navigation.Clear(d.Position,goal,barrier)){d.Route.Clear();break;}
                float left=d.Position.DistanceTo(goal);
                if(left>walk)
                {
                    d.Position=Point.Lerp(d.Position,goal,walk/left);
                    break;
                }
                walk-=left;
                d.Position=goal;
                d.Next++;
            }
            if(d.Route.Count==0 || d.Next<d.Route.Count)continue;
            var herd=Food.Herds[d.Target];
            herd.Health=herd.Count==0?d.Health:(herd.Count*herd.Health+d.Count*d.Health)/(herd.Count+d.Count);
            herd.Adults+=d.Count;
            if(!d.Returning && d.Price>0)
            {
                State.Nations[d.Buyer].Spend(Resource.Gold,d.Price);
                State.Nations[d.Seller].Store(Resource.Gold,d.Price,float.PositiveInfinity);
            }
            Tell(herd.Nation,$"{d.Count} {d.Species} arrived at pasture #{d.Target}.");
            if(!d.Returning && d.Buyer!=d.Seller)
                Tell(d.Seller,$"{d.Species} delivered to pasture #{d.Target} for {d.Price:0} gold.");
            Food.Drives.RemoveAt(i);
        }
    }
}
