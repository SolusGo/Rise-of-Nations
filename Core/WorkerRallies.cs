namespace Sovereign.Core;

public sealed partial class Simulation
{
    // Only active civic flags participate. The authoritative order lives on
    // the building, alongside the existing map marker and pause state.
    private readonly List<int> _workerRallies = [];

    public static bool CanRallyWorkers(Building b) => b.Complete && b.Health > 0 &&
        b.Kind is BuildingKind.TownHall or BuildingKind.CivicOffice or BuildingKind.MeetingHouse or BuildingKind.EldersCircle;

    private bool FreeForRally(Citizen worker) => AvailableForAssignment(worker, worker.Nation) &&
        worker.ManualGround == 0 && worker.GuardDestination == 0 && worker.Tactics == null &&
        worker.Orders.Count == 0 && worker.PausedDelivery == null;

    private bool WorkerFlag(int id, int nation, out Point flag)
    {
        flag = default;
        if (!State.Buildings.TryGetValue(id, out var site) || site.Nation != nation || !CanRallyWorkers(site) ||
            site.RallyOrders?.GetValueOrDefault(-1) is not { Disabled: false } order) return false;
        flag = order.Position;
        return true;
    }

    private void CheckWorkerRally(Citizen worker)
    {
        if (!worker.Moving || worker.WorkOrder != WorkerOrder.Automatic || worker.Activity != Activity.Idle ||
            worker.Workplace != 0 || worker.Unit != null)
        {
            worker.WorkerRallySite = 0;
            return;
        }
        if (FreeForRally(worker) && WorkerFlag(worker.WorkerRallySite, worker.Nation, out var flag) &&
            worker.Destination.DistanceTo(flag) <= 3) return;

        // The flag was moved, paused, cleared or lost. Cancel only the
        // automatic walk. Orders and the worker's actual job stay intact.
        worker.WorkerRallySite = 0;
        worker.Path.Clear();
        worker.Waypoint = 0;
        worker.RouteDeferredAt = 0;
        worker.TrafficWait = 0;
        worker.NextAction = 0;
    }

    private bool WalkToWorkerRally(Citizen worker)
    {
        if (_workerRallies.Count == 0 || !FreeForRally(worker)) return false;
        var home = WorkSite(worker.Home)?.Position ?? State.Nations[worker.Nation].Capital;
        int source = 0;
        float nearest = float.MaxValue;
        Point flag = default;
        foreach (int id in _workerRallies)
        {
            if (!WorkerFlag(id, worker.Nation, out var target)) continue;
            float distance = home.DistanceTo(State.Buildings[id].Position);
            if (distance > nearest || distance == nearest && id > source ||
                !SameShore(worker.Position, target) || !Terrain.Walkable(target) || BlocksMovement(worker.Nation, target) ||
                HasDiplomacy && Demilitarised(worker.Nation, target)) continue;
            source = id;
            nearest = distance;
            flag = target;
        }
        if (source == 0) return false;
        // Spread people around the marker without consuming the campaign random stream.
        if (worker.Position.DistanceTo(flag) <= 3) return true;
        var spot = flag + Point.Polar(worker.Id * 2.399963f, .7f + worker.Id % 6 * .38f);
        if (!Terrain.Walkable(spot) || BlocksMovement(worker.Nation, spot) ||
            !Navigation.Clear(flag, spot, TravelBarrier(worker.Nation)) ||
            HasDiplomacy && Demilitarised(worker.Nation, spot)) spot = flag;
        var route = TravelRoute(worker.Position, spot, worker.Nation);
        if (route.Count == 0 || HostileCrossing(worker.Nation, worker.Position, route)) return false;
        FollowRoute(worker, spot, route);
        worker.WorkerRallySite = source;
        return true;
    }
}
