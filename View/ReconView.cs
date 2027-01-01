using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal sealed class ReconView
{
    private readonly Simulation _world;
    private readonly Landscape _land;
    private readonly NationVisuals _nations;
    private readonly MeshInstance3D? _screen;
    private readonly Node3D? _memory;
    private readonly ShaderMaterial? _material;
    private readonly Dictionary<int, (Node3D Model, KnownStructure Remembered)> _oldSites = [];
    private int _revision = -1;
    private ImageTexture? _mask;

    public ReconView(Node3D root, Simulation world, Landscape land, NationVisuals nations)
    {
        (_world, _land, _nations) = (world, land, nations);
        if (!world.HasReconnaissance) return;
        _memory = new Node3D();
        root.AddChild(_memory);
        _material = new ShaderMaterial
        {
            RenderPriority = 105,
            Shader = new Shader
            {
                Code = """
                    shader_type spatial;
                    render_mode unshaded, depth_test_disabled, depth_draw_never, cull_disabled, fog_disabled, shadows_disabled;
                    uniform sampler2D screen_image : hint_screen_texture, repeat_disable, filter_nearest;
                    uniform sampler2D screen_depth : hint_depth_texture, repeat_disable, filter_nearest;
                    uniform sampler2D knowledge : repeat_disable, filter_nearest;
                    uniform sampler2D softened : repeat_disable, filter_linear;
                    uniform float half_extent = 190.0;
                    void vertex() {
                        POSITION = vec4(VERTEX.xy, 1.0, 1.0);
                    }
                    void fragment() {
                        float depth = texture(screen_depth, SCREEN_UV).r;
                        vec3 ndc = vec3(SCREEN_UV * 2.0 - 1.0, depth);
                        if (CLIP_SPACE_FAR < 0.0) ndc.z = depth * 2.0 - 1.0;
                        vec4 world = INV_VIEW_MATRIX * INV_PROJECTION_MATRIX * vec4(ndc, 1.0);
                        vec2 map = world.xz / world.w / (2.0 * half_extent) + .5;
                        float sight = texture(knowledge, map).r;
                        float edge = texture(softened, map).r;
                        vec3 color = texture(screen_image, SCREEN_UV).rgb;
                        vec3 concealed = vec3(.026, .043, .062);
                        vec3 remembered = mix(vec3(dot(color, vec3(.30, .59, .11))), color, .38) * .45 + vec3(.024, .032, .041);
                        if (depth <= .0001 || map.x < 0.0 || map.y < 0.0 || map.x > 1.0 || map.y > 1.0) sight = 0.0;
                        // Leave visible pixels intact. The opaque colour copy
                        // predates the lighting pass and transparent markers.
                        if (sight > .78) {
                            ALBEDO = concealed;
                            ALPHA = 1. - smoothstep(.49,.86,edge);
                        } else {
                            ALBEDO = sight > .1 ? mix(concealed, remembered, smoothstep(.23,.46,edge)) : concealed;
                            ALPHA = 1.;
                        }
                    }
                    """
            }
        };
        _material.SetShaderParameter("half_extent", world.Terrain.Half);
        _screen = new MeshInstance3D
        {
            Mesh = new QuadMesh { Size = new Vector2(2, 2) }, MaterialOverride = _material,
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, ExtraCullMargin = 100000
        };
        root.AddChild(_screen);
    }

    public void Update()
    {
        if (_material is null || _screen is null || _memory is null || _revision == _world.SightRevision) return;
        _revision = _world.SightRevision;
        int observer = _world.ObservationNation;
        _screen.Visible = _memory.Visible = observer >= 0;
        if (observer < 0) return;
        int size = _world.SightResolution;
        using var image = Image.CreateFromData(size, size, false, Image.Format.L8, _world.SightPixels(observer));
        if (_mask is null)
        {
            _mask = ImageTexture.CreateFromImage(image);
            _material.SetShaderParameter("knowledge", _mask);
            _material.SetShaderParameter("softened", _mask);
        }
        else _mask.Update(image);

        var remembered = _world.State.Nations[observer].Intel.Structures.Values.Where(site =>
            _world.VisibilityAt(observer, site.Position) == Sight.Remembered && site.Kind != BuildingKind.Road).ToDictionary(site => site.Id);
        foreach (int id in _oldSites.Keys.ToArray())
        {
            if (remembered.TryGetValue(id, out var snapshot) && snapshot == _oldSites[id].Remembered) continue;
            _oldSites[id].Model.QueueFree();
            _oldSites.Remove(id);
        }
        foreach (var site in remembered.Values)
        {
            if (_oldSites.ContainsKey(site.Id)) continue;
            var model = Art.BuildingModel(site.Kind, new Color("#858d94"), _nations.Flag(site.Nation), site.Level, site.Architecture);
            model.Position = _land.Ground(site.Position, .03f);
            _memory.AddChild(model);
            model.AddChild(new Label3D
            {
                Text = $"?  Seen {new CampaignDate(site.SeenDay)}", Position = new Vector3(0, 7, 0),
                FontSize = 32, PixelSize = .022f, OutlineSize = 7, Modulate = new Color("#e1d2a3"),
                Billboard = BaseMaterial3D.BillboardModeEnum.Enabled
            });
            _oldSites.Add(site.Id, (model, site));
        }
    }
}
