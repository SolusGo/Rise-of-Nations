namespace Sovereign.Core;

public enum Cohesion { Free, Loose, Standard, Strict, ProtectSupport }
public enum Tactic { Move, AttackMove, Patrol, Hold, Follow, Escort, Defend, Retreat, Home, Regroup, Resupply, Stop }
public enum RetreatTo { Settlement, Fortification, Headquarters, Selected, Medical, Depot, Home, Barracks }

public sealed record FormationPlan(Formation Shape = Formation.Automatic, int Width = 0, float Spacing = 2,
    Point Facing = default, Cohesion Cohesion = Cohesion.Free, float Separation = 10, bool WaitSlow = true,
    bool WaitSupport = true, bool Regroup = true, bool Maintain = true, bool BreakCombat = true, bool Reform = true,
    bool WaitArtillery = true, bool WaitCarriers = true, float RankGap = 1, float Arc = 180)
{
    public int Frontage(int count) => Math.Clamp(Width > 0 ? Width : Shape switch
    {
        Formation.Column => 2,
        Formation.Marching => 3,
        Formation.Line or Formation.Staggered or Formation.Custom => Math.Max(10, (int)Math.Ceiling(Math.Sqrt(count * 4))),
        Formation.Square => (int)Math.Ceiling(Math.Sqrt(count)),
        Formation.Box => (int)Math.Ceiling(Math.Sqrt(count * 1.5)),
        _ => (int)Math.Ceiling(Math.Sqrt(count * 2))
    }, 1, Math.Max(1, count));

    [System.Text.Json.Serialization.JsonIgnore]
    public float Interval => Math.Clamp(Spacing * (Shape switch
    {
        Formation.ShieldWall or Formation.Testudo or Formation.Phalanx => .72f, Formation.Tight => .65f, Formation.Loose => 1.65f, Formation.Marching => .8f, _ => 1
    }), 1.15f, 10);

    internal FormationPlan Normalise(Point advance)
    {
        Point facing = Facing.LengthSquared > .0001f ? Facing : advance;
        if (!float.IsFinite(facing.Length) || facing.Length < .01f) facing = new(0, 1);
        return this with
        {
            Facing = facing * (1 / facing.Length), Width = Math.Max(0, Width),
            Spacing = float.IsFinite(Spacing) ? Math.Clamp(Spacing, 1.15f, 10) : 2,
            RankGap = float.IsFinite(RankGap) ? Math.Clamp(RankGap,.8f,4) : 1,
            Arc = float.IsFinite(Arc) ? Math.Clamp(Arc,45,270) : 180,
            Separation = float.IsFinite(Separation) ? Math.Clamp(Separation, 2, 100) : 10
        };
    }

    internal Point Slot(int index, int count)
    {
        if (count <= 1) return default;
        int width = Frontage(count);
        int depth = (count + width - 1) / width;
        int row = index / width;
        int columns = Math.Min(width, count - row * width);
        int column = index % width;
        float across = column - (columns - 1) * .5f;
        float ahead = (depth - 1) * .5f - row;
        switch (Shape)
        {
            case Formation.Square:
            case Formation.PikeSquare:
                // Sample equal distances along the four edges, including the corners.
                float half = Math.Max(Math.Max(1,Width-1)*.5f, MathF.Ceiling(count/4f)*.5f);
                float perimeter = index*4f/count;
                float offset = (perimeter%1*2-1)*half;
                (across,ahead) = (int)perimeter switch
                {
                    0 => (offset,half), 1 => (half,-offset), 2 => (-offset,-half), _ => (-half,offset)
                };
                break;
            case Formation.Circle:
            case Formation.Crescent:
                float arc = Shape==Formation.Circle ? MathF.Tau : Arc*MathF.PI/180;
                float theta = arc*(index/(float)(Shape==Formation.Circle?count:count-1)-.5f);
                float radius = Math.Max(Math.Max(1,Width*.5f), count/arc);
                across = MathF.Sin(theta)*radius;
                ahead = MathF.Cos(theta)*radius;
                break;
            case Formation.EchelonLeft: ahead += across*.6f; break;
            case Formation.EchelonRight: ahead -= across*.6f; break;
            case Formation.Wedge:
                ahead = (columns - 1) * .25f - MathF.Abs(across) + ahead * 1.35f;
                break;
            case Formation.Staggered:
                across += row % 2 == 0 ? -.25f : .25f;
                ahead += column % 2 == 0 ? -.2f : .2f;
                break;
            case Formation.Defensive:
                ahead -= MathF.Abs(across) * .35f;
                break;
        }
        return (Facing * (ahead*RankGap) + new Point(-Facing.Y, Facing.X) * across) * Interval;
    }
}

public readonly record struct TacticalSlot(int Id, Point Position, bool Adjusted, string? Error)
{
    public bool Accepted => Error is null;
    public int Number { get; init; }
}

// The request number links a temporary movement group without creating a company,
// using recruitment slots or retaining live Citizen references across saves.
public sealed class TacticalState
{
    public long Group { get; set; }
    public Tactic Action { get; set; }
    public int Follow { get; set; }
    public Point Anchor { get; set; }
    public Point Offset { get; set; }
    public FormationPlan Plan { get; set; } = new();
    public float Radius { get; set; }
    public PlannedOrder? Previous { get; set; }
    public long LagSince { get; set; }
    public long DetachedUntil { get; set; }
    public bool Engaged { get; set; }
    [System.Text.Json.Serialization.JsonIgnore] public string Status { get; internal set; } = "";
    [System.Text.Json.Serialization.JsonIgnore] internal float Pace = float.PositiveInfinity;
}

public sealed partial class Simulation
{
    private static bool HeavyGun(Citizen c) => c.Kit?.Equipped is "counterweights" or "field-cannons" or "industrial-artillery";

    private static int MarchRank(Citizen c) => c.Unit switch
    {
        null => 5, UnitKind.FlagBearer => 2, UnitKind.Scout => 0,
        UnitKind.Archer or UnitKind.Slinger => HeavyGun(c) ? 4 : 3, _ => 1
    };

    private static int[] ArrangeRanks(List<Citizen> people, FormationPlan plan)
    {
        // Keep the order stable so that replanning the same drag never swaps two units.
        var slots = Enumerable.Range(0, people.Count).ToArray();
        if (people.Count < 2 || plan.Shape is not (Formation.Automatic or Formation.MixedArms or Formation.Defensive))
            return slots;

        people.Sort((a, b) =>
        {
            int rank = MarchRank(a).CompareTo(MarchRank(b));
            return rank != 0 ? rank : a.Id.CompareTo(b.Id);
        });
        int width = plan.Frontage(people.Count);
        int flagStart = people.FindIndex(p => p.Unit == UnitKind.FlagBearer);
        if (flagStart >= 0)
        {
            int count = people.Count(p => p.Unit == UnitKind.FlagBearer);
            // Allocate the central spots to standards before distributing the perimeter and rear ranks.
            var flags = slots.OrderBy(i => plan.Slot(i, people.Count).LengthSquared).Take(count).ToHashSet();
            int flag = flagStart, other = 0;
            for (int i = 0; i < people.Count; i++)
            {
                if (flags.Contains(i)) slots[flag++] = i;
                else
                {
                    if (other == flagStart) other += count;
                    slots[other++] = i;
                }
            }
        }
        int scouts = people.Count(p => p.Unit == UnitKind.Scout);
        for (int i = 0; i < scouts; i++)
        {
            int flank = i / 2 * width + (i % 2 == 0 ? 0 : width - 1);
            if (flank >= people.Count) break;
            int replacement = Array.IndexOf(slots, flank, i);
            if (replacement >= 0 && people[replacement].Unit != UnitKind.FlagBearer)
                (slots[i], slots[replacement]) = (slots[replacement], slots[i]);
        }
        return slots;
    }

    private readonly SpatialIndex<Point> _formationSlots = new(1.6f);

    // Reserve nearby slots as one batch. A tree, wall or beach must not collapse a full row
    // onto the same corrected point. The preview and dispatch both use this placement pass.
    private bool PlaceSlot(int nation, Point desired, Point from, HashSet<int> selected, SpatialIndex<Point> placed,
        out Point position)
    {
        var extent = new Point(.9f, .9f);
        bool Open(Point p)
        {
            if (!Terrain.Walkable(p) || BlocksMovement(nation, p) || HasDiplomacy && Demilitarised(nation, p)) return false;
            if (placed.AnyOver(p - extent, p + extent, p, static (q, goal) => (q - goal).LengthSquared < .81f)) return false;
            return !_people.AnyOver(p - extent, p + extent, (p, selected, nation), static (other, state) =>
                (other.Position - state.p).LengthSquared < .55f && other.Nation == state.nation &&
                other.Health > 0 && !other.Moving && other.Embarked == 0 && !state.selected.Contains(other.Id));
        }
        position = desired;
        if (Open(position)) return true;
        float angle = MathF.Atan2(from.Y - desired.Y, from.X - desired.X);
        for (int ring = 1; ring <= 7; ring++)
        for (int i = 0; i < 12; i++)
        {
            var attempt = desired + Point.Polar(angle + (1 - 2 * (i % 2)) * ((i + 1) / 2) * MathF.Tau / 12, ring * .86f);
            if (!Open(attempt)) continue;
            position = attempt;
            return true;
        }
        return false;
    }
}
