using Sovereign.Core;

internal static partial class CampaignStory
{
    internal static void CheckFreightAccess(Balance rules, string sourceFolder)
    {
        var original = File.ReadAllText(Path.Combine(sourceFolder, "day-123.json"));
        var game = Simulation.Load(rules, original);
        var sale = game.Agreements(0, 1).Single(t => t.Kind == TreatyKind.GrainSupply);
        var permit = game.Agreements(0, 1).Single(t => t.Kind == TreatyKind.FreightAccess);
        int expiry = permit.Expires;
        Require(sale.SeaDeliveries >= 2 && sale.Expires < expiry, "The agreement must already have delivered by sea.");
        while (game.Day < expiry - 8)
        {
            int day = game.Day;
            Orders(game, null);
            if (day == sale.Expires - 7)
                Require(game.RenewTreaty(0, sale.Id, 16).Offer != null, "Cannot propose a longer grain contract.");
            while (game.Day == day) game.Advance();
        }
        Require(sale.Expires > expiry, $"The trading partner did not extend the agreement. {sale.Expires}");
        var before = game.Save();
        var lapse = Simulation.Load(rules, before);
        game.State.Nations[0].Computer = true;
        while (game.Day < expiry - 7) game.Advance();
        static TreatyOffer[] Requests(Simulation sim, int id) => sim.State.DiplomaticOffers.Values
            .Where(o => o.RenewalOf == id).ToArray();
        var proposal = Requests(game, permit.Id).Single();
        var pending = game.Save();
        Require(proposal.Status == OfferState.Pending && proposal.SupplyAgreement == sale.Id &&
            proposal.Duration == sale.Expires - expiry && permit.Expires == expiry && !game.MayUseGate(1, 0) &&
            game.InspectFreightGap(0, sale.Id) is { Blocker: not null } && game.InspectFreightGap(2, sale.Id) == null &&
            game.RequestFreightCover(1, sale.Id) != null && game.RequestFreightCover(0, sale.Id) != null &&
            pending == game.Save(), "Duplicate, wrong direction or premature grant.");
        var withdrawn = Simulation.Load(rules, pending);
        Require(withdrawn.RevokeTreaty(0, sale.Id) && withdrawn.AnswerTreaty(1, proposal.Id, true) != null &&
            withdrawn.State.DiplomaticOffers[proposal.Id].Status == OfferState.Expired &&
            withdrawn.State.Treaties[permit.Id].Expires == expiry, "A cancelled sale extended freight access.");
        var revised = Simulation.Load(rules, pending);
        var counter = revised.CounterTreaty(1, proposal.Id, 8, 0);
        Require(counter.Offer?.SupplyAgreement == sale.Id && revised.AnswerTreaty(0, counter.Offer.Id, true) == null &&
            revised.State.Treaties[permit.Id].Expires == expiry + 8 &&
            revised.State.Treaties[sale.Id].Expires == sale.Expires, "A counteroffer changed the sale.");
        var refused = Simulation.Load(rules, pending);
        Require(refused.AnswerTreaty(1, proposal.Id, false) == null, "Could not decline the extension.");
        var accepted = Simulation.Load(rules, pending);
        while (game.Day < expiry - 5) { game.Advance(); accepted.Advance(); refused.Advance(); }
        Require(game.Save() == accepted.Save() && Requests(refused, permit.Id) is [{ Status: OfferState.Rejected }] &&
            refused.State.Treaties[permit.Id].Expires == expiry, "Pending replay diverged or a refusal was ignored.");
        Require(Requests(game, permit.Id) is [{ Status: OfferState.Accepted }] &&
            permit.Expires >= sale.Expires, $"AI left the corridor uncovered. {game.Day}, sale {sale.Expires}, " +
            $"permission {permit.Expires}, last delivery {sale.LastDeliveryDay}, trade {sale.GrainDelivered}, " +
            $"requests {Requests(game, permit.Id).Length}, relations {game.Attitude(0, 1).Trust}.");
        var withdrawnAccess = Simulation.Load(rules, before);
        Require(withdrawnAccess.RevokeTreaty(0, permit.Id), "Could not withdraw consent.");
        withdrawnAccess.State.Nations[0].Computer = true;
        while (withdrawnAccess.Day < expiry - 6) withdrawnAccess.Advance();
        Require(!withdrawnAccess.State.DiplomaticOffers.Values.Any(o => o.SupplyAgreement == sale.Id),
            "An explicit revocation was treated as a lapsed permit.");
        var copy = Simulation.Load(rules, game.Save());
        float atExpiry = 0, without = 0;
        int water = 0;
        while (game.Day < Finish)
        {
            int day = game.Day;
            while (lapse.Day < day + 1) lapse.Advance();
            while (game.Day == day) { game.Advance(); copy.Advance(); }
            if (game.Day == expiry)
            {
                var fresh = Simulation.Load(rules, lapse.Save());
                Require(fresh.InspectFreightGap(0, sale.Id) is { Permit: 0, DaysLeft: 0, Blocker: null } &&
                    fresh.RequestFreightCover(0, sale.Id) == null, "Cannot renegotiate a naturally lapsed permit.");
                var offered = fresh.State.DiplomaticOffers.Values.Single(o => o.SupplyAgreement == sale.Id);
                Require(!fresh.CommercialPassage(1, 0) && fresh.AnswerTreaty(1, offered.Id, true) == null &&
                    fresh.CommercialPassage(1, 0) && !fresh.MayUseGate(1, 0), "New permit bypassed consent or opened a military gate.");
                atExpiry = sale.GrainDelivered;
                without = lapse.State.Treaties[sale.Id].GrainDelivered;
                water = sale.SeaDeliveries;
            }
            Require(game.Save() == copy.Save(), $"Renewed access diverged on day {game.Day}.");
            copy = Simulation.Load(rules, game.Save());
        }
        Require(lapse.State.Treaties[sale.Id].GrainDelivered == without &&
            Requests(lapse, permit.Id).Length == 0 && sale.GrainDelivered > atExpiry && sale.SeaDeliveries > water,
            $"Expired or renewed access settled incorrectly, {without} absent, {atExpiry} → {sale.GrainDelivered}, sea {water} → {sale.SeaDeliveries}.");
        Console.WriteLine($"PASS active freight, original expiry {expiry}, new {permit.Expires}, sale {sale.Expires}, " +
            $"additional grain {sale.GrainDelivered - atExpiry}, sea deliveries {sale.SeaDeliveries - water}.");
    }
}
