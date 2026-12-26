using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal sealed class SettlementOverlays
{
    private readonly Simulation _sim;
    private readonly Landscape _land;
    private readonly HousingOverlay _housing;
    public string PreviewMessage => _housing.Message;
    internal HousingOverlay HousingMap => _housing;
    private readonly MeshInstance3D _walls = new() { MaterialOverride = Art.BuildingFinish };
    private DefenseLink[] _linked = [];

    public SettlementOverlays(Node3D parent, Landscape land, Simulation sim, StrategyCamera camera)
    {
        _land = land;
        _sim = sim;
        _housing = new HousingOverlay();
        _housing.Bind(camera, land, sim);
        parent.AddChild(_housing);
        parent.AddChild(_walls);
    }

    public void Housing(HousingZone? zone, bool showDistricts, int selectedDistrict, bool blocked)
        => _housing.UpdateBounds(zone, showDistricts, selectedDistrict, blocked);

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
