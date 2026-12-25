using Godot;
using Sovereign.Core;
using System.Text.Json;

namespace Sovereign.View;

public sealed partial class Game
{
    private bool _observeAfterVictory;
    private bool _followEvents, _pauseOnEvents, _eliminationAnnounced;
    private int _observedHistory;
    private float _spectatorRate, _rateWindow, _renderWindow;
    private int _rateTicks;
    internal float SpectatorRate => _spectatorRate;
    internal bool Spectating => _playing && (_observeAfterVictory || Sim.State.Nations.All(n => n.Computer));
    private bool LocalNationEliminated => Sim.Standing(0).Status is NationStatus.Absorbed or NationStatus.Eliminated or NationStatus.Extinct;

    internal void ShowCampaignResult()
    {
        if (!_playing) return;
        var outcome = Sim.State.VictoryOutcome;
        string heading = outcome is not null ? "Campaign concluded" : Spectating ? "Spectator controls" :
            LocalNationEliminated ? "Nation eliminated" : "Victory conditions";
        var body = CampaignPanel(heading, 445, 262);
        if (outcome is not null)
        {
            string winner = outcome.Winners.Length == 0 ? "No nation prevailed" :
                string.Join(" and ", outcome.Winners.Select(id => Sim.State.Nations[id].Name));
            Ui.Text(body, $"{winner} · {outcome.Mode} · {new CampaignDate(outcome.Day)}", 19, Ui.Gold, true);
            Ui.Text(body, outcome.Reason, 14, Ui.Muted).AutowrapMode = TextServer.AutowrapMode.WordSmart;
        }
        else if (!Spectating && LocalNationEliminated)
        {
            var standing = Sim.Standing(0);
            Ui.Text(body, standing.Status == NationStatus.Extinct ? $"The last recorded citizen died. Cause: {standing.LastLoss}." :
                "Your nation no longer has a resident population. You can continue observing the campaign.", 16, Ui.Gold);
        }
        if (Spectating)
        {
            var perspective = new OptionButton();
            perspective.AddItem("Unrestricted observation");
            foreach (var nation in Sim.State.Nations) perspective.AddItem(nation.Name);
            perspective.Select(Sim.ObservationNation + 1);
            body.AddChild(perspective);
            perspective.ItemSelected += index =>
            {
                Sim.SetObservationNation((int)index - 1);
                ClearSelection();
                _followCitizen = 0;
                ShowCampaignResult();
            };
            var behavior = Ui.Row(body, 9);
            var focus = new CheckButton { Text = "Focus on major events", ButtonPressed = _followEvents };
            var pause = new CheckButton { Text = "Pause on major events", ButtonPressed = _pauseOnEvents };
            behavior.AddChild(focus);
            behavior.AddChild(pause);
            focus.Toggled += value => _followEvents = value;
            pause.Toggled += value => _pauseOnEvents = value;
        }
        var scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        body.AddChild(scroll);
        var rows = Ui.Column(scroll, 8);
        rows.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        var known = Sim.State.Nations.Where(n => outcome is not null || Sim.ObservationNation < 0 || n.Id == Sim.ObservationNation);
        foreach (var nation in known)
        {
            var progress = Sim.CampaignProgress(nation.Id);
            var row = Ui.Row(rows, 10);
            NationFlags.Add(row, new Vector2(42, 27), _view.Nations.Flag(nation.Id));
            var text = Ui.Column(row, 3);
            text.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            bool seePrivate = Sim.ObservationNation < 0 || nation.Id == Sim.ObservationNation;
            var standing = seePrivate ? Sim.Standing(nation.Id) : null;
            Ui.Text(text, standing is null ? nation.Name :
                $"{nation.Name} · {standing.Status} · {standing.Population} citizens", 16, Ui.Gold, true);
            if (seePrivate && nation.Strategy is StrategicPlan plan)
            {
                NationText.Paragraph(text, $"{Simulation.StrategicGoalName(plan.Goal)}. {plan.Evidence} " +
                    $"Review on {new CampaignDate(plan.ReviewDay)}.", 13);
                NationText.Paragraph(text, plan.ExitCondition, 13);
            }
            if (seePrivate && OS.GetCmdlineUserArgs().Contains("--strategy-debug") && Sim.WarAssessment(nation.Id) is ConflictAssessment decision)
                NationText.Paragraph(text, $"{decision.Decision}. Mine #{decision.Mine}, " +
                    $"strength {decision.OwnStrength:0.#} against {decision.Opposition:0.#}, " +
                    $"food {decision.FoodDays:0.#} days and {decision.Treasury:0.#} gold.", 13);
            Ui.Text(text, progress.Status + (progress.RequiredDays > 0 ? $"\nSustained {progress.SustainedDays}/{progress.RequiredDays} days" : ""),
                13, Ui.Paper).AutowrapMode = TextServer.AutowrapMode.WordSmart;
        }
        var buttons = Ui.Row(body, 6);
        MenuButton(buttons, outcome is null ? "Return to campaign" : "Continue campaign", () =>
        {
            CloseOverlay();
            if (outcome is not null && Speed == 0) SetSpeed(_resumeSpeed);
        }, true);
        MenuButton(buttons, "Historical atlas", ShowAtlas);
        MenuButton(buttons, "Statistics", ShowStatistics);
        MenuButton(buttons, "World standings", ShowWorldStandings);
        if (outcome is not null || !Spectating && LocalNationEliminated)
        {
            if (!Spectating) MenuButton(buttons, "Spectate", () =>
            {
                _observeAfterVictory = true;
                Sim.SetObservationNation(-1);
                ClearSelection();
                _hud?.Root.QueueFree();
                _hud = new Hud(_canvas, this, _view.Land, _view.Nations);
                CloseOverlay();
            });
            MenuButton(buttons, "Save as", () => ShowSaveName());
            MenuButton(buttons, "Main menu", () => { Mount(Simulation.New(_rules, DefaultSeed), false); ShowFront(); });
        }
    }

    private bool ObserveEvent()
    {
        if (!Spectating || !_followEvents && !_pauseOnEvents)
        {
            _observedHistory = Sim.State.History.Count;
            return false;
        }
        while (_observedHistory < Sim.State.History.Count)
        {
            var current = Sim.State.History[_observedHistory++];
            bool significant = current.Kind is HistoricalEventKind.Battle or HistoricalEventKind.Unrest or HistoricalEventKind.Independence or HistoricalEventKind.Weather or
                HistoricalEventKind.SettlementFounded or HistoricalEventKind.SettlementAbandoned or HistoricalEventKind.SettlementDistrict or HistoricalEventKind.Occupation ||
                current.Kind == HistoricalEventKind.Diplomacy && current.Cause.StartsWith("War declared", StringComparison.Ordinal);
            if (!significant || Sim.ObservationNation >= 0 && current.Nation != Sim.ObservationNation &&
                current.Witnesses?.Contains(Sim.ObservationNation) != true) continue;
            _hud?.Log($"{current.Name} · {current.Cause}");
            if (_followEvents)
            {
                _followCitizen = 0;
                Camera.Focus(current.Position);
            }
            if (!_pauseOnEvents) continue;
            SetSpeed(0);
            return true;
        }
        return false;
    }

    private void ShowStatistics()
    {
        var body = CampaignPanel("Campaign statistics", 480, 268);
        int viewer = Sim.ObservationNation;
        var rows = Sim.State.Atlas.SelectMany(frame => frame.Statistics.Where(s => viewer < 0 || s.Nation == viewer)
            .Select(stat => (frame.Day, Stat: stat))).ToArray();
        Ui.Text(body, $"Recorded every {Simulation.AtlasIntervalDays} days · {rows.Length} nation snapshots", 14, Ui.Muted);
        var nations = Sim.State.Nations.Where(n => viewer < 0 || n.Id == viewer).ToArray();
        var filters = Ui.Row(body, 9);
        var statistic = new OptionButton();
        var series = new (string Name, Func<NationStatistics, double> Value)[]
        {
            ("Population", s => s.Population), ("Territory", s => s.Territory), ("Workforce", s => s.Workforce),
            ("Wealth", s => s.Wealth), ("Meal coverage (%)", s => s.FoodCoverage * 100), ("Military", s => s.Military),
            ("Deaths in interval", s => s.DeathsInInterval), ("Industrial output", s => s.Manufactured), ("Technologies", s => s.Technologies),
            ("Overall standings score", s => s.Living?.Overall ?? float.NaN), ("Food reserve days", s => s.Living?.FoodDays ?? float.NaN),
            ("Wellbeing", s => s.Living?.Wellbeing ?? float.NaN), ("Goods per resident", s => s.Living?.GoodsPerPerson ?? float.NaN),
            ("Iron traded to date", s => s.Living?.IronTraded ?? float.NaN), ("Mean gold per iron", s => s.IronUnitPrice ?? float.NaN)
        };
        foreach (var key in series) statistic.AddItem(key.Name);
        statistic.Select(0);
        filters.AddChild(statistic);
        var nationFilter = new OptionButton();
        nationFilter.AddItem("All available nations");
        foreach (var faction in nations) nationFilter.AddItem(faction.Name);
        nationFilter.Select(0);
        filters.AddChild(nationFilter);
        var summary = Ui.Text(filters, "", 14, Ui.Gold);
        var plot = new StatisticsPlot { SizeFlagsVertical = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore };
        body.AddChild(plot);
        var legend = new HFlowContainer();
        legend.AddThemeConstantOverride("h_separation", 12);
        body.AddChild(legend);
        var actions = Ui.Row(body, 8);
        MenuButton(actions, "Campaign overview", ShowCampaignResult);
        MenuButton(actions, "Historical atlas", ShowAtlas);
        MenuButton(actions, "Export JSON", () => Export(false));
        MenuButton(actions, "Export CSV", () => Export(true));

        void Redraw()
        {
            var key = series[statistic.Selected];
            int selected = nationFilter.Selected;
            var included = nations.Where((n, index) => selected == 0 || selected == index + 1).ToArray();
            Ui.Clear(legend);
            foreach (var nation in included) Ui.Text(legend, nation.Name, 12, _view.Nations.Color(nation.Id).Lightened(.1f));
            plot.Series = included.Select(n =>
                (Color: _view.Nations.Color(n.Id), Points: rows.Where(row => row.Stat.Nation == n.Id)
                    .Select(row => new Vector2(row.Day, (float)key.Value(row.Stat))).Where(point => float.IsFinite(point.Y)).ToArray())).ToArray();
            var points = plot.Series.SelectMany(s => s.Points).ToArray();
            summary.Text = points.Length == 0 ? "No samples in this save" :
                $"Days {points.Min(p => p.X):0}–{points.Max(p => p.X):0} · Peak {points.Max(p => p.Y):0.##}";
            plot.QueueRedraw();
        }

        void Export(bool csv)
        {
            var dialog = new FileDialog { FileMode = FileDialog.FileModeEnum.SaveFile, Access = FileDialog.AccessEnum.Filesystem,
                CurrentFile = $"sovereign-{Sim.State.Seed}.{(csv ? "csv" : "json")}", Size = new Vector2I(700, 420) };
            _overlay!.AddChild(dialog);
            dialog.FileSelected += path =>
            {
                dialog.Hide();
                try
                {
                    var data = csv ? "day,nation,population,territory,workforce,wealth,meal_coverage,military,deaths,manufactured,technologies,government,goods_per_person,food_days,wellbeing,iron_traded,ready_forces,active_partners,overall,mean_gold_per_iron\n" +
                        string.Join('\n', rows.Select(row => FormattableString.Invariant($"{row.Day},{row.Stat.Nation},{row.Stat.Population},{row.Stat.Territory},{row.Stat.Workforce},{row.Stat.Wealth},{row.Stat.FoodCoverage},{row.Stat.Military},{row.Stat.DeathsInInterval},{row.Stat.Manufactured},{row.Stat.Technologies},{row.Stat.Government},{row.Stat.Living?.GoodsPerPerson},{row.Stat.Living?.FoodDays},{row.Stat.Living?.Wellbeing},{row.Stat.Living?.IronTraded},{row.Stat.Living?.ReadyForces},{row.Stat.Living?.ActivePartners},{row.Stat.Living?.Overall},{row.Stat.IronUnitPrice}"))) :
                        JsonSerializer.Serialize(new { Sim.State.Seed, IntervalDays = Simulation.AtlasIntervalDays,
                            Nations = nations.Select(n => new { n.Id, n.Name }), Result = Sim.State.VictoryOutcome,
                            Series = rows.Select(row => new { row.Day, row.Stat }) }, Balance.Json);
                    File.WriteAllText(path, data);
                    summary.Text = "Export saved";
                }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException)
                {
                    summary.Text = error.Message;
                }
                dialog.QueueFree();
            };
            dialog.Canceled += dialog.QueueFree;
            dialog.PopupCentered();
        }
        statistic.ItemSelected += _ => Redraw();
        nationFilter.ItemSelected += _ => Redraw();
        Redraw();
    }
}

internal sealed partial class StatisticsPlot : Control
{
    public (Color Color, Vector2[] Points)[] Series { get; set; } = [];

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), new Color("#111b21"));
        var points = Series.SelectMany(series => series.Points).ToArray();
        if (points.Length == 0) return;
        float first = points.Min(p => p.X);
        float duration = Math.Max(1, points.Max(p => p.X) - first);
        float peak = Math.Max(1, points.Max(p => p.Y));
        Vector2 margin = new(48, 16);
        Vector2 extent = Size - margin - new Vector2(15, 28);
        var font = ThemeDB.FallbackFont;
        for (int i = 0; i <= 4; i++)
        {
            float y = margin.Y + extent.Y * i / 4;
            DrawLine(new Vector2(margin.X, y), new Vector2(Size.X - margin.X, y), new Color("#283942"));
            DrawString(font, new Vector2(9, y + 4), $"{peak * (1 - i / 4f):0.#}", fontSize: 12, modulate: Ui.Muted);
        }
        DrawString(font, new Vector2(margin.X, Size.Y - 8), $"Day {first:0}", fontSize: 12, modulate: Ui.Muted);
        if (points.Max(p => p.X) > first)
            DrawString(font, new Vector2(Size.X - 77, Size.Y - 8), $"Day {first + duration:0}", fontSize: 12, modulate: Ui.Muted);
        foreach (var series in Series)
        {
            var line = series.Points.Select(p => margin + new Vector2((p.X - first) / duration * extent.X,
                (1 - p.Y / peak) * extent.Y)).ToArray();
            if (line.Length > 1) DrawPolyline(line, series.Color, 2, true);
            if (line.Length == 1) DrawCircle(line[0], 3, series.Color);
        }
    }
}
