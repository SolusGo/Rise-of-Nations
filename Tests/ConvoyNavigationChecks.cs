namespace Sovereign.Core;

public sealed partial class Simulation
{
    private Vessel PatrolFixture(int nation, VesselKind kind, Point at)
    {
        int[] crew = State.Citizens.Values.Where(c => c.Nation == nation && c.Health > 0 && c.Embarked == 0 &&
                c.Unit is null && c.Adult && !c.Reserved && c.Cargo == 0 && c.Supply is null && c.Id != State.Nations[nation].Leader?.Citizen)
            .Take(Rules.Vessels[kind].Crew).Select(c => c.Id).ToArray();
        if (crew.Length != Rules.Vessels[kind].Crew) throw new InvalidOperationException("No crew for the test vessel.");
        var ship = new Vessel { Nation = nation, Id = State.NextId++, Kind = kind, Health = Rules.Vessels[kind].Health,
            Position = at, Crew = crew };
        State.Vessels.Add(ship.Id, ship);
        foreach (var id in crew)
        {
            var person = State.Citizens[id];
            Release(person);
            person.Embarked = ship.Id;
            person.Position = at;
        }
        return ship;
    }

    internal static void VerifyPatrolDetour(Balance rules)
    {
        var sim = New(rules, 42, world: new WorldSettings(Reconnaissance: true, Geography: Geography.Archipelago));
        sim.State.Nations[0].Computer = true;
        // Find an unobserved, open lane with room for a detour on either side.
        Point centre = default;
        for (float y = 32 - sim.Terrain.Half; y < sim.Terrain.Half - 32 && centre == default; y += 8)
        for (float x = 42 - sim.Terrain.Half; x < sim.Terrain.Half - 42; x += 8)
        {
            var p = new Point(x, y);
            if (sim.VisibilityAt(0, p) == Sight.Visible || !Enumerable.Range(-4, 9).All(i =>
                sim.Water.Clear(p + new Point(-38, i * 6), p + new Point(38, i * 6)))) continue;
            centre = p;
            break;
        }
        if (centre == default) throw new InvalidOperationException("No open-water lane.");
        var start = centre + new Point(-36, 0);
        var end = centre + new Point(36, 0);
        var ship = sim.PatrolFixture(0, VesselKind.CargoShip, start);
        var enemy = sim.PatrolFixture(1, VesselKind.Escort, centre);
        ship.Path = [end];
        sim.State.Nations[0].Expedition = new IslandExpedition { Ship = ship.Id, Sailed = true };
        sim.Survey();
        sim.CheckConvoyCourse(ship);
        if (sim.VisibilityAt(0, centre) == Sight.Visible || ship.Path.Count != 1 || ship.Path[0] != end)
            throw new InvalidOperationException("A hidden patrol must not influence the initial route.");
        bool turned = false;
        for (int i = 0; i < 25 * rules.TickRate && ship.Moving; i++)
        {
            sim.Survey();
            sim.AdvanceVessels(true);
            if (!turned && ship.Path.Count > 1)
            {
                if (sim.VisibilityAt(0, centre) != Sight.Visible) throw new InvalidOperationException("Detour without a sighting.");
                turned = true;
                var manual = Load(rules, sim.Save());
                manual.State.Nations[0].Computer = false;
                manual.State.Nations[0].Expedition = null;
                manual.Survey();
                var hull = manual.State.Vessels[ship.Id];
                if (manual.SetPatrolAvoidance(1, ship.Id, true) || manual.SetPatrolAvoidance(1, enemy.Id, true) ||
                    !manual.Sail(0, ship.Id, centre) || !manual.SetPatrolAvoidance(0, ship.Id, true) || hull.Moving)
                    throw new InvalidOperationException("Opting in must stop a blocked order without taking over a foreign or armed vessel.");
                if (!manual.Sail(0, ship.Id, end) || manual.Sail(0, ship.Id, centre) || !hull.Moving ||
                    hull.Path[^1] != end || !Load(rules, manual.Save()).State.Vessels[ship.Id].AvoidPatrols)
                    throw new InvalidOperationException("A rejected route lost a valid manual course or saved preference.");
                if (!manual.SetPatrolAvoidance(0, ship.Id, false) || !manual.Sail(0, ship.Id, centre))
                    throw new InvalidOperationException("Disabling avoidance should restore manual movement.");
            }
            if (ship.Position.DistanceTo(centre) <= rules.Vessels[enemy.Kind].Range || !sim.Water.Open(ship.Position))
                throw new InvalidOperationException("The transport entered the patrol's firing lane.");
        }
        if (!turned || ship.Moving || ship.Position != end || ship.Health != rules.Vessels[ship.Kind].Health)
            throw new InvalidOperationException("The transport failed to sail around a newly sighted patrol.");
        ship.Position = centre + new Point(18, 0);
        sim.Survey();
        if (sim.VisibilityAt(0, centre) != Sight.Visible || sim.ConvoyRoute(0, start, end).Count <= 1)
            throw new InvalidOperationException("The active patrol did not close the direct lane.");
        enemy.Crew = [];
        if (sim.ConvoyRoute(0, start, end).Count != 1)
            throw new InvalidOperationException("An abandoned vessel must not close a lane.");
        Console.WriteLine("Hidden ship, sighting, safe passage, uncrewed patrol and exact arrival verified.");
    }

    internal static void VerifyLandingRecall(Balance rules, string saved, int id, int[] party)
    {
        var sim = Load(rules, saved);
        var ship = sim.State.Vessels[id];
        var plan = sim.State.Nations[ship.Nation].Expedition!;
        Point port = ship.Position;
        var guard = sim.PatrolFixture(ship.Nation, VesselKind.Escort, port);
        guard.HomePort = ship.HomePort;
        sim.ProtectShipment(ship);
        if (guard.Escort != new EscortDuty(ship.Id, true)) throw new InvalidOperationException("Guard did not join the charter.");
        for (int i = 0; i < rules.TickRate * 2 && ship.Moving; i++) sim.Advance();
        Point at = ship.Position;
        if (at.DistanceTo(port) < 5 || !ship.Moving) throw new InvalidOperationException("Expected a real voyage in progress.");
        var enemy = sim.PatrolFixture(0, VesselKind.Escort, ship.Path[^1]);
        int conflict = sim.State.NextDiplomaticId++;
        sim.State.Wars.Add(conflict, new War { Id = conflict, Declarer = 0, Defender = ship.Nation,
            Attackers = [0], Defenders = [ship.Nation], Since = sim.Day, Goal = "Contested shore" });
        sim.RefreshPeople();
        sim.Survey();
        var hold = ship.Hold.ToArray();
        for (int i = 0; i < 40 * rules.TickRate && !plan.Returning && ship.Moving; i++)
            sim.Advance();
        if (guard.Escort?.Ship != ship.Id || !sim.State.History.Any(e => e.Subject == id &&
            e.Cause == "Recalled after hostile ships cut the sea route") || !plan.Returning || plan.Landing > 0 || !ship.Moving || ship.Path[^1].DistanceTo(port) > 4 ||
            !ship.Hold.SequenceEqual(hold) || !ship.Passengers.SequenceEqual(party) || ship.Health != rules.Vessels[ship.Kind].Health)
            throw new InvalidOperationException($"Blocked shore lost the party or cargo. Returning {plan.Returning}, moving {ship.Moving}, health {ship.Health}, seen {sim.VisibilityAt(ship.Nation, enemy.Position)}.");
        var mirror = Load(rules, sim.Save());
        int limit = sim.Day + 12;
        while (sim.Day < limit && (sim.State.Nations[ship.Nation].Expedition is not null || guard.Escort is not null || guard.Moving))
        {
            sim.Advance();
            mirror.Advance();
        }
        if (sim.Save() != mirror.Save() || guard.Escort is not null || guard.Moving || guard.Position.DistanceTo(port) > 4 ||
            ship.Hold.Sum() > .001f || ship.Passengers.Length > 0 ||
            party.Any(p => sim.State.Citizens[p].Embarked != 0) || plan.Landing != 0)
            throw new InvalidOperationException("A blockade recall failed to deliver the original party home across reload.");
        Console.WriteLine($"Day {sim.Day} verified escorted recall from a blockaded shore, homecoming, guard release and replay.");
    }
}
