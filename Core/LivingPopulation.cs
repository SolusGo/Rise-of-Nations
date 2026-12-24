namespace Sovereign.Core;

public enum Culture { Vale, Estuary, Highland, Heath, Fen, Orchard }
public enum Belief { Unaffiliated, HearthCircle, TideObservance, LanternSociety }

public sealed partial class Simulation
{
    private Culture FoundingCulture(int nation) => (Culture)RandomInt(unchecked(18679459 + nation * 56123), Enum.GetValues<Culture>().Length);

    private void ReviewCommunities()
    {
        if (!State.World.LivingPopulation) return;
        var hosts = State.Buildings.Values.Where(site => site.Kind == BuildingKind.MeetingHouse && site.Complete &&
            site.Health > 0 && OnDuty(site)).ToLookup(site => site.Settlement);
        var communities = State.Citizens.Values.Where(person => person.Health > 0 && person.Home != 0 &&
                State.Buildings.ContainsKey(person.Home)).ToLookup(person => State.Buildings[person.Home].Settlement);
        foreach (var town in State.Settlements.Values.Where(town => town.AbandonedDay is null))
        {
            var residents = communities[town.Id].ToArray();
            if (residents.Length < 3) continue;
            var majority = residents.GroupBy(person => person.CommunityCulture ?? person.Culture)
                .OrderByDescending(group => group.Count()).ThenBy(group => group.Key).First();
            bool hosted = hosts[town.Id].Any();
            var belief = residents.Where(person => person.Belief != Belief.Unaffiliated).GroupBy(person => person.Belief)
                .OrderByDescending(group => group.Count()).ThenBy(group => group.Key).Select(group => (Belief?)group.Key).FirstOrDefault();
            foreach (var resident in residents)
            {
                if (resident.Culture != majority.Key && resident.CommunityCulture is null && resident.Happiness >= 53 &&
                    resident.Hunger <= 32 && (resident.Workplace != 0 || hosted))
                {
                    resident.Integration = Math.Min(1, resident.Integration + (hosted ? .052f : .03f));
                    if (resident.Integration >= 1)
                    {
                        resident.CommunityCulture = majority.Key;
                        Record(HistoricalEventKind.Community, resident.Nation, resident.Id, resident.PersonalName, town.Center,
                            $"Adopted a local {majority.Key} identity while keeping their {resident.Culture} origins", town.Id);
                    }
                }
                if (hosted && belief is Belief communityBelief && resident.Belief == Belief.Unaffiliated && resident.Adult &&
                    resident.Happiness >= 65 && resident.Hunger < 27 && Day % 28 == resident.Id % 28)
                {
                    resident.Belief = communityBelief;
                    Record(HistoricalEventKind.Community, resident.Nation, resident.Id, resident.PersonalName, town.Center,
                        "Chose to join a local belief community", town.Id);
                }
            }
            if (hosted)
            {
                var recipient = residents.Where(person => person.Hunger >= 28 && person.Embarked == 0)
                    .OrderByDescending(person => person.Hunger).ThenBy(person => person.Id).FirstOrDefault();
                if (recipient is not null)
                {
                    float offered = SpendNear(town.Nation, Resource.Food, Rules.Meal / 2, town.Center);
                    recipient.Hunger = Math.Max(0, recipient.Hunger - offered / Rules.Meal * 12);
                }
            }
        }
        if (!HasLocalInventories || !HasDiplomacy) return;
        foreach (var nation in State.Nations.Where(nation => nation.Computer && nation.MealCoverage < .9f && Day % 3 == nation.Id % 3))
        {
            foreach (int partner in State.Treaties.Values.Where(treaty => treaty.Kind == TreatyKind.MilitaryAccess &&
                         treaty.Proposer == nation.Id && treaty.Ended is null && Day < treaty.Expires)
                         .Select(treaty => treaty.Receiver).Distinct().Order())
                if (ShelterHousehold(nation.Id, partner) is null) break;
        }
    }

    public string? ShelterHousehold(int origin, int destination)
    {
        if (!State.World.LivingPopulation || !HasLocalInventories || !HasDiplomacy || !ValidParties(origin, destination) ||
            !KnowsNation(origin, destination) || MayFight(origin, destination) ||
            !LiveTreaties(origin, destination, TreatyKind.MilitaryAccess).Any(treaty => treaty.Proposer == origin))
            return "A local-inventory campaign needs a peaceful passage agreement for cross-border shelter";
        var receiving = State.Nations[destination];
        if (FoodDays(destination, Population(destination)) < 4)
            return "The receiving nation does not have food reserves for more residents";
        var household = State.Citizens.Values.Where(person => person.Nation == origin && person.Health > 0 && person.Household != 0)
            .GroupBy(person => person.Household).Where(group => group.Any(person => person.Adult) && group.All(person =>
                person.Unit is null && person.Embarked == 0 && person.Migration is null && person.Cargo <= .001f &&
                person.StrikeUntilDay <= Day && !person.Reserved && person.Id != State.Nations[origin].Leader?.Citizen))
            .OrderByDescending(group => group.Average(person => person.Hunger)).ThenBy(group => group.Key).FirstOrDefault();
        if (household is null) return "No household can travel together";
        var family = household.ToArray();
        var home = State.Buildings.Values.Where(site => site.Nation == destination && site.Complete && site.Health > 0 &&
                Capacity(site) - Residents(site.Id) - ReservedHousing(site.Id) >= family.Length)
            .OrderBy(site => site.Position.DistanceTo(family[0].Position)).ThenBy(site => site.Id).FirstOrDefault();
        if (home is null) return "No receiving home has room for the complete household";
        var paths = family.Select(person => TravelRoute(person.Position, HomePosition(home, person.Id), origin)).ToArray();
        if (paths.Any(path => path.Count == 0)) return "The household cannot travel to the receiving home";
        float provisions = family.Length * RationCapacity;
        Point source = family[0].Position;
        if (!CanPayNearby(origin, new Dictionary<Resource, float> { [Resource.Food] = provisions }, source))
            return "The household needs four days of food to travel";
        float packed = SpendNear(origin, Resource.Food, provisions, source);
        State.Nations[origin].UsedToday[(int)Resource.Food] -= packed;
        for (int i = 0; i < family.Length; i++)
        {
            var person = family[i];
            int former = person.Home;
            Release(person);
            person.WorkOrder = WorkerOrder.Automatic;
            person.Home = 0;
            person.Migration = new ResidenceMove { FormerHome = former, Destination = home.Id, BeganDay = Day,
                Reason = "Cross-border shelter", AdmittedNation = destination, UsesProvisions = true };
            person.Rations = RationCapacity;
            _residents[former] = Math.Max(0, Residents(former) - 1);
            FollowRoute(person, HomePosition(home, person.Id), paths[i]);
            person.Activity = Activity.Migrating;
        }
        Record(HistoricalEventKind.Relocation, origin, family[0].Id, family[0].PersonalName, source,
            $"A household of {family.Length} departed for shelter in {receiving.Name}", home.Id, witnesses: [origin, destination]);
        return null;
    }
}
