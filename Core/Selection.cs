namespace Sovereign.Core;

public enum UnitFilter
{
    All, Military, Civilians, Workers, Combat, Support, Independent, Company, Infantry, Ranged, Scouts,
    Standards, Carriers, Transport, Artillery, Wounded, Hungry, Undersupplied, Idle, Unordered, Blocked, Stragglers
}

// A snapshot is tied to one simulation. Never retain Citizen references across a tick.
public sealed class SelectionMemory(Simulation sim)
{
    private readonly List<int[]> _past = [];
    private int[] _source = [];
    private int[] _active = [];
    public IReadOnlyList<int> Source => _source;
    public bool Eligible(int id) => sim.State.Citizens.TryGetValue(id, out var c) && c.Nation == 0 &&
        c.Embarked == 0 && c.Health > 0 && c.Field is not {Captor:>=0} && !c.Reserved && (c.Unit != null || sim.CanOrder(c, 0));

    public void Remember(IEnumerable<int> ids, int history = 8)
    {
        int[] next = ids.Where(Eligible).Distinct().Order().ToArray();
        if (_active.SequenceEqual(next)) { _source=next; return; }
        if (_active.Length > 0) _past.Add(_active);
        while (_past.Count > Math.Clamp(history, 0, 32)) _past.RemoveAt(0);
        _active = _source = next;
    }

    public int[] Previous()
    {
        if (_past.Count == 0) return Filter(_ => true);
        var previous = _past[^1];
        _past.RemoveAt(_past.Count - 1);
        return _active = _source = previous.Where(Eligible).ToArray();
    }

    public int[] Filter(Func<Citizen, bool> matches) =>
        _active = _source.Where(id => Eligible(id) && matches(sim.State.Citizens[id])).ToArray();

    // Losing a member mid-filter must not turn that filter into a new selection.
    public void Prune()
    {
        _active = _active.Where(Eligible).ToArray();
        _source = _source.Where(id => sim.State.Citizens.TryGetValue(id,out var c) && c.Health>0 && c.Nation==0).ToArray();
    }

    public bool Current(HashSet<int> workers, HashSet<int> soldiers)
    {
        if (_active.Length != workers.Count + soldiers.Count) return false;
        foreach (int id in _active) if (!workers.Contains(id) && !soldiers.Contains(id)) return false;
        return true;
    }
}

public sealed partial class Simulation
{
    public float HealthRatio(Citizen c) => Math.Clamp(c.Health / (c.Unit is UnitKind kind ? Rules.Units[kind].Health : 100f), 0, 1);
    public static bool Carrier(Citizen c) => c.Resupply != null || c.WorkOrder == WorkerOrder.Resupply;
    public static string UnitRole(Citizen c) => c.Unit is UnitKind kind ? UnitName(kind) : Carrier(c) ? "Supply" :
        c.Freight != null ? "Haulers" : "Workers";

    public bool Matches(Citizen c, UnitFilter filter, float wounded = .9f, float food = 1)
    {
        bool army = c.Unit != null;
        bool backing = c.Unit == UnitKind.FlagBearer || Carrier(c);
        bool idle = !c.Moving && c.Cargo <= 0 && !c.Reserved && c.Orders.Count == 0 &&
            c.PendingTasks is not { Count: > 0 } && c.Objective == null && !c.ReturningToSafety &&
            (army ? c.Order == Order.Hold && c.Activity is Activity.Guarding or Activity.Idle &&
                c.Tactics?.Action is null or Tactic.Stop or Tactic.Hold :
             c.Workplace == 0 && c.WorkOrder is WorkerOrder.Automatic or WorkerOrder.Hold && c.Activity == Activity.Idle);
        return filter switch
        {
            UnitFilter.Military => army,
            UnitFilter.Civilians => !army,
            UnitFilter.Workers => !army && !Carrier(c) && c.Freight == null,
            UnitFilter.Support => backing,
            UnitFilter.Combat => army && !backing,
            UnitFilter.Company => c.Company != 0,
            UnitFilter.Independent => army && c.Company == 0,
            UnitFilter.Artillery => c.Kit?.Equipped is "counterweights" or "field-cannons" or "industrial-artillery",
            UnitFilter.Infantry => c.Unit is UnitKind.Infantry or UnitKind.Militia or UnitKind.Spearman or UnitKind.Clubman,
            UnitFilter.Ranged => c.Unit is UnitKind.Archer or UnitKind.Slinger,
            UnitFilter.Scouts => c.Unit == UnitKind.Scout,
            UnitFilter.Standards => c.Unit == UnitKind.FlagBearer,
            UnitFilter.Carriers => Carrier(c),
            UnitFilter.Transport => c.CartInUse || c.Freight != null || c.Wild?.Boat != null,
            UnitFilter.Wounded => HealthRatio(c) < wounded,
            UnitFilter.Hungry => c.Hunger >= 50 || c.ShortMeals > 0,
            UnitFilter.Undersupplied => army && (HasLocalInventories && (FieldDays(c) < food ||
                State.Companies.TryGetValue(c.Company, out var company) && company.SupplyBlocker != null) ||
                c.Unit == UnitKind.Archer && Arrows(c) < 2),
            UnitFilter.Idle => idle,
            UnitFilter.Unordered => idle && (army ? !c.ManualMilitaryOrder : c.WorkOrder == WorkerOrder.Automatic),
            UnitFilter.Blocked => c.RouteFailures > 0 || c.RetryRouteAt > Tick || c.TrafficWait > 0,
            UnitFilter.Stragglers => State.Companies.TryGetValue(c.Company, out var f) &&
                State.Citizens.TryGetValue(f.Commander, out var leader) && leader.Position.DistanceTo(c.Position) > 24,
            _ => true
        };
    }
}
