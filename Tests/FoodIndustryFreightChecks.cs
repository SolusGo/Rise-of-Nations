using F=Sovereign.Core.FoodFacility;
using K=Sovereign.Core.FoodKind;

namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifyLocalFoodChain(Balance rules)
    {
        static void Require(bool ok,string error)
        {
            if(!ok) throw new InvalidOperationException(error);
        }
        foreach(var kind in new[]{K.Seeds,K.Compost,K.RawMeat,K.Cheese})
        {
            var convoy=New(rules,42,world:new WorldSettings(Nations:2,LocalStores:true,Food:new FoodSettings{Automatic=false}));
            var origin=convoy.State.Buildings.Values.Single(b=>b.Nation==0 && b.Kind==BuildingKind.TownHall);
            var point=convoy.BuildingEntrance(origin);
            var carrier=convoy.AddCitizen(0,point,23);
            var raider=convoy.AddCitizen(1,point,25);
            raider.Unit=UnitKind.Infantry;
            raider.Rations=0;
            convoy.PutFood(0,origin.Id,kind,5);
            carrier.Freight=new(){Origin=origin.Id,Material=Resource.Food,Workshop=new(kind)};
            carrier.WorkOrder=WorkerOrder.Freight;
            convoy.LoadFreight(carrier,carrier.Freight,origin,5);
            bool edible=FoodCatalog.Get(kind).Edible;
            Require(convoy.SeizeRations(raider,carrier)==edible &&
                raider.Rations==(edible?convoy.RationCapacity:0) && carrier.Cargo==5-raider.Rations &&
                carrier.CargoLots?.Sum(l=>l.Amount)==carrier.Cargo,"Raid meal conservation failed for "+kind);
        }
        Console.WriteLine("Convoy checks excluded seeds, compost and raw meat. Edible losses matched the remaining lots.");
        var game=New(rules,42,world:new WorldSettings(Nations:1,LocalStores:true,Ages:new(16,16),
            Food:new FoodSettings{StartingSeeds=false,StartingFood=2}),allComputer:true);
        var n=game.State.Nations[0];
        var hall=game.State.Buildings.Values.First(b=>b.Kind==BuildingKind.TownHall);
        var station=game.AddBuilding(0,BuildingKind.PowerStation,hall.Position+new Point(-12,0),1);
        var source=game.AddBuilding(0,BuildingKind.Warehouse,hall.Position+new Point(15,0),1);
        var w=game.Food.Workshops[hall.Id];
        foreach(var f in new[]{F.FertiliserPlant,F.VerticalFarm,F.Cultures,F.Bioreactor,F.Fabricator})
        {
            n.Research.Completed.Add(FoodWorks.Facilities[f].Technology!);
            w.Installed.Add(f);
        }
        foreach(var r in new[]{Resource.Fuel,Resource.Tools})
        {
            hall.Inventory![(int)r]+=24;
            n.Stock[(int)r]+=24;
        }
        game.RefreshWorkshops();
        game.RefreshPeople();
        game.RefreshAssignments();
        // Branch at the morning roll call. A late operator must buy a
        // real day of fuel and maintenance once, even after a second review.
        var late=Load(rules,game.Save());
        var generator=late.State.Buildings[station.Id];
        var kitchen=late.State.Buildings[hall.Id];
        var team=late.State.Nations[0];
        late.DistrictPower(team,[generator,kitchen]);
        Require(!late.Connected(kitchen),"Unstaffed plant produced power");
        var operatorOnShift=late.AddCitizen(0,late.BuildingEntrance(generator),26);
        operatorOnShift.Workplace=generator.Id;
        operatorOnShift.Activity=Activity.Working;
        late.RefreshPeople();
        late.RefreshAssignments();
        float startFuel=team.Amount(Resource.Fuel),startTools=team.Amount(Resource.Tools);
        generator.Design!.Paused=true;
        late.RetryWorkshopPower();
        Require(!late.Connected(kitchen),"Generator override bypassed the off switch");
        generator.Design.Paused=false;
        late.RetryWorkshopPower();
        late.RetryWorkshopPower();
        Require(late.Connected(kitchen) && generator.Design.Operations==1 &&
            team.Amount(Resource.Fuel)==startFuel-1 && team.Amount(Resource.Tools)==startTools-.25f,
            "Late electricity did not settle district operating costs exactly once");
        var p=game.FoodPlan(0);
        p.Build=false;
        p.Distribute=false;
        Require(game.PutFood(0,source.Id,K.Seeds,6,.83f)==6 && game.PutFood(0,source.Id,K.Compost,6)==6,
            "Remote pantry unavailable");
        float meals=n.Amount(Resource.Food),fuel=n.Amount(Resource.Fuel);
        game.RunLocalFoodIndustry(n);
        Require(!game.State.Citizens.Values.Any(c=>c.Freight?.Workshop!=null),"Ignored delivery policy");
        p.Distribute=true;
        game.RunLocalFoodIndustry(n);
        var porter=game.State.Citizens.Values.Single(c=>c.Freight?.Workshop!=null);
        Require(porter.Freight!.Workshop!.Ingredient==K.Seeds && porter.Freight.Origin==source.Id &&
            porter.Freight.Destination==hall.Id && game.FoodStock(0,source.Id,K.Seeds)==6 &&
            game.FoodStock(0,hall.Id,K.Seeds)==0,"Planning moved stock before pickup");
        var cancelled=Load(rules,game.Save());
        cancelled.FoodPlan(0).Distribute=false;
        for(int i=0;i<rules.TickRate*3;i++)cancelled.Advance();
        Require(cancelled.State.Citizens[porter.Id].Freight?.Workshop==null &&
            cancelled.FoodStock(0,source.Id,K.Seeds)==6,"Disabled distribution collected an uncommitted order");
        for(int i=0;i<rules.TickRate*10 && porter.Freight is {Loaded:false};i++)game.Advance();
        Require(porter.CargoLots is [{Kind:K.Seeds,Amount:5,Freshness:.83f}] &&
            game.FoodStock(0,source.Id,K.Seeds)==1 && game.FoodStock(0,hall.Id,K.Seeds)==0 &&
            n.Amount(Resource.Food)==meals,"Ingredient pickup changed meal stock, freshness or reserve");
        var copy=Load(rules,game.Save());
        foreach(var sim in new[]{game,copy})
        {
            var chain=sim.Food.Workshops[hall.Id];
            var recipes=new HashSet<string>();
            bool unloading=false,compost=false;
            while(sim.Day<15 && chain.LastRecipe!="fabricate")
            {
                sim.Advance();
                if(sim.FoodStock(0,hall.Id,K.Seeds)>0)unloading=true;
                if(sim.State.Citizens.Values.Any(c=>c.CargoLots?.Any(l=>l.Kind==K.Compost)==true))compost=true;
                recipes.Add(chain.LastRecipe);
            }
            Require(unloading && compost && sim.FoodStock(0,source.Id,K.Compost)==0 &&
                new[]{"fertilise","hydroponics","algae","concentrate","protein","fabricate"}.All(recipes.Contains) &&
                sim.FoodStock(0,hall.Id,K.FabricatedMeals)==24 && sim.State.Nations[0].Amount(Resource.Fuel)<fuel &&
                sim.State.Buildings[station.Id].Design!.Operations>0,
                $"Local fabrication stalled. Stage {chain.LastRecipe} {chain.Reason}, carried compost {compost}, seeds received {unloading}, recipes {string.Join(',',recipes)}");
        }
        Require(game.Save()==copy.Save(),"Local production diverged after a loaded worker resumed");
        Console.WriteLine("Local grid online. Workers picked up seeds and compost, delivered and fabricated 24 meals. In-transit save matched.");
    }
}
