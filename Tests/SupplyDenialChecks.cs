namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifySupplyDenial(Balance rules)
    {
        static void Require(bool valid, string reason)
        {
            if (!valid) throw new InvalidOperationException(reason);
        }
        foreach (bool local in new[] { true, false })
        {
            var sim = New(rules, 42, world: new WorldSettings(LocalStores: local, Diplomacy: true, LivingPopulation: true));
            foreach (var country in sim.State.Nations) country.Computer = false;
            var owner = sim.State.Nations[0];
            var town = sim.State.Settlements.Values.Single(t => t.Nation == 0);
            var hall = sim.State.Buildings[town.AnchorBuilding];
            var store = sim.AddBuilding(0, BuildingKind.Warehouse, hall.Position + new Point(-16, 10), 1);
            store.Settlement = town.Id;
            var locals = sim.State.Citizens.Values.Where(c => c.Nation == 0).ToArray();
            var employee = locals[0];
            employee.Workplace = store.Id;
            float happy = employee.Happiness, initial = owner.Amount(Resource.Wood);
            if (local)
            {
                store.Inventory = new float[Nation.ResourceCount];
                store.Inventory[(int)Resource.Wood] = 18;
                hall.Inventory![(int)Resource.Wood] -= 18;
                locals[1].Supply = new SupplyAssignment { Site = hall.Id, Source = store.Id, Material = Resource.Wood, Quantity = 3 };
                locals[2].Supply = new SupplyAssignment { Site = hall.Id, Source = store.Id, Material = Resource.Wood, Quantity = 2, Collected = true };
                locals[2].Cargo = 2;
                locals[2].CargoKind = Resource.Wood;
                locals[2].CargoAlreadyCounted = true;
                hall.Inventory[(int)Resource.Wood] -= 2;
                sim.TransferFromStores(0, Resource.Wood, 2);
            }
            Require(sim.ReviewScorchedEarth(0, town.Id, store.Id) is null, "Peacetime action refused");
            Require(sim.DeclareWar(0, 2, "Frontier") is null, "War fixture");
            town.OccupationDays = 1;
            town.OccupyingNation = 2;
            var reviewed = sim.ReviewScorchedEarth(0, town.Id, store.Id)!;
            Require(reviewed is not null && sim.ReviewScorchedEarth(1, town.Id, store.Id) is null &&
                sim.ReviewScorchedEarth(0, town.Id, hall.Id) is null, "Owner, town and production restrictions");
            town.OccupationDays = 0;
            Require(sim.ConfirmScorchedEarth(0, reviewed!) is not null, "A relieved siege invalidates confirmation");
            town.OccupationDays = 1;
            employee.Workplace = 0;
            Require(sim.ConfirmScorchedEarth(0, reviewed!) is not null, "Changes in civilian cost require fresh review");
            employee.Workplace = store.Id;
            float trust = sim.Attitude(2, 0).Trust;
            Require(sim.ConfirmScorchedEarth(0, reviewed!) is null && sim.ConfirmScorchedEarth(0, reviewed!) is not null,
                "Apply only once");
            Require(sim.State.Ruins[store.Id].Scorched && employee.Happiness == happy - 15 && employee.Workplace == 0 &&
                sim.ScorchPenalty(town) == 12 && sim.Attitude(2, 0).Trust < trust &&
                owner.Amount(Resource.Wood) == initial - (local ? 20 : 0), "Ruin, jobs, trust and actual stock");
            Require(!local || locals[1].Supply is null && locals[2].Cargo == 2 && locals[2].Supply?.Collected == true,
                "Uncollected promises are released, physical cargo stays");
            var copy = Load(rules, sim.Save());
            var saved = copy.State.Settlements[town.Id];
            Require(copy.ScorchPenalty(saved) == 12, "Scorched site persists");
            Require(copy.Rebuild(0, store.Id) is null, "Rebuild on the same site");
            var construction = copy.State.Buildings[copy.State.Ruins[store.Id].RestoredBy];
            Require(copy.ScorchPenalty(saved) == 12, "Placing a blueprint is not recovery");
            construction.Progress = 1;
            Require(copy.ScorchPenalty(saved) == 3, "Rebuilding reduces remaining cost");
            copy.State.Tick += (long)rules.SecondsPerDay * rules.TickRate * 12;
            Require(copy.ScorchPenalty(saved) == 0, "Recovery completes");
        }
        Console.WriteLine("Confirmed supply denial, inventory, civilians, jobs, diplomatic memory, reload and recovery passed.");
    }
}
