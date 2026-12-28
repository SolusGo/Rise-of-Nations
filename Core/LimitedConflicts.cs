namespace Sovereign.Core;

public sealed partial class Simulation
{
    private const int DaysToHoldObjective = 2;

    private void ConcludeWar(War war)
    {
        war.Ended = Day;
        RecallBlockade(war);
        State.RoadRevision++;
        var demobilising = war.Attackers.Concat(war.Defenders).Where(nation => !State.Wars.Values.Any(other =>
            other.Ended is null && (other.Attackers.Contains(nation) || other.Defenders.Contains(nation)))).ToHashSet();
        var claimant = State.Nations[war.Declarer];
        int[]? expedition = war.ObjectiveSite != 0 && claimant.Computer && demobilising.Contains(claimant.Id)
            ? claimant.Operation?.Participants : null;
        EndCoalition(war);
        var relief = war.Defenders.Select(id => (Country: State.Nations[id], Mission: State.Nations[id].Operation))
            .Where(p => p.Mission?.ReliefWar == war.Id).ToArray();
        StandDownAfterPeace(demobilising);
        foreach (var (country, mission) in relief) EndReliefMission(country, mission!);
        if (expedition is { Length: > 0 }) Retreat(claimant.Id, expedition);
        if (war.ObjectiveHeldDays >= DaysToHoldObjective && State.Buildings.TryGetValue(war.ObjectiveSite, out var site) &&
            site is { Kind: BuildingKind.IronMine, Health: > 0 })
            RecordDiplomacy(war.Declarer, war.Defender, war.Id, "The mine reopened when hostilities ended");
    }

    private void StandDownAfterPeace(HashSet<int> demobilising)
    {
        foreach (int nation in demobilising) State.Nations[nation].Operation = null;
        foreach (var soldier in State.Citizens.Values.Where(person => person.Unit is not null && demobilising.Contains(person.Nation)))
        {
            soldier.Orders.Clear();
            soldier.PauseOrders = soldier.LoopRoute = false;
            // Stop hostilities, but let an explicit withdrawal to friendly
            // territory finish. The road revision rechecks postwar access.
            if (soldier.ManualMilitaryOrder && soldier.Order == Order.Move && soldier.Moving &&
                soldier.Objective is null && Borders.OwnerAt(soldier.Destination) == soldier.Nation &&
                !Demilitarised(soldier.Nation, soldier.Destination)) continue;
            soldier.Order = Order.Hold;
            soldier.Tactics = null;
            soldier.Objective = null;
            soldier.Path.Clear();
            soldier.Waypoint = 0;
        }
    }

    private void ReviewWarObjective(War war)
    {
        if (war.ObjectiveSite == 0 || !State.Buildings.TryGetValue(war.ObjectiveSite, out var site) ||
            site.Health <= 0 || !site.Complete || site.Nation != war.Defender)
        {
            war.ObjectiveHeldDays = 0;
            return;
        }
        if (war.BlockadeShip != 0)
        {
            bool closed = !FleetUnfit(war) && State.Vessels.TryGetValue(war.BlockadeShip, out var vessel) &&
                !vessel.Moving && Berth(site.Position) is Point berth &&
                vessel.Position.DistanceTo(berth) <= Rules.Vessels[vessel.Kind].Range && Water.Clear(vessel.Position, berth);
            int prior = war.ObjectiveHeldDays;
            war.ObjectiveHeldDays = closed ? Math.Min(DaysToHoldObjective, prior + 1) : 0;
            if (prior == 0 && closed || prior > 0 && !closed)
                RecordDiplomacy(war.Declarer, war.Defender, war.Id, closed
                    ? "The blockade has closed the port. Drive off the fleet or negotiate a ceasefire."
                    : "The naval expedition lost control of the port.");
            return;
        }
        int attacking = 0, defending = 0;
        foreach (var soldier in State.Citizens.Values)
        {
            if (soldier.Health <= 0 || soldier.Embarked != 0 || soldier.Unit is null or UnitKind.FlagBearer ||
                soldier.Position.DistanceTo(site.Position) > 16) continue;
            if (war.Attackers.Contains(soldier.Nation)) attacking++;
            else if (war.Defenders.Contains(soldier.Nation)) defending++;
        }
        bool held = attacking >= 3 && attacking >= defending + 2;
        int previous = war.ObjectiveHeldDays;
        war.ObjectiveHeldDays = held ? Math.Min(DaysToHoldObjective, previous + 1) : 0;
        if (previous == DaysToHoldObjective && !held)
            RecordDiplomacy(war.Declarer, war.Defender, war.Id, $"The garrison was driven off the disputed {Rules.Buildings[site.Kind].Name.ToLowerInvariant()}");
        else if (previous < DaysToHoldObjective && war.ObjectiveHeldDays == DaysToHoldObjective)
            RecordDiplomacy(war.Declarer, war.Defender, war.Id, $"A sustained garrison controls the disputed {Rules.Buildings[site.Kind].Name.ToLowerInvariant()}");
    }

    public bool MineWorkSuspended(int nation, Point deposit) => HasDiplomacy && State.Wars.Values.Any(war =>
        war.Ended is null && war.Defender == nation && war.ObjectiveHeldDays >= DaysToHoldObjective &&
        State.Buildings.TryGetValue(war.ObjectiveSite, out var mine) && mine.Kind == BuildingKind.IronMine &&
        mine.Position.DistanceTo(deposit) <= 16);
}
