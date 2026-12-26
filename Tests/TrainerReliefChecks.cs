namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifyTrainerRelief(Balance rules)
    {
        var game = New(rules, 42, world: new WorldSettings(LocalStores: true));
        var nation = game.State.Nations[0];
        game.State.Tick = (long)(12 * rules.SecondsPerDay * rules.TickRate);
        game.State.LastDay = game.Day - 1;
        var hall = game.State.Buildings.Values.First(b => b.Nation == 0);
        var yard = game.AddBuilding(0, BuildingKind.Barracks, hall.Position + new Point(10, 0), 1);
        var door = game.BuildingEntrance(hall);
        var first = game.AddCitizen(0, door + new Point(2, 2), 35);
        var second = game.AddCitizen(0, door + new Point(3, 2), 32);
        foreach (var trainer in new[] { first, second })
        {
            trainer.Home = hall.Id;
            trainer.Workplace = yard.Id;
            trainer.RestedDay = game.Day - 9;
            trainer.Activity = Activity.GoingHome;
            game.FollowRoute(trainer, door, [door]);
            trainer.TrafficWait = 24;
        }
        var recruit = game.AddCitizen(0, door, 25);
        recruit.Position = game.Entrance(yard, recruit.Id);
        recruit.Reserved = true;
        recruit.Activity = Activity.Training;
        var course = new Training { Citizen = recruit.Id, Kind = UnitKind.Infantry, Progress = .5f };
        yard.Queue.Add(course);
        var spare = game.AddCitizen(0, game.BuildingEntrance(yard) + new Point(0, 6), 21);
        spare.RestedDay = game.Day - 1;
        var start = spare.Position;
        Citizen[] people = [first, second, recruit, spare];
        game.RefreshAssignments();
        game.RefreshPeople();
        void Unchanged()
        {
            game.RelieveTrainers(nation, [yard], people);
            if (game.Workers(yard.Id) != 2 || first.Workplace != yard.Id || second.Workplace != yard.Id ||
                spare.Workplace != 0 || spare.Moving || !first.Moving || course.Progress != .5f)
                throw new InvalidOperationException("An ineligible trainer swap changed the crew or the queue.");
        }

        nation.Computer = false;
        Unchanged();
        nation.Computer = true;
        second.RestedDay = game.Day - 1;
        Unchanged();
        second.RestedDay = game.Day - 9;
        first.Cargo = 1;
        Unchanged();
        first.Cargo = 0;
        spare.WorkOrder = WorkerOrder.Hold;
        Unchanged();
        spare.WorkOrder = WorkerOrder.Automatic;
        spare.Supply = new SupplyAssignment { Source = hall.Id, Site = yard.Id, Material = Resource.Food, Quantity = 1 };
        Unchanged();
        spare.Supply = null;
        nation.Administration.FreeWorkers = 1;
        Unchanged();
        nation.Administration.FreeWorkers = 0;
        spare.Position = first.Position;
        Unchanged();
        spare.Position = start;
        yard.BlockAutomaticCrew = true;
        Unchanged();
        yard.BlockAutomaticCrew = false;

        game.RelieveTrainers(nation, [yard], people);
        game.AdvanceTraining();
        if (game.Workers(yard.Id) != 2 || first.Workplace != 0 || second.Workplace != yard.Id ||
            !game.ReturningForRest(nation, first) || !first.Moving || first.Destination != door || first.TrafficWait != 24 ||
            spare.Workplace != yard.Id || spare.Position != start || !spare.Moving || spare.Activity != Activity.GoingToWork ||
            course.Progress != .5f)
            throw new InvalidOperationException("A relief instructor must walk to work while the first instructor continues home.");

        var copy = Load(rules, game.Save());
        for (int i = 0; i < 10 * rules.TickRate && course.Progress == .5f; i++)
        {
            game.Advance();
            copy.Advance();
        }
        if (course.Progress <= .5f || spare.Activity != Activity.Working || !game.OnDuty(yard) ||
            copy.Workers(yard.Id) != 2 || game.Save() != copy.Save())
            throw new InvalidOperationException("The relief shift did not train the waiting recruit identically after loading.");
    }
}
