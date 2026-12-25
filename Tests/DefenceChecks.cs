namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifyDefenceReports(Balance rules)
    {
        var sim = New(rules, 42, world: new WorldSettings(Diplomacy: true, Reconnaissance: true, HostileStart: false));
        var defender = sim.State.Nations[1];
        defender.Computer = true;
        sim.State.Nations[2].Computer = false;
        sim.State.Relations["1/2"] = new Relation { Trust = 35 };
        defender.Intel.Nations.Add(0);
        defender.Intel.Nations.Add(2);
        var post = sim.AddBuilding(2, BuildingKind.Warehouse, sim.State.Nations[2].Capital + new Point(0, 10), 1);
        sim.State.RoadRevision++;
        defender.Intel.Structures.Clear();
        sim.SeekDefence(0, 1);
        if (sim.State.DiplomaticOffers.Count != 0)
            throw new InvalidOperationException("An unknown ally location cannot be used to route a request.");

        var known = new KnownStructure(post.Id, 2, post.Kind, post.Position, true, post.Level,
            ArchitectureTheme.Mercantile, sim.Tick, sim.Day);
        defender.Intel.Structures.Add(post.Id, known with { SeenDay = sim.Day - rules.Conflict.IntelligenceDays - 1 });
        sim.SeekDefence(0, 1);
        if (sim.State.DiplomaticOffers.Count != 0)
            throw new InvalidOperationException("An outdated warehouse report must not count as fresh contact.");
        defender.Intel.Structures[post.Id] = known;
        sim.SeekDefence(0, 1);
        sim.SeekDefence(0, 1);
        if (sim.State.DiplomaticOffers.Values.SingleOrDefault() is not
            { Proposer: 1, Receiver: 2, Kind: TreatyKind.DefensiveAlliance, Status: OfferState.Pending } ||
            sim.KnownCapital(1, 2) is not null || sim.State.Treaties.Count != 0)
            throw new InvalidOperationException("A known outpost allows one offer, leaving the player's decision pending.");
        Console.WriteLine("Unknown contact, stale report and player consent at a reported warehouse passed.");

        var test = New(rules, 42, world: new WorldSettings(Diplomacy: true, Reconnaissance: true, HostileStart: false));
        test.State.Nations[1].Computer = true;
        test.State.Nations[1].Intel.Nations.UnionWith([0, 2]);
        test.State.Nations[2].Intel.Nations.Add(1);
        var pact = test.ProposeTreaty(1, 2, TreatyKind.NonAggression, 24).Offer!;
        if (test.AnswerTreaty(2, pact.Id, true) is not null)
            throw new InvalidOperationException("The neighbours could not establish a peace pact.");
        test.State.Nations[1].Intel.Structures[known.Id] = known;
        test.SeekDefence(0, 1);
        if (test.State.DiplomaticOffers.Count != 1)
            throw new InvalidOperationException("A new pact alone is insufficient to request a guarantee.");
        test.State.Tick += rules.Conflict.DemandDays * (int)(rules.SecondsPerDay * rules.TickRate);
        foreach (string condition in new[] { "expired", "grievance", "stale", "honoured" })
        {
            var run = Load(rules, test.Save());
            var agreement = run.State.Treaties.Values.Single();
            if (condition == "expired") agreement.Expires = run.Day;
            if (condition == "grievance") run.Attitude(1, 2).Grievance = 5;
            if (condition == "stale")
                run.State.Nations[1].Intel.Structures[known.Id] = known with { SeenDay = run.Day - rules.Conflict.IntelligenceDays - 1 };
            run.SeekDefence(0, 1);
            var request = run.State.DiplomaticOffers.Values.SingleOrDefault(t => t.Kind == TreatyKind.DefensiveAlliance);
            if (condition != "honoured" && request is not null)
                throw new InvalidOperationException($"Invalid defence request with {condition}.");
            if (condition != "honoured") continue;
            if (request is null || run.TreatyWillingness(request) < 50)
                throw new InvalidOperationException("Honouring a pact and maintaining contact should support an alliance.");
            agreement.Expires = run.Day;
            if (run.TreatyWillingness(request) >= 50)
                throw new InvalidOperationException("The receiver must check the live pact at decision time.");
        }
        Console.WriteLine("Established, new, expired and strained pacts under reconnaissance passed.");
    }
}
