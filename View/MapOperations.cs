using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal enum MapDetail { Terrain, Orders, Tactical }
internal readonly record struct MapSignal(Point Position, string Text, Color Colour, string Token);

internal sealed partial class Minimap
{
    internal bool AllowCommands { get; set; }
    internal bool ArmyAlerts { get; set; } = true;
    internal bool ConstructionAlerts { get; set; } = true;
    internal bool LocalView => _sim.ObservationNation == 0 && !_sim.State.Nations[0].Computer;
    internal bool ShowViews { get; set; }
    internal bool ReduceMotion { get; set; }
    internal MapDetail Detail { get; set; }
    internal MapSignal? LatestAlert { get; private set; }
    private int _eventCursor;
    private long _watchTick = -1;
    private HashSet<int> _military = [], _civilians = [];
    private readonly HashSet<Vector2I> _occupied = [];
    private readonly Dictionary<Vector2I, (int Count, Point Sum)> _formations = [];
    private readonly Dictionary<(char, int), MapSignal> _alerts = [];
    private readonly HashSet<(char, int)> _live = [];
    private readonly Dictionary<int, int> _casualties = [];
    private readonly List<MapSignal> _markersOnScreen = [];
    private MapPulses? _pulses;
    private static readonly Color SignalGold = new("#f4ce79"), SignalSalmon = new("#ff8f72"),
        SignalMint = new("#7fffd0"), SignalBlue = new("#a6d9ff");

    internal void ConnectOrders(HashSet<int> military, HashSet<int> civilians)
    {
        _military = military;
        _civilians = civilians;
        _pulses = new MapPulses { Map = this, MouseFilter = MouseFilterEnum.Ignore };
        AddChild(_pulses);
        _pulses.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }

    internal void MarkOrder(Point target)
    {
        if (Detail != MapDetail.Terrain) _pulses?.Add(new(target, "", SignalMint, ""));
        QueueRedraw();
    }

    internal void ClearTestSignals()
    {
        LatestAlert = null;
        _alerts.Clear();
        _casualties.Clear();
        _pulses?.Clear();
        _markerTick = -1;
        _watchTick = -1;
    }

    internal void Warn(MapSignal signal)
    {
        LatestAlert = signal;
        if (Detail == MapDetail.Tactical) _pulses?.Add(signal);
    }

    private void CountFormation(Citizen person)
    {
        if (_lastObserver != 0 || person.Nation != 0 || person.Health <= 0 || person.Embarked != 0) return;
        var tile = (Vector2I)(Pixel(person.Position) / 15).Floor();
        var count = _formations.GetValueOrDefault(tile);
        _formations[tile] = (count.Count + 1, count.Sum + person.Position);
    }

    // Called at HUD cadence. No path queries, sight updates or simulation
    // changes. Only a newly raised warning (never its refresh) starts a pulse.
    internal void WatchFronts()
    {
        var state = _sim.State;
        if (!LocalView)
        {
            _eventCursor = state.History.Count;
            return;
        }
        if (_watchTick == _sim.Tick && _eventCursor == state.History.Count) return;
        _watchTick = _sim.Tick;
        _live.Clear();
        void Raise(char kind, int id, Point at, string text, string token, Color colour)
        {
            var signal = new MapSignal(at, text, colour, token);
            if (!_alerts.ContainsKey((kind, id))) Warn(signal);
            _alerts[(kind, id)] = signal;
            _live.Add((kind, id));
        }
        foreach (var battle in state.ActiveBattles.Values)
            if ((battle.First.Nation == 0 || battle.Second.Nation == 0) &&
                _sim.VisibilityAt(0, battle.Position) == Sight.Visible)
                Raise('b', battle.Id, battle.Position, battle.Name, "×", SignalSalmon);
        foreach (var town in state.Settlements.Values)
            if (town.Nation == 0 && _sim.UnderSiege(town))
                Raise('t', town.Id, town.Center, $"{town.Name} under siege", "!", SignalSalmon);

        if (ArmyAlerts)
        foreach (var company in state.Companies.Values)
        {
            if (company.Nation != 0 || company.Archived) continue;
            Point? centre = null;
            bool fighting = false, critical = false;
            foreach (int id in company.Members)
            {
                if (!state.Citizens.TryGetValue(id, out var person) ||
                    person.Health <= 0 || person.Embarked != 0 || person.Nation != 0) continue;
                centre ??= person.Position;
                critical |= _sim.Readiness(person) >= SupplyCondition.Short;
                if (person.Activity == Activity.Fighting) { centre = person.Position; fighting = true; }
            }
            if (centre is not Point position) continue;
            if (fighting) Raise('c', company.Id, position, $"{company.Name} in combat", "×", SignalSalmon);
            if (company.SupplyBlocker is { Length: > 0 } problem)
                Raise('s', company.Id, position, $"{company.Name} · {problem}", "!", SignalGold);
            else if (critical)
                Raise('r', company.Id, position, $"{company.Name} needs food", "!", SignalGold);
            int previous = _casualties.GetValueOrDefault(company.Id, company.Casualties);
            if (company.Casualties > previous)
                Warn(new(position, $"{company.Name} lost {company.Casualties - previous}", SignalSalmon, "×"));
            _casualties[company.Id] = company.Casualties;
        }
        int population = _sim.Population(0);
        if (population > 0 && _sim.FoodDays(0, population) < 1)
            Raise('f', 0, state.Nations[0].Capital, "Less than one day of food", "!", SignalGold);
        if (_live.Count != _alerts.Count)
            foreach (var key in _alerts.Keys.Where(key => !_live.Contains(key)).ToArray()) _alerts.Remove(key);
        for (; _eventCursor < state.History.Count; _eventCursor++)
        {
            var item = state.History[_eventCursor];
            if (item.Nation != 0 || Detail != MapDetail.Tactical) continue;
            if (ConstructionAlerts && item.Kind == HistoricalEventKind.StructureCompleted &&
                state.Buildings.GetValueOrDefault(item.Subject) is { Kind: not (BuildingKind.Wall or BuildingKind.Road) })
                _pulses?.Add(new(item.Position, $"{item.Name} completed", SignalBlue, "+"));
            else if (item.Kind == HistoricalEventKind.StructureDestroyed)
                Warn(new(item.Position, $"{item.Name} destroyed", SignalSalmon, "!"));
        }
    }

    private void DrawOperations()
    {
        _markersOnScreen.Clear();
        if (_lastObserver != 0 || _sim.State.Nations[0].Computer || Detail == MapDetail.Terrain) return;
        if (Detail == MapDetail.Tactical)
            foreach (var (count, sum) in _formations.Values)
            {
                if (count < 6) continue;
                var at = Pixel(sum * (1f / count));
                if (!Inside(at, 7)) continue;
                DrawCircle(at, 6, DotOutline);
                DrawCircle(at, 4.5f, _nations.Color(0));
                DrawLine(at + new Vector2(-2, 0), at + new Vector2(2, 0), Paper, 2);
            }
        _occupied.Clear();
        Point total = default;
        int moves = 0;
        void DrawUnits(HashSet<int> selected)
        {
            foreach (int id in selected)
            {
                if (!_sim.State.Citizens.TryGetValue(id, out var unit) || unit.Nation != 0 ||
                    unit.Health <= 0 || unit.Embarked != 0) continue;
                var start = Pixel(unit.Position);
                if (Inside(start, 3) && _occupied.Add((Vector2I)(start / 3)))
                {
                    DrawCircle(start, 3, DotOutline);
                    DrawCircle(start, 2, Paper);
                }
                if (!unit.Moving) continue;
                var destination = unit.Path[^1];
                total += destination;
                moves++;
                var end = Pixel(destination);
                if (Inside(end, 3) && _occupied.Add((Vector2I)(end / 3) + new Vector2I(1000, 0)))
                {
                    DrawCircle(end, 2.6f, DotOutline);
                    DrawCircle(end, 1.7f, SignalMint);
                }
            }
        }
        DrawUnits(_military);
        DrawUnits(_civilians);
        if (moves > 0)
        {
            var at = Pixel(total * (1f / moves));
            if (Inside(at, 6))
            {
                DrawCircle(at, 5, DotOutline, false, 3, true);
                DrawCircle(at, 5, SignalMint, false, 1.5f, true);
            }
        }
        if (ShowViews && _sim.State.Nations[0].Chart is { } chart)
            foreach (var (slot, view) in chart.Views)
                Marker(new(view.Position, $"View {slot} · {view.Name}", SignalBlue, slot.ToString()));
        if (Detail == MapDetail.Tactical)
            foreach (var signal in _alerts.Values)
                Marker(signal);
    }

    private void Marker(MapSignal signal)
    {
        var p = Pixel(signal.Position);
        if (!Inside(p, 7)) return;
        _markersOnScreen.Add(signal);
        DrawCircle(p, 7, DotOutline);
        DrawString(ThemeDB.FallbackFont, p + new Vector2(-7, 4), signal.Token, HorizontalAlignment.Center, 14, 12, signal.Colour);
    }

    private MapSignal? SignalAt(Vector2 cursor)
    {
        if (!LocalView || Detail == MapDetail.Terrain) return null;
        if (_pulses?.Hit(cursor) is { } pulse) return pulse;
        for (int i = _markersOnScreen.Count - 1; i >= 0; i--)
            if (Pixel(_markersOnScreen[i].Position).DistanceTo(cursor) <= 7) return _markersOnScreen[i];
        return null;
    }
}

// Animate only this lightweight transparent child between HUD refreshes.
// Rebuilding relief, markers and camera footprints at frame rate is costly.
internal sealed partial class MapPulses : Control
{
    internal Minimap Map { get; init; } = null!;
    private readonly List<(MapSignal Signal, ulong Begin)> _pending = [];

    internal void Clear() { _pending.Clear(); QueueRedraw(); }

    internal void Add(MapSignal signal)
    {
        if (_pending.Count >= 12) _pending.RemoveAt(0);
        _pending.Add((signal, Time.GetTicksMsec()));
        SetProcess(true);
        QueueRedraw();
    }

    public override void _Process(double delta)
    {
        ulong now = Time.GetTicksMsec();
        while (_pending.Count > 0 && now - _pending[0].Begin >= 1700) _pending.RemoveAt(0);
        if (_pending.Count == 0) SetProcess(false);
        QueueRedraw();
    }

    internal MapSignal? Hit(Vector2 cursor)
    {
        for (int i = _pending.Count - 1; i >= 0; i--)
        {
            var item = _pending[i].Signal;
            if (Map.Detail == MapDetail.Tactical && item.Text.Length > 0 && Map.Pixel(item.Position).DistanceTo(cursor) <= 8) return item;
        }
        return null;
    }

    public override void _Draw()
    {
        if (!Map.LocalView || Map.Detail == MapDetail.Terrain) return;
        ulong now = Time.GetTicksMsec();
        foreach (var (signal, begin) in _pending)
        {
            if (signal.Token.Length > 0 && Map.Detail != MapDetail.Tactical) continue;
            var pos = Map.Pixel(signal.Position);
            float t = Math.Clamp((now - begin) / 1700f, 0, 1);
            float radius = Map.ReduceMotion ? 8 : 6 + 13 * t;
            radius = Math.Min(radius, Math.Min(Math.Min(pos.X, Size.X - pos.X), Math.Min(pos.Y, Size.Y - pos.Y)) - 1);
            if (radius < 3) continue;
            DrawCircle(pos, radius, new Color("#081e2a") { A = .8f * (1 - t) }, false, 3, true);
            DrawCircle(pos, radius, new Color(signal.Colour, 1 - t), false, 1.8f, true);
            if (signal.Token.Length > 0 && radius >= 6)
                DrawString(ThemeDB.FallbackFont, pos + new Vector2(-7, 4), signal.Token,
                    HorizontalAlignment.Center, 14, 12, signal.Colour);
        }
    }
}
