namespace Sovereign.Core;

public enum ShelterSetting { National, Allow, Block }
public sealed record TownShelterOrders(ShelterSetting Evacuation, ShelterSetting Return);
public sealed record ShelterDecision(int Nation, int Day, string Reason);

public sealed partial class Simulation
{
    public bool SetShelterOrders(int nation, int townId, TownShelterOrders orders)
    {
        if (!HasDiplomacy || !State.World.LivingPopulation || !Enum.IsDefined(orders.Evacuation) ||
            !Enum.IsDefined(orders.Return) || !State.Settlements.TryGetValue(townId, out var town) ||
            town.AbandonedDay is not null || town.Nation != nation || State.Nations[nation].Computer) return false;
        var admin = State.Nations[nation].Administration;
        if (orders is { Evacuation: ShelterSetting.National, Return: ShelterSetting.National })
        {
            admin.ShelterOrders?.Remove(townId);
            if (admin.ShelterOrders?.Count == 0) admin.ShelterOrders = null;
        }
        else (admin.ShelterOrders ??= [])[townId] = orders;
        return true;
    }

    public bool PermitHouseholdTravel(int nation, int town, bool returning)
    {
        if (!State.Settlements.TryGetValue(town, out var settlement) || settlement.AbandonedDay != null ||
            settlement.Nation != nation || !State.World.LivingPopulation || !HasDiplomacy) return false;
        var owner = State.Nations[nation];
        var admin = owner.Administration;
        if (admin.Paused) return false;
        if (owner.Computer) return true;
        var local = admin.ShelterOrders?.GetValueOrDefault(town);
        return (returning ? local?.Return : local?.Evacuation) switch
        {
            ShelterSetting.Allow => true,
            ShelterSetting.Block => false,
            _ => returning ? admin.ReturnFamilies : admin.EvacuateFamilies
        };
    }

    private string? PreserveServices(Citizen[] family)
    {
        foreach (var group in family.Where(p => p.Workplace != 0).GroupBy(p => p.Workplace))
        {
            if (!State.Buildings.TryGetValue(group.Key, out var site)) continue;
            if (site.BlockAutomaticCrew || !site.Complete)
                return $"A traveller is assigned to a protected crew at #{site.Id}.";
            int minimum = site.Kind is BuildingKind.Farm or BuildingKind.Pasture or BuildingKind.Farmhouse or BuildingKind.Barracks
                ? Math.Max(1, site.MinimumWorkers) : site.MinimumWorkers;
            if (Workers(site.Id) - group.Count() < minimum)
                return $"A replacement is needed at {Rules.Buildings[site.Kind].Name} #{site.Id}.";
        }
        return null;
    }

    private void ReviewPlayerEvacuation(Settlement town)
    {
        if (!PermitHouseholdTravel(town.Nation, town.Id, false)) return;
        var (plan, journey) = PlanEscape(town, 0, domesticOnly: true);
        string? reason = journey is null ? plan.Problem : PreserveServices(journey.Family);
        if (reason is not null && plan.Choices > 1)
        {
            (plan, journey) = PlanEscape(town, 1 + Day % (plan.Choices - 1), domesticOnly: true);
            reason = journey is null ? plan.Problem : PreserveServices(journey.Family);
        }
        if (journey != null && reason is null)
        {
            StartJourney(town.Nation, journey, plan.Food, town);
            reason = $"Household #{plan.Household} left for domestic shelter.";
        }
        town.ShelterReview = new(town.Nation, Day, reason ?? "No eligible household could leave.");
    }

    private void ReviewPlayerHomecomings(Nation host)
    {
        foreach (int household in ShelteredHouseholds(host.Id))
        {
            var (plan, journey) = PlanHomecoming(host.Id, household);
            if (plan is null || plan.Nation != host.Id || !PermitHouseholdTravel(host.Id, plan.Town, true)) continue;
            var town = State.Settlements[plan.Town];
            if (UnderSiege(town)) continue;
            string? reason = Day < plan.Since + 3 ? "The household needs three days to settle." :
                host.MealCoverage < .95f ? "Waiting for reliable meals." :
                journey is null ? plan.Problem : PreserveServices(journey.Family);
            if (journey is not null && reason is null)
            {
                StartJourney(host.Id, journey, plan.Food, town, returning: true);
                town.ShelterReview = new(host.Id, Day, $"Household #{household} started the return journey.");
                break;
            }
            town.ShelterReview = new(host.Id, Day, reason ?? "Waiting for return passage.");
        }
    }
}
