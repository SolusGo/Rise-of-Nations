namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static void VerifyElections(Balance rules)
    {
        var profiles = rules.Nations.CampaignProfiles(3, 42);
        profiles[0] = profiles[0] with { Government = Government.Commonwealth, Traits = [] };
        profiles[1] = profiles[1] with { Government = Government.Monarchy, Traits = [] };
        profiles[2] = profiles[2] with { Government = Government.Parliamentary, Traits = [] };
        var game = New(rules, 42, profiles);
        var nation = game.State.Nations[0];
        if (game.State.Nations[1].Elections is not null ||
            CurrentElection(game.State.Nations[2])?.Turnout != game.State.Citizens.Values
                .Where(c => c.Nation == 2 && c.Adult).Select(c => c.Household).Distinct().Count())
            throw new InvalidOperationException("Leadership ignored the national franchise.");
        var people = game.State.Citizens.Values.Where(c => c.Nation == 0).ToArray();
        var nominee = people.First(c => c.Id != nation.Leader!.Citizen);
        var child = people.First(c => c.Id != nominee.Id);
        nation.SetTreasury(500);
        foreach (var c in people)
        {
            c.Age = 30;
            c.Happiness = c == nominee ? 100 : 45;
            c.Hunger = 25;
            c.Wealth = 0;
            c.Workplace = 0;
        }
        nominee.ServiceDays = 7;
        child.Parent = nominee.Id;
        child.Unit = UnitKind.Infantry;
        void Elect()
        {
            nation.Leader = nation.Leader! with { NextDay = game.Day };
            game.ReviewLeadership();
        }
        Elect();
        var term = CurrentElection(nation)!;
        var winner = term.WinningCandidate();
        if (!term.Coalition || winner.Citizen != nominee.Id || winner.Votes != people.Length ||
            term.Candidates.Sum(c => c.Votes) != term.Turnout || winner.RelativeVotes != 1 || winner.ServiceDays != 7 ||
            winner.Priority != CivicPolicy.Rationing || !term.BackedBy(PoliticalInterest.Officers) ||
            !term.BackedBy(PoliticalInterest.Labour) || term.BackedBy(PoliticalInterest.Property))
            throw new InvalidOperationException("Election totals, constituencies or candidate record changed.");
        // Place each voter two points below the threshold without the endorsement.
        foreach (var c in people)
        {
            c.Happiness = 60;
            c.Hunger = (9 - (game.RandomInt(c.Id + game.State.NextMotionId * 277, 17) - 8)) / .6f;
        }
        nominee.Wealth = 30;
        var forecast = game.PreviewCouncil(0, CivicPolicy.Rationing);
        var bill = game.ProposePolicy(0, CivicPolicy.Rationing).Motion!;
        if (forecast.Yes != people.Length - 1 || forecast.No != 1 || bill.Opening!.Yes != forecast.Yes ||
            !forecast.Reasons.Any(r => r.Reason == VoteReason.Coalition && r.For == forecast.Yes))
            throw new InvalidOperationException("A voting bloc received the wrong election pledge.");
        var copy = CampaignSnapshot.Capture(game.State);
        var detached = CurrentElection(copy.Nations[0])!;
        if (ReferenceEquals(detached.Candidates, term.Candidates) || ReferenceEquals(detached.Groups, term.Groups))
            throw new InvalidOperationException("The writer shares election data with the live game.");
        var reload = Load(rules, game.Save());
        var displaced = Load(rules, game.Save());
        var country = displaced.State.Nations[0];
        country.Leader = country.Leader! with { Sequence = country.Leader.Sequence + 1 };
        if (CurrentElection(country) is not null || displaced.PollCouncil(displaced.State.Motions[bill.Id]).Yes != 0)
            throw new InvalidOperationException("An earlier office supplied votes to a successor.");
        foreach (var sim in new[] { game, reload, displaced })
        {
            sim.State.Tick = (long)(rules.TickRate * rules.SecondsPerDay * (bill.DecisionDay - 1));
            sim.ReviewCouncil();
        }
        if (term.EnactedDay != game.Day || detached.EnactedDay != 0 || country.Elections![^1].EnactedDay != 0 ||
            game.Save() != reload.Save() || bill.Status != MotionStatus.Enacted)
            throw new InvalidOperationException("Election pledge fulfilment changed on reload or passed to the wrong term.");

        // The former coalition favours continuity by two points only after delivery.
        var first = people[0];
        var second = people[1];
        first.Hunger = 0;
        first.ShortMeals = 0;
        second.Hunger = 25;
        second.Happiness = 60;
        var voter = people[2];
        first.Wealth = second.Wealth = voter.Wealth = 0;
        first.Parent = second.Parent = voter.Parent = 0;
        voter.Hunger = 25;
        nation.MealCoverage = 1;
        first.Happiness = 72;
        int Choose(Simulation sim)
        {
            var n = sim.State.Nations[0];
            return sim.NationalBallot(n, [sim.State.Citizens[first.Id], sim.State.Citizens[second.Id]],
                [sim.State.Citizens[voter.Id]], "Test.").Item1.Id;
        }
        var unfulfilled = Load(rules, game.Save());
        CurrentElection(unfulfilled.State.Nations[0])!.EnactedDay = 0;
        if (Choose(unfulfilled) != first.Id || Choose(game) != second.Id)
            throw new InvalidOperationException("The pledged programme did not affect the next election.");
        Elect();
        if (nation.Elections!.Length != 2) throw new InvalidOperationException("Election history grew without a bound.");
        nation.Elections = null;
        if (CurrentElection(Load(rules, game.Save()).State.Nations[0]) is not null)
            throw new InvalidOperationException("An unrecorded election gained fictional totals.");
    }
}
