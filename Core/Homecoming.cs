using System.Collections.Immutable;

namespace Sovereign.Core;

// The family remembers where it lived, even if the town changes hands or is renamed.
public sealed record RefugeStatus(int Nation, int Town, string Name, int FormerHome, int Day);
public sealed record Homecoming(int Host, int Household, int Town, int Nation, string Name, int Since,
    ImmutableArray<int> People, float Food, int DomesticHome = 0, string? Problem = null);

public sealed partial class Simulation
{
    public int[] ShelteredHouseholds(int host) => !State.World.LivingPopulation ? [] :
        State.Citizens.Values.Where(p => p.Nation == host && p.Health > 0 && p.Household > 0 &&
            p.Refuge is not null && p.Migration is null).Select(p => p.Household).Distinct().Order().ToArray();

    public Homecoming? ReviewHomecoming(int host, int household) => PlanHomecoming(host, household).Report;

    private (Homecoming? Report, ShelterJourney? Journey) PlanHomecoming(int host, int household)
    {
        if (!State.World.LivingPopulation || !HasDiplomacy || household <= 0) return (null, null);
        var family = State.Citizens.Values.Where(c => c.Nation == host && c.Health > 0 && c.Household == household).ToArray();
        var origin = family.Select(p => p.Refuge).FirstOrDefault(r => r != null);
        if (origin is null) return (null, null);
        float meals = HasLocalInventories ? family.Length * RationCapacity : 0;
        var plan = new Homecoming(host, household, origin.Town, origin.Nation, origin.Name, origin.Day,
            [.. family.Select(p => p.Id)], meals);
        (Homecoming, ShelterJourney?) Blocked(string reason) => (plan with { Problem = reason }, null);
        if (!family.Any(p => p.Adult) || family.Any(p => !FreeToRelocate(p) || p.Rations > .001f ||
            p.Refuge is { } other && (other.Nation != origin.Nation || other.Town != origin.Town)))
            return Blocked("The household cannot leave together. Check current journeys, cargo, offices and manual orders.");
        bool abroad = host != origin.Nation;
        if (abroad && (!HasLocalInventories || !KnowsNation(host, origin.Nation) || !ShelterOpen(host, origin.Nation)))
            return Blocked("Return requires peace and a grant of passage from the home country.");
        if (!State.Settlements.TryGetValue(origin.Town, out var town) || town.Nation != origin.Nation ||
            town.AbandonedDay is not null || town.OccupyingNation is not null || UnderSiege(town))
            return Blocked(abroad ? "The home country cannot receive this family yet." : "Wait for the town to be back under friendly control.");
        if (meals > 0 && !CanPayNearby(host, new() { [Resource.Food] = meals }, family[0].Position))
            return Blocked("Bring four days of food per traveller within reach of the family.");
        // Mirror the pickup order in SpendNear. Only subtract a planned
        // draw if that particular depot also feeds the destination.
        Dictionary<int, float> packed = [];
        if (!abroad && meals > 0)
        {
            float left = meals;
            foreach (var depot in StoresNear(host, Resource.Food, family[0].Position, LocalReach))
            {
                float draw = Math.Min(left, Math.Max(0, LocalStock(depot, Resource.Food) - ReservedAt(depot.Id, Resource.Food)));
                packed[depot.Id] = draw;
                if ((left -= draw) <= .001f) break;
            }
        }
        var reservations = ReservedBedsByHome();
        var threats = VisibleFronts(host);
        var homes = State.Buildings.Values.Where(b => b.Nation == origin.Nation && b.Settlement == origin.Town &&
                b.Complete && b.Health > 0 && Capacity(b) - Residents(b.Id) - reservations.GetValueOrDefault(b.Id) >= family.Length)
            .OrderByDescending(b => b.Id == origin.FormerHome).ThenBy(b => b.Position.DistanceTo(family[0].Position)).ThenBy(b => b.Id);
        foreach (var home in homes)
        {
            float supply = HasLocalInventories ? StoresNear(origin.Nation, Resource.Food, home.Position, LocalReach)
                .Sum(b => Math.Max(0, LocalStock(b, Resource.Food) - ReservedAt(b.Id, Resource.Food) - packed.GetValueOrDefault(b.Id))) :
                State.Nations[origin.Nation].Amount(Resource.Food);
            if (supply < Rules.Meal * (Residents(home.Id) + family.Length) * 2) continue;
            var paths = new List<Point>[family.Length];
            int i = 0;
            for (; i < family.Length; i++)
            {
                var person = family[i];
                if (!SameShore(person.Position, home.Position)) break;
                var path = TravelRoute(person.Position, HomePosition(home, person.Id), host);
                if (path.Count == 0 || InDanger(person.Position, path, threats)) break;
                paths[i] = path;
            }
            if (i == family.Length) return (plan with { DomesticHome = abroad ? 0 : home.Id }, new(family, home, paths));
        }
        return Blocked(abroad ? "No safe return has been offered." :
            "The home town needs safe roads, beds together and two days of food near the new home.");
    }

    public string? ReturnHousehold(int host, Homecoming approval)
    {
        var (plan, journey) = PlanHomecoming(host, approval.Household);
        if (plan is null || journey is null) return plan?.Problem ?? "This household is no longer here.";
        if (approval.Host != host || approval.Problem != null || approval.People.IsDefault ||
            !approval.People.SequenceEqual(plan.People) || approval.Town != plan.Town || approval.Nation != plan.Nation ||
            approval.Food != plan.Food || approval.DomesticHome != plan.DomesticHome)
            return "The household or destination changed. Review the journey again.";
        StartJourney(host, journey, plan.Food, State.Settlements[plan.Town], returning: true);
        return null;
    }

    private void ReviewHomecomings()
    {
        if (!State.World.LivingPopulation || !HasDiplomacy) return;
        foreach (var player in State.Nations.Where(n => !n.Computer && !n.Administration.Paused &&
            (n.Administration.ReturnFamilies || n.Administration.ShelterOrders?.Values.Any(o => o.Return == ShelterSetting.Allow) == true)))
            ReviewPlayerHomecomings(player);
        foreach (var host in State.Nations.Where(n => n.Computer && !n.Administration.Paused && n.MealCoverage >= .95f))
        {
            foreach (int household in ShelteredHouseholds(host.Id))
            {
                var (plan, journey) = PlanHomecoming(host.Id, household);
                if (plan is null || journey is null || Day < plan.Since + 3) continue;
                if (plan.Nation != host.Id && (!State.Nations[plan.Nation].Computer ||
                    State.Nations[plan.Nation].Administration.Paused)) continue;
                StartJourney(host.Id, journey, plan.Food, State.Settlements[plan.Town], returning: true);
                break;
            }
        }
    }
}
