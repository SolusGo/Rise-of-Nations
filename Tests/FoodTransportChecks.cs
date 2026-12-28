namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifyFoodTransport(Balance rules)
    {
        static void Require(bool valid, string problem)
        {
            if (!valid) throw new InvalidOperationException(problem);
        }
        var game = New(rules,42,world:new WorldSettings(Nations:1,LocalStores:true,Ages:new(16),
            Food:new FoodSettings { Automatic=false }));
        var owner = game.State.Nations[0];
        var centre = owner.Capital;
        var from = game.AddBuilding(0,BuildingKind.Warehouse,centre+new Point(-6,2),1);
        var to = game.AddBuilding(0,BuildingKind.Warehouse,centre+new Point(6,2),1);
        var clerk = game.AddCitizen(0,from.Position,31);
        clerk.Workplace=from.Id;
        clerk.Activity=Activity.Working;
        game.RefreshPeople();
        for(int i=0;i<=6;i++) game.AddBuilding(0,BuildingKind.Road,
            Point.Lerp(game.RoadApron(from),game.RoadApron(to),i/6f),1);
        game.PutFood(0,from.Id,FoodKind.Bread,3,.85f);
        game.PutFood(0,from.Id,FoodKind.Milk,1,.02f);
        var issue=game.SendSurface(0,from.Id,to.Id,"market-days");
        Require(issue==null,"Market cart " + issue);
        var origin = game.AddBuilding(0,BuildingKind.FreightStation,centre+new Point(-10,-14),1);
        var destination = game.AddBuilding(0,BuildingKind.FreightStation,centre+new Point(10,-14),1);
        var rail = new RailLine { Id=game.State.NextId++, From=origin.Id, To=destination.Id, Nation=0,
            Construction=1, Length=20, Path=[game.BuildingEntrance(origin),game.BuildingEntrance(destination)] };
        game.State.Railways.Add(rail.Id,rail);
        var train = new FreightTrain { Id=game.State.NextId++, Line=rail.Id, Material=Resource.Food };
        game.State.Trains.Add(train.Id,train);
        game.PutFood(0,origin.Id,FoodKind.Bread,5,.55f);
        game.PutFood(0,origin.Id,FoodKind.Milk,2,.02f);
        Require(game.LoadScheduledFreight(train,rail,origin,0) && train.Load==7,"Loading mixed train");
        var shore = Enumerable.Range(1,20000)
            .Select(i => Point.Polar(i*2.399f,MathF.Sqrt(i)*game.Terrain.Half/142))
            .First(p => game.Terrain.Walkable(p) && game.Berth(p)!=null);
        var dock=game.AddBuilding(0,BuildingKind.Dock,shore,1);
        var vessel = new Vessel { Id=game.State.NextId++, Kind=VesselKind.CargoShip, Nation=0, HomePort=dock.Id,
            Position=game.Berth(shore)!.Value, Health=175 };
        game.State.Vessels.Add(vessel.Id,vessel);
        game.PutFood(0,dock.Id,FoodKind.Cheese,6,.7f);
        Require(game.TransferShipCargo(0,vessel.Id,dock.Id,Resource.Food,6,true)==6,"Load cheese");
        game.PutFood(0,dock.Id,FoodKind.Milk,3,.02f);
        Require(game.TransferShipCargo(0,vessel.Id,dock.Id,Resource.Food,3,true)==3,"Load fresh milk");
        Require(game.TransferShipCargo(0,vessel.Id,dock.Id,Resource.Food,1,false)==1 &&
            game.FoodFreshness(0,dock.Id,FoodKind.Milk)==.02f,"First-expiring partial discharge");
        var resumed=Load(rules,game.Save());
        foreach(var g in new[] {game,resumed})
        {
            g.AgeFoodTransport();
            var engine=g.State.Trains[train.Id];
            var ship=g.State.Vessels[vessel.Id];
            Require(engine.Load==5 && ship.Hold[0]==6 && g.Studies(0).Trips.Single().Load==3 &&
                g.FoodPlan(0).Waste==5,"Expired cargo still present or duplicated");
            g.DischargeTrain(engine,g.State.Buildings[destination.Id]);
            Require(g.TransferShipCargo(0,ship.Id,dock.Id,Resource.Food,6,false)==6,"Discharge aged cheese");
            for(int i=0;i<220;i++) g.SurfaceTraffic();
            Require(g.Studies(0).Trips.Count==0 && g.FoodStock(0,to.Id,FoodKind.Bread)==3 &&
                g.FoodStock(0,destination.Id,FoodKind.Bread)==5 && g.FoodStock(0,dock.Id,FoodKind.Cheese)==6 &&
                g.FoodFreshness(0,to.Id,FoodKind.Bread) is >0 and <.85f &&
                g.FoodFreshness(0,destination.Id,FoodKind.Bread) is >0 and <.55f &&
                g.FoodFreshness(0,dock.Id,FoodKind.Cheese) is >0 and <.7f,"Food changed identity or reset its age");
        }
        Require(game.Save()==resumed.Save(),"Multimodal cargo changed after reload");
        Console.WriteLine("Cart, ship and train cargo persisted, aged and unloaded by commodity. Five expired units reconciled.");
    }
}
