using Godot;
using Sovereign.Core;
using Resource = Sovereign.Core.Resource;

namespace Sovereign.View;

public sealed partial class Game
{
    private async Task CheckConstructionControls(Func<string, Task>? capture = null)
    {
        static void Check(bool valid, string reason)
        {
            if (!valid) throw new InvalidOperationException("Construction controls · " + reason);
        }
        var settings = WorldSettings.Standard with { LocalStores = true, Food = new() { Automatic = false } };
        Mount(Simulation.New(_rules, 42, world: settings), true);
        SetSpeed(0);
        var owner = Sim.State.Nations[0];
        var centre = owner.Capital;
        var hall = Sim.State.Buildings.Values.First(b => b.Nation == 0);
        Camera.Focus(centre);
        Camera.Animate(1, Vector2.Zero, 0);
        var root = _hud!.Root;
        var before = Sim.Save();
        Press(root, "All items");
        var entries = InventoryRows(0);
        foreach (var material in Enum.GetValues<Resource>())
            Check(entries.Single(e => e.Category == "Resources" && e.Name == material.ToString()).Quantity ==
                (material == Resource.Gold ? owner.Treasury : owner.Amount(material)), $"Resource {material}");
        foreach (var item in FoodCatalog.All)
        {
            double stock = Sim.Food.Stores.Values.Where(s => s.Nation == 0).SelectMany(s => s.Lots)
                .Where(l => l.Kind == item.Kind).Sum(l => (double)l.Amount);
            Check(entries.Any(e => e.Name == item.Name && e.Quantity == stock), $"Missing goods · {item.Name}");
        }
        Check(entries.Count(e => e.Category == "Livestock") == Enum.GetValues<StockKind>().Length, "Missing species");
        if (capture != null) await capture("items");
        var search = _overlay!.FindChildren("*", "LineEdit", true, false).OfType<LineEdit>().First();
        search.Text = "sTeEl";
        search.EmitSignal(LineEdit.SignalName.TextChanged, search.Text);
        bool Labelled(string phrase) => _overlay!.FindChildren("*", "Label", true, false).OfType<Label>()
            .Any(l => l.IsVisibleInTree() && l.Text.Equals(phrase, StringComparison.Ordinal));
        Check(Labelled("Steel") && !Labelled("Iron"), "Stock search");
        var filter = _overlay.FindChildren("*", "CheckButton", true, false).OfType<CheckButton>().First();
        filter.ButtonPressed = true;
        Check(!Labelled("Steel"), "In-stock filter");
        Press(_overlay, "Return to campaign");
        Check(before == Sim.Save(), "Viewing stock changed the campaign");
        GD.Print($"PASS all items · {entries.Count} rows, national stock, lots, herds, search and in-stock filter");

        var houseTile = (Button)root.FindChild("DesignHouse", true, false);
        var roadTile = (Button)root.FindChild("DesignRoad", true, false);
        async Task RightClick(Button tile)
        {
            if (capture == null)
            {
                using var click = new InputEventMouseButton { ButtonIndex = MouseButton.Right, Pressed = true };
                tile.EmitSignal(Control.SignalName.GuiInput, click);
                return;
            }
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);
            var at = tile.GetGlobalRect().GetCenter();
            var viewport = GetViewport();
            viewport.PushInput(new InputEventMouseMotion { Position = at, GlobalPosition = at }, true);
            foreach (bool down in new[] { true, false })
                viewport.PushInput(new InputEventMouseButton { Position = at, GlobalPosition = at,
                    ButtonIndex = MouseButton.Right, Pressed = down }, true);
        }
        Press(root, "Pinned");
        Press(root, "Find designs to pin");
        Press(_overlay!, "Return to campaign");
        Press(root, "Civic");
        await RightClick(houseTile);
        Check(owner.FavouriteBuildings.SequenceEqual([BuildingKind.House]) && Placement == null, "House right-click");
        Press(root, "Transport");
        await RightClick(roadTile);
        Press(root, "Road");
        Press(root, "Pinned");
        Check(Placement == BuildingKind.Road && houseTile.IsVisibleInTree() && roadTile.IsVisibleInTree(),
            "Pinned designs across categories");
        Check(Simulation.Load(_rules, Sim.Save()).State.Nations[0].FavouriteBuildings.SequenceEqual(owner.FavouriteBuildings),
            "Pinned designs on reload");
        if (capture != null) await capture("pinned");
        await RightClick(roadTile);
        Check(Placement == null && !roadTile.IsVisibleInTree() && houseTile.IsVisibleInTree(), "Unpin active design");
        Press(root, "Construction");
        Press(_overlay!, "Unpin");
        Press(_overlay!, "Return to campaign");
        Check(!houseTile.IsVisibleInTree() && owner.FavouriteBuildings.Count == 0, "Catalogue changes reach the palette");
        Press(root, "Civic");
        Check(before == Sim.Save(), "Pin and unpin changed other campaign data");
        GD.Print("PASS pinned designs · right-click, placement, filtering, catalogue and reload");

        var start = centre + new Point(-7, 11);
        var end = start + new Point(11, 0);
        ChooseBuild(BuildingKind.Wall);
        StartInfrastructure(BuildingKind.Wall, start);
        ExtendInfrastructure(BuildingKind.Wall, end);
        Check(InfrastructureDraft.Count == 6, $"Wall preview {InfrastructureDraft.Count} · {InfrastructureProblem}");
        Sim.SetManualConstructionStaffing(0, true);
        CommitInfrastructure(BuildingKind.Wall, Project(end));
        ChooseBuild(BuildingKind.Wall);
        var pieces = Sim.State.Buildings.Values.Where(b => b.Nation == 0 && b.Kind == BuildingKind.Wall).ToArray();
        Check(pieces.Length == 6 && pieces.Any(b => Sim.Builders(b) > 0), "Drag did not dispatch Auto work");
        Sim.SetManualConstructionStaffing(0, false);
        Check(Sim.Place(0, BuildingKind.House, centre + new Point(-11, 0), out var issue), issue);
        var house = Sim.State.Buildings.Values.Last();
        // Disabling Auto work releases its crews. Give the wall a manual crew for the filter check.
        var builder = Sim.State.Citizens.Values.First(c => Sim.CanOrder(c, 0));
        Check(Sim.OrderConstruction(0, [builder.Id], pieces[0].Id) == 1 && Sim.Builders(house) == 0, "Mixed staffing");
        _hud.Refresh();
        var entriesBox = (VBoxContainer)root.FindChild("QueuedSites", true, false);
        var waiting = root.FindChildren("*", "Button", true, false).OfType<Button>().Single(b => b.Text == "Waiting only");
        void ToggleWaiting()
        {
            waiting.ButtonPressed = !waiting.ButtonPressed;
            waiting.EmitSignal(BaseButton.SignalName.Pressed);
        }
        Press(root, "Queue (2)");
        Check(entriesBox.GetChildCount() == 2, "Route and house queue");
        ToggleWaiting();
        Check(entriesBox.GetChildCount() == 1 && entriesBox.GetChild<Button>(0).Text.Contains($"#{house.Id}"),
            "Waiting filter must hide the staffed wall route and keep the unstaffed house");
        if (capture != null) await capture("waiting");
        ToggleWaiting();
        Check(entriesBox.GetChildCount() == 2, "Clearing the queue filter");
        Press(root, "Queue (2)");
        GD.Print("PASS waiting filter · grouped walls, house and clearing filter");
        var anchor = pieces[1];
        if (capture != null) await capture("route");
        using var click = new InputEventMouseButton { Pressed = true, ButtonIndex = MouseButton.Left,
            Position = Project(anchor.Position), DoubleClick = true };
        MouseButtonInput(click);
        Check(GroupedFoundations && Site == anchor.Id && _sites.SetEquals(pieces.Select(b => b.Id).Append(house.Id)),
            $"Double-click selected {_sites.Count} sites with anchor {Site} instead of {anchor.Id}");
        if (capture != null) await capture("sites");
        Press(root, "Prioritise all");
        Check(pieces.All(b => b.Priority == 1) && house.Priority == 1 && hall.Priority == 0, "Grouped priority");
        Press(root, "Batch");
        Press(_overlay!, "Only " + Sim.Rules.Buildings[BuildingKind.Wall].Name);
        Check(_sites.SetEquals(pieces.Select(b => b.Id)), "Type filter");
        Press(_overlay!, "Cancel sites · 6");
        Press(_overlay!, "Keep building");
        Check(pieces.All(b => b.Health > 0), "Backing out removed a wall");
        Press(_overlay!, "Close");
        Press(root, "Cancel sites · 6");
        if (capture != null) await capture("cancel");
        Press(_overlay!, "Confirm cancellation");
        Check(pieces.All(b => !Sim.State.Buildings.ContainsKey(b.Id)) && Sim.State.Buildings.ContainsKey(house.Id) &&
            Sim.State.Buildings.ContainsKey(hall.Id) && Site == 0, "Wrong cancellation scope");
        EquivalentSites(hall, false);
        Check(_sites.SetEquals([hall.Id]), "Finished selection included foundations");
        GD.Print("PASS construction controls · drag, Auto work, double-click, priority, filtering and cancellation");
    }
}
