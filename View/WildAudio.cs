using Godot;

namespace Sovereign.View;

// Short original field sounds generated once. Playback and distance
// attenuation share the world's existing bounded 3D emitter pool.
internal static partial class WildAudio
{
    private static readonly Dictionary<string,AudioStreamWav> Cache = [];

    internal static AudioStreamWav Make(string source)
    {
        if (!Cache.TryGetValue(source,out var clip)) Cache[source]=clip=Generate(source);
        return clip;
    }

    private static AudioStreamWav Generate(string source)
    {
        const int rate = 22050;
        if (Calls.TryGetValue(source,out var call))
            return new AudioStreamWav { Format = (AudioStreamWav.FormatEnum)1, MixRate=rate, Data=CallSamples(call,rate) };
        int count = source switch { "wolf" => rate*2, "cow" or "horse" => rate*3/2,
            "growl" or "bees" or "sheep" => rate, "splash" or "net" => rate*2/3, "bird" or "duck" or "rifle" => rate/2, _ => rate/3 };
        var samples = new byte[count * 2];
        Random rng = new(439);
        float phase = 0, noise = 0, bass = 0;
        for (int i = 0; i < count; i++)
        {
            float t = (float)i / count;
            float envelope = MathF.Sin(MathF.PI*t);
            noise = .7f*noise + .3f*(2*rng.NextSingle()-1);
            bass = .88f*bass + .12f*noise;
            float sample;
            if (source == "splash")
                sample = ((noise+.45f*bass)*MathF.Exp(-5*t) +
                    .25f*(noise-bass)*MathF.Sin(43*t)*envelope +
                    .06f*MathF.Sin((2900+1600*t)*t)*MathF.Exp(-19*Math.Abs(t-.37f))) * Math.Min(1,t*60)*.66f;
            else if (source is "rifle" or "knife" or "trap" or "leaves" or "spear" or "net")
            {
                float scrape = noise-bass;
                float strike = MathF.Exp(-Math.Abs(t-.68f)*34);
                float attack = Math.Min(1,t*180);
                sample = source switch
                {
                    "rifle" => attack*MathF.Exp(-t*8)*(noise+2.1f*bass+.4f*MathF.Sin(t*(530-180*t))),
                    "knife" => envelope*(scrape*Math.Abs(MathF.Sin(t*7))+.08f*MathF.Sin(t*(1600+420*t))),
                    "trap" => strike*(1.8f*noise+.41f*MathF.Sin(800*t)) + .5f*scrape*envelope,
                    "leaves" => envelope*scrape*(.34f+.25f*MathF.Sin(t*30)+.17f*MathF.Cos(t*80)),
                    "net" => envelope*(bass*.75f + noise*(.32f+.27f*MathF.Sin(22*t))+.05f*MathF.Sin(t*(1040+580*t))),
                    _ => envelope*(bass*1.3f+.18f*MathF.Sin((1500-510*t)*t)) + 1.4f*strike*bass
                };
            }
            else
            {
                float frequency = source switch
                {
                    "bird" => 2750 + 720*MathF.Sin(t*16),
                    "cow" => 104 + 54*envelope + 3*MathF.Sin(30*t),
                    "sheep" => 298 + 45*envelope + 27*MathF.Sin(65*t),
                    "duck" => 390 - 164*((t*2)%1),
                    "growl" => 93+22*MathF.Sin(t*12)+bass*90,
                    "horse" => 430+335*envelope-210*t+47*MathF.Sin(78*t),
                    "bees" => 222+9*MathF.Sin(t*16),
                    _ => 285 + 138*MathF.Sqrt(envelope) + 5*MathF.Sin(t*47)
                };
                phase += MathF.Tau * frequency/rate;
                float strength = source switch
                {
                    "bird" => MathF.Pow(MathF.Sin(3*MathF.PI*t),4),
                    "duck" => Math.Abs(MathF.Sin(MathF.Tau*t)),
                    "growl" => .75f + .25f*MathF.Sin(t*96),
                    "horse" or "sheep" => .74f+.24f*MathF.Sin(t*72),
                    "bees" => .44f+.18f*MathF.Sin(t*41),
                    _ => .9f
                };
                float rough = source switch { "bird" or "wolf"=>0, "growl" => .7f, _ => .21f };
                sample = envelope*strength*(.36f*MathF.Sin(phase)+.084f*MathF.Sin(phase*2)+noise*.045f+
                    rough*(.65f*MathF.Sin(phase*3)+.4f*MathF.Sin(phase*5)+bass));
            }
            if (source == "bees")
                sample = envelope*(.075f*MathF.Sin(phase) + .066f*MathF.Sin(phase*1.07f) +
                    .049f*MathF.Sin(phase*2.03f)+.03f*MathF.Sin(phase*4.15f) + .06f*noise);
            if (source is "trap" or "spear" or "knife") sample *= .72f;
            short wave = (short)(Math.Clamp(sample,-.97f,.97f)*short.MaxValue);
            samples[2*i] = (byte)wave;
            samples[2*i+1] = (byte)(wave >> 8);
        }
        return new AudioStreamWav { Format = (AudioStreamWav.FormatEnum)1, MixRate = rate, Data = samples };
    }
}
