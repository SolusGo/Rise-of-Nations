using Godot;

namespace Sovereign.View;

// Short original field sounds generated once. Playback and distance
// attenuation share the world's existing bounded 3D emitter pool.
internal static class WildAudio
{
    internal static AudioStreamWav Make(string source)
    {
        const int rate = 22050;
        int count = source switch { "wolf" => rate*2, "bird" => rate/2, _ => rate/3 };
        var samples = new byte[count * 2];
        Random rng = new(439);
        float phase = 0, noise = 0;
        for (int i = 0; i < count; i++)
        {
            float t = (float)i / count;
            float envelope = MathF.Sin(MathF.PI*t);
            noise = .7f*noise + .3f*(2*rng.NextSingle()-1);
            float sample;
            if (source == "splash")
                sample = noise * (1-t) * Math.Min(1,t*42) * .84f;
            else
            {
                bool bird = source == "bird";
                float frequency = bird ? 2750 + 720*MathF.Sin(t*16) : 285 + 138*MathF.Sqrt(envelope) + 5*MathF.Sin(t*47);
                phase += MathF.Tau * frequency/rate;
                float strength = bird ? MathF.Pow(MathF.Sin(3*MathF.PI*t),4) : .9f;
                sample = envelope*strength*(.36f*MathF.Sin(phase)+.084f*MathF.Sin(phase*2)+noise*.045f);
            }
            short wave = (short)(sample*short.MaxValue);
            samples[2*i] = (byte)wave;
            samples[2*i+1] = (byte)(wave >> 8);
        }
        return new AudioStreamWav { Format = (AudioStreamWav.FormatEnum)1, MixRate = rate, Data = samples };
    }
}
