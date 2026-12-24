namespace Sovereign.Core;

public sealed record CompanySupply(int Depot, int Company);

public sealed partial class Simulation
{
    private bool UsesFieldRations(Citizen c) => HasLocalInventories && c.Unit is not null && c.Embarked == 0;
    public float RationCapacity => Rules.Meal * 4;

    public int AssignCompanySupply(int nation, IEnumerable<int> workers, int depotId, int companyId)
    {
        if (!HasLocalInventories || !State.Companies.TryGetValue(companyId, out var company) || company.Nation != nation ||
            !State.Buildings.TryGetValue(depotId, out var store) || store.Nation != nation || DepotCapacity(store, Resource.Food) <= 0 ||
            company.Members.Length == 0) return 0;
        int assigned = 0;
        foreach (int id in workers.Distinct())
        {
            if (!State.Citizens.TryGetValue(id, out var worker) || !CanOrder(worker, nation) || worker.Cargo > .001f ||
                TravelRoute(worker.Position, Entrance(store, id), nation).Count == 0) continue;
            Release(worker);
            worker.WorkOrder = WorkerOrder.Resupply;
            worker.Resupply = new CompanySupply(depotId, companyId);
            assigned++;
        }
        return assigned;
    }

    private void ResupplyAtDepots()
    {
        if (!HasLocalInventories) return;
        foreach (var soldier in State.Citizens.Values)
        {
            if (soldier.Health <= 0 || !UsesFieldRations(soldier) || soldier.Rations >= Rules.Meal * 2) continue;
            var depot = _sites.Around(soldier.Position, 11).Where(site => site.Nation == soldier.Nation &&
                    DepotCapacity(site, Resource.Food) > 0 && LocalStock(site, Resource.Food) > .01f)
                .Select(site => (Site: site, Door: BuildingEntrance(site)))
                .Where(site => site.Door.DistanceTo(soldier.Position) <= 4.5f && Navigation.Clear(soldier.Position, site.Door, TravelBarrier(soldier.Nation)))
                .OrderBy(site => site.Door.DistanceTo(soldier.Position)).ThenBy(site => site.Site.Id).FirstOrDefault();
            if (depot.Site is not null) soldier.Rations += CollectRations(depot.Site, RationCapacity - soldier.Rations);
        }
    }

    private float CollectRations(Building depot, float requested)
    {
        float amount = Math.Min(requested, Math.Max(0, LocalStock(depot, Resource.Food) - ReservedAt(depot.Id, Resource.Food)));
        if (amount <= 0) return 0;
        depot.Inventory![(int)Resource.Food] -= amount;
        State.Nations[depot.Nation].Stock[(int)Resource.Food] -= amount;
        return amount;
    }

    private void CarryRations(Citizen worker, CompanySupply assignment)
    {
        if (!State.Buildings.TryGetValue(assignment.Depot, out var depot) || depot.Nation != worker.Nation ||
            DepotCapacity(depot, Resource.Food) <= 0 || !State.Companies.TryGetValue(assignment.Company, out var company) ||
            company.Nation != worker.Nation || company.Members.Length == 0)
        {
            UnassignFreight(worker, "A company or supply depot is unavailable");
            return;
        }
        var needy = company.Members.Where(State.Citizens.ContainsKey).Select(id => State.Citizens[id])
            .Where(c => c.Health > 0 && UsesFieldRations(c) && c.Rations <= RationCapacity - .1f)
            .OrderBy(c => c.Rations).ThenBy(c => c.Id).ToArray();
        if (needy.Length == 0) { worker.NextAction = Time + 1; return; }
        if (worker.Cargo <= .01f)
        {
            if (!ReachSupply(worker, Entrance(depot, worker.Id)))
            {
                if (worker.RouteFailures >= 3) UnassignFreight(worker, "The company supply depot cannot be reached");
                return;
            }
            worker.CargoKind = Resource.Food;
            worker.Cargo = CollectRations(depot, Math.Min(10 + ShippingBonus(worker.Nation), needy.Sum(c => RationCapacity - c.Rations)));
            worker.CargoAlreadyCounted = worker.Cargo > 0;
            worker.Activity = worker.Cargo > 0 ? Activity.Hauling : Activity.Idle;
            if (worker.Cargo <= .01f) worker.NextAction = Time + 1.5f;
            return;
        }
        foreach (var soldier in needy.Where(c => c.Position.DistanceTo(worker.Position) <= 3 &&
            Navigation.Clear(worker.Position, c.Position, TravelBarrier(worker.Nation))))
        {
            float moved = Math.Min(worker.Cargo, RationCapacity - soldier.Rations);
            soldier.Rations += moved;
            worker.Cargo -= moved;
        }
        if (worker.Cargo <= .01f)
        {
            worker.CargoAlreadyCounted = false;
            worker.NextAction = Time + .6f;
            return;
        }
        var front = needy.Where(c => c.Rations <= RationCapacity - .1f).MinBy(c => c.Position.DistanceTo(worker.Position));
        if (front is null) { worker.NextAction = Time + 1; return; }
        worker.Activity = Activity.Hauling;
        if (!Travel(worker, AccessiblePoint(worker.Nation, front.Position, 2.5f, worker.Position)) && worker.RouteFailures >= 3)
            UnassignFreight(worker, "The supply carrier cannot reach the company");
    }
}
