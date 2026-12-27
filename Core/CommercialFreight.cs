namespace Sovereign.Core;

public sealed partial class Simulation
{
    public bool CommercialPassage(int seller, int buyer) =>
        !MayFight(seller, buyer) && (LiveTreaties(seller, buyer, TreatyKind.MilitaryAccess).Any(treaty => treaty.Proposer == seller) ||
            LiveTreaties(buyer, seller, TreatyKind.FreightAccess).Any(treaty => treaty.Proposer == buyer));

    private void DispatchCommercialCargo(Treaty treaty, bool allowWait = true)
    {
        int seller = treaty.Receiver, buyer = treaty.Proposer;
        var (material, quantity) = SupplyCargo(treaty);
        // The crews' rest cycle can coincide with every third day. Check
        // both platforms when each shipment comes due.
        if (allowWait && State.Nations[seller].Computer && CommercialPassage(seller, buyer))
            PlanExportRail(treaty, material, quantity);
        if (!CommercialPassage(seller, buyer) || State.Nations[buyer].Amount(Resource.Gold) < treaty.NetPrice ||
            !CommercialSurplus(seller, material, quantity) || State.Citizens.Values.Any(person =>
                person.Health > 0 && person.Freight?.TreatyId == treaty.Id) ||
            State.Vessels.Values.Any(vessel => vessel.Health > 0 && vessel.Commerce?.TreatyId == treaty.Id) ||
            State.Trains.Values.Any(train => train.TreatyId == treaty.Id || train.AwaitingSignal?.Treaty == treaty.Id)) return;
        if (treaty.PreferSea && DispatchCommercialVoyage(treaty, material, quantity, existingOnly: true)) return;
        if (DispatchTreatyTrain(treaty, material, quantity, allowWait)) return;
        if (treaty.Kind == TreatyKind.GrainRelief)
        {
            if (!DispatchLandRelief(treaty)) DispatchCommercialVoyage(treaty, material, quantity);
            return;
        }

        var capital = State.Nations[seller].Capital;
        var source = State.Buildings.Values.Where(site => site.Nation == seller && DepotCapacity(site, material) > 0 &&
                LocalStock(site, material) - ReservedAt(site.Id, material) >= quantity &&
                (!State.World.Seasons || !FloodAt(BuildingEntrance(site))))
            .OrderBy(site => site.Position.DistanceTo(capital)).ThenBy(site => site.Id).FirstOrDefault();
        if (source is null) return;
        var departure = BuildingEntrance(source);
        // The importing town may receive a road delivery at its own freight
        // station. The travelling merchant still has to see it before the
        // seller can survey a railway. Keep ordinary stores available too.
        bool terminal = State.Nations[buyer].Computer && !State.Nations[buyer].Administration.Paused &&
            !treaty.PreferSea && State.Nations[buyer].Research.Completed.Contains("rail-engineering") &&
            State.Nations[seller].Research.Completed.Contains("rail-engineering") &&
            ExportWindow(treaty) >= 5;
        var destination = State.Buildings.Values.Where(site => CommercialDestination(treaty, site) &&
                DepotCapacity(site, material) - LocalStock(site, material) >= quantity &&
                (!State.World.Seasons || !FloodAt(BuildingEntrance(site))))
            .OrderByDescending(site => terminal && site.Kind == BuildingKind.FreightStation && OnDuty(site) &&
                site.Position.DistanceTo(departure) <= 215 && site.Position.DistanceTo(State.Nations[buyer].Capital) <= 44)
            .ThenBy(site => site.Position.DistanceTo(departure)).ThenBy(site => site.Id).Take(4)
            .FirstOrDefault(site => TravelRoute(departure, BuildingEntrance(site), seller).Count > 0);
        if (destination is null)
        {
            DispatchCommercialVoyage(treaty, material, quantity);
            return;
        }
        var worker = State.Citizens.Values.Where(person => CanOrder(person, seller) && person.Cargo <= .001f &&
                person.Workplace == 0 && person.WorkOrder == WorkerOrder.Automatic && person.Migration is null &&
                person.StrikeUntilDay <= Day && person.Id != State.Nations[seller].Leader?.Citizen)
            .OrderBy(person => person.Position.DistanceTo(departure)).ThenBy(person => person.Id)
            .Take(4).FirstOrDefault(person => TravelRoute(person.Position, Entrance(source, person.Id), seller).Count > 0);
        if (worker is null)
        {
            DispatchCommercialVoyage(treaty, material, quantity);
            return;
        }
        Release(worker);
        worker.WorkOrder = WorkerOrder.Freight;
        worker.GatherTarget = null;
        worker.Freight = new FreightOrder { Origin = source.Id, Destination = destination.Id, Material = material, Target = quantity, TreatyId = treaty.Id };
    }

    private bool CommercialRouteOpen(Citizen worker, FreightOrder order, out Treaty treaty,
        out Building source, out Building destination)
    {
        treaty = State.Treaties.GetValueOrDefault(order.TreatyId)!;
        source = State.Buildings.GetValueOrDefault(order.Origin)!;
        destination = State.Buildings.GetValueOrDefault(order.Destination)!;
        if (treaty is null || !IsSupplyTreaty(treaty.Kind) || Day >= treaty.Expires || treaty.Ended != null ||
            worker.Nation != treaty.Receiver || !CommercialPassage(treaty.Receiver, treaty.Proposer) || EmbargoApplies(treaty) ||
            source is not { Health: > 0 } || source.Nation != treaty.Receiver) return false;
        if (treaty.Kind == TreatyKind.GrainRelief && order.Loaded)
            return ReviewReliefStop(treaty, worker, order, ref destination);
        return destination is { Complete: true, Health: > 0 } && CommercialDestination(treaty, destination);
    }

    private void CarryCommercialCargo(Citizen worker, FreightOrder order)
    {
        if (!CommercialRouteOpen(worker, order, out var treaty, out var source, out var destination))
        {
            UnassignFreight(worker, "Commercial passage or the treaty depot is unavailable");
            return;
        }
        if (order.WaitingForDepot) return;
        var (material, quantity) = SupplyCargo(treaty);
        var buyer = State.Nations[treaty.Proposer];
        var seller = State.Nations[treaty.Receiver];
        if (buyer.Amount(Resource.Gold) < treaty.NetPrice || DepotCapacity(destination, material) - LocalStock(destination, material) < quantity)
        {
            UnassignFreight(worker, "The buyer lacks payment or storage for this shipment");
            return;
        }

        var stop = order.Loaded ? destination : source;
        if (!ReachSupply(worker, Entrance(stop, worker.Id)))
        {
            if (worker.RouteFailures >= 3) UnassignFreight(worker, "The commercial freight route is blocked");
            return;
        }
        if (!order.Loaded)
        {
            if (!CommercialSurplus(seller.Id, material, quantity) || source.Health <= 0 || !source.Complete ||
                LocalStock(source, material) - ReservedAt(source.Id, material) < quantity)
            {
                UnassignFreight(worker, "The seller has no remaining commercial surplus");
                return;
            }
            LoadFreight(worker, order, source, quantity);
            return;
        }
        if (worker.Cargo < quantity || worker.CargoKind != material)
        {
            UnassignFreight(worker, "The shipment is incomplete");
            return;
        }

        worker.Cargo -= quantity;
        if (worker.Cargo <= .001f) worker.CargoAlreadyCounted = false;
        Release(worker);
        worker.WorkOrder = WorkerOrder.Automatic;
        worker.Storehouse = 0;
        CompleteCommercialDelivery(treaty, source.Id, destination, material, quantity, "land freight");
    }

    private void CompleteCommercialDelivery(Treaty treaty, int origin, Building destination, Resource material, float quantity, string transport)
    {
        var buyer = State.Nations[treaty.Proposer];
        destination.Inventory ??= new float[Nation.ResourceCount];
        destination.Inventory[(int)material] += quantity;
        buyer.Stock[(int)material] += quantity;
        PayForShipment(treaty);
        RecordTownDelivery(origin, destination, material, quantity, treaty.Receiver);
        RecordSupplyDelivery(treaty, material, quantity, transport);
        Sound?.Invoke(GameCue.Delivery, destination.Position, buyer.Id);
    }

    private bool CommercialSurplus(int seller, Resource material, float quantity) =>
        State.Nations[seller].Amount(material) >= 2 * quantity &&
        (material != Resource.Food || FoodDays(seller, Population(seller)) >= 5);

    private static (Resource Material, float Quantity) SupplyCargo(Treaty treaty) =>
        treaty.Kind switch
        {
            TreatyKind.IronSupply => (Resource.Iron, 3),
            TreatyKind.GrainRelief => (Resource.Food, ReliefGrain),
            _ => (Resource.Food, 6 * (1 + treaty.ExtraGrainLots))
        };

    private bool EmbargoApplies(Treaty treaty) => treaty.Kind != TreatyKind.GrainRelief && TradeRestricted(treaty.Proposer, treaty.Receiver);

    private static bool CommercialDestination(Treaty treaty, Building site) => site.Nation == treaty.Proposer &&
        (treaty.ReliefSettlement is null || treaty.ReliefSettlement == site.Settlement);

    private void RecordSupplyDelivery(Treaty treaty, Resource material, float quantity, string? transport = null)
    {
        if (treaty.Kind == TreatyKind.GrainRelief && treaty.ReliefSettlement is int destination &&
            State.Settlements.TryGetValue(destination, out var town))
        {
            treaty.Ended = Day;
            ChangeRelation(treaty.Proposer, treaty.Receiver, 9, -4, "Emergency food arrived");
            Record(HistoricalEventKind.Relief, treaty.Proposer, town.Id, town.Name, town.Center,
                $"Received {quantity:0} food in emergency relief from {State.Nations[treaty.Receiver].Name} by {transport}",
                treaty.Receiver, quantity, [treaty.Proposer, treaty.Receiver]);
            Tell(treaty.Proposer, $"Emergency grain reached {town.Name}. The receiving treasury paid nothing.");
        }
        else if (treaty.LastDeliveryDay == 0 && quantity > 0)
        {
            string route = transport is null ? "" : $" by {transport}";
            ChangeRelation(treaty.Proposer, treaty.Receiver, 2, -1, $"First {material.ToString().ToLowerInvariant()} shipment arrived");
            ChangeRelation(treaty.Receiver, treaty.Proposer, 1, 0, "First delivery paid");
            RecordDiplomacy(treaty.Proposer, treaty.Receiver, treaty.Id,
                $"First shipment received{route}. {quantity:0.#} {material.ToString().ToLowerInvariant()} for {treaty.NetPrice:0.####} gold ({treaty.NetPrice / quantity:0.00} per unit).");
        }
        treaty.LastDeliveryDay = Day;
        if (material == Resource.Iron) treaty.IronDelivered += quantity;
        else treaty.GrainDelivered += quantity;
    }
}
