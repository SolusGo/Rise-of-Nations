using Godot;

namespace Sovereign.View;

// Shared close-up details. Straps and trim follow the bone that carries their load.
internal static partial class UnitModels
{
    public static Mesh Plume() => Mesh(s =>
    {
        Shell(s,8,[new(.116f,.034f,.037f,.012f),new(.166f,.025f,.031f,.012f)],Brass,crown:true);
        // A swept horsehair crest, split into fine tips at the trailing edge.
        for (int d=-1;d<=1;d+=2)
        {
            Patch(s,7,3,(i,j)=>
            {
                float t=(d>0?i:7-i)/7f;
                float tail=t*t;
                float arch=MathF.Sin(Mathf.Pi*t);
                var p=new Vector3(d*(j==1?.039f:.014f)*(.7f+.33f*arch-.52f*tail),
                    .151f+.116f*arch-.077f*tail+j*(.011f+.033f*arch+.013f*tail),
                    .028f-.31f*t+.015f*j*MathF.Cos(t*Mathf.Pi));
                return new(p,Colors.White.Darkened((2-j)*.121f+.08f*(i%2)));
            });
        }
    });

    public static Mesh FieldBag() => Mesh(s =>
    {
        Tape(s,[new(.219f,-.196f,.09f),new(.107f,-.052f,.16f),new(-.043f,.141f,.195f),
            new(-.141f,.297f,.148f),new(-.178f,.372f,.069f)],.051f,Leather,Vector3.Back);
        Tape(s,[new(.22f,-.173f,-.074f),new(.064f,.021f,-.166f),new(-.121f,.284f,-.139f),
            new(-.178f,.361f,-.068f),new(-.178f,.372f,.069f)],.051f,Leather,Vector3.Forward);
        Stud(s,new(-.048f,.143f,.203f),Vector3.Back,.024f,Brass);
        Shell(s,8,[new(-.32f,.052f,.078f,.013f,.224f,.59f),new(-.29f,.078f,.123f,.012f,.235f),
            new(-.154f,.076f,.117f,.01f,.231f,.82f)],Leather,crown:true,baseCap:true);
        Shell(s,8,[new(-.213f,.082f,.125f,.013f,.234f,.86f),new(-.16f,.082f,.123f,.012f,.231f),
            new(-.138f,.059f,.106f,.011f,.227f)],Leather.Lightened(.14f),crown:true);
        Stud(s,new(.315f,-.205f,.015f),Vector3.Right,.022f,Brass);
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

    public static Mesh ScoutRoll() => Mesh(s =>
    {
        Vector3 Across(Vector3 p,float a,int j) => new(p.Y,.196f-p.X,-.256f+p.Z);
        Shell(s,12,[new(-.288f,.071f,.071f,Value:.66f),new(-.26f,.089f,.089f),
            new(-.174f,.083f,.084f),new(0,.093f,.092f),new(.174f,.084f,.085f),
            new(.26f,.091f,.091f),new(.285f,.074f,.074f,Value:.73f)],Canvas,Across,true,true);
        foreach(int sign in new[]{-1,1})
            Shell(s,12,[new(sign*.176f-.019f,.093f,.093f),new(sign*.176f+.019f,.093f,.093f)],Leather,Across);
    });

    public static Mesh HonourSash() => Mesh(s =>
    {
        // Layered gorget with a raised clasp below the throat.
        Shell(s,12,[new(.267f,.246f,.185f,Value:.76f),new(.292f,.251f,.183f),
            new(.354f,.208f,.137f),new(.398f,.107f,.101f)],Brass);
        Shell(s,12,[new(.302f,.25f,.183f),new(.343f,.225f,.152f)],Leather.Darkened(.21f));
        Stud(s,new(0,.279f,.193f),Vector3.Back,.058f,Brass);
        Stud(s,new(0,.28f,.212f),Vector3.Back,.034f,new Color("#9c3926"));
        for(int d=-1;d<=1;d+=2)
            Tape(s,[new(d*.063f,.127f,.181f),new(d*.035f,.218f,.198f),new(0,.276f,.195f)],
                .034f,Brass,Vector3.Back);
    });
}
