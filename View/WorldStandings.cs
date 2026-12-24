using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private static readonly (string Name, Func<NationStatistics, double?> Value)[] StandingMeasures =
    [
        ("Overall score", s => s.Living?.Overall), ("Population", s => s.Population),
        ("Goods per resident per day", s => s.Living?.GoodsPerPerson), ("Food reserve days", s => s.Living?.FoodDays),
        ("Wellbeing / 100", s => s.Living?.Wellbeing), ("Iron traded to date", s => s.Living?.IronTraded),
        ("Technologies", s => s.Technologies), ("Ready forces", s => s.Living?.ReadyForces),
        ("Military personnel", s => s.Military), ("Land area (square metres)", s => s.Territory),
        ("Active treaty partners", s => s.Living?.ActivePartners)
    ];

    private void ShowWorldStandings()
    {
        var body = CampaignPanel("World standings", 450, 285);
        int viewer = Sim.ObservationNation;
        var frames = Sim.State.Atlas.TakeLast(64).Reverse().ToArray();
        var filters = Ui.Row(body, 8);
        var dates = new OptionButton();
        foreach (var frame in frames) dates.AddItem(new CampaignDate(frame.Day).ToString());
        filters.AddChild(dates);
        var metrics = new OptionButton();
        foreach (var measure in StandingMeasures) metrics.AddItem(measure.Name);
        filters.AddChild(metrics);
        var scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        body.AddChild(scroll);
        var entries = Ui.Column(scroll, 6);
        entries.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        NationText.Paragraph(body, "The overall score weights wellbeing (25%), ten days of food (20%), goods per resident (15%), " +
            "ready forces per resident (15%), technology coverage (15%), and active treaty partners (10%). Rank changes compare adjacent recorded dates.");
        if (viewer >= 0)
            NationText.Paragraph(body, "This perspective can compare its own figures over time. World ranks require unrestricted observation.", 13);
        var actions = Ui.Row(body, 8);
        MenuButton(actions, "Campaign overview", ShowCampaignResult);
        MenuButton(actions, "Charts and exports", ShowStatistics, true);
        MenuButton(actions, "Historical atlas", () => ShowAtlas(frames.Length == 0 ? -1 : frames[dates.Selected].Day));

        void Refresh()
        {
            Ui.Clear(entries);
            if (frames.Length == 0)
            {
                Ui.Text(entries, "No dates recorded", 15, Ui.Muted);
                return;
            }
            var current = frames[dates.Selected];
            var ranked = Rankings(current);
            var earlier = dates.Selected + 1 < frames.Length ? Rankings(frames[dates.Selected + 1]) :
                new Dictionary<int, (double? Value, int Rank)>();
            foreach (var (nation, result) in ranked)
            {
                var row = Ui.Row(entries, 8);
                string change = viewer < 0 && result.Rank > 0 && earlier.TryGetValue(nation, out var previous) && previous.Rank > 0
                    ? (previous.Rank - result.Rank).ToString("+0;-0;0") : "—";
                string rank = viewer < 0 && result.Rank > 0 ? $"#{result.Rank} ({change})" : "—";
                Ui.Text(row, rank, 14, Ui.Gold).CustomMinimumSize = new Vector2(85, 0);
                string name = current.Nations.FirstOrDefault(item => item.Id == nation)?.Name ?? $"Nation {nation}";
                Ui.Text(row, name, 16).SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                Ui.Text(row, result.Value?.ToString("0.##") ?? "Unavailable for this date", 14, Ui.Paper);
                MenuButton(row, "Map", () => ShowAtlas(current.Day));
            }
        }

        Dictionary<int, (double? Value, int Rank)> Rankings(AtlasFrame frame)
        {
            var measure = StandingMeasures[metrics.Selected];
            var ordered = frame.Statistics.Where(stat => viewer < 0 || stat.Nation == viewer)
                .Select(stat => (stat.Nation, Value: measure.Value(stat)))
                .OrderByDescending(item => item.Value).ThenBy(item => item.Nation).ToArray();
            var ranks = new Dictionary<int, (double? Value, int Rank)>();
            int rank = 0;
            for (int i = 0; i < ordered.Length; i++)
            {
                var item = ordered[i];
                if (i == 0 || ordered[i - 1].Value != item.Value) rank = i + 1;
                ranks.Add(item.Nation, (item.Value, item.Value.HasValue ? rank : 0));
            }
            return ranks;
        }

        dates.ItemSelected += _ => Refresh();
        metrics.ItemSelected += _ => Refresh();
        Refresh();
    }
}
