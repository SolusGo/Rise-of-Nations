namespace Sovereign.Core;

public enum Sight { Unexplored, Remembered, Visible }

public sealed class VisionRules
{
    public float CellSize { get; set; } = 4.5f;
    public float WorkerRadius { get; set; } = 17;
    public float SoldierRadius { get; set; } = 22;
    public float ScoutRadius { get; set; } = 36;
    public float HallRadius { get; set; } = 34;
    public float TowerRadius { get; set; } = 46;
    public float OtherBuildingRadius { get; set; } = 17;
    public float ForestDetectionRadius { get; set; } = 10;
}

public readonly record struct SightObserver(int Cell, int Radius, float Elevation, bool Scout);

public sealed record KnownStructure(int Id, int Nation, BuildingKind Kind, Point Position, bool Complete, int Level,
    ArchitectureTheme Architecture, long SeenTick, int SeenDay);

public sealed class Intelligence
{
    public byte[] Explored { get; set; } = [];
    public SightObserver[] LastSurvey { get; set; } = [];
    public SortedDictionary<int, KnownStructure> Structures { get; set; } = [];
    public SortedSet<int> Nations { get; set; } = [];
}

public sealed partial class Simulation
{
    private ReconGrid? _recon;
    private readonly List<List<int>> _contactCells = [];
    private readonly List<(Building Site, int Cell)> _surveySites = [];
    private readonly List<int> _lostStructures = [];
    private readonly List<HashSet<SightObserver>> _observers = [];
    public bool HasReconnaissance => State.World.Reconnaissance;
    public int SightResolution => _recon?.Size ?? 0;
    public int SightRevision { get; private set; }
    public int ObservationNation { get; private set; }

    public void SetObservationNation(int viewer)
    {
        if (viewer < -1 || viewer >= State.Nations.Count || viewer == ObservationNation) return;
        ObservationNation = viewer;
        SightRevision++;
    }

    public Sight VisibilityAt(int nation, Point point)
    {
        if (_recon is null || nation < 0) return Sight.Visible;
        int cell = _recon.Cell(point);
        if (cell < 0) return Sight.Unexplored;
        return _recon.At(nation, cell, State.Nations[nation].Intel.Explored);
    }

    public bool CanSeeCitizen(int nation, Citizen person)
    {
        if (_recon is null || nation < 0 || person.Nation == nation) return true;
        int cell = _recon.Cell(person.Position);
        return cell >= 0 && _recon.CanDetect(nation, cell);
    }

    public bool CanSeeBuilding(int nation, Building building) => building.Nation == nation ||
        VisibilityAt(nation, building.Position) == Sight.Visible;

    public bool KnowsNation(int viewer, int nation) => _recon is null || viewer < 0 || viewer == nation || State.Nations[viewer].Intel.Nations.Contains(nation);

    private IEnumerable<KnownStructure> KnownForeignStructures(int viewer) => _recon is null
        ? State.Buildings.Values.Where(site => site.Nation != viewer && site.Health > 0).Select(Remember)
        : State.Nations[viewer].Intel.Structures.Values;

    private KnownStructure? KnownForeignStructure(int viewer, int site) => _recon is not null
        ? State.Nations[viewer].Intel.Structures.GetValueOrDefault(site)
        : State.Buildings.TryGetValue(site, out var building) && building.Nation != viewer && building.Health > 0
            ? Remember(building) : null;

    public KnownStructure? KnownCapital(int viewer, int nation)
    {
        if (_recon is null || viewer < 0 || viewer == nation)
        {
            var hall = State.Buildings.Values.FirstOrDefault(b => b.Nation == nation && b.Kind == BuildingKind.TownHall && b.Complete);
            return hall is null ? null : Remember(hall);
        }
        return State.Nations[viewer].Intel.Structures.Values.FirstOrDefault(b => b.Nation == nation && b.Kind == BuildingKind.TownHall && b.Complete);
    }

    public byte[] SightPixels(int nation)
    {
        if (_recon is null) return [255];
        var result = new byte[_recon.Size * _recon.Size];
        var explored = State.Nations[nation].Intel.Explored;
        for (int i = 0; i < result.Length; i++)
            result[i] = _recon.At(nation, i, explored) switch { Sight.Visible => 255, Sight.Remembered => 120, _ => 0 };
        return result;
    }

    public Point? ExploreFrom(int nation, Point start)
    {
        if (_recon is null) return null;
        float heading = MathF.Atan2(-start.Y, -start.X);
        for (int ring = 1; ring <= 4; ring++)
        for (int step = 0; step < 12; step++)
        {
            int turn = (step + 1) / 2 * (step % 2 == 0 ? 1 : -1);
            Point next = start + Point.Polar(heading + turn * MathF.Tau / 12, 27 + ring * 10);
            if (VisibilityAt(nation, next) != Sight.Unexplored || !Terrain.Walkable(next)) continue;
            if (TravelRoute(start, next, nation).Count > 0) return next;
        }
        return null;
    }

    private void PrepareReconnaissance()
    {
        if (!HasReconnaissance) return;
        _recon = new ReconGrid(Terrain, Rules.Vision, Math.Max(State.World.Nations, State.Nations.Count), this);
        foreach (var nation in State.Nations)
        {
            if (nation.Intel.Explored.Length != _recon.ByteCount)
                throw new InvalidDataException($"The exploration map for {nation.Name} has an invalid size.");
            _recon.Draw(nation.Id, nation.Intel.LastSurvey);
        }
    }

    private void Survey()
    {
        foreach (var _ in SurveySteps()) { }
    }

    private IEnumerable<byte> SurveySteps()
    {
        if (_recon is null) yield break;
        _recon.BeginSurvey();
        while (_observers.Count < State.Nations.Count) _observers.Add([]);
        foreach (var group in _observers) group.Clear();
        // A first contact only adds a nation to a set. Group sightings by
        // owner so a viewer can skip known nations and stop after one hit.
        // Detection of individual units still uses the full survey masks.
        while (_contactCells.Count < State.Nations.Count) _contactCells.Add([]);
        foreach (var cells in _contactCells) cells.Clear();
        foreach (var person in MovementRoster())
        {
            if (person.Health <= 0 || person.Field is {Captor:>=0} || person.Embarked != 0 || person.AgentMission != 0) continue;
            int cell = _recon.Cell(person.Position);
            if (cell < 0) continue;
            bool scout = person.Unit == UnitKind.Scout;
            float range = VisionRange(person);
            // Equal observers share a cell. A second copy cannot change
            // whether another nation detects this owner in that cell.
            if (AddObserver(person.Nation, cell, range, 1.55f, scout))
                _contactCells[person.Nation].Add(cell);
        }
        if(HasAges)
            foreach(var n in State.Nations)
                foreach(var wing in Studies(n.Id).Aviation)
                    if(wing.Flight is {} f&&_recon.Cell(f.Position) is int index&&index>=0)
                        AddObserver(n.Id,index,20,10,true);
        // Contact follows a visible hull, never a sailor's last land position.
        foreach (var ship in State.Vessels.Values)
        {
            if (ship.Health <= 0) continue;
            int cell = _recon.Cell(ship.Position);
            if (cell < 0) continue;
            _contactCells[ship.Nation].Add(cell);
            bool scout = ship.Kind == VesselKind.CoastalScout;
            AddObserver(ship.Nation, cell, scout ? Rules.Vision.ScoutRadius : Rules.Vision.SoldierRadius, ReconGrid.VesselEye, scout);
        }
        _surveySites.Clear();
        foreach (var building in State.Buildings.Values)
        {
            if (building.Health <= 0) continue;
            int cell = _recon.Cell(building.Position);
            if (cell < 0) continue;
            _surveySites.Add((building, cell));
            if (!building.Complete) continue;
            float range = VisionRange(building);
            AddObserver(building.Nation, cell, range, building.Kind == BuildingKind.Watchtower ? 6.5f : 2.2f, false);
        }
        foreach (var viewer in State.Nations)
        {
            // Each mask and its memories are completed together. Commands
            // can see them only after the whole tick has been committed.
            if (SliceDue) yield return 0;
            var intel = viewer.Intel;
            // Snapshot capture detaches this value array before the writer runs.
            // Refill the existing buffer when the observer count is steady.
            var group = _observers[viewer.Id];
            if (intel.LastSurvey.Length != group.Count) intel.LastSurvey = new SightObserver[group.Count];
            group.CopyTo(intel.LastSurvey);
            Array.Sort(intel.LastSurvey, static (a, b) =>
            {
                int order = a.Cell.CompareTo(b.Cell);
                if (order == 0) order = a.Radius.CompareTo(b.Radius);
                if (order == 0) order = a.Elevation.CompareTo(b.Elevation);
                return order != 0 ? order : a.Scout.CompareTo(b.Scout);
            });
            _recon.Draw(viewer.Id, intel.LastSurvey, intel.Explored);

            _lostStructures.Clear();
            foreach (var (id, memory) in intel.Structures)
            {
                if (VisibilityAt(viewer.Id, memory.Position) == Sight.Visible &&
                    (!State.Buildings.TryGetValue(id, out var live) || live.Health <= 0 || live.Position != memory.Position))
                    _lostStructures.Add(id);
            }
            foreach (int id in _lostStructures) intel.Structures.Remove(id);
            foreach (var (site, cell) in _surveySites)
            {
                if (site.Nation == viewer.Id || !_recon.Visible(viewer.Id, cell))
                    continue;
                intel.Structures[site.Id] = Remember(site);
                intel.Nations.Add(site.Nation);
            }
            for (int owner = 0; owner < State.Nations.Count; owner++)
            {
                if (owner == viewer.Id || intel.Nations.Contains(owner)) continue;
                foreach (int cell in _contactCells[owner])
                {
                    if (!_recon.CanDetect(viewer.Id, cell)) continue;
                    intel.Nations.Add(owner);
                    break;
                }
            }
        }
        SightRevision++;
    }

    private bool AddObserver(int nation, int cell, float range, float eye, bool scout)
    {
        return _observers[nation].Add(new SightObserver(cell, Math.Max(1, (int)MathF.Round(range / _recon!.Step)), eye, scout));
    }

    private KnownStructure Remember(Building site) => new(site.Id, site.Nation, site.Kind, site.Position, site.Complete, site.Level,
        site.Architecture ?? State.Nations[site.Nation].Profile!.Architecture, Tick, Day);
}

internal sealed class ReconGrid
{
    internal const float VesselEye = 2.4f;
    private readonly Terrain _terrain;
    private readonly VisionRules _rules;
    // One cell records both kinds of sight. Overlapping stamps can only
    // promote a cell, including when a scout follows a terrain-only sighting.
    private const byte TerrainOnly = 1, Identified = 2;
    private readonly byte[][] _sight;
    private readonly float[] _heights;
    private readonly bool[] _forest;
    private Dictionary<SightObserver, int[]> _stamps = [], _previous = [];
    private readonly List<int> _rayBuffer = [];
    private int _cachedCells;
    private bool _rotateStamps;
    private float _detectionRadius;
    internal long Traces { get; private set; }
    public float Step { get; }
    public int Size { get; }
    public int ByteCount => (Size * Size + 7) / 8;

    public ReconGrid(Terrain terrain, VisionRules rules, int nations, Simulation? simulation = null)
    {
        _terrain = terrain;
        _rules = rules;
        _detectionRadius = rules.ForestDetectionRadius;
        Size = Math.Clamp((int)MathF.Ceiling(terrain.Half * 2 / rules.CellSize), 24, 256);
        Step = terrain.Half * 2 / Size;
        _sight = Enumerable.Range(0, nations).Select(_ => new byte[Size * Size]).ToArray();
        _heights = new float[Size * Size];
        _forest = new bool[_heights.Length];
        for (int i = 0; i < _heights.Length; i++)
        {
            Point centre = Center(i);
            // Observers and targets on water are measured from the sea
            // surface. Bathymetry cannot obstruct sight between two ships.
            _heights[i] = Math.Max(Terrain.Sea, terrain.Height(centre));
            _forest[i] = simulation == null ? terrain.NearDeposit(centre, DepositKind.Forest, -1) :
                simulation.TimberIn(centre, 3.8f).Trees >= 2;
        }
    }

    internal void RefreshTrees(Point p, Simulation sim)
    {
        int cell = Cell(p);
        if (cell < 0) return;
        bool changed = false;
        int reach = (int)MathF.Ceiling(3.8f / Step);
        for (int y = Math.Max(0, cell / Size - reach); y <= Math.Min(Size - 1, cell / Size + reach); y++)
        for (int x = Math.Max(0, cell % Size - reach); x <= Math.Min(Size - 1, cell % Size + reach); x++)
        {
            int i = y * Size + x;
            bool trees = sim.TimberIn(Center(i), 3.8f).Trees >= 2;
            changed |= trees != _forest[i];
            _forest[i] = trees;
        }
        if (!changed) return;
        _stamps.Clear();
        _previous.Clear();
        _cachedCells = 0;
        _rotateStamps = false;
    }

    public int Cell(Point at)
    {
        int x = (int)MathF.Floor((at.X + _terrain.Half) / Step), y = (int)MathF.Floor((at.Y + _terrain.Half) / Step);
        return x >= 0 && y >= 0 && x < Size && y < Size ? y * Size + x : -1;
    }

    public Sight At(int nation, int cell, byte[] explored) => _sight[nation][cell] != 0 ? Sight.Visible :
        (explored[cell >> 3] & (1 << (cell & 7))) != 0 ? Sight.Remembered : Sight.Unexplored;

    public bool CanDetect(int nation, int cell) => _sight[nation][cell] == Identified;
    public bool Visible(int nation, int cell) => _sight[nation][cell] != 0;

    // Canopy changes invalidate cached sight lines. Otherwise keep the
    // previous generation of rays when the current budget fills. Returning
    // scouts and workers can reuse a ray even after several surveys away.
    // Visibility, detection and exploration are still rebuilt per viewer.
    public void BeginSurvey()
    {
        if (!_rotateStamps) return;
        (_previous, _stamps) = (_stamps, _previous);
        _stamps.Clear();
        _cachedCells = 0;
        _rotateStamps = false;
    }

    // Loading reconstructs visibility only. A live survey also remembers
    // newly visible cells without an extra scan of every cell on the map.
    public void Draw(int nation, SightObserver[] observers, byte[]? explored = null)
    {
        if (_detectionRadius != _rules.ForestDetectionRadius)
        {
            _detectionRadius = _rules.ForestDetectionRadius;
            _stamps.Clear();
            _previous.Clear();
            _cachedCells = 0;
            _rotateStamps = false;
        }
        var sight = _sight[nation];
        Array.Clear(sight);
        foreach (var observer in observers)
        {
            if (observer.Cell < 0 || observer.Cell >= _heights.Length || observer.Radius < 1 || observer.Radius > Size)
                throw new InvalidDataException("A saved scout or lookout has an invalid sight position.");
            if (!_stamps.TryGetValue(observer, out var local))
            {
                if (!_previous.TryGetValue(observer, out local)) local = Trace(observer);
                // Bound both large custom radii and large observer counts.
                // An overflow is still traced and drawn normally.
                if (_stamps.Count < 16384 && _cachedCells + local.Length <= 2 * 1024 * 1024)
                {
                    _stamps.Add(observer, local);
                    _cachedCells += local.Length;
                }
                else _rotateStamps = true;
            }
            foreach (int hit in local)
            {
                // A complemented cell reveals terrain but not a hidden unit.
                int cell = hit >= 0 ? hit : ~hit;
                byte previous = sight[cell];
                if (previous == Identified) continue;
                if (previous == 0 && explored is not null) explored[cell >> 3] |= (byte)(1 << (cell & 7));
                sight[cell] = hit >= 0 ? Identified : TerrainOnly;
            }
        }
    }

    private Point Center(int cell) => new((cell % Size + .5f) * Step - _terrain.Half, (cell / Size + .5f) * Step - _terrain.Half);

    // Test one line from a charted anchorage without drawing any new
    // cells or inspecting the live port, garrison or surrounding units.
    internal bool HarbourSightline(Point water, Point shore)
    {
        int origin = Cell(water), target = Cell(shore);
        if (origin < 0 || target < 0) return false;
        int radius = Math.Max(1, (int)MathF.Round(_rules.SoldierRadius / Step));
        int dx = origin % Size - target % Size, dy = origin / Size - target / Size;
        return dx * dx + dy * dy <= radius * radius &&
            ClearRay(new SightObserver(origin, radius, VesselEye, false), Center(origin), _heights[origin] + VesselEye, target);
    }

    private bool ClearRay(SightObserver observer, Point start, float eye, int cell)
    {
        Point end = Center(cell);
        float target = _heights[cell] + 1.05f;
        int samples = (int)MathF.Ceiling(start.DistanceTo(end) / Step);
        for (int sample = 1; sample < samples; sample++)
        {
            float fraction = sample / (float)samples;
            int along = Cell(Point.Lerp(start, end, fraction));
            if (along == observer.Cell || along == cell) continue;
            float canopy = _forest[along] && !observer.Scout ? .85f : 0;
            if (_heights[along] + canopy > eye + (target - eye) * fraction + .15f) return false;
        }
        return true;
    }

    private int[] Trace(SightObserver observer)
    {
        Traces++;
        _rayBuffer.Clear();
        Point start = Center(observer.Cell);
        float eye = _heights[observer.Cell] + observer.Elevation;
        int x = observer.Cell % Size, y = observer.Cell / Size, radius = observer.Radius;
        for (int py = Math.Max(0, y - radius); py <= Math.Min(Size - 1, y + radius); py++)
        for (int px = Math.Max(0, x - radius); px <= Math.Min(Size - 1, x + radius); px++)
        {
            if ((px - x) * (px - x) + (py - y) * (py - y) > radius * radius) continue;
            int cell = py * Size + px;
            if (!ClearRay(observer, start, eye, cell)) continue;
            bool detects = observer.Scout || !_forest[cell] || start.DistanceTo(Center(cell)) <= _detectionRadius;
            _rayBuffer.Add(detects ? cell : ~cell);
        }
        return _rayBuffer.ToArray();
    }
}
