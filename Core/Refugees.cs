using System.Collections.Immutable;

namespace Sovereign.Core;

// The origin may see its own houses and the host government's response, never
// an unobserved foreign garrison, store balance, workplace or street address.
public sealed record Evacuation(int Town, int Household, ImmutableArray<int> People, int Host,
    int DomesticHome, float Food, int Choices, int Index, string Advice, string? Problem = null);

public sealed partial class Simulation
{
    public bool UnderSiege(Settlement town) => HasDiplomacy && town.AbandonedDay is null &&
        town.OccupationDays > 0 && town.OccupyingNation is int enemy && MayFight(town.Nation, enemy);

    private static bool InDanger(Point from, IReadOnlyList<Point> path, Point[] threats)
    {
        foreach (Point enemy in threats)
        {
            // Allow people already under attack to leave, never walk closer or
            // re-enter the danger area after clearing it.
            Point start = from;
            foreach (var end in path)
            {
                var vector = end - start;
                var offset = enemy - start;
                float t = vector.LengthSquared < .001f ? 0 :
                    Math.Clamp((offset.X * vector.X + offset.Y * vector.Y) / vector.LengthSquared, 0, 1);
                if (enemy.DistanceTo(start + vector * t) + .01f < Math.Min(9, offset.Length)) return true;
                start = end;
            }
            if (start.DistanceTo(enemy) < ControlRadius) return true;
        }
        return false;
    }

    private Point[] VisibleFronts(int nation) => State.Citizens.Values.Where(c => c.Health > 0 && c.Embarked == 0 &&
        c.Unit is not (null or UnitKind.FlagBearer) && MayFight(nation, c.Nation) && CanSeeCitizen(nation, c))
        .Select(c => c.Position).ToArray();

    private bool AtHomeIn(Citizen citizen, Settlement town) =>
        State.Buildings.TryGetValue(citizen.Home, out var home) && home.Nation == town.Nation && home.Settlement == town.Id ||
        citizen.Home == 0 && citizen.Position.DistanceTo(town.Center) <= ControlRadius;

    public Evacuation? PreviewEvacuation(int viewer, int townId, int index = 0)
    {
        if (!State.World.LivingPopulation || !State.Settlements.TryGetValue(townId, out var town) ||
            town.Nation != viewer || !UnderSiege(town)) return null;
        return PlanEscape(town, index).Report;
    }

    private (Evacuation Report, ShelterJourney? Journey) PlanEscape(Settlement town, int index, Evacuation? approved = null, bool domesticOnly = false)
    {
        int origin = town.Nation;
        bool AtRisk(Citizen c) => AtHomeIn(c, town) && c.Migration is null;
        var groups = State.Citizens.Values.Where(p => p.Nation == origin && p.Household != 0 && p.Health > 0)
            .GroupBy(p => p.Household)
            .Where(g => g.Any(p => p.Adult) && g.Any(AtRisk) && g.All(p => FreeToRelocate(p) && p.Rations <= .001f))
            .OrderByDescending(g => g.Any(p => !p.Adult)).ThenByDescending(g => g.Average(p => p.Hunger))
            .ThenBy(g => g.Key).ToArray();
        Evacuation empty = new(town.Id, 0, [], origin, 0, 0, 0, 0, "");
        if (groups.Length == 0) return (empty with
            { Problem = "No complete household can leave. Check offices, military service, cargo and manual orders." }, null);
        if (approved is not null) index = Array.FindIndex(groups, g => g.Key == approved.Household);
        if (index < 0) return (empty with { Problem = "The selected household is no longer available." }, null);
        index = Math.Min(index, groups.Length - 1);
        var family = groups[index].ToArray();
        float food = HasLocalInventories ? family.Length * RationCapacity : 0;
        var report = new Evacuation(town.Id, groups[index].Key, [.. family.Select(c => c.Id)],
            origin, 0, food, groups.Length, index, "");
        if (food > 0 && !CanPayNearby(origin, new() { [Resource.Food] = food }, family[0].Position))
            return (report with { Problem = "Bring four days of food per person within reach of this household." }, null);

        return ChooseRefuge(origin, town, family, report, false, domesticOnly);
    }

    private (Evacuation Report, ShelterJourney? Journey) ChooseRefuge(int origin, Settlement town,
        Citizen[] family, Evacuation report, bool returning, bool domesticOnly = false)
    {
        var reserved = ReservedBedsByHome();
        var threats = VisibleFronts(origin);
        var relatives = State.Citizens.Values.Where(c => c.Health > 0 && c.Home != 0 &&
            c.Household != report.Household && family.Any(member => ImmediateFamily(member, c))).Select(c => c.Home).ToHashSet();
        var hosts = State.Nations.Where(n => n.Id == origin || !domesticOnly && !returning && HasLocalInventories && KnowsNation(origin, n.Id) &&
            ShelterOpen(origin, n.Id) && FoodDays(n.Id, Population(n.Id)) >= 4).Select(n => n.Id).ToHashSet();
        ShelterJourney? best = null;
        float bestCost = float.PositiveInfinity;
        foreach (var home in State.Buildings.Values.Where(b => b.Complete && b.Health > 0 && hosts.Contains(b.Nation) &&
                     Capacity(b) - Residents(b.Id) - reserved.GetValueOrDefault(b.Id) >= family.Length)
                 .OrderBy(b => b.Nation != origin).ThenBy(b => b.Id))
        {
            bool local = home.Nation == origin;
            if (!local && best?.Home.Nation == origin) break;
            if ((!returning || UnderSiege(town)) && home.Position.DistanceTo(town.Center) <= ControlRadius + 5 ||
                SettlementOf(home) is { } target && (target.AbandonedDay is not null || UnderSiege(target))) continue;
            var paths = new List<Point>[family.Length];
            float longest = 0;
            int i = 0;
            for (; i < family.Length; i++)
            {
                var person = family[i];
                if (!SameShore(person.Position, home.Position)) break;
                var path = TravelRoute(person.Position, HomePosition(home, person.Id), origin);
                if (path.Count == 0 || InDanger(person.Position, path, threats)) break;
                paths[i] = path;
                longest = Math.Max(longest, TravelCost(person.Position, path));
            }
            if (i != family.Length) continue;
            bool kin = false, jobs = false;
            float price = HasMonetaryEconomy ? 6 : 0;
            var host = State.Nations[home.Nation];
            foreach (var site in _sites.Around(home.Position, 24))
            {
                if (site.Nation != home.Nation || !site.Complete || site.Health <= 0 ||
                    site.Position.DistanceTo(home.Position) > 24) continue;
                kin |= relatives.Contains(site.Id);
                jobs |= Workers(site.Id) < StaffingLimit(site) && AutomaticJob(host, site);
                if (price > 0 && site.Kind == BuildingKind.Marketplace && site.LastStaffedDay > 0 &&
                    site.LastStaffedDay >= Day - 1 && FactoryStock(site, Resource.Food) is > .001f and var stock)
                    price = Math.Min(price, GrainAsk(host, stock, site.Retail));
            }
            float available = HasLocalInventories ? StoresNear(host.Id, Resource.Food, home.Position, LocalReach)
                .Sum(b => Math.Max(0, LocalStock(b, Resource.Food) - ReservedAt(b.Id, Resource.Food))) : host.Amount(Resource.Food);
            if (available < family.Length * Rules.Meal) continue;
            float days = available / (Rules.Meal * (Residents(home.Id) + family.Length));
            float cost = longest + price - (kin ? 24 : 0) - (jobs ? 12 : 0) - Math.Min(10, days) * 2;
            if (cost >= bestCost) continue;
            bestCost = cost;
            best = new(family, home, paths);
            string advice = local ? "Food and beds within reach" + (kin ? " · Relatives nearby" : "") +
                (jobs ? " · Local vacancies" : "") : "The host has granted passage and can house the family.";
            report = report with { Host = host.Id, DomesticHome = local ? home.Id : 0, Advice = advice };
        }
        return best is null ? (report with { Problem = domesticOnly
            ? "No safe domestic shelter. Check roads, beds and food or review foreign shelter manually."
            : "No safe home with enough beds and food. Clear the road, restock a depot or secure passage." }, null)
            : (report, best);
    }

    public string? Evacuate(int origin, Evacuation approval)
    {
        if (!State.World.LivingPopulation || !State.Settlements.TryGetValue(approval.Town, out var town) ||
            town.Nation != origin || !UnderSiege(town)) return "The siege has ended or control has changed.";
        var (current, journey) = PlanEscape(town, 0, approval);
        if (journey is null) return current.Problem;
        if (approval.Problem is not null || current.Host != approval.Host || current.DomesticHome != approval.DomesticHome ||
            approval.People.IsDefault || !current.People.SequenceEqual(approval.People) || current.Food != approval.Food)
            return "The family or destination changed. Review the route again.";
        StartJourney(origin, journey, current.Food, town);
        return null;
    }

    private Citizen[] TravellingFamily(Citizen person, ResidenceMove move) => State.Citizens.Values.Where(p =>
        p.Health > 0 && p.Household == person.Household && p.Nation == person.Nation &&
        p.Migration is { } trip && trip.FleeingTown == move.FleeingTown && trip.BeganDay == move.BeganDay).ToArray();

    private void RedirectRefugees(Citizen person, ResidenceMove move, Settlement town)
    {
        var family = TravellingFamily(person, move);
        if (family.Length == 0 || family.Any(p => p.Embarked != 0)) return;
        bool first = move.Destination != 0;
        foreach (var traveller in family)
        {
            var trip = traveller.Migration!;
            trip.Destination = 0;
            trip.Returning = false;
            trip.AdmittedNation = null;
            trip.Reason = "Displaced · waiting for a safe home";
            traveller.Path.Clear();
            traveller.Waypoint = traveller.RouteFailures = traveller.TrafficWait = 0;
            traveller.RetryRouteAt = 0;
            traveller.RouteDeferredAt = 0;
            traveller.NextAction = Time + Rules.SecondsPerDay / 2;
            traveller.Activity = Activity.Idle;
        }
        var report = new Evacuation(town.Id, person.Household, [], person.Nation, 0, 0, 0, 0, "");
        var (_, journey) = ChooseRefuge(person.Nation, town, family, report, true);
        if (journey is null)
        {
            if (first) Tell(person.Nation, $"{person.PersonalName}'s household is displaced. Reopen a road or supply safe housing.");
            return;
        }
        for (int i = 0; i < family.Length; i++)
        {
            var traveller = family[i];
            traveller.Migration!.Destination = journey.Home.Id;
            traveller.Migration.Reason = "Returning to safe housing after displacement";
            traveller.NextAction = 0;
            FollowRoute(traveller, HomePosition(journey.Home, traveller.Id), journey.Paths[i]);
            traveller.Activity = Activity.Migrating;
        }
    }

    private void ReviewEvacuations()
    {
        if (!State.World.LivingPopulation || !HasDiplomacy) return;
        foreach (var town in State.Settlements.Values.Where(UnderSiege))
        {
            var state = State.Nations[town.Nation];
            if (state.Administration.Paused) continue;
            if (!state.Computer)
            {
                ReviewPlayerEvacuation(town);
                continue;
            }
            var (report, journey) = PlanEscape(town, 0);
            if (journey is null && report.Choices > 1)
                (report, journey) = PlanEscape(town, 1 + Day % (report.Choices - 1));
            if (journey is not null) StartJourney(town.Nation, journey, report.Food, town);
        }
    }
}
