namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void SeekGrainSuppliers(Nation buyer, HashSet<int> populated, HashSet<int>? excluded,
        bool emergency, int lots, int limit)
    {
        int id = buyer.Id;
        var offers = RecentOffers.Where(o => o.Proposer == id &&
            o.Kind is TreatyKind.FreightAccess or TreatyKind.GrainSupply).ToArray();
        var contracts = TreatyCandidates.Where(t => t.Proposer == id && t.Kind == TreatyKind.GrainSupply &&
            t.Ended == null && t.Expires > Day).ToArray();
        // Wait for a reply or a first shipment. If a signed route stops
        // delivering, allow a second partner to help while it recovers.
        if (!emergency && (offers.Any(o => o.Kind == TreatyKind.GrainSupply && o.Status == OfferState.Pending &&
                !TradeRestricted(id, o.Receiver)) || contracts.Any(t => !EmbargoApplies(t) &&
                Day - Math.Max(t.Since, t.LastDeliveryDay) < 4))) return;
        var partners = new List<(int Seller, bool Passage, float Trust, int LastDelivery, float Distance)>();
        foreach (int seller in populated)
        {
            if (seller == id || excluded?.Contains(seller) == true || !KnowsNation(id, seller) ||
                MayFight(id, seller) || TradeRestricted(id, seller) || contracts.Any(t => t.Receiver == seller)) continue;
            bool passage = !HasLocalInventories || CommercialPassage(seller, id);
            var request = passage ? TreatyKind.GrainSupply : TreatyKind.FreightAccess;
            if (offers.Any(o => o.Receiver == seller && o.Kind == request && (o.Status == OfferState.Pending ||
                o.Status is OfferState.Expired or OfferState.Rejected or OfferState.Withdrawn && Day < o.UntilDay + 4))) continue;
            // History belongs to the two parties. Never read a prospective
            // supplier's hidden seat, stocks or actual current production.
            int paid = Agreements(id, seller).Where(t => t.Proposer == id && t.Kind == TreatyKind.GrainSupply &&
                    t.LastDeliveryDay > 0 && Day - t.LastDeliveryDay <= CampaignDate.DaysPerYear)
                .Select(t => t.LastDeliveryDay).DefaultIfEmpty().Max();
            float distance = float.PositiveInfinity;
            if (KnownCapital(id, seller) is { } report && Day - report.SeenDay <= Rules.Conflict.IntelligenceDays)
                distance = buyer.Capital.DistanceTo(report.Position);
            partners.Add((seller, passage, Attitude(id, seller).Trust, paid, distance));
        }
        foreach (var candidate in partners.OrderByDescending(c => c.Passage).ThenByDescending(c => c.Trust)
                     .ThenByDescending(c => c.LastDelivery).ThenBy(c => c.Distance).ThenBy(c => c.Seller))
        {
            // A solvent industrial town can cover a full year's deliveries.
            // It only offers a multi-season contract to a known contact and
            // keeps the treasury reserve even if every daily load arrives.
            bool regular = HasLocalInventories && buyer.Research.Completed.Contains("rail-engineering") &&
                buyer.Amount(Resource.Gold) >= Rules.Conflict.GoldReserve + 4 * lots * CampaignDate.DaysPerYear &&
                candidate.Trust >= 0 && !buyer.Administration.Paused;
            int duration = regular ? CampaignDate.DaysPerYear : HasLocalInventories ? 12 : 9;
            var bid = candidate.Passage ?
                ProposeTreaty(id, candidate.Seller, TreatyKind.GrainSupply, emergency ? 6 : duration,
                    4 * lots, grainLots: lots) :
                ProposeTreaty(id, candidate.Seller, TreatyKind.FreightAccess, regular ? CampaignDate.DaysPerYear * 2 : 24);
            if (bid.Offer == null) continue;
            if (--limit == 0) break;
        }
    }
}
