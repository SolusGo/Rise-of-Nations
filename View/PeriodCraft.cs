using Godot;

namespace Sovereign.View;

internal static partial class Art
{
    // The local geometry is collected once per building design. Materials 4 and
    // 5 distinguish bound reeds from glass without adding per-window nodes.
    private static void Glaze(BuildingParts model, Vector3 size, Vector3 position, Color tint)
        => model.Collect(Shape("box", size), new Transform3D(Basis.Identity, position), tint, 5);

    private static void Roundhouse(BuildingParts m, float r, int age, bool hall, Color banner, Color straw)
    {
        Color binding = new("#69422a"), ash = new("#d6af74");
        int n = hall ? 28 : 18;
        for (int tier = 0; tier < 5; tier++)
        {
            float radius = (1.19f - tier * .19f) * r;
            float rise = (.80f + tier * .166f) * r;
            var size = new Vector3(radius, radius - r * .226f, r * .211f);
            m.Collect(Shape("thatch", size), new Transform3D(Basis.Identity, new Vector3(0,rise,0)),
                straw.Lightened(.034f * tier), 4);
            // Tie the bundles at the edge of every course. Short overhangs
            // break up the round silhouette even when a roof is backlit.
            int bundles = n - 3 * tier;
            for(int j=0;j<bundles;j++)
            {
                float angle = (j + tier * .41f) * Mathf.Tau / bundles;
                var axis = new Vector3(MathF.Sin(angle),0,MathF.Cos(angle));
                var rim = axis * (radius + .024f) + Vector3.Up * (rise - r * .105f);
                float strand = ((j*13 + tier*7)%11) * .006f;
                Beam(m, rim - Vector3.Up * strand, rim + (Vector3.Up - axis) * (r * .173f),
                    hall ? .052f : .033f, j%4==0 ? binding : straw.Darkened(.09f + strand*2));
            }
        }
        for(int j=0;j<16;j++)
        {
            Vector3 Post(int i,float h)
            {
                float a = i * Mathf.Tau/16;
                return new Vector3(MathF.Sin(a)*(r+.045f),r*h,MathF.Cos(a)*(r+.045f));
            }
            if(j is >0 and <15)
            {
                Beam(m,Post(j,.56f),Post(j+1,.56f),.09f,binding);
                Beam(m,Post(j,.19f),Post(j+1,.19f),.084f,binding);
                if(j%2==0)Beam(m,Post(j,.19f),Post(j+1,.56f),.067f,ash);
            }
            if(hall && j%2==1)
                Beam(m,Post(j,.16f),Post(j,.56f),.15f,banner.Lightened(.16f));
        }
        // A shaded entrance with hide panels, lashings and a timber threshold.
        for(int side=-1;side<=1;side+=2)
        {
            // Set a framed opening between posts. The pane and its glow
            // share the same tangent on this curved wall.
            float yaw = side * 1.5f * Mathf.Tau / 16;
            var normal = new Basis(Vector3.Up, yaw).Z;
            var centre = normal * (r * .975f) + Vector3.Up * (.38f * r);
            float w = r * .21f, h = r * .23f;
            Box(m, new(w + .105f, h + .105f, .145f), centre, binding, yaw);
            Box(m, new(w, h, .04f), centre + normal * .078f, Glass, yaw);
            m.Pane(centre + normal * .098f, w, h, yaw);
            float x = r * .345f * side;
            Box(m,new(.159f,r*.76f,.17f),new(x,.37f*r,r+.13f),binding);
            Box(m,new(.17f,.094f,.18f),new(x,r*.57f,r+.13f),ash);
            Box(m,new(.18f*r,.62f*r,.07f),new(side*r*.215f,.37f*r,r+.134f),banner.Darkened(.16f));
            Beam(m,new(x,r*.51f,r+.15f),new(x,r*.72f,r+.49f),.08f,Wood);
        }
        Box(m,new(.82f*r,.16f,.42f),new(0,.14f,r+.25f),Stone.Lightened(.15f));
        if(!hall)return;
        for(int i=-3;i<=3;i++)
            Box(m,new(.298f,.08f,.69f),new(.30f*i,.797f*r,r+.22f),i%2==0 ? banner : ash);
        for(int j=0;j<4;j++)
        {
            float a=j*Mathf.Pi/2+.41f;
            var axis = new Vector3(MathF.Sin(a),0,MathF.Cos(a));
            Beam(m,new Vector3(0,r*1.68f,0)-axis*.30f,new Vector3(0,r*1.93f,0)+axis*.24f,.104f,Wood);
        }
        Cone(m,.165f,.165f,.13f,new(0,r*1.8f,0),age==1?ash:Brass);
        // Three logs over the fire pit and supplies at the doorway.
        for(int j=0;j<3;j++)
        {
            float a=j*Mathf.Tau/3;
            var basePoint=new Vector3(-1.4f+.48f*MathF.Cos(a),.37f,3.08f+.48f*MathF.Sin(a));
            Beam(m,basePoint,new(-1.39f,1.21f,3.07f),.108f,binding);
        }
        for(int j=0;j<6;j++)
            Box(m,new(1.01f,.154f,.20f),new(2.44f,.22f+j/2*.146f,2.45f+(j%2)*.21f),j%3==0?ash:Wood,-.57f);
        Cask(m,new(1.39f,.11f,3.23f));
    }

    private static void CityFront(BuildingParts m, int age, bool seat, float w, float z, float h, Color trim, Color banner)
    {
        Color frame = new("#354757");
        float entry = z*.5f;
        float frontage=seat?2.5f:1.15f;
        Box(m,new(frontage+.23f,1.45f,.22f),new(0,.85f,entry+.11f),frame);
        Glaze(m,new(frontage,1.18f,.08f),new(0,.84f,entry+.26f),new("#2a495b"));
        Box(m,new(.062f,1.27f,.10f),new(0,.86f,entry+.32f),trim);
        Box(m,new(frontage+.51f,.14f,.72f),new(0,1.58f,entry+.28f),banner);
        for(int i=0;i<3;i++)
            Box(m,new(frontage+.59f,.13f,.25f),new(0,.31f-.097f*i,entry+.3f+.212f*i),trim);
        for(int side=-1;side<=1;side+=2)
        {
            for(int i=0;i<2;i++)
            {
                float x=side*(w*.5f-.08f);
                float end=age>=14?h*.59f:h;
                Box(m,new(.18f,end,.17f),new(x,end*.5f,(entry+.065f)*(i==0?1:-1)),trim);
            }
            if(age<11)continue;
            float roof=age>=14?w*.34f:w*.46f;
            float sx=side*roof;
            Box(m,new(.095f,.22f,z+.12f),new(sx,h+.07f,0),trim);
            if(age>=14 && seat)
            {
                float height=(age-13)*.75f;
                Cone(m,.14f,.041f,height,new(sx*.84f,h+height*.5f,0),trim);
                Cone(m,.09f,.09f,.13f,new(sx*.84f,h+height,0),Brass);
            }
            // Solar collectors have distinct rails, glazing and mullions.
            if(age<12 || !seat) continue;
            for(int j=0;j<4;j++)
            {
                var at=new Vector3(sx*.78f,h+.19f,-1.45f+j*.93f);
                Box(m,new(.90f,.21f,.83f),at,frame);
                Glaze(m,new(.80f,.045f,.74f),at+Vector3.Up*.12f,new("#366585"));
                Box(m,new(.027f,.035f,.74f),at+Vector3.Up*.147f,trim);
            }
        }
    }
}
