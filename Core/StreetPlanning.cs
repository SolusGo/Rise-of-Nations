namespace Sovereign.Core;

public sealed partial class Simulation
{
    // Survey at most one short street per review. A new street needs two
    // working entrances and enough labour to finish without taking farmers.
    private void ReviewStreets(Nation nation, Building[] sites, Citizen[] people, StrategicPlan strategy)
    {
        if (!nation.Computer || !nation.ConstructionAutomation || nation.Administration.Paused ||
            !nation.Research.Completed.Contains("surveying") || nation.Operation is not null ||
            strategy.Goal is StrategicGoal.Survival or StrategicGoal.FoodSecurity or StrategicGoal.Rebuilding or
                StrategicGoal.TerritorialRecovery or StrategicGoal.RegionalDominance ||
            people.Length < 75 || nation.MealCoverage < .99f || FoodDays(nation.Id, people.Length) < 9 ||
            nation.Amount(Resource.Gold) < strategy.GoldReserve + 4 * people.Length * Rules.DailyWage ||
            nation.Amount(Resource.Stone) < 72 || sites.Any(NeedsConstruction) ||
            sites.Count(b => b.Kind == BuildingKind.Road) >= people.Length / 12 ||
            FindEnemy(nation.Id, nation.Capital, 42, true) is not null) return;

        int builders = people.Count(c => CanOrder(c, nation.Id) && c.WorkOrder == WorkerOrder.Automatic &&
            c.Cargo == 0 && c.Workplace == 0 && !c.Moving && c.Migration is null && c.Supply is null &&
            c.StrikeUntilDay <= Day && c.PendingTasks is not { Count: > 0 });
        if (builders < 7) return;

        int Demand(Building site)
        {
            int users = Residents(site.Id) + Workers(site.Id) * 2;
            if (site.Kind is BuildingKind.TownHall or BuildingKind.Warehouse or BuildingKind.Farmhouse)
                users += 5;
            if (users == 0) return 0;
            return users + (strategy.Goal, site.Kind) switch
            {
                (StrategicGoal.Trade, BuildingKind.Marketplace or BuildingKind.Warehouse) => 8,
                (StrategicGoal.Deterrence, BuildingKind.Barracks or BuildingKind.Watchtower) => 8,
                (StrategicGoal.Research, BuildingKind.School or BuildingKind.University) => 8,
                (StrategicGoal.FrontierSettlement, BuildingKind.House or BuildingKind.Farmhouse) => 5,
                _ => 0
            };
        }

        var barrier = TravelBarrier(nation.Id);
        var doors = new List<(Building Site, Point End, int Demand)>();
        foreach (var site in sites)
        {
            if (site.Kind == BuildingKind.Road || IsRampart(site.Kind)) continue;
            int demand = Demand(site);
            if (demand == 0) continue;
            Point end = RoadApron(site);
            if (PlacementProblem(nation.Id, BuildingKind.Road, end, false, false, planning: true) is not null ||
                !Navigation.Clear(BuildingEntrance(site), end, barrier)) continue;
            doors.Add((site, end, demand));
        }
        if (doors.Count < 2) return;

        // Rank actual commutes above inferred demand. Break ties in building
        // ID order. Validate the entire run before any site consumes stone.
        var trips = new Dictionary<(int, int), int>();
        foreach (var worker in people)
            if (worker.Workplace != 0 && worker.Home != 0)
            {
                var link = (Math.Min(worker.Home, worker.Workplace), Math.Max(worker.Home, worker.Workplace));
                trips[link] = trips.GetValueOrDefault(link) + 1;
            }
        Point[]? best = null;
        int score = 0;
        var road = Rules.Buildings[BuildingKind.Road];
        for (int i = 0; i < doors.Count; i++)
        for (int j = i + 1; j < doors.Count; j++)
        {
            var a = doors[i];
            var b = doors[j];
            if (a.Site.Kind == BuildingKind.House && b.Site.Kind == BuildingKind.House) continue;
            float length = a.End.DistanceTo(b.End);
            if (length < 4 || length > 5 * RoadJoinDistance) continue;
            int spans = (int)MathF.Ceiling(length / RoadJoinDistance);
            if (spans + 3 > builders) continue;
            int value = a.Demand + b.Demand + 12 * trips.GetValueOrDefault((a.Site.Id, b.Site.Id)) - spans;
            if (value <= score || !Navigation.Clear(a.End, b.End, barrier)) continue;
            var points = new Point[spans + 1];
            for (int k = 0; k <= spans; k++)
                points[k] = k == spans ? b.End : Point.Lerp(a.End, b.End, (float)k / spans);
            if (points.Any(p => PlacementProblem(nation.Id, BuildingKind.Road, p, false, false, planning: true) is not null))
                continue;
            var cost = road.Cost.ToDictionary(item => item.Key, item => item.Value * points.Length);
            if (points.Any(p => !CanPayNearby(nation.Id, cost, p)) ||
                points.Any(p => Refuges(nation.Id).MinBy(h => h.Position.DistanceTo(p)) is not { } hall ||
                    Navigation.Route(hall.Position, p).Count == 0)) continue;
            best = points;
            score = value;
        }
        if (best is null) return;
        foreach (Point point in best)
            if (!Place(nation.Id, BuildingKind.Road, point, out _)) break;
    }
}
