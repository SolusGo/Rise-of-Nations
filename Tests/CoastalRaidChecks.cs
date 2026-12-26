namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifyCoastalSurvey(Balance rules)
    {
        var settings = new WorldSettings(Geography: Geography.IslandRealms, LocalStores: true, Reconnaissance: true);
        VerifyChartedApproach(rules, settings);
        var sim = New(rules, 42, world: settings, allComputer: true);
        sim.PatrolFixture(0, VesselKind.CoastalScout, default);
        var contact = sim.PatrolFixture(1, VesselKind.CoastalScout, new Point(0, 39));
        sim.State.Citizens[contact.Crew.Single()].Position = sim.State.Nations[0].Capital;
        sim.Survey();
        if (sim.KnowsNation(0, 1)) throw new InvalidOperationException("An absent sailor disclosed a hidden ship.");
        contact.Position = new Point(0, 20);
        sim.Survey();
        if (!sim.KnowsNation(0, 1) || sim.VisibilityAt(0, contact.Position) != Sight.Visible)
            throw new InvalidOperationException("A visible hull failed to establish contact.");

        var far = sim.State.Nations[1].Capital;
        var archer = sim.AddCitizen(1, far, 27);
        archer.Unit = UnitKind.Archer;
        sim.AddBuilding(1, BuildingKind.Watchtower, far + new Point(5, 0), 1);
        sim.Survey();
        if (sim.SurveyHarbour(0, far).Threats.Count != 0)
            throw new InvalidOperationException("Unseen defenders identified by a beach survey.");
        var scout = sim.AddCitizen(0, far, 24);
        scout.Unit = UnitKind.Scout;
        sim.Survey();
        if (sim.SurveyHarbour(0, far).Threats.Count != 2)
            throw new InvalidOperationException("Visible archer and potential tower fire missing from the survey.");
        scout.Position = sim.State.Nations[0].Capital;
        sim.Survey();
        if (sim.SurveyHarbour(0, far).Threats.Count != 0)
            throw new InvalidOperationException("Old sightings revealed current harbour defences.");

        sim = New(rules, 42, world: settings, allComputer: true);
        Simulation? copy = null;
        int carrier = 0, yard = 0;
        while (sim.Day < 300)
        {
            sim.Advance();
            copy?.Advance();
            if (copy is null && carrier == 0 && sim.Tick % rules.TickRate == 0)
            {
                var worker = sim.State.Citizens.Values.FirstOrDefault(p => p.Freight is { YardDeliveryUntil: > 0, Loaded: true });
                if (worker is null) continue;
                carrier = worker.Id;
                yard = worker.Freight!.Destination;
                copy = Load(rules, sim.Save());
            }
            if (copy is not null && sim.State.Citizens.GetValueOrDefault(carrier)?.Freight is not { YardDeliveryUntil: > 0 })
            {
                if (sim.Save() != copy.Save()) throw new InvalidOperationException("Shipyard delivery diverged across reload.");
                copy = null;
            }
            if (carrier == 0 || copy is not null || sim.Tick % (rules.TickRate * 4) != 0) continue;
            if (sim.State.History.Any(e => e.Kind == HistoricalEventKind.Voyage && e.Related == yard && e.Cause == "Vessel launched") &&
                sim.State.History.Any(e => e.Kind == HistoricalEventKind.Voyage && e.Cause == "Troops evacuated from shore"))
            {
                Console.WriteLine($"Day {sim.Day} verified sighted hulls, local yard deliveries, reload and coastal evacuation under fog.");
                return;
            }
        }
        throw new InvalidOperationException($"No completed fogged naval mission with local freight. Carrier {carrier}, yard {yard}.");
    }

    private static void VerifyChartedApproach(Balance rules, WorldSettings settings)
    {
        // The seed 2 campaign's trade berth lies behind a headland.
        var sim = New(rules, 2, world: settings, allComputer: true);
        var port = sim.AddBuilding(1, BuildingKind.Dock, new Point(-108.72781f, -67.86304f), 1);
        var berth = sim.Berth(port.Position)!.Value;
        var scout = sim.AddCitizen(0, port.Position, 24);
        scout.Unit = UnitKind.Scout;
        sim.Survey();
        scout.Position = sim.State.Nations[0].Capital;
        var transport = sim.PatrolFixture(0, VesselKind.TroopTransport, berth);
        sim.Survey();
        if (sim.KnownForeignStructure(0, port.Id) is not { } known ||
            sim.VisibilityAt(0, port.Position) != Sight.Remembered || sim._recon!.HarbourSightline(berth, port.Position))
            throw new InvalidOperationException("The shore must be remembered but hidden from the standard berth.");
        string before = sim.Save();
        var route = sim.RaidRoute(0, transport.Position, known);
        if (route is null || before != sim.Save() || sim.VisibilityAt(0, route[^1]) == Sight.Unexplored)
            throw new InvalidOperationException("Sailing plan failed or revealed unexplored terrain.");
        port.Health = 0;
        if (sim.RaidRoute(0, transport.Position, known) is not { } second || !route.SequenceEqual(second))
            throw new InvalidOperationException("A hidden port's destruction changed the remembered approach.");
        port.Health = rules.Buildings[port.Kind].Health;
        transport.Position = route[^1];
        sim.Survey();
        if (!sim.CanSeeBuilding(0, port) || sim.RaidPort(transport, port.Id) != port)
            throw new InvalidOperationException("Arriving at the alternative anchorage did not reveal the harbour.");
        Console.WriteLine("Verified charted approach around a headland without revealing hidden port changes.");
    }

    private void VerifyBeachRecall(int owner)
    {
        var nation = State.Nations[owner];
        var raid = nation.Raid!;
        var transport = State.Vessels[raid.Ship];
        var soldiers = transport.Passengers.ToArray();
        if (LandRaid(owner, transport.Id, raid.Target) is not null)
            throw new InvalidOperationException("Landing failed during medical recall check.");
        raid.Stage = RaidStage.Assault;
        raid.Since = Day;
        var hurt = State.Citizens[soldiers[0]];
        hurt.Health = Rules.Units[hurt.Unit!.Value].Health * .5f;
        var replay = Load(Rules, Save());
        ReviewBeachCasualties();
        replay.ReviewBeachCasualties();
        if (raid.Stage != RaidStage.Evacuation || !soldiers.Order().SequenceEqual(transport.Passengers.Order()) ||
            soldiers.Any(id => State.Citizens[id].Embarked != transport.Id) || replay.Save() != Save())
            throw new InvalidOperationException("An injured party failed to evacuate immediately and consistently.");
        Console.WriteLine("Verified immediate recall and evacuation of a wounded landing party across reload.");
    }

    private void VerifyGuardedLanding(int owner)
    {
        var raid = State.Nations[owner].Raid!;
        var boat = State.Vessels[raid.Ship];
        var passengers = boat.Passengers.ToArray();
        var port = State.Buildings[raid.Target];
        var first = LandingBeach(owner, boat.Position, port, passengers.Length, SurveyHarbour(owner, port.Position))!;
        var guard = AddCitizen(raid.Enemy, first.Positions[0], 25);
        guard.Unit = UnitKind.Archer;
        guard.Health = Rules.Units[UnitKind.Archer].Health;
        RefreshPeople();
        var seen = SurveyHarbour(owner, port.Position);
        var direct = LandingBeach(owner, boat.Position, port, passengers.Length, seen)!;
        if (direct.Positions.Any(point => point.DistanceTo(guard.Position) < .65f))
            throw new InvalidOperationException("An occupied beach slot was assigned to a soldier.");
        var full = new ShoreSurvey();
        for (int x = -26; x <= 26; x++)
            for (int y = -26; y <= 26; y++)
                full.Occupied.Add(port.Position + new Point(x * .5f, y * .5f));
        if (LandingBeach(owner, boat.Position, port, passengers.Length, full) is not null ||
            FlankHarbour(boat, port, passengers.Length, seen, 0))
            throw new InvalidOperationException("The party landed on a full shore or left a safe beach.");
        // Stage an approach from the exposed side of this island.
        var bearing = boat.Position - port.Position;
        boat.Position = port.Position + Point.Polar(MathF.Atan2(bearing.Y, bearing.X) - .28f, 16);
        if (!Water.Open(boat.Position)) throw new InvalidOperationException("Guarded approach fixture is on land.");
        direct = LandingBeach(owner, boat.Position, port, passengers.Length, seen)!;
        string before = Save();
        if (LandingReport(owner, boat.Id) is null || LandingReport(raid.Enemy, boat.Id) is not null || before != Save())
            throw new InvalidOperationException("Fleet report changed orders or disclosed a foreign ship.");
        var pinned = Load(Rules, before);
        var spent = pinned.State.Nations[owner].Raid!;
        spent.TriedAlternate = true;
        for (int n = 0; n < passengers.Length; n++)
            pinned.AddCitizen(raid.Enemy, guard.Position, 27).Unit = UnitKind.Archer;
        if (pinned.TryLanding(owner, boat.Id, port.Id, spent) != "Withdrew after sighting concentrated fire on the beach" ||
            !passengers.SequenceEqual(pinned.State.Vessels[boat.Id].Passengers))
            throw new InvalidOperationException("Outnumbered troops went ashore under concentrated fire.");
        var result = TryLanding(owner, boat.Id, port.Id, raid);
        if (result is not null || !raid.TriedAlternate || !boat.Moving || !passengers.SequenceEqual(boat.Passengers) ||
            passengers.Any(i => State.Citizens[i].Embarked != boat.Id))
            throw new InvalidOperationException($"No safer approach under fire. Direct exposure {direct.Exposure}. {result}");
        var alternative = LandingBeach(owner, boat.Path[^1], port, passengers.Length, seen);
        if (alternative is null || alternative.Exposure >= direct.Exposure)
            throw new InvalidOperationException("Transport moved without reducing exposure.");
        var replay = Load(Rules, Save());
        for (int t = 0; t < Rules.TickRate * 6; t++) { Advance(); replay.Advance(); }
        if (Save() != replay.Save()) throw new InvalidOperationException("Coastal approach diverged after reloading.");
        Console.WriteLine($"Guarded landing verified. Exposure fell from {direct.Exposure} to {alternative.Exposure}.");
    }

    internal static void VerifyCoastalRaids(Balance rules)
    {
        foreach (MapSize size in Enum.GetValues<MapSize>())
        {
            var settings = new WorldSettings(size, Geography: Geography.IslandRealms);
            foreach (int seats in Enumerable.Range(1, settings.MaxNations))
            {
                var map = new Terrain(42, settings with { Nations = seats });
                foreach (var home in map.Capitals)
                {
                    if (!map.Walkable(home) || map.Capitals.Any(other => home != other &&
                        (home.DistanceTo(other) < 113 || map.Height(Point.Lerp(home, other, .5f)) > 0 &&
                            map.Capitals.Length == 2)))
                        throw new InvalidOperationException($"Unsafe home island in {size} with {seats} starts.");
                }
            }
        }
        var world = new WorldSettings(Geography: Geography.IslandRealms);
        var sim = New(rules, 42, world: world, allComputer: true);
        var homes = sim.Terrain.Capitals;
        foreach (var a in homes)
            if (homes.Any(b => a != b && sim.SameShore(a, b))) throw new InvalidOperationException("A home island has a land bridge.");

        Simulation? mirror = null;
        var stages = new HashSet<RaidStage>();
        int owner = -1, transport = 0;
        bool tested = false;
        while (sim.Day < 190)
        {
            sim.Advance();
            mirror?.Advance();
            if (owner < 0)
            {
                var first = sim.State.Nations.FirstOrDefault(n => n.Raid is not null);
                if (first?.Raid is null) continue;
                owner = first.Id;
                transport = first.Raid.Ship;
            }
            var plan = sim.State.Nations[owner].Raid;
            if (plan is null)
            {
                var ship = sim.State.Vessels[transport];
                if (mirror?.Save() != sim.Save() || ship.Passengers.Length > 0 || sim.Docked(ship, ship.HomePort) is null ||
                    !tested || !Enum.GetValues<RaidStage>().All(stages.Contains) ||
                    !sim.State.History.Any(e => e.Subject == transport && e.Cause == "Troops evacuated from shore"))
                    throw new InvalidOperationException($"Coastal raid ended on day {sim.Day} after {string.Join(", ", stages)}. " +
                        $"Passengers {ship.Passengers.Length}, replay {mirror?.Save() == sim.Save()}, " +
                        $"events {string.Join(" / ", sim.State.History.Where(e => e.Subject == transport).TakeLast(8).Select(e => e.Cause))}.");
                Console.WriteLine($"Day {sim.Day} verified autonomous muster, crossing, assault, pickup and return, with a reload at each phase.");
                return;
            }
            if (stages.Add(plan.Stage))
            {
                string saved = sim.Save();
                if (mirror is not null && mirror.Save() != saved)
                    throw new InvalidOperationException($"Raid replay diverged at {plan.Stage}.");
                mirror = Load(rules, saved);
            }
            if (tested || plan.Stage != RaidStage.Crossing) continue;
            var vessel = sim.State.Vessels[transport];
            if (vessel.Moving) continue;
            // Test the same real manifest without changing the live replay.
            Load(rules, sim.Save()).VerifyGuardedLanding(owner);
            Load(rules, sim.Save()).VerifyBeachRecall(owner);
            var branch = Load(rules, sim.Save());
            var boat = branch.State.Vessels[transport];
            int count = boat.Passengers.Length;
            if (count < 3 || branch.LandRaid(plan.Enemy, transport) is null)
                throw new InvalidOperationException("Invalid force or foreign control.");
            branch.State.World = world with { Diplomacy = true };
            if (branch.LandRaid(owner, transport) is null) throw new InvalidOperationException("Peacetime landing allowed.");
            var country = branch.State.Nations[owner];
            branch.ReviewRaid(country, country.Raid!, branch.Population(owner));
            if (country.Raid?.Stage != RaidStage.Returning || boat.Passengers.Length != count || !boat.Moving)
                throw new InvalidOperationException("Peace did not recall the loaded transport.");
            branch = Load(rules, sim.Save());
            boat = branch.State.Vessels[transport];
            var patrol = branch.PatrolFixture(plan.Enemy, VesselKind.Escort, boat.Position);
            if (branch.LandRaid(owner, transport) is null) throw new InvalidOperationException("Blockaded landing allowed.");
            branch.State.Vessels.Remove(patrol.Id);
            branch.State.World = world with { LocalStores = true };
            foreach (int i in boat.Passengers) branch.State.Citizens[i].Rations = 0;
            if (branch.LandRaid(owner, transport) is null || boat.Passengers.Length != count)
                throw new InvalidOperationException("Unprovisioned troops went ashore.");
            foreach (int i in boat.Passengers) branch.State.Citizens[i].Rations = branch.RationCapacity;
            var soldiers = boat.Passengers.Select(i => branch.State.Citizens[i]).ToArray();
            if (branch.LandRaid(owner, transport) is not null || boat.Moving || boat.Passengers.Length > 0 ||
                soldiers.Any(p => p.Embarked != 0 || !branch.BeachAccess(owner, boat.Position, p.Position) ||
                    soldiers.Any(q => q != p && p.Position.DistanceTo(q.Position) < .65f)))
                throw new InvalidOperationException("Player landing did not put each soldier on separate reachable ground.");
            if (branch.RecoverTroops(owner, transport, plan.Troops.Concat(plan.Troops)) != count ||
                branch.RecoverTroops(owner, transport, plan.Troops) != 0)
                throw new InvalidOperationException("Supplied landing or selective extraction failed.");
            tested = true;
        }
        throw new InvalidOperationException("No autonomous homecoming in the island scenario.");
    }
}
