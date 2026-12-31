namespace Sovereign.Core;

public enum SuccessionMode
{
    Appointment, Hereditary, GuildBallot, PopularVote, Officers, ClanRotation, Parliament, Synod, Patricians,
    Sortition, Examination, TeamBoard, SupporterBallot, KitchenSeniority, CorporateBoard, ShopkeeperBallot, CrewBallot,
    FacultyBallot, GrowerBallot, CraftBallot, Champion
}

public sealed record Office(int Citizen, string Name, int SinceDay, int NextDay, int Sequence, string Reason);

public sealed partial class Simulation
{
    public void ReviewLeadership()
    {
        foreach (var nation in State.Nations)
        {
            var office = nation.Leader;
            var ministry = nation.Ministry;
            bool stillServing = office is not null && State.Citizens.TryGetValue(office.Citizen, out var current) && CanServe(current,nation.Id);
            if (ministry.RegentFor > 0)
            {
                var succession=nation.Seat.Number==750&&nation.Seat.Read("calling")==1?
                    SuccessionMode.PopularVote:Policy(nation.Id).Government.Succession;
                if(ActiveWard(nation,succession) is {Adult:true})stillServing=false;
            }
            var contest = ministry.Challenge==null?null:DueChallenge(nation,stillServing);
            if (contest==null && stillServing && (office!.NextDay == 0 || Day < office.NextDay))
                continue;
            var citizens = State.Citizens.Values.Where(c => CanServe(c,nation.Id)).ToArray();
            if (citizens.Length == 0)
            {
                LeaveOffice(nation, office, "Office vacant");
                ArchiveTerm(nation,"Office vacant");
                nation.Leader = null;
                ReviewPersonalGoal(nation);
                continue;
            }
            var government = Policy(nation.Id).Government;
            var candidates = citizens.Where(c => c.Id != office?.Citizen).ToArray();
            if (candidates.Length == 0) candidates = citizens;
            int sequence = (office?.Sequence ?? 0) + 1;
            var mode = nation.Seat.Number==750 && nation.Seat.Read("calling")==1 ?
                SuccessionMode.PopularVote : government.Succession;
            var (elect, reason) = contest!=null?ContestResult(nation,contest,citizens):
                ChooseLeader(nation, mode, office, sequence, candidates, citizens);
            if (mode is SuccessionMode.Hereditary or SuccessionMode.Appointment && ministry.CrownHeir > 0 &&
                State.Citizens.TryGetValue(ministry.CrownHeir,out var chosen) && chosen.Health > 0 &&
                chosen.Nation == nation.Id && chosen.Field is not { Captor:>=0 })
            {
                if (chosen.Adult)
                {
                    elect = chosen;
                    reason = ministry.RegentFor > 0 ? "Came of age at the end of the regency." : "Designated by the outgoing leader.";
                    ministry.RegentFor = 0;
                }
                else if (mode == SuccessionMode.Hereditary)
                {
                    ministry.RegentFor = chosen.Id;
                    elect = candidates.FirstOrDefault(c => c.Id == ministry.Deputy) ?? elect;
                    reason = $"Regent for {chosen.PersonalName} until age 16.";
                }
            }
            if (office == null && ministry.History.Count == 0 && ministry.Current == null &&
                Tick == 0 && nation.Profile?.FounderName is { Length: > 0 } founder)
            {
                elect.Name = $"{founder} {elect.Id}";
                if (nation.Elections is { Length: > 0 } election && election[^1].Winner == elect.Id)
                {
                    var slate = election[^1].Candidates;
                    int index = Array.FindIndex(slate,c => c.Citizen == elect.Id);
                    if(index >= 0) slate[index] = slate[index] with { Name = elect.PersonalName };
                }
            }
            if (elect.Id != office?.Citizen)
                LeaveOffice(nation, office, contest!=null?"Lost a confidence vote":stillServing ? "Term ended" : "Succession");
            nation.Leader = new Office(elect.Id, elect.PersonalName, Day, government.TermDays > 0 ? Day + government.TermDays : 0, sequence, reason);
            if (ministry.Current != null)
                ArchiveTerm(nation,contest!=null?(elect.Id==office?.Citizen?"Renewed by confidence vote":"Lost a confidence vote"):
                    ministry.LastElectionCall == Day ? "Resigned" : stillServing ? "Term ended" :
                    State.CitizenArchive.GetValueOrDefault(office?.Citizen ?? 0)?.Cause ?? "Succession");
            RegisterAccession(nation,elect);
            if(nation.Seat.Number==2)
                ElectiveAccession(nation,contest==null&&mode==SuccessionMode.Parliament);
            ReviewPersonalGoal(nation);
            Record(HistoricalEventKind.Office, nation.Id, elect.Id, elect.PersonalName, elect.Position, reason, office?.Citizen ?? 0);
            if (office is not null) Tell(nation.Id, $"{elect.PersonalName} takes office as {government.LeaderTitle}.");
        }
    }

    private (Citizen, string) ChooseLeader(Nation nation, SuccessionMode mode, Office? previous, int sequence,
        Citizen[] candidates, Citizen[] citizens)
    {
        if(nation.Seat.Number==552 && mode==SuccessionMode.Sortition && nation.Seat.Read("restoring")>0)
            mode=SuccessionMode.PopularVote;
        switch (mode)
        {
            case SuccessionMode.Hereditary:
                return SelectHeir(previous, candidates);
            case SuccessionMode.GuildBallot:
                var guild = citizens.Where(c => c.Workplace != 0 || c.Wealth > 3).ToArray();
                return NationalBallot(nation, candidates.OrderByDescending(c => c.Wealth).Take(5),
                    guild.Length == 0 ? citizens : guild, guild.Length == 0 ? "Founding assembly." : "Trade guild election.");
            case SuccessionMode.PopularVote:
                return NationalBallot(nation, candidates.OrderByDescending(c => c.Happiness).Take(6), citizens, "Adult citizen election.");
            case SuccessionMode.Parliament when nation.Seat.Number==2:
                return ElectiveBallot(nation,candidates,citizens);
            case SuccessionMode.Parliament:
                var delegates = citizens.GroupBy(HouseholdAccount).Select(house => house.MaxBy(c => c.Happiness)!);
                return NationalBallot(nation, candidates.OrderByDescending(c => c.Happiness + c.Age * 0.3f).Take(6),
                    delegates, "Household delegates.");
            case SuccessionMode.Officers:
                if (DefenceNominee(nation,candidates) is {} nominee) return (nominee,"Elected by the service delegates.");
                return (candidates.OrderByDescending(c => c.Unit != null).ThenByDescending(c => c.ServiceDays).ThenByDescending(c => c.Age).First(),
                    candidates.Any(c => c.Unit != null) ? "Elevated by the officer corps." : "Appointed by the provisional command council.");
            case SuccessionMode.ClanRotation:
                var clans = candidates.GroupBy(c => Lineage(c.Id).Last()).OrderBy(g => g.Key).ToArray();
                int previousClan = previous is null ? 0 : Lineage(previous.Citizen).Last();
                var next = clans.FirstOrDefault(g => g.Key > previousClan) ?? clans[0];
                var elder = next.OrderByDescending(c => c.Age).ThenBy(c => c.Id).First();
                return (elder, $"The speakership rotated to House {elder.Family} (line {next.Key}).");
            case SuccessionMode.Synod:
                if(nation.Seat.Number==146 && SynodElect(nation,candidates) is {} pontiff)
                    return (pontiff,"Elected by the senior conclave.");
                return (candidates.OrderByDescending(c => c.Age * 1.5f + c.Happiness * 0.35f).First(), "Selected by the synod of elders.");
            case SuccessionMode.Patricians:
                return (candidates.MaxBy(c => c.Wealth)!, "Selected from the wealthiest eligible property holders.");
            case SuccessionMode.Sortition:
                if(nation.Seat.Number==488 && nation.Seat.Read("sealed")==1)
                {
                    var seat=nation.Seat;
                    var successor=candidates.FirstOrDefault(c=>c.Id==seat.Read("nominee"));
                    seat.Set("sealed",0);seat.Set("nominee",0);
                    if(successor!=null)
                    {
                        seat.Add("successions",1);
                        return (successor,seat.Read("mask")==1?"The Reed took office by sealed lot.":"The Oak took office by sealed lot.");
                    }
                    seat.Add("vacancies",1);
                }
                return (candidates[RandomInt(nation.Id * 1337 + sequence * 43391, candidates.Length)], "Drawn by lot from eligible citizens.");
            case SuccessionMode.Examination:
                return (candidates.MaxBy(c => c.Happiness * 0.30f + c.Wealth * 0.35f + c.Age * 0.44f +
                    (c.Workplace != 0 ? 10 : 0))!, "Earned the highest merit examination score.");
            case SuccessionMode.TeamBoard:
                return (candidates.MaxBy(c => c.ServiceDays + c.Experience * 1.4f + c.Happiness * 0.3f)!,
                    "Appointed by the team board for experience and standing.");
            case SuccessionMode.SupporterBallot:
                return NationalBallot(nation, candidates.OrderByDescending(c => c.Happiness + c.ServiceDays * 0.35f).Take(6),
                    citizens, "Supporter election.");
            case SuccessionMode.Champion:
                return (candidates.OrderByDescending(c => c.Experience).ThenByDescending(c => c.ServiceDays)
                    .ThenByDescending(c => c.Happiness).ThenBy(c => c.Id).First(),
                    "Selected for experience, then service and public standing.");
            case SuccessionMode.FacultyBallot:
            case SuccessionMode.GrowerBallot:
            case SuccessionMode.CraftBallot:
                var members = citizens.Where(c => SectorMember(c, mode)).ToArray();
                var nominees = SectorElectorate(candidates, c => SectorMember(c, mode));
                return NationalBallot(nation, nominees.OrderByDescending(c => c.Happiness).ThenBy(c => c.Id).Take(6),
                    members.Length == 0 ? citizens : members,
                    members.Length == 0 ? "Founding assembly." : SectorBallotName(mode) + ".");
            case SuccessionMode.KitchenSeniority:
                return (candidates.OrderByDescending(c => LeadershipWorkplace(c) is
                    BuildingKind.Farmhouse or BuildingKind.Farm or BuildingKind.Pasture or BuildingKind.Windmill)
                    .ThenByDescending(c => c.Age).First(), "Selected by seniority, with priority for food workers.");
            case SuccessionMode.CorporateBoard:
                if(nation.Seat.Number==66 && nation.Seat.Read("licences")>0)
                {
                    var owners=CorporateVoters(nation);
                    if(owners.Count>0)
                    {
                        var slate=owners.Where(c=>c.Id!=previous?.Citizen).Take(6).ToArray();
                        return NationalBallot(nation,slate.Length>0?slate:candidates.Take(5),owners,"Essential industry board.");
                    }
                }
                return (candidates.OrderByDescending(c => LeadershipWorkplace(c) is
                    BuildingKind.Toolworks or BuildingKind.Foundry or BuildingKind.FreightStation or BuildingKind.Warehouse or
                    BuildingKind.Quarry or BuildingKind.IronMine)
                    .ThenByDescending(c => c.Wealth).First(), "Appointed by the board, with priority for industrial and logistics staff.");
            case SuccessionMode.ShopkeeperBallot:
                return NationalBallot(nation, candidates.OrderByDescending(IsShopkeeper).ThenByDescending(c => c.Wealth).Take(5),
                    SectorElectorate(citizens, IsShopkeeper), citizens.Any(IsShopkeeper) ? "Retail guild." : "Founding assembly.");
            case SuccessionMode.CrewBallot:
                return NationalBallot(nation, candidates.OrderByDescending(IsCrewMember).ThenByDescending(c => c.ServiceDays + c.Experience).Take(5),
                    SectorElectorate(citizens, IsCrewMember), citizens.Any(IsCrewMember) ? "Port and military crews." : "Founding assembly.");
            default:
                return (candidates.MaxBy(c => c.Age + c.Happiness * 0.4f)!, "Appointed by the founding charter council.");
        }
    }

    private BuildingKind? LeadershipWorkplace(Citizen citizen) =>
        State.Buildings.TryGetValue(citizen.Workplace, out var job) && job.Complete ? job.Kind : null;

    private static bool UsesLocalBallots(SuccessionMode mode) => mode is SuccessionMode.PopularVote or
        SuccessionMode.Parliament or SuccessionMode.GuildBallot or SuccessionMode.FacultyBallot or
        SuccessionMode.GrowerBallot or SuccessionMode.CraftBallot;

    private bool SectorMember(Citizen person, SuccessionMode mode) => mode switch
    {
        SuccessionMode.FacultyBallot => LeadershipWorkplace(person) is BuildingKind.ResearchInstitute or
            BuildingKind.University or BuildingKind.School,
        SuccessionMode.GrowerBallot => LeadershipWorkplace(person) is BuildingKind.Farm or BuildingKind.Farmhouse or
            BuildingKind.Pasture or BuildingKind.Windmill || person.GatherTarget?.Resource == Resource.Food,
        SuccessionMode.CraftBallot => LeadershipWorkplace(person) is BuildingKind.Toolworks or BuildingKind.Foundry or
            BuildingKind.TextileMill or BuildingKind.Shipyard or BuildingKind.CharcoalKiln ||
            person.Activity == Activity.Building,
        _ => false
    };

    private static string SectorBallotName(SuccessionMode mode) => mode switch
    {
        SuccessionMode.FacultyBallot => "Teachers and researchers vote",
        SuccessionMode.GrowerBallot => "Food workers vote",
        SuccessionMode.CraftBallot => "Builders and artisans vote",
        _ => throw new ArgumentOutOfRangeException(nameof(mode))
    };

    private bool IsShopkeeper(Citizen citizen) =>
        LeadershipWorkplace(citizen) is BuildingKind.Marketplace or BuildingKind.Warehouse or BuildingKind.TextileMill;

    private bool IsCrewMember(Citizen citizen) =>
        citizen.Embarked != 0 || citizen.Unit is not null || LeadershipWorkplace(citizen) is BuildingKind.Dock or BuildingKind.Shipyard;

    private static IEnumerable<Citizen> SectorElectorate(IEnumerable<Citizen> citizens, Func<Citizen, bool> qualified)
    {
        var members = citizens.Where(qualified).ToArray();
        return members.Length == 0 ? citizens : members;
    }

    private static Citizen Ballot(IEnumerable<Citizen> nominees, IEnumerable<Citizen> electorate)
    {
        var candidates = nominees.ToArray();
        var votes = candidates.ToDictionary(c => c.Id, _ => 0);
        foreach (var voter in electorate)
        {
            var favourite = candidates.MaxBy(c => BallotAffinity(voter, c))!;
            votes[favourite.Id]++;
        }
        return candidates.MaxBy(c => votes[c.Id])!;
    }

    public static string SuccessionSummary(GovernmentRule government)
    {
        string method = government.Succession switch
        {
            SuccessionMode.Hereditary => "Children, descendants, nearest relatives, then the eldest eligible citizen",
            SuccessionMode.GuildBallot => "Trade guild ballot", SuccessionMode.PopularVote => "Adult citizen election",
            SuccessionMode.Officers => "Officer council", SuccessionMode.ClanRotation => "Rotation among clan elders",
            SuccessionMode.Parliament => "Vote by household delegates", SuccessionMode.Synod => "Synod of elders",
            SuccessionMode.Patricians => "Selection from the wealthiest property holders",
            SuccessionMode.Sortition => "Random draw from eligible citizens",
            SuccessionMode.Examination => "Merit examination",
            SuccessionMode.TeamBoard => "Team board appointment",
            SuccessionMode.SupporterBallot => "Supporter election",
            SuccessionMode.KitchenSeniority => "Seniority among food workers",
            SuccessionMode.CorporateBoard => "Company board appointment",
            SuccessionMode.ShopkeeperBallot => "Retail guild ballot",
            SuccessionMode.CrewBallot => "Port and military crew ballot",
            SuccessionMode.Champion => "Highest experience, then service and happiness",
            SuccessionMode.FacultyBallot or SuccessionMode.CraftBallot or SuccessionMode.GrowerBallot =>
                SectorBallotName(government.Succession),
            _ => "Appointment by the charter council"
        };
        return government.TermDays > 0 ? $"{method} · {government.TermDays}-day term" : $"{method} · lifetime appointment";
    }
}
