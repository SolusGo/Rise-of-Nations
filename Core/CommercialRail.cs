namespace Sovereign.Core;

public sealed partial class Simulation
{
    public bool RailDestination(int seller, int site, Resource? goods = null)
    {
        if (RailStation(seller, site)) return true;
        if (!HasDiplomacy || !HasLocalInventories || !State.Buildings.TryGetValue(site, out var stop) ||
            !RailStation(stop.Nation, site) || !CanSeeBuilding(seller, stop) || !CommercialPassage(seller, stop.Nation)) return false;
        return Agreements(seller, stop.Nation).Any(treaty => treaty.Receiver == seller && IsSupplyTreaty(treaty.Kind) &&
            treaty.Ended is null && Day < treaty.Expires && CommercialDestination(treaty, stop) && !EmbargoApplies(treaty) &&
            (!goods.HasValue || SupplyCargo(treaty).Material == goods.Value));
    }

    private void PlanExportRail(Treaty treaty, Resource material, float quantity)
    {
        var seller = State.Nations[treaty.Receiver];
        int id = seller.Id;
        if (!seller.Research.Completed.Contains("rail-engineering") || seller.Amount(Resource.Gold) < 45 ||
            FoodPressure(seller, Population(id)) || !CommercialSurplus(id, material, quantity)) return;
        var source = State.Buildings.Values.FirstOrDefault(site => site.Nation == id && site.Kind == BuildingKind.FreightStation &&
            site.Complete && site.Health > 0);
        if (source is null) return;
        var stop = State.Buildings.Values.Where(site => site.Kind == BuildingKind.FreightStation &&
                CommercialDestination(treaty, site) && RailDestination(id, site.Id, material))
            .OrderBy(site => source.Position.DistanceTo(site.Position)).ThenBy(site => site.Id).FirstOrDefault();
        if (stop is null) return;
        var line = State.Railways.Values.FirstOrDefault(track => track.From == source.Id && track.To == stop.Id);
        if (line is null)
        {
            if (treaty.Expires >= Day + 8 && seller.Amount(Resource.Wood) > 100 && seller.Amount(Resource.Steel) >= 32)
                BuildRail(id, source.Id, stop.Id);
            return;
        }
        if (line.Closed) return;
        float fuel = 2 * RailFuel(line.Length);
        foreach (var (item, target) in new[] { (Resource.Fuel, fuel * 2), (material, quantity * 2) })
        {
            if (FactoryStock(source, item) >= target / 2 ||
                State.Citizens.Values.Any(person => person.Nation == id && person.Freight is { } order &&
                    order.Destination == source.Id && order.Material == item)) continue;
            var hauler = AvailableHousingBuilders(id, 0).FirstOrDefault(worker => worker.Id != seller.Leader?.Citizen);
            if (hauler is null) return;
            var supply = State.Buildings.Values.Where(site => site.Nation == id && site.Id != source.Id && site.Health > 0 &&
                    site.Complete && FactoryStock(site, item) >= target + 4)
                .OrderBy(site => site.Position.DistanceTo(source.Position)).ThenBy(site => site.Id).FirstOrDefault();
            if (supply is not null && AssignFreight(id, [hauler.Id], supply.Id, source.Id, item, 4, target) > 0) return;
        }
    }

    public string? ExportRailAdvice(int viewer, int trainId)
    {
        if (!State.Trains.TryGetValue(trainId, out var train) ||
            !State.Railways.TryGetValue(train.Line, out var line) || line.Nation != viewer ||
            DomesticRail(line) || train.Moving || train.TreatyId != 0) return null;
        if (!RailStation(viewer, line.From)) return "Restore the departure station first.";
        if (line.Closed) return "Reopen the line to accept new shipments.";
        if (line.Health < 20) return "Repair the direct line before exporting.";
        if (!State.Buildings.TryGetValue(line.To, out var stop) || !CanSeeBuilding(viewer, stop))
            return "Check the receiving station and freight agreement.";
        if (!RailDestination(viewer, line.To, train.Material))
            return $"Confirm passage and a supply agreement for {train.Material.ToString().ToLowerInvariant()}.";
        var source = State.Buildings[line.From];
        if (!OnDuty(source)) return "Assign a worker to the departure station.";
        float fuel = 2 * RailFuel(line.Length);
        float missing = fuel - FactoryStock(source, Resource.Fuel);
        if (missing > 0) return $"Bring {missing:0.##} more fuel for the round trip.";
        if (!OnDuty(stop)) return "Waiting for the receiving station to confirm unloading.";
        return $"Awaiting the next shipment. Keep {train.Reserve:0.#} at the origin.";
    }

    private bool DispatchTreatyTrain(Treaty treaty, Resource material, float quantity)
    {
        int seller = treaty.Receiver, buyer = treaty.Proposer;
        foreach (var line in State.Railways.Values)
        {
            if (line.Nation != seller || line.Closed || line.Construction < 1 || line.Health < 20 ||
                !RailStation(seller, line.From) || !RailStation(buyer, line.To)) continue;
            var source = State.Buildings[line.From];
            var destination = State.Buildings[line.To];
            float fuel = 2 * RailFuel(line.Length);
            // Require an unloading confirmation from the receiving platform
            // before paying round-trip fuel. Other transport can still serve.
            if (!CommercialDestination(treaty, destination) || !OnDuty(source) || !OnDuty(destination) ||
                FactoryStock(source, Resource.Fuel) < fuel || FactoryStock(source, material) < quantity ||
                DepotCapacity(destination, material) - LocalStock(destination, material) -
                    InboundRail(destination.Id, material) - InboundFreight(destination.Id, material) < quantity) continue;
            var service = State.Trains.Values.Where(t => t.Line == line.Id && t.Material == material).ToArray();
            if (service.Length == 0 && State.Nations[seller].Computer &&
                State.Nations[seller].Amount(Resource.Gold) >= Rules.Conflict.GoldReserve + 16 &&
                CommissionTrain(seller, line.Id, material, 0) is null)
                service = [State.Trains.Values.Last()];
            var train = service.Where(t => !t.Moving && !t.Returning && t.TreatyId == 0 && t.Load == 0 &&
                    t.Passengers is not { Length: > 0 } &&
                    FactoryStock(source, material) - t.Reserve >= quantity)
                .OrderBy(t => t.ReadySince).ThenBy(t => t.Id).FirstOrDefault();
            if (train is null || State.Trains.Values.Any(t => t.Moving && RailBlocks(TrainTrack(t)).Overlaps(RailBlocks(line)))) continue;
            // Fuel both legs at the seller's station. A revoked permit must
            // never strand a train or charge the other nation for its return.
            source.Inventory![(int)Resource.Fuel] -= fuel;
            State.Nations[seller].Spend(Resource.Fuel, fuel);
            source.Inventory[(int)material] -= quantity;
            TransferFromStores(seller, material, quantity);
            train.Load = quantity;
            train.LastPickup = Tick;
            train.TreatyId = treaty.Id;
            train.Distance = 0;
            train.Moving = true;
            train.Status = "Treaty freight in transit";
            return true;
        }
        return false;
    }

    private void ServiceTreatyTrain(FreightTrain train, RailLine line, List<RailLine> occupied)
    {
        if (!train.Returning)
        {
            // Back at the origin with either an empty wagon or refused goods.
            if (train.Load > 0)
            {
                if (!RailStation(line.Nation, line.From) || !OnDuty(State.Buildings[line.From]))
                {
                    train.Status = "Returned cargo waiting for origin crew";
                    return;
                }
                DischargeTrain(train, State.Buildings[line.From], returned: true);
                if (train.Load > 0) { train.Status = "Returned cargo waiting for space"; return; }
            }
            train.TreatyId = 0;
            train.Status = "Waiting for treaty shipment";
            return;
        }
        if (train.Load > 0 && !line.Closed && State.Treaties.TryGetValue(train.TreatyId, out var treaty) &&
            treaty.Receiver == line.Nation && IsSupplyTreaty(treaty.Kind) && treaty.Ended is null && Day < treaty.Expires &&
            !EmbargoApplies(treaty) && CommercialPassage(line.Nation, treaty.Proposer) &&
            RailStation(treaty.Proposer, line.To) && CommercialDestination(treaty, State.Buildings[line.To]) &&
            SupplyCargo(treaty) == (train.Material, train.Load) && State.Nations[treaty.Proposer].Amount(Resource.Gold) >= treaty.NetPrice)
        {
            var stop = State.Buildings[line.To];
            if (OnDuty(stop) && DepotCapacity(stop, train.Material) - LocalStock(stop, train.Material) >= train.Load)
            {
                CompleteCommercialDelivery(treaty, line.From, stop, train.Material, train.Load, "rail freight");
                RecordRailReceipt(train, train.Load);
                train.Load = 0;
            }
            else if (Tick - train.ReadySince < Rules.TickRate * Rules.SecondsPerDay)
            {
                // A shift change or a full dock can clear. A revoked permit,
                // closed line or invalid contract still sends the train home.
                train.Status = "At the border · waiting up to one day to unload";
                return;
            }
        }
        if (occupied.Any(other => RailBlocks(other).Overlaps(RailBlocks(line))))
        {
            train.Status = "Signal red · waiting to return";
            return;
        }
        train.Moving = true;
        train.Distance = 0;
        train.Status = train.Load > 0 ? "Returning unpaid cargo" : "Returning after treaty delivery";
        occupied.Add(line);
    }
}
