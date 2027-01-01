using Godot;

namespace Sovereign.View;

internal static partial class UnitModels
{
    private static readonly Color Iron = new("#a4adb2"), Steel = new("#647179"), Leather = new("#77533e");
    private static readonly Color Wood = new("#97704a"), Brass = new("#d6b581"), Canvas = new("#c2b793");

    public static Mesh Tunic(bool close = false) => Mesh(s =>
    {
        // Soft woven cloth gathered against a leather belt. Offset the
        // folds down the garment to keep the ridges from looking machined.
        int n=close?16:8;
        float Fold(float a,int j)=>MathF.Sin(a*7+.34f*j)+.38f*MathF.Cos(4*a-j*.78f);
        Vector3 Gather(Vector3 p,float a,int j)
        {
            float f=Fold(a,j);
            float depth=j<=2?.013f:j is 4 or 5?.009f:.004f;
            return p+new Vector3(MathF.Sin(a)*depth*f,j<2?.009f*f:.005f*MathF.Sin(a*3),MathF.Cos(a)*depth*f);
        }
        Shell(s,n,[new(-.372f,.238f,.173f,-.019f,Value:.74f),new(-.343f,.235f,.174f,-.016f),
            new(-.265f,.202f,.151f,-.01f,Value:.8f),new(-.216f,.19f,.147f,Value:.73f),
            new(-.155f,.206f,.155f),new(-.11f,.201f,.152f,Value:.88f),
            new(.035f,.19f,.144f),new(.206f,.23f,.17f,.012f),new(.295f,.236f,.14f,.004f),
            new(.366f,.17f,.114f,-.005f),new(.398f,.09f,.089f)],Colors.White,Gather,true,
            shading:(a,j)=>.951f+(j<7?.061f:.038f)*Fold(a,j));
        Shell(s,close?12:7,[new(.334f,.171f,.131f,Value:.77f),new(.393f,.102f,.096f),
            new(.424f,.094f,.09f,Value:.89f)],new("#f1dbac"));
        if(!close)return;
        for(int d=-1;d<=1;d+=2)
        {
            Tape(s,[new(0,.222f,.189f),new(d*.056f,.298f,.151f),new(d*.091f,.368f,.1f),
                new(d*.098f,.404f,.045f)],.024f,new("#f1d699"),Vector3.Back);
        }
        for(int i=0;i<3;i++)Stud(s,new(0,.199f-i*.049f,.187f-i*.009f),Vector3.Back,.012f,Brass);
    });

    public static Mesh Belt() => Mesh(s =>
    {
        Shell(s,10,[new(-.037f,.213f,.161f,-.005f,Value:.72f),new(.036f,.207f,.16f,Value:.95f)],Leather);
        Box(s,new(.081f,.061f,.021f),new(0,0,.168f),Brass);
        Patch(s,1,2,(i,j)=>new(new((i-.5f)*.051f,(j-.5f)*.036f,.18f),Leather.Darkened(.23f)));
        Shell(s,6,[new(-.123f,.051f,.051f,-.027f,-.205f,.74f),new(-.062f,.068f,.073f,-.029f,-.213f),
            new(.009f,.05f,.062f,-.029f,-.201f,.84f)],Wood,crown:true,baseCap:true);
    });

    public static Mesh Apron() => Mesh(s =>
    {
        // Wrap the apron around the chest and skirt, following their taper.
        (float Y,float X,float Z,float Half)[] cut=[
            (-.394f,.248f,.17f,1.06f),(-.352f,.25f,.18f,1.07f),(-.236f,.218f,.171f,1.01f),
            (-.051f,.211f,.172f,.671f),(.177f,.239f,.195f,.527f)
        ];
        Patch(s,6,cut.Length,(i,j)=>
        {
            var (y,x,z,a)=cut[j];
            float theta=(i-3)*a/3;
            float ripple=MathF.Sin(i*1.77f+.36f*j);
            return new(new(x*MathF.Sin(theta),y+.007f*ripple,z*MathF.Cos(theta)+.006f*ripple),
                Canvas.Darkened((j==0?.29f:.095f)+.054f*ripple));
        });
        for(int d=-1;d<=1;d+=2)
            Tape(s,[new(d*.101f,.164f,.181f),new(d*.119f,.291f,.148f),new(d*.102f,.375f,.079f)],
                .029f,Leather,Vector3.Back);
    });

    public static Mesh Head(bool close = false) => Mesh(s =>
    {
        // The neck extends under both the tunic and jaw when the head turns.
        Shell(s,close?8:6,[new(-.224f,.079f,.077f,-.018f,Value:.68f),
            new(-.126f,.066f,.066f,-.022f,Value:.76f),new(-.053f,.072f,.072f,-.018f,Value:.58f)],Colors.White);
        Section[] profile=[
            new(-.135f,.048f,.057f,.041f,Value:.8f), new(-.116f,.077f,.095f,.018f,Value:.92f),
            new(-.078f,.093f,.112f,.004f,Value:.965f), new(-.029f,.106f,.121f,.005f),
            new(.009f,.108f,.119f,-.003f,Value:.91f), new(.039f,.109f,.124f,-.002f),
            new(.091f,.105f,.113f,-.009f), new(.13f,.074f,.084f,-.012f), new(.15f,.031f,.037f,-.011f)
        ];
        Shell(s,close?12:8,profile,Colors.White,(p,a,j)=>
        {
            float front=MathF.Max(0,MathF.Cos(a));
            // Flatter face, arched cheekbones, sloping mandible and temples.
            p.Z+=front*(1-front)*.035f;
            if (j<3) p.Y+=(1-front)*(.033f-.009f*j);
            return p;
        },true,true,sky:.28f);
        var sideTone=new Color("#dea998");
        var cheek=new Color("#ffe7db");
        Vector3 bridge=new(0,.039f,.124f), nose=new(0,-.039f,.156f);
        for(int d=-1;d<=1;d+=2)
        {
            var wing=new Vector3(d*.023f,-.045f,.122f);
            Art.Triangle(s,bridge,nose,wing,cheek);
            Art.Triangle(s,nose,wing,new(0,-.053f,.119f),sideTone);
            Vector3 inner=new(d*.019f,.006f,.119f), outer=new(d*.072f,.012f,.098f);
            Vector3 upper=new(d*.047f,.016f,.115f), lower=new(d*.045f,.001f,.114f);
            Art.Triangle(s,inner,upper,outer,new("#60483f"));
            Art.Triangle(s,inner,outer,lower,new("#f1e2cc"));
            Art.Triangle(s,new(d*.017f,.027f,.125f),new(d*.051f,.043f,.117f),
                new(d*.086f,.026f,.088f),new("#72564b"));
            Art.Triangle(s,new(0,-.077f,.122f),new(d*.038f,-.073f,.113f),
                new(0,-.086f,.118f),new("#ae6a5b"));
            if (!close) continue;
            Stud(s,new(d*.044f,.009f,.117f),Vector3.Back,.0086f,new("#302b29"));
            var ear=new Vector3(d*.107f,-.013f,-.003f);
            Shell(s,4,[new(-.046f,.007f,.011f,-.005f,Value:.76f),new(-.009f,.019f,.025f),
                new(.023f,.011f,.016f)],cheek,(p,_,_)=>p+ear,true);
            Art.Triangle(s,new(d*.12f,.002f,-.012f),new(d*.124f,-.009f,.013f),
                new(d*.116f,-.04f,.004f),sideTone);
        }
    });

    public static Mesh Hair(bool close = false) => Mesh(s =>
    {
        // An off-centre part sweeps back towards the nape. The lower margin
        // rises over the ears so the hairline follows the forehead.
        float Edge(float a) => .061f*MathF.Cos(a)+.065f*MathF.Cos(a)*MathF.Abs(MathF.Cos(a))-.043f
            +.012f*MathF.Sin(3*a+.55f)+.006f*MathF.Sin(7*a);
        int n=close?18:10;
        Shell(s,n,[new(0,.11f,.13f,-.007f,Value:.72f),new(0,.124f,.143f,-.005f,Value:.9f),
            new(.105f,.118f,.137f,-.01f),new(.15f,.089f,.105f,-.012f,-.012f),
            new(.173f,.043f,.053f,-.012f,-.021f)],Colors.White,(p,a,j)=>
        {
            if(j==0) p.Y=Edge(a);
            if(j==1) p.Y=Edge(a)*.79f+.036f;
            if(j==2) p.Y+=.017f*MathF.Cos(a)-.014f*MathF.Sin(a);
            p.X+=.005f*MathF.Sin(7*a+j*.7f);
            return p;
        },true,shading:(a,j)=>.96f+.093f*MathF.Sin(a*7+j*.83f));
        if(!close)return;
        for(int i=0;i<16;i++)
        {
            float a=i*Mathf.Tau/16, y=Edge(a);
            Vector3 V(float angle,float x,float z,float h)=>new(x*MathF.Sin(angle),h,z*MathF.Cos(angle)-.007f);
            var tip=V(a,.113f,.137f,y-.015f);
            var ridge=V(a-.065f,.132f,.149f,(y+.11f)*.5f);
            var root=V(a-.25f,.088f,.117f,.151f);
            var edge=V(a+.19f,.127f,.142f,(y+.119f)*.5f);
            Art.Triangle(s,tip,edge,ridge,new("#eadbc7"));
            Art.Triangle(s,root,ridge,edge,Colors.White);
        }
    });

    public static Mesh Cap(bool close = false) => Mesh(s =>
    {
        int n=close?16:9;
        Shell(s,n,[new(-.072f,.138f,.158f,Value:.68f),new(-.045f,.158f,.178f,.006f),
            new(-.012f,.166f,.17f,-.014f,-.013f),new(.03f,.149f,.152f,-.023f,-.022f),
            new(.061f,.095f,.099f,-.024f,-.031f),new(.075f,.031f,.033f,-.023f,-.034f)],Colors.White,
            (p,a,j)=>p+new Vector3(0,MathF.Sin(a+.3f)*-.016f,.006f*MathF.Cos(a*6+j)),true,
            shading:(a,j)=>.9f+.09f*MathF.Cos(a*6+.23f*j));
        Shell(s,n,[new(-.079f,.143f,.164f,Value:.68f),new(-.066f,.15f,.173f),
            new(-.041f,.163f,.181f,.006f,Value:.76f)],Leather,
            (p,a,_)=>p-Vector3.Up*(.016f*MathF.Sin(a+.3f)));
        if(close) Stud(s,new(.095f,-.076f,.143f),new Vector3(.61f,0,.79f),.016f,Brass);
    });

    public static Mesh Hood(bool close = false) => Mesh(s =>
    {
        Color lining=new("#c3b4a2");
        int n=close?12:8;
        // A flared cowl sits on the shoulders. Both sides of the lining
        // taper into the gathered cloth instead of a flat cut at the face.
        (float Y,float X,float Z,float Gap)[] layers=[
            (-.255f,.216f,.196f,.02f),(-.213f,.19f,.177f,.29f),(-.146f,.148f,.161f,.61f),
            (-.048f,.148f,.18f,.86f),(.023f,.149f,.213f,.77f),(.072f,.136f,.221f,.46f),
            (.094f,.119f,.184f,0),(.134f,.094f,.129f,0),(.155f,.052f,.074f,0),(.163f,.009f,.012f,0)
        ];
        Patch(s,n,layers.Length,(i,j)=>
        {
            var (y,x,z,gap)=layers[j];
            float a=gap+(Mathf.Tau-2*gap)*i/n;
            float fold=MathF.Sin(a*6+.38f*j)*(j<6?1:.36f);
            float r=1+.048f*fold;
            return new(new(x*r*MathF.Sin(a),y+.008f*fold,z*r*MathF.Cos(a)-.023f*Math.Max(0,j-5)),
                (j<6 && (i==0||i==n)?lining:Colors.White).Darkened(.106f-.081f*fold+(j==1?.16f:0)));
        });
        // A short seam joins the two edges at the crown.
        Tape(s,[new(0,.091f,.19f),new(0,.136f,.087f),new(0,.166f,.003f),
            new(0,.165f,-.094f),new(0,.136f,-.177f),new(0,.092f,-.209f)],.017f,lining,Vector3.Up);
        if (!close)return;
        for(int d=-1;d<=1;d+=2)
        {
            Tape(s,[new(0,-.255f,.195f),new(d*.07f,-.194f,.161f),new(d*.108f,-.1f,.131f),
                new(d*.111f,.012f,.156f),new(d*.061f,.071f,.2f),new(0,.09f,.195f)],.019f,lining,Vector3.Back);
        }
    });

    public static Mesh Helmet(bool close = false) => Mesh(s =>
    {
        int n=close?20:10;
        Color plate=new("#929faa"), edge=new("#c6ccd1");
        Shell(s,n,[new(-.069f,.151f,.173f,Value:.75f),new(-.027f,.149f,.17f),new(.042f,.143f,.157f),
            new(.085f,.123f,.134f),new(.119f,.089f,.093f),new(.137f,.045f,.049f),
            new(.143f,.014f,.018f)],plate,crown:true);
        Shell(s,n,[new(-.079f,.157f,.181f,Value:.66f),new(-.069f,.163f,.184f),
            new(-.045f,.156f,.18f,Value:.89f)],Brass);
        // Curved neck defence and paired cheek plates leave the eyes clear.
        Patch(s,close?14:8,4,(i,j)=>
        {
            float offset=j==0?.93f:.80f;
            float a=offset+(Mathf.Tau-2*offset)*i/(close?14:8);
            float r=j==0?1.09f:j==1?1.035f:1;
            return new(new(.144f*r*MathF.Sin(a),-.243f+.06f*j+.022f*MathF.Cos(a),.163f*r*MathF.Cos(a)),
                j==0?edge: j==3?Steel.Darkened(.24f):Steel);
        });
        for(int d=-1;d<=1;d+=2)
        {
            Patch(s,3,4,(i,j)=>
            {
                float a=d*(.75f+.161f*(d<0?3-i:i)+.08f*j);
                return new(new(.153f*MathF.Sin(a),-.237f+.057f*j+.011f*MathF.Abs(i-1.5f),.17f*MathF.Cos(a)),
                    j==0?Brass:plate);
            });
        }
        Tape(s,[new(0,-.186f,.169f),new(0,-.078f,.188f),new(0,-.04f,.183f),new(0,.046f,.162f),
            new(0,.107f,.112f),new(0,.139f,.051f)],.028f,edge,Vector3.Back);
        if(!close)return;
        for(int i=0;i<16;i++)
        {
            float a=i*Mathf.Tau/16;
            Stud(s,new(.161f*MathF.Sin(a),-.057f,.184f*MathF.Cos(a)),new(MathF.Sin(a),0,MathF.Cos(a)),.0094f,edge);
        }
        for(int d=-1;d<=1;d+=2)
            Tape(s,[new(d*.144f,-.045f,0),new(d*.145f,.034f,0),new(d*.126f,.084f,0),
                new(d*.086f,.126f,0),new(d*.016f,.148f,0)],.019f,Brass,new Vector3(d,0,0));
    });

    public static Mesh Vest(bool close = false) => Mesh(s =>
    {
        int n=close?12:8;
        Shell(s,n,[new(-.207f,.215f,.166f,Value:.74f),new(-.08f,.21f,.169f),
            new(.039f,.224f,.186f),new(.19f,.25f,.203f,.009f),new(.267f,.25f,.178f,.008f),
            new(.336f,.226f,.158f),new(.388f,.128f,.114f)],new("#8996a2"),
            (p,a,j)=>p+Vector3.Back*(.019f*MathF.Pow(Math.Max(0,MathF.Cos(a)),12)*(j is 2 or 3?1:.4f)),true);
        for(int j=0;j<3;j++)
        {
            float y=-.191f+j*.067f, z=.175f+.007f*j;
            Shell(s,close?12:8,[new(y,.233f,z,Value:.75f),new(y+.013f,.231f,z+.001f),new(y+.068f,.224f,z-.007f,Value:.79f)],
                j==0?Iron:Steel.Lightened(.21f),(p,a,_)=>p-Vector3.Up*(.023f*MathF.Cos(a)));
        }
        for(int d=-1;d<=1;d+=2)
        {
            Tape(s,[new(d*.145f,.167f,.188f),new(d*.164f,.291f,.149f),new(d*.149f,.375f,.08f),
                new(d*.155f,.39f,-.024f),new(d*.167f,.343f,-.117f),new(d*.145f,.156f,-.172f)],.05f,Leather,Vector3.Back);
            Stud(s,new(d*.148f,.199f,.187f),Vector3.Back,.022f,Brass);
            if(close)
                for(int k=0;k<3;k++) Stud(s,new(d*.124f,-.178f+.067f*k,.151f+.007f*k),Vector3.Back,.009f,Brass);
        }
    });

    public static Mesh Shield() => Mesh(s =>
    {
        // Slightly bowed kite shield. The rolled rim uses shared rings
        // instead of a separate beam at every corner.
        Vector2[] edge=[new(0,.411f),new(.178f,.398f),new(.291f,.357f),new(.314f,.303f),
            new(.31f,.066f),new(.278f,-.127f),new(.205f,-.268f),new(.101f,-.373f),
            new(0,-.443f),new(-.101f,-.373f),new(-.205f,-.268f),new(-.278f,-.127f),
            new(-.31f,.066f),new(-.314f,.303f),new(-.291f,.357f),new(-.178f,.398f)];
        float Depth(float x)=>.083f-.55f*x*x;
        Patch(s,edge.Length,4,(i,j)=>
        {
            var p=edge[i]*(j switch {0=>.96f,1=>1,2=>.978f,_=>.9f});
            float z=Depth(p.X)+(j switch {0=>-.036f,1=>-.012f,2=>.009f,_=>.003f});
            return new(new(p.X,p.Y,z),j switch {0=>Leather,1=>Brass.Darkened(.38f),2=>Brass,
                _=>new("#c9b69a")});
        },true);
        for(int i=0;i<edge.Length;i++)
        {
            var a=edge[i]*.9f; var b=edge[(i+1)%edge.Length]*.9f;
            Art.Triangle(s,new(a.X,a.Y,Depth(a.X)+.003f),new(b.X,b.Y,Depth(b.X)+.003f),new(0,0,.085f),Colors.White);
        }
        Tape(s,[new(0,-.379f,.095f),new(0,.371f,.095f)],.035f,Brass,Vector3.Back);
        Tape(s,[new(-.27f,.1f,.053f),new(-.135f,.1f,.086f),new(0,.1f,.096f),
            new(.135f,.1f,.086f),new(.27f,.1f,.053f)],.035f,Brass,Vector3.Back);
        Shell(s,8,[new(.081f,.087f,.087f,Value:.57f),new(.113f,.077f,.077f),
            new(.146f,.037f,.037f)],Iron,(p,_,_)=>new(p.X,.1f-p.Z,p.Y),true);
    });

    public static Mesh Blade(bool shortBlade) => Mesh(s =>
    {
        float length=shortBlade?.43f:.71f;
        Shell(s,6,[new(-.184f,.029f,.026f),new(.06f,.032f,.03f,Value:.76f)],Leather);
        Shell(s,6,[new(-.232f,.024f,.024f),new(-.203f,.051f,.047f),
            new(-.168f,.034f,.034f)],Brass,crown:true,baseCap:true);
        Box(s,new(.234f,.038f,.047f),new(0,.064f,0),Brass);
        Loft(s,[(.078f,.051f,.018f),(.131f,.064f,.022f),(length-.107f,.04f,.015f),
            (length,.002f,.002f)],new Color("#d2dbe1"),4);
    });

    public static Mesh Bow() => Mesh(mesh =>
    {
        Shell(mesh,5,[new(-.61f,.014f,.016f,-.05f),new(-.48f,.018f,.024f,.055f),
            new(-.28f,.026f,.032f,.135f),new(0,.032f,.034f,.17f),
            new(.28f,.026f,.032f,.135f),new(.48f,.018f,.024f,.055f),new(.61f,.014f,.016f,-.05f)],
            Wood,crown:true,baseCap:true);
        Shell(mesh,6,[new(-.09f,.042f,.043f,.16f),new(.09f,.042f,.043f,.16f)],Leather);
    });

    public static Mesh Quiver() => Mesh(mesh =>
    {
        Loft(mesh, [(-.34f, .095f, .095f), (.29f, .131f, .119f), (.34f, .128f, .117f)], Leather, 7);
        Loft(mesh, [(.264f,.134f,.123f),(.306f,.136f,.123f)], Brass, 7);
        for (int i = -2; i <= 2; i++)
        {
            Vector3 top = new(i * .057f, .58f + MathF.Sin(i * 4) * .041f, i%2 * .054f);
            Bar(mesh, new(i*.032f,.21f,0), top, .018f, Wood);
            foreach (int s in new[] { -1, 1 })
                TwoSided(mesh, top, top + new Vector3(s * .039f, -.046f, .021f), top - Vector3.Up*.119f, Canvas);
        }
    });

    public static Mesh Tool(bool pick, bool hammer) => Mesh(s =>
    {
        Shell(s,6,[new(-.15f,.034f,.034f,Value:.72f),new(.549f,.028f,.029f)],Wood,baseCap:true);
        Vector3 Across(Vector3 p,float a,int j)=>new(p.Y,.57f-p.X,p.Z);
        if (hammer)
        {
            Shell(s,8,[new(-.16f,.08f,.078f),new(.136f,.085f,.08f),new(.172f,.072f,.071f)],
                Wood.Darkened(.18f),Across,true);
            Shell(s,8,[new(-.185f,.081f,.077f),new(-.136f,.09f,.084f)],Iron,Across,baseCap:true);
        }
        else if (pick)
        {
            Shell(s,5,[new(-.277f,.006f,.01f,0,.093f),new(-.169f,.023f,.034f,0,.037f),
                new(0,.054f,.05f),new(.169f,.029f,.031f,0,.031f),new(.291f,.008f,.008f,0,.119f)],
                Iron,Across);
        }
        else
        {
            // A flared axe beard with a separate bright edge.
            Shell(s,6,[new(-.054f,.062f,.044f),new(.046f,.065f,.049f),
                new(.169f,.111f,.024f,0,.019f)],Steel,Across,baseCap:true);
            Shell(s,6,[new(.167f,.112f,.025f,0,.019f),new(.216f,.134f,.006f,0,.026f)],
                Iron,(p,a,j)=>Across(p,a,j)-Vector3.Right*(j*p.X*p.X*1.38f),true);
        }
    });

    public static Mesh Sickle() => Mesh(s =>
    {
        Shell(s,6,[new(-.059f,.032f,.032f),new(.205f,.027f,.027f)],Wood,baseCap:true);
        Patch(s,4,8,(i,j)=>
        {
            float a=.57f+j*.29f;
            float thickness=(1-j*j/51f)*.031f;
            float radius=.216f-MathF.Sin(i*Mathf.Pi/2)*thickness;
            return new(new(.177f-MathF.Cos(a)*radius,.092f+MathF.Sin(a)*radius,
                MathF.Cos(i*Mathf.Pi/2)*thickness*.49f),i==1?new("#e0ebef"):Iron);
        },true,true);
    });

    public static Mesh Bundle() => Mesh(mesh =>
    {
        Box(mesh, new(.55f, .34f, .31f), Vector3.Zero, Wood);
        for (int i = -1; i <= 1; i++)
            Box(mesh, new(.51f, .027f, .034f), new(0, i * .102f, .169f), Wood.Lightened(.2f));
        foreach (int side in new[] { -1, 1 })
            Box(mesh, new(.06f, .38f, .345f), new(side * .19f, 0, 0), Leather.Darkened(.18f));
    });

    public static Mesh Timber() => Mesh(s =>
    {
        for (int n=0;n<5;n++)
        {
            float y=n<3 ? -.07f : .043f;
            float z=(n<3?n-1:n-3.5f)*.137f;
            float end=.27f+(n%3)*.021f;
            Vector3 Log(Vector3 p,float a,int j) => new(p.Y,y-p.X,z+p.Z);
            Shell(s,7,[new(-end,.063f,.065f),new(end,.065f,.059f)],Wood.Darkened(.12f+n*.029f),
                Log,shading:(a,j)=>.92f+.08f*MathF.Cos(4*a));
            for (int d=-1;d<=1;d+=2)
            {
                // A pale cut end and a darker ring of bark.
                var centre=new Vector3(d*(end+.001f),y,z);
                for(int i=0;i<7;i++)
                {
                    Vector3 Rim(int k)=>centre+new Vector3(0,-.064f*MathF.Sin(k*Mathf.Tau/7),.062f*MathF.Cos(k*Mathf.Tau/7));
                    Art.Triangle(s,centre,Rim(i),Rim(i+d),Canvas.Darkened(.143f+n*.027f));
                }
            }
        }
        for(int d=-1;d<=1;d+=2)
        {
            float x=d*.153f;
            Tape(s,[new(x,-.117f,-.193f),new(x,-.05f,-.214f),new(x,.101f,-.109f),new(x,.117f,0),
                new(x,.101f,.109f),new(x,-.05f,.214f),new(x,-.117f,.193f)],.032f,Leather.Darkened(.24f),Vector3.Up);
        }
    });

    public static Mesh Basket() => Mesh(s =>
    {
        Shell(s,10,[new(-.13f,.161f,.128f,Value:.72f),new(.045f,.226f,.181f),
            new(.11f,.241f,.185f,Value:.82f)],Wood,crown:true,baseCap:true,shading:(a,j)=>.95f+.05f*MathF.Cos(a*6));
        Shell(s,10,[new(.078f,.244f,.188f),new(.117f,.249f,.19f,Value:.87f)],Canvas);
        for(int i=0;i<6;i++)
        {
            float a=i*Mathf.Tau/6;
            var centre=new Vector3(MathF.Cos(a)*.136f,.127f+i%3*.021f,MathF.Sin(a)*.104f);
            Shell(s,5,[new(-.022f,.056f,.056f,Value:.75f),new(.043f,.039f,.039f)],
                i%3==0?new("#a85848"):new("#a6a160"),(p,_,_)=>p+centre,true);
        }
    });

    private static Mesh Mesh(Action<SurfaceTool> geometry, bool shareNormals = false)
    {
        using var mesh = new SurfaceTool();
        mesh.Begin(Godot.Mesh.PrimitiveType.Triangles);
        geometry(mesh);
        // Packed uniforms share smooth normals and preserve UV joint and material data.
        if (shareNormals) mesh.GenerateNormals();
        mesh.Index();
        return mesh.Commit();
    }

    private static void TwoSided(SurfaceTool mesh, Vector3 a, Vector3 b, Vector3 c, Color color)
    {
        Art.Triangle(mesh, a, b, c, color);
        Art.Triangle(mesh, a, c, b, color);
    }

    private static void Loft(SurfaceTool mesh, (float Y, float X, float Z)[] rings, Color color, int facets)
    {
        Vector3 At(int ring, int facet)
        {
            var (y, x, z) = rings[ring];
            float angle = Mathf.Tau * (facet + .5f) / facets;
            return new Vector3(Mathf.Sin(angle) * x, y, Mathf.Cos(angle) * z);
        }
        // Keep the facets of steel blades and quivers. Ranker smooths the
        // packed uniform after all of the joint attributes have been set.
        for (int i = 0; i < facets; i++)
        {
            for (int r = 1; r < rings.Length; r++)
            {
                var a = At(r - 1, i);
                var b = At(r - 1, i + 1);
                var c = At(r, i + 1);
                var d = At(r, i);
                Art.Triangle(mesh, a, c, b, color);
                Art.Triangle(mesh, a, d, c, color);
            }
            var top = new Vector3(0, rings[^1].Y, 0);
            Art.Triangle(mesh, top, At(rings.Length - 1, i + 1), At(rings.Length - 1, i), color);
        }
    }

    private static void Bar(SurfaceTool mesh, Vector3 from, Vector3 to, float thickness, Color color)
    {
        var along = (to - from).Normalized();
        var side = along.Cross(Math.Abs(along.Z) > .92f ? Vector3.Right : Vector3.Forward).Normalized();
        Box(mesh, new Vector3(thickness, from.DistanceTo(to) + .015f, thickness),
            from.Lerp(to, .5f), color, new Basis(side, along, side.Cross(along)));
    }

    private static void Box(SurfaceTool mesh, Vector3 size, Vector3 center, Color color, Basis? basis = null)
    {
        Vector3 At(int corner) => center + (basis ?? Basis.Identity) * new Vector3(
            ((corner & 1) == 0 ? -.5f : .5f) * size.X, ((corner & 2) == 0 ? -.5f : .5f) * size.Y,
            ((corner & 4) == 0 ? -.5f : .5f) * size.Z);
        ReadOnlySpan<int> faces = [0, 2, 3, 1, 4, 5, 7, 6, 0, 4, 6, 2, 1, 3, 7, 5, 0, 1, 5, 4, 2, 6, 7, 3];
        for (int i = 0; i < faces.Length; i += 4)
        {
            var a = At(faces[i]); var b = At(faces[i + 1]); var c = At(faces[i + 2]); var d = At(faces[i + 3]);
            Art.Triangle(mesh, a, c, b, color);
            Art.Triangle(mesh, a, d, c, color);
        }
    }
}
