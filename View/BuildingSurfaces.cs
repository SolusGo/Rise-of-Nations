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
    public static ShaderMaterial BuildingFinish => _masonry ??= Surface("""
        shader_type spatial;
        uniform sampler2D strokes : repeat_enable, filter_linear_mipmap;
        uniform float window_night = 0.;
        uniform float snowpack = 0.;
        varying float slope_up;
        varying vec3 local;
        varying vec3 side;
        void vertex() {
            local = VERTEX;
            side = abs(NORMAL);
            slope_up = NORMAL.y;
        }
        // Fade seams before individual courses become subpixel.
        float seam(vec2 coord, float width, vec2 pixel) {
            vec2 d = abs(fract(coord + .5)-.5);
            vec2 aa = smoothstep(vec2(width), vec2(width)+min(pixel,vec2(.28)), d);
            return (1.-aa.x*aa.y) * (1.-smoothstep(.22,.72,max(pixel.x,pixel.y)));
        }
        void fragment() {
            vec2 face = vec2(mix(local.z,local.x,step(side.x,side.z)),local.y);
            vec2 wall = mix(face,local.xz,step(.97,side.y));
            vec2 tile = vec2(face.x*3.85,local.y * 5.7);
            vec2 course = wall * vec2(1.65,3.85);
            vec2 plank = wall * vec2(.52,4.5);
            vec2 tile_px = fwidth(tile), row_px = fwidth(course), board_px = fwidth(plank);
            vec4 wear = texture(strokes, (wall + MODEL_MATRIX[3].xz)*.134);
            vec3 base = COLOR.rgb;
            float shade = (.83 + wear.g*.24 + wear.a*.10) * mix(.64,1.,smoothstep(0.,.68,local.y));
            float sheen = 0.;
            vec3 glow = vec3(0.);
            if (UV.x > 6.5) {
                // Awnings have a fine, sun-bleached weave.
                vec4 linen = texture(strokes,local.xz*vec2(.31,.17));
                shade = (.74+.18*linen.g+.09*linen.b)*(.91+.09*wear.r);
                base = mix(base,vec3(.41,.29,.18),.08);
            } else if (UV.x > 5.5) {
                // The high-detail roof already has geometric joints. Temper
                // the clay with fine grit, pale flecks and rain-darkened bands.
                vec4 dust = texture(strokes,local.xz*.087+local.y*vec2(.037,.019));
                float age = smoothstep(.23,.68,dust.r*.59+wear.g*.41);
                base *= mix(vec3(.84,.86,.89),vec3(1.24,1.16,1.09),age);
                shade *= .88+.18*dust.g+.085*(dust.a-.5);
                sheen = .16+.12*dust.g;
            } else if (UV.x > 4.5) {
                vec2 panes = wall * vec2(1.44,.91);
                float pane = fract(sin(dot(floor(panes)+MODEL_MATRIX[3].xz, vec2(74.51,38.31))) * 2841.);
                float mullion = seam(panes,.025,fwidth(panes));
                float sky = smoothstep(.12,.91,abs(dot(NORMAL,VIEW)));
                shade = (.72+.53*pane+.46*sky)*(1.-.83*mullion);
                float glint = pow(1.-clamp(abs(dot(NORMAL,VIEW)),0.,1.),3.);
                base = mix(base,vec3(.28,.445,.535),(.11+.25*glint+.055*pane)*(1.-window_night)*(1.-mullion));
                sheen = .86;
                glow = vec3(1.,.52,.165)*window_night*step(.53,pane)*(1.-mullion)*(.27+.56*pane);
            } else if (UV.x > 3.5) {
                float angle = atan(local.z,local.x);
                float straw = texture(strokes,vec2(angle*1.27324,local.y*.042)).g;
                float cords = sin(angle*97.+wear.r*.63);
                float lod = 1.-smoothstep(.07,.42,max(tile_px.x,tile_px.y));
                shade = (.61+straw*.65+wear.g*.18+cords*.094*lod)*(.88+.17*wear.r);
                base *= vec3(1.18,1.06,.81);
            } else if (UV.x > 2.5) {
                // Lime mortar, in staggered courses on the plinths and walls.
                course.x += .5 * mod(floor(course.y),2.);
                float brick = fract(47.613 * fract(dot(floor(course),vec2(.0671,.0537))));
                float joint = seam(course,.017,row_px);
                float edge = seam(course,.05,row_px)-joint;
                vec2 relief = fract(course);
                float inset = smoothstep(.03,.09,relief.y)*(1.-smoothstep(.90,.98,relief.y));
                float fine = 1.-smoothstep(.17,.56,max(row_px.x,row_px.y));
                shade *= .86 + .23*brick - .34*joint + edge*(relief.y-.5)*.40 + fine*.09*inset;
                base *= mix(vec3(1.03,.97,.92),vec3(.90,.978,1.08),brick);
                base *= 1.-.13*(1.-smoothstep(.36,1.37,local.y+.31*wear.r));
            } else if (UV.x > 1.5) {
                // Curved fired tiles, overlapping the row below.
                if (side.y > .18) {
                    tile.x += .5 * mod(floor(tile.y),2.);
                    float roll = sin(fract(tile.x)*3.14159);
                    float tone = fract(35.71 * fract(dot(floor(tile),vec2(.0733,.0613))));
                    float relief = 1.-smoothstep(.20,.75,max(tile_px.x,tile_px.y));
                    shade *= 1. + (.22 * roll + .24 * tone - .14 - .23*fract(tile.y))*relief;
                    shade *= 1. - .39 * seam(tile,.008,tile_px);
                } else {
                    shade *= .86;
                }
            } else if (UV.x > .5) {
                float grain = texture(strokes, wall*vec2(.033,.54)+.023*wear.r).g;
                shade *= .78 + .24*wear.r + .22*grain - .34*seam(plank,.021,board_px);
            }
            // Snow collects on upward-facing surfaces above the foundations.
            float roof = smoothstep(.34,.89,slope_up) * smoothstep(.77,1.65,local.y);
            float cap = roof * smoothstep(.28,.96,snowpack + .51*(wear.r-.48));
            sheen *= 1.-cap;
            ALBEDO = mix(base * shade, vec3(.57,.656,.745)*(.80+.29*wear.g),cap*.92);
            EMISSION = glow;
            ROUGHNESS = mix(.84,.21,sheen);
            SPECULAR = mix(.2,.76,sheen);
        }
        """);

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

    private static ShaderMaterial Surface(string code)
    {
        var shader = new ShaderMaterial { Shader = new Shader { Code = code } };
        shader.SetShaderParameter("strokes", SurfaceDetail.Tile);
        return shader;
    }

    // Each stalk has a tapered green leaf and a thicker golden ear. The
    // parent scales with the real crop stock and stays a single draw call.
    public static Mesh Wheat()
    {
        using var s = new SurfaceTool();
        s.Begin(Mesh.PrimitiveType.Triangles);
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
}
