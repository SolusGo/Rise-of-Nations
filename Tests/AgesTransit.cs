namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void CheckSurface(Balance rules,int seed)
    {
        static void Require(bool good,string message)
        {
            if(!good)throw new InvalidOperationException("Surface transit: "+message);
        }
        foreach(var key in new[]{"coach-roads","electric-transit","market-days","retail-chains","autonomous-farms","automated-ports","driverless-freight","skybridges"})
        foreach(bool local in key=="autonomous-farms"?new[]{true,false}:new[]{true})
        {
            var s=ByService[key];
            var sim=New(rules,seed,world:new(Nations:1,LocalStores:local,Ages:new(16)));
            var n=sim.State.Nations[0];
            n.Research.Completed.Add(key);
            var start=n.Capital+new Point(-6,2);
            Building Stop(BuildingKind kind,Point p)
            {
                var site=sim.AddBuilding(0,kind,p,1);site.Design!.PoweredUntil=sim.Day+1;
                var clerk=sim.AddCitizen(0,p,31);clerk.Workplace=site.Id;clerk.Activity=Activity.Working;sim._people.Add(p,clerk);
                return site;
            }
            var from=Stop(s.Source,start);var to=Stop(s.Target,start+new Point(12,0));
            bool farm=s.Source==BuildingKind.Farm;
            var c=sim.AddCitizen(0,from.Position,28);c.Activity=Activity.Idle;c.WorkOrder=WorkerOrder.Hold;
            if(farm)from.CropStock=6;
            else if(!s.Passenger)
            {
                from.Inventory??=new float[Nation.ResourceCount];
                from.Inventory[(int)Resource.Food]+=s.Capacity;
                n.Stock[(int)Resource.Food]+=s.Capacity;
            }
            var road=new List<Building>();
            if(s.Road)
            {
                Require(sim.SendSurface(0,from.Id,to.Id,key)!=null,"roadless "+key);
                for(int i=0;i<=6;i++)road.Add(sim.AddBuilding(0,BuildingKind.Road,
                    Point.Lerp(sim.RoadApron(from),sim.RoadApron(to),i/6f),1));
            }
            if(key=="market-days")
            {
                var plan=Load(rules,sim.Save());
                var govt=plan.State.Nations[0];
                govt.Research.Completed.ExceptWith(["driverless-freight","skybridges"]);
                govt.Research.Completed.UnionWith(["predictive-orders","smart-dispatch","market-days"]);
                var hub=plan.State.Buildings[from.Id];var client=plan.State.Buildings[to.Id];
                hub.Inventory![(int)Resource.Food]+=24;
                client.Inventory??=new float[Nation.ResourceCount];client.Inventory[(int)Resource.Food]+=18;
                govt.Stock[(int)Resource.Food]+=42;
                for(int day=0;day<2;day++)
                {
                    plan.SpendNear(0,Resource.Food,5,client.Position);
                    plan.ReportDemand(client);
                    if(day==0)plan.State.Tick+=(int)(plan.Rules.TickRate*plan.Rules.SecondsPerDay);
                }
                Require(plan.LocalStock(client,Resource.Food)==8&&plan.ExpectedDraw(client)==5&&plan.RefillTarget(govt,client)==15,"forecast");
                plan.SurfaceDay(govt,[hub,client]);
                Require(govt.Knowledge!.Trips.Count==0,"unapproved forecast");
                hub.Design!.Dispatch=true;
                govt.Research.Completed.Remove("predictive-orders");
                plan.SurfaceDay(govt,[hub,client]);
                Require(govt.Knowledge.Trips.Count==0,"premature forecast");
                govt.Research.Completed.Add("predictive-orders");
                plan.SurfaceDay(govt,[hub,client]);
                Require(govt.Knowledge.Trips.Count==1&&plan.UnmetDemand(govt,client)==3,"incoming load and forecast");
                var saved=Load(rules,plan.Save());
                Require(saved.ExpectedDraw(saved.State.Buildings[to.Id])==5,"forecast reload");
                client.Nation=1;
                Require(plan.ExpectedDraw(client)==0,"foreign demand leak");
            }
            float initial=n.Amount(Resource.Food),paid=n.Amount(Resource.Gold);
            if(s.Powered)
            {
                from.Design!.PoweredUntil=0;
                Require(sim.SendSurface(0,from.Id,to.Id,key)!=null&&n.Amount(Resource.Gold)==paid,"outage "+key);
                from.Design.PoweredUntil=sim.Day+1;
            }
            var issue=sim.SendSurface(0,from.Id,to.Id,key);
            Require(issue==null,key+" "+issue);
            Require(sim.SendSurface(0,from.Id,to.Id,key)!=null&&n.Amount(Resource.Gold)==paid-s.Gold,"double charge");
            for(int i=0;i<19;i++)sim.SurfaceTraffic();
            var copy=Load(rules,sim.Save());
            var lost=Load(rules,sim.Save());
            if(s.Road){lost.State.Buildings[road[4].Id].Health=0;lost.State.RoadRevision++;}
            else lost.State.Buildings[to.Id].Health=0;
            for(int i=0;i<180;i++){sim.SurfaceTraffic();copy.SurfaceTraffic();lost.SurfaceTraffic();}
            Require(sim.Studies(0).Trips.Count==0&&copy.Save()==sim.Save(),"resume "+key);
            Require(lost.Studies(0).Trips.Count==0&&lost.State.Citizens[c.Id].Embarked==0,"recovery "+key);
            if(s.Passenger)Require(c.Position==sim.BuildingEntrance(to)&&c.Embarked==0,"arrival "+key);
            else
            {
                Require(!local||sim.LocalStock(to,Resource.Food)==s.Capacity,"unload "+key);
                Require(Math.Abs(n.Amount(Resource.Food)-initial-(farm?s.Capacity:0))<.01&&
                    Math.Abs(lost.State.Nations[0].Amount(Resource.Food)-n.Amount(Resource.Food))<.01,"ledger "+key);
            }
        }
        foreach(bool local in new[]{false,true})
        {
            var w=New(rules,seed,world:new(Nations:1,LocalStores:local,Ages:new(6)));
            var n=w.State.Nations[0];
            var coast=Enumerable.Range(1,20000)
                .Select(i=>Point.Polar(i*2.399f,MathF.Sqrt(i)*w.Terrain.Half/142))
                .First(p=>w.Terrain.Walkable(p)&&w.Berth(p) is Point berth&&
                    Enumerable.Range(0,16).Any(i=>w.Water.Clear(berth,berth+Point.Polar(i*MathF.Tau/16,8))));
            var beach=w.AddBuilding(0,BuildingKind.TownHall,coast,1);
            var worker=w.AddCitizen(0,coast,27);worker.Activity=Activity.Working;worker.Workplace=beach.Id;w._people.Add(coast,worker);
            float food=n.Amount(Resource.Food);
            n.Research.Completed.Remove("reed-boats");
            Require(w.SendSurface(0,beach.Id,beach.Id,"reed-boats")!=null,"early launch");
            n.Research.Completed.Add("reed-boats");
            var problem=w.SendSurface(0,beach.Id,beach.Id,"reed-boats");
            Require(problem==null,problem??"launch");
            for(int i=0;i<55;i++)w.SurfaceTraffic();
            Require(w.Studies(0).Trips.Single().Load==5&&n.Amount(Resource.Food)==food,"unlanded catch");
            var copy=Load(rules,w.Save());
            beach.Design!.Paused=true;
            for(int i=0;i<120;i++){copy.SurfaceTraffic();w.SurfaceTraffic();}
            Require(n.Amount(Resource.Food)==food&&w.Studies(0).Trips.Single().Stranded,"closed beach");
            beach.Design.Paused=false;
            for(int i=0;i<16;i++)w.SurfaceTraffic();
            Require(n.Amount(Resource.Food)==food+5&&w.Save()==copy.Save()&&w.Studies(0).Trips.Count==0,"catch replay");

            var from=w.AddBuilding(0,BuildingKind.TownHall,n.Capital+new Point(-6,2),1);
            var to=w.AddBuilding(0,BuildingKind.TownHall,n.Capital+new Point(6,2),1);
            foreach(var b in new[]{from,to})
            {
                var helper=w.AddCitizen(0,b.Position,23);helper.Activity=Activity.Working;helper.Workplace=b.Id;w._people.Add(b.Position,helper);
            }
            var courier=w.AddCitizen(0,from.Position,25);courier.Activity=Activity.Idle;courier.WorkOrder=WorkerOrder.Hold;
            n.Research.Completed.UnionWith(["message-runners","seals"]);
            problem=w.SendSurface(0,from.Id,to.Id,"message-runners");
            Require(problem==null,problem??"dispatch");
            int id=w.Studies(0).Trips.Single().Riders.Single();
            copy=Load(rules,w.Save());
            for(int i=0;i<120;i++){copy.SurfaceTraffic();w.SurfaceTraffic();}
            Require(w.State.Citizens[id].Position==w.BuildingEntrance(to)&&to.Design!.SignalUntil==w.Day+6&&
                w.Save()==copy.Save(),"courier arrival");
            if(!local)continue;
            var quarry=w.AddBuilding(0,BuildingKind.Quarry,from.Position,1);
            // Overlapping footprints obstruct the smaller doorway. Never pay
            // to spawn a sledge inside the larger building.
            n.Research.Completed.Add("sledges");
            if(w.BlocksMovement(0,w.BuildingEntrance(quarry)))
                Require(w.SendSurface(0,quarry.Id,to.Id,"sledges",Resource.Stone)!=null,"blocked dispatch");
            quarry=w.AddBuilding(0,BuildingKind.Quarry,from.Position+new Point(0,9),1);
            worker.Workplace=quarry.Id;worker.Position=quarry.Position;worker.Activity=Activity.Working;
            w.RefreshPeople();
            quarry.Inventory??=new float[Nation.ResourceCount];quarry.Inventory[(int)Resource.Stone]=9;
            n.Stock[(int)Resource.Stone]+=9;
            float stone=n.Amount(Resource.Stone),beforeStone=w.LocalStock(to,Resource.Stone);
            problem=w.SendSurface(0,quarry.Id,to.Id,"sledges",Resource.Stone);
            Require(problem==null,problem??"stone haul");
            Require(n.Amount(Resource.Stone)==stone-9,"load stone");
            for(int i=0;i<160;i++)w.SurfaceTraffic();
            Require(n.Amount(Resource.Stone)==stone&&w.LocalStock(to,Resource.Stone)==beforeStone+9,$"unload stone {n.Amount(Resource.Stone)}/{stone}, delta {w.LocalStock(to,Resource.Stone)-beforeStone}, trips {w.Studies(0).Trips.Count}, quarry {w.LocalStock(quarry,Resource.Stone)}, pos {w.Studies(0).Trips.FirstOrDefault()?.Position}");
        }
        Console.WriteLine("Eleven shore, courier, road, field and port services passed, including closures, power, paid loads, passenger identity, conservation and reload.");
    }
}
