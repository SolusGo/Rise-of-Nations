using Godot;
using Sovereign.Core;

namespace Sovereign.View;

// Strike events resolve immediately in Core. Only the presentation is delayed.
internal sealed class CombatView(Node3D root, Simulation sim, StrategyCamera camera, Landscape land, UnitView units)
{
    private const float Release = .09f;
    private readonly UnitView.Batch _pieces = new(root, new BoxMesh { Size = Vector3.One }, true);
    private readonly List<Blow> _active = [];
    private static readonly Color Steel = new("#cbe7ee"), Gold = new("#ffd171"), Dust = new("#bfa57e");
    private readonly record struct Blow(CombatStrike Event, int Viewer, Vector3 From, Vector3 To,
        BattleCue Contact, float Due, float Age, bool Launched, bool Landed,
        Vector3? Tip = null, Vector3? Tail = null);
    public event Action<BattleCue, Vector3, int>? Sound;
    internal int Count => _active.Count;

    public void Start(CombatStrike strike)
    {
        int viewer = sim.ObservationNation;
        bool source = sim.VisibilityAt(viewer, strike.From) == Sight.Visible;
        bool destination = sim.VisibilityAt(viewer, strike.To) == Sight.Visible;
        if (!source && !destination) return;
        var kind = sim.State.Citizens.GetValueOrDefault(strike.Attacker)?.Unit;
        bool scout = kind == UnitKind.Scout;
        float distance = strike.From.DistanceTo(strike.To);
        float due = strike.Ranged ? Release + Mathf.Clamp(distance / 34, .13f, .5f) : scout ? .14f : .21f;
        units.Strike(strike, due, source, destination);
        float reach = Math.Max(72, camera.Size * 2.1f) + distance;
        if ((strike.To - camera.FocusPoint).LengthSquared > reach * reach || _active.Count >= 384) return;
        var from = land.Ground(strike.From, strike.Height + land.RoadLift(strike.From));
        var to = land.Ground(strike.To, 1.13f + land.RoadLift(strike.To));
        if (strike.Defender != 0 && distance > 1)
            to += (from - to).Normalized() * (strike.Ranged ? .27f : .46f);
        bool shield = sim.State.Citizens.GetValueOrDefault(strike.Defender)?.Unit == UnitKind.Infantry;
        var cue = strike.Ranged ? BattleCue.ArrowHit : scout ? BattleCue.Knife :
            strike.Defender == 0 || shield && (sim.Tick / 4 + strike.Attacker) % 2 == 0 ? BattleCue.Shield : BattleCue.Parry;
        _active.Add(new(strike, viewer, from, to, cue, due, 0, !source, !destination));
    }

    public void Render(float dt, bool reduced)
    {
        _pieces.Begin();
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
            bool source = sim.VisibilityAt(blow.Viewer, strike.From) == Sight.Visible;
            bool target = sim.VisibilityAt(blow.Viewer, strike.To) == Sight.Visible;
            if (dt > 0 && !blow.Launched && age >= (strike.Ranged ? Release : .025f))
            {
                if (source) Sound?.Invoke(strike.Ranged ? BattleCue.Release : BattleCue.Swing, blow.From, strike.Nation);
                blow = blow with { Launched = true };
            }
            if (dt > 0 && !blow.Landed && age >= blow.Due)
            {
                if (target)
                {
                    Sound?.Invoke(blow.Contact, blow.To, strike.Nation);
                    if (strike.Defender != 0 && (strike.Defender + strike.Attacker) % 3 == 0)
                        Sound?.Invoke(BattleCue.Armour, blow.To, strike.Nation);
                }
                blow = blow with { Landed = true };
            }
            if (source && target && !reduced)
            {
                if (strike.Ranged && age >= Release && age < blow.Due)
                    Arrow(blow.From, blow.To, (age - Release) / (blow.Due - Release));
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
        _pieces.End();
    }

    private void Arrow(Vector3 start, Vector3 end, float t)
    {
        float height = Mathf.Clamp(start.DistanceTo(end) * .12f, .34f, 2.1f);
        var tip = start.Lerp(end, t) + Vector3.Up * (4 * height * t * (1 - t));
        var tangent = (end - start + Vector3.Up * (4 * height * (1 - 2 * t))).Normalized();
        var tail = tip - tangent * .94f;
        float width = Mathf.Clamp(camera.Size * .0017f, .036f, .16f);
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
