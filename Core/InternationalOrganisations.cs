namespace Sovereign.Core;

public enum OrganisationKind { RegionalLeague, InternationalCongress }
public enum OrganisationProposal { Admit, Relief, Corridor, Research, Mediate, Sanction, Defence }

public sealed class DiplomaticOrganization
{
    public int Id { get; set; }
    public int Founder { get; set; }
    public string Name { get; set; } = "";
    public OrganisationKind Kind { get; set; }
    public int NextSession { get; set; }
    public float Budget { get; set; }
    public bool Dissolved { get; set; }
    public SortedSet<int> Members { get; set; } = [];
    public SortedDictionary<int, OrganisationMotion> Motions { get; set; } = [];
    public SortedDictionary<int, int> Sanctions { get; set; } = [];
}

public sealed class OrganisationMotion
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool InvitationClosed { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int MediationWar { get; set; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public int MediationUntil { get; set; }
    public int Id { get; set; }
    public int Proposer { get; set; }
    public int Target { get; set; }
    public OrganisationProposal Proposal { get; set; }
    public SortedDictionary<int, bool> Votes { get; set; } = [];
    public int? ResolvedDay { get; set; }
    public bool Passed { get; set; }
    public string Result { get; set; } = "";
}

public sealed partial class Simulation
{
    public const float LeagueOpeningCost = 12;

    public bool HasOpenInvitation(int nation, DiplomaticOrganization body) =>
        !body.Dissolved && nation >= 0 && nation < State.Nations.Count && State.Nations[nation].AbsorbedBy is null &&
        !body.Members.Contains(nation) &&
        body.Sanctions.GetValueOrDefault(nation) <= Day &&
        body.Motions.Values.Any(m => m.Proposal == OrganisationProposal.Admit && m.Target == nation &&
            m.Passed && !m.InvitationClosed && body.Members.Contains(m.Proposer) && m.ResolvedDay > Day - 12);

    public int OrganisationChair(DiplomaticOrganization body) =>
        body.Members.Contains(body.Founder) ? body.Founder : body.Members.FirstOrDefault(-1);

    public DiplomaticOrganization? FoundOrganisation(int founder, OrganisationKind kind)
    {
        if (!HasDiplomacy || founder < 0 || founder >= State.Nations.Count || !Enum.IsDefined(kind) ||
            State.Nations[founder].Leader is null || State.Nations[founder].Amount(Resource.Gold) < LeagueOpeningCost ||
            State.Organisations.Values.Any(body => body.Kind == kind && !body.Dissolved &&
                (body.Founder == founder || kind == OrganisationKind.InternationalCongress))) return null;
        var nation = State.Nations[founder];
        var body = new DiplomaticOrganization
        {
            Id = State.NextOrganisationId++, Founder = founder, Kind = kind,
            Name = kind == OrganisationKind.InternationalCongress ? "International Congress" : $"{nation.Name} League",
            NextSession = Day + 6, Members = [founder], Budget = LeagueOpeningCost
        };
        nation.Spend(Resource.Gold, LeagueOpeningCost);
        State.Organisations.Add(body.Id, body);
        RecordOrganisation(body, founder, "Organisation founded and its opening budget paid");
        return body;
    }

    public bool FundOrganisation(int nation, int id, float amount)
    {
        if (!State.Organisations.TryGetValue(id, out var body) || body.Dissolved || !body.Members.Contains(nation) ||
            !float.IsFinite(amount) || amount is < 1 or > 30 || State.Nations[nation].Amount(Resource.Gold) < amount) return false;
        State.Nations[nation].Spend(Resource.Gold, amount);
        body.Budget += amount;
        return true;
    }

    public static int OtherPrincipal(War war, int target) => target == war.Declarer ? war.Defender : war.Declarer;

    public IEnumerable<War> MediationConflicts(int mediator, int target)
    {
        if (!HasDiplomacy || !ValidParties(mediator, target) || !KnowsNation(mediator, target)) yield break;
        foreach (var war in State.Wars.Values)
        {
            if (war.Ended is not null || war.Declarer != target && war.Defender != target) continue;
            int other = OtherPrincipal(war, target);
            if (mediator != other && (war.Attackers.Contains(mediator) || war.Defenders.Contains(mediator) ||
                MayFight(mediator, target) || MayFight(mediator, other) || !KnowsNation(mediator, other) ||
                !KnowsNation(target, mediator) || HasReconnaissance && !KnownHistory(mediator).Any(entry =>
                    entry.Kind == HistoricalEventKind.Diplomacy && entry.Subject == war.Id && entry.Day == war.Since))) continue;
            yield return war;
        }
    }

    private bool SupportsPeace(War war, int nation) =>
        TreatyWillingness(new TreatyOffer { Proposer = OtherPrincipal(war, nation), Receiver = nation,
            Kind = TreatyKind.WhitePeace, Duration = 20 }) >= 50;

    public bool OpenMediation(DiplomaticOrganization body, OrganisationMotion item) =>
        !body.Dissolved && item.Passed && item.MediationUntil > Day && body.Members.Contains(item.Proposer) &&
        MediationConflicts(item.Proposer, item.Target).Any(w => w.Id == item.MediationWar);

    private void CloseMediation(DiplomaticOrganization body, OrganisationMotion item, string outcome)
    {
        item.MediationUntil = 0;
        item.Result = outcome;
        RecordOrganisation(body, item.Proposer, outcome, item.Target);
    }

    public string? AnswerMediation(int nation, int id, int motion, bool accept)
    {
        if (!State.Organisations.TryGetValue(id, out var body) || !body.Motions.TryGetValue(motion, out var item) ||
            item.Target != nation || !OpenMediation(body, item)) return "This invitation to talks is no longer available";
        if (!accept)
        {
            CloseMediation(body, item, "The invited government declined talks");
            return null;
        }
        int opponent = OtherPrincipal(State.Wars[item.MediationWar], nation);
        var response = ProposeTreaty(nation, opponent, TreatyKind.WhitePeace, 20);
        if (response.Problem is not null) return response.Problem;
        CloseMediation(body, item, "Peace offer sent for separate acceptance");
        return null;
    }

    public OrganisationMotion? SubmitOrganisationMotion(int nation, int id, OrganisationProposal proposal, int target, int warId = 0)
    {
        if (!State.Organisations.TryGetValue(id, out var body) || body.Dissolved || !body.Members.Contains(nation) ||
            !ValidParties(nation, target) || !KnowsNation(nation, target) || !Enum.IsDefined(proposal) ||
            State.Nations[target].AbsorbedBy is not null ||
            proposal == OrganisationProposal.Admit && (body.Members.Contains(target) ||
                HasOpenInvitation(target, body) || body.Sanctions.GetValueOrDefault(target) > Day) ||
            proposal == OrganisationProposal.Sanction && body.Members.Contains(target) ||
            body.Motions.Values.Any(motion => motion.ResolvedDay is null && motion.Proposal == proposal && motion.Target == target)) return null;
        if (proposal == OrganisationProposal.Mediate)
        {
            var war = MediationConflicts(nation, target).FirstOrDefault(w => warId == 0 || warId == w.Id);
            if (war is null || body.Motions.Values.Any(m => m.MediationWar == war.Id &&
                    (m.ResolvedDay is null || m.MediationUntil > Day))) return null;
            warId = war.Id;
        }
        else if (warId != 0) return null;
        var motion = new OrganisationMotion { Id = State.NextOrganisationId++, Proposer = nation, Target = target,
            Proposal = proposal, MediationWar = warId };
        motion.Votes[nation] = true;
        body.Motions.Add(motion.Id, motion);
        return motion;
    }

    public bool CastOrganisationVote(int nation, int id, int motion, bool support)
    {
        if (!State.Organisations.TryGetValue(id, out var organisation) || organisation.Dissolved ||
            !organisation.Members.Contains(nation) || !organisation.Motions.TryGetValue(motion, out var item) ||
            item.ResolvedDay is not null || State.Nations[nation].Leader is null) return false;
        item.Votes[nation] = support;
        return true;
    }

    public bool LeaveOrganisation(int nation, int id)
    {
        if (!State.Organisations.TryGetValue(id, out var organisation) || organisation.Dissolved || !organisation.Members.Remove(nation))
            return false;
        RecordOrganisation(organisation, nation, "Membership withdrawn");
        foreach (var invitation in organisation.Motions.Values.Where(item => item.Proposal == OrganisationProposal.Admit &&
            (item.Proposer == nation || item.Target == nation)))
            invitation.InvitationClosed = true;
        foreach (var motion in organisation.Motions.Values.Where(item => item.ResolvedDay is null))
        {
            motion.Votes.Remove(nation);
            if (motion.Proposer != nation) continue;
            motion.ResolvedDay = Day;
            motion.Passed = false;
            motion.Result = "Sponsor withdrew before the vote";
            RecordOrganisation(organisation, nation, motion.Result, motion.Target);
        }
        foreach (var motion in organisation.Motions.Values.Where(m => m.MediationUntil > 0 && m.Proposer == nation))
            CloseMediation(organisation, motion, "The mediator withdrew");
        if (organisation.Members.Count == 0)
        {
            State.Nations[nation].Store(Resource.Gold, organisation.Budget, float.PositiveInfinity);
            organisation.Budget = 0;
            organisation.Dissolved = true;
        }
        return true;
    }

    // A reunified state can be the beneficiary of a motion even in an
    // organisation it has never joined. Consent belongs to that state alone.
    private void RetireDelegation(int nation)
    {
        foreach (var body in State.Organisations.Values.Where(b => !b.Dissolved))
        {
            if (body.Members.Contains(nation)) LeaveOrganisation(nation, body.Id);
            body.Sanctions.Remove(nation);
            foreach (var motion in body.Motions.Values.Where(m => m.Target == nation))
            {
                if (motion.ResolvedDay is null)
                {
                    motion.Passed = false;
                    motion.ResolvedDay = Day;
                    motion.Result = "Recipient reunified before the vote";
                    RecordOrganisation(body, motion.Proposer, motion.Result, nation);
                }
                else if (motion.MediationUntil > 0)
                    CloseMediation(body, motion, "The invited government reunified");
                if (motion.Proposal == OrganisationProposal.Admit) motion.InvitationClosed = true;
            }
        }
    }

    public bool AcceptOrganisationInvitation(int nation, int id)
    {
        if (!State.Organisations.TryGetValue(id, out var body) || !HasOpenInvitation(nation, body) ||
            body.Members.Any(member => MayFight(nation, member)) || State.Nations[nation].Leader is null)
            return false;
        body.Members.Add(nation);
        foreach (var invitation in body.Motions.Values.Where(item => item.Proposal == OrganisationProposal.Admit && item.Target == nation))
            invitation.InvitationClosed = true;
        RecordOrganisation(body, nation, "Admission accepted");
        return true;
    }

    private bool TradeRestricted(int first, int second) => State.Organisations.Values.Any(body => !body.Dissolved &&
        (body.Members.Contains(first) && body.Sanctions.GetValueOrDefault(second) > Day ||
            body.Members.Contains(second) && body.Sanctions.GetValueOrDefault(first) > Day));

    private void ReviewOrganisations()
    {
        if (!HasDiplomacy) return;
        foreach (var body in State.Organisations.Values.Where(body => !body.Dissolved).ToArray())
        {
            foreach (int id in body.Members.Where(id => Population(id) == 0 || State.Nations[id].Computer &&
                         body.Members.Any(other => other != id && MayFight(id, other))).ToArray())
                LeaveOrganisation(id, body.Id);
            if (body.Dissolved) continue;
            foreach (var item in body.Motions.Values.Where(m => m.MediationUntil > 0))
            {
                if (!OpenMediation(body, item))
                    CloseMediation(body, item, "Mediation lapsed without an offer");
                else if (State.Nations[item.Target].Computer)
                    AnswerMediation(item.Target, body.Id, item.Id, SupportsPeace(State.Wars[item.MediationWar], item.Target));
            }
            if (body.NextSession > Day) continue;
            body.NextSession = Day + 6;
            // The electorate is fixed when a session opens. A new delegate votes next session.
            int[] electorate = body.Members.ToArray();
            foreach (var motion in body.Motions.Values.Where(motion => motion.ResolvedDay is null))
            {
                if (!body.Members.Contains(motion.Proposer) || Population(motion.Target) == 0 ||
                    motion.MediationWar != 0 && !MediationConflicts(motion.Proposer, motion.Target).Any(war => war.Id == motion.MediationWar))
                {
                    motion.Passed = false;
                    motion.ResolvedDay = Day;
                    motion.Result = "Sponsor or recipient no longer available";
                    RecordOrganisation(body, motion.Proposer, motion.Result, motion.Target);
                    continue;
                }
                foreach (int member in electorate)
                {
                    var nation = State.Nations[member];
                    if (!nation.Computer || nation.Leader is null || motion.Votes.ContainsKey(member)) continue;
                    if (!KnowsNation(member, motion.Target)) continue;
                    if (motion.MediationWar != 0)
                    {
                        var conflict = State.Wars[motion.MediationWar];
                        int other = OtherPrincipal(conflict, motion.Target);
                        if (KnowsNation(member, other))
                            motion.Votes[member] = member == motion.Target || member == other
                                ? SupportsPeace(conflict, member)
                                : !MayFight(member, motion.Target) && !MayFight(member, other);
                        continue;
                    }
                    var relation = Attitude(member, motion.Target);
                    motion.Votes[member] = motion.Proposal == OrganisationProposal.Sanction
                        ? relation.Grievance > 20 : !MayFight(member, motion.Target) && relation.Grievance < 30;
                }
                int yes = electorate.Count(member => motion.Votes.GetValueOrDefault(member));
                motion.Passed = body.Kind == OrganisationKind.InternationalCongress
                    ? yes > 0 && yes * 3 >= electorate.Length * 2 : yes * 2 > electorate.Length;
                motion.ResolvedDay = Day;
                motion.Result = motion.Passed ? Enact(body, motion) : "Motion did not receive enough votes";
                RecordOrganisation(body, motion.Proposer, $"{motion.Proposal}. {yes} of {electorate.Length} supported. {motion.Result}", motion.Target);
            }
            PlanSession(body);
        }

        foreach (var nation in State.Nations.Where(nation => nation.Computer && Day >= 25 && Day % 13 == nation.Id % 13 &&
                     nation.Strategy is { Goal: StrategicGoal.AllianceBuilding, Partner: int }))
        {
            if (State.Organisations.Values.Any(body => !body.Dissolved && body.Members.Contains(nation.Id))) continue;
            if (Attitude(nation.Id, nation.Strategy!.Partner!.Value).Trust < 25) continue;
            var body = FoundOrganisation(nation.Id, OrganisationKind.RegionalLeague);
            if (body is not null)
                SubmitOrganisationMotion(nation.Id, body.Id, OrganisationProposal.Admit, nation.Strategy.Partner.Value);
        }
    }

    private void PlanSession(DiplomaticOrganization body)
    {
        // One proposal per session from a rotating delegate. No private food or military totals.
        if (body.Members.Count < 2) return;
        int delegateId = body.Members.ElementAt((Day / 6 + body.Id) % body.Members.Count);
        var sponsor = State.Nations[delegateId];
        if (!sponsor.Computer || sponsor.Leader is null) return;
        foreach (int partner in body.Members.Where(id => id != delegateId && KnowsNation(delegateId, id) &&
                     !MayFight(delegateId, id)).OrderByDescending(id => Attitude(delegateId, id).Trust).ThenBy(id => id))
        {
            if (State.Weather.Values.Any(hazard => hazard.Nation == partner && hazard.Ends > Day &&
                    VisibilityAt(delegateId, hazard.Center) == Sight.Visible) &&
                !body.Motions.Values.Any(m => m.Target == partner && m.Proposal == OrganisationProposal.Relief &&
                    (m.ResolvedDay is null || m.ResolvedDay > Day - 12)))
            {
                if (body.Budget < 10 && sponsor.Amount(Resource.Gold) >= 45) FundOrganisation(delegateId, body.Id, 10);
                if (body.Budget >= 10 && SubmitOrganisationMotion(delegateId, body.Id, OrganisationProposal.Relief, partner) is not null)
                    return;
            }
            var dispute = MediationConflicts(delegateId, partner).FirstOrDefault(w =>
                OtherPrincipal(w, partner) != delegateId && w.Since <= Day - 6 &&
                !body.Motions.Values.Any(m => m.MediationWar == w.Id && (m.ResolvedDay is null || m.ResolvedDay > Day - 18)));
            if (dispute is not null &&
                SubmitOrganisationMotion(delegateId, body.Id, OrganisationProposal.Mediate, partner, dispute.Id) is not null) return;
            var relation = Attitude(delegateId, partner);
            if (relation.Trust < 15 || relation.Grievance >= 18) continue;
            if (HasLocalInventories && !CommercialPassage(partner, delegateId) &&
                Propose(OrganisationProposal.Corridor, TreatyKind.FreightAccess)) return;
            if (relation.Trust > 24 && sponsor.Strategy?.Goal is StrategicGoal.AllianceBuilding or StrategicGoal.Deterrence &&
                sponsor.MealCoverage >= .99f && sponsor.Amount(Resource.Gold) >= Rules.Conflict.GoldReserve &&
                Propose(OrganisationProposal.Defence, TreatyKind.DefensiveAlliance)) return;
            if (!sponsor.Research.Paused && sponsor.Research.Completed.Count < Rules.Technologies.Count &&
                Propose(OrganisationProposal.Research, TreatyKind.ResearchPact)) return;

            bool Propose(OrganisationProposal proposal, TreatyKind treaty)
            {
                if (LiveTreaties(delegateId, partner, treaty).Any(t => treaty != TreatyKind.FreightAccess ||
                        t.Proposer == delegateId) || Recent(proposal, partner) ||
                    RecentOffers.Any(o => o.Kind == treaty && Day < o.UntilDay + 4 &&
                        SameParties(delegateId, partner, o.Proposer, o.Receiver))) return false;
                return SubmitOrganisationMotion(delegateId, body.Id, proposal, partner) is not null;
            }
        }

        // An existing league can grow beyond its founding pair. Only the
        // sponsor's contacts, agreements and dated observations are eligible.
        // A vote is followed by an invitation, never automatic annexation.
        if (body.Kind != OrganisationKind.RegionalLeague ||
            body.Motions.Values.Any(m => m.Proposal == OrganisationProposal.Admit &&
                (m.ResolvedDay is null || m.ResolvedDay > Day - 12))) return;
        var neighbours = State.Nations.Where(n => !body.Members.Contains(n.Id) && KnowsNation(delegateId, n.Id) &&
                !MayFight(delegateId, n.Id) && body.Sanctions.GetValueOrDefault(n.Id) <= Day &&
                Attitude(delegateId, n.Id) is { Trust: > 24, Grievance: < 18 } &&
                !body.Motions.Values.Any(m => m.Proposal == OrganisationProposal.Admit && m.Target == n.Id &&
                    m.ResolvedDay > Day - 48))
            .OrderByDescending(n => Attitude(delegateId, n.Id).Trust).ThenBy(n => n.Id);
        foreach (var neighbour in neighbours)
        {
            // Two overlapping leagues should not spend a session trying to
            // assemble the same roster, even if the first vote is pending.
            if (State.Organisations.Values.Any(other => other != body && !other.Dissolved &&
                other.Kind == body.Kind && other.Members.Contains(delegateId) &&
                (other.Members.IsSupersetOf(body.Members) && other.Members.Contains(neighbour.Id) ||
                 other.Members.Count == body.Members.Count && other.Motions.Values.Any(m =>
                     m.Proposal == OrganisationProposal.Admit && m.ResolvedDay is null &&
                     other.Members.Append(m.Target).ToHashSet().SetEquals(body.Members.Append(neighbour.Id)))))) continue;
            if (KnownCapital(delegateId, neighbour.Id) is not { } seat ||
                Day - seat.SeenDay > Rules.Conflict.IntelligenceDays ||
                seat.Position.DistanceTo(sponsor.Capital) > Rules.Conflict.MineRange * 1.4f ||
                !ActiveAgreements(delegateId, neighbour.Id).Any(t =>
                    t.Kind is TreatyKind.NonAggression or TreatyKind.DefensiveAlliance or TreatyKind.FreightAccess)) continue;
            if (SubmitOrganisationMotion(delegateId, body.Id, OrganisationProposal.Admit, neighbour.Id) is not null) return;
        }

        bool Recent(OrganisationProposal proposal, int partner) => body.Motions.Values.Any(m =>
            m.Target == partner && m.Proposal == proposal && (m.ResolvedDay is null || m.ResolvedDay > Day - 12));
    }

    private string Enact(DiplomaticOrganization body, OrganisationMotion motion)
    {
        int target = motion.Target;
        switch (motion.Proposal)
        {
            case OrganisationProposal.Mediate when motion.MediationWar != 0 &&
                OtherPrincipal(State.Wars[motion.MediationWar], target) != motion.Proposer:
                // Delegates may open talks, never sign for either belligerent.
                motion.MediationUntil = Day + 6;
                Tell(target, $"{body.Name} invites you to open peace talks. Review the motion under International organisations.");
                return "Awaiting consent to propose a 20-day white peace";
            case OrganisationProposal.Admit:
                if (State.Nations[target].Computer && Attitude(target, motion.Proposer).Trust >= 8)
                    return AcceptOrganisationInvitation(target, body.Id) ? "Invitation accepted" : "Admission terms could not be met";
                Tell(target, $"{body.Name} offered membership.");
                return "Invitation open for twelve days";
            case OrganisationProposal.Relief:
                if (body.Budget < 10 || Population(target) == 0) return "No funded recipient available";
                body.Budget -= 10;
                State.Nations[target].Store(Resource.Gold, 10, float.PositiveInfinity);
                Tell(target, $"{body.Name} delivered 10 gold in relief.");
                if (ReliefDestination(motion.Proposer, target) is Settlement settlement &&
                    SendGrainRelief(motion.Proposer, target, settlement.Id) is null)
                    return $"Relief paid. {ReliefGrain} grain pledged to {settlement.Name} for physical delivery";
                return "Relief paid";
            case OrganisationProposal.Sanction:
                if (body.Members.Contains(target)) return "A member must withdraw before the league can restrict trade";
                body.Sanctions[target] = Day + 12;
                return "Members suspended stockpile shipments with the target for twelve days";
            default:
                TreatyKind kind = motion.Proposal switch
                {
                    OrganisationProposal.Corridor => TreatyKind.FreightAccess,
                    OrganisationProposal.Research => TreatyKind.ResearchPact,
                    OrganisationProposal.Mediate => TreatyKind.WhitePeace,
                    _ => TreatyKind.DefensiveAlliance
                };
                return ProposeTreaty(motion.Proposer, target, kind, 20).Problem ?? "A treaty offer was sent for separate acceptance";
        }
    }

    private void RecordOrganisation(DiplomaticOrganization body, int nation, string cause, int related = -1)
    {
        Record(HistoricalEventKind.Organisation, nation, body.Id, body.Name, State.Nations[nation].Capital,
            cause, related, witnesses: body.Members.Append(nation).Concat(related >= 0 ? [related] : []).Distinct().Order().ToArray());
    }
}
