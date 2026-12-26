namespace Sovereign.Core;

public sealed partial class Simulation
{
    private IEnumerable<Vessel> RescueBoats(Vessel wreck) =>
        State.Vessels.Values.Where(ship => ship != wreck && ship.Ferry is null && ship.Nation == wreck.Nation && ship.Health > 0 &&
            ship.Passengers.Length < Rules.Vessels[ship.Kind].Seats && ship.Position.DistanceTo(wreck.Position) <= 6 &&
            HasCrew(ship) && Water.Clear(ship.Position, wreck.Position))
        .OrderBy(ship => ship.Position.DistanceTo(wreck.Position)).ThenBy(ship => ship.Id);

    private void RescueAboard(Vessel wreck, Vessel boat, Citizen person)
    {
        boat.Passengers = [.. boat.Passengers, person.Id];
        person.RescuedFrom = wreck.Id;
        person.Embarked = boat.Id;
        person.Position = boat.Position;
        person.Activity = Activity.Resting;
        Record(HistoricalEventKind.Rescue, person.Nation, person.Id, person.PersonalName, wreck.Position,
            $"Rescued from {Rules.Vessels[wreck.Kind].Name} #{wreck.Id} by {Rules.Vessels[boat.Kind].Name} #{boat.Id}", boat.Id);
    }

    private void RescueSurvivors(Vessel wreck)
    {
        var boats = RescueBoats(wreck).ToArray();
        int rescued = 0, lost = 0;
        foreach (int id in wreck.Passengers.Concat(wreck.Crew).Distinct())
        {
            if (!State.Citizens.TryGetValue(id, out var person) || person.Health <= 0 || person.Embarked != wreck.Id) continue;
            var boat = boats.FirstOrDefault(ship => ship.Nation == person.Nation &&
                ship.Passengers.Length < Rules.Vessels[ship.Kind].Seats);
            if (boat is null)
            {
                person.Health = 0;
                person.Position = wreck.Position;
                person.DeathCause = "Lost at sea";
                lost++;
                continue;
            }
            RescueAboard(wreck, boat, person);
            rescued++;
        }
        string message = $"{Rules.Vessels[wreck.Kind].Name} #{wreck.Id} sank · {rescued} rescued · {lost} lost at sea";
        Record(HistoricalEventKind.Voyage, wreck.Nation, wreck.Id, Rules.Vessels[wreck.Kind].Name,
            wreck.Position, message, value: rescued);
        Tell(wreck.Nation, message);
    }

    public int SurvivorsAboard(Vessel ship) => ship.Passengers.Count(id =>
        State.Citizens.TryGetValue(id, out var person) && person.Health > 0 && person.Embarked == ship.Id && person.RescuedFrom > 0);

    private void LandSurvivors(Vessel ship)
    {
        if (ship.Moving || SurvivorsAboard(ship) == 0) return;
        bool mayDivert = State.Nations[ship.Nation].Computer && ship.Escort is null && ship.Commerce is null && !ship.ReservedForPassage &&
            !ship.Patrolling && !State.Wars.Values.Any(w => w.Ended is null && w.BlockadeShip == ship.Id);
        foreach (var port in State.Buildings.Values.Where(b => b.Nation == ship.Nation &&
                     b.Health > 0 && b.Complete && IsPort(b.Kind))
                 .OrderBy(b => ship.Position.DistanceTo(b.Position)).ThenBy(b => b.Id))
        {
            if (Berth(port.Position) is not Point berth || NavalBlockade(ship.Nation, berth)) continue;
            if (ship.Position.DistanceTo(berth) <= 3.8f && Water.Clear(ship.Position, berth))
            {
                int landed = LandPassengers(ship, port, rescuedOnly: true);
                if (landed > 0) Tell(ship.Nation, $"Ship #{ship.Id} brought {landed} survivors ashore.");
                return;
            }
            if (mayDivert && Tick % (4 * Rules.TickRate) == 0 && SetCourse(ship, berth)) return;
        }
    }
}
