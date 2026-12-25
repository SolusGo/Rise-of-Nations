namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifyCoastalSurvey(Balance rules)
    {
        var settings = new WorldSettings(Geography: Geography.IslandRealms, LocalStores: true, Reconnaissance: true);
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
                    throw new InvalidOperationException("Coastal raid ended without a consistent evacuation and return.");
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
            if (branch.LandRaid(owner, transport) is not null || boat.Passengers.Length > 0 ||
                branch.RecoverTroops(owner, transport, plan.Troops.Concat(plan.Troops)) != count ||
                branch.RecoverTroops(owner, transport, plan.Troops) != 0)
                throw new InvalidOperationException("Supplied landing or selective extraction failed.");
            tested = true;
        }
        throw new InvalidOperationException("No autonomous homecoming in the island scenario.");
    }
}
