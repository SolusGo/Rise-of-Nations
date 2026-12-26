namespace Sovereign.Core;
public sealed partial class Simulation
{
    internal static void VerifyFieldEquipment(Balance rules)
    {
        static void Check(bool ok, string why)
        {
            if (!ok) throw new InvalidOperationException(why);
        }
        var world = New(rules, 42, world: new WorldSettings(LocalStores: true));
        foreach (var country in world.State.Nations) country.Computer = false;
        var depot = world.State.Buildings.Values.Single(b => b.Nation == 0);
        var people = world.State.Citizens.Values.Where(c => c.Nation == 0 && c.Id != world.State.Nations[0].Leader?.Citizen).ToArray();
        var bow = people[0];
        var runner = people[1];
        var enemy = world.State.Citizens.Values.First(c => c.Nation == 1);
        bow.Unit = UnitKind.Archer;
        bow.Stance = SoldierStance.Defend;
        bow.Order = Order.Hold;
        bow.Rations = world.RationCapacity;
        bow.Position = world.State.Nations[0].Capital + new Point(0, 18);
        enemy.Position = bow.Position + new Point(6, 0);
        enemy.Health = 100;
        bow.ShotsUsed = Quiver - 1;
        world.RefreshPeople();
        var strikes = new List<CombatStrike>();
        world.Strike += strikes.Add;
        world.ResolveCombat();
        Check(strikes.Count == 1 && strikes[0].Ranged && enemy.Health < 100 && Arrows(bow) == 0 && bow.EquipmentWear == 1,
            "A legal archer strike uses one arrow");
        bow.NextAttack = 0;
        world.ResolveCombat();
        Check(strikes.Count == 1 && Arrows(bow) == 0, "No ranged attacks with an empty quiver");
        enemy.Position = bow.Position + new Point(.9f, 0);
        world.RefreshPeople();
        world.ResolveCombat();
        Check(strikes.Count == 2 && !strikes[^1].Ranged && Arrows(bow) == 0 && bow.EquipmentWear == 2,
            "Unarmed archers can defend in melee");
        var company = world.FormCompany(0, [bow.Id], "Larch guard")!;
        Point door = world.Entrance(depot, runner.Id);
        runner.Position = door;
        Check(world.AssignCompanySupply(0, [runner.Id], depot.Id, company.Id) == 1, "Assign kit carrier");
        var hungry = Load(rules, world.Save());
        var hauler = hungry.State.Citizens[runner.Id];
        hungry.State.Citizens[bow.Id].Rations = 0;
        hungry.CarryRations(hauler, hauler.Resupply!);
        Check(hauler.CargoKind == Resource.Food && hauler.Cargo > 0, "A missed meal outranks arrows");
        float wood = world.State.Nations[0].Amount(Resource.Wood);
        world.CarryRations(runner, runner.Resupply!);
        Check(runner.CargoKind == Resource.Wood && runner.Cargo == 2 && runner.CargoAlreadyCounted &&
            world.State.Nations[0].Amount(Resource.Wood) == wood - 2 && world.InspectEquipment(company).Wood == 2 &&
            world.InspectEquipment(company).Empty == 1, "Exact wood load in transit with no early receipt");
        var lost = Load(rules, world.Save());
        lost.State.Citizens[runner.Id].Health = 0;
        lost.RemoveCasualties();
        Check(lost.State.Nations[0].Amount(Resource.Wood) == wood - 2 && lost.State.Companies[company.Id].FoodLostInTransit == 0 &&
            lost.State.History.Any(e => e.Kind == HistoricalEventKind.MilitarySupply && e.Subject == runner.Id),
            "A lost load is recorded separately and charged once");
        var resumed = Load(rules, world.Save());
        foreach (var sim in new[] { world, resumed })
        {
            var courier = sim.State.Citizens[runner.Id];
            courier.Position = bow.Position;
            sim.CarryRations(courier, courier.Resupply!);
            sim.CarryRations(courier, courier.Resupply!);
            Check(courier.Cargo == 0 && !courier.CargoAlreadyCounted && Arrows(sim.State.Citizens[bow.Id]) == Quiver &&
                sim.State.Nations[0].Amount(Resource.Wood) == wood - 2, "Equipment delivery after reload");
        }
        Check(world.Save() == resumed.Save(), "Reload preserves wear, ammunition, stocks and carriage");
        bow.EquipmentWear = MaximumWear;
        bow.Position = world.BuildingEntrance(depot);
        depot.Inventory![(int)Resource.Tools] = 1;
        world.RecountLocalStocks();
        world.RefitAtDepot(bow);
        Check(bow.EquipmentWear == 0 && world.State.Nations[0].Amount(Resource.Tools) == 0, "A tool restores the kit");
        var classic = New(rules, 42);
        var national = classic.State.Citizens.Values.First();
        national.Unit = UnitKind.Archer;
        for (int i = 0; i < 32; i++) classic.UseEquipment(national, true);
        Check(national.ShotsUsed == 0 && national.EquipmentWear == 0, "Classic pooled campaigns retain their original combat rules");
        Console.WriteLine("Arrows, melee, kit repair, food priority, death in transit, pooled combat and saved deliveries passed.");
    }
}
