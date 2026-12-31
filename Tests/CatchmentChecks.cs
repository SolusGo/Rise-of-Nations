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
        var gate=sim.AddBuilding(0, BuildingKind.Gate, centre + new Point(0, 10), 1);
        if(sim.TravelRoute(start,end).Count!=0 || sim.ProfileTicks.RouteHits!=1 ||
            sim.TravelRoute(start,end).Count!=0 || sim.ProfileTicks.RouteHits!=2)
            throw new InvalidOperationException("Only identical queries after the gate edit should reuse a trip.");
        if(sim.TravelRoute(start,gate.Position).Count==0 ||
            sim.TravelRoute(start,gate.Position,1).Count!=0)
            throw new InvalidOperationException("The gate must admit its owner and exclude visitors without passage.");
        sim.ToggleGate(0,gate.Id);
        if(sim.TravelRoute(start,gate.Position).Count!=0)
            throw new InvalidOperationException("Closing a gate must invalidate its previous path.");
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
        // Force a detour in clear terrain. Reuse must respect both a lost
        // gate grant and a caller's hard limit on terrain expansions.
        var nav = new Navigation(sim.Terrain);
        var left = centre + new Point(-17, 8);
        var right = centre + new Point(17, 8);
        var passage = new RouteObstacles(_ => false, (a, b) => a == left && b == right, true)
            { StaticRevision = 1, Passage = 1 };
        var detour = nav.Route(left, right, passage);
        if (detour.Count == 0 || !nav.Route(left, right, passage).SequenceEqual(detour) || nav.CorridorHits != 1)
            throw new InvalidOperationException("Expected an exact warmed detour.");
        if (nav.Route(left, right, passage, 0).Count != 0 || nav.CorridorHits != 1)
            throw new InvalidOperationException("Cached path bypassed the expansion limit.");
        var revoked = passage with { Passage = 0, CrossesBuilding = (a, b) => a.X < centre.X && b.X >= centre.X &&
            Math.Abs(a.Y - left.Y) < 10 };
        var reroute = nav.Route(left, right, revoked);
        if (nav.CorridorHits != 1 || reroute.Count == 0 || reroute.SequenceEqual(detour))
            throw new InvalidOperationException("Used a corridor after revoking passage.");
        if (!nav.ProveFreightConnection(left, right, passage) || !nav.ProveFreightConnection(left, right, revoked))
            throw new InvalidOperationException("Freight failed to prove an open detour.");
        var sealedOff = revoked with { StaticRevision = 2, CrossesBuilding = (_, _) => true };
        if (nav.ProveFreightConnection(left, right, sealedOff) || nav.Route(left, right, sealedOff).Count != 0)
            throw new InvalidOperationException("Freight used a sealed crossing.");
        // Revisit a stretch outside the fast town disc. The second trip
        // changes both grant and revision. Only raw terrain may survive.
        var outer = centre + new Point(55, 42);
        foreach (var obstacle in new[] { passage, sealedOff, revoked })
        {
            var fine = obstacle with { NearDefences = (_, _) => false };
            var reference = new Navigation(sim.Terrain);
            if (!nav.Route(outer, right, fine).SequenceEqual(reference.Route(outer, right, obstacle)))
                throw new InvalidOperationException("Reused ground samples changed a defended path.");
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
        var rehearsal = New(rules, 42, world: new WorldSettings(Seasons: true, LocalStores: true));
        var gateAt = rehearsal.State.Nations[0].Capital + new Point(0, 10);
        int gateId = rehearsal.AddBuilding(0, BuildingKind.Gate, gateAt, 1).Id;
        rehearsal.Advance();
        string saved = rehearsal.Save();
        var control = Load(rules, saved);
        control.ReuseRoutes = false;
        control.Navigation.ShareCorridors = false;
        rehearsal.WarmDailyJobs();
        Check(saved == rehearsal.Save(), "A detached day changed the live campaign.");
        foreach (var candidate in new[] { rehearsal, control })
        {
            var origin = gateAt + new Point(10, 0);
            Check(candidate.TravelRoute(origin, gateAt).Count != 0, "Owner could not reach open gate.");
            candidate.ToggleGate(0, gateId);
            Check(candidate.TravelRoute(origin, gateAt).Count == 0, "Closed gate kept rehearsed access.");
            int day = candidate.Day;
            while (candidate.Day == day) candidate.Advance();
        }
        Check(rehearsal.Save() == control.Save(), "Gate edit diverged after rehearsing a day.");
        Console.WriteLine("Dawn rehearsal, changed gates, freight detours and defended ground verified.");
        var local = New(rules, 42, world: new WorldSettings(Seasons: true));
        local.ProfileTicks = new SimulationProfile();
        var door = local.State.Nations[0].Capital + new Point(6, 10);
        var home = door - new Point(12, 0);
        var staged=New(rules,42,world:new WorldSettings(Seasons:true,LocalStores:true));
        staged.State.Tick=1;
        staged.ProfileTicks=new();
        staged.RememberVisit(new(0,home,door,true));
        staged.RememberVisit(new(0,home,door,true));
        staged.RememberVisit(new(0,home,door,false));
        string unchanged=staged.Save();
        for(int pass=0;pass<2;pass++)staged.PrepareVisits();
        Check(staged._dailyVisits.Count==2 && staged._nextVisit==2 && staged.Save()==unchanged &&
            staged.StoreReachable(0,home,door,LocalReach) && staged.ProfileTicks.StoreAccessHits==1 &&
            staged.CanShop(home,door,0),"Preparing duplicate visits changed a sale or lost a destination");
        staged.AddBuilding(0,BuildingKind.House,door,1);
        Check(!staged.StoreReachable(0,home,door,LocalReach),"Prepared meal access survived construction on the door");
        Check(Load(rules,staged.Save())._dailyVisits.Count==0,"Speculative visits should never be saved");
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
        Check(!Reachable() && local.ProfileTicks.StoreAccessHits==beforeGate &&
            !Reachable() && local.ProfileTicks.StoreAccessHits==beforeGate+1,
            "Gate changes must invalidate old access and allow new queries to share an unchanged result.");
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
            game._inTick=true;
            Check(!game.MayUseGate(0,1),"Gate access before the grant");
            game.State.Treaties.Add(pass.Id, pass);
            Check(game.MayUseGate(0,1) && !game.MayUseGate(1,0),"Gate grant did not refresh in the current tick");
            game.ProfileTicks = new SimulationProfile();
            game.RefreshSettlementLinks();
            game.RefreshSettlementLinks();
            long hits = game.ProfileTicks.CatchmentHits;
            Check(hits > 0, "Dry days must reuse stable routes even when seasons are enabled.");
            // Expiry of the grace period changes gate access without moving a single building.
            pass.Ended = game.Day;
            Check(game.MayUseGate(0,1),"Ending access must allow withdrawal");
            game.State.Tick += (long)(rules.TickRate * rules.SecondsPerDay * 4);
            Check(!game.MayUseGate(0, 1), "The gate pass must have expired.");
            game._inTick=false;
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
