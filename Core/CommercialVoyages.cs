namespace Sovereign.Core;

public sealed record CommercialVoyage(int TreatyId, int Origin, int Destination, bool Returning = false)
{
    [System.Text.Json.Serialization.JsonIgnore] public bool Prize => Returning && TreatyId == 0;
}

public sealed partial class Simulation
{
    private void DispatchCommercialVoyage(Treaty treaty, Resource material, float quantity)
    {
        int seller = treaty.Receiver, buyer = treaty.Proposer;
        var receiving = State.Buildings.Values.Where(port => CommercialDestination(treaty, port) && IsPort(port.Kind) &&
                DepotCapacity(port, material) - LocalStock(port, material) >= quantity)
            .Select(port => (Port: port, Water: Berth(port.Position))).Where(landing => landing.Water is not null).ToArray();
        if (receiving.Length == 0) return;
        var ships = State.Vessels.Values.Where(ship => ship.Nation == seller && ship.Kind == VesselKind.CargoShip &&
            ship.Health > 0 && !ship.Moving && !ExpeditionShip(ship) && ship.Commerce is null && ship.Passengers.Length == 0 && ship.Hold.All(amount => amount <= .001f));
        foreach (var ship in ships)
        {
            if (!HasCrew(ship) || Docked(ship, ship.HomePort) is not Building source ||
                LocalStock(source, material) - ReservedAt(source.Id, material) < quantity) continue;
            foreach (var landing in receiving.OrderBy(port => port.Water!.Value.DistanceTo(ship.Position)).ThenBy(port => port.Port.Id))
            {
                Point berth = landing.Water!.Value;
                if (NavalBlockade(buyer, berth)) continue;
                var route = ConvoyRoute(seller, ship.Position, berth);
                if (route.Count == 0 || Rules.Vessels[ship.Kind].Cargo - ship.Hold.Sum() < quantity) continue;
                if (TransferShipCargo(seller, ship.Id, source.Id, material, quantity, load: true) != quantity) continue;
                ship.Path = route;
                ship.Waypoint = 0;
                ship.Commerce = new CommercialVoyage(treaty.Id, source.Id, landing.Port.Id);
                ProtectShipment(ship);
                Record(HistoricalEventKind.Voyage, seller, ship.Id, Rules.Vessels[ship.Kind].Name, ship.Position,
                    "Commercial shipment sailed with physical cargo", landing.Port.Id, quantity, [seller, buyer]);
                return;
            }
        }
        if (!State.Nations[seller].Computer || State.Vessels.Values.Any(ship => ship.Nation == seller && ship.Kind == VesselKind.CargoShip)) return;
        foreach (var source in State.Buildings.Values.Where(port => port.Nation == seller && IsPort(port.Kind) &&
                     port.Complete && port.Health > 0 && port.VesselWork is null && Workers(port.Id) > 0 &&
                     LocalStock(port, material) - ReservedAt(port.Id, material) >= quantity))
            if (Berth(source.Position) is Point from && receiving.Any(port => Water.Route(from, port.Water!.Value).Count > 0) &&
                LayKeel(seller, source.Id, VesselKind.CargoShip) is null) return;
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
            DepotCapacity(destination, material) - LocalStock(destination, material) < quantity ||
            State.Nations[treaty.Proposer].Amount(Resource.Gold) < treaty.Tribute || ship.Hold[(int)material] < quantity)
        {
            ReturnCommercialVessel(ship, voyage);
            return;
        }
        if (NavalBlockade(ship.Nation, water) || NavalBlockade(treaty.Proposer, water)) return;
        ship.Hold[(int)material] -= quantity;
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
