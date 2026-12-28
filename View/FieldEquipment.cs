using Godot;

namespace Sovereign.View;

// Shared close-up details. Straps and trim follow the bone that carries their load.
internal static partial class UnitModels
{
    public static Mesh Plume() => Mesh(mesh =>
    {
        // Swept feather profile with a ridge down the centre.
        Vector3[] spine = [new(0,.24f,.08f),new(0,.316f,.01f),new(0,.33f,-.11f),
            new(0,.264f,-.23f),new(0,.12f,-.306f)];
        Vector3[] edge = [new(0,.254f,.103f),new(0,.409f,.073f),new(0,.457f,-.107f),
            new(0,.371f,-.267f),new(0,.12f,-.306f)];
        Bar(mesh, spine[0], spine[1], .058f, new Color("#ffda99"));
        for (int i=1; i<spine.Length; i++)
        foreach (int side in new[] {-1,1})
        {
            Vector3 offset = new(.033f*side,0,0);
            Vector3 a=spine[i-1]+offset, b=spine[i]+offset;
            var shade = Colors.White.Darkened(i%2==0 ? .08f : .22f);
            TwoSided(mesh,a,edge[i-1],edge[i],Colors.White);
            if (i<spine.Length-1) TwoSided(mesh,a,edge[i],b,shade);
        }
    });

    public static Mesh FieldBag() => Mesh(mesh =>
    {
        Bar(mesh,new(-.214f,.352f,.114f),new(-.042f,.14f,.234f),.058f,Leather);
        Bar(mesh,new(-.042f,.14f,.234f),new(.255f,-.19f,.096f),.057f,Leather);
        Bar(mesh,new(-.214f,.352f,.114f),new(-.179f,.35f,-.135f),.058f,Leather);
        Bar(mesh,new(-.179f,.35f,-.135f),new(.056f,.055f,-.202f),.057f,Leather);
        Bar(mesh,new(.056f,.055f,-.202f),new(.255f,-.19f,-.053f),.057f,Leather);
        Box(mesh,new(.072f,.055f,.032f),new(-.046f,.144f,.259f),Brass,new Basis(Vector3.Back,.71f));
        Box(mesh,new(.179f,.23f,.268f),new(.26f,-.243f,.036f),Leather.Darkened(.18f));
        Box(mesh,new(.18f,.108f,.28f),new(.28f,-.18f,.036f),Leather.Lightened(.18f));
        Box(mesh,new(.04f,.097f,.064f),new(.365f,-.218f,.036f),Brass);
    });

    public static Mesh CartridgeBelt() => Mesh(mesh =>
    {
        for (int i=0;i<6;i++)
        {
            Vector3 pos = new(.163f-i*.061f,.304f-i*.092f,.224f-.014f*Math.Abs(i-2));
            Box(mesh,new(.151f,.11f,.045f),pos,Leather,new Basis(Vector3.Back,-.59f));
            Box(mesh,new(.044f,.127f,.042f),pos+new Vector3(0,0,.041f),Brass,new Basis(Vector3.Back,-.59f));
        }
    });

    public static Mesh ScoutRoll() => Mesh(mesh =>
    {
        Vector3 centre = new(0,.21f,-.298f);
        for(int i=0;i<10;i++)
        {
            float a=Mathf.Tau*i/10;
            Vector3 delta=new(0,Mathf.Cos(a),Mathf.Sin(a));
            Basis basis=new(Vector3.Right,a);
            Box(mesh,new(.58f,.048f,.085f),centre+delta*.088f,Canvas,basis);
            foreach(int sign in new[]{-1,1})
                Box(mesh,new(.048f,.035f,.084f),centre+delta*.103f+Vector3.Right*(sign*.174f),Leather,basis);
        }
        Box(mesh,new(.596f,.132f,.132f),centre,Canvas.Darkened(.21f));
    });

    public static Mesh HonourSash() => Mesh(mesh =>
    {
        Loft(mesh,[(.237f,.311f,.217f),(.269f,.335f,.235f),(.368f,.268f,.193f),(.41f,.196f,.175f)],Brass);
        Loft(mesh,[(.273f,.338f,.237f),(.341f,.301f,.219f)],Leather.Darkened(.28f));
        Box(mesh,new(.108f,.108f,.043f),new(0,.297f,.229f),Brass,new Basis(Vector3.Back,Mathf.Pi/4));
        Box(mesh,new(.067f,.067f,.03f),new(0,.297f,.255f),new Color("#9c3926"),new Basis(Vector3.Back,Mathf.Pi/4));
        for (int i=-1;i<=1;i++)
            Bar(mesh,new(.013f*i,.242f,.232f),new(.1f*i,.08f,.216f),.024f,Brass);
    });
}
