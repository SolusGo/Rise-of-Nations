using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal sealed class NationVisuals(IReadOnlyList<Nation> nations)
{
    private readonly List<Texture2D> _flags = [];
    private readonly List<Color> _colors = [];

    public Color Color(int nation)
    {
        while (_colors.Count <= nation) _colors.Add(new Color(nations[_colors.Count].Profile!.Color));
        return _colors[nation];
    }
    public Texture2D Flag(int nation)
    {
        while (_flags.Count <= nation) _flags.Add(NationFlags.Texture(nations[_flags.Count].Profile!));
        return _flags[nation];
    }
}

internal static class NationFlags
{
    public static ImageTexture Texture(NationProfile profile) => Render(profile, thumbnail: false);
    public static ImageTexture Thumbnail(NationProfile profile) => Render(profile, thumbnail: true);

    private static ImageTexture Render(NationProfile profile, bool thumbnail)
    {
        int width = thumbnail ? 32 : 240, height = thumbnail ? 20 : 150;
        if (profile.FlagPng is { Length: > 0 } bytes)
        {
            using var imported = new Image();
            if (imported.LoadPngFromBuffer(bytes) == Error.Ok)
            {
                // Composite before filtering so partially transparent edges keep the chosen colour at every size.
                imported.Convert(Image.Format.Rgba8);
                using var backed = Image.CreateEmpty(imported.GetWidth(), imported.GetHeight(), false, Image.Format.Rgba8);
                backed.Fill(new Color(profile.FlagBackground ?? profile.Accent));
                backed.BlendRect(imported, new Rect2I(Vector2I.Zero, imported.GetSize()), Vector2I.Zero);
                if (thumbnail)
                {
                    float scale = Math.Min((float)width / imported.GetWidth(), (float)height / imported.GetHeight());
                    backed.Resize(Math.Max(1, Mathf.RoundToInt(imported.GetWidth() * scale)),
                        Math.Max(1, Mathf.RoundToInt(imported.GetHeight() * scale)), Image.Interpolation.Bilinear);
                }
                return ImageTexture.CreateFromImage(backed);
            }
        }

        var image = Image.CreateEmpty(width, height, false, Image.Format.Rgba8);
        Color main = new(profile.Color), accent = new(profile.Accent);
        Color pale = main.Lerp(new Color("#fbf0ce"), 0.8f);
        for (int y = 0; y < height; y++)
        for (int x = 0; x < width; x++)
        {
            float u = (x + 0.5f) / width;
            float v = (y + 0.5f) / height;
            float dx = (u - 0.5f) * width / height, dy = v - 0.5f;
            var color = profile.FlagStyle switch
            {
                FlagStyle.Sunburst => Sun(dx, dy) ? main : accent,
                FlagStyle.Chevron => u < 0.19f + 0.64f * (0.5f - Math.Abs(dy)) ? pale :
                    u < 0.26f + 0.64f * (0.5f - Math.Abs(dy)) ? accent : main,
                FlagStyle.Cross => Math.Abs(u - 0.36f) < 0.043f || Math.Abs(dy) < 0.055f ? pale :
                    Math.Abs(u - 0.36f) < 0.082f || Math.Abs(dy) < 0.11f ? accent : main,
                FlagStyle.Bicolor => Math.Abs(dx) + Math.Abs(dy) < 0.16f ? pale : v < 0.5f ? main : accent,
                FlagStyle.Tricolor => u < 1f / 3 ? accent : u < 2f / 3 ? pale : main,
                _ => Math.Abs(u + v - 1) < 0.055f ? pale : u + v < 1 ? main : accent
            };
            image.SetPixel(x, y, color);
        }
        return ImageTexture.CreateFromImage(image);
    }

    public static byte[] ReadFile(string path)
    {
        string extension = Path.GetExtension(path).ToLowerInvariant();
        if (extension is not (".png" or ".jpg" or ".jpeg" or ".webp"))
            throw new InvalidDataException("Choose a PNG, JPG, JPEG or WebP image.");
        if (new FileInfo(path).Length > 16 * 1024 * 1024)
            throw new InvalidDataException("Choose an image smaller than 16 MB.");
        var image = new Image();
        if (image.Load(path) != Error.Ok || image.IsEmpty())
            throw new InvalidDataException("The selected flag image could not be opened.");
        if (image.GetWidth() < 2 || image.GetHeight() < 2)
            throw new InvalidDataException("The flag needs a width and height of at least two pixels.");
        float scale = Math.Min(1, 480f / Math.Max(image.GetWidth(), image.GetHeight()));
        if (scale < 1)
            image.Resize(Math.Max(1, Mathf.RoundToInt(image.GetWidth() * scale)),
                Math.Max(1, Mathf.RoundToInt(image.GetHeight() * scale)), Image.Interpolation.Lanczos);
        image.Convert(Image.Format.Rgba8);
        return image.SavePngToBuffer();
    }

    public static TextureRect Add(Node parent, Vector2 size, Texture2D? texture = null)
    {
        var flag = new TextureRect
        {
            Texture = texture, CustomMinimumSize = size, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = Control.MouseFilterEnum.Ignore
        };
        parent.AddChild(flag);
        return flag;
    }

    private static bool Sun(float x, float y)
    {
        float r = MathF.Sqrt(x * x + y * y);
        if (r < 0.125f) return true;
        if (r is < 0.16f or > 0.27f) return false;
        return MathF.Abs(MathF.Sin(MathF.Atan2(y, x) * 8)) < 0.28f;
    }
}
