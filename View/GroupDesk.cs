using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private void BindSlot(Button button, int number)
    {
        button.Name = $"GroupSlot{number}";
        button.ClipText = true;
        button.CustomMinimumSize = new(35, 32);
        button.AddThemeFontSizeOverride("font_size", 12);
        button.AddThemeStyleboxOverride("normal", Ui.ButtonSkin(new("#162e3c"), new("#42626b"), 1, 1));
        button.AddThemeStyleboxOverride("pressed", Ui.ButtonSkin(new("#194a44"), new("#8dd9be"), 1, 1));
        button.AddThemeStyleboxOverride("hover", Ui.ButtonSkin(new("#284958"), new("#ddbd79"), 1, 1));
        button.GuiInput += input =>
        {
            if (input is not InputEventMouseButton { Pressed: true } click || WorldInputBlocked) return;
            if (click.ButtonIndex == MouseButton.Right ||
                click.ButtonIndex == MouseButton.Left && Sim.GroupMembers(0, number).Count == 0)
            {
                button.AcceptEvent();
                ShowGroupManager(number);
            }
        };
        button.MouseEntered += () => button.TooltipText = DescribeGroup(number, Sim.GroupMembers(0, number)) +
            "\n" + GroupHint(number) + "\nRight-click to manage. Drag to exchange slots.";
        Variant Drag(Vector2 _)
        {
            if (WorldInputBlocked || Sim.GroupMembers(0, number).Count == 0) return default;
            button.SetDragPreview(new Label { Text = $"{number} · {GroupTitle(number)}", MouseFilter = Control.MouseFilterEnum.Ignore });
            return $"SovereignGroup{number}";
        }
        int Source(Variant data)
        {
            if (data.VariantType != Variant.Type.String) return 0;
            string name = data.AsString();
            return name.StartsWith("SovereignGroup") && int.TryParse(name[14..], out int source) &&
                source is >= 1 and <= 9 && source != number ? source : 0;
        }
        bool Allowed(Vector2 at, Variant data) => !WorldInputBlocked && Source(data) != 0;
        void Drop(Vector2 at, Variant data)
        {
            if (!Allowed(at, data)) return;
            int source = Source(data);
            if (!Sim.SwapGroups(0, source, number)) return;
            _lastGroup = 0;
            _hud?.Log($"Exchanged groups {source} and {number}.");
            RefreshNavigation();
        }
        button.SetDragForwarding(Callable.From<Vector2, Variant>(Drag), Callable.From<Vector2, Variant, bool>(Allowed),
            Callable.From<Vector2, Variant>(Drop));
    }

    private void UpdateSlot(Button button, int number)
    {
        var profile = Sim.GroupInfo(0, number);
        var ids = Sim.GroupMembers(0, number);
        bool danger = false, conflict = false;
        foreach (int id in ids)
        {
            var unit = Sim.State.Citizens[id];
            conflict |= unit.Activity == Activity.Fighting;
            danger |= Sim.HealthRatio(unit) < .5f || Match(unit, UnitFilter.Hungry) || Match(unit, UnitFilter.Undersupplied);
            if (conflict && danger) break;
        }
        string code = profile?.Symbol ?? "";
        if (code == "" && profile is { Name.Length: > 0 })
            code = string.Concat(profile.Name.EnumerateRunes().Take(2));
        string count = ids.Count >= 1000 ? $"{ids.Count / 1000f:0.#}k" : ids.Count.ToString();
        string text = ids.Count == 0 ? number.ToString() :
            $"{number}{code}{(danger ? "!" : conflict ? "×" : "")}\n{count}";
        if (button.Text != text) button.Text = text;
        var colour = ids.Count == 0 ? Ui.Muted : danger ? new Color("#ffae87") : conflict ? Ui.Gold :
            profile is { Tint.Length: 6 } ? new Color(profile.Tint) : Ui.Paper;
        if (button.GetThemeColor("font_color") != colour) button.AddThemeColorOverride("font_color", colour);
    }

    private string GroupTitle(int slot)
    {
        var info = Sim.GroupInfo(0, slot);
        if (info is { Name.Length: > 0 }) return info.Name;
        return info?.Source switch
        {
            GroupSource.Company => Sim.State.Companies.GetValueOrDefault(info.Company)?.Name ?? "Company",
            GroupSource.UnitType => Simulation.UnitName(info.Type),
            GroupSource.Static or null => $"Group {slot}",
            _ => info.Source.ToString()
        };
    }

    private string DescribeGroup(int slot, IReadOnlyList<int> ids)
    {
        string heading = $"{GroupTitle(slot)}  ·  {Sim.GroupInfo(0, slot)?.Source ?? GroupSource.Static}";
        if (ids.Count == 0) return $"{heading}\nNo units available. Click to set up this group.";
        var people = ids.Select(id => Sim.State.Citizens[id]).ToArray();
        string companies = string.Join(", ", people.Select(c => c.Company).Distinct().Where(id => id > 0)
            .Select(id => Sim.State.Companies.GetValueOrDefault(id)?.Name).OfType<string>().Take(3));
        int shortFood = people.Count(c => Match(c, UnitFilter.Hungry) || Match(c, UnitFilter.Undersupplied));
        string orders = OrderSummary(people);
        return $"{heading}  ·  {ids.Count} units  ·  {people.Average(Sim.HealthRatio):P0} health\n" +
            $"{people.Count(c => Match(c, UnitFilter.Idle))} idle  ·  {people.Count(c => c.Activity == Activity.Fighting)} fighting  ·  " +
            $"{shortFood} hungry or undersupplied\n{orders}" + (companies == "" ? "" : $"\n{companies}");
    }

    private static string OrderSummary(IEnumerable<Citizen> members) =>
        string.Join("    ", members.GroupBy(c => c.Unit == null ? c.Activity.ToString() :
            c.Tactics?.Action.ToString() ?? c.Order.ToString())
            .OrderByDescending(g => g.Count()).Take(4).Select(g => $"{g.Key} {g.Count()}"));

    internal void ShowGroupManager(int slot = 0, int companyId = 0)
    {
        if (Spectating || !_playing) return;
        if (slot == 0) slot = Math.Max(1, Sim.FreeGroup(0));
        var body = CampaignPanel("Control groups", 354, 266);
        var tabs = Ui.Row(body, 4);
        for (int i = 1; i <= 9; i++)
        {
            int index = i;
            var tab = MenuButton(tabs, i.ToString(), () => ShowGroupManager(index, companyId), i == slot);
            tab.CustomMinimumSize = new(34, 28);
            tab.TooltipText = GroupTitle(i) + " · " + GroupHint(i);
        }
        Ui.Space(tabs);
        MenuButton(tabs, "Views", () => ShowViews());
        MenuButton(tabs, "Resume", CloseOverlay);
        var rows = AdministrationRows(body);
        var info = Sim.GroupInfo(0, slot);
        var ids = Sim.GroupMembers(0, slot);
        var selected = Selection.ToArray();
        var overview = Ui.Text(rows, DescribeGroup(slot, ids), 15, Ui.Paper);
        overview.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        var footer = Ui.Text(body, "", 13, Ui.Gold);
        footer.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        void Edit(bool success, string error = "No eligible selected units.")
        {
            if (!success) { footer.Text = error; return; }
            _lastGroup = 0;
            RefreshNavigation();
            _hud?.Log($"Group {slot} · {Sim.GroupMembers(0, slot).Count} available.");
            ShowGroupManager(slot);
        }
        var edits = Ui.Row(rows, 6);
        var change = MenuButton(edits, "Replace", () => Edit(Sim.AssignGroup(0, slot, selected, false)));
        change.Disabled = selected.Length == 0;
        change.TooltipText = "Replace the membership rule with the current selection as a static group";
        MenuButton(edits, "Add", () => Edit(Sim.AssignGroup(0, slot, selected, true))).Disabled = selected.Length == 0;
        MenuButton(edits, "Remove", () => Edit(Sim.RemoveFromGroup(0, slot, selected), "These units are outside this group."))
            .Disabled = selected.Length == 0;
        MenuButton(edits, "Clear", () => Edit(Sim.ClearGroup(0, slot), "Slot already empty."));
        Ui.Space(edits);
        MenuButton(edits, "Locate", () => { CloseOverlay(); ChooseUnits(ids, locate: true); }).Disabled = ids.Count == 0;
        MenuButton(edits, "Select", () => { CloseOverlay(); ChooseUnits(ids); }, true).Disabled = ids.Count == 0;
        var identity = Ui.Row(rows);
        var name = new LineEdit { MaxLength = 32, Text = info?.Name ?? "", PlaceholderText = "Custom name",
            SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        identity.AddChild(name);
        var symbol = new LineEdit { MaxLength = 2, Text = info?.Symbol ?? "", PlaceholderText = "Icon",
            TooltipText = "One or two letters or symbols, such as ◆ or RG", CustomMinimumSize = new(65, 0) };
        identity.AddChild(symbol);
        var tint = new ColorPickerButton { EditAlpha = false, Color = info is { Tint.Length: 6 } ? new(info.Tint) : Ui.Paper,
            CustomMinimumSize = new(65, 28), TooltipText = "Group colour. Warnings take precedence." };
        identity.AddChild(tint);
        MenuButton(identity, "Apply style", () => Edit(Sim.DecorateGroup(0, slot, name.Text, symbol.Text,
            tint.Color == Ui.Paper ? "" : tint.Color.ToHtml(false)), "Enter a valid name and icon."));
        var sourceRow = Ui.Row(rows);
        var source = new OptionButton { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, FitToLongestItem = false };
        sourceRow.AddChild(source);
        var choices = new List<(GroupSource Rule, int Company, UnitKind Type)>();
        void Choice(string label, GroupSource rule, int company = 0, UnitKind kind = default)
        {
            source.AddItem(label);
            choices.Add((rule, company, kind));
            if (companyId != 0 ? companyId == company :
                (info?.Source ?? GroupSource.Static) == rule && (company == 0 || company == info?.Company) &&
                (rule != GroupSource.UnitType || kind == info?.Type)) source.Select(choices.Count - 1);
        }
        Choice("Static · freeze current members", GroupSource.Static);
        foreach (var force in Sim.State.Companies.Values.Where(c => c.Nation == 0 && !c.Archived))
            Choice($"Company · {force.Name}", GroupSource.Company, force.Id);
        foreach (var kind in new[] { GroupSource.Military, GroupSource.Workers, GroupSource.Independent, GroupSource.Carriers, GroupSource.Builders })
            Choice($"Role · {kind}", kind);
        foreach (var kind in Sim.Rules.Units.Keys) Choice($"Type · {Simulation.UnitName(kind)}", GroupSource.UnitType, kind: kind);
        MenuButton(sourceRow, "Replace rule", () =>
        {
            var rule = choices[source.Selected];
            Edit(Sim.SetGroupSource(0, slot, rule.Rule, rule.Company, rule.Type), "No current members to freeze.");
        }).TooltipText = "Replace this group's members and membership edits with the chosen rule";
        var mergeRow = Ui.Row(rows);
        var merge = new OptionButton { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, FitToLongestItem = false };
        mergeRow.AddChild(merge);
        for (int i = 1; i <= 9; i++)
            if (i != slot) merge.AddItem($"From {i} · {GroupTitle(i)}", i);
        MenuButton(mergeRow, "Merge members", () => Edit(Sim.AssignGroup(0, slot,
            Sim.GroupMembers(0, merge.GetSelectedId()), true), "No available members to merge."))
            .TooltipText = "Add the other group's current members here. The source group stays intact.";
        var automatic = new CheckBox { Text = "Link newly formed companies to unused slots", ButtonPressed = Sim.State.Nations[0].Chart?.LinkNewCompanies == true };
        rows.AddChild(automatic);
        automatic.Toggled += on => (Sim.State.Nations[0].Chart ??= new()).LinkNewCompanies = on;
        footer.Text = $"Current selection · {selected.Length}   |   {GroupHint(slot)}";
        if (ids.Count == 0) return;
        Ui.Text(rows, "MEMBERS   ·   Select an individual or remove them from this group", 13, Ui.Gold);
        var page = Ui.Column(rows);
        void Inspect(int offset)
        {
            Ui.Clear(page);
            var nav = Ui.Row(page);
            MenuButton(nav, "Previous", () => Inspect(offset - 12)).Disabled = offset == 0;
            Ui.Text(nav, $"{offset + 1}–{Math.Min(offset + 12, ids.Count)} of {ids.Count}", 13);
            MenuButton(nav, "Next", () => Inspect(offset + 12)).Disabled = offset + 12 >= ids.Count;
            foreach (var member in ids.Skip(offset).Take(12))
            {
                var person = Sim.State.Citizens[member];
                var row = Ui.Row(page);
                var label = Ui.Text(row, $"{person.PersonalName} · {Simulation.UnitRole(person)} · {Sim.HealthRatio(person):P0} · {person.Activity}", 14);
                label.ClipText = true;
                label.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                MenuButton(row, "Select", () => { CloseOverlay(); ChooseUnits([member], locate: true); });
                MenuButton(row, "Remove", () => Edit(Sim.RemoveFromGroup(0, slot, [member])));
            }
        }
        Inspect(0);
    }
}
