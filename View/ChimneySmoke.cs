using Godot;
using Sovereign.Core;

namespace Sovereign.View;

// All visible chimneys share one transparent batch. Only a site's visible
// model can register an outlet, so changing observers also changes the plume.
internal sealed class ChimneySmoke(Node3D root)
{
    private readonly List<(Vector3 Position, int Seed, bool Workshop, bool Filtered)> _outlets = [];
    private readonly UnitView.Batch _puffs = new(root, new QuadMesh { Size = Vector2.One }, true,
        new ShaderMaterial { Shader = new Shader { Code = """
            shader_type spatial;
            render_mode unshaded, cull_disabled, depth_draw_never;
            void fragment() {
                vec2 p = 2.0 * UV - 1.0;
                float haze = 1.0 - smoothstep(0.0, 1.0, dot(p, p));
                ALBEDO = COLOR.rgb;
                ALPHA = COLOR.a * haze * haze;
            }
            """ } });
    private long _tick = -1;
    private float _fraction;

    internal void Clear() => _outlets.Clear();
    internal void Add(Vector3 position, int seed, bool workshop, bool filtered = false) =>
        _outlets.Add((position, seed, workshop, filtered));

    internal void Render(StrategyCamera camera, Simulation sim, int speed, float dt, bool enabled, Vector3? prepare = null)
    {
        _puffs.Begin();
        if (enabled && _outlets.Count > 0 && camera.ViewSize < 98)
        {
            if (_tick != sim.Tick) { _tick = sim.Tick; _fraction = 0; }
            else if (speed > 0) _fraction = Math.Min(sim.Step, _fraction + dt * speed);
            float time = sim.Time + _fraction;
            float near = 1 - Mathf.SmoothStep(60, 98, camera.ViewSize);
            var basis = camera.GlobalBasis;
            int remaining = 40;
            foreach (var (chimney, seed, workshop, filtered) in _outlets)
            {
                float start = time + seed % 97 * .73f;
                if (!workshop && start % 15 > 6 || !camera.IsPositionInFrustum(chimney + Vector3.Up)) continue;
                float strength = near * (workshop ? 1 : Math.Min(1, Math.Min(start % 15, 6 - start % 15)));
                float phase = start * (workshop ? .32f : .45f);
                int count = workshop && !filtered ? 7 : 4;
                for (int i = 0; i < count; i++)
                {
                    float age = (phase + i / (float)count) % 1;
                    float spread = age * age;
                    float width = (workshop ? 1.35f : .8f) * (.55f + 1.18f * age);
                    var drift = new Vector3(2.35f * spread + .24f * age * MathF.Sin(start + age * 5),
                        age * 3.9f, .59f * spread + .25f * age * MathF.Cos(start * .7f));
                    Color tint = workshop ? new(.35f + .32f * age, .33f + .32f * age, .3f + .34f * age) : new(.81f, .81f, .78f);
                    tint.A = strength * Math.Min(1, age * 13) * (1 - age) * (filtered ? .33f : workshop ? .78f : .54f);
                    _puffs.Put(new Transform3D(basis.Scaled(Vector3.One * width), chimney + drift * (workshop ? 1 : .72f)), tint);
                }
                if (--remaining == 0) break;
            }
        }
        if (prepare is Vector3 below) _puffs.PrepareMaterial(below);
        _puffs.End();
    }
}
