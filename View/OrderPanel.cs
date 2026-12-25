using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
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
        var rows = AdministrationRows(body);
        foreach (int id in Workers.Concat(Soldiers).Order())
        {
            if (!Sim.State.Citizens.TryGetValue(id, out var person)) continue;
            var row = Ui.Row(rows, 6);
            string action = person.Unit is null ? person.WorkOrder.ToString() : person.Order.ToString();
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
            foreach (var order in person.Orders) Ui.Text(rows, $"→ {order.Order} at {MapPoint(order.Destination)}", 14, Ui.Gold);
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
            foreach (var kind in Enum.GetValues<BuildingKind>().OrderByDescending(favourites.Contains))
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
                MenuButton(row, "Build", () => { CloseOverlay(); ChooseBuild(kind); }).Disabled =
                    rule.Technology is string tech && !Sim.State.Nations[0].Research.Completed.Contains(tech) ||
                    kind == BuildingKind.FreightStation && !Sim.HasLocalInventories;
            }
        }
        search.TextChanged += _ => Refresh();
        Refresh();
        MenuButton(body, "Return to campaign", CloseOverlay);
        search.GrabFocus();
    }
}
