using System.Text.Json.Serialization;

namespace Sovereign.Core;

public readonly record struct PetitionGroup(PoliticalInterest Interest, int Signatures);
public sealed record ReliefPetition(PetitionGroup[] Groups, float Grant, int Day)
{
    public int EligibleAtDecision { get; set; }
    [JsonIgnore] public int Signatures => Groups.Sum(g => g.Signatures);
}

public readonly record struct ReliefOffer(ReliefPetition Petition, CouncilPoll Forecast, float AdditionalCost);

public sealed partial class Simulation
{
    // The petition is open to all adult residents, including those without
    // a vote. Only the existing government franchise decides the bill.
    internal static bool NeedsRelief(Citizen c, float grant) => c.Adult && c.Health > 0 && c.Wealth < 2 * grant;

    public int ReliefRecipients(CouncilMotion motion)
    {
        if (motion.Relief is not { } aid) return 0;
        return motion.Status == MotionStatus.Pending
            ? State.Citizens.Values.Count(c => c.Nation == motion.Nation && NeedsRelief(c, aid.Grant))
            : aid.EligibleAtDecision;
    }

    public float CouncilCost(CouncilMotion motion) => Rules.CivicPolicies[motion.Policy].Cost +
        (motion.Relief is { } aid ? ReliefRecipients(motion) * aid.Grant : 0);

    private ReliefOffer? NegotiateRelief(int nation, CivicPolicy policy, int id)
    {
        if (Rules.DailyWage <= 0 || State.Motions.Values.Any(m => m.Nation == nation && m.Relief is not null &&
            m.Status is MotionStatus.Pending or MotionStatus.Enacted)) return null;
        var groups = State.Citizens.Values.Where(c => c.Nation == nation && NeedsRelief(c, Rules.DailyWage))
            .GroupBy(Interest).OrderBy(g => g.Key).Select(g => new PetitionGroup(g.Key, g.Count())).ToArray();
        if (groups.Length < 2) return null;

        var petition = new ReliefPetition(groups, Rules.DailyWage, Day);
        var forecast = PollCouncil(new CouncilMotion { Id = id, Policy = policy, Nation = nation, Relief = petition });
        return new(petition, forecast, petition.Grant * petition.Signatures);
    }

    public ReliefOffer? PreviewRelief(int nation, int id)
    {
        if (!State.Motions.TryGetValue(id, out var motion) || motion.Nation != nation ||
            motion.Status != MotionStatus.Pending || motion.Relief is not null || Day >= motion.DecisionDay) return null;
        return NegotiateRelief(nation, motion.Policy, id);
    }

    public bool AcceptRelief(int nation, int id)
    {
        if (PreviewRelief(nation, id) is not { } offer) return false;
        var motion = State.Motions[id];
        var owner = State.Nations[nation];
        float cost = Rules.CivicPolicies[motion.Policy].Cost + offer.AdditionalCost;
        if (owner.Amount(Resource.Gold) < cost || owner.Computer && !CanFundInitiative(owner, cost)) return false;
        motion.Relief = offer.Petition;
        return true;
    }
}
