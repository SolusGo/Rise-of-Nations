using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal static class ShipArt
{
    private static readonly Color Tar = new("#472a20"), Cedar = new("#9c6339"), Deck = new("#cd9c67");

    public static float Length(VesselKind kind) => kind switch
    {
        VesselKind.CoastalScout => 3.65f, VesselKind.Warship => 7.2f, _ => 5.8f
    };

    public static ArrayMesh Hull(VesselKind kind, Color nation)
    {
        using var s = new SurfaceTool();
        s.Begin(Mesh.PrimitiveType.Triangles);
        float length = Length(kind), width = length * .157f;
        float mast = .72f + length * .65f;
        Vector3 Rib(int station, int side, float y)
        {
            float t = station / 24f;
            float beam = MathF.Pow(MathF.Max(0,MathF.Sin(t * Mathf.Pi)),.61f);
            float flare = .28f + .72f * Mathf.SmoothStep(-.43f, .71f, y);
            return new Vector3(side * width * (.09f + .91f * beam) * flare,
                y + .24f * (1 - beam), (t - .5f) * length + .15f * y * (t - .5f));
        }
        void Plank(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color tint)
        {
            Art.Triangle(s, a, b, c, tint);
            Art.Triangle(s, c, d, a, tint);
        }
        void Spar(Vector3 a, Vector3 b, float radius, Color color)
        {
            var axis = (b - a).Normalized();
            var radial = axis.Cross(MathF.Abs(axis.Y) > .9f ? Vector3.Forward : Vector3.Up).Normalized() * radius;
            for (int i = 0; i < 9; i++)
            {
                var p = radial.Rotated(axis, i * Mathf.Tau / 9);
                var q = radial.Rotated(axis, (i + 1) * Mathf.Tau / 9);
                Plank(a + p, b + p, b + q, a + q, color);
            }
        }
        Vector3 Board(int at, float t) => Rib(at, -1, .64f).Lerp(Rib(at, 1, .64f), t);
        for (int i = 0; i < 24; i++)
        {
            // Stagger board ends. Caulking follows the same curve as the planks.
            for (int j = 0; j < 7; j++)
            {
                float left = j / 7f, right = (j + 1) / 7f;
                float edge = j == 6 ? right : right - .011f;
                var paint = Deck.Darkened(.057f * ((j * 3 + (i + j % 3 * 3) / 9) % 5));
                Plank(Board(i,left), Board(i,edge), Board(i+1,edge), Board(i+1,left), paint);
                if (edge < right)
                    Plank(Board(i,edge), Board(i,right), Board(i+1,right), Board(i+1,edge), Tar);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                for (int j = 0; j < 7; j++)
                {
                    float y = j * .17f - .34f;
                    var paint = j switch { 5 => nation, 6 => Tar, 4 or 2 => Cedar, _ => Cedar.Darkened(.28f) };
                    Plank(Rib(i, side, y), Rib(i + 1, side, y), Rib(i + 1, side, y+.17f), Rib(i, side, y+.17f), paint);
                }
                Spar(Rib(i, side, .86f), Rib(i+1, side, .86f), .047f, Deck);
                if (i%3 == 0)
                    Spar(Rib(i,side,.65f),Rib(i,side,.94f),.042f,Tar);
                if (kind == VesselKind.Warship && i is > 5 and < 20 && i%2 == 0)
                    Spar(Rib(i, side, .75f), Rib(i, side, .75f) + new Vector3(.41f * side, .06f, 0), .083f, Art.Dark);
            }
        }
        // A framed hatch sits on the curved deck just forward of the mast.
        for (int i = 15; i < 19; i++)
        {
            Vector3 Hatch(int station, float t) => Board(station,t) + Vector3.Up * .032f;
            Plank(Hatch(i,.26f), Hatch(i,.74f), Hatch(i+1,.74f), Hatch(i+1,.26f), Tar);
            foreach (float edge in new[] { .26f, .74f })
                Spar(Hatch(i,edge), Hatch(i+1,edge), .042f, Cedar);
            if (i == 15) Spar(Hatch(i,.26f), Hatch(i,.74f), .042f, Cedar);
            Spar(Hatch(i+1,.26f), Hatch(i+1,.74f), .042f, i == 18 ? Cedar : Deck);
        }
        for (int i = 1; i < 4; i++)
        {
            float t = .26f + i * .12f;
            Spar(Board(15,t) + Vector3.Up * .065f, Board(19,t) + Vector3.Up * .065f, .021f, Cedar);
        }
        Spar(new Vector3(0,.66f,0),new Vector3(0,mast,0),.081f,Tar);
        Spar(new Vector3(-width*1.25f,mast-.36f,.16f),new Vector3(width*1.25f,mast-.36f,.16f),.059f,Tar);
        Spar(Rib(20,0,.76f), Rib(24,0,.96f)+Vector3.Back*.55f,.063f,Cedar);
        for (int side = -1; side <= 1; side += 2)
        {
            Spar(new Vector3(0,mast-.17f,0), Rib(6,side,.86f),.018f,Tar);
            Spar(new Vector3(side*width*1.22f,mast-.36f,.16f),Rib(18,side,.86f),.014f,Tar);
        }
        s.Index();
        return s.Commit();
    }

    public static ArrayMesh Canvas(VesselKind kind, Color nation)
    {
        using var s = new SurfaceTool();
        s.Begin(Mesh.PrimitiveType.Triangles);
        float length = Length(kind);
        Vector3 Sheet(int column, int row)
        {
            float x = column / 12f - 1, y = row / 16f;
            float billow = (.14f + .86f * (1 - x*x)) * MathF.Sin(y * Mathf.Pi);
            return new Vector3(x * length * (.195f - .025f * y), -length * .394f * y + .15f * x*x*y,
                length * .107f * billow + .027f * MathF.Sin(17 * x) * y);
        }
        for (int i = 0; i < 24; i++)
        for (int j = 0; j < 16; j++)
        {
            var tint = i is 0 or 23 || j == 15 ? nation : Art.Linen.Lightened(.19f).Darkened(i % 4 == 0 ? .07f : 0);
            Art.Triangle(s, Sheet(i,j), Sheet(i+1,j), Sheet(i+1,j+1), tint);
            Art.Triangle(s, Sheet(i,j), Sheet(i+1,j+1), Sheet(i,j+1), tint);
        }
        return s.Commit();
    }

    public static ShaderMaterial Wake()
    {
        var material = new ShaderMaterial { Shader = new Shader { Code = """
            shader_type spatial;
            render_mode unshaded, blend_add, cull_disabled, depth_draw_never;
            uniform sampler2D strokes : filter_linear_mipmap, repeat_enable;
            uniform float seconds;
            void fragment(){
                float aft = 1.-UV.y;
                float x = abs(UV.x - .5) * 2.;
                float foam = texture(strokes,vec2(UV.x, UV.y*1.4 - seconds*.32)).g;
                float edge = .18 + .74*aft;
                float ripple = 1.-smoothstep(.015,.17,abs(x-edge+foam*.09));
                ALBEDO = vec3(.54,.85,.83);
                ALPHA = (ripple*.75 + .28*(1.-smoothstep(.0,.6,x))) * foam * (1.-aft) * smoothstep(0.,.17,aft);
            }
            """ } };
        material.SetShaderParameter("strokes",SurfaceDetail.Tile);
        return material;
    }
}
