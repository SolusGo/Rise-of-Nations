using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal static partial class UnitModels
{
    // Role-specific patterns, measured from the existing spine joint. The
    // hands, horse, weapon and face continue to use the same attachment points.
    private readonly record struct Cut(float Hem, float Sweep, float Waist, float Chest, float Depth, float Shoulder,
        float Crown, float Brim, float Peak, float Rake);
    private static Cut Pattern(UnitKind kind) => kind switch
    {
        UnitKind.Infantry   => new(-.394f, .265f, .211f, .258f, .194f, .252f, .24f, .172f, .055f, -.010f),
        UnitKind.Archer     => new(-.334f, .222f, .185f, .215f, .158f, .206f, .29f, .163f, .028f, -.104f),
        UnitKind.Scout      => new(-.296f, .232f, .193f, .222f, .166f, .218f, .237f,.225f, .091f, -.047f),
        UnitKind.FlagBearer => new(-.532f, .292f, .201f, .238f, .18f,  .246f, .346f,.17f,  .144f,  .006f),
        UnitKind.Militia    => new(-.352f, .271f, .213f, .241f, .179f, .22f,  .207f,.175f, .115f, -.046f),
        UnitKind.Spearman   => new(-.448f, .24f,  .192f, .231f, .184f, .237f, .316f,.198f, .024f,  .012f),
        UnitKind.Slinger    => new(-.304f, .214f, .18f,  .205f, .151f, .201f, .213f,.154f, .06f,  -.022f),
        UnitKind.Clubman    => new(-.425f, .278f, .218f, .269f, .191f, .257f, .17f, .164f, .14f,   .014f),
        _ => throw new ArgumentOutOfRangeException(nameof(kind))
    };

    // These channels describe surfaces, not simulation equipment. Every
    // nation and era can share a single draw for a given coat or headpiece.
    private enum Dye { Cloth, Armour, Braid, Binding, Linen, Hide, Guard, Felt, Pin, Visor }
    private enum Seam { Fixed, Skirt, Shoulder, Collar, Crown, Brim, Neck, Flap }
    private static void Panel(SurfaceTool s, Dye dye, Seam seam = Seam.Fixed) => s.SetUV(new((int)dye, (int)seam));

    internal static Mesh MilitaryCoat(UnitKind kind, bool close) => Mesh(s =>
    {
        var c = Pattern(kind);
        int sides = close ? 16 : 8;
        bool heavy = kind is UnitKind.Infantry or UnitKind.Spearman;
        bool standard = kind == UnitKind.FlagBearer;
        bool light = kind is UnitKind.Archer or UnitKind.Scout or UnitKind.Slinger;
        Color white = Colors.White;
        Vector3 Tail(Vector3 p, float a, int row)
        {
            float hem = kind switch
            {
                UnitKind.Scout => .087f * MathF.Cos(a),
                UnitKind.Slinger => .063f * MathF.Sin(a),
                UnitKind.FlagBearer => -.078f * MathF.Cos(2 * a),
                UnitKind.Archer => .032f * MathF.Cos(3 * a),
                UnitKind.Clubman => .033f * MathF.Sin(5 * a),
                _ => .012f * MathF.Cos(4 * a)
            };
            float pleat = MathF.Cos(6*a) * .012f;
            return p + new Vector3(pleat * MathF.Sin(a), hem, pleat * MathF.Cos(a)) *
                Mathf.Clamp((-.16f - p.Y) / (-.16f - c.Hem), 0, 1);
        }

        Panel(s, Dye.Cloth, Seam.Skirt);
        Shell(s, sides, [new(c.Hem, c.Sweep, .181f, -.015f, Value:.79f),
            new(c.Hem+.04f, c.Sweep-.006f, .18f, -.014f), new(-.193f,c.Waist+.017f,.162f,Value:.81f),
            new(-.11f,c.Waist,.154f)], white, Tail);
        Panel(s, heavy || standard ? Dye.Braid : Dye.Binding, Seam.Skirt);
        Shell(s,sides,[new(c.Hem+.007f,c.Sweep+.002f,.185f,-.015f),
            new(c.Hem+(standard?.055f:.03f),c.Sweep-.002f,.184f,-.014f)],white,Tail);

        Panel(s, heavy ? Dye.Armour : Dye.Cloth, Seam.Shoulder);
        Shell(s,sides,[new(-.162f,c.Waist,.157f,Value:.72f),new(-.056f,c.Waist-.005f,.153f,Value:.87f),
            new(.083f,c.Chest*.91f,c.Depth*.94f,.006f),new(.205f,c.Chest,c.Depth,.012f),
            new(.303f,c.Shoulder,c.Depth*.83f),new(.368f,.169f,.12f),new(.406f,.096f,.093f,Value:.75f)],
            white,(p,a,j)=>p+Vector3.Back*(j==3?.013f*MathF.Cos(2*a):0),crown:true);
        Panel(s,Dye.Binding);
        Shell(s,sides,[new(-.181f,c.Waist+.024f,.175f,Value:.75f),new(-.105f,c.Waist+.011f,.17f)],white);
        Panel(s,Dye.Braid);
        Box(s,new(.088f,.064f,.024f),new(0,-.145f,.176f),white);
        Panel(s,standard || kind==UnitKind.Scout ? Dye.Braid : Dye.Guard, Seam.Collar);
        Shell(s,sides,[new(.327f,.205f,.147f,Value:.75f),new(.386f,.131f,.126f),
            new(standard?.459f:.422f,.116f,.11f)],white);

        void Baldric(int side, Dye dye, float width)
        {
            Panel(s, dye, Seam.Shoulder);
            Tape(s,[new(-side*c.Waist*.72f,-.107f,.134f),new(-side*.073f,.022f,c.Depth+.004f),
                new(side*.016f,.127f,c.Depth+.026f),new(side*.071f,.219f,c.Depth+.035f),
                new(side*.149f,.341f,.129f),new(side*.155f,.39f,.018f),
                new(side*.152f,.339f,-.117f)],width,white,Vector3.Back);
        }
        switch (kind)
        {
            case UnitKind.Infantry:
                // Overlapping faulds and a raised central ridge.
                Panel(s, Dye.Armour, Seam.Skirt);
                for(int j=0; j<3; j++)
                {
                    float y=-.321f+.059f*j, x=.275f-.012f*j;
                    Shell(s,sides,[new(y,x,.205f-.009f*j,Value:.66f),new(y+.013f,x,.207f-.009f*j),
                        new(y+.067f,x-.014f,.192f-.009f*j,Value:.82f)],white,
                        (p,a,_)=>p-Vector3.Up*.028f*MathF.Cos(a));
                }
                Panel(s,Dye.Braid,Seam.Shoulder);
                Tape(s,[new(0,-.10f,.17f),new(0,.08f,.202f),new(0,.21f,.227f),new(0,.328f,.158f)],.022f,white,Vector3.Back);
                break;
            case UnitKind.Archer:
                Baldric(1,Dye.Hide,.068f);
                Panel(s,Dye.Guard,Seam.Shoulder);
                Shell(s,sides,[new(.236f,.257f,.204f,Value:.7f),new(.301f,.246f,.182f),new(.381f,.134f,.127f)],
                    white,(p,a,_)=>p+Vector3.Up*.038f*MathF.Sin(a));
                break;
            case UnitKind.Scout:
                Baldric(-1,Dye.Binding,.048f);
                Panel(s,Dye.Cloth,Seam.Collar);
                Shell(s,sides,[new(.248f,.249f,.204f),new(.339f,.23f,.173f),new(.399f,.17f,.141f)],white,
                    (p,a,_)=>p-Vector3.Up*.064f*MathF.Cos(a+.8f));
                break;
            case UnitKind.FlagBearer:
                Baldric(-1,Dye.Braid,.101f);
                foreach(int d in new[]{-1,1})
                {
                    Panel(s,Dye.Braid,Seam.Shoulder);
                    Shell(s,close?10:6,[new(.256f,.095f,.149f,Shift:d*.247f,Value:.74f),
                        new(.306f,.102f,.143f,Shift:d*.238f),new(.345f,.084f,.113f,Shift:d*.22f)],white,crown:true);
                }
                break;
            case UnitKind.Militia:
                Panel(s,Dye.Hide,Seam.Shoulder);
                Shell(s,sides,[new(.003f,.222f,.177f),new(.216f,.248f,.215f),new(.331f,.209f,.16f)],white,
                    (p,a,_)=>p-Vector3.Up*.026f*MathF.Cos(a));
                Baldric(1,Dye.Binding,.042f);
                break;
            case UnitKind.Spearman:
                Panel(s,Dye.Guard,Seam.Shoulder);
                for(int j=0;j<3;j++)
                {
                    float y=.016f+j*.075f,x=.23f+j*.01f;
                    Shell(s,sides,[new(y,x,.205f+.008f*j,Value:.72f),new(y+.08f,x-.009f,.199f+.008f*j)],
                        white,(p,a,_)=>p-Vector3.Up*.033f*MathF.Cos(a));
                }
                break;
            case UnitKind.Slinger:
                Baldric(1,Dye.Linen,.092f);
                Panel(s,Dye.Hide);
                Shell(s,close?10:6,[new(-.26f,.059f,.045f,.072f,-.206f,.68f),new(-.19f,.092f,.074f,.084f,-.195f),
                    new(-.091f,.064f,.058f,.072f,-.204f)],white,crown:true,baseCap:true);
                break;
            case UnitKind.Clubman:
                Baldric(-1,Dye.Hide,.123f);
                Panel(s,Dye.Guard,Seam.Shoulder);
                Shell(s,close?12:7,[new(.155f,.123f,.184f,-.004f,.234f,.74f),new(.275f,.146f,.192f,0,.214f),
                    new(.39f,.12f,.136f,0,.168f)],white,(p,a,j)=>p-Vector3.Up*(j==0?.026f*MathF.Cos(5*a):0),crown:true);
                break;
        }
        // A lined, heraldic back panel, visible from the strategy camera.
        Panel(s,Dye.Felt,Seam.Flap);
        Patch(s,4,4,(i,j)=>
        {
            float f=(i-2)*.5f;
            return new(new Vector3(f*(j==0?.127f:.178f), j switch{0=>-.314f+.093f*Math.Abs(f),1=>-.09f,2=>.192f,_=>.328f},
                j switch{0=>-.214f,1=>-.186f,2=>-.217f,_=>-.148f}+.039f*f*f),white);
        });
        if (!close) return;
        // Matching paired clasps and a ten-stud service code. Each position
        // uses either pale or dark metal according to the national register.
        for (int d=-1;d<=1;d+=2)
        {
            Panel(s,Dye.Braid,Seam.Shoulder);
            Stud(s,new(d*.144f,.316f,.155f),Vector3.Back,.032f,white);
            for (int j=0;j<5;j++)
            {
                s.SetUV(new((int)Dye.Pin,10+j+(d>0?5:0)));
                Stud(s,new(d*.136f,.183f-.05f*j,-.215f+.008f*j),Vector3.Forward,.018f,white);
            }
        }
        Panel(s, light ? Dye.Guard : Dye.Braid, Seam.Skirt);
        for (int d=-1;d<=1;d+=2)
            Tape(s,[new(d*.174f,c.Hem+.05f,.161f),new(d*.161f,-.25f,.151f),
                new(d*.135f,-.176f,.142f)],.023f,white,Vector3.Back);
    });

    internal static Mesh Headgear(UnitKind role,bool close) => Mesh(s =>
    {
        var c=Pattern(role);
        Color white=Colors.White;
        int n=close?16:8;
        bool hard=role is UnitKind.Spearman or UnitKind.Infantry;
        bool hood=role is UnitKind.Archer or UnitKind.Scout;
        bool bare=role is UnitKind.Slinger or UnitKind.Clubman;
        bool tall=role==UnitKind.FlagBearer;
        // Set above the brow, keeping the face, chin and eyes exposed.
        Panel(s,hard ? Dye.Armour : bare ? Dye.Binding : Dye.Felt,Seam.Crown);
        Shell(s,n,[new(.064f,.159f,.178f,-.009f,Value:.76f),
            new(.124f,.158f,.17f,-.008f),new(.12f+(c.Crown-.12f)*.63f,
                tall?.154f:.117f,tall?.156f:.129f,c.Rake*.52f),
            new(c.Crown,c.Peak,c.Peak+.014f,c.Rake)],white,crown:true);
        Panel(s,hard || tall ? Dye.Braid : Dye.Cloth,Seam.Brim);
        Shell(s,n,[new(.045f,.16f,.188f,-.012f,Value:.71f),new(.062f,c.Brim+.006f,c.Brim+.026f,-.01f),
            new(bare?.127f:.094f,.162f,.186f,-.012f)],white,
            (p,a,j)=>p+new Vector3(0,(role==UnitKind.Slinger?.024f:.01f)*MathF.Sin(a),0));
        if (hard || hood)
        {
            Panel(s,hard?Dye.Armour:Dye.Felt, Seam.Neck);
            Patch(s,n,3,(i,j)=>
            {
                float edge=hood?.93f:.77f;
                float a=edge+(Mathf.Tau-2*edge)*i/n;
                float neck=1-j*.5f;
                return new(new((.159f+neck*(hood?.019f:0))*MathF.Sin(a),
                    .076f-neck*(hood?.318f:.191f)+neck*MathF.Cos(a)*.048f,
                    (.18f+neck*.012f)*MathF.Cos(a)-.016f),white);
            });
        }
        if (role is UnitKind.Spearman or UnitKind.FlagBearer)
        {
            Panel(s,Dye.Braid,Seam.Crown);
            Shell(s,6,[new(c.Crown-.005f,.044f,.05f,c.Rake),new(c.Crown+.074f,.012f,.014f,c.Rake)],white,crown:true);
        }
        if (role == UnitKind.Slinger)
        {
            Panel(s,Dye.Cloth,Seam.Neck);
            Bar(s,new(-.09f,.08f,-.136f),new(-.22f,-.198f,-.23f),.074f,white);
        }
        if (role is UnitKind.Militia or UnitKind.Scout)
        {
            Panel(s,Dye.Binding,Seam.Brim);
            Patch(s,8,3,(i,j)=>{
                float x=(i-4)/4f;
                return new(new(x*.147f,.086f-.027f*x*x-.009f*j,.15f-.063f*x*x+.043f*j),white);
            });
        }
        if(close)
        {
            // A brow band folds down over the eyes on the later helmets.
            Panel(s,Dye.Visor);
            Patch(s,10,3,(i,j)=>
            {
                float a=(i-5)*.293f;
                return new(new(.166f*MathF.Sin(a),.061f+.017f*j,.198f*MathF.Cos(a)-.009f),white);
            });
            Panel(s,Dye.Braid,Seam.Brim);
            Stud(s,new(0,.096f,.187f),Vector3.Back,.034f,white);
            if (hard)
                for(int d=-1;d<=1;d+=2)
                    Stud(s,new(d*.159f,.084f,0),Vector3.Right*d,.023f,white);
        }
    });

    // One small solid per foot soldier at map scale. Broaden tiny weapons
    // so that each outline survives the last few pixels of the zoom.
    internal static Mesh MilitarySilhouette(UnitKind role) => Mesh(s =>
    {
        var cut=Pattern(role);
        float w=cut.Shoulder*1.7f;
        Loft(s,[(.09f,w*.7f,.205f), (1.26f,w,.295f),(1.44f,.18f,.148f)],Colors.White,4);
        Color pale=new("#fff3c5");
        Loft(s,[(1.41f,cut.Brim*1.46f,.222f),(1.57f+cut.Crown*1.34f,cut.Peak+.052f,.116f)],pale,4);
        switch (role)
        {
            case UnitKind.Infantry: Box(s,new(.47f,.83f,.15f),new(-.355f,.95f,.38f),pale); break;
            case UnitKind.Archer:
                Bar(s,new(-.41f,.39f,.11f),new(-.46f,1,.54f),.149f,pale);
                Bar(s,new(-.46f,1,.54f),new(-.41f,1.81f,.11f),.149f,pale); break;
            case UnitKind.Scout: Bar(s,new(0,1.42f,-.23f),new(0,.51f,-.68f),.45f,new("#9f907c")); break;
            case UnitKind.Militia: Box(s,new(.41f,.5f,.23f),new(-.33f,.91f,.29f),new("#b28557")); break;
            case UnitKind.Spearman: Bar(s,new(.36f,.28f,.11f),new(.41f,2.97f,.55f),.143f,pale); break;
            case UnitKind.Slinger: Bar(s,new(.28f,1,.26f),new(.78f,1.44f,.08f),.16f,pale); break;
            case UnitKind.Clubman: Bar(s,new(.33f,.88f,0),new(.56f,1.88f,.32f),.235f,new("#c89d69")); break;
            case UnitKind.FlagBearer: Bar(s,new(.29f,.36f,.21f),new(.3f,2.5f,.29f),.109f,pale); break;
        }
    },shareNormals:true);

    internal static ShaderMaterial DressMaterial(Color[] colours)
    {
        var material = new ShaderMaterial { Shader = new Shader { Code = """
            shader_type spatial;
            render_mode cull_disabled, diffuse_lambert, specular_schlick_ggx;
            uniform vec4 alloys[16];
            uniform vec4 tailoring[16];
            varying float sheen;
            void vertex() {
                float code = floor(INSTANCE_CUSTOM.w * 1024.0 + 0.5);
                float age = max(1., mod(code,32.));
                float house = mod(floor(code/32.),16.);
                float number = floor(COLOR.a * 1024.0 + 0.5);
                float dye = UV.x;
                float seam = UV.y;
                vec3 facing = INSTANCE_CUSTOM.rgb;
                vec3 metal = alloys[int(age)-1].rgb;
                vec4 cut = tailoring[int(age)-1];
                vec3 cloth = COLOR.rgb;
                float steel = step(2.5,age);
                float tunic = step(7.5,age)*(1.-step(10.5,age));
                float future = step(13.5,age);
                float plated = step(512.,code);
                float drill = step(10.5,age);
                float guard = max(plated, 1.-tunic);
                float house_trim = mod(house, 4.);
                float cord = mod(number, 5.);
                float y = VERTEX.y;
                sheen = 0.;
                if (seam == 1.) {
                    float skirt = clamp((-y-.17)*4.5,0.,1.);
                    float tail = (house==7. || house==13. || house==9.) ? .112 : (house==5. || house==4. ? -.038 : .0);
                    VERTEX.y -= skirt*(tail+cut.w+.013*(house_trim-1.5));
                    VERTEX.y += skirt*VERTEX.x*((house==12. || house==4.)?.38:.0);
                    VERTEX.x *= 1.+skirt*(.115*tunic-.069*drill);
                    if (dye==0. && house_trim==1. && abs(VERTEX.x)<.1) cloth=mix(cloth,facing,.61);
                } else if (seam == 2.) {
                    float width = house==5. || house==10. ? .105 : .01*house_trim;
                    VERTEX.x *= 1.+(width+.053*future+.054*plated)*smoothstep(.03,.28,y);
                    VERTEX.z *= 1.+.048*plated+.043*drill;
                    if (house==6. && y>.28) cloth=mix(cloth,vec3(.78,.77,.68),.54);
                    if (house==1. && y>.25) cloth=mix(cloth,facing,.43);
                    if (house==8. && abs(VERTEX.x)>.17) cloth=mix(cloth,metal,.48);
                } else if (seam == 3.) {
                    VERTEX.y += (.011*house_trim+.035*tunic-.024*drill)*smoothstep(.32,.425,y);
                    VERTEX.x *= 1.+(house==6.?.25:.0);
                    if (house==7. || house==9.) dye=4.;
                } else if (seam == 4.) {
                    float crown = max(0.,y-.117);
                    float height = house==0. || house==7. || house==13. ? 1.15 : .87+.06*house_trim;
                    VERTEX.y += crown*(height*cut.x-1.);
                    VERTEX.xz *= 1.+(cut.y-1.)*smoothstep(.12,.24,y);
                    VERTEX.z -= .26*crown*float(house==4. || house==12.);
                    if (drill>.5 || plated>.5) dye=1.;
                } else if (seam == 5.) {
                    VERTEX.xz *= 1.+(cut.z-1.+.036*house_trim)*(1.-smoothstep(.064,.115,y));
                    VERTEX.z += step(.096,VERTEX.z)*(.052*drill+.025*future);
                    if (house==5. || house==2.) dye=2.;
                } else if (seam == 6.) {
                    VERTEX.y *= 1.+.21*float(house==4. || house==7.)-.34*tunic;
                } else if (seam == 7.) {
                    float tip = clamp(-y*3.1,0.,1.);
                    VERTEX.y -= tip*(.02*mod(number,4.)+.08*float(house==0. || house==7.));
                    VERTEX.x *= .91+.066*house_trim;
                    float stripe = house_trim==0. ? step(.125,abs(VERTEX.x)) :
                                   house_trim==1. ? 1.-step(.055,abs(VERTEX.x)) :
                                   house_trim==2. ? step(.1,y) : step(.025,VERTEX.x);
                    cloth = mix(cloth,facing,.17+.77*stripe);
                }
                if (dye==1. || dye==6.) {
                    float coverage = dye==1. ? 1. : .67;
                    cloth=mix(cloth,metal,coverage*guard);
                    sheen=steel*coverage*guard*(1.-.68*drill);
                } else if (dye==2.) {
                    cloth=mix(facing,vec3(.93,.66,.23),.09*cord);
                    sheen=.37;
                } else if (dye==3.) {
                    cloth=cloth*.22+vec3(.022,.016,.012);
                } else if (dye==4.) {
                    cloth=mix(vec3(.79,.705,.51),facing,.18);
                } else if (dye==5.) {
                    cloth=mix(vec3(.193,.084,.033),metal,drill*.69);
                } else if (dye==9.) {
                    // Dress braid, eye protection, then a reflective visor.
                    float glass=step(12.5,age);
                    float edge=clamp((.095-y)/.034,0.,1.);
                    VERTEX.y -= glass*edge*(.069+.032*future);
                    VERTEX.z += glass*.012;
                    cloth=mix(facing, mix(vec3(.014,.048,.083),facing,.17+.21*future)*(1.35-edge),glass);
                    sheen=.63;
                } else if (dye==8.) {
                    float bit=mod(floor(number/exp2(seam-10.)),2.);
                    cloth=mix(vec3(.042,.031,.023),vec3(.992,.72,.31),bit);
                    sheen=.44;
                }
                COLOR = vec4(cloth,1.);
            }
            void fragment() {
                ALBEDO = COLOR.rgb;
                METALLIC = .36*sheen;
                ROUGHNESS = .84-.47*sheen;
                if (!FRONT_FACING) NORMAL=-NORMAL;
            }
            """} };
        // Crown height, taper, brim and extra coat length, in age order.
        // The shader reads the same dimensions for every army in a period.
        Color[] tailoring =
        [
            new(.71f,1.22f,.95f,-.04f), new(.85f,.91f,1.31f,.027f),    // hide, field hat
            new(1.08f,.93f,1.03f,.02f), new(.94f,1.13f,1.16f,.031f),   // bronze, iron
            new(1.28f,.82f,.99f,.063f), new(1.06f,1.06f,1.25f,.086f),  // classical, medieval
            new(.84f,1.36f,1.13f,-.015f), new(.89f,1.12f,1.47f,.089f),// renaissance, exploration
            new(1.58f,1.39f,.99f,.065f), new(.69f,1.17f,1.29f,.035f),  // shako, steel helmet
            new(.78f,1.23f,1.05f,-.063f), new(.93f,.99f,1.16f,-.035f), // modern, atomic
            new(.68f,1.29f,1.02f,-.082f), new(.79f,1.35f,.94f,-.071f), // information, synthetic
            new(.88f,1.4f,1.07f,-.039f), new(1.18f,.85f,1.16f,.057f)   // space, transcendent
        ];
        material.SetShaderParameter("tailoring", tailoring);
        material.SetShaderParameter("alloys", colours);
        return material;
    }
}
