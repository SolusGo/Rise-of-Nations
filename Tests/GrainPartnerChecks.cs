namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifyGrainPartners(Balance rules)
    {
        static void Check(bool pass, string message)
        {
            if (!pass) throw new InvalidOperationException(message);
        }
        foreach (bool local in new[] { false, true })
        {
            Simulation Market(bool fog = true)
            {
                var sim = New(rules, 42, world: new WorldSettings(Nations: 3, LocalStores: local, Diplomacy: true,
                    Reconnaissance: fog), allComputer: true);
                sim.State.Tick = (long)(7 * rules.TickRate * rules.SecondsPerDay);
                var buyer = sim.State.Nations[0];
                buyer.MealCoverage = .5f;
                buyer.Intel.Structures.Clear();
                foreach (int other in new[] { 1, 2 })
                {
                    buyer.Intel.Nations.Add(other);
                    sim.State.Nations[other].Intel.Nations.Add(0);
                    sim.State.Relations[$"0/{other}"] = new Relation { Trust = 20 };
                    if (!local) continue;
                    var access = sim.ProposeTreaty(0, other, TreatyKind.FreightAccess, 24).Offer!;
                    Check(sim.AnswerTreaty(other, access.Id, true) == null, "No contact");
                }
                return sim;
            }
            TreatyOffer? Ask(Simulation sim)
            {
                sim.ReviewFoodImports([sim.State.Nations[0]], [0, 1, 2]);
                return sim.State.DiplomaticOffers.Values.LastOrDefault(o => o.Kind == TreatyKind.GrainSupply &&
                    o.Status == OfferState.Pending);
            }
            var west = Market();
            var east = Market();
            foreach (var game in new[] { west, east })
            {
                var centre = game.State.Nations[0].Capital;
                game.State.Nations[1].Capital = centre + new Point(0, game == west ? 10 : 100);
                game.State.Nations[2].Capital = centre + new Point(0, game == west ? 100 : 10);
            }
            var request = Ask(west);
            Check(request != null && request.Receiver == Ask(east)?.Receiver,
                "An undiscovered capital determined the buyer's choice.");
            var informed = Market();
            var sight = informed.Remember(informed.CourtSeat(informed.State.Nations[2])!);
            informed.State.Nations[0].Intel.Structures[sight.Id] = sight;
            Check(Ask(informed)?.Receiver == 2, "A reported trading destination should break the tie.");
            var barred = Market();
            barred.State.Relations["0/1"].Trust = 80;
            barred.State.Organisations[1] = new DiplomaticOrganization { Id = 1, Members = [0, 2], Sanctions = new() { [1] = barred.Day + 10 } };
            Check(Ask(barred)?.Receiver == 2, "A sanctioned seller blocked an alternative.");
            var refusal = Market(false);
            refusal.State.Relations["0/1"].Trust = 80;
            var first = Ask(refusal)!;
            Check(first.Receiver == 1 && refusal.AnswerTreaty(1, first.Id, false) == null, "The preferred seller cannot decline.");
            var copy = Load(rules, refusal.Save());
            Check(Ask(refusal)?.Receiver == 2 && Ask(copy)?.Receiver == 2 && copy.Save() == refusal.Save(),
                "The buyer repeated a refused request instead of contacting the second seller.");
            var pending = refusal.Save();
            Ask(refusal);
            Check(refusal.Save() == pending, "The same need generated competing offers.");
            var trusted = Market();
            trusted.State.Treaties[98] = new Treaty { Id = 98, Kind = TreatyKind.GrainSupply, Proposer = 0,
                Receiver = 2, Since = 1, LastDeliveryDay = trusted.Day - 2, Ended = trusted.Day - 1,
                Expires = trusted.Day - 1, GrainDelivered = 12 };
            Check(Ask(trusted)?.Receiver == 2, "The buyer ignored its own delivery history.");
            var isolated = Market();
            isolated.State.Nations[0].Intel.Nations.Clear();
            Check(Ask(isolated) == null, "The buyer approached an unknown seller.");
        }
        Console.WriteLine("PASS grain partners · undiscovered capitals, trusted deliveries, sanctions, rejection, fallback and exact reload in both inventory modes.");
    }
}
