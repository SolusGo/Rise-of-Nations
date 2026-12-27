namespace Sovereign.Core;

public sealed partial class Simulation
{
    // A later defensive pact can enable relief of an occupied partner.
    // Seeing an army elsewhere or hearing about a war is insufficient.
    private bool ReliefVisible(int viewer, War war, Settlement town) =>
        war.Ended == null && war.Defender == town.Nation && town.AbandonedDay == null &&
        KnowsNation(viewer, war.Defender) && KnowsNation(viewer, war.Declarer) &&
        VisibilityAt(viewer, town.Center) == Sight.Visible && Occupant(town) == war.Declarer &&
        State.Citizens.Values.Any(p => p.Nation == war.Declarer && ArmedPatrol(p) &&
            p.Position.DistanceTo(town.Center) <= ControlRadius && CanSeeCitizen(viewer, p));

    private bool EligibleRelief(int viewer, War war) =>
        war.Ended == null && !war.Defenders.Contains(viewer) && !war.Attackers.Contains(viewer) &&
        war.Withdrawals?.ContainsKey(viewer) != true && !MayFight(viewer, war.Declarer) &&
        CanAnswerDefence(war.Declarer, war.Defender, viewer) && !WarPacts(viewer, war.Declarer).Any() &&
        ActiveAgreements(viewer, war.Defender).Any(t => t.Kind is TreatyKind.DefensiveAlliance or TreatyKind.Federation);

    public IEnumerable<(War War, Settlement Town)> ReliefCalls(int viewer, int partner)
    {
        if (!HasDiplomacy || !ValidParties(viewer, partner) || !KnowsNation(viewer, partner)) yield break;
        foreach (var war in State.Wars.Values)
        {
            if (war.Defender != partner || !EligibleRelief(viewer, war)) continue;
            foreach (var town in State.Settlements.Values)
                if (ReliefVisible(viewer, war, town)) yield return (war, town);
        }
    }

    // No new front is created. The principals keep their original war,
    // accounts and exclusive authority to sign away land or end hostilities.
    public string? JoinRelief(int helper, int warId, int townId)
    {
        if (!HasDiplomacy || !State.Wars.TryGetValue(warId, out var war) ||
            !ValidParties(helper, war.Defender) || !EligibleRelief(helper, war) ||
            !State.Settlements.TryGetValue(townId, out var town) || !ReliefVisible(helper, war, town))
            return "The occupation or your authority to intervene could not be confirmed.";
        (war.Accounts ??= [])[helper] = OpenWarAccount(helper);
        war.Defenders.Add(helper);
        foreach (var treaty in ActiveAgreements(war.Declarer, helper).ToArray()) treaty.Ended = Day;
        State.RoadRevision++;
        if (HasReconnaissance)
            foreach (int party in war.Attackers.Concat(war.Defenders))
                if (party != helper)
                {
                    State.Nations[party].Intel.Nations.Add(helper);
                    State.Nations[helper].Intel.Nations.Add(party);
                }
        ChangeRelation(war.Defender, helper, 12, -4, "Came to the aid of an occupied town");
        ChangeRelation(war.Declarer, helper, -8, 10, "Joined the defence of an occupied town");
        CoalitionNotice(war, $"War #{war.Id} · {State.Nations[helper].Name} joined the defence of {town.Name}.");
        return null;
    }

    public int[] OccupationGuards(int nation, int sender)
    {
        if (!ValidParties(nation, sender) ||
            State.Nations[sender].Demand is not { Purpose: DemandPurpose.LiftOccupation } demand ||
            demand.Target != nation || !State.Wars.TryGetValue(demand.ReliefWar, out var war) || war.Ended != null ||
            !State.Settlements.TryGetValue(demand.PressuredTown, out var town) ||
            war.Declarer != nation || war.Defender != town.Nation || Occupant(town) != nation) return [];
        return State.Citizens.Values.Where(p => p.Nation == nation && ArmedPatrol(p) &&
            p.Position.DistanceTo(town.Center) <= ControlRadius).Select(p => p.Id).ToArray();
    }

    public int WithdrawOccupationGuards(int nation, int sender)
    {
        var guards = OccupationGuards(nation, sender);
        if (guards.Length == 0) return 0;
        var country = State.Nations[nation];
        return Retreat(nation, guards.Where(id => State.Citizens[id] is { Order: Order.Hold } p &&
            FreeDefender(p, country) && country.Operation?.Participants?.Contains(id) != true));
    }

    private bool ReviewAlliedRelief(Nation nation, BorderDemand? pending, ILookup<int, Citizen> troops,
        Func<Citizen, float> strength, float food, float gold)
    {
        int id = nation.Id;
        var dispute = State.Wars.Values.Where(w => (pending == null || w.Id == pending.ReliefWar) &&
                EligibleRelief(id, w))
            .SelectMany(w => State.Settlements.Values.Where(t => (pending == null || t.Id == pending.PressuredTown) &&
                ReliefVisible(id, w, t)).Select(t => (War: w, Town: t)))
            .OrderByDescending(p => p.Town.Capital).ThenBy(p => p.Town.Center.DistanceTo(nation.Capital))
            .ThenBy(p => p.War.Id).ThenBy(p => p.Town.Id).FirstOrDefault();
        if (dispute.War == null)
        {
            if (pending == null) return false;
            nation.Demand = null;
            RecordDiplomacy(id, pending.Target, pending.ReliefWar, "Relief warning lifted. The occupation or defensive mandate no longer applies.");
            _conflictAssessments[id] = new(null, null, 0, 0, food, gold, "No longer a confirmed occupation of an ally");
            return true;
        }
        var (war, town) = dispute;
        int target = war.Declarer;
        var rules = Rules.Conflict;
        float opposition = troops[target].Where(p => CanSeeCitizen(id, p)).Sum(strength);
        if (CurrentMilitaryReport(id, target) is { } report)
            opposition = Math.Max(opposition, report.Upper * report.Confidence);
        Point goal = AccessiblePoint(id, town.Center, 8, town.Center);
        var route = TravelRoute(nation.Capital, goal, id);
        float distance = route.Count == 0 ? float.PositiveInfinity : TravelCost(nation.Capital, route);
        float journey = distance / (Rules.WalkingSpeed * Rules.SecondsPerDay);
        var available = troops[id].Where(p => FreeDefender(p, nation) && p.Health >= Rules.Units[p.Unit!.Value].Health * .65f &&
                p.Fatigue < 60 && p.UnpaidServiceDays == 0 && (!UsesFieldRations(p) || FieldDays(p) >= journey + 1) &&
                p.Position.DistanceTo(nation.Capital) < 35 && TravelRoute(p.Position, goal, id).Count > 0)
            .OrderByDescending(strength).ThenBy(p => p.Id).ToArray();
        var guards = available.Take(Math.Clamp(available.Length - 2, 0, 8)).ToArray();
        float own = guards.Sum(strength);
        float wages = Rules.DailyWage * Math.Min(8, Population(id)) + (journey + 2) * guards.Sum(p => Rules.Units[p.Unit!.Value].Upkeep);
        string evidence = $"Visible occupation of {town.Name}. {guards.Length} available, two retained at home. " +
            $"Travel {journey:0.#} days, projected pay {wages:0.#} gold. Negotiation avoids dispatch.";
        bool Assess(string reason, bool cancel = false)
        {
            _conflictAssessments[id] = new(target, null, own, opposition, food, gold, reason, evidence);
            if (cancel && pending != null)
            {
                nation.Demand = null;
                RecordDiplomacy(id, target, war.Id, "The intervention warning was withdrawn.");
            }
            return true;
        }
        if (nation.Administration.Paused || nation.Operation != null || nation.Raid != null ||
            State.Wars.Values.Any(w => w.Ended == null && (w.Attackers.Contains(id) || w.Defenders.Contains(id))) ||
            route.Count == 0 || distance > rules.MineRange || Demilitarised(id, goal) ||
            food < rules.FoodReserveDays + journey || gold < rules.GoldReserve + wages || nation.MealCoverage < .98f ||
            guards.Length < 3 || own < Math.Max(3, opposition * rules.MarshalRatio))
            return Assess("Home defence, supply or route prevents relief", true);
        // A mediator may not read private peace negotiations of third parties.
        // Only its own organisation's motions can postpone the warning.
        foreach (var body in State.Organisations.Values.Where(b => !b.Dissolved && b.Members.Contains(id)))
        {
            var item = body.Motions.Values.LastOrDefault(m => m.MediationWar == war.Id);
            if (item != null && (item.ResolvedDay == null || OpenMediation(body, item)))
                return Assess("Awaiting mediation of the occupation", true);
            if (pending == null && item == null &&
                SubmitOrganisationMotion(id, body.Id, OrganisationProposal.Mediate, target, war.Id) != null)
                return Assess("Asked the assembly to mediate before intervening");
        }
        if (pending == null)
        {
            var reason = $"Withdraw from {town.Name} or face intervention in defence of {State.Nations[war.Defender].Name}";
            nation.Demand = new(target, 0, Day, Day + rules.DemandDays, reason, DemandPurpose.LiftOccupation)
                { ReliefWar = war.Id, PressuredTown = town.Id };
            RecordDiplomacy(id, target, war.Id, $"{reason}. Demand expires on day {nation.Demand.Deadline}.");
            if (State.Nations[target].Computer && !State.Nations[target].Administration.Paused &&
                Attitude(target, id).Grievance < 18 && own > opposition * 2)
                WithdrawOccupationGuards(target, id);
            return Assess("Requested withdrawal before allied relief");
        }
        if (Day < pending.Deadline) return Assess("Waiting for the occupation to end");
        nation.Demand = null;
        if (JoinRelief(id, war.Id, town.Id) is string error) return Assess(error);
        int[] members = guards.Select(p => p.Id).ToArray();
        Command(id, members, Order.AttackMove, goal, Formation.Column);
        nation.Operation = new CampaignOperation(town.Id, goal, Day, Day + rules.DemandDays + 2, own / Math.Max(1, opposition),
            $"Relieve {town.Name}") { Participants = members, ReliefWar = war.Id };
        return Assess("Joined the original defence to lift the occupation");
    }

    private void EndReliefMission(Nation nation, CampaignOperation mission)
    {
        nation.Operation = null;
        if (!nation.Computer || mission.Participants is null) return;
        Retreat(nation.Id, mission.Participants.Where(id => State.Citizens.TryGetValue(id, out var p) &&
            p.Nation == nation.Id && p.Health > 0 && !p.ManualMilitaryOrder && !p.ReturningToSafety && p.Orders.Count == 0));
    }

    private void ReviewReliefMission(Nation nation, CampaignOperation mission)
    {
        if (State.Wars.TryGetValue(mission.ReliefWar, out var war) && war.Ended == null &&
            war.Defenders.Contains(nation.Id) && Day < mission.ReviewDay && nation.MealCoverage >= .98f &&
            State.Settlements.TryGetValue(mission.Target, out var town) && ReliefVisible(nation.Id, war, town)) return;
        EndReliefMission(nation, mission);
        nation.PlanningNote = "Recalled the relief column after reviewing occupation, supply and time in the field";
    }
}
