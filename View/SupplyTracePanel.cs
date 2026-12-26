using Godot;
using Sovereign.Core;
using Resource = Sovereign.Core.Resource;

namespace Sovereign.View;

public sealed partial class Game
{
    private void ShowSupplyTrace(int nation, Resource material, Action back)
    {
        int viewer = Sim.ObservationNation;
        if ((uint)nation >= Sim.State.Nations.Count || viewer >= 0 && viewer != nation) return;
        var body = CampaignPanel("Resource supply", 447, 258);
        var header = Ui.Row(body, 8);
        NationFlags.Add(header, new Vector2(44, 28), _view.Nations.Flag(nation));
        Ui.Text(header, Sim.State.Nations[nation].Name, 17, Ui.Gold, true);
        Ui.Space(header);
        var goods = new OptionButton();
        foreach (var type in Enum.GetValues<Resource>()) goods.AddItem(type.ToString(), (int)type);
        goods.Select(goods.GetItemIndex((int)material));
        header.AddChild(goods);
        var stage = new OptionButton();
        stage.AddItem("All stages");
        foreach (var filter in Enum.GetValues<SupplyStage>()) stage.AddItem(filter.ToString());
        header.AddChild(stage);
        var totals = NationText.Paragraph(body, "", 15, Ui.Paper);
        var tools = Ui.Row(body, 8);
        var query = new LineEdit { PlaceholderText = "Find a town, worker, building or #ID",
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        tools.AddChild(query);
        var alerts = new CheckButton { Text = "Problems only" };
        tools.AddChild(alerts);
        var rows = AdministrationRows(body);
        var controls = Ui.Row(body, 8);
        int page = 0;
        const int size = 12;
        var previous = new Button { Text = "Previous" };
        var next = new Button { Text = "Next" };
        controls.AddChild(previous);
        controls.AddChild(next);
        var count = Ui.Text(controls, "", 14, Ui.Muted);
        Ui.Space(controls);
        if (Sim.HasLocalInventories && !Spectating && nation == 0)
            MenuButton(controls, "Freight", ShowFreight);
        MenuButton(controls, "Back", back, true);
        SupplyStop[] matches = [];
        ResourceTrace report = null!;
        previous.Pressed += () => { page--; DrawRows(); };
        next.Pressed += () => { page++; DrawRows(); };
        goods.ItemSelected += _ => Refresh();
        stage.ItemSelected += _ => FilterRows();
        alerts.Toggled += _ => FilterRows();
        query.TextChanged += _ => FilterRows();
        Refresh();

        void Refresh()
        {
            var selected = (Resource)goods.GetSelectedId();
            report = Sim.TraceResource(viewer, nation, selected)!;
            totals.Text = $"{selected}   ·   {report.Stock:N1} in stock   ·   {report.InTransit:N1} in transit   ·   " +
                $"Last day +{report.Made:N1}   −{report.Used:N1}";
            FilterRows();
        }
        void FilterRows()
        {
            string term = query.Text.Trim();
            matches = report.Stops.Where(s => (stage.Selected == 0 || (int)s.Stage == stage.Selected - 1) &&
                (!alerts.ButtonPressed || s.Problem) && (term == "" || s.Name.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                s.Details.Contains(term, StringComparison.OrdinalIgnoreCase))).ToArray();
            page = 0;
            DrawRows();
        }
        void DrawRows()
        {
            Ui.Clear(rows);
            ((ScrollContainer)rows.GetParent()).ScrollVertical = 0;
            page = Math.Clamp(page, 0, Math.Max(0, (matches.Length - 1) / size));
            previous.Disabled = page == 0;
            next.Disabled = (page + 1) * size >= matches.Length;
            count.Text = matches.Length == 0 ? "No matches" :
                $"{page * size + 1}–{Math.Min(matches.Length, (page + 1) * size)} of {matches.Length}";
            if (matches.Length == 0) NationText.Paragraph(rows, "No matching supply records. Check the selected resource and filters.", 15, Ui.Muted);
            foreach (var item in matches.Skip(page * size).Take(size))
            {
                var line = Ui.Row(rows, 7);
                var entry = Ui.Column(line, 2);
                entry.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                NationText.Paragraph(entry, $"{item.Stage}   ·   {item.Name}", 15, Ui.Paper);
                NationText.Paragraph(entry, item.Details, 14, item.Problem ? Ui.Red : Ui.Muted);
                MenuButton(line, "Locate", () =>
                {
                    CloseOverlay();
                    if (item.Site > 0) FocusSite(item.Site);
                    else Camera.Focus(item.Position);
                });
            }
        }
    }
}
