namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static bool Renewable(Treaty treaty) => treaty.Kind is TreatyKind.NonAggression or TreatyKind.MilitaryAccess or
        TreatyKind.FreightAccess or TreatyKind.DefensiveAlliance or TreatyKind.ResearchPact or TreatyKind.Tribute ||
        IsSupplyTreaty(treaty.Kind) && treaty.Kind != TreatyKind.GrainRelief;

    public bool CanRenew(int nation, Treaty treaty) => nation == treaty.Proposer && Renewable(treaty) &&
        treaty.Ended is null && treaty.Expires - Day is >= 2 and <= 7 &&
        !RecentOffers.Any(o => o.RenewalOf == treaty.Id && o.Status == OfferState.Pending);

    public (TreatyOffer? Offer, string? Problem) RenewTreaty(int nation, int id, int days)
    {
        if (!State.Treaties.TryGetValue(id, out var treaty) || !CanRenew(nation, treaty) || days < 4)
            return (null, "Apply for an extension of at least four days when two to seven days remain");
        return SubmitTreaty(treaty.Proposer, treaty.Receiver, treaty.Kind, days, treaty.Tribute, null,
            treaty.ExtraGrainLots + 1, null, treaty, tariffPercent: treaty.TariffPercent);
    }

    private bool CurrentRenewal(TreatyOffer offer, out Treaty treaty) =>
        State.Treaties.TryGetValue(offer.RenewalOf, out treaty!) && treaty.Ended is null && treaty.Expires > Day &&
        Renewable(treaty) && treaty.Kind == offer.Kind && treaty.Proposer == offer.Proposer && treaty.Receiver == offer.Receiver &&
        treaty.Tribute == offer.Tribute && treaty.ExtraGrainLots == offer.ExtraGrainLots &&
        treaty.TariffPercent == offer.TariffPercent;

    public bool CanCounter(int nation, TreatyOffer offer) => offer.Awaiting == nation && offer.Status == OfferState.Pending &&
        offer.CounterOf == 0 && offer.UntilDay > Day && offer.SettlementTerms is not { Surrender: true } &&
        offer.Kind is not (TreatyKind.Reintegration or TreatyKind.GrainRelief) &&
        CurrentFreightOffer(offer) && (offer.RenewalOf == 0 || CurrentRenewal(offer, out _));

    public (TreatyOffer? Offer, string? Problem) CounterTreaty(int nation, int id, int days, float gold, int? tariffPercent = null)
    {
        if (!State.DiplomaticOffers.TryGetValue(id, out var original) || !CanCounter(nation, original))
            return (null, "This offer cannot be revised");
        int rate = tariffPercent ?? original.TariffPercent;
        if (days == original.Duration && gold == original.Tribute && rate == original.TariffPercent)
            return (null, "Change the duration, payment or tariff before submitting a counteroffer");
        if (original.RenewalOf != 0 && rate != original.TariffPercent)
            return (null, "A renewal preserves the original tariff.");
        if (gold != original.Tribute && (original.RenewalOf != 0 ||
            original.Kind is not (TreatyKind.WhitePeace or TreatyKind.Tribute or TreatyKind.Vassalage) && !IsSupplyTreaty(original.Kind)))
            return (null, "This offer only allows a change in duration");
        if (original.RenewalOf != 0 && days < 4) return (null, "An extension needs at least four days");
        return SubmitTreaty(original.Proposer, original.Receiver, original.Kind, days, gold, original.SettlementTerms,
            original.ExtraGrainLots + 1, original, original.RenewalOf == 0 ? null : State.Treaties[original.RenewalOf],
            tariffPercent: rate);
    }

    // A single conditional response avoids an endless exchange of AI offers.
    // Quote the smallest change that the supplier or tribute payer will sign.
    private bool NegotiatePrice(TreatyOffer offer)
    {
        bool supply = IsSupplyTreaty(offer.Kind);
        if ((!supply && offer.Kind is not (TreatyKind.Tribute or TreatyKind.Vassalage)) || offer.RenewalOf != 0 || !CanCounter(offer.Receiver, offer) ||
            TreatyWillingness(offer) < 30) return false;
        int step = supply ? 1 + offer.ExtraGrainLots : -1;
        var proposal = new TreatyOffer { Kind = offer.Kind, Proposer = offer.Proposer, Receiver = offer.Receiver,
            Duration = offer.Duration, ExtraGrainLots = offer.ExtraGrainLots, Tribute = offer.Tribute };
        for (int rate = offer.TariffPercent - 1; rate >= 0; rate--)
        {
            proposal.TariffPercent = rate;
            if (TreatyWillingness(proposal) >= 50)
                return CounterTreaty(offer.Receiver, offer.Id, offer.Duration, offer.Tribute, rate).Offer is not null;
        }
        proposal.TariffPercent = offer.TariffPercent;
        for (int i = 1; i <= 3; i++)
        {
            proposal.Tribute = offer.Tribute + i * step;
            if (proposal.Tribute is <= 0 or > 30) break;
            if (TreatyWillingness(proposal) >= 50)
                return CounterTreaty(offer.Receiver, offer.Id, offer.Duration, proposal.Tribute).Offer is not null;
        }
        return false;
    }

    private bool AcceptCounter(TreatyOffer offer)
    {
        if (!State.DiplomaticOffers.TryGetValue(offer.CounterOf, out var original) || original.Status != OfferState.Countered ||
            original.Kind != offer.Kind || original.Proposer != offer.Proposer || original.Receiver != offer.Receiver ||
            offer.Duration > original.Duration + Math.Max(4, original.Duration / 2)) return false;
        var party = State.Nations[offer.Proposer];
        if (offer.RequestedProtection) return offer.Tribute <= original.Tribute && offer.Duration <= original.Duration;
        if (IsSupplyTreaty(offer.Kind))
        {
            bool shortage = offer.Kind == TreatyKind.IronSupply ? party.Amount(Resource.Iron) < 6 :
                FoodDays(party.Id, Population(party.Id)) < 7;
            return party.Amount(Resource.Gold) >= offer.NetPrice && offer.NetPrice <= original.NetPrice +
                (shortage ? 2 : 1) * (1 + offer.ExtraGrainLots);
        }
        if (offer.Kind is TreatyKind.Tribute or TreatyKind.Vassalage) return offer.Tribute >= original.Tribute * .75f;
        if (offer.Kind == TreatyKind.WhitePeace)
            return offer.Tribute <= original.Tribute && party.Amount(Resource.Gold) >= offer.Tribute;
        if (offer.Kind == TreatyKind.Federation) return Ratified(FederationVote(offer.Proposer, offer.Receiver));
        return !MayFight(offer.Proposer, offer.Receiver);
    }
}
