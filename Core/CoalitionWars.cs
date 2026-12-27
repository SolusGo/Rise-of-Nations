namespace Sovereign.Core;

public sealed partial class Simulation
{
    // A formal war notice establishes contact, never sight. Only the countries
    // called into the war receive the circular. Store the notice at each
    // recipient's own seat instead of a remote capital under fog.
    private void CoalitionNotice(War war, string message, int? departed = null)
    {
        var recipients = war.Attackers.Concat(war.Defenders).ToList();
        if (departed.HasValue) recipients.Add(departed.Value);
        foreach (int id in recipients)
        {
            var country = State.Nations[id];
            int other = id == war.Declarer ? war.Defender : war.Declarer;
            Record(HistoricalEventKind.Diplomacy, id, war.Id, country.Name, country.Capital, message, other);
            Tell(id, message);
        }
    }

    private void NotifyDefenders(War war)
    {
        if (HasReconnaissance)
            foreach (int id in war.Attackers.Concat(war.Defenders))
            foreach (int member in war.Attackers.Concat(war.Defenders))
                if (id != member) State.Nations[id].Intel.Nations.Add(member);
        if (war.Defenders.Count <= 1) return;
        string partners = string.Join(", ", war.Defenders.Where(id => id != war.Defender).Select(id => State.Nations[id].Name));
        CoalitionNotice(war, $"War #{war.Id} · {State.Nations[war.Declarer].Name} attacked {State.Nations[war.Defender].Name}. " +
            $"Defensive call answered by {partners}. Review the war in the embassy.");
    }

    // An intervening ally cannot sign away its partner's territory or end the
    // main war. Protectors remain bound. Overlapping fronts need a full peace.
    public War? Intervention(int first, int second)
    {
        if (!HasDiplomacy || !ValidParties(first, second) || !KnowsNation(first, second)) return null;
        War? match = null;
        foreach (var war in State.Wars.Values)
        {
            if (war.Ended != null || !OnOppositeSides(war, first, second)) continue;
            if (match != null || war.Declarer != first && war.Declarer != second ||
                war.Defender == first || war.Defender == second) return null;
            match = war;
        }
        return match;
    }

    public bool CanWithdrawFrom(War war, int ally) =>
        war.Ended == null && war.Defenders.Contains(ally) && ally != war.Defender &&
        ProtectionOf(war.Defender)?.Proposer != ally && ProtectionOf(ally) == null &&
        !State.Settlements.Values.Any(t => t.OccupyingNation == ally && t.Nation == war.Declarer ||
            t.OccupyingNation == war.Declarer && t.Nation == ally);

    public (TreatyOffer? Offer, string? Problem) OfferWithdrawal(int proposer, int receiver, int warId, int days, float payment = 0)
    {
        if (warId <= 0) return (null, "Select the war first.");
        return SubmitTreaty(proposer, receiver, TreatyKind.WhitePeace, days, payment, null, 1, null, null, withdrawalWar: warId);
    }

    private bool WithdrawalOpen(int proposer, int receiver, int warId) =>
        Intervention(proposer, receiver) is { } war && war.Id == warId &&
        CanWithdrawFrom(war, proposer == war.Declarer ? receiver : proposer);

    private bool ValidWithdrawal(TreatyOffer offer) => offer.WithdrawalWar == 0 ||
        offer.Kind == TreatyKind.WhitePeace && offer.SettlementTerms == null && offer.SettlesWar == 0 &&
        WithdrawalOpen(offer.Proposer, offer.Receiver, offer.WithdrawalWar) &&
        (!offer.ConditionalExit || CostlyExpiredCall(State.Wars[offer.WithdrawalWar], offer.Proposer));

    private void EndCoalition(War war)
    {
        // Called on full peace, including vassalage or a vanished principal.
        foreach (var request in State.DiplomaticOffers.Values.Where(o => o.WithdrawalWar == war.Id && o.Status == OfferState.Pending))
            request.Status = OfferState.Expired;
        if (war.Defenders.Count > 1)
            CoalitionNotice(war, $"War #{war.Id} · The original parties ended hostilities. All remaining defenders stand down on this front.");
    }

    private void ReleaseIntervention(War war, int ally)
    {
        var mission = State.Nations[ally].Operation;
        war.Defenders.Remove(ally);
        (war.Withdrawals ??= [])[ally] = Day;
        State.RoadRevision++;
        if (!State.Wars.Values.Any(w => w.Ended == null && (w.Attackers.Contains(ally) || w.Defenders.Contains(ally))))
            StandDownAfterPeace([ally]);
        if (mission?.ReliefWar == war.Id) EndReliefMission(State.Nations[ally], mission);
        bool committed = DefenceCommitment(ally, war.Defender);
        foreach (var pact in LiveTreaties(ally, war.Defender, TreatyKind.DefensiveAlliance)) pact.Ended = Day;
        if (committed)
            ChangeRelation(war.Defender, ally, -15, 10, "Left a defensive war under separate terms", breach: true);
        else
            ChangeRelation(war.Defender, ally, -5, 3, "Withdrew from a defensive war after the commitment ended");
        CoalitionNotice(war, $"War #{war.Id} · {State.Nations[ally].Name} withdrew under a separate truce. " +
            $"{State.Nations[war.Defender].Name} remains at war with {State.Nations[war.Declarer].Name}.", ally);
    }

    private enum InterventionReason
    {
        Manual, OpeningDays, Bound, OverlappingFronts, RecentTerms,
        Supplied, LowReservesOnly, FatigueOnly, FoodCrisis, FatigueAndLowReserves, CostlyExpiredCall
    }

    private bool DefenceCommitment(int helper, int partner) =>
        ActiveAgreements(helper, partner).Any(t => t.Kind is TreatyKind.DefensiveAlliance or TreatyKind.Federation);

    // Finishing a term alone never ends a war. A government can ask for
    // release after both sustained service costs and a fall in receipts.
    // Do not reveal either government's private ledger to its opponent.
    private bool CostlyExpiredCall(War war, int helper)
    {
        if (war.DefenderExhaustion < 45 || !war.Defenders.Contains(helper) || helper == war.Defender ||
            DefenceCommitment(helper, war.Defender) || State.Nations[helper].Operation?.ReliefWar == war.Id ||
            Attitude(helper, war.Defender).Trust >= 2 * Rules.Conflict.PartnerTrust ||
            war.Accounts?.GetValueOrDefault(helper) is not { Days: >= 4 } account) return false;
        double reserve = Math.Max(1, Rules.Conflict.GoldReserve);
        return account.ServicePaid + account.ServiceMissed >= reserve && account.ReceiptShortfall >= reserve;
    }

    private InterventionReason InterventionPressure(War war, Nation country)
    {
        if (country.MealCoverage < .8f) return InterventionReason.FoodCrisis;
        if (CostlyExpiredCall(war, country.Id)) return InterventionReason.CostlyExpiredCall;
        bool low = country.Amount(Resource.Gold) < Rules.Conflict.GoldReserve;
        if (war.DefenderExhaustion > 70)
            return low ? InterventionReason.FatigueAndLowReserves : InterventionReason.FatigueOnly;
        return low ? InterventionReason.LowReservesOnly : InterventionReason.Supplied;
    }

    // Advice uses only our own stocks and the weariness already reported by
    // our side. A player may negotiate even when there is no pressure to leave.
    public string? InterventionBrief(int viewer, War war)
    {
        if (war.Ended != null || viewer == war.Defender || !war.Defenders.Contains(viewer)) return null;
        var country = State.Nations[viewer];
        string summary = InterventionPressure(war, country) switch
        {
            InterventionReason.CostlyExpiredCall => "Our pact has ended. High weariness, military costs and a fall in receipts favour negotiating a separate truce.",
            InterventionReason.FoodCrisis => "Food shortages put our defence commitment at risk.",
            InterventionReason.FatigueAndLowReserves => "High weariness and low reserves make a truce worth considering.",
            InterventionReason.FatigueOnly => "Weariness is high. Our treasury still covers the reserve.",
            InterventionReason.LowReservesOnly => "Gold is below reserve. Our side can still fight.",
            _ => "Food and funds support our commitment."
        };
        int term = ActiveAgreements(viewer, war.Defender)
            .Where(t => t.Kind is TreatyKind.DefensiveAlliance or TreatyKind.Federation)
            .Select(t => t.Expires).DefaultIfEmpty(0).Max();
        string duty = term > 0 ? $"Our defence agreement runs to day {term}. Expiry does not end the war." :
            ProtectionOf(war.Defender)?.Proposer == viewer ? "Our protection commitment is binding." :
            "No active defence pact. We remain at war until a truce is signed.";
        return $"{duty} Our households · {country.MealCoverage:P0} of meals served · {country.Amount(Resource.Gold):0.#} gold " +
            $"({Rules.Conflict.GoldReserve:0.#} reserve). {summary}";
    }

    private InterventionReason AssessIntervention(War war, int ally)
    {
        var country = State.Nations[ally];
        if (!country.Computer || country.Administration.Paused) return InterventionReason.Manual;
        if (Day - war.Since < 4) return InterventionReason.OpeningDays;
        if (!CanWithdrawFrom(war, ally)) return InterventionReason.Bound;
        if (Intervention(ally, war.Declarer)?.Id != war.Id) return InterventionReason.OverlappingFronts;
        if (RecentOffers.Any(o => o.WithdrawalWar == war.Id && Day <= o.UntilDay + 5 &&
            SameParties(ally, war.Declarer, o.Proposer, o.Receiver))) return InterventionReason.RecentTerms;
        return InterventionPressure(war, country);
    }

    private void ReviewInterventions(War war)
    {
        if (war.Defenders.Count < 2) return;
        foreach (int ally in war.Defenders)
        {
            if (ally == war.Defender) continue;
            var reason = AssessIntervention(war, ally);
            if (reason is not (InterventionReason.FoodCrisis or InterventionReason.FatigueAndLowReserves or
                InterventionReason.CostlyExpiredCall)) continue;
            var country = State.Nations[ally];
            if (OfferWithdrawal(ally, war.Declarer, war.Id, 12).Offer is not { } offer) continue;
            offer.ConditionalExit = reason == InterventionReason.CostlyExpiredCall;
            Record(HistoricalEventKind.Diplomacy, ally, war.Id, country.Name, country.Capital, reason switch
            {
                InterventionReason.CostlyExpiredCall => "Sought a separate truce after the defence pact expired and the cost of service rose.",
                InterventionReason.FoodCrisis => "Sought withdrawal because too few residents ate.",
                _ => "Sought withdrawal after heavy war fatigue and low treasury reserves."
            }, war.Declarer);
        }
    }
}
