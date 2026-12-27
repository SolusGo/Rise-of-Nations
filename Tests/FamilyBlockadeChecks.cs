namespace Sovereign.Core;

public sealed partial class Simulation
{
    // Continue the real booked voyage. Place the opposing fleet only after
    // departure, so both ports close while the family is already at sea.
    private void VerifyFamilyBlockade(int transport, int origin, int landing, int home)
    {
        static void Check(bool ok, string why)
        {
            if (!ok) throw new InvalidOperationException(why);
        }
        var ferry = State.Vessels[transport];
        var passengers = ferry.Passengers.ToArray();
        var dock = State.Buildings[origin];
        Point start = Berth(dock.Position)!.Value;
        Point end = Berth(State.Buildings[landing].Position)!.Value;
        int ticks = (int)(Rules.TickRate * Rules.SecondsPerDay);
        for (int i = 0; i < 3 * ticks && ferry.Position.DistanceTo(start) < 32; i++) Advance();
        Check(ferry.Moving && ferry.Position.DistanceTo(end) > 25, "Need room for the blockade outside gun range.");
        Vessel PlaceShip(int owner, Point at, VesselKind kind)
        {
            var ship = new Vessel { Id = State.NextId++, Nation = owner, Position = at, Kind = kind, Health = Rules.Vessels[kind].Health };
            State.Vessels.Add(ship.Id, ship);
            for (int i = 0; i < Rules.Vessels[kind].Crew; i++)
            {
                var sailor = AddCitizen(owner, at, 29);
                sailor.Embarked = ship.Id;
                ship.Crew = [.. ship.Crew, sailor.Id];
            }
            return ship;
        }
        var tender = PlaceShip(0, start, VesselKind.CargoShip);
        const int supply = 24;
        dock.Inventory ??= new float[Nation.ResourceCount];
        dock.Inventory[(int)Resource.Food] += supply;
        State.Nations[0].Stock[(int)Resource.Food] += supply;
        Check(TransferShipCargo(0, tender.Id, origin, Resource.Food, supply, true) == supply, "Relief was not loaded.");
        PlaceShip(2, start, VesselKind.Warship);
        var picket = PlaceShip(2, end, VesselKind.Warship);
        Check(NavalBlockade(0, start) && NavalBlockade(0, end), "Both berths must be under fire.");
        for (int i = 0; i < Rules.TickRate; i++) Advance();
        Check(!ferry.Moving && ferry.Ferry is { Recalled: false } && ReservedBedsByHome().GetValueOrDefault(home) == 2,
            "A temporary two-port blockade discarded a legal household booking.");
        tender.Position = ferry.Position;
        Check(HouseholdJourneys(0).Single() is { Problem: "Waiting offshore", Beds: 2 }, "No offshore warning.");
        Check(!SetFamilyRelief(1, ferry.Id, tender.Id) && !SetFamilyRelief(0, ferry.Id, picket.Id) &&
            SetFamilyRelief(0, ferry.Id, tender.Id), "Standing relief needs a nearby friendly cargo ship.");
        var paused = Load(Rules, Save());
        paused.State.Nations[0].Administration.Paused = true;
        foreach (int id in passengers) paused.State.Citizens[id].Rations = Rules.Meal;
        for (int i = 0; i < Rules.TickRate; i++) paused.Advance();
        Check(paused.State.Vessels[tender.Id].Hold[(int)Resource.Food] == supply, "Paused administration used cargo.");
        paused.State.Nations[0].Administration.Paused = false;
        paused.State.Vessels[tender.Id].Position = start;
        for (int i = 0; i < Rules.TickRate; i++) paused.Advance();
        Check(paused.State.Vessels[ferry.Id].Ferry?.ReliefShip == 0 &&
            paused.State.Vessels[tender.Id].Hold[(int)Resource.Food] == supply, "Aid persisted beyond the rendezvous.");
        var twin = Load(Rules, Save());
        for (int i = 0; i < 8; i++)
        {
            int current = Day;
            while (Day == current) { Advance(); twin.Advance(); }
            Check(ferry.Passengers.SequenceEqual(passengers) && ReservedBedsByHome().GetValueOrDefault(home) == 2 &&
                passengers.All(id => State.Citizens[id].Hunger == 0) && twin.Save() == Save(),
                $"Day {Day} · interrupted passage, missing meals or diverging reload.");
            twin = Load(Rules, Save());
        }
        float sent = supply - tender.Hold[(int)Resource.Food];
        Check(sent > 0 && State.Nations[0].Stock[(int)Resource.Food] >= 0, "Missing relief or negative stores.");
        foreach (var sim in new[] { this, twin }) sim.State.Vessels[picket.Id].Health = 0;
        for (int i = 0; i < 9 * ticks && State.Citizens[passengers[0]].Migration != null; i++)
        {
            Advance();
            twin.Advance();
        }
        Check(ferry.Ferry == null && ferry.Passengers.Length == 0 &&
            passengers.All(id => State.Citizens[id].Home == home && State.Citizens[id].Nation == 1) &&
            Save() == twin.Save(), "Reopening the receiving berth did not finish the family voyage.");
        Console.WriteLine($"PASS eight days under blockade, {sent:0.##} food from ship #{tender.Id}, two reserved beds and arrival together.");
    }
}
