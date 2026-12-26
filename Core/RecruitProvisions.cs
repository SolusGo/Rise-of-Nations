namespace Sovereign.Core;

public sealed partial class Simulation
{
    private const float ProvisionReach = 12;

    private bool ProvisioningEnabled(Training course, Citizen recruit, out float reserve)
    {
        var company = ActiveCompany(recruit.Nation, course.Company);
        reserve = company is { AutoResupply: true } ? company.CivilianFoodReserve : 0;
        return HasLocalInventories && recruit.Embarked == 0 && recruit.Rations < Rules.Meal &&
            !recruit.ManualMilitaryOrder && company is not { AutoResupply: false } &&
            State.Nations[recruit.Nation].Administration is { Supply: true, Paused: false };
    }

    // A short final walk is part of training. The trainee still eats as a
    // resident until issued a field pack. Training fees never fill the pack.
    private bool BeginProvisioning(Training course, Citizen recruit)
    {
        if (!ProvisioningEnabled(course, recruit, out float reserve)) return false;
        // The recruit walks to a valid pickup point, which can be nearer
        // than the doorway. The stock check still uses the real doorway.
        // An independent AI recruit can finish the walk to a local depot as
        // a trainee instead of missing roll call with an empty field pack.
        // Leave player deployments and company reinforcement timing alone.
        bool independent = State.Nations[recruit.Nation].Computer && course.Company == 0 &&
            recruit.PendingTasks is not { Count: > 0 } && recruit.Orders.Count == 0;
        // Keep the ordinary short stop if there is time to collect a pack
        // after graduation. Estimate against the trainee's current speed.
        double secondsToMeal = Day * (double)Rules.SecondsPerDay - Tick / (double)Rules.TickRate;
        float beforeMeal = (float)secondsToMeal * BaseTravelSpeed(recruit);
        float maximum = Math.Max(18, Rules.WalkingSpeed * Rules.SecondsPerDay * .70f);
        float walk = independent && beforeMeal < maximum ? LocalReach : ProvisionReach;
        var choices = _sites.Around(recruit.Position, walk + RationReach + 6)
            .Where(b => b.Nation == recruit.Nation && DepotCapacity(b, Resource.Food) > 0 &&
                RationStock(b, reserve) >= Rules.Meal)
            .Select(b => (Site: b, Door: BuildingEntrance(b)))
            .Where(b => recruit.Position.DistanceTo(b.Door) <= walk + RationReach - ArrivalRadius)
            .OrderBy(b => recruit.Position.DistanceTo(b.Door)).ThenBy(b => b.Site.Id).ToArray();
        var barrier = TravelBarrier(recruit.Nation);
        foreach (var (_, door) in choices)
            if (recruit.Position.DistanceTo(door) <= RationReach && Navigation.Clear(recruit.Position, door, barrier))
                return false;
        foreach (var (site, door) in choices)
        {
            bool extended = recruit.Position.DistanceTo(door) > ProvisionReach + RationReach - ArrivalRadius;
            if (FindEnemy(recruit.Nation, site.Position, 9, true) is not null ||
                !TryRationApproach(recruit, site, out var stop, training: true, walkLimit: extended ? walk : ProvisionReach)) continue;
            var path = TravelRoute(recruit.Position, stop, recruit.Nation);
            if (path.Count == 0) continue;
            float cost = TravelCost(recruit.Position, path);
            if (cost > (extended ? maximum : 18)) continue;
            if (extended && cost < beforeMeal) return false;
            course.Progress = 1;
            course.ProvisionDepot = site.Id;
            course.ProvisionUntil = Tick + (long)Math.Ceiling(Rules.TickRate * Rules.SecondsPerDay);
            FollowRoute(recruit, stop, path);
            AvoidRationQueue(recruit);
            return true;
        }
        return false;
    }

    // Release the queue after one day at most. Graduation uses the same
    // physical stock check as any soldier, even when a trip was cut short.
    private bool ContinueProvisioning(Training course, Citizen recruit)
    {
        if (Tick < course.ProvisionUntil && ProvisioningEnabled(course, recruit, out float reserve) &&
            State.Buildings.TryGetValue(course.ProvisionDepot, out var depot) && depot.Nation == recruit.Nation &&
            DepotCapacity(depot, Resource.Food) > 0 && RationStock(depot, reserve) >= Rules.Meal &&
            FindEnemy(recruit.Nation, depot.Position, 9, true) is null)
        {
            var door = BuildingEntrance(depot);
            var barrier = TravelBarrier(recruit.Nation);
            if (recruit.Position.DistanceTo(door) > RationReach ||
                !Navigation.Clear(recruit.Position, door, barrier))
            {
                if (!recruit.Moving)
                {
                    if (!TryClearPickup(recruit, door, barrier, out var stop))
                    {
                        EndProvisionWalk(recruit);
                        return false;
                    }
                    FollowRoute(recruit, stop, [stop]);
                    return true;
                }
                if (recruit.TrafficWait >= Rules.TickRate)
                {
                    // After a second in the queue, prefer a free spot at
                    // the same entrance to a detour back through the crowd.
                    if (TryOpenPickup(recruit, door, barrier)) return true;
                    var leg = recruit.Path[recruit.Waypoint] - recruit.Position;
                    if (leg.Length > .01f)
                        WalkAroundCrowd(recruit, leg * (1 / leg.Length), barrier, clearExit: true);
                }
                return true;
            }
        }
        EndProvisionWalk(recruit);
        return false;
    }

    private static void EndProvisionWalk(Citizen recruit)
    {
        recruit.Path.Clear();
        recruit.Waypoint = 0;
        recruit.RouteDeferredAt = 0;
        recruit.TrafficWait = 0;
    }

    public bool SkipProvisioning(int nation, int site, int trainee)
    {
        if (!State.Buildings.TryGetValue(site, out var barracks) || barracks.Nation != nation ||
            barracks.Queue.FirstOrDefault() is not { ProvisionDepot: > 0 } course || course.Citizen != trainee ||
            !State.Citizens.TryGetValue(trainee, out var person) || person.Nation != nation || !person.Reserved ||
            course.ProvisionUntil <= Tick) return false;
        course.ProvisionUntil = Tick;
        EndProvisionWalk(person);
        return true;
    }
}
