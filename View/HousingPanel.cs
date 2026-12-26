using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void ShowPlotSurvey(HousingDistrict district)
    {
        if (Spectating || !Sim.State.Nations[0].HousingDistricts.ContainsKey(district.Id)) return;
        var survey = Sim.PreviewHousing(0, district.Bounds, district.Compact, district);
        var body = CampaignPanel("Survey plots", 350, 285);
        var links = Ui.Row(body, 5);
        MenuButton(links, "Housing", ShowHousing);
        MenuButton(links, "Refresh", () => ShowPlotSurvey(district));
        MenuButton(links, "Crews", ShowAutomation);
        if (Sim.HasLocalInventories) MenuButton(links, "Freight", ShowFreight);
        var rows = AdministrationRows(body);
        NationText.Paragraph(rows, $"{district.Name}   ·   ~{survey.Beds} additional beds   ·   {survey.Ready}/{survey.Plots.Count} options ready", 16, Ui.Gold);
        var rule = Sim.Rules.Buildings[BuildingKind.House];
        string price = string.Join(" · ", rule.Cost.Select(p => $"{p.Value:0.##} {p.Key.ToString().ToLowerInvariant()}"));
        NationText.Paragraph(rows, $"One house   ·   {rule.Housing} beds   ·   {price}", 15);
        if (survey.Plots.Count == 0)
        {
            NationText.Paragraph(rows, survey.Message, 15, Ui.Red);
            MenuButton(rows, "Edit boundaries", () => DrawHousingDistrict(district.Id));
            return;
        }
        NationText.Paragraph(rows, "Choose a plot to inspect it. Green plots can each take the next house. Amber plots are blocked. Blank space includes unsampled ground.", 14, Ui.Muted);
        var diagram = new ColorRect { Color = new Color("#101a1f"), CustomMinimumSize = new Vector2(0, 252) };
        var choices = new List<Button>();
        rows.AddChild(diagram);
        var info = Ui.Text(body, "", 15);
        info.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        int current = Math.Max(0, survey.Plots.FindIndex(p => !survey.Blocked.ContainsKey(p)));
        var actions = Ui.Row(body, 6);
        MenuButton(actions, "Locate", () =>
        {
            Camera.Focus(survey.Plots[current]);
            _showHousingZones = true;
            CloseOverlay();
        });
        var build = MenuButton(actions, "Build here", () =>
        {
            if (!Sim.BuildDistrictPlot(0, district.Id, survey.Plots[current], out string message))
            {
                info.Text = $"{message} Refresh to update the survey.";
                info.Modulate = Ui.Red;
                return;
            }
            CloseOverlay();
            Camera.Focus(survey.Plots[current]);
            _hud?.Log(message);
        }, true);
        void Inspect(int index)
        {
            current = index;
            for (int i = 0; i < choices.Count; ++i)
            {
                bool blocked = survey.Blocked.ContainsKey(survey.Plots[i]);
                Color tint = blocked ? Ui.Gold : Ui.Green;
                choices[i].AddThemeColorOverride("font_color", i == current ? new Color("#14222b") : tint);
                choices[i].AddThemeStyleboxOverride("normal", Ui.Style(i == current ? tint : new Color("#223239"), tint, 1, 4, 2));
            }
            var plot = survey.Plots[index];
            build.Disabled = survey.Blocked.TryGetValue(plot, out var blocker);
            info.Text = $"Plot {index + 1}   ·   {blocker ?? "Crew and materials in reach."}";
            info.Modulate = build.Disabled ? Ui.Gold : Ui.Green;
        }
        var extent = district.Bounds.Max - district.Bounds.Min;
        for (int i = 0; i < survey.Plots.Count; i++)
        {
            int index = i;
            var plot = survey.Plots[index];
            var button = MenuButton(diagram, (i + 1).ToString(), () => Inspect(index));
            button.TooltipText = survey.Blocked.GetValueOrDefault(plot) ?? "Crew and materials in reach";
            choices.Add(button);
            button.CustomMinimumSize = Vector2.Zero;
            button.AddThemeFontSizeOverride("font_size", 14);
            void PositionPlot()
            {
                var p = plot - district.Bounds.Min;
                button.Size = new Vector2(31, 24);
                button.Position = new Vector2((diagram.Size.X - button.Size.X) * p.X / extent.X,
                    (diagram.Size.Y - button.Size.Y) * p.Y / extent.Y);
            }
            diagram.Resized += PositionPlot;
            PositionPlot();
        }
        Inspect(current);
    }

    private void OfferHousingAutomation()
    {
        var panel = CampaignPanel("Housing zone saved", 260, 115);
        Ui.Text(panel, "Auto housing is off. Enabling it applies to all eligible towns and unpaused zones.", 14, Ui.Muted)
            .AutowrapMode = TextServer.AutowrapMode.WordSmart;
        MenuButton(panel, "Enable auto housing", () => { Sim.SetConstructionAutomation(0, true); CloseOverlay(); });
        MenuButton(panel, "Keep manual control", CloseOverlay);
        MenuButton(panel, "Review housing", ShowHousing);
    }

    internal void ShowHousing()
    {
        if (!_playing) return;
        DrawingHousing = false;
        _housingStart = null;
        int nation = Spectating ? Math.Max(0, Sim.ObservationNation) : 0;
        var owner = Sim.State.Nations[nation];
        var body = CampaignPanel("Housing", 268, 224);
        var scroll = new ScrollContainer
        {
            SizeFlagsVertical = Control.SizeFlags.ExpandFill,
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
        };
        body.AddChild(scroll);
        var contents = Ui.Column(scroll, 8);
        contents.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        var overall = Ui.Row(contents, 6);
        if (!Spectating)
        {
            MenuButton(overall, owner.ConstructionAutomation ? "Auto housing on" : "Auto housing off", () =>
            {
                ToggleConstructionAutomation();
                ShowHousing();
            });
            MenuButton(overall, "Draw zone", () => DrawHousingDistrict(0));
        }
        MenuButton(overall, _showHousingZones ? "Hide map outlines" : "Show map outlines", () =>
        {
            _showHousingZones = !_showHousingZones;
            ShowHousing();
        });
        if (!Spectating)
            MenuButton(contents, owner.StaffManualConstruction ? "Auto staff my construction on" : "Auto staff my construction off", () =>
            {
                Sim.SetManualConstructionStaffing(nation, !owner.StaffManualConstruction);
                ShowHousing();
            });
        var picker = FreightPicker(contents, "Housing zone");
        foreach (var district in owner.HousingDistricts.Values)
        {
            var town = Sim.State.Settlements.GetValueOrDefault(district.Settlement);
            picker.AddItem($"{district.Name} · {town?.Name ?? "Unassigned"}{(district.Paused ? " · Paused" : "")}", district.Id);
        }
        var selected = owner.HousingDistricts.GetValueOrDefault(_selectedHousingDistrict) ?? owner.HousingDistricts.Values.FirstOrDefault();
        if (selected is not null)
        {
            picker.Select(picker.GetItemIndex(selected.Id));
            _selectedHousingDistrict = selected.Id;
        }
        picker.ItemSelected += index =>
        {
            _selectedHousingDistrict = picker.GetItemId((int)index);
            ShowHousing();
        };
        var demand = Sim.HousingNeeds(nation, selected?.Settlement ?? 0);
        Ui.Text(contents, $"{demand.Beds} beds · {demand.Residents} residents · {demand.QueuedBeds} beds queued", 15);
        Ui.Text(contents, $"{demand.ProjectedSpare} projected spare beds · target {demand.Target} · {demand.Builders} idle builders",
            14, demand.ProjectedSpare < demand.Target ? Ui.Gold : Ui.Muted);
        if (demand.Reserved != 0 || demand.Departing != 0)
        {
            NationText.Paragraph(contents, $"{demand.Reserved} beds reserved · {demand.Incoming} arriving · {demand.Departing} leaving. " +
                "Projected space includes these moves and staffed construction.", 14, Ui.Gold);
            if (!Spectating && Sim.HouseholdJourneys(nation).Length > 0)
                MenuButton(contents, "Household journeys", () => ShowJourneys());
        }
        var blockers = new List<string>();
        if (owner.Administration.Paused) blockers.Add("Automation is paused in Overview.");
        if (!owner.ConstructionAutomation) blockers.Add("Automatic housing is off.");
        if (selected is not null)
        {
            if (Sim.HousingAccessProblem(nation, selected) is string restriction) blockers.Add(restriction);
            else if (Sim.State.Settlements[selected.Settlement].PauseHousing) blockers.Add("Town housing is paused.");
            if (selected.Paused) blockers.Add("This zone is paused.");
            if (selected.LastBlocker is string reason) blockers.Add($"Last planning attempt · {reason}");
        }
        if (demand.ProjectedSpare >= demand.Target) blockers.Add("Projected beds meet the target.");
        if (demand.Builders == 0) blockers.Add("No free builders nearby.");
        else if (demand.Builders <= owner.Administration.FreeWorkers)
            blockers.Add($"The reserve protects {owner.Administration.FreeWorkers} free workers.");
        string state = blockers.Count == 0 ? "Ready for the next housing review." : string.Join(" ", blockers);
        var status = Ui.Text(contents, state, 14, Ui.Muted);
        status.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        if (!Spectating)
        {
            var links = Ui.Row(contents, 6);
            MenuButton(links, "Review crews", ShowAutomation);
            if (Sim.HasLocalInventories) MenuButton(links, "Materials and freight", ShowFreight);
            foreach (var site in Sim.State.Buildings.Values.Where(site => site.Nation == nation && site.Kind == BuildingKind.House &&
                         !site.Complete && site.Health > 0 && (selected is null || site.HousingDistrict == selected.Id ||
                         site.HousingDistrict == 0 && selected.Bounds.Contains(site.Position))))
            {
                var project = Ui.Row(contents, 5);
                var description = Ui.Text(project, $"House #{site.Id} · {site.Progress:P0} · {ProjectProgress(site)}", 13, Ui.Muted);
                description.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                description.AutowrapMode = TextServer.AutowrapMode.WordSmart;
                MenuButton(project, "Locate", () => Locate(site));
                MenuButton(project, "Crew", () => ShowStaffing(site));
            }
        }
        if (selected is not null)
        {
            var actions = Ui.Row(contents, 6);
            MenuButton(actions, "Focus", () =>
            {
                Camera.Focus(selected.Bounds.Center);
                _showHousingZones = true;
                CloseOverlay();
            });
            if (!Spectating)
            {
                MenuButton(actions, "Survey plots", () => ShowPlotSurvey(selected));
                MenuButton(actions, "Edit boundaries", () => DrawHousingDistrict(selected.Id));
                MenuButton(actions, "Build now", () =>
                {
                    if (Sim.BuildDistrictHouse(nation, selected.Id, out string message))
                    {
                        CloseOverlay();
                        _hud?.Log(message);
                    }
                    else status.Text = message;
                });
                MenuButton(actions, "Clear zone", () =>
                {
                    Sim.ClearHousing(nation, selected.Id);
                    ShowHousing();
                });
                MenuButton(contents, "Move zone to camera centre", () =>
                {
                    var offset = Camera.FocusPoint - selected.Bounds.Center;
                    if (Sim.DesignateHousing(nation, selected.Bounds.Min + offset, selected.Bounds.Max + offset, selected.Id))
                    {
                        _showHousingZones = true;
                        ShowHousing();
                    }
                    else status.Text = "Move the camera farther from the map edge. The zone has not moved.";
                });
                var edit = Ui.Row(contents, 6);
                var rename = new LineEdit { Text = selected.Name, MaxLength = 36, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
                edit.AddChild(rename);
                MenuButton(edit, "Rename", () =>
                {
                    string name = rename.Text.Trim();
                    if (name.Length > 0 && !name.Any(char.IsControl)) selected.Name = name;
                    ShowHousing();
                });
                MenuButton(edit, selected.Paused ? "Resume" : "Pause", () =>
                {
                    selected.Paused = !selected.Paused;
                    ShowHousing();
                });
                var settings = Ui.Row(contents, 6);
                MenuButton(settings, selected.Compact ? "Compact plots" : "Spaced plots", () =>
                {
                    selected.Compact = !selected.Compact;
                    selected.SearchCursor = 0;
                    ShowHousing();
                });
                AddLimit(settings, "Priority", selected.Priority, 9, value => selected.Priority = value);
                AddLimit(settings, "House limit", selected.CapacityLimit, 999, value => selected.CapacityLimit = value);
            }
        }
        foreach (var town in Sim.State.Settlements.Values.Where(town => town.Nation == nation && town.AbandonedDay is null))
        {
            var needs = Sim.HousingNeeds(nation, town.Id);
            Ui.Text(contents, $"{town.Name} · {needs.Residents} residents · {needs.Beds} beds · {needs.QueuedBeds} queued", 15, Ui.Gold);
            if (Spectating) continue;
            AddLimit(contents, "Spare-bed target", town.SpareBedTarget, 100, value => town.SpareBedTarget = value);
            var actions = Ui.Row(contents);
            MenuButton(actions, town.PauseHousing ? "Resume town housing" : "Pause town housing", () =>
            {
                town.PauseHousing = !town.PauseHousing;
                ShowHousing();
            });
            MenuButton(actions, town.AllowOutsideHousing ? "Outside fallback on" : "Outside fallback off", () =>
            {
                town.AllowOutsideHousing = !town.AllowOutsideHousing;
                ShowHousing();
            });
        }
        MenuButton(body, "Return to campaign", CloseOverlay);
    }

    private static SpinBox AddLimit(Control parent, string caption, int current, int maximum, Action<int> change, bool slider = false)
    {
        var row = Ui.Row(parent, 4);
        Ui.Text(row, caption, 13, Ui.Muted);
        var input = new SpinBox { MinValue = 0, MaxValue = maximum, Step = 1, Value = current };
        if (slider)
        {
            var bar = new HSlider { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(75, 0) };
            row.AddChild(bar);
            input.Share(bar);
        }
        row.AddChild(input);
        input.ValueChanged += value => change((int)value);
        return input;
    }

    private void DrawHousingDistrict(int district)
    {
        CloseOverlay();
        ToggleHousingArea();
        _editHousingDistrict = district;
    }
}
