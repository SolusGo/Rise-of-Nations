namespace Sovereign.Core;

// A proximity test has no ordering requirement. Wrap the one-metre cells to
// bound memory even for huge maps, and resolve collisions by exact distance.
internal sealed class TrafficGrid
{
    private const float Spacing = .45f;
    private const int Side = 256;
    private readonly int[] _heads = new int[Side * Side];
    private readonly List<int> _occupied = [];
    private readonly record struct Link(Citizen Person, int Next);
    private Link[] _links = new Link[256];
    private int _count;

    private static int Cell(int x, int y) => (x & (Side - 1)) | ((y & (Side - 1)) * Side);
    private static int Cell(Point p) => Cell((int)MathF.Floor(p.X), (int)MathF.Floor(p.Y));

    internal void Clear()
    {
        foreach (int cell in _occupied) _heads[cell] = 0;
        _occupied.Clear();
        Array.Clear(_links, 1, _count);
        _count = 0;
    }

    internal void Add(Citizen person)
    {
        int cell = Cell(person.Position);
        if (_heads[cell] == 0) _occupied.Add(cell);
        if (++_count == _links.Length) Array.Resize(ref _links, _links.Length * 2);
        _links[_count] = new(person, _heads[cell]);
        _heads[cell] = _count;
    }

    // Movement is sequential and ignores the traveler. Publish the final
    // position before the next traveler moves. The old link sees the same
    // live position, so it cannot obstruct anyone at the vacated location.
    internal void Moved(Citizen person, Point from)
    {
        if (Cell(from) != Cell(person.Position)) Add(person);
    }

    internal bool RoomToStep(Citizen traveler, Point next)
    {
        int x0 = (int)MathF.Floor(next.X - Spacing), x1 = (int)MathF.Floor(next.X + Spacing);
        int y0 = (int)MathF.Floor(next.Y - Spacing), y1 = (int)MathF.Floor(next.Y + Spacing);
        for (int y = y0; y <= y1; y++)
        for (int x = x0; x <= x1; x++)
        for (int i = _heads[Cell(x, y)]; i != 0; i = _links[i].Next)
        {
            var other = _links[i].Person;
            if (other.Id == traveler.Id || other.Nation != traveler.Nation || other.Health <= 0) continue;
            float gap = (other.Position - next).LengthSquared;
            if (gap < Spacing * Spacing && gap <= (other.Position - traveler.Position).LengthSquared + .0001f)
                return false;
        }
        return true;
    }
}
