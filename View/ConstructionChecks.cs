using Godot;
using Sovereign.Core;
using Resource = Sovereign.Core.Resource;

namespace Sovereign.View;

public sealed partial class Game
{
    private async Task CheckTreeFarms(Func<string, Task>? capture = null)
    {
        static void Check(bool ok, string reason)
        {
            if (!ok) throw new InvalidOperationException("Tree Farm · " + reason);
        }
        Mount(Simulation.New(_rules, 42, world: new(MapSize.Small, 1)), true);
        SetSpeed(0);
        var home = Sim.State.Nations[0].Capital;
        var site = home + new Point(-11, 0);
        Check(Sim.Place(0, BuildingKind.TreeFarm, site, out var why), why);
        var farm = Sim.State.Buildings.Values.Last();
        var people = Sim.IdleWorkers(0).Take(3).Select(c => c.Id).ToArray();
        Sim.OrderConstruction(0, people, farm.Id);
        for (int i = 0; i < 48 * Sim.Rules.TickRate && !farm.Complete; i++) Sim.Advance();
        Check(farm.Complete, "Construction");
        ChooseSites([farm.Id]);
        Camera.Focus(site, true);
        Camera.Zoom(2);
        Camera.Animate(1, Vector2.Zero, 0);
        var root = _hud!.Root;
        Press(root, "Set planting area");
        Check(_rallyArmed, "Placement failed to arm");
        MapOrder(home + new Point(44, 0), false);
        Check(farm.PlantingArea == null && _rallyArmed, "Out of range order");
        var point = home + new Point(-17, 9);
        MapOrder(point, false);
        Check(farm.PlantingArea == point && !_rallyArmed, "Minimap area");
        Press(root, "Plant around farm");
        Check(farm.PlantingArea == null, "Reset area");
        var command = Resolve(Vector2.Zero, point, false);
        Check(command.Action == "Plant trees", "Right-click action");
        Execute(command);
        Check(farm.PlantingArea == point, "Context area");
        if (capture != null) await capture("grove");
        int before = Sim.Trees.Count;
        Check(Sim.AssignWorkplace(0, [people[0]], farm.Id).Accepted > 0 || Sim.Workers(farm.Id) > 0, "Assign forester");
        var wild = Sim.Trees.Where(t => t.Harvestable).MinBy(t => t.Position.DistanceTo(home))!;
        var source = new GatherSource(Resource.Wood, wild.Position, .6f);
        Check(Sim.OrderWorkers(0, [people[1]], wild.Position, source) == 1, "Manual logging");
        void Render()
        {
            _view.Render(.016f, 0, false, Soldiers, Workers, 0, farm.Id, null, null, true, null);
            _hud!.Refresh();
        }
        for (int i = 0; i < 30 * Sim.Rules.TickRate && Sim.Trees.Count == before; i++) Sim.Advance();
        Check(Sim.Trees.Count > before, "No new roots");
        var seedling = Sim.Trees[before];
        Render();
        Check(!seedling.Harvestable, "Sapling");
        if (capture != null) await capture("saplings");
        for (int i = 0; i < 90 * Sim.Rules.TickRate && wild.Loads > 0; i++) Sim.Advance();
        Check(wild.Loads == 0 && Sim.TreeAt(wild.Position, .2f) == null, "Felling");
        Render();
        if (capture != null) await capture("clearing");
        for (int i = 0; i < 60 * Sim.Rules.TickRate && wild.Loads == 0; i++) Sim.Advance();
        Check(wild.Loads == Simulation.LoadsPerTree && !wild.Harvestable, "Replant a felled root");
        Render();
        for (int i = 0; i < 60 * Sim.Rules.TickRate && !wild.Harvestable; i++) Sim.Advance();
        Check(seedling.Harvestable && wild.Harvestable, "Maturity");
        Render();
        if (capture != null) await capture("woodland");
        GD.Print("PASS Tree Farm controls · placement, reset, right-click, planting, growth and cutting");
    }

    private async Task CheckRallyControls(Func<string, Task>? capture = null)
    {
        static void Check(bool valid, string issue)
        {
            if (!valid) throw new InvalidOperationException("Rally controls · " + issue);
        }
        Mount(Simulation.New(_rules, 42, world: new(LocalStores:true, Reconnaissance:true, Food:new() { Automatic=false })), true);
        SetSpeed(0);
        var hall = Sim.State.Buildings.Values.First(b => b.Nation == 0 && b.Kind == BuildingKind.TownHall);
        var dest = hall.Position + new Point(16, 0);
        var root = _hud!.Root;
        Camera.Focus(hall.Position, true);
        Camera.Animate(1, Vector2.Zero, 0);
        ChooseSites([hall.Id]);
        Press(root, "Free worker rally point");
        Press(_overlay!, "Place on map");
        Check(_rallyArmed, "Rally placement failed to arm");
        MapOrder(dest, false);
        Check(Sim.RallyFor(hall)?.Position == dest, "No worker flag");
        if (capture != null) await capture("flag");
        Press(root, "Free worker rally point");
        if (capture != null) await capture("workers");
        Press(_overlay!, "Pause");
        Check(Sim.RallyFor(hall)?.Disabled == true, "Pause");
        Press(_overlay!, "Resume");
        Check(Sim.RallyFor(hall)?.Disabled == false, "Resume");
        Press(_overlay!, "Clear");
        Check(Sim.RallyFor(hall) == null, "Clear");
        Press(_overlay!, "Close");
        GD.Print("PASS free worker rally controls · place, pause, resume and clear");

        var people = Sim.IdleWorkers(0).Take(2).ToArray();
        var scout = people[0];
        var other = people[1];
        scout.Unit = UnitKind.Scout;
        scout.Position = Sim.BuildingEntrance(hall);
        other.Unit = UnitKind.Infantry;
        ChooseUnits([scout.Id, other.Id]);
        if (capture != null) await capture("scouts");
        Press(root, "Scout packs");
        if (capture != null) await capture("packs");
        float old = Sim.State.Nations[0].Amount(Resource.Food);
        Press(_overlay!, "Pack 60 days");
        Check(Math.Abs(scout.Rations - 60 * Sim.Rules.Meal) < .01f && other.Rations == 0 &&
            Math.Abs(old - scout.Rations - Sim.State.Nations[0].Amount(Resource.Food)) < .01f, "Mixed scout pack order");
        GD.Print("PASS scout pack controls · mixed selection and inventory transfer");
    }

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
