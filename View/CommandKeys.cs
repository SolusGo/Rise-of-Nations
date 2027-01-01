using Godot;

namespace Sovereign.View;

public sealed partial class Game
{
    private enum ReferenceKind { Key, Gesture, Classic, Fixed }
    private sealed record KeyEntry(string Section, string Name, string Help, ReferenceKind Kind = ReferenceKind.Key, string Binding = "");

    private static (string Category, string Help) KeyHelp(string name) => name switch
    {
        "Cycle" => ("Selection", "Cycle military, civilian and all selected units"),
        "Military" => ("Selection", "Filter the original selection to military units"),
        "Civilians" => ("Selection", "Filter the original selection to civilians"),
        "Restore" => ("Selection", "Restore the complete box or click selection"),
        "Previous" => ("Selection", "Recall the previous selection"),
        "CycleType" => ("Selection", "Cycle the unit types in the original selection"),
        "Visible" => ("Selection", "Select all visible friendly military units"),
        "National" => ("Selection", "Select all available national military units"),
        "Idle" => ("Selection", "Select all idle military units"),
        "NextIdle" => ("Selection", "Select the next idle soldier"),
        "PreviousIdle" => ("Selection", "Select the previous idle soldier"),
        "Independent" => ("Companies", "Select all independent soldiers"),
        "Company" => ("Companies", "Select entire represented companies"),
        "EquivalentSites" => ("Construction", "Select unfinished sites or matching finished buildings nationwide"),
        "Repeat" => ("Movement", "Repeat the last eligible command"),
        "Reform" => ("Formation", "Reform at the centre of the selection"),
        "Reverse" => ("Formation", "Reverse facing during formation placement"),
        "Status" => ("Tactical overlays", "Hold for health and status"),
        "TacticalHold" => ("Tactical overlays", "Hold for tactical display"),
        "Tactical" => ("Tactical overlays", "Toggle tactical display"),
        "Ranges" => ("Tactical overlays", "Hold to preview ranges"),
        "Paths" => ("Tactical overlays", "Hold to display actual movement paths"),
        "Retreat" => ("Combat", "Withdraw soldiers toward a safe destination"),
        "Resupply" => ("Combat", "Return soldiers to stocked depots"),
        "Home" => ("Movement", "Return selected units home"),
        "Defend" => ("Combat", "Choose an area to defend"),
        "Escort" => ("Combat", "Choose a friendly unit to protect"),
        "Regroup" => ("Formation", "Regroup scattered troops"),
        "Stop" => ("Movement", "Stop the selected units"),
        "Commands" => ("Interface", "Open Command & Control settings"),
        "History" => ("Interface", "Review recent command results"),
        "Alerts" => ("Interface", "Inspect idle units and alerts"),
        "NationalAlerts" => ("Interface", "Review urgent events, petitions, decisions and building actions"),
        "Roster" => ("Interface", "Open the selection and command panel"),
        "Views" => ("Camera", "Open bookmarks and navigation settings"),
        "RenameView" => ("Camera", "Rename the last selected view"),
        "ClearView" => ("Camera", "Clear the last selected view"),
        "NextView" => ("Camera", "Cycle saved views"),
        "CentreSelection" => ("Camera", "Centre on selected units or building"),
        "CentreCompany" => ("Camera", "Centre on company commander"),
        "LastAlert" => ("Camera", "Locate the latest map alert"),
        "LastBattle" => ("Camera", "Locate the latest known battle"),
        "LastBuild" => ("Camera", "Locate the latest construction completion"),
        "NearestIdle" => ("Camera", "Locate the nearest idle worker"),
        "LastRecruit" => ("Camera", "Locate the newest available recruit"),
        "FollowView" => ("Camera", "Toggle camera follow for a unit or company"),
        _ when name.StartsWith("SaveView") => ("Camera", $"Save camera bookmark {name[8..]}"),
        _ when name.StartsWith("View") => ("Camera", $"Recall camera bookmark {name[4..]}"),
        _ => ("Interface", Words(name))
    };

    private static (string Section, string Help) GestureHelp(string name) => name switch
    {
        "Workers" => ("Selection", "Left-drag civilians or click equivalent units"),
        "Military" => ("Selection", "Left-drag military units only"),
        "Add" => ("Selection", "Add by left-drag or toggle with a click"),
        "Subtract" => ("Selection", "Left-drag to remove units from selection"),
        "Building list" => ("Construction", "Left-drag to open an area building list"),
        "Force move" => ("Movement", "Right-click to ignore an interactive target"),
        "Context" => ("Movement", "Right-click to show contextual orders"),
        "Queue" => ("Movement", "Right-click to queue a compatible order"),
        "Lock facing" => ("Formation", "Hold while dragging to lock orientation"),
        "Spacing" => ("Formation", "Wheel during a drag to adjust spacing"),
        _ => ("Movement", name)
    };

    private IEnumerable<KeyEntry> ShortcutReference()
    {
        foreach (string name in Bindings.Keys)
        {
            var (category, help) = KeyHelp(name);
            yield return new(category, name, help);
        }
        foreach (string name in Gestures.Keys)
        {
            var (section, help) = GestureHelp(name);
            yield return new(section, name, help, ReferenceKind.Gesture);
        }
        foreach (var (action, key) in _commands.Concat(_panelBindings).Concat(new Dictionary<WorldAction, Key>
                 { [WorldAction.Slower] = _slowerKey, [WorldAction.Faster] = _fasterKey, [WorldAction.Railways] = _railwaysKey }))
        {
            var section = action switch
            {
                <= WorldAction.TurnRight or WorldAction.Capital => "Camera",
                WorldAction.Release or WorldAction.Idle => "Workers",
                WorldAction.Explore or WorldAction.Patrol => "Movement",
                WorldAction.Hold or WorldAction.Attack => "Combat",
                WorldAction.Formation => "Formation",
                WorldAction.Pause or WorldAction.Stop or WorldAction.Slower or WorldAction.Faster => "Game speed",
                WorldAction.Companies => "Companies",
                WorldAction.Housing => "Construction",
                WorldAction.Railways or WorldAction.Fleet or WorldAction.Freight => "Transportation",
                _ => "Interface"
            };
            string help = action switch
            {
                WorldAction.Hold => "Hold military position",
                WorldAction.Attack => "Arm attack-move",
                WorldAction.Back => "Cancel placement or close a panel",
                WorldAction.Release => "Release worker orders to automation",
                WorldAction.Idle => "Cycle idle workers",
                WorldAction.Stop => "Stop game time",
                WorldAction.Save => "Quicksave",
                WorldAction.Capital => "Centre on capital",
                _ => Words(action)
            };
            yield return new(section, action.ToString(), help, action == WorldAction.Back ? ReferenceKind.Fixed : ReferenceKind.Classic, KeyName(key));
        }
        for (int i = 0; i < _groupKeys.Length; i++)
        {
            string label = KeyName(_groupKeys[i]);
            string key = _legacySpeedKeys && ClassicSpeed(_groupKeys[i]) != 0 ? $"Alt+{label}" : label;
            yield return new("Control groups", $"Group {i + 1}", GroupHint(i + 1), ReferenceKind.Classic, key);
        }
        if (_legacySpeedKeys)
            foreach (var key in NumberKeys.Take(4))
                yield return new("Game speed", $"Speed {ClassicSpeed(key)}×", "Classic speed preset", ReferenceKind.Classic, KeyName(key));
        yield return new("Camera", "Pan", "Hold and move the mouse", ReferenceKind.Fixed, "Middle drag");
        yield return new("Camera", "Zoom", "Zoom the camera or minimap", ReferenceKind.Fixed, "Wheel");
        yield return new("Selection", "Visible type", "Select matching units or buildings on screen", ReferenceKind.Fixed, "Double-click");
        yield return new("Movement", "Move", "Select units and order them on land or minimap", ReferenceKind.Fixed, "Right-click");
        yield return new("Combat", "Field target", "Focus a hostile target or escort a friendly unit", ReferenceKind.Fixed, "Ctrl+right-click");
        yield return new("Formation", "Frontage", "Drag from the centre to preview a formation", ReferenceKind.Fixed, "Right drag");
        yield return new("Workers", "Staff", "Select workers and target an eligible workplace", ReferenceKind.Fixed, "Right-click");
        yield return new("Workers", "Harvest", "Select workers and target a resource", ReferenceKind.Fixed, "Right-click");
        yield return new("Construction", "Build", "Select workers and target an unfinished building", ReferenceKind.Fixed, "Right-click");
        yield return new("Rally points", "Rally", "Select a civic building for free workers, a barracks for recruits or a port for ships", ReferenceKind.Fixed, "Right-click");
        yield return new("Control groups", "Management", "Open a group slot to edit or link its members", ReferenceKind.Fixed, "Right-click slot");
    }

    private string StrokeText(Stroke key) => key.Key == Key.None ? "Unbound" : ModText(key.Mask) + KeyName(key.Key);

    private string? KeyConflict(string action, Stroke key, IReadOnlyDictionary<string, Stroke> draft)
    {
        if (key.Key == Key.None) return null;
        var other = draft.FirstOrDefault(pair => pair.Key != action && pair.Value == key);
        if (other.Key != null) return KeyHelp(other.Key).Help;
        if (key.Key is Key.Meta or Key.Escape || key.Key == Key.Delete && (key.Mask & 5) == 5 ||
            key.Key == Key.F4 && (key.Mask & 4) != 0) return "system or cancellation shortcut";
        if (key.Key is Key.Ctrl or Key.Shift or Key.Alt && (key.Mask != 0 || action is not ("TacticalHold" or "Paths" or "Ranges" or "Status")))
            return "modifier-only bindings require a hold action";
        if (!Conflicts(key)) return null;
        int group = Array.IndexOf(_groupKeys, key.Key) + 1;
        if (group != 0) return $"control group {group}";
        if (BoundAction(key.Key) is { } old) return $"classic {Words(old)}";
        return "classic speed shortcut";
    }

    private static string? GestureConflict(string action, int mask, IReadOnlyDictionary<string, int> draft)
    {
        if (mask is < 1 or > 7) return "choose at least one modifier";
        // Independent actions on different buttons may use the same modifier.
        // Forced movement and queue test subsets, and may be combined.
        string[] left = ["Workers", "Military", "Building list", "Add", "Subtract"];
        string[] right = ["Context", "Force move", "Queue"];
        if (right.Contains(action) && mask is 1 or 3) return "targeted military orders reserve Ctrl and Ctrl+Shift";
        foreach (string other in left.Contains(action) ? left : right.Contains(action) ? right : Array.Empty<string>())
        {
            if (action == other || !draft.TryGetValue(other, out int used)) continue;
            if (mask == used) return $"{other} gesture";
            if (action is "Force move" or "Queue" && other is "Force move" or "Queue" &&
                ((mask & used) == used || (mask & used) == mask)) return "queue and force move would trigger together";
        }
        return null;
    }

    private void ShowCommandKeys()
    {
        CheckKeyboardLayout();
        var panel = CampaignPanel("Controls reference", 412, 274);
        var keys = Bindings.Keys.ToDictionary(name => name, StrokeFor);
        var mouse = Gestures.Keys.ToDictionary(name => name, Mod);
        var intro = Ui.Row(panel);
        var search = new LineEdit { Name = "CommandSearch", PlaceholderText = "Search commands or key combinations",
            ClearButtonEnabled = true, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        intro.AddChild(search);
        var section = new OptionButton { Name = "CommandCategory" };
        intro.AddChild(section);
        section.AddItem("All controls");
        foreach (var category in ShortcutReference().Select(e => e.Section).Distinct().Order()) section.AddItem(category);
        var rows = AdministrationRows(panel);
        var bottom = Ui.Row(panel);
        var status = Ui.Text(panel, "", 13, Ui.Gold);
        status.Name = "CommandKeyHint";
        status.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        var footer = Ui.Row(panel);
        int page = 0;
        const int count = 6;
        string Category() => section.GetItemText(section.Selected);
        bool InCategory(KeyEntry item) => section.Selected == 0 || Category() == item.Section;
        string Binding(KeyEntry item) => item.Kind switch
        {
            ReferenceKind.Gesture => ModText(mouse[item.Name]).TrimEnd('+'),
            ReferenceKind.Key => StrokeText(keys[item.Name]),
            _ => item.Binding
        };
        string? Problem(KeyEntry item) => item.Kind switch
        {
            ReferenceKind.Gesture => GestureConflict(item.Name, mouse[item.Name], mouse),
            ReferenceKind.Key => KeyConflict(item.Name, keys[item.Name], keys),
            _ => null
        };
        var summary = Ui.Text(bottom, "", 14, Ui.Muted);
        Ui.Space(bottom);
        Button previous = null!, next = null!, apply = null!;
        previous = MenuButton(bottom, "Previous", () => { page--; Redraw(); });
        next = MenuButton(bottom, "Next", () => { page++; Redraw(); });
        void Reset(KeyEntry item)
        {
            if (item.Kind == ReferenceKind.Key) keys[item.Name] = Bindings[item.Name];
            else if (item.Kind == ReferenceKind.Gesture) mouse[item.Name] = Gestures[item.Name];
        }
        MenuButton(footer, "Reset section", () =>
        {
            foreach (var item in ShortcutReference().Where(InCategory)) Reset(item);
            Redraw("Restored new controls in this section. Classic controls have their own editor.");
        }).TooltipText = "Restore the new bindings in the entire selected category. Apply to save.";
        MenuButton(footer, "Classic & groups", ShowSpeedKeys).TooltipText =
            "Open the editor for classic actions, speed mode and control-group keys. Apply this draft first to keep changes.";
        Ui.Space(footer);
        MenuButton(footer, "Cancel", () => CommandSettings());
        apply = MenuButton(footer, "Apply", () =>
        {
            StopShortcutCapture();
            if (ShortcutReference().Any(item => Problem(item) != null)) { Redraw(); return; }
            _options.Keys = keys.Where(pair => Bindings[pair.Key] != pair.Value).ToDictionary();
            _options.Mouse = mouse.Where(pair => Gestures[pair.Key] != pair.Value).ToDictionary();
            SaveCommandOptions();
            _hud?.RefreshShortcuts();
            _hud?.Refresh();
            CommandSettings();
        }, true);
        void Listen(KeyEntry item)
        {
            StopShortcutCapture();
            search.ReleaseFocus();
            status.Text = $"Bind {item.Help}. Press a key with optional modifiers. Esc cancels.";
            _shortcutCapture = key =>
            {
                if (key == null) { status.Text = "Binding cancelled."; return; }
                Key code = key.PhysicalKeycode == Key.None ? key.Keycode : key.PhysicalKeycode;
                if (code is Key.None or Key.Shift or Key.Alt or Key.Ctrl or Key.Meta || key.MetaPressed) return;
                var chord = new Stroke(code, Modifiers(key));
                if (KeyConflict(item.Name, chord, keys) is { } reason)
                {
                    status.Text = $"Conflict · {StrokeText(chord)} · {reason}. Choose another key or press Esc.";
                    return;
                }
                _shortcutCapture = null;
                keys[item.Name] = chord;
                Redraw($"{item.Help} · {StrokeText(chord)}. Apply to save.");
            };
        }
        void Redraw(string? note = null)
        {
            StopShortcutCapture();
            Ui.Clear(rows);
            string query = search.Text.Trim();
            var list = ShortcutReference().ToArray();
            var matches = list.Where(InCategory).Where(item =>
                $"{item.Section} {item.Help} {Words(item.Name)} {Binding(item)}".Contains(query, StringComparison.OrdinalIgnoreCase)).ToArray();
            int pages = Math.Max(1, (matches.Length + count - 1) / count);
            page = Math.Clamp(page, 0, pages - 1);
            previous.Disabled = page == 0;
            next.Disabled = page == pages - 1;
            summary.Text = $"{matches.Length} controls · page {page + 1}/{pages} · {_keyboard.Name}";
            if (matches.Length == 0) NationText.Paragraph(rows, "No matching controls. Try another category or a shorter search.");
            foreach (var item in matches.Skip(page * count).Take(count))
            {
                string? issue = Problem(item);
                var row = Ui.Row(rows);
                string tip = $"{item.Section} · {item.Help}\n{Binding(item)}";
                var caption = Ui.Text(row, $"{item.Section}   ·   {item.Help}", 14, issue == null ? Ui.Paper : Ui.Red);
                caption.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                caption.ClipText = true;
                caption.MouseFilter = Control.MouseFilterEnum.Pass;
                caption.TooltipText = issue ?? tip;
                if (item.Kind == ReferenceKind.Gesture)
                {
                    var picker = new OptionButton { Name = "Gesture" + item.Name.Replace(" ", ""), TooltipText = tip };
                    for (int i = 1; i < 8; i++) picker.AddItem(ModText(i).TrimEnd('+'), i);
                    picker.Select(mouse[item.Name] - 1);
                    row.AddChild(picker);
                    picker.ItemSelected += i => { mouse[item.Name] = (int)i + 1; Redraw(); };
                }
                else if (item.Kind == ReferenceKind.Key)
                {
                    var bind = MenuButton(row, Binding(item), () => Listen(item));
                    bind.Name = "CommandKey" + item.Name;
                    bind.TooltipText = tip + "\nClick, then press a new physical key combination.";
                    bind.CustomMinimumSize = new(110, 0);
                    if (item.Name is "TacticalHold" or "Paths" or "Ranges" or "Status")
                    {
                        var hold = new OptionButton { TooltipText = "Use a modifier by itself for a hold action" };
                        hold.AddItem("Hold…");
                        foreach (Key mod in new[] { Key.Ctrl, Key.Shift, Key.Alt }) hold.AddItem(KeyName(mod), (int)mod);
                        row.AddChild(hold);
                        hold.ItemSelected += i =>
                        {
                            if (i == 0) return;
                            keys[item.Name] = new Stroke((Key)hold.GetSelectedId());
                            Redraw();
                        };
                    }
                    MenuButton(row, "Clear", () => { keys[item.Name] = new Stroke(Key.None); Redraw(); })
                        .TooltipText = "Leave this action without a shortcut";
                }
                else Ui.Text(row, Binding(item), 14, Ui.Gold);
                if (item.Kind is ReferenceKind.Gesture or ReferenceKind.Key)
                    MenuButton(row, "Reset", () => { Reset(item); Redraw(); }).TooltipText = "Restore this binding to its default";
                else if (item.Kind == ReferenceKind.Classic)
                    MenuButton(row, "Classic", ShowSpeedKeys).TooltipText = "Edit this binding in Classic controls. Apply this draft first to keep changes.";
            }
            var problem = list.FirstOrDefault(entry => Problem(entry) != null);
            apply.Disabled = problem != null;
            status.Text = problem != null ? $"Conflict · {problem.Help} · {Binding(problem)} · {Problem(problem)}." :
                note ?? "Click a binding to capture its new key. Mouse actions use modifier lists. Apply saves all changes.";
            apply.TooltipText = problem == null ? "Save new command bindings" : status.Text;
        }
        search.TextChanged += _ => { page = 0; Redraw(); };
        section.ItemSelected += _ => { page = 0; Redraw(); };
        _refreshMenuKeys = () => Redraw();
        Redraw();
    }
}
