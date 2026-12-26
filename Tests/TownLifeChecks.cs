namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifyTownLife(Balance rules)
    {
        static void Check(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException(message);
        }
        var sim = New(rules, 42, world: new WorldSettings(Diplomacy: true, LivingPopulation: true, LocalStores: true));
        var country = sim.State.Nations[0];
        country.Computer = false;
        country.MealCoverage = .5f;
        var original = sim.State.Citizens.Values.First(c => c.Nation == 0).Culture;
        var other = original == Culture.Heath ? Culture.Orchard : Culture.Heath;
        (Settlement Town, Citizen[] People) District(string name, Culture origin, int offset)
        {
            var location = country.Capital + new Point(offset, 15);
            var home = sim.AddBuilding(0, BuildingKind.House, location, 1);
            var town = sim.AddSettlement(0, location, home.Id, name);
            home.Settlement = town.Id;
            town.Tier = SettlementTier.Town;
            town.Residents = 6;
            town.Happiness = 60;
            var locals = Enumerable.Range(0, 6).Select(_ => sim.AddCitizen(0, location, 29)).ToArray();
            foreach (var person in locals)
            {
                person.Home = home.Id;
                person.Culture = origin;
                person.Happiness = 60;
            }
            town.Governor = new(locals[0].Id, locals[0].PersonalName, sim.Day, 0, 1, "Governor");
            town.Labour.AutonomyRequest = new(locals[1].Id, locals[1].PersonalName, sim.Day, 1);
            return (town, locals);
        }
        var fed = District("East bank", other, 22);
        var hungry = District("West bank", original, -22);
        fed.People[1].CommunityCulture = original;
        fed.People[2].BirthNation = 2;
        foreach (var person in hungry.People) person.Hunger = 65;
        for (int i = 0; i < 14; i++)
        {
            sim._townMeals.Clear();
            foreach (var person in fed.People) sim.RecordTownMeal(person, 1);
            foreach (var person in hungry.People) sim.RecordTownMeal(person, 0);
            sim.ReviewLocalGovernments();
            sim.ReviewRegionalMovements();
            sim.State.Tick += (int)(rules.SecondsPerDay * rules.TickRate);
        }
        Check(fed.Town.Movement is null && hungry.Town.Movement?.Stage == MovementStage.Referendum &&
            fed.Town.Loyalty > hungry.Town.Loyalty + 20 && hungry.Town.LoyaltyFactors["Meal shortages"] == -24 &&
            fed.Town.LoyaltyFactors["Meal shortages"] == 0, "Only the undersupplied town supports the petition");
        var a = sim.InspectTownLife(0, fed.Town.Id)!;
        var b = sim.InspectTownLife(0, hungry.Town.Id)!;
        var census = sim.Census(0, 0, fed.Town.Id)!;
        Check(a.Days.Length == 14 && b.Days.All(d => d.ShortMeals == 6 && d.Coverage == 0) &&
            a.Days.All(d => d.Multilingual == 1 && d.Coverage == 1) && census.Population == 6 &&
            census.SecondCultures[(int)original] == 1 && census.Origins[(int)other] == 6 &&
            census.Affiliations.Sum() == 6 && census.BornAbroad == 1 &&
            sim.InspectTownLife(1, hungry.Town.Id) is null && sim.Census(1, 0) is null &&
            sim.Census(-1, 0, hungry.Town.Id)?.Population == 6, "Limited census, meals and plural identities");
        var home = sim.State.Buildings[fed.People[0].Home];
        sim.RecordTownMove(0, fed.Town.Id, home, false);
        sim.RecordTownMove(0, hungry.Town.Id, home, true);
        var restored = Load(rules, sim.Save());
        Check(restored.InspectTownLife(0, fed.Town.Id) is { NewArrivals: 1, NewRefugees: 1 } arrivals &&
            arrivals.Days.SequenceEqual(a.Days) && restored.InspectTownLife(0, hungry.Town.Id)?.NewDepartures == 1,
            "Only cross-town transfers reach both ledgers before the day closes");
        var copy = CampaignSnapshot.Capture(sim.State);
        for (int i = 0; i < 31; i++)
        {
            sim.ReviewLocalGovernments();
            sim.State.Tick += (int)(rules.SecondsPerDay * rules.TickRate);
        }
        Check(fed.Town.Life!.Days.Count == CampaignDate.DaysPerYear && copy.Settlements[fed.Town.Id].Life!.Days.Count == 14,
            "Bounded local history and isolated snapshots");
        Console.WriteLine("Local meals, regional loyalty, petitions, census, international privacy and historical records passed.");
    }
}
