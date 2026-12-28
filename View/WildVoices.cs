namespace Sovereign.View;

internal static partial class WildAudio
{
    // Each syllable has its own attack and release. Noise, uneven pulses and
    // pitch slides distinguish a snort from a sustained call at the same pitch.
    private readonly record struct Syllable(float Start,float Length,float From,float To,
        float Harmonics, float Air, float Tremor, float Gain=1);

    private static readonly Dictionary<string,Syllable[]> Calls = new()
    {
        ["hen"] = [new(0,.10f,730,380,.6f,.3f,.1f),new(.15f,.084f,660,380,.55f,.35f,.1f),
            new(.39f,.23f,600,295,.57f,.24f,.28f)],
        ["goose"] = [new(0,.31f,396,263,.92f,.33f,.18f),new(.43f,.39f,344,211,.94f,.22f,.13f)],
        ["dog"] = [new(0,.22f,264,89,.93f,.49f,.16f),new(.31f,.28f,289,79,.88f,.47f,.28f,.77f)],
        ["pig"] = [new(0,.21f,78,110,.82f,.34f,.6f),new(.31f,.25f,150,85,.85f,.38f,.66f)],
        ["goat"] = [new(0,.69f,416,244,.71f,.24f,.91f),new(.78f,.18f,341,228,.67f,.23f,.7f,.67f)],
        ["donkey"] = [new(0,.56f,252,588,.74f,.2f,.26f),new(.57f,.77f,170,77,.92f,.48f,.62f)],
        ["camel"] = [new(0,1.19f,153,67,.73f,.32f,.78f)],
        ["llama"] = [new(0,.94f,222,183,.17f,.13f,.19f)],
        ["alpaca"] = [new(0,.36f,562,355,.32f,.15f,.36f),new(.52f,.31f,540,317,.31f,.17f,.2f,.77f)],
        ["stag"] = [new(0,.31f,202,523,.72f,.32f,.18f),new(.26f,.88f,545,259,.5f,.18f,.29f)],
        ["trumpet"] = [new(0,.39f,272,532,.92f,.28f,.26f),new(.33f,.83f,518,177,.89f,.32f,.31f)],
        ["lion"] = [new(0,.89f,123,52,.95f,.41f,.72f),new(.92f,.41f,101,58,.89f,.46f,.64f,.74f)],
        ["fox"] = [new(0,.28f,881,449,.42f,.48f,.25f),new(.4f,.19f,726,408,.31f,.37f,.3f,.64f)],
        ["buffalo"] = [new(0,.69f,138,74,.68f,.5f,.22f)],
        ["reindeer"] = [new(0,.042f,1110,851,.32f,.76f,.34f),new(.15f,.038f,1188,706,.4f,.73f,.27f),
            new(.42f,.046f,1090,814,.32f,.81f,.25f),new(.56f,.036f,950,755,.24f,.77f,.29f)],
        ["tiger"] = [new(0,.23f,105,66,.79f,.58f,.62f),new(.32f,.18f,111,64,.81f,.55f,.48f)],
        ["oars"] = [new(0,.4f,158,80,.44f,.97f,.29f),new(.54f,.33f,138,73,.38f,.97f,.31f,.72f)],
        ["trawler"] = [new(0,1.49f,54,103,.77f,.46f,.95f)]
    };

    private static byte[] CallSamples(Syllable[] call,int rate)
    {
        var random = new Random(6031);
        var pcm = new float[(int)MathF.Ceiling(rate*(call[^1].Start+call[^1].Length))];
        float peak=0;
        foreach (var s in call)
        {
            float phase=0,air=0,breath=0,throat=0;
            bool stroke=s.Air>.95f;
            bool low=s.From<180;
            float rise=low ? Math.Min(.16f,s.Length*.32f) : .019f;
            int start=(int)(s.Start*rate),length=(int)(s.Length*rate);
            for(int i=0;i<length;i++)
            {
                float t=(float)i/length, seconds=(float)i/rate;
                air=.69f*air+.31f*(random.NextSingle()*2-1);
                breath=.91f*breath+.09f*air;
                float tremor=MathF.Sin(seconds*(s.From>170?66:113)+4*breath);
                float frequency=s.From+(s.To-s.From)*t+.07f*s.From*MathF.Sin(MathF.PI*t);
                phase+=MathF.Tau/rate*frequency*(1+s.Tremor*.11f*tremor+.29f*s.Air*breath);
                float voice=.74f*MathF.Sin(phase) + s.Harmonics*(.55f*MathF.Sin(phase*2)+
                    .4f*MathF.Sin(phase*3)+.27f*MathF.Sin(phase*5)+.12f*MathF.Sin(phase*8));
                // A breath builds up more slowly than an impact. For an oar
                // use the higher, rippling wash as the blade leaves the water.
                throat+=.12f*(breath-throat);
                float noise=stroke ? (air-breath)*(.74f+.26f*MathF.Sin(seconds*48))
                    : low ? 2.2f*throat+.46f*air : 1.6f*air;
                float attack=Math.Min(1,seconds/rise);
                attack*=attack*(3-2*attack);
                float envelope=attack*(1-t)*(.73f+.27f*s.Tremor*tremor);
                float value=pcm[start+i]+=s.Gain*envelope*(voice*(1-s.Air)+noise*s.Air);
                peak=Math.Max(peak,Math.Abs(value));
            }
        }
        var bytes=new byte[pcm.Length*2];
        float gain=.64f*short.MaxValue/Math.Max(.15f,peak);
        for(int i=0;i<pcm.Length;i++)
        {
            short sample=(short)(gain*pcm[i]);
            bytes[2*i]=(byte)sample;
            bytes[2*i+1]=(byte)(sample>>8);
        }
        return bytes;
    }
}
