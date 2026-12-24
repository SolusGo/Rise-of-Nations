using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal sealed class SettlementOverlays
{
    private readonly Simulation _sim;
    private readonly Landscape _land;
    private readonly MeshInstance3D _zone = new() { MaterialOverride = Art.VertexPaint(true, true),
        CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
    private readonly MeshInstance3D _walls = new() { MaterialOverride = Art.VertexPaint() };
    private readonly Label3D _label = new() { Text = "HOUSING AREA", FontSize = 28, PixelSize = 0.03f,
        Modulate = new Color("#ccefc9"), Billboard = BaseMaterial3D.BillboardModeEnum.Enabled };
    private HousingZone? _shown;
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

    public void Housing(HousingZone? zone)
    {
        if (zone == _shown) return;
        _shown = zone;
        _zone.Visible = _label.Visible = zone is not null;
        if (zone is not HousingZone active) return;
        var mesh = new SurfaceTool();
        mesh.Begin(Mesh.PrimitiveType.Triangles);
        var a = active.Min;
        var b = new Point(active.Max.X, active.Min.Y);
        var c = active.Max;
        var d = new Point(active.Min.X, active.Max.Y);
        Fill(mesh, active, new Color("#97d98532"));
        Outline(mesh, a, b); Outline(mesh, b, c); Outline(mesh, c, d); Outline(mesh, d, a);
        _zone.Mesh = mesh.Commit();
        _label.Position = _land.Ground(active.Center, 0.9f);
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
            WallFace(mesh, p, s, s + up, p + up, Art.Stone);
            WallFace(mesh, r, q, q + up, r + up, Art.Stone.Darkened(.1f));
            WallFace(mesh, p + up, q + up, r + up, s + up, Art.Stone.Lightened(.14f));
        }
        _walls.Mesh = mesh.Commit();
    }

    private static void WallFace(SurfaceTool mesh, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color color)
    {
        Art.Triangle(mesh, a, b, c, color);
        Art.Triangle(mesh, a, c, d, color);
    }
}
