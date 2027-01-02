using Godot;
using Sovereign.Core;
using Resource = Sovereign.Core.Resource;

namespace Sovereign.View;

public sealed partial class Game
{
    internal void ShowStorage(int id)
    {
        if (!_playing || Spectating || Sim.State.Buildings.GetValueOrDefault(id) is not { Nation: 0 } site ||
            !Sim.StorageSite(site)) return;
        bool local = Sim.HasLocalInventories;
        var settings = site.StoragePolicy ?? new StoragePolicy();
        var priority = settings.Priority;
        var goods = Enum.GetValues<Resource>().Where(r => Sim.StorageSite(site, r)).ToArray();
        bool specialised = goods.Any(r => float.IsFinite(Sim.AutomaticIntakeLimit(site, r)));
        bool reset = false;
        string name = $"{Sim.Rules.Buildings[site.Kind].Name} #{site.Id}";
        var frame = CampaignPanel("Storage priority", 415, local ? 358 : 220);
        var title = Ui.Row(frame);
        Ui.Text(title, name, 18, Ui.Gold);
        Ui.Space(title);
        Ui.Text(title, local ? "Local inventories" : "Shared national stockpile", 15, Ui.Muted);
        var choices = Ui.Row(frame, 6);
        var buttons = new Dictionary<StoragePriority, Button>();
        var hint = Ui.Text(frame, "", 14, Ui.Muted);
        foreach (var rank in Enum.GetValues<StoragePriority>().Reverse())
        {
            var button = MenuButton(choices, rank.ToString(), () => Choose(rank));
            button.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            button.ToggleMode = true;
            buttons.Add(rank, button);
        }
        hint.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        void Choose(StoragePriority value)
        {
            priority = value;
            foreach (var (rank, button) in buttons)
            {
                button.SetPressedNoSignal(value == rank);
                button.AddThemeColorOverride("font_pressed_color", Ui.Gold);
                button.Text = value == rank ? $"◆  {rank}" : rank.ToString();
            }
            hint.Text = value == StoragePriority.Disabled ?
                "Workers skip this store. Existing goods remain available for use." :
                "Workers try higher priorities first, then fall back to another reachable store with room.";
        }
        Choose(priority);

        var filter = Ui.Row(frame, 6);
        Ui.Text(filter, "Accept deliveries", 16, Ui.Gold);
        Ui.Space(filter);
        var rows = new Dictionary<Resource, (CheckBox Accept, SpinBox? Min, SpinBox? Max)>();
        void SelectAll(bool accept)
        {
            foreach (var row in rows.Values)
                if (!row.Accept.Disabled) row.Accept.ButtonPressed = accept;
        }
        MenuButton(filter, "All", () => SelectAll(true));
        MenuButton(filter, "None", () => SelectAll(false));

        var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        frame.AddChild(scroll);
        var grid = new GridContainer { Columns = local ? (specialised ? 5 : 4) : 2, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        grid.AddThemeConstantOverride("h_separation", 18);
        grid.AddThemeConstantOverride("v_separation", 4);
        scroll.AddChild(grid);
        if (local)
        {
            string[] columns = specialised ? ["Resource", "Stock / capacity", "Auto cap", "Minimum", "Maximum"]
                : ["Resource", "Stock / capacity", "Minimum", "Maximum"];
            foreach (string column in columns)
                Ui.Text(grid, column, 14, Ui.Muted).SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        }

        SpinBox Limit(float value, float capacity, string tip)
        {
            var field = new SpinBox { MinValue = 0, MaxValue = Math.Floor(capacity), Step = 1,
                Value = value, TooltipText = tip, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            grid.AddChild(field);
            return field;
        }
        foreach (var good in goods)
        {
            var rule = settings.Rules.GetValueOrDefault(good) ?? new StockRule();
            float cap = Sim.AutomaticIntakeLimit(site, good);
            var accept = new CheckBox { Text = good.ToString(), ButtonPressed = cap > 0 && rule.Accept, Disabled = cap <= 0,
                TooltipText = cap <= 0 ? "No automatic deliveries for this item. Existing stock can still be used or collected." : "",
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, Icon = Heraldry.Icon(good.ToString(), 18) };
            grid.AddChild(accept);
            if (!local) { rows.Add(good, (accept, null, null)); continue; }
            float capacity = Sim.DepotCapacity(site, good);
            Ui.Text(grid, $"{Sim.StorageUsed(site, good):0.#} / {capacity:0.#}", 15);
            if (specialised)
                Ui.Text(grid, cap <= 0 ? "Off" : float.IsFinite(cap) ? $"{Math.Min(cap, capacity):0.#}" : "Full", 15,
                    cap <= 0 ? Ui.Muted : Ui.Gold);
            var min = Limit(rule.Minimum, capacity, "Haulers protect this amount and refill shortages first.");
            var max = Limit(rule.Maximum ?? 0, capacity, "Set a lower delivery limit. Zero uses the building's automatic limit.");
            max.Editable = cap > 0;
            rows.Add(good, (accept, min, max));
        }

        CheckButton? automatic = null;
        SpinBox? haulers = null;
        if (local)
        {
            var row = Ui.Row(frame, 6);
            automatic = new CheckButton { Text = "Redistribute stock", ButtonPressed = settings.Redistribute };
            row.AddChild(automatic);
            Ui.Space(row);
            Ui.Text(row, $"Dedicated haulers  ·  {Sim.AssignedHaulers(id)} assigned", 14);
            haulers = new SpinBox { MinValue = 0, MaxValue = Simulation.MaxWarehouseHaulers, Step = 1,
                Value = settings.Haulers, Editable = settings.Redistribute };
            row.AddChild(haulers);
            automatic.Toggled += enabled => haulers.Editable = enabled;
        }
        var status = Ui.Text(frame, local && specialised ?
            (Sim.Line(site) != null ? "Redistribution refills two batches. Automatic deliveries stop at five batches or your lower maximum." :
                "Automatic deliveries stop at the auto cap or your lower maximum.") +
            " Off items can still leave. Set haulers to 0 to use idle workers." : local ?
            "Maximum 0 uses full capacity. Haulers protect minimums, refill shortages and move surplus to higher priorities. Set haulers to 0 to use idle workers. Manual freight keeps its own orders." :
            "Your stores share one supply. Start a campaign with Local inventories for stock limits and haulers.", 14, Ui.Muted);
        status.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        var actions = Ui.Row(frame, 8);
        MenuButton(actions, "Reset defaults", () =>
        {
            reset = true;
            Choose(StoragePriority.Normal);
            SelectAll(true);
            if (automatic != null) automatic.ButtonPressed = false;
            if (haulers != null) haulers.Value = 0;
            foreach (var row in rows.Values)
            {
                if (row.Min != null) row.Min.Value = 0;
                if (row.Max != null) row.Max.Value = 0;
            }
        });
        Ui.Space(actions);
        MenuButton(actions, "Cancel", CloseOverlay);
        MenuButton(actions, "Apply storage", () =>
        {
            bool move = automatic?.ButtonPressed == true;
            var next = new StoragePolicy { Priority = priority, Redistribute = move, Haulers = move ? (int)haulers!.Value : 0 };
            foreach (var (good, row) in rows)
            {
                float min = (float)(row.Min?.Value ?? 0), max = (float)(row.Max?.Value ?? 0);
                // Keep filters for a temporarily inactive recipe on a line change.
                bool accept = row.Accept.Disabled ? reset || settings.Rules.GetValueOrDefault(good)?.Accept != false : row.Accept.ButtonPressed;
                next.Rules[good] = new StockRule(accept, min, max > 0 ? max : null);
            }
            if (Sim.ConfigureStorage(0, id, next) is string error)
            {
                status.Text = error;
                status.AddThemeColorOverride("font_color", Ui.Red);
                return;
            }
            CloseOverlay();
            _hud?.Refresh();
            _hud?.Log($"{name} · Storage priority {priority}");
        }, true);
    }
}
