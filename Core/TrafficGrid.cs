namespace Sovereign.Core;

// Local hints, never part of campaign state. Occupants change index as soon
// as the roster changes. A hint must pass the whole live test on every use.
internal struct StepHints
{
    internal int Straight, Right, Left;
    internal int[]? Detours;
    internal int Revision, Nation;
    internal ulong Passage;
    internal Point From, Next;
    internal bool Clear;
    internal Terrain? SlopeSource;
    internal int SlopeX, SlopeY;
    internal float Slope, MarchSpeed;
}

// A proximity test has no ordering requirement. Wrap the one-metre cells to
// bound memory even for huge maps, and resolve collisions by exact distance.
internal sealed class TrafficGrid
{
    // Street traffic uses the sum of the two body radii. Formations have
    // separate foot and mounted clearance, and buildings use their own bounds.
    private const float WorkerRadius = .16f, SoldierRadius = .225f;
    private const float StreetMargin = 2 * SoldierRadius;

    internal static float StreetSpacingSquared(Citizen a, Citizen b)
    {
        float spacing = (a.Unit is null ? WorkerRadius : SoldierRadius) +
                        (b.Unit is null ? WorkerRadius : SoldierRadius);
        return spacing * spacing;
    }

    private const int Side = 256;
    private readonly int[] _heads = new int[Side * Side];
    private readonly int[] _slow = new int[Side / 4 * (Side / 4)];
    // A one-cell halo covers the largest permitted horse clearance (1 m).
    // Mark only districts touched by that halo. Old marks after a move are
    // conservative and are discarded with the next movement census.
    private readonly bool[] _nearMount = new bool[Side / 4 * (Side / 4)];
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
        Array.Clear(_nearMount);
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
        LinkCell(person, Cell(person.Position));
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

    private void LinkCell(Citizen person, int cell)
    {
        // A walker can gain a tick of wait before the next query. Include
        // them in this upper bound, then check live waits and distances.
        if (person.TrafficWait >= 7)
            _slow[District(cell % Side, cell / Side)]++;
        if (_horseSquared>_footSquared && Simulation.Rider(person))
        {
            int x=cell%Side, y=cell/Side;
            _nearMount[District(x-1,y-1)]=_nearMount[District(x+1,y-1)]=true;
            _nearMount[District(x-1,y+1)]=_nearMount[District(x+1,y+1)]=true;
        }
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
        int next = Cell(person.Position);
        if (Cell(from) != next) LinkCell(person, next);
    }

    // A charge may hit between combat pulses, after a defender crossed a
    // cell boundary. Use the current movement census and live positions.
    internal bool HasChargeContact(Simulation world, Citizen rider, Point facing)
    {
        const float range = 1.6f;
        var p = rider.Position;
        for (int y = (int)MathF.Floor(p.Y-range); y <= (int)MathF.Floor(p.Y+range); y++)
        for (int x = (int)MathF.Floor(p.X-range); x <= (int)MathF.Floor(p.X+range); x++)
        for (int i = _heads[Cell(x, y)]; i != 0; i = _links[i].Next)
        {
            var other = _links[i].Person;
            if (other.Nation == rider.Nation || other.Unit is null || other.Health <= 0 ||
                other.Embarked != 0 || other.Field is { Captor: >= 0 }) continue;
            var delta = other.Position - p;
            if (delta.LengthSquared > range*range ||
                facing.X*delta.X + facing.Y*delta.Y <= .7f*delta.Length) continue;
            if (world.MayFight(rider.Nation, other.Nation) && world.CanSeeCitizen(rider.Nation, other)) return true;
        }
        return false;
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

    private float _foot=.49f, _footSquared=.49f*.49f, _horse=.8f, _horseSquared=.8f*.8f, _outerSquared=.8f*.8f;
    internal void FormationClearance(FieldRules rules)
    {
        float scale=Math.Clamp(rules.Separation,90,125)*.01f;
        float foot=.49f*scale;
        _horse=rules.MountedClearance?.8f*scale:foot;
        _foot=Math.Max(StreetMargin,foot);
        _footSquared=foot*foot;
        _horseSquared=_horse*_horse;
        _outerSquared=Math.Max(StreetMargin*StreetMargin,_horseSquared);
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private bool Obstructs(Citizen other, Citizen traveler, Point next)
    {
        if (other == traveler) return false;
        float gap = (other.Position - next).LengthSquared;
        // Most neighbours of a formation occupy adjacent cells outside even
        // mounted clearance. Avoid fetching their field records in that case.
        return gap<_outerSquared && BlocksCloseStep(other,traveler,gap);
    }

    // Keep field and mount lookups off the empty-cell and distant paths.
    private bool BlocksCloseStep(Citizen other,Citizen traveler,float gap)
    {
        if (traveler.Field is { UnderOrders:true } && other.Unit != null)
        {
            // Inside foot clearance the same rule applies to all troop pairs.
            // Only the narrow outer band needs to inspect either mount.
            if (gap >= _footSquared &&
                (gap >= _horseSquared || !Simulation.Rider(traveler) && !Simulation.Rider(other))) return false;
        }
        else if (other.Nation != traveler.Nation || gap >= StreetSpacingSquared(traveler, other)) return false;
        if (other.Id == traveler.Id || other.Health <= 0) return false;
        return gap <= (other.Position - traveler.Position).LengthSquared + .0001f;
    }

    [System.Runtime.CompilerServices.MethodImpl(System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
    private int FirstBlocker(int x, int y, Citizen traveler, Point next)
    {
        int i=_heads[Cell(x,y)];
        while(i!=0)
        {
            ref readonly var link=ref _links[i];
            if(Obstructs(link.Person,traveler,next))return i;
            i=link.Next;
        }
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
        float margin = traveler.Unit is null ? WorkerRadius + SoldierRadius : StreetMargin;
        if (traveler.Field is { UnderOrders: true })
        {
            margin=_horse<=_foot || !_nearMount[District(x,y)] && !Simulation.Rider(traveler)
                ? _foot : _horse;
            // Below half a cell the ordinary four-cell walk is exhaustive.
            if(margin>=.5f)
            {
                int left=(int)MathF.Floor(next.X-margin), right=(int)MathF.Floor(next.X+margin);
                int first=(int)MathF.Floor(next.Y-margin), last=(int)MathF.Floor(next.Y+margin);
                for (int row=first;row<=last;row++)
                    for (int col=left;col<=right;col++)
                        if ((col!=x || row!=y) && (hint=FirstBlocker(col,row,traveler,next))!=0) return false;
                return true;
            }
        }
        int x1 = (int)MathF.Floor(next.X - margin);
        if (x1 == x) x1 = (int)MathF.Floor(next.X + margin);
        if (x1 != x) hint = FirstBlocker(x1, y, traveler, next);
        if (hint != 0) return false;
        int y1 = (int)MathF.Floor(next.Y - margin);
        if (y1 == y) y1 = (int)MathF.Floor(next.Y + margin);
        if (y1 != y)
        {
            hint = FirstBlocker(x, y1, traveler, next);
            if (hint == 0 && x1 != x) hint = FirstBlocker(x1, y1, traveler, next);
        }
        return hint == 0;
    }
}
