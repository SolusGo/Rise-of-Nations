namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifyFoodTreaty(Balance rules)
    {
        var game=New(rules,42,world:new WorldSettings(Nations:2,Diplomacy:true,Food:new(){Automatic=false}));
        var treaty=new Treaty{Id=game.State.NextId++,Kind=TreatyKind.GrainSupply,Proposer=0,Receiver=1,Since=1,Expires=30};
        game.State.Treaties.Add(treaty.Id,treaty);
        game.PutFood(1,0,FoodKind.Berries,6,.5f);
        game.FoodPlan(1).Trade=FoodTrade.ExportBan;
        game.SettleSupply(treaty);
        if(game.FoodStock(0,0,FoodKind.Berries)>0||game.FoodPlan(1).Exports!=0)
            throw new InvalidOperationException("National treaty bypassed export ban");
        game.FoodPlan(1).Trade=FoodTrade.Surplus;
        game.SettleSupply(treaty);
        if(game.FoodStock(0,0,FoodKind.Berries)!=6||game.FoodStock(1,0,FoodKind.Berries)!=0||
            game.FoodFreshness(0,0,FoodKind.Berries)!=.5f||game.FoodPlan(0).Imports!=6)
            throw new InvalidOperationException("National treaty lost food");
        Console.WriteLine("National grain agreement respected export policy, quantity and freshness.");
    }

    internal static void VerifyFoodSeasons(Balance rules)
    {
        HashSet<WildRegion> pending=[WildRegion.Arid,WildRegion.Cold];
        for(int seed=41;seed<80&&pending.Count>0;seed++)
        {
            bool polar=seed>42;
            var game=New(rules,seed,world:new WorldSettings(polar?MapSize.Large:MapSize.Standard,polar?9:6,LocalStores:true,Seasons:true,
                Geography:Geography.Continent,Food:new(){Seasons=2,StartingLivestock=true,Focus=FoodFocus.Livestock},
                Ages:new AgesSettings(9,9)),allComputer:true);
            var matching=game.State.Nations.Where(n=>pending.Contains(game.Habitat(n.Capital))).ToList();
            if(matching.Count==0)continue;
            while(game.Day<26)game.Advance();
            foreach(var nation in matching)
            {
                var region=game.Habitat(nation.Capital);
                int n=nation.Id;
                var winter=game.FoodPlan(n).History.Where(d=>d.Day>=19&&d.Day<=24).ToList();
                Console.WriteLine($"Industrial livestock, seed {seed} nation {n}, {region}, 2x seasonal effects, day {game.Day}, {game.Population(n)} people, {game.Food.Herds.Values.Where(h=>h.Nation==n).Sum(h=>h.Count)} animals, {game.Food.Fields.Values.Count(f=>f.Nation==n)} fields, minimum winter stock {winter.Min(d=>d.Edible):0.0}, meals {nation.MealCoverage:P0}.");
                if(game.Population(n)<5||winter.Count!=6||nation.MealCoverage<.95f)throw new InvalidOperationException("Unsustainable AI winter");
                pending.Remove(region);
            }
        }
        if(pending.Count>0)throw new InvalidOperationException("Climate not tested");
    }
}
