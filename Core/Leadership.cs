namespace Sovereign.Core;

public enum SuccessionMode
{
    Appointment, Hereditary, GuildBallot, PopularVote, Officers, ClanRotation, Parliament, Synod, Patricians,
    Sortition, Examination, TeamBoard, SupporterBallot, KitchenSeniority, CorporateBoard, ShopkeeperBallot, CrewBallot
}

public sealed record Office(int Citizen, string Name, int SinceDay, int NextDay, int Sequence, string Reason);

public sealed partial class Simulation
{
    public void ReviewLeadership()
    {
        foreach (var nation in State.Nations)
        {
            var office = nation.Leader;
            bool stillServing = office is not null && State.Citizens.TryGetValue(office.Citizen, out var current) && current.Health > 0;
            if (stillServing && (office!.NextDay == 0 || Day < office.NextDay))
                continue;
            var citizens = State.Citizens.Values.Where(c => c.Nation == nation.Id && c.Health > 0 && c.Adult).ToArray();
            if (citizens.Length == 0)
            {
                nation.Leader = null;
                continue;
            }
            var government = Policy(nation.Id).Government;
            var candidates = citizens.Where(c => c.Id != office?.Citizen).ToArray();
            if (candidates.Length == 0) candidates = citizens;
            int sequence = (office?.Sequence ?? 0) + 1;
            var (elect, reason) = ChooseLeader(nation, government.Succession, office, sequence, candidates, citizens);
            nation.Leader = new Office(elect.Id, elect.PersonalName, Day, government.TermDays > 0 ? Day + government.TermDays : 0, sequence, reason);
            Record(HistoricalEventKind.Office, nation.Id, elect.Id, elect.PersonalName, elect.Position, reason, office?.Citizen ?? 0);
            if (office is not null) Tell(nation.Id, $"{elect.PersonalName} takes office as {government.LeaderTitle}.");
        }
    }

    private (Citizen, string) ChooseLeader(Nation nation, SuccessionMode mode, Office? previous, int sequence,
        Citizen[] candidates, Citizen[] citizens)
    {
        switch (mode)
        {
            case SuccessionMode.Hereditary:
                var heir = candidates.Where(c => c.Parent == previous?.Citizen)
                    .OrderByDescending(c => c.Age).FirstOrDefault();
                if (heir is not null) return (heir, "Succeeded as the eldest eligible child.");
                var relative = candidates.Where(c => previous is not null && c.Family == previous.Name.Split(' ').ElementAtOrDefault(1))
                    .OrderByDescending(c => c.Age).FirstOrDefault();
                return relative is null
                    ? (candidates.MaxBy(c => c.Age)!, previous is null ? "Installed as founding sovereign." : "Recognised as a new dynasty.")
                    : (relative, "Succeeded from the ruling house.");
            case SuccessionMode.GuildBallot:
                return (Ballot(candidates.OrderByDescending(c => c.Wealth).Take(5), citizens.Where(c => c.Workplace != 0 || c.Wealth > 3)),
                    "Elected by the trade guilds.");
            case SuccessionMode.PopularVote:
                return (Ballot(candidates.OrderByDescending(c => c.Happiness).Take(6), citizens), "Elected by the adult citizenry.");
            case SuccessionMode.Parliament:
                var delegates = citizens.GroupBy(c => c.Household).Select(house => house.MaxBy(c => c.Happiness)!);
                return (Ballot(candidates.OrderByDescending(c => c.Happiness + c.Age * 0.3f).Take(6), delegates),
                    "Elected by household delegates.");
            case SuccessionMode.Officers:
                return (candidates.OrderByDescending(c => c.Unit != null).ThenByDescending(c => c.ServiceDays).ThenByDescending(c => c.Age).First(),
                    candidates.Any(c => c.Unit != null) ? "Elevated by the officer corps." : "Appointed by the provisional command council.");
            case SuccessionMode.ClanRotation:
                var clans = candidates.GroupBy(c => c.Family).OrderBy(g => g.Key, StringComparer.Ordinal).ToArray();
                int previousClan = previous is null ? -1 : Array.FindIndex(clans, g => g.Key == previous.Name.Split(' ').ElementAtOrDefault(1));
                var next = clans[(previousClan + 1) % clans.Length];
                return (next.MaxBy(c => c.Age)!, $"The speakership rotated to House {next.Key}.");
            case SuccessionMode.Synod:
                return (candidates.OrderByDescending(c => c.Age * 1.5f + c.Happiness * 0.35f).First(), "Selected by the synod of elders.");
            case SuccessionMode.Patricians:
                return (candidates.MaxBy(c => c.Wealth)!, "Selected from the wealthiest eligible property holders.");
            case SuccessionMode.Sortition:
                return (candidates[RandomInt(nation.Id * 1337 + sequence * 43391, candidates.Length)], "Drawn by lot from eligible citizens.");
            case SuccessionMode.Examination:
                return (candidates.MaxBy(c => c.Happiness * 0.30f + c.Wealth * 0.35f + c.Age * 0.44f +
                    (c.Workplace != 0 ? 10 : 0))!, "Earned the highest merit examination score.");
            case SuccessionMode.TeamBoard:
                return (candidates.MaxBy(c => c.ServiceDays + c.Experience * 1.4f + c.Happiness * 0.3f)!,
                    "Appointed by the team board for experience and standing.");
            case SuccessionMode.SupporterBallot:
                return (Ballot(candidates.OrderByDescending(c => c.Happiness + c.ServiceDays * 0.35f).Take(6), citizens),
                    "Elected by the supporters.");
            case SuccessionMode.KitchenSeniority:
                return (candidates.OrderByDescending(c => LeadershipWorkplace(c) is
                    BuildingKind.Farmhouse or BuildingKind.Farm or BuildingKind.Pasture or BuildingKind.Windmill)
                    .ThenByDescending(c => c.Age).First(), "Selected by seniority, with priority for food workers.");
            case SuccessionMode.CorporateBoard:
                return (candidates.OrderByDescending(c => LeadershipWorkplace(c) is
                    BuildingKind.Toolworks or BuildingKind.Foundry or BuildingKind.FreightStation or BuildingKind.Warehouse or
                    BuildingKind.Quarry or BuildingKind.IronMine)
                    .ThenByDescending(c => c.Wealth).First(), "Appointed by the board, with priority for industrial and logistics staff.");
            case SuccessionMode.ShopkeeperBallot:
                return (Ballot(candidates.OrderByDescending(IsShopkeeper).ThenByDescending(c => c.Wealth).Take(5),
                    SectorElectorate(citizens, IsShopkeeper)), "Elected by the retail guild or its founding assembly.");
            case SuccessionMode.CrewBallot:
                return (Ballot(candidates.OrderByDescending(IsCrewMember).ThenByDescending(c => c.ServiceDays + c.Experience).Take(5),
                    SectorElectorate(citizens, IsCrewMember)), "Elected by the port and military crews or their founding assembly.");
            default:
                return (candidates.MaxBy(c => c.Age + c.Happiness * 0.4f)!, "Appointed by the founding charter council.");
        }
    }

    private BuildingKind? LeadershipWorkplace(Citizen citizen) =>
        State.Buildings.TryGetValue(citizen.Workplace, out var job) && job.Complete ? job.Kind : null;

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
            var favourite = candidates.MaxBy(c => c.Happiness * 0.3f - Math.Abs(voter.Age - c.Age) * 0.65f -
                Math.Abs(voter.Wealth - c.Wealth) * 0.5f + (voter.Family == c.Family ? 4 : 0))!;
            votes[favourite.Id]++;
        }
        return candidates.MaxBy(c => votes[c.Id])!;
    }

    public static string SuccessionSummary(GovernmentRule government)
    {
        string method = government.Succession switch
        {
            SuccessionMode.Hereditary => "Eldest eligible child, then the ruling house",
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
            _ => "Appointment by the charter council"
        };
        return government.TermDays > 0 ? $"{method} · {government.TermDays}-day term" : $"{method} · lifetime appointment";
    }
}
