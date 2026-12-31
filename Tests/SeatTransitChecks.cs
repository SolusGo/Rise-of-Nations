using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

internal static class SeatTransitChecks
{
    public static void Run(Balance rules)=>Simulation.CheckTransitContracts(rules);
}

public sealed partial class Simulation
{
    internal static void CheckTransitContracts(Balance rules)
    {
        static void Walk(RuralTrial trial)
        {
            trial.Need(trial.R("appointed")==1,"Office did not dispatch a volunteer.");
            foreach(string key in new[]{"carrier","rider"})
            {
                if(trial.R(key)==0)continue;
                var c=trial.Sim.State.Citizens[trial.R(key)];
                for(int i=0;i<240&&c.Moving;i++)trial.Sim.Move(c,trial.Sim.Step);
                trial.Need(!c.Moving&&c.Position.DistanceTo(c.WorkPoint)<2,"Volunteer did not reach the destination.");
            }
            trial.Next();
        }
        static Building Outpost(RuralTrial g,B kind)
        {
            var p=Enumerable.Range(0,80).Select(i=>g.N.Capital+Point.Polar(i*2.4f,18+i%10))
                .First(x=>g.Sim.Terrain.Walkable(x)&&g.Sim.Terrain.Slope(x)<.34f&&g.Sim.Navigation.Route(g.N.Capital,x).Count>0);
            return g.Sim.AddBuilding(0,kind,p,1);
        }
        RuralReplay(rules,331,"concession",g=>{
            var a=g.Build(B.FreightStation);var z=g.Build(B.FreightStation,-12);
            var state=g.Sim.State;
            var line=new RailLine{Id=state.NextId++,Nation=0,From=a.Id,To=z.Id,Construction=1,Path=[a.Position,z.Position],Length=24};
            state.Railways.Add(line.Id,line);
            var train=new FreightTrain{Id=state.NextId++,Line=line.Id,Material=Resource.Wood};
            state.Trains.Add(train.Id,train);
            g.Next();g.Act("train"+train.Id);g.Deadline();g.Warning();g.Act("concession");g.Warning(false);
            g.Next();g.Act("train"+train.Id);train.Load=4;g.Sim.DischargeTrain(train,z);g.Next();
            g.Need(g.R("freight")==1&&g.R("services")==1&&g.Sim.LocalStock(z,Resource.Wood)==4,"Freight receipt lost.");
            g.Act("repeat");g.Next();g.Need(g.R("repeats")==0 && g.Sim.DecideSeat(0,"train"+train.Id)!=null,"Train arrival reused.");
            train.Load=4;g.Sim.DischargeTrain(train,z);g.Next();g.Need(g.R("repeats")==1 && g.R("freight")==1,"Repeat service failed.");
        });
        RuralReplay(rules,332,"alliance",g=>{
            var hub=Outpost(g,B.Marketplace);g.Next();g.Act("feeder"+hub.Id);
            Walk(g);g.Need(g.R("connections")==1,"Passenger never reached the transfer hub.");
            g.Act("lounge");g.Next();g.Need(g.R("lounges")==1 && g.R("flights")==0,"Ground transfer credited as flight.");
            g.Act("feeder"+hub.Id);g.Deadline();g.Warning();g.Act("rebook");g.Warning(false);
        });
        RuralReplay(rules,333,"dispatch",g=>{
            var address=Outpost(g,B.School);g.Next();g.Act("send"+address.Id);Walk(g);
            g.Need(g.R("contracts")==1&&g.R("appointed")==0,"Courier retained.");
            var courier=g.Sim.State.Citizens[g.R("runner")];float money=courier.Wealth;
            g.Act("bonus");g.Next();g.Need(courier.Wealth==money+2 && g.Sim.DecideSeat(0,"bonus")!=null,"Delivery bonus reused.");
            var home=g.Sim.State.Buildings.Values.First(x=>x.Nation==0&&x.Kind==B.TownHall);
            g.Act("send"+address.Id);var worker=g.Sim.State.Citizens[g.R("carrier")];
            worker.PendingTasks=[new WorkerTask(home.Position)];g.Deadline();g.Warning();g.Act("dispatch");g.Warning(false);
            g.Need(worker.PendingTasks is {Count:1},"Queued work overwritten on expiry.");
        });
        var freight=new RuralTrial(RuralStart(rules,334,local:true));
        var from=freight.Sim.State.Buildings.Values.First(x=>x.Nation==0&&x.Kind==B.TownHall);
        var warehouse=freight.Build(B.Warehouse,24);freight.Act("depot");freight.Next();freight.Act("source"+from.Id);
        freight.Next();freight.Act("hire"+warehouse.Id);
        var hauler=freight.Sim.State.Citizens[freight.R("hauler")];var order=hauler.Freight!;
        hauler.Position=freight.Sim.Entrance(from,hauler.Id);freight.Sim.CarryFreight(hauler,order);
        freight.Need(hauler.CartInUse&&hauler.Cargo>=10,"Standing order did not hire a cart.");
        hauler.Position=freight.Sim.Entrance(warehouse,hauler.Id);freight.Sim.CarryFreight(hauler,order);freight.Next();
        freight.Need(freight.R("hauls")==1&&order.Delivered==freight.R("timber"),"No vehicle receipt.");
        float stock=freight.Sim.LocalStock(warehouse,Resource.Wood);freight.Act("rack");freight.Next();
        freight.Need(freight.Sim.LocalStock(warehouse,Resource.Wood)==stock-2 && hauler.Freight==order,"Rack fabrication broke a route.");
        freight.Act("observe"+hauler.Id);freight.Deadline();freight.Warning();freight.Act("review");freight.Warning(false);
        freight.Need(hauler.Freight==order,"Review replaced a standing order.");
        RuralReplay(rules,335,"licence",g=>{
            var place=Outpost(g,B.School);
            foreach(var c in g.Sim.State.Citizens.Values.Where(x=>x.Nation==0))c.Wealth=12;
            g.Next();g.Act("ride"+place.Id);
            var driver=g.Sim.State.Citizens[g.R("carrier")];var rider=g.Sim.State.Citizens[g.R("rider")];
            g.Need(driver.CartInUse&&rider.CartInUse,"Unassigned vehicle.");
            Walk(g);g.Need(driver.Wealth==14&&rider.Wealth==10&&!rider.CartInUse&&g.R("fares")==1,"Fare mismatch.");
            g.Act("rebate");g.Next();g.Need(rider.Wealth==11 && driver.Wealth==14 && g.Sim.DecideSeat(0,"rebate")!=null,"Fare reimbursement duplicated.");
        });
        RuralReplay(rules,336,"timetable",g=>{
            var place=Outpost(g,B.Farm);
            var worker=g.Sim.State.Citizens.Values.First(c=>c.Nation==0&&c.Home>0&&c.Unit==null);
            worker.Workplace=place.Id;worker.Activity=Activity.Working;worker.Worked=1;
            g.Next();g.Act("route"+worker.Id);g.Deadline();
            g.Need(g.R("commutes")==1&&worker.Workplace==place.Id,"Commuter service did not preserve employment.");
            g.Act("pass");g.Next(2);g.Need(g.R("passes")==1 && worker.Workplace==place.Id,"Travel pass changed worker assignment.");
            g.Act("route"+worker.Id);worker.Workplace=0;g.Next();g.Warning();g.Act("timetable");g.Warning(false);
        });
        static (Building,Building,Vessel) Shipping(RuralTrial t)
        {
            var world=t.Sim;
            var coast=Enumerable.Range(0,3000).Select(i=>t.N.Capital+Point.Polar(i*2.399963f,22+MathF.Sqrt(i)*3))
                .Where(p=>world.Terrain.Walkable(p)&&world.Berth(p)!=null).ToArray();
            var start=coast.First();var origin=world.Berth(start)!.Value;
            var end=coast.First(p=>p.DistanceTo(origin)>25&&world.Water.Route(origin,world.Berth(p)!.Value).Count>0);
            var a=world.AddBuilding(0,B.Dock,start,1);var z=world.AddBuilding(0,B.Dock,end,1);
            var sailor=world.AddCitizen(0,start,27);
            var ship=new Vessel{Id=world.State.NextId++,Nation=0,Kind=VesselKind.CargoShip,HomePort=a.Id,
                Health=160,Position=origin,Crew=[sailor.Id]};
            sailor.Embarked=ship.Id;world.State.Vessels.Add(ship.Id,ship);return (a,z,ship);
        }
        static void SailTo(RuralTrial t,Vessel boat,Building port)
        {
            t.Need(t.Sim.Sail(0,boat.Id,t.Sim.Berth(port.Position)!.Value),"Harbour not reachable.");
            for(int i=0;i<3600&&boat.Moving;i++)t.Sim.AdvanceVessels(false);
            t.Need(t.Sim.Docked(boat,port.Id)!=null,"Ship did not arrive.");
        }
        RuralReplay(rules,337,"manifest",g=>{
            var (a,z,v)=Shipping(g);float before=g.N.Amount(Resource.Wood);
            g.Need(g.Sim.TransferShipCargo(0,v.Id,a.Id,Resource.Wood,4,true)==4,"Loading failed.");
            g.Next();g.Act("vessel"+v.Id);g.Next();g.Act("port"+z.Id);g.Deadline();g.Warning();
            g.Act("manifest");g.Next();g.Act("port"+z.Id);SailTo(g,v,z);g.Next();g.Act("unload");
            g.Need(g.R("sailings")==1&&g.N.Amount(Resource.Wood)==before&&v.Hold.Sum()==0,"Cargo conservation failed.");
            g.Next();g.Act("allowance");g.Next();g.Need(g.R("allowances")==1 && g.Sim.DecideSeat(0,"allowance")!=null,"Dock allowance repeated.");
        });
        RuralReplay(rules,338,"stamps",g=>{
            var office=Outpost(g,B.School);g.Next();g.First("letter");g.Next();g.Act("post"+office.Id);Walk(g);
            g.Need(g.R("letters")==1&&g.S.Relations[(int)PoliticalInterest.Scholarship]==4,"School post lost.");
            int stamps=g.R("stamps");g.Act("answer");g.Next(2);g.Need(g.R("answers")==1 && g.R("stamps")==stamps-1,"Petition answer lost.");
        });
        RuralReplay(rules,339,"passage",g=>{
            var (a,z,v)=Shipping(g);g.Next();g.Act("intake"+a.Id);g.Next();g.Act("outlet"+z.Id);
            g.Next();g.Act("permit"+v.Id);SailTo(g,v,z);g.Next();
            g.Need(g.R("passages")==1&&g.R("from")==z.Id,"Pilot rights did not reverse.");
            g.Act("return");g.Next();g.Act("permit"+v.Id);SailTo(g,v,a);g.Next();
            g.Need(g.R("pairs")==1 && g.R("passages")==2,"Round trip missed.");
        });
        RuralReplay(rules,340,"plans",g=>{
            var a=g.Build(B.Road,10);var middle=g.Build(B.Road,12);var z=g.Build(B.Road,14);
            g.Next();g.Act("pier"+a.Id);g.Next();g.Act("pier"+z.Id);g.Next();g.Act("build");
            g.Need(g.R("crossings")==1&&g.R("span")==3,"Crossing route not verified.");
            g.Next();float hp=middle.Health;middle.Health-=5;g.Act("patch");g.Need(middle.Health==hp,"Deck patch failed.");
            middle.Health=0;g.Next();g.Warning();g.Act("plans");g.Warning(false);
        });
        foreach(int age in new[]{1,5,9,11,14})
        {
            var g=new RuralTrial(RuralStart(rules,340,age:age));g.Act("plans");
            foreach(var t in new[]{g,new RuralTrial(Load(rules,g.Sim.Save()))})
            {
                var a=t.Build(B.Road,10);var middle=t.Build(B.Road,12);var z=t.Build(B.Road,14);
                t.Next();t.Act("pier"+a.Id);t.Next();t.Act("pier"+z.Id);t.Next();t.Act("build");t.Next();
                float damage=Math.Min(40,middle.Health*.4f);middle.Health-=damage;
                float before=middle.Health;t.Act("patch");
                t.Need(Math.Abs(middle.Health-before-Math.Min(damage,15+5*t.Sim.MandateEra(t.N)))<.01f,"Age-specific deck restoration mismatch.");
            }
        }
        Console.WriteLine("Transit 331–340 · rail, volunteered deliveries, queues, carts, paid journeys, ship clearances, channels, maintenance and save branches.");
    }
}
