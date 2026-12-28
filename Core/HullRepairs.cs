namespace Sovereign.Core;

// A repair approval is a ceiling, not a reservation. Charge only for timber
// installed at the berth, so leaving early needs no refund or cargo transfer.
public sealed record HullRepair(int Port, int Wood, string? Problem = null);

public sealed partial class Simulation
{
    private float HullPatch(int nation) => 8 * Policy(nation).Factor(NationEffect.Shipbuilding);

    private bool FreeForRepairs(Vessel ship) => !ship.Moving && ship.SeaOrders is null && !ship.Patrolling && !ship.ReservedForPassage &&
        ship.Commerce is null && ship.Escort is null && ship.DefendingPort == 0 && !ExpeditionShip(ship) &&
        (State.Nations[ship.Nation].Raid is not { } raid || raid.Ship != ship.Id && raid.Escort != ship.Id) &&
        !State.Wars.Values.Any(w => w.Ended is null && w.BlockadeShip == ship.Id);

    private bool RepairBerth(Vessel ship, Building port) =>
        OpenReliefPort(port, ship.Nation) && port.VesselWork is null &&
        Berth(port.Position) is Point water && AtBerth(ship, water) && !NavalBlockade(ship.Nation, water);

    public HullRepair InspectHull(int nation, int vessel, int port)
    {
        if (!State.Vessels.TryGetValue(vessel, out var ship) || ship.Nation != nation || ship.Health <= 0)
            return new(port, 0, "Choose a ship in your fleet");
        float missing = Rules.Vessels[ship.Kind].Health - ship.Health;
        if (missing <= 0) return new(port, 0, "Hull intact");
        int wood = (int)MathF.Ceiling(missing / HullPatch(nation));
        if (!FreeForRepairs(ship)) return new(port, wood, "Finish the sailing order first");
        if (!State.Buildings.TryGetValue(port, out var site) || !RepairBerth(ship, site))
            return new(port, wood, "Stop at the selected port with a clear berth and an idle slipway");
        if (State.Vessels.Values.Any(v => v.Id != vessel && v.Repair?.Port == port))
            return new(port, wood, "Another ship is using the slipway");
        return new(port, wood);
    }

    public string? OrderHullRepair(int nation, int vessel, HullRepair? approval)
    {
        if (!State.Vessels.TryGetValue(vessel, out var ship) || ship.Nation != nation || ship.Health <= 0)
            return "Choose a ship in your fleet";
        if (approval is null)
        {
            ship.Repair = null;
            return null;
        }
        var quote = InspectHull(nation, vessel, approval.Port);
        if (quote.Problem is not null) return quote.Problem;
        if (quote != approval || ship.Repair is not null) return "Review the current repair cost";
        ship.Repair = quote;
        return null;
    }

    public string? RepairDelay(Vessel ship)
    {
        if (ship.Repair is not { } job) return null;
        if (!State.Buildings.TryGetValue(job.Port, out var site) || !RepairBerth(ship, site))
            return "Berth closed or blockaded";
        if (!OnDuty(site)) return "Waiting for a port worker";
        return RepairWood(ship.Nation, site) < 1 ? "Waiting for wood" : null;
    }

    private float RepairWood(int nation, Building site) => HasLocalInventories
        ? AvailableNearby(nation, Resource.Wood, BuildingEntrance(site))
        : State.Nations[nation].Amount(Resource.Wood);

    private void AdvanceHullRepairs()
    {
        foreach (var ship in State.Vessels.Values)
        {
            int id = ship.Nation;
            var owner = State.Nations[id];
            var hull = Rules.Vessels[ship.Kind];
            // A damaged AI ship at its home pier can regain eligibility for
            // supply and escort duties without drawing on emergency reserves.
            if (ship.Repair is null && owner.Computer && ship.Health > 0 && ship.Health < hull.Health * .65f &&
                ship.Passengers.Length == 0 && ship.Hold.All(q => q == 0) && FreeForRepairs(ship) &&
                InspectHull(id, ship.Id, ship.HomePort) is { Problem: null } quote &&
                owner.Amount(Resource.Wood) >= quote.Wood + 40 && OnDuty(State.Buildings[quote.Port]) &&
                RepairWood(id, State.Buildings[quote.Port]) >= quote.Wood)
                ship.Repair = quote;

            if (ship.Repair is not { } job) continue;
            if (!FreeForRepairs(ship) || ship.Health <= 0 || ship.Health >= hull.Health || job.Wood < 1 ||
                !State.Buildings.TryGetValue(job.Port, out var site) || site.Nation != id || site.Health <= 0 ||
                !IsPort(site.Kind) || Berth(site.Position) is not Point berth || !AtBerth(ship, berth) ||
                owner.Computer && owner.Amount(Resource.Wood) < 41)
            {
                ship.Repair = null;
                continue;
            }
            if (RepairDelay(ship) is not null) continue;
            float wood = SpendNear(id, Resource.Wood, 1, BuildingEntrance(site));
            ship.Health = Math.Min(hull.Health, ship.Health + HullPatch(id) * wood);
            ship.Repair = job.Wood > 1 && ship.Health < hull.Health - .001f ? job with { Wood = job.Wood - 1 } : null;
            if (ship.Repair is not null) continue;
            if (ship.Health >= hull.Health - .001f) ship.Health = hull.Health;
            Record(HistoricalEventKind.Voyage, id, ship.Id, hull.Name, ship.Position,
                ship.Health == hull.Health ? "Hull repaired at port" : "Hull repair budget exhausted", site.Id, ship.Health);
        }
    }
}
