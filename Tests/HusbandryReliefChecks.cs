namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifyPeripheralRelief(Balance rules)
    {
        static void Check(bool ok,string why)
        {
            if(!ok)throw new InvalidOperationException(why);
        }
        var campRun=New(rules,42,world:new WorldSettings(LocalStores:true,Food:new FoodSettings(),Ages:new AgesSettings(2)),allComputer:true);
        var town=campRun.State.Nations[0];
        var hearth=campRun.State.Buildings.Values.First(b=>b.Nation==0 && b.Kind==BuildingKind.TownHall);
        var camp=campRun.AddBuilding(0,BuildingKind.GatheringCamp,town.Capital+new Point(9,0),1);
        town.SetTreasury(0);
        town.Stock[(int)Resource.Wood]=hearth.Inventory![(int)Resource.Wood]=115;
        foreach(var person in campRun.State.Citizens.Values.Where(p=>p.Nation==0).Take(2))person.Workplace=camp.Id;
        campRun.RefreshAssignments();
        var edible=town.Amount(Resource.Food);
        int patches=campRun.Food.Wildlife.Sum(g=>g.Count);
        Check(!campRun.SupplementForaging(town,3),"Spent the timber reserve without a shortage.");
        camp.BlockAutomaticCrew=true;
        Check(!campRun.SupplementForaging(town,1),"Used a closed gathering crew.");
        camp.BlockAutomaticCrew=false;
        Check(campRun.SupplementForaging(town,1) && town.Amount(Resource.Wood)==110 &&
            campRun.LocalStock(hearth,Resource.Wood)==110 && town.Treasury==0 && town.Amount(Resource.Food)>edible &&
            campRun.Food.Wildlife.Sum(g=>g.Count)<patches, "Missing real forage, material cost or protected cash.");
        Console.WriteLine("Foraging relief consumed local timber and edible wild stock with no gold.");
        // The normal relief rule applies from eight residents. Five
        // founders would already reach the target with a single trip.
        while(campRun.State.Citizens.Values.Count(c=>c.Nation==0)<8)
            campRun.AddCitizen(0,town.Capital,24);
        var second=campRun.AddBuilding(0,BuildingKind.GatheringCamp,town.Capital+new Point(-9,0),1);
        foreach(var p in campRun.State.Citizens.Values.Where(p=>p.Nation==0).Skip(2).Take(2))p.Workplace=second.Id;
        campRun.RefreshAssignments();
        // Seed enough yield to test both trips independently of weather.
        var fruit=campRun.NearbyWild(hearth.Position,30).First(g=>g.Plant is {} plant &&
            FoodCatalog.Get(plant).Edible && g.Capacity>=15);
        fruit.Count=fruit.Capacity;
        campRun.RefreshPeople();
        float fed=town.Amount(Resource.Food);
        Check(campRun.SupplementForaging(town,0) && town.Amount(Resource.Wood)==100 &&
            campRun.LocalStock(hearth,Resource.Wood)==100 && town.Amount(Resource.Food)>fed+5 &&
            town.Amount(Resource.Food)<=fed+10.001f,$"Distinct crews did not pay for two bounded trips. Population {campRun.Population(0)} wood {town.Amount(Resource.Wood)} food {town.Amount(Resource.Food)-fed} workers {campRun.Workers(camp.Id)} and {campRun.Workers(second.Id)}.");
        Check(!campRun.SupplementForaging(town,0) && town.Amount(Resource.Wood)==100,"Used the protected timber floor.");
        var game=New(rules,42,world:new WorldSettings(LocalStores:true,Food:new FoodSettings {Automatic=false}));
        var nation=game.State.Nations[0];
        var hall=game.State.Buildings.Values.First(b=>b.Nation==0 && b.Kind==BuildingKind.TownHall);
        var ray=Enumerable.Range(0,48).Select(i=>Point.Polar(i*MathF.PI/24,1)).First(dir=>
            Enumerable.Range(0,64).All(j=>game.Terrain.Walkable(hall.Position+dir*j) && game.Terrain.Slope(hall.Position+dir*j)<.4f));
        // Compare the one-bucket path with the general navigation test
        // around actual corners, entry points and cell boundaries.
        var barrier=game.TravelBarrier(0);
        for(int sample=0;sample<960;sample++)
        {
            var from=hall.Position+Point.Polar(sample*2.399963f,(sample%71)*.12f);
            var to=from+Point.Polar(sample*.83f,(sample%12)*.04f);
            Check(game.ClearStride(from,to,barrier)==game.Navigation.Clear(from,to,barrier),
                $"Stride clearance diverged at {from} to {to}.");
        }
        var near=game.AddBuilding(0,BuildingKind.House,hall.Position+ray*24,1);
        var midpoint=game.AddBuilding(0,BuildingKind.Farmhouse,hall.Position+ray*33,1);
        var far=game.AddBuilding(0,BuildingKind.House,hall.Position+ray*55,1);
        var full=game.AddBuilding(0,BuildingKind.Farmhouse,hall.Position+ray*62,1);
        var door=game.BuildingEntrance(far);
        Check(!game.MealAccess(0,door,[hall]) && game.MealAccess(0,door,[hall,midpoint]),
            "Housing approved a distant pantry or ignored the accessible depot.");
        midpoint.Health=0;
        Check(!game.MealAccess(0,door,[hall,midpoint]),"Destroyed depot qualified a new home.");
        midpoint.Health=game.MaxStructureHealth(midpoint);
        var home=game.AddCitizen(0,game.BuildingEntrance(near),25);
        var edge=game.AddCitizen(0,game.BuildingEntrance(far),27);
        home.Home=near.Id;
        edge.Home=far.Id;
        game.RefreshPeople();
        game.RefreshAssignments();
        game.PutFood(0,full.Id,FoodKind.Manure,game.FoodSpace(0,full.Id));
        Check(game.FreightDemand(hall,full,Resource.Food,0,20)<=0,"Freight booked a full pantry.");
        // The walk from the outer door to the hall is too long. An
        // available member at the middle depot can reach both endpoints.
        var commute=Load(rules,game.Save());
        var adult=commute.State.Citizens[edge.Id];
        adult.Position=commute.BuildingEntrance(commute.State.Buildings[midpoint.Id]);
        adult.Activity=Activity.Idle;
        var account=commute.State.Nations[0];
        var plan=commute.FoodPlan(0);
        plan.Automation=true;plan.Distribute=true;
        float stock=account.Amount(Resource.Food);
        account.Administration.Paused=true;
        Check(commute.ServeLocalMeals(account,[adult],rules.Meal)[far.Id]<.001f,"Paused collection moved food.");
        account.Administration.Paused=false;
        adult.Cargo=1;
        Check(commute.ServeLocalMeals(account,[adult],rules.Meal)[far.Id]<.001f,"A loaded porter collected a parcel.");
        adult.Cargo=0;
        Check(commute.ServeLocalMeals(account,[adult],rules.Meal)[far.Id]>.999f &&
            Math.Abs(stock-account.Amount(Resource.Food)-rules.Meal)<.001f,"Commuter meal was unavailable or duplicated.");
        var returning=Load(rules,commute.Save());
        var walker=returning.State.Citizens[edge.Id];
        var ledgerNation=returning.State.Nations[0];
        float priorFood=ledgerNation.Amount(Resource.Food);
        walker.Activity=Activity.GoingHome;
        walker.WorkOrder=WorkerOrder.Gather;
        Check(returning.ServeLocalMeals(ledgerNation,[walker],rules.Meal)[far.Id]<.001f,
            "A manual order was used for an inbound meal.");
        walker.WorkOrder=WorkerOrder.Automatic;
        walker.Cargo=1;
        Check(returning.ServeLocalMeals(ledgerNation,[walker],rules.Meal)[far.Id]<.001f,
            "A loaded resident carried a second parcel.");
        walker.Cargo=0;
        returning.FoodPlan(0).PausedByPlayer=true;
        Check(returning.ServeLocalMeals(ledgerNation,[walker],rules.Meal)[far.Id]<.001f,
            "A paused food plan dispatched a returning worker.");
        returning.FoodPlan(0).PausedByPlayer=false;
        Point positionBefore=walker.Position;
        Check(returning.ServeLocalMeals(ledgerNation,[walker],rules.Meal,null,null,out var inbound)[far.Id]>.999f &&
            inbound?.SetEquals([walker.Id])==true &&
            Math.Abs(priorFood-ledgerNation.Amount(Resource.Food)-rules.Meal)<.001f &&
            walker.Activity==Activity.GoingHome && walker.Position==positionBefore,
            "The walk home lost its order or the pantry was charged incorrectly.");
        var firstCarrier=returning.State.Citizens[home.Id];
        firstCarrier.Position=walker.Position;
        firstCarrier.Activity=Activity.Idle;
        firstCarrier.Workplace=0;
        firstCarrier.WorkOrder=WorkerOrder.Automatic;
        Check(returning.ServeLocalMeals(ledgerNation,[walker,firstCarrier],rules.Meal,null,null,out var regular)[far.Id]>.999f &&
            regular?.SetEquals([firstCarrier.Id])==true,
            "An inbound walker displaced an ordinary courier or the parcel was sent twice.");
        var neighbour=commute.State.Citizens[home.Id];
        neighbour.Position=adult.Position;neighbour.Activity=Activity.Idle;neighbour.Workplace=0;
        neighbour.WorkOrder=WorkerOrder.Gather;adult.Cargo=1;
        Check(commute.ServeLocalMeals(account,[adult,neighbour],rules.Meal)[far.Id]<.001f,
            "An explicit work order was used for a neighbour's meal.");
        neighbour.WorkOrder=WorkerOrder.Automatic;
        float ledger=account.Amount(Resource.Food);
        Check(commute.ServeLocalMeals(account,[adult,neighbour],rules.Meal).Values.All(x=>x>.999f) &&
            Math.Abs(ledger-account.Amount(Resource.Food)-2*rules.Meal)<.001f,
            "The idle neighbour failed to pass a meal or duplicated it.");

        // Keep the same open corridor. A new building on the worker's
        // position would obstruct both walks in this fixture.
        var service=commute.State.Buildings[midpoint.Id];
        service.Kind=BuildingKind.Warehouse;
        neighbour.Workplace=service.Id;neighbour.Activity=Activity.Working;
        commute.RefreshAssignments();
        var pair=new[]{adult,neighbour};
        void RefuseParcel(string reason) =>
            Check(commute.ServeLocalMeals(account,pair,rules.Meal)[far.Id]<.001f,reason);
        neighbour.WorkOrder=WorkerOrder.Gather;
        RefuseParcel("Relief took a clerk with a manual order.");
        neighbour.WorkOrder=WorkerOrder.Automatic;neighbour.Cargo=1;
        RefuseParcel("A loaded clerk also distributed food.");
        neighbour.Cargo=0;plan.Distribute=false;
        RefuseParcel("A disabled distribution plan shipped a parcel.");
        plan.Distribute=true;
        ledger=account.Amount(Resource.Food);
        var position=neighbour.Position;
        Check(commute.ServeLocalMeals(account,pair,rules.Meal).Values.All(x=>x>.999f) &&
            Math.Abs(ledger-account.Amount(Resource.Food)-2*rules.Meal)<.001f &&
            neighbour.Workplace==service.Id && neighbour.Position==position && neighbour.Activity==Activity.Working,
            $"Warehouse round moved clerk or miscounted food. Debit {ledger-account.Amount(Resource.Food)}, expected {2*rules.Meal}, staffed {commute.SiteOperational(service)}.");
        Console.WriteLine("Commuters, neighbours and working clerks checked with exact debits, orders and pauses.");
        game.PutFood(0,midpoint.Id,FoodKind.Provisions,rules.Meal);
        Check(game.StoresNear(0,Resource.Food,game.BuildingEntrance(far),LocalReach).Single().Id==midpoint.Id,
            "Edge resident could bypass the shared pantry.");
        game.FoodPlan(0).Distribute=false;
        float before=nation.Amount(Resource.Food);
        // Two idle neighbours stand on opposite sides of the midpoint.
        // Neither can carry directly from the hall to the far door.
        var relay=Load(rules,commute.Save());
        var outlying=relay.State.Citizens[adult.Id];
        var first=relay.State.Citizens[neighbour.Id];
        var last=relay.AddCitizen(0,hall.Position+ray*44,27);
        last.Home=first.Home;last.Activity=Activity.Idle;last.Workplace=0;
        first.Position=hall.Position+ray*14;first.Workplace=0;first.Activity=Activity.Idle;
        first.WorkOrder=last.WorkOrder=WorkerOrder.Automatic;
        relay.RefreshPeople();relay.RefreshAssignments();
        var owners=relay.State.Nations[0];
        var round=relay.FoodPlan(0);
        round.Automation=round.Distribute=true;
        round.PausedByPlayer=false;
        Citizen[] delivery=[outlying,first,last];
        last.WorkOrder=WorkerOrder.Gather;
        Check(relay.ServeLocalMeals(owners,delivery,rules.Meal)[far.Id]<.001f,"Commandeered manual worker for relay.");
        last.WorkOrder=WorkerOrder.Automatic;
        first.Cargo=1;
        Check(relay.ServeLocalMeals(owners,delivery,rules.Meal)[far.Id]<.001f,"Commandeered loaded worker for relay.");
        first.Cargo=0;
        ledger=owners.Amount(Resource.Food);
        var served=relay.ServeLocalMeals(owners,delivery,rules.Meal,null,null,out var dispatched);
        Check(served[far.Id]>.999f && dispatched!=null && dispatched.SetEquals([first.Id,last.Id]) &&
            Math.Abs(ledger-owners.Amount(Resource.Food)-3*rules.Meal)<.001f,
            "Neighbour handoff failed to reserve both carriers or debit one meal per person.");

        // Only the two commuters can make this trip. Neither is an idle
        // neighbour or a clerk. A paused order must keep its worker.
        first.Activity=Activity.GoingHome;
        last.Activity=Activity.GoingToWork;
        last.PausedWorkQueue=true;
        Check(relay.ServeLocalMeals(owners,delivery,rules.Meal)[far.Id]<.001f,"Used a paused commuter.");
        last.PausedWorkQueue=false;
        ledger=owners.Amount(Resource.Food);
        served=relay.ServeLocalMeals(owners,delivery,rules.Meal,null,null,out dispatched);
        Check(served[far.Id]>.999f && dispatched?.SetEquals([first.Id,last.Id])==true &&
            Math.Abs(ledger-owners.Amount(Resource.Food)-3*rules.Meal)<.001f &&
            first.Activity==Activity.GoingHome && last.Activity==Activity.GoingToWork,
            "Commuter handoff interrupted a walk or double-counted a meal.");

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
