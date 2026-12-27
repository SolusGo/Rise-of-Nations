namespace Sovereign.Core;

public sealed record SupplyRouteReport(int Depot, int Recipient, Point[] Path, float Stock, float Seconds,
    bool Exposed, bool Detour, string? Problem);

public sealed partial class Simulation
{
    public SupplyRouteReport? ReviewSupplyRoute(int nation, int companyId, int depotId)
    {
        if (!HasLocalInventories || !State.Companies.TryGetValue(companyId, out var company) ||
            company.Archived || company.Nation != nation || !State.Buildings.TryGetValue(depotId, out var store) ||
            store.Nation != nation || DepotCapacity(store, Resource.Food) <= 0 ||
            FieldMembers(company).Where(p => p.Nation == nation).MinBy(FieldDays) is not { } front) return null;
        var from = BuildingEntrance(store);
        float stock = RationStock(store, company.CivilianFoodReserve);
        var threats = SupplyThreats(nation);
        var path = CarrierPath(nation, from, front.Position, threats, out bool exposed, out bool detour);
        exposed |= threats.Any(t => t.Contains(from));
        string? problem = path.Count == 0 ? "No route. Check gates, access and the receiving shore." :
            stock < Rules.Meal ? "Too little food above the civilian reserve and existing commitments." :
            FindEnemy(nation, store.Position, 10, true) != null ? "Automatic carriers avoid this depot while enemies are close." : null;
        return new(store.Id, front.Id, path.Count == 0 ? [] : [from, .. path], stock,
            path.Count == 0 ? 0 : TravelCost(from, path) / Rules.WalkingSpeed, exposed, detour, problem);
    }

    private readonly record struct FiringZone(Point Centre, float Radius)
    {
        public bool Contains(Point p) => (Centre - p).LengthSquared < Radius * Radius;

        public bool Crosses(Point a, Point b)
        {
            // Permit a carrier caught inside a newly sighted firing zone to
            // leave it, never to cut closer on the way out.
            var edge = b - a;
            float t = edge.LengthSquared > 0 ? Math.Clamp(Dot(Centre - a, edge) / edge.LengthSquared, 0, 1) : 0;
            return t > 0 && Contains(a + edge * t);
        }
    }

    private FiringZone[] SupplyThreats(int nation)
    {
        List<FiringZone> known = [];
        foreach (var c in State.Citizens.Values)
        {
            if (c.Health <= 0 || c.Embarked != 0 || c.Unit is not UnitKind type || type == UnitKind.FlagBearer ||
                !MayFight(nation, c.Nation) || !CanSeeCitizen(nation, c)) continue;
            known.Add(new(c.Position, Math.Max(6, Rules.Units[type].Range + 2)));
        }
        foreach (var tower in State.Buildings.Values)
            if (tower.Kind == BuildingKind.Watchtower && tower.Complete && tower.Health > 0 &&
                MayFight(nation, tower.Nation) && CanSeeBuilding(nation, tower))
                known.Add(new(tower.Position, Rules.Buildings[tower.Kind].Range + 2));
        return [.. known];
    }

    private static bool Exposed(Point from, IReadOnlyList<Point> path, FiringZone[] threats, int first = 0)
    {
        if (threats.Length == 0) return false;
        for (int i = first; i < path.Count; i++)
        {
            foreach (var zone in threats)
                if (zone.Crosses(from, path[i])) return true;
            from = path[i];
        }
        return false;
    }

    private List<Point> SupplyDetour(int nation, Point from, Point to, FiringZone[] threats)
    {
        if (threats.Any(t => t.Contains(to))) return [];
        var baseRoute = TravelBarrier(nation);
        var barrier = new RouteObstacles(
            p => baseRoute.Blocks(p) || threats.Any(z => z.Contains(p) && !z.Contains(from)),
            (a, b) => baseRoute.CrossesBuilding(a, b) || threats.Any(z => z.Crosses(a, b)), true);
        var around = LandRoute(from, to, barrier);
        return Exposed(from, around, threats) ? [] : around;
    }

    private List<Point> CarrierPath(int nation, Point from, Point to, FiringZone[] threats, out bool exposed, out bool detour)
    {
        var direct = TravelRoute(from, to, nation);
        exposed = false;
        detour = false;
        if (direct.Count == 0 || !Exposed(from, direct, threats)) return direct;
        var around = SupplyDetour(nation, from, to, threats);
        if (around.Count == 0)
        {
            // A surrounded formation may have no risk-free approach. Retain
            // the legal route as a last resort and ask for an escort.
            exposed = true;
            return direct;
        }
        detour = true;
        return around;
    }

    private bool AutomaticCarrier(Citizen worker, out Company company)
    {
        company = null!;
        if (worker.Resupply is not { Automatic: true } assignment ||
            !State.Companies.TryGetValue(assignment.Company, out var force) || force.Archived || !force.AutoResupply ||
            State.Nations[worker.Nation].Administration is { Paused: true } or { Supply: false }) return false;
        company = force;
        return true;
    }

    private bool CarrierTravel(Citizen worker, Point goal)
    {
        if (!AutomaticCarrier(worker, out var company)) return Travel(worker, goal);
        if (worker.Moving && worker.Destination.DistanceTo(goal) < .55f) return true;
        if (worker.RouteRoadRevision == State.RoadRevision && Tick < worker.RetryRouteAt) return false;
        var path = CarrierPath(worker.Nation, worker.Position, goal, SupplyThreats(worker.Nation), out bool exposed, out bool detour);
        FollowRoute(worker, goal, path);
        if (!worker.Moving) DelayRoute(worker);
        else if (detour || exposed) NoteCarrierRisk(worker, company, exposed);
        return worker.Moving;
    }

    private void NoteCarrierRisk(Citizen worker, Company company, bool exposed)
    {
        if (exposed)
        {
            company.SupplyBlocker = "The delivery route is exposed. Escort the carrier or clear the approach.";
            RequestConvoyGuard(worker, worker.Destination);
        }
        if (company.LastRouteAlertDay == Day && (company.LastRouteExposed || !exposed)) return;
        company.LastRouteAlertDay = Day;
        company.LastRouteExposed = exposed;
        string message = $"{company.Name} · {worker.PersonalName} " + (exposed ?
            "has no clear supply detour. Assign an escort." : "detoured around enemy fire on the supply route.");
        Record(HistoricalEventKind.MilitarySupply, worker.Nation, worker.Id, worker.PersonalName, worker.Position,
            message, company.Id);
        if (exposed) Tell(company.Nation, message);
    }

    private void RecheckCarrier(Citizen worker)
    {
        if (!worker.Moving || worker.Embarked != 0 || worker.WorkOrder != WorkerOrder.Resupply ||
            !AutomaticCarrier(worker, out var company)) return;
        var threats = SupplyThreats(worker.Nation);
        if (CarriesConvoyFood(worker) && RedirectMovingSupply(worker, company, threats)) return;
        if (!Exposed(worker.Position, worker.Path, threats, worker.Waypoint)) return;
        var detour = SupplyDetour(worker.Nation, worker.Position, worker.Destination, threats);
        if (detour.Count > 0) FollowRoute(worker, worker.Destination, detour);
        NoteCarrierRisk(worker, company, detour.Count == 0);
    }
}
