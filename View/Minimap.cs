using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal sealed partial class Minimap : Control
{
    private const int Pixels = 136;
    private Simulation _sim = null!;
    private StrategyCamera _camera = null!;
    private Image _ground = null!;
    private ImageTexture _map = null!;
    private int _revision = -1;
    private int _sight = -1;
    private bool _coloured;
    private int _lastObserver = int.MinValue;
    private long _markerTick = -1;
    private int _buildingCount;
    private ImageTexture? _markers;
    private byte[] _dots = [];
    private byte[] _buildingDots = [];
    private readonly record struct SiteDot(Point Position, Color Tint, bool Capital);
    private readonly List<SiteDot> _sites = [];
    private static readonly Color DotOutline = new("#1b2320");
    private Vector2I _dotSize;
    internal Action<double>? MeasureDraw { get; set; }
    private NationVisuals _nations = null!;
    public bool Political { get; set; }
    public event Action<Point>? Pan;

    public void Bind(Simulation sim, StrategyCamera camera, Landscape land, NationVisuals nations)
    {
        _sim = sim;
        _camera = camera;
        _nations = nations;
        _ground = Image.CreateEmpty(Pixels, Pixels, false, Image.Format.Rgba8);
        CustomMinimumSize = new Vector2(184, 184);
        MouseFilter = MouseFilterEnum.Stop;
        for (int y = 0; y < Pixels; y++)
        for (int x = 0; x < Pixels; x++)
        {
            Point p = World(new Vector2(x, y) / (Pixels - 1));
            float height = sim.Terrain.Height(p);
            Color color = height < 0 ? new Color("#244951") : land.LandColor(p, height, 1 - sim.Terrain.Slope(p) * 0.5f);
            _ground.SetPixel(x, y, color.Darkened(0.10f));
        }
        _map = ImageTexture.CreateFromImage(_ground);
    }

    public override void _Draw()
    {
        if (_map is null)
            return;
        long start = MeasureDraw is null ? 0 : System.Diagnostics.Stopwatch.GetTimestamp();
        bool masked = _sim.HasReconnaissance && _sim.ObservationNation >= 0;
        bool viewpointChanged = _lastObserver != _sim.ObservationNation || masked && _sight != _sim.SightRevision;
        if (!Political && !masked) _coloured = false;
        if ((Political || masked) && (viewpointChanged || Political && _revision != _sim.Borders.Revision ||
            _coloured != Political))
        {
            _revision = _sim.Borders.Revision;
            _sight = _sim.SightRevision;
            _coloured = Political;
            using var atlas = (Image)_ground.Duplicate();
            for (int y = 0; y < Pixels; y++)
            for (int x = 0; x < Pixels; x++)
            {
                Point p = World(new Vector2(x, y) / (Pixels - 1));
                var sight = _sim.VisibilityAt(_sim.ObservationNation, p);
                if (sight == Sight.Unexplored) atlas.SetPixel(x, y, new Color("#1a2736"));
                else if (sight == Sight.Remembered) atlas.SetPixel(x, y, atlas.GetPixel(x, y).Darkened(.47f));
                else if (Political && _sim.Borders.OwnerAt(p) is int who && who >= 0)
                    atlas.SetPixel(x, y, atlas.GetPixel(x, y).Lerp(_nations.Color(who), .51f));
            }
            _map.Update(atlas);
        }
        DrawTextureRect(Political || masked ? _map : _groundTexture(), new Rect2(Vector2.Zero, Size), false);
        // One transparent layer for all live contacts. Drawing every disc as a
        // canvas command each frame is expensive even when the camera is still.
        var extent = new Vector2I(Math.Clamp((int)(Size.X * 2), 1, 1024), Math.Clamp((int)(Size.Y * 2), 1, 1024));
        if (viewpointChanged || _markerTick != _sim.Tick || _buildingCount != _sim.State.Buildings.Count || extent != _dotSize)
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
            bool changed = resize;
            foreach (var building in _sim.State.Buildings.Values)
                if (building.Kind != BuildingKind.Road && _sim.CanSeeBuilding(_lastObserver, building))
                {
                    var marker = new SiteDot(building.Position, _nations.Color(building.Nation), building.Kind == BuildingKind.TownHall);
                    if (count == _sites.Count) { _sites.Add(marker); changed = true; }
                    else if (_sites[count] != marker) { _sites[count] = marker; changed = true; }
                    count++;
                }
            if (count < _sites.Count)
            {
                _sites.RemoveRange(count, _sites.Count - count);
                changed = true;
            }
            if (changed)
            {
                Array.Clear(_buildingDots);
                foreach (var marker in _sites)
                {
                    float radius = marker.Capital ? 3 : 1.25f;
                    Dot(_buildingDots, marker.Position, radius + .6f, DotOutline);
                    Dot(_buildingDots, marker.Position, radius, marker.Tint);
                }
            }
            _buildingDots.CopyTo(_dots, 0);
            foreach (var c in _sim.State.Citizens.Values)
                if (c.Unit is not null && _sim.CanSeeCitizen(_lastObserver, c))
                    Dot(_dots, c.Position, 1.75f, _nations.Color(c.Nation).Lightened(.27f));
            using var image = Image.CreateFromData(extent.X, extent.Y, false, Image.Format.Rgba8, _dots);
            if (resize || _markers is null) _markers = ImageTexture.CreateFromImage(image);
            else _markers.Update(image);
        }
        DrawTextureRect(_markers, new Rect2(Vector2.Zero, Size), false);
        var viewport = _camera.GetViewport().GetVisibleRect().Size;
        Vector2[]? footprint = new[] { Vector2.Zero, new Vector2(viewport.X, 0), viewport, new Vector2(0, viewport.Y) }
            .Select(_camera.PickGround).Where(p => p.HasValue).Select(p => Pixel(p!.Value)).ToArray();
        if (footprint.Length == 4)
            for (int i = 0; i < 4; i++)
                DrawLine(footprint[i], footprint[(i + 1) % 4], new Color("#f8ecc4"), 1, true);
        else
            DrawArc(Pixel(_camera.FocusPoint), 4, 0, Mathf.Tau, 14, Ui.Paper, 1, true);
        DrawRect(new Rect2(Vector2.Zero, Size), new Color("#93815b"), false, 1);
        MeasureDraw?.Invoke(System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds);
    }

    private void Dot(byte[] pixels, Point position, float radius, Color color)
    {
        float x = (.5f + .5f * position.X / _sim.Terrain.Half) * _dotSize.X;
        float y = (.5f + .5f * position.Y / _sim.Terrain.Half) * _dotSize.Y;
        float r = radius * 2;
        byte red = (byte)color.R8, green = (byte)color.G8, blue = (byte)color.B8;
        for (int j = Math.Max(0, (int)(y - r)); j <= Math.Min(_dotSize.Y - 1, (int)(y + r)); j++)
        for (int i = Math.Max(0, (int)(x - r)); i <= Math.Min(_dotSize.X - 1, (int)(x + r)); i++)
        {
            float dx = i + .5f - x, dy = j + .5f - y;
            if (dx * dx + dy * dy > r * r) continue;
            int offset = 4 * (j * _dotSize.X + i);
            pixels[offset] = red;
            pixels[offset + 1] = green;
            pixels[offset + 2] = blue;
            pixels[offset + 3] = 255;
        }
    }

    private ImageTexture? _natural;
    private ImageTexture _groundTexture() => _natural ??= ImageTexture.CreateFromImage(_ground);

    public override void _GuiInput(InputEvent input)
    {
        if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } click)
        {
            Pan?.Invoke(World(click.Position / Size));
            AcceptEvent();
        }
        else if (input is InputEventMouseMotion motion && motion.ButtonMask.HasFlag(MouseButtonMask.Left))
        {
            Pan?.Invoke(World((motion.Position / Size).Clamp(Vector2.Zero, Vector2.One)));
            AcceptEvent();
        }
    }

    private Point World(Vector2 unit) => new((unit.X * 2 - 1) * _sim.Terrain.Half, (unit.Y * 2 - 1) * _sim.Terrain.Half);
    private Vector2 Pixel(Point p) => new Vector2(p.X / _sim.Terrain.Half * 0.5f + 0.5f, p.Y / _sim.Terrain.Half * 0.5f + 0.5f) * Size;
}
