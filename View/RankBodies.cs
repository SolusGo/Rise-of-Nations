using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal sealed partial class UnitView
{
    // Each ordinary ranker still occupies a separate world-space instance.
    // Pack the joints and equipment together when the whole person is only
    // a few pixels tall. Leaders, unusual equipment and close views keep the
    // articulated rig. Camera motion never controls the animation clock.
    internal enum Rig { Sword, Bow, Spear, Rider, Articulated }
    private readonly Batch[] _rankBodies=new Batch[(int)Rig.Articulated];
    // One entry per visible citizen in the current crowd pass, in draw order.
    private readonly List<(Rig Model,Wing? Formation,bool Simplified)> _rigs=[];

    private void PrepareRankBodies(Node3D root)
    {
        var material=UnitModels.RankMaterial();
        for(int i=0;i<_rankBodies.Length;i++)
            _rankBodies[i]=new Batch(root,UnitModels.Ranker((Rig)i),material:material,animated:true);
    }

    private Rig RankRig(Citizen c,Wing? wing)
    {
        if(c.Field is not {Captor:<0,Sidearm:false,GunCrew:0,Weapon:FieldWeapon.Standard} ||
           c.Kit?.Equipped is {Length:>0} || c.RamBlows>0 || c.CartInUse ||
           c.Experience>=_sim.Rules.Service.PromotionExperience[(int)SoldierRank.Veteran])return Rig.Articulated;
        if(Simulation.Rider(c))return c.Unit==UnitKind.Scout?Rig.Rider:Rig.Articulated;
        return c.Unit switch
        {
            UnitKind.Infantry=>Rig.Sword,
            UnitKind.Spearman=>Rig.Spear,
            UnitKind.Archer when Simulation.Arrows(c)>0 && wing?.Melee!=true=>Rig.Bow,
            _=>Rig.Articulated
        };
    }

    private Color RankTint(int nation, int person) => _liveries[nation].Ranks[person % 5];

    private static Basis RankBasis(float lean, (float Sin,float Cos) yaw, float bank, float scale)
    {
        var (sx, cx) = MathF.SinCos(lean);
        var (sy, cy) = yaw;
        var (sz, cz) = bank==0 ? (bank,1f) : MathF.SinCos(bank);
        float ys = sy * sx, yc = cy * sx;
        return new Basis(
            new Vector3(cy * cz + ys * sz, cx * sz, -sy * cz + yc * sz) * scale,
            new Vector3(-cy * sz + ys * cz, cx * cz, sy * sz + yc * cz) * scale,
            new Vector3(sy * cx, -sx, cy * cx) * scale);
    }

    // Slots and motion are owned by the last complete draw. Neither a
    // Citizen nor a Wing can be read from the partially updated world.
    private readonly record struct PresentedRank(Motion Pose, Rig Model, int Slot, float Stature, Color Tint);
    private readonly List<PresentedRank> _presentedRanks = [];
    private float _rankElapsed, _rankRate;

    private void DrawRanker(Citizen person,Motion m,Rig rig,float stature)
    {
        Color tint = RankTint(person.Nation,person.Id);
        _presentedRanks.Add(new(m,rig,_rankBodies[(int)rig].Count,stature,tint));
        WriteRank(m,rig,stature,tint,m.Position,m.Stride,m.StrikeAge,m.HitAge);
    }

    private void WriteRank(Motion m, Rig rig, float stature, Color tint, Point at,
        float stride, float strikeAge, float hitAge, int slot = -1)
    {
        var (sinStride, cosStride) = m.Pace==0 ? (0f,1f) : MathF.SinCos(stride);
        float swing=sinStride*m.Pace;
        float step=cosStride*m.Pace;
        float hit=hitAge is >=0 and <.32f?MathF.Sin(hitAge/.32f*Mathf.Pi):0;
        float strike=strikeAge<.65f?Attack(strikeAge,rig==Rig.Rider):0;
        float lower=.12f*m.Stumble+.12f*m.Panic+.13f*m.Brace;
        float bob=.035f*(2*swing*swing-m.Pace)-lower-.06f*hit;
        float lean=.14f*m.Pace+.23f*m.Charge+.19f*strike+.21f*m.Panic-.24f*hit-.17f*m.Reverse;
        float turn=m.Heading+(rig==Rig.Sword?-.39f*strike:0);
        var transform=new Transform3D(RankBasis(lean,m.Yaw(turn),-.12f*m.Bank,stature),new Vector3(at.X,m.SampleTerrain(_land,at,false)+(.045f+bob),at.Y));
        float ready=rig==Rig.Spear?Math.Max(m.Brace,m.Ready):m.Ready;
        float effort=rig==Rig.Bow?ready*(1-Mathf.SmoothStep(.08f,.27f,strikeAge)*
            (1-Mathf.SmoothStep(.35f,.76f,strikeAge))):strike;
        _rankBodies[(int)rig].Put(transform,tint,new(.5f+.5f*step,ready,effort,m.Shield),linear:true,slot:slot);
    }

    // Project the existing step and combat animations at the total elapsed
    // hold time. Never advance simulation time or integrate this twice on
    // resume. Stop exactly at the last published destination.
    internal int PresentHeldRanks(float elapsed)
    {
        if (_rankRate <= 0 || elapsed <= _rankElapsed || _presentedRanks.Count == 0) return 0;
        int changed = 0, dirty = 0;
        foreach (var r in _presentedRanks)
        {
            var m = r.Pose;
            bool moving = m.Blend + _rankElapsed * _rankRate < 1 && m.Position != m.Next;
            bool hit = m.HitAge + elapsed >= 0 && m.HitAge + _rankElapsed < .32f;
            if (!moving && !hit && m.StrikeAge + _rankElapsed >= (r.Model == Rig.Bow ? .76f : .65f)) continue;
            float fraction = Math.Min(1, m.Blend + elapsed * _rankRate);
            Point at = fraction == 1 ? m.Next : Point.Lerp(m.Last, m.Next, fraction);
            float stride = m.Stride;
            if (at != m.Position)
            {
                bool scout = r.Model == Rig.Rider;
                float step = Math.Min((at - m.Position).Length / (r.Stature * StrideLength(m,scout)),
                    elapsed * (scout ? 3.4f : 2.96f));
                stride = WrapTurn(stride + step * Mathf.Tau * (m.Reverse > .5f ? -1 : 1) + Mathf.Tau);
            }
            WriteRank(m,r.Model,r.Stature,r.Tint,at,stride,m.StrikeAge+elapsed,m.HitAge+elapsed,r.Slot);
            dirty |= 1 << (int)r.Model;
            changed++;
        }
        _rankElapsed = elapsed;
        for (int i=0; i<_rankBodies.Length; i++)
            if ((dirty & (1 << i)) != 0) _rankBodies[i].UploadRanks();
        return changed;
    }
}

internal static partial class UnitModels
{
    // UV.x identifies the joint. UV.y and UV2 hold linear material colours,
    // or a negative marker for cloth tinted by the citizen's national colour.
    // The packed rig consists of outward-wound solids. Its leg and weapon
    // transforms preserve winding. Cull the interior side of each triangle
    // in the main view and shadow passes, including densely packed wings.
    public static ShaderMaterial RankMaterial()=>new(){ Shader=new Shader {Code="""
        shader_type spatial;
        render_mode cull_back, diffuse_lambert, specular_disabled;
        void vertex() {
            float step_length = INSTANCE_CUSTOM.x * 2.0 - 1.0;
            float aim = INSTANCE_CUSTOM.y;
            float strike = INSTANCE_CUSTOM.z;
            float guard = INSTANCE_CUSTOM.w;
            float joint = UV.x;
            if (abs(joint)==1.0) {
                // Transform the smooth normal with the moving joint. The
                // fragment no longer needs screen derivatives for each pixel.
                NORMAL.y = (NORMAL.y+.33*step_length*joint*NORMAL.z)/(1.-.10*max(0.,step_length*joint));
                VERTEX.z += step_length * joint * .33 * clamp(1.0 - VERTEX.y,0.0,1.0);
                VERTEX.y += max(0.0,step_length*joint)*.10*max(0.0,1.0-VERTEX.y);
            } else if (joint==2.0) {
                VERTEX.y += .20 * guard;
                VERTEX.x += .14 * guard;
                VERTEX.z += .15 * guard;
            } else if (joint==3.0) {
                NORMAL.y -= .43*aim*NORMAL.z;
                VERTEX.z += .33*strike+.43*aim*(VERTEX.y-.97);
                VERTEX.y += .15*aim-.31*strike;
                VERTEX.x -= .33*strike;
            } else if (joint==4.0) {
                float angle = 1.18 * aim + .22 * strike;
                float co = cos(angle);
                float si = sin(angle);
                NORMAL.yz = vec2(NORMAL.y*co-NORMAL.z*si,NORMAL.y*si+NORMAL.z*co);
                vec2 h = VERTEX.yz-vec2(1.02,.25);
                VERTEX.yz = vec2(h.x*co-h.y*si,h.x*si+h.y*co)+vec2(1.02,.25+.36*strike);
            } else if (joint==5.0) {
                VERTEX.y += .32*aim;
                VERTEX.z += .24*aim+.13*strike;
            }
            if (UV.y>=0.0) COLOR.rgb=vec3(UV2,UV.y);
            // Only the headpiece needs the period and cut at this scale.
            if (joint>=6.) {
                float dress=floor(COLOR.a*1024.+.5);
                float age=mod(dress,32.);
                float house=floor(dress/32.);
                float rim=joint==7. ? 2.32 : 1.64;
                float shako=step(7.5,age)*(1.-step(10.5,age));
                VERTEX.y += (VERTEX.y-rim)*(.08*mod(house,4.)-.12+.26*shako-.18*step(10.5,age));
                VERTEX.xz *= 1.+.14*shako;
                if (UV.y>=0.) {
                    if (age<4.) COLOR.rgb=vec3(.47,.24,.086);
                    else if (age>=9. && age<14.) COLOR.rgb=vec3(.12,.15,.136);
                }
            }
        }
        void fragment() {
            ALBEDO=COLOR.rgb;
            ROUGHNESS=1.0;
        }
        """}};

    public static Mesh Ranker(UnitView.Rig rig)=>Mesh(mesh=>
    {
        void Part(int joint,Color? tint=null)
        {
            var colour=tint?.SrgbToLinear()??new Color(0,0,-1);
            mesh.SetUV(new(joint,colour.B));
            mesh.SetUV2(new(colour.R,colour.G));
        }
        Color white=Colors.White;
        bool rider=rig==UnitView.Rig.Rider;
        var cut=Pattern(rig switch
        {
            UnitView.Rig.Sword => UnitKind.Infantry,
            UnitView.Rig.Bow => UnitKind.Archer,
            UnitView.Rig.Spear => UnitKind.Spearman,
            UnitView.Rig.Rider => UnitKind.Scout,
            _ => throw new ArgumentOutOfRangeException(nameof(rig))
        });
        float seat=rider?.68f:0;
        if(rider)
        {
            Part(0,Leather);
            Box(mesh,new(.75f,.74f,1.57f),new(0,1,0),white);
            Bar(mesh,new(0,1,.48f),new(0,1.68f,.92f),.47f,white);
            Box(mesh,new(.39f,.37f,.63f),new(0,1.61f,1.12f),white);
            Part(0);
            Box(mesh,new(.84f,.29f,.83f),new(0,1.22f,0),white);
        }
        for(int side=-1;side<=1;side+=2)
        {
            Part(side,new Color("#514337"));
            if(rider)
            {
                Bar(mesh,new(side*.25f,.07f,-.57f),new(side*.25f,.85f,-.54f),.17f,white);
                Part(-side,new Color("#514337"));
                Bar(mesh,new(side*.25f,.07f,.57f),new(side*.25f,.85f,.54f),.17f,white);
            }
            else Bar(mesh,new(side*.135f,.068f,0),new(side*.115f,.85f,0),.192f,white);
            Part(0);
            Bar(mesh,new(side*.225f,1.295f+seat,.01f),new(side*.284f,.99f+seat,.26f),.162f,white);
        }
        Part(0);
        Loft(mesh,[(1.05f+cut.Hem+seat,cut.Sweep*1.1f,.198f),(.956f+seat,cut.Waist*1.13f,.177f),
            (1.415f+seat,cut.Shoulder*1.23f,cut.Depth*1.12f)],white,facets:5);
        Part(0,new Color("#c68e66"));
        Loft(mesh,[(1.403f+seat,.079f,.081f),(1.546f+seat,.127f,.138f),(1.703f+seat,.127f,.139f)],white,facets:5);
        Part(rider?7:6,rig is UnitView.Rig.Bow or UnitView.Rig.Rider?null:Steel);
        Loft(mesh,[(1.64f+seat,cut.Brim*1.04f,cut.Brim+.02f),
            (1.62f+seat+cut.Crown,cut.Peak+.034f,cut.Peak+.05f)],white,facets:5);
        switch(rig)
        {
            case UnitView.Rig.Spear:
                Part(4,Wood);
                Bar(mesh,new(.25f,.32f,.18f),new(.23f,2.52f,.54f),.085f,white);
                Part(4,Iron);
                Bar(mesh,new(.23f,2.52f,.54f),new(.23f,2.79f,.57f),.12f,white);
                break;
            case UnitView.Rig.Bow:
                Part(5,Wood);
                Bar(mesh,new(-.3f,.39f,.09f),new(-.3f,1,.40f),.083f,white);
                Bar(mesh,new(-.3f,1,.40f),new(-.3f,1.63f,.09f),.083f,white);
                Part(0,Leather);
                Bar(mesh,new(.18f,.81f,-.20f),new(.15f,1.52f,-.26f),.23f,white);
                break;
            case UnitView.Rig.Sword:
                Part(2);
                Box(mesh,new(.55f,.72f,.13f),new(-.34f,.98f,.34f),white);
                Part(2,Brass);
                Box(mesh,new(.17f,.18f,.08f),new(-.34f,.98f,.43f),white);
                goto default;
            default:
                Part(3,Iron);
                Bar(mesh,new(.33f,1+seat,.29f),new(.4f,1.61f+seat,.57f),.094f,white);
                break;
        }
    }, shareNormals: true);
}
