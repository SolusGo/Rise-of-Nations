namespace Sovereign.Core;

public enum ReportSubject { Forces, Ports, Research, Unrest, Supplies }
public enum MissionStage { Travelling, Observing, Returning, Delivered, Detected, Lost, Recalled }

public sealed record IntelligenceReport(ReportSubject Subject, int Target, int ObservedDay, float Lower, float Upper, float Confidence, string Area);

public sealed class IntelligenceMission
{
    public int Id { get; set; }
    public int Nation { get; set; }
    public int Target { get; set; }
    public int Agent { get; set; }
    public int Site { get; set; }
    public Point Objective { get; set; }
    public Point ReturnTo { get; set; }
    public ReportSubject Subject { get; set; }
    public MissionStage Stage { get; set; }
    public MissionStage ReturnOutcome { get; set; } = MissionStage.Delivered;
    public int ReadyDay { get; set; }
    public IntelligenceReport? Report { get; set; }
}

public sealed partial class Simulation
{
    public const float IntelligenceCost = 7;
    public const int ReportLifetime = 8;
    public const int CounterWatchCost = 6;

    public string? FundCounterWatch(int nation)
    {
        if (!HasDiplomacy || nation < 0 || nation >= State.Nations.Count) return "Diplomacy is disabled";
        var country = State.Nations[nation];
        if (country.CounterWatchUntil > Day) return "The watch is already funded";
        if (country.Amount(Resource.Gold) < CounterWatchCost) return "The treasury needs six gold";
        if (!State.Buildings.Values.Any(site => site.Nation == nation && site.Complete && site.Health > 0 &&
                site.Kind is BuildingKind.Watchtower or BuildingKind.CivicOffice && OnDuty(site)))
            return "Staff a watchtower or civic office before organising a watch";
        country.Spend(Resource.Gold, CounterWatchCost);
        country.CounterWatchUntil = Day + ReportLifetime;
        return null;
    }

    public string? SendIntelligenceMission(int nation, int target, int agent, ReportSubject subject)
    {
        if (!HasDiplomacy || !ValidParties(nation, target) || !KnowsNation(nation, target) || MayFight(nation, target) ||
            !Enum.IsDefined(subject))
            return "The mission needs a known nation at peace";
        if (!State.Citizens.TryGetValue(agent, out var citizen) || !CanOrder(citizen, nation) || citizen.Cargo > .001f)
            return "Select an available adult worker with no cargo";
        if (State.Nations[nation].Amount(Resource.Gold) < IntelligenceCost)
            return "The treasury cannot fund the mission";
        var sites = KnownForeignStructures(nation).Where(site => site.Nation == target && site.Complete)
            .OrderByDescending(site => subject switch
            {
                ReportSubject.Ports => IsPort(site.Kind),
                ReportSubject.Research => site.Kind is BuildingKind.School or BuildingKind.University or BuildingKind.ResearchInstitute,
                ReportSubject.Supplies => site.Kind is BuildingKind.Warehouse or BuildingKind.IronMine or BuildingKind.Farmhouse,
                ReportSubject.Forces => site.Kind is BuildingKind.Watchtower or BuildingKind.Barracks,
                _ => site.Kind is BuildingKind.TownHall or BuildingKind.CivicOffice or BuildingKind.MeetingHouse
            }).ThenBy(site => site.Position.DistanceTo(citizen.Position)).ThenBy(site => site.Id).Take(4);
        foreach (var site in sites)
        {
            Point observation = AccessiblePoint(nation, site.Position, 8, citizen.Position);
            var route = TravelRoute(citizen.Position, observation, nation);
            if (route.Count == 0) continue;
            var task = new IntelligenceMission { Id = State.NextMissionId++, Nation = nation, Target = target, Agent = agent,
                Site = site.Id, Objective = observation, ReturnTo = citizen.Position, Subject = subject, Stage = MissionStage.Travelling };
            Release(citizen);
            citizen.WorkOrder = WorkerOrder.Automatic;
            citizen.Reserved = true;
            citizen.AgentMission = task.Id;
            FollowRoute(citizen, observation, route);
            State.Nations[nation].Spend(Resource.Gold, IntelligenceCost);
            State.Missions.Add(task.Id, task);
            Record(HistoricalEventKind.Intelligence, nation, agent, citizen.PersonalName, citizen.Position,
                $"Departed to investigate {subject.ToString().ToLowerInvariant()}", task.Id);
            return null;
        }
        return "No verified land route to a known observation site";
    }

    public bool RecallIntelligenceMission(int nation, int id)
    {
        if (!State.Missions.TryGetValue(id, out var mission) || mission.Nation != nation ||
            mission.Stage is not (MissionStage.Travelling or MissionStage.Observing)) return false;
        ReturnAgent(mission, MissionStage.Recalled);
        return true;
    }

    private void AdvanceIntelligenceMissions()
    {
        foreach (var mission in State.Missions.Values)
        {
            if (mission.Stage is not (MissionStage.Travelling or MissionStage.Observing or MissionStage.Returning)) continue;
            if (!State.Citizens.TryGetValue(mission.Agent, out var agent) || agent.Health <= 0 || agent.Nation != mission.Nation)
            {
                mission.Stage = MissionStage.Lost;
                mission.Report = null;
                if (agent is not null && agent.AgentMission == mission.Id)
                {
                    agent.AgentMission = 0;
                    agent.Reserved = false;
                }
                Tell(mission.Nation, "An intelligence mission lost contact with its agent.");
                continue;
            }
            if (mission.Stage is MissionStage.Travelling or MissionStage.Observing && MayFight(mission.Nation, mission.Target))
                ReturnAgent(mission, MissionStage.Recalled);
            switch (mission.Stage)
            {
                case MissionStage.Travelling when agent.Position.DistanceTo(mission.Objective) < 1.3f:
                    mission.Stage = MissionStage.Observing;
                    mission.ReadyDay = Day + 2;
                    break;
                case MissionStage.Travelling when !agent.Moving:
                    if (!Travel(agent, mission.Objective) && agent.RouteFailures >= 3) ReturnAgent(mission, MissionStage.Recalled);
                    break;
                case MissionStage.Observing when Day >= mission.ReadyDay:
                    ObserveMission(mission, agent);
                    break;
                case MissionStage.Returning when agent.Position.DistanceTo(mission.ReturnTo) < 1.3f:
                    mission.Stage = mission.ReturnOutcome;
                    if(HasAges&&mission.Stage==MissionStage.Delivered&&mission.Subject==ReportSubject.Research)
                        ExchangeLead(mission.Nation,mission.Target,"Intelligence",.18f);
                    agent.Reserved = false;
                    agent.AgentMission = 0;
                    Record(HistoricalEventKind.Intelligence, mission.Nation, agent.Id, agent.PersonalName,
                        agent.Position, mission.Stage == MissionStage.Delivered ? $"Delivered a report on {mission.Subject.ToString().ToLowerInvariant()}" :
                        $"Returned after mission {mission.Stage.ToString().ToLowerInvariant()}", mission.Id);
                    break;
                case MissionStage.Returning when !agent.Moving:
                    Travel(agent, mission.ReturnTo);
                    break;
            }
        }
    }

    private void ObserveMission(IntelligenceMission mission, Citizen agent)
    {
        var local = _people.Around(mission.Objective, 28).Where(person => person.Nation == mission.Target &&
            person.Health > 0 && person.Position.DistanceTo(mission.Objective) <= 28).ToArray();
        var sites = _sites.Around(mission.Objective, 28).Where(site => site.Nation == mission.Target &&
            site.Health > 0 && site.Complete && site.Position.DistanceTo(mission.Objective) <= 28).ToArray();
        if (State.Nations[mission.Target].AbsorbedBy is not null ||
            !State.Buildings.TryGetValue(mission.Site, out var observed) || observed.Nation != mission.Target || observed.Health <= 0)
        {
            ReturnAgent(mission, MissionStage.Recalled);
            return;
        }
        int patrols = local.Count(person => person.Unit is not null && person.Embarked == 0);
        int towers = sites.Count(site => site.Kind == BuildingKind.Watchtower && OnDuty(site));
        var host = State.Nations[mission.Target];
        bool watch = host.CounterWatchUntil > Day && (towers > 0 ||
            sites.Any(site => site.Kind == BuildingKind.CivicOffice && OnDuty(site)));
        int risk = Math.Min(90, 10 + patrols * 4 + towers * 11 + (watch ? 30 : 0));
        if (RandomInt(unchecked(1297292791 + mission.Id * 11057 + mission.ReadyDay * 571), 100) < risk)
        {
            ChangeRelation(mission.Target, mission.Nation, -12, 14, "Detected an intelligence agent");
            if (host.Computer && host.Amount(Resource.Gold) >= Rules.Conflict.GoldReserve + CounterWatchCost &&
                !FoodPressure(host, Population(host.Id))) FundCounterWatch(host.Id);
            RecordDiplomacy(mission.Target, mission.Nation, mission.Id, "A foreign intelligence agent was detected");
            ReturnAgent(mission, MissionStage.Detected);
            return;
        }
        float measured = mission.Subject switch
        {
            ReportSubject.Forces => patrols,
            ReportSubject.Ports => sites.Count(site => IsPort(site.Kind)),
            ReportSubject.Research => sites.Any(site => site.Kind is BuildingKind.School or BuildingKind.University or BuildingKind.ResearchInstitute) &&
                State.Nations[mission.Target].Research.Queue.Count > 0 ? 1 : 0,
            ReportSubject.Unrest => State.Settlements.Values.Count(town => town.Nation == mission.Target &&
                town.Center.DistanceTo(mission.Objective) < 28 && town.Labour.Stage is LabourStage.Petition or LabourStage.Strike),
            _ => sites.Count(site => site.Kind is BuildingKind.Warehouse or BuildingKind.Farmhouse or BuildingKind.FreightStation)
        };
        float spread = Math.Max(1, MathF.Ceiling(measured * .25f));
        string area = Rules.Buildings[observed.Kind].Name;
        mission.Report = new IntelligenceReport(mission.Subject, mission.Target, Day, Math.Max(0, measured - spread),
            measured + spread, Math.Clamp(.78f - risk * .005f, .35f, .75f), area);
        ReturnAgent(mission, MissionStage.Delivered);
    }

    private void ReturnAgent(IntelligenceMission mission, MissionStage outcome)
    {
        mission.Stage = MissionStage.Returning;
        mission.ReturnOutcome = outcome;
        if (State.Citizens.TryGetValue(mission.Agent, out var agent))
        {
            agent.Path.Clear();
            agent.Waypoint = 0;
            Travel(agent, mission.ReturnTo);
        }
    }

    public IntelligenceReport? CurrentMilitaryReport(int viewer, int target)
    {
        var reports = State.Missions.Values.Where(mission => mission.Nation == viewer && mission.Target == target &&
                mission.Stage == MissionStage.Delivered && mission.Report is { Subject: ReportSubject.Forces } report &&
                report.Target == target && report.ObservedDay <= Day && Day - report.ObservedDay <= ReportLifetime)
            .OrderByDescending(mission => mission.Report!.ObservedDay).ThenByDescending(mission => mission.Id).ToArray();
        if (reports.Length == 0) return null;
        var latest = reports[0].Report!;
        float confidence = latest.Confidence * (1 - (Day - latest.ObservedDay) * .055f);
        // Compare only observations of the same district. A returning older agent
        // cannot overwrite fresher intelligence or certify a new deployment.
        var other = reports.Skip(1).FirstOrDefault(mission => mission.Site == reports[0].Site &&
            latest.ObservedDay - mission.Report!.ObservedDay <= 2 &&
            (mission.Report.Lower > latest.Upper || mission.Report.Upper < latest.Lower))?.Report;
        if (other is null) return latest with { Confidence = confidence };
        return latest with { Confidence = confidence * .65f, Lower = Math.Min(latest.Lower, other.Lower),
            Upper = Math.Max(latest.Upper, other.Upper), Area = $"{latest.Area} · conflicting reports" };
    }
}
