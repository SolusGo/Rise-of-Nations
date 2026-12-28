using Godot;
using Sovereign.Core;
using F = Sovereign.Core.FoodFacility;
namespace Sovereign.View;

internal sealed partial class WorldView
{
    private sealed record AnnexView(Node3D Root, int Count, Node3D? Wheel, Node3D? Steam, Node3D? Light);
    private readonly Dictionary<int, AnnexView> _annexes = [];
    private long _annexTick = -1;
    private bool _annexWide;
    private float _annexPhase;

    private void RenderIndustry(float dt, int speed)
    {
        if (_annexTick != _sim.Tick || _annexWide != _wide)
        {
            _annexTick = _sim.Tick;
            _annexWide = _wide;
            foreach (var (key, old) in _annexes)
                if (!GodotObject.IsInstanceValid(old.Root) || !_sim.Food.Workshops.ContainsKey(key) ||
                    !_sites.TryGetValue(key, out var site) || old.Root.GetParent() != site.Root ||
                    old.Count != _sim.Food.Workshops[key].Installed.Count)
                {
                    if (GodotObject.IsInstanceValid(old.Root)) old.Root.QueueFree();
                    _annexes.Remove(key);
                }
            foreach (var (id, w) in _sim.Food.Workshops)
            {
                if (!_sites.TryGetValue(id, out var view) || !view.Root.Visible ||
                    !_sim.State.Buildings.TryGetValue(id, out var building)) continue;
                if (!_annexes.TryGetValue(id, out var annex))
                {
                    if (_wide || w.Installed.Count == 0) continue;
                    annex = _annexes[id] = BuildAnnex(view.Root, building, w);
                }
                annex.Root.Visible = !_wide;
                if (annex.Light != null) annex.Light.Visible = _sim.FoodPowered(building, w);
                if (annex.Steam != null) annex.Steam.Visible = w.Reason == "" && w.Active != "";
            }
        }
        if (_wide || speed <= 0) return;
        _annexPhase = (_annexPhase + dt * speed) % 100;
        foreach (var (id, annex) in _annexes)
        {
            if (!annex.Root.IsVisibleInTree()) continue;
            if (annex.Wheel != null && _sim.Food.Workshops[id].Active == "watermill")
                annex.Wheel.RotateZ(-dt * speed * 1.4f);
            if (annex.Steam is { Visible:true } steam)
                for (int i = 0; i < 3; i++)
                {
                    float t = (_annexPhase * .55f + i / 3f) % 1;
                    var puff = steam.GetChild<Node3D>(i);
                    puff.Position = new(t * .4f, .6f + t * 1.1f, MathF.Sin(t * 3) * .13f);
                    puff.Scale = Vector3.One * (.12f + .13f * MathF.Sin(t * Mathf.Pi));
                }
        }
    }

    private AnnexView BuildAnnex(Node3D parent, Building site, FoodWorkshop w)
    {
        var rule = _sim.Rules.Buildings[site.Kind];
        var root = new Node3D { Position = new(-rule.FootprintWidth * .46f, .09f, rule.FootprintDepth * .5f + .2f) };
        parent.AddChild(root);
        bool Has(F f) => w.Installed.Contains(f);
        Node3D? wheel = null, steam = null, light = null;
        var pine = new Color("#976439");
        Art.Box(root, new(1.4f,.12f,.96f), new(0,.06f,0), Art.Stone);
        if (Has(F.DryingRack) || Has(F.Tannery))
        {
            for (int sign = -1; sign <= 1; sign += 2)
                Art.Box(root, new(.07f,1.21f,.07f), new(.58f * sign,.68f,.39f), Art.Wood);
            Art.Box(root, new(1.4f,.07f,.07f), new(0,1.23f,.39f), pine);
            for (int i = -2; i <= 2; i++)
                Art.Cone(root,.07f,.10f,.42f,new(i*.21f,.99f,.39f),i%2 == 0 ? new Color("#ab5d47") : Art.Linen);
        }
        if (w.Installed.Any(f => FoodWorks.Facilities[f].Power))
        {
            bool glass = Has(F.Greenhouse) || Has(F.VerticalFarm) || Has(F.ClosedFarm);
            Color shade = new(glass ? "#448e80" : "#81acbd");
            Art.Box(root,new(1.3f,1.12f,.72f),new(0,.70f,-.08f),shade);
            for (int i = -1; i <= 1; i++)
                Art.Box(root,new(.06f,1.14f,.76f),new(i*.61f,.70f,-.08f),Art.Linen);
            for (int i = 0; i < 4; i++)
                Art.Box(root,new(1.26f,.044f,.79f),new(0,.28f+i*.26f,-.08f),Art.Dark);
            Art.Box(root,new(1.4f,.11f,.84f),new(0,1.3f,-.08f),Art.Stone);
            light = new Node3D();
            root.AddChild(light);
            Art.Box(light,new(1.12f,.12f,.81f),new(0,1.12f,-.08f),new Color(glass ? "#c7fc83" : "#a7f9fa"));
        }
        else if (Has(F.Smokehouse) || Has(F.Bakery) || Has(F.Cannery) || Has(F.Kitchen))
        {
            Art.Box(root,new(1.11f,1.42f,.79f),new(0,.84f,-.11f),new Color("#9a5844"));
            Art.Box(root,new(.56f,.67f,.06f),new(0,.49f,.30f),Art.Dark);
            Art.Roof(root,1.35f,.98f,.49f,new(0,1.55f,-.11f),Art.Wood);
            Art.Box(root,new(.32f,1.15f,.32f),new(.37f,1.97f,-.13f),Art.Stone);
            steam = new Node3D {Position = new(.37f,2.02f,-.13f)};
            root.AddChild(steam);
            for (int i = 0; i < 3; i++) Art.Cone(steam,.65f,.52f,1,Vector3.Zero,new Color("#b3b0a7"));
        }
        else
        {
            for (int i = -1; i <= 1; i++)
            {
                float x = i * .42f;
                Art.Cone(root,.2f,.17f,.56f,new(x,.41f,-.08f),i == 0 ? pine : Art.Linen);
                Art.Cone(root,.18f,.10f,.15f,new(x,.77f,-.08f),Art.Linen);
                Art.Cone(root,.19f,.19f,.06f,new(x,.57f,-.08f),Art.Wood);
            }
        }
        if (Has(F.Watermill))
        {
            wheel = new Node3D { Position = new(-.77f,.67f,.44f) };
            root.AddChild(wheel);
            for (int i = 0; i < 8; i++)
            {
                var spoke = new Node3D { Rotation = new(0,0,i*Mathf.Tau/8) };
                wheel.AddChild(spoke);
                Art.Box(spoke,new(.066f,.56f,.055f),new(0,.28f,0),Art.Wood);
                Art.Box(spoke,new(.35f,.08f,.27f),new(0,.54f,0),pine);
            }
        }
        return new(root, w.Installed.Count, wheel, steam, light);
    }
}
