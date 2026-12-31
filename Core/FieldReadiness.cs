namespace Sovereign.Core;

public enum SupplyCondition { Supplied, Low, Short, Weakened, Critical }

public sealed partial class Simulation
{
    // Effort is a fraction of a standard meal. Accumulate from accepted
    // movement and actual attacks, never from an order or a blocked path.
    private void AddFieldEffort(Citizen soldier, float effort)
    {
        if (UsesFieldRations(soldier))
            soldier.FieldEffort = Math.Min(Rules.Service.ExtraMealLimit, soldier.FieldEffort + effort);
    }

    private float MealDue(Citizen person, float standard) =>
        (person.Field?.Horse>0?1.35f:1) * standard * (UsesFieldRations(person)?
            (Conserving(person) ? .85f : 1) + person.FieldEffort:1);

    public float FieldMeal(Citizen soldier) => MealDue(soldier,
        Rules.Meal * (PolicyActive(soldier.Nation, CivicPolicy.Rationing) ? .86f : 1));

    public float FieldDays(Citizen soldier) => soldier.Rations / FieldMeal(soldier);

    public SupplyCondition Readiness(Citizen soldier)
    {
        if (!UsesFieldRations(soldier)) return SupplyCondition.Supplied;
        return soldier.ShortMeals switch
        {
            >= 4 => SupplyCondition.Critical,
            >= 2 => SupplyCondition.Weakened,
            1 => SupplyCondition.Short,
            _ => FieldDays(soldier) < 1 ? SupplyCondition.Low : SupplyCondition.Supplied
        };
    }

    private float ShortageFactor(Citizen person, float weakened, float critical) =>
        person.ShortMeals < 2 || !UsesFieldRations(person) ? 1 : person.ShortMeals < 4 ? weakened : critical;

    private void ReviewFieldMeal(Citizen soldier, float portion)
    {
        soldier.FieldEffort = 0;
        int before = soldier.ShortMeals;
        // Brief or tiny partial meals must not trigger a cascade of penalties.
        soldier.ShortMeals = portion >= .99f ? Math.Max(0, before - 2) :
            portion < .75f ? Math.Min(before + 1, Rules.Service.DesertionDays) : before;
        if (before < 4 && soldier.ShortMeals >= 4 && soldier.Company == 0)
            Tell(soldier.Nation, $"{soldier.PersonalName} is critically short of food. Return to a stocked depot.");
    }

    private void CheckDesertion(Citizen soldier)
    {
        if (soldier.ShortMeals < Rules.Service.DesertionDays || soldier.Hunger < 95 ||
            soldier.Health <= 0 || soldier.Activity == Activity.Fighting || !UsesFieldRations(soldier) ||
            soldier.Rations >= Rules.Meal || soldier.Cargo > .001f) return;
        int company = soldier.Company;
        string assignment = State.Companies.TryGetValue(company, out var force) ? force.Name : UnitName(soldier.Unit!.Value);
        // Leave a living civilian at this position. Normal discharge clears
        // orders, membership and equipment and conserves any carried food.
        if (Discharge(soldier.Nation, [soldier.Id], desertion: true) == 0) return;
        soldier.ReenlistAfter = Day + 3;
        string cause = $"Deserted {assignment} after prolonged hunger";
        Record(HistoricalEventKind.MilitaryService, soldier.Nation, soldier.Id, soldier.PersonalName,
            soldier.Position, cause, company);
        Tell(soldier.Nation, $"{soldier.PersonalName} deserted {assignment} after prolonged hunger. See Chronicle.");
    }
}
