namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static void VerifyRouteReuse(Balance rules)
    {
        var sim = New(rules, 42, world: new WorldSettings(Seasons: true));
        var centre = sim.State.Nations[0].Capital;
        var start = centre + new Point(-6, 10);
        var end = centre + new Point(6, 10);
        sim.ProfileTicks = new SimulationProfile();
        var first = sim.TravelRoute(start, end);
        if (first.Count == 0) throw new InvalidOperationException("Expected an open trip.");
        Point[] expected = first.ToArray();
        first.Clear();
        if (!sim.TravelRoute(start, end).SequenceEqual(expected) || sim.ProfileTicks.RouteHits != 1)
            throw new InvalidOperationException("Editing a citizen path changed the shared trip.");
        sim.TravelRoute(start, end, 1);
        sim.TravelRoute(end, start);
        if (sim.ProfileTicks.RouteHits != 1)
            throw new InvalidOperationException("Reused somebody else's permission or the reverse trip.");
        sim.State.Weather.Add(1, new WeatherIncident(1, 0, WeatherHazard.Flood, sim.Day, sim.Day + 1, sim.Day + 2,
            end, .25f, 0));
        sim.State.Tick += (long)(rules.TickRate * rules.SecondsPerDay);
        if (sim.TravelRoute(start, end).Count != 0 || sim.ProfileTicks.RouteHits != 1)
            throw new InvalidOperationException("A dry route entered a flood.");
        sim.State.Tick += (long)(rules.TickRate * rules.SecondsPerDay);
        sim.AddBuilding(0, BuildingKind.House, end, 1);
        if (sim.TravelRoute(start, end).Count != 0 || sim.ProfileTicks.RouteHits != 1)
            throw new InvalidOperationException("A route ended inside a new building.");
        sim.AddBuilding(0, BuildingKind.Gate, centre + new Point(0, 10), 1);
        sim.TravelRoute(start, end);
        sim.TravelRoute(start, end);
        if (sim.ProfileTicks.RouteHits != 1) throw new InvalidOperationException("Gate queries must remain dynamic.");
        var clean = Load(rules, sim.Save());
        if (clean._recentRoutes.Count != 0) throw new InvalidOperationException("The save retained disposable routes.");
        var paving = New(rules, 42);
        for (int i = 0; i < 10; i++)
            paving.AddBuilding(0, BuildingKind.Road, start + new Point(i * RoadSpacing, 0), 1);
        foreach (var roads in new[] { paving.Paving, sim.Paving })
            for (int step = 0; step <= 140; step++)
                foreach (float offset in new[] { -.001f, 0, .001f })
                {
                    // Include sample boundaries and lengths beyond the
                    // precomputed range, on and off the road.
                    foreach (var direction in new[] { new Point(1, 0), new Point(.6f, .8f) })
                    {
                        Point to = start + direction * (step * .75f + offset);
                        if (roads.MinimumSegmentCost(start, to) > roads.SegmentCost(start, to))
                            throw new InvalidOperationException("A lower bound could reject an affordable trip.");
                    }
                }
        var bounded = New(rules, 42);
        for (int i = 0; i < RouteCapacity + 3; i++)
            bounded.TravelRoute(new Point(i, 0), new Point(9999, 9999));
        if (bounded._recentRoutes.Count != RouteCapacity || bounded._routeOrder.Count != RouteCapacity ||
            bounded._routeOrder.Peek().From.X != 3)
            throw new InvalidOperationException("Eviction should drop one route at a time, oldest first.");
    }

    internal static void VerifyCatchmentReuse(Balance rules)
    {
        VerifyRouteReuse(rules);
        static void Check(bool ok, string label)
        {
            if (!ok) throw new InvalidOperationException(label);
        }
        var local = New(rules, 42, world: new WorldSettings(Seasons: true));
        local.ProfileTicks = new SimulationProfile();
        var door = local.State.Nations[0].Capital + new Point(6, 10);
        var home = door - new Point(12, 0);
        bool Reachable() => local.StoreReachable(0, home, door, LocalReach);
        Check(Reachable() && Reachable() && local.ProfileTicks.StoreAccessHits == 1, "A dry meal route should be reused.");
        local.ReuseRoutes = false;
        Check(Reachable() && local.ProfileTicks.StoreAccessHits == 1, "A comparison run must measure the actual route.");
        local.ReuseRoutes = true;
        local.State.Weather.Add(1, new WeatherIncident(1, 0, WeatherHazard.Flood, local.Day, local.Day + 1, local.Day + 2,
            door, .25f, 0));
        local.State.Tick += (long)(rules.TickRate * rules.SecondsPerDay);
        Check(!Reachable() && local.ProfileTicks.StoreAccessHits == 1, "Meal access ignored a flooded doorstep.");
        local.State.Tick += (long)(rules.TickRate * rules.SecondsPerDay);
        Check(Reachable(), "Receding water should restore access.");
        local.AddBuilding(0, BuildingKind.House, door, 1);
        Check(!Reachable(), "New construction blocked the old path.");
        local.AddBuilding(0, BuildingKind.Gate, home + new Point(6, 0), 1);
        long beforeGate = local.ProfileTicks.StoreAccessHits;
        Check(!Reachable() && !Reachable() && local.ProfileTicks.StoreAccessHits == beforeGate,
            "Do not reuse permission across gate changes.");
        Check(Load(rules, local.Save())._localAccess.Count == 0, "A save must not carry old meal access.");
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
