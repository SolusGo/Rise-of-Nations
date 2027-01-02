using System.Text.Json.Serialization;

namespace Sovereign.Core;

public sealed class FreightOrder
{
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] public FoodContract? Contract {get;set;}
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingNull)] public WorkshopRun? Workshop {get;set;}
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool StorageMove { get; set; }
    public int Origin { get; set; }
    public int Destination { get; set; }
    public Resource Material { get; set; }
    public float Reserve { get; set; }
    public float Target { get; set; }
    public bool Loaded { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public float Cover {get;set;}
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int Underwriter {get;set;}
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)]public bool Motorised {get;set;}
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)]public int DrivesLeft {get;set;}
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool WaitingForDepot { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool HireCarts { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int LoadedDay { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public long LoadedTick { get; set; }
    [JsonIgnore(Condition=JsonIgnoreCondition.WhenWritingDefault)] public int ExhibitionFrom {get;set;}
    public float Delivered { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public FreightStop[]? Stops { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public FreightReceipt[]? Receipts { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int NextStop { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool FinishTrip { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool RetailDelivery { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int ExportContract { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int YardDeliveryUntil { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool ReliefSupply { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool RailWorks { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int RequestedRepair { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public string? ResearchProject { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool ReturnToAutomation { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public bool IslandSupply { get; set; }
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] public int TreatyId { get; set; }
}

public sealed partial class Simulation
{
    public int AssignFreight(int nation, IEnumerable<int> ids, int origin, int destination, Resource material, float reserve, float target, bool hireCarts = false)
    {
        if (!HasLocalInventories || origin == destination || !float.IsFinite(reserve) || !float.IsFinite(target) ||
            !State.Buildings.TryGetValue(origin, out var source) || !State.Buildings.TryGetValue(destination, out var receiver) ||
            source.Nation != nation || receiver.Nation != nation || DepotCapacity(source, material) <= 0 ||
            DepotCapacity(receiver, material) <= 0 || target <= 0 ||
            TravelRoute(BuildingEntrance(source), BuildingEntrance(receiver), nation).Count == 0)
            return 0;
        var stop = new FreightStop(origin, destination, material, Math.Max(0, reserve), Math.Min(target, DepotCapacity(receiver, material)));
        return AssignFreightCrew(nation, ids, stop, hireCarts, null);
    }

    private int AssignFreightCrew(int nation, IEnumerable<int> ids, FreightStop first, bool hireCarts, FreightStop[]? route, bool oneTrip = false)
    {
        int assigned = 0;
        foreach (int id in ids.Distinct())
        {
            if (!State.Citizens.TryGetValue(id, out var worker) || !CanOrder(worker, nation) || worker.Cargo > .001f)
                continue;
            Release(worker);
            worker.WorkOrder = WorkerOrder.Freight;
            worker.GatherTarget = null;
            worker.Freight = new FreightOrder { Origin = first.Origin, Destination = first.Destination, Material = first.Material,
                HireCarts = hireCarts, Reserve = first.Reserve, Target = first.Target, Stops = route, FinishTrip = oneTrip };
            assigned++;
        }
        if (assigned > 0 && !oneTrip) RefreshAssignments();
        return assigned;
    }

    private bool DelayedDomesticLoad(Citizen c) => HasLocalInventories && c.WorkOrder == WorkerOrder.Freight &&
        c.Activity == Activity.Hauling && c.Cargo > 0 && c.CargoAlreadyCounted && c.Unit is null &&
        c.Embarked == 0 && !c.Reserved && c.PendingTasks is not { Count: > 0 } &&
        c.Freight is { Loaded: true, LoadedDay: > 0, TreatyId: 0, ExportContract: 0 } trip &&
        (trip.RetailDelivery || trip.ReliefSupply || trip.Workshop!=null) && trip.Material == c.CargoKind && Day - trip.LoadedDay >= 8 &&
        State.Nations[c.Nation].Computer && !State.Nations[c.Nation].Administration.Paused;

    // Several rows of service positions share the same receiving door. An
    // overdue delivery may unload at another real slot in its own column.
    private bool AtFreightSlot(Citizen c)
    {
        if (!DelayedDomesticLoad(c) || c.Position.DistanceTo(c.Destination) > 2 * .56f + SupplyReach ||
            !State.Buildings.TryGetValue(c.Freight!.Destination, out var store) ||
            store.Nation != c.Nation || !store.Complete || store.Health <= 0 ||
            BuildingFootprint(store.Kind, store.Position) is null || c.Destination != Entrance(store, c.Id)) return false;
        var barrier = TravelBarrier(c.Nation);
        var door = BuildingEntrance(store);
        if (barrier.Blocks(c.Position) || barrier.Blocks(door)) return false;
        for (int row = 0; row < 3; row++)
        {
            var slot = Entrance(store, c.Id % 7 + row * 7);
            if (c.Position.DistanceTo(slot) <= SupplyReach && Navigation.Clear(c.Position, slot, barrier) &&
                Navigation.Clear(slot, door, barrier)) return true;
        }
        return false;
    }

    private void CarryFreight(Citizen worker, FreightOrder order)
    {
        if (HasFood && order.Contract is {} exchange) { DeliverContract(worker,order,exchange); return; }
        if (order.RailWorks && !order.Loaded && !NeedsRailDelivery(worker.Nation, order))
        {
            Release(worker);
            worker.WorkOrder = WorkerOrder.Automatic;
            return;
        }
        if (!order.Loaded && order.ResearchProject is string project && !NeedsResearchDelivery(worker.Nation, project, order))
        {
            EndResearchDelivery(worker);
            return;
        }
        // Once collected, deliver to the domestic port even if the contract
        // expires. Never strand the physical cargo or reserve a worker forever.
        if (order.ExportContract != 0 && !order.Loaded &&
            (order.Delivered > 0 || !State.Treaties.TryGetValue(order.ExportContract, out var contract) ||
             !contract.PreferSea || contract.Receiver != worker.Nation || contract.Ended != null || Day >= contract.Expires ||
             !CommercialPassage(worker.Nation, contract.Proposer) || EmbargoApplies(contract) ||
             !CommercialSurplus(worker.Nation, SupplyCargo(contract).Material, SupplyCargo(contract).Quantity)))
        {
            Release(worker);
            worker.WorkOrder = WorkerOrder.Automatic;
            return;
        }
        if (!order.Loaded && (order.IslandSupply && State.Nations[worker.Nation].Expedition is null ||
            order.ReliefSupply && (order.Delivered > 0 || !HasFood && !State.Nations[worker.Nation].Computer)))
        {
            Release(worker);
            worker.WorkOrder = WorkerOrder.Automatic;
            return;
        }
        if (order.TreatyId != 0)
        {
            CarryCommercialCargo(worker, order);
            return;
        }
        if (!ChooseFreightStop(worker, order)) return;
        if (!State.Buildings.TryGetValue(order.Origin, out var source) || source.Nation != worker.Nation || source.Health <= 0 ||
            !State.Buildings.TryGetValue(order.Destination, out var target) || target.Nation != worker.Nation || target.Health <= 0)
        {
            UnassignFreight(worker, "A freight depot is unavailable");
            return;
        }
        if (order.YardDeliveryUntil > 0 && !order.Loaded && (Day >= order.YardDeliveryUntil ||
            target.VesselWork is not null || !State.Nations[worker.Nation].Computer ||
            State.Nations[worker.Nation].MealCoverage < .98f))
        {
            Release(worker);
            worker.WorkOrder = WorkerOrder.Automatic;
            return;
        }
        if (order.RetailDelivery && !order.Loaded && (order.Delivered > 0 || target.LastStaffedDay < Day - 1 ||
            !State.Nations[worker.Nation].Computer || State.Nations[worker.Nation].MealCoverage < .95f ||
            order.Material == Resource.Food && (UnfilledOrders(target, Resource.Food) < 1 ||
                FoodPressure(State.Nations[worker.Nation], Population(worker.Nation)))))
        {
            Release(worker);
            worker.WorkOrder = WorkerOrder.Automatic;
            return;
        }
        if (order.Loaded)
        {
            // A legacy trip has no pickup date. Start observing it here.
            if (order.LoadedDay == 0) order.LoadedDay = Day;
            if (!AtFreightSlot(worker) && !ReachSupply(worker, Entrance(target, worker.Id)))
            {
                if (worker.RouteFailures >= 3) UnassignFreight(worker, "The freight destination cannot be reached");
                return;
            }
            float delivery = AcceptDelivery(worker, target);
            RecordMarketFreight(target, order, delivery, worker.Cargo);
            RecordTownDelivery(source.Id, target, order.Material, delivery, worker.Nation);
            if(HasAges&&delivery>0&&order.ExhibitionFrom!=0)
            {
                if(State.Settlements.TryGetValue(order.ExhibitionFrom,out var sender)&&
                    SettlementOf(target) is {} receiver&&sender.Nation==worker.Nation&&receiver.Nation==worker.Nation&&
                    sender.Id!=receiver.Id&&HasService(State.Nations[worker.Nation],"travelling-exhibits"))
                {
                    sender.Loyalty=Math.Min(100,sender.Loyalty+5);
                    receiver.Loyalty=Math.Min(100,receiver.Loyalty+5);
                    Record(HistoricalEventKind.Technology,worker.Nation,worker.Id,worker.PersonalName,
                        target.Position,$"Exhibition from {sender.Name} arrived at {receiver.Name}",target.Id);
                    Tell(worker.Nation,$"The exhibition arrived. {sender.Name} and {receiver.Name} gained five loyalty.");
                }
                order.ExhibitionFrom=0;
            }
            RecordFreightTrip(worker, order, delivery);
            order.Delivered += delivery;
            worker.Cargo -= delivery;
            if (delivery > 0) Sound?.Invoke(GameCue.Delivery, target.Position, worker.Nation);
            if (worker.Cargo > .001f)
            {
                UnassignFreight(worker, "The freight destination filled during the trip");
                return;
            }
            order.Loaded = false;
            order.Cover=0;order.Underwriter=0;
            order.LoadedDay = 0;
            order.LoadedTick = 0;
            worker.CartInUse = false;
            worker.Cargo = 0;
            worker.CargoAlreadyCounted = false;
            worker.NextAction = Time + .5f;
            if (order.StorageMove) FinishStorageMove(worker);
            else if (order.Workshop!=null || order.RailWorks && LocalStock(target, order.Material) >= order.Target - .05f)
            {
                Release(worker);
                worker.WorkOrder = WorkerOrder.Automatic;
            }
            else if (order.ResearchProject is string load && !NeedsResearchDelivery(worker.Nation, load, order))
                EndResearchDelivery(worker);
            else if (order.FinishTrip) EndFreightRoute(worker.Nation, worker.Id);
            return;
        }

        if ((order.StorageMove || order.ReliefSupply) && (source.StoragePolicy != null || target.StoragePolicy != null))
        {
            order.Reserve = Math.Max(order.Reserve, StockSettings(source, order.Material)?.Minimum ?? 0);
            order.Target = Math.Min(order.Target, LocalStock(target, order.Material) + DeliveryRoom(target, order.Material));
        }
        float shipment = order.Workshop is {} run ? WorkshopDemand(source,target,order,run) :
            FreightDemand(source, target, order.Material, order.Reserve, order.Target);
        if (shipment <= .05f)
        {
            if (order.StorageMove)
            {
                FinishStorageMove(worker);
                return;
            }
            if (order.ResearchProject != null)
            {
                EndResearchDelivery(worker);
                return;
            }
            if (order.Workshop!=null || order.RailWorks || order.ExportContract != 0 || order.RetailDelivery || order.ReliefSupply || order.YardDeliveryUntil > 0)
            {
                Release(worker);
                worker.WorkOrder = WorkerOrder.Automatic;
                return;
            }
            worker.Activity = Activity.Idle;
            worker.NextAction = Time + 2;
            return;
        }
        if (!ReachSupply(worker, Entrance(source, worker.Id)))
        {
            if (worker.RouteFailures >= 3) UnassignFreight(worker, "The freight source cannot be reached");
            return;
        }
        if(HasAges&&TryTruck(worker,order,source,shipment))return;
        order.Motorised=false;
        LoadFreight(worker, order, source, LoadTeam(worker, shipment, order.HireCarts));
    }

    private bool TryTruck(Citizen worker,FreightOrder order,Building source,float shipment)
    {
        var n=State.Nations[worker.Nation];
        if(!CanHireCart(worker.Nation,order.HireCarts)||shipment<=PackCapacity(n.Id)||order.Material==Resource.Fuel||
            (!n.Research.Completed.Contains("motor-logistics")&&!n.Research.Completed.Contains("automobiles")))return false;
        var works=_sites.Around(source.Position,32).FirstOrDefault(b=>b.Nation==n.Id&&b.Complete&&b.Health>0&&
            b.Kind==BuildingKind.VehiclePlant&&b.Design is {Kits:>0}&&b.Position.DistanceTo(source.Position)<=32);
        if(order.DrivesLeft==0&&works==null)return false;
        var cost=new Dictionary<Resource,float>{{Resource.Fuel,1},{Resource.Gold,CartFee}};
        if(!CanPayNearby(n.Id,cost,source.Position))return false;
        if(order.DrivesLeft==0){works!.Design!.Kits--;order.DrivesLeft=n.Research.Completed.Contains("motor-industry")?16:12;}
        foreach(var (r,v) in cost)SpendNear(n.Id,r,v,source.Position);
        order.DrivesLeft--;order.Motorised=true;worker.CartInUse=true;
        LoadFreight(worker,order,source,Math.Min(shipment,(n.Research.Completed.Contains("containerisation")?56:48)+ShippingBonus(n.Id)));
        return true;
    }
    // Premiums stay in a separate mutual fund. An uninsured trip cannot
    // inherit the previous trip's cover, even when reusing a cart.
    private void RegisterShipment(Citizen worker,FreightOrder order)
    {
        order.Cover=0;order.Underwriter=0;
        var n=State.Nations[worker.Nation];
        var k=Studies(n.Id);
        order.ExhibitionFrom=0;
        if(HasService(n,"travelling-exhibits")&&order.TreatyId==0&&State.Buildings.TryGetValue(order.Origin,out var start)&&
            State.Buildings.TryGetValue(order.Destination,out var end)&&start.Settlement!=end.Settlement&&
            start.Settlement!=0&&end.Settlement!=0&&end.Nation==n.Id&&
            State.Buildings.Values.FirstOrDefault(b=>b.Settlement==start.Settlement&&b.Nation==n.Id&&b.Health>0&&
                b.Kind==BuildingKind.MeetingHouse&&b.Design is {Exhibition:true}) is {} hall)
        {
            hall.Design!.Exhibition=false;
            order.ExhibitionFrom=start.Settlement;
            Tell(n.Id,$"{worker.PersonalName} collected the travelling exhibition.");
        }
        if(!k.CoverFreight||worker.Cargo<2||k.Premiums>=24||n.Amount(Resource.Gold)<10||
            !n.Research.Completed.Contains("insurance")||n.Computer&&n.Administration.Paused||
            !State.Buildings.Values.Any(s=>s.Nation==n.Id&&s.Kind==BuildingKind.Bank&&s.Complete&&s.Health>0&&OnDuty(s)))return;
        n.Spend(Resource.Gold,1);
        k.Premiums++;k.Policies++;
        order.Cover=Math.Min(6,MathF.Floor(worker.Cargo));
        order.Underwriter=n.Id;
    }

    private void SettleShipmentLoss(Citizen worker)
    {
        if(worker.Freight is not {Loaded:true,Cover:>0} trip||worker.Cargo<=0||
            worker.CargoKind!=trip.Material||worker.Nation!=trip.Underwriter)return;
        var k=Studies(worker.Nation);
        float payment=MathF.Floor(Math.Min(k.Premiums,Math.Min(worker.Cargo,trip.Cover)));
        trip.Cover=0;
        if(payment<=0)return;
        k.Premiums-=payment;k.Claims++;k.ClaimsPaid+=payment;
        State.Nations[worker.Nation].Store(Resource.Gold,payment,float.PositiveInfinity);
        Tell(worker.Nation,$"Freight loss on route {trip.Origin} → {trip.Destination}. Mutual fund paid {payment:0.##} gold.");
    }

    private void LoadFreight(Citizen worker, FreightOrder order, Building source, float shipment)
    {
        if (HasFood && order.Workshop?.Ingredient is {} kind)
        {
            var pantry=GetPantry(worker.Nation,source.Id)!;
            Reconcile(pantry);
            worker.CargoLots=DrawLots(pantry,shipment,kind);
            shipment=worker.CargoLots.Sum(l=>l.Amount);
            if(FoodCatalog.Get(kind).Edible)ChangeProjection(pantry,-shipment);
        }
        else
        {
            if (HasFood && order.Material == Resource.Food)
                worker.CargoLots = PackFood(worker.Nation,source.Id,shipment);
            source.Inventory![(int)order.Material] -= shipment;
            TransferFromStores(worker.Nation, order.Material, shipment);
        }
        worker.Cargo = shipment;
        worker.CargoKind = order.Material;
        worker.CargoAlreadyCounted = true;
        order.Loaded = true;
        order.LoadedDay = Day;
        order.LoadedTick = Tick;
        if(HasAges)RegisterShipment(worker,order);
        WorkedAs(worker, worker.CartInUse ? "Cart driver" : "Freight carrier", source.Id);
        worker.Activity = Activity.Hauling;
        if ((worker.CartInUse || order.Material == Resource.Food) && State.Buildings.TryGetValue(order.Destination, out var receiver))
            RequestConvoyGuard(worker, receiver.Position);
    }

    private void UnassignFreight(Citizen worker, string reason)
    {
        if (worker.Freight?.StorageMove == true)
        {
            FinishStorageMove(worker);
            return;
        }
        Release(worker);
        worker.WorkOrder = WorkerOrder.Automatic;
        worker.Storehouse = 0;
        Tell(worker.Nation, $"{reason}. {worker.PersonalName} has returned to civic duties.");
    }
}
