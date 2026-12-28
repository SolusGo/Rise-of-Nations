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

    internal void ShowSelectedOrders() => OrderBook();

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
