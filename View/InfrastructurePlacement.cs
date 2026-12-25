using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private readonly List<Point> _infrastructure = [];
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
        _invalidSegment = null;
        _lineProblem = null;
        Point? entrance = kind == BuildingKind.Road ? Sim.RoadSnap(0, cursor) : null;
        Point end = entrance ?? cursor;
        float length = last.DistanceTo(end);
        float spacing = kind == BuildingKind.Wall ? Simulation.WallSpacing : Simulation.RoadSpacing;
        float first = _connectTower ? 3.2f : spacing;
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

    private bool QueueSegment(BuildingKind kind, Point at)
    {
        float minimumGap = kind == BuildingKind.Road ? 1.05f : 1.18f;
        if (_infrastructure.Any(point => point.DistanceTo(at) < minimumGap))
            return false;
        if (kind == BuildingKind.Road && Sim.At(at) is { Nation: 0, Kind: BuildingKind.Road } road &&
            road.Position.DistanceTo(at) < minimumGap)
        {
            _lastRoad = road.Position;
            return false;
        }
        _lineProblem = Sim.PlacementProblem(0, kind, at, checkFunds: false);
        if (_lineProblem is null && Sim.Rules.Buildings[kind].Cost.Any(cost =>
                Sim.State.Nations[0].Amount(cost.Key) < cost.Value * (_infrastructure.Count + 1)))
            _lineProblem = "Insufficient materials for the next segment";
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
        int placed = 0;
        string? problem = _lineProblem;
        // The economy keeps running during a drag. Local depots charge on pickup,
        // so checking each individual Place call would overcommit the same stone.
        var cost = Sim.Rules.Buildings[kind].Cost;
        var available = cost.Keys.ToDictionary(key => key, key => Sim.State.Nations[0].Amount(key));
        foreach (var point in _infrastructure)
        {
            if (cost.Any(item => available[item.Key] < item.Value * (placed + 1)))
            {
                problem = "Insufficient materials for the next segment";
                break;
            }
            if (!Sim.Place(0, kind, point, out var reason))
            {
                problem = reason;
                break;
            }
            if (kind == BuildingKind.Wall) Site = Sim.At(point)?.Id ?? 0;
            placed++;
        }
        if (placed > 0 || problem is not null)
        {
            string result = $"{placed} {Sim.Rules.Buildings[kind].Name.ToLowerInvariant()} {(placed == 1 ? "segment" : "segments")} queued.";
            _hud?.Log(problem is null ? result : $"{result} {problem}.");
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
    }
}
