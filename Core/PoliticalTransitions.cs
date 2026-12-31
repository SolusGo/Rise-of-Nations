namespace Sovereign.Core;

public sealed record CapitalChallenge(int Spokesperson, string Name, int Started, int ReviewDay, int Support,
    int Electorate, int Dissidents, int Soldiers, string? Resolution = null)
{
    public bool CoupRisk => Dissidents >= 3 && Dissidents * 2 > Soldiers;
}

public sealed partial class Simulation
{
    private void ReviewCapitalChallenge(Settlement town, Citizen[] residents)
    {
        var dispute = town.Labour;
        var current = town.Challenge;
        if (current?.Resolution is not null && current.Started >= dispute.SinceDay) return;
        var signers = dispute.Signers.ToHashSet();
        var backers = residents.Where(person => signers.Contains(person.Id) || person.Hunger >= 46 ||
            person.Happiness < 38).OrderByDescending(person => signers.Contains(person.Id))
            .ThenByDescending(person => person.Age).ThenBy(person => person.Id).ToArray();
        var speaker = backers.FirstOrDefault(p => p.Unit is null && !p.Reserved && p.Embarked == 0 &&
            signers.Contains(p.Id) && p.Id != State.Nations[town.Nation].Leader?.Citizen);
        if (speaker is null || residents.Length < 6 || backers.Length * 5 < residents.Length * 3 ||
            Occupant(town) is not null || dispute.Stage != LabourStage.Strike || town.Loyalty >= 50)
        {
            EndChallenge(town, "The challenge ended when its strike or local majority dissolved.");
            return;
        }
        var troops = State.Citizens.Values.Where(person => person.Nation == town.Nation && person.Health > 0 &&
            person.Unit is not null && person.Adult).ToArray();
        var rebels = troops.Where(person => person.Embarked == 0 && !person.Reserved && person.Happiness < 40 &&
            person.Position.DistanceTo(town.Center) <= 24 && person.Id != State.Nations[town.Nation].Leader?.Citizen)
            .OrderByDescending(person => person.ServiceDays).ThenByDescending(person => person.Experience)
            .ThenBy(person => person.Id).ToArray();
        bool opening = current is not { Resolution: null };
        var movement = new CapitalChallenge(speaker.Id, speaker.PersonalName, opening ? Day : current!.Started,
            opening ? Day + 3 : current!.ReviewDay, backers.Length, residents.Length, rebels.Length, troops.Length);
        town.Challenge = movement;
        if (opening)
        {
            string notice = $"{movement.Name} demands a leadership ballot with {movement.Support} of {movement.Electorate} " +
                $"adults backing the strike. {dispute.Grievance}. Fund relief or call a ballot before {new CampaignDate(movement.ReviewDay)}.";
            Record(HistoricalEventKind.Unrest, town.Nation, town.Id, town.Name, town.Center, notice, speaker.Id);
            Tell(town.Nation, notice);
        }
        var nation = State.Nations[town.Nation];
        if (nation.Computer && (UsesLocalBallots(Policy(nation.Id).Government.Succession) ||
            movement.CoupRisk && town.Loyalty >= 35))
        {
            CallConfidenceBallot(nation.Id, town.Id);
            return;
        }
        if (Day < movement.ReviewDay) return;
        if (movement.CoupRisk)
            InstallTransition(town, rebels[0], Government.Directorate,
                $"Military coup after {rebels.Length} of {troops.Length} soldiers joined the capital strike");
        else if (movement.Support * 4 >= movement.Electorate * 3 && town.Loyalty < 35)
            ElectReplacement(town, Government.Commonwealth);
        else CallConfidenceBallot(nation.Id, town.Id);
    }

    public string? CallConfidenceBallot(int nation, int settlement)
    {
        if (!HasDiplomacy || !State.Settlements.TryGetValue(settlement, out var town) || town.Nation != nation ||
            !town.Capital || town.AbandonedDay is not null || Occupant(town) is not null ||
            town.Challenge is not { Resolution: null } || town.Labour.Stage != LabourStage.Strike)
            return "A leadership ballot needs an active challenge in your unoccupied capital";
        return ElectReplacement(town, null);
    }

    private string? ElectReplacement(Settlement town, Government? government)
    {
        var voters = State.Citizens.Values.Where(person => person.Nation == town.Nation && person.Health > 0 &&
            person.Adult).ToArray();
        var candidates = voters.Where(person => !person.Reserved && person.Embarked == 0 && person.Unit is null &&
                person.Id != State.Nations[town.Nation].Leader?.Citizen)
            .OrderByDescending(person => person.Id == town.Challenge!.Spokesperson)
            .ThenByDescending(person => person.Happiness).ThenBy(person => person.Id).Take(6).ToArray();
        if (candidates.Length == 0) return "No eligible civilian candidate remains";
        var (winner, result) = NationalBallot(State.Nations[town.Nation], candidates, voters, "Confidence ballot.");
        InstallTransition(town, winner, government, government is null
            ? $"Elected by {voters.Length} adult voters to settle the capital strike. {result}"
            : $"Civilian government elected after sustained support from {town.Challenge!.Support} of {town.Challenge.Electorate} capital residents. {result}");
        return null;
    }

    private void InstallTransition(Settlement town, Citizen leader, Government? replacement, string cause)
    {
        var nation = State.Nations[town.Nation];
        var prior = nation.Leader;
        var formerRule = Policy(nation.Id).Government;
        if (!nation.Seat.Protected && !nation.Seat.Statutes.ContainsKey(200) && replacement is Government government && government != nation.Profile!.Government)
        {
            var profile = nation.Profile;
            var traits = profile.Traits.Where(trait => profile.UnrestrictedTraits || Rules.Nations.Traits[trait].ExclusiveTo is null).ToArray();
            nation.Profile = (profile with { Government = government, Traits = traits }).Clean(Rules.Nations);
            _policies[nation.Id] = new NationPolicy(Rules.Nations, nation.Profile);
            nation.Tax = Math.Min(nation.Tax, Policy(nation.Id).Government.MaxTax);
            RegisterCharterChange(nation,formerRule,Policy(nation.Id).Government,leader);
            ChangeSeat(nation, formerRule.Name);
        }
        var rule = Policy(nation.Id).Government;
        string result = $"{cause.TrimEnd('.')}. {leader.PersonalName} now leads the {rule.Name}.";
        if (leader.Id != prior?.Citizen) LeaveOffice(nation, prior, cause);
        nation.Leader = new Office(leader.Id, leader.PersonalName, Day, rule.TermDays > 0 ? Day + rule.TermDays : 0,
            (prior?.Sequence ?? 0) + 1, cause);
        foreach (var place in State.Settlements.Values.Where(place => place.Nation == nation.Id && place.Governor?.Citizen == leader.Id))
        {
            LeaveOffice(nation, place.Governor, "Took national office", place);
            place.Governor = null;
        }
        if (formerRule.TermDays != rule.TermDays ||
            UsesLocalBallots(formerRule.Succession) != UsesLocalBallots(rule.Succession))
            RenewLocalMandates(nation.Id);
        foreach (int id in town.Labour.Signers)
            if (State.Citizens.TryGetValue(id, out var worker) && worker.Nation == nation.Id)
                worker.StrikeUntilDay = Math.Min(worker.StrikeUntilDay, Day);
        town.Challenge = town.Challenge! with { Resolution = result };
        MoveDispute(town, LabourStage.Settled, result);
        Record(HistoricalEventKind.Office, nation.Id, leader.Id, leader.PersonalName, town.Center, result, prior?.Citizen ?? 0);
    }

    private void EndChallenge(Settlement town, string result)
    {
        if (town.Challenge is not { Resolution: null } challenge) return;
        town.Challenge = challenge with { Resolution = result };
        Record(HistoricalEventKind.Unrest, town.Nation, town.Id, town.Name, town.Center, result, challenge.Spokesperson);
    }
}
