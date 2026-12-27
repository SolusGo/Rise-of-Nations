namespace Sovereign.Core;

public sealed record WeatherParty(int Incident, int Leader);
public sealed record ShelterReadiness(int People, int Children, int Homes, int Busy, int NoBeds, int NoRoute, int Later)
{
    public string Summary
    {
        get
        {
            List<string> details = [];
            if (People > 0) details.Add($"{People} ready to leave · {Children} {(Children == 1 ? "child" : "children")} · " +
                $"{Homes} {(Homes == 1 ? "household" : "households")}");
            if (Busy > 0) details.Add($"{Busy} waiting for an adult, an order to end or release from duty");
            if (NoBeds > 0) details.Add($"{NoBeds} waiting for enough beds together outside the danger zone");
            if (NoRoute > 0) details.Add($"{NoRoute} without a safe walking route");
            if (Later > 0) details.Add($"{Later} can be reviewed in the next group");
            return details.Count == 0 ? "No residents left in threatened homes." : string.Join(". ", details) + ".";
        }
    }
}

public sealed partial class Simulation
{
    public ShelterReadiness? WeatherShelter(int nation, int warning)
    {
        if (!State.World.LivingPopulation || !State.World.Seasons || State.World.CalmWeather ||
            !State.Weather.TryGetValue(warning, out var hazard) || hazard.Nation != nation ||
            Day < hazard.WarnedDay || hazard.Ends <= Day || hazard.Kind == WeatherHazard.Drought) return null;
        return PlanWeatherShelter(hazard).Report;
    }

    // This order belongs to one warning. It expires with that warning.
    // Ending the order never recalls a household already on the road.
    public bool SetDailyEvacuation(int nation, int warning, bool enabled)
    {
        if (!State.World.Seasons || State.World.CalmWeather || !State.World.LivingPopulation ||
            !State.Weather.TryGetValue(warning, out var incident) || incident.Nation != nation ||
            incident.Kind == WeatherHazard.Drought || Day < incident.WarnedDay || Day >= incident.Ends) return false;
        State.Weather[warning] = incident with { DailyEvacuation = enabled };
        return true;
    }

    private bool SafeWeatherHome(int nation, Building site) =>
        site.Nation == nation && site.Complete && site.Health > 0 && Capacity(site) > 0 &&
        (SettlementOf(site) is not { } town || town.AbandonedDay == null && town.OccupyingNation == null && !UnderSiege(town)) &&
        !State.Weather.Values.Any(h => h.WarnedDay <= Day && h.Ends > Day && h.Kind != WeatherHazard.Drought &&
            h.Nation == nation && site.Position.DistanceTo(h.Center) <= 20);

    private ShelterJourney? ShelterOnFoot(int nation, Citizen[] people, Dictionary<int, int> reserved,
        Point[] threats, int avoid, out bool room)
    {
        room = false;
        var candidates = State.Buildings.Values.Where(b => b.Id != avoid && SafeWeatherHome(nation, b) &&
                Capacity(b) - Residents(b.Id) - reserved.GetValueOrDefault(b.Id) >= people.Length)
            .OrderBy(b => b.Position.DistanceTo(people[0].Position)).ThenBy(b => b.Id);
        foreach (var home in candidates)
        {
            room = true;
            if (FamilyWalk(nation, people, home, false, null, threats, out var paths, out _))
                return new(people, home, paths);
        }
        return null;
    }

    private (ShelterReadiness Report, List<ShelterJourney> Trips) PlanWeatherShelter(WeatherIncident hazard)
    {
        int nation = hazard.Nation;
        var residents = State.Citizens.Values.Where(c => c.Nation == nation && c.Health > 0 &&
            State.Buildings.TryGetValue(c.Home, out var home) && home.Position.DistanceTo(hazard.Center) < 17);
        // Only group people who live together. Unrelated legacy residents
        // without a household key must not become a single travelling party.
        var groups = residents.GroupBy(c => (c.Home, c.Household, Single: c.Household == 0 ? c.Id : 0))
            .Select(g => g.OrderByDescending(c => c.Adult).ThenBy(c => c.Id).ToArray())
            .OrderByDescending(g => g.Any(c => !c.Adult))
            .ThenBy(g => g[0].Position.DistanceTo(hazard.Center)).ThenBy(g => g[0].Id);
        var reserved = ReservedBedsByHome();
        var threats = VisibleFronts(nation);
        var trips = new List<ShelterJourney>();
        int total = 0, children = 0, busy = 0, space = 0, road = 0, later = 0;
        foreach (var family in groups)
        {
            // Leave the normal six-person wave intact unless a single family
            // needs more places. Never strand dependents by filling the quota.
            if (total > 0 && total + family.Length > 6) { later += family.Length; continue; }
            if (!family[0].Adult || family.Any(p => !FreeToRelocate(p) ||
                State.Nations[nation].Computer && State.Buildings.TryGetValue(p.Workplace, out var job) && FoodWork(job)))
            {
                busy += family.Length;
                continue;
            }
            var trip = ShelterOnFoot(nation, family, reserved, threats, 0, out bool room);
            if (trip == null)
            {
                if (room) road += family.Length;
                else space += family.Length;
                continue;
            }
            trips.Add(trip);
            total += family.Length;
            children += family.Count(p => !p.Adult);
            reserved[trip.Home.Id] = reserved.GetValueOrDefault(trip.Home.Id) + family.Length;
        }
        return (new(total, children, trips.Count, busy, space, road, later), trips);
    }

    private void ContinueWeatherJourney(Citizen person, ResidenceMove move, WeatherParty party)
    {
        bool valid = AvailableResidence(person, move, out var home) &&
            person.RouteFailures < 3;
        if (valid && person.Position.DistanceTo(HomePosition(home!, person.Id)) > .8f)
        {
            if (!Travel(person, HomePosition(home!, person.Id))) person.NextAction = Time + 2;
            return;
        }

        var group = State.Citizens.Values.Where(c => c.Health > 0 && c.Nation == person.Nation &&
            c.Migration?.Weather == party).OrderBy(c => c.Id).ToArray();
        if (valid && Capacity(home!) - Residents(home!.Id) >= group.Length)
        {
            if (group.Any(p => p.Embarked != 0 || p.Position.DistanceTo(HomePosition(home, p.Id)) > .8f))
            {
                person.NextAction = Time + .5f;
                return;
            }
            foreach (var traveller in group) FinishRelocation(traveller, home, traveller.Migration!);
            return;
        }
        if (group.Any(c => c.Embarked != 0)) { person.NextAction = Time + .5f; return; }
        // Drop the entire reservation before looking for replacement beds.
        int lost = move.Destination;
        foreach (var traveller in group)
        {
            traveller.Migration!.Destination = 0;
            traveller.Path.Clear();
            traveller.Waypoint = traveller.RouteFailures = traveller.TrafficWait = 0;
            traveller.RetryRouteAt = traveller.RouteDeferredAt = 0;
            traveller.NextAction = Time + Rules.SecondsPerDay / 2;
            traveller.Activity = Activity.Idle;
        }
        var route = ShelterOnFoot(person.Nation, group, ReservedBedsByHome(), VisibleFronts(person.Nation), lost, out _);
        if (route == null)
        {
            if (lost != 0) Tell(person.Nation, "A shelter closed. Provide safe beds together for the displaced household.");
            return;
        }
        for (int i = 0; i < group.Length; i++)
        {
            var traveller = group[i];
            traveller.Migration!.Destination = route.Home.Id;
            traveller.NextAction = 0;
            FollowRoute(traveller, HomePosition(route.Home, traveller.Id), route.Paths[i]);
            traveller.Activity = Activity.Migrating;
        }
    }
}
