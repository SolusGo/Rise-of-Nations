using Sovereign.Core;
using System.Text.Json;

internal static class FoodChecks
{
    private static void Require(bool ok,string message)
    {
        if(!ok) throw new InvalidOperationException(message);
    }
    public static void Run(Balance rules,string[] arguments)
    {
        if(arguments is ["--food","--previous",string root])
        {
            Simulation.VerifyPreviousFood(rules,root);
            return;
        }
        if(arguments is ["--food","--regional"])
        {
            foreach(bool local in new[]{false,true}) Simulation.VerifyColony(rules,local,8);
            return;
        }
        if(arguments is ["--food","--large"])
        {
            foreach(bool local in new[]{false,true}) Simulation.VerifyColony(rules,local,4);
            return;
        }
        if(arguments is ["--food","--power"])
        {
            Simulation.ObserveFoodIndustry(rules);
            return;
        }
        if(arguments is ["--food","--endgame"])
        {
            Simulation.VerifyFoodEndgame(rules);
            return;
        }
        if(arguments is ["--food","--frontier"])
        {
            Simulation.VerifyFoodFrontier(rules);
            return;
        }
        if(arguments is ["--food","--legacy",string folder])
        {
            foreach(bool local in new[]{false,true})
            foreach(bool ages in new[]{false,true})
            {
                GameState Read(string prefix)=>JsonSerializer.Deserialize<GameState>(
                    File.ReadAllText(Path.Combine(folder,$"{prefix}-{local}-{ages}.json")),Balance.Json)!;
                void Compare(GameState reference,Simulation current)
                {
                    Require(!current.HasFood && current.HasAges==ages && current.HasLocalInventories==local &&
                        current.Tick==reference.Tick,"Implicit rules change");
                    string Encode(object data)=>JsonSerializer.Serialize(data,Balance.Json);
                    Require(Encode(reference.Nations)==Encode(current.State.Nations),"Nation or stock mismatch");
                    Require(Encode(reference.Citizens)==Encode(current.State.Citizens),"Citizen or ration mismatch");
                    Require(Encode(reference.Buildings)==Encode(current.State.Buildings),"Building or depot mismatch");
                    Require(Encode(reference.Companies)==Encode(current.State.Companies),"Company mismatch");
                }
                var old=Read("old");
                Require(old.Version==25,"Use the previous build's version-25 fixtures");
                var sim=Simulation.Load(rules,JsonSerializer.Serialize(old,Balance.Json));
                Compare(old,sim);
                while(sim.Day<14)sim.Advance();
                Compare(Read("then"),sim);
                Console.WriteLine($"v25 day 12 and day 14 matched for local {local}, Ages {ages}.");
            }
            return;
        }
        if(arguments.Contains("--food-campaigns")) { Campaigns(rules); return; }
        Console.WriteLine(string.Join(", ",FoodCatalog.All.GroupBy(d=>d.Group).Select(g=>$"{g.Key} {g.Count()}")));
        Simulation.VerifyFoodSecurity(rules);
        FoodTradeChecks.Run(rules);
        Simulation.VerifyFoodTreaty(rules);
        foreach(bool local in new[]{false,true})
        {
            var sim=Simulation.New(rules,42,[rules.Nations.Defaults[0]],new WorldSettings(Nations:1,LocalStores:local,Food:new(){Automatic=false}));
            int site=sim.FoodStoreNear(0,sim.State.Nations[0].Capital);
            float start=sim.State.Nations[0].Amount(Resource.Food);
            Require(sim.PutFood(0,site,FoodKind.Fish,3,.01f)==3&&sim.State.Nations[0].Amount(Resource.Food)==start,"Raw fish counted twice");
            Require(sim.PutFood(0,site,FoodKind.Bread,2)==2&&sim.State.Nations[0].Amount(Resource.Food)==start+2,"Bread missing");
            Require(sim.TakeFood(0,site,FoodKind.Bread,5)==2&&sim.State.Nations[0].Amount(Resource.Food)==start,"Negative stock");
            var saved=sim.Save();
            var snapshot=CampaignSnapshot.CaptureForWrite(sim.State);
            var restored=Simulation.Load(rules,saved);
            if(!local)
            {
                var migrated=Simulation.Load(rules,saved,true);
                int hall=migrated.FoodStoreNear(0,migrated.State.Nations[0].Capital);
                Require(migrated.HasLocalInventories&&migrated.FoodStock(0,hall,FoodKind.Fish)==3&&
                    migrated.FoodFreshness(0,hall,FoodKind.Fish)==.01f&&migrated.State.Nations[0].Amount(Resource.Food)==start,
                    "Lost food during local conversion");
            }
            while(sim.Day<3) {sim.Advance();restored.Advance();}
            Require(sim.Save()==restored.Save(),"Replay mismatch after food spoilage");
            Require(JsonSerializer.Serialize(snapshot.Value,Balance.Json)==saved,"Background save changed during play");
            Require(sim.FoodStock(0,site,FoodKind.Fish)==0&&sim.FoodPlan(0).History.Any(h=>h.Waste>=3)&&
                sim.FoodStock(0,site,FoodKind.OrganicWaste)>0,"Fish did not spoil");
            Console.WriteLine("Food accounting, decay, replay and detached snapshot passed, local "+local);
        }
    }
    private static void Campaigns(Balance rules)
    {
        Simulation.VerifyFoodSeasons(rules);
        foreach(bool local in new[]{false,true})
        {
            // Two missed servings during winter, then release the protected
            // stock and check that aid does not create extra food.
            var sim=Simulation.New(rules,17,world:new WorldSettings(MapSize.Small,1,LocalStores:local,
                Seasons:true,Food:new(){Spoilage=0,Automatic=false,StartingFood=2}));
            var p=sim.FoodPlan(0);
            var nation=sim.State.Nations[0];
            while(sim.Day<19)sim.Advance();
            Require(sim.CurrentSeason==Season.Winter,"No winter");
            p.EmergencyDays=30;
            p.ReleaseReserve=false;
            float held=nation.Amount(Resource.Food);
            while(sim.Day<21)sim.Advance();
            Require(p.Crisis=="Famine"&&nation.MealCoverage<.1f&&Math.Abs(nation.Amount(Resource.Food)-held)<.01,"Famine or reserve failed");
            p.ReleaseReserve=true;
            sim.SetFoodDistribution(0,FoodDistribution.Emergency);
            while(sim.Day<25)sim.Advance();
            Require(nation.MealCoverage>=.99f&&p.Crisis!="Famine"&&nation.Amount(Resource.Food)<held&&sim.Population(0)>0,"Failed to recover");
            Console.WriteLine($"Winter famine day 21, relief by day 25, local {local}, reserve {held:0.0}->{nation.Amount(Resource.Food):0.0}, meals {nation.MealCoverage:P0}.");
        }
        foreach(bool local in new[]{false,true})
        foreach(int preset in new[]{1,2,3,4,5})
        {
            int count=preset==5?8:3;
            var world=new WorldSettings(Nations:count,LocalStores:local,Seasons:true,Diplomacy:true,
                Geography:preset==3?Geography.Archipelago:Geography.Continent,
                Food:FoodSettings.Preset(preset),Ages:preset==4?new AgesSettings(8,8):new());
            var sim=Simulation.New(rules,42+preset,world:world,allComputer:true);
            int days=preset==1?48:24;
            while(sim.Day<=days)sim.Advance();
            var nations=sim.State.Nations;
            Console.WriteLine($"Preset {preset}, local {local}, {days} days, population {string.Join("/",nations.Select(n=>sim.Population(n.Id)))}, meals {string.Join("/",nations.Select(n=>n.MealCoverage.ToString("P0")))}, {sim.Food.Fields.Count} fields, {sim.Food.Plans.Values.Sum(p=>p.Hunts)} hunts.");
            Require(nations.Count>=count&&nations.All(n=>float.IsFinite(n.Amount(Resource.Food))&&n.Amount(Resource.Food)>=0)&&
                sim.Food.Stores.Values.SelectMany(s=>s.Lots).All(l=>l.Amount>0&&float.IsFinite(l.Amount)&&l.Freshness is >0 and <=1.0001f),"Invalid campaign stocks");
            Require(nations.Any(n=>sim.Population(n.Id)>0),"Total extinction");
            if(preset==1)
            {
                var loaded=Simulation.Load(rules,sim.Save());
                for(int i=0;i<rules.TickRate*rules.SecondsPerDay;i++){sim.Advance();loaded.Advance();}
                string FoodState(Simulation w)=>JsonSerializer.Serialize(w.Food,Balance.Json);
                Require(FoodState(sim)==FoodState(loaded),"Day 48 replay diverged");
            }
        }
    }
}
