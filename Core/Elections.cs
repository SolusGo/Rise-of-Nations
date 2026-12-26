using System.Text.Json.Serialization;

namespace Sovereign.Core;

public sealed record ElectionCandidate(int Citizen, string Name, PoliticalInterest Interest, CivicPolicy Priority,
    int Votes, int ServiceDays, int Parent, string? Job, int RelativeVotes, bool Governor);
public readonly record struct ConstituencyVote(PoliticalInterest Interest, int Support, int Voters)
{
    [JsonIgnore] public bool Endorsed => 2 * Support > Voters;
}

public sealed record ElectionResult(int Day, int Term, int Winner, string Franchise,
    ElectionCandidate[] Candidates, ConstituencyVote[] Groups)
{
    [JsonIgnore] public int Turnout => Groups.Sum(g => g.Voters);
    public ElectionCandidate WinningCandidate() => Candidates.First(c => c.Citizen == Winner);
    [JsonIgnore] public bool Coalition => Groups.Count(g => g.Endorsed) >= 2;
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int EnactedDay { get; set; }
    public bool BackedBy(PoliticalInterest group) => Groups.Any(g => g.Interest == group && g.Endorsed);
    internal bool Matches(CouncilMotion motion) => EnactedDay == 0 &&
        WinningCandidate().Priority == motion.Policy && (motion.Sponsor == 0 ||
        motion.Sponsor == Winner && motion.DecisionDay - Simulation.DebateDays >= Day);
}

public sealed partial class Simulation
{
    public static ElectionResult? CurrentElection(Nation nation)
    {
        if (nation.Elections is not { Length: > 0 } votes || nation.Leader is not Office office) return null;
        var last = votes[^1];
        return last.Winner == office.Citizen && last.Term == office.Sequence && last.Day == office.SinceDay ? last : null;
    }

    private CivicPolicy ElectionPriority(Citizen person, PoliticalInterest interest)
    {
        var nation = State.Nations[person.Nation];
        if (person.Hunger >= 20 || person.ShortMeals > 0 || nation.MealCoverage < .9f) return CivicPolicy.Rationing;
        if (State.Buildings.TryGetValue(person.Home, out var home) &&
            SettlementOf(home) is { Capital: false, AbandonedDay: null, Loyalty: < 60 }) return CivicPolicy.LocalRepresentation;
        if (person.Home == 0 || nation.CrowdedDays >= 3) return CivicPolicy.PublicWorks;
        return interest switch
        {
            PoliticalInterest.Regional => CivicPolicy.LocalRepresentation,
            PoliticalInterest.Commerce or PoliticalInterest.Scholarship or PoliticalInterest.Clergy => CivicPolicy.Education,
            PoliticalInterest.Industry => CivicPolicy.CleanAir,
            _ => CivicPolicy.PublicWorks
        };
    }

    private static bool ImmediateFamily(Citizen voter, Citizen candidate) =>
        voter.Parent == candidate.Id || candidate.Parent == voter.Id || voter.Parent > 0 && voter.Parent == candidate.Parent;

    private static float BallotAffinity(Citizen voter, Citizen candidate) =>
        candidate.Happiness * .3f - Math.Abs(voter.Age - candidate.Age) * .65f -
        Math.Abs(voter.Wealth - candidate.Wealth) * .5f + (ImmediateFamily(voter, candidate) ? 4 : 0);

    // Keep the current and last election in full. Older results retain their
    // winning totals and programme in the existing chronicle entry.
    private (Citizen, string) NationalBallot(Nation nation, IEnumerable<Citizen> nominees,
        IEnumerable<Citizen> electorate, string franchise)
    {
        var previous = CurrentElection(nation);
        var priorPriority = previous?.WinningCandidate().Priority;
        var candidates = nominees.ToArray();
        var priorities = candidates.Select(c => ElectionPriority(c, Interest(c))).ToArray();
        var groups = new int[CouncilInterests.Length, candidates.Length];
        var totals = new int[candidates.Length];
        var family = new int[candidates.Length];
        foreach (var voter in electorate)
        {
            var interest = Interest(voter);
            var preference = ElectionPriority(voter, interest);
            bool continuity = previous is { EnactedDay: > 0 } && previous.BackedBy(interest);
            float best = float.NegativeInfinity;
            int choice = 0;
            for (int i = 0; i < candidates.Length; i++)
            {
                float score = BallotAffinity(voter, candidates[i]);
                if (preference == priorities[i]) score += 3;
                if (continuity && priorPriority == priorities[i]) score += 2;
                if (score <= best) continue;
                best = score;
                choice = i;
            }
            totals[choice]++;
            groups[(int)interest, choice]++;
            if (voter.Id != candidates[choice].Id && ImmediateFamily(voter, candidates[choice])) family[choice]++;
        }

        int winner = Array.IndexOf(totals, totals.Max());
        var elect = candidates[winner];
        var support = new List<ConstituencyVote>();
        foreach (var interest in CouncilInterests)
        {
            int count = 0;
            for (int i = 0; i < candidates.Length; i++) count += groups[(int)interest, i];
            if (count > 0) support.Add(new(interest, groups[(int)interest, winner], count));
        }
        var slate = candidates.Select((c, i) => new ElectionCandidate(c.Id, c.PersonalName, Interest(c), priorities[i],
            totals[i], c.ServiceDays, c.Parent, LeadershipWorkplace(c) is BuildingKind job ? Rules.Buildings[job].Name : null,
            family[i], State.Settlements.Values.Any(t => t.Governor?.Citizen == c.Id))).ToArray();
        var result = new ElectionResult(Day, (nation.Leader?.Sequence ?? 0) + 1, elect.Id, franchise, slate, support.ToArray());
        nation.Elections = nation.Elections is { Length: > 0 } history ? [history[^1], result] : [result];
        string summary = $"{franchise} {totals[winner]} of {result.Turnout} votes. " +
            $"Priority · {Rules.CivicPolicies.GetValueOrDefault(priorities[winner])?.Name ?? priorities[winner].ToString()}.";
        return (elect, summary);
    }
}
