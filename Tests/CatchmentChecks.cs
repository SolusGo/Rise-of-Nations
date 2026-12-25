namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifyCatchmentReuse(Balance rules)
    {
        static void Check(bool ok, string label)
        {
            if (!ok) throw new InvalidOperationException(label);
        }
        foreach (bool seasons in new[] { false, true })
        {
            var game = New(rules, 42, world: new WorldSettings(Diplomacy: true, Seasons: seasons));
            var centre = game.State.Nations[0].Capital;
            var town = game.AddSettlement(0, centre + new Point(0, 19), 0, "River ward");
            Check(game.Place(0, BuildingKind.Gate, centre + new Point(0, 11), out string reason), reason);
            var gate = game.State.Buildings.Values.Last();
            gate.Progress = 1;
            gate.Nation = 1;
            game.State.RoadRevision++;
            var pass = new Treaty { Kind = TreatyKind.MilitaryAccess, Id = 1, Proposer = 0, Receiver = 1, Expires = 10 };
            game.State.Treaties.Add(pass.Id, pass);
            game.ProfileTicks = new SimulationProfile();
            game.RefreshSettlementLinks();
            game.RefreshSettlementLinks();
            long hits = game.ProfileTicks.CatchmentHits;
            Check(seasons ? hits == 0 : hits > 0, "Settlement cache must bypass weather worlds and reuse stable routes.");
            // Expiry of the grace period changes gate access without moving a single building.
            pass.Ended = game.Day;
            game.State.Tick += (long)(rules.TickRate * rules.SecondsPerDay * 4);
            Check(!game.MayUseGate(0, 1), "The gate pass must have expired.");
            game.RefreshSettlementLinks();
            Check(game.ProfileTicks.CatchmentHits == hits, "Expired access reused a permitted route.");
            gate.GateClosed = true;
            game.State.RoadRevision++;
            game.RefreshSettlementLinks();
            Check(game.ProfileTicks.CatchmentHits == hits, "The previous gate topology was reused.");
            var fresh = Load(rules, game.Save());
            game.RefreshSettlementLinks();
            fresh.RefreshSettlementLinks();
            Check(game.State.Buildings.Values.Select(b => b.Settlement).SequenceEqual(
                fresh.State.Buildings.Values.Select(b => b.Settlement)), "Reload must give the same district links.");
            town.AbandonedDay = game.Day;
            game.RefreshSettlementLinks();
            Check(!game.State.Buildings.Values.Any(b => b.Settlement == town.Id), "An abandoned town kept its catchment.");
        }
        Console.WriteLine("Settlement costs verified gate access, topology changes, weather, reload and abandonment.");
    }
}
