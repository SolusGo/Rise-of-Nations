namespace Sovereign.Core;

public enum PopulationMap { Off, Residents, Present }
public enum PopulationPresence { Resident, Civilian, Traveller, Military, Passenger, DockedPassenger }
public readonly record struct PopulationSample(Point Position, PopulationPresence Presence);

public sealed partial class Simulation
{
    public IEnumerable<PopulationSample> PopulationSurvey(int viewer, PopulationMap map)
    {
        if (map == PopulationMap.Off) yield break;
        Dictionary<int, PopulationPresence> passengerStatus = [];
        foreach (var person in State.Citizens.Values)
        {
            if (person.Health <= 0) continue;
            bool privateData = viewer < 0 || person.Nation == viewer;
            if (map == PopulationMap.Residents)
            {
                if (privateData && State.Buildings.TryGetValue(person.Home, out var home) && home.Complete && home.Health > 0)
                    yield return new PopulationSample(home.Position, PopulationPresence.Resident);
                continue;
            }

            if (person.Embarked != 0)
            {
                if (privateData && State.Trains.TryGetValue(person.Embarked, out var train))
                    yield return new PopulationSample(TrainLocation(train), PopulationPresence.Passenger);
                if (privateData && State.Vessels.TryGetValue(person.Embarked, out var vessel) && vessel.Health > 0)
                {
                    if (!passengerStatus.TryGetValue(vessel.Id, out var status))
                    {
                        bool docked = !vessel.Moving && State.Buildings.Values.Any(port => port.Complete && port.Health > 0 &&
                            IsPort(port.Kind) && port.Position.DistanceTo(vessel.Position) <= 12);
                        passengerStatus[vessel.Id] = status = docked ? PopulationPresence.DockedPassenger : PopulationPresence.Passenger;
                    }
                    yield return new PopulationSample(vessel.Position, status);
                }
                continue;
            }

            if (!CanSeeCitizen(viewer, person)) continue;
            PopulationPresence presence = person.Unit is not null ? PopulationPresence.Military :
                privateData && person.Migration is not null ? PopulationPresence.Traveller : PopulationPresence.Civilian;
            yield return new PopulationSample(person.Position, presence);
        }
    }
}
