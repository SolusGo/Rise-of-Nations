namespace Sovereign.Core;

// A paid departure hires the chassis and maintenance crew for one trip.
// Only the manifest owns the load between collection and unloading.
public sealed class SurfaceTrip
{
    public int From {get;set;}
    public int To {get;set;}
    public string Service {get;set;}="";
    public int[] Riders {get;set;}=[];
    public Resource Material {get;set;}
    public float Load {get;set;}
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public List<FoodLot>? CargoLots {get;set;}
    public Point Position {get;set;}
    public List<Point> Route {get;set;}=[];
    public int Next {get;set;}
    public int Loading {get;set;}
    public bool Returning {get;set;}
    public bool Stranded {get;set;}
    public float Heading {get;set;}
    public int Revision {get;set;}
}
public sealed record SurfaceService(string Key,BuildingKind Source,BuildingKind Target,int Capacity,float Speed,
    int Gold,bool Powered=false,bool Road=true,bool Passenger=false,int Fuel=0);

public sealed partial class Simulation
{
    public static readonly SurfaceService[] Shuttles=[
        new("reed-boats",BuildingKind.TownHall,BuildingKind.TownHall,5,2,1,Road:false),
        new("message-runners",BuildingKind.TownHall,BuildingKind.TownHall,1,3,1,Road:false,Passenger:true),
        new("sledges",BuildingKind.Quarry,BuildingKind.TownHall,9,1.4f,1,Road:false),
        new("coach-roads",BuildingKind.TownHall,BuildingKind.TownHall,3,5,2,Passenger:true),
        new("electric-transit",BuildingKind.TownHall,BuildingKind.TownHall,8,8,2,true,Passenger:true),
        new("market-days",BuildingKind.Warehouse,BuildingKind.Warehouse,4,3,1),
        new("retail-chains",BuildingKind.Farmhouse,BuildingKind.Warehouse,7,5,1),
        new("autonomous-farms",BuildingKind.Farm,BuildingKind.Farmhouse,6,4,1,true,false),
        new("automated-ports",BuildingKind.Dock,BuildingKind.Warehouse,12,4,1,true,false),
        new("freight-brokers",BuildingKind.FreightStation,BuildingKind.Warehouse,8,4,1),
        new("intermodal-ports",BuildingKind.Dock,BuildingKind.FreightStation,24,5,2,Road:false),
        new("driverless-freight",BuildingKind.Warehouse,BuildingKind.Warehouse,16,7,2,true,Fuel:1),
        new("skybridges",BuildingKind.Warehouse,BuildingKind.Warehouse,32,11,4,true,Fuel:2)
    ];
    private static readonly Dictionary<string,SurfaceService> ByService=Shuttles.ToDictionary(x=>x.Key);
    private static bool ValidTransit(Nation n,GameState state,HashSet<int> manifest)
    {
        var trips=n.Knowledge!.Trips;
        return trips!=null&&trips.All(t=>t!=null&&t.Service!=null&&ByService.TryGetValue(t.Service,out var s)&&
            t.From>0&&t.To>0&&(t.From!=t.To||t.Returning||t.Service=="reed-boats")&&t.Riders!=null&&t.Riders.Length<=s.Capacity&&s.Passenger==(t.Riders.Length>0)&&
            t.Riders.All(id=>id>0&&manifest.Add(id)&&(!state.Citizens.TryGetValue(id,out var person)||
                person.Nation==n.Id&&person.Unit==null&&person.Embarked==-t.From))&&
            Enum.IsDefined(t.Material)&&t.Material!=Resource.Gold&&t.Load>=0&&t.Load<=s.Capacity&&
            (t.Service=="reed-boats" ? t.From==t.To && t.Route is {Count:2} && t.Material==Resource.Food &&
                !t.Returning && (t.Next==0?t.Load==0:t.Load==s.Capacity) :
                s.Passenger?t.Load==0:t.Load>0&&(state.World.LocalStores||s.Source==BuildingKind.Farm))&&
            (t.Service!="sledges"||t.Material==Resource.Stone)&&
            (s.Source!=BuildingKind.Farm||t.Material==Resource.Food)&&
            t.Loading>=0&&t.Next>=0&&t.Route is {Count:>0}&&t.Next<=t.Route.Count&&
            t.Route.All(p=>float.IsFinite(p.X+p.Y))&&float.IsFinite(t.Load+t.Position.X+t.Position.Y+t.Heading))&&
            trips.Select(t=>t.From).Distinct().Count()==trips.Count;
    }

    private bool TransitPower(Building b)=>Shuttles.Any(s=>s.Powered&&
        (s.Source==b.Kind||s.Passenger&&s.Target==b.Kind)&&State.Nations[b.Nation].Research.Completed.Contains(s.Key));
    private List<Point> RoadPath(Building from,Building to)
    {
        var open=new Queue<Building>();
        var previous=new Dictionary<int,Building?>();
        Point door=RoadApron(from),goal=RoadApron(to);
        foreach(var road in _sites.Around(door,2.05f).Where(b=>b.Nation==from.Nation&&b.Kind==BuildingKind.Road&&
            b.Complete&&b.Health>0&&b.Position.DistanceTo(door)<=2.05f).OrderBy(b=>b.Id))
        {
            previous.Add(road.Id,null);
            open.Enqueue(road);
        }
        while(open.TryDequeue(out var b))
        {
            if(b.Position.DistanceTo(goal)<=2.05f)
            {
                var route=new List<Point>{BuildingEntrance(to)};
                for(Building? r=b;r!=null;r=previous[r.Id])route.Add(r.Position);
                route.Reverse();
                return route;
            }
            foreach(var next in RoadNeighbors(b).Where(r=>r.Complete).OrderBy(r=>r.Id))
                if(previous.TryAdd(next.Id,b))open.Enqueue(next);
        }
        return [];
    }
    public IEnumerable<Citizen> GroundPassengers(Building from,int count)=>WaitingAt(from.Nation,from.Position,count)
        .Where(c=>c.Embarked==0&&SameShore(c.Position,from.Position));
    private static bool Terminal(Building b,int owner)=>b.Nation==owner&&b.Complete&&b.Health>0&&b.Design is {Paused:false};
    private bool TerminalCrew(Building b)=>OnDuty(b)||Rules.Buildings[b.Kind].Jobs==0&&Neighbours(b,15).Any(c=>c.Unit==null);

    public string? SendSurface(int owner,int source,int target,string service,Resource material=Resource.Food)
    {
        if(!HasAges||!ByService.TryGetValue(service,out var s)||(source==target)!=(service=="reed-boats")||!Enum.IsDefined(material)||material==Resource.Gold||
            !State.Buildings.TryGetValue(source,out var from)||!State.Buildings.TryGetValue(target,out var to)||
            from.Kind!=s.Source||to.Kind!=s.Target||!Terminal(from,owner)||!Terminal(to,owner))return "Choose two open domestic terminals";
        var n=State.Nations[owner];var k=Studies(owner);
        if(!HasService(n,service))return "Study "+AgeBook.Current.ById[service].Name;
        if(k.Trips.Any(t=>t.From==source)||from.Design!.DepartAfter>Day)return "No departure slot until the last service clears";
        if(service=="reed-boats")return StartFishing(n,from,s);
        if(service=="sledges"&&material!=Resource.Stone)return "Use sledges for quarry stone";
        bool harvest=from.Kind==BuildingKind.Farm;
        if(!harvest&&!s.Passenger&&!HasLocalInventories)return "Freight transfers need local inventories";
        if(service=="intermodal-ports"&&!PortConnection(to,material))
            return "Open a staffed domestic rail line with a scheduled train for this cargo";
        if((harvest||service=="retail-chains")&&material!=Resource.Food)return "Food deliveries only";
        if(s.Powered&&(!Connected(from)||s.Passenger&&!Connected(to)))return "Connect the departure site and any tram stops to power";
        if(!TerminalCrew(harvest?to:from)||s.Passenger&&!TerminalCrew(to))return "Assign terminal staff or bring a worker to an unstaffed stop";
        var start=BuildingEntrance(from);var end=BuildingEntrance(to);
        if(BlocksMovement(owner,start)||BlocksMovement(owner,end))return "Clear both terminal entrances before dispatch";
        if(!s.Road&&service!="message-runners"&&start.DistanceTo(end)>24)return "Requires a local terminal within 24 m";
        var route=s.Road?RoadPath(from,to):TravelRoute(start,end,owner);
        if(route.Count==0||route[^1].DistanceTo(end)>1||!SameShore(start,end))
            return s.Road?"Connect both entrances with a continuous road":"Clear a path to the receiving entrance";
        int[] people=s.Passenger?GroundPassengers(from,s.Capacity).Select(c=>c.Id).ToArray():[];
        if(s.Passenger&&people.Length==0)return "Bring idle workers within 10 m";
        var cost=new Dictionary<Resource,float>{{Resource.Gold,s.Gold}};
        if(s.Fuel>0)cost.Add(Resource.Fuel,s.Fuel);
        if(!CanPayNearby(owner,cost,start))return "Insufficient fare or local fuel";
        float load=0;
        if(!s.Passenger)
        {
            float available=harvest?from.CropStock:FactoryStock(from,material)-(material==Resource.Fuel?s.Fuel:0);
            if (HasFood && harvest) available = HarvestLot(from, available);
            load=Math.Min(s.Capacity,Math.Min(available,CargoSpace(to,material)));
            if(load<1)return "Need unreserved stock and room at the destination";
        }
        foreach(var (r,v) in cost)SpendNear(owner,r,v,start);
        List<FoodLot>? lots=null;
        if (HasFood && material == Resource.Food && load > 0)
            lots = harvest ? [new() { Kind=Food.Fields[from.Id].Crop, Amount=load, Origin=owner }]
                : PackFood(owner, source, load);
        if(harvest)from.CropStock-=load;
        else if(load>0)
        {
            from.Inventory![(int)material]-=load;
            TransferFromStores(owner,material,load);
        }
        foreach(int id in people)
        {
            var c=State.Citizens[id];Release(c);
            c.Embarked=-source;c.Activity=Activity.Resting;c.WorkOrder=WorkerOrder.Hold;c.Position=start;
        }
        k.Trips.Add(new(){From=source,To=target,Service=service,Position=start,Route=route,Riders=people,
            Material=material,Load=load,CargoLots=lots,Loading=Rules.TickRate*2,Revision=State.RoadRevision});
        from.Design.DepartAfter=Day+(service=="skybridges"?3:1);
        return null;
    }

    private string? StartFishing(Nation n,Building home,SurfaceService s)
    {
        if(BlocksMovement(n.Id,BuildingEntrance(home)))return "Clear the shore settlement entrance";
        if(!TerminalCrew(home))return "Bring a worker to the shore settlement";
        if(Berth(home.Position) is not Point berth)return "Requires a Town Hall on the shore";
        if(NavalBlockade(n.Id,berth))return "The fishing beach is under blockade";
        if(n.Amount(Resource.Gold)<s.Gold||FactoryFreeSpace(home,Resource.Food)<s.Capacity)
            return "Need a gold for the crew and space for five food";
        var fish = HasFood ? ReedShoal(n.Id,berth) : null;
        if (HasFood && fish == null) return "No visible, open shoal with five fish to spare";
        for(int i=0;i<16;i++)
        {
            Point shoal=fish?.Position ?? berth+Point.Polar(i*MathF.Tau/16,8);
            if(!Water.Open(shoal)||!Water.Clear(berth,shoal)||NavalBlockade(n.Id,shoal))continue;
            n.Spend(Resource.Gold,s.Gold);
            home.Design!.DepartAfter=Day+2;
            Studies(n.Id).Trips.Add(new(){From=home.Id,To=home.Id,Position=berth,Route=[shoal,berth],
                Service=s.Key,Material=Resource.Food,Loading=Rules.TickRate*2});
            return null;
        }
        return "No open fishing grounds near this shore";
    }

    // A catch exists only after the crew reaches the shoal. A blockade
    // can hold up landing, but it cannot produce another catch.
    private bool Fish(Nation n,SurfaceTrip t,SurfaceService s)
    {
        if(!State.Buildings.TryGetValue(t.From,out var home)||home.Nation!=n.Id||home.Health<=0)
        {
            Tell(n.Id,"Fishing crew dispersed after losing its home port.");
            return true;
        }
        if(t.Next<2)
        {
            var target=t.Route[t.Next];var diff=target-t.Position;
            if(!Water.Clear(t.Position,target))return true;
            float distance=s.Speed/Rules.TickRate;
            t.Position=diff.Length<=distance?target:t.Position+diff*(distance/diff.Length);
            t.Heading=MathF.Atan2(diff.X,diff.Y);
            if(t.Position==target&&++t.Next==1)
            {
                if (HasFood && !HarvestReeds(n.Id,target))
                {
                    Tell(n.Id,"Reed boat missed the shoal. No fish landed.");
                    return true;
                }
                t.Load=s.Capacity;
                if (HasFood) t.CargoLots = [new() { Kind=FoodKind.Fish, Amount=t.Load, Origin=n.Id }];
                t.Loading=Rules.TickRate*3;
            }
            return false;
        }
        if(!Terminal(home,n.Id)||BlocksMovement(n.Id,BuildingEntrance(home))||NavalBlockade(n.Id,t.Position)||FactoryFreeSpace(home,Resource.Food)<t.Load)
        {
            t.Stranded=true;t.Loading=Rules.TickRate;
            return false;
        }
        if (HasFood)
        {
            if (FoodSpace(n.Id,home.Id) < t.Load) { t.Stranded=true; t.Loading=Rules.TickRate; return false; }
            PutFood(n.Id,home.Id,FoodKind.Fish,t.Load,t.CargoLots?.FirstOrDefault()?.Freshness ?? 1);
            FoodPlan(n.Id).Landings++;
        }
        else if(HasLocalInventories)
        {
            home.Inventory??=new float[Nation.ResourceCount];
            home.Inventory[(int)Resource.Food]+=t.Load;
            n.Stock[(int)Resource.Food]+=t.Load;
            n.ProducedToday[(int)Resource.Food]+=t.Load;
        }
        else n.Store(Resource.Food,t.Load,Storage(n.Id,Resource.Food));
        home.Design!.LastActive=Day;
        Tell(n.Id,HasFood ? "Reed boat landed five fish for cooking." : "Reed boat landed five food at the shore.");
        return true;
    }

    private void Unseat(Nation n,SurfaceTrip t)
    {
        foreach(int id in t.Riders)
            if(State.Citizens.TryGetValue(id,out var c)&&c.Embarked==-t.From)
            {
                c.Embarked=0;c.Position=t.Position;c.Activity=Activity.Idle;c.NextAction=Time+1;
                if(t.Service=="message-runners"&&!t.Returning)
                {
                    var hall=State.Buildings[t.To];
                    int duration=HasService(n,"seals")?6:3;
                    hall.Design!.SignalUntil=Math.Max(hall.Design.SignalUntil,Day+duration);
                    foreach(var home in District(hall).Where(b=>b.Kind==BuildingKind.House))
                        home.Design!.NewsUntil=Math.Max(home.Design.NewsUntil,Day+duration);
                    Tell(n.Id,$"{c.PersonalName} delivered the dispatch. Extra watch and news for {duration} days.");
                }
                Record(HistoricalEventKind.Voyage,n.Id,id,c.PersonalName,t.Position,
                    t.Returning?"Service interrupted":"Arrived by "+AgeBook.Current.ById[t.Service].Name,t.To);
            }
    }

    private void RecoverLoad(Nation n,SurfaceTrip t)
    {
        t.Returning=true;
        if(t.Riders.Length>0){Unseat(n,t);return;}
        // Rescue crews may use footpaths. Keep stranded cargo out of stock
        // until a real route and accepting store become available.
        foreach(var b in State.Buildings.Values.Where(b=>Terminal(b,n.Id)&&
            (t.Service!="autonomous-farms"||b.Kind is BuildingKind.Farmhouse or BuildingKind.TownHall or BuildingKind.Granary or BuildingKind.Warehouse)&&
            CargoSpace(b,t.Material)>=t.Load)
            .OrderByDescending(b=>b.Id==t.From).ThenBy(b=>b.Position.DistanceTo(t.Position)).ThenBy(b=>b.Id))
        {
            var goal=BuildingEntrance(b);
            if(BlocksMovement(n.Id,goal))continue;
            var path=t.Position.DistanceTo(goal)<.5f?[goal]:TravelRoute(t.Position,goal,n.Id);
            if(path.Count==0||path[^1].DistanceTo(goal)>1)continue;
            t.To=b.Id;t.Route=path;t.Next=0;t.Stranded=false;t.Loading=Rules.TickRate;
            return;
        }
        if(!t.Stranded)Tell(n.Id,"Freight stranded. Reopen a route to a store with free space.");
        t.Stranded=true;
    }
    private void SurfaceTraffic()
    {
        foreach(var n in State.Nations)
        {
            var trips=Studies(n.Id).Trips;
            for(int i=trips.Count-1;i>=0;i--)
            {
                var t=trips[i];var s=ByService[t.Service];
                if(t.Loading>0){t.Loading--;continue;}
                if(t.Service=="reed-boats"){if(Fish(n,t,s))trips.RemoveAt(i);continue;}
                if(t.Stranded){if(Tick%Rules.TickRate==0)RecoverLoad(n,t);continue;}
                bool open=State.Buildings.TryGetValue(t.To,out var to)&&Terminal(to,n.Id);
                if(open&&!t.Returning&&s.Road&&t.Revision!=State.RoadRevision)
                {
                    t.Revision=State.RoadRevision;
                    open=t.Route.Skip(t.Next).SkipLast(1).All(p=>_sites.Around(p,1).Any(b=>b.Kind==BuildingKind.Road&&
                        b.Nation==n.Id&&b.Complete&&b.Health>0&&b.Position==p));
                }
                if(open&&t.Next<t.Route.Count)
                {
                    var dest=t.Route[t.Next];var diff=dest-t.Position;
                    float speed=t.Returning?2:s.Speed;
                    if(t.Service=="message-runners"&&HasService(n,"postal-roads")&&
                        _sites.Around(t.Position,2).Any(b=>b.Kind==BuildingKind.Road&&b.Nation==n.Id&&
                            b.Complete&&b.Health>0&&b.Position.DistanceTo(t.Position)<2))speed*=1.6f;
                    float distance=Math.Min(speed/Rules.TickRate,diff.Length);
                    var step=diff.Length<=distance?dest:t.Position+diff*(distance/diff.Length);
                    if(Terrain.Walkable(step)&&!BlocksMovement(n.Id,step))
                    {
                        t.Position=step;t.Heading=MathF.Atan2(diff.X,diff.Y);
                        if(step==dest)t.Next++;
                        foreach(int id in t.Riders)if(State.Citizens.TryGetValue(id,out var c))c.Position=t.Position;
                        continue;
                    }
                    open=false;
                }
                if(!open||t.Load>0&&CargoSpace(to!,t.Material)<t.Load)
                {
                    RecoverLoad(n,t);
                    if(t.Riders.Length==0)continue;
                    Tell(n.Id,"Route closed. Passengers disembarked at the last safe position.");
                }
                else if(t.Riders.Length!=0)Unseat(n,t);
                else
                {
                    if (HasFood && t.CargoLots is { Count: > 0 } food)
                    {
                        foreach (var lot in food)
                            CreditFood(n.Id,to!.Id,lot.Kind,lot.Amount,lot.Freshness,lot.Origin,s.Source==BuildingKind.Farm);
                    }
                    else if(HasLocalInventories)
                    {
                        to!.Inventory??=new float[Nation.ResourceCount];to.Inventory[(int)t.Material]+=t.Load;
                        n.Stock[(int)t.Material]+=t.Load;
                        if(s.Source==BuildingKind.Farm)n.ProducedToday[(int)t.Material]+=t.Load;
                    }
                    else n.Store(t.Material,t.Load,Storage(n.Id,t.Material));
                    to!.Design!.LastActive=Day;
                }
                trips.RemoveAt(i);
            }
        }
    }

    private static void TrackDemand(Building store,float food)
    {
        var d=store.Design!;
        // Ownership changes cannot expose the former owner's demand records.
        if(d.DemandOwner!=store.Nation+1)
        {
            d.DemandOwner=store.Nation+1;d.DemandDay=d.Samples=0;
            d.Drawn=d.MealTrend=0;
        }
        d.Drawn+=food;
    }

    private void ReportDemand(Building store)
    {
        TrackDemand(store,0);
        var d=store.Design!;
        if(d.DemandDay==Day)return;
        d.DemandDay=Day;
        d.Samples=Math.Min(6,d.Samples+1);
        d.MealTrend+=(d.Drawn-d.MealTrend)/d.Samples;
        d.Drawn=0;
    }

    public float ExpectedDraw(Building store)=>store.Design is {} d&&d.DemandOwner==store.Nation+1&&d.Samples>=2?d.MealTrend:0;

    private float RefillTarget(Nation owner,Building store)
    {
        if(!HasService(owner,"predictive-orders"))return 6;
        return Math.Clamp(ExpectedDraw(store)*3,6,30);
    }

    private float UnmetDemand(Nation n,Building store)
    {
        var inbound=Studies(n.Id).Trips.Where(t=>t.To==store.Id&&t.Material==Resource.Food&&!t.Stranded).Sum(t=>t.Load);
        return RefillTarget(n,store)-FactoryStock(store,Resource.Food)-inbound;
    }

    // A port can only feed an actual domestic service. It stages the load in
    // the platform inventory, where the existing timetable and fuel rules apply.
    private bool PortConnection(Building platform,Resource goods)
    {
        if(!OnDuty(platform))return false;
        return State.Trains.Values.Any(t=>t.Material==goods&&t.TreatyId==0&&t.Schedule?.Hold!=true&&
            State.Railways.TryGetValue(t.Line,out var line)&&line.From==platform.Id&&line.Nation==platform.Nation&&
            RailStation(line.Nation,line.To)&&DispatchTrack(line)!=null&&
            State.Buildings[line.To] is {Design:{Paused:false}} destination&&OnDuty(destination)&&
            FactoryFreeSpace(destination,goods)>0);
    }

    private void SurfaceDay(Nation n,Building[] sites)
    {
        if(HasLocalInventories)
            foreach(var b in sites.Where(b=>b.Kind is BuildingKind.Warehouse or BuildingKind.Farmhouse or BuildingKind.Dock))
                ReportDemand(b);
        if(n.Administration.Paused)return;
        if(n.Amount(Resource.Gold)>6&&HasService(n,"reed-boats"))
            foreach(var hall in sites.Where(b=>b.Kind==BuildingKind.TownHall&&
                (b.Design!.Dispatch||n.Computer&&n.Amount(Resource.Food)<Population(n.Id)*3)))
                if(SendSurface(n.Id,hall.Id,hall.Id,"reed-boats")==null)return;
        if(n.Amount(Resource.Gold)<24||n.MealCoverage<.95f)return;
        bool prioritise=HasService(n,"smart-dispatch");
        bool supervised=HasService(n,"machine-intelligence")&&sites.Any(b=>b.Kind==BuildingKind.ComputingCentre&&
            !b.Design!.Paused&&OnDuty(b)&&Connected(b));
        int slots=supervised?2:1;
        foreach(var s in Shuttles.Reverse())
        {
            if(!HasService(n,s.Key)||s.Key is "reed-boats" or "sledges"||s.Passenger||s.Source!=BuildingKind.Farm&&!HasLocalInventories)continue;
            foreach(var source in sites.Where(b=>b.Kind==s.Source&&(n.Computer||b.Design!.Dispatch)&&b.Design!.DepartAfter<=Day))
            {
                bool farm=s.Source==BuildingKind.Farm;
                float reserve=Math.Max(12,RefillTarget(n,source));
                if(!farm&&FactoryStock(source,Resource.Food)<s.Capacity+reserve||farm&&source.CropStock<s.Capacity)continue;
                // A receiving station may be an origin on another timetable.
                // Its broker must leave that reserve on the platform.
                if(s.Key=="freight-brokers"&&State.Trains.Values.Any(t=>t.Material==Resource.Food&&
                    State.Railways[t.Line].From==source.Id&&FactoryStock(source,Resource.Food)<s.Capacity+t.Reserve))continue;
                var candidates=sites.Where(b=>b.Kind==s.Target&&b.Id!=source.Id&&Terminal(b,n.Id)&&
                    (farm||UnmetDemand(n,b)>0))
                    .OrderByDescending(b=>prioritise&&!farm?UnmetDemand(n,b):0)
                    .ThenBy(b=>b.Position.DistanceTo(source.Position)).ThenBy(b=>b.Id);
                int search=source.Kind==BuildingKind.Dock&&HasService(n,"intermodal-ports")?9:
                    HasService(n,"freight-brokers")?6:3;
                foreach(var to in candidates.Take(search))
                {
                    if(SendSurface(n.Id,source.Id,to.Id,s.Key)!=null)continue;
                    if(--slots==0||n.Amount(Resource.Gold)<24)return;
                    break;
                }
            }
        }
    }
}
