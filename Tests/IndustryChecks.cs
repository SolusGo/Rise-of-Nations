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
        Simulation.VerifyFoodTransport(rules);
    }
}

namespace Sovereign.Core
{
    public sealed partial class Simulation
    {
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
                nation.Stock[(int)material] = 200;
            float paid = nation.Amount(Resource.Wood);
            Require(game.AddFoodFacility(0,hall.Id,FoodFacility.Cache)==null &&
                nation.Amount(Resource.Wood) == paid-4 && hall.Improvement != null, "Annex price or construction order");
            game.WorkOnImprovement(staff[0],hall,hall.Improvement!,2);
            Require(kitchen.Installed.Count == 0, "Annex operating before completion");
            game.WorkOnImprovement(staff[0],hall,hall.Improvement!,2);
            Require(kitchen.Installed.Contains(FoodFacility.Cache) && game.Preservation(0,0,FoodKind.RawMeat)>1, "Cache not insulating");
            var station = game.AddBuilding(0,BuildingKind.PowerStation,hall.Position+new Point(14,0),1);
            for (int i=0; i<2; i++)
            {
                var b = i==0 ? hall : station;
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
                if (f != FoodFacility.Hearth && !kitchen.Installed.Contains(f)) kitchen.Installed.Add(f);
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
                Require(game.SetFoodOrder(0,hall.Id,FoodOrder.Fixed,recipe.Id,1), "Recipe missing " + recipe.Id);
                for (int i=0;i<recipe.Seconds+1;i++) game.TickIndustry();
                Require(kitchen.Order==FoodOrder.Suspended && kitchen.LastRecipe==recipe.Id &&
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
            Console.WriteLine($"Controlled {FoodWorks.Recipes.Length} recipes, paid construction, grid fuel, cooling and power failure passed.");
        }
    }
}
