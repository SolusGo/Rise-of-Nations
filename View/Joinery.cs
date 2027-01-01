using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal static partial class Art
{
    // Measurements follow the original Timeless facades. Period buildings have
    // different openings and carry their own details. This work runs once per
    // visible design and goes into the existing opaque surface.
    internal static void Joinery(BuildingParts model, StructureKey design)
    {
        void Vine(Vector3 anchor, float width, float drop, int variation)
        {
            var spray = Shape("trailing",new(width,drop,variation));
            model.Collect(spray,new Transform3D(Basis.Identity,anchor),Colors.White,8);
        }
        void Barrel(Vector3 p) => model.Collect(Shape("cooperage",Vector3.One),p,Colors.White,0);
        void Entry(float face)
        {
            for (int board = -2; board <= 2; board++)
                Box(model,new(.1f,1.124f,.034f),new(.18f+board*.11f,.672f,face+.144f),
                    Wood.Lightened(.083f+.073f*(board*board%3)));
            for (int side = -1; side <= 1; side+=2)
            {
                var strap = new Vector3(.102f,.681f+side*.36f,face+.171f);
                Box(model,new(.425f,.054f,.026f),strap,Dark);
                for (int k=-1; k<=1; k++)
                    Box(model,new(.021f,.022f,.023f),strap+new Vector3(k*.167f,0,.018f),Brass);
            }
            Box(model,new(.065f,.17f,.033f),new(.354f,.694f,face+.174f),Dark);
            Box(model,new(.074f,.076f,.056f),new(.354f,.736f,face+.2f),Brass);
        }
        void Crate(Vector3 c)
        {
            Color honey = new("#b67a46");
            for (int j=-2; j<=2; j++)
            {
                Color board = honey.Darkened(.034f*((j+4)*2%5));
                Box(model,new(.648f,.112f,.032f),c+new Vector3(0,j*.123f,.372f),board);
                Box(model,new(.034f,.112f,.654f),c+new Vector3(.357f,j*.123f,0),board);
                Box(model,new(.646f,.029f,.127f),c+new Vector3(0,.355f,j*.135f),board);
            }
            foreach (int side in new[] {-1,1})
            {
                Box(model,new(.085f,.692f,.076f),c+new Vector3(.306f*side,0,.399f),Oak);
                Box(model,new(.549f,.068f,.062f),c+new Vector3(0,.311f*side,.397f),Oak);
                Box(model,new(.054f,.695f,.074f),c+new Vector3(.377f,0,.308f*side),Oak);
            }
            Beam(model,c+new Vector3(-.245f,-.261f,.407f),c+new Vector3(.245f,.261f,.407f),.061f,Wood);
            Beam(model,c+new Vector3(.384f,-.26f,.265f),c+new Vector3(.384f,.26f,-.265f),.055f,Wood);
        }
        switch (design.Kind)
        {
            case BuildingKind.House:
                float h = design.Level >= 4 ? 3.55f : 2;
                Entry(1.4f);
                Barrel(new(1.08f,0,1.78f));
                // Lapped shutters, ends of the floor joists and a clay flue.
                foreach (int sign in new[] { -1, 1 })
                {
                    for (int n=-2; n<=2; n++)
                    {
                        Box(model,new(.182f,.052f,.052f),new(-.88f+sign*.462f,1.13f+n*.102f,1.596f),
                            new Color("#56857b"),sign*.18f);
                        Box(model,new(.136f,.113f,.222f),new(n*.66f,h-.123f,sign*1.528f),Oak);
                    }
                }
                var chimney = new Vector3(.94f,h+1.25f,-.50f);
                Cone(model,.189f,.135f,.31f,chimney+Vector3.Up*.14f,new Color("#965137"));
                Cone(model,.171f,.166f,.077f,chimney+Vector3.Up*.295f,new Color("#c58252"));
                Cone(model,.117f,.117f,.022f,chimney+Vector3.Up*.331f,Dark);
                Vine(new(1.10f,h-.069f,1.56f),.85f,Math.Min(h-.52f,1.42f),1);
                break;
            case BuildingKind.Warehouse:
                Entry(1.8f);
                Barrel(new(1.52f,0,2.24f));
                Barrel(new(.85f,0,2.35f));
                for(int i=0;i<3;i++)
                    Crate(new(i%2*.74f-1.64f,.39f+i/2*.71f,2.22f));
                Vine(new(-1.55f,2.52f,1.89f),1.02f,1.06f,2);
                break;
            case BuildingKind.Farmhouse:
                Barrel(new(1.31f,0,2.28f));
                break;
            case BuildingKind.TownHall:
                foreach(int sign in new[]{-1,1})
                {
                    Vine(new(sign*3.29f,3.52f,2.68f),.72f,2.5f,sign+4);
                    for (int j=0;j<4;j++)
                        Box(model,new(.39f,.18f,.32f),new(sign*3.66f,.68f+j*.79f,2.46f),Linen.Darkened(.16f));
                    var bottom = new Vector3(sign*1.64f,.39f,3.97f);
                    var top = new Vector3(sign*1.64f,.9f,3.38f);
                    Box(model,new(.185f,.54f,.19f),bottom,Stone);
                    Box(model,new(.24f,.074f,.24f),bottom+Vector3.Up*.294f,Linen);
                    Beam(model,bottom+Vector3.Up*.31f,top,.087f,Oak);
                }
                break;
            case BuildingKind.Marketplace:
                for(int booth=-1;booth<=1;booth++)
                {
                    float x=booth*1.52f;
                    for(int n=0;n<5;n++)
                        Box(model,new(.991f,.133f,.044f),new(x,.376f+.147f*n,1.278f),
                            Wood.Lightened(.14f+.057f*((2*n+booth+3)%3)));
                    foreach(int side in new[] {-1,1})
                    {
                        Box(model,new(.067f,.787f,.06f),new(x+side*.44f,.67f,1.32f),Oak);
                        Beam(model,new(x+side*.598f,1.72f,1.18f),new(x+side*.322f,2.131f,1.18f),.057f,Wood);
                    }
                    Box(model,new(.443f,.234f,.054f),new(x,.85f,1.375f),Oak);
                    Box(model,new(.388f,.18f,.035f),new(x,.85f,1.409f),Linen);
                    // A grain, apple or herb mark on the price board.
                    for (int k=-1;k<=1;k++)
                        Beam(model,new(x,.786f,1.438f),new(x+.087f*k,.906f-.038f*Math.Abs(k),1.438f),
                            .025f,booth==1 ? new("#376138") : new("#944321"));
                }
                break;
        }
    }

    private static ArrayMesh Cooperage()
    {
        using var s = new SurfaceTool();
        s.Begin(Mesh.PrimitiveType.Triangles);
        const int count = 18;
        for (int i=0; i<count; i++)
        {
            float a = Mathf.Tau*i/count;
            Vector3 Rim(float angle) => new(MathF.Cos(angle),0,MathF.Sin(angle));
            var x=Rim(a+.008f); var y=Rim(a+Mathf.Tau/count-.008f);
            var staves = new Color("#ba7543").Darkened(.049f*(i*3%5));
            for (int j=0; j<2; j++)
            {
                float low = j*.43f, high=low+.43f;
                float r = j==0 ? .328f : .38f, top = j==0 ? .38f : .328f;
                Panel(s,x*r+Vector3.Up*low,y*r+Vector3.Up*low,y*top+Vector3.Up*high,x*top+Vector3.Up*high,x,staves);
            }
            foreach(float center in new[]{.14f,.675f})
            {
                float r=.363f;
                var p=Vector3.Up*center; var q=p+Vector3.Up*.064f;
                Panel(s,p+x*r,p+y*r,q+y*r,q+x*r,x,new("#353238"));
            }
        }
        for(int i=-3;i<=3;i++)
        {
            float z=i*.084f, x=MathF.Sqrt(.097f-z*z);
            Panel(s,new(-x,.88f,z-.039f),new(x,.88f,z-.039f),new(x,.88f,z+.039f),
                new(-x,.88f,z+.039f),Vector3.Up,new Color("#af7143").Darkened(Math.Abs(i)*.04f));
        }
        s.Index();
        return s.Commit();
    }

    private static ArrayMesh TrailingLeaves(Vector3 span)
    {
        using var s = new SurfaceTool();
        s.Begin(Mesh.PrimitiveType.Triangles);
        var rng = new Random(6234 + (int)span.Z);
        for (int j=0;j<7;j++)
        {
            float u=j/6f-.5f;
            float reach=span.Y*(.21f+.79f*rng.NextSingle());
            Vector3 a=new(u*span.X,0,.091f*rng.NextSingle());
            int n=Math.Max(3,(int)(reach/.087f));
            for (int k=0;k<n;k++)
            {
                var b=a+new Vector3((rng.NextSingle()-.5f)*.109f,-reach/n,(.5f-rng.NextSingle())*.024f);
                var bark=new Color("#665035");
                Panel(s,a,a+Vector3.Right*.014f,b+Vector3.Right*.014f,b,Vector3.Back,bark);
                var outward=new Vector3(k%2==0?1:-1,-.84f,.41f+rng.NextSingle()*.41f);
                var side=new Vector3(-outward.Y,outward.X,.02f);
                float radius=.042f+.061f*rng.NextSingle();
                var tip=a+outward*radius*1.53f;
                var middle=a.Lerp(tip,.42f)+Vector3.Back*.037f;
                Color green=new Color("#2d4b28").Lerp(new Color("#8ca746"),rng.NextSingle());
                Facing(s,a,a+side*radius,middle,Vector3.Back,green);
                Facing(s,tip,middle,a+side*radius,Vector3.Back,green);
                Facing(s,a,middle,a-side*radius,Vector3.Back,green.Lightened(.083f));
                Facing(s,tip,a-side*radius,middle,Vector3.Back,green.Lightened(.083f));
                a=b;
            }
        }
        s.Index();
        return s.Commit();
    }
}
