namespace Sovereign.Core;

// Root ids are one-based and stable for a seed. A save only needs changed
// trees and the positions planted outside the original woodland.
public sealed record TimberState(int Loads, int MatureDay = 0);

public sealed class WoodlandChanges
{
    public List<Point> Plantings { get; set; } = [];
    public SortedDictionary<int, TimberState> Changed { get; set; } = [];
}

public sealed class ForestTree(int id, Point position, float turn, float size, int species)
{
    public int Id { get; } = id;
    public Point Position { get; } = position;
    public float Turn { get; } = turn;
    public float Size { get; } = size;
    public int Species { get; } = species;
    public int Loads { get; internal set; } = Simulation.LoadsPerTree;
    public int MatureDay { get; internal set; }
    public bool Harvestable => Loads > 0 && MatureDay == 0;
}

public sealed partial class Simulation
{
    public const int LoadsPerTree = 4, GrowthDays = 3;
    public const float LoggingRange = 22, PlantingRange = 36, GroveRadius = 10;
    private readonly List<ForestTree> _woodland = [];
    private readonly SpatialIndex<ForestTree> _timber = new(6);
    private readonly List<ForestTree> _saplings = [];
    public IReadOnlyList<ForestTree> Trees => _woodland;
    public event Action<ForestTree>? TreeChanged;

    private ForestTree AddTree(Point p, float turn, float size, int species)
    {
        var tree = new ForestTree(_woodland.Count + 1, p, turn, size, species);
        _woodland.Add(tree);
        _timber.Add(p, tree);
        return tree;
    }

    private ForestTree NurseryTree(Point p)
    {
        // Appearance depends on the position, never on the simulation RNG.
        float n = Terrain.Noise(p, 3);
        return AddTree(p, n * MathF.Tau, .84f + .5f * n, Math.Min(2, (int)(n * 3)));
    }

    private void PrepareWoodland()
    {
        var random = new Random((State.GenerationSeed ?? State.Seed) ^ 98712);
        foreach (var stand in Terrain.Deposits)
        {
            if (stand.Kind != DepositKind.Forest) continue;
            int wanted = (int)(stand.Radius * 6.6f);
            for (int attempt = 0, count = 0; attempt < wanted * 3 && count < wanted; attempt++)
            {
                float turn = random.NextSingle() * MathF.Tau;
                var p = stand.Position + Point.Polar(turn, MathF.Sqrt(random.NextSingle()) * stand.Radius);
                if (Terrain.Height(p) < 1.3f || !Terrain.Walkable(p) || Terrain.Slope(p) > .74f ||
                    TreeAt(p, 1.22f) != null) continue;
                float moisture = Terrain.Noise(p, 13);
                int species = moisture > .55f && random.Next(4) != 0 ? 2 : random.Next(3);
                AddTree(p, turn, .66f + random.NextSingle() * .78f, species);
                count++;
            }
        }

        if (State.Woodland is { } changes)
        {
            if (changes.Plantings == null || changes.Changed == null)
                throw new InvalidDataException("Missing woodland inventory.");
            foreach (var p in changes.Plantings)
            {
                if (!OnMap(p) || !Terrain.Walkable(p) || TreeAt(p, .1f) != null)
                    throw new InvalidDataException("Invalid planted tree.");
                NurseryTree(p);
            }
            foreach (var (id, record) in changes.Changed)
            {
                if (id <= 0 || id > _woodland.Count || record == null || record.Loads is < 0 or > LoadsPerTree ||
                    record.MatureDay < 0 || record.MatureDay > Day + GrowthDays ||
                    record.MatureDay != 0 && record.Loads != LoadsPerTree)
                    throw new InvalidDataException("Invalid woodland inventory.");
                var tree = _woodland[id - 1];
                tree.Loads = record.Loads;
                tree.MatureDay = record.MatureDay;
                if (tree.MatureDay > 0) _saplings.Add(tree);
            }
        }
        foreach (var site in State.Buildings.Values)
        {
            if (site.PlantingArea is Point p && (site.Kind != BuildingKind.TreeFarm || !OnMap(p) ||
                p.DistanceTo(site.Position) > PlantingRange || !Terrain.Walkable(p)))
                throw new InvalidDataException("Invalid planting area.");
        }
        // New campaigns record clearing when foundations and rails are placed.
        // Only saves predating forestry need to initialise existing footprints.
        if (!State.VariedRelief && State.Woodland == null)
        {
            foreach (var site in State.Buildings.Values) ClearTrees(site);
            foreach (var line in State.Railways.Values) ClearTrack(line.Path);
        }
        foreach (var person in State.Citizens.Values)
            if (person.TimberTarget < 0 || person.TimberTarget > _woodland.Count ||
                person.PlantingTarget is Point p && !OnMap(p)) throw new InvalidDataException("Invalid forestry task.");
    }

    internal IEnumerable<ForestTree> TreesAround(Point centre, float radius) => _timber.Around(centre, radius);

    public ForestTree? TreeAt(Point p, float reach = 1.5f)
    {
        ForestTree? nearest = null;
        float best = reach * reach;
        foreach (var cell in _timber.NearbyCells(p, reach))
        foreach (var tree in cell)
        {
            float distance = (p - tree.Position).LengthSquared;
            if (distance >= best || tree.Loads == 0) continue;
            nearest = tree;
            best = distance;
        }
        return nearest;
    }

    public (int Trees, int Saplings, int Loads) TimberIn(Point p, float radius)
    {
        int trees = 0, saplings = 0, loads = 0;
        foreach (var cell in _timber.NearbyCells(p, radius))
        foreach (var tree in cell)
        {
            if (tree.Loads == 0 || (tree.Position - p).LengthSquared > radius * radius) continue;
            if (tree.Harvestable) { trees++; loads += tree.Loads; }
            else saplings++;
        }
        return (trees, saplings, loads);
    }

    private void ChangeTree(ForestTree tree, int loads, int matures = 0)
    {
        bool wasStanding = tree.Loads > 0, wasMature = tree.Harvestable;
        tree.Loads = loads;
        tree.MatureDay = matures;
        var changes = State.Woodland ??= new();
        if (loads == LoadsPerTree && matures == 0) changes.Changed.Remove(tree.Id);
        else changes.Changed[tree.Id] = new(loads, matures);
        if (wasStanding != (tree.Loads > 0) || wasMature != tree.Harvestable)
        {
            TreeChanged?.Invoke(tree);
            if (wasMature != tree.Harvestable) _recon?.RefreshTrees(tree.Position, this);
        }
    }

    private void GrowWoodland()
    {
        for (int i = _saplings.Count - 1; i >= 0; i--)
        {
            var tree = _saplings[i];
            if (tree.MatureDay > Day) continue;
            if (tree.Loads > 0 && tree.MatureDay != 0) ChangeTree(tree, LoadsPerTree);
            _saplings.RemoveAt(i);
        }
    }

    internal Footprint? TreeClearance(Building site) => site.Kind switch
    {
        BuildingKind.Farm => new Footprint(site.Position, new Point(3.12f, 2.4f)),
        BuildingKind.Pasture => new Footprint(site.Position, new Point(3.18f, 2.4f)),
        BuildingKind.Road => new Footprint(site.Position, new Point(.58f, .58f)),
        _ => BuildingFootprint(site.Kind, site.Position)
    };

    private static bool InClearing(Footprint plot, Point p) =>
        MathF.Abs(p.X - plot.Center.X) < plot.HalfExtents.X + 1.1f &&
        MathF.Abs(p.Y - plot.Center.Y) < plot.HalfExtents.Y + 1.1f;

    private void ClearTrees(Building site)
    {
        if (TreeClearance(site) is not { } area) return;
        foreach (var cell in _timber.NearbyCells(site.Position, Math.Max(area.HalfExtents.X, area.HalfExtents.Y) + 1.1f))
        foreach (var tree in cell)
            if (tree.Loads > 0 && InClearing(area, tree.Position)) ChangeTree(tree, 0);
    }

    private void ClearTrack(Point[] path)
    {
        foreach (var p in RailSamples(path))
        foreach (var cell in _timber.NearbyCells(p, 1.75f))
        foreach (var tree in cell)
            if (tree.Loads > 0 && tree.Position.DistanceTo(p) <= 1.75f) ChangeTree(tree, 0);
    }

    private bool ProtectedTree(int nation, Point p)
    {
        var seat = State.Nations[nation].Seat;
        if (seat.Number is not (113 or 259) || seat.Number == 259 && seat.Read("buffer") <= 0) return false;
        int index = seat.Read(seat.Number == 113 ? "grove" : "forest") - 1;
        return (uint)index < Terrain.Deposits.Count && Terrain.Deposits[index] is { Kind: DepositKind.Forest } stand &&
            stand.Position.DistanceTo(p) <= stand.Radius + 1;
    }

    // Prefer the clicked trunk, or the worker's sector of a camp. Do a
    // route search only when choosing a new tree, never for each axe swing.
    private ForestTree? ChooseTree(Citizen worker, GatherSource area, Point aim, out List<Point> route)
    {
        route = [];
        if (!(area.Radius > 0 && area.Radius <= LoggingRange) || !OnMap(area.Position)) return null;
        int owner = worker.Nation;
        var candidates = _timber.Around(area.Position, area.Radius)
            .Where(t => t.Harvestable && (t.Position - area.Position).LengthSquared <= area.Radius * area.Radius)
            .OrderBy(t => (t.Position - aim).LengthSquared).ThenBy(t => t.Id);
        foreach (var tree in candidates)
        {
            Point p = tree.Position;
            if (!SameShore(worker.Position, p) || BlocksMovement(owner, p) ||
                HasDiplomacy && Demilitarised(owner, p) || ProtectedTree(owner, p) || ManagedTimber(owner, p) <= 0)
                continue;
            route = TravelRoute(worker.Position, p, owner);
            if (route.Count > 0 && !HostileCrossing(owner, worker.Position, route)) return tree;
        }
        return null;
    }

    private ForestTree? ReachTree(Citizen worker, GatherSource area, Point aim)
    {
        int index = worker.TimberTarget - 1;
        if ((uint)index < _woodland.Count && _woodland[index] is { Harvestable: true } selected &&
            selected.Position.DistanceTo(area.Position) <= area.Radius && !ProtectedTree(worker.Nation, selected.Position) &&
            ManagedTimber(worker.Nation, selected.Position) > 0 && !BlocksMovement(worker.Nation, selected.Position))
        {
            if (worker.Position.DistanceTo(selected.Position) <= .75f) return selected;
            if (Travel(worker, selected.Position)) { worker.Activity = Activity.GoingToWork; return null; }
        }
        worker.Worked = 0;
        worker.TimberTarget = 0;
        var tree = ChooseTree(worker, area, aim, out var route);
        if (tree == null)
        {
            // A manually staffed camp can wait for its saplings. An exhausted
            // direct order releases the worker and continues any queued task.
            if (worker.WorkOrder == WorkerOrder.Workplace)
            {
                worker.Activity = Activity.Idle;
                worker.NextAction = Time + 3;
            }
            else
            {
                Release(worker);
                worker.WorkOrder = WorkerOrder.Automatic;
                worker.GatherTarget = null;
                AdvanceWorkerQueue(worker);
            }
            return null;
        }
        worker.TimberTarget = tree.Id;
        if (worker.Position.DistanceTo(tree.Position) <= .75f) return tree;
        FollowRoute(worker, tree.Position, route);
        worker.Activity = Activity.GoingToWork;
        return null;
    }

    public string? SetPlantingArea(int nation, int building, Point? point)
    {
        if (!State.Buildings.TryGetValue(building, out var farm) || farm.Nation != nation ||
            farm.Kind != BuildingKind.TreeFarm || !farm.Complete || farm.Health <= 0)
            return "Choose a completed Tree Farm";
        if (point is Point centre)
        {
            if (!OnMap(centre) || centre.DistanceTo(farm.Position) > PlantingRange) return "Choose land within 36 m of the Tree Farm";
            if (VisibilityAt(nation, centre) != Sight.Visible) return "Scout the planting area first";
            if (!PlantingGround(farm, centre) || BlocksMovement(nation, centre))
                return "Choose open, gentle ground on your shore";
            var from = BuildingEntrance(farm);
            var route = TravelRoute(from, centre, nation);
            if (route.Count == 0 || HostileCrossing(nation, from, route)) return "No safe route to the planting area";
        }
        farm.PlantingArea = point;
        foreach (var worker in State.Citizens.Values)
        {
            if (worker.Workplace != building || worker.PlantingTarget == null) continue;
            worker.PlantingTarget = null;
            worker.Path.Clear();
            worker.Waypoint = 0;
            worker.Worked = 0;
            worker.NextAction = 0;
        }
        return null;
    }

    private bool PlantingGround(Building farm, Point p)
    {
        int nation = farm.Nation;
        if (!Terrain.Walkable(p) || Terrain.Height(p) <= 1 || Terrain.Slope(p) > .55f) return false;
        int owner = Borders.OwnerAt(p);
        return SameShore(farm.Position, p) && (owner < 0 || owner == nation) &&
            (!HasDiplomacy || !Demilitarised(nation, p));
    }

    private bool NurserySpace(Building farm, Point p)
    {
        if (p.DistanceTo(farm.PlantingArea ?? farm.Position) > GroveRadius || TreeAt(p, 2.2f) != null ||
            !PlantingGround(farm, p) || BlocksMovement(farm.Nation, p)) return false;
        foreach (var cell in _sites.NearbyCells(p, 9))
        foreach (var b in cell)
            if (b.Health > 0 && (TreeClearance(b) is { } plot ? InClearing(plot, p) :
                p.DistanceTo(b.Position) <= Rules.Buildings[b.Kind].Radius + .9f)) return false;
        foreach (var line in State.Railways.Values)
            if (RailSamples(line.Path).Any(sample => sample.DistanceTo(p) <= 1.75f)) return false;
        return true;
    }

    private IEnumerable<Point> PlantingSpots(Building farm, int worker)
    {
        var centre = farm.PlantingArea ?? farm.Position;
        // Reuse felled roots first. New plots have staggered, repeatable rows.
        foreach (var tree in _timber.Around(centre, GroveRadius))
            if (tree.Loads == 0 && tree.Position.DistanceTo(centre) <= GroveRadius)
                yield return tree.Position;
        for (int j = 0; j < 81; j++)
        {
            int i = (j * 23 + worker % 81) % 81;
            int row = i / 9 - 4;
            var offset = new Point((i % 9 - 4) * 2.65f + (row & 1) * 1.325f, row * 2.35f);
            if (offset.LengthSquared >= GroveRadius * GroveRadius) continue;
            var spot = centre + offset;
            // A neighbouring stump already has a persistent root id.
            if (!_timber.Around(spot, .1f).Any(t => t.Position.DistanceTo(spot) < .1f)) yield return spot;
        }
    }

    private void TendWoodland(Citizen worker, Building farm, float dt)
    {
        if (!SiteOpen(farm)) { worker.NextAction = Time + 2; return; }
        if (worker.PlantingTarget is not Point p)
        {
            worker.PlantingTarget = null;
            worker.Worked = 0;
            foreach (var candidate in PlantingSpots(farm, worker.Id))
            {
                if (!NurserySpace(farm, candidate)) continue;
                var route = TravelRoute(worker.Position, candidate, worker.Nation);
                if (route.Count == 0 || HostileCrossing(worker.Nation, worker.Position, route)) continue;
                worker.PlantingTarget = candidate;
                worker.Activity = Activity.GoingToWork;
                FollowRoute(worker, candidate, route);
                return;
            }
            worker.Activity = Activity.Idle;
            worker.NextAction = Time + 4;
            return;
        }
        if (worker.Position.DistanceTo(p) > .75f)
        {
            if (!Travel(worker, p)) { worker.PlantingTarget = null; worker.NextAction = Time + 1; }
            return;
        }
        worker.Activity = Activity.Working;
        worker.Worked += dt;
        if (worker.Worked < 4) return;
        // Recheck at commitment. Another forester or a new road may have
        // taken the spot while this worker was travelling or digging.
        if (!NurserySpace(farm, p))
        {
            worker.Worked = 0;
            worker.PlantingTarget = null;
            return;
        }
        var stump = _timber.At(p).FirstOrDefault(t => t.Position == p && t.Loads == 0);
        if (stump == null) (State.Woodland ??= new()).Plantings.Add(p);
        var tree = stump ?? NurseryTree(p);
        ChangeTree(tree, LoadsPerTree, Day + GrowthDays);
        _saplings.Add(tree);
        WorkedAs(worker, TradeAt(farm.Kind), farm.Id);
        worker.Worked = 0;
        worker.PlantingTarget = null;
    }
}
