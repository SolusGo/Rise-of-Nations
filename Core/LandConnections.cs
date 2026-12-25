namespace Sovereign.Core;

public sealed partial class Navigation
{
    private int[]? _land;

    // This only rejects disconnected terrain. Roads, walls, access and the
    // final approach are still checked by the normal movement search.
    internal bool ConnectedByLand(Point from, Point to)
    {
        if (from.DistanceTo(to) < Spacing) return true;
        _land ??= LabelLand();
        int Region(Point p)
        {
            int x = (int)MathF.Round((p.X + _terrain.Half) / Spacing);
            int y = (int)MathF.Round((p.Y + _terrain.Half) / Spacing);
            if (Open(x, y)) return _land[y * Size + x];
            int cell = Anchor(p, null);
            return cell < 0 ? 0 : _land[cell];
        }
        int first = Region(from), second = Region(to);
        return first != 0 && second != 0 ? first == second : Clear(from, to);
    }

    private int[] LabelLand()
    {
        var labels = new int[_open.Length];
        var queue = new Queue<int>();
        int component = 0;
        for (int start = 0; start < labels.Length; start++)
        {
            if (!_open[start] || labels[start] != 0) continue;
            labels[start] = ++component;
            queue.Enqueue(start);
            while (queue.TryDequeue(out int current))
            {
                foreach (var (dx, dy) in Offsets)
                {
                    int x = current % Size + dx, y = current / Size + dy;
                    int next = y * Size + x;
                    if (!Open(x, y) || labels[next] != 0) continue;
                    labels[next] = component;
                    queue.Enqueue(next);
                }
            }
        }
        return labels;
    }
}

public sealed partial class Simulation
{
    private bool SameShore(Point from, Point to) =>
        State.World.Geography != Geography.Archipelago || Navigation.ConnectedByLand(from, to);
}
