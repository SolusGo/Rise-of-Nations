namespace Sovereign.Core;

// A host recognises a government diplomatically. This changes neither the
// physical location of its leader nor the title to any occupied territory.
public readonly record struct ExileMission(int Host, int SinceDay, int Holder, string Name);
public sealed record CourtJourney(int Host, int Seat, bool Returning, bool Arrived = false);

public sealed partial class Simulation
{
    private bool CourtPact(int nation, int host) => !MayFight(nation, host) &&
        (ProtectedCourt(State.Nations[nation],host) || LiveTreaties(nation, host, TreatyKind.DefensiveAlliance).Any() ||
         LiveTreaties(nation, host, TreatyKind.Federation).Any() || ProtectionOf(nation)?.Proposer == host);

    private void ReviewExile(Nation nation, bool functioning)
    {
        var previous = nation.Exile;
        var office = nation.Leader;
        if (functioning || nation.AbsorbedBy is not null || office is null ||
            !State.Citizens.TryGetValue(office.Citizen, out var leader) || leader.Health <= 0 || leader.Nation != nation.Id)
        {
            EndAsylum(nation,functioning?"Domestic seat restored.":"Mandate ended.");
            if (previous is not null) EndExile(nation, functioning ? "Domestic seat restored" : "Mandate ended", functioning);
            if (functioning || nation.AbsorbedBy is not null) nation.SeatLostDay = 0;
            return;
        }
        if (nation.SeatLostDay == 0) nation.SeatLostDay = Day;
        if (!HasDiplomacy || Day - nation.SeatLostDay < 2) return;

        // Retain a valid host. If the pact expires, seek a different consenting
        // ally with a functioning seat. Exile never creates a new treaty.
        var partner = State.Nations.Where(n => n.Id != nation.Id && n.AbsorbedBy is null && n.Leader is not null &&
                CourtPact(nation.Id, n.Id) &&
                State.Settlements.Values.Any(t => t.Nation == n.Id && t.Capital && t.AbandonedDay is null &&
                    t.Residents > 0 && Occupant(t) is null) &&
                State.Buildings.Values.Any(site => site.Nation == n.Id && site.Complete && site.Health > 0 &&
                    (site.Id == n.SeatBuilding || site.Kind == BuildingKind.TownHall && site.Position.DistanceTo(n.Capital) < 10)))
            .OrderByDescending(n => ProtectedCourt(nation,n.Id)).ThenByDescending(n => previous?.Host == n.Id).ThenBy(n => n.Capital.DistanceTo(nation.Capital))
            .ThenBy(n => n.Id).FirstOrDefault();
        if (previous is ExileMission mission)
        {
            if (mission.Host == partner?.Id && mission.Holder == office.Citizen)
            {
                if (nation.Computer && leader.Court is null) EvacuateLeader(nation.Id);
                return;
            }
            EndExile(nation, mission.Host == partner?.Id ? "New leadership" : "Host agreement or safe seat lost");
        }
        if (partner is null) return;
        nation.Exile = new ExileMission(partner.Id, previous?.Host == partner.Id ? previous.Value.SinceDay : Day,
            office.Citizen, office.Name);
        string message = $"{partner.Name} recognises the government of {nation.Name} in exile under {office.Name}";
        Record(HistoricalEventKind.Exile, nation.Id, office.Citizen, office.Name, partner.Capital, message,
            partner.Id, witnesses: [nation.Id, partner.Id]);
        Tell(nation.Id, message);
        Tell(partner.Id, message);
        if (nation.Computer) EvacuateLeader(nation.Id);
    }

    private void EndExile(Nation nation, string reason, bool restored = false)
    {
        if (nation.Exile is not ExileMission mission) return;
        string message = $"{nation.Name} ended its mission in {State.Nations[mission.Host].Name} · {reason}";
        Record(HistoricalEventKind.Exile, nation.Id, mission.Holder, mission.Name, nation.Capital, message,
            mission.Host, Day - mission.SinceDay, [nation.Id, mission.Host]);
        Tell(nation.Id, message);
        Tell(mission.Host, message);
        nation.Exile = null;
        if (!State.Citizens.TryGetValue(mission.Holder, out var holder) || holder.Court?.Host != mission.Host) return;
        var home = restored ? CourtSeat(nation) : null;
        if (holder.Embarked != 0 && CourtTransport(holder) is { } boat)
        {
            RecallPassage(boat, holder, mission.Host, home?.Id ?? 0);
            return;
        }
        Release(holder);
        if (holder.Health > 0 && holder.Nation == nation.Id && nation.AbsorbedBy is null && home is not null)
        {
            holder.WorkOrder = WorkerOrder.Hold;
            holder.Court = new(mission.Host, home.Id, true);
            ContinueCourtJourney(holder, holder.Court);
        }
    }
}
