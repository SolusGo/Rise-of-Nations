namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static void CheckStationRepair(Balance rules, string snapshot, int id, int depot)
    {
        static void Check(bool test, string message)
        {
            if (!test) throw new InvalidOperationException(message);
        }

        var sim = Load(rules, snapshot);
        var state = sim.State;
        var line = state.Railways[id];
        line.Health = 16;
        var platform = state.Buildings[line.From];
        var distant = state.Buildings[depot];
        int tools = (int)Resource.Tools;
        distant.Inventory![tools] += platform.Inventory![tools];
        platform.Inventory[tools] = 0;
        var owner = state.Nations[0];
        float opening = owner.Amount(Resource.Tools);
        var costs = RailRepairCost(line);
        string start = sim.Save();
        var report = sim.RepairSupplies(0, id)!;
        Check(report.Load is { Material: Resource.Tools } && report.Load.Quantity == costs[Resource.Tools] &&
            sim.RepairRail(0, id) != null && sim.RepairSupplies(1, id) == null && sim.Save() == start, "Repair spent remote stock");
        var load = report.Load!;
        Check(sim.SendRepairLoad(1, id, load) != null && sim.SendRepairLoad(0, id, load with { Quantity = 500 }) != null &&
            sim.Save() == start, "Wrong nation or modified repair quote");
        var auto = Load(rules, start);
        var ai = auto.State.Nations[0];
        ai.Computer = true;
        var track = auto.State.Railways[id];
        ai.Administration.Paused = true;
        auto.MaintainTrack(ai, track);
        ai.Administration.Paused = false;
        track.Closed = true;
        auto.MaintainTrack(ai, track);
        Check(!auto.State.Citizens.Values.Any(c => c.Freight != null), "Paused or closed railway took a worker");
        track.Closed = false;
        auto.MaintainTrack(ai, track);
        auto.MaintainTrack(ai, track);
        Check(auto.State.Citizens.Values.Count(c => c.Freight is { RailWorks: true }) == 1, "Expected one AI parts carrier");

        line.Health = 100;
        Check(sim.SendRepairLoad(0, id, load) != null, "A stale request took a worker");
        line.Health = 16;
        Check(sim.SendRepairLoad(0, id, load) == null && sim.SendRepairLoad(0, id, load) != null,
            "Missing order or duplicate parts load");
        var carrier = state.Citizens[sim.RepairSupplies(0, id)!.Carrier];
        owner.Administration.Paused = true;
        sim = Load(rules, sim.Save());
        var cancelled = Load(rules, sim.Save());
        cancelled.State.Railways[id].Health = 100;
        for (int t = 0; t < 12; t++) cancelled.Advance();
        Check(cancelled.State.Citizens[carrier.Id].Freight == null &&
            cancelled.State.Buildings[depot].Inventory![tools] == distant.Inventory[tools], "Stale pickup after repair");
        line = sim.State.Railways[id];
        owner = sim.State.Nations[0];
        platform = sim.State.Buildings[line.From];
        carrier = sim.State.Citizens[carrier.Id];
        Simulation? twin = null;
        for (int tick = 0; tick < 160 * rules.TickRate && carrier.Freight != null; tick++)
        {
            sim.Advance();
            twin?.Advance();
            if (carrier.Freight is { Loaded: true } && twin == null)
            {
                Check(line.Health == 16 && sim.RepairRail(0, id) != null &&
                    sim.RepairSupplies(0, id) is { Load: null, Carrier: > 0 }, "Spent cargo still on the road");
                twin = Load(rules, sim.Save());
            }
        }
        Check(twin != null && sim.Save() == twin.Save() && carrier.Freight == null && carrier.Cargo == 0 &&
            carrier.WorkOrder == WorkerOrder.Automatic && line.Health == 16 && owner.Amount(Resource.Tools) == opening,
            $"Parts trip at tick {sim.Tick}: replay {twin != null && sim.Save() == twin.Save()}, amount {owner.Amount(Resource.Tools)} / {opening}, " +
            $"order {carrier.WorkOrder} freight {carrier.Freight != null} cargo {carrier.Cargo} track {line.Health} local {platform.Inventory![tools]}");
        Check(sim.RepairRail(0, id) == null && twin!.RepairRail(0, id) == null && sim.Save() == twin.Save() &&
            sim.RepairRail(0, id) != null && line.Health == 100 && owner.Amount(Resource.Tools) == opening - costs[Resource.Tools],
            "Crew did not pay once after delivery");
        Console.WriteLine($"Repair shipment {load.Quantity} tools. Ownership, stale quotes, duplicate requests, pause, closure and mid-load replay passed.");
    }
}
