using Godot;

namespace Sovereign.View;

// A repeatable field of partly buried stones and fallen leaves. Heights are
// differentiated once here so terrain and roads can share a single sample.
// The wrapped border and mipmaps keep small stones stable on a moving camera.
internal static class GroundRelief
{
    private static ImageTexture? _surface;
    internal static ImageTexture Texture => _surface ??= Make();

    private static ImageTexture Make()
    {
        const int size = 512, wrap = size-1;
        var random = new Random(38191);
        var height = new float[size*size];
        var texels = new byte[height.Length*4];
        static int Index(int x, int y) => (x & wrap) + size*(y & wrap);
        static byte Byte(float t) => (byte)Math.Clamp((int)(t * 255f + .5f),0,255);
        for (int j = 0; j < height.Length; j++)
            height[j] = .24f * random.NextSingle();

        for (int i = 0; i < 6300; i++)
        {
            bool leaf = i >= 5300;
            int x = random.Next(size), y = random.Next(size);
            float a = random.NextSingle()*Mathf.Tau, s = MathF.Sin(a), c = MathF.Cos(a);
            float r = random.NextSingle();
            float wide = leaf ? 2 + 4*r : .72f + 4.8f*r*r*r;
            float slim = wide * (leaf ? .37f : .48f+.47f*random.NextSingle());
            int reach = (int)MathF.Ceiling(wide*1.28f);
            float pigment = .32f + .68f * random.NextSingle();
            for (int dy = -reach; dy <= reach; dy++)
            for (int dx = -reach; dx <= reach; dx++)
            {
                float u = (dx*c+dy*s)/wide;
                float v = (dy*c-dx*s)/slim;
                float shape = leaf ? u*u + MathF.Abs(v+.18f*u*u) : u*u + v*v + .24f*u*v*(u-v);
                if (shape >= 1) continue;
                int index = Index(x+dx,y+dy);
                float rise = MathF.Min(1,(1-shape)*3.6f);
                float rock = MathF.Sqrt(1-shape) * (.28f+.31f*wide);
                if (leaf)
                {
                    texels[index*4+3] = Byte(pigment*rise);
                    height[index] += rise * (.23f + .21f*MathF.Abs(v));
                }
                else if (rock > height[index])
                {
                    texels[index*4+2] = Byte(pigment*rise);
                    height[index] = rock + .22f*random.NextSingle();
                }
            }
        }
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            int at = Index(x,y)*4;
            texels[at] = Byte(.5f+.33f*(height[Index(x-1,y)]-height[Index(x+1,y)]));
            texels[at+1] = Byte(.5f+.33f*(height[Index(x,y-1)]-height[Index(x,y+1)]));
        }
        using var image = Image.CreateFromData(size,size,false,Image.Format.Rgba8,texels);
        image.GenerateMipmaps();
        return ImageTexture.CreateFromImage(image);
    }
}
