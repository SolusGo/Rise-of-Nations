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

    internal void ToggleDesignPin(BuildingKind kind)
    {
        if (Spectating) return;
        var favourites = Sim.State.Nations[0].FavouriteBuildings;
        bool removed = favourites.Remove(kind);
        if (!removed) favourites.Add(kind);
        _hud?.DesignPinChanged(kind);
        _hud?.Log($"{Sim.Rules.Buildings[kind].Name} {(removed ? "unpinned" : "added to Pinned")}.");
    }

    internal void ShowBuildingList(Rect2? area)
    {
        if (Spectating) return;
        var body = CampaignPanel(area is null ? "Construction catalogue" : "Selected buildings", 473, 315);
        var filters = Ui.Row(body, 8);
        var search = new LineEdit { PlaceholderText = area is null ? "Search designs or building types" : "Search buildings",
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, ClearButtonEnabled = true };
        filters.AddChild(search);
        var pinned = new CheckButton { Text = "Pinned only", Visible = area == null };
        filters.AddChild(pinned);
        var unlocked = new CheckButton { Text = "Unlocked only", Visible = area == null,
            TooltipText = "Hide designs that require research or different world settings. Material costs still apply." };
        filters.AddChild(unlocked);
        var rows = AdministrationRows(body);
        rows.AddThemeConstantOverride("separation",4);
        var footer = Ui.Row(body);
        var count = Ui.Text(footer, "", 14, Ui.Muted);
        count.VerticalAlignment = VerticalAlignment.Center;
        Ui.Space(footer);
        MenuButton(footer, "Return to campaign", CloseOverlay, true);
        var nation = Sim.State.Nations[0];
        var favourites = nation.FavouriteBuildings;
        HBoxContainer Line(BuildingKind type)
        {
            var strip = Ui.Inset(rows,rows.GetChildCount() % 2 == 0 ? new("#14272b") : new("#192e32"),11,7);
            var row = Ui.Row(strip,11);
            Heraldry.Mark(row,Heraldry.Symbol(type),27);
            return row;
        }
        void Refresh()
        {
            Ui.Clear(rows);
            string query = search.Text.Trim();
            if (area is Rect2 region)
            {
                foreach (var site in Sim.State.Buildings.Values.Where(b => b.Nation == 0 && b.Health > 0 &&
                    region.HasPoint(Camera.UnprojectPosition(_view.Land.Ground(b.Position)))))
                {
                    string name = $"{Sim.Rules.Buildings[site.Kind].Name} #{site.Id}";
                    if (!name.Contains(query, StringComparison.OrdinalIgnoreCase)) continue;
                    var row = Line(site.Kind);
                    var label = Ui.Text(row, name, 15);
                    Ui.Trim(label);
                    label.VerticalAlignment = VerticalAlignment.Center;
                    Ui.Text(row,site.Complete ? "Built" : $"{site.Progress:P0} complete",14,site.Complete ? Ui.Green : Ui.Gold)
                        .VerticalAlignment = VerticalAlignment.Center;
                    MenuButton(row, "Staffing", () => ShowStaffing(site));
                    MenuButton(row, "Locate", () => Locate(site));
                }
            }
            else foreach (var kind in Enum.GetValues<BuildingKind>().Where(Sim.Rules.Buildings.ContainsKey)
                .OrderByDescending(favourites.Contains))
            {
                if (pinned.ButtonPressed && !favourites.Contains(kind)) continue;
                var rule = Sim.Rules.Buildings[kind];
                string? research = Sim.BuildLock(0,kind);
                string? requirement = kind == BuildingKind.FreightStation && !Sim.HasLocalInventories ? "Requires local inventories" :
                    !Sim.HasAges && rule.Technology is string tech && !nation.Research.Completed.Contains(tech)
                    ? "Requires " + Sim.Rules.Technologies[tech].Name : null;
                if (unlocked.ButtonPressed && (research ?? requirement) != null) continue;
                string design = Sim.HasAges && research == null && !Sim.Studies(0).PreserveDesigns ?
                    Sim.DesignName(kind, Sim.CurrentAge(0)) : rule.Name;
                if (!rule.Name.Contains(query, StringComparison.OrdinalIgnoreCase) &&
                    !design.Contains(query, StringComparison.OrdinalIgnoreCase)) continue;
                var row = Line(kind);
                var info = Ui.Column(row,2);
                info.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                var title = Ui.Text(info,design,16);
                Ui.Emphasize(title);
                Ui.Trim(title);
                string? reason = requirement ?? research;
                var detail = Ui.Text(info, reason ?? (design.Equals(rule.Name, StringComparison.OrdinalIgnoreCase) ? rule.Description : rule.Name + "  ·  " + rule.Description),
                    13,reason == null ? Ui.Muted : Ui.Gold);
                Ui.Trim(detail);
                detail.MouseFilter = Control.MouseFilterEnum.Pass;
                detail.TooltipText = $"{rule.Name}   ·   {rule.Builders} builders\n{rule.Description}";
                var cost = Ui.Text(row, Ui.Cost(rule.Cost), 14, Ui.Muted);
                cost.VerticalAlignment = VerticalAlignment.Center;
                var pin = MenuButton(row, favourites.Contains(kind) ? "Unpin" : "Pin", () =>
                {
                    ToggleDesignPin(kind);
                    Refresh();
                });
                pin.CustomMinimumSize = new(65,31);
                pin.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
                if (favourites.Contains(kind)) pin.AddThemeColorOverride("font_color",Ui.Gold);
                var build = MenuButton(row, research != null ? "Research" : "Build", () => { CloseOverlay(); ChooseBuild(kind); });
                build.Disabled = requirement != null;
                build.CustomMinimumSize = new(94,31);
                build.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
                build.AddThemeColorOverride("font_color",research == null ? Ui.Green : Ui.Gold);
                build.TooltipText = $"{reason ?? rule.Description}\n{Ui.Cost(rule.Cost)}";
            }
            int total = rows.GetChildCount();
            count.Text = area == null ? $"{total} designs   ·   {favourites.Count} pinned" : $"{total} buildings";
            if (total == 0) Ui.Text(rows, "No matches. Try a different name or clear the filters.", 16, Ui.Gold);
        }
        void Filter()
        {
            rows.GetParent<ScrollContainer>().ScrollVertical = 0;
            Refresh();
        }
        search.TextChanged += _ => Filter();
        pinned.Toggled += _ => Filter();
        unlocked.Toggled += _ => Filter();
        Refresh();
        search.GrabFocus();
    }
}
