using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private readonly List<Point> _infrastructure = [];
    private readonly Dictionary<Sovereign.Core.Resource, float> _routeStock = [];
    private Point? _lineOrigin, _invalidSegment;
    private bool _connectTower;
    private string? _lineProblem;
    internal IReadOnlyList<Point> InfrastructureDraft => _infrastructure;
    internal Point? InfrastructureOrigin => _lineOrigin;
    internal Point? InvalidSegment => _invalidSegment;
    internal string? InfrastructureProblem => _lineProblem;

    private void StartInfrastructure(BuildingKind kind, Point at)
    {
        ResetInfrastructure();
        foreach (var material in Sim.Rules.Buildings[kind].Cost.Keys)
            _routeStock[material] = Sim.UncommittedStock(0, material);
        if (kind == BuildingKind.Road) at = Sim.RoadSnap(0, at) ?? at;
        if (Sim.At(at) is { Nation: 0 } existing &&
            (kind == BuildingKind.Road ? existing.Kind == BuildingKind.Road :
                Simulation.IsRampart(existing.Kind) || existing.Kind == BuildingKind.Watchtower))
        {
            _lastRoad = _lineOrigin = existing.Position;
            _connectTower = existing.Kind == BuildingKind.Watchtower;
            return;
        }
        QueueSegment(kind, at);
        if (_lineProblem is not null)
        {
            _hud?.Log(_lineProblem);
            ResetInfrastructure();
        }
    }

    private void ExtendInfrastructure(BuildingKind kind, Point cursor)
    {
        if (_lastRoad is not Point last) return;
        if (_invalidSegment is Point blocked && blocked.DistanceTo(cursor) < .1f) return;
        _invalidSegment = null;
        _lineProblem = null;
        Point? entrance = kind == BuildingKind.Road ? Sim.RoadSnap(0, cursor) : null;
        Point end = entrance ?? cursor;
        float length = last.DistanceTo(end);
        float spacing = kind == BuildingKind.Wall ? Simulation.WallSpacing : Simulation.RoadSpacing;
        float first = _connectTower ? 3.2f : spacing;
        if (kind == BuildingKind.Wall && JoinExistingWall(cursor)) return;
        if (entrance is not null && length >= 1.05f && length <= Simulation.RoadJoinDistance)
        {
            QueueSegment(kind, end);
            return;
        }
        if (length < first) return;
        int count = Math.Min(45, 1 + (int)((length - first) / spacing));
        for (int index = 0; index < count; index++)
        {
            Point at = Point.Lerp(last, end, (first + index * spacing) / length);
            if (Sim.At(at) is { Nation: 0, Kind: BuildingKind.Road } road && kind == BuildingKind.Road &&
                road.Position.DistanceTo(at) < 1.05f)
            {
                _lastRoad = road.Position;
                break;
            }
            if (!QueueSegment(kind, at)) break;
        }
    }

    private bool JoinExistingWall(Point cursor)
    {
        if (_lastRoad is not Point last || Sim.At(cursor) is not { Nation: 0, Health: > 0 } link ||
            link.Position == last || !Simulation.IsRampart(link.Kind) && link.Kind != BuildingKind.Watchtower) return false;
        float reach = _connectTower || link.Kind == BuildingKind.Watchtower
            ? Simulation.TowerLinkDistance : Simulation.WallLinkDistance;
        if (last.DistanceTo(link.Position) > reach || !Sim.Navigation.Clear(last, link.Position)) return false;
        _lastRoad = link.Position;
        _connectTower = link.Kind == BuildingKind.Watchtower;
        return true;
    }

    private bool QueueSegment(BuildingKind kind, Point at)
    {
        float minimumGap = kind == BuildingKind.Road ? 1.05f : 1.18f;
        if (_infrastructure.Any(point => point.DistanceTo(at) < minimumGap))
        {
            _lineProblem = "Route doubles back here. Drag away from the marked section";
            _invalidSegment = at;
            return false;
        }
        if (kind == BuildingKind.Wall && JoinExistingWall(at)) return false;
        if (kind == BuildingKind.Road && Sim.At(at) is { Nation: 0, Kind: BuildingKind.Road } road &&
            road.Position.DistanceTo(at) < minimumGap)
        {
            _lastRoad = road.Position;
            return false;
        }
        _lineProblem = Sim.PlacementProblem(0, kind, at, checkFunds: false);
        if (_lineProblem is null)
            foreach (var (material, amount) in Sim.Rules.Buildings[kind].Cost)
                if (_routeStock[material] < amount * (_infrastructure.Count + 1))
                {
                    _lineProblem = $"Need {amount:0.#} more {material} per section. Earlier orders have priority";
                    break;
                }
        if (_lineProblem is not null)
        {
            _invalidSegment = at;
            return false;
        }
        _infrastructure.Add(at);
        _lastRoad = at;
        _connectTower = false;
        return true;
    }

    private void CommitInfrastructure(BuildingKind kind, Vector2 screen)
    {
        if (_lastRoad is null) return;
        if (Camera.PickGround(screen) is Point at) ExtendInfrastructure(kind, at);
        var projects = new List<Building>();
        string? problem = _lineProblem;
        // The economy keeps running during a drag. Local depots charge on pickup,
        // so checking each individual Place call would overcommit the same stone.
        var cost = Sim.Rules.Buildings[kind].Cost;
        var available = cost.Keys.ToDictionary(key => key, key => Sim.UncommittedStock(0, key));
        foreach (var point in _infrastructure)
        {
            if (cost.Any(item => available[item.Key] < item.Value * (projects.Count + 1)))
            {
                problem = "Insufficient materials for the next segment";
                break;
            }
            if (!Sim.Place(0, kind, point, out var reason))
            {
                problem = reason;
                break;
            }
            if (Sim.At(point) is { } project) projects.Add(project);
        }
        int placed = projects.Count;
        if (placed > 0)
        {
            Sim.StaffRoute(0, projects);
            if (kind == BuildingKind.Wall) InspectSite(projects[^1]);
        }
        if (placed > 0 || problem is not null)
        {
            string result = $"{placed} {(kind == BuildingKind.Wall ? "wall" : "road")} {(placed == 1 ? "section" : "sections")} queued.";
            int crew = projects.Sum(Sim.Builders);
            string next = crew > 0 ? $"{crew} builders assigned." : projects.Any(Sim.CanAutoStaff)
                ? "Waiting for free builders." : "Assign builders or turn on Auto work.";
            _hud?.Log($"{result} {(problem == null ? next : problem + ".")}");
        }
        ResetInfrastructure();
        _hud?.Refresh();
    }

    private void ResetInfrastructure()
    {
        _lastRoad = _lineOrigin = _invalidSegment = null;
        _lineProblem = null;
        _connectTower = false;
        _infrastructure.Clear();
        _routeStock.Clear();
    }
}
