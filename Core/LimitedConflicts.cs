namespace Sovereign.Core;

public sealed partial class Simulation
{
    private const int DaysToHoldObjective = 2;

    private void ConcludeWar(War war)
    {
        war.Ended = Day;
        State.RoadRevision++;
        var demobilising = war.Attackers.Concat(war.Defenders).Where(nation => !State.Wars.Values.Any(other =>
            other.Ended is null && (other.Attackers.Contains(nation) || other.Defenders.Contains(nation)))).ToHashSet();
        var claimant = State.Nations[war.Declarer];
        int[]? expedition = war.ObjectiveSite != 0 && claimant.Computer && demobilising.Contains(claimant.Id)
            ? claimant.Operation?.Participants : null;
        foreach (int nation in demobilising) State.Nations[nation].Operation = null;
        foreach (var soldier in State.Citizens.Values.Where(person => person.Unit is not null && demobilising.Contains(person.Nation)))
        {
            soldier.Order = Order.Hold;
            soldier.Path.Clear();
            soldier.Waypoint = 0;
            soldier.Orders.Clear();
        }
        if (expedition is { Length: > 0 }) Retreat(claimant.Id, expedition);
        if (war.ObjectiveHeldDays >= DaysToHoldObjective && State.Buildings.TryGetValue(war.ObjectiveSite, out var site) &&
            site is { Kind: BuildingKind.IronMine, Health: > 0 })
            RecordDiplomacy(war.Declarer, war.Defender, war.Id, "The mine reopened when hostilities ended");
    }

    private void ReviewWarObjective(War war)
    {
        if (war.ObjectiveSite == 0 || !State.Buildings.TryGetValue(war.ObjectiveSite, out var site) ||
            site.Health <= 0 || !site.Complete || site.Nation != war.Defender)
        {
            war.ObjectiveHeldDays = 0;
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
