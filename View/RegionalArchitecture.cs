using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal static partial class Art
{
    // At map scale keep the roof silhouette and installed height in the same
    // three shared batches. Individual trim pieces only appear at close range.
    internal static bool DistantHome(ArchitectureTheme theme, int era, int grade,
        Vector3 ground, Color wall, Color tile, UnitView.Batch blocks, UnitView.Batch gables, UnitView.Batch round)
    {
        if (!Traditions.TryGetValue(theme, out var style)) return false;
        void Part(UnitView.Batch batch, Vector3 size, float y, Color colour) =>
            batch.Put(new Transform3D(Basis.Identity.Scaled(size), ground + Vector3.Up*y),colour);
        if (era is >=1 and <=3)
        {
            Part(blocks,new(2.47f,1.2f,2.47f),.6f,wall.Lerp(Wood,.6f));
            Part(round,new(3.71f,1.4f,3.71f),1.85f,new Color("#bb915c").Lerp(tile,.25f));
            return true;
        }
        if (era>=9)
        {
            float high=(era-7)*1.1f+.43f;
            Part(blocks,new(3.25f,high,2.74f),high*.5f,era>=13?wall.Lerp(Glass,.57f):wall);
            Part(blocks,new(3.47f,.24f,2.93f),high,tile);
            for(int i=0;i<era-7;i++)
                Part(blocks,new(3.31f,.29f,2.81f),.93f+i*1.1f,Glass);
            return true;
        }
        float baseY=grade>=4 ? 3.55f : 2;
        Part(blocks,new(3.35f,baseY,2.8f),baseY*.5f,wall);
        blocks.Put(new Transform3D(Basis.Identity.Scaled(new(.68f,1.45f,.16f)),ground+new Vector3(0,.73f,1.41f)),Dark);
        float h=style.Rise*1.87f;
        switch (style.Form)
        {
            case RoofForm.Terrace or RoofForm.Setbacks or RoofForm.Battlements or RoofForm.Crown or RoofForm.Buttress:
                Part(blocks,new(3.79f,.28f,3.23f),baseY+.14f,tile);
                Part(blocks,new(2.54f,h*.51f,2.05f),baseY+.24f+h*.255f,style.Trim);
                break;
            case RoofForm.Dome or RoofForm.Bulb or RoofForm.Pavilions or RoofForm.Pyramid or RoofForm.Hip:
                Part(blocks,new(3.75f,.13f,3.2f),baseY,tile);
                Part(round,new(3.58f,h,3.08f),baseY+h*.5f,tile);
                break;
            default:
                Part(gables,new(3.8f,h,3.24f),baseY,tile);
                break;
        }
        return true;
    }

    // The main roof, hall lantern and smaller period canopies use the same
    // construction. No roof moves the entrance, flag sockets or building bounds.
    private static void RegionalRoof(Node3D m, Tradition s, float width, float depth, float y,
        Color tile, float limit, float z = 0)
    {
        float w = width + .38f, d = depth + .42f;
        float h = Math.Min(limit, w * .5f * s.Rise);
        var trim = s.Trim;
        var rim = tile.Darkened(.23f);
        var mid = new Vector3(0, y, z);
        void Slab(float x, float b, float up, float thick, Color c) =>
            Box(m, new(w*x, thick, d*b), mid + Vector3.Up*up, c);
        void Spire(float x, float a, float up, float r, float rise)
        {
            var p = mid + new Vector3(x,up,a);
            Cone(m, r, r*.83f, rise*.42f, p + Vector3.Up*(rise*.21f), s.Plaster);
            Cone(m, r*1.32f, .012f, rise*.58f, p + Vector3.Up*(rise*.71f), tile);
            Cone(m, r*.22f, .012f, .24f, p + Vector3.Up*rise, trim);
        }
        Slab(1,1,.012f,.117f,rim);
        switch (s.Form)
        {
            case RoofForm.Gable:
            case RoofForm.Cross:
            case RoofForm.Steps:
                Roof(m,w,d,h,mid,tile);
                if (s.Form == RoofForm.Cross)
                {
                    Roof(m,d*.84f,w+.12f,h*.82f,mid,tile.Lightened(.12f),Mathf.Pi/2);
                    Beam(m,mid+Vector3.Up*h,mid+Vector3.Back*(d*.5f),.125f,trim);
                }
                if (s.Form == RoofForm.Steps)
                {
                    for (int i=0;i<5;i++)
                    {
                        var p=mid+new Vector3(0,h*(i+.54f)/5,d*.5f+.034f);
                        Box(m,new(w*(1-.19f*i),h*.224f,.178f),p,s.Plaster);
                        Box(m,new(w*(1.04f-.19f*i),.067f,.212f),p+Vector3.Up*(h*.105f),trim);
                    }
                    Box(m,new(.16f,.32f,.075f),mid+new Vector3(0,h*.68f,d*.5f+.14f),Dark);
                }
                break;
            case RoofForm.Hip:
            case RoofForm.Horns:
            case RoofForm.Vault:
                ProfileRoof(m,s.Form,w,d,h,mid,tile,trim);
                break;
            case RoofForm.Pagoda:
            case RoofForm.Sweep:
                bool tiers=s.Form==RoofForm.Pagoda;
                SweptRoof(m,w+.18f,d+.2f,h*(tiers?.67f:1),mid,tile);
                if (tiers)
                {
                    Slab(.62f,.60f,h*.44f,h*.39f,s.Plaster);
                    SweptRoof(m,w*.79f,d*.73f,h*.47f,mid+Vector3.Up*(h*.56f),tile.Lightened(.11f));
                }
                float ridge=w*(tiers?.407f:.53f);
                Box(m,new(2*ridge,.107f,.139f),mid+Vector3.Up*h,trim);
                foreach (int sign in new[]{-1,1})
                    Beam(m,mid+new Vector3(sign*ridge,h,0),mid+new Vector3(sign*(ridge+.16f),h+.20f,0),.09f,trim);
                break;
            case RoofForm.Dome:
            case RoofForm.Bulb:
            case RoofForm.Pavilions:
                Slab(.965f,.96f,.127f,.207f,tile.Darkened(.17f));
                float radius=Math.Min(w,d)*(s.Form==RoofForm.Pavilions?.255f:.394f);
                bool bulb=s.Form==RoofForm.Bulb;
                if (bulb) h=Math.Min(limit,h*1.48f);
                float last=bulb?.67f:1;
                for (int i=1; i<=7; i++)
                {
                    float t=i/7f;
                    float r=bulb ? (1-t)*.67f+.59f*Mathf.Sin(Mathf.Pi*Mathf.Pow(t,.75f)) :
                        Mathf.Sqrt(Math.Max(0,1-t*t));
                    var size=new Vector3(radius*last,radius*r,h/7);
                    Part(m,Shape("thatch",size),mid+Vector3.Up*(.21f+h*(i-.5f)/7),tile.Lightened(t*.13f));
                    last=r;
                }
                Cone(m,radius*(bulb?.72f:1.04f),radius*(bulb?.72f:1.04f),.10f,mid+Vector3.Up*.23f,trim);
                Cone(m,.083f,.01f,.34f,mid+Vector3.Up*(h+.33f),Brass);
                if (bulb && width>3.2f)
                    foreach(var sign in new[]{-1,1})
                    {
                        float x=sign*w*.407f;
                        Spire(x,d*.349f,.19f,.295f,h*1.06f);
                        Spire(x,-d*.349f,.19f,.295f,h*1.06f);
                    }
                if (s.Form==RoofForm.Pavilions)
                    foreach(int i in new[]{-1,1})
                    foreach(int j in new[]{-1,1})
                        Spire(i*w*.38f,j*d*.37f,.18f,Math.Min(w,d)*.103f,h*.66f);
                break;
            case RoofForm.Pyramid:
            case RoofForm.Setbacks:
                int steps=s.Form==RoofForm.Pyramid?6:3;
                for(int i=0;i<steps;i++)
                {
                    float t=i/(float)steps;
                    float span=1-.85f*t;
                    Slab(span,span,(i+.5f)*h/steps,h/steps,i%2==0?tile:s.Plaster);
                    Slab(span+.028f,span+.028f,(i+1)*h/steps,.064f,trim);
                }
                if(steps==6) Cone(m,.19f,.052f,.28f,mid+Vector3.Up*(h+.13f),Brass);
                break;
            case RoofForm.Sawtooth:
                for(int i=-1;i<=1;i++)
                {
                    var centre=mid+Vector3.Right*(i*w/3);
                    var slope=new Vector3(w/3,h*.7f,0);
                    float angle=Mathf.Atan2(slope.Y,slope.X);
                    var pose=new Transform3D(new Basis(Vector3.Back,angle),centre+Vector3.Up*(h*.36f));
                    ((BuildingParts)m).Collect(Shape("box",new(slope.Length(),.082f,d)),pose,tile,depth<.5f ? 1 : 5);
                    Box(m,new(.069f,h*.70f,d),centre+slope*.5f,trim);
                    for(int j=-1;j<=1;j++)
                        Beam(m,centre+Vector3.Left*(w/6)+Vector3.Back*(j*d*.45f),centre+Vector3.Left*(w/6)+slope+Vector3.Back*(j*d*.45f),.048f,s.Plaster);
                }
                break;
            default:
                Slab(.96f,.96f,.09f,.15f,tile);
                for(int sign=-1;sign<=1;sign+=2)
                {
                    Box(m,new(w,.23f,.118f),mid+new Vector3(0,.21f,sign*(d*.5f-.07f)),s.Plaster);
                    Box(m,new(.128f,.23f,d),mid+new Vector3(sign*(w*.5f-.07f),.21f,0),s.Plaster);
                    if (s.Form==RoofForm.Terrace) continue;
                    bool point=s.Form!=RoofForm.Battlements;
                    int n=Math.Max(3,(int)(w/.65f));
                    for (int i=0;i<n;i++)
                    {
                        var p=mid+new Vector3((i/(float)(n-1)-.5f)*(w-.33f),.424f,sign*(d*.5f-.11f));
                        if(point) Cone(m,.16f,.034f,.31f,p,trim);
                        else Box(m,new(.32f,.299f,.236f),p,s.Plaster);
                    }
                    foreach(int side in new[]{-1,1})
                    {
                        var corner=mid+new Vector3(sign*w*.424f,0,side*d*.414f);
                        Box(m,new(.42f,h*.66f,.42f),corner+Vector3.Up*(h*.33f),s.Plaster);
                        Cone(m,.31f,point?.065f:.31f,h*.30f,corner+Vector3.Up*(h*.796f),tile);
                    }
                }
                if (s.Form==RoofForm.Buttress)
                    for(int k=-1;k<=1;k++)
                    {
                        var p = mid + new Vector3(k*w*.33f,0,d*.41f);
                        Cone(m,.26f,.088f,h*.86f,p+Vector3.Up*(h*.43f),s.Plaster);
                        Cone(m,.092f,.028f,.32f,p+Vector3.Up*(h*.89f),trim);
                    }
                if (s.Form==RoofForm.Terrace)
                {
                    Slab(.55f,.62f,h*.30f+.13f,h*.60f,s.Plaster);
                    Slab(.61f,.65f,h*.60f+.16f,.11f,trim);
                }
                break;
        }
    }

    // Cross sections from front to back give a vault, a hipped ridge or
    // two upswept horns. Cache the indexed surface across all colours.
    private static void ProfileRoof(Node3D m, RoofForm form, float w,float d,float h,Vector3 at,Color tile,Color trim)
    {
        var key=(form.ToString(),new Vector3(w,h,d));
        Vector3 PointAt(float x,float z)
        {
            float height=form switch
            {
                RoofForm.Hip=>Math.Min(1-Math.Abs(x),1-Math.Abs(z)),
                RoofForm.Horns=>(1-Math.Abs(z))*(.46f+.69f*x*x)+.34f*x*x*Math.Abs(z),
                _=>Mathf.Sqrt(Math.Max(0,1-x*x))
            };
            return new(x*w*.5f,h*height,z*d*.5f);
        }
        if(!Shapes.TryGetValue(key,out var mesh))
        {
            using var surf=new SurfaceTool();
            surf.Begin(Mesh.PrimitiveType.Triangles);
            void Face(Vector3 a,Vector3 b,Vector3 c)
            {
                if((a-b).Cross(c-b).LengthSquared()<.0000001f)return;
                Triangle(surf,a,b,c,Colors.White);
            }
            for(int i=-6;i<6;i++)
            {
                float x=i/6f, next=(i+1)/6f;
                for(int j=-6;j<6;j++)
                {
                    float z=j/6f, end=(j+1)/6f;
                    var a=PointAt(x,z);var b=PointAt(next,z);var c=PointAt(next,end);var e=PointAt(x,end);
                    if((i<0)==(j<0)){Face(a,b,c);Face(c,e,a);}
                    else {Face(e,a,b);Face(b,c,e);}
                }
                for(int side=-1;side<=1;side+=2)
                {
                    void Close(Vector3 a,Vector3 b)
                    {
                        var foot=new Vector3(a.X,0,a.Z);var other=new Vector3(b.X,0,b.Z);
                        Face(foot,b,a);Face(foot,other,b);
                        Face(foot,a,b);Face(foot,b,other);
                    }
                    Close(PointAt(x,side),PointAt(next,side));
                    Close(PointAt(side,x),PointAt(side,next));
                }
            }
            surf.Index();
            Shapes[key]=mesh=surf.Commit();
        }
        ((BuildingParts)m).Collect(mesh,new Transform3D(Basis.Identity,at),tile,2);
        for(int side=-1;side<=1;side+=2)
        {
            if(form==RoofForm.Hip)
                for(int end=-1;end<=1;end+=2)
                    Beam(m,at+PointAt(side,end),at+PointAt(0,0),.092f,trim);
            else for(int i=-6;i<6;i++)
            {
                Vector3 A(float x)=>at+(form==RoofForm.Vault?PointAt(x,side):PointAt(x,0));
                if (form==RoofForm.Vault||side==1) Beam(m,A(i/6f),A((i+1)/6f),.078f,trim);
            }
        }
    }

    // Keep all decoration outside the central door. The same normalized
    // bays fit a short watch gallery, a house and the flanks of a civic hall.
    private static void RegionalFront(Node3D m, Tradition s, float w, float d, float floor,
        float eaves, Color wall, Color tile, bool hall)
    {
        Color trim=s.Trim;
        float z=d*.5f+.19f, h=eaves-floor;
        float bay=Math.Min(w*.212f,1.51f), r=bay*.5f;
        for(int side=-1;side<=1;side+=2)
        {
            float x=side*w*(hall?.353f:.329f);
            Vector3 P(float shift,float up,float outwards=0)=>new(x+shift,floor+h*up,z+outwards);
            void Post(float offset,float height,float thick,Color colour) =>
                Box(m,new(thick,h*height,thick),P(offset,height*.5f),colour);
            void Stripe(float up,float breadth,Color paint) =>
                Box(m,new(breadth,.081f,.135f),P(0,up),paint);
            switch(s.Detail)
            {
                case Front.Braces:
                    Post(-r,1,.121f,trim);Post(r,1,.121f,trim);
                    for(int j=0;j<2;j++)
                    {
                        Beam(m,P(-r,j*.5f),P(r,(j+1)*.5f),.107f,trim);
                        Beam(m,P(r,j*.5f),P(-r,(j+1)*.5f),.107f,trim);
                    }
                    Stripe(.50f,bay,trim);
                    break;
                case Front.Lancets:
                case Front.Arcade:
                    float spring=s.Detail==Front.Arcade?.66f:.52f;
                    Post(-r,spring,.157f,trim); Post(r,spring,.157f,trim);
                    Vector3 Arch(float t)
                    {
                        float lift=s.Detail==Front.Arcade?Mathf.Sin(t*Mathf.Pi):1-Math.Abs(2*t-1);
                        return P(-r*Mathf.Cos(t*Mathf.Pi),spring+(.94f-spring)*lift);
                    }
                    for(int j=0;j<8;j++)Beam(m,Arch(j/8f),Arch((j+1)/8f),.15f,trim);
                    Box(m,new(.19f,.16f,.22f),P(0,.94f),wall.Lightened(.2f));
                    if (s.Detail==Front.Lancets)
                        Box(m,new(.069f,h*.61f,.094f),P(0,.45f),trim);
                    break;
                case Front.Balcony:
                case Front.Planters:
                    Box(m,new(bay+.32f,.16f,.63f),P(0,.39f,.13f),trim);
                    for(int i=-2;i<=2;i++)
                    {
                        float offset=i*bay*.236f;
                        if(s.Detail==Front.Balcony)
                            Box(m,new(.066f,h*.25f,.084f),P(offset,.525f,.406f),trim);
                        else
                        {
                            Cone(m,.137f,.17f,.213f,P(offset,.39f,.21f),new("#9e6040"));
                            Cone(m,.184f,.059f,.35f+.14f*(i&1),P(offset,.39f,.21f)+Vector3.Up*.234f,
                                new Color("#467243").Lightened(.082f*(i+2)));
                        }
                    }
                    if(s.Detail==Front.Balcony)Box(m,new(bay+.26f,.077f,.117f),P(0,.66f,.406f),trim);
                    break;
                case Front.Bay:
                case Front.Screen:
                    float projection=s.Detail==Front.Bay?.384f:.136f;
                    Box(m,new(bay,h*.51f,projection),P(0,.62f),Glass);
                    for(int i=-2;i<=2;i++)
                        Box(m,new(.054f,h*.53f,.075f),P(i*bay*.23f,.62f,projection*.5f),trim);
                    for(int i=0;i<=3;i++)
                        Box(m,new(bay+.087f,.054f,.081f),P(0,.36f+i*.17f,projection*.5f),trim);
                    if(s.Detail==Front.Bay) Roof(m,bay+.21f,.57f,.29f,P(0,.88f),tile);
                    break;
                case Front.Logs:
                case Front.Pegs:
                    for(int j=1;j<=5;j++)
                    {
                        float up=j*.169f;
                        if(s.Detail==Front.Logs)
                            Box(m,new(.214f,.148f,d+.52f),new(side*(w*.5f-.082f),floor+up*h,0),trim);
                        else for(int k=-1;k<=1;k++)
                            Box(m,new(.112f,.112f,.48f),P(k*r,up),trim);
                    }
                    if(s.Detail==Front.Pegs) Post(0,1.11f,.243f,wall.Darkened(.09f));
                    break;
                case Front.Bands:
                    for(int j=0;j<4;j++)
                        Stripe(.15f+j*.252f,bay+.135f,trim);
                    Post(side*r,1,.112f,trim);
                    break;
                case Front.Shutters:
                    Box(m,new(bay*.52f,h*.42f,.145f),P(0,.602f),Glass);
                    foreach(int j in new[]{-1,1})
                    {
                        Box(m,new(bay*.28f,h*.471f,.124f),P(r*j*.86f,.6f),trim);
                        for(int k=-2;k<=2;k++)
                            Box(m,new(bay*.26f,.043f,.049f),P(r*j*.86f,.6f+k*.077f,.079f),trim.Lightened(.23f));
                    }
                    break;
                case Front.Turrets:
                    float radius=Math.Min(.418f,w*.088f);
                    var centre=new Vector3(w*side*.467f,floor,z-.14f);
                    Cone(m,radius,radius*.9f,h*1.13f,centre+Vector3.Up*h*.565f,wall);
                    Cone(m,radius*1.24f,radius*.93f,.17f,centre+Vector3.Up*h*1.13f,trim);
                    Cone(m,radius*1.29f,.053f,radius*2.4f,centre+Vector3.Up*(h*1.13f+radius*1.2f),tile);
                    break;
                case Front.Thatch:
                    Post(side*r,1,.162f,trim);
                    for(int j=-3;j<=3;j++)
                        Beam(m,P(j*r*.37f,1,-.106f),P(j*r*.37f,.86f+(j&1)*.026f,.28f),.154f,tile.Lightened(.16f));
                    break;
                case Front.Fluting:
                    for(int j=-2;j<=2;j++)
                        Post(j*r*.436f,1.08f-.092f*Math.Abs(j),.119f,(j&1)==0?trim:wall.Lightened(.23f));
                    break;
                case Front.Finials:
                    Post(side*r,1,.164f,trim);
                    var tip=P(side*r,1);
                    Beam(m,tip,tip+new Vector3(side*.31f,.29f,0),.108f,trim);
                    Cone(m,.122f,.01f,.58f,tip+new Vector3(side*.31f,.56f,0),trim);
                    break;
                case Front.Buttresses:
                    for (int j=0;j<3;j++)
                        Box(m,new(.206f+.20f*(2-j),h*.33f,.27f+.117f*(2-j)),P(0,(j+.5f)/3),trim);
                    break;
                case Front.Ribbon:
                    for(int i=-1;i<=1;i++)
                    {
                        float at=.56f+.178f*i;
                        Box(m,new(bay+.22f,h*.127f,.075f),P(0,at),Glass);
                        Box(m,new(.12f,h*.127f,d*.90f),new(side*w*.5f,floor+at*h,0),Glass);
                    }
                    Stripe(.84f,bay+.39f,trim);
                    break;
            }
        }
    }

    private static void RegionalPeriod(BuildingParts model, Tradition s, BuildingKind kind, int era, Color wall, Color tile)
    {
        bool hall = kind==BuildingKind.TownHall;
        if(!hall && kind!=BuildingKind.House)return;
        if(era<=3)
        {
            // The timber entrance echoes the tradition while the main roof
            // retains its bound thatch and the hall keeps its fire pit.
            float radius=hall?2.78f:1.56f;
            float y=.838f*radius;
            float z=radius+.25f;
            RegionalRoof(model,s,radius*.84f,.43f,y,tile.Lerp(Wood,.33f),.50f,z);
            for(int side=-1;side<=1;side+=2)
            {
                float x=side*radius*.39f;
                Box(model,new(.135f,y,.14f),new(x,y*.5f,z+.064f),s.Trim);
                Box(model,new(.205f,.121f,.19f),new(x,y*.81f,z+.064f),tile);
            }
        }
        else if(era>=9)
        {
            int floors=era-7+(hall?1:0);
            float w=hall?7.1f:3.25f, d=hall?4.95f:2.74f;
            // Place the canopy above the public entrance, clear of rooftop
            // collectors, antennas, the flag and the upper floor setbacks.
            float entrance=hall?2.12f:1.65f;
            RegionalRoof(model,s,hall?3.88f:1.58f,hall?1.25f:.68f,entrance,tile,.87f,d*.5f+(hall?.58f:.34f));
            float upper=era>=14? w*.74f:w;
            float top=floors*1.1f+.39f;
            RegionalFront(model,s,upper,d,top-1.92f,top,wall,tile,hall);
        }
    }
}
