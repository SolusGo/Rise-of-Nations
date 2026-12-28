using Sovereign.Core;

public static class IndustryChecks
{
    public static void Run(Balance rules)
    {
        foreach (bool local in new[] { false, true })
        {
            var game = Simulation.New(rules, 42, world: new WorldSettings(LocalStores: local, Food: new FoodSettings { Automatic=false }));
            var hall = game.State.Buildings.Values.First(b => b.Kind == BuildingKind.TownHall && b.Nation == 0);
            float before = game.State.Nations[0].Amount(Resource.Food);
            game.PutFood(0, hall.Id, FoodKind.GameMeat, 3);
            if (!game.SetFoodOrder(0, hall.Id, FoodOrder.Fixed, "roast-game", 1)) throw new Exception("Hearth unavailable");
            for (int i = 0; i < rules.TickRate; i++) game.Advance();
            if (game.Food.Workshops[hall.Id].Progress != 1 || game.FoodStock(0,hall.Id,FoodKind.GameMeat) != 3)
                throw new Exception("Incomplete batch consumed stock");
            var copy = Simulation.Load(rules, game.Save());
            for (int i = 0; i < rules.TickRate * 2; i++) { game.Advance(); copy.Advance(); }
            if (game.Save() != copy.Save() || game.Food.Workshops[hall.Id].Batches != 1 ||
                game.FoodStock(0, hall.Id, FoodKind.GameMeat) != 1 || game.FoodStock(0, hall.Id, FoodKind.CookedMeat) != 2 ||
                Math.Abs(game.State.Nations[0].Amount(Resource.Food) - before - 2) > .001f)
                throw new Exception($"Hearth conversion or reload failed. Local {local}");
            Console.WriteLine($"Hearth batch and reload matched. Local {local}");
        }
        Simulation.VerifyFoodIndustry(rules);
        Simulation.VerifyAutomaticFoodChain(rules);
        Simulation.VerifyLocalFoodChain(rules);
        Simulation.VerifyFoodTransport(rules);
    }
}

namespace Sovereign.Core
{
    public sealed partial class Simulation
    {
        internal static void VerifyAutomaticFoodChain(Balance rules)
        {
            var game=New(rules,42,world:new WorldSettings(Nations:2,Ages:new(16,16),Food:new FoodSettings {Automatic=false}));
            var owner=game.State.Nations[1];
            var hall=game.State.Buildings.Values.Single(b=>b.Nation==1&&b.Kind==BuildingKind.TownHall);
            var kitchen=game.Food.Workshops[hall.Id];
            var station=game.AddBuilding(1,BuildingKind.PowerStation,hall.Position+new Point(12,0),1);
            foreach(Resource m in new[]{Resource.Wood,Resource.Stone,Resource.Fuel,Resource.Steel,Resource.Tools})
                owner.Stock[(int)m]=200;
            foreach(var def in FoodWorks.Facilities.Values)
                if(def.Technology!=null)owner.Research.Completed.Add(def.Technology);
            foreach(var site in new[]{hall,station})
            {
                var worker=game.AddCitizen(1,game.BuildingEntrance(site),25);
                worker.Workplace=site.Id;
                worker.Activity=Activity.Working;
            }
            while(game.Population(1)<18)game.AddCitizen(1,game.BuildingEntrance(hall),25);
            game.RefreshPeople();
            game.RefreshAssignments();
            game.PutFood(1,hall.Id,FoodKind.Compost,6);
            game.PutFood(1,hall.Id,FoodKind.Seeds,4);
            float before=owner.Amount(Resource.Food);
            // Invoke the actual AI review and its assigned builder, fast-forwarding only work time.
            for(int i=0;i<5;i++)
            {
                game.DayIndustry();
                if(hall.Improvement?.Addition==null)throw new Exception($"No automatic addition at stage {i}");
                var builder=game.State.Citizens.Values.Single(c=>c.KitchenBuilder&&c.Workplace==hall.Id);
                game.WorkOnImprovement(builder,hall,hall.Improvement,hall.Improvement.Seconds);
                game.State.Tick+=(long)(rules.SecondsPerDay*rules.TickRate*3);
            }
            if(!kitchen.Installed.Contains(FoodFacility.Fabricator))
                throw new Exception("AI supply chain incomplete "+string.Join(", ",kitchen.Installed));
            game.DistrictPower(owner,[station,hall]);
            for(int i=0;i<55&&game.FoodStock(1,hall.Id,FoodKind.FabricatedMeals)==0;i++)game.TickIndustry();
            if(game.FoodStock(1,hall.Id,FoodKind.FabricatedMeals)!=24 || owner.Amount(Resource.Food)<=before ||
                owner.Amount(Resource.Fuel)>=200 || owner.Amount(Resource.Tools)>=200)
                throw new Exception($"Failed to fabricate meals · {kitchen.Reason} · {kitchen.LastRecipe}");
            Console.WriteLine("AI built five stages from fertiliser to fabrication. Automatic powered chain delivered 24 meals.");
        }

        internal static void VerifyFoodIndustry(Balance rules)
        {
            static void Require(bool condition, string message)
            {
                if (!condition) throw new InvalidOperationException(message);
            }
            var game = New(rules, 42, world:new WorldSettings(Ages:new AgesSettings(16,16), Food:new FoodSettings {Automatic=false}));
            var nation = game.State.Nations[0];
            var hall = game.State.Buildings.Values.First(b => b.Kind == BuildingKind.TownHall && b.Nation == 0);
            var kitchen = game.Food.Workshops[hall.Id];
            var staff = game.State.Citizens.Values.Where(c => c.Nation == 0).ToArray();
            foreach (Resource material in new[] { Resource.Fuel, Resource.Stone, Resource.Tools, Resource.Steel, Resource.Wood })
                nation.Stock[(int)material] = 500;
            float paid = nation.Amount(Resource.Wood);
            Require(game.AddFoodFacility(0,hall.Id,FoodFacility.Cache)==null &&
                nation.Amount(Resource.Wood) == paid-4 && hall.Improvement != null, "Annex price or construction order");
            game.WorkOnImprovement(staff[0],hall,hall.Improvement!,2);
            Require(kitchen.Installed.Count == 0, "Annex operating before completion");
            game.WorkOnImprovement(staff[0],hall,hall.Improvement!,2);
            Require(kitchen.Installed.Contains(FoodFacility.Cache) && game.Preservation(0,0,FoodKind.RawMeat)>1, "Cache not insulating");
            var station = game.AddBuilding(0,BuildingKind.PowerStation,hall.Position+new Point(14,0),1);
            var shore = Enumerable.Range(1,20000).Select(i => Point.Polar(i * 2.399f,MathF.Sqrt(i)*game.Terrain.Half/142))
                .First(p => game.Terrain.Walkable(p) && game.Berth(p)!=null);
            var dock = game.AddBuilding(0,BuildingKind.Dock,shore,1);
            game.RefreshWorkshops();
            for (int i=0; i<3; i++)
            {
                var b = i==0 ? hall : i==1 ? station : dock;
                staff[i].Position = game.BuildingEntrance(b);
                staff[i].Workplace = b.Id;
                staff[i].Activity = Activity.Working;
            }
            game.RefreshAssignments();
            game.RefreshPeople();
            foreach (var (f,def) in FoodWorks.Facilities)
            {
                if (def.Technology != null)
                {
                    Require(AgeBook.Current.ById.ContainsKey(def.Technology), $"Unknown research for {f}");
                    nation.Research.Completed.Add(def.Technology);
                }
                if (f==FoodFacility.Hearth || f==FoodFacility.Cache)continue;
                var site=f==FoodFacility.Watermill ? dock:hall;
                string? problem=game.AddFoodFacility(0,site.Id,f);
                Require(problem==null && site.Improvement?.Addition==f,$"Cannot order {f} · {problem}");
                game.WorkOnImprovement(staff[3],site,site.Improvement!,def.Seconds);
                Require(game.Food.Workshops[site.Id].Installed.Contains(f) &&
                    game.AdditionProblem(0,site,f)!=null,$"Missing or duplicate {f}");
            }
            float fuel = nation.Amount(Resource.Fuel);
            game.DistrictPower(nation,[station,hall]);
            Require(game.FoodPowered(hall,kitchen) && nation.Amount(Resource.Fuel)<fuel, "Cold room bypassed power grid");
            for (int i=0;i<10;i++) game.TickIndustry();
            float full = game.Preservation(0,0,FoodKind.FrozenFood);
            Require(full>20 && game.ColdChain(0,hall.Id), "No powered cold chain");
            kitchen.PowerOff=true;
            game.TickIndustry();
            float partial=game.Preservation(0,0,FoodKind.FrozenFood);
            Require(partial>2 && partial<full, "Cold reserve lost instantly or never warmed");
            for (int i=0;i<40;i++) game.TickIndustry();
            Require(game.Preservation(0,0,FoodKind.FrozenFood)<=2 && !game.ColdChain(0,hall.Id), "Free cold storage during outage");
            kitchen.PowerOff=false;
            foreach (var recipe in FoodWorks.Recipes)
            {
                foreach(var (k,qty) in recipe.Inputs)
                    Require(game.PutFood(0,hall.Id,k,qty)==qty,"Insufficient recipe test space");
                float before=game.FoodStock(0,hall.Id,recipe.Output);
                float edible=nation.Amount(Resource.Food);
                float net=FoodCatalog.Get(recipe.Output).Nutrition*recipe.Yield -
                    recipe.Inputs.Sum(i=>FoodCatalog.Get(i.Kind).Nutrition*i.Amount);
                float material=recipe.Material is { } m ? nation.Amount(m) : 0;
                var inputs=recipe.Inputs.Select(i=>game.FoodStock(0,hall.Id,i.Kind)).ToArray();
                int site=recipe.Facility==FoodFacility.Watermill ? dock.Id : hall.Id;
                var workshop=game.Food.Workshops[site];
                Require(game.SetFoodOrder(0,site,FoodOrder.Fixed,recipe.Id,1), "Recipe missing " + recipe.Id);
                for (int i=0;i<recipe.Seconds+1;i++) game.TickIndustry();
                Require(workshop.Order==FoodOrder.Suspended && workshop.LastRecipe==recipe.Id &&
                    Math.Abs(game.FoodStock(0,hall.Id,recipe.Output)-before-recipe.Yield)<.001f &&
                    Math.Abs(nation.Amount(Resource.Food)-edible-net)<.001f, $"Output error {recipe.Id} {kitchen.Reason}");
                if (recipe.Material is { } cost)
                    Require(Math.Abs(material-nation.Amount(cost)-recipe.Cost)<.001f, "Operating payment " + recipe.Id);
                for (int i=0;i<inputs.Length;i++)
                    Require(Math.Abs(inputs[i]-recipe.Inputs[i].Amount-game.FoodStock(0,hall.Id,recipe.Inputs[i].Kind))<.001f,
                        "Missing debit " + recipe.Id);
            }
            float remaining = game.FoodStock(0,hall.Id,FoodKind.GameMeat);
            game.SetFoodOrder(0,hall.Id,FoodOrder.Reserve,"roast-game",1000);
            game.TickIndustry();
            Require(game.FoodStock(0,hall.Id,FoodKind.GameMeat)==remaining, "Reserve violated");
            Console.WriteLine($"Controlled {FoodWorks.Recipes.Length} recipes, {FoodWorks.Facilities.Count-1} paid annexes, grid fuel, cooling and power failure passed.");
        }
    }
}
