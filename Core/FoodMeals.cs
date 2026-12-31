namespace Sovereign.Core;

public sealed partial class Simulation
{
    // Close pending production and freight debits before opening the meal pass.
    // Only food actually withdrawn during that pass contributes to diet variety.
    // No sites or pantries are created or transferred during this nation's
    // serving pass. Reconcile the same stores in the same order afterwards.
    private readonly List<List<FoodStore>> _mealPantries=[];
    private List<FoodStore> BeginMealAccounts(int nation,ref int indexed)
    {
        while(_mealPantries.Count<State.Nations.Count)_mealPantries.Add([]);
        if(HasFood && indexed!=Food.Stores.Count)
        {
            // Preserve the store enumeration order. A new depot opened by
            // maintenance or retail needs to participate on the same day.
            foreach(var group in _mealPantries)group.Clear();
            foreach(var store in Food.Stores.Values)
                if((uint)store.Nation<State.Nations.Count)_mealPantries[store.Nation].Add(store);
            indexed=Food.Stores.Count;
        }
        var pantries=_mealPantries[nation];
        for(int i=pantries.Count-1;i>=0;i--)
            if(pantries[i].Site!=0 && !State.Buildings.ContainsKey(pantries[i].Site))pantries.RemoveAt(i);
        foreach(var pantry in pantries)Reconcile(pantry);
        return pantries;
    }

    private bool Favoured(Citizen c, FoodDistribution mode) => mode switch
    {
        FoodDistribution.VulnerableFirst => !c.Adult || c.Age >= Rules.RetirementAge || c.Health < 70 || c.Hunger > 56,
        FoodDistribution.CiviliansFirst => c.Unit == null,
        FoodDistribution.MilitaryFirst => c.Unit != null,
        _ => false
    };

    private bool SplitMeals(int nation) => HasFood && FoodPlan(nation).Distribution is
        FoodDistribution.VulnerableFirst or FoodDistribution.MilitaryFirst or FoodDistribution.CiviliansFirst;

    // A double share is capped at one meal. Once that cap is reached, the
    // entire remainder goes to the other diners, including rounding residuals.
    private static (float Regular, float Priority) MealShares(int diners, int favoured, float fraction)
    {
        if (diners == 0 || favoured == 0 || favoured == diners || fraction >= 1) return (fraction, fraction);
        float available = diners * fraction;
        float priority = Math.Min(1, 2 * available / (diners + favoured));
        return (Math.Clamp((available - priority * favoured) / (diners - favoured), 0, 1), priority);
    }

    private Dictionary<int, float>? IndividualMeals(int nation, Citizen[] population, float average,
        Dictionary<int,float>? local, DailyGroups groups)
    {
        if (!SplitMeals(nation) || average >= 1) return null;
        var mode = FoodPlan(nation).Distribution;
        Dictionary<int,float>? meals = null;
        // Local distribution already grouped these diners. Sharing field
        // packs affects only soldiers who always eat from their provisions.
        if (local is null)
        {
            groups.Clear();
            foreach (var c in population)
                if (!EatsProvisions(c)) groups.Add(0, c);
        }
        for (int i = 0; i < groups.Count; i++)
        {
            var group = groups[i];
            float fraction = local?[MealLocation(group[0])] ?? average;
            if (fraction is <= 0 or >= 1) continue;
            int favoured = 0;
            foreach (var person in group)
                if (Favoured(person, mode)) favoured++;
            var split = MealShares(group.Count, favoured, fraction);
            if (split.Regular == split.Priority) continue;
            meals ??= new();
            foreach (var person in group) meals[person.Id] = Favoured(person, mode) ? split.Priority : split.Regular;
        }
        return meals;
    }
}
