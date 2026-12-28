namespace Sovereign.Core;

public sealed record FreightStop(int Origin, int Destination, Resource Material, float Reserve, float Target, int Priority = 1);
public sealed record FreightReceipt(int Day, int Origin, int Destination, Resource Material, float Quantity, float Seconds, bool Cart);
public sealed record FreightJourney(float Seconds, bool Threat, int Guards, int Traffic);

public sealed partial class Simulation
{
    public const int FreightStopLimit = 6;

    public int AssignFreightRoute(int nation, IEnumerable<int> workers, IReadOnlyList<FreightStop> stops, bool hireCarts)
    {
        if (!HasLocalInventories || stops.Count is < 1 or > FreightStopLimit ||
            stops.DistinctBy(s => (s.Origin, s.Destination, s.Material)).Count() != stops.Count) return 0;
        var plan = new FreightStop[stops.Count];
        for (int i = 0; i < stops.Count; i++)
        {
            var stop = stops[i];
            if (stop.Priority is < 0 or > 2 || !Enum.IsDefined(stop.Material) || stop.Material == Resource.Gold ||
                !float.IsFinite(stop.Reserve) || stop.Reserve < 0 || !float.IsFinite(stop.Target) || stop.Target <= 0 ||
                !OpenFreightStop(nation, stop, out var source, out var receiver) ||
                TravelRoute(BuildingEntrance(source), BuildingEntrance(receiver), nation).Count == 0) return 0;
            plan[i] = stop with { Target = Math.Min(stop.Target, DepotCapacity(receiver, stop.Material)) };
        }
        return AssignFreightCrew(nation, workers, plan[0], hireCarts, plan);
    }

    private bool OpenFreightStop(int nation, FreightStop stop, out Building source, out Building receiver)
    {
        source = State.Buildings.GetValueOrDefault(stop.Origin)!;
        receiver = State.Buildings.GetValueOrDefault(stop.Destination)!;
        return stop.Origin != stop.Destination && source is { Health: > 0 } && receiver is { Health: > 0 } &&
            source.Nation == nation && receiver.Nation == nation && DepotCapacity(source, stop.Material) > 0 &&
            DepotCapacity(receiver, stop.Material) > 0;
    }

    private float FreightDemand(Building source, Building receiver, Resource material, float reserve, float target)
    {
        float incoming = InboundFreight(receiver.Id, material);
        if (receiver.Kind == BuildingKind.FreightStation) incoming += InboundRail(receiver.Id, material);
        float free = LocalStock(source, material) - reserve - ReservedAt(source.Id, material);
        float room = Math.Min(target, DepotCapacity(receiver, material)) - LocalStock(receiver, material);
        if(HasFood && material==Resource.Food) room=Math.Min(room,FoodSpace(receiver.Nation,receiver.Id));
        return Math.Min(free, room - incoming);
    }

    // Never change the destination of a paid load. Ties rotate after each
    // successful trip. A blocked, empty or full stop doesn't stall the circuit.
    private bool ChooseFreightStop(Citizen worker, FreightOrder order)
    {
        if (order.Stops is not { Length: > 0 } stops || order.Loaded) return true;
        bool anyOpen = false;
        int start = Math.Clamp(order.NextStop, 0, stops.Length - 1);
        for (int priority = 2; priority >= 0; priority--)
        for (int i = 0; i < stops.Length; i++)
        {
            int index = (start + i) % stops.Length;
            var stop = stops[index];
            if (stop.Priority != priority || !OpenFreightStop(worker.Nation, stop, out var source, out var destination)) continue;
            anyOpen = true;
            if (FreightDemand(source, destination, stop.Material, stop.Reserve, stop.Target) <= .05f) continue;
            Point pickup = Entrance(source, worker.Id);
            Point drop = Entrance(destination, worker.Id);
            if (worker.Position.DistanceTo(pickup) > SupplyReach && TravelRoute(worker.Position, pickup, worker.Nation).Count == 0 ||
                TravelRoute(pickup, drop, worker.Nation).Count == 0) continue;
            order.Origin = source.Id;
            order.Destination = destination.Id;
            order.Material = stop.Material;
            order.Reserve = stop.Reserve;
            order.Target = stop.Target;
            order.NextStop = index;
            return true;
        }
        if (order.FinishTrip)
        {
            EndFreightRoute(worker.Nation, worker.Id);
            Tell(worker.Nation,$"{worker.PersonalName} skipped the delivery. Check access, remaining stock and destination capacity.");
        }
        else if (!anyOpen) UnassignFreight(worker, "All freight stops are unavailable");
        else
        {
            worker.Activity = Activity.Idle;
            worker.NextAction = Time + 2;
        }
        return false;
    }

    private void RecordFreightTrip(Citizen worker, FreightOrder order, float quantity)
    {
        if (order.Stops is not { Length: > 0 } plan || quantity <= 0) return;
        var receipt = new FreightReceipt(Day, order.Origin, order.Destination, order.Material, quantity,
            Math.Max(0, Tick - order.LoadedTick) / (float)Rules.TickRate, worker.CartInUse);
        order.Receipts = [receipt, .. (order.Receipts ?? []).Take(4)];
        order.NextStop = (order.NextStop + 1) % plan.Length;
    }

    public bool EndFreightRoute(int nation, int id)
    {
        if (!State.Citizens.TryGetValue(id, out var worker) || worker.Nation != nation || worker.Health <= 0 ||
            worker.WorkOrder != WorkerOrder.Freight || worker.Freight is not { Stops.Length: > 0 } trip) return false;
        if (trip.Loaded) trip.FinishTrip = true;
        else
        {
            Release(worker);
            worker.WorkOrder = WorkerOrder.Hold;
        }
        return true;
    }

    // Only inspect the selected nation's own driver and currently visible troops.
    public FreightJourney? InspectFreight(int viewer, int id)
    {
        if (!State.Citizens.TryGetValue(id, out var worker) || worker.Nation != viewer || worker.Health <= 0 ||
            worker.Freight is not { } trip || trip.TreatyId != 0) return null;
        Point a = worker.Position;
        float seconds = 0;
        bool threat = FindEnemy(viewer, a, 10, true) != null;
        foreach (var b in worker.Path.Skip(worker.Waypoint))
        {
            float distance = a.DistanceTo(b);
            int samples = Math.Max(1, (int)Math.Ceiling(distance / 2));
            for (int i = 0; i < samples; i++)
            {
                Point p = Point.Lerp(a, b, (i + .5f) / samples);
                float speed = Paving.SpeedAt(p);
                seconds += distance / samples / (worker.CartInUse ? TeamSpeed(speed) : speed);
                threat |= FindEnemy(viewer, p, 10, true) != null;
            }
            a = b;
        }
        int guards = State.Citizens.Values.Count(c => c.Nation == viewer && c.Health > 0 && c.Embarked == 0 &&
            c.Order == Order.Escort && c.Objective?.Id == id);
        int traffic = State.Citizens.Values.Count(c => c.Nation == viewer && c.Health > 0 &&
            c.Freight is { } other && other.Origin == trip.Origin && other.Destination == trip.Destination);
        return new FreightJourney(seconds / Math.Max(.01f, BaseTravelSpeed(worker)), threat, guards, traffic);
    }
}
