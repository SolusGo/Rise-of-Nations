namespace Sovereign.Core;

public sealed partial class Simulation
{
    public const float RoadSpacing = 2.05f;
    public const float RoadJoinDistance = 2.48f;
    private const float EntranceApproach = 4.8f;
    private RoadNetwork? _roadNetwork;
    private int _cachedRoadRevision = -1;

    private RoadNetwork Paving
    {
        get
        {
            if (_roadNetwork is null || _cachedRoadRevision != State.RoadRevision)
            {
                _roadNetwork = new RoadNetwork(this);
                _cachedRoadRevision = State.RoadRevision;
            }
            return _roadNetwork;
        }
    }

    public Point BuildingEntrance(Building building)
    {
        float depth = building.Kind switch
        {
            BuildingKind.TownHall => 3.65f, BuildingKind.House => 1.76f,
            BuildingKind.Farm => 2.9f, BuildingKind.LumberCamp => 1.56f,
            BuildingKind.Quarry => 2.1f, BuildingKind.IronMine => 2.93f,
            BuildingKind.Warehouse => 2.33f, BuildingKind.Marketplace => 2.15f,
            BuildingKind.Barracks => 2.35f, BuildingKind.Watchtower => 1.28f,
            BuildingKind.Farmhouse => 2.04f, BuildingKind.Wall or BuildingKind.Gate => 1.39f,
            _ => 0
        };
        var doorway = building.Position + new Point(0, depth);
        return Terrain.Walkable(doorway) ? doorway : building.Position;
    }

    public Point? RoadSnap(int nation, Point point)
    {
        var candidate = _sites.Around(point, 12).Where(building => building.Kind != BuildingKind.Road &&
                building.Nation == nation && building.Health > 0)
            .Select(building => (Door: BuildingEntrance(building), Apron: RoadApron(building)))
            .Where(site => MathF.Abs(site.Door.X - point.X) <= 1.65f &&
                point.Y >= site.Door.Y - 0.8f && point.Y <= site.Apron.Y + 1.2f)
            .OrderBy(site => site.Apron.DistanceTo(point)).FirstOrDefault();
        return candidate != default && Terrain.Walkable(candidate.Apron) && Navigation.Clear(candidate.Door, candidate.Apron)
            ? candidate.Apron : null;
    }

    public IEnumerable<EntranceLink> EntranceLinks()
    {
        foreach (var building in State.Buildings.Values)
        {
            if (building.Kind == BuildingKind.Road || building.Health <= 0)
                continue;
            Point door = BuildingEntrance(building);
            Point apron = RoadApron(building);
            var road = _sites.Around(apron, EntranceApproach).Where(site =>
                    site.Kind == BuildingKind.Road && site.Nation == building.Nation && site.Health > 0 &&
                    site.Position.Y >= apron.Y - 0.35f && MathF.Abs(site.Position.X - apron.X) <= 1.95f &&
                    site.Position.DistanceTo(apron) <= 1.85f && Navigation.Clear(door, site.Position))
                .OrderByDescending(site => site.Complete).ThenBy(site => site.Position.DistanceTo(apron)).ThenBy(site => site.Id)
                .FirstOrDefault();
            if (road is not null)
                yield return new EntranceLink(building, road, door);
        }
    }

    private Point RoadApron(Building building) => building.Position +
        new Point(0, Rules.Buildings[building.Kind].Radius + Rules.Buildings[BuildingKind.Road].Radius + 0.58f);

    private bool AffectsPaving(Building building) => building.Kind == BuildingKind.Road || CanJoinWall(building.Kind) ||
        _sites.Around(RoadApron(building), 2.05f).Any(road => road is { Kind: BuildingKind.Road, Complete: true, Health: > 0 } &&
            road.Nation == building.Nation && road.Position.DistanceTo(RoadApron(building)) <= 2.05f);

    public List<Point> TravelRoute(Point from, Point to, int nation = 0) => Navigation.Route(from, to, Paving, TravelBarrier(nation));

    public float TravelCost(Point from, IEnumerable<Point> route) => Paving.TripCost(from, route);

    public IEnumerable<Building> RoadNeighbors(Building road) => _sites.Around(road.Position, RoadJoinDistance)
        .Where(site => site.Id != road.Id && site.Kind == BuildingKind.Road && site.Nation == road.Nation &&
            site.Health > 0 && site.Position.DistanceTo(road.Position) <= RoadJoinDistance);

    public IEnumerable<Building> RoadRoute(Building start)
    {
        if (!IsRouteSegment(start.Kind) || start.Health <= 0)
            yield break;
        var open = new Queue<Building>();
        var seen = new HashSet<int> { start.Id };
        open.Enqueue(start);
        while (open.TryDequeue(out var road))
        {
            yield return road;
            var neighbors = road.Kind == BuildingKind.Road ? RoadNeighbors(road) :
                _sites.Around(road.Position, 2.62f).Where(site => site.Id != road.Id && IsRampart(site.Kind) &&
                    site.Nation == road.Nation && site.Health > 0 && site.Position.DistanceTo(road.Position) <= 2.62f);
            foreach (var neighbor in neighbors.OrderBy(site => site.Id))
                if (seen.Add(neighbor.Id))
                    open.Enqueue(neighbor);
        }
    }

    private bool AdvanceRoadCrew(Citizen worker, Building finished)
    {
        if (worker.WorkOrder != WorkerOrder.Build || !IsRouteSegment(finished.Kind) || !CanOrder(worker, finished.Nation))
            return false;
        foreach (var next in RoadRoute(finished))
        {
            if (next.Complete || Workers(next.Id) >= Rules.Buildings[next.Kind].Builders)
                continue;
            if (SendBuilder(worker, next))
                return true;
        }
        return false;
    }
}
