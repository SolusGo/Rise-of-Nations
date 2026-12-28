using Sovereign.Core;
using System.Text.Json;

// Keep the opening population, map and seed fixed. Each run uses the real campaign,
// job assignment, consumption, production, travel and AI ticks.
public static class FoodOpenings
{
    public static void Run(Balance rules)
    {
        const int days=4;
        var catalog=rules.Nations;
        var profiles=catalog.Governments.Select((p,index)=>
            (catalog.Defaults[index%3] with {Government=p.Key,
                Traits=p.Value.Traits.Where(t=>catalog.Traits[t].ExclusiveTo==p.Key).Take(2).ToArray()}).Clean(catalog)).ToArray();
        if (profiles.Length!=144) throw new InvalidOperationException("Incomplete government roster.");
        foreach(bool local in new[]{false,true})
        {
            int runs=0;
            float reserve=float.MaxValue;
            Simulation Exercise(NationProfile[] nations,int age=0,bool classic=false)
            {
                var world=new WorldSettings(LocalStores:local,Ages:age>0?new AgesSettings(age,age):null,
                    Food:classic?FoodSettings.Preset(0):new FoodSettings());
                var game=Simulation.New(rules,42,nations,world,allComputer:true);
                if (game.HasFood==classic) throw new InvalidOperationException($"Incorrect food mode, Classic {classic}.");
                foreach (var n in game.State.Nations)
                    if (game.Population(n.Id)!=5 || n.Profile?.Government!=nations[n.Id].Government)
                        throw new InvalidOperationException($"Wrong founders for {nations[n.Id].Government}, Age {age}.");
                while(game.Day<=days) game.Advance();
                foreach(var n in game.State.Nations)
                {
                    float stock=n.Amount(Resource.Food);
                    if(game.Population(n.Id)<5 || !float.IsFinite(stock) || stock<=0 || age>0 && game.Studies(n.Id).Age!=age)
                        throw new InvalidOperationException($"Failed after {days} days, {n.Profile?.Government}, Age {age}, Local {local}, Classic {classic}, residents {game.Population(n.Id)}, food {stock}.");
                    reserve=Math.Min(stock,reserve);
                }
                runs++;
                return game;
            }
            foreach(var batch in profiles.Chunk(3)) Exercise(batch);
            Console.WriteLine($"Local {local}: {profiles.Length} Standard governments passed {days} days. Minimum food {reserve:0.00}.");
            for(int age=1;age<=16;age++) Exercise(catalog.Defaults,age);
            var classic=Exercise(catalog.Defaults,classic:true);
            var legacy=Simulation.New(rules,42,catalog.Defaults,new WorldSettings(LocalStores:local),allComputer:true);
            while(legacy.Day<=days) legacy.Advance();
            if(JsonSerializer.Serialize(legacy.State.Nations,Balance.Json)!=JsonSerializer.Serialize(classic.State.Nations,Balance.Json) ||
                JsonSerializer.Serialize(legacy.State.Citizens,Balance.Json)!=JsonSerializer.Serialize(classic.State.Citizens,Balance.Json) ||
                JsonSerializer.Serialize(legacy.State.Buildings,Balance.Json)!=JsonSerializer.Serialize(classic.State.Buildings,Balance.Json))
                throw new InvalidOperationException($"Classic opening diverged from legacy, Local {local}.");
            Console.WriteLine($"Local {local}: fixed Ages 1–16 and Classic parity passed. {runs} campaigns plus legacy, minimum food {reserve:0.00}.");
        }
    }
}
