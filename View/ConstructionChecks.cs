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
