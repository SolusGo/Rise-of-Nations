using Godot;

namespace Sovereign.View;

internal static partial class Art
{
    internal static ShaderMaterial Lanterns() => new() { Shader = new Shader { Code = """
        shader_type spatial;
        render_mode unshaded, blend_add, cull_disabled, depth_draw_never, shadows_disabled;
        uniform float season_time;
        varying float flame;
        void vertex() {
            flame = 1.;
            if (UV2.x >= 3.) {
                // The ironwork stays solid. Only the soft glow faces the camera.
                vec3 centre = VERTEX - vec3(UV * UV2.y, 0.);
                VERTEX = centre + mat3(INV_VIEW_MATRIX) * vec3(UV * UV2.y, .29);
                float t = season_time * 5.7 + dot(centre.xz, vec2(2.3, 1.7));
                flame = .98 + .055 * sin(t) + .032 * sin(2.19*t);
            }
        }
        void fragment() {
            float d = length(UV);
            float r = max(0., 1.-d);
            float frame = step(.082,abs(UV.x)) * step(.075,abs(UV.y-.22));
            float lamp = UV2.x < .5 ? frame : r*r*(UV2.x < 1.5 ? .69 : .48);
            vec3 colour = mix(vec3(1.,.57,.15), vec3(1.,.35,.083),step(.5,UV2.x));
            if (UV2.x >= 3.) {
                float core = 1. - smoothstep(.05, .135 * flame, d);
                colour = mix(vec3(1.,.42,.09),vec3(1.,.85,.49),core);
                lamp = (core * .93 + r*r*r*.63) * flame;
            }
            ALBEDO = colour;
            ALPHA = lamp;
        }
        """ } };

    private static ShaderMaterial? _masonry, _harvest;
    public static ShaderMaterial BuildingFinish => _masonry ??= Surface(GD.Load<Shader>("res://View/Shaders/Building.gdshader"));

    public static ShaderMaterial Harvest => _harvest ??= Surface("""
        shader_type spatial;
        render_mode cull_disabled;
        uniform sampler2D strokes : repeat_enable, filter_linear_mipmap;
        uniform float season_time;
        varying float height;
        void vertex(){
            vec3 field = (MODEL_MATRIX * vec4(VERTEX,1.)).xyz;
            height = VERTEX.y;
            float pulse = .088 * sin(field.z*2.1 + field.x - season_time * 2.3)
                + .06 * sin(field.z*3.7 - season_time*3.7);
            VERTEX.xz += vec2(pulse,pulse*.34) * height * height;
            NORMAL = normalize(vec3(NORMAL.x*.34,1.,NORMAL.z*.34));
        }
        void fragment() {
            ALBEDO = COLOR.rgb * (.44 + .55*height);
            NORMAL=normalize(mat3(VIEW_MATRIX)*vec3(0.,1.,0.)+.29*NORMAL);
            BACKLIGHT = COLOR.rgb*.18;
            ROUGHNESS = .93;
            SPECULAR = .12;
        }
        """);

    public static void WindInFields(float seconds) => _harvest?.SetShaderParameter("season_time", seconds);

    private static ShaderMaterial Surface(string code) => Surface(new Shader { Code = code });

    private static ShaderMaterial Surface(Shader source)
    {
        var shader = new ShaderMaterial { Shader = source };
        shader.SetShaderParameter("strokes", SurfaceDetail.Tile);
        return shader;
    }

    // Each stalk has a tapered green leaf and a thicker golden ear. The
    // parent scales with the real crop stock and stays a single draw call.
    public static ArrayMesh Wheat(bool close = false)
    {
        using var s = new SurfaceTool();
        s.Begin(Mesh.PrimitiveType.Triangles);
        if (close)
        {
            WheatRows(s);
            s.Index();
            return s.Commit();
        }
        var rng = new Random(616);
        for (int i = -3; i <= 3; i++)
        for (int j = 0; j < 26; j++)
        for (int k = -1; k <= 1; k++)
        {
            float h = .58f + rng.NextSingle() * .34f;
            float a = rng.NextSingle() * Mathf.Tau;
            var foot = new Vector3(i * .83f + k * .184f + rng.NextSingle() * .09f, -.04f, j * .164f - 2.09f + rng.NextSingle() * .105f);
            var right = new Vector3(MathF.Sin(a), 0, MathF.Cos(a));
            var tip = foot + (right * .11f + Vector3.Up) * h;
            var neck = tip - Vector3.Up * .225f;
            var stem = new Color("#958440").Lerp(new Color("#deb04b"), rng.NextSingle());
            var wheat = new Color("#e6ab39").Lerp(new Color("#ffe797"),rng.NextSingle());
            Triangle(s, foot - right * .081f, foot + right * .081f, tip, stem);
            Triangle(s, foot - right * .14f + Vector3.Up * .44f, foot, neck, stem);
            Triangle(s, tip, neck + right * .092f, neck - right * .065f, wheat);
            Vector3 other = right.Cross(Vector3.Up) * .088f;
            Triangle(s, tip, neck - other, neck + other, wheat.Darkened(.09f));
        }
        return s.Commit();
    }

    private static void WheatRows(SurfaceTool s)
    {
        // One shared field, even when each plot has a different harvest height.
        // Cross the ears so the grain keeps its silhouette as the camera turns.
        var rng = new Random(616);
        Color straw = new("#cca249"), leaf = new("#928444"), light = new("#ffebaa");
        for (int i = -3; i <= 3; i++)
        for (int j = 0; j < 32; j++)
        for (int k = 0; k < 4; k++)
        {
            var foot = new Vector3(i*.83f + (k-1.5f)*.13f + (rng.NextSingle()-.5f)*.104f,
                -.04f, (j-15.5f)*.135f + (rng.NextSingle()-.5f)*.125f);
            float a = rng.NextSingle()*Mathf.Tau;
            var across = new Vector3(MathF.Cos(a),0,MathF.Sin(a));
            var bend = across.Cross(Vector3.Up);
            var growth = Vector3.Up*(.65f + .27f*rng.NextSingle()) + bend*(.045f + .125f*rng.NextSingle());
            var neck = foot + growth*.76f;
            var tip = foot + growth + bend*.044f;
            var stem = leaf.Lerp(straw,rng.NextSingle());
            var grain = straw.Lerp(light,.18f + rng.NextSingle()*.77f);
            var edge = across*.019f;
            Triangle(s,foot-edge,foot+edge,neck+edge*.55f,stem);
            Triangle(s,foot-edge,neck+edge*.55f,neck-edge*.55f,stem);
            for (int d = -1; d <= 1; d += 2)
            {
                var baseLeaf = foot + growth*(.37f + d*.123f);
                var shoulder = baseLeaf + bend*(.103f*d) + Vector3.Up*.162f;
                var point = shoulder + bend*(.141f*d) + Vector3.Up*(rng.NextSingle()*.132f-.065f);
                Triangle(s,baseLeaf,shoulder-edge*2,shoulder+edge*2,stem.Darkened(.1f));
                Triangle(s,point,shoulder+edge*2,shoulder-edge*2,stem.Lightened(.12f));

                var width = (d<0 ? across : bend)*.052f;
                var centre = neck.Lerp(tip,.44f);
                var tint = d<0 ? grain : grain.Darkened(.08f);
                Triangle(s,neck,centre-width,centre+width,tint);
                Triangle(s,tip,centre+width,centre-width,tint.Lightened(.12f));
            }
        }
    }
}
