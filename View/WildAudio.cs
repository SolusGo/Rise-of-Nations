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
            "skirmish" => rate*3/2, "gun-trail" or "bow-draw" or "shield-rise"=>rate*2/3,
            "growl" or "bees" or "sheep" or "cheer" or "withdraw" or "rally" => rate, "splash" or "net" => rate*2/3, "bird" or "duck" or "rifle" => rate/2, _ => rate/3 };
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
            if(source is "shield-rise" or "bow-draw" or "gun-trail" or "withdraw" or "rally" or "cheer" or "skirmish")
            {
                // Noise, resonances and several irregularly spaced transients make a group response.
                // Local envelopes and the seeded generator keep playback independent of the simulation.
                float now=i/(float)rate;
                float Knock(float start,float decay,float frequency)
                {
                    float age=now-start;
                    return age<=0?0:MathF.Exp(-age*decay)*Math.Min(1,age*1300)*
                        (.42f*MathF.Sin(MathF.Tau*age*(frequency-47*age))+.73f*noise+.41f*bass);
                }
                float scrape=(noise-bass)*(.48f+.37f*MathF.Sin(t*59))+.42f*bass;
                sample=source switch
                {
                    "shield-rise"=>.65f*scrape*envelope+Knock(.18f,25,209)+.65f*Knock(.24f,21,677)+.41f*Knock(.42f,27,314),
                    "bow-draw"=>.62f*scrape*envelope+.11f*MathF.Sin(t*(910+650*t))*envelope*envelope+
                        .38f*Knock(.44f,49,870),
                    "gun-trail"=>Knock(.01f,14,87)+.67f*Knock(.14f,34,562)+.9f*Knock(.45f,20,132)+.28f*scrape*envelope,
                    "skirmish"=>1.84f*bass*envelope+.31f*noise*envelope+.55f*Knock(.1f,9,85)+.36f*Knock(.34f,23,560)+
                        .51f*Knock(.87f,18,180)+.38f*Knock(1.2f,30,408),
                    "rally"=>Knock(.015f,17,98)+Knock(.135f,14,113)+.77f*Knock(.52f,13,106)+.37f*scrape*envelope,
                    "withdraw"=>Knock(.05f,8,132)+.67f*Knock(.40f,12,87)+Knock(.55f,12,93)+.4f*bass*envelope,
                    _=>envelope*(1.74f*bass+.45f*noise)+.48f*Knock(.21f,20,379)+.65f*Knock(.32f,28,307)+.54f*Knock(.74f,26,273)
                };
            }
            else if(source is "gallop" or "brace")
            {
                float Hit(float delay,float pitch)
                {
                    float age=i/(float)rate-delay;
                    return age<0?0:MathF.Exp(-age*35)*Math.Min(1,age*900)*
                        (.4f*MathF.Sin(MathF.Tau*age*(pitch-110*age))+.42f*noise+.8f*bass);
                }
                sample=source=="gallop"?Hit(0,126)+.85f*Hit(.074f,97):
                    Hit(0,285)+Hit(.037f,318)+.6f*Hit(.107f,220)+.28f*noise*envelope;
            }
            else if (source == "splash")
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
