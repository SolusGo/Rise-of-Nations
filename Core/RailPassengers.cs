namespace Sovereign.Core;

public sealed partial class Simulation
{
    public const int CoachCapacity = 8;

    public bool DomesticRail(RailLine line) =>
        RailStation(line.Nation, line.From) && RailStation(line.Nation, line.To);

    private static int Platform(FreightTrain train, RailLine line) => train.Returning ? line.To : line.From;

    public string? AttachCoach(int nation, int trainId)
    {
        if(HasAges&&!State.Nations[nation].Research.Completed.Contains("passenger-rail"))return "Study Passenger rail first";
        if (!State.Trains.TryGetValue(trainId, out var train) || train.Passengers is not null ||
            !State.Railways.TryGetValue(train.Line, out var line) || line.Nation != nation || !DomesticRail(line) ||
            train.Moving || train.TreatyId != 0 || line.Construction < 1)
            return "Choose a stopped domestic train without a coach";
        var station = State.Buildings[Platform(train, line)];
        var cost = new Dictionary<Resource, float> { [Resource.Wood] = 12, [Resource.Steel] = 6, [Resource.Tools] = 3 };
        if (!CanPayNearby(nation, cost, station.Position)) return "Bring 12 wood, 6 steel and 3 tools near the train";
        foreach (var (kind, amount) in cost) SpendNear(nation, kind, amount, station.Position);
        train.Passengers = [];
        return null;
    }

    public int BoardTrain(int nation, int trainId, IEnumerable<int> selection)
    {
        if (!State.Trains.TryGetValue(trainId, out var train) || train.Moving || train.TreatyId != 0 ||
            train.Passengers is null || train.WaitingToUnload || !State.Railways.TryGetValue(train.Line, out var line) ||
            line.Nation != nation || !DomesticRail(line) || DispatchTrack(line) is null) return 0;
        var station = State.Buildings[Platform(train, line)];
        var entry = BuildingEntrance(station);
        var destination = BuildingEntrance(State.Buildings[train.Returning ? line.From : line.To]);
        int boarded = 0;
        foreach (int id in selection.Distinct().Order())
        {
            if (train.Passengers.Length >= CoachCapacity) break;
            if (!State.Citizens.TryGetValue(id, out var person) || person.Health <= 0 || person.Nation != nation ||
                person.Embarked != 0 || person.Reserved || person.AgentMission != 0 || person.Migration is { Transport: > 0 } or { Weather: not null } ||
                person.Cargo > .001f ||
                person.Activity == Activity.Fighting || person.Position.DistanceTo(entry) > 7 ||
                person.Workplace == station.Id && Workers(station.Id) <= 1 ||
                person.Unit is not null && HasDiplomacy && Demilitarised(nation, destination)) continue;
            if (person.Position.DistanceTo(entry) > .8f)
            {
                var approach = TravelRoute(person.Position, entry, nation);
                if (approach.Count == 0 || TravelCost(person.Position, approach) > 10) continue;
            }
            var relocation = person.Migration;
            if (person.Unit is not null) Command(nation, [id], Order.Hold, person.Position, Formation.Column);
            Release(person);
            person.Migration = relocation;
            person.GatherTarget = null;
            person.PendingTasks = null;
            person.WorkOrder = relocation is not null || State.Nations[nation].Computer ? WorkerOrder.Automatic : WorkerOrder.Hold;
            person.Embarked = train.Id;
            person.Activity = Activity.Resting;
            person.Position = entry;
            train.Passengers = [.. train.Passengers, id];
            boarded++;
        }
        return boarded;
    }

    private void BoardMigrants(FreightTrain train, RailLine line, Building station)
    {
        if (train.Passengers!.Length >= CoachCapacity) return;
        Point entry = BuildingEntrance(station);
        Point exit = BuildingEntrance(State.Buildings[train.Returning ? line.From : line.To]);
        foreach (var person in _people.Around(entry, 7))
        {
            if (person.Embarked != 0 || person.Nation != line.Nation || person.Migration is not { Transport: 0, Weather: null } move ||
                !State.Buildings.TryGetValue(move.Destination, out var home) || home.Nation != line.Nation ||
                person.Position.DistanceTo(entry) > 7) continue;
            Point goal = HomePosition(home, person.Id);
            var lastLeg = TravelRoute(exit, goal, line.Nation);
            if (lastLeg.Count == 0) continue;
            float ride = line.Length / 13 + (person.Position.DistanceTo(entry) + TravelCost(exit, lastLeg)) / Rules.WalkingSpeed;
            var walk = TravelRoute(person.Position, goal, line.Nation);
            if (walk.Count > 0 && ride + 1 >= TravelCost(person.Position, walk) / Rules.WalkingSpeed) continue;
            BoardTrain(line.Nation, train.Id, [person.Id]);
            if (train.Passengers.Length >= CoachCapacity) break;
        }
    }

    public int LeaveTrain(int nation, int trainId)
    {
        if (!State.Trains.TryGetValue(trainId, out var train) || train.Moving || train.Passengers is not { Length: > 0 } ||
            !State.Railways.TryGetValue(train.Line, out var line) || line.Nation != nation) return 0;
        return UnloadCoach(train, line);
    }

    private int UnloadCoach(FreightTrain train, RailLine line)
    {
        var platform = State.Buildings.GetValueOrDefault(Platform(train, line));
        var stayed = new List<int>();
        int left = 0;
        foreach (int id in train.Passengers!)
        {
            if (!State.Citizens.TryGetValue(id, out var rider) || rider.Health <= 0 || rider.Embarked != train.Id) continue;
            Point ground = platform is { Health: > 0 } ? Entrance(platform, id) : TrainLocation(train);
            ground = AccessiblePoint(rider.Nation, ground, 5, rider.Position);
            if (!Terrain.Walkable(ground) || BlocksMovement(rider.Nation, ground))
            {
                stayed.Add(id);
                continue;
            }
            rider.Embarked = 0;
            rider.Position = rider.Destination = rider.OrderPoint = ground;
            rider.Activity = rider.Migration is not null ? Activity.Migrating :
                rider.Unit is null ? Activity.Idle : Activity.Guarding;
            left++;
        }
        train.Passengers = stayed.ToArray();
        if (train.WaitingToUnload) train.PassengerTrips += left;
        if (stayed.Count == 0) train.WaitingToUnload = false;
        return left;
    }
}
