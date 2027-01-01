using Godot;

namespace Sovereign.View;

internal static partial class UnitModels
{
    // Fitted boot around the ankle origin. The longer toe extends along +Z.
    public static Mesh Footwear(bool close = false) => Mesh(mesh =>
    {
        (float Y, float X, float Z, float Offset)[] bands =
        [
            (-.105f,.098f,.172f,.056f), (-.071f,.104f,.178f,.057f),
            (-.012f,.096f,.161f,.049f), (.045f,.090f,.1f,-.002f),
            (.094f,.092f,.092f,-.005f)
        ];
        int facets = close ? 18 : 10;
        Vector3 At(int layer, int i)
        {
            float a = (i+.5f)*Mathf.Tau/facets;
            var band = bands[layer];
            return new(MathF.Sin(a)*band.X, band.Y, band.Offset + MathF.Cos(a)*band.Z);
        }
        for (int i = 0; i < facets; i++)
        {
            for (int k = 1; k < bands.Length; k++)
            {
                var tone = k == 1 ? new Color("#372820") : k == 3 ? Leather : Leather.Darkened(.19f);
                Art.Triangle(mesh, At(k-1,i), At(k,i+1), At(k-1,i+1), tone);
                Art.Triangle(mesh, At(k-1,i), At(k,i), At(k,i+1), tone);
            }
            Art.Triangle(mesh, new(0,-.105f,0), At(0,i), At(0,i+1), Leather.Darkened(.44f));
            Art.Triangle(mesh, new(0,.094f,0), At(4,i+1), At(4,i), Leather);
        }
        Box(mesh, new(.157f,.025f,.05f), new(0,.029f,.094f), Leather.Darkened(.42f), new Basis(Vector3.Right,.42f));
    });

    // All the other limb meshes span [-.5,.5] with the upper joint at +Y.
    public static Mesh Gaiter(bool close = false) => Mesh(mesh =>
    {
        Loft(mesh, [(-.52f,.078f,.077f),(-.20f,.084f,.081f),(.24f,.112f,.112f),(.49f,.096f,.097f)], Leather.Darkened(.25f), false, close ? 16 : 8);
        Loft(mesh, [(.19f,.116f,.117f),(.29f,.125f,.126f),(.39f,.12f,.12f)], Leather, false, 8);
        Loft(mesh, [(-.23f,.091f,.091f),(-.16f,.091f,.091f)], Leather, false, 8);
    });

    public static Mesh Sleeve(bool close = false) => Mesh(mesh =>
    {
        Loft(mesh, [(-.53f,.082f,.084f),(-.25f,.089f,.09f),(.15f,.12f,.116f),(.46f,.106f,.11f),(.63f,.073f,.075f)], Colors.White, false, close ? 16 : 8);
        Loft(mesh, [(-.47f,.091f,.094f),(-.32f,.098f,.101f)], new Color("#c4a77e"), false, 8);
    });

    public static Mesh Bracer() => Mesh(mesh =>
    {
        Loft(mesh, [(-.38f,.07f,.07f),(.17f,.087f,.086f),(.33f,.087f,.084f)], Leather.Darkened(.17f), false, 8);
        Loft(mesh, [(-.37f,.077f,.077f),(-.29f,.078f,.078f)], Brass, false, 8);
        Loft(mesh, [(.20f,.092f,.092f),(.28f,.092f,.092f)], Brass, false, 8);
    });

    public static Mesh Pauldron() => Mesh(mesh =>
    {
        Loft(mesh, [(-.03f,.144f,.153f),(.19f,.152f,.157f),(.54f,.132f,.149f),(.72f,.10f,.107f),(.82f,.055f,.067f)], Steel);
        Loft(mesh, [(.1f,.159f,.161f),(.18f,.161f,.164f)], Iron);
        Loft(mesh, [(-.07f,.149f,.153f),(.01f,.15f,.155f)], Brass);
    });

    public static Mesh SunHat(bool close = false) => Mesh(mesh =>
    {
        var straw = new Color("#e8bb72");
        Loft(mesh, [(-.071f,.326f,.315f),(-.047f,.335f,.314f),(.002f,.21f,.191f),
            (.096f,.18f,.171f),(.121f,.138f,.131f)], straw, false, close ? 28 : 14);
        Loft(mesh, [(-.014f,.226f,.204f),(.03f,.208f,.186f)], Leather, false, close ? 28 : 14);
        Loft(mesh, [(-.073f,.333f,.316f),(-.06f,.34f,.321f)], new Color("#a87544"), false, close ? 28 : 14);
    });

    public static Mesh Mantle() => Mesh(mesh =>
    {
        const int n = 12;
        float[] levels = [0,.21f,.43f,.65f,.86f,.93f,.958f,1];
        Vector3 Fold(float t, int i)
        {
            float u = i/(float)n * 2 - 1;
            float y = .315f - t * (.99f - .11f * u*u + .018f * MathF.Cos(7*u));
            float z = -.245f + .122f * u*u - .174f*t - .048f*MathF.Sin(t*2.2f)
                + .038f * MathF.Cos(i*2.05f + t*1.24f);
            return new(u * (.25f + .16f*t), y, z);
        }
        for (int i = 0; i < n; i++)
        for (int k = 1; k < levels.Length; k++)
        {
            var a = Fold(levels[k-1],i); var b = Fold(levels[k-1],i+1);
            var c = Fold(levels[k],i); var d = Fold(levels[k],i+1);
            Color color = k == 6 ? new("#f8cc7c") : i%3 == 0 ? new("#c9ced3") : Colors.White;
            Art.Triangle(mesh, a,c,b,color);
            Art.Triangle(mesh, b,c,d,color);
        }
    });

    public static ShaderMaterial MovingCloth() => new() { Shader = new Shader { Code = """
        shader_type spatial;
        render_mode cull_disabled;
        uniform float seconds;
        void vertex() {
            float free_edge = smoothstep(.0, .98, .31 - VERTEX.y);
            float wave = seconds * 5.2 + MODEL_MATRIX[3].x * .74 + MODEL_MATRIX[3].z * .52;
            float ripple = sin(wave + VERTEX.y * 6. + VERTEX.x * 5.);
            VERTEX.z += free_edge * (.059 * ripple - .031);
            VERTEX.x += free_edge * .065 * sin(wave * .67 + VERTEX.y * 3.);
            VERTEX.y += free_edge * .036 * ripple;
        }
        void fragment() {
            ALBEDO = COLOR.rgb;
            ROUGHNESS = .96;
        }
        """ } };

    public static ShaderMaterial ContactShadow() => new() { Shader = new Shader { Code = """
        shader_type spatial;
        render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled;
        void fragment() {
            vec2 d = UV * 2. - 1.;
            float stamp = max(0., 1.-dot(d,d));
            ALBEDO = vec3(.022,.017,.013);
            ALPHA = .54 * stamp * stamp;
        }
        """ } };

    public static ShaderMaterial Dust() => new() { Shader = new Shader { Code = """
        shader_type spatial;
        render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled;
        uniform sampler2D grain : repeat_enable, filter_linear_mipmap;
        void vertex() {
            vec3 size = vec3(length(MODEL_MATRIX[0].xyz),length(MODEL_MATRIX[1].xyz),1.);
            MODELVIEW_MATRIX = VIEW_MATRIX * mat4(INV_VIEW_MATRIX[0],INV_VIEW_MATRIX[1],INV_VIEW_MATRIX[2],MODEL_MATRIX[3]);
            VERTEX *= size;
        }
        void fragment() {
            vec2 d = UV * 2. - 1.;
            float stamp = max(0., 1.-dot(d,d));
            float noise = texture(grain, UV*.188).r;
            ALBEDO = COLOR.rgb;
            ALPHA = COLOR.a * stamp * smoothstep(.08,.8,noise);
        }
        """ } };
}
