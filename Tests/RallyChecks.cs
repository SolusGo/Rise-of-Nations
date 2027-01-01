using Sovereign.Core;

internal static class RallyChecks
{
    private static void Check(bool pass, string message)
    {
        if (!pass) throw new InvalidOperationException(message);
    }

    public static void Run(Balance rules)
    {
        foreach (bool local in new[] { false, true })
        {
            var sim = Simulation.New(rules, 42, world: new(LocalStores: local));
            var hall = sim.State.Buildings.Values.First(b => b.Nation == 0 && b.Kind == BuildingKind.TownHall);
            var flag = hall.Position + new Point(16, 0);
            var workers = sim.IdleWorkers(0).ToArray();
            var held = workers[0];
            held.WorkOrder = WorkerOrder.Hold;
            var start = held.Position;
            Check(sim.SetRallyPoint(0, hall.Id, flag) == null && sim.SetRallyPoint(1, hall.Id, flag) != null &&
                sim.SetRallyPoint(0, hall.Id, new Point(999,999)) != null &&
                sim.SetRallyPoint(0, hall.Id, flag, kind: UnitKind.Scout) != null &&
                sim.RallyFor(hall)?.Position == flag, "Civic flag placement, access and invalid orders");
            for (int i=0; i<rules.TickRate; i++) sim.Advance();
            var walking = workers.FirstOrDefault(w => w.WorkerRallySite == hall.Id && w.Moving);
            Check(walking != null && sim.IdleWorkers(0).Contains(walking) && sim.AvailableForAssignment(walking, 0),
                "Workers heading for the flag must still be available");
            var copy = Simulation.Load(rules, sim.Save());
            var traveller = copy.State.Citizens[walking!.Id];
            Check(copy.SetRallyPoint(0, hall.Id, flag, disabled:true) == null, "Pause flag");
            for (int i=0; i<rules.TickRate; i++) copy.Advance();
            Check(traveller.WorkerRallySite == 0 && copy.RallyFor(copy.State.Buildings[hall.Id])?.Disabled == true,
                "Pausing did not release the walk");
            Check(sim.Place(0, BuildingKind.House, hall.Position + new Point(-11, 0), out var issue), issue);
            var house = sim.State.Buildings.Values.Last();
            Check(sim.SetRallyPoint(0, house.Id, flag) != null, "Unfinished site set a flag");
            sim.SetManualConstructionStaffing(0, true);
            Check(sim.Builders(house) > 0 && workers.All(w => w.Workplace == 0 || w.WorkerRallySite == 0),
                "Auto work failed to interrupt a rally");
            Check(copy.SetRallyPoint(0, hall.Id, flag) == null, "Resume flag");
            for (int i=0; i<rules.TickRate*8; i++) copy.Advance();
            var resident = copy.State.Citizens[held.Id];
            Check(resident.Position == start && resident.WorkOrder == WorkerOrder.Hold, "Held worker moved");
            Check(traveller.Position.DistanceTo(flag) < 3.5f, $"Did not arrive · {traveller.Position.DistanceTo(flag)} m");
            var retarget = hall.Position + new Point(1, 15);
            Check(copy.SetRallyPoint(0, hall.Id, retarget) == null, "Retarget");
            for (int i=0; i<rules.TickRate*2; i++) copy.Advance();
            Check(traveller.Moving && traveller.Destination.DistanceTo(retarget) < 3, "Rally did not move");
            Check(copy.SetRallyPoint(0, hall.Id, null) == null && copy.RallyFor(copy.State.Buildings[hall.Id]) == null, "Clear");
            Console.WriteLine($"PASS worker rally, held workers, Auto work, pause, reload, resume, travel and retarget · local {local}");

            foreach (bool food in new[] { false, true })
            {
                var game = Simulation.New(rules, 42, world: new(LocalStores:local, Food: food ? new() {Automatic=false} : null));
                var owner = game.State.Nations[0];
                var depot = game.State.Buildings.Values.First(b => b.Nation == 0 && b.Kind == BuildingKind.TownHall);
                var scout = game.IdleWorkers(0).First();
                scout.Unit = UnitKind.Scout;
                scout.Position = depot.Position + new Point(24,0);
                var old = owner.Amount(Resource.Food);
                Check(game.PackScouts(0, [scout.Id], 60).Filled == 0, "Distant scout packed");
                scout.Position = game.BuildingEntrance(depot);
                Check(game.PackScouts(1, [scout.Id], 60).Filled == 0 && game.PackScouts(0, [scout.Id], 61).Filled == 0,
                    "Ownership or pack limit");
                var first = game.PackScouts(0, [scout.Id,scout.Id], 15);
                var second = game.PackScouts(0, [scout.Id], 60);
                Check(first.Filled == 1 && second.Filled == 1 && Math.Abs(scout.Rations - 60*rules.Meal) < .01f &&
                    Math.Abs(old - owner.Amount(Resource.Food) - scout.Rations) < .01f &&
                    game.PackScouts(0, [scout.Id], 30).Filled == 0 && game.PackTarget(scout)==game.RationCapacity,
                    $"Scout pack accounting · {local}/{food} {scout.Rations} food");
                if (local) Check(Math.Abs(game.LocalStock(depot, Resource.Food)-owner.Amount(Resource.Food))<.01f, "Depot balance");
                var loaded = Simulation.Load(rules, game.Save());
                var packed = loaded.State.Citizens[scout.Id];
                Check(packed.Rations == scout.Rations, "Pack lost on reload");
                while (loaded.Day < 2) loaded.Advance();
                Check(Math.Abs(packed.Rations - (scout.Rations - rules.Meal)) < .01f && packed.Hunger == 0,
                    $"Incorrect meal · {packed.Rations} food and {packed.Hunger} hunger");
                if (!local && !food)
                    Check(Math.Abs(old - scout.Rations - 4*rules.Meal - loaded.State.Nations[0].Amount(Resource.Food))<.01f,
                        "Scout ate twice from shared totals");
                if (food)
                {
                    var plan = game.FoodPlan(0);
                    plan.ReleaseReserve = false;
                    plan.EmergencyDays = 12;
                    float reserve = plan.EmergencyDays * rules.Meal * game.Population(0);
                    var secondScout = game.IdleWorkers(0).First();
                    secondScout.Unit = UnitKind.Scout;
                    secondScout.Position = game.BuildingEntrance(depot);
                    var partial = game.PackScouts(0, [secondScout.Id], 60);
                    Check(partial.Food > 0 && partial.Food < 60 * rules.Meal &&
                        Math.Abs(owner.Amount(Resource.Food) - reserve) < .01f &&
                        game.PackScouts(0, [secondScout.Id], 60).Filled == 0, "Emergency reserve or partial refill");
                }
                Console.WriteLine($"PASS 60-day scout pack, top-ups, daily meal and reload · local {local}, detailed food {food}");
            }
        }
    }
}
