using System.Collections.Immutable;

namespace Sovereign.Core;

public sealed record ScorchPlan(int Town, int Site, int Invader, long Tick, BuildingKind Kind,
    ImmutableArray<float> Stores, ImmutableArray<int> Workers, ImmutableArray<int> Civilians);

public sealed partial class Simulation
{
    private static bool CanDenyProduction(BuildingKind kind) => kind is
        BuildingKind.Farm or BuildingKind.Farmhouse or BuildingKind.Pasture or BuildingKind.Windmill or
        BuildingKind.LumberCamp or BuildingKind.Quarry or BuildingKind.IronMine or BuildingKind.Warehouse or
        BuildingKind.Marketplace or BuildingKind.CharcoalKiln or BuildingKind.Foundry or BuildingKind.Toolworks or
        BuildingKind.TextileMill;

    public ScorchPlan? ReviewScorchedEarth(int nation, int townId, int siteId)
    {
        if (!State.Settlements.TryGetValue(townId, out var town) || town.Nation != nation || !UnderSiege(town) ||
            town.OccupyingNation is not int invader || !State.Buildings.TryGetValue(siteId, out var site) ||
            site.Nation != nation || site.Settlement != town.Id || town.AnchorBuilding == site.Id ||
            !site.Complete || site.Health <= 0 || !CanDenyProduction(site.Kind)) return null;
        var locals = State.Citizens.Values.Where(p => p.Health > 0 && p.Nation == nation && p.Unit is null &&
            (p.Workplace == siteId || AtHomeIn(p, town))).ToArray();
        return new(townId, site.Id, invader, Tick, site.Kind,
            HasLocalInventories && site.Inventory is not null ? [..site.Inventory] : [],
            [..locals.Where(p => p.Workplace == siteId).Select(p => p.Id)], [..locals.Select(p => p.Id)]);
    }

    public string? ConfirmScorchedEarth(int nation, ScorchPlan reviewed)
    {
        var plan = ReviewScorchedEarth(nation, reviewed.Town, reviewed.Site);
        if (plan is null || plan.Tick != reviewed.Tick || plan.Invader != reviewed.Invader || plan.Kind != reviewed.Kind ||
            !plan.Stores.SequenceEqual(reviewed.Stores) || !plan.Workers.SequenceEqual(reviewed.Workers) ||
            !plan.Civilians.SequenceEqual(reviewed.Civilians))
            return "The siege, site or civilian impact changed. Review the order again.";
        var site = State.Buildings[plan.Site];
        var town = State.Settlements[plan.Town];
        string name = Rules.Buildings[site.Kind].Name;
        foreach (int id in plan.Civilians)
        {
            var person = State.Citizens[id];
            person.Happiness = Math.Max(0, person.Happiness - (plan.Workers.Contains(id) ? 15 : 8));
        }
        // The besieging power learns of supply denial. Other countries
        // respond only if they know the owner and can actually see the site.
        foreach (var observer in State.Nations)
        {
            if (observer.Id == nation || observer.Id != plan.Invader &&
                (!KnowsNation(observer.Id, nation) || !CanSeeBuilding(observer.Id, site))) continue;
            ChangeRelation(observer.Id, nation, -6, 4, "Scorched earth during a siege");
        }
        foreach (var person in State.Citizens.Values)
            if (person.Supply is { Collected: false } supply && supply.Source == site.Id) person.Supply = null;
        // Use ordinary destruction for inventories, assignments, navigation,
        // rubble and rebuilding. A load that left before the fire survives.
        site.Health = 0;
        RemoveCasualties();
        State.Ruins[site.Id] = State.Ruins[site.Id] with { Scorched = true };
        string cause = $"Scorched earth in {town.Name}. {name} ruined, {plan.Stores.Sum():0.#} goods lost, " +
            $"{plan.Workers.Length} workers displaced and {plan.Civilians.Length} civilians affected.";
        Record(HistoricalEventKind.Occupation, nation, town.Id, town.Name, site.Position, cause,
            site.Id, plan.Stores.Sum(), [nation]);
        Tell(nation, cause);
        return null;
    }

    public float ScorchPenalty(Settlement town)
    {
        float cost = 0;
        foreach (var ruin in State.Ruins.Values)
        {
            if (!ruin.Scorched || ruin.Settlement != town.Id || ruin.Nation != town.Nation || Day >= ruin.Day + 12) continue;
            bool rebuilt = State.Buildings.TryGetValue(ruin.RestoredBy, out var site) &&
                site.Nation == town.Nation && site.Complete && site.Health > 0;
            cost += (12 - (Day - ruin.Day)) * (rebuilt ? .25f : 1);
        }
        return Math.Min(24, cost);
    }
}
