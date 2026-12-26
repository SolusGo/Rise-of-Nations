namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifyFreightCarts(Balance rules)
    {
        static void Check(bool ok, string why)
        {
            if (!ok) throw new InvalidOperationException(why);
        }
        var sim = New(rules, 42, world: new WorldSettings(LocalStores: true));
        foreach (var country in sim.State.Nations) country.Computer = false;
        var owner = sim.State.Nations[0];
        var source = sim.State.Buildings.Values.Single(b => b.Nation == 0);
        var store = sim.AddBuilding(0, BuildingKind.Warehouse, source.Position + new Point(-16, 10), 1);
        var crew = sim.State.Citizens.Values.Where(c => c.Nation == 0 && c.Id != owner.Leader?.Citizen).ToArray();
        var driver = crew[0];
        const Resource wood = Resource.Wood;
        float total = owner.Amount(wood);
        double treasury = owner.Treasury;
        Check(sim.AssignFreight(0, crew.Take(2).Select(c => c.Id), source.Id, store.Id, wood, 5, 34, true) == 2,
            "Assign two wagon teams");
        Check(owner.Treasury == treasury, "No payment before loading");
        foreach (var worker in crew.Take(2))
        {
            worker.Position = sim.Entrance(source, worker.Id);
            sim.CarryFreight(worker, worker.Freight!);
        }
        Check(driver.CartInUse && driver.Cargo == 28 && GuardedCargo(driver) && !crew[1].CartInUse &&
            crew[1].Cargo == 6 && owner.Treasury == treasury - CartFee && owner.Amount(wood) == total - 34,
            "Capped cart and pack share demand, with one hire charge");
        Check(TeamSpeed(1) < 1 && TeamSpeed(1.5f) > 1.5f, "Cart road advantage");
        var lost = Load(rules, sim.Save());
        // With no heirs the driver's personal savings revert to the treasury.
        lost.State.Citizens[driver.Id].Health = 0;
        lost.RemoveCasualties();
        Check(lost.State.Nations[0].Amount(wood) == total - 34 && lost.State.Nations[0].Treasury == treasury - CartFee + driver.Wealth,
            "A lost team is neither refunded nor charged twice");
        var copy = Load(rules, sim.Save());
        Check(copy.State.Citizens[driver.Id].CartInUse && copy.State.Citizens[driver.Id].Freight!.HireCarts, "Cart save");
        for (int t = 0; t < rules.TickRate * 35 && sim.LocalStock(store, wood) < 34; t++)
        {
            sim.Advance();
            copy.Advance();
        }
        Check(sim.LocalStock(store, wood) == 34 && !driver.CartInUse && owner.Amount(wood) == total && sim.Save() == copy.Save(),
            "Wagon and pack unload exactly once across save and resume");
        owner.SetTreasury(1);
        driver.Position = sim.Entrance(source, driver.Id);
        driver.Freight!.Target = 80;
        sim.CarryFreight(driver, driver.Freight);
        Check(!driver.CartInUse && driver.Cargo == 10 && owner.Treasury == 1, "Fallback to pack with no treasury");
        var carrier = crew[2];
        var company = sim.FormCompany(0, Enumerable.Range(0, 9).Select(_ =>
        {
            var unit = sim.AddCitizen(0, owner.Capital + new Point(0, 17), 23);
            unit.Unit = UnitKind.Infantry;
            unit.Rations = 0;
            return unit.Id;
        }).ToArray(), "Teamsters")!;
        company.HireCarts = true;
        owner.SetTreasury(company.ReserveTreasury + CartFee);
        carrier.Position = sim.Entrance(source, carrier.Id);
        Check(sim.AssignCompanySupply(0, [carrier.Id], source.Id, company.Id) == 1, "Assign company team");
        sim.CarryRations(carrier, carrier.Resupply!);
        Check(carrier.CartInUse && carrier.Cargo > 20 && owner.Treasury == company.ReserveTreasury,
            "Company cart uses one team and respects reserve");
        sim.Release(carrier);
        Check(!carrier.CartInUse && carrier.Cargo > 20, "Release keeps the physical load without retaining a team");
    }
}
