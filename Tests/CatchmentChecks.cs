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
            Check(hits > 0, "Dry days must reuse stable routes even when seasons are enabled.");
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
            if (seasons)
            {
                var flood = new WeatherIncident(1, 0, WeatherHazard.Flood, game.Day, game.Day + 1, game.Day + 3,
                    centre + new Point(0, 5), .25f, gate.Id);
                game.State.Weather.Add(1, flood);
                Check(game.FloodAffectsLinks(game.Day + 1) && !game.FloodAffectsLinks(game.Day),
                    "A forecast should cancel preparation for the flood, not today's dry links.");
                for (int day = flood.Starts; day <= flood.Ends; day++)
                {
                    game.State.Tick += (long)(rules.TickRate * rules.SecondsPerDay);
                    game.ReviewWeather();
                    var uncached = Load(rules, game.Save());
                    long prior = game.ProfileTicks.CatchmentHits;
                    game.RefreshSettlementLinks();
                    uncached.RefreshSettlementLinks();
                    Check(game.Save() == uncached.Save() && game.ProfileTicks.CatchmentHits == prior,
                        "An active flood or first dry review reused stale routes.");
                    game.RefreshSettlementLinks();
                    Check((game.ProfileTicks.CatchmentHits > prior) == (day == flood.Ends),
                        "Dry route reuse must resume only after the flood recedes.");
                }
            }
            town.AbandonedDay = game.Day;
            game.RefreshSettlementLinks();
            Check(!game.State.Buildings.Values.Any(b => b.Settlement == town.Id), "An abandoned town kept its catchment.");
        }
        var large = New(rules, 42);
        var capital = large.State.Nations[0].Capital;
        large.AddSettlement(0, capital + new Point(0, 19), 0, "Riverside");
        // Repeated endpoints exercise cache hits as well as cold routes.
        for (int i = 0; i < 512; i++)
        {
            int id = large.State.NextId++;
            large.State.Buildings.Add(id, new Building { Id = id, Nation = 0, Kind = BuildingKind.Road,
                Position = capital + new Point(i % 10, 8 + i % 8), Health = 100, Progress = 0 });
        }
        large.State.RoadRevision++;
        large = Load(rules, large.Save());
        large.State.Tick = (long)(rules.SecondsPerDay * rules.TickRate) - PreparationWindow;
        string before = large.Save();
        Check(large.PrepareSettlementLinks() && large._pendingLinks is not null && large._catchmentCosts.Count > 0 &&
            large.Save() == before, "Preparing routes must not apply settlement changes or affect a save.");
        var cold = Load(rules, before);
        cold.PrepareSettlementRoutes = false;
        foreach (var simulation in new[] { large, cold })
        {
            simulation.State.RoadRevision++;
            simulation.AddBuilding(0, BuildingKind.House, capital + new Point(0, 6), 1);
            for (int i = 0; i < 2 * rules.TickRate * rules.SecondsPerDay; i++) simulation.Advance();
        }
        Check(large._pendingLinks is null && large.Save() == cold.Save(),
            "A changed footprint or reload during preparation altered a later daily review.");
        Console.WriteLine("Settlement costs verified partial preparation, gate access, topology changes, weather, reload and abandonment.");
    }
}
