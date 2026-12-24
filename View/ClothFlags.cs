using Godot;

namespace Sovereign.View;

internal static class ClothFlags
{
    private static Mesh? _mesh;
    private static Shader? _shader;
    public static Mesh Mesh => _mesh ??= MakeMesh();

    public static ShaderMaterial Material(Texture2D texture)
    {
        _shader ??= new Shader
        {
            Code = """
                shader_type spatial;
                render_mode unshaded, cull_disabled, shadows_disabled;
                uniform sampler2D banner : source_color, filter_linear_mipmap;
                varying float flutter_light;
                void vertex() {
                    float free_edge = UV.x;
                    float phase = TIME * 3.1 + MODEL_MATRIX[3].x * .13 + MODEL_MATRIX[3].z * .075;
                    float crest = sin(phase - UV.x * 10.7 + UV.y * 2.7);
                    VERTEX.z += (crest * .15 + sin(phase * 1.65 - UV.x * 18.0) * .045) * free_edge;
                    VERTEX.y -= free_edge * free_edge * (.11 + .045 * sin(phase));
                    VERTEX.x -= free_edge * free_edge * .027 * (1.0 + crest);
                    flutter_light = .88 + crest * .12 * free_edge;
                }
                void fragment() {
                    vec4 cloth = texture(banner, UV);
                    if (cloth.a < .42) discard;
                    float weave = sin(UV.x * 410.0) * sin(UV.y * 267.0) * .021;
                    ALBEDO = cloth.rgb * (flutter_light + weave);
                }
                """
        };
        var material = new ShaderMaterial { Shader = _shader };
        material.SetShaderParameter("banner", texture);
        return material;
    }

    private static Mesh MakeMesh()
    {
        const int columns = 20, rows = 8;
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
        return mesh.Commit();
    }
}
