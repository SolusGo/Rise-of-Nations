namespace Sovereign.Core;

public sealed record EquipmentReport(int Archers, int Arrows, int Empty, int Low, int Worn, int Wood,
    int Spares, int FirstAffected);

public sealed partial class Simulation
{
    // A new recruit's kit is part of the recruitment cost. Store usage instead
    // of remaining stock so veterans in earlier saves also begin fully supplied.
    public const int Quiver = 24;
    public const int ArrowBundle = 12;
    private const int RepairThreshold = 40;
    private const int MaximumWear = 80;
    public static int Arrows(Citizen soldier) => Math.Max(0, Quiver - soldier.ShotsUsed);
    public static float EquipmentCondition(Citizen soldier) => 1 - soldier.EquipmentWear / (float)MaximumWear;
    private static bool NeedsArrows(Citizen c) => c.Unit == UnitKind.Archer && c.ShotsUsed >= ArrowBundle;
    private static bool NeedsRepair(Citizen c) => c.Unit is UnitKind kind && kind != UnitKind.FlagBearer && !IsLevy(kind) && c.EquipmentWear >= RepairThreshold;

    public EquipmentReport InspectEquipment(Company force)
    {
        var field = FieldMembers(force).Where(p => p.Nation == force.Nation).ToArray();
        var archers = field.Where(p => p.Unit == UnitKind.Archer).ToArray();
        var affected = archers.Where(NeedsArrows).OrderBy(Arrows).FirstOrDefault() ??
            field.Where(NeedsRepair).OrderByDescending(p => p.EquipmentWear).FirstOrDefault();
        var cargo = State.Citizens.Values.Where(p => p.Health > 0 && p.Nation == force.Nation &&
            p.Resupply?.Company == force.Id && p.CargoAlreadyCounted && p.Cargo > 0).ToArray();
        return new(archers.Length, archers.Sum(Arrows), archers.Count(p => Arrows(p) == 0),
            archers.Count(NeedsArrows), field.Count(NeedsRepair),
            (int)cargo.Where(p => p.CargoKind == Resource.Wood).Sum(p => p.Cargo),
            (int)cargo.Where(p => p.CargoKind is Resource.Tools or Resource.Iron).Sum(p => p.Cargo), affected?.Id ?? 0);
    }

    private float UseEquipment(Citizen soldier, bool shooting)
    {
        // Levies maintain simple gear in the field and gather sling stones locally.
        // They draw the normal meal and exertion rations, never quivers or spares.
        if (soldier.Unit is UnitKind kind && IsLevy(kind)) return 1;
        if (soldier.Field==null&&!UsesFieldRations(soldier)&&soldier.Kit==null) return 1;
        float effect = 1 - Math.Max(0, soldier.EquipmentWear - RepairThreshold) * .005f;
        if (shooting)
        {
            soldier.ShotsUsed=Math.Min(Quiver,soldier.ShotsUsed+(Weapon(soldier)==FieldWeapon.Javelin?2:1));
            if (Arrows(soldier) == 6)
                Tell(soldier.Nation, $"{soldier.PersonalName} has six shots left. Bring {Ammunition(soldier)} to the supply depot.");
        }
        else if (soldier.Unit == UnitKind.Archer) effect *= .38f;
        int wear=1;
        if(soldier.Field is {UnderOrders:true} field)
        {
            // Fractional wear persists across saves and repairs, so changing
            // campaign tuning never resets an existing soldier's equipment.
            field.WearCarry+=1/Math.Max(.1f,FieldArmy.Rules.Durability);
            wear=(int)field.WearCarry;
            field.WearCarry-=wear;
        }
        soldier.EquipmentWear = Math.Min(MaximumWear, soldier.EquipmentWear + wear);
        return effect;
    }

    private int AvailableKit(Building depot, Resource kind)
    {
        if (!depot.Complete || depot.Health <= 0 || DepotCapacity(depot, Resource.Food) <= 0) return 0;
        return Math.Max(0, (int)MathF.Floor(LocalStock(depot, kind) - ReservedAt(depot.Id, kind)));
    }

    private void CollectKit(Building depot, Resource kind, int quantity)
    {
        depot.Inventory![(int)kind] -= quantity;
        TransferFromStores(depot.Nation, kind, quantity);
    }

    private void IssueKit(Citizen soldier, Resource kind,CompanySupply? carrier=null)
    {
        if (kind is Resource.Wood or Resource.Steel) soldier.ShotsUsed -= ArrowBundle;
        else soldier.EquipmentWear = kind == Resource.Tools ? 0 : soldier.EquipmentWear - RepairThreshold;
        State.Nations[soldier.Nation].UsedToday[(int)kind]++;
        BattleDelivery(soldier,kind,carrier:carrier);
    }

    private void RefitAtDepot(Citizen soldier)
    {
        if (NeedsArrows(soldier) || NeedsRepair(soldier)) FindRefitDepot(soldier);
    }

    private void FindRefitDepot(Citizen soldier)
    {
        foreach (var depot in _sites.Around(soldier.Position, 11).Where(b => b.Nation == soldier.Nation &&
                     b.Complete && b.Health > 0 && DepotCapacity(b, Resource.Food) > 0)
                 .OrderBy(b => b.Position.DistanceTo(soldier.Position)).ThenBy(b => b.Id))
        {
            Point door = BuildingEntrance(depot);
            if (door.DistanceTo(soldier.Position) > RationReach || !Navigation.Clear(soldier.Position, door, TravelBarrier(soldier.Nation))) continue;
            void Issue(Resource kind)
            {
                CollectKit(depot, kind, 1);
                IssueKit(soldier, kind);
            }
            while (NeedsArrows(soldier) && AvailableKit(depot, Ammunition(soldier)) > 0) Issue(Ammunition(soldier));
            if (NeedsRepair(soldier))
            {
                if (AvailableKit(depot, Resource.Tools) > 0) Issue(Resource.Tools);
                else if (AvailableKit(depot, Resource.Iron) > 0) Issue(Resource.Iron);
            }
            if (!NeedsArrows(soldier) && !NeedsRepair(soldier)) break;
        }
    }

    // Carriers can make a separate kit run only with time for the next meal
    // trip. Never mix resources in a load or count ammunition as food.
    private bool DispatchKit(Citizen worker, Company force, Building depot)
    {
        var field = FieldMembers(force).Where(c => c.Nation == force.Nation).ToArray();
        if (field.Length == 0 || !field.Any(c => NeedsArrows(c) || NeedsRepair(c))) return false;
        float roundTrip = Math.Max(force.ExpectedRoundTrip,
            2 * field.Max(c => c.Position.DistanceTo(depot.Position)) / Rules.WalkingSpeed);
        if (field.Min(FieldDays) < Math.Max(2.5f, 1 + 2 * roundTrip / Rules.SecondsPerDay)) return false;
        var report = InspectEquipment(force);
        int wood = field.Where(p=>!Firearm(p)&&NeedsArrows(p)).Sum(p => p.ShotsUsed / ArrowBundle) - report.Wood;
        int rounds=field.Where(p=>Firearm(p)&&NeedsArrows(p)).Sum(p=>p.ShotsUsed/ArrowBundle);
        if(rounds>0)rounds-=State.Citizens.Values.Where(p=>p.Resupply?.Company==force.Id&&p.CargoKind==Resource.Steel&&p.CargoAlreadyCounted).Sum(p=>(int)p.Cargo);
        int repairs = report.Worn - report.Spares;
        Resource kind;
        if (wood > 0 && AvailableKit(depot, Resource.Wood) > 0) kind = Resource.Wood;
        else if(rounds>0&&AvailableKit(depot,Resource.Steel)>0)kind=Resource.Steel;
        else if (repairs > 0 && AvailableKit(depot, Resource.Tools) > 0) kind = Resource.Tools;
        else if (repairs > 0 && AvailableKit(depot, Resource.Iron) > 0) kind = Resource.Iron;
        else return false;
        var first = EquipmentRecipients(force, kind).First();
        if (!ReachSupply(worker, Entrance(depot, worker.Id)))
        {
            if (worker.RouteFailures >= 3) ReportFailedDelivery(worker, force, "The equipment depot is unreachable");
            return true;
        }
        int quantity = Math.Min(8, Math.Min(AvailableKit(depot, kind), kind == Resource.Wood ? wood : kind==Resource.Steel?rounds:repairs));
        CollectKit(depot, kind, quantity);
        worker.CargoKind = kind;
        worker.Cargo = quantity;
        worker.CargoAlreadyCounted = true;
        worker.Activity = Activity.Hauling;
        WorkedAs(worker, "Company supply carrier", depot.Id);
        RequestConvoyGuard(worker, first.Position);
        return true;
    }

    private IEnumerable<Citizen> EquipmentRecipients(Company force, Resource kind) =>
        FieldMembers(force).Where(p => p.Nation == force.Nation && (kind is Resource.Wood or Resource.Steel ? NeedsArrows(p)&&Ammunition(p)==kind : NeedsRepair(p)))
            .OrderBy(p => kind == Resource.Wood ? Arrows(p) : -p.EquipmentWear).ThenBy(p => p.Id);

    private void DeliverKit(Citizen worker, Company force)
    {
        Resource kind = worker.CargoKind;
        if (kind is not (Resource.Wood or Resource.Steel or Resource.Iron or Resource.Tools) || !worker.CargoAlreadyCounted || worker.Cargo < 1)
        {
            UnassignFreight(worker, "Returning an unsuitable load");
            return;
        }
        foreach (var soldier in EquipmentRecipients(force, kind))
        {
            if (worker.Position.DistanceTo(soldier.Position) > 3 ||
                !Navigation.Clear(worker.Position, soldier.Position, TravelBarrier(worker.Nation))) continue;
            IssueKit(soldier,kind,worker.Resupply);
            if (--worker.Cargo <= 0)
            {
                worker.CargoAlreadyCounted = false;
                worker.NextAction = Time + .6f;
                return;
            }
        }
        var front = EquipmentRecipients(force, kind).FirstOrDefault();
        if (front is null) { UnassignFreight(worker, "Returning surplus equipment to storage"); return; }
        worker.Activity = Activity.Hauling;
        if (front.Position.DistanceTo(worker.Position) <= 3 && Navigation.Clear(worker.Position, front.Position, TravelBarrier(worker.Nation)))
        {
            worker.NextAction = Time + .2f;
            return;
        }
        if (!CarrierTravel(worker, AccessiblePoint(worker.Nation, front.Position, 2.5f, worker.Position)) && worker.RouteFailures >= 3)
            ReportFailedDelivery(worker, force, "Equipment could not reach the company");
    }
}
