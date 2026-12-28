namespace Sovereign.Core;

public sealed record ExportTerm(Resource Goods, float Quantity, float NetPrice, int Days, bool PermitEndsFirst);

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

    // Only count days when both the cargo contract and a passage permit
    // apply. A longer supply agreement alone doesn't guarantee a market.
    private int ExportWindow(Treaty treaty)
    {
        int seller = treaty.Receiver, buyer = treaty.Proposer;
        int access = ActiveAgreements(seller, buyer).Where(t =>
                t.Kind == TreatyKind.FreightAccess && t.Proposer == buyer ||
                t.Kind == TreatyKind.MilitaryAccess && t.Proposer == seller)
            .Select(t => t.Expires).DefaultIfEmpty(Day).Max();
        return Math.Max(0, Math.Min(access, treaty.Expires) - Day);
    }

    public IEnumerable<ExportTerm> RailContracts(int viewer, int lineId)
    {
        if (!State.Railways.TryGetValue(lineId, out var line) || line.Nation != viewer ||
            DomesticRail(line) || !State.Buildings.TryGetValue(line.To, out var stop) ||
            !CanSeeBuilding(viewer, stop) || !RailDestination(viewer, line.To)) yield break;
        foreach (var agreement in ActiveAgreements(viewer, stop.Nation).Where(t => t.Receiver == viewer &&
                     IsSupplyTreaty(t.Kind) && CommercialDestination(t, stop) && !EmbargoApplies(t)).OrderBy(t => t.Id))
        {
            var (goods, quantity) = SupplyCargo(agreement);
            int days = ExportWindow(agreement);
            if (days > 0) yield return new(goods, quantity, agreement.NetPrice, days, days < agreement.Expires - Day);
        }
    }

    private bool FinanceEngine(Treaty treaty)
    {
        var seller = State.Nations[treaty.Receiver];
        if (!seller.Computer || seller.Administration.Paused || seller.Amount(Resource.Gold) < Rules.Conflict.GoldReserve + LocomotiveCost[Resource.Gold] ||
            FoodPressure(seller, Population(seller.Id))) return false;
        int days = ExportWindow(treaty);
        return days >= 4 && treaty.NetPrice * days >= LocomotiveCost[Resource.Gold] &&
            State.Nations[treaty.Proposer].Amount(Resource.Gold) >= treaty.BalanceDue;
    }

    private Building? ExportStock(Building platform, Resource item, float target) =>
        State.Buildings.Values.Where(b => b.Nation == platform.Nation && b.Id != platform.Id && b.Health > 0 &&
                b.Complete && FactoryStock(b, item) >= target + 4)
            .OrderBy(b => b.Position.DistanceTo(platform.Position)).ThenBy(b => b.Id)
            .FirstOrDefault(b => TravelRoute(BuildingEntrance(b), BuildingEntrance(platform), b.Nation).Count > 0);

    private void PlanExportRail(Treaty treaty, Resource material, float quantity)
    {
        var seller = State.Nations[treaty.Receiver];
        int id = seller.Id;
        if (!seller.Computer || seller.Administration.Paused || !seller.Research.Completed.Contains("rail-engineering") ||
            !CommercialPassage(id, treaty.Proposer) || EmbargoApplies(treaty) || treaty.Ended != null ||
            FoodPressure(seller, Population(id)) || !CommercialSurplus(id, material, quantity)) return;
        // A temporary closure or shift change must not start a second
        // construction project for the same customer.
        var existing = State.Railways.Values.Where(r => r.Nation == id && RailStation(id, r.From) &&
            RailStation(treaty.Proposer, r.To) && CommercialDestination(treaty, State.Buildings[r.To])).ToArray();
        if (existing.Length == 0)
        {
            if (treaty.PreferSea || !FinanceEngine(treaty) || ExportWindow(treaty) < 8 ||
                seller.Amount(Resource.Gold) < 45 || seller.Amount(Resource.Wood) <= 100 || seller.Amount(Resource.Steel) < 32) return;
            var starts = State.Buildings.Values.Where(b => RailStation(id, b.Id) && OnDuty(b));
            var stops = State.Buildings.Values.Where(b => CommercialDestination(treaty, b) &&
                RailDestination(id, b.Id, material) && OnDuty(b)).ToArray();
            var pairs = from origin in starts from destination in stops
                        orderby origin.Position.DistanceTo(destination.Position), origin.Id, destination.Id
                        select (origin, destination);
            foreach (var (origin, destination) in pairs)
            {
                var survey = SurveyRail(id, origin.Id, destination.Id);
                if (survey.Problem != null) continue;
                var budget = new Dictionary<Resource, float>(survey.Cost);
                foreach (var (item, cost) in LocomotiveCost) budget[item] = budget.GetValueOrDefault(item) + cost;
                float fuel = 2 * RailFuel(survey.Length);
                if (FactoryStock(origin, Resource.Fuel) < fuel && ExportStock(origin, Resource.Fuel, 2 * fuel) == null ||
                    FactoryStock(origin, material) < quantity && ExportStock(origin, material, 2 * quantity) == null ||
                    !RailBudgetReady(seller, origin, budget)) continue;
                if (BuildRail(id, origin.Id, destination.Id) == null) return;
            }
            return;
        }
        var line = existing.Where(r => !r.Closed && !RailFlooded(r) && RailDestination(id, r.To, material) && OnDuty(State.Buildings[r.From]))
            .OrderByDescending(r => OnDuty(State.Buildings[r.To])).ThenByDescending(r => r.Health >= 20)
            .ThenBy(r => r.Length).ThenBy(r => r.Id).FirstOrDefault();
        if (line == null) return;
        var source = State.Buildings[line.From];
        if (line.Construction >= 1 && line.Health < 35 && ExportWindow(treaty) >= 2 &&
            State.Nations[treaty.Proposer].Amount(Resource.Gold) >= treaty.BalanceDue)
            MaintainTrack(seller, line);
        if (line.Health < 20) return;
        if (!State.Trains.Values.Any(t => t.Line == line.Id && t.Material == material) && FinanceEngine(treaty))
            RailBudgetReady(seller, source, LocomotiveCost);
        float roundTrip = 2 * RailFuel(line.Length);
        foreach (var (item, target) in new[] { (Resource.Fuel, roundTrip * 2), (material, quantity * 2) })
        {
            if (FactoryStock(source, item) >= target / 2 ||
                State.Citizens.Values.Any(person => person.Nation == id && person.Freight is { } order &&
                    order.Destination == source.Id && order.Material == item)) continue;
            var hauler = AvailableHousingBuilders(id, 0).FirstOrDefault(worker => worker.Id != seller.Leader?.Citizen);
            if (hauler is null) return;
            var supply = ExportStock(source, item, target);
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
        if (RailFlooded(line)) return "Flooded track. New shipments can travel by land or sea while the water recedes.";
        var source = State.Buildings[line.From];
        if (!OnDuty(source)) return "Assign a worker to the departure station.";
        float fuel = 2 * RailFuel(line.Length);
        float missing = fuel - FactoryStock(source, Resource.Fuel);
        if (missing > 0) return $"Bring {missing:0.##} more fuel for the round trip.";
        if (!OnDuty(stop)) return "Waiting for the receiving station to confirm unloading.";
        if (train.AwaitingSignal != null) return "Waiting for shared track. Cargo and fuel remain at the station.";
        return $"Awaiting the next shipment. Keep {train.Reserve:0.#} at the origin.";
    }

    // A busy junction can coincide with every daily contract review. Queue a
    // request for one opening. No stock, fuel or payment changes hands yet.
    private void ReviewExportSignals()
    {
        foreach (var train in State.Trains.Values.Where(t => t.AwaitingSignal != null).OrderBy(t => t.Id).ToArray())
        {
            var slot = train.AwaitingSignal!;
            var line = State.Railways[train.Line];
            if (!State.Treaties.TryGetValue(slot.Treaty, out var sale) || sale.Ended != null || sale.Expires <= Day ||
                !IsSupplyTreaty(sale.Kind) || sale.Receiver != line.Nation || sale.LastPaidDay != Day ||
                !CommercialPassage(sale.Receiver, sale.Proposer) || EmbargoApplies(sale))
            {
                train.AwaitingSignal = null;
                continue;
            }
            if (!line.Closed && line.Health >= 20 && Tick < slot.Until && !RailFlooded(line) &&
                State.Trains.Values.Any(t => t.Moving && RailBlocks(TrainTrack(t)).Overlaps(RailBlocks(line)))) continue;
            train.AwaitingSignal = null;
            DispatchCommercialCargo(sale, allowWait: false);
        }
    }

    private bool DispatchTreatyTrain(Treaty treaty, Resource material, float quantity, bool allowWait = false)
    {
        FreightTrain? waiting = null;
        int seller = treaty.Receiver, buyer = treaty.Proposer;
        foreach (var line in State.Railways.Values)
        {
            if (line.Nation != seller || line.Closed || line.Construction < 1 || line.Health < 20 ||
                !RailStation(seller, line.From) || !RailStation(buyer, line.To) || RailFlooded(line)) continue;
            var source = State.Buildings[line.From];
            var destination = State.Buildings[line.To];
            float fuel = 2 * RailFuel(line.Length);
            // Require an unloading confirmation from the receiving platform
            // before paying round-trip fuel. Other transport can still serve.
            if (!CommercialDestination(treaty, destination) || !OnDuty(source) || !OnDuty(destination) ||
                FactoryStock(source, Resource.Fuel) < fuel || FactoryStock(source, material) < quantity ||
                CargoSpace(destination, material) -
                    InboundRail(destination.Id, material) - InboundFreight(destination.Id, material) < quantity) continue;
            var service = State.Trains.Values.Where(t => t.Line == line.Id && t.Material == material).ToArray();
            if (service.Length == 0 && FinanceEngine(treaty) &&
                CommissionTrain(seller, line.Id, material, 0) is null)
                service = [State.Trains.Values.Last()];
            var train = service.Where(t => !t.Moving && !t.Returning && t.TreatyId == 0 && t.AwaitingSignal == null && t.Load == 0 &&
                    t.Passengers is not { Length: > 0 } &&
                    FactoryStock(source, material) - t.Reserve >= quantity)
                .OrderBy(t => t.ReadySince).ThenBy(t => t.Id).FirstOrDefault();
            if (train == null) continue;
            if (State.Trains.Values.Any(t => t.Moving && RailBlocks(TrainTrack(t)).Overlaps(RailBlocks(line))))
            {
                waiting ??= train;
                continue;
            }
            // Fuel both legs at the seller's station. A revoked permit must
            // never strand a train or charge the other nation for its return.
            source.Inventory![(int)Resource.Fuel] -= fuel;
            State.Nations[seller].Spend(Resource.Fuel, fuel);
            if (HasFood && material == Resource.Food)
                train.CargoLots = PackFood(seller, source.Id, quantity);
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
        if (waiting == null || !allowWait || treaty.Kind == TreatyKind.GrainRelief || treaty.PreferSea ||
            !State.Nations[seller].Computer || State.Nations[seller].Administration.Paused || ExportWindow(treaty) < 2) return false;
        waiting.AwaitingSignal = new(treaty.Id, Tick + (long)(Rules.SecondsPerDay * Rules.TickRate * .75f));
        waiting.Status = "Waiting for shared track · cargo still at station";
        return true;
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
            SupplyCargo(treaty) == (train.Material, train.Load) && State.Nations[treaty.Proposer].Amount(Resource.Gold) >= treaty.BalanceDue)
        {
            var stop = State.Buildings[line.To];
            if (OnDuty(stop) && CargoSpace(stop, train.Material) >= train.Load)
            {
                UnpackFood(stop, train.CargoLots, train.Load);
                train.CargoLots = null;
                if (HasFood && train.Material == Resource.Food)
                {
                    FoodPlan(stop.Nation).Imports += train.Load;
                    FoodPlan(line.Nation).Exports += train.Load;
                }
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
        if (RailFlooded(line))
        {
            train.Status = train.Load > 0 ? "Flooded track · holding unpaid return" : "Flooded track · waiting to return";
            return;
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
