namespace Sovereign.Core;

public sealed record RailSchedule(int Priority, int IntervalDays, float Target, bool Hold);
public sealed record RailReceipt(int Day, float Quantity, float Seconds);

public sealed partial class Simulation
{
    public string? ScheduleTrain(int nation, int id, RailSchedule schedule, float reserve)
    {
        if (!HasLocalInventories || !State.Trains.TryGetValue(id, out var train) || train.TreatyId != 0 ||
            !State.Railways.TryGetValue(train.Line, out var line) || line.Nation != nation || !DomesticRail(line))
            return "Choose one of your domestic freight trains.";
        if (schedule.Priority is < -1 or > 1 || schedule.IntervalDays is < 0 or > 7 ||
            !float.IsFinite(schedule.Target) || schedule.Target < 0 || !float.IsFinite(reserve) || reserve < 0 ||
            schedule.Target > DepotCapacity(State.Buildings[line.To], train.Material))
            return "Check priority, the departure interval and the receiving station's capacity.";
        train.Schedule = schedule == new RailSchedule(0, 0, 0, false) ? null : schedule;
        train.Reserve = reserve;
        return null;
    }

    // Each level buys a one-day head start. An old low-priority request
    // therefore takes precedence over a fresh urgent train after two days.
    private long TrainTurn(FreightTrain train)
    {
        int priority = train.TreatyId == 0 && !train.Returning ? train.Schedule?.Priority ?? 0 : 0;
        return train.ReadySince - (long)(priority * Rules.TickRate * Rules.SecondsPerDay);
    }

    public float FreightDelay(FreightTrain train) =>
        train.Schedule is { IntervalDays: > 0 } timetable && train.LastPickup is long picked
            ? Math.Max(0, timetable.IntervalDays * Rules.SecondsPerDay - (Tick - picked) / (float)Rules.TickRate) : 0;

    // Count cargo towards the receiving station until unloaded or sent back.
    private float InboundRail(int station, Resource material, FreightTrain? except = null) =>
        State.Trains.Values.Where(other => other != except && other.Load > 0 && other.Material == material &&
            other.Moving != other.Returning && State.Railways[other.Line].To == station).Sum(t => t.Load);

    private float InboundFreight(int station, Resource material) => State.Citizens.Values.Where(p => p.Health > 0 &&
        p.Freight is { Loaded: true } other && other.Destination == station && other.Material == material).Sum(p => p.Cargo);

    private bool LoadScheduledFreight(FreightTrain train, RailLine line, Building origin, float entryFuel)
    {
        var target = State.Buildings[line.To];
        float capacity = DepotCapacity(target, train.Material);
        bool capped = train.Schedule is { Target: > 0 };
        if (capped) capacity = Math.Min(capacity, train.Schedule!.Target);
        float space = capacity - LocalStock(target, train.Material) - InboundRail(line.To, train.Material, train) -
            InboundFreight(line.To, train.Material);
        if (HasFood && train.Material == Resource.Food)
            space = Math.Min(space, CargoSpace(target, train.Material) - InboundRail(line.To, train.Material, train) -
                InboundFreight(line.To, train.Material));
        float local = FactoryStock(origin, train.Material) - train.Reserve - (train.Material == Resource.Fuel ? entryFuel : 0);
        float delay = FreightDelay(train);
        bool held = train.Schedule?.Hold == true;
        float tonnage=HasAges?Studies(line.Nation).Directions[2] switch{1=>48,2=>36,_=>42}:42;
        train.Load = held || delay > 0 ? 0 : Math.Max(0, Math.Min(space, Math.Min(tonnage, local)));
        if (train.Load <= .01f)
        {
            train.Load = 0;
            if (train.Passengers is { Length: > 0 }) return true;
            train.Status = held ? "Freight paused by timetable" :
                delay > 0 ? $"Next freight slot in {delay:0.#} s" :
                space <= .01f ? capped ? "Destination target covered" : "Destination full · holding freight at origin" :
                train.Passengers is null ? "Waiting for scheduled freight" : "Waiting for freight or passengers";
            return false;
        }
        if (HasFood && train.Material == Resource.Food)
            train.CargoLots = PackFood(line.Nation, origin.Id, train.Load);
        origin.Inventory![(int)train.Material] -= train.Load;
        TransferFromStores(line.Nation, train.Material, train.Load);
        train.LastPickup = Tick;
        return true;
    }
}
