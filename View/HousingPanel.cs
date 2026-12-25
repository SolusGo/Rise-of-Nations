using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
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
        string state = selected is not null && Sim.HousingAccessProblem(nation, selected) is string restriction ? restriction
            : owner.Administration.Paused ? "Automation is paused in Overview."
            : !owner.ConstructionAutomation ? "Automatic housing is off."
            : selected?.Paused == true ? "This zone is paused."
            : demand.ProjectedSpare >= demand.Target ? "Projected beds meet the target."
            : demand.Builders == 0 ? "Waiting for free builders nearby."
            : selected?.LastBlocker ?? "Housing is eligible to plan when land and materials are available.";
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

    private static void AddLimit(Control parent, string caption, int current, int maximum, Action<int> change)
    {
        var row = Ui.Row(parent, 4);
        Ui.Text(row, caption, 13, Ui.Muted);
        var input = new SpinBox { MinValue = 0, MaxValue = maximum, Step = 1, Value = current };
        row.AddChild(input);
        input.ValueChanged += value => change((int)value);
    }

    private void DrawHousingDistrict(int district)
    {
        CloseOverlay();
        ToggleHousingArea();
        _editHousingDistrict = district;
    }
}
