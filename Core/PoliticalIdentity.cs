namespace Sovereign.Core;

// Save order. A missing set, or a zero within a set, expresses no preference.
public enum PoliticalAxis
{
    Centralisation, Autonomy, Ownership, Religion, Militarisation, Environment, Science,
    Tradition, Expansion, Cooperation, Equality, Participation, Openness, Administration
}

public static class PoliticalIdentity
{
    public const int Count = 14;
    public static int[]? Clean(int[]? values)
    {
        if (values == null) return null;
        if (values.Length != Count || values.Any(v => v is < -2 or > 2))
            throw new InvalidDataException("Choose a value between −2 and 2 on each political dimension.");
        return values.Any(v => v != 0) ? (int[])values.Clone() : null;
    }

    public static int Weight(Nation n, PoliticalAxis axis) => n.Profile?.Tendencies?[(int)axis] ?? 0;

    public static string Label(PoliticalAxis axis) => axis switch
    {
        PoliticalAxis.Autonomy => "Individual autonomy",
        PoliticalAxis.Ownership => "Economic ownership",
        PoliticalAxis.Religion => "Religious influence",
        PoliticalAxis.Environment => "Environmental priorities",
        PoliticalAxis.Science => "Scientific priorities",
        PoliticalAxis.Expansion => "Expansionism",
        PoliticalAxis.Cooperation => "International cooperation",
        PoliticalAxis.Equality => "Social equality",
        PoliticalAxis.Participation => "Political participation",
        PoliticalAxis.Openness => "Cultural openness",
        PoliticalAxis.Administration => "Administrative complexity",
        _ => axis.ToString()
    };

    public static string Summary(NationProfile? profile)
    {
        if (profile?.Tendencies is not { } values) return "No political preferences";
        return string.Join(" · ", Enum.GetValues<PoliticalAxis>().Where(a => values[(int)a] != 0)
            .Select(a => $"{Label(a)} {values[(int)a]:+0;-0}"));
    }

    // Shared preferences only moderate decisions. They never unlock an invalid
    // treaty, disqualify an elector, or displace an emergency from the agenda.
    public static int Priority(Nation n, Portfolio portfolio)
    {
        if (n.Profile?.Tendencies is not { } v) return 0;
        int W(PoliticalAxis axis) => v[(int)axis];
        int score = portfolio switch
        {
            Portfolio.Defence or Portfolio.Intelligence => W(PoliticalAxis.Militarisation),
            Portfolio.Agriculture => W(PoliticalAxis.Environment) + W(PoliticalAxis.Tradition),
            Portfolio.Finance => -W(PoliticalAxis.Ownership),
            Portfolio.ForeignAffairs => W(PoliticalAxis.Cooperation) + W(PoliticalAxis.Openness),
            Portfolio.Research => W(PoliticalAxis.Science),
            Portfolio.Education => W(PoliticalAxis.Science) + W(PoliticalAxis.Openness),
            Portfolio.Health or Portfolio.PublicWelfare => W(PoliticalAxis.Equality),
            Portfolio.Infrastructure => W(PoliticalAxis.Ownership) + W(PoliticalAxis.Expansion),
            Portfolio.Labour => W(PoliticalAxis.Participation) + W(PoliticalAxis.Equality),
            Portfolio.InternalAffairs => W(PoliticalAxis.Centralisation) - W(PoliticalAxis.Autonomy),
            Portfolio.Logistics or Portfolio.Transport => W(PoliticalAxis.Administration),
            Portfolio.Trade => W(PoliticalAxis.Cooperation) - W(PoliticalAxis.Ownership),
            Portfolio.Industry => W(PoliticalAxis.Ownership) - W(PoliticalAxis.Environment),
            Portfolio.Housing => W(PoliticalAxis.Equality) + W(PoliticalAxis.Ownership),
            Portfolio.Environment => W(PoliticalAxis.Environment),
            Portfolio.Culture => W(PoliticalAxis.Tradition) + W(PoliticalAxis.Religion),
            Portfolio.Justice => W(PoliticalAxis.Autonomy),
            Portfolio.Energy => W(PoliticalAxis.Science) - W(PoliticalAxis.Tradition),
            Portfolio.MaritimeAffairs => W(PoliticalAxis.Expansion) + W(PoliticalAxis.Cooperation),
            Portfolio.RegionalDevelopment => W(PoliticalAxis.Expansion) - W(PoliticalAxis.Centralisation),
            Portfolio.GovernmentAffairs => W(PoliticalAxis.Centralisation) + W(PoliticalAxis.Administration),
            _ => 0
        };
        return Math.Clamp(score, -2, 2);
    }

    public static int CivicPreference(Nation nation, CivicPolicy policy)
    {
        if (nation.Profile?.Tendencies is not { } v) return 0;
        int W(PoliticalAxis a) => v[(int)a];
        int weight = policy switch
        {
            CivicPolicy.Rationing => W(PoliticalAxis.Equality) - W(PoliticalAxis.Autonomy),
            CivicPolicy.PublicWorks => W(PoliticalAxis.Ownership) + W(PoliticalAxis.Expansion),
            CivicPolicy.LocalRepresentation => W(PoliticalAxis.Participation) - W(PoliticalAxis.Centralisation),
            CivicPolicy.Education => W(PoliticalAxis.Science),
            CivicPolicy.CleanAir => W(PoliticalAxis.Environment),
            CivicPolicy.WageRelief => W(PoliticalAxis.Equality),
            CivicPolicy.WorkerProtection => W(PoliticalAxis.Equality) + W(PoliticalAxis.Participation),
            CivicPolicy.RefugeeReception => W(PoliticalAxis.Cooperation) + W(PoliticalAxis.Openness),
            CivicPolicy.FixedService => W(PoliticalAxis.Autonomy) - W(PoliticalAxis.Militarisation),
            CivicPolicy.VeteransPay => W(PoliticalAxis.Militarisation),
            _ => 0
        };
        return Math.Clamp(weight, -2, 2);
    }

    // The same voter keeps their disposition across polls. Their occupation
    // determines which alternative they consider alongside their own needs.
    internal static CivicPolicy Election(Nation n, Citizen voter, PoliticalInterest interest, CivicPolicy usual)
    {
        if (n.Profile?.Tendencies == null) return usual;
        var alternative = interest switch
        {
            PoliticalInterest.Scholarship => CivicPolicy.CleanAir,
            PoliticalInterest.Commerce => CivicPolicy.RefugeeReception,
            PoliticalInterest.Regional => CivicPolicy.PublicWorks,
            PoliticalInterest.Property => CivicPolicy.LocalRepresentation,
            PoliticalInterest.Clergy => CivicPolicy.WageRelief,
            PoliticalInterest.Officers => CivicPolicy.VeteransPay,
            PoliticalInterest.Industry => CivicPolicy.WorkerProtection,
            _ => (voter.Id & 1) == 0 ? CivicPolicy.Education : CivicPolicy.WageRelief
        };
        int difference = CivicPreference(n, alternative) - CivicPreference(n, usual);
        return difference > voter.Id % 3 ? alternative : usual;
    }

    public static int TreatyPreference(Nation receiver, Nation proposer, TreatyKind kind)
    {
        if (receiver.Profile?.Tendencies is not { } local) return 0;
        int affinity = 0;
        if (proposer.Profile?.Tendencies is { } foreign)
            for (int i = 0; i < Count; i++) affinity += local[i] * foreign[i];
        int specific = kind switch
        {
            TreatyKind.ResearchPact => Weight(receiver, PoliticalAxis.Science),
            TreatyKind.DefensiveAlliance or TreatyKind.MilitaryAccess => Weight(receiver, PoliticalAxis.Militarisation),
            TreatyKind.Federation => Weight(receiver, PoliticalAxis.Openness),
            TreatyKind.NonAggression or TreatyKind.WhitePeace => -Weight(receiver, PoliticalAxis.Expansion),
            _ => 0
        };
        return Math.Clamp(2 * Weight(receiver, PoliticalAxis.Cooperation) + specific + Math.Clamp(affinity, -3, 3), -8, 8);
    }
}
