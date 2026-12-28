namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifyFoodFrontier(Balance rules)
    {
        foreach(bool local in new[]{false,true})
        {
            var game=New(rules,42,world:new WorldSettings(Nations:3,LocalStores:local,Seasons:true,Diplomacy:true,
                Food:new(),Ages:new(9,16,true,.25f)),allComputer:true);
            var recipes=new HashSet<string>();
            int low=0,companyDays=0,meals=0,maxPop=0;
            for(int day=1;day<=144;day++)
            {
                while(game.Day==day)
                {
                    game.Advance();
                    if(game.Tick%rules.TickRate!=0)continue;
                    foreach(var workshop in game.Food.Workshops.Values)
                        if(workshop.LastRecipe.Length!=0)recipes.Add(workshop.LastRecipe);
                }
                foreach(var n in game.State.Nations.Where(n=>n.AbsorbedBy==null))
                {
                    int people=game.Population(n.Id);
                    maxPop=Math.Max(people,maxPop);
                    if(people==0)continue;
                    meals++;
                    if(n.MealCoverage<.99f)low++;
                }
                companyDays+=game.State.Companies.Values.Count(c=>!c.Archived);
                if(day%48==0)
                    Console.WriteLine($"Local {local}, after {day} days. "+string.Join(" / ",game.State.Nations.Select(n=>$"N{n.Id} age {game.CurrentAge(n.Id)} pop {game.Population(n.Id)} stock {n.Amount(Resource.Food):0} farms {game.Food.Fields.Values.Count(x=>x.Nation==n.Id)} animals {game.Food.Herds.Values.Where(x=>x.Nation==n.Id).Sum(x=>x.Count)}")));
            }
            int output=game.Food.Workshops.Values.Sum(w=>w.Batches);
            var installed=game.Food.Workshops.Values.SelectMany(w=>w.Installed).Distinct().Order().ToArray();
            Console.WriteLine($"Local {local}, peak nation {maxPop}, {low}/{meals} nation-days below 99% meals, {companyDays} company-days, {output} batches. Installed {string.Join(',',installed)}, pending {game.State.Buildings.Values.Count(b=>b.Improvement?.Addition!=null)}. Recipes observed {string.Join(',',recipes.Order())}.");
            if(low>meals*.2 || maxPop<20 || output==0 || installed.Length==0 ||
                !FoodWorks.Recipes.Any(r=>r.Facility!=FoodFacility.Hearth && recipes.Contains(r.Id)) || !game.State.Nations.Any(n=>game.CurrentAge(n.Id)>9))
                throw new InvalidOperationException("Industrial nations did not develop a stable food economy.");
        }
    }
}
