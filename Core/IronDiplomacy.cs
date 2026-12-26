namespace Sovereign.Core;

public sealed partial class Simulation
{
    private sealed record IronOption(KnownStructure Mine, float Distance, int Age, float Confidence,
        bool Partner, bool Access, bool Blocked, float Score)
    {
        public string Summary => $"#{Mine.Id} · score {Score:0.#} · {Distance:0} m · report {Age}d · " +
            $"trust less grievances {Confidence:0.#} · " + (Blocked ? "sanctions" :
            Partner ? Access ? "partner" : "partner needs passage" : "no partnership");
    }

    private Treaty? RecentIronSeller(int buyer) => TreatyCandidates.FirstOrDefault(t => t.Proposer == buyer &&
        t.Kind == TreatyKind.IronSupply && t.Ended is null && Day < t.Expires &&
        t.LastDeliveryDay > 0 && Day - t.LastDeliveryDay < 3);

    // A buyer knows its own commercial rights and diplomatic memory. It cannot
    // look in another treasury, inspect an unseen mine or read the seller's AI.
    private IronOption[] IronSuppliers(Nation buyer)
    {
        int id = buyer.Id;
        var rules = Rules.Conflict;
        var offers = new List<IronOption>();
        foreach (var mine in KnownForeignStructures(id))
        {
            if (mine.Kind != BuildingKind.IronMine || !mine.Complete || mine.Nation == id ||
                !KnowsNation(id, mine.Nation) || MayFight(id, mine.Nation)) continue;
            float distance = mine.Position.DistanceTo(buyer.Capital);
            int age = Day - mine.SeenDay;
            if (distance > rules.MineRange || age > rules.IntelligenceDays) continue;
            var ties = Attitude(id, mine.Nation);
            float confidence = ties.Trust - ties.Grievance;
            bool partner = confidence >= rules.PartnerTrust || ActiveAgreements(id, mine.Nation).Any(t =>
                IsProtection(t.Kind) || t.Kind is TreatyKind.Federation or TreatyKind.DefensiveAlliance or TreatyKind.ResearchPact);
            bool access = !HasLocalInventories || CommercialPassage(mine.Nation, id);
            float score = confidence + (access ? rules.PassageValue : 0) -
                distance * rules.TransportWeight - age * rules.ReportAgeWeight;
            offers.Add(new(mine, distance, age, confidence, partner, access, TradeRestricted(id, mine.Nation), score));
        }
        return offers.OrderByDescending(o => o.Score).ThenBy(o => o.Mine.Id).DistinctBy(o => o.Mine.Nation).ToArray();
    }

    // Ask one credible supplier before threatening a rival. A counteroffer or
    // unexpired request is still a negotiation. A refusal gets a cooling period.
    private IronOption? SeekIronOffer(Nation buyer, IronOption[] options, out string reason)
    {
        reason = "";
        int id = buyer.Id;
        if (options.Length == 0 || buyer.Amount(Resource.Gold) < Rules.Conflict.GoldReserve + 3 ||
            FoodPressure(buyer, Population(id))) return null;
        foreach (var option in options)
        {
            if (option.Blocked || !option.Partner) continue;
            int seller = option.Mine.Nation;
            var active = LiveTreaties(id, seller, TreatyKind.IronSupply).FirstOrDefault(t => t.Proposer == id);
            if (active is not null)
            {
                if (Day - active.Since >= Rules.Conflict.DemandDays) continue;
                reason = "Awaiting the first contracted iron delivery";
                return option;
            }
            var kind = option.Access ? TreatyKind.IronSupply : TreatyKind.FreightAccess;
            var recent = RecentOffers.Where(o => o.Kind == kind && o.Proposer == id && o.Receiver == seller &&
                Day < o.UntilDay + 8).ToArray();
            if (recent.Any(o => o.Status == OfferState.Pending && Day < o.UntilDay))
            {
                reason = "Waiting for a trading partner's reply";
                return option;
            }
            if (recent.Length > 0) continue;
            var (offer, _) = ProposeTreaty(id, seller, kind, option.Access ? 16 : 24, option.Access ? 3 : 0);
            if (offer is null) continue;
            reason = option.Access ? "Requested iron from a friendly supplier before considering a demand" :
                "Requested commercial passage before negotiating an iron shipment";
            return option;
        }
        return null;
    }
}
