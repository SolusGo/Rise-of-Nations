namespace Sovereign.Core;

public enum CivicPolicy { Rationing, PublicWorks, LocalRepresentation, Education, CleanAir, WageRelief, WorkerProtection, RefugeeReception, FixedService, VeteransPay }
public enum PoliticalInterest { Labour, Commerce, Scholarship, Officers, Clergy, Property, Regional, Industry }
public enum MotionStatus { Pending, Enacted, Rejected, Unfunded, Lapsed }

public sealed record CivicRule(string Name, string Description, float Cost, int Duration);

public sealed class CouncilMotion
{
    public int Id { get; set; }
    public int Nation { get; set; }
    public int Sponsor { get; set; }
    public CivicPolicy Policy { get; set; }
    public int DecisionDay { get; set; }
    public int EndDay { get; set; }
    public MotionStatus Status { get; set; }
    public int Yes { get; set; }
    public int No { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public CouncilPoll? Opening { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public CouncilPoll? Decision { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? Initiative { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public ReliefPetition? Relief { get; set; }
}

public sealed partial class Simulation
{
    internal const int DebateDays = 2;

    public PoliticalInterest Interest(Citizen person)
    {
        if (person.Unit is not null) return PoliticalInterest.Officers;
        if (State.Buildings.TryGetValue(person.Workplace, out var job))
            return job.Kind switch
            {
                BuildingKind.Marketplace or BuildingKind.Warehouse => PoliticalInterest.Commerce,
                BuildingKind.CivicOffice or BuildingKind.School or BuildingKind.University or
                    BuildingKind.ResearchInstitute => PoliticalInterest.Scholarship,
                BuildingKind.CharcoalKiln or BuildingKind.Foundry or BuildingKind.Toolworks or
                    BuildingKind.TextileMill or BuildingKind.PowerStation or BuildingKind.Shipyard => PoliticalInterest.Industry,
                BuildingKind.MeetingHouse => PoliticalInterest.Clergy,
                _ => PoliticalInterest.Labour
            };
        if (person.Wealth > 22) return PoliticalInterest.Property;
        if (State.Buildings.TryGetValue(person.Home, out var home) && SettlementOf(home) is { Capital: false })
            return PoliticalInterest.Regional;
        return PoliticalInterest.Labour;
    }

    public float EffectiveWageTax(int nation) =>
        State.Nations[nation].Tax * (PolicyActive(nation, CivicPolicy.WageRelief) ? .5f : 1);

    public bool PolicyActive(int nation, CivicPolicy policy) => State.Nations[nation].PolicyExpiry.GetValueOrDefault(policy) > Day;

    public string? PolicyEligibility(int nation, CivicPolicy policy) => policy switch
    {
        CivicPolicy.RefugeeReception when !State.World.LivingPopulation || !HasDiplomacy =>
            "Reception requires living populations and diplomacy.",
        CivicPolicy.WageRelief when State.Nations[nation].Tax <= 0 => "There is no wage tax to reduce.",
        _ => null
    };

    public (CouncilMotion? Motion, string? Problem) ProposePolicy(int nation, CivicPolicy policy)
    {
        if (!Rules.CivicPolicies.ContainsKey(policy)) return (null, "This proposal is unavailable");
        if (PolicyEligibility(nation, policy) is string reason) return (null, reason);
        if (State.Nations[nation].Leader is not Office leader || !State.Citizens.TryGetValue(leader.Citizen, out var sponsor) || sponsor.Health <= 0)
            return (null, "A serving leader must sponsor the proposal");
        if (PolicyActive(nation, policy) || State.Motions.Values.Any(m => m.Nation == nation && m.Policy == policy && m.Status == MotionStatus.Pending))
            return (null, "The policy is already in force or awaiting a decision");
        var motion = new CouncilMotion { Id = State.NextMotionId++, Nation = nation, Policy = policy, Sponsor = sponsor.Id,
            DecisionDay = Day + DebateDays, Status = MotionStatus.Pending };
        motion.Opening = PollCouncil(motion);
        State.Motions.Add(motion.Id, motion);
        return (motion, null);
    }

    private IEnumerable<Citizen> CouncilVoters(int nation)
    {
        var adults = State.Citizens.Values.Where(p => p.Nation == nation && p.Adult && p.Health > 0);
        if (State.Nations[nation].Seat.Number==66) return CorporateVoters(State.Nations[nation]);
        SuccessionMode process = Policy(nation).Government.Succession;
        if (process is SuccessionMode.Hereditary or SuccessionMode.Appointment)
            adults = adults.Where(p => p.Id == State.Nations[nation].Leader?.Citizen);
        else if (process == SuccessionMode.Parliament)
            adults = adults.GroupBy(HouseholdAccount).Select(g => g.MaxBy(p => p.Happiness)!);
        else if (process is SuccessionMode.GuildBallot or SuccessionMode.Patricians)
            adults = adults.Where(p => Interest(p) is PoliticalInterest.Property or PoliticalInterest.Commerce || p.Wealth > 10);
        else if (process == SuccessionMode.Officers)
            adults = adults.Where(p => p.Unit is not null || p.Id == State.Nations[nation].Leader?.Citizen);
        else if (process == SuccessionMode.Synod)
            adults = adults.Where(p => Interest(p) == PoliticalInterest.Clergy || p.Age >= 47);
        else if (process == SuccessionMode.ShopkeeperBallot)
            adults = SectorElectorate(adults, IsShopkeeper);
        else if (process == SuccessionMode.CrewBallot)
            adults = SectorElectorate(adults, IsCrewMember);
        else if (process is SuccessionMode.FacultyBallot or SuccessionMode.GrowerBallot or SuccessionMode.CraftBallot)
            adults = SectorElectorate(adults, c => SectorMember(c, process));
        return adults;
    }

    public (int Yes, int No) CouncilForecast(CouncilMotion proposal)
    {
        if (proposal.Status != MotionStatus.Pending) return (proposal.Yes, proposal.No);
        var poll = PollCouncil(proposal);
        return (poll.Yes, poll.No);
    }

    private void ReviewCouncil()
    {
        foreach (var motion in State.Motions.Values)
        {
            if (motion.Status == MotionStatus.Enacted && Day >= motion.EndDay)
            {
                motion.Status = MotionStatus.Lapsed;
                State.Nations[motion.Nation].PolicyExpiry.Remove(motion.Policy);
                Record(HistoricalEventKind.CivicPolicy, motion.Nation, motion.Id, Rules.CivicPolicies[motion.Policy].Name,
                    State.Nations[motion.Nation].Capital, "Policy expired", motion.Sponsor);
                continue;
            }
            if (motion.Status != MotionStatus.Pending || Day < motion.DecisionDay) continue;
            motion.Decision = PollCouncil(motion);
            (motion.Yes, motion.No) = (motion.Decision.Yes, motion.Decision.No);
            var faction = State.Nations[motion.Nation];
            var rule = Rules.CivicPolicies[motion.Policy];
            // Recheck the means test before the first payment. Deaths,
            // migration and a payday can change the cost during debate.
            if (motion.Relief is { } relief) relief.EligibleAtDecision = ReliefRecipients(motion);
            float cost = rule.Cost + (motion.Relief is { } grant ? grant.EligibleAtDecision * grant.Grant : 0);
            if (motion.Yes <= motion.No) motion.Status = MotionStatus.Rejected;
            else if (faction.Amount(Resource.Gold) < cost ||
                motion.Initiative is not null && !CanFundInitiative(faction, cost))
                motion.Status = MotionStatus.Unfunded;
            else
            {
                faction.Spend(Resource.Gold, cost);
                if (motion.Relief is { } aid)
                    foreach (var person in State.Citizens.Values)
                        if (person.Nation == motion.Nation && NeedsRelief(person, aid.Grant)) person.Wealth += aid.Grant;
                motion.Status = MotionStatus.Enacted;
                motion.EndDay = Day + rule.Duration;
                faction.PolicyExpiry[motion.Policy] = motion.EndDay;
                if (CurrentElection(faction) is { } term && motion.Sponsor == term.Winner && term.Matches(motion))
                    term.EnactedDay = Day;
            }
            string cause = $"{motion.Status} by {motion.Yes} to {motion.No}";
            if (motion.Relief is { } petition)
                cause += motion.Status == MotionStatus.Enacted
                    ? $". Relief reached {petition.EligibleAtDecision} adults after {petition.Signatures} signatures"
                    : $". Relief petition with {petition.Signatures} signatures lapsed without payment";
            if (motion.Initiative is { } reason)
                cause += motion.Status == MotionStatus.Unfunded ? $". Reserves protected. {reason}" : $". {reason}";
            Record(HistoricalEventKind.CivicPolicy, motion.Nation, motion.Id, rule.Name, faction.Capital, cause, motion.Sponsor);
            Tell(motion.Nation, $"{rule.Name}. {cause}.");
        }

        var airWarnings = State.Buildings.Values.Where(site => site.Health > 0 && site.Factory is { AirPause: true })
            .Select(site => site.Nation).ToHashSet();
        foreach (var nation in State.Nations.Where(n => n.Computer && Day % 4 == n.Id % 4))
        {
            int population = Population(nation.Id);
            if (Rules.CivicPolicies.TryGetValue(CivicPolicy.Rationing, out var rationing) && nation.Amount(Resource.Gold) >= rationing.Cost &&
                FoodDays(nation.Id, population) < 7 && FoodPressure(nation, population) &&
                !State.Motions.Values.Any(motion => motion.Nation == nation.Id && motion.Policy == CivicPolicy.Rationing &&
                    motion.Status == MotionStatus.Rejected && motion.DecisionDay >= Day - 6))
                ProposePolicy(nation.Id, CivicPolicy.Rationing);
            if (airWarnings.Contains(nation.Id) && Rules.CivicPolicies.TryGetValue(CivicPolicy.CleanAir, out var cleanAir) &&
                nation.Amount(Resource.Gold) >= cleanAir.Cost && !State.Motions.Values.Any(motion => motion.Nation == nation.Id &&
                    motion.Policy == CivicPolicy.CleanAir && motion.Status == MotionStatus.Rejected && motion.DecisionDay >= Day - 6))
                ProposePolicy(nation.Id, CivicPolicy.CleanAir);
            ReviewCivicInitiatives(nation, population);
        }
    }
}
