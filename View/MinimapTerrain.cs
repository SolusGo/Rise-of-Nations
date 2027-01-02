using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal sealed partial class Minimap
{
    // Keep the topography static and repaint only changed trees. Scouting and
    // territory use a separate transparent layer at their own update rates.
    private const int Pixels = 512;
    private const int OverlaySize = 256;
    private ImageTexture _ground = null!;
    private ImageTexture? _overlay;
    private readonly byte[] _tint = new byte[OverlaySize * OverlaySize * 4];
    private readonly int[] _owners = new int[OverlaySize * OverlaySize];
    private int _revision = -1;
    private bool _coloured;

    private byte[] _land = [], _relief = [];
    private readonly int[] _treeCover = new int[Pixels * Pixels];
    private readonly HashSet<int> _canopy = [];
    private bool _repaintTrees;

    private void UpdateForest(ForestTree tree)
    {
        // Overlapping crowns retain their tint until the last tree falls.
        if (tree.Harvestable ? !_canopy.Add(tree.Id) : !_canopy.Remove(tree.Id)) return;
        float scale = Pixels / (_sim.Terrain.Half * 2);
        float cx = (tree.Position.X + _sim.Terrain.Half) * scale - .5f;
        float cy = (tree.Position.Y + _sim.Terrain.Half) * scale - .5f;
        float radius = Math.Max(.8f, 1.85f * tree.Size * scale);
        for (int y = Math.Max(0, (int)(cy - radius)); y <= Math.Min(Pixels - 1, cy + radius); y++)
        for (int x = Math.Max(0, (int)(cx - radius)); x <= Math.Min(Pixels - 1, cx + radius); x++)
        {
            if ((x - cx) * (x - cx) + (y - cy) * (y - cy) > radius * radius) continue;
            int i = y * Pixels + x;
            _treeCover[i] += tree.Harvestable ? 1 : -1;
            if (_treeCover[i] == 0) Array.Copy(_land, i * 3, _relief, i * 3, 3);
            else
            {
                float darkness = _treeCover[i] > 1 ? .45f : .65f;
                _relief[i*3] = (byte)(_land[i*3] * darkness * .74f);
                _relief[i*3+1] = (byte)(_land[i*3+1] * darkness);
                _relief[i*3+2] = (byte)(_land[i*3+2] * darkness);
            }
        }
        _repaintTrees = true;
    }

    private ImageTexture Relief(Terrain terrain)
    {
        float step = terrain.Half * 2 / Pixels;
        var heights = new float[Pixels * Pixels];
        var pixels = new byte[heights.Length * 3];
        for (int y = 0; y < Pixels; y++)
        for (int x = 0; x < Pixels; x++)
            heights[y * Pixels + x] = terrain.Height(new Point(
                (x + .5f) * step - terrain.Half, (y + .5f) * step - terrain.Half));

        Color deep = new("#102d48"), shoal = new("#257189"), surf = new("#69b9bb");
        Color grass = new("#83a66c"), stone = new("#bbad84"), sand = new("#e3ce96");
        for (int y = 0; y < Pixels; y++)
        for (int x = 0; x < Pixels; x++)
        {
            int i = y * Pixels + x;
            float h = heights[i];
            Color colour;
            if (h <= 0)
            {
                colour = shoal.Lerp(deep, Math.Clamp(-h / 10, 0, 1));
                if (h > -step) colour = colour.Lerp(surf, .8f);
            }
            else
            {
                float west = heights[x > 0 ? i - 1 : i], east = heights[x + 1 < Pixels ? i + 1 : i];
                float north = heights[y > 0 ? i - Pixels : i], south = heights[y + 1 < Pixels ? i + Pixels : i];
                float slope = Math.Clamp((east + south - west - north) / (step * 5), -.32f, .24f);
                colour = grass.Lerp(stone, Math.Clamp((h - 7) / 11, 0, 1));
                float dx = east - west, dy = south - north;
                float limit = 2 * step * terrain.MaximumGrade;
                if (dx * dx + dy * dy >= limit * limit) colour = new Color("#716969");
                if (h < 1.25f * step || Math.Min(Math.Min(north, south), Math.Min(west, east)) <= 0)
                    colour = sand;
                else colour = slope < 0 ? colour.Darkened(-slope) : colour.Lightened(slope);
            }
            Store(pixels, i * 3, colour);
        }
        _land = pixels;
        _relief = (byte[])pixels.Clone();
        foreach (var tree in _sim.Trees) UpdateForest(tree);
        _repaintTrees = false;
        using var image = Image.CreateFromData(Pixels, Pixels, false, Image.Format.Rgb8, _relief);
        return ImageTexture.CreateFromImage(image);
    }

    private static void Store(byte[] pixels, int offset, Color colour)
    {
        pixels[offset] = (byte)colour.R8;
        pixels[offset + 1] = (byte)colour.G8;
        pixels[offset + 2] = (byte)colour.B8;
    }

    private void DrawTerrain(bool masked, bool viewpointChanged)
    {
        var rect = new Rect2(Vector2.Zero, Size);
        if (_repaintTrees)
        {
            using var image = Image.CreateFromData(Pixels, Pixels, false, Image.Format.Rgb8, _relief);
            _ground.Update(image);
            _repaintTrees = false;
        }
        DrawTextureRectRegion(_ground, rect, new Rect2(_origin * Pixels, Vector2.One * Pixels / Zoom));
        if (!Political && !masked)
        {
            _coloured = false;
            return;
        }
        if (_overlay is null || viewpointChanged || _coloured != Political || Political && _revision != _sim.Borders.Revision)
        {
            _coloured = Political;
            _revision = _sim.Borders.Revision;
            uint unknown = Packed(Fog), remembered = Packed(Fog, 133);
            var tint = System.Runtime.InteropServices.MemoryMarshal.Cast<byte, uint>(_tint);
            if (Political) Array.Fill(_owners, -1);
            for (int y = 0; y < OverlaySize; y++)
            for (int x = 0; x < OverlaySize; x++)
            {
                int i = y * OverlaySize + x;
                var point = World(new Vector2(x + .5f, y + .5f) / OverlaySize);
                Sight sight = masked ? _sim.VisibilityAt(_sim.ObservationNation, point) : Sight.Visible;
                tint[i] = sight switch { Sight.Unexplored => unknown, Sight.Remembered => remembered, _ => 0u };
                if (Political && sight == Sight.Visible) _owners[i] = _sim.Borders.OwnerAt(point);
            }
            if (Political)
            {
                for (int i = 0; i < _owners.Length; i++)
                {
                    int owner = _owners[i];
                    if (owner < 0) continue;
                    bool edge = i < OverlaySize || i >= _owners.Length - OverlaySize ||
                        i % OverlaySize == 0 || i % OverlaySize == OverlaySize - 1 || _owners[i - 1] != owner || _owners[i + 1] != owner ||
                        _owners[i - OverlaySize] != owner || _owners[i + OverlaySize] != owner;
                    var colour = _nations.Color(owner);
                    Store(_tint, i * 4, edge ? colour.Lightened(.44f) : colour);
                    _tint[i * 4 + 3] = edge ? (byte)255 : (byte)171;
                }
            }
            using var image = Image.CreateFromData(OverlaySize, OverlaySize, false, Image.Format.Rgba8, _tint);
            if (_overlay is null) _overlay = ImageTexture.CreateFromImage(image);
            else _overlay.Update(image);
        }
        DrawTextureRectRegion(_overlay, rect, new Rect2(_origin * OverlaySize, Vector2.One * OverlaySize / Zoom));
    }
}
