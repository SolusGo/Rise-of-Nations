namespace Sovereign.Core;

// Local hints, never part of campaign state. Occupants change index as soon
// as the roster changes. A hint must pass the whole live test on every use.
internal struct StepHints
{
    internal int Straight, Right, Left;
    internal int[]? Detours;
    internal int Revision;
    internal Point From, Next;
    internal bool Clear;
}

// A proximity test has no ordering requirement. Wrap the one-metre cells to
// bound memory even for huge maps, and resolve collisions by exact distance.
internal sealed class TrafficGrid
{
    private const float Spacing = .45f;
    private const int Side = 256;
    private readonly int[] _heads = new int[Side * Side];
    private readonly int[] _slow = new int[Side / 4 * (Side / 4)];
    private readonly List<int> _occupied = [];
    private readonly record struct Link(Citizen Person, int Next);
    private Link[] _links = new Link[256];
    private readonly List<Point> _origins = [];
    private int _count, _previousCount;

    private static int Cell(int x, int y) => (x & (Side - 1)) | ((y & (Side - 1)) * Side);
    private static int Cell(Point p) => Cell((int)MathF.Floor(p.X), (int)MathF.Floor(p.Y));
    private static int District(int x, int y) => ((x & (Side - 1)) >> 2) | (((y & (Side - 1)) >> 2) * (Side / 4));

    internal void Clear()
    {
        if (_occupied.Count >= 4096) Array.Clear(_heads);
        else foreach (int cell in _occupied) _heads[cell] = 0;
        Array.Clear(_slow);
        _occupied.Clear();
        _origins.Clear();
        // Reuse the prefix overwritten by the next census. Only release
        // references past its end, including the previous movement links.
        _previousCount = Math.Max(_previousCount, _count);
        _count = 0;
    }

    internal void Add(Citizen person)
    {
        _origins.Add(person.Position);
        LinkCell(person);
    }

    internal void FinishCensus()
    {
        if (_count < _previousCount) Array.Clear(_links, _count + 1, _previousCount - _count);
        _previousCount = 0;
    }

    internal void IndexOrigins(SpatialIndex<Citizen> index)
    {
        // Census links precede all subsequent cell changes. Keep the old
        // positions and original ID order even if someone has since moved.
        for (int i = 0; i < _origins.Count; i++)
            index.Add(_origins[i], _links[i + 1].Person);
        _origins.Clear();
    }

    private void LinkCell(Citizen person)
    {
        int cell = Cell(person.Position);
        // A walker can gain a tick of wait before the next query. Include
        // them in this upper bound, then check live waits and distances.
        if (person.TrafficWait >= 7)
            _slow[District((int)MathF.Floor(person.Position.X), (int)MathF.Floor(person.Position.Y))]++;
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
        if (Cell(from) != Cell(person.Position)) LinkCell(person);
    }

    // Look for a stationary queue, not a group walking together. A live
    // position may have moved cells since the start of this tick.
    internal bool Congested(int nation, Point ahead, int day)
    {
        // RestedDay must be positive. No queue can include a pedestrian
        // overdue by eight days yet, even in a very dense starting town.
        if (day <= 8) return false;
        int x0 = (int)MathF.Floor(ahead.X - 2), y0 = (int)MathF.Floor(ahead.Y - 2);
        if (_slow[District(x0, y0)] + _slow[District(x0 + 4, y0)] +
            _slow[District(x0, y0 + 4)] + _slow[District(x0 + 4, y0 + 4)] < 6) return false;
        int waiting = 0;
        bool overdue = false;
        for (int y = y0; y <= y0 + 4; y++)
        for (int x = x0; x <= x0 + 4; x++)
        for (int i = _heads[Cell(x, y)]; i != 0; i = _links[i].Next)
        {
            var other = _links[i].Person;
            if (other.Nation != nation || !other.Moving || other.TrafficWait < 8 ||
                (other.Position - ahead).LengthSquared > 4 || Cell(other.Position) != Cell(x, y)) continue;
            overdue |= other.RestedDay > 0 && day - other.RestedDay >= 8;
            if (++waiting >= 6 && overdue) return true;
        }
        return false;
    }

    internal bool RoomToStep(Citizen traveler, Point next)
    {
        int unused = 0;
        return RoomToStep(traveler, next, ref unused);
    }

    private static bool Obstructs(Citizen other, Citizen traveler, Point next)
    {
        if (other == traveler) return false;
        float gap = (other.Position - next).LengthSquared;
        if (gap >= Spacing * Spacing || other.Id == traveler.Id || other.Nation != traveler.Nation || other.Health <= 0)
            return false;
        return gap <= (other.Position - traveler.Position).LengthSquared + .0001f;
    }

    private int FirstBlocker(int x, int y, Citizen traveler, Point next)
    {
        for (int i = _heads[Cell(x, y)]; i != 0; i = _links[i].Next)
            if (Obstructs(_links[i].Person, traveler, next)) return i;
        return 0;
    }

    internal bool RoomToStep(Citizen traveler, Point next, ref int hint)
    {
        if (hint > 0 && hint <= _count && Obstructs(_links[hint].Person, traveler, next)) return false;
        // Check the cell containing the proposed step first. The diameter
        // is less than a metre, so the same search box can touch at most
        // one other column and one other row. Hints never decide priority.
        int x = (int)MathF.Floor(next.X), y = (int)MathF.Floor(next.Y);
        hint = FirstBlocker(x, y, traveler, next);
        if (hint != 0) return false;
        int x1 = (int)MathF.Floor(next.X - Spacing);
        if (x1 == x) x1 = (int)MathF.Floor(next.X + Spacing);
        if (x1 != x) hint = FirstBlocker(x1, y, traveler, next);
        if (hint != 0) return false;
        int y1 = (int)MathF.Floor(next.Y - Spacing);
        if (y1 == y) y1 = (int)MathF.Floor(next.Y + Spacing);
        if (y1 != y)
        {
            hint = FirstBlocker(x, y1, traveler, next);
            if (hint == 0 && x1 != x) hint = FirstBlocker(x1, y1, traveler, next);
        }
        return hint == 0;
    }
}
