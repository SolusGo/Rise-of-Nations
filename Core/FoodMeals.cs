namespace Sovereign.Core;

public sealed partial class Simulation
{
    // Close pending production and freight debits before opening the meal pass.
    // Only food actually withdrawn during that pass contributes to diet variety.
    private void AccountMeals(int nation, bool served)
    {
        if (!HasFood) return;
        foreach (var store in Food.Stores.Values)
            if (store.Nation == nation && (store.Site == 0 || State.Buildings.ContainsKey(store.Site)))
                Reconcile(store, served);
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

    private Dictionary<int, float>? IndividualMeals(int nation, Citizen[] population, float average, Dictionary<int,float>? local)
    {
        if (!SplitMeals(nation) || average >= 1) return null;
        var mode = FoodPlan(nation).Distribution;
        Dictionary<int,float>? meals = null;
        foreach (var group in population.Where(c => !EatsProvisions(c)).GroupBy(c => local == null ? 0 : MealLocation(c)))
        {
            float fraction = local?[group.Key] ?? average;
            if (fraction is <= 0 or >= 1) continue;
            int favoured = group.Count(c => Favoured(c, mode));
            var split = MealShares(group.Count(), favoured, fraction);
            if (split.Regular == split.Priority) continue;
            meals ??= new();
            foreach (var person in group) meals[person.Id] = Favoured(person, mode) ? split.Priority : split.Regular;
        }
        return meals;
    }
}
