using Godot;
using Sovereign.Core;
using Resource = Sovereign.Core.Resource;

namespace Sovereign.View;

public sealed partial class Game
{
    internal void ShowFreight()
    {
        if (!_playing || !Sim.HasLocalInventories) return;
        var frame = CampaignPanel("Depots and freight", 371, 264);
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
        var carts = new CheckButton { Text = $"Hire horse carts for large loads  ·  {Simulation.CartFee} gold per trip" };
        body.AddChild(carts);
        NationText.Paragraph(body, $"One driver carries {Sim.CartCapacity(0):0.#} by cart or {Sim.PackCapacity(0):0.#} on foot. Carts are faster on roads and slower off road. Small loads and low funds use packs.", 14, Ui.Muted);
        var status = Ui.Text(frame, "", 14, Ui.Muted);
        status.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        var actions = Ui.Row(frame, 7);
        var assign = MenuButton(actions, "Assign route", () =>
        {
            int count = Sim.AssignFreight(0, Workers, origin.GetSelectedId(), destination.GetSelectedId(), (Resource)material.GetSelectedId(),
                (float)reserve.Value, (float)target.Value, carts.ButtonPressed);
            status.Text = count > 0 ? $"{count} carriers assigned. They deliver while the origin has stock and the destination has space." :
                "Choose distinct reachable depots and at least one worker with empty hands.";
            status.AddThemeColorOverride("font_color", count > 0 ? Ui.Green : Ui.Red);
        }, true);
        MenuButton(actions, "Return to campaign", CloseOverlay);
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
            assign.Disabled = origin.ItemCount < 2 || Workers.Count == 0;
            status.Text = origin.ItemCount >= 2 ? "" : "Two completed depots with room for this resource are needed.";
        }
        material.ItemSelected += _ => UpdateRoutes();
        UpdateRoutes();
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
