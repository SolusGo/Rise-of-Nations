using Godot;
using Sovereign.Core;
using Resource = Sovereign.Core.Resource;

namespace Sovereign.View;

public sealed partial class Game
{
    private int _selectedVessel, _coastalLanding;
    private bool _planningSeaPatrol;

    internal void ShowFleet(int preferredPort = 0, string? message = null)
    {
        if (!_playing || Spectating) return;
        var body = CampaignPanel("Fleet and coastal yards", 487, 281);
        var ports = Sim.State.Buildings.Values.Where(site => site.Nation == 0 && site.Complete &&
            site.Health > 0 && Simulation.IsPort(site.Kind)).ToArray();
        var toolbar = Ui.Row(body, 8);
        var port = new OptionButton();
        toolbar.AddChild(port);
        foreach (var site in ports)
        {
            port.AddItem($"{Sim.Rules.Buildings[site.Kind].Name} #{site.Id}", site.Id);
            if (site.Id == preferredPort) port.Select(port.ItemCount - 1);
        }
        if (ports.Length > 0 && port.Selected < 0) port.Select(0);
        foreach (var site in ports)
            if (Sim.Berth(site.Position) is Point berth && Sim.NavalBlockade(0, berth))
                NationText.Paragraph(body, $"Port #{site.Id} is blockaded. Send armed ships or negotiate peace to restore deliveries.", 13, Ui.Red);
        var kind = new OptionButton();
        toolbar.AddChild(kind);
        foreach (var (value, specification) in Sim.Rules.Vessels)
            kind.AddItem(specification.Name, (int)value);
        if (kind.ItemCount > 0) kind.Select(0);
        var details = Ui.Text(body, message ?? "", 14, Ui.Muted);
        details.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        var build = MenuButton(toolbar, "Lay keel", () =>
        {
            string? problem = Sim.LayKeel(0, port.GetSelectedId(), (VesselKind)kind.GetSelectedId());
            ShowFleet(port.GetSelectedId(), problem ?? "Hull ordered. The crew must report to the yard before launch.");
        }, true);
        build.Disabled = ports.Length == 0 || kind.ItemCount == 0;
        var cost = Ui.Text(body, "", 13, Ui.Paper);
        void ShowCost()
        {
            if (ports.Length == 0) cost.Text = "Build a staffed Dock or Shipyard beside navigable water.";
            else if (Sim.Rules.Vessels.TryGetValue((VesselKind)kind.GetSelectedId(), out var vessel))
                cost.Text = $"{vessel.Crew} crew · {vessel.Seats} passengers · {vessel.Cargo:0} cargo · {Ui.Cost(vessel.Cost)}";
        }
        kind.ItemSelected += _ => ShowCost();
        ShowCost();
        var freight = Ui.Row(body, 7);
        var material = new OptionButton();
        freight.AddChild(material);
        foreach (var resource in Enum.GetValues<Resource>().Where(r => r != Resource.Gold)) material.AddItem(resource.ToString(), (int)resource);
        material.Select(0);
        var amount = new SpinBox { MinValue = 1, MaxValue = 150, Step = 1, Value = 10 };
        freight.AddChild(amount);
        Ui.Text(freight, "Cargo amount for load or unload", 14, Ui.Muted);
        if (Workers.Count + Soldiers.Count > 0) Ui.Text(freight, $"· {Workers.Count + Soldiers.Count} passengers selected", 13, Ui.Gold);
        var scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        body.AddChild(scroll);
        var list = Ui.Column(scroll, 7);
        list.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        var ships = Sim.State.Vessels.Values.Where(v => v.Nation == 0 && v.Health > 0).ToArray();
        if (ships.Length == 0) Ui.Text(list, "No vessels launched.", 14, Ui.Muted);
        foreach (var ship in ships)
        {
            var row = Ui.Row(list, 6);
            var identity = Ui.Column(row, 2);
            identity.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            var hull = Sim.Rules.Vessels[ship.Kind];
            Ui.Text(identity, $"{hull.Name} #{ship.Id}", 18, Ui.Gold, true);
            Ui.Text(identity, $"{ship.Health:0} integrity · {ship.Crew.Length} crew · {ship.Passengers.Length}/{hull.Seats} passengers", 13);
            Ui.Text(identity, $"{ship.Hold.Sum():0.#}/{hull.Cargo:0} cargo · {(ship.Moving ? "Underway" : "Stationary")}", 13, Ui.Muted);
            if (ship.Passage is { } passage && Sim.State.Citizens.TryGetValue(passage.Leader, out var leader))
            {
                string status = leader.Embarked == 0 ? $"Boarding at port #{passage.Origin}" :
                    ship.Moving ? $"Sailing to port #{passage.Destination}" : "Waiting for a safe berth";
                Ui.Text(identity, $"{leader.PersonalName} · {status} · Avoiding patrols", 14, Ui.Gold);
                MenuButton(row, "Locate", () => { Camera.Focus(ship.Position); CloseOverlay(); });
                continue;
            }
            if (ship.Kind is VesselKind.CargoShip or VesselKind.TroopTransport)
                MenuButton(identity, ship.AvoidPatrols ? "Avoid patrols on" : "Avoid patrols off", () =>
                {
                    if (!Sim.SetPatrolAvoidance(0, ship.Id, !ship.AvoidPatrols)) return;
                    ShowFleet(port.GetSelectedId(), ship.AvoidPatrols ?
                        "This ship will steer around sighted enemy guns or stop if the route closes. Unseen ships remain a risk." :
                        "Manual courses can pass through enemy gun range.");
                });
            if (ship.Kind == VesselKind.Warship)
            {
                var board = MenuButton(identity, ship.TakePrizes ? "Boarding on" : "Boarding off", () =>
                {
                    if (!Sim.SetBoarding(0, ship.Id, !ship.TakePrizes)) return;
                    ShowFleet(port.GetSelectedId(), ship.TakePrizes ?
                        "Close to 5 m with four sailors. Two can take an unscreened cargo ship at half integrity if its crew can escape and it carries no passengers." :
                        "This warship will fire without boarding.");
                });
                board.TooltipText = "Send two sailors to bring a captured merchant and its cargo home. Its crew needs a nearby friendly berth or rescue ship.";
            }
            if (ship.Crew.Length < hull.Crew)
            {
                Ui.Text(identity, $"{hull.Crew - ship.Crew.Length} crew vacancies", 13, Ui.Gold);
                if (ship.Passengers.Length == 0)
                    Ui.Text(identity, "Board workers to fill vacancies", 13, Ui.Muted);
                else MenuButton(identity, "Crew from passengers", () =>
                {
                    int count = Sim.StaffFromPassengers(0, ship.Id);
                    ShowFleet(port.GetSelectedId(), count > 0 ? $"{count} passengers joined the crew." :
                        "Board civilian workers at a friendly port. Soldiers, rescued people and the leader cannot be assigned.");
                });
            }
            if (ship.Patrolling) Ui.Text(identity, "Patrolling both ways", 13, Ui.Gold);
            if (ship.Commerce is CommercialVoyage commercial)
                Ui.Text(identity, commercial.Prize ? (ship.Moving ? "Captured ship returning" : "Captured ship awaiting berth") :
                    commercial.Relief ? (commercial.Returning ? "Island relief returning" : $"Food for port #{commercial.Destination}") :
                    commercial.Returning ? "Commercial voyage returning to port" : "Carrying a treaty shipment", 13, Ui.Gold);
            if (ship.Escort is { } duty && Sim.State.Vessels.TryGetValue(duty.Ship, out var escorted))
                Ui.Text(identity, $"Guarding #{duty.Ship}  ·  {ship.Position.DistanceTo(escorted.Position):0.#} m away", 13, Ui.Gold);
            foreach (var guard in ships.Where(v => v.Escort?.Ship == ship.Id))
                Ui.Text(identity, $"Escorted by #{guard.Id}", 13, Ui.Gold);
            int rescued = Sim.SurvivorsAboard(ship);
            if (rescued > 0) Ui.Text(identity, $"Rescued aboard · {rescued} · stop at a safe home port", 13, Ui.Gold);
            if (Sim.NavalBlockade(0, ship.Position)) Ui.Text(identity, "Enemy blockade", 13, Ui.Red);
            else if (ship.Kind == VesselKind.TroopTransport && Sim.LandingReport(0, ship.Id) is { } report)
                Ui.Text(identity, report, 13, Ui.Gold);
            var commands = new HFlowContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsStretchRatio = 2 };
            row.AddChild(commands);
            commands.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
            MenuButton(commands, "Sail", () =>
            {
                ClearSelection();
                _selectedVessel = ship.Id;
                Placement = null;
                Camera.Focus(ship.Position);
                CloseOverlay();
                _hud?.Log(ship.Commerce is null ? "Right-click navigable water to sail." :
                    "A manual sailing order replaces the shipment route. Cargo stays aboard.");
            }, true);

            if (ship.Kind is VesselKind.Escort or VesselKind.Warship or VesselKind.CoastalScout)
            {
                MenuButton(commands, ship.Patrolling ? "End patrol" : "Patrol", () =>
                {
                    if (ship.Patrolling)
                    {
                        ShowFleet(port.GetSelectedId(), Sim.OrderSeaPatrol(0, ship.Id, null) ?? $"Vessel #{ship.Id} holding position.");
                        return;
                    }
                    ClearSelection();
                    _selectedVessel = ship.Id;
                    _planningSeaPatrol = true;
                    Placement = null;
                    Camera.Focus(ship.Position);
                    CloseOverlay();
                    _hud?.Log("Right-click the other end of the patrol. The ship will return along the same route. Esc cancels.");
                });
            }
            MenuButton(commands, "Board", () => ShowFleet(port.GetSelectedId(), ShipNote(
                Sim.Embark(0, ship.Id, port.GetSelectedId(), Workers.Concat(Soldiers)), "people boarded")));
            MenuButton(commands, "Disembark", () => ShowFleet(port.GetSelectedId(), ShipNote(
                Sim.Disembark(0, ship.Id, port.GetSelectedId()), "passengers disembarked")));
            if (ship.Kind == VesselKind.TroopTransport)
            {
                MenuButton(commands, "Raid port", () => ShowFleet(port.GetSelectedId(),
                    Sim.LandRaid(0, ship.Id) ?? "Troops landed. Select survivors on shore for pickup."))
                    .TooltipText = "Stop within 17 metres of a visible enemy port. The whole party needs room to land together.\nSoldiers favour ground sheltered from visible guards and towers. Local stores require a day of rations each.";
                MenuButton(commands, "Pick up soldiers", () => ShowFleet(port.GetSelectedId(), ShipNote(
                    Sim.RecoverTroops(0, ship.Id, Soldiers), "selected soldiers recovered from the beach")))
                    .TooltipText = "Stop within 14 metres of selected soldiers on open ground. Enemy blockades prevent pickup.";
            }
            MenuButton(commands, "Load", () => ShowFleet(port.GetSelectedId(), ShipNote(
                Sim.TransferShipCargo(0, ship.Id, port.GetSelectedId(), (Resource)material.GetSelectedId(), (float)amount.Value, true), "units loaded")));
            MenuButton(commands, "Unload", () => ShowFleet(port.GetSelectedId(), ShipNote(
                Sim.TransferShipCargo(0, ship.Id, port.GetSelectedId(), (Resource)material.GetSelectedId(), (float)amount.Value, false), "units unloaded")));
            if (hull.Seats >= 2 && hull.Cargo >= Sim.Rules.Buildings[BuildingKind.Dock].Cost.Values.Sum())
                MenuButton(commands, "Land expedition", () =>
                {
                    ClearSelection();
                    _coastalLanding = ship.Id;
                    Placement = null;
                    Camera.Focus(ship.Position);
                    CloseOverlay();
                    _hud?.Log($"Choose an independent shore within reach of the ship. Bring two settlers and {Ui.Cost(Sim.Rules.Buildings[BuildingKind.Dock].Cost)}.");
                });
            if (ship.Kind is not (VesselKind.Warship or VesselKind.Escort)) continue;
            var orders = Ui.Row(list, 8);
            Ui.Text(orders, $"Guard orders for #{ship.Id}", 14, Ui.Muted);
            var targets = new OptionButton();
            orders.AddChild(targets);
            foreach (var target in ships.Where(v => v.Kind is VesselKind.CargoShip or VesselKind.TroopTransport))
            {
                targets.AddItem($"{Sim.Rules.Vessels[target.Kind].Name} #{target.Id}", target.Id);
                if (target.Id == ship.Escort?.Ship) targets.Select(targets.ItemCount - 1);
            }
            if (targets.ItemCount == 0) targets.AddItem("No transports available");
            var assign = MenuButton(orders, "Escort", () => ShowFleet(port.GetSelectedId(),
                Sim.OrderEscort(0, ship.Id, targets.GetSelectedId()) ?? $"Guard #{ship.Id} ordered to escort #{targets.GetSelectedId()}."), true);
            assign.Disabled = !ships.Any(v => v.Kind is VesselKind.CargoShip or VesselKind.TroopTransport);
            assign.TooltipText = "Keep within six metres of the transport and draw incoming fire when in range. A sailing order ends the escort.";
            MenuButton(orders, "Stand down", () => ShowFleet(port.GetSelectedId(),
                Sim.OrderEscort(0, ship.Id, 0) ?? $"Guard #{ship.Id} holding position.")).Disabled = ship.Escort is null;
        }
        MenuButton(body, "Return to campaign", CloseOverlay, true);
    }

    private static string ShipNote(float amount, string action) => amount > 0
        ? $"{amount:0.#} {action}." : "Ship, berth, nearby passengers or cargo space are unavailable.";
}

internal sealed class FleetView(Node3D root, Simulation game, NationVisuals nations)
{
    private readonly Dictionary<int, (Node3D Hull, int Nation)> _models = [];

    public void Update()
    {
        foreach (var ship in game.State.Vessels.Values)
        {
            if (!_models.TryGetValue(ship.Id, out var cached) || cached.Nation != ship.Nation)
            {
                cached.Hull?.QueueFree();
                cached = (Build(ship), ship.Nation);
                root.AddChild(cached.Hull);
                _models[ship.Id] = cached;
            }
            var model = cached.Hull;
            model.Visible = ship.Nation == game.ObservationNation || game.VisibilityAt(game.ObservationNation, ship.Position) == Sight.Visible;
            if (!model.Visible) continue;
            var next = new Vector3(ship.Position.X, .16f + Mathf.Sin(game.Time * 2.2f + ship.Id) * .045f, ship.Position.Y);
            var delta = next - model.Position;
            model.Position = next;
            if (ship.Moving && delta.X * delta.X + delta.Z * delta.Z > .001f)
                model.Rotation = new Vector3(0, Mathf.Atan2(delta.X, delta.Z), 0);
        }
        foreach (int id in _models.Keys.Where(id => !game.State.Vessels.ContainsKey(id)).ToArray())
        {
            _models[id].Hull.QueueFree();
            _models.Remove(id);
        }
    }

    private Node3D Build(Vessel ship)
    {
        var model = new Node3D();
        float length = ship.Kind == VesselKind.CoastalScout ? 3.65f : ship.Kind == VesselKind.Warship ? 7.2f : 5.8f;
        float width = length * .28f;
        Art.Box(model, new Vector3(width, .55f, length * .76f), new Vector3(0, .36f, 0), Art.Wood.Darkened(.25f));
        Art.Box(model, new Vector3(width * .78f, .12f, length * .71f), new Vector3(0, .69f, 0), Art.Wood.Lightened(.36f));
        for (int sign = -1; sign <= 1; sign += 2)
        {
            Art.Box(model, new Vector3(width * .49f, .42f, length * .25f), new Vector3(0, .43f, sign * length * .42f), Art.Wood);
            Art.Box(model, new Vector3(.14f, .23f, length * .75f), new Vector3(sign * width * .48f, .78f, 0), nations.Color(ship.Nation).Darkened(.19f));
        }
        float mast = length * .65f;
        Art.Box(model, new Vector3(.13f, mast, .13f), new Vector3(0, .72f + mast * .5f, 0), Art.Wood);
        Art.Box(model, new Vector3(width * 1.30f, mast * .58f, .12f), new Vector3(0, .79f + mast * .60f, .22f), Art.Linen.Lightened(.21f));
        Art.Flag(model, nations.Flag(ship.Nation), new Vector3(0, mast - .04f, 0));
        return model;
    }
}
