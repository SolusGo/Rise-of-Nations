using Godot;
using Sovereign.Core;
using F = Sovereign.Core.FoodFacility;
using Resource = Sovereign.Core.Resource;
namespace Sovereign.View;

public sealed partial class Game
{
    private int _foodWorkSite;
    private string _foodWorkNote = "";

    private void ShowIndustryTab(VBoxContainer body, string tab, int nation, bool readOnly)
    {
        bool storage = tab == "Storage";
        var plan = Sim.FoodPlan(nation);
        var depots = Sim.Food.Workshops.Keys.Select(id => Sim.State.Buildings.GetValueOrDefault(id))
            .OfType<Building>().Where(b => b.Nation == nation && Simulation.KitchenSite(b)).ToArray();
        void Line(string text, Color? colour = null, int size = 14) => NationText.Paragraph(body, text, size, colour);
        void Refresh(string? note = null) { _foodWorkNote = note ?? ""; ShowFood(tab); }
        if (depots.Length == 0) { Line("Complete a warehouse, farmhouse or town hall to open a hearth."); return; }
        int index = Math.Max(0, Array.FindIndex(depots, b => b.Id == _foodWorkSite));
        var site = depots[index];
        var w = Sim.Food.Workshops[site.Id];
        var head = Ui.Row(body);
        var chooser = new OptionButton { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        foreach (var b in depots) chooser.AddItem($"{Sim.Rules.Buildings[b.Kind].Name}  #{b.Id}   ·   {b.Position.X:0}, {b.Position.Y:0}");
        chooser.Select(index);
        chooser.ItemSelected += value => { _foodWorkSite = depots[(int)value].Id; Refresh(); };
        head.AddChild(chooser);
        if (!readOnly) Ui.Button(head, "Staffing", () => ShowStaffing(site, () => ShowFood(tab)));
        Ui.Button(head, "Refresh", () => Refresh());
        if (_foodWorkNote != "") Line(_foodWorkNote, Ui.Gold);
        if (site.Improvement?.Addition is F adding)
            Line($"{FoodWorks.Facilities[adding].Name}  ·  {site.Improvement.Progress:P0} built  ·  {Sim.Builders(site)} builders. Send workers to this depot to finish.", Ui.Gold);
        Line($"Community hearth  ·  {Sim.Workers(site.Id)} assigned  ·  {w.Batches} batches completed  ·  {w.Preserved:0.#} units preserved", Ui.Paper, 16);
        if (w.Installed.Count > 0) Line(string.Join("   /   ", w.Installed.Select(f => FoodWorks.Facilities[f].Name)));
        Line(Sim.HasLocalInventories ? "Processing uses only stock delivered to this depot." : "National pool shared by all depots.");
        if (storage)
        {
            var stock = Sim.Food.Stores.GetValueOrDefault(Sim.HasLocalInventories ? site.Id : -1 - nation);
            float capacity = Sim.HasLocalInventories ? Sim.DepotCapacity(site, Resource.Food) : Sim.Storage(nation, Resource.Food);
            float bulk = stock?.Bulk ?? 0;
            Line($"Stock  {bulk:0.#} / {capacity:0.#}  ·  Last day's waste  {plan.Waste:0.#}", bulk >= capacity * .9f ? Ui.Gold : Ui.Paper);
            if (bulk >= capacity * .9f) Line("Storage nearly full. Add a warehouse or move stock to another depot.", Ui.Gold);
            if (w.Installed.Any(f => FoodWorks.Facilities[f].Power))
            {
                var power = Sim.FoodPowered(site, w) ? "Connected" : "Offline";
                Line($"{power}   ·   Cold reserve {w.Chill:P0}   ·   {(Sim.OnDuty(site) ? "Staff on duty" : "Waiting for a worker")}");
                if (!readOnly) Ui.Button(body, w.PowerOff ? "Restore electrical demand" : "Disconnect electrical equipment",
                    () => { w.PowerOff = !w.PowerOff; Refresh(); });
            }
            if (stock != null)
            {
                Line("Earliest expiry  /  current conditions", Ui.Gold, 17);
                var lots = stock.Lots.Where(l => FoodCatalog.Get(l.Kind).Life > 0).GroupBy(l => l.Kind).Select(g =>
                {
                    var factor = Sim.Preservation(nation, site.Id, g.Key);
                    return (Kind:g.Key, Amount:g.Sum(l => l.Amount), Factor:factor,
                        Days:g.Min(l => Sim.DaysLeft(stock, l)));
                }).OrderBy(row => row.Days);
                foreach (var row in lots)
                    Line($"{FoodCatalog.Get(row.Kind).Name}   {row.Amount:0.#}    ·    {(Sim.FoodRules.Spoilage == 0 ? "No decay" : $"~{row.Days:0.#} days")}    ·    {row.Factor:0.##}× shelf life", row.Days <= 2 ? Ui.Gold : Ui.Paper);
            }
        }
        else
        {
            var active = FoodWorks.Recipes.FirstOrDefault(r => r.Id == w.Active);
            string last = FoodWorks.Recipes.FirstOrDefault(r => r.Id == w.LastRecipe)?.Label ?? "No batches yet";
            Line($"Last batch   {last}");
            Line($"{w.Order}   ·   {(active == null ? "No batch running" : $"{active.Label}    {w.Progress / active.Seconds:P0}")}", Ui.Gold);
            if (!string.IsNullOrEmpty(w.Reason)) Line(w.Reason);
            Line("Hearth cooking uses nearby adult civilians. Annexes require a worker on duty. Ingredients are drawn at completion.");
            if (!readOnly)
            {
                var recipes = FoodWorks.Recipes.Where(r => (r.Facility == F.Hearth || w.Installed.Contains(r.Facility)) &&
                    Sim.FoodUnlocked(nation, r.Facility)).ToArray();
                var choose = new OptionButton { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
                foreach (var r in recipes) choose.AddItem($"{FoodWorks.Facilities[r.Facility].Name}   /   {r.Label}");
                choose.Select(Math.Max(0, Array.FindIndex(recipes, r => r.Id == w.Recipe)));
                body.AddChild(choose);
                var row = Ui.Row(body, 6);
                var mode = new OptionButton();
                string[] modes = ["Automatic selection", "Continuous", "Target stock", "Fixed batches", "Reserve inputs", "Surplus only", "Near expiry", "Suspend"];
                foreach (var caption in modes) mode.AddItem(caption);
                mode.Select((int)w.Order);
                row.AddChild(mode);
                var limit = new SpinBox { MinValue = 1, MaxValue = 10000, Step = 1, Value = Math.Max(1, w.Limit) };
                row.AddChild(limit);
                Ui.Button(row, "Apply", () => Refresh(Sim.SetFoodOrder(nation, site.Id, (FoodOrder)mode.Selected,
                    recipes[choose.Selected].Id, (int)limit.Value) ? "Order updated" : "Order unavailable"), primary:true);
                var help = Ui.Text(body, "", 13, Ui.Paper);
                void Describe()
                {
                    limit.Visible = mode.Selected is 2 or 3 or 4 or 6;
                    choose.Disabled = mode.Selected is 0 or 7;
                    help.Text = mode.Selected switch
                    {
                        0 => "Uses food automation and prioritises perishables.",
                        2 => "Stop once stock reaches this many units.",
                        3 => "Run this many batches, then suspend.",
                        4 => "Keep this many units of each ingredient.",
                        5 => "Keep one full batch of every input.",
                        6 => "Use ingredients with this many base shelf days left or fewer.",
                        7 => "Hold work without drawing ingredients.",
                        _ => "Repeat the recipe while supplies last."
                    };
                }
                mode.ItemSelected += _ => Describe();
                Describe();
            }
        }
        Line("Depot improvements", Ui.Gold, 17);
        if (!readOnly)
            Ui.Button(body, $"Automatic annex construction   {(plan.AutoAnnexes ? "On" : "Off")}",
                () => { plan.AutoAnnexes = !plan.AutoAnnexes; Refresh(); }, "Uses the national automation, building and processing policies.");
        foreach (var (f, rule) in FoodWorks.Facilities)
        {
            if (f == F.Hearth || storage != (f is F.Cache or F.Jars or F.Cellar or F.Granary or F.ColdStore or F.Freezer) ||
                w.Installed.Contains(f) || site.Improvement?.Addition == f || !Sim.HasAges && rule.Age > 10) continue;
            string? issue = Sim.AdditionProblem(nation, site, f);
            string price = string.Join(" · ", rule.Cost().Select(p => $"{p.Value:0.#} {p.Key}"));
            var row = Ui.Row(body);
            if (!readOnly)
            {
                var button = Ui.Button(row, rule.Name, () => Refresh(Sim.AddFoodFacility(nation, site.Id, f) ?? "Construction ordered"),
                    issue ?? "Start this project at the selected depot");
                button.Disabled = issue != null;
            }
            else Ui.Text(row, rule.Name, 15, Ui.Gold);
            Ui.Text(row, $"{price} · {rule.Seconds}s{(rule.Power ? " · power" : "")}", 13);
            Line(rule.Use + (issue == null ? "" : $"   {issue}"));
        }
    }
}
