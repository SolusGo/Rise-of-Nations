namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifyPeripheralRelief(Balance rules)
    {
        static void Check(bool ok,string why)
        {
            if(!ok)throw new InvalidOperationException(why);
        }
        var game=New(rules,42,world:new WorldSettings(LocalStores:true,Food:new FoodSettings {Automatic=false}));
        var nation=game.State.Nations[0];
        var hall=game.State.Buildings.Values.First(b=>b.Nation==0 && b.Kind==BuildingKind.TownHall);
        var ray=Enumerable.Range(0,48).Select(i=>Point.Polar(i*MathF.PI/24,1)).First(dir=>
            Enumerable.Range(0,64).All(j=>game.Terrain.Walkable(hall.Position+dir*j) && game.Terrain.Slope(hall.Position+dir*j)<.4f));
        var near=game.AddBuilding(0,BuildingKind.House,hall.Position+ray*24,1);
        var midpoint=game.AddBuilding(0,BuildingKind.Farmhouse,hall.Position+ray*33,1);
        var far=game.AddBuilding(0,BuildingKind.House,hall.Position+ray*55,1);
        var full=game.AddBuilding(0,BuildingKind.Farmhouse,hall.Position+ray*62,1);
        var home=game.AddCitizen(0,game.BuildingEntrance(near),25);
        var edge=game.AddCitizen(0,game.BuildingEntrance(far),27);
        home.Home=near.Id;
        edge.Home=far.Id;
        game.RefreshPeople();
        game.RefreshAssignments();
        game.PutFood(0,full.Id,FoodKind.Manure,game.FoodSpace(0,full.Id));
        Check(game.FreightDemand(hall,full,Resource.Food,0,20)<=0,"Freight booked a full pantry.");
        game.PutFood(0,midpoint.Id,FoodKind.Provisions,rules.Meal);
        Check(game.StoresNear(0,Resource.Food,game.BuildingEntrance(far),LocalReach).Single().Id==midpoint.Id,
            "Edge resident could bypass the shared pantry.");
        game.FoodPlan(0).Distribute=false;
        float before=nation.Amount(Resource.Food);
        var meals=game.ServeLocalMeals(nation,[home,edge],rules.Meal);
        Check(meals.Values.All(f=>f>.999f) && Math.Abs(before-nation.Amount(Resource.Food)-rules.Meal*2)<.001f,
            "The household with two depots exhausted the outlying household's only meal.");
        var shortage=Load(rules,game.Save());
        foreach(var kind in new[]{FoodKind.Provisions,FoodKind.Roots,FoodKind.Nuts})
            shortage.TakeFood(0,hall.Id,kind,200);
        shortage.PutFood(0,hall.Id,FoodKind.Provisions,rules.Meal*.5f);
        shortage.PutFood(0,midpoint.Id,FoodKind.Provisions,rules.Meal*.5f);
        var split=shortage.ServeLocalMeals(shortage.State.Nations[0],
            [shortage.State.Citizens[home.Id],shortage.State.Citizens[edge.Id]],rules.Meal);
        Check(split.Count==2 && split.Values.All(f=>Math.Abs(f-.5f)<.001f) &&
            shortage.State.Nations[0].Amount(Resource.Food)<.001f,
            $"The central home took its neighbour's ration under shortage: {string.Join(",",split.Values)}.");
        // Residents away from home must still be counted. Keep only the
        // founder crew available to carry the relief shipment.
        game.OrderWorkers(0,[home.Id,edge.Id],hall.Position);
        string result=game.RequestFoodRelief(0);
        var porter=game.State.Citizens.Values.FirstOrDefault(c=>c.Freight?.ReliefSupply==true);
        Check(porter?.Freight?.Destination==midpoint.Id,"Failed to dispatch real relief. "+result);
        var order=porter!.Freight!;
        while(game.Day<5 && order.Delivered<=0)game.Advance();
        Check(order.Delivered>0,"Player relief was cancelled before delivery.");
        Console.WriteLine($"Competing households, protected meal, full pantry and player relief passed. Delivered {order.Delivered:0.00}.");
    }
}
