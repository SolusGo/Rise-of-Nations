namespace Sovereign.Core;

// Receipts belong to the people who paid. Two adults can contribute to a
// purchase without duplicating its cost on each family member's account.
public readonly record struct DailyBudget(int Nation, float Gross, float Tax, float Unpaid,
    float Grain, float Clothes, float Furnishings, bool ShortMeal)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public float Commission { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public float Contribution { get; init; }
}

public sealed record HouseholdReport(Citizen[] Members, float Savings, float Gross, float Tax, float Unpaid,
    float Grain, float Clothes, float Furnishings, int ShortMeals, int ClothingDue)
{
    public float Commission { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public float Contribution { get; init; }
    public float TakeHome => Gross - Tax + Commission;
    public float Purchases => Grain + Clothes + Furnishings;
}

public sealed partial class Simulation
{
    // On-demand only. Regroup current residents by the same key the retail
    // system uses. Leave former countries' transactions out after a transfer.
    public HouseholdReport[] InspectHouseholds(int viewer, int nation)
    {
        if ((uint)nation >= State.Nations.Count || viewer != -1 && viewer != nation) return [];
        var reports = new List<HouseholdReport>();
        bool current = State.Nations[nation].Money.BudgetDay == Day;
        foreach (var group in State.Citizens.Values.Where(p => p.Nation == nation && p.Health > 0).GroupBy(HouseholdAccount))
        {
            float savings = 0, gross = 0, commission = 0, contribution = 0, tax = 0, unpaid = 0, grain = 0, clothes = 0, furnishings = 0;
            int shortMeals = 0, clothingDue = 0;
            foreach (var person in group)
            {
                savings += person.Wealth;
                if (HasLocalInventories && person.Embarked == 0 && (person.LastClothedDay == 0 || Day - person.LastClothedDay > 4))
                    clothingDue++;
                var budget = person.LastBudget;
                if (!current || budget.Nation != nation) continue;
                gross += budget.Gross;
                commission += budget.Commission;
                contribution += budget.Contribution;
                tax += budget.Tax;
                unpaid += budget.Unpaid;
                grain += budget.Grain;
                clothes += budget.Clothes;
                furnishings += budget.Furnishings;
                if (budget.ShortMeal) shortMeals++;
            }
            reports.Add(new(group.ToArray(), savings, gross, tax, unpaid, grain, clothes, furnishings, shortMeals, clothingDue) { Commission = commission, Contribution = contribution });
        }
        return reports.ToArray();
    }
}
