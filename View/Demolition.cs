using Godot;
using Sovereign.Core;
using Resource = Sovereign.Core.Resource;

namespace Sovereign.View;

public sealed partial class Game
{
    internal void ShowDemolition(Building site)
    {
        var world = Sim;
        int id = site.Id;
        var kind = site.Kind;
        var position = site.Position;
        long tick = world.Tick;
        bool Current() => _playing && ReferenceEquals(Sim, world) && !Spectating && Site == id &&
            !world.TickInProgress && _fieldWork is null && world.Tick == tick &&
            world.State.Buildings.TryGetValue(id, out var selected) && ReferenceEquals(site, selected) &&
            site.Nation == 0 && site.Kind == kind && site.Position == position && site.Complete;

        if (_overlay is not null || !Current()) return;
        string name = world.DesignName(site);
        string? problem = world.DemolitionProblem(0, id);
        // A campaign overlay suspends simulation and map input without changing the player's speed.
        var body = CampaignPanel($"Demolish {name}?", 300, 195);
        var panel = _overlay;
        Ui.Text(body, $"PAUSED    ·    Site #{id}    ·    Level {site.Level}    ·    ({position.X:0}, {position.Y:0})", 14, Ui.Muted);
        var warning = NationText.Paragraph(body, problem ?? "This cannot be undone. The site will be cleared immediately, leaving no ruins. You receive no materials back.", 16, Ui.Red);
        var rows = AdministrationRows(body);
        NationText.Paragraph(rows, "Demolition destroys stored goods and unfinished projects. Workers and residents survive.", 15, Ui.Paper);
        if (kind == BuildingKind.Road)
            NationText.Paragraph(rows, "Only the selected road segment will be removed. This may break a route.", 15, Ui.Gold);
        int residents = world.Residents(id), workers = world.Workers(id);
        if (residents > 0 || workers > 0)
            Ui.Text(rows, $"Workers released   {workers}      Residents losing their homes   {residents}", 15, Ui.Gold);
        var stock = Enum.GetValues<Resource>().Where(item => world.LocalStock(site, item) > 0)
            .Select(item => $"{world.LocalStock(site, item):0.##} {item}").ToArray();
        if (stock.Length > 0) NationText.Paragraph(rows, "Stock lost   " + string.Join(" · ", stock), 15, Ui.Gold);
        if (site.WaitingHarvest is { Count: > 0 } harvest)
            NationText.Paragraph(rows, "Goods awaiting storage lost   " +
                string.Join(" · ", harvest.Select(item => $"{item.Value:0.##} {item.Key}")), 15, Ui.Gold);
        if (site.CropStock > 0)
            Ui.Text(rows, $"Uncollected food lost   {site.CropStock:0.##}", 15, Ui.Gold);
        if (world.HasFood && world.Food.Fields.TryGetValue(id, out var field))
            NationText.Paragraph(rows, $"Field lost   {field.Crop} · {field.Stage} · {field.SavedSeeds:0.##} saved seeds", 15, Ui.Gold);
        if (world.HasFood && world.Food.Herds.TryGetValue(id, out var herd))
        {
            if (herd.Count > 0) Ui.Text(rows, $"Livestock lost   {herd.Species} · {herd.Adults} adults · {herd.Young} young", 15, Ui.Gold);
            if (herd.Products.Count > 0)
                NationText.Paragraph(rows, "Animal products lost   " +
                    string.Join(" · ", herd.Products.Select(item => $"{item.Value:0.##} {item.Key}")), 15, Ui.Gold);
        }
        if (site.Queue.Count > 0)
            Ui.Text(rows, $"Training cancelled   {site.Queue.Count} recruits released", 15, Ui.Gold);
        if (site.VesselWork is { } vessel)
            NationText.Paragraph(rows, $"Shipbuilding cancelled   {vessel.Kind} · {vessel.Progress:P0} built · {vessel.Crew.Length} crew released", 15, Ui.Gold);

        var actions = Ui.Row(body);
        var cancel = MenuButton(actions, "Cancel", () => { if (ReferenceEquals(_overlay, panel)) CloseOverlay(); }, true);
        Ui.Space(actions);
        var confirm = new Button { Text = "Confirm demolition", Disabled = problem is not null };
        confirm.AddThemeColorOverride("font_color", Ui.Red);
        confirm.Pressed += Confirm;
        actions.AddChild(confirm);
        cancel.GrabFocus();

        void Confirm()
        {
            if (!ReferenceEquals(_overlay, panel) || problem is not null) return;
            problem = Current() ? world.Demolish(0, id) : "The selection has changed. Select the structure again.";
            if (problem is not null)
            {
                warning.Text = problem;
                confirm.Disabled = true;
                cancel.GrabFocus();
                return;
            }
            ClearSelection();
            CloseOverlay();
            _hud?.Refresh(true);
        }
    }

    private async Task VerifyDemolitionInput(string? screenshot = null)
    {
        var world = Simulation.New(_rules, 42, world: WorldSettings.Standard with { Diplomacy = true });
        var at = world.State.Nations[0].Capital + new Point(0, 11);
        if (!world.Place(0, BuildingKind.Gate, at, out var reason)) throw new InvalidOperationException(reason);
        var gate = world.State.Buildings.Values.Last();
        Mount(world, true);
        if (screenshot != null) SetSpeed(0);
        var hud = _hud!;
        var root = hud.Root;
        bool Shown(string text) => root.FindChildren("*", "Button", true, false).OfType<Button>()
            .Any(button => button.IsVisibleInTree() && button.Text == text);
        FocusSite(world.State.Buildings.Values.First(b => b.Nation == 1 && b.Complete).Id);
        if (Shown("Demolish")) throw new InvalidOperationException("A foreign structure exposed demolition.");
        FocusSite(world.State.Buildings.Values.First(b => b.Nation == 0 && b.Kind == BuildingKind.TownHall).Id);
        Press(root, "Demolish");
        var blocked = _overlay ?? throw new InvalidOperationException("The capital needs a protection message.");
        if (!blocked.FindChildren("*", "Button", true, false).OfType<Button>()
            .Any(b => b.Text == "Confirm demolition" && b.Disabled))
            throw new InvalidOperationException("The seat of government allowed demolition.");
        Press(blocked, "Cancel");
        FocusSite(gate.Id);
        if (!Shown("Cancel site") || Shown("Demolish"))
            throw new InvalidOperationException("Unfinished construction must still use Cancel site.");
        gate.Progress = 1;
        world.State.RoadRevision++;
        hud.Refresh(true);
        int speed = Speed;
        if (screenshot != null)
        {
            Camera.Focus(at, true);
            await Capture("inspector");
        }
        Press(root, "Demolish");
        if (_overlay is null || !WorldInputBlocked || !world.State.Buildings.ContainsKey(gate.Id))
            throw new InvalidOperationException("Demolition must wait for confirmation with the map paused.");
        if (screenshot != null) await Capture("confirmation");
        Press(_overlay, "Cancel");
        if (_overlay is not null || Site != gate.Id || Speed != speed || world.At(at) != gate)
            throw new InvalidOperationException("Cancelling demolition changed the selected gate or game speed.");
        Press(root, "Demolish");
        ClearSelection();
        Press(_overlay!, "Confirm demolition");
        if (!world.State.Buildings.ContainsKey(gate.Id))
            throw new InvalidOperationException("An obsolete demolition prompt removed its former selection.");
        Press(_overlay!, "Cancel");
        FocusSite(gate.Id);
        Press(root, "Demolish");
        Press(_overlay!, "Confirm demolition");
        if (_overlay is not null || Site != 0 || Speed != speed || world.State.Buildings.ContainsKey(gate.Id) ||
            world.At(at) is not null || world.RuinAt(at) is not null || Shown("Demolish"))
            throw new InvalidOperationException("Confirmed demolition failed to clear the gate, inspector or site.");
        SetSpeed(0);
        GD.Print("HUD demolition checked ownership, capital protection, construction, cancellation, stale selection and site clearance.");

        async Task Capture(string stage)
        {
            // Let layout settle before reading back the isolated test scene.
            for (int i = 0; i < 3; i++)
                await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
            using var shot = GetViewport().GetTexture().GetImage();
            if (shot.SavePng(screenshot + "-" + stage + ".png") != Error.Ok)
                throw new IOException("Unable to write the demolition screenshot.");
        }
    }
}
