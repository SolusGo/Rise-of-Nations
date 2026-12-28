using Godot;
using Sovereign.Core;

namespace Sovereign.View;

// Only registered, visible settlements contribute to these batches. The flight
// paths use world coordinates so a pan never drags wildlife across the map.
internal sealed class SettlementLife(Node3D root)
{
    private readonly List<(Vector3 At,int Id,int Age)> _centres=[];
    private readonly UnitView.Batch _fire=new(root,Art.Shape("cone",new(.52f,.025f,1)),true);
    private readonly UnitView.Batch _motes=new(root,Art.Shape("box",Vector3.One),true);
    private readonly UnitView.Batch _wings=new(root,Wing());
    private readonly UnitView.Batch _birds=new(root,Art.Shape("cone",new(.51f,.09f,1)));
    private readonly UnitView.Batch _glow=new(root,new QuadMesh { Size=Vector2.One },true,
        new ShaderMaterial {Shader=new Shader {Code="""
            shader_type spatial;
            render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled;
            void vertex(){
                vec2 size=vec2(length(MODEL_MATRIX[0].xyz),length(MODEL_MATRIX[1].xyz));
                MODELVIEW_MATRIX=VIEW_MATRIX*mat4(INV_VIEW_MATRIX[0],INV_VIEW_MATRIX[1],INV_VIEW_MATRIX[2],MODEL_MATRIX[3]);
                VERTEX.xy*=size;
            }
            void fragment(){
                vec2 p=UV*2.-1.;
                float f=max(0.,1.-dot(p,p));
                ALBEDO=COLOR.rgb;
                ALPHA=COLOR.a*f*f*f;
            }
            """}});
    private float _time;
    public void Clear()=>_centres.Clear();
    public void Add(Vector3 at,int id,int age)=>_centres.Add((at,id,age));

    private static Mesh Wing()
    {
        using var surface=new SurfaceTool();
        surface.Begin(Mesh.PrimitiveType.Triangles);
        var a=new Vector3(0,0,-.07f);var b=new Vector3(0,0,.12f);
        var c=new Vector3(.53f,.08f,-.19f);var d=new Vector3(.27f,.06f,.081f);
        Art.Triangle(surface,a,b,d,Colors.White);Art.Triangle(surface,a,d,c,new("#ada79c"));
        Art.Triangle(surface,d,b,a,Colors.White);Art.Triangle(surface,c,d,a,new("#ada79c"));
        return surface.Commit();
    }

    private static Transform3D At(Vector3 point,float w,float h) =>
        new(Basis.Identity.Scaled(new(w,h,w)),point);

    public void Draw(Simulation sim,Landscape land,StrategyCamera camera,float dt,bool reduced)
    {
        _fire.Begin();_motes.Begin();_glow.Begin();_birds.Begin();_wings.Begin();
        bool motion=!reduced&&!ClothFlags.ReducedMotion;
        if(motion)_time+=dt;
        foreach(var (at,id,age) in _centres)
        {
            var centre=new Point(at.X,at.Z);
            if(centre.DistanceTo(camera.FocusPoint)>camera.Size*1.28f+20)continue;
            float t=_time+id*1.737f;
            if(age is >=1 and <=3) Hearth(at+new Vector3(-1.4f,.29f,3.08f),t,land.Night,motion);
            if(!motion||camera.Size>87)continue;
            if(!land.Night)
                for(int i=0;i<4;i++) Swallow(sim,land,at,t,i);
            if(camera.Size<59)
                for(int i=0;i<42;i++) Drift(sim,land,at,t,i);
        }
        _fire.End();_motes.End();_glow.End();_birds.End();_wings.End();
    }

    private void Hearth(Vector3 bed,float t,bool night,bool motion)
    {
        for(int i=0;i<7;i++)
        {
            float a=2.4f*i;
            float life=(t*(1.13f+.071f*i)+i*.37f)%1;
            float flame=Mathf.Sin(life*Mathf.Pi);
            float h=.22f+(.8f-.056f*i)*flame;
            var foot=bed+new Vector3(.19f*Mathf.Cos(a),h*.5f,.19f*Mathf.Sin(a));
            var tilt=Basis.FromEuler(new(.17f*Mathf.Sin(a+t*4),0,-.16f-.17f*Mathf.Sin(a+t*6)));
            _fire.Put(new Transform3D(tilt*Basis.Identity.Scaled(new(.28f,h,.24f)),foot),
                i%2==0?new("#ff7d26"):new("#ffe26c"));
            if(!motion)continue;
            var spark=bed+new Vector3(.23f*MathF.Sin(t*3+a)+life*life*.6f,.32f+life*1.67f,.21f*MathF.Cos(a));
            _motes.Put(At(spark,.036f,.081f*(1-life)),new("#ffbe56"));
        }
        float size=(night?3.9f:2.2f)+.2f*Mathf.Sin(6.2f*t);
        _glow.Put(At(bed+Vector3.Up*.39f,size,size*.86f),new Color(1,.36f,.044f,night?.76f:.38f));
    }

    private void Swallow(Simulation sim,Landscape land,Vector3 at,float t,int index)
    {
        float a=.35f*t-.092f*index;
        float r=11.4f+.77f*index;
        Vector3 pos=at+new Vector3(MathF.Sin(a)*r,6.8f+.4f*index+MathF.Cos(2*a),MathF.Cos(a)*r*.82f);
        var p=new Point(pos.X,pos.Z);
        if(sim.VisibilityAt(sim.ObservationNation,p)!=Sight.Visible||land.Terrain.Height(p)+1>pos.Y)return;
        float flap=MathF.Sin(t*17+index)*Mathf.SmoothStep(-.57f,.24f,MathF.Sin(t*1.86f+index*.26f));
        var heading=Basis.FromEuler(new(.06f*MathF.Sin(2*a),a+Mathf.Pi*.5f,-.27f));
        var plumage=new Color("#35424c");
        _birds.Put(new Transform3D(heading*new Basis(Vector3.Right,-Mathf.Pi/2)*Basis.Identity.Scaled(new(.15f,.52f,.15f)),pos),plumage);
        for(int side=-1;side<=1;side+=2)
        {
            var span=heading*new Basis(Vector3.Back,side*(.115f+flap*.82f))*Basis.Identity.Scaled(new(side,1,1));
            _wings.Put(new Transform3D(span,pos),index==2?new("#ebddc6"):plumage);
        }
    }

    private void Drift(Simulation sim,Landscape land,Vector3 at,float t,int i)
    {
        bool snow=land.SeasonBlend.Z>.28f;
        bool leaves=!snow&&land.SeasonBlend.Y>.37f;
        if(!snow&&!leaves&&(!land.Night||i>13))return;
        float a=i*2.4f, radius=4+i%14;
        float f=(t*(.086f+.012f*(i%6))+i*.381f)%1;
        float x=at.X+MathF.Cos(a)*radius+3*f+MathF.Sin(t+i)*.6f;
        float z=at.Z+MathF.Sin(a)*radius+MathF.Cos(t*.71f+i);
        var p=new Point(x,z);
        if(sim.VisibilityAt(sim.ObservationNation,p)!=Sight.Visible)return;
        float height=land.Terrain.Height(p);
        if(height<=.33f)return;
        float pulse=MathF.Sin(f*Mathf.Pi);
        Vector3 pos=new(x,height+(snow||leaves?(1-f)*6:.6f+.48f*MathF.Sin(i+t)),z);
        if(!snow&&!leaves)
            _glow.Put(At(pos,.25f,.25f),new Color(1,.85f,.16f,pulse*.75f));
        else
        {
            float w=pulse*(snow?.055f:.137f);
            var shape=Basis.FromEuler(new(t*3.4f,a,t*2+i))*Basis.Identity.Scaled(new(w,w*.28f,w*.74f));
            _motes.Put(new Transform3D(shape,pos),snow?new("#dae8ee"):i%2==0?new("#bd5720"):new("#df9730"));
        }
    }
}
