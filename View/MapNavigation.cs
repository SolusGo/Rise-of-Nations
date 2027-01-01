using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal sealed class NavigationOptions
{
    public bool DoubleTap { get; set; } = true;
    public bool Strip { get; set; } = true;
    public bool Smooth { get; set; } = true;
    public bool TrackCompany { get; set; } = true;
    public bool SaveLens { get; set; } = true;
    public bool MapViews { get; set; } = true;
    public bool MinimapOrders { get; set; } = true;
    public MapDetail Detail { get; set; } = MapDetail.Tactical;
}

public sealed partial class Game
{
    private NavigationOptions _navigation => _options.Navigation;
    private Minimap _chartMap = null!;
    private Button[] _groupStrip = [];
    private int _viewSlot = 1, _followCompany;
    private int _followFormation;
    private bool _tracking => _followFormation!=0 || _followCompany != 0 || _followCitizen != 0;
    private bool _reduceCameraMotion => _options.ReducedMotion || _visualOptions.ReduceMotion;
    private MapBookmark? ViewAt(int slot) =>
        Sim.State.Nations[0].Chart?.Views.TryGetValue(slot, out var entry) == true ? entry : null;

    internal void BindNavigation(Minimap map, Button[] slots, HBoxContainer heading)
    {
        _viewSlot = 1;
        _followCompany = _followFormation = 0;
        _chartMap = map;
        _groupStrip = slots;
        Camera.Repositioned += EndTracking;
        if (Spectating) return;
        map.ConnectOrders(Soldiers, Workers);
        map.OrderRequested += (point, input) =>
        {
            if (WorldInputBlocked || _dragSelection || DrawingHousing || Placement is not null) return;
            MapOrder(point, Modified(input, "Queue"));
        };
        heading.AddThemeConstantOverride("separation", 3);
        var book = Ui.Button(heading, "Views", () => Navigate("Views"));
        book.Name = "MapViews";
        book.AddThemeFontSizeOverride("font_size", 13);
        book.MouseEntered += () => book.TooltipText =
            $"Camera bookmarks, follow, control groups and minimap preferences [{KeyLabel("Views")}]\nWorld seed  {Sim.State.Seed}";
        // Preserve the flexible spacer. A clipped seed could look like a
        // different valid map number. Views always carries its full value.
        if (heading.GetChildren().OfType<Label>().FirstOrDefault(label => label.ClipText) is { } seed)
        {
            float width = seed.GetThemeFont("font").GetStringSize(seed.Text, fontSize: seed.GetThemeFontSize("font_size")).X;
            void FitSeed() => seed.SelfModulate = seed.Size.X >= width ? Colors.White : Colors.Transparent;
            seed.Resized += FitSeed;
            FitSeed();
        }
        for (int i = 0; i < slots.Length; i++) BindSlot(slots[i], i + 1);
    }

    internal void RefreshNavigation()
    {
        Camera.InstantNavigation = !_navigation.Smooth || _reduceCameraMotion;
        if (Spectating) return;
        _chartMap.AllowCommands = _navigation.MinimapOrders;
        _chartMap.ArmyAlerts = _options.ArmyAlerts;
        _chartMap.ConstructionAlerts = _options.ProductionAlerts;
        _chartMap.QueueHint = ModText(Mod("Queue"));
        _chartMap.Detail = _navigation.Detail;
        _chartMap.ShowViews = _navigation.MapViews;
        _chartMap.ReduceMotion = _reduceCameraMotion || _options.ReducedFlash;
        _chartMap.WatchFronts();
        for (int i = 0; i < _groupStrip.Length; i++)
        {
            var button = _groupStrip[i];
            button.Visible = _navigation.Strip;
            if (button.Visible) UpdateSlot(button, i + 1);
        }
    }

    private void PulseMap(Point destination) => _chartMap.MarkOrder(destination);
    private void MapAlert(Point at, string text) => _chartMap.Warn(new(at, text, new Color("#ff9c79"), "!"));

    private void EndTracking() => _followFormation = _followCitizen = _followCompany = 0;

    private Company? SelectedForce()
    {
        foreach (int id in Soldiers)
            if (Sim.State.Citizens.GetValueOrDefault(id) is { Company: > 0 } person &&
                Sim.State.Companies.GetValueOrDefault(person.Company) is { Nation: 0, Archived: false } force) return force;
        return null;
    }

    private Point? CompanyLocation(Company company)
    {
        // The commander is a stable focus even when marching through a
        // bottleneck. Fall back to a surviving member at a change of command.
        Point? First(int id) => Sim.State.Citizens.GetValueOrDefault(id) is { Health: > 0, Nation: 0, Embarked: 0 } c &&
            c.Unit != null && c.Company == company.Id ? c.Position : null;
        if (First(company.Commander) is Point at) return at;
        foreach (int id in company.Members) if (First(id) is Point where) return where;
        return null;
    }

    private void UpdateCameraTracking(Vector2 pan)
    {
        if (!_tracking || WorldInputBlocked) return;
        if (pan != Vector2.Zero || _dragCamera) { EndTracking(); return; }
        Point? target = null;
        if (_followCitizen != 0)
        {
            _followFormation = _followCompany = 0;
            if (Sim.State.Citizens.GetValueOrDefault(_followCitizen) is { Health: > 0 } tracked && _view.VisiblePerson(tracked))
                target = tracked.Wild?.Boat ?? Sim.IndoorWorkplace(tracked)?.Position ?? tracked.Position;
        }
        else if (_followFormation!=0 && Sim.FieldArmy.Wings.GetValueOrDefault(_followFormation) is {Nation:0} wing)
            target=wing.Centre;
        else if (Sim.State.Companies.GetValueOrDefault(_followCompany) is { Nation: 0, Archived: false } company)
            target = CompanyLocation(company);
        if (target is Point point) Camera.Track(point, Camera.InstantNavigation);
        else
        {
            EndTracking();
            _hud?.Log("Camera follow ended. Target unavailable.");
        }
    }

    private void ToggleTracking()
    {
        if (_tracking) { EndTracking(); _hud?.Log("Camera follow ended."); return; }
        string name;
        if (_navigation.TrackCompany && Soldiers.Count > 1 && SelectedForce() is { } company)
        {
            _followCompany = company.Id;
            name = company.Name;
        }
        else if (People(Selection).FirstOrDefault() is { } tracked)
        {
            _followCitizen = tracked.Id;
            name = tracked.PersonalName;
        }
        else { _hud?.Log("Select a unit or company to follow."); return; }
        _hud?.Log($"Following {name}. Pan to release.");
        UpdateCameraTracking(Vector2.Zero);
    }

    private void SaveView(int slot)
    {
        var name = ViewAt(slot)?.Name ?? $"View {slot}";
        if (Sim.SetView(0, slot, Camera.CaptureView(name, _navigation.SaveLens)))
        {
            _viewSlot = slot;
            _chartMap.QueueRedraw();
            _hud?.Log($"{name} saved in slot {slot}. Recall with {KeyLabel($"View{slot}")}.");
        }
        else _hud?.Log("Choose a camera position inside the map.");
    }

    private void RecallView(int slot)
    {
        if (ViewAt(slot) is not { } view) { _hud?.Log($"View {slot} is empty. Save with {KeyLabel($"SaveView{slot}")}."); return; }
        _viewSlot = slot;
        Camera.RecallView(view);
        _hud?.Log($"View {slot} · {view.Name}");
    }

    private void Navigate(string action)
    {
        if (!_playing || Spectating) return;
        if (action.StartsWith("SaveView") && int.TryParse(action[8..], out int slot)) { SaveView(slot); return; }
        if (action.StartsWith("View") && int.TryParse(action[4..], out slot)) { RecallView(slot); return; }
        Point? at = null;
        var state = Sim.State;
        switch (action)
        {
            case "Views": ShowViews(); return;
            case "RenameView": ShowViews(true); return;
            case "ClearView":
                _hud?.Log(state.Nations[0].Chart?.Views.Remove(_viewSlot) == true ?
                    $"View {_viewSlot} cleared." : $"View {_viewSlot} is empty.");
                _chartMap.QueueRedraw();
                return;
            case "NextView":
                for (int i = 1; i <= 9; i++)
                {
                    int index = (_viewSlot + i - 1) % 9 + 1;
                    if (ViewAt(index).HasValue) { RecallView(index); return; }
                }
                _hud?.Log("Save a view before cycling camera positions.");
                return;
            case "FollowView": ToggleTracking(); return;
            case "CentreSelection":
                if (CountSelected > 0) at = SelectionCentre();
                else if (state.Buildings.TryGetValue(Site, out var selected) && Sim.CanSeeBuilding(0, selected)) at = selected.Position;
                break;
            case "CentreCompany":
                if (SelectedForce() is { } force) at = CompanyLocation(force);
                break;
            case "Capital": at = state.Nations[0].Capital; break;
            case "NearestIdle": at = Sim.IdleWorkers(0).MinBy(c => (c.Position - Camera.FocusPoint).LengthSquared)?.Position; break;
            case "LastAlert":
                at = _chartMap.LatestAlert?.Position ??
                    _alerts.FindLast(a => _outstanding.ContainsKey(a.Title))?.Position;
                break;
            case "LastBattle":
                at = state.ActiveBattles.Values.Where(b => (b.First.Nation == 0 || b.Second.Nation == 0) &&
                    Sim.VisibilityAt(0, b.Position) == Sight.Visible).MaxBy(b => b.LastAction)?.Position ??
                    state.History.FindLast(e => e.Kind == HistoricalEventKind.Battle &&
                        (e.Nation == 0 || e.Related == 0 && e.Witnesses?.Contains(0) == true) &&
                        Sim.VisibilityAt(0, e.Position) != Sight.Unexplored)?.Position;
                break;
            case "LastBuild":
                at = state.History.FindLast(e => e.Nation == 0 && e.Kind == HistoricalEventKind.StructureCompleted)?.Position;
                break;
            case "LastRecruit":
                var last = state.History.FindLast(e => e.Nation == 0 && e.Kind == HistoricalEventKind.Enlistment &&
                    state.Citizens.GetValueOrDefault(e.Subject) is { Health: > 0, Unit: not null, Nation: 0, Embarked: 0 });
                if (last is not null) at = state.Citizens[last.Subject].Position;
                break;
        }
        if (at is Point where) Camera.Focus(where);
        else _hud?.Log(action switch
        {
            "CentreCompany" => "Select company members first.",
            "CentreSelection" => "Select units or a building first.",
            "NearestIdle" => "No idle workers available.",
            "LastAlert" => "No recent map alerts.",
            "LastRecruit" => "No recent recruits available.",
            "LastBuild" => "No completed construction yet.",
            _ => "No known military engagement."
        });
    }

    private void ShowViews(bool rename = false)
    {
        var body = CampaignPanel("Camera & navigation", 357, 260);
        var tabs = Ui.Row(body);
        MenuButton(tabs, "Control groups", () => ShowGroupManager());
        MenuButton(tabs, "Preferences", ShowChartSettings);
        Ui.Space(tabs);
        MenuButton(tabs, "Resume", CloseOverlay);
        var rows = AdministrationRows(body);
        var commands = new HFlowContainer();
        rows.AddChild(commands);
        void Jump(string name, string label, string explanation)
        {
            var button = MenuButton(commands, label, () => { CloseOverlay(); Navigate(name); });
            button.TooltipText = $"{explanation} [{(name == "Capital" ? Shortcut(WorldAction.Capital) : KeyLabel(name))}]";
        }
        Jump("CentreSelection", "Selection", "Centre on the selected units or building");
        Jump("CentreCompany", "Company", "Centre on the selected company's commander");
        Jump("Capital", "Capital", "Return to the capital");
        Jump("NearestIdle", "Idle worker", "Locate the nearest idle worker");
        Jump("FollowView", _tracking ? "Stop following" : "Follow", "Track a selected unit or company until you pan");
        Jump("LastBattle", "Battle", "Go to the last known engagement");
        Jump("LastRecruit", "Recruit", "Find your newest active recruit");
        Jump("LastBuild", "Built", "Find the latest completed construction");
        Jump("LastAlert", "Alert", "Locate the latest map warning");
        if (_alerts.FindLast(a => _outstanding.TryGetValue(a.Title, out var d) && d.Level > 0) is { } last)
            MenuButton(commands, "Unresolved", () =>
            {
                CloseOverlay();
                Camera.Focus(_outstanding[last.Title].Position);
            }).TooltipText = $"Locate the latest active warning · {last.Title}";
        Jump("NextView", "Next view", "Cycle saved positions");
        Ui.Text(rows, "SAVED VIEWS    ·    Choose a slot to edit its name", 13, Ui.Gold);
        var edit = Ui.Row(rows);
        var input = new LineEdit { Name = "ViewName", MaxLength = 32, PlaceholderText = "Bookmark name", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        edit.AddChild(input);
        void Rename()
        {
            if (ViewAt(_viewSlot) is not { } old || input.Text.Trim().Length == 0)
            {
                input.PlaceholderText = $"Save view {_viewSlot} first and enter a name";
                input.Clear();
                return;
            }
            Sim.SetView(0, _viewSlot, old with { Name = input.Text.Trim() });
            ShowViews();
        }
        MenuButton(edit, "Rename", Rename).TooltipText = $"Rename the highlighted slot [{KeyLabel("RenameView")}]";
        input.TextSubmitted += _ => Rename();
        var list = Ui.Column(rows, 4);
        var entries = new Button[9];
        void Highlight(int number)
        {
            _viewSlot = number;
            for (int i = 0; i < entries.Length; i++) entries[i].SetPressedNoSignal(i + 1 == number);
            input.Text = ViewAt(number)?.Name ?? "";
            input.PlaceholderText = $"Save view {number} before naming it";
        }
        for (int index = 1; index <= 9; index++)
        {
            int number = index;
            var row = Ui.Row(list, 5);
            var entry = ViewAt(number);
            var pick = entries[index - 1] = MenuButton(row, $"{number}    {entry?.Name ?? "Empty"}", () => Highlight(number));
            pick.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            pick.Alignment = HorizontalAlignment.Left;
            pick.ClipText = true;
            pick.ToggleMode = true;
            pick.TooltipText = entry is { } item ? $"{item.Name} · {item.Position.X:0}, {item.Position.Y:0} m · " +
                (item.KeepLens ? "Restores zoom and rotation" : "Position only") : "Save this camera position in an empty slot";
            MenuButton(row, $"Save [{KeyLabel($"SaveView{number}")}]", () => { SaveView(number); ShowViews(); })
                .TooltipText = "Record the current camera, replacing any view in this slot";
            var go = MenuButton(row, $"Go [{KeyLabel($"View{number}")}]", () => { CloseOverlay(); RecallView(number); });
            go.Disabled = !entry.HasValue;
            go.TooltipText = entry.HasValue ? "Return to the saved view" : "Save a view here first";
            var clear = MenuButton(row, "Clear", () => { _viewSlot = number; Navigate("ClearView"); ShowViews(); });
            clear.Disabled = !entry.HasValue;
            clear.TooltipText = $"Clear this position [{KeyLabel("ClearView")} for the highlighted slot]";
        }
        Highlight(_viewSlot);
        if (rename) { input.GrabFocus(); input.SelectAll(); }
    }

    private void ShowChartSettings()
    {
        var body = CampaignPanel("Navigation preferences", 310, 258);
        var rows = AdministrationRows(body);
        CheckBox Toggle(string text, bool value, string tip)
        {
            var check = new CheckBox { Text = text, ButtonPressed = value, TooltipText = tip };
            rows.AddChild(check);
            return check;
        }
        var smooth = Toggle("Smooth camera transitions", _navigation.Smooth, "Disable to jump immediately. Reduced motion takes precedence.");
        var track = Toggle("Follow company commanders in group selections", _navigation.TrackCompany, "Select one member to follow them individually.");
        var lens = Toggle("Save zoom and rotation", _navigation.SaveLens, "Applied to newly saved positions. Camera tilt follows zoom.");
        var dots = Toggle("Show bookmarks on the minimap", _navigation.MapViews, "Blue numbers mark saved camera positions.");
        var orders = Toggle("Allow minimap orders", _navigation.MinimapOrders, "Right-click to issue a move, attack-move or rally.");
        var strip = Toggle("Show control-group strip", _navigation.Strip, "Hide the nine group buttons while keeping all shortcuts.");
        var doubleTap = Toggle("Centre when a group is recalled twice", _navigation.DoubleTap, "Recall twice within 400 ms to centre.");
        var automatic = Toggle("Link new companies to free slots in this campaign", Sim.State.Nations[0].Chart?.LinkNewCompanies == true,
            "Each new company claims an unused group slot and automatically tracks membership.");
        var row = Ui.Row(rows);
        Ui.Text(row, "Minimap detail", 15, Ui.Gold);
        var selector = new OptionButton { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        row.AddChild(selector);
        selector.AddItem("Terrain & contacts");
        selector.AddItem("Orders, units & bookmarks");
        selector.AddItem("Tactical with warnings & battles");
        selector.Select((int)_navigation.Detail);
        var footer = Ui.Row(body);
        MenuButton(footer, "Apply", () =>
        {
            _navigation.Smooth = smooth.ButtonPressed;
            _navigation.TrackCompany = track.ButtonPressed;
            _navigation.SaveLens = lens.ButtonPressed;
            _navigation.MapViews = dots.ButtonPressed;
            _navigation.MinimapOrders = orders.ButtonPressed;
            _navigation.Strip = strip.ButtonPressed;
            _navigation.DoubleTap = doubleTap.ButtonPressed;
            _navigation.Detail = (MapDetail)selector.Selected;
            var nation = Sim.State.Nations[0];
            if (automatic.ButtonPressed || nation.Chart != null)
                (nation.Chart ??= new()).LinkNewCompanies = automatic.ButtonPressed;
            SaveCommandOptions();
            RefreshNavigation();
            ShowViews();
        }, true);
        MenuButton(footer, "Cancel", () => ShowViews());
    }
}
