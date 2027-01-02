namespace Sovereign.Core;

public enum WorkerOrder { Automatic, Hold, Gather, Build, Freight, Resupply, Workplace }
public readonly record struct GatherSource(Resource Resource, Point Position, float Radius, int Farm = 0)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int WildGroup { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int Ruin { get; init; }
}
public sealed record WorkerTask(Point Destination, GatherSource? Resource = null, int Construction = 0,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    int Workplace = 0,
    [property: System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    bool Repair = false)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public MarchIntent? March { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public FreightStop? Delivery { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool HireCarts { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int Ground { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public AfterBuild AfterBuilding { get; init; }
}
public enum GameCue { Wood, Stone, Food, Delivery, Construction, Infantry, Archer, Hammer, Discovery, NewAge, Launch,
    WildBow, Splash, Songbird, Howl, Hooves, Waterfowl, Lowing, Bleat, Growl, BeeHum, Whinny,
    WildSpear, WildRifle, WildDress, WildForage, WildNet, WildTrap,
    HenCluck, GooseHonk, DogBark, PigGrunt, GoatCall, DonkeyBray, CamelGrumble, LlamaHum,
    AlpacaChirp, StagCall, ElephantTrumpet, LionRoar, FoxYelp, BuffaloSnort, ReindeerClick, TigerChuff,
    OarStroke, TrawlerMotor }

public sealed partial class Simulation
{
    public event Action<GameCue, Point, int>? Sound;

    public bool CanOrder(Citizen citizen, int nation) => citizen.Nation == nation && citizen.Health > 0 &&
        citizen.Migration is not ({ Transport: > 0 } or { Weather: not null }) && citizen.Adult && citizen.Age < Rules.RetirementAge && citizen.Unit is null && !citizen.Reserved && citizen.Embarked == 0;

    public GatherSource? GatherAt(Point p, int nation)
    {
        if (At(p) is { Complete: true, Health: > 0 } farm && farm.Nation == nation && Rules.Buildings[farm.Kind].Crops > 0)
            return SourceForBuilding(farm);
        if (State.Ruins.Count != 0 && RuinAt(p) is { } ruin && SalvageSource(nation, ruin.Id) is { } salvage)
            return salvage;
        if (HasFood && WildAt(p,nation) is { } target) return target;
        if (TreeAt(p, 1.15f) is { } trunk)
            return trunk.Harvestable ? new GatherSource(Resource.Wood, trunk.Position, 10) : null;
        Deposit? match = null;
        float nearest = float.PositiveInfinity;
        foreach (var deposit in Terrain.Deposits)
        {
            float distance = deposit.Position.DistanceTo(p);
            if (distance <= deposit.Radius + 1 && distance / deposit.Radius < nearest)
            {
                match = deposit;
                nearest = distance / deposit.Radius;
            }
        }
        if (match is { Kind: DepositKind.Forest } grove && TimberIn(grove.Position, grove.Radius).Trees == 0) return null;
        return match is Deposit node ? new GatherSource(DepositResource(node.Kind), node.Position, node.Radius) : null;
    }

    public int QueueWorkerTask(int nation, IEnumerable<int> ids, WorkerTask task)
    {
        if (!WorkerTargetValid(nation, task)) return 0;
        int queued = 0;
        foreach (int id in ids.Distinct())
        {
            if (!State.Citizens.TryGetValue(id, out var person) || !CanOrder(person, nation) ||
                person.PendingTasks?.Count >= 8 || person.WorkOrder == WorkerOrder.Resupply ||
                person.WorkOrder == WorkerOrder.Freight && person.Freight?.FinishTrip != true ||
                person.Court != null || person.Migration != null || person.AgentMission != 0) continue;
            if (person.PendingTasks is not { Count: > 0 } && person.WorkOrder == WorkerOrder.Automatic && person.Cargo <= 0 &&
                !person.PausedWorkQueue && WorkerBlock(person, nation) == null)
            {
                queued += IssueTask(person, task);
                continue;
            }
            (person.PendingTasks ??= []).Add(task);
            queued++;
        }
        return queued;
    }

    private int IssueTask(Citizen person, WorkerTask task) => !WorkerTargetValid(person.Nation, task) ? 0 :
        task.March is { } order ? StartQueuedMarch(person, task.Destination, order) ? 1 : 0 :
        task.Delivery is { } shipment ? BeginDelivery(person, shipment, task.HireCarts) :
        task.Ground != 0 ? AssignGround(person.Nation, [person.Id], QueuedGround(person.Nation, task)!, preserveQueue:true).Accepted :
        task.Workplace != 0 || task.Construction != 0
        ? AssignWorkplace(person.Nation, [person.Id], task.Workplace != 0 ? task.Workplace : task.Construction,
            repair:task.Repair, preserveQueue:true, after:task.AfterBuilding).Accepted
        : OrderWorkers(person.Nation, [person.Id], task.Destination, task.Resource, preserveQueue: true);

    private bool AdvanceWorkerQueue(Citizen person)
    {
        if (person.PausedWorkQueue || person.PendingTasks is not { Count: > 0 } tasks ||
            person.Cargo > 0 || person.Wild?.Boat != null || person.Supply != null ||
            person.WorkOrder == WorkerOrder.Workplace && person.Activity is not (Activity.Working or Activity.Hauling or Activity.Idle) ||
            person.WorkOrder is WorkerOrder.Build or WorkerOrder.Freight or WorkerOrder.Resupply ||
            person.WorkOrder == WorkerOrder.Gather && person.Activity != Activity.Hauling) return false;
        var task = tasks[0];
        tasks.RemoveAt(0);
        if (tasks.Count == 0) person.PendingTasks = null;
        if (IssueTask(person, task) == 0 && task.Delivery == null)
            Tell(person.Nation, $"{person.PersonalName} could not start a queued task.");
        return true;
    }

    public int OrderWorkers(int nation, IEnumerable<int> ids, Point destination, GatherSource? source = null, bool preserveQueue = false)
        => SendToWork(nation,ids,destination,source,preserveQueue,null);

    public List<OrderReceipt> GatherOrders(int nation,IEnumerable<int> ids,GatherSource source,bool queue)
    {
        List<OrderReceipt> results=[];
        List<int> ready=[];
        var task=new WorkerTask(source.Position,source);
        bool valid=WorkerTargetValid(nation,task) && VisibilityAt(nation,source.Position)==Sight.Visible;
        foreach(int id in ids.Distinct())
        {
            if(!State.Citizens.TryGetValue(id,out var worker) || !CanOrder(worker,nation))
            {
                results.Add(new(id,source.Position,"Worker unavailable"));
                continue;
            }
            if(!valid) { results.Add(new(id,source.Position,"Resource no longer visible or available")); continue; }
            string? block=WorkerBlock(worker,nation);
            if(queue && (worker.PendingTasks is { Count:>0 } || worker.WorkOrder!=WorkerOrder.Automatic ||
                worker.PausedWorkQueue || block!=null))
            {
                int index=worker.PendingTasks?.Count??0;
                bool ok=InsertWorkerTask(nation,id,index,task);
                results.Add(new(id,source.Position,ok?null:index>=8?"Queue full":block??"Cannot queue this task",ok?index+1:0));
            }
            else if(block!=null) results.Add(new(id,source.Position,block));
            else ready.Add(id);
        }
        HashSet<int> assigned=[];
        if(ready.Count>0) SendToWork(nation,ready,source.Position,source,queue,assigned);
        foreach(int id in ready)
            results.Add(assigned.Contains(id)?new(id,State.Citizens[id].Destination):
                new(id,source.Position,"No route or collection restricted"));
        return results;
    }

    private Point WorkDestination(Citizen worker,int nation,Point destination,GatherSource? source)
    {
        int id=worker.Id;
        float spread = source is null ? 2.3f : Math.Min(4, source.Value.Radius * 0.65f);
        var target = destination + Point.Polar(id * 2.399963f, (1 + id % 7) / 7f * spread);
        if (source is GatherSource resource && target.DistanceTo(resource.Position) > resource.Radius)
            target = Point.Lerp(resource.Position, target, resource.Radius / target.DistanceTo(resource.Position) * 0.86f);
        return AccessiblePoint(nation, target, source is null ? 5.5f : 2.2f, worker.Position);
    }

    private int SendToWork(int nation,IEnumerable<int> ids,Point destination,GatherSource? source,bool preserveQueue,HashSet<int>? assigned)
    {
        if (HasFood && source is { WildGroup: > 0 } selected && WildById(selected.WildGroup) is { } wild)
        {
            if (!CanOrderWild(nation,wild)) return 0;
            destination = Recoverable(nation,wild) ? wild.KillSite : wild.Beach ?? wild.Position;
            source = selected with { Position = destination };
        }
        if (source is { Ruin: not 0 } request)
        {
            source = SalvageSource(nation, request.Ruin);
            if (source is null) return 0;
            destination = source.Value.Position;
        }
        int accepted = 0;
        foreach (int id in ids.Distinct())
        {
            if (!State.Citizens.TryGetValue(id, out var worker) || !CanOrder(worker, nation))
                continue;
            Point target;
            List<Point> route;
            int timber = 0;
            if (source is { Resource: Resource.Wood, Ruin: 0 } area)
            {
                var tree = ChooseTree(worker, area, area.Position, out route);
                if (tree == null) continue;
                target = tree.Position;
                timber = tree.Id;
            }
            else
            {
                target = WorkDestination(worker,nation,destination,source);
                route = TravelRoute(worker.Position, target, worker.Nation);
            }
            if (route.Count == 0)
                continue;
            BeginWorkOrder(worker, source is null ? WorkerOrder.Hold : WorkerOrder.Gather, preserveQueue);
            worker.TimberTarget = timber;
            worker.GatherTarget = source;
            worker.WorkPoint = target;
            FollowRoute(worker, target, route);
            worker.Activity = Activity.GoingToWork;
            assigned?.Add(id);
            accepted++;
        }
        if (accepted > 0) RefreshAssignments();
        return accepted;
    }

    public int OrderConstruction(int nation, IEnumerable<int> ids, int siteId, bool preserveQueue = false)
    {
        if (!State.Buildings.TryGetValue(siteId, out var site) || site.Nation != nation ||
            site.Health <= 0 || (!NeedsConstruction(site) && !IsRouteSegment(site.Kind)))
            return 0;
        var sites = IsRouteSegment(site.Kind) ? RoadRoute(site).Where(NeedsConstruction).ToArray() : new[] { site };
        bool Builds(Citizen c) => c.Workplace != 0 && (c.WorkOrder == WorkerOrder.Build ||
            State.Buildings.TryGetValue(c.Workplace, out var building) && !building.Complete);
        var filled = State.Citizens.Values.Where(c => Builds(c) && CanOrder(c, nation))
            .GroupBy(c => c.Workplace).ToDictionary(group => group.Key, group => group.Count());
        int assigned = 0;
        var candidates = ids.Distinct().Where(State.Citizens.ContainsKey).Select(id => State.Citizens[id])
            .Where(c => CanOrder(c, nation)).OrderBy(c => c.Position.DistanceTo(site.Position));
        foreach (var worker in candidates)
        {
            int previous = worker.Workplace;
            bool wasBuilder = Builds(worker);
            if (worker.WorkOrder == WorkerOrder.Build && sites.Any(project => project.Id == previous))
            {
                assigned++;
                continue;
            }
            foreach (var project in sites)
            {
                if ((!wasBuilder || previous != project.Id) && filled.GetValueOrDefault(project.Id) >=
                    (project.Complete ? Rules.Buildings[project.Kind].Builders : StaffingLimit(project)))
                    continue;
                if (!SendBuilder(worker, project))
                    continue;
                if (!preserveQueue) ClearWorkerQueue(worker);
                if (!wasBuilder || previous != project.Id)
                {
                    if (wasBuilder) filled[previous] = Math.Max(0, filled.GetValueOrDefault(previous) - 1);
                    filled[project.Id] = filled.GetValueOrDefault(project.Id) + 1;
                }
                assigned++;
                break;
            }
        }
        RefreshAssignments();
        return assigned;
    }

    private bool SendBuilder(Citizen worker, Building site)
    {
        var route = BuilderRoute(worker, site, out Point target);
        if (route.Count == 0)
            return false;
        Release(worker);
        worker.WorkOrder = WorkerOrder.Build;
        Assign(worker, site);
        worker.GatherTarget = null;
        FollowRoute(worker, target, route);
        worker.Activity = Activity.GoingToWork;
        return true;
    }

    public void ReleaseWorkers(int nation, IEnumerable<int> ids)
    {
        bool changed = false;
        foreach (int id in ids)
            if (State.Citizens.TryGetValue(id, out var worker) && CanOrder(worker, nation))
            {
                Release(worker);
                ClearWorkerQueue(worker);
                worker.WorkOrder = WorkerOrder.Automatic;
                worker.GatherTarget = null;
                changed = true;
            }
        if (changed) RefreshAssignments();
    }

    // Mineral positions are fixed. Farms and woodland use live stock.
    private readonly Dictionary<(Point, DepositKind), GatherSource> _gatherSources = [];

    private GatherSource? SourceForBuilding(Building building)
    {
        if (building.Kind == BuildingKind.LumberCamp)
            return new(Resource.Wood, building.Position, LoggingRange);
        if (Rules.Buildings[building.Kind].Crops > 0)
            return new(Resource.Food, building.Position, Rules.Buildings[building.Kind].Radius, building.Id);
        if (Rules.Buildings[building.Kind].Deposit is not DepositKind kind)
            return null;
        if(HasAges && building.Kind == BuildingKind.Quarry && !Terrain.NearDeposit(building.Position,kind))return null;
        var key = (building.Position, kind);
        if (_gatherSources.TryGetValue(key, out var cached)) return cached;
        return CacheGatherSource(building.Position, kind);
    }

    private GatherSource CacheGatherSource(Point position, DepositKind kind)
    {
        var deposit = Terrain.Deposits.Where(d => d.Kind == kind).MinBy(d => d.Position.DistanceTo(position));
        if (_gatherSources.Count >= 4096) _gatherSources.Clear();
        return _gatherSources[(position, kind)] = new GatherSource(DepositResource(kind), deposit.Position, deposit.Radius);
    }

    public static Resource DepositResource(DepositKind kind) => kind switch
    {
        DepositKind.Forest => Resource.Wood, DepositKind.Stone => Resource.Stone,
        DepositKind.Iron => Resource.Iron, _ => Resource.Food
    };

    private bool RoomForHarvest(Citizen worker, Resource resource, ref float load)
    {
        // Tiny openings in an otherwise full depot should not restart every
        // lumberjack. Give any previous load on its platform first claim.
        float partial = 0;
        foreach (var depot in DeliverySites(worker.Nation))
        {
            if (!AcceptsHarvest(depot, resource)) continue;
            if (!HasLocalInventories && !StorageSite(depot, resource)) continue;
            float room = HasLocalInventories ? DeliveryRoom(depot, resource)
                - (depot.WaitingHarvest?.GetValueOrDefault(resource) ?? 0) : load;
            if (room < load && (room <= Math.Max(partial, .001f) || !float.IsFinite(DeliveryCeiling(depot, resource))))
                continue;
            if (!SameShore(worker.Position, depot.Position) ||
                TravelRoute(worker.Position, Entrance(depot, worker.Id), worker.Nation).Count == 0) continue;
            if (room >= load) return true;
            partial = room;
        }
        // A deliberately small limit may be less than a single load.
        if (partial <= .001f) return false;
        load = partial;
        return true;
    }

    private void Harvest(Citizen worker, GatherSource source, Point target, float dt)
    {
        if (HasFood && source is { Resource: Resource.Food, Farm: 0, Ruin: 0 })
        {
            StartForager(worker,source);
            return;
        }
        if (worker.WorkOrder is WorkerOrder.Automatic or WorkerOrder.Workplace && !HasLocalInventories &&
            NationalStoreFull(worker.Nation, source.Resource))
        {
            worker.Activity = Activity.Idle;
            worker.NextAction = Time + 1.5f;
            return;
        }
        if (source.Ruin != 0)
        {
            if (SalvageSource(worker.Nation, source.Ruin) is not { } current)
            {
                Release(worker);
                worker.WorkOrder = WorkerOrder.Automatic;
                worker.GatherTarget = null;
                AdvanceWorkerQueue(worker);
                return;
            }
            source = current;
            worker.GatherTarget = current;
        }
        else if (source.Resource == Resource.Iron && MineWorkSuspended(worker.Nation, source.Position))
        {
            worker.Activity = Activity.Resting;
            worker.NextAction = Time + 2;
            return;
        }
        Building? field = null;
        if (source.Farm != 0 && !State.Buildings.TryGetValue(source.Farm, out field))
        {
            ReleaseWorkers(worker.Nation, [worker.Id]);
            return;
        }
        if (HasFood && field!=null)
        {
            if (field.Nation!=worker.Nation || field.Health<=0 || !field.Complete)
            {
                ReleaseWorkers(worker.Nation,[worker.Id]);
                return;
            }
            if (worker.WorkOrder==WorkerOrder.Gather && field.Kind==BuildingKind.Pasture && GuideLivestock(worker,field))
                return;
        }
        ForestTree? tree = null;
        if (source is { Resource: Resource.Wood, Ruin: 0 })
        {
            tree = ReachTree(worker, source, target);
            if (tree == null) return;
            target = tree.Position;
        }
        else target = AccessiblePoint(worker.Nation, target, 3.3f, worker.Position);
        if (worker.Position.DistanceTo(target) > 0.75f)
        {
            worker.Activity = Activity.GoingToWork;
            if (!Travel(worker, target))
                worker.NextAction = Time + 2;
            return;
        }
        worker.Activity = Activity.Gathering;
        worker.Worked += dt;
        if (worker.Worked < Rules.GatherSeconds)
            return;
        var resource = source.Resource;
        float rate = Rules.GatherLoads[resource] * (0.76f + worker.Happiness * 0.004f);
        rate *= Policy(worker.Nation).YieldFactor(resource, field is not null);
        if(resource==Resource.Wood && source.Ruin==0)
        {
            rate*=ManagedTimber(worker.Nation,tree!.Position);
            if(rate<=0){worker.NextAction=Time+1;worker.Worked=0;return;}
        }
        rate *= ResearchFactor(worker.Nation, resource == Resource.Food ? NationEffect.Food : NationEffect.Materials);
        if(HasAges&&source.Ruin==0&&resource is Resource.Stone or Resource.Iron)
        {
            var kind=resource==Resource.Stone?BuildingKind.Quarry:BuildingKind.IronMine;
            var depot=_sites.Around(source.Position,16).Where(b=>b.Nation==worker.Nation&&b.Kind==kind&&b.Complete&&
                b.Health>0&&b.Position.DistanceTo(source.Position)<=16&&SameShore(b.Position,source.Position))
                .OrderByDescending(b=>b.Design!.ToolUntil>Day).ThenBy(b=>b.Id).FirstOrDefault();
            if(depot!=null)rate*=ExtractionFactor(depot);
        }
        if (resource == Resource.Food)
            rate *= source.Farm > 0 ? 0.85f + Terrain.Fertility(source.Position) * 0.4f : 0.72f;
        if (field is not null)
        {
            rate *= LocalFactor(field, NationEffect.Food);
            if (field.Kind == BuildingKind.Farm && Rules.Buildings[BuildingKind.Windmill] is { ProcessingRange: > 0 } wind)
            {
                bool mill = _sites.Around(field.Position, wind.ProcessingRange).Any(site => site.Nation == field.Nation &&
                    site.Kind == BuildingKind.Windmill && site.Complete && site.Health > 0 && Workers(site.Id) > 0 &&
                    site.Position.DistanceTo(field.Position) <= wind.ProcessingRange);
                if (mill) rate *= 1 + wind.ProcessingBonus;
            }
            rate = Math.Min(rate, field.CropStock);
            if (HasFood) rate = HarvestLot(field, rate);
            if (rate < (HasFood ? .001f : .25f))
            {
                worker.NextAction = Time + 0.75f;
                return;
            }
        }
        if ((HasLocalInventories || _storageOrders.Contains(worker.Nation)) && worker.WorkOrder is WorkerOrder.Automatic or WorkerOrder.Workplace &&
            !RoomForHarvest(worker, resource, ref rate))
        {
            // Hold off on extraction until a compatible store can receive it.
            // No crops or raw materials have been taken at this point.
            worker.Worked = Rules.GatherSeconds;
            worker.Activity = Activity.Idle;
            worker.NextAction = Time + 1.5f;
            return;
        }
        if (field is not null)
        {
            field.CropStock -= rate;
            if (HasFood) LoadHarvest(worker, field, rate);
            if(HasAges&&field.Kind==BuildingKind.Farm)
            {
                var k=Studies(worker.Nation);
                if(k.ProductiveFarms.Count<20 && k.ProductiveFarms.Add(field.Id)&&k.ProductiveFarms.Count==20)
                    Inspire(worker.Nation,"Working farmland",.2f,"mechanised-farming","precision-agriculture");
                if(k.Directions[0]==1)
                {
                    float buffer=Math.Min(rate*.12f,Math.Max(0,24-k.SeedStores));
                    rate-=buffer;k.SeedStores+=buffer;
                    if(FoodDays(worker.Nation,Math.Max(1,Population(worker.Nation)))<3)
                    {float release=Math.Min(2,k.SeedStores);k.SeedStores-=release;rate+=release;}
                }
                if(k.Directions[0]==2&&Workers(field.Id)>=2)rate*=1.14f;
            }
            var nation = State.Nations[worker.Nation];
            if (!nation.Computer) nation.HarvestToday += rate;
        }
        if (tree != null && rate > 0)
        {
            // Commit only after the receiving-space check. A second cutter
            // must reselect if the first took the last load this tick.
            ChangeTree(tree, tree.Loads - 1);
            if (tree.Loads == 0) worker.TimberTarget = 0;
        }
        if (source.Ruin != 0) rate = LoadSalvage(worker, source, rate);
        if (rate > 0)
        {
            WorkedAs(worker, GatheringTrade(source, field), source.Farm);
            var office=State.Nations[worker.Nation].Seat;
            if(office.Number is 686 or 693 && worker.Workplace>0)
                RecordFieldTrial(office,worker.Workplace,worker.Id,resource,field?.Id??0);
        }
        worker.CargoKind = resource;
        worker.Cargo = rate;
        worker.CargoAlreadyCounted = false;
        worker.Worked = 0;
        Sound?.Invoke(resource switch
        {
            Resource.Wood => GameCue.Wood, Resource.Food => GameCue.Food, _ => GameCue.Stone
        }, worker.Position, worker.Nation);
        Deliver(worker);
    }
}
