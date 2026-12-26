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

    internal void ShowCampaignResult() => ShowCampaignResult(false);

    private void ShowCampaignResult(bool live)
    {
        if (!_playing) return;
        int observer = Sim.ObservationNation;
        var outcome = Sim.ResultFor(observer);
        bool archived = !live && outcome != null && Sim.State.ClosingAccounts is not null;
        string heading = outcome is not null ? "Campaign concluded" : Spectating ? "Spectator controls" :
            LocalNationEliminated ? "Nation eliminated" : "Victory conditions";
        var body = CampaignPanel(heading, 445, 262);
        if (outcome is not null)
        {
            string winner = outcome.Winners.Length == 0 ?
                (Sim.State.VictoryOutcome!.Winners.Length == 0 ? "No nation prevailed" : "Unidentified victor") :
                string.Join(" and ", outcome.Winners.Select(id => Sim.ClosingAccountFor(observer, id)?.Name ?? Sim.State.Nations[id].Name));
            var banner = Ui.Row(body, 6);
            var title = Ui.Text(banner, $"{winner} · {outcome.Mode} · {new CampaignDate(outcome.Day)}", 19, Ui.Gold, true);
            title.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            title.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            if (Sim.State.ClosingAccounts is not null)
                MenuButton(banner, archived ? "Live conditions" : "Deciding day", () => ShowCampaignResult(!live));
            NationText.Paragraph(body, outcome.Reason, 14, Ui.Muted);
            if (!archived)
                NationText.Paragraph(body, (Sim.State.ClosingAccounts is null ? "No archived totals in this save. " : "") +
                    $"Live conditions   ·   {Sim.Date}", 14, Ui.Gold);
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
                ShowCampaignResult(live);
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
        if (archived) ShowClosingAccounts(rows, observer, outcome!);
        var known = Sim.State.Nations.Where(n => !archived && (observer < 0 || n.Id == observer));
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
                $"{nation.Name} · {standing.Status} · {standing.Population} {(standing.Population == 1 ? "citizen" : "citizens")}", 16, Ui.Gold, true);
            if (nation.Exile is ExileMission mission && (seePrivate || mission.Host == Sim.ObservationNation))
                NationText.Paragraph(text, $"Recognised in exile by {Sim.State.Nations[mission.Host].Name} since {new CampaignDate(mission.SinceDay)}. Restore an unoccupied Town Hall or Civic Office in an inhabited settlement.", 13);
            if (!Spectating && nation.Id == 0 && nation.Leader != null &&
                standing?.Status is NationStatus.Displaced or NationStatus.Exiled or NationStatus.Occupied)
                MenuButton(text, "Restore seat", () => ShowCapitalRecovery());
            if (seePrivate && nation.Leader is { } office && Sim.State.Citizens.TryGetValue(office.Citizen, out var leader))
            {
                if (leader.Court is { } trip)
                {
                    var destination = Sim.State.Nations[trip.Host].Name;
                    string action = trip.Returning ? "returning to the restored seat" :
                        trip.Arrived ? $"in residence in {destination}" : $"travelling to {destination}";
                    if (Sim.CourtTransport(leader) is { } boat)
                        action = leader.Embarked == 0 ? $"walking to transport #{boat.Id}" :
                            !boat.Moving ? $"waiting for a safe berth aboard #{boat.Id}" :
                            trip.Returning ? $"sailing home aboard #{boat.Id}" : $"sailing to {destination} aboard #{boat.Id}";
                    else if (trip.Returning && !leader.Moving && leader.NextAction > Sim.Time)
                        action = "awaiting an empty crewed transport at the host port";
                    Ui.Text(text, $"{leader.PersonalName} · {action}", 14, Ui.Gold);
                    if (!Spectating && nation.Id == 0 && leader.Embarked == 0)
                        MenuButton(text, "End journey", () =>
                        {
                            Sim.ReleaseWorkers(0, [leader.Id]);
                            ShowCampaignResult();
                        });
                }
                else if (nation.Exile is not null && !Spectating && nation.Id == 0)
                {
                    var note = Ui.Text(text, "", 13, Ui.Gold);
                    note.AutowrapMode = TextServer.AutowrapMode.WordSmart;
                    MenuButton(text, "Evacuate leader", () =>
                    {
                        if (Sim.EvacuateLeader(0) is string problem) note.Text = problem;
                        else ShowCampaignResult();
                    });
                }
            }
            if (seePrivate && nation.Strategy is StrategicPlan plan)
            {
                NationText.Paragraph(text, $"{Simulation.StrategicGoalName(plan.Goal)}. {plan.Evidence} " +
                    $"Review on {new CampaignDate(plan.ReviewDay)}.", 13);
                NationText.Paragraph(text, plan.ExitCondition, 13);
            }
            if (seePrivate && OS.GetCmdlineUserArgs().Contains("--strategy-debug") && Sim.WarAssessment(nation.Id) is ConflictAssessment decision)
                NationText.Paragraph(text, $"{decision.Decision}. Mine #{decision.Mine}, " +
                    $"strength {decision.OwnStrength:0.#} against {decision.Opposition:0.#}, " +
                    $"food {decision.FoodDays:0.#} days and {decision.Treasury:0.#} gold." +
                    (decision.Alternatives.Length == 0 ? "" : $"\n{decision.Alternatives}"), 13);
            Ui.Text(text, progress.Status + (progress.RequiredDays > 0 ? $"\nSustained {progress.SustainedDays}/{progress.RequiredDays} days" : ""),
                13, Ui.Paper).AutowrapMode = TextServer.AutowrapMode.WordSmart;
        }
        var buttons = Ui.Row(body, 6);
        MenuButton(buttons, outcome is null ? "Return to campaign" : "Continue campaign", () =>
        {
            CloseOverlay();
            if (outcome is not null && Speed == 0) SetSpeed(_resumeSpeed);
        }, true);
        MenuButton(buttons, "Historical atlas", () => ShowAtlas(archived ? outcome!.Day : -1));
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
        var rows = Sim.AtlasSeries(viewer).ToArray();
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
            ("Iron traded to date", s => s.Living?.IronTraded ?? float.NaN), ("Mean gold per iron", s => s.IronUnitPrice ?? float.NaN),
            ("Ready forces", s => s.Living?.ReadyForces ?? float.NaN), ("Active partners", s => s.Living?.ActivePartners ?? float.NaN)
        };
        var measures = series.Select(metric => (metric.Name, Value: new Func<AtlasSample, double>(row => metric.Value(row.Stat)))).ToList();
        measures.Add(("Combat deaths in interval", row => row.CombatDeaths));
        measures.Add(("Government changes", row => row.GovernmentChanges));
        measures.Add(("Births in interval", row => row.Births));
        measures.Add(("Starvation deaths in interval", row => row.StarvationDeaths));
        if (Sim.State.World.LivingPopulation)
        {
            measures.Add(("Immigration in interval", row => row.Immigrants));
            measures.Add(("Emigration in interval", row => row.Emigrants));
        }
        foreach (var key in measures) statistic.AddItem(key.Name);
        statistic.Select(0);
        filters.AddChild(statistic);
        var nationFilter = new OptionButton();
        nationFilter.AddItem("All available nations");
        foreach (var faction in nations) nationFilter.AddItem(faction.Name);
        nationFilter.Select(0);
        filters.AddChild(nationFilter);
        var compare = new OptionButton { Visible = false };
        compare.AddItem("Compare with…");
        foreach (var faction in nations) compare.AddItem(faction.Name);
        compare.Select(0);
        filters.AddChild(compare);
        var period = new OptionButton();
        foreach (var (name, days) in new[] { ("Full campaign", 0), ("Last year", 24), ("Last 5 years", 120), ("Last 25 years", 600) })
            period.AddItem(name, days);
        period.Select(0);
        filters.AddChild(period);
        var summary = Ui.Text(body, "", 14, Ui.Gold);
        var plot = new StatisticsPlot { SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            MouseDefaultCursorShape = Control.CursorShape.Cross, TooltipText = "Click a date to open the nearest recorded map" };
        plot.OpenDay = day => ShowAtlas(day);
        body.AddChild(plot);
        var legend = new HFlowContainer();
        legend.AddThemeConstantOverride("h_separation", 12);
        body.AddChild(legend);
        var actions = Ui.Row(body, 8);
        var included = nations;
        var filtered = rows;
        MenuButton(actions, "Campaign overview", ShowCampaignResult);
        MenuButton(actions, "Historical atlas", ShowAtlas);
        MenuButton(actions, "Export JSON", () => Export(false));
        MenuButton(actions, "Export CSV", () => Export(true));

        void Redraw()
        {
            var key = measures[statistic.Selected];
            int selected = nationFilter.Selected;
            compare.Visible = selected > 0 && nations.Length > 1;
            if (!compare.Visible || compare.Selected == selected) compare.Select(0);
            for (int i = 1; i < compare.ItemCount; i++) compare.SetItemDisabled(i, i == selected);
            included = nations.Where((n, index) => selected == 0 || selected == index + 1 || compare.Selected == index + 1).ToArray();
            int days = period.GetSelectedId();
            int since = days == 0 ? 1 : Sim.Day - days + 1;
            var ids = included.Select(nation => nation.Id).ToHashSet();
            filtered = rows.Where(row => row.Day >= since && ids.Contains(row.Stat.Nation)).ToArray();
            var byNation = filtered.ToLookup(row => row.Stat.Nation);
            Ui.Clear(legend);
            foreach (var nation in included)
            {
                var latest = byNation[nation.Id].LastOrDefault();
                double value = latest is null ? double.NaN : key.Value(latest);
                string lastValue = double.IsFinite(value) ? $"{value:0.##}" : "No record";
                string detail = latest is null || selected == 0 ? "" :
                    $"  ·  {_rules.Nations.Governments[latest.Stat.Government].Name}  ·  {lastValue}";
                Ui.Text(legend, nation.Name + detail, 12, _view.Nations.Color(nation.Id).Lightened(.1f));
            }
            plot.Series = included.Select(n =>
                (Color: _view.Nations.Color(n.Id), Points: byNation[n.Id]
                    .Select(row => new Vector2(row.Day, (float)key.Value(row))).Where(point => float.IsFinite(point.Y)).ToArray())).ToArray();
            var points = plot.Series.SelectMany(s => s.Points).ToArray();
            summary.Text = points.Length == 0 ? "No samples in this save" :
                $"Days {points.Min(p => p.X):0}–{points.Max(p => p.X):0} · Peak {points.Max(p => p.Y):0.##} · Select a date on the graph to see its map";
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
                    var data = csv ? "day,nation,population,territory,workforce,wealth,meal_coverage,military,deaths,manufactured,technologies,government,goods_per_person,food_days,wellbeing,iron_traded,ready_forces,active_partners,overall,mean_gold_per_iron,combat_deaths,government_changes,births,starvation_deaths,immigrants,emigrants\n" +
                        string.Join('\n', filtered.Select(row => FormattableString.Invariant($"{row.Day},{row.Stat.Nation},{row.Stat.Population},{row.Stat.Territory},{row.Stat.Workforce},{row.Stat.Wealth},{row.Stat.FoodCoverage},{row.Stat.Military},{row.Stat.DeathsInInterval},{row.Stat.Manufactured},{row.Stat.Technologies},{row.Stat.Government},{row.Stat.Living?.GoodsPerPerson},{row.Stat.Living?.FoodDays},{row.Stat.Living?.Wellbeing},{row.Stat.Living?.IronTraded},{row.Stat.Living?.ReadyForces},{row.Stat.Living?.ActivePartners},{row.Stat.Living?.Overall},{row.Stat.IronUnitPrice},{row.CombatDeaths},{row.GovernmentChanges},{row.Births},{row.StarvationDeaths},{row.Immigrants},{row.Emigrants}"))) :
                        JsonSerializer.Serialize(new { Sim.State.Seed, IntervalDays = Simulation.AtlasIntervalDays,
                            Nations = included.Select(n => new { n.Id, n.Name }), Result = Sim.ResultFor(viewer),
                            Series = filtered }, Balance.Json);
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
        compare.ItemSelected += _ => Redraw();
        period.ItemSelected += _ => Redraw();
        Redraw();
    }
}

internal sealed partial class StatisticsPlot : Control
{
    public (Color Color, Vector2[] Points)[] Series { get; set; } = [];

    public Action<int>? OpenDay { get; set; }
    private const int Left = 58, Right = 15;

    public override void _GuiInput(InputEvent input)
    {
        if (input is not InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } click) return;
        var values = Series.Where(s => s.Points.Length > 0).ToArray();
        if (values.Length == 0 || Size.X <= Left + Right) return;
        float first = values.Min(s => s.Points[0].X);
        float last = values.Max(s => s.Points[^1].X);
        float fraction = Math.Clamp((click.Position.X - Left) / (Size.X - Left - Right), 0, 1);
        AcceptEvent();
        OpenDay?.Invoke((int)MathF.Round(first + (last - first) * fraction));
    }

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), new Color("#111b21"));
        var points = Series.SelectMany(series => series.Points).ToArray();
        if (points.Length == 0) return;
        float first = points.Min(p => p.X);
        float duration = Math.Max(1, points.Max(p => p.X) - first);
        float peak = Math.Max(1, points.Max(p => p.Y));
        Vector2 margin = new(Left, 16);
        Vector2 extent = Size - margin - new Vector2(Right, 28);
        if (extent.X <= 0 || extent.Y <= 0) return;
        var font = ThemeDB.FallbackFont;
        for (int i = 0; i <= 4; i++)
        {
            float y = margin.Y + extent.Y * i / 4;
            DrawLine(new Vector2(margin.X, y), new Vector2(Size.X - Right, y), new Color("#283942"));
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
