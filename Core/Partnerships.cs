namespace Sovereign.Core;

public enum PartnershipAim { Union, MutualDefence, Research, TradeRoute, TradingPartner, Neighbour, Guarantee }

public sealed partial class Simulation
{
    public static string PartnershipPurpose(PartnershipAim aim) => aim switch
    {
        PartnershipAim.Union => "Our delegates support a common charter. Both countries must ratify it.",
        PartnershipAim.Guarantee => "We can cover your defence while you rebuild your forces.",
        PartnershipAim.MutualDefence => "We trust your government and seek a defensive partner.",
        PartnershipAim.Research => "We have an active research project and want to share expertise.",
        PartnershipAim.TradeRoute => "We want your merchants to be able to deliver goods to our stores.",
        PartnershipAim.TradingPartner => "We want to protect our commercial relationship against war.",
        _ => "We seek a peaceful relationship between our countries."
    };

    private bool WillApproach(int viewer, int other)
    {
        var ties = Attitude(viewer, other);
        return ties.Grievance < 18 && ties.Memory?.RecentBreach(Day) != true;
    }

    // The planning country sees its own strategic priorities, diplomatic
    // record and map reports. The recipient evaluates the offer separately.
    private void SeekPartnership(Nation nation, HashSet<int> populated)
    {
        int id = nation.Id;
        bool Ours(int a, int b) => a == id || b == id;
        var agreements = TreatyCandidates.Where(t => t.Ended is null && Day < t.Expires && Ours(t.Proposer, t.Receiver)).ToArray();
        var recent = RecentOffers.Where(o => Ours(o.Proposer, o.Receiver) && Day < o.UntilDay + 8).ToArray();
        bool Committed(TreatyKind kind) => agreements.Any(t => t.Kind == kind) ||
            recent.Any(o => o.Status == OfferState.Pending && o.Kind == kind);
        var goal = nation.Strategy?.Goal;
        bool defence = goal is StrategicGoal.AllianceBuilding or StrategicGoal.Deterrence &&
            !Committed(TreatyKind.DefensiveAlliance) && nation.MealCoverage >= .99f &&
            nation.Amount(Resource.Gold) >= Rules.Conflict.GoldReserve;
        bool study = nation.Research is { Paused: false, Queue.Count: > 0 } &&
            nation.Research.Funded.Contains(nation.Research.Queue[0]) && !Committed(TreatyKind.ResearchPact);
        bool trade = HasLocalInventories && goal is StrategicGoal.Trade or StrategicGoal.FoodSecurity;
        bool truce = nation.Amount(Resource.Gold) > 15;
        bool union = State.World.Victory == VictoryMode.DiplomaticUnion;
        if (!defence && !study && !trade && !truce && !union) return;

        var contacts = new List<(int Partner, float Score, bool Business, bool Truce)>();
        foreach (int other in populated.Order())
        {
            if (other == id || !KnowsNation(id, other) || MayFight(id, other) || !WillApproach(id, other)) continue;
            bool Pair(int a, int b) => SameParties(id, other, a, b);
            if (recent.Any(o => o.Status == OfferState.Pending && Pair(o.Proposer, o.Receiver))) continue;
            var ties = Attitude(id, other);
            bool business = false, protectedByPact = false;
            foreach (var pact in agreements)
            {
                if (!Pair(pact.Proposer, pact.Receiver)) continue;
                if (IsSupplyTreaty(pact.Kind) && pact.LastDeliveryDay > 0) business = true;
                if (pact.Kind is TreatyKind.WhitePeace or TreatyKind.Federation or TreatyKind.NonAggression)
                    protectedByPact = true;
            }
            // In a fog campaign a diplomatic introduction is sufficient to
            // talk, but a location bonus needs recent evidence on our map.
            float distance = float.PositiveInfinity;
            if (_recon is null) distance = nation.Capital.DistanceTo(State.Nations[other].Capital);
            else foreach (var post in nation.Intel.Structures.Values)
                if (post.Nation == other && post.Complete && Day - post.SeenDay <= Rules.Conflict.IntelligenceDays)
                    distance = Math.Min(distance, nation.Capital.DistanceTo(post.Position));
            float proximity = Math.Max(0, 12 - distance * .08f);
            float score = ties.Trust - ties.Grievance * 1.5f + proximity +
                (business ? 15 : 0) + (nation.Strategy?.Partner == other ? 6 : 0);
            contacts.Add((other, score, business, protectedByPact));
        }
        contacts.Sort((a, b) => a.Score == b.Score ? a.Partner.CompareTo(b.Partner) : b.Score.CompareTo(a.Score));

        // Try the next eligible contact when the first is already covered,
        // recently declined or cannot legally enter the agreement.
        bool Offer(int other, TreatyKind kind, PartnershipAim aim)
        {
            if (recent.Any(o => o.Kind == kind && SameParties(id, other, o.Proposer, o.Receiver))) return false;
            var (offer, _) = ProposeTreaty(id, other, kind, kind == TreatyKind.Federation ? 60 : 24);
            if (offer is null) return false;
            offer.Aim = aim;
            return true;
        }
        if (union)
            foreach (var (other, _, _, _) in contacts)
                if (Ratified(FederationVote(id, other)) && Offer(other, TreatyKind.Federation, PartnershipAim.Union)) return;
        // A proven partner with few troops can be offered a guarantee.
        // Under fog, absence of visible troops is not evidence of weakness.
        if (goal is StrategicGoal.Deterrence or StrategicGoal.RegionalDominance &&
            !Committed(TreatyKind.Protectorate) && ProtectionOf(id) is null &&
            nation.MealCoverage >= .99f && nation.Amount(Resource.Gold) >= Rules.Conflict.GoldReserve * 2 &&
            State.Citizens.Values.Count(c => c.Nation == id && c.Health > 0 && c.Unit is not null && c.Embarked == 0) >= 8)
            foreach (var (other, _, _, _) in contacts)
            {
                var ties = Attitude(id, other);
                if (ties.Trust < 32 || !ProvenPact(id, other, ties) ||
                    KnownCapital(id, other) is not { } seat || Day - seat.SeenDay > Rules.Conflict.IntelligenceDays ||
                    seat.Position.DistanceTo(nation.Capital) > Rules.Conflict.MineRange) continue;
                bool vulnerable = HasReconnaissance ? CurrentMilitaryReport(id, other) is { Upper: < 4 } :
                    State.Citizens.Values.Count(c => c.Nation == other && c.Health > 0 && c.Unit is not null) < 4;
                if (vulnerable && Offer(other, TreatyKind.Protectorate, PartnershipAim.Guarantee)) return;
            }
        if (defence)
            foreach (var (other, _, _, _) in contacts)
                if (Attitude(id, other).Trust > 24 && Offer(other, TreatyKind.DefensiveAlliance, PartnershipAim.MutualDefence)) return;
        if (trade)
            foreach (var (other, _, _, _) in contacts)
                if (Attitude(id, other).Trust >= 15 && !CommercialPassage(other, id) && !TradeRestricted(id, other) &&
                    Offer(other, TreatyKind.FreightAccess, PartnershipAim.TradeRoute)) return;
        if (study)
            foreach (var (other, _, _, _) in contacts)
                if (Attitude(id, other).Trust >= 15 && Offer(other, TreatyKind.ResearchPact, PartnershipAim.Research)) return;
        if (!truce) return;
        bool covered = Committed(TreatyKind.NonAggression);
        foreach (var (other, _, business, protectedByPact) in contacts)
        {
            if (protectedByPact || covered && !business && nation.Strategy?.Partner != other) continue;
            if (Offer(other, TreatyKind.NonAggression, business ? PartnershipAim.TradingPartner : PartnershipAim.Neighbour)) return;
        }
    }
}
