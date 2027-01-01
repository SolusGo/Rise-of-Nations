using Godot;
using Sovereign.Core;
using Resource = Sovereign.Core.Resource;

namespace Sovereign.View;

public sealed partial class Game
{
    private sealed record StockRow(string Name, string Category, double Quantity, string Detail);

    // The campaign pauses while a page is open. Take one snapshot, then
    // search and filter it locally without touching the simulation again.
    private List<StockRow> InventoryRows(int nation)
    {
        bool Includes(int owner) => nation < 0 || owner == nation;
        var owners = Sim.State.Nations.Where(n => Includes(n.Id)).ToArray();
        List<StockRow> rows = [];
        foreach (var material in Enum.GetValues<Resource>())
        {
            double quantity = owners.Sum(n => material == Resource.Gold ? n.Treasury : n.Amount(material));
            int i = (int)material;
            double daily = owners.Sum(n => n.Production[i] - n.Consumption[i]);
            string kind = material switch
            {
                Resource.Gold => "Treasury",
                Resource.Food when Sim.HasFood => "Edible total",
                _ => "National stock"
            };
            string history = Sim.Day > 1 ? $"Yesterday {daily:+#,0.##;-#,0.##;0}" : "First report pending";
            rows.Add(new(material.ToString(), "Resources", quantity, $"{kind}   ·   {history}"));
        }

        if (Sim.HasFood)
        {
            var stored = new double[FoodCatalog.All.Length];
            foreach (var store in Sim.Food.Stores.Values)
                if (Includes(store.Nation))
                    foreach (var lot in store.Lots) stored[(int)lot.Kind] += lot.Amount;
            foreach (var item in FoodCatalog.All)
                rows.Add(new(item.Name, item.Group == FoodGroup.Materials ? "Materials" : "Food & crops",
                    stored[(int)item.Kind], $"{item.Group}   ·   {item.Preparation}"));

            var herds = Sim.Food.Herds.Values.Where(h => Includes(h.Nation)).ToArray();
            var drives = Sim.Food.Drives.Where(d => Includes(d.Seller)).ToArray();
            foreach (var species in Enum.GetValues<StockKind>())
            {
                int adult = herds.Where(h => h.Species == species).Sum(h => h.Adults);
                int young = herds.Where(h => h.Species == species).Sum(h => h.Young);
                int travelling = drives.Where(d => d.Species == species).Sum(d => d.Count);
                rows.Add(new(FoodCatalog.Label(species), "Livestock", adult + young + travelling,
                    $"{adult:N0} adults   ·   {young:N0} young   ·   {travelling:N0} moving"));
            }
        }

        if (Sim.HasAges)
        {
            var sites = Sim.State.Buildings.Values.Where(b => Includes(b.Nation) && b.Health > 0 && b.Design != null).ToArray();
            rows.Add(new("Vehicle chassis", "Supplies", sites.Where(b => b.Kind == BuildingKind.VehiclePlant).Sum(b => b.Design!.Kits), "Vehicle plants"));
            rows.Add(new("Robotics kits", "Supplies", sites.Where(b => b.Kind == BuildingKind.RoboticsWorks).Sum(b => b.Design!.Kits), "Robotics works"));
            rows.Add(new("Semiconductors", "Supplies", sites.Sum(b => b.Design!.Components), "Batches at computing centres"));
            rows.Add(new("Prepared rations", "Supplies", sites.Sum(b => b.Design!.PreparedFood), "Stored at service buildings"));
            rows.Add(new("Emergency power", "Supplies", sites.Sum(b => b.Design!.Charge), "Stored charge"));
        }
        var troops = Sim.State.Citizens.Values.Where(c => Includes(c.Nation) && c.Health > 0 && c.Unit != null).ToArray();
        rows.Add(new("Field rations", "Supplies", troops.Sum(c => c.Rations), "Carried by troops"));
        var archers = troops.Where(c => c.Unit == UnitKind.Archer).ToArray();
        rows.Add(new("Arrows", "Supplies", archers.Where(c => Simulation.Ammunition(c) == Resource.Wood).Sum(Simulation.Arrows), "Carried by archers"));
        rows.Add(new("Ammunition", "Supplies", archers.Where(c => Simulation.Ammunition(c) == Resource.Steel).Sum(Simulation.Arrows), "Shots carried by firearm units"));
        return rows;
    }

    internal void ShowAllItems() => OpenInventory(null);
    internal void ShowStock(Resource material) => OpenInventory(material);

    private void OpenInventory(Resource? stock)
    {
        if (!_playing) return;
        int nation = Sim.ObservationNation;
        var items = InventoryRows(nation);
        var page = CampaignPanel("All items", 500, 332);
        string owner = nation < 0 ? "World totals" : Sim.State.Nations[nation].Name;
        var heading = Ui.Row(page, 10);
        if (nation >= 0) NationFlags.Add(heading, new(30,20), _view.Nations.Flag(nation));
        var title = Ui.Text(heading, owner, 18, Ui.Paper, true);
        Ui.Trim(title);
        Ui.Text(heading, $"Day {Sim.Day}", 14, Ui.Muted);
        var result = Ui.Text(heading, "", 14, Ui.Gold);
        static string Symbol(string group, string item = "") => group switch
        {
            "Resources" => item == "" ? "Gold" : item, "Food & crops" => "Food",
            "Materials" => "Textiles", "Livestock" => "herd", "Supplies" => "shield", _ => "stock"
        };

        var tabs = Ui.Row(page, 4);
        string selected = stock.HasValue ? "Resources" : "All categories";
        var categories = new Dictionary<string,Button>();
        var bar = Ui.Row(page, 10);
        var search = new LineEdit { PlaceholderText = "Search items", ClearButtonEnabled = true,
            Text = stock?.ToString() ?? "",
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        bar.AddChild(search);
        var available = new CheckButton { Text = "In stock only" };
        bar.AddChild(available);
        var sort = new OptionButton();
        foreach (string option in new[] { "By category", "Name A–Z", "Most first", "Least first" }) sort.AddItem(option);
        bar.AddChild(sort);

        var reset = new Button { Text = "Reset", TooltipText = "Show every item in the original order", FocusMode = Control.FocusModeEnum.None };
        bar.AddChild(reset);
        void Reset()
        {
            selected = "All categories";
            search.Text = "";
            available.SetPressedNoSignal(false);
            sort.Select(0);
            Refresh();
        }

        void Columns(Node parent, string name, string amount, string group, string detail, bool header = false, bool stripe = false)
        {
            var row = Ui.Inset(parent, header ? new("#294143") : stripe ? new("#1a2e32") : new("#132529"), 12, header ? 4 : 3);
            row.MouseFilter = Control.MouseFilterEnum.Pass;
            var line = Ui.Row(row, 18);
            if (header) line.AddChild(new Control { CustomMinimumSize = new(19,0), MouseFilter = Control.MouseFilterEnum.Ignore });
            else Heraldry.Mark(line,Symbol(group,name),19);
            void Cell(string value, int width, Color colour, bool numeric = false)
            {
                var label = Ui.Text(line, value, header ? 12 : 15, header ? Ui.Gold : colour);
                if (numeric || header) Ui.Emphasize(label);
                Ui.Trim(label);
                label.SizeFlagsHorizontal = width == 0 ? Control.SizeFlags.ExpandFill : Control.SizeFlags.Fill;
                label.CustomMinimumSize = new(width, header ? 21 : 25);
                label.VerticalAlignment = VerticalAlignment.Center;
                if (numeric) label.HorizontalAlignment = HorizontalAlignment.Right;
                label.MouseFilter = Control.MouseFilterEnum.Pass;
                label.TooltipText = value;
            }
            Cell(name, 222, Ui.Paper);
            Cell(amount, 114, amount == "0" ? Ui.Muted : Ui.Green, true);
            Cell(group, 130, Ui.Muted);
            Cell(detail, 0, Ui.Muted);
        }

        Columns(page, "ITEM", "QUANTITY", "CATEGORY", "DETAILS", true);
        var scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        page.AddChild(scroll);
        var list = Ui.Column(scroll, 1);
        list.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        void Refresh()
        {
            Ui.Clear(list);
            string query = search.Text.Trim();
            foreach (var (name, tab) in categories) tab.SetPressedNoSignal(name == selected);
            reset.Disabled = selected == "All categories" && search.Text == "" && !available.ButtonPressed && sort.Selected == 0;
            var filtered = items.Where(item => (selected == "All categories" || item.Category == selected) &&
                (!available.ButtonPressed || item.Quantity > 0) && item.Name.Contains(query, StringComparison.OrdinalIgnoreCase));
            var matches = (sort.Selected switch
            {
                1 => filtered.OrderBy(x => x.Name),
                2 => filtered.OrderByDescending(x => x.Quantity),
                3 => filtered.OrderBy(x => x.Quantity),
                _ => filtered
            }).ToArray();
            result.Text = $"{matches.Length} of {items.Count} items";
            if (matches.Length == 0) Ui.Text(list, "No matches. Clear the search or change the filters.", 16, Ui.Gold);
            foreach (var item in matches)
                Columns(list, item.Name, item.Quantity is > 0 and < .01 ? "<0.01" : item.Quantity.ToString("#,0.##"),
                    item.Category, item.Detail, stripe: list.GetChildCount() % 2 == 1);
            scroll.ScrollVertical = 0;
        }
        foreach (var name in items.Select(x => x.Category).Distinct().Prepend("All categories"))
        {
            var rows = items.Where(x => name == "All categories" || x.Category == name).ToArray();
            var tab = Ui.Button(tabs, name, () => { selected = name; Refresh(); },
                $"{rows.Count(x=>x.Quantity>0)} of {rows.Length} items in stock");
            Ui.Tab(tab);
            tab.Icon = Heraldry.Icon(Symbol(name),19);
            tab.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            tab.CustomMinimumSize = new(0,37);
            categories.Add(name,tab);
        }
        reset.Pressed += Reset;
        search.TextChanged += _ => Refresh();
        available.Toggled += _ => Refresh();
        sort.ItemSelected += _ => Refresh();
        Refresh();
        Ui.Text(page, Sim.HasFood ? "Food is the edible total. Individual goods show stored quantities and exclude deliveries in transit." :
            "Resource quantities match the main bar. Daily changes cover the last completed day.", 14, Ui.Muted)
            .AutowrapMode = TextServer.AutowrapMode.WordSmart;
        var actions = Ui.Row(page);
        if (Sim.HasFood && nation >= 0)
        {
            Ui.Button(actions, "Food inventory", () => ShowFood("Food inventory"), "Review freshness and storage locations.");
            Ui.Button(actions, "Livestock", () => ShowFood("Livestock"));
        }
        Ui.Space(actions);
        Ui.Button(actions, "Return to campaign", CloseOverlay, primary: true);
    }
}
