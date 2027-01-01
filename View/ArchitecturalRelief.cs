using Godot;

namespace Sovereign.View;

internal static partial class Art
{
    internal static Mesh ClosePart(Mesh shape, ref int finish)
    {
        if (finish == 7) return Shape("sailcloth-close", Vector3.One);
        if (shape is SphereMesh fruit && fruit.Radius < .15f)
            return Shape("fruit-close", new(fruit.Radius, fruit.Height, 0));
        if (shape is BoxMesh box)
        {
            Vector3 s = box.Size;
            if (Math.Min(s.X, Math.Min(s.Y, s.Z)) >= .09f && s.LengthSquared() > .52f)
                return Shape("dressed", s);
        }
        if (shape is CylinderMesh c)
        {
            var size = new Vector3(c.BottomRadius, c.TopRadius, c.Height);
            if (finish == 4) return Shape("reed", size);
            if (c.RadialSegments == 7 && Math.Max(c.TopRadius, c.BottomRadius) > .095f)
                return Shape("turned", size);
        }
        if (finish == 2 && shape is ArrayMesh)
        {
            Vector3 size = shape.GetAabb().Size;
            // Regional roofs include swept hips. Only replace straight gables.
            if (size.X > .9f && size.Y > .19f && size.Z > .42f &&
                Shapes.TryGetValue(("roof", size), out var gable) && gable == shape)
            {
                finish = 6;
                return Shape("pantiles", size);
            }
        }
        return shape;
    }

    // Godot uses clockwise front faces. Keep the winding consistent for both
    // halves of each pitched roof, corner returns and rotated timber frames.
    private static void Facing(SurfaceTool s, Vector3 a, Vector3 b, Vector3 c, Vector3 outwards, Color tint)
    {
        if ((c-a).Cross(b-a).Dot(outwards) < 0) (b,c) = (c,b);
        Triangle(s,a,b,c,tint);
    }

    private static void Panel(SurfaceTool s, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n, Color tint)
    {
        Facing(s,a,b,c,n,tint);
        Facing(s,a,c,d,n,tint);
    }

    // Shallow chamfers catch the sun along sills, beams, risers and cornerstones.
    private static ArrayMesh DressedBlock(Vector3 size)
    {
        using var s = new SurfaceTool();
        s.Begin(Mesh.PrimitiveType.Triangles);
        Vector3 half = size*.5f;
        float radius = Math.Min(.045f, .24f*Math.Min(half.X,Math.Min(half.Y,half.Z)));
        Vector3 inner = half - Vector3.One*radius;
        Vector3 Axis(int i) => i%3==0 ? Vector3.Right : i%3==1 ? Vector3.Up : Vector3.Back;
        for (int i=0;i<3;i++)
        {
            var u=Axis(i);
            var v=Axis(i+1);
            var w=Axis(i+2);
            for (int j=-1;j<=1;j+=2)
            {
                var n=u*j;
                var centre=n*half;
                var x=v*inner;
                var y=w*inner;
                Panel(s,centre-x-y,centre+x-y,centre+x+y,centre-x+y,n,Colors.White);
                for(int k=-1;k<=1;k+=2)
                {
                    var across=v*k;
                    var join=(n+across)*inner;
                    var a=join+n*radius;
                    var b=join+across*radius;
                    Panel(s,a-y,b-y,b+y,a+y,n+across,Colors.White);
                }
            }
        }
        for(int i=0;i<8;i++)
        {
            Vector3 corner = new((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1);
            var off = inner*corner;
            var bevel = radius*corner;
            Facing(s,off+Vector3.Right*bevel,off+Vector3.Up*bevel,off+Vector3.Back*bevel,corner,Colors.White);
        }
        s.Index();
        return s.Commit();
    }

    private static ArrayMesh Pantiles(Vector3 size)
    {
        using var s = new SurfaceTool();
        s.Begin(Mesh.PrimitiveType.Triangles);
        float w=size.X*.5f, h=size.Y, z=size.Z*.5f;
        float length=MathF.Sqrt(w*w+h*h);
        int rows=Math.Clamp((int)MathF.Round(length/.355f),2,24);
        int count=Math.Clamp((int)MathF.Round(size.Z/.30f),3,42);
        var rng=new Random(9841);
        Color shadow = new("#806658");
        // The crowns share normals across the three existing strips. The
        // concealed heads and the exposed rolled edges take different tints.
        void TileFace(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n0, Vector3 n1,
            Color clay, bool reverse)
        {
            var foot = clay.SrgbToLinear();
            var head = foot.Darkened(.39f);
            void Add(Vector3 p, Vector3 normal, Color colour)
            {
                s.SetNormal(normal);
                s.SetColor(colour);
                s.AddVertex(p);
            }
            Add(a,n0,head);
            Add(reverse?c:b,n1,reverse?foot:head);
            Add(reverse?b:c,n1,reverse?head:foot);
            Add(a,n0,head);
            Add(reverse?d:c,reverse?n0:n1,foot);
            Add(reverse?c:d,reverse?n1:n0,foot);
        }
        for(int sign=-1;sign<=1;sign+=2)
        {
            var peak=new Vector3(0,h,0);
            var eave=new Vector3(sign*w,0,0);
            var slope=(eave-peak).Normalized();
            var normal=new Vector3(sign*h,w,0).Normalized();
            var end=Vector3.Back*z;
            Facing(s,peak+end*sign,new(-w,0,z*sign),new(w,0,z*sign),Vector3.Back*sign,shadow);
            Panel(s,peak-end,peak+end,eave+end,eave-end,normal,shadow);
            // Tie beam, paired braces and a framed louvred attic vent.
            // These faces are part of the same weathered timber surface.
            if (w>1.01f && h>.68f)
            {
                Vector3 face=Vector3.Back*sign;
                var sill=face*(z+.019f);
                float reach=Math.Min(w*.24f,.51f);
                var frame=new Color("#543d32");
                void Timber(Vector3 start, Vector3 finish, float gauge)
                {
                    var side=(finish-start).Normalized().Cross(face)*gauge;
                    var lip=face*.032f;
                    Panel(s,start-side+lip,finish-side+lip,finish+side+lip,start+side+lip,face,frame);
                    Panel(s,start+side,start+side+lip,finish+side+lip,finish+side,side,shadow);
                    Panel(s,start-side,start-side+lip,finish-side+lip,finish-side,-side,shadow);
                }
                Timber(sill-Vector3.Right*w*.97f,sill+Vector3.Right*w*.97f,.053f);
                for(int endSign=-1;endSign<=1;endSign+=2)
                {
                    var across=Vector3.Right*endSign;
                    var foot=sill+across*(reach+.043f);
                    var upright=foot+Vector3.Up*h*(1-(reach+.043f)/w);
                    Timber(foot,upright,.043f);
                    Timber(foot+across*(w*.76f-reach),foot+Vector3.Up*h*.49f,.039f);
                }
                Timber(sill+Vector3.Up*h*.584f,sill+Vector3.Up*h,.043f);
                var head=sill+Vector3.Up*h*.584f;
                Timber(head-Vector3.Right*reach,head+Vector3.Right*reach,.035f);
                for(int slit=0;slit<5;slit++)
                {
                    var p=face*(z+.012f)+Vector3.Up*h*(.22f+slit*.081f);
                    var x=Vector3.Right*reach*(1-slit*.083f);
                    var offset=Vector3.Up*h*.055f+face*.035f;
                    Panel(s,p-x,p+x,p+x+offset,p-x+offset,face,new Color("#513e35"));
                }
            }
            Vector3 Arch(float across) => (normal-slope*.097f+Vector3.Back*across).Normalized();
            var crown = new[] { Arch(-.78f), Arch(-.21f), Arch(.21f), Arch(.78f) };
            for(int row=0;row<rows;row++)
            {
                var first=peak+slope*(length*row/rows);
                var last=peak+slope*(length*(row+1)/rows+.023f);
                for(int k=0;k<count;k++)
                {
                    float from=-z+size.Z*k/count;
                    float jitter=rng.NextSingle();
                    var clay=new Color(.82f+jitter*.17f,.76f+jitter*.24f,.69f+jitter*.30f);
                    var lip=last+slope*(.012f*jitter);
                    Vector3 a=default,b=default;
                    for(int band=0;band<=3;band++)
                    {
                        float arc=band is 1 or 2 ? .049f+.01f*jitter : 0;
                        var across=Vector3.Back*(from+.003f+(size.Z/count-.006f)*band/3);
                        var top=first+across+normal*(.007f+arc);
                        var bottom=lip+across+normal*(.044f+arc);
                        if(band>0)
                        {
                            TileFace(a,top,bottom,b,crown[band-1],crown[band],clay,sign>0);
                            Panel(s,b,bottom,bottom-normal*.042f,b-normal*.042f,slope,clay.Darkened(.31f));
                        }
                        a=top; b=bottom;
                    }
                }
            }
        }
        // Half-round overlapping ridge caps and dark end tiles.
        int caps=Math.Max(2,(int)MathF.Ceiling(size.Z/.46f));
        for(int i=0;i<caps;i++)
        {
            float start=-z-.08f+i*(size.Z+.16f)/caps;
            Vector3 pivot=new(0,h+.022f,start);
            float step=(size.Z+.16f)/caps;
            for(int j=0;j<8;j++)
            {
                Vector3 Radius(int index) => new(MathF.Cos(Mathf.Pi*index/8),MathF.Sin(Mathf.Pi*index/8),0);
                var u=Radius(j); var v=Radius(j+1);
                var a=pivot+u*.154f; var b=pivot+v*.154f;
                var end=pivot+Vector3.Back*(step+.022f);
                var c=end+v*.138f;var d=end+u*.138f;
                Panel(s,a,b,c,d,u+v,Colors.White);
                // The caps overlap. Only the two exposed ends need faces.
                if(i==0) Facing(s,pivot,a,b,Vector3.Forward,shadow);
                if(i==caps-1) Facing(s,end,c,d,Vector3.Back,shadow);
            }
        }
        s.Index();
        return s.Commit();
    }

    private static ArrayMesh ReedCourses(Vector3 size)
    {
        using var s = new SurfaceTool();
        s.Begin(Mesh.PrimitiveType.Triangles);
        var rng = new Random(460);
        int n = Math.Clamp((int)(size.X*36),36,160);
        Vector3 Rim(int i, float radius,float y)
        {
            float a=i*Mathf.Tau/n;
            return new(MathF.Sin(a)*radius,y,MathF.Cos(a)*radius);
        }
        for(int i=0;i<n;i++)
        {
            float y=size.Z*.5f;
            var a=Rim(i,size.X,-y); var b=Rim(i+1,size.X,-y);
            var c=Rim(i+1,size.Y,y); var d=Rim(i,size.Y,y);
            var nrm=Rim(i,1,.75f);
            Panel(s,a,b,c,d,nrm,Colors.White);
            Facing(s,new(0,-y,0),a,b,Vector3.Down,new Color("#99755a"));
            Facing(s,new(0,y,0),c,d,Vector3.Up,Colors.White);
            var tip=a.Lerp(b,.55f)+Rim(i,.051f,-.038f-rng.NextSingle()*.078f);
            var fold=c.Lerp(d,.55f)+Rim(i,.027f,0);
            var straw=Colors.White.Darkened(rng.NextSingle()*.17f);
            Panel(s,a,tip,fold,d,nrm,straw);
            Panel(s,tip,b,c,fold,nrm,straw.Darkened(.09f));
            Facing(s,a,b,tip,Vector3.Down,new Color("#a48567"));
        }
        s.Index();
        return s.Commit();
    }
}
