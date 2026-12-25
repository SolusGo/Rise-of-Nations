namespace Sovereign.Core;

public sealed partial class Simulation
{
    private Building? CourtSeat(Nation nation) => State.Buildings.Values
        .Where(site => site.Nation == nation.Id && site.Complete && site.Health > 0 &&
            (site.Id == nation.SeatBuilding || site.Kind == BuildingKind.TownHall && site.Position.DistanceTo(nation.Capital) < 10))
        .OrderByDescending(site => site.Id == nation.SeatBuilding).ThenBy(site => site.Id).FirstOrDefault();

    public string? EvacuateLeader(int nation)
    {
        if ((uint)nation >= State.Nations.Count || State.Nations[nation].Exile is not ExileMission mission ||
            State.Nations[nation].Leader?.Citizen != mission.Holder || !State.Citizens.TryGetValue(mission.Holder, out var leader))
            return "A recognised government in exile needs a serving leader.";
        if (leader.Court is not null) return "The leader is already on a diplomatic journey.";
        if (!CanOrder(leader, nation) || leader.WorkOrder != WorkerOrder.Automatic || leader.Cargo > .001f ||
            leader.Migration is not null || leader.Supply is not null || leader.AgentMission != 0 ||
            leader.PendingTasks is { Count: > 0 } || leader.IslandCamp != 0 || leader.StrikeUntilDay > Day)
            return "The leader must be an available civilian with no cargo, mission or manual orders.";
        if (MayFight(nation, mission.Host) ||
            !(LiveTreaties(nation, mission.Host, TreatyKind.DefensiveAlliance).Any() ||
              LiveTreaties(nation, mission.Host, TreatyKind.Federation).Any()) ||
            CourtSeat(State.Nations[mission.Host]) is not Building seat ||
            SettlementOf(seat) is not { AbandonedDay: null, Residents: > 0 } town || Occupant(town) is not null)
            return "The host needs a valid pact and a safe government seat.";
        Point destination = Entrance(seat, leader.Id);
        var route = TravelRoute(leader.Position, destination, nation);
        if (route.Count == 0) return "There is no open land route to the host.";
        Release(leader);
        leader.WorkOrder = WorkerOrder.Hold;
        leader.Court = new(mission.Host, seat.Id, false);
        leader.Activity = Activity.GoingToWork;
        FollowRoute(leader, destination, route);
        RefreshAssignments();
        CourtEvent(leader, mission.Host, "Left for refuge in " + State.Nations[mission.Host].Name);
        return null;
    }

    private void ContinueCourtJourney(Citizen leader, CourtJourney trip)
    {
        var nation = State.Nations[leader.Nation];
        if (!State.Buildings.TryGetValue(trip.Seat, out var seat) || !seat.Complete || seat.Health <= 0 ||
            seat.Nation != (trip.Returning ? leader.Nation : trip.Host) ||
            !trip.Returning && (nation.Exile?.Holder != leader.Id || nation.Exile?.Host != trip.Host))
        {
            Release(leader);
            return;
        }
        leader.Activity = Activity.Resting;
        if (trip.Arrived) return;
        Point door = Entrance(seat, leader.Id);
        if (leader.Position.DistanceTo(door) > .84f)
        {
            if (Travel(leader, door)) leader.Activity = Activity.GoingToWork;
            return;
        }
        if (trip.Returning)
        {
            CourtEvent(leader, trip.Host, "Returned to the restored government seat");
            Release(leader);
        }
        else
        {
            leader.Court = trip with { Arrived = true };
            CourtEvent(leader, trip.Host, "Reached refuge in " + State.Nations[trip.Host].Name);
        }
    }

    private void CourtEvent(Citizen leader, int host, string reason)
    {
        Record(HistoricalEventKind.Exile, leader.Nation, leader.Id, leader.PersonalName, leader.Position,
            reason, host, witnesses: [leader.Nation, host]);
        string message = $"{leader.PersonalName} · {reason}";
        Tell(leader.Nation, message);
        Tell(host, message);
    }
}
