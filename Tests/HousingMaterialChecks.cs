namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifyHousingMaterials(Balance rules)
    {
        foreach (bool local in new[] { false, true })
        foreach (var missing in new[] { Resource.Stone, Resource.Wood })
        {
            var game = New(rules, 42, world: WorldSettings.Standard with { LocalStores = local });
            var nation = game.State.Nations[0];
            var hall = game.State.Buildings.Values.First(b => b.Nation == 0);
            var people = game.State.Citizens.Values.Where(c => c.Nation == 0).ToList();
            var quarry = game.AddBuilding(0, BuildingKind.Quarry, nation.Capital + new Point(10, 0), 1);
            var forest = game.AddBuilding(0, BuildingKind.LumberCamp, nation.Capital + new Point(-10, 0), 1);
            var job = missing == Resource.Stone ? quarry : forest;
            var donor = job == quarry ? forest : quarry;
            List<Building> sites = [hall, quarry, forest];
            hall.HousingCapacity = 3;
            nation.Stock[(int)missing] = 0;
            if (local) hall.Inventory![(int)missing] = 0;
            foreach (var c in people)
            {
                c.Workplace = donor.Id;
                c.Activity = Activity.Idle;
            }
            game.RefreshAssignments();
            nation.CrowdedDays = CampaignDate.DaysPerYear;
            void Review(int expected, string branch)
            {
                game.RecoverHousingMaterials(nation, sites, people);
                if (game.Workers(job.Id) != expected || game.Workers(donor.Id) != people.Count - expected ||
                    people.Count(c => c.Workplace == job.Id) != expected || nation.Amount(missing) != 0)
                    throw new InvalidOperationException($"Housing materials {missing}, local {local}, {branch}, " +
                        $"staffed {game.Workers(job.Id)} of {expected}.");
            }

            Review(0, "human");
            nation.Computer = true;
            nation.CrowdedDays--;
            Review(0, "short congestion");
            nation.CrowdedDays++;
            nation.MealCoverage = .8f;
            Review(0, "food shortage");
            nation.MealCoverage = 1;
            donor.MinimumWorkers = people.Count;
            Review(0, "protected workplace");
            donor.MinimumWorkers = 0;
            job.MaximumWorkers = 0;
            Review(0, "closed vacancy");
            job.MaximumWorkers = null;
            foreach (var c in people) c.PendingTasks = [new WorkerTask(c.Position)];
            Review(0, "queued orders");
            foreach (var c in people) c.PendingTasks = null;
            people[0].Cargo = 1;
            people[1].WorkOrder = WorkerOrder.Hold;
            Review(1, "reopen");
            Review(1, "already staffed");
            if (people[0].Workplace != donor.Id || people[0].Cargo != 1 || people[1].Workplace != donor.Id ||
                people[1].WorkOrder != WorkerOrder.Hold || people.Single(c => c.Workplace == job.Id).Id == nation.Leader?.Citizen)
                throw new InvalidOperationException("Housing relief interrupted a protected worker.");
        }
        Console.WriteLine("Housing material recovery respects manual orders, queues, leaders, loads and staffing limits.");
    }
}
