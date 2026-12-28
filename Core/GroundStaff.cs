namespace Sovereign.Core;

public sealed partial class Simulation
{
    // Fishing huts and hunting lodges belong to managed grounds, not the
    // ordinary building dictionary. Keep the post between trips and breaks.
    public WildZone? WorkGroundAt(int nation, Point location) => !HasFood ? null :
        FoodPlan(nation).Grounds.Where(g => g.Site is Point p && p.DistanceTo(location) <= 2.2f)
            .MinBy(g => g.Site!.Value.DistanceTo(location));

    private WildZone? WorkGround(Citizen worker) => !HasFood || worker.ManualGround == 0 ? null :
        FoodPlan(worker.Nation).Grounds.Find(g => g.Id == worker.ManualGround && g.Site != null);

    private static string GroundProfession(WildRole role) => role switch
    {
        WildRole.Hunt => "Hunter", WildRole.Fish => "Fisher", _ => "Forager"
    };

    private WildZone? QueuedGround(int nation, WorkerTask task) => !HasFood ? null :
        FoodPlan(nation).Grounds.Find(g => g.Id == task.Ground && g.Site == task.Destination && !g.Protected && !g.Suspended && g.Workers > 0);

    public WorkplaceReport AssignGround(int nation, IEnumerable<int> ids, WildZone zone, bool preview = false, bool preserveQueue = false)
    {
        bool owned = HasFood && FoodPlan(nation).Grounds.Contains(zone) && zone.Site.HasValue;
        int staff = owned ? ZoneWorkers(nation, zone) : 0, assigned = staff, eligible = 0;
        var results = new List<WorkplaceDecision>();
        var goal = zone.Site.GetValueOrDefault();
        foreach (int id in ids.Distinct())
        {
            string? issue = !owned ? "Choose a fishing hut or hunting lodge" :
                zone.Protected || zone.Suspended ? "Protected or suspended grounds" :
                zone.Workers <= 0 ? "Increase the crew limit in Food & Agriculture" : null;
            var c = State.Citizens.GetValueOrDefault(id);
            issue ??= c == null ? "Worker unavailable" : WorkerBlock(c, nation);
            if (issue == null && c != null)
            {
                eligible++;
                bool already = c.ManualGround == zone.Id || c.Wild?.Zone == zone.Id;
                if (assigned >= zone.Workers && !already) issue = "Crew full";
                else
                {
                    var route = TravelRoute(c.Position, goal, nation);
                    if (route.Count == 0) issue = "Cannot reach the grounds";
                    else
                    {
                        if (!preview)
                        {
                            BeginWorkOrder(c, WorkerOrder.Workplace, preserveQueue);
                            c.ManualGround = zone.Id;
                            FollowRoute(c, goal, route);
                            c.Activity = Activity.GoingToWork;
                        }
                        if (!already) assigned++;
                    }
                }
            }
            results.Add(new(id, 0, goal, issue ?? ""));
        }
        return WorkReport(GroundProfession(zone.Role), GroundFacility(zone) ?? "Grounds", preview ? staff : assigned, zone.Workers,
            eligible, results, preview);
    }

    private void WorkAtGround(Citizen worker, WildZone zone, float dt)
    {
        if (!zone.Suspended && !zone.Protected && zone.Site is Point site)
        {
            if (FitGround(worker, zone, dt)) return;
            if (WildChoice(worker.Nation, site, zone.Role, zone, directed:true) is { } target)
            {
                SetWildTask(worker, target, zone, true);
                return;
            }
        }
        worker.Activity = Activity.Idle;
        worker.NextAction = Time + 2;
    }

    private bool ValidManualPost(Citizen worker)
    {
        if (!CanOrder(worker, worker.Nation)) return false;
        if (worker.ManualGround != 0) return WorkGround(worker) != null;
        return State.Buildings.TryGetValue(worker.Workplace, out var site) && site.Nation == worker.Nation &&
            site.Health > 0 && site.Complete && StaffingCapacity(site) > 0;
    }
}
