namespace Sovereign.Core;

public sealed partial class Simulation
{
    private bool CanReceiveShip(Vessel ship, Building port, bool unload)
    {
        if (port.Nation != ship.Nation || !IsPort(port.Kind) || !port.Complete || port.Health <= 0 ||
            Berth(port.Position) is not Point water || NavalBlockade(ship.Nation, water)) return false;
        if (!unload) return true;
        for (int i = 0; i < ship.Hold.Length; i++)
        {
            float quantity = ship.Hold[i];
            if (quantity <= .001f) continue;
            var resource = (Resource)i;
            float space = HasLocalInventories ? ReceivingCapacity(port, resource, ship.Id) - LocalStock(port, resource) :
                Storage(ship.Nation, resource) - State.Nations[ship.Nation].Amount(resource);
            if (space < quantity) return false;
        }
        return true;
    }

    // Preserve the manifest while stranded. Recheck a full or blockaded
    // harbour on later service ticks instead of unloading into a lost port.
    private int RouteToHarbour(Vessel ship, int preferred, bool unload)
    {
        ship.Path.Clear();
        ship.Waypoint = 0;
        if (!HasCrew(ship)) return 0;
        foreach (var port in State.Buildings.Values.Where(b => b.Nation == ship.Nation && IsPort(b.Kind))
                     .OrderByDescending(b => b.Id == preferred)
                     .ThenBy(b => b.Position.DistanceTo(ship.Position)).ThenBy(b => b.Id))
        {
            if (!CanReceiveShip(ship, port, unload) || Berth(port.Position) is not Point berth ||
                !SetCourse(ship, berth, unload && (ship.AvoidPatrols || State.Nations[ship.Nation].Computer))) continue;
            if (ship.HomePort != port.Id)
            {
                Record(HistoricalEventKind.Voyage, ship.Nation, ship.Id, Rules.Vessels[ship.Kind].Name,
                    ship.Position, $"Diverted from port #{ship.HomePort} to open port #{port.Id}", port.Id);
                ship.HomePort = port.Id;
            }
            return port.Id;
        }
        return 0;
    }

    private void UnloadHold(Vessel ship, int port)
    {
        for (int i = 0; i < ship.Hold.Length; i++)
            if (ship.Hold[i] > .001f)
                TransferShipCargo(ship.Nation, ship.Id, port, (Resource)i, ship.Hold[i], load: false);
    }
}
