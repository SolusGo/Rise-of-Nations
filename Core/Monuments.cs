namespace Sovereign.Core;

public sealed partial class Simulation
{
    public static bool IsMonument(BuildingKind kind) => kind is BuildingKind.TerracedReservoir or BuildingKind.MeridianObservatory or
        BuildingKind.HarbourBeacon or BuildingKind.HallOfRecords;

    private static bool WorldWonder(BuildingKind kind) => kind is BuildingKind.TerracedReservoir or BuildingKind.MeridianObservatory;

    private string? MonumentProblem(int nation, BuildingKind kind, Point position)
    {
        if (!IsMonument(kind)) return null;
        if (kind == BuildingKind.HarbourBeacon && Berth(position) is null) return "A beacon needs a navigable coastal approach";
        if (State.Buildings.Values.Any(site => site.Nation == nation && site.Kind == kind && site.Health > 0))
            return "This nation already has a site for this monument";
        if (State.UniqueMonuments.TryGetValue(kind, out int claim) &&
            (!State.Ruins.TryGetValue(claim, out var ruin) || ruin.Nation != nation || ruin.RestoredBy != 0 || ruin.Position != position))
            return "The world wonder has already been completed. Its original site can be restored.";
        return null;
    }

    private bool UnsuccessfulMonument(Building site) => WorldWonder(site.Kind) &&
        State.UniqueMonuments.TryGetValue(site.Kind, out int claim) && claim != site.Id &&
        (!State.Ruins.TryGetValue(claim, out var ruin) || ruin.RestoredBy != site.Id);

    private void CompleteMonument(Building site)
    {
        if (!IsMonument(site.Kind)) return;
        if (WorldWonder(site.Kind)) State.UniqueMonuments[site.Kind] = site.Id;
        site.MonumentPaidDay = Day;
        Record(HistoricalEventKind.Monument, site.Nation, site.Id, Rules.Buildings[site.Kind].Name, site.Position,
            $"Completed by {State.Nations[site.Nation].Name}", witnesses: State.Nations
                .Where(nation => nation.Id == site.Nation || CanSeeBuilding(nation.Id, site)).Select(nation => nation.Id).ToArray());
    }

    private void ResolveMonumentRaces()
    {
        if (State.UniqueMonuments.Count == 0) return;
        foreach (var site in State.Buildings.Values.Where(site => !site.Complete && site.Health > 0 && UnsuccessfulMonument(site)).ToArray())
        {
            var rule = Rules.Buildings[site.Kind];
            foreach (var (resource, amount) in rule.Cost)
                RestoreMaterials(site.Nation, resource, site.Progress * amount * .45f, site.Position);
            Cancel(site.Nation, site.Id);
            Record(HistoricalEventKind.Monument, site.Nation, site.Id, rule.Name, site.Position,
                "Another nation completed the world wonder first. Unused materials and recoverable work were returned.");
        }
    }

    public bool ActiveMonument(Building site) => IsMonument(site.Kind) && site.Complete && site.Health > MaxStructureHealth(site) * .5f &&
        site.MonumentPaidDay > 0 && site.MonumentPaidDay >= Day - 1 && OnDuty(site) &&
        (SettlementOf(site) is not Settlement town || Occupant(town) is null) &&
        (!WorldWonder(site.Kind) || State.UniqueMonuments.GetValueOrDefault(site.Kind) == site.Id);

    private float NearbyMonument(int nation, Point position, BuildingKind kind, float multiplier)
    {
        foreach (var cell in _sites.NearbyCells(position, 24))
        foreach (var site in cell)
            if (site.Kind == kind && site.Nation == nation &&
                site.Position.DistanceTo(position) <= 24 && ActiveMonument(site)) return multiplier;
        return 1;
    }

    private void PlanMonument(Nation nation, Building[] sites, int population, StrategicPlan strategy)
    {
        if (Day < 45 || population < 24 || FoodDays(nation.Id, population) < 9 || sites.Any(site => !site.Complete && IsMonument(site.Kind)))
            return;
        var kind = strategy.Goal switch
        {
            StrategicGoal.FoodSecurity or StrategicGoal.FrontierSettlement => BuildingKind.TerracedReservoir,
            StrategicGoal.Research or StrategicGoal.VictoryPursuit => BuildingKind.MeridianObservatory,
            StrategicGoal.MaritimeExpansion or StrategicGoal.Trade => BuildingKind.HarbourBeacon,
            _ => BuildingKind.HallOfRecords
        };
        var rule = Rules.Buildings[kind];
        if (sites.Any(site => site.Kind == kind) ||
            rule.Technology is string technology && !nation.Research.Completed.Contains(technology) ||
            nation.Amount(Resource.Gold) < rule.Cost.GetValueOrDefault(Resource.Gold) + strategy.GoldReserve) return;
        if (State.UniqueMonuments.TryGetValue(kind, out int claim))
        {
            if (State.Ruins.TryGetValue(claim, out var ruins) && ruins.Nation == nation.Id && ruins.RestoredBy == 0)
                Rebuild(nation.Id, claim);
            return;
        }
        Point focus = kind == BuildingKind.HarbourBeacon ? sites.FirstOrDefault(site => IsPort(site.Kind))?.Position ?? nation.Capital : nation.Capital;
        Plan(nation, kind, focus);
    }
}
