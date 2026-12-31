using System.Text.Json.Serialization;

namespace Sovereign.Core;

public enum VoteReason
{
    Occupation, Hunger, Shortages, Prices, Housing, LocalVoice, Tax, Pay, Service, Pollution, Happiness, Treasury, Preference,
    Relief, Coalition
}

public readonly record struct CouncilGroup(PoliticalInterest Interest, int Yes, int No);
public readonly record struct SwingVotes(VoteReason Reason, int For, int Against);
public sealed record CouncilPoll(CouncilGroup[] Groups, SwingVotes[] Reasons)
{
    [JsonIgnore] public int Yes => Groups.Sum(group => group.Yes);
    [JsonIgnore] public int No => Groups.Sum(group => group.No);
}

public sealed partial class Simulation
{
    private static readonly PoliticalInterest[] CouncilInterests = Enum.GetValues<PoliticalInterest>();
    private static readonly VoteReason[] VoteReasons = Enum.GetValues<VoteReason>();

    // Preview the next motion without consuming an ID, reserving funds or
    // reading any other country's electorate. A submitted motion keeps
    // its own ID, so personal preferences do not reroll during the debate.
    public CouncilPoll PreviewCouncil(int nation, CivicPolicy policy) => PollCouncil(new CouncilMotion
        { Nation = nation, Policy = policy, Id = State.NextMotionId });

    public CouncilPoll PollCouncil(CouncilMotion motion)
    {
        if (motion.Decision is { } result) return result;
        var nation = State.Nations[motion.Nation];
        var policy = motion.Policy;
        var election = CurrentElection(nation);
        bool endorsed = election is { Coalition: true } && election.Matches(motion);
        bool shortfall = CouncilCost(motion) > nation.Amount(Resource.Gold);
        int preference = PoliticalIdentity.CivicPreference(nation, policy);
        var groups = new CouncilGroup[CouncilInterests.Length];
        var effects = new SwingVotes[VoteReasons.Length];
        Span<float> weights = stackalloc float[VoteReasons.Length];
        var industry = policy == CivicPolicy.CleanAir
            ? State.Buildings.Values.Where(site => site.Factory is { Pollution: > .01f }).ToArray() : [];
        var arrears = nation.MissedPay?.Select(debt => debt.Person).ToHashSet();
        foreach (var voter in CouncilVoters(nation.Id))
        {
            var interest = Interest(voter);
            weights.Clear();
            float score;
            switch (policy)
            {
                case CivicPolicy.Rationing:
                    score = 42;
                    weights[(int)VoteReason.Hunger] = voter.Hunger * .6f;
                    weights[(int)VoteReason.Shortages] = (1 - nation.MealCoverage) * 22;
                    if (HasMonetaryEconomy && voter.Wealth < 10)
                        weights[(int)VoteReason.Prices] = Math.Clamp((nation.Money.PricePressure - 1) * 25, 0, 16);
                    if (voter.Unit is not null && voter.ShortMeals > 0)
                        weights[(int)VoteReason.Service] = Math.Min(15, 5f * voter.ShortMeals);
                    break;
                case CivicPolicy.PublicWorks:
                    score = 56;
                    if (interest is PoliticalInterest.Labour or PoliticalInterest.Property or PoliticalInterest.Industry)
                        weights[(int)VoteReason.Occupation] = 14;
                    if (voter.Home == 0 || nation.CrowdedDays >= 2) weights[(int)VoteReason.Housing] = 12;
                    break;
                case CivicPolicy.LocalRepresentation:
                    score = 54;
                    weights[(int)VoteReason.Occupation] = interest is PoliticalInterest.Regional or PoliticalInterest.Labour ? 16 : -9;
                    if (State.Buildings.TryGetValue(voter.Home, out var residence) &&
                        SettlementOf(residence) is { Capital: false, AbandonedDay: null } town && town.Nation == nation.Id)
                        weights[(int)VoteReason.LocalVoice] = Math.Clamp(70 - town.Loyalty, 4, 20);
                    break;
                case CivicPolicy.Education:
                    score = 56;
                    weights[(int)VoteReason.Occupation] = interest is PoliticalInterest.Scholarship or
                        PoliticalInterest.Commerce or PoliticalInterest.Industry ? 15 : -5;
                    break;
                case CivicPolicy.FixedService:
                    score = 54;
                    weights[(int)VoteReason.Service] = voter.Unit is not null ? 13 :
                        interest is PoliticalInterest.Labour or PoliticalInterest.Industry ? 9 : -5;
                    if (FightingWar(nation.Id)) weights[(int)VoteReason.Shortages] = -14;
                    break;
                case CivicPolicy.VeteransPay:
                    score = 54;
                    weights[(int)VoteReason.Service] = voter.ServiceDays >= 12 ? 18 :
                        voter.Unit is not null || interest == PoliticalInterest.Labour ? 8 : -5;
                    if (arrears?.Count > 0) weights[(int)VoteReason.Pay] = -22;
                    break;
                case CivicPolicy.WageRelief:
                    score = 51;
                    weights[(int)VoteReason.Tax] = nation.Tax <= 0 ? -25 :
                        Math.Min(15, nation.Tax * 65) * (voter.Workplace != 0 || voter.WorkOrder == WorkerOrder.Gather ? 1 : .45f);
                    weights[(int)VoteReason.Occupation] = interest is PoliticalInterest.Labour or PoliticalInterest.Industry ? 8 : -3;
                    if (arrears?.Count > 0) weights[(int)VoteReason.Pay] = -18;
                    break;
                case CivicPolicy.WorkerProtection:
                    score = 52;
                    weights[(int)VoteReason.Occupation] = interest == PoliticalInterest.Industry ? 20 :
                        interest == PoliticalInterest.Labour ? 10 : interest is PoliticalInterest.Commerce or PoliticalInterest.Property ? -10 : 0;
                    if (arrears?.Count > 0) weights[(int)VoteReason.Pay] = -18;
                    break;
                case CivicPolicy.RefugeeReception:
                    score = 55;
                    weights[(int)VoteReason.Relief] = voter.Refuge != null ? 22 :
                        interest is PoliticalInterest.Clergy or PoliticalInterest.Labour ? 8 : -4;
                    if (nation.CrowdedDays > 0 || voter.Home == 0) weights[(int)VoteReason.Housing] = -14;
                    if (nation.MealCoverage < .9f) weights[(int)VoteReason.Shortages] = -19;
                    break;
                case CivicPolicy.CleanAir:
                    score = 53;
                    weights[(int)VoteReason.Occupation] = interest is PoliticalInterest.Labour or PoliticalInterest.Regional ? 12 : -7;
                    if (industry.Length != 0 && State.Buildings.TryGetValue(voter.Home, out var home))
                        weights[(int)VoteReason.Pollution] = Math.Min(20, IndustrialExposure(industry, home.Position) * 5);
                    break;
                default: throw new ArgumentOutOfRangeException(nameof(motion));
            }
            if (policy is CivicPolicy.Education or CivicPolicy.PublicWorks or CivicPolicy.CleanAir)
            {
                if (voter.Workplace != 0 || voter.Unit is not null)
                    weights[(int)VoteReason.Tax] = -Math.Clamp((EffectiveWageTax(nation.Id) - .20f) * 60, 0, 15);
                if (arrears?.Contains(voter.Id) == true || voter.UnpaidServiceDays > 0)
                    weights[(int)VoteReason.Pay] = -16;
            }
            weights[(int)VoteReason.Happiness] = (voter.Happiness - 60) * .20f;
            weights[(int)VoteReason.Treasury] = shortfall ? -30 : 0;
            weights[(int)VoteReason.Preference] = RandomInt(voter.Id + motion.Id * 277, 17) - 8;
            if (preference != 0) weights[(int)VoteReason.Preference] += preference * (voter.Id % 3);
            if (endorsed && election!.BackedBy(interest)) weights[(int)VoteReason.Coalition] = 5;
            if (motion.Relief is { } aid)
                weights[(int)VoteReason.Relief] += NeedsRelief(voter, aid.Grant) ? 16 :
                    interest is PoliticalInterest.Property or PoliticalInterest.Commerce ? -5 : 0;
            foreach (float weight in weights) score += weight;
            bool yes = score >= 53;
            ref var group = ref groups[(int)interest];
            group = new(interest, group.Yes + (yes ? 1 : 0), group.No + (yes ? 0 : 1));

            // Remove one factor at a time. One voter can be sensitive to
            // several pressures. These counts must never be added to seats.
            foreach (var reason in VoteReasons)
            {
                float weight = weights[(int)reason];
                if (weight == 0 || (score - weight >= 53) == yes) continue;
                ref var effect = ref effects[(int)reason];
                effect = new(reason, effect.For + (yes ? 1 : 0), effect.Against + (yes ? 0 : 1));
            }
        }
        return new(groups.Where(g => g.Yes + g.No > 0).ToArray(),
            effects.Where(e => e.For + e.Against > 0).OrderByDescending(e => e.For + e.Against).ToArray());
    }
}
