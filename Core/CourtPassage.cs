namespace Sovereign.Core;

// The ordinary vessel manifest owns the passenger. A passage reserves a berth
// pair and names the person whose court journey controls the ship.
public sealed record CourtPassage(int Leader, int Origin, int Destination);

public sealed partial class Simulation
{
    public Vessel? CourtTransport(Citizen leader) => leader.Court is null ? null :
        State.Vessels.Values.FirstOrDefault(v => v.Passage?.Leader == leader.Id);

    private bool PassagePort(int nation, int owner, int id, out Building port, out Point water, bool allowBlockade = false)
    {
        water = default;
        port = State.Buildings.GetValueOrDefault(id)!;
        if (port is null || port.Nation != owner || !IsPort(port.Kind) || !port.Complete || port.Health <= 0 ||
            owner != nation && (MayFight(nation, owner) || KnownForeignStructure(nation, id) is not { Complete: true } known ||
                known.Nation != owner || !IsPort(known.Kind)) ||
            SettlementOf(port) is { } town && Occupant(town) is not null ||
            Berth(port.Position) is not Point berth || !allowBlockade && NavalBlockade(nation, berth)) return false;
        water = berth;
        return true;
    }

    private bool AtBerth(Vessel ship, Point berth) => !ship.Moving && ship.Position.DistanceTo(berth) <= 3.8f &&
        Water.Clear(ship.Position, berth);

    private bool BookPassage(Citizen leader, CourtJourney trip, Building seat)
    {
        int nation = leader.Nation;
        int from = trip.Returning ? trip.Host : nation;
        int to = trip.Returning ? nation : trip.Host;
        var boats = State.Vessels.Values.Where(v => v.Nation == nation && v.Kind == VesselKind.TroopTransport &&
                v.Health > 0 && !v.ReservedForPassage && !v.Moving && v.SeaOrders is null && !v.Patrolling && v.Escort is null && v.Commerce is null &&
                !ExpeditionShip(v) && State.Nations[nation].Raid?.Ship != v.Id && v.Passengers.Length == 0 &&
                v.Hold.All(amount => amount <= .001f) && LivingCrew(v).Length >= Rules.Vessels[v.Kind].Crew)
            .OrderBy(v => v.Id).ToArray();
        if (boats.Length == 0) return false;
        IEnumerable<Building> Ports(int owner, Point near) => State.Buildings.Values
            .Where(b => b.Nation == owner && IsPort(b.Kind) && SameShore(near, b.Position))
            .OrderBy(b => near.DistanceTo(b.Position)).ThenBy(b => b.Id);

        Point end = Entrance(seat, leader.Id);
        foreach (var source in Ports(from, leader.Position))
        {
            if (!PassagePort(nation, from, source.Id, out _, out var begin) ||
                boats.FirstOrDefault(v => AtBerth(v, begin)) is not { } boat) continue;
            Point start = Entrance(source, leader.Id);
            var boarding = TravelRoute(leader.Position, start, nation);
            if (boarding.Count == 0) continue;
            foreach (var landing in Ports(to, end))
            {
                Point quay = Entrance(landing, leader.Id);
                if (!PassagePort(nation, to, landing.Id, out _, out var berth) ||
                    !Terrain.Walkable(quay) || BlocksMovement(nation, quay) ||
                    TravelRoute(quay, end, nation).Count == 0 ||
                    ConvoyRoute(nation, boat.Position, berth).Count == 0) continue;
                Release(leader);
                leader.WorkOrder = WorkerOrder.Hold;
                leader.Court = trip;
                leader.Activity = Activity.GoingToWork;
                boat.Passage = new(leader.Id, source.Id, landing.Id);
                FollowRoute(leader, start, boarding);
                CourtEvent(leader, trip.Host, $"Heading to port #{source.Id} to board transport #{boat.Id}");
                return true;
            }
        }
        return false;
    }

    private void EndPassage(Vessel ship, string reason)
    {
        var passage = ship.Passage;
        ship.Passage = null;
        if (passage is null || !State.Citizens.TryGetValue(passage.Leader, out var leader) ||
            leader.Court is not { } trip) return;
        CourtEvent(leader, trip.Host, reason);
        Release(leader);
    }

    private bool ValidRefuge(Citizen leader, CourtJourney trip) =>
        State.Nations[leader.Nation].Exile is { } mission && mission.Holder == leader.Id && mission.Host == trip.Host &&
        CourtPact(leader.Nation, trip.Host) && State.Buildings.TryGetValue(trip.Seat, out var site) &&
        site.Nation == trip.Host && site.Complete && site.Health > 0 &&
        SettlementOf(site) is { AbandonedDay: null, Residents: > 0 } town && Occupant(town) is null;

    private void BoardPassage(Vessel ship, Citizen leader, CourtJourney trip)
    {
        var passage = ship.Passage!;
        int nation = leader.Nation;
        if (!trip.Returning && !ValidRefuge(leader, trip) || ship.Nation != nation || ship.Health <= 0 ||
            !HasCrew(ship) || ship.Passengers.Length != 0 ||
            !PassagePort(nation, trip.Returning ? trip.Host : nation, passage.Origin, out var port, out var start) ||
            !AtBerth(ship, start) ||
            !PassagePort(nation, trip.Returning ? nation : trip.Host, passage.Destination, out _, out var end))
        {
            EndPassage(ship, "The crossing closed before embarkation");
            return;
        }
        Point quay = Entrance(port, leader.Id);
        if (leader.Position.DistanceTo(quay) > .84f)
        {
            if (Travel(leader, quay)) leader.Activity = Activity.GoingToWork;
            return;
        }
        if (!SetCourse(ship, end, true))
        {
            EndPassage(ship, "No safe passage past the patrols");
            return;
        }
        leader.Embarked = ship.Id;
        leader.Position = ship.Position;
        leader.Activity = Activity.Resting;
        ship.Passengers = [leader.Id];
        CourtEvent(leader, trip.Host, $"Boarded transport #{ship.Id} for {State.Nations[trip.Returning ? nation : trip.Host].Name}");
    }

    private void RecallPassage(Vessel ship, Citizen leader, int host, int home)
    {
        leader.Court = new(host, home, true);
        ship.Path.Clear();
        ship.Waypoint = 0;
        ship.Passage = ship.Passage! with { Destination = 0 };
        CourtEvent(leader, host, "Recalled to a safe home harbour");
        DivertHome(ship, leader);
    }

    private void DivertHome(Vessel ship, Citizen leader)
    {
        foreach (var port in State.Buildings.Values.Where(b => b.Nation == ship.Nation && IsPort(b.Kind))
            .OrderByDescending(b => ship.Passage!.Origin == b.Id)
            .ThenBy(b => b.Position.DistanceTo(ship.Position)).ThenBy(b => b.Id))
        {
            if (!PassagePort(ship.Nation, ship.Nation, port.Id, out _, out var berth) ||
                !Terrain.Walkable(Entrance(port, leader.Id)) || BlocksMovement(ship.Nation, Entrance(port, leader.Id)) ||
                !SetCourse(ship, berth, true)) continue;
            ship.Passage = ship.Passage! with { Destination = port.Id };
            return;
        }
    }

    private void AdvancePassage(Vessel ship, CourtPassage passage)
    {
        if (!State.Citizens.TryGetValue(passage.Leader, out var leader) || leader.Health <= 0 ||
            leader.Nation != ship.Nation || leader.Court is not { } trip || leader.Embarked != 0 && leader.Embarked != ship.Id)
        {
            ship.Passage = null;
            return;
        }
        if (leader.Embarked == 0)
        {
            if (Tick % Rules.TickRate == 0 && (!trip.Returning && !ValidRefuge(leader, trip) ||
                !PassagePort(ship.Nation, trip.Returning ? trip.Host : ship.Nation,
                    passage.Origin, out _, out var start) || !AtBerth(ship, start)))
                EndPassage(ship, "The crossing closed before embarkation");
            return;
        }
        leader.Position = ship.Position;
        if (Tick % Rules.TickRate != 0) return;
        if (!trip.Returning && !ValidRefuge(leader, trip))
        {
            RecallPassage(ship, leader, trip.Host, 0);
            return;
        }
        int owner = trip.Returning ? ship.Nation : trip.Host;
        if (PassagePort(ship.Nation, owner, passage.Destination, out var landing, out var berth) &&
            Terrain.Walkable(Entrance(landing, leader.Id)) && !BlocksMovement(ship.Nation, Entrance(landing, leader.Id)))
        {
            if (ship.Moving) return;
            if (AtBerth(ship, berth))
            {
                ship.Passage = null;
                ship.Passengers = ship.Passengers.Where(id => id != leader.Id).ToArray();
                leader.Embarked = 0;
                leader.Position = Entrance(landing, leader.Id);
                CourtEvent(leader, trip.Host, $"Came ashore at port #{landing.Id}");
                ContinueCourtJourney(leader, trip);
                return;
            }
            if (SetCourse(ship, berth, true)) return;
        }
        if (!trip.Returning) RecallPassage(ship, leader, trip.Host, 0);
        else
        {
            ship.Path.Clear();
            ship.Waypoint = 0;
            DivertHome(ship, leader);
        }
    }
}
