namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal void VerifyRailSchedule(int lineId)
    {
        static void Check(bool valid, string why)
        {
            if (!valid) throw new InvalidOperationException(why);
        }
        var line = State.Railways[lineId];
        var source = State.Buildings[line.From];
        var target = State.Buildings[line.To];
        var pair = State.Trains.Values.Where(t => t.Line == lineId).ToArray();
        var regular = pair[0];
        var urgent = pair[1];
        float steel = LocalStock(target, Resource.Steel);
        float fuel = State.Nations[0].Amount(Resource.Fuel);
        float total = State.Nations[0].Amount(Resource.Steel);
        var slot = new RailSchedule(1, 3, steel + 6, false);
        Check(ScheduleTrain(1, urgent.Id, slot, 5) != null && ScheduleTrain(0, urgent.Id, slot with { Target = float.NaN }, 5) != null &&
            ScheduleTrain(0, urgent.Id, slot, -1) != null && urgent.Schedule is null, "Invalid or foreign timetable");
        Check(ScheduleTrain(0, urgent.Id, slot, 5) == null, "Set urgent schedule");
        var waiting = new FreightTrain { ReadySince = 0, Schedule = new(-1, 0, 0, false) };
        var recent = new FreightTrain { ReadySince = (long)(3 * Rules.TickRate * Rules.SecondsPerDay), Schedule = slot };
        Check(TrainTurn(waiting) < TrainTurn(recent), "Age overrides even a two-level priority difference");
        DispatchTrains();
        Check(urgent.Moving && !regular.Moving && urgent.Load == 6 && regular.Status.Contains("Signal red") &&
            State.Nations[0].Amount(Resource.Fuel) == fuel - RailFuel(line.Length), $"Priority departure, fuel and stock target. {urgent.Status}, {urgent.Load}");
        var hold = new RailSchedule(0, 0, 0, true);
        Check(ScheduleTrain(0, regular.Id, hold, 0) == null && ScheduleTrain(0, urgent.Id, slot with { Target = steel + 2 }, 5) == null &&
            urgent.Load == 6 && InboundRail(target.Id, Resource.Steel) == 6, "Editing in motion never changes paid cargo");
        var resumed = Load(Rules, Save());
        for (int i = 0; i < Rules.TickRate * 35 && (urgent.Delivered == 0 || urgent.Moving || urgent.Returning); i++)
        {
            Advance();
            resumed.Advance();
        }
        Check(Save() == resumed.Save() && urgent.Receipts is [{ Quantity: 6, Seconds: > 0 }] && !urgent.Moving && !urgent.Returning &&
            Math.Abs(State.Nations[0].Amount(Resource.Steel) - total) < .01f && LocalStock(target, Resource.Steel) == steel + 6,
            $"Delivery, empty return and saved receipt. {urgent.Status}, delivered {urgent.Delivered}");
        float after = State.Nations[0].Amount(Resource.Fuel);
        DispatchTrains();
        Check(FreightDelay(urgent) > 0 && urgent.Status.StartsWith("Next freight") && regular.Status.Contains("paused") &&
            State.Nations[0].Amount(Resource.Fuel) == after, "Wait and hold do not spend fuel");
        ScheduleTrain(0, urgent.Id, slot with { IntervalDays = 0 }, 5);
        DispatchTrains();
        Check(!urgent.Moving && urgent.Status.Contains("covered") && FactoryStock(source, Resource.Steel) > 5, "Stock target stops new loading");
        ScheduleTrain(0, urgent.Id, new(0, 0, 0, false), 0);
        DispatchTrains();
        Check(urgent.Schedule is null && urgent.Moving, "Restore continuous service");
        Console.WriteLine("Priority, age, shared signals, schedules, station target, mid-trip reload and receipts passed.");
    }
}
