using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private bool _choosingFieldTarget;

    private void AssignFieldTarget(Vector2 screen, bool queue)
    {
        if (Spectating || Soldiers.Count == 0) return;
        if (PickCitizen(screen) is Citizen contact)
        {
            OrderAt(contact.Position, contact.Nation == 0 ? Order.Escort : Order.Focus, queue,
                objective: new FieldTarget(contact.Id, contact.Nation));
        }
        else if (PickBuilding(screen) is Building site && Sim.CanSeeBuilding(0, site))
            OrderAt(site.Position, Order.Focus, queue, objective: new FieldTarget(site.Id, site.Nation, true));
        else _hud?.Log("Choose your worker or a visible enemy unit or building.");
    }

    private static string FieldLabel(FieldTarget? target) => target is null ? "" :
        target.Structure ? $" · Building #{target.Id}" : $" · Person #{target.Id}";

    internal void ShowSelectedOrders()
    {
        if (Spectating) return;
        var body = CampaignPanel("Selected orders", 343, 232);
        var filters = new HFlowContainer();
        body.AddChild(filters);
        foreach (var group in Workers.Concat(Soldiers).Where(Sim.State.Citizens.ContainsKey)
            .Select(id => Sim.State.Citizens[id]).GroupBy(c => c.Unit))
        {
            string type = group.Key is UnitKind unit ? Simulation.UnitName(unit) : "Workers";
            Ui.Button(filters, $"{type} ({group.Count()})", () =>
            {
                ClearSelection();
                foreach (var member in group) (member.Unit is null ? Workers : Soldiers).Add(member.Id);
                CloseOverlay();
                _hud?.Refresh();
            });
        }
        if (Soldiers.Count > 0)
        {
            var command = Ui.Row(body, 8);
            MenuButton(command, "Escort or focus", () =>
            {
                CloseOverlay();
                AttackArmed = PatrolArmed = false;
                Placement = null;
                _choosingFieldTarget = true;
                _hud?.Log("Click your worker to escort, or a visible enemy to focus fire. Shift queues the order. Esc cancels.");
            }, true);
            Ui.Text(command, "Ctrl + right-click a worker or enemy  ·  Shift to queue", 14, Ui.Muted);
        }
        var rows = AdministrationRows(body);
        foreach (int id in Workers.Concat(Soldiers).Order())
        {
            if (!Sim.State.Citizens.TryGetValue(id, out var person)) continue;
            var row = Ui.Row(rows, 6);
            string action = person.Unit is null ? person.WorkOrder.ToString() : person.Order + FieldLabel(person.Objective);
            var label = Ui.Text(row, $"{person.PersonalName} · {action}", 15);
            label.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            MenuButton(row, "Locate", () => { CloseOverlay(); Camera.Focus(person.Position); });
            if (person.Moving) MenuButton(row, "Trace route", () => TraceOrders([person]));
            MenuButton(row, "Clear queue", () =>
            {
                person.PendingTasks = null;
                person.Orders.Clear();
                ShowSelectedOrders();
            }).Disabled = person.PendingTasks is null && person.Orders.Count == 0;
            if (person.Moving)
                Ui.Text(rows, $"Current route · {person.Path.Count - person.Waypoint} stops to {MapPoint(person.Destination)}", 13, Ui.Muted);
            foreach (var task in person.PendingTasks ?? [])
            {
                string name = task.Construction > 0 ? $"Build #{task.Construction}" :
                    task.Resource is GatherSource source ? $"Gather {source.Resource}" : "Move";
                Ui.Text(rows, $"→ {name} at {MapPoint(task.Destination)}", 14, Ui.Gold);
            }
            foreach (var order in person.Orders) Ui.Text(rows, $"→ {order.Order}{FieldLabel(order.Objective)} at {MapPoint(order.Destination)}", 14, Ui.Gold);
        }
        MenuButton(body, "Return to campaign", CloseOverlay);
    }

    private static string MapPoint(Point point) => $"({point.X:0}, {point.Y:0})";

    private void TraceOrders(Citizen[] people)
    {
        if (people.Length == 0 || Spectating) return;
        CloseOverlay();
        ClearSelection();
        foreach (var person in people) (person.Unit is null ? Workers : Soldiers).Add(person.Id);
        _view.TracedCitizens = people.Select(person => person.Id).ToArray();
        Camera.Focus(people[0].Position);
        _hud?.Refresh();
    }

    internal void ShowBuildingList(Rect2? area)
    {
        if (Spectating) return;
        var body = CampaignPanel(area is null ? "Construction catalogue" : "Selected buildings", 326, 246);
        var search = new LineEdit { PlaceholderText = "Search buildings" };
        body.AddChild(search);
        var rows = AdministrationRows(body);
        var favourites = Sim.State.Nations[0].FavouriteBuildings;
        void Refresh()
        {
            Ui.Clear(rows);
            if (area is Rect2 region)
            {
                foreach (var site in Sim.State.Buildings.Values.Where(b => b.Nation == 0 && b.Health > 0 &&
                    region.HasPoint(Camera.UnprojectPosition(_view.Land.Ground(b.Position)))))
                {
                    string name = $"{Sim.Rules.Buildings[site.Kind].Name} #{site.Id}";
                    if (!name.Contains(search.Text.Trim(), StringComparison.OrdinalIgnoreCase)) continue;
                    var row = Ui.Row(rows);
                    Ui.Text(row, name, 15).SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                    MenuButton(row, "Staffing", () => ShowStaffing(site));
                    MenuButton(row, "Locate", () => Locate(site));
                }
                return;
            }
            foreach (var kind in Enum.GetValues<BuildingKind>().Where(Sim.Rules.Buildings.ContainsKey).OrderByDescending(favourites.Contains))
            {
                var rule = Sim.Rules.Buildings[kind];
                if (!rule.Name.Contains(search.Text.Trim(), StringComparison.OrdinalIgnoreCase)) continue;
                var row = Ui.Row(rows);
                MenuButton(row, favourites.Contains(kind) ? "Unpin" : "Pin", () =>
                {
                    if (!favourites.Remove(kind)) favourites.Add(kind);
                    Refresh();
                });
                Ui.Text(row, rule.Name, 15).SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                Ui.Text(row, Ui.Cost(rule.Cost), 13, Ui.Muted);
                MenuButton(row, Sim.BuildLock(0,kind)!=null?"Research":"Build", () => { CloseOverlay(); ChooseBuild(kind); }).Disabled =
                    !Sim.HasAges && rule.Technology is string tech && !Sim.State.Nations[0].Research.Completed.Contains(tech) ||
                    kind == BuildingKind.FreightStation && !Sim.HasLocalInventories;
            }
        }
        search.TextChanged += _ => Refresh();
        Refresh();
        MenuButton(body, "Return to campaign", CloseOverlay);
        search.GrabFocus();
    }
}
