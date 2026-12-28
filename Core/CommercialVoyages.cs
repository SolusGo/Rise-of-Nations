namespace Sovereign.Core;

public sealed record CommercialVoyage(int TreatyId, int Origin, int Destination, bool Returning = false)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault)]
    public bool Relief { get; init; }
    [System.Text.Json.Serialization.JsonIgnore] public bool Prize => Returning && TreatyId == 0 && !Relief;
}

public sealed partial class Simulation
{
    public bool SetSeaPreference(int nation, int id, bool preferred)
    {
        if (!HasLocalInventories || !State.Treaties.TryGetValue(id, out var treaty) ||
            treaty.Kind is not (TreatyKind.IronSupply or TreatyKind.GrainSupply) ||
            treaty.Proposer != nation && treaty.Receiver != nation || treaty.Ended != null || Day >= treaty.Expires)
            return false;
        treaty.PreferSea = preferred;
        return true;
    }

    private bool DispatchCommercialVoyage(Treaty treaty, Resource material, float quantity, bool existingOnly = false)
    {
        int seller = treaty.Receiver, buyer = treaty.Proposer;
        var receiving = State.Buildings.Values.Where(port => CommercialDestination(treaty, port) && IsPort(port.Kind) &&
                CargoSpace(port, material) >= quantity)
            .Select(port => (Port: port, Water: Berth(port.Position))).Where(landing => landing.Water is not null).ToArray();
        if (receiving.Length == 0) return false;
        var ships = State.Vessels.Values.Where(ship => ship.Nation == seller && ship.Kind == VesselKind.CargoShip &&
            ship.Health > 0 && !ship.Moving && ship.SeaOrders is null && ship.Repair is null && !ExpeditionShip(ship) && ship.Commerce is null &&
            ship.Passengers.Length == 0 && ship.Hold.All(amount => amount <= .001f));
        Building? stagingPort = null;
        foreach (var ship in ships)
        {
            if (!HasCrew(ship) || Docked(ship, ship.HomePort) is not Building source) continue;
            bool shortOfCargo = LocalStock(source, material) - ReservedAt(source.Id, material) < quantity;
            if (shortOfCargo && !treaty.PreferSea) continue;
            foreach (var landing in receiving.OrderBy(port => port.Water!.Value.DistanceTo(ship.Position)).ThenBy(port => port.Port.Id))
            {
                Point berth = landing.Water!.Value;
                if (NavalBlockade(buyer, berth)) continue;
                var route = ConvoyRoute(seller, ship.Position, berth);
                if (route.Count == 0 || CargoLimit(ship) - ship.Hold.Sum() < quantity) continue;
                if (shortOfCargo)
                {
                    stagingPort ??= source;
                    break;
                }
                if (TransferShipCargo(seller, ship.Id, source.Id, material, quantity, load: true) != quantity) continue;
                ship.Path = route;
                ship.Waypoint = 0;
                ship.Commerce = new CommercialVoyage(treaty.Id, source.Id, landing.Port.Id);
                ProtectShipment(ship);
                Record(HistoricalEventKind.Voyage, seller, ship.Id, Rules.Vessels[ship.Kind].Name, ship.Position,
                    "Commercial shipment sailed with physical cargo", landing.Port.Id, quantity, [seller, buyer]);
                return true;
            }
        }
        if (!State.Nations[seller].Computer) return false;
        if (treaty.PreferSea && stagingPort is not null)
            StagePortDelivery(treaty, stagingPort, material, quantity);
        if (State.Vessels.Values.Any(ship => ship.Nation == seller && ship.Kind == VesselKind.CargoShip)) return false;
        if (existingOnly)
        {
            // A preference is a request, not permission to spend a player's
            // resources. An AI exporter can invest if several sailings remain.
            var hull = Rules.Vessels[VesselKind.CargoShip];
            var owner = State.Nations[seller];
            if (Population(seller) < 24 || treaty.Expires - Day < 18 || treaty.NetPrice * 4 < hull.Cost[Resource.Gold] ||
                FoodDays(seller, Population(seller)) < 8 || hull.Cost.Any(p => owner.Amount(p.Key) < 2 * p.Value) ||
                State.Buildings.Values.Any(b => b.Nation == seller && b.VesselWork?.Kind == VesselKind.CargoShip)) return false;
            foreach (var port in State.Buildings.Values.Where(b => b.Nation == seller && IsPort(b.Kind) &&
                         b.Complete && b.Health > 0 && b.VesselWork is null && Workers(b.Id) > 0))
            {
                if (Berth(port.Position) is not Point water || !receiving.Any(b =>
                    !NavalBlockade(buyer, b.Water!.Value) && ConvoyRoute(seller, water, b.Water.Value).Count > 0)) continue;
                if (LayKeel(seller, port.Id, VesselKind.CargoShip) is not null &&
                    !CanPayNearby(seller, hull.Cost, BuildingEntrance(port)))
                {
                    foreach (var item in hull.Cost.Where(p => p.Key != Resource.Gold && LocalStock(port, p.Key) < p.Value))
                        StagePortDelivery(treaty, port, item.Key, item.Value);
                }
                break;
            }
            return false;
        }
        foreach (var source in State.Buildings.Values.Where(port => port.Nation == seller && IsPort(port.Kind) &&
                     port.Complete && port.Health > 0 && port.VesselWork is null && Workers(port.Id) > 0 &&
                     LocalStock(port, material) - ReservedAt(port.Id, material) >= quantity))
            if (Berth(source.Position) is Point from && receiving.Any(port => Water.Route(from, port.Water!.Value).Count > 0) &&
                LayKeel(seller, source.Id, VesselKind.CargoShip) is null) break;
        return false;
    }

    // Prepare a single domestic load for a waiting merchant vessel. The
    // agreement still needs a real voyage before either treasury changes.
    private void StagePortDelivery(Treaty treaty, Building port, Resource material, float quantity)
    {
        var seller = State.Nations[treaty.Receiver];
        var people = State.Citizens.Values.Where(p => p.Nation == seller.Id && p.Health > 0).ToArray();
        if (people.Any(p => p.Freight is { } order && (order.ExportContract == treaty.Id ||
                order.Destination == port.Id && order.Material == material))) return;
        float reserve = material == Resource.Food ? 18 : 3;
        var source = State.Buildings.Values.Where(b => b.Nation == seller.Id && b.Id != port.Id &&
                b.Complete && b.Health > 0 && LocalStock(b, material) - ReservedAt(b.Id, material) >= reserve + quantity)
            .OrderBy(b => b.Position.DistanceTo(port.Position)).ThenBy(b => b.Id)
            .FirstOrDefault(b => TravelRoute(BuildingEntrance(b), BuildingEntrance(port), seller.Id).Count > 0);
        if (source is null) return;
        var worker = PortCarrier(seller, people, source, port);
        if (worker is not null && AssignFreight(seller.Id, [worker.Id], source.Id, port.Id, material,
                reserve, quantity * 2 + ReservedAt(port.Id, material)) == 1)
            worker.Freight!.ExportContract = treaty.Id;
    }

    private void AdvanceCommercialVessel(Vessel ship)
    {
        var voyage = ship.Commerce!;
        if (voyage.Returning)
        {
            if (voyage.Origin == 0 && Tick % (Rules.TickRate * 4) != 0) return;
            if (!State.Buildings.TryGetValue(voyage.Origin, out var home) || !CanReceiveShip(ship, home, unload: true) ||
                !ship.Moving && Docked(ship, home.Id) is null)
            {
                ReturnCommercialVessel(ship, voyage);
                return;
            }
            if (ship.Moving) return;
            ship.Commerce = null;
            float cargo = ship.Hold.Sum();
            UnloadHold(ship, home.Id);
            if (voyage.Prize)
            {
                string message = $"Captured ship #{ship.Id} delivered {cargo - ship.Hold.Sum():0.##} cargo at port #{home.Id}";
                Tell(ship.Nation, message);
                Record(HistoricalEventKind.Voyage, ship.Nation, ship.Id, Rules.Vessels[ship.Kind].Name,
                    ship.Position, message, home.Id, cargo - ship.Hold.Sum());
            }
            return;
        }

        if (voyage.Relief)
        {
            DeliverIslandRelief(ship, voyage);
            return;
        }
        if (!State.Treaties.TryGetValue(voyage.TreatyId, out var treaty) || !IsSupplyTreaty(treaty.Kind) ||
            treaty.Ended is not null || Day >= treaty.Expires || treaty.Receiver != ship.Nation ||
            !CommercialPassage(ship.Nation, treaty.Proposer) || EmbargoApplies(treaty) ||
            !State.Buildings.TryGetValue(voyage.Destination, out var destination) || !CommercialDestination(treaty, destination) ||
            !destination.Complete || destination.Health <= 0)
        {
            ReturnCommercialVessel(ship, voyage);
            return;
        }
        if (ship.Moving) return;
        var (material, quantity) = SupplyCargo(treaty);
        if (Berth(destination.Position) is not Point water || ship.Position.DistanceTo(water) > 3.8f ||
            CargoSpace(destination, material) < quantity ||
            State.Nations[treaty.Proposer].Amount(Resource.Gold) < treaty.BalanceDue || ship.Hold[(int)material] < quantity)
        {
            ReturnCommercialVessel(ship, voyage);
            return;
        }
        if (NavalBlockade(ship.Nation, water) || NavalBlockade(treaty.Proposer, water)) return;
        if (HasFood && material == Resource.Food)
        {
            UnpackFood(destination, ship.CargoLots, quantity);
            FoodPlan(destination.Nation).Imports += quantity;
            FoodPlan(ship.Nation).Exports += quantity;
            if (ship.CargoLots is { Count: 0 }) { ship.CargoLots = null; ship.FoodPort = 0; }
        }
        ship.Hold[(int)material] -= quantity;
        if (++treaty.SeaDeliveries == 1 && treaty.LastDeliveryDay != 0)
            RecordDiplomacy(treaty.Proposer, treaty.Receiver, treaty.Id,
                $"First shipment received by sea freight. {quantity:0.#} {material.ToString().ToLowerInvariant()} for {treaty.NetPrice:0.####} gold.");
        CompleteCommercialDelivery(treaty, voyage.Origin, destination, material, quantity, "sea freight");
        ReturnCommercialVessel(ship, voyage);
    }

    private void ReturnCommercialVessel(Vessel ship, CommercialVoyage voyage)
    {
        int port = RouteToHarbour(ship, voyage.Origin > 0 ? voyage.Origin : ship.HomePort, unload: true);
        if (port == 0 && voyage.Origin != 0)
            Record(HistoricalEventKind.Voyage, ship.Nation, ship.Id, Rules.Vessels[ship.Kind].Name, ship.Position,
                "Waiting offshore for a safe port with storage");
        ship.Commerce = voyage with { Returning = true, Origin = port };
    }
}
