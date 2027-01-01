using Godot;

namespace Sovereign.View;

internal static partial class UnitModels
{
    // Local +Z points to the toes. Keep the same heel height for foot planting.
    public static Mesh Footwear(bool close = false) => Mesh(s =>
    {
        int n=close?12:8;
        Shell(s,n,[new(-.105f,.075f,.153f,.049f),new(-.081f,.081f,.158f,.051f)],
            Leather.Darkened(.59f),baseCap:true);
        Shell(s,n,[new(-.082f,.081f,.158f,.051f,Value:.7f),new(-.055f,.082f,.154f,.052f),
            new(-.029f,.078f,.139f,.046f,Value:.93f),new(.005f,.074f,.103f,.008f),
            new(.057f,.071f,.077f,-.004f,Value:.8f),new(.095f,.078f,.079f,-.008f)],
            Leather.Darkened(.13f),(p,a,j)=>p+Vector3.Up*((j is 1 or 2)?.012f*MathF.Cos(a):0),true);
        if(close)
            for(int i=0;i<3;i++)
                Tape(s,[new(-.049f,.029f-i*.014f,.057f+.024f*i),new(0,.034f-i*.013f,.085f+.024f*i),
                    new(.05f,.029f-i*.014f,.057f+.024f*i)],.011f,Canvas.Darkened(.48f),Vector3.Up);
    });

    // All the other limb meshes span [-.5,.5] with the upper joint at +Y.
    public static Mesh Gaiter(bool close = false) => Mesh(s =>
    {
        int n=close?10:7;
        Shell(s,n,[new(-.52f,.061f,.066f),new(-.25f,.066f,.061f,Value:.72f),
            new(-.16f,.071f,.07f),new(.147f,.087f,.094f),new(.332f,.091f,.091f,Value:.85f),
            new(.504f,.078f,.079f)],Leather.Darkened(.22f),crown:true);
        Shell(s,n,[new(.26f,.095f,.097f),new(.354f,.099f,.098f)],Leather);
        Shell(s,n,[new(-.218f,.073f,.074f),new(-.157f,.075f,.076f)],Leather.Darkened(.08f));
    });

    public static Mesh Sleeve(bool close = false) => Mesh(s =>
    {
        int n=close?10:6;
        Shell(s,n,[new(-.579f,.064f,.064f,Value:.79f),new(-.386f,.081f,.083f),
            new(-.306f,.078f,.083f,Value:.76f),new(-.258f,.089f,.089f),new(.08f,.094f,.1f),
            new(.44f,.094f,.1f),new(.583f,.084f,.089f),new(.69f,.043f,.044f)],
            Colors.White,(p,a,j)=>p+Vector3.Up*(.026f*MathF.Sin(3*a+j)),true,
            shading:(a,j)=>.92f+.07f*MathF.Sin(a*5+.65f*j));
        Shell(s,n,[new(-.516f,.076f,.076f),new(-.421f,.084f,.085f)],new("#ceb793"));
    });

    public static Mesh Bracer() => Mesh(s =>
    {
        Shell(s,8,[new(-.368f,.057f,.061f,Value:.8f),new(.092f,.066f,.074f),new(.33f,.071f,.072f)],Leather);
        Shell(s,8,[new(-.364f,.06f,.064f),new(-.3f,.062f,.066f)],Brass);
        Shell(s,8,[new(.217f,.074f,.076f),new(.29f,.075f,.077f)],Brass);
    });

    public static Mesh Pauldron() => Mesh(s =>
    {
        // Overlapping lames follow the upper arm as a single joint.
        for(int i=0;i<3;i++)
        {
            float y=-.06f+i*.214f, r=.111f+i*.009f;
            Shell(s,8,[new(y,r,r+.009f,Value:.78f),new(y+.177f,r+.003f,r+.011f),
                new(y+.251f,r-.012f,r,Value:.76f)],Steel.Lightened(.16f));
        }
        Shell(s,8,[new(.53f,.131f,.135f),new(.68f,.104f,.108f),new(.78f,.047f,.053f)],Iron,crown:true);
        Shell(s,8,[new(-.092f,.117f,.124f),new(-.012f,.117f,.124f)],Brass);
    });

    public static Mesh Hand() => Mesh(s =>
    {
        // Bent fingers, palm and thumb in one silhouette around the grip.
        Shell(s,5,[new(-.068f,.027f,.033f,.008f,Value:.72f),new(-.042f,.047f,.052f,.007f),
            new(.012f,.051f,.061f,.005f),
            new(.068f,.03f,.035f,-.007f)],Colors.White,crown:true,baseCap:true);
        Shell(s,4,[new(-.021f,.014f,.016f,.044f,-.031f),new(.034f,.024f,.026f,.022f,-.028f)],new("#e6d6ca"),crown:true);
    });

    public static Mesh SunHat(bool close = false) => Mesh(s =>
    {
        int n=close?22:12;
        Color straw=new("#d5a561");
        Shell(s,n,[new(-.087f,.279f,.291f,Value:.63f),new(-.075f,.284f,.296f),
            new(-.044f,.226f,.231f,Value:.92f),new(-.021f,.146f,.164f,Value:.77f),
            new(.049f,.132f,.136f),new(.079f,.114f,.121f),new(.088f,.064f,.075f,Value:.89f)],
            straw,(p,a,j)=>p+Vector3.Up*((j<3?.019f:.004f)*MathF.Sin(3*a+.8f)),true,
            shading:(a,j)=>.96f+.039f*MathF.Cos(a*9));
        Shell(s,n,[new(-.034f,.152f,.169f),new(.003f,.145f,.16f,Value:.77f)],Leather);
    });

    public static Mesh Mantle() => Mesh(s =>
    {
        const int n=12;
        float[] levels=[1,.974f,.944f,.86f,.65f,.43f,.21f,0];
        Patch(s,n,levels.Length,(i,j)=>
        {
            float u=1-2f*i/n, t=levels[j];
            float drape=MathF.Cos(u*11+t*1.04f);
            float y=.313f-t*(.995f-.107f*u*u+.024f*drape);
            float z=-.185f+.102f*u*u-.211f*t-.051f*MathF.Sin(t*2.2f)+.04f*drape;
            var color=j is 1 or 2 ? new Color("#ebc27f") : Colors.White;
            return new(new Vector3(u*(.212f+.14f*t),y,z),color.Darkened(.096f+.083f*drape));
        });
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
