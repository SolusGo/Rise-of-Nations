namespace Sovereign.Core;

public readonly record struct TownDay(int Day, int Residents, int Jobs, float Loyalty, float Target,
    string Concern, float Impact, int Meals, int ShortMeals, float? Coverage, int Arrivals, int Departures,
    int SeekingRefuge, int Multilingual, int BornAbroad);

public sealed class TownLife
{
    public int Nation { get; set; }
    public List<TownDay> Days { get; set; } = [];
    public int Arrivals { get; set; }
    public int Departures { get; set; }
    public int SeekingRefuge { get; set; }
}

public sealed record TownOutlook(TownDay[] Days, int NewArrivals, int NewDepartures, int NewRefugees,
    int[] Travellers, int[] Waiting);
public sealed record CommunityCensus(int Population, int BornAbroad, int Multilingual, int Unhoused,
    int Travelling, int[] Origins, int[] SecondCultures, int[] Affiliations, int[] FurtherSpeakers);

public sealed partial class Simulation
{
    // Daily meal coverage follows the residents' address at mealtime. A new
    // assignment later that day cannot transfer a missed meal to another town.
    private readonly Dictionary<int, (int Meals, int Short, double Served)> _townMeals = [];

    private void RecordTownMeal(Citizen person, float meal) =>
        RecordTownMeal(person, State.Buildings.GetValueOrDefault(person.Home), meal);

    private void RecordTownMeal(Citizen person, Building? site, float meal)
    {
        if (!State.World.LivingPopulation || site == null ||
            site.Nation != person.Nation || site.Settlement == 0) return;
        var count = _townMeals.GetValueOrDefault(site.Settlement);
        _townMeals[site.Settlement] = (count.Meals + 1, count.Short + (meal < .99f ? 1 : 0),
            count.Served + Math.Clamp(meal, 0, 1));
    }

    private static TownLife LifeOf(Settlement town)
    {
        if (town.Life is null || town.Life.Nation != town.Nation) town.Life = new TownLife { Nation = town.Nation };
        return town.Life;
    }

    private int HomeTown(int home) => State.Buildings.GetValueOrDefault(home)?.Settlement ?? 0;

    // Credit the two addresses only on admission. Travellers, cancellations,
    // births and transfers of territory are accounted for separately.
    private void RecordTownMove(int origin, int oldTown, Building home, bool refuge)
    {
        if (!State.World.LivingPopulation || oldTown == home.Settlement) return;
        if (State.Settlements.TryGetValue(oldTown, out var source) && source.Nation == origin)
            LifeOf(source).Departures++;
        if (SettlementOf(home) is { AbandonedDay: null } target && target.Nation == home.Nation)
        {
            var log = LifeOf(target);
            log.Arrivals++;
            if (refuge) log.SeekingRefuge++;
        }
    }

    private void RecordTownReview(Settlement town, Citizen[] residents, float target)
    {
        if (!State.World.LivingPopulation) return;
        var log = LifeOf(town);
        if (log.Days.Count > 0 && log.Days[^1].Day == Day) return;
        var concern = town.LoyaltyFactors.Where(f => f.Value < 0).OrderBy(f => f.Value)
            .ThenBy(f => f.Key, StringComparer.Ordinal).FirstOrDefault();
        var meals = _townMeals.GetValueOrDefault(town.Id);
        log.Days.RemoveAll(d => Day - d.Day >= CampaignDate.DaysPerYear);
        log.Days.Add(new TownDay(Day, town.Residents, town.ResidentsEmployed, town.Loyalty, target,
            concern.Key ?? "No penalty", concern.Value, meals.Meals, meals.Short,
            meals.Meals > 0 ? (float)(meals.Served / meals.Meals) : null, log.Arrivals, log.Departures, log.SeekingRefuge,
            residents.Count(p => p.CommunityCulture.HasValue), residents.Count(p => p.BirthNation is int id && id != town.Nation)));
        log.Arrivals = log.Departures = log.SeekingRefuge = 0;
    }

    public TownOutlook? InspectTownLife(int viewer, int townId)
    {
        if (!State.World.LivingPopulation || !State.Settlements.TryGetValue(townId, out var town) ||
            viewer >= 0 && viewer != town.Nation) return null;
        var log = town.Life?.Nation == town.Nation ? town.Life : null;
        var moving = State.Citizens.Values.Where(p => p.Nation == town.Nation && p.Health > 0 && p.Migration is { } trip &&
            (trip.OriginTown == town.Id || trip.FleeingTown == town.Id ||
                trip.OriginTown == 0 && HomeTown(trip.FormerHome) == town.Id)).ToArray();
        return new(log?.Days.ToArray() ?? [], log?.Arrivals ?? 0, log?.Departures ?? 0, log?.SeekingRefuge ?? 0,
            moving.Where(p => p.Migration!.Destination != 0).Select(p => p.Id).ToArray(),
            moving.Where(p => p.Migration!.Destination == 0).Select(p => p.Id).ToArray());
    }

    public CommunityCensus? Census(int viewer, int nation, int? town = null)
    {
        if (!State.World.LivingPopulation || viewer >= 0 && viewer != nation || (uint)nation >= State.Nations.Count ||
            town is int t && State.Settlements.GetValueOrDefault(t)?.Nation != nation) return null;
        int[] origins = new int[Enum.GetValues<Culture>().Length], secondary = new int[origins.Length], further = new int[origins.Length],
            beliefs = new int[Enum.GetValues<Belief>().Length];
        int total = 0, immigrant = 0, plural = 0, unhoused = 0, moving = 0;
        foreach (var person in State.Citizens.Values)
        {
            if (person.Nation != nation || person.Health <= 0 || town is int id && HomeTown(person.Home) != id) continue;
            total++;
            if (person.BirthNation is int birth && birth != nation) immigrant++;
            if (person.Migration is not null) moving++;
            else if (person.Home == 0) unhoused++;
            if (person.CommunityCulture is { } local) { plural++; secondary[(int)local]++; }
            if (person.FurtherLanguages is { } languages)
                foreach (var language in languages) further[(int)language]++;
            origins[(int)person.Culture]++;
            beliefs[(int)person.Belief]++;
        }
        return new(total, immigrant, plural, unhoused, moving, origins, secondary, beliefs, further);
    }
}
