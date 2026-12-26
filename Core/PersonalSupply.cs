namespace Sovereign.Core;

public readonly record struct RationStop(int Depot, float Available, float Seconds, bool InReach);

public sealed partial class Simulation
{
    public bool NeedsPersonalSupply(int nation, Citizen person) =>
        person.Nation == nation && person.Health > 0 && UsesFieldRations(person) &&
        !person.Reserved && person.Company == 0 && person.JoiningCompany == 0 &&
        person.GuardDestination == 0 && FieldDays(person) < 1;

    // Only search paths when the player inspects one soldier. For distant
    // sites even the fastest road to the edge of pickup range cannot beat
    // the third option once its lower bound exceeds that journey time.
    public IReadOnlyList<RationStop> PersonalSupplyOptions(int nation, int id)
    {
        if (!State.Citizens.TryGetValue(id, out var person) || !NeedsPersonalSupply(nation, person)) return [];
        var best = new List<RationStop>(4);
        float fastest = BaseTravelSpeed(person) * Paving.Speed;
        var candidates = State.Buildings.Values.Where(site => site.Nation == nation &&
                LocalStock(site, Resource.Food) > .01f && DepotCapacity(site, Resource.Food) > 0)
            .Select(site => (Site: site, Distance: person.Position.DistanceTo(BuildingEntrance(site))))
            .OrderBy(item => item.Distance).ThenBy(item => item.Site.Id);
        foreach (var (site, distance) in candidates)
        {
            if (best.Count == 3 && distance - RationReach > best[2].Seconds * fastest) break;
            if (CheckRationStop(person, site, out _) is not { } stop) continue;
            int insert = best.FindIndex(other => other.Seconds > stop.Seconds ||
                other.Seconds == stop.Seconds && other.Depot > stop.Depot);
            best.Insert(insert < 0 ? best.Count : insert, stop);
            if (best.Count > 3) best.RemoveAt(3);
        }
        return best;
    }

    private RationStop? CheckRationStop(Citizen person, Building site, out Point target)
    {
        target = default;
        int nation = person.Nation;
        if (site.Nation != nation || DepotCapacity(site, Resource.Food) <= 0) return null;
        float available = RationStock(site);
        if (available <= .01f || available + person.Rations < FieldMeal(person) ||
            FindEnemy(nation, site.Position, 9, true) is not null) return null;
        Point door = BuildingEntrance(site);
        if (person.Position.DistanceTo(door) <= RationReach &&
            Navigation.Clear(person.Position, door, TravelBarrier(nation)))
        {
            target = person.Position;
            return new(site.Id, available, 0, true);
        }
        target = TryRationApproach(person, site, out var nearby) ? nearby : door;
        if (!Terrain.Walkable(target) || BlocksMovement(nation, target) ||
            HasDiplomacy && Demilitarised(nation, target)) return null;
        var route = TravelRoute(person.Position, target, nation);
        if (route.Count == 0) return null;
        return new(site.Id, available, TravelCost(person.Position, route) / BaseTravelSpeed(person), false);
    }

    // No remote issue or reservation. A successful order still has to reach
    // a stocked door for the usual per-second refill to credit the pack.
    public bool OrderPersonalSupply(int nation, int id, int depot)
    {
        if (!State.Citizens.TryGetValue(id, out var person) || !NeedsPersonalSupply(nation, person) ||
            !State.Buildings.TryGetValue(depot, out var site) ||
            CheckRationStop(person, site, out Point goal) is not { } stop) return false;
        if (!stop.InReach) person.RetryRouteAt = 0;
        return Command(nation, [id], stop.InReach ? Order.Hold : Order.Move, goal, Formation.Column) == 1;
    }
}
