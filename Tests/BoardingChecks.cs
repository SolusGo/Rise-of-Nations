namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifyBoarding(Balance rules, string transit, int shipId, int sourceId, int treaty)
    {
        static void Check(bool ok, string reason)
        {
            if (!ok) throw new InvalidOperationException(reason);
        }
        var sim = Load(rules, transit);
        var cargo = sim.State.Vessels[shipId];
        var original = cargo.Crew;
        var source = sim.State.Buildings[sourceId];
        Point berth = sim.Berth(source.Position)!.Value;
        var coast = sim.Terrain.OffshoreIslandCentres.SelectMany(centre => Enumerable.Range(0, 180)
                .Select(i => centre + Point.Polar(i * 2.399963f, MathF.Sqrt(i) * 1.12f)))
            .First(p => sim.Terrain.Walkable(p) && sim.State.Buildings.Values.All(b => b.Position.DistanceTo(p) > 25) &&
                sim.Berth(p) is Point water && sim.Water.Route(berth, water).Count > 0);
        var port = sim.AddBuilding(2, BuildingKind.Dock, coast, 1);
        port.Inventory = new float[Nation.ResourceCount];
        sim.State.RoadRevision++;
        Vessel Launch(Simulation run, int nation, VesselKind kind, Point position)
        {
            var vessel = new Vessel { Id = run.State.NextId++, Nation = nation, Kind = kind, Position = position,
                Health = rules.Vessels[kind].Health, HomePort = nation == 2 ? port.Id : source.Id };
            vessel.Crew = Enumerable.Range(0, rules.Vessels[kind].Crew).Select(_ =>
            {
                var person = run.AddCitizen(nation, position, 32);
                person.Embarked = vessel.Id;
                return person.Id;
            }).ToArray();
            run.State.Vessels.Add(vessel.Id, vessel);
            return vessel;
        }

        var guard = Launch(sim, 0, VesselKind.Escort, berth);
        var raider = Launch(sim, 2, VesselKind.Warship, berth);
        cargo.Health = 60;
        cargo.Position = berth;
        cargo.Path.Clear();
        cargo.Waypoint = 0;
        sim.State.Tick += 1; // Isolate a combat review between trade service ticks.
        Check(!sim.SetBoarding(0, raider.Id, true) && !sim.SetBoarding(0, cargo.Id, true) &&
            sim.SetBoarding(2, raider.Id, true), "Only the owner of a warship can order boarding");
        sim.AdvanceVessels(true);
        Check(cargo.Health == 60 && cargo.Nation == 0, "Peaceful shipping was disturbed");
        Check(sim.DeclareWar(2, 0, "Intercept iron cargo") is null &&
            sim.OrderEscort(0, guard.Id, cargo.Id) is null, "Starting the interception");
        sim.AdvanceVessels(true);
        Check(cargo.Health == 60 && cargo.Nation == 0 && guard.Health < rules.Vessels[guard.Kind].Health,
            "Close escort failed to prevent capture");
        guard.Position = sim.Berth(coast)!.Value;
        guard.Escort = new EscortDuty(shipId, false);
        string before = sim.Save();
        Point sea = Enumerable.Range(0, 128).Select(i => berth + Point.Polar(i * 2.399963f, 12))
            .First(p => sim.Water.Clear(berth, p));

        foreach (var branch in new[] { "distance", "intact", "passenger", "opt-out", "short", "no rescue", "rescue", "automatic" })
        {
            var run = Load(rules, before);
            var ship = run.State.Vessels[shipId];
            var enemy = run.State.Vessels[raider.Id];
            Vessel? boat = null;
            if (branch == "distance") enemy.Position = sea;
            if (branch == "intact") ship.Health = 130;
            if (branch == "passenger")
            {
                var passenger = run.AddCitizen(0, berth, 22);
                passenger.Embarked = shipId;
                ship.Passengers = [passenger.Id];
            }
            if (branch is "opt-out" or "automatic") run.SetBoarding(2, enemy.Id, false);
            if (branch == "automatic") run.State.Nations[2].Computer = true;
            if (branch == "short") run.State.Citizens[enemy.Crew[0]].Health = 0;
            if (branch is "no rescue" or "rescue") enemy.Position = ship.Position = sea;
            if (branch == "rescue") boat = Launch(run, 0, VesselKind.TroopTransport, sea);
            run.AdvanceVessels(true);
            if (boat is not null)
            {
                Check(ship.Nation == 2 && run.SurvivorsAboard(boat) == original.Length &&
                    original.All(id => run.State.Citizens[id].Embarked == boat.Id), "Crew did not reach the rescue vessel");
            }
            else if (branch == "automatic") Check(ship.Nation == 2, "AI missed an eligible prize");
            else Check(ship.Nation == 0 && original.SequenceEqual(ship.Crew) && ship.Health < (branch == "intact" ? 130 : 60),
                "Invalid boarding or missing normal attack in " + branch);
        }
        guard.Position = Enumerable.Range(0, 256).Select(i => berth + Point.Polar(i * 2.399963f, 35))
            .First(p => sim.Water.Open(p) && p.DistanceTo(sim.Berth(coast)!.Value) > 25);
        sim.AdvanceVessels(true);
        Check(guard.Escort is null, "Former escort continued guarding a hostile ship");
        Check(cargo.Nation == 2 && cargo.Health == 60 && cargo.Commerce is { Prize: true } && cargo.Moving &&
            cargo.Crew.Length == 2 && raider.Crew.Length == 2 && cargo.Crew.All(id =>
                sim.State.Citizens[id].Embarked == shipId && !raider.Crew.Contains(id)) &&
            original.All(id => sim.State.Citizens[id].Embarked == 0 && sim.State.Citizens[id].Nation == 0),
            "Capture did not preserve the hull, split the crews and start the return voyage");
        Check(!sim.Sail(0, shipId, berth) && cargo.Hold.Sum() == 3 && sim.LocalStock(port, Resource.Iron) == 0,
            "Ownership or physical cargo changed before landing");
        var refit = Load(rules, sim.Save());
        var warship = refit.State.Vessels[raider.Id];
        int[] relief = Enumerable.Range(0, 3).Select(_ =>
        {
            var person = refit.AddCitizen(2, warship.Position, 23);
            person.Embarked = warship.Id;
            return person.Id;
        }).ToArray();
        warship.Passengers = relief;
        refit.State.Citizens[relief[0]].RescuedFrom = 99;
        Check(refit.StaffFromPassengers(0, warship.Id) == 0 && refit.StaffFromPassengers(2, warship.Id) == 2 &&
            refit.StaffFromPassengers(2, warship.Id) == 0 && warship.Crew.Length == 4 &&
            warship.Passengers.SequenceEqual(relief.Take(1)), "Replacements must be eligible passengers and fill only vacancies");
        var stranded = Load(rules, sim.Save());
        stranded.State.Buildings[port.Id].Health = 0;
        for (int i = 0; i < rules.TickRate * 2; i++) stranded.Advance();
        Check(stranded.State.Vessels[shipId].Commerce is { Prize: true, Origin: 0 } &&
            stranded.State.Vessels[shipId].Hold.Sum() == 3, "Captured cargo vanished after port loss");
        var replay = Load(rules, sim.Save());
        for (int i = 0; i < rules.SecondsPerDay * rules.TickRate * 10 && cargo.Commerce is not null; i++)
        {
            sim.Advance();
            replay.Advance();
        }
        Check(cargo.Commerce is null && cargo.Hold.Sum() == 0 && sim.LocalStock(port, Resource.Iron) == 3 &&
            sim.State.Treaties[treaty].IronDelivered == 0 && sim.Save() == replay.Save() &&
            sim.State.History.Count(e => e.Subject == shipId && e.Cause.StartsWith("Captured ship #")) == 1 &&
            !sim.KnownHistory(1).Any(e => e.Subject == shipId && e.Cause.Contains("captured")),
            "Prize delivery must unload once, record no trade, preserve privacy and match replay");
        Console.WriteLine("Warship boarding, screening, crew evacuation, port loss, prize cargo and reload passed.");
    }
}
