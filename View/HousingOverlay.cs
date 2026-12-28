using Godot;
using Sovereign.Core;

namespace Sovereign.View;

// Project the actual four world-space corners into the map canvas. The HUD
// stays above this non-interactive layer, but a tree or roof cannot hide it.
internal sealed partial class HousingOverlay : Node2D
{
    private StrategyCamera _camera = null!;
    private Landscape _land = null!;
    private Simulation _sim = null!;
    private HousingZone? _draft, _confirmed;
    private ulong _confirmationEnd;
    private (long Tick, int Count, int Roads, int Borders, int Nation, int Edit, bool Compact) _revision;
    private readonly List<(HousingZone Bounds, bool Selected)> _saved = [];
    private readonly Vector2[] _corners = new Vector2[5];
    private HousingSurvey _survey = new([], [], "", 0);
    private bool _blocked;
    private Transform3D _transform;
    private Vector2 _viewport;
    private float _zoom;
    private static readonly Color Ink = new("#091921"), ValidColor = new("#7af5cc"), Warning = new("#ffca6e"),
        Invalid = new("#ff8976"), Ivory = new("#fffae5");
    public string Message { get; private set; } = "";
    internal HousingZone? Draft => _draft;
    internal int Plots => _survey.Plots.Count;
    internal string? Purpose {get;set;}
    private string? _previousPurpose;
    internal bool CanSave => !_blocked && _draft is HousingZone zone && (Purpose!=null || _sim.ValidHousingBounds(zone));

    internal void Bind(StrategyCamera camera, Landscape land, Simulation sim)
    {
        _camera = camera;
        _land = land;
        _sim = sim;
        Visible = false;
    }

    internal void Confirm(HousingZone bounds)
    {
        _confirmed = bounds;
        _confirmationEnd = Time.GetTicksMsec() + 1750;
    }

    internal void UpdateBounds(HousingZone? draft, bool showDistricts, int selected, bool blocked)
    {
        bool changed = _draft != draft || _blocked != blocked || _previousPurpose!=Purpose;
        _previousPurpose=Purpose;
        if(Purpose!=null)showDistricts=false;
        if (_confirmed.HasValue && (draft.HasValue || showDistricts || Time.GetTicksMsec() >= _confirmationEnd))
        {
            _confirmed = null;
            changed = true;
        }
        if (!showDistricts && draft is null && !_confirmed.HasValue && !Visible) return;
        int nation = Math.Max(0, _sim.ObservationNation);
        var districts = _sim.State.Nations[nation].HousingDistricts;
        int count = showDistricts ? districts.Count : 0;
        if (count != _saved.Count || showDistricts &&
            !districts.Values.Select(d => (d.Bounds, d.Id == selected)).SequenceEqual(_saved))
        {
            _saved.Clear();
            if (showDistricts)
                foreach (var d in districts.Values) _saved.Add((d.Bounds, d.Id == selected));
            changed = true;
        }
        bool compact = districts.GetValueOrDefault(selected)?.Compact == true;
        var revision = (_sim.Tick, _sim.State.Buildings.Count, _sim.State.RoadRevision,
            _sim.Borders.Revision, _sim.ObservationNation, selected, compact);
        if (draft is HousingZone area && (changed || revision != _revision))
        {
            _survey = Purpose!=null ? new([],[],Purpose,0) : _sim.PreviewHousing(nation, area, compact, districts.GetValueOrDefault(selected));
            Message = _survey.Message;
            if (blocked) Message = "Move the pointer back onto the map.";
            _revision = revision;
            changed = true;
        }
        else if (!draft.HasValue && _draft.HasValue)
        {
            Message = "";
            _survey = new([], [], "", 0);
        }
        _draft = draft;
        _blocked = blocked;
        bool visible = draft.HasValue || count > 0 || _confirmed.HasValue;
        if (Visible != visible) { Visible = visible; changed = true; }
        if (!visible) return;
        var size = GetViewportRect().Size;
        if (!changed && _transform == _camera.GlobalTransform && _zoom == _camera.Size && _viewport == size) return;
        _transform = _camera.GlobalTransform;
        _zoom = _camera.Size;
        _viewport = size;
        QueueRedraw();
    }

    private Vector2 Project(Point point)
    {
        var p = _land.Ground(point);
        p.Y = Math.Max(0, p.Y);
        return _camera.UnprojectPosition(p);
    }

    private void ProjectBounds(HousingZone zone)
    {
        _corners[0] = _corners[4] = Project(zone.Min);
        _corners[1] = Project(new(zone.Max.X, zone.Min.Y));
        _corners[2] = Project(zone.Max);
        _corners[3] = Project(new(zone.Min.X, zone.Max.Y));
    }

    private void Tint(Color color)
    {
        // A click or a drag in just one direction can have zero area.
        var v = _corners;
        if (Math.Abs((v[1]-v[0]).Cross(v[2]-v[0])) > .5f)
            DrawColoredPolygon([v[0], v[1], v[2]], color);
        if (Math.Abs((v[2]-v[0]).Cross(v[3]-v[0])) > .5f)
            DrawColoredPolygon([v[0], v[2], v[3]], color);
    }

    public override void _Draw()
    {
        foreach (var (zone, selected) in _saved)
        {
            ProjectBounds(zone);
            Tint(new Color(ValidColor, selected ? .13f : .054f));
            DrawPolyline(_corners, new Color(Ink,.66f), 4, true);
            for (int i = 0; i < 4; i++)
                DrawDashedLine(_corners[i], _corners[i+1], selected ? Ivory : ValidColor, 2, 8, true, true);
        }
        if (_confirmed is HousingZone saved)
        {
            ProjectBounds(saved);
            Boundary(ValidColor);
            Caption("Housing area saved", ValidColor);
        }
        if (_draft is not HousingZone active) return;
        Color edge = !CanSave ? Invalid : Purpose==null && _survey.Ready == 0 ? Warning : ValidColor;
        if (CanSave)
        {
            float r = _sim.Rules.Buildings[BuildingKind.House].Radius;
            var half = new Point(r, r);
            foreach (var plot in _survey.Plots)
            {
                ProjectBounds(new HousingZone(plot - half, plot + half));
                if (_survey.Blocked.ContainsKey(plot))
                {
                    Tint(new Color(Warning, .25f));
                    DrawPolyline(_corners, Warning, 1.5f, true);
                    DrawLine(_corners[0], _corners[2], Warning, 2, true);
                    DrawLine(_corners[1], _corners[3], Warning, 2, true);
                    continue;
                }
                Tint(new Color(ValidColor, .26f));
                DrawPolyline(_corners, new Color(Ivory, .82f), 1.4f, true);
                if (_corners[0].DistanceTo(_corners[1]) < 23) continue;
                var p = Project(plot);
                DrawCircle(p, 9.5f, new Color(Ink, .8f), true, -1, true);
                DrawPolyline([p+new Vector2(-5,0), p+new Vector2(0,-5), p+new Vector2(5,0)], Ivory, 2, true);
                DrawRect(new Rect2(p+new Vector2(-3.5f,0), new Vector2(7,4.5f)), Ivory);
                DrawRect(new Rect2(p+new Vector2(-1,1), new Vector2(2,3.5f)), Ink);
            }
        }
        ProjectBounds(active);
        Boundary(edge);
        string hint = _blocked ? "Back to map" : Purpose!=null ? Purpose : !CanSave ? "Min 8 × 8 m" :
            Plots == 0 ? "No plots found" : $"~{_survey.Beds} beds   ·   {_survey.Ready}/{Plots} ready";
        Caption($"{active.Max.X - active.Min.X:0.#} × {active.Max.Y - active.Min.Y:0.#} m   ·   {hint}", edge);
    }

    private void Boundary(Color color)
    {
        Tint(new Color(color, .16f));
        DrawPolyline(_corners, new Color(Ink,.91f), 6, true);
        DrawPolyline(_corners, color, 3, true);
        for (int i = 0; i < 4; i++)
        {
            Vector2 p = _corners[i];
            var a = _corners[(i+3)%4] - p;
            var b = _corners[i+1] - p;
            if (a.LengthSquared() > 9 && b.LengthSquared() > 9)
                DrawPolyline([p+a.LimitLength(18),p,p+b.LimitLength(18)], Ivory, 4, true);
            DrawRect(new Rect2(p-Vector2.One*5, Vector2.One*10), Ink);
            DrawRect(new Rect2(p-Vector2.One*3, Vector2.One*6), Ivory);
        }
    }

    private void Caption(string text, Color accent)
    {
        var font = ThemeDB.FallbackFont;
        float width = font.GetStringSize(text, fontSize: 15).X + 32;
        var middle = (_corners[0] + _corners[2]) * .5f;
        float y = _corners.Min(p => p.Y) - 50;
        if (y < 116) y = _corners.Max(p => p.Y) + 15;
        var pos = new Vector2(Mathf.Clamp(middle.X-width/2, 12, _viewport.X-width-12),
            Mathf.Clamp(y, 116, _viewport.Y-63)).Round();
        DrawRect(new Rect2(pos+new Vector2(0,3), new Vector2(width,34)), new Color("#06141588"));
        DrawRect(new Rect2(pos, new Vector2(width,34)), new Color("#10232bf7"));
        DrawRect(new Rect2(pos, new Vector2(width,34)), new Color(accent,.82f), false, 1.4f);
        DrawRect(new Rect2(pos, new Vector2(4,34)), accent);
        DrawString(font, pos+new Vector2(17,22), text, fontSize: 15, modulate: Ivory);
    }
}
