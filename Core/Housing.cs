namespace Sovereign.Core;

public readonly record struct HousingZone(Point Min, Point Max)
{
    public Point Center => Point.Lerp(Min, Max, 0.5f);
    public bool Contains(Point p, float setback = 0) => p.X >= Min.X + setback && p.X <= Max.X - setback &&
        p.Y >= Min.Y + setback && p.Y <= Max.Y - setback;
}

public sealed partial class Simulation
{
    public bool DesignateHousing(int nation, Point a, Point b)
    {
        var zone = new HousingZone(new Point(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y)),
            new Point(Math.Max(a.X, b.X), Math.Max(a.Y, b.Y)));
        if (zone.Max.X - zone.Min.X < 8 || zone.Max.Y - zone.Min.Y < 8)
            return false;
        State.Nations[nation].HousingArea = zone;
        return true;
    }

    public void ClearHousing(int nation) => State.Nations[nation].HousingArea = null;

    private void UpdatePopulation(Nation nation, Citizen[] people, float foodCoverage)
    {
        var living = people.Where(c => c.Health > 0).ToArray();
        int count = living.Length, limit = Beds(nation.Id);
        nation.MealCoverage = foodCoverage;
        if (count == 0)
            return;
        if (foodCoverage < 0.99f)
            Tell(nation.Id, $"Food shortage. {foodCoverage:P0} of meals were served.");
        nation.CrowdedDays = count > limit ? nation.CrowdedDays + 1 : 0;
        float happiness = living.Average(c => c.Happiness);
        if (nation.CrowdedDays >= 3 && happiness < 41 && count > limit)
        {
            var migrant = living.Where(c => !c.Reserved && c.Unit is null && c.Embarked == 0 && c.Id != nation.Leader?.Citizen && c.Happiness < 43)
                .OrderBy(c => c.Home != 0).ThenBy(c => c.Happiness).FirstOrDefault();
            if (migrant is not null)
            {
                if (HasLocalInventories)
                {
                    BeginRelocation(migrant, "Overcrowding");
                    nation.BirthProgress = Math.Max(0, nation.BirthProgress - .5f);
                    return;
                }
                State.Citizens.Remove(migrant.Id);
                Record(HistoricalEventKind.Departure, nation.Id, migrant.Id, migrant.PersonalName, migrant.Position, "Overcrowding");
                Tell(nation.Id, $"{migrant.PersonalName} left because of overcrowding and low morale.");
                nation.BirthProgress = Math.Max(0, nation.BirthProgress - 0.5f);
                return;
            }
        }

        if (HasLocalInventories && (count > limit || happiness < 58))
        {
            var uncomfortable = living.Where(c => c.Home != 0 && c.Happiness < 54 && c.Migration is null &&
                    State.Buildings.TryGetValue(c.Home, out var home) && Residents(home.Id) > Capacity(home))
                .OrderBy(c => c.Happiness).FirstOrDefault(c => c.Id != nation.Leader?.Citizen && c.Unit is null && c.Adult);
            if (uncomfortable is not null) BeginRelocation(uncomfortable, "Overcrowding");
        }

        var parents = living.Where(c => c.Adult && c.Age < 60 && c.Hunger < 26).ToArray();
        float reserve = FoodDays(nation.Id, count);
        if (foodCoverage < 0.99f || reserve < 0.8f || happiness < 52 || parents.Length < 2)
        {
            nation.BirthProgress = Math.Max(0, nation.BirthProgress - 0.4f);
            return;
        }
        float space = count < limit ? 1 : count == limit ? 0.14f : Math.Max(0.015f, 0.075f / (count - limit));
        float prosperity = Math.Clamp(reserve / 4, 0.65f, 1.40f);
        nation.BirthProgress += space * prosperity * Policy(nation.Id).Factor(NationEffect.Growth) *
            ResearchFactor(nation.Id, NationEffect.Growth) / Rules.BirthIntervalDays;
        if (nation.BirthProgress < 1)
            return;
        var home = State.Buildings.Values.FirstOrDefault(b => b.Nation == nation.Id && b.Complete &&
            b.Health > 0 && Capacity(b) > Residents(b.Id));
        var parent = parents.OrderByDescending(c => home is not null && c.Home == home.Id)
            .ThenBy(c => RandomInt(c.Id + Day * 1049, 32768)).First();
        Point location = home is null ? parent.Position : Entrance(home, State.NextId);
        var child = AddCitizen(nation.Id, location, 0, parent);
        child.Home = home?.Id ?? 0;
        Record(HistoricalEventKind.Birth, nation.Id, child.Id, child.PersonalName, location, "Birth into the household", parent.Id);
        nation.LastBirthDay = Day;
        nation.BirthProgress -= 1;
        Tell(nation.Id, $"{child.PersonalName} was born.");
    }
}
