namespace Sovereign.Core;

internal static class SeatRestaurantChecks
{
    public static void Run(Balance rules)=>Simulation.CheckRestaurantService(rules);
}

public sealed partial class Simulation
{
    internal static void PrepareRestaurantKitchens(Simulation sim,Nation n)
    {
        for(int i=1;i<=2;i++)
        {
            var market=sim.WorksTestSite(BuildingKind.Marketplace,i==1?5:-5);
            var cook=sim.AddCitizen(n.Id,market.Position,31);
            cook.Workplace=market.Id;cook.Activity=Activity.Working;cook.Happiness=90;
            n.Seat.Set("venue"+i,market.Id);n.Seat.Set("chef"+i,cook.Id);
        }
        sim.RefreshAssignments();sim.RefreshPeople();
        if(sim.RestaurantActiveKitchens(n)!=3)throw new InvalidOperationException("Fixture kitchens unavailable.");
    }

    internal static void CheckRestaurantService(Balance rules)
    {
        var g=new RuralTrial(RuralStart(rules,441,food:true));
        g.Act("chef");g.Next();g.Act("lesson");g.Next();
        int pantry=g.Sim.FoodStoreNear(0,g.N.Capital);
        float stock=g.N.Amount(Resource.Food),roots=g.Sim.FoodStock(0,pantry,FoodKind.Roots);
        g.Act("pickle");
        g.Need(Math.Abs(g.N.Amount(Resource.Food)-stock+1)<.001&&Math.Abs(g.Sim.FoodStock(0,pantry,FoodKind.Roots)-roots+2)<.001&&
            g.Sim.FoodStock(0,pantry,FoodKind.PickledVegetables)==1,"Preservation duplicated food.");
        g.Next();g.Act("lesson");g.Next();g.Act("lesson");g.Next();
        foreach(var c in g.Sim.Trials(g.N)){c.Wealth=12;c.Hunger=18;c.Happiness=88;}
        g.Act("book");g.Next();
        foreach(var trial in new[]{g,new RuralTrial(Load(rules,g.Sim.Save()))})
        {
            var person=trial.Sim.State.Citizens[trial.R("diner")];var funds=trial.N.Treasury;
            float before=trial.N.Amount(Resource.Food);
            trial.Act("menu5");
            trial.Need(person.Wealth==10&&trial.N.Treasury==funds+2&&person.Hunger<18&&trial.R("diner")==0&&
                trial.R("waited")==1&&Math.Abs(trial.N.Amount(Resource.Food)-before+2)<.001,"Reserved meal failed to balance.");
            trial.Next();trial.Act("book");trial.Next(4);
            trial.Need(trial.R("cancelled")==1&&trial.R("diner")==0&&trial.R("served")==1,"Unfilled booking consumed stock or overstayed.");
        }
        var local=new RuralTrial(RuralStart(rules,441,food:true,local:true));
        local.Act("chef");local.Next();local.Act("lesson");local.Next();
        int hall=local.Sim.FoodStoreNear(0,local.N.Capital);
        float nuts=local.Sim.FoodStock(0,hall,FoodKind.Nuts);var money=local.N.Treasury;
        local.Need(local.Sim.DecideSeat(0,"menu4")!=null&&local.Sim.FoodStock(0,hall,FoodKind.Nuts)==nuts&&
            local.N.Treasury==money,"Missing berry consumed nuts or money.");
        local.Sim.FoodPlan(0).ReleaseReserve=false;local.Sim.FoodPlan(0).EmergencyDays=100;
        local.Need(local.Sim.DecideSeat(0,"menu1")!=null&&local.Sim.FoodStock(0,hall,FoodKind.Nuts)==nuts,"National reserve ignored.");
        local.Sim.FoodPlan(0).ReleaseReserve=true;local.Sim.FoodPlan(0).EmergencyDays=2;
        local.Act("menu1");local.Need(Math.Abs(local.Sim.FoodStock(0,hall,FoodKind.Nuts)-nuts+1)<.001,"Local meal used the wrong inventory.");
        var classic=new RuralTrial(RuralStart(rules,441));classic.Act("chef");classic.Next();
        classic.Need(classic.Sim.DecideSeat(0,"menu1")!=null,"Classic food became typed ingredients.");
        KitchenBranches(rules);
        KitchenVisitors(rules);
        KitchenCompetitions(rules);
        CheckKitchenFreight(rules);
        Console.WriteLine("Restaurant local stock, charges, reservations, preservation, branches, visitors, contests, freight and reload passed.");
    }

    private static void KitchenBranches(Balance rules)
    {
        var g=new RuralTrial(RuralStart(rules,441,food:true));
        g.Act("chef");g.Next();g.S.Set("stars",4);
        var first=g.Sim.WorksTestSite(BuildingKind.Marketplace);
        var second=g.Sim.WorksTestSite(BuildingKind.Marketplace,6);
        g.Act("expand");g.Next();g.Act("expand");g.Next();
        g.Need(g.Sim.RestaurantActiveKitchens(g.N)==3&&g.R("chef1")!=g.R("chef2"),"The two branch kitchens shared staff.");
        var branch=g.R("venue2");var cook=g.R("chef2");
        g.Need(g.R("room")==2&&(branch==first.Id||branch==second.Id),"New venue did not become active.");
        var kitchen=g.Sim.SeatOptions(0);
        g.Need(kitchen.Choices.Single(c=>c.Id=="room-0").Priority==33,"No return for head chef training.");
        g.Act("price");g.Next();
        int rating=g.R("stars");
        var preview=g.Sim.SeatOptions(0).Choices.Single(c=>c.Id=="menu1");
        g.Act("menu1");
        g.Need(preview.Detail.Contains(g.R("stars")>rating?"Gain a star":g.R("stars")<rating?"Lose a star":"Rating unchanged"),
            "Unexpected restaurant rating after the service preview.");
        g.Next();
        g.Need(g.R("covers2")==1&&g.R("covers1")==0&&g.R("price2")==3&&g.R("price1")==0,"Branches shared bills or services.");
        g.Sim.State.Citizens[cook].Happiness=15;
        g.Need(g.Sim.RestaurantActiveKitchens(g.N)==2&&g.Sim.DecideSeat(0,"menu1")!=null,"Missing local chef ignored.");
        g.Sim.State.Citizens[cook].Happiness=90;g.Sim.State.Buildings[branch].Health=0;
        g.Need(g.Sim.RestaurantActiveKitchens(g.N)==2&&g.Sim.DecideSeat(0,"menu1")!=null,"Lost venue retained its service.");
        g.Act("close");g.Need(g.R("room")==0&&g.R("branches")==2,"Branch did not close cleanly.");
        g.S.Set("room",3);
        try{SeatRestaurantRules.Validate(g.S);throw new InvalidOperationException("Invalid kitchen index accepted.");}
        catch(InvalidDataException){}
    }

    private static void KitchenVisitors(Balance rules)
    {
        var setup=rules.Nations.CampaignProfiles(3,42);
        setup[0]=setup[0] with {Government=Government.Restaurant,Traits=[]};
        var sim=New(rules,42,setup,new WorldSettings(Diplomacy:true,Food:new FoodSettings()));
        var g=new RuralTrial(sim);g.N.SetTreasury(100);
        g.Act("chef");g.Next();
        var visitor=sim.AddCitizen(1,g.N.Capital,32);visitor.Wealth=8;visitor.Happiness=90;visitor.Hunger=20;
        sim.RefreshPeople();
        g.Need(sim.DecideSeat(0,"visitor")!=null,"Visitor entered before commercial access.");
        var permit=new Treaty{Id=sim.State.NextId++,Proposer=0,Receiver=1,Kind=TreatyKind.FreightAccess,Since=1,Expires=35};
        sim.State.Treaties.Add(permit.Id,permit);
        g.Act("visitor");g.Next();
        double before=g.N.Treasury;
        g.Act("menu1");
        g.Need(visitor.Wealth==6&&g.N.Treasury==before+2&&visitor.Hunger<20&&g.R("visitors")==1,"Visitor payment or hunger mismatch.");
        g.Next();g.Act("visitor");sim.State.Treaties.Remove(permit.Id);g.Next();
        g.Need(g.R("diner")==0&&g.R("cancelled")==1&&visitor.Wealth==6,"Expired access kept or charged a visitor.");
    }

    private static void KitchenCompetitions(Balance rules)
    {
        foreach(int age in new[]{1,5,8,11,14})
        {
            var g=new RuralTrial(RuralStart(rules,441,food:true,age:age));
            g.Act("chef");
            for(int i=0;i<3;i++){g.Next();g.Act("lesson");}
            g.Next();g.Act("contest");int target=g.R("theme")-1;
            g.Need(g.R("judging")==g.Sim.Day+3+g.Sim.ScienceGrade(g.N),"Competition calendar ignored development.");
            foreach(var t in new[]{g,new RuralTrial(Load(rules,g.Sim.Save()))})
            {
                t.Next();t.Act("menu"+target);
                t.Need(t.R("wins")==1&&t.R("contest")==0&&t.R("served")==1,"Qualifying plate did not enter the cup.");
                t.Next();t.Act("menu1");t.Next();t.Act("menu1");t.Next();t.Act("menu1");
                t.Need(t.R("wins")==1&&t.R("reviews")==1&&t.R("reviewDay0")==t.Sim.Day&&t.R("reviewer0")>0,"Review or contest duplication.");
                t.Next();t.Act("reply");t.Next();
                t.Need(t.R("answered0")==1&&t.Sim.DecideSeat(0,"reply")!=null,"Repeated a critic tasting.");
            }
        }
    }

    private static void CheckKitchenFreight(Balance rules)
    {
        var g=new RuralTrial(RuralStart(rules,441,food:true,local:true));
        var sim=g.Sim;g.Act("chef");g.Next();
        var hall=sim.State.Buildings[sim.FoodStoreNear(0,g.N.Capital)];
        var pantry=g.Build(BuildingKind.Warehouse,18);
        g.Act("stock-"+pantry.Id);g.Next();
        g.Need(sim.DecideSeat(0,"menu1")!=null,"Kitchen used unselected pantry.");
        float source=sim.FoodStock(0,hall.Id,FoodKind.Nuts);
        g.Act("supply-Nuts");var person=sim.State.Citizens[g.R("porter")];var trip=person.Freight!;
        g.Need(trip is {Loaded:false,Workshop.Ingredient:FoodKind.Nuts}&&sim.FoodStock(0,hall.Id,FoodKind.Nuts)==source,"Freight deducted at booking.");
        person.Position=sim.Entrance(hall,person.Id);sim.CarryFreight(person,trip);
        g.Need(trip.Loaded&&person.Cargo>0&&person.CargoLots!.All(x=>x.Kind==FoodKind.Nuts)&&sim.FoodStock(0,pantry.Id,FoodKind.Nuts)==0,"Cargo did not enter transit.");
        person.Position=sim.Entrance(pantry,person.Id);sim.CarryFreight(person,trip);
        float moved=sim.FoodStock(0,pantry.Id,FoodKind.Nuts);
        g.Need(person.Freight==null&&moved>=1&&Math.Abs(moved+sim.FoodStock(0,hall.Id,FoodKind.Nuts)-source)<.001,"Delivery duplicated or lost ingredients.");
        g.Next();g.Act("menu1");g.Need(Math.Abs(sim.FoodStock(0,pantry.Id,FoodKind.Nuts)-moved+1)<.001,"Kitchen did not serve the delivery.");
    }
}
