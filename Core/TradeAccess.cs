namespace Sovereign.Core;

public sealed record FreightGap(int DaysLeft, int Uncovered, int Permit, int Duration, string? Blocker);

public sealed partial class Simulation
{
    // Only the importing country can grant freight access. Either party
    // can see the dates of the agreements it actually signed.
    public FreightGap? InspectFreightGap(int viewer, int contract)
    {
        if (!HasLocalInventories || !HasDiplomacy || !State.Treaties.TryGetValue(contract, out var sale) ||
            sale.Kind is not (TreatyKind.IronSupply or TreatyKind.GrainSupply) || sale.Ended != null || sale.Expires <= Day ||
            viewer != sale.Proposer && viewer != sale.Receiver) return null;
        int buyer = sale.Proposer, seller = sale.Receiver;
        int remaining = ExportWindow(sale);
        int uncovered = sale.Expires - Day - remaining;
        if (uncovered <= 0) return null;
        var permit = LiveTreaties(buyer, seller, TreatyKind.FreightAccess).FirstOrDefault(t => t.Proposer == buyer);
        int days = Math.Clamp(sale.Expires - (permit?.Expires ?? Day), 4, 120);
        string? problem = MayFight(buyer, seller) || EmbargoApplies(sale) ? "Trade is suspended." :
            RecentOffers.Any(o => o.Kind == TreatyKind.FreightAccess && o.Status == OfferState.Pending &&
                SameParties(buyer, seller, o.Proposer, o.Receiver)) ? "Waiting for a response." :
            remaining > 7 ? "Review access when seven days remain." :
            permit != null && !CanRenew(buyer, permit) ? "The renewal window has closed." :
            sale.Expires <= Day + 1 ? "The sale ends too soon for a new offer." : null;
        return new(remaining, uncovered, permit?.Id ?? 0, days, problem);
    }

    public string? RequestFreightCover(int nation, int contract)
    {
        var gap = InspectFreightGap(nation, contract);
        if (gap == null || State.Treaties[contract].Proposer != nation) return "Only the buyer can offer freight access.";
        if (gap.Blocker != null) return gap.Blocker;
        var sale = State.Treaties[contract];
        var (offer, problem) = gap.Permit != 0 ? RenewTreaty(nation, gap.Permit, gap.Duration) :
            ProposeTreaty(nation, sale.Receiver, TreatyKind.FreightAccess, gap.Duration);
        if (offer == null) return problem ?? "Could not submit the proposal.";
        offer.SupplyAgreement = sale.Id;
        RecordDiplomacy(nation, sale.Receiver, offer.Id,
            $"Offered {gap.Duration} days of freight access to cover {gap.Uncovered} days of {SupplyCargo(sale).Material.ToString().ToLowerInvariant()} deliveries");
        return null;
    }

    private bool CurrentFreightOffer(TreatyOffer offer) =>
        offer.SupplyAgreement == 0 ||
        offer.Kind == TreatyKind.FreightAccess && State.Treaties.TryGetValue(offer.SupplyAgreement, out var sale) &&
        sale.Kind is TreatyKind.IronSupply or TreatyKind.GrainSupply &&
        sale.Proposer == offer.Proposer && sale.Receiver == offer.Receiver &&
        sale.Ended == null && sale.Expires > Day && !EmbargoApplies(sale) &&
        !MayFight(sale.Proposer, sale.Receiver) && Day + ExportWindow(sale) < sale.Expires;

    private void ReviewTradeAccess()
    {
        if (!HasLocalInventories) return;
        foreach (var sale in TreatyCandidates.Where(t => t.Ended == null && t.Expires > Day + 1 &&
                     t.Kind is TreatyKind.GrainSupply or TreatyKind.IronSupply &&
                     t.LastDeliveryDay > 0 && Day - t.LastDeliveryDay <= 8)
                     .OrderByDescending(t => t.Expires).ThenBy(t => t.Id))
        {
            int buyer = sale.Proposer, seller = sale.Receiver;
            var owner = State.Nations[buyer];
            if (!owner.Computer || owner.Demand?.Target == seller || !KnowsNation(buyer, seller) ||
                !WillApproach(buyer, seller) || owner.Amount(Resource.Gold) < Rules.Conflict.GoldReserve + 2 * sale.NetPrice ||
                sale.GrainDelivered + sale.IronDelivered < 2 * SupplyCargo(sale).Quantity ||
                InspectFreightGap(buyer, sale.Id) is not { Blocker: null }) continue;
            // A lapse can justify a fresh negotiation. Deliberate withdrawal
            // or a refusal is not permission to resubmit tomorrow.
            if (Agreements(buyer, seller).Any(t => t.Kind is TreatyKind.FreightAccess or TreatyKind.MilitaryAccess &&
                    t.Ended is int end && end < t.Expires && end >= sale.LastDeliveryDay - 1) ||
                RecentOffers.Any(o => o.Kind == TreatyKind.FreightAccess && o.Proposer == buyer && o.Receiver == seller &&
                    o.Status is OfferState.Rejected or OfferState.Expired or OfferState.Withdrawn && o.UntilDay + 8 > Day)) continue;
            RequestFreightCover(buyer, sale.Id);
        }
    }
}
