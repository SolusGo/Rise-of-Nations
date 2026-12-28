namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void VerifyCompanyRoutes(Balance rules,bool survival=false)
    {
        static void Check(bool ok, string why)
        {
            if (!ok) throw new InvalidOperationException(why);
        }
        var sim = New(rules, 42, world: new WorldSettings(LocalStores:true,Reconnaissance:true,Diplomacy:true,
            Food:survival?new FoodSettings{Automatic=false}:null));
        var state = sim.State;
        foreach (var n in state.Nations) { n.Computer = false; n.ConstructionAutomation = false; }
        var hall = sim.CourtSeat(state.Nations[0])!;
        var front = state.Citizens.Values.First(p => p.Nation == 0);
        front.Unit = UnitKind.Infantry;
        front.Position = front.OrderPoint = hall.Position + new Point(46, 6);
        front.Order = Order.Hold;
        front.Stance = SoldierStance.Passive;
        var team = sim.FormCompany(0, [front.Id], "Frontier relief")!;
        team.CarrierLimit = 1;
        team.CivilianFoodReserve = 2;
        sim.SetAutomaticSupply(team, true);
        var fortress = hall.Position + new Point(28, 24);
        var sealedStores = new List<Building>();
        for (int i = -1; i <= 1; i++)
        foreach (int j in new[] { -1, 1 })
        {
            var warehouse = sim.AddBuilding(0, BuildingKind.Warehouse, fortress + new Point(i * 8, j * 4), 1);
            warehouse.Inventory = new float[Nation.ResourceCount];
            warehouse.Inventory[(int)Resource.Food] = 15;
            state.Nations[0].Stock[(int)Resource.Food] += 15;
            sealedStores.Add(warehouse);
        }
        for (int i = -7; i <= 7; i++)
        for (int j = -6; j <= 6; j++)
            if (Math.Abs(i) == 7 || Math.Abs(j) == 6)
                sim.AddBuilding(0, BuildingKind.Wall, fortress + new Point(i * WallSpacing, j * WallSpacing), 1);
        team.PreferredFoodDepot = sealedStores[0].Id;
        team.BackupFoodDepot = sealedStores[1].Id;
        sim.RefreshPeople();
        sim.RefreshAssignments();
        state.Tick = team.Id % 8 * rules.TickRate;
        sim.Survey();
        Check(sealedStores.All(b => b.Position.DistanceTo(front.Position) < hall.Position.DistanceTo(front.Position) &&
            sim.TravelRoute(sim.BuildingEntrance(b), front.Position, 0).Count == 0), "The six closest stores need to be sealed.");
        sim.ReviewCompanySupply();
        Check(team.SupplyDepot == hall.Id, $"Seventh depot missing · {team.SupplyDepot} · {team.SupplyBlocker}");
        var courier = state.Citizens.Values.Single(p => p.Resupply?.Company == team.Id);
        courier.Position = sim.Entrance(hall, courier.Id);
        var mission = courier.Resupply!;
        float stock = sim.LocalStock(hall, Resource.Food);
        sim.CarryRations(courier, mission);
        sim.CarryRations(courier, mission);
        float pack = courier.Cargo;
        Check(courier.Moving && pack > 0 && mission.Automatic && Math.Abs(stock - sim.LocalStock(hall, Resource.Food) - pack) < .001f,
            "Rations must leave the real store exactly once.");
        var shifted = Load(rules, sim.Save());
        var relief = shifted.State.Citizens[courier.Id];
        var guard = shifted.State.Citizens[front.Id];
        var previous = relief.Destination;
        guard.Position = hall.Position + new Point(14, -9);
        shifted.RefreshPeople();
        var reserve = Load(rules, shifted.Save());
        var personal = Load(rules, shifted.Save());
        var orderedWorker = personal.State.Citizens[courier.Id];
        orderedWorker.Resupply = mission with { Automatic = false };
        personal.RecheckCarrier(orderedWorker);
        Check(orderedWorker.Destination == previous, "Manual destination changed during a march.");
        shifted.RecheckCarrier(relief);
        reserve.RecheckCarrier(reserve.State.Citizens[courier.Id]);
        Check(relief.Destination.DistanceTo(guard.Position) < 3 && relief.Cargo == pack &&
            shifted.Save() == reserve.Save(), "Automatic carrier kept marching to an abandoned position.");
        var snapshot = shifted.Save();
        var arrival = shifted.NextRations(0, team.Id);
        Check(arrival is { Seconds: > 0 } && arrival.Carrier == relief.Id && arrival.Food == pack &&
            arrival == reserve.NextRations(0, team.Id) && shifted.NextRations(1, team.Id) == null &&
            snapshot == shifted.Save(), "Arrival preview leaked, mutated, or lost a delivery.");
        shifted.SetAdministrationPause(0, true);
        var paused = Load(rules, shifted.Save());
        var diverted = paused.State.Citizens[courier.Id];
        Check(diverted.PausedDelivery != null && paused.NextRations(0, team.Id) == null &&
            paused.OrderWorkers(0, [diverted.Id], guard.Position) == 1, "Could not divert the paused delivery.");
        paused.SetAdministrationPause(0, false);
        Check(diverted.WorkOrder == WorkerOrder.Hold && diverted.PausedDelivery == null &&
            diverted.Resupply == null && diverted.Cargo == pack, "Resuming overrode the new worker order.");
        var cancelled = Load(rules, shifted.Save());
        cancelled.SetAutomaticSupply(cancelled.State.Companies[team.Id], false);
        cancelled.SetAdministrationPause(0, false);
        Check(cancelled.State.Citizens[courier.Id] is { PausedDelivery: null, Resupply: null },
            "Cancelled service resumed.");
        var ambush = state.Citizens.Values.First(c => c.Nation == 1);
        ambush.Unit = UnitKind.Infantry;
        ambush.Stance = SoldierStance.Passive;
        var midpoint = Point.Lerp(courier.Position, courier.Destination, .5f);
        var oldPath = courier.Path.ToArray();
        state.Nations[0].Intel.Nations.Add(1);
        Check(sim.DeclareWar(0, 1, "Supply routes") == null, "No conflict.");
        sim.RefreshPeople();
        sim.Survey();
        sim.RecheckCarrier(courier);
        Check(team.LastRouteAlertDay == 0 && courier.Path.SequenceEqual(oldPath), "An unseen unit changed the route.");
        ambush.Position = ambush.OrderPoint = midpoint;
        sim.RefreshPeople();
        sim.Survey();
        var threats = sim.SupplyThreats(0);
        Check(sim.CanSeeCitizen(0, ambush) && Exposed(courier.Position, courier.Path, threats), "The new contact must cover the route.");
        string before = sim.Save();
        Check(sim.ReviewSupplyRoute(0, team.Id, hall.Id) is { Detour: true, Exposed: false, Seconds: > 0 } &&
            sim.ReviewSupplyRoute(0, team.Id, sealedStores[0].Id) is { Problem: not null, Path.Length: 0 } &&
            sim.ReviewSupplyRoute(1, team.Id, hall.Id) == null && sim.Save() == before,
            "Supply route preview revealed orders or missed the detour.");
        var manual = Load(rules, before);
        var ordered = manual.State.Citizens[courier.Id];
        ordered.Resupply = mission with { Automatic = false };
        manual.RecheckCarrier(ordered);
        Check(ordered.Path.SequenceEqual(oldPath), "Manual run overridden.");
        var replay = Load(rules, before);
        sim.RecheckCarrier(courier);
        replay.RecheckCarrier(replay.State.Citizens[courier.Id]);
        Check(courier.Moving && !Exposed(courier.Position, courier.Path, threats) && team.LastRouteAlertDay == sim.Day &&
            !team.LastRouteExposed && courier.Cargo == pack && courier.Resupply == mission && replay.Save() == sim.Save(),
            "An automatic detour lost cargo, changed a destination or failed to replay.");
        var trapped = Load(rules, before);
        var runner = trapped.State.Citizens[courier.Id];
        trapped.State.Citizens[ambush.Id].Position = runner.Destination;
        trapped.RefreshPeople();
        trapped.Survey();
        trapped.RecheckCarrier(runner);
        trapped.RecheckCarrier(runner);
        Check(trapped.State.Companies[team.Id].LastRouteExposed && runner.Moving && runner.Cargo == pack &&
            trapped.State.History.Count(e => e.Kind == HistoricalEventKind.MilitarySupply && e.Subject == runner.Id &&
                e.Cause.Contains("no clear supply detour")) == 1, "Surrounded troops need one escort alert and a continuing delivery.");
        for (int i = 0; i < rules.TickRate * rules.SecondsPerDay * 2 && team.LastRationDelivery == 0; i++) sim.Advance();
        Check(team.LastRationDelivery > 0 && front.Rations > 0 && team.FoodLostInTransit == 0,
            "The relief shipment did not reach the company.");
        Console.WriteLine("PASS seventh depot, locked stores, automatic convoy detour, manual priority, paid load, one alert and actual delivery");
    }
}
