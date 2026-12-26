namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifyTariffs(Balance rules)
    {
        static void Check(bool ok, string note)
        {
            if (!ok) throw new InvalidOperationException(note);
        }
        Simulation Fixture(bool local = false)
        {
            var sim = New(rules, 42, world: new WorldSettings(Diplomacy: true, MonetaryEconomy: true, LocalStores: local));
            foreach (var nation in sim.State.Nations) nation.Computer = false;
            sim.State.Nations[1].Stock[(int)Resource.Iron] = 18;
            if (local)
            {
                var port = sim.State.Buildings.Values.Single(site => site.Nation == 1);
                port.Inventory![(int)Resource.Iron] = 18;
                var passage = sim.ProposeTreaty(0, 1, TreatyKind.FreightAccess, 30).Offer!;
                Check(sim.AnswerTreaty(1, passage.Id, true) is null, "No freight access");
            }
            return sim;
        }

        var sim = Fixture();
        Check(sim.ProposeTreaty(0, 1, TreatyKind.GrainSupply, 6, 4, tariffPercent: -1).Offer is null &&
            sim.ProposeTreaty(0, 1, TreatyKind.IronSupply, 8, 5, tariffPercent: MaxTariff + 1).Offer is null &&
            sim.ProposeTreaty(0, 1, TreatyKind.GrainSupply, 6, 8, grainLots: 2, tariffPercent: 5).Offer is null &&
            sim.ProposeTreaty(0, 1, TreatyKind.Tribute, 8, 4, tariffPercent: 5).Offer is null &&
            sim.ProposeTreaty(0, 1, TreatyKind.GrainRelief, 8, 0, tariffPercent: 5).Offer is null,
            "Invalid customs terms or a bulk discount bypassed the minimum seller price.");
        var bid = sim.ProposeTreaty(0, 1, TreatyKind.IronSupply, 6, 5, tariffPercent: 25).Offer!;
        var counter = sim.CounterTreaty(1, bid.Id, 6, 5, 20).Offer!;
        Check(counter.NetPrice == 4 && sim.TreatyWillingness(counter) > sim.TreatyWillingness(bid) &&
            sim.AnswerTreaty(1, counter.Id, true) is not null && sim.AnswerTreaty(0, counter.Id, true) is null,
            "A customs-only counteroffer must repay the seller and require the buyer's signature.");
        var contract = sim.State.Treaties[counter.Id];
        var extension = sim.RenewTreaty(0, contract.Id, 8).Offer!;
        Check(extension.TariffPercent == 20 && sim.CounterTreaty(1, extension.Id, 8, 5, 15).Offer is null &&
            sim.AnswerTreaty(1, extension.Id, true) is null && contract.TariffPercent == 20, "Renewal repriced a sale.");
        sim.State.Nations[0].Stock[(int)Resource.Gold] = 4;
        var reloaded = Load(rules, sim.Save());
        foreach (var game in new[] { sim, reloaded })
        {
            var importer = game.State.Nations[0];
            var exporter = game.State.Nations[1];
            double cash = importer.Treasury + exporter.Treasury;
            importer.Money.UnitsPerGold = 2;
            exporter.Money.UnitsPerGold = .5f;
            game.ReviewTreaties();
            game.ReviewTreaties();
            var sale = game.State.Treaties[counter.Id];
            Check(sale.IronDelivered == 3 && sale.DutiesRetained == 1 && importer.Treasury == 0 &&
                importer.Treasury + exporter.Treasury == cash && game.IronUnitPrice(0) == 4f / 3 &&
                importer.Money.Receipts is { ImportDuties: 1, Imports: 4, DomesticCost: 8 } &&
                exporter.Money.Receipts is { Exports: 4, DomesticRevenue: 2, ImportDuties: 0 },
                "Customs created money or a duplicate delivery, or the atlas reported the gross price.");
        }
        Check(sim.Save() == reloaded.Save(), "Tariff settlement changed on reload.");

        var auto = Fixture();
        var proposal = auto.ProposeTreaty(0, 1, TreatyKind.IronSupply, 12, 2, tariffPercent: 25).Offer!;
        Check(auto.TreatyWillingness(proposal) < 50 && auto.NegotiatePrice(proposal) &&
            auto.State.DiplomaticOffers.Values.Any(o => o.CounterOf == proposal.Id && o.Tribute == 2 && o.TariffPercent == 16),
            "Seller should first seek the smallest customs concession it can accept.");

        var local = Fixture(true);
        var invoice = local.ProposeTreaty(0, 1, TreatyKind.IronSupply, 24, 5, tariffPercent: 20).Offer!;
        Check(local.AnswerTreaty(1, invoice.Id, true) is null, "Cart contract not signed.");
        var freight = local.State.Treaties[invoice.Id];
        int dayTicks = (int)(rules.TickRate * rules.SecondsPerDay);
        double buyer = local.State.Nations[0].Treasury;
        for (int i = 0; i < dayTicks * 8 && !local.State.Citizens.Values.Any(c => c.Freight?.Loaded == true); i++)
            local.Advance();
        Check(local.State.Citizens.Values.Any(c => c.Freight?.Loaded == true) && freight.DutiesRetained == 0 &&
            local.State.Nations[0].Treasury == buyer, "Dispatch must not settle customs.");
        var copy = Load(rules, local.Save());
        var blocked = Load(rules, local.Save());
        blocked.State.Treaties[invoice.Id].Expires = blocked.Day;
        for (int i = 0; i < dayTicks * 12 && freight.IronDelivered == 0; i++)
        {
            local.Advance();
            copy.Advance();
            blocked.Advance();
        }
        Check(local.Save() == copy.Save() && freight.IronDelivered == 3 && freight.DutiesRetained == 1 &&
            local.State.Nations[0].Treasury == buyer - 4 && blocked.State.Nations[0].Treasury == buyer &&
            blocked.State.Treaties[invoice.Id].DutiesRetained == 0, "The duty needs a completed delivery.");
        Console.WriteLine("Customs terms, negotiation, renewal, atlas, physical delivery, conservation and reload passed.");
    }
}
