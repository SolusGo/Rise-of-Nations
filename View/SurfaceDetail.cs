using Godot;
using Sovereign.Core;

namespace Sovereign.View;

// One seamless, mipmapped set of brush marks shared by ground, coast,
// foliage and buildings. The noise lattice wraps even at the coarsest octave.
internal static class SurfaceDetail
{
    private static ImageTexture? _tile;
    public static ImageTexture Tile => _tile ??= Bake();

    private static ImageTexture Bake()
    {
        const int size = 512;
        var rng = new Random(2801);
        var lattice = new float[size * size];
        for (int i = 0; i < lattice.Length; i++) lattice[i] = rng.NextSingle();
        float Noise(int x, int y, int cells)
        {
            float u = x * cells / (float)size, v = y * cells / (float)size;
            int i = (int)u, j = (int)v;
            u -= i; v -= j;
            u *= u * (3 - 2 * u); v *= v * (3 - 2 * v);
            int right = (i + 1) % cells, next = (j + 1) % cells;
            return Mathf.Lerp(Mathf.Lerp(lattice[j * size + i], lattice[j * size + right], u),
                Mathf.Lerp(lattice[next * size + i], lattice[next * size + right], u), v);
        }
        var data = new byte[size * size * 4];
        for (int y = 0; y < size; y++)
        for (int x = 0; x < size; x++)
        {
            int i = (y * size + x) * 4;
            data[i] = (byte)(255 * (.58f * Noise(x, y, 8) + .29f * Noise(x, y, 16) + .13f * Noise(x, y, 32)));
            data[i + 1] = (byte)(255 * (.53f * Noise(x, y, 55) + .3f * Noise(x, y, 121) + .17f * Noise(x, y, 244)));
            data[i + 2] = 120;
            data[i + 3] = (byte)(255 * lattice[i / 4]);
        }
        // Pairs of lit and shaded strokes read as individual blades up close.
        for (int i = 0; i < 35000; i++)
        {
            float x = rng.Next(size), y = rng.Next(size);
            float a = rng.NextSingle() * 3.8f + 1.56f;
            float dx = MathF.Cos(a), dy = MathF.Sin(a);
            int n = rng.Next(2, 11);
            for (int j = 0; j < n; j++)
            {
                int u = (int)x & (size - 1), v = (int)y & (size - 1);
                data[(v * size + u) * 4 + 2] = (byte)(108 + j * 142 / n);
                data[(((v + 1) % size) * size + u) * 4 + 2] = (byte)(40 + j * 65 / n);
                x += dx; y += dy; dx += .04f;
            }
        }
        using var image = Image.CreateFromData(size, size, false, Image.Format.Rgba8, data);
        image.GenerateMipmaps();
        return ImageTexture.CreateFromImage(image);
    }
}

// R stores the strength of worn soil, G the soft contact shadow. This map
// follows the same visibility and demolition rules as the buildings themselves.
internal sealed partial class Landscape
{
    private const int MaskSize = 1024;
    private readonly byte[] _wear = new byte[MaskSize * MaskSize * 2];
    private ImageTexture _plots = null!;

    private void GroundMark(Point at, float width, float depth, float feather, float dirt, float shade)
    {
        float scale = MaskSize / (2 * Terrain.Half);
        float cx = at.X * scale + (MaskSize - 1) * .5f, cy = at.Y * scale + (MaskSize - 1) * .5f;
        float w = width * scale, h = depth * scale, r = feather * scale;
        int firstX = Math.Max(0, (int)(cx - w - r)), lastX = Math.Min(MaskSize - 1, (int)(cx + w + r));
        int firstY = Math.Max(0, (int)(cy - h - r)), lastY = Math.Min(MaskSize - 1, (int)(cy + h + r));
        for (int y = firstY; y <= lastY; y++)
        for (int x = firstX; x <= lastX; x++)
        {
            float dx = Math.Max(0, Math.Abs(x - cx) - w), dy = Math.Max(0, Math.Abs(y - cy) - h);
            float falloff = 1 - Math.Min(1, (dx * dx + dy * dy) / (r * r));
            int i = (y * MaskSize + x) * 2;
            _wear[i] = Math.Max(_wear[i], (byte)(255 * dirt * falloff));
            _wear[i + 1] = Math.Max(_wear[i + 1], (byte)(255 * shade * falloff * falloff));
        }
    }

    private void UpdateGround()
    {
        Array.Clear(_wear);
        foreach (int id in _visiblePlots)
        {
            var site = game.State.Buildings[id];
            if (PlotArea(site) is not Footprint plot) continue;
            float x = plot.HalfExtents.X, y = plot.HalfExtents.Y;
            if (site.Kind == BuildingKind.Pasture)
            {
                GroundMark(plot.Center, x, y, .74f, .08f, .1f);
                GroundMark(site.Position + new Point(0, 2.27f), .44f, .21f, 1.28f, .84f, .21f);
                continue;
            }
            GroundMark(plot.Center, x, y, 2.05f, .98f, .16f);
            GroundMark(plot.Center, x * .91f, y * .91f, .97f, .72f, .94f);
            if (site.Kind is BuildingKind.Farm or BuildingKind.Wall) continue;
            Point front = game.BuildingEntrance(site);
            GroundMark(front + new Point(0, .62f), .32f, .94f, 1.48f, 1, .09f);
        }
        _wear.CopyTo(_plotWear, 0);
        foreach (var tree in game.Trees) TreeShade(tree);
        UploadWear();
    }

    private readonly byte[] _plotWear = new byte[MaskSize * MaskSize * 2];

    private void TreeShade(ForestTree tree)
    {
        if (tree.Loads > 0) GroundMark(tree.Position, 0, 0, tree.Harvestable ? 2.35f : .78f, .18f, .82f);
    }

    // Redraw overlapping shadows in just the affected patch and submit one
    // mask per frame, even if several foresters finish together.
    private void UpdateTreeShade()
    {
        float scale = MaskSize / (2 * Terrain.Half);
        int r = Mathf.CeilToInt(2.35f * scale) + 1;
        foreach (int id in _treeUpdates)
        {
            Point at = game.Trees[id - 1].Position;
            int x = (int)(at.X * scale + MaskSize * .5f), y = (int)(at.Y * scale + MaskSize * .5f);
            int x0 = Math.Max(0, x - r), x1 = Math.Min(MaskSize - 1, x + r);
            for (int row = Math.Max(0, y - r); row <= Math.Min(MaskSize - 1, y + r); row++)
            {
                int start = (row * MaskSize + x0) * 2;
                Array.Copy(_plotWear, start, _wear, start, (x1 - x0 + 1) * 2);
            }
            foreach (var nearby in game.TreesAround(at, (r + 1) / scale + 2.35f)) TreeShade(nearby);
        }
        UploadWear();
    }

    private void UploadWear()
    {
        using var mask = Image.CreateFromData(MaskSize, MaskSize, false, Image.Format.Rg8, _wear);
        _plots.Update(mask);
    }

    private Footprint? PlotArea(Building site) =>
        site.Kind == BuildingKind.Road ? null : game.TreeClearance(site);
}
