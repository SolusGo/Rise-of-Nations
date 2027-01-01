using Godot;

namespace Sovereign.View;

// A repeatable field of partly buried stones and fallen leaves. Heights are
// differentiated once here so terrain and roads can share a single sample.
// The wrapped border and mipmaps keep small stones stable on a moving camera.
internal static class GroundRelief
{
    private static ImageTexture? _surface;
    internal static ImageTexture Texture => _surface ??= Make();

    private static ImageTexture? _fractures;
    internal static ImageTexture Fractures => _fractures ??= BakeFractures();

    // One periodic bed of stone, used at two physical scales on tracks and
    // hillsides. RG stores the bevel slope, B the mortar recess, A the tint.
    // Keeping these together means one filtered sample even at grazing angles.
    private static ImageTexture BakeFractures()
    {
        using var tile = FractureImage();
        return ImageTexture.CreateFromImage(tile);
    }

    internal static Image FractureImage()
    {
        const int side = 512, cells = 16;
        var random = new Random(7819);
        var sites = new Vector3[cells * cells];
        for (int j = 0; j < sites.Length; j++)
            sites[j] = new(.16f + .68f*random.NextSingle(), .16f + .68f*random.NextSingle(), random.NextSingle());

        static byte Pack(float n) => (byte)Math.Clamp((int)(n * 255 + .5f), 0, 255);
        var data = new byte[side * side * 4];
        for (int y = 0; y < side; y++)
        for (int x = 0; x < side; x++)
        {
            float u = (x + .5f) * cells / side, v = (y + .5f) * cells / side;
            int col = (int)u, row = (int)v;
            float first = 8, next = 8, tone = 0;
            Vector2 centre = default, other = default;
            for (int j = row-1; j <= row+1; j++)
            for (int i = col-1; i <= col+1; i++)
            {
                var site = sites[(j & (cells-1))*cells + (i & (cells-1))];
                Vector2 delta = new(u-i-site.X, v-j-site.Y);
                float d = delta.LengthSquared();
                if (d >= next) continue;
                if (d < first)
                {
                    next = first;
                    other = centre;
                    first = d;
                    centre = delta;
                    tone = site.Z;
                }
                else { next = d; other = delta; }
            }
            var normal = centre-other;
            float inv = 1 / MathF.Max(.001f, normal.Length());
            float distance = (next-first)*.5f*inv;
            float cut = 1 - Mathf.SmoothStep(.008f, .092f, distance + (random.NextSingle()-.5f)*.023f);
            var slope = centre*.112f + normal * (inv*cut*.38f);
            int at = (y*side+x)*4;
            data[at] = Pack(.5f+slope.X);
            data[at+1] = Pack(.5f+slope.Y);
            data[at+2] = Pack(cut);
            data[at+3] = Pack(tone);
        }
        var tile = Image.CreateFromData(side,side,false,Image.Format.Rgba8,data);
        tile.GenerateMipmaps();
        return tile;
    }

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
