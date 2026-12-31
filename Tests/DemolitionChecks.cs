namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifyDemolition(Balance rules)
    {
        static void Check(bool ok,string reason)
        {
            if(!ok)throw new InvalidOperationException("Demolition · "+reason);
        }

        static void Reject(Simulation s,int owner,int id,string reason)
        {
            string before=s.Save();
            Check(!string.IsNullOrWhiteSpace(s.DemolitionProblem(owner,id)),reason+" available in preview");
            Check(!string.IsNullOrWhiteSpace(s.Demolish(owner,id)),reason+" accepted by command");
            Check(s.Save()==before,reason+" changed the campaign despite rejection");
        }

        static void Remove(Simulation s,Building site)
        {
            int owner=site.Nation,id=site.Id;
            string before=s.Save();
            string? problem=s.DemolitionProblem(owner,id);
            Check(problem==null && s.Save()==before,$"{site.Kind} preview blocked or changed the campaign. {problem}");
            var expected=s.State.Nations[owner].Stock.ToArray();
            if(s.HasLocalInventories && site.Inventory is {} stores)
                for(int i=0;i<stores.Length;i++)expected[i]-=stores[i];
            int population=s.Population(owner),ruins=s.State.Ruins.Count;
            string? error=s.Demolish(owner,id);
            Check(error==null,$"{site.Kind} refused. {error}");
            Check(!s.State.Buildings.ContainsKey(id) && s.At(site.Position)?.Id!=id &&
                !s._sites.At(site.Position).Any(b=>b.Id==id),$"{site.Kind} remains on the map");
            Check(s.State.Ruins.Count==ruins && !s.State.Ruins.ContainsKey(id),$"{site.Kind} created salvage");
            Check(s.State.Nations[owner].Stock.SequenceEqual(expected),$"{site.Kind} refunded materials or miscounted stored goods");
            Check(s.Population(owner)==population && s.Workers(id)==0 && s.Residents(id)==0 &&
                !s.State.Citizens.Values.Any(c=>c.Home==id || c.Workplace==id || c.Storehouse==id),
                $"{site.Kind} removed a citizen or left an assignment behind");
            Reject(s,owner,id,"repeat removal");
        }

        static void Resume(Simulation s,params int[] removed)
        {
            var copy=Load(s.Rules,s.Save());
            int start=s.Day;
            while(s.Day==start){s.Advance();copy.Advance();}
            Check(s.Day==copy.Day && s.Save()==copy.Save(),"live and reloaded campaigns diverged by next morning");
            foreach(int id in removed)
                Check(!copy.State.Buildings.ContainsKey(id) && !copy.State.Ruins.ContainsKey(id) &&
                    !copy.State.Citizens.Values.Any(c=>c.Home==id || c.Workplace==id || c.Storehouse==id),
                    "removed site returned after reload or daily assignment");
        }

        var town=New(rules,42,world:new(MapSize.Large,2));
        foreach(var n in town.State.Nations)n.Computer=false;
        var owner=town.State.Nations[0];
        var hall=town.State.Buildings.Values.Single(b=>b.Nation==0 && b.Kind==BuildingKind.TownHall);
        var foreign=town.AddBuilding(1,BuildingKind.House,town.State.Nations[1].Capital+new Point(0,14),1);
        town.RefreshAssignments();
        Reject(town,0,hall.Id,"last town hall");
        Reject(town,0,foreign.Id,"foreign home");
        Reject(town,0,int.MaxValue,"missing ID");
        Reject(town,-1,foreign.Id,"invalid nation");

        // Place and staff an actual foundation. Cancelling it must still return
        // unspent costs. Rebuild on the same ground and let the builders finish.
        var spot=Enumerable.Range(0,32).Select(i=>owner.Capital+Point.Polar(i*MathF.PI/16,15))
            .First(p=>town.PlacementProblem(0,BuildingKind.House,p)==null);
        var crew=town.IdleWorkers(0).Where(c=>c.Id!=owner.Leader?.Citizen).Take(2).Select(c=>c.Id).ToArray();
        var initial=owner.Stock.ToArray();
        Check(town.Place(0,BuildingKind.House,spot,out var reason),"foundation placement failed. "+reason);
        var site=town.At(spot)!;
        Check(site is {Complete:false} && !initial.SequenceEqual(owner.Stock),"foundation did not charge material costs");
        Check(town.OrderConstruction(0,crew,site.Id)>0,"builder not assigned");
        Reject(town,0,site.Id,"unfinished construction");
        Check(town.Cancel(0,site.Id) && !town.State.Buildings.ContainsKey(site.Id) &&
            initial.SequenceEqual(owner.Stock) && !town.State.Ruins.ContainsKey(site.Id),"foundation cancellation lost its refund");
        Check(town.Place(0,BuildingKind.House,spot,out reason),"replacement placement failed. "+reason);
        var home=town.At(spot)!;
        Check(town.OrderConstruction(0,crew,home.Id)>0,"replacement crew unavailable");
        for(int t=0;t<rules.TickRate*60 && !home.Complete;t++)town.Advance();
        Check(home.Complete && town.BlocksMovement(0,spot),"completed house did not block its footprint");
        var residents=town.AssignWorkplace(0,crew,home.Id);
        Check(residents.Accepted==2 && town.Residents(home.Id)==2,"home assignment failed. "+residents.Summary);
        int beds=town.Beds(0),capacity=town.Capacity(home);
        Check(!town.AdvanceSlice(0) && town.TickInProgress,"expected an interrupted tick");
        Check(town.DemolitionProblem(0,home.Id)!=null && town.Demolish(0,home.Id)!=null &&
            town.State.Buildings.ContainsKey(home.Id),"removal allowed during an unfinished tick");
        town.Advance();
        Remove(town,home);
        Check(crew.All(id=>town.State.Citizens[id] is {Health:>0,Home:0}) && town.Beds(0)==beds-capacity,
            "residents or housing capacity were not updated");
        Check(!town.BlocksMovement(0,spot) && town.PlacementProblem(0,BuildingKind.House,spot)==null,
            "cleared footprint still blocks movement or rebuilding");
        Resume(town,home.Id);
        Console.WriteLine("PASS ownership, final hall, invalid and repeated orders, pending tick, cancellation and occupied home");

        var service=New(rules,42,world:new(MapSize.Large,1));
        var barracks=service.WorkFixture(BuildingKind.Barracks);
        service.State.Nations[0].Store(Resource.Iron,rules.Units[UnitKind.Infantry].Cost[Resource.Iron],
            service.Storage(0,Resource.Iron));
        int trainer=service.IdleWorkers(0).First(c=>c.Id!=service.State.Nations[0].Leader?.Citizen).Id;
        Check(service.AssignWorkplace(0,[trainer],barracks.Id).Accepted==1 && service.Workers(barracks.Id)==1,
            "trainer not assigned");
        string? recruitment=service.Recruit(0,barracks.Id,UnitKind.Infantry);
        Check(recruitment==null,"recruitment failed. "+recruitment);
        int recruit=barracks.Queue.Single().Citizen;
        Check(service.State.Citizens[recruit].Reserved,"recruit was not reserved");
        var standby=service.IdleWorkers(0).First();
        var pending=new WorkerTask(barracks.Position,Workplace:barracks.Id);
        Check(service.InsertWorkerTask(0,standby.Id,0,pending) && service.PauseWorkerQueue(0,standby.Id,true),
            "could not pause a pending job at the barracks");
        Remove(service,barracks);
        Check(service.State.Citizens[trainer].Workplace==0 && !service.State.Citizens[recruit].Reserved &&
            service.State.Citizens[recruit].Unit==null,"staff or recruits remained committed");
        Check(standby.PendingTasks==null && !standby.PausedWorkQueue,"removed the last job but left the worker queue paused");
        Resume(service,barracks.Id);
        Console.WriteLine("PASS trainer, recruit and paused queue release, no training or material refund");

        var local=New(rules,42,world:new(MapSize.Large,1,LocalStores:true));
        var source=local.State.Buildings.Values.Single(b=>b.Kind==BuildingKind.TownHall);
        var store=local.WorkFixture(BuildingKind.Warehouse);
        var carrier=local.IdleWorkers(0).First(c=>c.Id!=local.State.Nations[0].Leader?.Citizen);
        const Resource wood=Resource.Wood;
        float storage=local.Storage(0,wood);
        Check(local.AssignFreight(0,[carrier.Id],source.Id,store.Id,wood,0,6)==1,"freight route not assigned");
        for(int t=0;t<rules.TickRate*30 && local.LocalStock(store,wood)<6;t++)local.Advance();
        Check(local.LocalStock(store,wood)==6 && carrier.Freight?.Destination==store.Id,"freight did not stock the warehouse");
        float left=local.LocalStock(source,wood);
        Remove(local,store);
        Check(local.LocalStock(source,wood)==left && local.Storage(0,wood)<storage,"warehouse contents moved or capacity remained");
        Resume(local,store.Id);
        Check(local.State.Citizens[carrier.Id].Freight?.Destination!=store.Id,"delivery still targets missing warehouse");
        Console.WriteLine("PASS real freight delivery, warehouse loss, depot accounting and next-day recovery");

        var roads=New(rules,42,world:new(MapSize.Large,1));
        var centre=roads.State.Nations[0].Capital+new Point(0,17);
        var west=roads.AddBuilding(0,BuildingKind.Road,centre-new Point(RoadSpacing,0),1);
        var middle=roads.AddBuilding(0,BuildingKind.Road,centre,1);
        roads.AddBuilding(0,BuildingKind.Road,centre+new Point(RoadSpacing,0),1);
        Check(roads.RoadRoute(west).Count()==3 && roads.Paving.SpeedAt(centre)>1,"road fixture disconnected");
        int revision=roads.State.RoadRevision;
        Remove(roads,middle);
        Check(roads.State.RoadRevision>revision && roads.RoadRoute(west).Count()==1 && roads.Paving.SpeedAt(centre)==1,
            "demolished road kept its link or speed bonus");
        centre+=new Point(9,0);
        var gate=roads.AddBuilding(0,BuildingKind.Gate,centre,1);
        var wall=roads.AddBuilding(0,BuildingKind.Wall,centre+new Point(0,WallSpacing),1);
        var origin=centre-new Point(5,0);
        Check(roads.ToggleGate(0,gate.Id) && roads.DefenseLinks().Any() &&
            roads.TravelRoute(origin,centre).Count==0 && roads.BlocksMovement(0,wall.Position),"defence fixture open");
        Remove(roads,gate);
        Check(!roads.DefenseLinks().Any() && roads.TravelRoute(origin,centre).Count>0 &&
            roads.BlocksMovement(0,wall.Position),"stale gate route or missing adjacent wall");
        Remove(roads,wall);
        Check(!roads.BlocksMovement(0,wall.Position),"removed wall still blocks traffic");
        Resume(roads,middle.Id,gate.Id,wall.Id);
        Console.WriteLine("PASS route cache invalidation, road split, closed gate and adjoining wall");

        var ages=New(rules,42,world:new(MapSize.Large,1,Ages:new(4,4)));
        var old=ages.WorkFixture(BuildingKind.House);
        old.Design!.Protected=true;
        Reject(ages,0,old.Id,"preserved design");
        old.Design.Protected=false;
        old.Health*=.8f;
        Check(ages.StartImprovement(0,old.Id,ImprovementKind.Repair)==null,"could not start repairs");
        Reject(ages,0,old.Id,"active repairs");
        Check(ages.Cancel(0,old.Id) && old.Improvement==null && ages.State.Buildings.ContainsKey(old.Id),
            "cancelling repairs removed the building");
        Remove(ages,old);
        Resume(ages,old.Id);
        Console.WriteLine("PASS preserved building, repair cancellation, demolition and save replay");

        var food=New(rules,42,world:new(Nations:1,LocalStores:true,Ages:new(4,4),Food:new FoodSettings{Automatic=false}));
        var granary=food.WorkFixture(BuildingKind.Granary);
        float meals=food.State.Nations[0].Amount(Resource.Food);
        Check(food.PutFood(0,granary.Id,FoodKind.Bread,6,.75f)==6 &&
            food.PutFood(0,granary.Id,FoodKind.Cheese,2,.5f)==2 &&
            food.LocalStock(granary,Resource.Food)==8 && food.Food.Stores.ContainsKey(granary.Id),
            "food lots were not projected into the local granary");
        Remove(food,granary);
        Check(!food.Food.Stores.ContainsKey(granary.Id) && !food.Food.Workshops.ContainsKey(granary.Id) &&
            food.State.Nations[0].Amount(Resource.Food)==meals,"granary loss left food lots or debited meals twice");
        Resume(food,granary.Id);
        Check(!food.Food.Stores.ContainsKey(granary.Id),"granary lots returned at dawn");
        Console.WriteLine("PASS food batch removal and national meal accounting");

        var rail=New(rules,42,world:new(Nations:2,LocalStores:true));
        foreach(var n in rail.State.Nations)n.Computer=false;
        rail.State.Nations[0].Research.Completed.UnionWith(["charcoal-ovens","steelmaking","rail-engineering"]);
        Point capital=rail.State.Nations[0].Capital;
        var from=rail.AddBuilding(0,BuildingKind.FreightStation,capital+new Point(8,9),1);
        var to=rail.AddBuilding(0,BuildingKind.FreightStation,capital+new Point(30,9),1);
        rail.RefreshAssignments();
        rail.RestoreMaterials(0,Resource.Steel,65,from.Position);
        rail.RestoreMaterials(0,Resource.Tools,25,from.Position);
        string? issue=rail.BuildRail(0,from.Id,to.Id);
        Check(issue==null,"unable to build railway. "+issue);
        var line=rail.State.Railways.Values.Single();
        line.Construction=1;
        issue=rail.CommissionTrain(0,line.Id,Resource.Steel,0);
        Check(issue==null,"unable to commission train. "+issue);
        var train=rail.State.Trains.Values.Single();
        Reject(rail,0,from.Id,"open rail origin");
        Reject(rail,0,to.Id,"open rail destination");
        Check(rail.LoadScheduledFreight(train,line,from,0) && train.Load>0 && rail.ToggleRail(0,line.Id),
            "unable to close railway with freight aboard");
        Reject(rail,0,to.Id,"closed line with a loaded train");
        rail.DischargeTrain(train,from,returned:true);
        Check(train.Load==0,"could not return freight");
        Remove(rail,to);
        Check(!rail.ToggleRail(0,line.Id),"line reopened without its destination");
        Resume(rail,to.Id);
        Console.WriteLine("PASS active railway and loaded train protection, closed station removal");
    }
}
