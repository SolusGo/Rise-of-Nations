using Godot;

namespace Sovereign.View;

internal static class ClothFlags
{
    private static readonly StringName WindClock = "sovereign_flag_time";
    private static float _seconds;
    private static Mesh? _mesh;
    private static Shader? _shader;
    private static readonly List<WeakReference<ShaderMaterial>> Active = [];
    internal static bool ReducedMotion { get; private set; }
    public static Mesh Mesh => _mesh ??= MakeMesh();

    public static void Advance(float dt)
    {
        if (_shader is null || ReducedMotion || dt <= 0) return;
        _seconds = (_seconds + dt) % (Mathf.Tau * 100);
        RenderingServer.GlobalShaderParameterSet(WindClock, _seconds);
    }

    public static ShaderMaterial Material(Texture2D texture)
    {
        if (_shader is null)
            RenderingServer.GlobalShaderParameterAdd(WindClock, RenderingServer.GlobalShaderParameterType.Float, 0f);
        _shader ??= new Shader
        {
            Code = """
                shader_type spatial;
                render_mode unshaded, cull_disabled, shadows_disabled;
                uniform sampler2D banner : source_color, filter_linear_mipmap;
                global uniform float sovereign_flag_time;
                uniform float motion_scale = 1.0;
                varying float flutter_light;
                void vertex() {
                    float free_edge = UV.x;
                    float position = MODEL_MATRIX[3].x * .13 + MODEL_MATRIX[3].z * .075;
                    float phase = sovereign_flag_time * 3.1 + position;
                    float gust = .5 + .5 * sin(sovereign_flag_time * 1.23 + position);
                    float billow = sin(phase*.69 - UV.x*4.7 + sin(position+UV.y));
                    float fold = phase - UV.x * 8.9 + UV.y * 2.4 + .68*billow;
                    float crest = sin(fold);
                    float ripple = sin(sovereign_flag_time * 6.37 - UV.x * 19. + UV.y * 1.8 + position);
                    float pull = free_edge * motion_scale;
                    VERTEX.z += (crest * (.11+.075*gust) + ripple * .038 + .064*billow) * pull;
                    VERTEX.y += .056*billow*pull*pull*(1.-UV.y);
                    VERTEX.y -= free_edge * (.09*free_edge + (.067 - gust*.09 + .032*ripple) * pull);
                    VERTEX.x -= free_edge * .026 * (1. + pull * (1. - gust + crest));
                    flutter_light = .94 + pull * (.19*cos(fold) - .035*ripple);
                }
                void fragment() {
                    vec4 cloth = texture(banner, UV);
                    if (cloth.a < .42) discard;
                    float weave = sin(UV.x * 410.0) * sin(UV.y * 267.0) * .021;
                    vec2 margin=min(UV,1.-UV);
                    float seam=min(margin.x*1.53,margin.y);
                    float pixel=max(fwidth(seam),.002);
                    float hem=1.-smoothstep(.0,.017+pixel,seam);
                    float thread=1.-smoothstep(.0,.004+pixel,abs(seam-.026));
                    float detail=1.-smoothstep(.007,.037,pixel);
                    ALBEDO = cloth.rgb * (flutter_light - hem*.19*detail + weave*detail)
                           + vec3(.16,.12,.06)*thread*detail;
                }
                """
        };
        var material = new ShaderMaterial { Shader = _shader };
        material.SetShaderParameter("banner", texture);
        material.SetShaderParameter("motion_scale", ReducedMotion ? 0f : 1f);
        if (Active.Count > 256) Active.RemoveAll(reference => !reference.TryGetTarget(out _));
        Active.Add(new WeakReference<ShaderMaterial>(material));
        return material;
    }

    internal static void SetReducedMotion(bool reduced)
    {
        ReducedMotion = reduced;
        for (int i = Active.Count - 1; i >= 0; i--)
        {
            if (!Active[i].TryGetTarget(out var material) || !GodotObject.IsInstanceValid(material))
                Active.RemoveAt(i);
            else
                material.SetShaderParameter("motion_scale", reduced ? 0f : 1f);
        }
    }

    private static Mesh MakeMesh()
    {
        const int columns = 26, rows = 10;
        var mesh = new SurfaceTool();
        mesh.Begin(Godot.Mesh.PrimitiveType.Triangles);
        void Vertex(int x, int y)
        {
            var uv = new Vector2(x / (float)columns, y / (float)rows);
            mesh.SetUV(uv);
            mesh.SetNormal(Vector3.Back);
            mesh.AddVertex(new Vector3(uv.X, 0.5f - uv.Y, 0));
        }
        for (int y = 0; y < rows; y++)
        for (int x = 0; x < columns; x++)
        {
            Vertex(x, y); Vertex(x + 1, y); Vertex(x + 1, y + 1);
            Vertex(x, y); Vertex(x + 1, y + 1); Vertex(x, y + 1);
        }
        mesh.Index();
        return mesh.Commit();
    }
}
