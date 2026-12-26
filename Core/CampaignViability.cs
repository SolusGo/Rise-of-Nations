namespace Sovereign.Core;

public sealed record ViabilityReport(int Day, int Population, int Children, int WorkingAge, int Older, int Staffed, int FoodWorkers,
    float MealCoverage, float FoodDelivered, float FoodDays, float Treasury, int Housing, int LastBirthDay,
    int LastFoodDeliveryDay, int LastViableDay, int? LastAccessibleTown, int[] Wars, int OccupiedTowns);

public sealed partial class Simulation
{
    private void ReviewCampaignViability()
    {
        var residents = State.Citizens.Values.Where(person => person.Health > 0).ToLookup(person => person.Nation);
        foreach (var nation in State.Nations)
        {
            if (nation.AbsorbedBy.HasValue) continue;
            var population = residents[nation.Id].ToArray();
            var previous = nation.Viability;
            if (population.Length == 0 && previous?.Population == 0) continue;
            var towns = State.Settlements.Values.Where(town => town.Nation == nation.Id && town.AbandonedDay is null).ToArray();
            var accessible = towns.Where(town => town.Residents > 0 && town.CapitalAccess && Occupant(town) is null)
                .OrderByDescending(town => town.Residents).ThenBy(town => town.Id).FirstOrDefault();
            int workers = population.Count(person => CanOrder(person, nation.Id));
            float food = FoodDays(nation.Id, population.Length);
            float delivered = nation.Production[(int)Resource.Food];
            int viable = workers > 0 && nation.MealCoverage >= .98f && food >= 2 && accessible is not null
                ? Day : previous?.LastViableDay ?? 0;
            nation.Viability = new ViabilityReport(Day, population.Length, population.Count(person => !person.Adult), workers,
                population.Count(person => person.Age >= Rules.RetirementAge),
                population.Count(person => person.Workplace != 0 || person.WorkOrder is WorkerOrder.Gather or WorkerOrder.Freight),
                population.Count(person => person.GatherTarget?.Resource == Resource.Food ||
                    State.Buildings.TryGetValue(person.Workplace, out var work) && work.Complete && FoodWork(work)),
                nation.MealCoverage, delivered, food, nation.Amount(Resource.Gold), Beds(nation.Id), nation.LastBirthDay,
                delivered > .001f ? Day - 1 : previous?.LastFoodDeliveryDay ?? 0, viable,
                accessible?.Id ?? previous?.LastAccessibleTown, State.Wars.Values.Where(war => war.Ended is null &&
                    (war.Attackers.Contains(nation.Id) || war.Defenders.Contains(nation.Id))).Select(war => war.Id).ToArray(),
                towns.Count(town => Occupant(town) is not null));
            if (population.Length != 0 || previous is not { Population: > 0 }) continue;
            string loss = Standing(nation.Id).LastLoss ?? "unrecorded loss";
            Record(HistoricalEventKind.PopulationFailure, nation.Id, nation.Id, nation.Name, nation.Capital,
                $"No citizens remain. Final recorded loss: {loss}. Previous census: {previous.Staffed} working, " +
                $"{previous.FoodWorkers} producing food, {previous.FoodDays:0.0} reserve days and {previous.Treasury:0.0} treasury. " +
                $"Last viable day {previous.LastViableDay}.", previous.LastAccessibleTown ?? 0);
            nation.FinalViableCensus = previous;
        }
    }

    private void ReviewDisplacedSeats()
    {
        foreach (var nation in State.Nations)
        {
            var capitals = State.Settlements.Values.Where(town => town.Nation == nation.Id && town.Capital).ToArray();
            if (!capitals.Any(t => Occupant(t) is not null) &&
                State.Buildings.Values.Any(site => site.Nation == nation.Id && site.Complete && site.Health > 0 &&
                (site.Id == nation.SeatBuilding || site.Kind == BuildingKind.TownHall && site.Position.DistanceTo(nation.Capital) < 10)))
            {
                ReviewExile(nation, functioning: true);
                continue;
            }
            var replacement = State.Buildings.Values.Where(site => site.Nation == nation.Id && site.Complete && site.Health > 0 &&
                    site.Kind is BuildingKind.TownHall or BuildingKind.CivicOffice &&
                    SettlementOf(site) is { Residents: > 0, AbandonedDay: null } town && Occupant(town) is null)
                .OrderByDescending(site => SettlementOf(site)!.Residents).ThenBy(site => site.Id).FirstOrDefault();
            if (replacement is null || nation.Leader is null)
            {
                ReviewExile(nation, functioning: false);
                PlanReplacementSeat(nation);
                continue;
            }
            var destination = SettlementOf(replacement)!;
            foreach (var capital in capitals) capital.Capital = false;
            destination.Capital = true;
            destination.CapitalAccess = true;
            destination.AnchorBuilding = replacement.Id;
            nation.SeatBuilding = replacement.Id;
            nation.Capital = replacement.Position;
            ReviewExile(nation, functioning: true);
            SettlementRevision++;
            Tell(nation.Id, $"Government restored in {destination.Name} at {Rules.Buildings[replacement.Kind].Name} #{replacement.Id}.");
            Record(HistoricalEventKind.Strategy, nation.Id, destination.Id, destination.Name, destination.Center,
                "The government moved its seat to an inhabited, unoccupied settlement after the old seat was lost");
        }
    }
}
