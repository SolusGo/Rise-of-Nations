namespace Sovereign.Core;

public sealed record CapitalProject(int Nation, int Town, BuildingKind Kind, Point Site, int Existing = 0, string? Problem = null);

public sealed partial class Simulation
{
    private bool CanReachConstruction(int nation, BuildingKind kind, Point at)
    {
        var hall = Refuges(nation).MinBy(b => b.Position.DistanceTo(at));
        if (hall != null && Navigation.Route(hall.Position, at).Count > 0) return true;
        // A lost hall may have been the last general store. A surviving
        // settlement can rebuild from its actual homes and specialist depots.
        if (kind is not (BuildingKind.CivicOffice or BuildingKind.TownHall or BuildingKind.House or
            BuildingKind.Warehouse or BuildingKind.Farmhouse or BuildingKind.LumberCamp or BuildingKind.Quarry) ||
            CourtSeat(State.Nations[nation]) != null && State.Nations[nation].SeatLostDay == 0) return false;
        Point door = BuildingEntrance(new Building { Nation = nation, Position = at, Kind = kind });
        return State.Buildings.Values.Any(b => b.Nation == nation && b.Complete && b.Health > 0 &&
            (b.Kind == BuildingKind.House || Rules.Buildings[b.Kind].DropOff != null) &&
            b.Position.DistanceTo(at) < LocalReach && SameShore(b.Position, door) &&
            (SettlementOf(b) is not { } town || !UnderSiege(town)) && TravelRoute(BuildingEntrance(b), door, nation).Count > 0);
    }

    public CapitalProject? ReviewCapitalProject(int nation)
    {
        if ((uint)nation >= State.Nations.Count || State.Nations[nation] is not { AbsorbedBy: null, Leader: not null } country ||
            Standing(nation).Status is not (NationStatus.Displaced or NationStatus.Exiled or NationStatus.Occupied)) return null;
        var refuges = State.Settlements.Values.Where(t => t.Nation == nation && t.AbandonedDay == null &&
                !UnderSiege(t) && (t.Residents > 0 || t.Capital))
            .OrderByDescending(t => t.Residents).ThenBy(t => t.Id).ToArray();
        CapitalProject Blocked(string reason) => new(nation, 0, BuildingKind.CivicOffice, country.Capital, Problem: reason);
        if (refuges.Length == 0) return Blocked("Lift the siege or establish another inhabited settlement.");
        foreach (var site in State.Buildings.Values.Where(b => b.Nation == nation && b.Health > 0 &&
                     b.Kind is BuildingKind.TownHall or BuildingKind.CivicOffice))
        {
            var town = SettlementOf(site) ?? HousingTown(nation, site.Position);
            if (town == null || !refuges.Contains(town) || site.Kind == BuildingKind.CivicOffice && town.Residents == 0) continue;
            return new(nation, town.Id, site.Kind, site.Position, site.Id);
        }
        var builders = State.Citizens.Values.Where(c => CanOrder(c, nation) && c.Migration == null && c.Court == null &&
            c.AgentMission == 0 && c.StrikeUntilDay <= Day && (!country.Computer ||
                c.WorkOrder == WorkerOrder.Automatic && c.PendingTasks is not { Count: > 0 } && c.Cargo <= .001f &&
                c.Supply == null && c.Resupply == null && c.Freight == null)).ToArray();
        if (builders.Length == 0) return Blocked("No working-age civilian is available to reach a building site.");
        bool affordable = false, legal = false, supplied = false;
        foreach (var town in refuges)
        {
            // An office restores authority cheaply, but provides no housing.
            // If the hall held every bed, a new hall can house people again.
            foreach (var kind in new[] { BuildingKind.CivicOffice, BuildingKind.TownHall })
            {
                if (kind == BuildingKind.CivicOffice && town.Residents == 0) continue;
                var cost = Rules.Buildings[kind].Cost;
                if (!country.CanAfford(cost)) continue;
                affordable = true;
                for (int i = 0; i < 96; i++)
                {
                    var site = town.Center + Point.Polar(i * 2.399963f, MathF.Sqrt(i) * 3);
                    if (HousingTown(nation, site) != town || PlacementProblem(nation, kind, site) != null ||
                        FindEnemy(nation, site, 16, true) != null || !CanReachConstruction(nation, kind, site)) continue;
                    legal = true;
                    var entry = BuildingEntrance(new Building { Kind = kind, Nation = nation, Position = site });
                    if (!CanPayNearby(nation, cost, entry)) continue;
                    supplied = true;
                    if (builders.Any(p => SameShore(p.Position, entry) && TravelRoute(p.Position, entry, nation).Count > 0))
                        return new(nation, town.Id, kind, site);
                }
            }
        }
        return Blocked(!affordable ? refuges.All(t => t.Residents == 0) ?
            "Provide occupied housing for a Civic Office or collect enough materials for a Town Hall." :
            "Gather building materials for a Civic Office or Town Hall." :
            !legal ? "Scout clear ground near a surviving home or store away from enemy forces." :
            !supplied ? "Move unreserved wood and stone near an eligible town." : "Open a route for builders to reach the site.");
    }

    public string? StartCapitalProject(int nation, CapitalProject approval)
    {
        if (approval.Nation != nation || approval.Existing != 0 || approval.Problem != null ||
            ReviewCapitalProject(nation) != approval) return "The seat, route or available materials changed. Review the new plan.";
        if (!Place(nation, approval.Kind, approval.Site, out string reason)) return reason;
        var site = State.Buildings.Values.Last(b => b.Nation == nation && b.Kind == approval.Kind && b.Position == approval.Site);
        site.Settlement = approval.Town;
        if (State.Nations[nation].Computer) site.Priority = 1;
        var town = State.Settlements[approval.Town];
        Record(HistoricalEventKind.Strategy, nation, town.Id, town.Name, site.Position,
            $"After losing the seat, the government commissioned a {Rules.Buildings[site.Kind].Name} in {town.Name}.", site.Id);
        return null;
    }

    private void PlanReplacementSeat(Nation nation)
    {
        if (!nation.Computer || !nation.ConstructionAutomation || nation.Administration.Paused || nation.SeatLostDay == 0 || nation.MealCoverage < .9f ||
            FoodDays(nation.Id, Population(nation.Id)) < 2) return;
        if (ReviewCapitalProject(nation.Id) is { Problem: null, Existing: 0 } project)
            StartCapitalProject(nation.Id, project);
    }
}
