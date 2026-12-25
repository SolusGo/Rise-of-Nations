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
    private readonly List<(Point Position, float Radius, Color Tint, bool Site)> _markers = [];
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
        bool viewpointChanged = _lastObserver != _sim.ObservationNation || _sight != _sim.SightRevision;
        if ((Political || _sim.HasReconnaissance) && (viewpointChanged || _revision != _sim.Borders.Revision ||
            _sight != _sim.SightRevision || _coloured != Political))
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
        DrawTextureRect(Political || _sim.HasReconnaissance ? _map : _groundTexture(), new Rect2(Vector2.Zero, Size), false);
        if (viewpointChanged || _markerTick != _sim.Tick || _buildingCount != _sim.State.Buildings.Count)
        {
            _lastObserver = _sim.ObservationNation;
            _sight = _sim.SightRevision;
            _markerTick = _sim.Tick;
            _buildingCount = _sim.State.Buildings.Count;
            _markers.Clear();
            foreach (var building in _sim.State.Buildings.Values)
                if (building.Kind != BuildingKind.Road && _sim.CanSeeBuilding(_lastObserver, building))
                    _markers.Add((building.Position, building.Kind == BuildingKind.TownHall ? 3 : 1.25f, _nations.Color(building.Nation), true));
            foreach (var c in _sim.State.Citizens.Values)
                if (c.Unit is not null && _sim.CanSeeCitizen(_lastObserver, c))
                    _markers.Add((c.Position, 1.75f, _nations.Color(c.Nation).Lightened(.27f), false));
        }
        foreach (var mark in _markers)
        {
            var location = Pixel(mark.Position);
            if (mark.Site) DrawCircle(location, mark.Radius + .6f, new Color("#1b2320"));
            DrawCircle(location, mark.Radius, mark.Tint);
        }
        var viewport = _camera.GetViewport().GetVisibleRect().Size;
        Vector2[]? footprint = new[] { Vector2.Zero, new Vector2(viewport.X, 0), viewport, new Vector2(0, viewport.Y) }
            .Select(_camera.PickGround).Where(p => p.HasValue).Select(p => Pixel(p!.Value)).ToArray();
        if (footprint.Length == 4)
            for (int i = 0; i < 4; i++)
                DrawLine(footprint[i], footprint[(i + 1) % 4], new Color("#f8ecc4"), 1, true);
        else
            DrawArc(Pixel(_camera.FocusPoint), 4, 0, Mathf.Tau, 14, Ui.Paper, 1, true);
        DrawRect(new Rect2(Vector2.Zero, Size), new Color("#93815b"), false, 1);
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
