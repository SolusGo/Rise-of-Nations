namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal bool CanWalkThroughPost(Citizen worker) =>
        RoomToStep(new Citizen { Id=-1, Nation=worker.Nation, Position=worker.Position+new Point(1,0) }, worker.Position);

    // Use actual sites, entrances, job slots and work loops. Only the fixture
    // construction and unlock steps are accelerated.
    internal Building WorkFixture(BuildingKind kind, int direction = 0, bool open = true)
    {
        Point center = State.Nations[0].Capital;
        Point spot = Enumerable.Range(0, 64).Select(i => center + Point.Polar((direction+i)*MathF.PI/16, i<32 ? 11 : 18))
            .First(p => Terrain.Walkable(p) && FootprintProblem(kind,p,Rules.Buildings[kind].Radius,null)==null);
        if (Rules.Buildings[kind].Technology is { } tech) State.Nations[0].Research.Completed.Add(tech);
        var b = AddBuilding(0,kind,spot,open ? 1 : 0);
        if (HasFood) RefreshWorkshops();
        RefreshAssignments();
        return b;
    }
}

internal static class WorkplaceChecks
{
    private static void Check(bool condition, string reason)
    {
        if (!condition) throw new InvalidOperationException("Workplace check · " + reason);
    }

    private static void Wait(Simulation s, Func<bool> done, string reason, int ticks = 720)
    {
        for (int i = 0; i < ticks && !done(); i++) s.Advance();
        Check(done(), reason);
    }

    private static Simulation Start(Balance rules, bool local = false)
    {
        var s = Simulation.New(rules,42,world:new(MapSize.Small,1, LocalStores:local,Ages:new(), Food:new(){Automatic=false}));
        s.SetAdministrationPause(0,true);
        s.FoodPlan(0).Hunt = s.FoodPlan(0).Forage = s.FoodPlan(0).Fish = false;
        return s;
    }

    internal static void Run(Balance rules)
    {
        // Exercise saves with a legitimate opening post. WorkFixture below
        // grants later-age technologies early to test the individual jobs.
        var opening=Start(rules);
        var hall=opening.State.Buildings.Values.First(b=>b.Kind==BuildingKind.TownHall);
        Check(opening.AppointLearner(0,building:hall.Id)==null,"No scholar at opening");
        int scholar=opening.Studies(0).Lead;
        Wait(opening,()=>opening.WorkingInside(hall)==1,"Opening scholar did not report for work");
        var loaded=Simulation.Load(rules,opening.Save());
        Check(loaded.IndoorWorkplace(loaded.State.Citizens[scholar])?.Id==hall.Id,"Lost indoor shift on load");
        var teacher=opening.State.Citizens[scholar];
        opening.Advance();
        Check(opening.CanWalkThroughPost(teacher),"Indoor staff blocked the street");
        opening.ReleaseWorkers(0,[scholar]);
        opening.Advance();
        Check(!opening.CanWalkThroughPost(teacher),"Worker failed to return to the street");
        foreach (bool local in new[]{false,true})
        {
            var s = Start(rules,local);
            int[] ids = s.IdleWorkers(0).Select(c => c.Id).ToArray();
            var camp = s.WorkFixture(BuildingKind.HuntingCamp);
            string before = s.Save();
            var inspect = s.AssignWorkplace(0,ids,camp.Id,preview:true);
            Check(inspect.Accepted == 2 && inspect.Eligible == ids.Length && inspect.Vacancies == 2 &&
                inspect.Role == "Hunter" && before == s.Save(),"Preview changed the game or miscounted vacancies. " + inspect.Summary);
            var first = s.AssignWorkplace(0,[ids[0]],camp.Id);
            Check(first.Accepted==1 && first.Staff==1 && first.Vacancies==1 && s.Workers(camp.Id)==1 && s.State.Citizens[ids[0]].Destination==first.Results[0].Destination,
                "Single assignment or destination mismatch");
            var batch = s.AssignWorkplace(0,ids.Skip(1),camp.Id);
            Check(batch.Accepted==1 && batch.Staff==2 && batch.Vacancies==0 && s.Workers(camp.Id)==2 && batch.Results.Where(d=>!d.Accepted)
                .All(d=>s.State.Citizens[d.Id].WorkOrder==WorkerOrder.Automatic && d.Reason.Contains("full")),"Partial success");
            var free = s.IdleWorkers(0).First();
            Check(s.AssignWorkplace(0,[free.Id],camp.Id).Accepted==0,"Camp overflow");
            var second = s.WorkFixture(BuildingKind.HuntingCamp,16);
            Check(s.AssignWorkplace(0,[free.Id],camp.Id,distribute:true).Accepted==1 && free.Workplace==second.Id,"Distribution");
            s.ReleaseWorkers(0,[free.Id]);
            second.MaximumWorkers=0;
            Check(s.AssignWorkplace(0,[free.Id],second.Id).Summary.Contains("zero"),"Maximum staff policy");
            free.Cargo = 2;
            Check(s.AssignWorkplace(0,[free.Id],camp.Id).Accepted==0 && !s.CancelWorkerTask(0,free.Id,true) && free.Cargo==2,
                "Cargo conservation");
            free.Cargo=0;
            var hunter = s.State.Citizens[ids[0]];
            s.ReconcileWorkforce(0);
            Wait(s,()=>hunter.Wild != null,"Manually posted hunter ignored a disabled automatic hunting policy");
            s.SetAdministrationPause(0,false);
            s.State.Nations[0].Administration.AllocateJobs=true;
            s.SetManualConstructionStaffing(0,true);
            var copy=Simulation.Load(rules,s.Save());
            for (int i=0;i<360;i++) { s.Advance(); copy.Advance(); }
            Check(s.Save()==copy.Save(),"Employment save diverged");
            Check(hunter.WorkOrder==WorkerOrder.Workplace && hunter.Workplace==camp.Id &&
                hunter.RestedDay>0 && s.Occupation(hunter)=="Hunter", "Eating, sleeping or automation stole a hunter");
            s.ReleaseWorkers(0,[hunter.Id]);
            Check(hunter.Workplace==0 && hunter.WorkOrder==WorkerOrder.Automatic,"Release to automation");
        }

        foreach(var kind in new[] { BuildingKind.GatheringCamp, BuildingKind.Farm, BuildingKind.Pasture,
            BuildingKind.LumberCamp, BuildingKind.Quarry, BuildingKind.IronMine, BuildingKind.Windmill,
            BuildingKind.Toolworks, BuildingKind.PowerStation, BuildingKind.Marketplace, BuildingKind.Barracks,
            BuildingKind.School, BuildingKind.ResearchInstitute, BuildingKind.Hospital, BuildingKind.Farmhouse,
            BuildingKind.House })
        {
            var s=Start(rules);
            var free=s.IdleWorkers(0).First();
            var site=s.WorkFixture(kind);
            if (kind == BuildingKind.Farmhouse)
            {
                Check(s.AssignWorkplace(0,[free.Id],site.Id).Accepted==0,"Invented a position in an unstaffed store");
                s.Food.Workshops[site.Id].Installed.Add(FoodFacility.DryingRack);
            }
            var result=s.AssignWorkplace(0,[free.Id],site.Id);
            Check(result.Accepted==1 && (kind==BuildingKind.House ? free.Home==site.Id && s.Residents(site.Id)==1 :
                free.Workplace==site.Id && free.WorkOrder==WorkerOrder.Workplace && free.Moving),result.Summary);
            if (kind==BuildingKind.Barracks) Check(!free.Reserved && site.Queue.Count==0,"Trainer was enlisted");
            Check(s.IndoorWorkplace(free)==null && s.WorkingInside(site)==0,"Entered before arrival");
            if (Simulation.IndoorJob(kind))
            {
                Wait(s,()=>s.IndoorWorkplace(free)==site,"Worker failed to enter "+kind);
                Check(s.WorkingInside(site)==1 && !free.Moving,"Indoor attendance "+kind);
                var health=site.Health;
                site.Health=0;
                Check(s.IndoorWorkplace(free)==null,"Ruined workplace retained staff");
                site.Health=health;
                free.Activity=Activity.GoingHome;
                Check(s.IndoorWorkplace(free)==null,"Homeward worker remained indoors");
                free.Activity=Activity.Working;
            }
            if (s.TeachingTier(site)>0)
            {
                Wait(s,()=>s.ResearchStaff(0,1)>0,"Research appointment never reached the classroom");
                Check(s.Studies(0).Lead==free.Id && s.Studies(0).Site==site.Id,"Lost scholar appointment");
            }
            if (kind==BuildingKind.Marketplace)
            {
                Wait(s,()=>free.Activity==Activity.Working,"No merchant");
                Check(s.IndoorWorkplace(free)==null,"Outdoor merchant disappeared");
            }
            if (Simulation.IndoorJob(kind))
            {
                s.ReleaseWorkers(0,[free.Id]);
                Check(s.IndoorWorkplace(free)==null && s.WorkingInside(site)==0,"Released worker left a lit workplace");
            }
        }

        var game=Start(rules);
        var person=game.IdleWorkers(0).First();
        var lodge=game.WorkFixture(BuildingKind.Marketplace,0,false);
        Check(game.AssignWorkplace(0,[person.Id],lodge.Id).Accepted==1 && person.WorkOrder==WorkerOrder.Build,"Construction");
        Wait(game,()=>lodge.Complete,"Construction never completed");
        lodge.Health*=.7f;
        string saved=game.Save();
        Check(game.AssignWorkplace(0,[person.Id],lodge.Id,preview:true,repair:true).Accepted==1 &&
            saved==game.Save(),"Repair preview spent resources");
        Check(game.AssignWorkplace(0,[person.Id],lodge.Id,repair:true).Accepted==1 &&
            lodge.Improvement?.Kind==ImprovementKind.Repair,"Repair not initiated");
        Wait(game,()=>lodge.Improvement==null,"Repair never completed");
        Check(lodge.Health>=game.MaxStructureHealth(lodge)-.01f,"Repair did not restore health");
        Check(game.AssignWorkplace(0,[person.Id],lodge.Id).Accepted==1,"Missing post after repair");
        Wait(game,()=>person.Activity==Activity.Working,"Merchant never worked");

        var s2=Start(rules);
        var fish=s2.Food.Wildlife.Where(g=>g.Role==WildRole.Fish && g.Beach!=null)
            .MinBy(g=>g.Beach!.Value.DistanceTo(s2.State.Nations[0].Capital))!;
        var span = new Point(12,12);
        var zone=s2.SetWildZone(0,WildRole.Fish,fish.Position-span,fish.Position+span);
        zone.Rank=1;
        zone.Site=fish.Beach;
        zone.Workers=1;
        var dockhands=s2.IdleWorkers(0).Select(c=>c.Id).ToArray();
        var visit=new WorkerTask(zone.Site!.Value){Ground=zone.Id};
        int hand=dockhands[0];
        var start=s2.State.Citizens[hand].Position;
        var queued=Simulation.Load(rules,s2.Save());
        Check(queued.InsertWorkerTask(0,hand,0,visit) && !queued.EditWorkerQueue(0,hand,0,0,start) &&
            !queued.InsertWorkerTask(0,hand,1,visit with {Ground=int.MaxValue}),"Invalid fishing post accepted");
        queued=Simulation.Load(rules,queued.Save());
        Check(queued.State.Citizens[hand].PendingTasks?.Single().Ground==zone.Id,"Queued ground lost on load");
        Wait(queued,()=>queued.State.Citizens[hand].ManualGround==zone.Id,"Queued fishing assignment never started");
        var crew=s2.AssignGround(0,dockhands,zone);
        Check(crew.Accepted==1 && s2.WorkGroundAt(0,zone.Site!.Value)==zone && s2.ZoneWorkers(0,zone)==1,crew.Summary);
        var fisher=s2.State.Citizens[crew.Results.First(d=>d.Accepted).Id];
        Check(s2.Occupation(fisher)=="Fisher","No fisher");
        Wait(s2,()=>fisher.Wild?.Role==WildRole.Fish,"Fishing post did not start a trip");
        Check(Simulation.Load(rules,s2.Save()).State.Citizens[fisher.Id].ManualGround==zone.Id,"Lost fishing post");

        var s3=Start(rules);
        var worker=s3.IdleWorkers(0).First();
        var post=s3.WorkFixture(BuildingKind.Barracks);
        Point a=worker.Position, b=s3.BuildingEntrance(post);
        Check(s3.OrderWorkers(0,[worker.Id],b)==1 &&
            s3.QueueWorkerTask(0,[worker.Id],new WorkerTask(a))==1 &&
            s3.QueueWorkerTask(0,[worker.Id],new WorkerTask(b))==1 &&
            s3.InsertWorkerTask(0,worker.Id,1,new WorkerTask(post.Position,Workplace:post.Id)) &&
            s3.PauseWorkerQueue(0,worker.Id,true),"Queue creation");
        Check(s3.EditWorkerQueue(0,worker.Id,0,0,b) && !s3.EditWorkerQueue(0,worker.Id,1,1,b) &&
            s3.EditWorkerQueue(0,worker.Id,1,0) && s3.EditWorkerQueue(0,worker.Id,1,-1) &&
            s3.EditWorkerQueue(0,worker.Id,1,-1),"Queue editing");
        var restore=Simulation.Load(rules,s3.Save());
        Check(restore.State.Citizens[worker.Id].PausedWorkQueue && restore.PauseWorkerQueue(0,worker.Id,false) &&
            restore.CancelWorkerTask(0,worker.Id) && restore.State.Citizens[worker.Id].Workplace==post.Id,
            "Queue resume and cancel");
        restore.State.Buildings.Remove(post.Id);
        var after=Simulation.Load(rules,restore.Save());
        Check(after.State.Citizens[worker.Id].Workplace==0 &&
            after.State.Citizens[worker.Id].WorkOrder!=WorkerOrder.Workplace,"Dangling employment");
        var returns=Start(rules);
        var merchant=returns.IdleWorkers(0).First();
        var markets=returns.WorkFixture(BuildingKind.Barracks);
        var project=returns.WorkFixture(BuildingKind.House,16,false);
        Check(returns.AssignWorkplace(0,[merchant.Id],markets.Id).Accepted==1 &&
            returns.AssignWorkplace(0,[merchant.Id],project.Id,after:AfterBuild.ReturnToWorkplace).Accepted==1 &&
            merchant.PreviousWorkplace==markets.Id && returns.Workers(markets.Id)==0,"Construction release and return preference");
        var rebuilt=Simulation.Load(rules,returns.Save());
        Wait(rebuilt,()=>rebuilt.State.Buildings[project.Id].Complete,"Alternate site unfinished");
        Check(rebuilt.State.Citizens[merchant.Id].Workplace==markets.Id &&
            rebuilt.ReturnToAutomation(0,[merchant.Id])[0].Accepted && rebuilt.Workers(markets.Id)==0,"Manual return or X release");
        var paid=Simulation.New(rules,42,world:new WorldSettings(LocalStores:true,Diplomacy:true));
        paid.SetAdministrationPause(0,true);
        var home=paid.State.Buildings.Values.Single(b=>b.Nation==0);
        var store=paid.WorkFixture(BuildingKind.Warehouse);
        var driver=paid.IdleWorkers(0).First();
        var leg=new FreightStop(home.Id,store.Id,Resource.Wood,1,15);
        float beforeWood=paid.LocalStock(home,Resource.Wood)+paid.LocalStock(store,Resource.Wood);
        Check(paid.OrderWorkers(0,[driver.Id],driver.Position)==1 &&
            paid.QueueDelivery(0,[driver.Id],leg,false)[0] is {Accepted:true,Number:1} &&
            paid.QueueWorkerTask(0,[driver.Id],new WorkerTask(driver.Position))==1 &&
            !paid.EditWorkerQueue(0,driver.Id,0,0,driver.Position) &&
            paid.LocalStock(home,Resource.Wood)+paid.LocalStock(store,Resource.Wood)==beforeWood,
            "Queued delivery reserved goods or accepted a moved depot");
        Check(paid.EditWorkerQueue(0,driver.Id,0,-1) && paid.QueueDelivery(0,[driver.Id],leg,false)[0].Accepted &&
            paid.EditWorkerQueue(0,driver.Id,1,0),"Delivery removal or reordering");
        var queuedCopy=Simulation.Load(rules,paid.Save());
        var paidDriver=queuedCopy.State.Citizens[driver.Id];
        Wait(queuedCopy,()=>paidDriver.Cargo>0,"No cargo loaded from a queued trip");
        Check(!queuedCopy.ReturnToAutomation(0,[driver.Id])[0].Accepted &&
            !queuedCopy.CancelWorkerTask(0,driver.Id) && paidDriver.Freight?.Loaded==true &&
            paidDriver.PendingTasks?.Count==1,"Release or cancellation abandoned reserved cargo");
        var inTransit=Simulation.Load(rules,queuedCopy.Save());
        Wait(inTransit,()=>inTransit.State.Citizens[driver.Id] is {PendingTasks:null,WorkOrder:WorkerOrder.Hold,Cargo:0},
            "One delivery never yielded to the next task");
        float finalWood=inTransit.LocalStock(inTransit.State.Buildings[store.Id],Resource.Wood);
        Check(finalWood>0 && Math.Abs(beforeWood-finalWood-inTransit.LocalStock(inTransit.State.Buildings[home.Id],Resource.Wood))<.001f,
            "One-trip worker duplicated or lost inventory");
        var batchWorld=Start(rules);
        var firstSite=batchWorld.WorkFixture(BuildingKind.Barracks);
        var lastSite=batchWorld.WorkFixture(BuildingKind.Marketplace,16);
        int[] sites=[firstSite.Id,lastSite.Id];
        var limit=batchWorld.CommandBuildings(0,sites,BuildingCommand.Maximum,3);
        Check(limit.Count(d=>d.Applied)==1 && firstSite.MaximumWorkers==null && lastSite.MaximumWorkers==3,
            "Batch changed a site outside its capacity");
        var locked=batchWorld.CommandBuildings(0,sites,BuildingCommand.CrewLock,1);
        Check(locked.All(d=>d.Applied) && firstSite.BlockAutomaticCrew && lastSite.BlockAutomaticCrew,"Batch locks");
        var workerIds=batchWorld.IdleWorkers(0).Select(c=>c.Id).ToArray();
        var firstWorker=batchWorld.State.Citizens[workerIds[0]];
        firstWorker.Unit=UnitKind.Militia;
        Check(batchWorld.AssignWorkplace(0,[firstWorker.Id],firstSite.Id).Summary.Contains("Soldiers"),"Military employment");
        firstWorker.Unit=null;
        Check(batchWorld.AssignWorkplace(0,[firstWorker.Id],firstSite.Id).Accepted==1,"Explicit order through automation lock");
        var gold=batchWorld.State.Nations[0].Amount(Resource.Gold);
        var requests=batchWorld.CommandBuildings(0,sites,BuildingCommand.Recruit,(int)UnitKind.Militia);
        Check(requests.Count(d=>d.Applied)==1 && firstSite.Queue.Count==1 && lastSite.Queue.Count==0 &&
            batchWorld.State.Nations[0].Amount(Resource.Gold)==gold,"Partial recruitment");
        var original=firstWorker.Position;
        var unreachable=new Point(batchWorld.Terrain.Half+12,batchWorld.Terrain.Half+12);
        lastSite.Position=unreachable;
        var denial=batchWorld.AssignWorkplace(0,[firstWorker.Id],lastSite.Id);
        Check(denial.Accepted==0 && denial.Summary.Contains("route") && firstWorker.Position==original &&
            firstWorker.Workplace==firstSite.Id,"Access error did not retain original post");
        Console.WriteLine("Manual employment, capacity, distribution, faculty, fishing, repairs, breaks, worker queues, building orders, builder return, queued freight, cargo conservation and save continuation passed.");
    }
}
