using Godot;
using Sovereign.Core;
using Resource = Sovereign.Core.Resource;

namespace Sovereign.View;

public sealed partial class Game
{
    internal void ShowFreight()
    {
        if (!_playing || Spectating || !Sim.HasLocalInventories) return;
        var frame = CampaignPanel("Depots and freight", 409, 282);
        var scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        frame.AddChild(scroll);
        var body = Ui.Column(scroll, 7);
        body.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        Ui.Text(body, $"Selected workers  ·  {Workers.Count}     Assign a route between operating depots.", 15, Ui.Muted);
        var material = FreightPicker(body, "Resource");
        foreach (var kind in Enum.GetValues<Resource>().Where(r => r != Resource.Gold))
            material.AddItem(kind.ToString(), (int)kind);
        material.Select(0);
        var origin = FreightPicker(body, "From");
        var destination = FreightPicker(body, "To");
        var reserve = OptionNumber(body, "Leave at origin", 5000, 1);
        reserve.MinValue = 0;
        var target = OptionNumber(body, "Keep at destination", 5000, 50);
        var priority = FreightPicker(body, "Priority");
        foreach (string level in FreightPriority) priority.AddItem(level);
        priority.Select(1);
        var carts = new CheckButton { Text = $"Hire horse carts for large loads  ·  {Simulation.CartFee} gold per trip" };
        body.AddChild(carts);
        NationText.Paragraph(body, $"One driver carries {Sim.CartCapacity(0):0.#} by cart or {Sim.PackCapacity(0):0.#} on foot. Carts are faster on roads and slower off road. Small loads and low funds use packs.", 14, Ui.Muted);
        var plan = new List<FreightStop>();
        var stops = Ui.Column(body, 4);
        var status = Ui.Text(frame, "", 14, Ui.Muted);
        status.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        var actions = Ui.Row(frame, 7);
        FreightStop Current() => new(origin.GetSelectedId(), destination.GetSelectedId(), (Resource)material.GetSelectedId(),
            (float)reserve.Value, (float)target.Value, priority.Selected);
        void Message(string message, bool error = false)
        {
            status.Text = message;
            status.AddThemeColorOverride("font_color", error ? Ui.Red : Ui.Muted);
        }
        Button add = null!, assign = null!, queue = null!;
        add = MenuButton(actions, "Add stop", () =>
        {
            var item = Current();
            if (item.Origin < 0 || item.Destination < 0 || item.Origin == item.Destination)
            {
                Message("Select two different depots.", true);
                return;
            }
            if (plan.Any(s => s.Origin == item.Origin && s.Destination == item.Destination && s.Material == item.Material))
            {
                Message("That shipment is already listed. Remove its row first to change it.", true);
                return;
            }
            plan.Add(item);
            RefreshStops();
        });
        assign = MenuButton(actions, "Assign route", () =>
        {
            int count = Sim.AssignFreightRoute(0, Workers, plan.Count > 0 ? plan : [Current()], carts.ButtonPressed);
            if (count == 0)
            {
                Message("Check each depot pair is reachable and select workers with empty hands.", true);
                return;
            }
            ShowFreightTraffic($"Assigned carriers  ·  {count}");
        }, true);
        queue = MenuButton(actions, "Queue one trip", () =>
        {
            var leg = plan.Count == 1 ? plan[0] : Current();
            if (!Sim.State.Buildings.TryGetValue(leg.Destination,out var depot))
            {
                Message("Choose a receiving depot.",true);
                return;
            }
            var receipts=Sim.QueueDelivery(0,Workers,leg,carts.ButtonPressed);
            Publish(new("Delivery",depot.Position),receipts);
            int accepted=receipts.Count(r=>r.Accepted);
            string? reason=receipts.FirstOrDefault(r=>!r.Accepted).Problem;
            Message($"{accepted}/{receipts.Count} one-trip deliveries accepted. {reason}",accepted==0);
        });
        queue.TooltipText="Append one delivery per selected worker. No cargo is reserved in advance. Recheck stock and access at pickup, then continue the worker queue.";
        MenuButton(actions, "Active routes", () => ShowFreightTraffic());
        MenuButton(actions, "Close", CloseOverlay);
        void RefreshStops()
        {
            Ui.Clear(stops);
            foreach (var stop in plan)
            {
                var row = Ui.Row(stops, 5);
                Ui.Text(row, StopLabel(stop), 14).SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                MenuButton(row, "Remove", () => { plan.Remove(stop); RefreshStops(); });
            }
            add.Disabled = origin.ItemCount < 2 || plan.Count >= Simulation.FreightStopLimit;
            assign.Disabled = Workers.Count == 0 || plan.Count == 0 && origin.ItemCount < 2;
            queue.Disabled = assign.Disabled || plan.Count > 1;
            assign.Text = plan.Count == 0 ? "Assign route" : $"Assign listed ({plan.Count})";
            Message(plan.Count > 0 ? $"Stops  ·  {plan.Count}/{Simulation.FreightStopLimit}     Only listed stops will run. Urgent first, equal priorities take turns." :
                origin.ItemCount < 2 ? "Two completed depots for this resource are needed." :
                "Assign this trip directly or add up to six stops. Full and empty stops are skipped.");
        }
        void UpdateRoutes()
        {
            Resource selected = (Resource)material.GetSelectedId();
            origin.Clear();
            destination.Clear();
            foreach (var store in Sim.State.Buildings.Values.Where(site => site.Nation == 0 && Sim.DepotCapacity(site, selected) > 0))
            {
                string town = Sim.SettlementOf(store)?.Name ?? "Outlying site";
                string name = $"{Sim.Rules.Buildings[store.Kind].Name} #{store.Id} · {town} · {Sim.LocalStock(store, selected):0.#}";
                origin.AddItem(name, store.Id);
                destination.AddItem(name, store.Id);
            }
            if (origin.ItemCount > 0) origin.Select(0);
            if (destination.ItemCount > 1) destination.Select(1);
            RefreshStops();
        }
        material.ItemSelected += _ => UpdateRoutes();
        UpdateRoutes();
    }

    private static readonly string[] FreightPriority = ["Low", "Normal", "Urgent"];

    private static string StopLabel(FreightStop stop) =>
        $"{FreightPriority[stop.Priority]}  ·  {stop.Material}  #{stop.Origin} → #{stop.Destination}  ·  Leave {stop.Reserve:0.#}  ·  Target {stop.Target:0.#}";

    private void ShowFreightTraffic(string? notice = null)
    {
        if (!_playing || Spectating || !Sim.HasLocalInventories) return;
        var frame = CampaignPanel("Freight  ·  Active routes", 422, 276);
        var personnel = Sim.State.Citizens.Values.Where(c => c.Health > 0 && c.Nation == 0 && c.Freight is { TreatyId: 0 })
            .OrderByDescending(c => Workers.Contains(c.Id)).ThenBy(c => c.Id).ToArray();
        var eligible = Soldiers.Where(id => Sim.State.Citizens.GetValueOrDefault(id) is
            { Nation: 0, Health: > 0, Embarked: 0, Unit: not (null or UnitKind.FlagBearer), Stance: not SoldierStance.Passive }).ToArray();
        if (notice is not null) Ui.Text(frame, notice, 15, Ui.Gold);
        NationText.Paragraph(frame, eligible.Length == 0
            ? "Select armed troops in Advance or Defend stance before opening Freight to assign an escort."
            : $"Available guards  ·  {eligible.Length}     An escort follows the driver until new orders.", 14, Ui.Muted);
        var rows = AdministrationRows(frame);
        if (personnel.Length == 0) Ui.Text(rows, "No active domestic freight routes.", 16, Ui.Muted);
        foreach (var person in personnel)
        {
            if (Sim.InspectFreight(0, person.Id) is not { } trip || person.Freight is not { } order) continue;
            var card = Ui.Column(rows, 5);
            string mode = order.StorageMove ? "Redistributing" : person.CartInUse ? "Cart" : order.Loaded ? "Pack" : "Collecting";
            Ui.Text(card, $"{person.PersonalName}    ·    {mode}    ·    {order.Material}   #{order.Origin} → #{order.Destination}", 18, Ui.Gold);
            string progress = person.Moving ? $"≈ {trip.Seconds:0.#} s to {(order.Loaded ? "delivery" : "pickup")}" :
                order.Loaded ? "Unloading or waiting for access" : "Waiting for stock, demand or access";
            string danger = trip.Threat ? "Hostile troops sighted" : "No threat in sight";
            NationText.Paragraph(card, $"{progress}   ·   {danger}   ·   Guards {trip.Guards}   ·   Carriers on this leg {trip.Traffic}",
                14, trip.Threat ? Ui.Red : Ui.Muted);
            NationText.Paragraph(card, $"On board {person.Cargo:0.#}   ·   Delivered {order.Delivered:0.#}   ·   " +
                (order.HireCarts ? "Cart hire allowed" : "Pack service"), 14, Ui.Muted);
            if (order.Stops is { } plan)
                foreach (var stop in plan) Ui.Text(card, StopLabel(stop), 14);
            if (order.Receipts is { Length: > 0 } receipts)
            {
                Ui.Text(card, "Recent deliveries", 14, Ui.Gold);
                foreach (var receipt in receipts)
                    Ui.Text(card, $"{new CampaignDate(receipt.Day)}   ·   {receipt.Quantity:0.#} {receipt.Material}   " +
                        $"#{receipt.Origin} → #{receipt.Destination}   ·   {(receipt.Cart ? "Cart" : "Pack")}   ·   {receipt.Seconds:0.#} s", 14, Ui.Muted);
            }
            var commands = Ui.Row(card, 6);
            MenuButton(commands, "Trace on map", () => TraceOrders([person]));
            MenuButton(commands, "Assign escort", () =>
            {
                int sent = Sim.Command(0, eligible, Order.Escort, person.Position, Formation.Column, objective: new FieldTarget(person.Id, 0));
                if (sent > 0) MilitaryVoice(MilitaryReply.Move);
                ShowFreightTraffic(sent == 0 ? "No escort could reach this driver." : $"Guards assigned  ·  {sent}");
            }).Disabled = eligible.Length == 0;
            if (order.Stops is not null)
                MenuButton(commands, order.FinishTrip ? "Ending after delivery" : order.Loaded ? "End after delivery" : "End route", () =>
                {
                    Sim.EndFreightRoute(0, person.Id);
                    ShowFreightTraffic();
                }).Disabled = order.FinishTrip;
            card.AddChild(new HSeparator());
        }
        var actions = Ui.Row(frame, 6);
        MenuButton(actions, "Plan route", ShowFreight);
        MenuButton(actions, "Close", CloseOverlay);
    }

    private static OptionButton FreightPicker(Node parent, string caption)
    {
        var row = Ui.Row(parent, 8);
        var label = Ui.Text(row, caption, 14);
        label.CustomMinimumSize = new Vector2(95, 0);
        var picker = new OptionButton { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        row.AddChild(picker);
        return picker;
    }
}
