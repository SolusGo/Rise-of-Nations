using Godot;

namespace Sovereign.View;

// All opaque detail, glass and trim go into one indexed surface. Construct
// vertex arrays in managed memory, submitting once per detail level on demand.
internal sealed partial class InstitutionMesh
{
    private readonly List<Vector3> _points=new(900), _normals=new(900);
    private readonly List<Vector2> _finish=new(900);
    private readonly List<Color> _colors=new(900);
    private readonly List<int> _triangles=new(1400);
    private readonly InstitutionDesign _design;
    private readonly Transform3D _transform;
    private readonly Color _wall,_roof,_frame,_metal,_cloth,_window,_light,_inset;
    private readonly float _top;
    private readonly bool _simple;
    private readonly bool _ancient, _modern;
    private const int Timber=1, Tile=2, Ashlar=3, Glass=5;
    private const float Front=.855f;

    internal InstitutionMesh(InstitutionDesign design,bool simple)
    {
        _design=design;
        _simple=simple;
        _ancient=design.Era is >=1 and <=3;
        _modern=design.Era>=11;
        var bay=design.Anchor;
        float scale=bay.Width*.5f;
        _top=bay.Cornice/scale;
        _transform=new Transform3D(new Basis(Vector3.Up,bay.Yaw).Scaled(Vector3.One*scale),new(bay.X,0,bay.Z));
        var (stone,tile)=Art.ThemeColours(design.Style,design.Banner);
        bool historic=design.Use==InstitutionUse.Historic;
        _wall=design.Era switch
        {
            >=1 and <=3 => new Color("#b0744d").Lerp(stone,.27f),
            9 or 10 => new Color("#aa6247").Lerp(stone,.20f),
            >=11 => new Color("#d0d4c7").Lerp(stone,.41f),
            _ => stone.Lightened(.06f)
        };
        _inset=Art.Dark.Darkened(.22f);
        _metal=historic?new("#7f9e8a"):_ancient?new("#daa96a"):new("#edbb65");
        _cloth=historic?new("#6f8882"):design.Banner.Lerp(new Color("#b16442"),.13f);
        _frame=_ancient?Art.Wood:_modern?new("#344756"):tile.Darkened(.37f);
        _roof=_ancient?new Color("#b28b52").Lerp(tile,.29f):tile.Lerp(_cloth,.21f);
        _light=_wall.Lightened(.33f);
        _window=design.Use switch
        {
            InstitutionUse.Closed or InstitutionUse.Historic=>_inset,
            InstitutionUse.Gallery=>new("#d28a51"),
            _=>_modern?new("#488093"):new("#405761")
        };
        Wing();
        Crown();
    }

    internal ArrayMesh Finish()
    {
        using var arrays=new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex]=_points.ToArray();
        arrays[(int)Mesh.ArrayType.Normal]=_normals.ToArray();
        arrays[(int)Mesh.ArrayType.Color]=_colors.ToArray();
        arrays[(int)Mesh.ArrayType.TexUV]=_finish.ToArray();
        arrays[(int)Mesh.ArrayType.Index]=_triangles.ToArray();
        var mesh=new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);
        return mesh;
    }

    internal int Triangles=>_triangles.Count/3;
    internal Vector3 SealPoint=>_transform*new Vector3(0,_top-.54f,1.026f);

    // Godot's front faces wind clockwise. Normals are face-local to leave
    // crisp creases where plaster meets a cut stone course or metal flashing.
    private void Face(Vector3 a,Vector3 b,Vector3 c,Vector3? d,Color color,int finish)
    {
        var normal=(c-a).Cross(b-a);
        if(normal.LengthSquared()<1e-12f)return;
        var world=(_transform.Basis*normal).Normalized();
        var tint=color.SrgbToLinear();
        var uv=new Vector2(finish,0);
        int start=_points.Count;
        void Vertex(Vector3 v)
        {
            _points.Add(_transform*v);_colors.Add(tint);_normals.Add(world);_finish.Add(uv);
        }
        Vertex(a);Vertex(b);Vertex(c);
        _triangles.Add(start);_triangles.Add(start+1);_triangles.Add(start+2);
        if(d is not Vector3 last)return;
        Vertex(last);
        _triangles.Add(start);_triangles.Add(start+2);_triangles.Add(start+3);
    }

    private void Panel(Vector3 centre,Vector3 right,Vector3 up,Vector3 front,Color color,int finish=0)
    {
        Face(centre+front-right-up,centre+front-right+up,centre+front+right+up,centre+front+right-up,color,finish);
    }

    private void Slab(Vector3 centre,Vector3 x,Vector3 y,Vector3 z,Color color,int finish)
    {
        Panel(centre,x,y,z,color,finish);Panel(centre,-x,y,-z,color,finish);
        Panel(centre,-z,y,x,color,finish);Panel(centre,z,y,-x,color,finish);
        Panel(centre,x,-z,y,color,finish);Panel(centre,x,z,-y,color,finish);
    }

    private void Box(float x,float y,float z,float w,float h,float d,Color color,int finish=0)
        =>Slab(new(x,y,z),new(w*.5f,0,0),new(0,h*.5f,0),new(0,0,d*.5f),color,finish);

    private void Beam(Vector3 a,Vector3 b,float width,Color color,int finish=0)
    {
        Vector3 axis=(b-a)*.5f;
        var right=axis.Cross(Math.Abs(axis.Z)<axis.Length()*.95f?Vector3.Back:Vector3.Right).Normalized();
        var outwards=right.Cross(axis).Normalized();
        Slab((a+b)*.5f,right*(width*.5f),axis,outwards*(width*.5f),color,finish);
    }

    // Stacked frustums form hipped roofs, gallery drums, curved cupolas and
    // octagonal lanterns. A zero top radius emits triangles, never flat quads.
    private void Drum(float x,float y,float z,float baseRadius,float capRadius,float h,Color color,
        int sides=10,int finish=0,float depth=1)
    {
        int count=_simple?Math.Min(sides,6):sides;
        Vector3 foot=new(x,y,z),head=foot+Vector3.Up*h;
        Vector3 Radial(int i)
        {
            float angle=(i-.5f)*Mathf.Tau/count;
            return new(Mathf.Sin(angle),0,Mathf.Cos(angle)*depth);
        }
        Vector3 ray=Radial(0);
        for(int i=1;i<=count;i++)
        {
            var next=Radial(i);
            Vector3 a=foot+ray*baseRadius,b=foot+next*baseRadius,c=head+next*capRadius,d=head+ray*capRadius;
            if(capRadius>0)
            {
                Face(a,d,c,b,color,finish);
                Face(head,c,d,null,color,finish);
            }
            else Face(a,head,b,null,color,finish);
            Face(foot,a,b,null,color,finish);
            ray=next;
        }
    }

    private void Gable(float x,float y,float z,float w,float h,float depth,Color color)
    {
        Vector3 a=new(x-w/2,y,z+depth/2),b=new(x,y+h,z+depth/2),c=new(x+w/2,y,z+depth/2);
        Vector3 back=new(0,0,-depth);
        Face(a,b,c,null,color,Tile);
        Face(c+back,b+back,a+back,null,color,Tile);
        Face(a,a+back,b+back,b,color,Tile);
        Face(c,b,b+back,c+back,color,Tile);
        Face(a,c,c+back,a+back,color,Tile);
        if(!_simple)
        {
            Beam(a,b,.082f,_light);Beam(b,c,.082f,_light);
            Box(x,y+h,z,.12f,.11f,depth+.1f,_metal);
        }
    }

    private void Hoop(float x,float y,float z,float rx,float ry,float width,Color color,bool upright=true,
        float tilt=0,float arc=Mathf.Tau)
    {
        int count=_simple?7:14;
        Vector3 At(int i)
        {
            float a=i*arc/count;
            float v=Mathf.Sin(a)*ry;
            return new(x+Mathf.Cos(a)*rx,y+(upright?v:Mathf.Sin(tilt)*v),z+(upright?0:Mathf.Cos(tilt)*v));
        }
        var last=At(0);
        for(int i=1;i<=count;i++)
        {
            var next=At(i);Beam(last,next,width,color);last=next;
        }
    }
}
