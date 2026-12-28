using Godot;
using Sovereign.Core;
using Resource = Sovereign.Core.Resource;

namespace Sovereign.View;

public sealed partial class Game
{
    private int _selectedVessel, _coastalLanding;
    private bool _planningSeaPatrol;

    private void StageHullCheck()
    {
        var ship = Sim.State.Vessels.Values.First(v => v.Nation == 0 && v.Kind == VesselKind.CargoShip);
        ship.Health -= 34;
        ShowFleet(ship.HomePort);
        string before = Sim.Save();
        Press(_overlay!, "Repair hull", false);
        if (ship.Repair?.Port != ship.HomePort) throw new InvalidOperationException("No slipway assignment.");
        Press(_overlay!, "Stop repairs");
        if (ship.Repair is not null || Sim.Save() != before) throw new InvalidOperationException("Unused repair approval was charged.");
        Press(_overlay!, "Repair hull", false);
        GD.Print("Verified hull repair quote, slipway assignment and cancellation before the first charge.");
    }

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
        var scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, FollowFocus = true, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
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
            Ui.Text(identity, $"{ship.Health:0}/{hull.Health:0} integrity · {ship.Crew.Length} crew · {ship.Passengers.Length}/{hull.Seats} passengers", 13);
            Ui.Text(identity, $"{ship.Hold.Sum():0.#}/{Sim.CargoLimit(ship):0} cargo · {(ship.Moving ? "Underway" : "Stationary")}", 13, Ui.Muted);
            MenuButton(identity, $"Course · {ship.SeaOrders?.Count ?? 0} queued", () =>
            {
                SelectVessel(ship);
                CoursePanel(ship);
            }).TooltipText = ship.SeaBlock ?? $"Manage sailing orders, waypoints and current travel [{OrdersShortcut}]";
            if(Sim.HasAges)
            {
                var knowledge=Sim.State.Nations[0].Research.Completed;
                if(ship.Plating>0)Ui.Text(identity,$"Plating {ship.Plating:0.#}/60   ·   absorbs 40% of naval fire and halves storm delay",13,Ui.Gold);
                else if(knowledge.Contains("steel-hulls"))
                    MenuButton(identity,"Fit steel hull · 3 steel, 1 tool",()=>ShowFleet(port.GetSelectedId(),Sim.ProvisionVessel(0,ship.Id,true)??"Hull protected."));
                if(ship.MedicalStores>0)Ui.Text(identity,$"Ship's surgeon   ·   {ship.MedicalStores} treatments left   ·   12 health each",13,Ui.Gold);
                else if(knowledge.Contains("maritime-health"))
                    MenuButton(identity,"Hire surgeon · 4 food, 2 gold",()=>ShowFleet(port.GetSelectedId(),Sim.ProvisionVessel(0,ship.Id,false)??"Four treatments ready."));
            }
            if(Sim.HasAges&&ship.TideUntil>Sim.Day&&Sim.Eligible(ship.Nation,AgeBook.Current.ById["tidal-almanac"]))
                Ui.Text(identity,$"Tidal chart · port {ship.ObservedPort} · +30% manoeuvring for {ship.TideUntil-Sim.Day} days",13,Ui.Gold);
            if(Sim.HasAges&&hull.Seats>0)
            {
                Ui.Text(identity,$"Rescue radius {Sim.RescueRadius(ship)} m   ·   {hull.Seats-ship.Passengers.Length} seats free"+(ship.RescueDrone?"   ·   drone ready":""),13,Ui.Muted);
                if(!ship.RescueDrone&&Sim.State.Nations[0].Research.Completed.Contains("rescue-drones"))
                    MenuButton(identity,"Fit recovery drone · 1 tool, 1 fuel",()=>ShowFleet(port.GetSelectedId(),Sim.CommissionDrone(0,ship.Id)??"Rescue radius extended by 12 m for one distant wreck."));
            }
            if(Sim.HasAges&&ship.Kind==VesselKind.Warship&&Sim.State.Nations[0].Research.Completed.Contains("carriers"))
                FlightOrders(identity,-ship.Id,s=>ShowFleet(port.GetSelectedId(),s));
            if (ship.Ferry is { } ferry)
            {
                var people = ferry.Group.Select(id => Sim.State.Citizens.GetValueOrDefault(id))
                    .OfType<Citizen>().Where(p => p.Health > 0 && p.Migration?.Transport == ship.Id).ToArray();
                bool waiting = ship.Passengers.Length == 0;
                bool stranded = !ship.Crew.Any(id => Sim.State.Citizens.TryGetValue(id, out var c) && c.Health > 0 && c.Embarked == ship.Id);
                string status = waiting ? $"Gathering at port #{ferry.Origin}" : stranded ? "Crew lost" :
                    !ship.Moving ? "Waiting for a safe berth" : ferry.Recalled ? $"Returning to port #{ferry.Landing}" :
                    $"Sailing to port #{ferry.Landing}";
                Ui.Text(identity, $"Household #{people.FirstOrDefault()?.Household} · {status}", 15, Ui.Gold);
                Ui.Text(identity, stranded ? "Bring a fully crewed empty transport within 6 m." :
                    $"{people.Length} travellers · {people.Sum(p => p.Rations):0.##} food left · Avoiding patrols", 14, stranded ? Ui.Red : Ui.Muted);
                MenuButton(row, "Locate", () => { Camera.Focus(ship.Position); CloseOverlay(); });
                MenuButton(row, "Journey", () => ShowJourneys(transport: ship.Id));
                if (!ferry.Recalled)
                    MenuButton(row, waiting ? "Cancel boarding" : "Recall family", () =>
                    {
                        if (Sim.RecallFamily(0, ship.Id)) ShowFleet(port.GetSelectedId(),
                            waiting ? "Boarding cancelled. The household will seek safe shelter." : "The ship will seek a friendly port.");
                    });
                continue;
            }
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
            if (ship.Health < hull.Health)
            {
                void Repair(HullRepair? quote)
                {
                    int id = port.GetSelectedId();
                    string? problem = Sim.OrderHullRepair(0, ship.Id, quote);
                    ShowFleet(id, problem ?? (quote is null ? "Repairs stopped. Installed timber stays on the ship." :
                        $"Ship #{ship.Id} reserves the slipway at port #{id}. Sailing ends repairs."));
                }
                if (ship.Repair is { } job)
                {
                    MenuButton(commands, "Stop repairs", () => Repair(null));
                    Ui.Text(identity, $"Repairing at #{job.Port} · up to {job.Wood} wood left", 13, Ui.Gold);
                    if (Sim.RepairDelay(ship) is string reason)
                        Ui.Text(identity, reason, 13, Ui.Red);
                }
                else
                {
                    var quote = Sim.InspectHull(0, ship.Id, port.GetSelectedId());
                    var repair = MenuButton(commands, "Repair hull", () => Repair(quote));
                    void PriceRepair()
                    {
                        quote = Sim.InspectHull(0, ship.Id, port.GetSelectedId());
                        repair.Text = $"Repair hull · {quote.Wood} wood";
                        repair.Disabled = quote.Problem != null;
                        repair.TooltipText = quote.Problem ??
                            "A port worker uses one wood per second. Blockades and missing supplies pause work. Sailing stops repairs.";
                    }
                    port.ItemSelected += _ => PriceRepair();
                    PriceRepair();
                }
            }
            MenuButton(commands, "Sail", () =>
            {
                SelectVessel(ship);
                Camera.Focus(ship.Position);
                CloseOverlay();
                _hud?.Log(Sim.CanReplaceSeaDuty(0,ship.Id) ? "Right-click water to review taking command." :
                    Sim.SeaOrderProblem(0,ship.Id) ?? $"Right-click to sail. {ModText(Mod("Queue"))}right-click adds a stop.");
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
                    SelectVessel(ship);
                    _planningSeaPatrol = true;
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
            if (hull.Seats >= 2 && Sim.CargoLimit(ship) >= Sim.Rules.Buildings[BuildingKind.Dock].Cost.Values.Sum())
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
    private sealed class Boat(Node3D hull, Node3D sail, MeshInstance3D wake, int nation)
    {
        public readonly Node3D Hull = hull, Sail = sail;
        public readonly MeshInstance3D Wake = wake;
        public readonly int Nation = nation;
        public bool Placed;
        public float Yaw;
    }

    private readonly Dictionary<int, Boat> _models = [];
    private readonly Dictionary<(VesselKind, Color), (ArrayMesh Hull, ArrayMesh Sail)> _geometry = [];
    private readonly ShaderMaterial _wash = ShipArt.Wake();
    private readonly StandardMaterial3D _paint = Art.VertexPaint();
    private float _clock;

    public void Update(float dt, int speed, bool effects)
    {
        bool animate = !ClothFlags.ReducedMotion;
        float elapsed = speed > 0 ? dt : 0;
        if (animate && elapsed > 0)
        {
            _clock += elapsed;
            if (game.State.Vessels.Count != 0) _wash.SetShaderParameter("seconds", _clock);
        }
        foreach (var ship in game.State.Vessels.Values)
        {
            if (!_models.TryGetValue(ship.Id, out var boat) || boat.Nation != ship.Nation)
            {
                boat?.Hull.QueueFree();
                boat = Build(ship);
                root.AddChild(boat.Hull);
                _models[ship.Id] = boat;
            }
            var model = boat.Hull;
            model.Visible = ship.Nation == game.ObservationNation || game.VisibilityAt(game.ObservationNation, ship.Position) == Sight.Visible;
            if (!model.Visible)
            {
                boat.Placed = false;
                continue;
            }
            bool snap = !boat.Placed || speed > 4;
            float phase = _clock * 1.85f + ship.Id;
            var next = new Vector3(ship.Position.X, .16f + (animate ? Mathf.Sin(phase) * .062f : 0), ship.Position.Y);
            float blend = snap ? 1 : 1 - Mathf.Exp(-elapsed * (11 + speed));
            model.Position = model.Position.Lerp(next, blend);
            if (ship.Moving)
            {
                var ahead = ship.Path[ship.Waypoint] - ship.Position;
                if (ahead.LengthSquared > .0001f)
                {
                    float goal = Mathf.Atan2(ahead.X, ahead.Y);
                    boat.Yaw = snap ? goal : Mathf.LerpAngle(boat.Yaw, goal, 1 - Mathf.Exp(-elapsed * 6));
                }
            }
            model.Rotation = new Vector3(animate ? .034f * Mathf.Sin(phase * .83f) : 0, boat.Yaw,
                animate ? .052f * Mathf.Cos(phase) : 0);
            boat.Sail.Scale = new Vector3(1, 1, animate ? 1 + .16f * Mathf.Sin(phase * 1.49f) : 1);
            boat.Wake.Visible = animate && effects && ship.Moving;
            if (boat.Wake.Visible)
            {
                var horizontal = new Basis(Vector3.Up, boat.Yaw);
                boat.Wake.GlobalTransform = new Transform3D(horizontal, new Vector3(model.Position.X, .115f, model.Position.Z)
                    + horizontal * Vector3.Forward * (.35f * ShipArt.Length(ship.Kind)));
            }
            boat.Placed = true;
        }
        foreach (int id in _models.Keys.Where(id => !game.State.Vessels.ContainsKey(id)).ToArray())
        {
            _models[id].Hull.QueueFree();
            _models.Remove(id);
        }
    }

    private Boat Build(Vessel ship)
    {
        var color = nations.Color(ship.Nation);
        var key = (ship.Kind, color);
        if (!_geometry.TryGetValue(key, out var meshes))
            _geometry[key] = meshes = (ShipArt.Hull(ship.Kind, color), ShipArt.Canvas(ship.Kind, color));
        var model = new MeshInstance3D { Mesh = meshes.Hull, MaterialOverride = _paint };
        float length = ShipArt.Length(ship.Kind), mast = length * .65f;
        var sail = new MeshInstance3D { Mesh = meshes.Sail, MaterialOverride = _paint, Position = new(0, mast + .36f, .16f) };
        var wake = new MeshInstance3D
        {
            Mesh = new PlaneMesh { Size = new Vector2(length * 1.04f, length * 1.47f) },
            CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, MaterialOverride = _wash
        };
        model.AddChild(sail);
        model.AddChild(wake);
        Art.Flag(model, nations.Flag(ship.Nation), new Vector3(0, mast - .45f, 0));
        return new Boat(model, sail, wake, ship.Nation);
    }
}
