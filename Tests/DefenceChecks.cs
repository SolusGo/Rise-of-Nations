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
    }
}
