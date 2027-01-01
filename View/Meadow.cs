using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal sealed partial class Landscape
{
    // Reuse patches while panning. The blade shader samples the same plot mask as
    // the terrain, so laying a road or placing a house clears the understory too.
    private readonly Dictionary<Vector2I,Transform3D[]> _patches=[];
    private readonly List<Vector2I> _oldPatches=[];
    private UnitView.Batch? _blades;
    private ShaderMaterial? _grassPaint;
    private Vector2I _patchCenter;
    private int _patchDensity=-1;

    internal void Meadow(StrategyCamera camera,int detail,bool prepare)
    {
        int density=detail>=2 && camera.Size<52 ? Math.Clamp(_coverPercent,0,100) : 0;
        if(density==0 && (!prepare || _coverPercent==0))
        {
            if(_blades is { Count: > 0 }){_blades.Begin();_blades.End();}
            _patchDensity=0;
            return;
        }
        if(_blades==null)
        {
            using var s=new SurfaceTool();
            s.Begin(Mesh.PrimitiveType.Triangles);
            for(int j=0;j<14;j++)
            {
                float a=j*2.4f+.25f*MathF.Sin(j*7.3f);
                Vector3 axis=new(MathF.Sin(a),0,MathF.Cos(a));
                Vector3 side=axis.Cross(Vector3.Up)*(.017f+.003f*(j%3));
                Vector3 foot=axis*(.017f*j);
                Vector3 end=foot+Vector3.Up*(.161f+(j*13%10)*.022f)+axis*(.076f+.012f*j);
                s.SetNormal(Vector3.Up);
                var bend=foot.Lerp(end,.61f)-axis*.063f+Vector3.Up*.037f;
                s.AddVertex(foot-side);s.AddVertex(foot+side);s.AddVertex(bend+side*.61f);
                s.AddVertex(foot-side);s.AddVertex(bend+side*.61f);s.AddVertex(bend-side*.61f);
                s.AddVertex(bend-side*.61f);s.AddVertex(bend+side*.61f);s.AddVertex(end);
            }
            _grassPaint=new ShaderMaterial{Shader=new Shader{Code="""
                shader_type spatial;
                render_mode cull_disabled;
                uniform sampler2D plots : repeat_disable, filter_linear;
                uniform float span;
                uniform float season_time;
                uniform vec3 season_mix;
                uniform vec2 centre;
                uniform float weight;
                varying float tip;
                varying float tone;
                void vertex(){
                    vec3 anchor=MODEL_MATRIX[3].xyz;
                    float path=textureLod(plots,anchor.xz/span+.5,0.).r;
                    float fade_range=1.-smoothstep(18.,27.,distance(anchor.xz,centre));
                    float cover=weight*fade_range*(1.-smoothstep(.11,.48,path))*(1.-smoothstep(.14,.82,season_mix.z));
                    float wave=sin(anchor.x*.51+anchor.z*.39-season_time*1.86);
                    tone=.49+.39*sin(anchor.x*.74+anchor.z*.47+sin(anchor.x*.26)*3.);
                    tone=clamp(tone+.56*VERTEX.x-.32*VERTEX.z,0.,1.);
                    tip=clamp(VERTEX.y*4.,0.,1.);
                    VERTEX.y*=cover;
                    VERTEX.xz*=.38+.62*cover;
                    VERTEX.xz+=vec2(.105,.046)*tip*tip*wave*cover;
                    if(cover<.07)VERTEX=vec3(0.);
                }
                void fragment(){
                    vec3 colour=mix(vec3(.074,.151,.055),vec3(.32,.302,.087),tone);
                    colour=mix(colour,vec3(.41,.249,.068),season_mix.y*.83+season_mix.x*.35);
                    // Soft, shaded bases and sun-dried tips on the same blade mesh.
                    ALBEDO=colour*mix(.58,1.38,tip)+vec3(.12,.087,.027)*tone*tip*tip;
                    BACKLIGHT=colour*.48;
                    EMISSION=colour*mix(.08,.16,tip);
                    ROUGHNESS=.93;
                    SPECULAR=.09;
                    NORMAL=normalize(mat3(VIEW_MATRIX)*vec3(0.,1.,0.));
                }
                """}};
            _grassPaint.SetShaderParameter("plots",_plots);
            _grassPaint.SetShaderParameter("span",Terrain.Half*2);
            _grassPaint.SetShaderParameter("season_mix",SeasonBlend);
            _weather.Add(_grassPaint);
            _seasonal.Add(_grassPaint);
            _blades=new UnitView.Batch(root,s.Commit(),true,_grassPaint);
        }
        if (density == 0)
        {
            // The next draw replaces the buried instance with the visible patches.
            _blades.Begin();
            _blades.PrepareMaterial(Ground(camera.FocusPoint) + Vector3.Down * 4);
            _blades.End();
            _patchDensity = -1;
            return;
        }
        Point point=camera.FocusPoint;
        var cell=new Vector2I(Mathf.FloorToInt(point.X/7),Mathf.FloorToInt(point.Y/7));
        _grassPaint!.SetShaderParameter("centre",new Vector2(point.X,point.Y));
        _grassPaint.SetShaderParameter("weight",1-Mathf.SmoothStep(25,52,camera.Size));
        if(_patchDensity==density&&_patchCenter==cell)return;
        _patchCenter=cell;
        _patchDensity=density;
        _oldPatches.Clear();
        foreach(var key in _patches.Keys)
            if(Math.Abs(key.X-cell.X)>4||Math.Abs(key.Y-cell.Y)>4)_oldPatches.Add(key);
        foreach(var key in _oldPatches)_patches.Remove(key);
        _blades.Begin();
        for(int x=cell.X-4;x<=cell.X+4;x++)
        for(int z=cell.Y-4;z<=cell.Y+4;z++)
        {
            var key=new Vector2I(x,z);
            if(!_patches.TryGetValue(key,out var poses))
            {
                var rng=new Random(unchecked(x*73856093^z*19349663));
                var list=new List<Transform3D>(72);
                for(int j=0;j<72;j++)
                {
                    var p=new Point((x+rng.NextSingle())*7,(z+rng.NextSingle())*7);
                    if(MathF.Abs(p.X)>=Terrain.Half||MathF.Abs(p.Y)>=Terrain.Half)continue;
                    float y=GroundHeight(p);
                    if(y<1.94f||y>29)continue;
                    float h=.78f+.55f*rng.NextSingle()+.39f*MathF.Sin(.83f*p.X+MathF.Cos(p.Y));
                    list.Add(Pose(new(p.X,y-.021f,p.Y),rng.NextSingle()*Mathf.Tau,new(1,h,1)));
                }
                _patches.Add(key,poses=list.ToArray());
            }
            for(int i=0;i<poses.Length*density/100;i++)_blades.Put(poses[i],Colors.White);
        }
        _blades.End();
    }
}
