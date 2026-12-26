using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal sealed class SettlementOverlays
{
    private readonly Simulation _sim;
    private readonly Landscape _land;
    private readonly MeshInstance3D _zone = new() { MaterialOverride = Art.VertexPaint(true, true),
        CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
    private readonly MeshInstance3D _walls = new() { MaterialOverride = Art.BuildingFinish };
    private readonly Label3D _label = new() { Text = "HOUSING AREA", FontSize = 28, PixelSize = 0.03f,
        Modulate = new Color("#ccefc9"), Billboard = BaseMaterial3D.BillboardModeEnum.Enabled };
    private HousingZone? _shown;
    private (long Tick, int Buildings, int Roads, int Borders, int Observer) _previewRevision;
    public string PreviewMessage { get; private set; } = "";
    private readonly List<(HousingZone Bounds, bool Selected)> _districts = [];
    private DefenseLink[] _linked = [];

    public SettlementOverlays(Node3D parent, Landscape land, Simulation sim)
    {
        _land = land;
        _sim = sim;
        parent.AddChild(_zone);
        parent.AddChild(_walls);
        parent.AddChild(_label);
        _label.Hide();
    }

    public void Housing(HousingZone? zone, bool showDistricts, int selectedDistrict)
    {
        var districts = _sim.State.Nations[Math.Max(0, _sim.ObservationNation)].HousingDistricts;
        int count = showDistricts ? districts.Count : 0;
        var revision = (_sim.Tick, _sim.State.Buildings.Count, _sim.State.RoadRevision, _sim.Borders.Revision, _sim.ObservationNation);
        if (zone == _shown && (zone is null || revision == _previewRevision) && _districts.Count == count && (!showDistricts ||
            districts.Values.Select(district => (district.Bounds, district.Id == selectedDistrict)).SequenceEqual(_districts))) return;
        _shown = zone;
        _previewRevision = revision;
        _districts.Clear();
        if (showDistricts)
            foreach (var district in districts.Values) _districts.Add((district.Bounds, district.Id == selectedDistrict));
        _zone.Visible = zone is not null || count > 0;
        _label.Visible = zone is not null;
        if (!_zone.Visible) return;
        var mesh = new SurfaceTool();
        mesh.Begin(Mesh.PrimitiveType.Triangles);
        foreach (var (bounds, selected) in _districts)
            DrawZone(mesh, bounds, selected ? new Color("#97d98545") : new Color("#97d9851a"));
        if (zone is HousingZone active)
        {
            var preview = _sim.PreviewHousing(Math.Max(0, _sim.ObservationNation), active,
                districts.GetValueOrDefault(selectedDistrict)?.Compact == true);
            PreviewMessage = preview.Message;
            DrawZone(mesh, active, preview.Plots.Count == 0 ? new Color("#e16c5532") : new Color("#dfbd7c26"));
            float radius = _sim.Rules.Buildings[BuildingKind.House].Radius;
            var half = new Point(radius, radius);
            foreach (var center in preview.Plots)
                Fill(mesh, new HousingZone(center - half, center + half), new Color("#93ef8580"));
            _label.Position = _land.Ground(active.Center, .9f);
        }
        _zone.Mesh = mesh.Commit();
    }

    private void DrawZone(SurfaceTool mesh, HousingZone active, Color tint)
    {
        var a = active.Min;
        var b = new Point(active.Max.X, active.Min.Y);
        var c = active.Max;
        var d = new Point(active.Min.X, active.Max.Y);
        Fill(mesh, active, tint);
        Outline(mesh, a, b); Outline(mesh, b, c); Outline(mesh, c, d); Outline(mesh, d, a);
    }

    private void Fill(SurfaceTool mesh, HousingZone zone, Color tint)
    {
        int columns = Math.Clamp((int)(zone.Max.X - zone.Min.X) / 2, 1, 64);
        int rows = Math.Clamp((int)(zone.Max.Y - zone.Min.Y) / 2, 1, 64);
        float dx = (zone.Max.X - zone.Min.X) / columns, dz = (zone.Max.Y - zone.Min.Y) / rows;
        for (int z = 0; z < rows; z++)
        for (int x = 0; x < columns; x++)
        {
            var a = zone.Min + new Point(x * dx, z * dz);
            var b = a + new Point(dx, 0);
            var c = a + new Point(dx, dz);
            var d = a + new Point(0, dz);
            Art.Triangle(mesh, _land.Ground(a, .35f), _land.Ground(b, .35f), _land.Ground(c, .35f), tint);
            Art.Triangle(mesh, _land.Ground(a, .35f), _land.Ground(c, .35f), _land.Ground(d, .35f), tint);
        }
    }

    private void Outline(SurfaceTool mesh, Point from, Point to)
    {
        int pieces = Math.Max(1, (int)(from.DistanceTo(to) / 2));
        for (int i = 0; i < pieces; i++)
            _land.Ribbon(mesh, Point.Lerp(from, to, i / (float)pieces), Point.Lerp(from, to, (i + 1f) / pieces),
                .22f, .46f, new Color("#adce8c"));
    }

    public void Fortifications()
    {
        var active = _sim.DefenseLinks().Where(link => link.A.Complete && link.B.Complete &&
            _sim.CanSeeBuilding(_sim.ObservationNation, link.A) && _sim.CanSeeBuilding(_sim.ObservationNation, link.B)).ToArray();
        if (active.SequenceEqual(_linked)) return;
        _linked = active;
        var mesh = new SurfaceTool();
        mesh.Begin(Mesh.PrimitiveType.Triangles);
        foreach (var (a, b) in active)
        {
            Point delta = b.Position - a.Position;
            Point across = new Point(-delta.Y, delta.X) * (.45f / delta.Length);
            Point left = a.Position, right = b.Position;
            Point along = delta * (1 / delta.Length);
            if (a.Kind == BuildingKind.Gate) left += along * 1.08f;
            if (b.Kind == BuildingKind.Gate) right -= along * 1.08f;
            if ((right - left).X * along.X + (right - left).Y * along.Y <= 0.08f) continue;
            var p = _land.Ground(left + across);
            var q = _land.Ground(left - across);
            var r = _land.Ground(right - across);
            var s = _land.Ground(right + across);
            Vector3 up = Vector3.Up * 2.22f;
            mesh.SetUV(new(3, 0));
            WallFace(mesh, s, p, p + up, s + up, Art.Stone);
            WallFace(mesh, q, r, r + up, q + up, Art.Stone.Darkened(.1f));
            WallFace(mesh, p + up, q + up, r + up, s + up, Art.Stone.Lightened(.14f));
            mesh.SetUV(Vector2.Zero);
            int count = (int)(left.DistanceTo(right) / .56f);
            Vector3 rise = Vector3.Up * .46f;
            for (int i = 1; i < count - 1; i++)
            {
                var center = (p + q).Lerp(r + s, (i + .5f) / count) * .5f + up;
                var half = new Vector3(along.X,0,along.Y) * .153f;
                var side = new Vector3(across.X,0,across.Y) * .42f;
                var x = center - half + side; var y = center + half + side;
                var z = center + half - side; var w = center - half - side;
                var shade = Art.Stone.Darkened(.07f);
                WallFace(mesh,y,x,x+rise,y+rise,shade);
                WallFace(mesh,x,w,w+rise,x+rise,shade);
                WallFace(mesh,w,z,z+rise,w+rise,shade);
                WallFace(mesh,z,y,y+rise,z+rise,shade);
                WallFace(mesh,x+rise,w+rise,z+rise,y+rise,Art.Stone.Lightened(.12f));
            }
        }
        _walls.Mesh = mesh.Commit();
    }

    private static void WallFace(SurfaceTool mesh, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
    {
        Art.Triangle(mesh, a, b, c, color);
        Art.Triangle(mesh, a, c, d, color);
    }
}
