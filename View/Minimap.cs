using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal sealed partial class Minimap : Control
{
    private Simulation _sim = null!;
    private StrategyCamera _camera = null!;
    private static readonly Color Fog = new("#111f30");
    private static readonly Color Paper = new("#fff4ca");
    // The image expects RGBA bytes. Pack once per colour, in native byte order.
    private static uint Packed(Color colour, byte alpha = 255) =>
        BitConverter.ToUInt32(stackalloc byte[] { (byte)colour.R8, (byte)colour.G8, (byte)colour.B8, alpha });
    private Vector2 _origin;
    private bool _dragging;
    public int Zoom { get; private set; } = 1;
    public event Action<int>? ZoomChanged;
    private int _sight = -1;
    private int _lastObserver = int.MinValue;
    private long _markerTick = -1;
    private int _buildingCount;
    private ImageTexture? _markers;
    private byte[] _dots = [];
    private byte[] _buildingDots = [];
    private readonly record struct SiteDot(Point Position, int Nation, bool Capital);
    private readonly List<SiteDot> _sites = [];
    private static readonly Color DotOutline = new("#1b2320");
    private Vector2I _dotSize;
    internal Action<double>? MeasureDraw { get; set; }
    private NationVisuals _nations = null!;
    public bool Political { get; set; }
    public event Action<Point>? Pan;
    internal event Action<Point, InputEventMouseButton>? OrderRequested;
    internal string QueueHint { get; set; } = "";

    public void Bind(Simulation sim, StrategyCamera camera, NationVisuals nations)
    {
        _sim = sim;
        _camera = camera;
        _nations = nations;
        Name = "WorldMinimap";
        MouseFilter = MouseFilterEnum.Stop;
        MouseDefaultCursorShape = CursorShape.Cross;
        TextureFilter = TextureFilterEnum.Linear;
        _ground = Relief(sim.Terrain);
        sim.TreeChanged += UpdateForest;
        TreeExiting += () => sim.TreeChanged -= UpdateForest;
        _eventCursor = sim.State.History.Count;
    }

    public void CycleZoom() => SetZoom(Zoom == 4 ? 1 : Zoom * 2);

    private void SetZoom(int value)
    {
        if (value == Zoom) return;
        Zoom = value;
        _dragging = false;
        _markerTick = -1;
        ZoomChanged?.Invoke(Zoom);
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_ground is null || Size.X < 1 || Size.Y < 1) return;
        long start = MeasureDraw is null ? 0 : System.Diagnostics.Stopwatch.GetTimestamp();
        bool masked = _sim.HasReconnaissance && _sim.ObservationNation >= 0;
        bool viewpointChanged = _lastObserver != _sim.ObservationNation || masked && _sight != _sim.SightRevision;
        // Freeze the transform while dragging so the map cannot run away
        // under the pointer. Quantize the window to whole relief texels.
        var previous = _origin;
        if (!_dragging)
        {
            _origin = (Unit(_camera.FocusPoint) - Vector2.One * (.5f / Zoom))
                .Clamp(Vector2.Zero, Vector2.One * (1f - 1f / Zoom));
            _origin = (_origin * Pixels).Round() / Pixels;
        }
        bool shifted = previous != _origin;
        DrawTerrain(masked, viewpointChanged);
        // One transparent layer for all live contacts. Drawing every disc as a
        // canvas command each frame is expensive even when the camera is still.
        var extent = new Vector2I(Math.Clamp((int)(Size.X * 2), 1, 1024), Math.Clamp((int)(Size.Y * 2), 1, 1024));
        if (shifted || viewpointChanged || _markerTick != _sim.Tick || _buildingCount != _sim.State.Buildings.Count || extent != _dotSize)
        {
            _lastObserver = _sim.ObservationNation;
            _sight = _sim.SightRevision;
            _markerTick = _sim.Tick;
            _buildingCount = _sim.State.Buildings.Count;
            bool resize = _dotSize != extent;
            _dotSize = extent;
            if (resize)
            {
                _dots = new byte[4 * extent.X * extent.Y];
                _buildingDots = new byte[_dots.Length];
            }
            // Capture the exact ordered list seen by this observer. A building
            // changing hands or disappearing into fog need not change the count.
            int count = 0;
            bool changed = resize || shifted || _drawnZoom != Zoom;
            _drawnZoom = Zoom;
            foreach (var building in _sim.State.Buildings.Values)
                if (building.Kind != BuildingKind.Road && _sim.CanSeeBuilding(_lastObserver, building))
                {
                    var marker = new SiteDot(building.Position, building.Nation, building.Kind == BuildingKind.TownHall);
                    if (count == _sites.Count) { _sites.Add(marker); changed = true; }
                    else if (_sites[count] != marker) { _sites[count] = marker; changed = true; }
                    count++;
                }
            if (count < _sites.Count)
            {
                _sites.RemoveRange(count, _sites.Count - count);
                changed = true;
            }
            uint outline = Packed(DotOutline);
            if (changed)
            {
                Array.Clear(_buildingDots);
                foreach (var marker in _sites)
                {
                    if (marker.Capital) continue;
                    float radius = Zoom == 1 ? 1.5f : 2;
                    Dot(_buildingDots, (Unit(marker.Position) - _origin) * Zoom,
                        radius + .6f, radius, outline, Packed(_nations.Color(marker.Nation)));
                }
            }
            _buildingDots.CopyTo(_dots, 0);
            _formations.Clear();
            // Size is a native property. Fetch it once for all formations.
            Vector2 mapSize = Size;
            int previousNation = -1;
            uint uniform = 0;
            foreach (var c in _sim.State.Citizens.Values)
                if (c.Unit is not null && _sim.CanSeeCitizen(_lastObserver, c))
                {
                    if (previousNation != c.Nation)
                    {
                        previousNation = c.Nation;
                        uniform = Packed(_nations.Color(c.Nation).Lightened(.3f));
                    }
                    Vector2 relative = Unit(c.Position) - _origin;
                    Dot(_dots, relative * Zoom, 2.7f, 1.9f, outline, uniform);
                    CountFormation(c, relative * mapSize * Zoom);
                }
            using var image = Image.CreateFromData(extent.X, extent.Y, false, Image.Format.Rgba8, _dots);
            if (resize || _markers is null) _markers = ImageTexture.CreateFromImage(image);
            else _markers.Update(image);
        }
        DrawTextureRect(_markers, new Rect2(Vector2.Zero, Size), false);
        DrawFootprint();
        foreach (var ship in _sim.State.Vessels.Values)
        {
            if (ship.Health <= 0 || ship.Nation != _lastObserver && _sim.VisibilityAt(_lastObserver, ship.Position) != Sight.Visible)
                continue;
            var p = Pixel(ship.Position);
            if (!Inside(p, 5)) continue;
            DrawColoredPolygon([p + new Vector2(0, -5), p + new Vector2(5, 4), p + new Vector2(-5, 4)], DotOutline);
            DrawColoredPolygon([p + new Vector2(0, -3), p + new Vector2(3, 3), p + new Vector2(-3, 3)], _nations.Color(ship.Nation));
        }
        foreach (var marker in _sites)
            if (marker.Capital) DrawHall(Pixel(marker.Position), marker.Nation);
        DrawOperations();
        DrawScale();
        DrawRect(new Rect2(Vector2.Zero, Size), new Color("#ac925e"), false, 1);
        MeasureDraw?.Invoke(System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds);
    }

    private int _drawnZoom;
    private bool Inside(Vector2 p, float radius) => p.X >= radius && p.Y >= radius &&
        p.X <= Size.X - radius && p.Y <= Size.Y - radius;

    private void DrawHall(Vector2 p, int nation)
    {
        if (!Inside(p, 8)) return;
        Vector2[] Diamond(float r) => [p + Vector2.Up * r, p + Vector2.Right * r, p + Vector2.Down * r, p + Vector2.Left * r];
        DrawColoredPolygon(Diamond(9.5f), DotOutline);
        DrawColoredPolygon(Diamond(7.6f), Paper);
        DrawColoredPolygon(Diamond(6), _nations.Color(nation));
        if (nation == _lastObserver) DrawCircle(p, 1.9f, DotOutline);
    }

    public override string _GetTooltip(Vector2 atPosition)
    {
        if (_sim is null) return "";
        int viewer = _sim.ObservationNation;
        // The hover readout must use the same visibility rules as live markers.
        var at = PointAt(atPosition);
        var nearest = _sim.State.Buildings.Values.Where(site => site.Kind != BuildingKind.Road &&
                site.Health > 0 && site.Position.DistanceTo(at) <= _sim.Terrain.Half * 20 / (Size.X * Zoom) &&
                _sim.CanSeeBuilding(viewer, site))
            .OrderByDescending(site => site.Kind == BuildingKind.TownHall)
            .ThenBy(site => site.Position.DistanceTo(at)).FirstOrDefault();
        string signal = SignalAt(atPosition)?.Text ?? "";
        if (nearest is not null)
            return $"{_sim.State.Nations[nearest.Nation].Name}  |  {_sim.Rules.Buildings[nearest.Kind].Name}" +
                (signal == "" ? "" : $"\n{signal}");
        if (signal != "") return signal + "\nClick to locate";
        return _sim.VisibilityAt(viewer, at) == Sight.Unexplored ? "Unexplored" :
            $"Click or drag to pan. Scroll to zoom.\nMap width  {_sim.Terrain.Half * 2 / Zoom:0} m" +
            (AllowCommands ? $"\nRight-click to order. {QueueHint}right-click queues a move." : "");
    }

    private void DrawFootprint()
    {
        var viewport = _camera.GetViewport().GetVisibleRect().Size;
        var level = Math.Max(0, _sim.Terrain.Height(_camera.FocusPoint));
        Vector2 Project(Vector2 screen)
        {
            Vector3 origin = _camera.ProjectRayOrigin(screen), ray = _camera.ProjectRayNormal(screen);
            var point = origin + ray * ((level - origin.Y) / ray.Y);
            return Pixel(new Point(point.X, point.Z));
        }
        Vector2[] footprint = [Project(Vector2.Zero), Project(new(viewport.X, 0)), Project(viewport), Project(new(0, viewport.Y))];
        Vector2[] bounds = [Vector2.Zero, new(Size.X, 0), Size, new(0, Size.Y)];
        foreach (var area in Geometry2D.IntersectPolygons(footprint, bounds))
        {
            if (area.Length < 3) continue;
            DrawColoredPolygon(area, new Color(1, .95f, .74f, .085f));
            Vector2[] outline = [..area, area[0]];
            DrawPolyline(outline, new Color("#0c1c29da"), 3.4f, true);
            DrawPolyline(outline, Paper, 1.55f, true);
        }
    }

    private void DrawScale()
    {
        float metres = _sim.Terrain.Half * 2 / Zoom;
        int distance = metres switch { >= 950 => 200, >= 440 => 100, >= 210 => 50, >= 100 => 20, _ => 10 };
        float length = distance * Size.X / metres;
        var baseLine = new Vector2(9, Size.Y - 8);
        DrawRect(new Rect2(4, Size.Y - 30, Math.Max(48, length + 10), 26), new Color("#0c1c29d8"));
        DrawString(ThemeDB.FallbackFont, baseLine + new Vector2(0,-5), $"{distance} m", HorizontalAlignment.Left, -1, 11, Paper);
        DrawPolyline([baseLine + Vector2.Up * 3, baseLine, baseLine + Vector2.Right * length,
            baseLine + new Vector2(length, -3)], Paper, 1.5f);
        var north = new Vector2(Size.X - 14, 14);
        DrawCircle(north, 10, new Color("#0c1c29db"));
        DrawString(ThemeDB.FallbackFont, north + new Vector2(-4,4), "N", HorizontalAlignment.Left, -1, 11, Paper);
    }

    // The two opaque discs have the same centre. Visit their union once,
    // retaining the original half-pixel test and contact drawing order.
    private void Dot(byte[] pixels, Vector2 relative, float outer, float inner, uint outline, uint fill)
    {
        if (relative.X < -.03f || relative.Y < -.03f || relative.X > 1.03f || relative.Y > 1.03f) return;
        float x = relative.X * _dotSize.X, y = relative.Y * _dotSize.Y;
        float r = outer * 2, core = inner * 2;
        int left = Math.Max(0, (int)(x - r)), right = Math.Min(_dotSize.X - 1, (int)(x + r));
        int bottom = Math.Min(_dotSize.Y - 1, (int)(y + r));
        var data = System.Runtime.InteropServices.MemoryMarshal.Cast<byte, uint>(pixels);
        for (int j = Math.Max(0, (int)(y - r)); j <= bottom; j++)
        {
            float dy = j + .5f - y;
            int row = j * _dotSize.X;
            for (int i = left; i <= right; i++)
            {
                float dx = i + .5f - x, d2 = dx * dx + dy * dy;
                if (d2 <= r * r) data[row + i] = d2 <= core * core ? fill : outline;
            }
        }
    }

    public override void _GuiInput(InputEvent input)
    {
        if (input is InputEventMouseButton click)
        {
            if (click.ButtonIndex == MouseButton.Left)
            {
                _dragging = click.Pressed;
                if (_dragging) Pan?.Invoke(SignalAt(click.Position)?.Position ?? PointAt(click.Position));
            }
            else if (click.ButtonIndex == MouseButton.Right)
            {
                if (click.Pressed && AllowCommands) OrderRequested?.Invoke(PointAt(click.Position), click);
            }
            else if (click.Pressed && click.ButtonIndex == MouseButton.WheelUp) SetZoom(Math.Min(4, Zoom * 2));
            else if (click.Pressed && click.ButtonIndex == MouseButton.WheelDown) SetZoom(Math.Max(1, Zoom / 2));
            else return;
            AcceptEvent();
        }
        else if (_dragging && input is InputEventMouseMotion motion && motion.ButtonMask.HasFlag(MouseButtonMask.Left))
        {
            Pan?.Invoke(PointAt(motion.Position));
            AcceptEvent();
        }
    }

    internal Point PointAt(Vector2 position) => World(_origin + (position / Size).Clamp(Vector2.Zero, Vector2.One) / Zoom);
    private Point World(Vector2 unit) => new((unit.X * 2 - 1) * _sim.Terrain.Half, (unit.Y * 2 - 1) * _sim.Terrain.Half);
    private Vector2 Unit(Point p) => new(p.X / _sim.Terrain.Half * .5f + .5f, p.Y / _sim.Terrain.Half * .5f + .5f);
    internal Vector2 Pixel(Point p) => (Unit(p) - _origin) * Size * Zoom;
}
