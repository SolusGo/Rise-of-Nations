using Godot;
using Sovereign.Core;

namespace Sovereign.View;

// Strike events resolve immediately in Core. Only the presentation is delayed.
internal sealed class CombatView(Node3D root, Simulation sim, StrategyCamera camera, Landscape land, UnitView units)
{
    private const float Release = .09f;
    internal const float SlingRelease = .27f;
    private readonly UnitView.Batch _pieces = new(root, new BoxMesh { Size = Vector3.One }, true);
    private readonly UnitView.Batch _shot = new(root, new SphereMesh { Radius=.5f, Height=1, RadialSegments=9, Rings=5 });
    private readonly UnitView.Batch _smoke = new(root, new QuadMesh { Size=Vector2.One },true, Powder());
    private static ShaderMaterial Powder()
    {
        var material=new ShaderMaterial { Shader = new Shader { Code = """
            shader_type spatial;
            render_mode unshaded, blend_mix, depth_draw_never, cull_disabled, shadows_disabled;
            uniform sampler2D grain : repeat_enable, filter_linear_mipmap;
            varying vec2 seed;
            void vertex() {
                seed = fract(MODEL_MATRIX[3].xz*.127);
                vec2 radius = vec2(length(MODEL_MATRIX[0].xyz),length(MODEL_MATRIX[1].xyz));
                MODELVIEW_MATRIX = VIEW_MATRIX * mat4(INV_VIEW_MATRIX[0],INV_VIEW_MATRIX[1],INV_VIEW_MATRIX[2],MODEL_MATRIX[3]);
                VERTEX.xy *= radius;
            }
            void fragment() {
                vec2 p = UV*2.-1.;
                vec3 noise = texture(grain,seed+UV*.19).rgb;
                p += (noise.gb-.5)*.54;
                float edge = 1.-smoothstep(.19,.99,dot(p,p));
                ALBEDO = COLOR.rgb * (.75 + .35*noise.r);
                ALPHA = COLOR.a * edge * (.41+.43*noise.g);
            }
            """ } };
        material.SetShaderParameter("grain",SurfaceDetail.Tile);
        return material;
    }
    private readonly List<Blow> _active = [];
    private static readonly Color Steel = new("#cbe7ee"), Gold = new("#ffd171"), Dust = new("#bfa57e");
    private readonly record struct Blow(CombatStrike Event, int Viewer, Vector3 From, Vector3 To,
        BattleCue Launch, BattleCue Contact, float Due, float Age, bool Launched, bool Landed,
        bool HandSling, FieldWeapon Weapon, bool FieldShot, bool SourceSeen, bool TargetSeen, Vector3? Tip = null, Vector3? Tail = null)
    {
        public float ReleaseTime => HandSling ? SlingRelease : Release;
    }
    public event Action<BattleCue, Vector3, int>? Sound;
    internal void FormationSound(BattleCue cue,Vector3 at,int owner)=>Sound?.Invoke(cue,at,owner);
    internal int Count => _active.Count;

    // Compile the first volley and hit paths during loading. No staged
    // strikes, audio, particles or changes to the active engagement.
    internal void PrepareEffects()
    {
        static void Prepare(Delegate method) => System.Runtime.CompilerServices.RuntimeHelpers.PrepareDelegate(method);
        Prepare((Action<CombatStrike>)Start);
        Prepare((Action<Blow, float>)Ballistics);
        Prepare((Action<Blow, float, bool>)Impact);
        Prepare((Action<Vector3, Vector3, float, FieldWeapon, float?>)Arrow);
        Prepare((Action<Vector3, Vector3, float, bool>)Sweep);
        Prepare((Action<Vector3, float, float, Vector3, Color>)Cloud);
        Prepare((Action<Vector3, Vector3, float, Color>)Stroke);
    }

    public void Start(CombatStrike strike)
    {
        int viewer = sim.ObservationNation;
        bool source = sim.VisibilityAt(viewer, strike.From) == Sight.Visible;
        bool destination = sim.VisibilityAt(viewer, strike.To) == Sight.Visible;
        if (!source && !destination) return;
        var shooter=sim.State.Citizens.GetValueOrDefault(strike.Attacker);
        var recipient=sim.State.Citizens.GetValueOrDefault(strike.Defender);
        // A lookout can reveal a patch of terrain while a unit in cover
        // remains undetected. Cues and trails must respect that distinction.
        if(sim.HasReconnaissance)
        {
            source&=shooter==null || sim.CanSeeCitizen(viewer,shooter);
            destination&=recipient==null || sim.CanSeeCitizen(viewer,recipient);
            if(!source&&!destination)return;
        }
        var kind=shooter?.Unit;
        bool handSling = strike.Ranged && kind == UnitKind.Slinger;
        BattleCue launch = !strike.Ranged ? BattleCue.Swing : shooter?.Kit?.Equipped switch
        {
            _ when handSling => BattleCue.Sling,
            "industrial-artillery" or "field-cannons" => BattleCue.Cannon,
            "counterweights" => BattleCue.Sling,
            _ when shooter!=null && Simulation.Firearm(shooter) => BattleCue.Rifle,
            _ => BattleCue.Release
        };
        bool scout = kind == UnitKind.Scout;
        float distance = strike.From.DistanceTo(strike.To);
        float due = strike.Ranged ? Release + Mathf.Clamp(distance / 34, .13f, .5f) : scout ? .14f : .21f;
        if (handSling) due = SlingRelease + Mathf.Clamp(distance / 23, .12f, .48f);
        if(launch==BattleCue.Rifle)due=Release+Mathf.Clamp(distance/135,.065f,.18f);
        if(launch==BattleCue.Cannon)due=Release+Mathf.Clamp(distance/53,.14f,.46f);
        var weapon=shooter==null?FieldWeapon.Standard:Simulation.Weapon(shooter);
        bool fieldShot=strike.Flight!=null;
        if(strike.Flight is {} flight)
        {
            float travel=sim.FieldArmy.Rules.Projectiles?(flight.Impact-sim.Tick)*sim.Step:0;
            due=Math.Max(handSling?SlingRelease+.04f:Release+.04f,travel);
        }
        units.Strike(strike,due,source,destination&&!fieldShot);
        float reach = Math.Max(72, camera.Size * 2.1f) + distance;
        if ((strike.To - camera.FocusPoint).LengthSquared > reach * reach || _active.Count >= 384) return;
        var from = land.Ground(strike.From, strike.Height + land.RoadLift(strike.From));
        var to = land.Ground(strike.To, 1.13f + land.RoadLift(strike.To));
        if (strike.Defender != 0 && distance > 1)
            to += (from - to).Normalized() * (strike.Ranged ? .27f : .46f);
        bool shield=recipient!=null && Simulation.Shield(recipient);
        bool blocking=recipient?.Field?.ShieldUp==true && sim.Protection(recipient,strike.From,strike.Ranged)<1;
        var cue = strike.Ranged ? BattleCue.ArrowHit : scout ? BattleCue.Knife :
            strike.Defender == 0 || shield && (sim.Tick / 4 + strike.Attacker) % 2 == 0 ? BattleCue.Shield : BattleCue.Parry;
        if(blocking)cue=BattleCue.Shield;
        else if (launch==BattleCue.Rifle)cue=BattleCue.Pierce;
        else if (launch is BattleCue.Cannon or BattleCue.Sling || kind == UnitKind.Clubman)cue=BattleCue.Shield;
        if(shooter!=null && Simulation.Rider(shooter))from.Y+=.68f;
        if(recipient!=null && Simulation.Rider(recipient))to.Y+=.68f;
        _active.Add(new(strike,viewer,from,to,launch,cue,due,0,!source,!destination,handSling,weapon,fieldShot,source,destination));
    }

    public void Render(float dt, bool reduced, Vector3? prepare = null)
    {
        _pieces.Begin();
        _shot.Begin();
        _smoke.Begin();
        for (int i = _active.Count - 1; i >= 0; i--)
        {
            var blow = _active[i];
            var strike = blow.Event;
            float age = blow.Age + dt;
            if (sim.ObservationNation != blow.Viewer || age > blow.Due + .39f)
            {
                _active.RemoveAt(i);
                continue;
            }
            bool source = blow.SourceSeen && sim.VisibilityAt(blow.Viewer, strike.From) == Sight.Visible;
            bool target = blow.TargetSeen && sim.VisibilityAt(blow.Viewer, strike.To) == Sight.Visible;
            if (dt > 0 && !blow.Launched && age >= (strike.Ranged ? blow.ReleaseTime : .025f))
            {
                if(source)
                {
                    if((blow.Launch is BattleCue.Rifle or BattleCue.Cannon or BattleCue.Sling || blow.Weapon is FieldWeapon.Crossbow or FieldWeapon.Javelin) &&
                        units.Muzzle(strike.Attacker) is Vector3 origin && origin.DistanceSquaredTo(blow.From)<16)
                        blow=blow with {From=origin};
                    Sound?.Invoke(blow.Launch, blow.From, strike.Nation);
                }
                blow = blow with { Launched = true };
            }
            if (dt > 0 && !blow.Landed && age >= blow.Due)
            {
                if (target)
                {
                    if(blow.FieldShot && strike.Defender!=0)
                    {
                        var victim=sim.State.Citizens.GetValueOrDefault(strike.Defender);
                        if(victim!=null && victim.Position.DistanceTo(strike.To)<1.5f)
                            units.Flinch(strike.Defender);
                        else if (blow.Launch==BattleCue.Release)
                            blow=blow with { To=land.Ground(strike.To,.08f), Contact=BattleCue.ArrowHit };
                    }
                    Sound?.Invoke(blow.Contact, blow.To, strike.Nation);
                    if (strike.Defender != 0 && (strike.Defender + strike.Attacker) % 3 == 0)
                        Sound?.Invoke(BattleCue.Armour, blow.To, strike.Nation);
                }
                blow = blow with { Landed = true };
            }
            if(source && blow.Launch==BattleCue.Rifle && blow.Age<.4f && age>=.4f)
                Sound?.Invoke(BattleCue.Bolt,blow.From,strike.Nation);
            if (source && target && !reduced)
            {
                if (strike.Ranged && blow.Launch!=BattleCue.Release && age>=blow.ReleaseTime)
                    Ballistics(blow,age);
                else if (strike.Ranged && age >= blow.ReleaseTime && age < blow.Due)
                    Arrow(blow.From,blow.To,(age-Release)/(blow.Due-Release),blow.Weapon,strike.Flight?.Arc);
                else if (!strike.Ranged && age < blow.Due + .08f)
                {
                    if (units.BladeTip(strike.Attacker) is Vector3 tip)
                    {
                        // In close views take the trail from the articulated
                        // weapon. Preserve the same line while paused.
                        var tail = blow.Tail ?? tip;
                        if (dt > 0)
                        {
                            tail = tail.Lerp(blow.Tip ?? tip, 1 - MathF.Exp(-dt * 28));
                            blow = blow with { Tip = tip, Tail = tail };
                        }
                        if (age >= .085f && tip.DistanceSquaredTo(tail) < 2.56f)
                        {
                            var mid = tail.Lerp(tip, .65f);
                            Stroke(tail, mid, .013f, Steel);
                            Stroke(mid, tip, .029f, Colors.White);
                        }
                    }
                    else if (age >= .085f)
                        Sweep(blow.From, blow.To, (age - .085f) / (blow.Due - .085f), blow.Contact == BattleCue.Knife);
                }
            }
            _active[i] = blow with { Age = age };
            if (target && age >= blow.Due)
                Impact(blow, age - blow.Due, reduced || camera.Size > 108);
        }
        if (prepare is Vector3 below)
        {
            _pieces.PrepareMaterial(below);
            _shot.PrepareMaterial(below);
            _smoke.PrepareMaterial(below);
        }
        _pieces.End();
        _shot.End();
        _smoke.End();
    }

    private void Ballistics(Blow blow,float age)
    {
        float elapsed=age-blow.ReleaseTime;
        var forward=(blow.To-blow.From).Normalized();
        bool cannon=blow.Launch==BattleCue.Cannon;
        bool stone=blow.Launch==BattleCue.Sling;
        float size=cannon?1.25f:.52f;
        if(!stone && elapsed<.071f)
        {
            float flash=1-elapsed/.071f;
            Stroke(blow.From,blow.From+forward*size*flash,.225f*size*flash,new("#fff0ac"));
            Stroke(blow.From+forward*size*flash,blow.From+forward*size*flash*1.5f,.099f*size*flash,Gold);
        }
        if(age<blow.Due)
        {
            float t=elapsed/(blow.Due-blow.ReleaseTime);
            float rise=blow.Event.Flight?.Arc ?? (blow.HandSling ? Mathf.Clamp(blow.From.DistanceTo(blow.To)*.105f,.2f,1.1f)
                : stone?2.9f:cannon?.82f:0);
            var pos=blow.From.Lerp(blow.To,t)+Vector3.Up*(4*t*(1-t)*rise);
            if(cannon||stone)
            {
                var scale = blow.HandSling ? Vector3.One*Mathf.Clamp(camera.Size*.0038f,.143f,.24f)
                    : stone ? new Vector3(.32f,.26f,.29f) : Vector3.One*.197f;
                if (blow.HandSling)
                {
                    var tangent = (blow.To-blow.From + Vector3.Up*(4*rise*(1-2*t))).Normalized();
                    Stroke(pos-tangent*Math.Min(.38f,elapsed*14),pos,.033f,Dust.Lightened(.38f));
                }
                _shot.Put(new Transform3D(Basis.Identity.Scaled(scale),pos),stone?Dust:new("#474348"));
            }
            else Stroke(pos-forward*Math.Min(elapsed*100,1.43f),pos,.042f,Gold);
        }
        if(camera.Size>84)return;
        if(!stone)Cloud(blow.From+forward*.19f,elapsed,size,forward,new("#dad7c8"));
        if((cannon||stone)&&age>=blow.Due)
            Cloud(blow.To,age-blow.Due,blow.HandSling ? .39f : 1.91f,-forward,new("#bc986f"));
    }

    private void Cloud(Vector3 centre,float age,float size,Vector3 drift,Color tint)
    {
        float fade=1-Mathf.SmoothStep(.06f,.38f,age);
        if(fade<=0)return;
        for(int i=0;i<4;i++)
        {
            var wind=drift*(.3f+1.64f*i)+new Vector3(MathF.Cos(i*2.4f),1.05f+i*.48f,MathF.Sin(i*2.4f));
            float r=size*(.57f+age*(3.1f-i*.27f));
            _smoke.Put(new Transform3D(Basis.Identity.Scaled(new(r,r*.8f,1)),centre+wind*size*age),new Color(tint,.73f*fade));
        }
    }

    private void Arrow(Vector3 start,Vector3 end,float t,FieldWeapon weapon,float? arc)
    {
        float height=arc??Mathf.Clamp(start.DistanceTo(end)*.12f,.34f,2.1f)* (weapon switch
        {
            FieldWeapon.Crossbow=>.19f, FieldWeapon.Longbow=>1.63f, FieldWeapon.Javelin=>1.18f, _=>1
        });
        var tip = start.Lerp(end, t) + Vector3.Up * (4 * height * t * (1 - t));
        var tangent = (end - start + Vector3.Up * (4 * height * (1 - 2 * t))).Normalized();
        var tail = tip - tangent * (weapon switch { FieldWeapon.Crossbow=>.59f,FieldWeapon.Javelin=>1.71f,_=>.94f });
        float width = Mathf.Clamp(camera.Size * .0017f, .036f, .16f);
        if(weapon==FieldWeapon.Javelin)
        {
            Stroke(tail,tip,width*1.45f,new("#985735"));
            Stroke(tip-tangent*.28f,tip,width*2.4f,Steel);
            return;
        }
        Stroke(tail, tip, width, new Color("#ca9c65"));
        Stroke(tip - tangent * .14f, tip, width * 1.7f, Steel);
        if (camera.Size <= 48)
        {
            Vector3 wing = tangent.Cross(Vector3.Up).Normalized() * .057f;
            Stroke(tail - wing, tail + tangent*.14f, width*.72f, Colors.White);
            Stroke(tail + wing, tail + tangent*.14f, width*.72f, Colors.White);
        }
        else
        {
            Stroke(tail - tangent * .18f, tail, width * 1.85f, Colors.White);
            Stroke(tail - tangent * .57f, tail, width * .48f, Gold);
        }
    }

    private void Sweep(Vector3 from, Vector3 to, float t, bool thrust)
    {
        var direction = (to - from).Normalized();
        var side = direction.Cross(Vector3.Up).Normalized();
        if (thrust)
        {
            var point = from.Lerp(to, Mathf.Clamp(t, .2f, 1));
            Stroke(point - direction * .48f, point, .055f, Steel);
            return;
        }
        Vector3 Arc(float p) => from.Lerp(to, .8f + .2f * Mathf.Sin(p * Mathf.Pi)) +
            side * (.82f - p * 1.13f) + Vector3.Up * (.9f - p * .99f);
        for (int i = 0; i < 5; i++)
        {
            float p = t - i * .12f;
            if (p > 0 && p < 1.16f) Stroke(Arc(p - .115f), Arc(p), .062f - .01f * i, i < 2 ? Colors.White : Steel);
        }
    }

    private void Impact(Blow blow, float t, bool reduced)
    {
        bool wood = blow.Contact is BattleCue.Shield or BattleCue.ArrowHit;
        float size = Mathf.Clamp(camera.Size / 38, 1, 3);
        if (reduced)
        {
            if (t < .20f)
            {
                Vector3 a = new(.21f, 0, .21f), b = new(-.21f, 0, .21f);
                Stroke(blow.To - a * size, blow.To + a * size, .08f * size, Gold);
                Stroke(blow.To - b * size, blow.To + b * size, .08f * size, Gold);
            }
            return;
        }
        if (t < .081f)
        {
            float glint = size * .23f * (1 - t / .081f);
            Stroke(blow.To - Vector3.Up * glint, blow.To + Vector3.Up * glint, .043f * size, Colors.White);
            Stroke(blow.To - Vector3.Right * glint, blow.To + Vector3.Right * glint, .042f * size, Gold);
        }
        for (int i = 0; i < (wood ? 6 : 9); i++)
        {
            float angle = i * 2.4f + blow.Event.Attacker;
            Vector3 speed = new(Mathf.Sin(angle) * 2.35f, .65f + i % 4, Mathf.Cos(angle) * 2.35f);
            var pos = blow.To + speed * t + Vector3.Down * (9 * t * t);
            float fade = 1 - t / .39f;
            Stroke(pos, pos + (speed - Vector3.Up * (18 * t)) * (.062f * fade),
                .054f * fade * size, wood ? Dust : i % 3 == 0 ? Steel : Gold);
        }
    }

    private void Stroke(Vector3 a, Vector3 b, float width, Color color)
    {
        var axis = b - a;
        if (axis.LengthSquared() < .00001f) return;
        var unit = axis.Normalized();
        var side = unit.Cross(Math.Abs(unit.Y) < .95f ? Vector3.Up : Vector3.Forward).Normalized();
        _pieces.Put(new Transform3D(new Basis(side * width, axis, side.Cross(unit) * width), (a + b) * .5f), color);
    }
}
