namespace Sovereign.Core;

internal static class NavalOrderChecks
{
    internal static void Run(Balance rules)
    {
        int previous = rules.StartingCitizens;
        try
        {
            rules.StartingCitizens = 16;
            var simulation = Simulation.New(rules, 42, world: new WorldSettings(Geography: Geography.Archipelago));
            simulation.VerifySeaOrders();
            Console.WriteLine("Naval course editing, arrival, legacy paths, pause, blocked convoy, ownership and cargo passed.");
        }
        finally { rules.StartingCitizens = previous; }
    }
}

public sealed partial class Simulation
{
    internal void VerifySeaOrders()
    {
        static void Require(bool passed, string reason)
        {
            if (!passed) throw new InvalidOperationException("Naval orders · " + reason);
        }
        var start = Enumerable.Range(1, 50000).Select(i => Point.Polar(i * 2.399963f, MathF.Sqrt(i)))
            .First(p => Water.Clear(p, p + new Point(38,0)));
        var a = start + new Point(10, 0);
        var b = start + new Point(20, 0);
        var c = start + new Point(30, 0);
        var land = State.Nations[0].Capital;
        var ship = PatrolFixture(0, VesselKind.CargoShip, start);
        int id = ship.Id;
        var crew = ship.Crew.ToArray();
        ship.Hold[(int)Resource.Wood] = 2;
        var passenger = AddCitizen(0,start,23);
        ship.Passengers = [passenger.Id];
        passenger.Embarked = id;
        Require(SailingSpeed(ship) > 0, "Speed estimate");

        // A pre-update save can store a concatenated course containing turns.
        ship.Path = [start, a, b];
        ship.Waypoint = 1;
        var legacy = Load(Rules,Save());
        var old = legacy.State.Vessels[id];
        Require(old.SeaOrders == null && legacy.ExtendCourse(0,id,c) == null && old.Waypoint == 1 &&
            old.Path.SequenceEqual([start,a,b]) && old.SeaOrders?.Single() == c, "Legacy voyage rerouted");
        Require(SailTo(0,id,a) == null && ExtendCourse(0,id,c) == null &&
            InsertSeaOrder(0,id,0,b) == null && ship.Path[^1] == a &&
            ship.SeaOrders!.SequenceEqual([b,c]), "Insert before a pending stop");
        Require(EditSeaOrder(0,id,1,0) == null && ship.SeaOrders!.SequenceEqual([c,b]) &&
            EditSeaOrder(0,id,1,1,start) == null && EditSeaOrder(0,id,0,-1) == null &&
            ship.SeaOrders!.SequenceEqual([start]), "Reorder, replace or remove");
        string unchanged = Save();
        Require(SailTo(0,id,land) != null && ExtendCourse(0,id,land) != null &&
            InsertSeaOrder(0,id,-1,b) != null && EditSeaOrder(0,id,0,0,land) != null &&
            EditSeaOrder(0,id,9,0) != null && CancelSeaOrder(1,id,true) != null &&
            ClearSeaQueue(1,id) != null && Save() == unchanged, "Rejected order changed state");
        Require(PauseSeaQueue(0,id,true) == null, "Pause");
        var replay = Load(Rules,Save());
        var copy = replay.State.Vessels[id];
        for (int i = 0; i < 30*Rules.TickRate; i++)
        {
            AdvanceVessels(false);
            replay.AdvanceVessels(false);
        }
        Require(ship.Position == a && !ship.Moving && ship.PauseSeaOrders && copy.PauseSeaOrders &&
            ship.Position == copy.Position && ship.SeaOrders!.SequenceEqual(copy.SeaOrders!), "Pause or reload");
        Require(PauseSeaQueue(0,id,false) == null && ship.Moving && ship.Path[^1] == start &&
            ExtendCourse(0,id,b) == null && ExtendCourse(0,id,c) == null && CancelSeaOrder(0,id) == null &&
            ship.Path[^1] == b && ship.SeaOrders!.Single() == c, "Resume and skip current leg");
        for (int i = 0; i < 30*Rules.TickRate && ship.Moving; i++) AdvanceVessels(false);
        Require(ship.Position == c && ship.SeaOrders == null && !ship.PauseSeaOrders && !ship.Moving,
            "Sailing queue did not complete");
        Require(ExtendCourse(0,id,b) == null && ship.Moving, "Append to idle vessel did not depart");
        for (int i = 0; i < MaxSeaOrders; i++)
            Require(ExtendCourse(0,id,i%2 == 0 ? a : c) == null, "Could not fill queue");
        Require(ExtendCourse(0,id,start) != null && ship.SeaOrders!.Count == MaxSeaOrders, "Queue over capacity");

        // A new threat on the current target must hold the entire course,
        // including all eight queued stops, until the player retries it.
        var enemy = PatrolFixture(1,VesselKind.Escort,b);
        RefreshPeople();
        Survey();
        Require(SetPatrolAvoidance(0,id,true) && !ship.Moving && ship.SeaBlock != null &&
            ship.PauseSeaOrders && ship.SeaOrders!.Count == MaxSeaOrders + 1 && ship.SeaOrders[0] == b,
            "A sighted patrol bypassed or lost the blocked leg");
        var held = Load(Rules,Save()).State.Vessels[id];
        Require(held.PauseSeaOrders && held.SeaOrders!.SequenceEqual(ship.SeaOrders!) &&
            held.SeaBlock == ship.SeaBlock && PauseSeaQueue(0,id,false) != null && !ship.Moving,
            "Blocked leg lost on reload or resumed despite danger");
        enemy.Health = 0;
        Require(PauseSeaQueue(0,id,false) == null && ship.Moving && ship.Path[^1] == b &&
            ship.SeaBlock == null && ship.SeaOrders!.Count == MaxSeaOrders, "Safe resume");
        Require(ClearSeaQueue(0,id) == null && ship.Moving && ship.SeaOrders == null, "Clear pending");
        enemy.Health = Rules.Vessels[enemy.Kind].Health;
        CheckConvoyCourse(ship);
        Require(!ship.Moving && ship.SeaBlock != null && ship.SeaOrders?.Single() == b,
            "A blocked single leg must remain available to retry");
        enemy.Health = 0;
        Require(PauseSeaQueue(0,id,false) == null && ExtendCourse(0,id,a) == null &&
            SailTo(0,id,start) == null && ship.SeaOrders == null &&
            ship.Path[^1] == start && CancelSeaOrder(0,id,true) == null && !ship.Moving, "Replace and clear");
        Require(ship.Hold[(int)Resource.Wood] == 2 && ship.Crew.SequenceEqual(crew) &&
            ship.Passengers.SequenceEqual([passenger.Id]) && passenger.Embarked == id, "Manifest changed");
        ship.Repair = new(1, 1);
        Require(SailTo(0,id,a) != null && ship.Repair != null, "Repair was overwritten");
        ship.Repair = null;
        ship.Commerce = new(1,2,3);
        Require(ExtendCourse(0,id,a) != null && ship.Commerce != null, "Contract hijacked");
        Require(CanReplaceSeaDuty(0,id) && !CanReplaceSeaDuty(1,id) && ReplaceSeaDuty(0,id,land) != null &&
            ship.Commerce != null && ReplaceSeaDuty(0,id,start) == null && ship.Commerce == null &&
            ship.Hold[(int)Resource.Wood] == 2 && ship.Passengers.SequenceEqual([passenger.Id]) &&
            !CanReplaceSeaDuty(0,id) && CancelSeaOrder(0,id,true) == null, "Confirmed sailing takeover");
        ship.Ferry = new(1,2,[passenger.Id]);
        Require(CancelSeaOrder(0,id,true) != null && SailTo(0,id,b) != null && ship.Ferry != null &&
            !CanReplaceSeaDuty(0,id) && ReplaceSeaDuty(0,id,start) != null, "Ferry hijacked");
        ship.Ferry = null;
        var scout = PatrolFixture(0,VesselKind.CoastalScout,a);
        Require(OrderSeaPatrol(0,scout.Id,c) == null && SailTo(0,scout.Id,b) != null &&
            ExtendCourse(0,scout.Id,b) != null && scout.Patrolling, "Patrol replaced by queue");
        scout.DefendingPort = 5;
        Require(!CanReplaceSeaDuty(0,scout.Id) && ReplaceSeaDuty(0,scout.Id,b) != null && scout.Patrolling,
            "Defence assignment overridden");
        scout.DefendingPort = 0;
        ship.SeaOrders = [land,b];
        var cleaned = Load(Rules,Save()).State.Vessels[id];
        Require(cleaned.SeaOrders?.Single() == b, "Stale land stop retained on load");
    }
}
