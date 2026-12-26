namespace Sovereign.Core;

public sealed partial class Simulation
{
    // A non-emergency vote must leave enough for the next payday, two
    // service days (including queued recruits) and the current plan.
    private bool CanFundInitiative(Nation nation, float price)
    {
        float reserve = Math.Max(Rules.Conflict.GoldReserve, nation.Strategy?.GoldReserve ?? 0);
        float spare = nation.Amount(Resource.Gold) - price - reserve;
        if (spare < 0 || nation.MissedPay is { Count: > 0 }) return false;
        var people = State.Citizens.Values.Where(c => c.Nation == nation.Id && c.Health > 0).ToArray();
        var sites = State.Buildings.Values.Where(b => b.Nation == nation.Id && b.Health > 0).ToArray();
        return spare >= ServiceBudget(nation, people, sites);
    }

    private void ReviewCivicInitiatives(Nation nation, int population)
    {
        int id = nation.Id;
        if (!nation.Computer || nation.Leader is null || nation.Operation is not null ||
            nation.Strategy is not { } plan || plan.Goal is StrategicGoal.Survival or StrategicGoal.FoodSecurity or
                StrategicGoal.TerritorialRecovery or StrategicGoal.Rebuilding ||
            nation.MealCoverage < .99f || FoodPressure(nation, population) ||
            FoodDays(id, population) < Math.Max(7, plan.FoodReserveDays) ||
            nation.Amount(Resource.Gold) < Math.Max(plan.GoldReserve, Rules.Conflict.GoldReserve)) return;

        // Emergency measures take precedence. Allow one discretionary
        // project at a time and leave a rejected issue off the next agenda.
        foreach (var prior in State.Motions.Values)
            if (prior.Nation == id && (prior.Status == MotionStatus.Pending ||
                prior.Initiative is not null && (prior.Status == MotionStatus.Enacted ||
                Math.Max(prior.DecisionDay, prior.EndDay) > Day - 8))) return;

        var region = State.Settlements.Values.Where(t => t.Nation == id && !t.Capital && t.AbandonedDay is null &&
            t.Residents >= Rules.Settlements.ResidentsByTier[0] && t.Loyalty < 60 && Occupant(t) is null)
            .OrderBy(t => t.Loyalty).ThenBy(t => t.Id).FirstOrDefault();
        if (region is not null && Offer(CivicPolicy.LocalRepresentation,
            $"{region.Name} reported {region.Loyalty:0}% loyalty.")) return;

        // Spend only when a crew can actually use faster construction.
        if (nation.CrowdedDays >= 3 && State.Buildings.Values.Any(b => b.Nation == id &&
            b.Kind is BuildingKind.House or BuildingKind.TownHall && b.Health > 0 && !b.Complete &&
            b.Progress > 0 && Workers(b.Id) > 0) && Offer(CivicPolicy.PublicWorks,
                $"Housing crews reported {nation.CrowdedDays} days over capacity.")) return;

        var research = nation.Research;
        if (research.Paused || research.Queue.Count == 0) return;
        string project = research.Queue[0];
        if (!research.Funded.Contains(project) || !Rules.Technologies.TryGetValue(project, out var technology)) return;
        float rate = ResearchRate(id, project);
        if (rate <= 0 || technology.Work - research.Progress.GetValueOrDefault(project) <= rate * Rules.SecondsPerDay * 2) return;
        Offer(CivicPolicy.Education, $"Scholars requested support for {technology.Name}.");

        bool Offer(CivicPolicy policy, string purpose)
        {
            if (!Rules.CivicPolicies.TryGetValue(policy, out var law) || PolicyActive(id, policy) ||
                !CanFundInitiative(nation, law.Cost)) return false;
            var poll = PreviewCouncil(id, policy);
            ReliefPetition? petition = null;
            if (poll.Yes <= poll.No)
            {
                if (NegotiateRelief(id, policy, State.NextMotionId) is not { } offer ||
                    offer.Forecast.Yes <= offer.Forecast.No ||
                    !CanFundInitiative(nation, law.Cost + offer.AdditionalCost)) return false;
                petition = offer.Petition;
            }
            var (motion, _) = ProposePolicy(id, policy);
            if (motion is null) return false;
            motion.Initiative = purpose;
            motion.Relief = petition;
            return true;
        }
    }
}
