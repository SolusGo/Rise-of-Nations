namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static void VerifyNegotiations(Balance rules)
    {
        var sim = New(rules, 42, world: new WorldSettings(Diplomacy: true));
        var initial = sim.ProposeTreaty(0, 1, TreatyKind.FreightAccess, 12).Offer!;
        string open = sim.Save();
        if (sim.CounterTreaty(0, initial.Id, 6, 0).Offer != null || sim.CounterTreaty(1, initial.Id, 12, 0).Offer != null ||
            sim.CounterTreaty(1, initial.Id, 6, 3).Offer != null || sim.CounterTreaty(1, initial.Id, 0, 0).Offer != null ||
            sim.Save() != open) throw new InvalidOperationException("An invalid counter changed the open proposal.");

        var reply = sim.CounterTreaty(1, initial.Id, 6, 0).Offer!;
        if (initial.Status != OfferState.Countered || reply.Awaiting != 0 || reply.SentBy != 1 ||
            sim.AnswerTreaty(1, initial.Id, true) == null || sim.AnswerTreaty(1, reply.Id, true) == null ||
            sim.WithdrawOffer(0, reply.Id) || sim.CounterTreaty(0, reply.Id, 8, 0).Offer != null)
            throw new InvalidOperationException("Only the initial sender can answer a single counteroffer.");
        var cancelled = Load(rules, sim.Save());
        if (!cancelled.WithdrawOffer(1, reply.Id) || cancelled.AnswerTreaty(0, reply.Id, true) == null)
            throw new InvalidOperationException("Withdrawing revised terms left a signature available.");
        var expired = Load(rules, sim.Save());
        expired.State.Tick += (long)(4 * rules.TickRate * rules.SecondsPerDay);
        expired.ReviewTreaties();
        if (expired.State.DiplomaticOffers[reply.Id].Status != OfferState.Expired)
            throw new InvalidOperationException("A counteroffer survived its deadline.");
        var fork = Load(rules, sim.Save());
        if (sim.AnswerTreaty(0, reply.Id, true) != null || fork.AnswerTreaty(0, reply.Id, true) != null ||
            sim.Save() != fork.Save() || !sim.CommercialPassage(1, 0) || sim.CommercialPassage(0, 1) || sim.MayUseGate(1, 0))
            throw new InvalidOperationException("Revised freight access reversed the parties or granted military passage.");

        var live = sim.State.Treaties[reply.Id];
        int expiry = live.Expires;
        var extension = sim.RenewTreaty(0, reply.Id, 10).Offer!;
        var revised = sim.CounterTreaty(1, extension.Id, 8, 0).Offer!;
        var revoked = Load(rules, sim.Save());
        if (!revoked.RevokeTreaty(0, live.Id) || revoked.AnswerTreaty(0, revised.Id, true) == null)
            throw new InvalidOperationException("Revoked access must not be revived by an extension.");
        if (sim.RenewTreaty(0, live.Id, 4).Offer != null || sim.AnswerTreaty(0, revised.Id, true) != null ||
            sim.AnswerTreaty(0, revised.Id, true) == null || live.Expires != expiry + 8 || sim.State.Treaties.Count != 1)
            throw new InvalidOperationException("Renewal must extend the same contract once.");

        var sale = New(rules, 42, world: new WorldSettings(Diplomacy: true));
        var bid = sale.ProposeTreaty(0, 1, TreatyKind.GrainSupply, 12, 1).Offer!;
        sale.ReviewTreaties();
        var quote = sale.State.DiplomaticOffers.Values.Single(o => o.CounterOf == bid.Id);
        if (quote.Tribute != 2 || quote.Awaiting != 0 || sale.State.Treaties.Count != 0)
            throw new InvalidOperationException("A supplier should respond to a low bid without signing for the buyer.");
        sale.State.Nations[0].Computer = true;
        sale.ReviewTreaties();
        if (quote.Status != OfferState.Accepted || sale.State.Treaties[quote.Id].Proposer != 0)
            throw new InvalidOperationException("The buyer did not apply its budget to the revised price.");

        var war = New(rules, 42, world: new WorldSettings(Diplomacy: true));
        if (war.DeclareWar(0, 1, "Test negotiation") != null) throw new InvalidOperationException();
        var peace = war.ProposeTreaty(0, 1, TreatyKind.WhitePeace, 8, 3).Offer!;
        var terms = war.CounterTreaty(1, peace.Id, 12, 7).Offer!;
        float a = war.State.Nations[0].Amount(Resource.Gold), b = war.State.Nations[1].Amount(Resource.Gold);
        if (war.AnswerTreaty(0, terms.Id, true) != null || war.AnswerTreaty(0, terms.Id, true) == null ||
            war.State.Nations[0].Amount(Resource.Gold) != a - 7 || war.State.Nations[1].Amount(Resource.Gold) != b + 7 ||
            war.MayFight(0, 1)) throw new InvalidOperationException("Revised reparations require exactly one directed payment.");
        Console.WriteLine("Revised freight, expiry, withdrawal, revocation, renewal, AI grain bids and peace payments passed.");
    }
}
