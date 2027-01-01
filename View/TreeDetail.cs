using Godot;

namespace Sovereign.View;

internal sealed partial class Landscape
{
    // Shared by every instance of a species. Branches, needles and leaves
    // live in the same batch as the old canopy and follow the same wind.
    private static ArrayMesh Trunk()
    {
        using var s = new SurfaceTool();
        s.Begin(Mesh.PrimitiveType.Triangles);
        var rng = new Random(9105);
        var bark = new Color("#674536");
        void Limb(Vector3 basePoint,Vector3 end,float startRadius,float endRadius,int rings)
        {
            var axis=(end-basePoint).Normalized();
            var right=axis.Cross(Vector3.Forward).Normalized();
            var up=axis.Cross(right);
            Vector3 Radius(int i)
            {
                float a=Mathf.Tau*i/rings;
                return (right*MathF.Cos(a)+up*MathF.Sin(a))*(1+.085f*MathF.Cos(5*a));
            }
            for(int i=0;i<rings;i++)
            {
                var a=Radius(i); var b=Radius(i+1);
                var l=basePoint+a*startRadius;var r=basePoint+b*startRadius;
                var p=end+a*endRadius;var q=end+b*endRadius;
                var shade=bark.Lerp(new("#97725a"),rng.NextSingle()*.67f);
                Art.Triangle(s,l,p,q,shade);
                Art.Triangle(s,l,q,r,shade);
            }
        }
        var foot=new Vector3(0,-.91f,0);
        var joint=new Vector3(-.038f,.06f,.027f);
        Limb(foot,joint,.256f,.143f,13);
        Limb(joint,new(.016f,1.56f,.048f),.15f,.05f,13);
        for(int i=0;i<8;i++)
        {
            float angle=i*2.39996f;
            var dir=new Vector3(MathF.Cos(angle),0,MathF.Sin(angle));
            Limb(foot+Vector3.Up*.55f,foot+dir*(.48f+rng.NextSingle()*.23f),.155f,.047f,6);
            var a=joint+Vector3.Up*(.21f+i*.112f);
            var fork=a+dir*.33f+Vector3.Up*(.32f+rng.NextSingle()*.21f);
            Limb(a,fork,.076f,.045f,6);
            Limb(fork,fork+dir*.34f+Vector3.Up*.40f,.05f,.013f,5);
        }
        s.Index();
        return s.Commit();
    }

    private static ArrayMesh Fir(float radius,float height)
    {
        using var s=new SurfaceTool();
        s.Begin(Mesh.PrimitiveType.Triangles);
        var rng=new Random(1921);
        for(int layer=0;layer<10;layer++)
        {
            float f=layer/10f;
            int n=10-layer/2;
            var core=new Vector3(.039f*MathF.Sin(12*f),height*(f*.935f-.43f),-.043f*f);
            float r=radius*(1-f*.90f);
            for (int k=0;k<n;k++)
            {
                float a=(k+.27f*rng.NextSingle())*Mathf.Tau/n+layer*2.39f;
                var dir=new Vector3(MathF.Cos(a),0,MathF.Sin(a));
                var right=dir.Cross(Vector3.Up);
                var stem=core+Vector3.Up*(height*(.236f-.10f*f));
                var length=r*(.82f+.32f*rng.NextSingle());
                var tip=core+dir*length-Vector3.Up*(.23f*rng.NextSingle()+.05f);
                var mid=core+dir*(length*.53f)+Vector3.Up*.078f;
                var width=right*(r*2.53f/n);
                var tint=Colors.White.Darkened(.42f-.29f*f-rng.NextSingle()*.19f);
                Art.Triangle(s,stem,mid-width,mid+width,tint);
                Art.Triangle(s,mid-width,tip,mid+width,tint);
                for(int j=0;j<5;j++)
                {
                    float u=.15f+j*.164f;
                    var start=stem.Lerp(tip,u)-Vector3.Up*(.089f*MathF.Sin(u*Mathf.Pi));
                    var end=stem.Lerp(tip,u+.194f);
                    for(int sign=-1;sign<=1;sign+=2)
                    {
                        var spur=start+width*sign*(1.61f-1.19f*u)*(.80f+.37f*rng.NextSingle())+
                            dir*length*.16f-Vector3.Up*(.14f+.15f*rng.NextSingle())*(1-f*.48f);
                        var lift=spur.Lerp(start,.42f)+Vector3.Up*.085f+dir*.056f;
                        var light=tint.Lightened(.08f+.12f*rng.NextSingle());
                        Art.Triangle(s,start,lift,spur,light);
                        Art.Triangle(s,spur,lift,end,light.Darkened(.08f));
                        Art.Triangle(s,start,end,lift,tint);
                    }
                }
            }
        }
        s.Index();
        return s.Commit();
    }

    private static void LeafSpray(SurfaceTool s, Vector3 centre, float radius, Color shade,int seed,bool bush)
    {
        // Folded sprays sit on the perimeter, leaving small openings through
        // the crown. A separate random stream preserves the base silhouette.
        var rng=new Random(seed);
        int count=bush ? 15 : 26;
        for(int j=0;j<count;j++)
        {
            float a=j*2.39996f+seed;
            float y=-.58f+1.55f*rng.NextSingle();
            var dir=new Vector3(MathF.Sin(a),0,MathF.Cos(a));
            var radial=dir*MathF.Sqrt(1-y*y)+Vector3.Up*y;
            var at=centre+radial*(radius*(.61f+.32f*rng.NextSingle()));
            var edge=dir.Cross(Vector3.Up)*(.175f*radius);
            var mid=at+radial*radius*.23f+Vector3.Up*(radius*.091f);
            var tip=at+radial*radius*(.35f+.25f*rng.NextSingle())-Vector3.Up*radius*.06f;
            float tone=Math.Clamp(.12f+.12f*y+.18f*rng.NextSingle(),0,.34f);
            var c=shade.Lightened(tone);
            Art.Triangle(s,at,mid+edge,tip,c);
            Art.Triangle(s,tip,mid-edge+Vector3.Up*radius*.092f,at,c.Darkened(.12f));
        }
    }
}
