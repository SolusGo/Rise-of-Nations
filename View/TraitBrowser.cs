using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    private string TraitOrigin(NationTrait id) => _catalog.Traits[id].ExclusiveTo is Government owner
        ? $"{_catalog.Governments[owner].Name} signature" : "Shared tradition";

    internal static string SynergyText(TraitSynergy link) =>
        $"{link.Name} · {link.Amount.ToString(link.Effect == NationEffect.Happiness ? "+0.#;-0.#" : "+0.#%;-0.#%")} {NationText.EffectName(link.Effect)} · Programme goal · {SeatPlatform.Requirement(SeatPlatform.Challenge(link))}";

    internal static string ConditionalText(ConditionalBenefit effect) =>
        $"{effect.When} · {effect.Amount.ToString(effect.Effect == NationEffect.Happiness ? "+0.#;-0.#" : "+0.#%;-0.#%")} {NationText.EffectName(effect.Effect)}";

    internal static string? InactiveBenefit(NationCatalog catalog,TraitRule trait,Government selected)
    {
        if (trait.ExclusiveTo is not Government owner || owner == selected) return null;
        bool milestone = trait.Conditional?.RequiresInstitution == true;
        if (!milestone && trait.DiscountAction == null) return null;
        string part = milestone ? (trait.DiscountAction != null ? "Decision discount and milestone" : "Milestone")
            : "Decision discount";
        return $"{part} inactive · Requires {catalog.Governments[owner].Name}. Base effects still apply.";
    }

    private string? TraitProblem(IReadOnlyCollection<NationTrait> selected, NationTrait id, bool unrestricted)
    {
        if (selected.Contains(id)) return null;
        if (!unrestricted && _catalog.Traits[id].ExclusiveTo is Government owner && owner != Draft.Government)
            return "Enable unrestricted selection for this signature.";
        foreach (var current in selected)
            if (!_catalog.Compatible(current, id)) return $"Conflicts with {_catalog.Traits[current].Name}.";
        return selected.Count >= NationProfile.TraitLimit ? "Remove a trait to make room." : null;
    }

    private NationTrait[] CompatibleSet(IEnumerable<NationTrait> candidates, int count)
    {
        var chosen = new List<NationTrait>(count);
        foreach (var id in candidates)
        {
            if (!chosen.All(other => _catalog.Compatible(other, id))) continue;
            chosen.Add(id);
            if (chosen.Count == count) break;
        }
        return chosen.ToArray();
    }

    private static string TraitSymbol(TraitRule t) => t.Effects.Keys.FirstOrDefault() switch
    {
        NationEffect.Food or NationEffect.FarmBuilding or NationEffect.Foraging or NationEffect.Harvest => "Food",
        NationEffect.Storage or NationEffect.Trade or NationEffect.Upkeep => "Gold",
        NationEffect.Damage or NationEffect.Infantry or NationEffect.Siege or NationEffect.Training => "shield",
        NationEffect.IronMining or NationEffect.Industry => "Iron",
        NationEffect.Research => "book",
        NationEffect.Sailing or NationEffect.Scouting or NationEffect.March => "compass",
        _ => "scroll"
    };

    internal void BrowseTraits()
    {
        var dialog = Desk("TraitBrowser", "National traits · Select up to four", "Apply traits", out var body);
        var rule = _catalog.Governments[Draft.Government];
        var selected = Draft.Traits.ToList();
        var filters = Ui.Row(body);
        var search = Entry(filters, 90, "Name, effect, signature or synergy");
        search.Name = "TraitSearch";
        search.TooltipText = "Search names, effects and synergies, or enter # followed by the exact trait number. Page Up and Page Down browse results.";
        search.ClearButtonEnabled = true;
        var category = Filter(filters, "All categories", _catalog.Traits.Values.Select(t => t.Category)
            .Where(c => c.Length != 0).Distinct().Order(), 145);
        var kind = Filter(filters, "All traits", ["Signatures", "Shared", "Compatible", "Synergies", "With drawbacks", "Selected"], 115);
        var open = new CheckButton { Text = "Unrestricted", ButtonPressed = Draft.UnrestrictedTraits,
            TooltipText = "Allow signatures from other governments. Only your own signatures earn the government pair bonus." };
        open.Name = "UnrestrictedTraits";
        filters.AddChild(open);
        var tools = Ui.Row(body);
        var columns = Ui.Row(body, 12);
        columns.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        var left = NationText.Section(columns, 406);
        var right = NationText.Section(columns, 500);
        var nav = Ui.Row(left);
        var roster = DeskScroll(left, out var scroll);
        roster.Name="TraitResults";
        var slots = Ui.Column(right, 4);
        var actions = Ui.Row(right);
        var note = NationText.Paragraph(right, "", 13, Ui.Gold);
        var details = DeskScroll(right, out var detailScroll);
        var chosen = selected.Count > 0 ? selected[0] : _catalog.AvailableTraits(Draft.Government, open.ButtonPressed).First();
        NationTrait? compare = null;
        NationTrait[] matches = [], available = [];
        var rows = new Dictionary<NationTrait, Button>();
        string query = "", filterCategory = "";
        int filterKind = 0;
        const int size = 15;
        int page = 0;
        var prev = DeskButton(nav, "‹ Previous");
        var count = Ui.Text(nav, "", 13, Ui.Muted);
        Ui.Space(nav);
        var next = DeskButton(nav, "Next ›");
        next.Name="NextTraitPage";
        prev.Name="PreviousTraitPage";
        var toggle = DeskButton(actions, "Add trait");
        toggle.Name = "ToggleTrait";
        var pin = DeskButton(actions, "Compare");
        search.GuiInput+=input=>
        {
            if(input is not InputEventKey {Pressed:true} key || key.Keycode is not (Key.Pageup or Key.Pagedown))return;
            search.AcceptEvent();
            ShowPage(page+(key.Keycode==Key.Pageup?-1:1));
        };
        prev.Pressed += () => ShowPage(page - 1);
        next.Pressed += () => ShowPage(page + 1);
        toggle.Pressed += () => Toggle(chosen);
        pin.Pressed += () =>
        {
            compare = compare == null ? chosen : null;
            Preview(chosen);
        };
        DeskButton(actions, "Clear four slots", () => { selected.Clear(); Rebuild(); });
        DeskButton(tools, "Recommended set", () => Fill(false));
        DeskButton(tools, "Random compatible set", () => Fill(true));
        NationText.Paragraph(tools, "Two signatures earn the bonus. Save the nation as a preset to keep your combination.", 13)
            .SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;

        void Fill(bool random)
        {
            var pool = _catalog.AvailableTraits(Draft.Government, open.ButtonPressed).ToArray();
            IEnumerable<NationTrait> source;
            if (random) source = pool.OrderBy(_ => Random.Shared.Next());
            else
            {
                var pair = CompatibleSet(rule.SignatureTraits, 2);
                var related = _catalog.Synergies.Where(s => pair.Contains(s.First) || pair.Contains(s.Second))
                    .SelectMany(s => new[] { s.First, s.Second }).Where(pool.Contains);
                source = pair.Concat(related).Concat(rule.Traits.Where(t => !_catalog.Traits[t].ExclusiveTo.HasValue))
                    .Concat(pool).Distinct();
            }
            selected = CompatibleSet(source, NationProfile.TraitLimit).ToList();
            if (selected.Count > 0) chosen = selected[0];
            search.Text = "";
            category.Select(0);
            kind.Select(0);
            Rebuild();
        }
        void Toggle(NationTrait id)
        {
            if (!selected.Remove(id))
            {
                if (TraitProblem(selected, id, open.ButtonPressed) is string reason) { note.Text = reason; return; }
                selected.Add(id);
            }
            chosen = id;
            Rebuild(false);
        }
        bool Match(NationTrait id)
        {
            var t = _catalog.Traits[id];
            if (filterCategory.Length > 0 && filterCategory != t.Category ||
                (query.StartsWith('#') ? !int.TryParse(query.AsSpan(1),out int number) || number!=(int)id :
                    !_traitIndex[id].Contains(query, StringComparison.OrdinalIgnoreCase))) return false;
            return filterKind switch
            {
                1 => t.ExclusiveTo.HasValue, 2 => !t.ExclusiveTo.HasValue,
                3 => !selected.Contains(id) && selected.All(current => _catalog.Compatible(current, id)),
                4 => _links.ContainsKey(id) && (selected.Count == 0 || selected.Any(s => _catalog.Pairing(id, s) != null)),
                5 => NationText.Effects(t).Any(e => !e.Benefit), 6 => selected.Contains(id), _ => true
            };
        }
        void Rebuild(bool first = true)
        {
            int offset = scroll.ScrollVertical;
            query = search.Text.Trim();
            filterCategory = category.Selected == 0 ? "" : category.Text;
            filterKind = kind.Selected;
            available = _catalog.AvailableTraits(Draft.Government, open.ButtonPressed).Union(selected).ToArray();
            matches = available.Where(Match).ToArray();
            Ui.Clear(slots);
            var policy = new NationPolicy(_catalog, Draft with { Traits = selected.ToArray(), UnrestrictedTraits = open.ButtonPressed });
            NationText.Paragraph(slots, $"{selected.Count} / {NationProfile.TraitLimit} selected" +
                (policy.SignaturePair ? $"   ·   Pair active   {NationText.Pair(rule)}" : ""), 14, Ui.Gold);
            for (int i = 0; i < NationProfile.TraitLimit; i++)
            {
                if (i >= selected.Count) { Ui.Text(slots, $"{i + 1}    Empty slot", 13, Ui.Muted); continue; }
                var id = selected[i];
                var button = DeskButton(slots, $"{i+1}    {_catalog.Traits[id].Name}   ·   Remove", () => Toggle(id));
                button.TooltipText = $"{TraitOrigin(id)}\n{_traitText[id]}";
                button.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            }
            foreach (var active in policy.ActiveSynergies)
                NationText.Paragraph(slots, "Active   " + SynergyText(active), 13, Ui.Green);
            ShowPage(first ? 0 : page);
            if (!first && offset > 0) scroll.SetDeferred(ScrollContainer.PropertyName.ScrollVertical, offset);
        }
        void ShowPage(int number)
        {
            int pages = Math.Max(1, (matches.Length + size - 1) / size);
            page = Math.Clamp(number, 0, pages - 1);
            prev.Disabled = page == 0;
            next.Disabled = page == pages - 1;
            count.Text = $"{matches.Length} results   ·   {page+1} / {pages}";
            Ui.Clear(roster);
            rows.Clear();
            scroll.ScrollVertical = 0;
            foreach (var id in matches.Skip(page * size).Take(size))
            {
                var trait = _catalog.Traits[id];
                var row = Result(roster, trait.Name, Heraldry.Icon(TraitSymbol(trait), 20), () => Preview(id));
                row.Name="Trait_"+(int)id;
                row.TooltipText = $"#{(int)id}   ·   {TraitOrigin(id)} · {trait.Category}\n{_traitText[id]}";
                if (selected.Contains(id)) row.AddThemeColorOverride("font_color", Ui.Green);
                rows[id] = row;
            }
            if (rows.Count != 0) Preview(rows.ContainsKey(chosen) ? chosen : rows.Keys.First());
            else
            {
                Ui.Clear(details);
                note.Text = "No matches. Change your filters.";
                pin.Disabled = toggle.Disabled = true;
            }
        }
        void Preview(NationTrait id)
        {
            chosen = id;
            foreach (var row in rows) row.Value.SetPressedNoSignal(row.Key == chosen);
            var problem = TraitProblem(selected, id, open.ButtonPressed);
            note.Text = problem ?? (selected.Contains(id) ? "Selected" : "Compatible with this set");
            toggle.Disabled = problem != null;
            toggle.Text = selected.Contains(id) ? "Remove trait" : "Add trait";
            pin.Disabled = false;
            pin.Text = compare == null ? "Compare" : "Stop comparing";
            Ui.Clear(details);
            detailScroll.ScrollVertical = 0;
            if (compare is NationTrait other && other != id)
            {
                var pair = Ui.Row(details, 12);
                foreach (var t in new[] { other, id })
                {
                    var side = Ui.Column(pair, 5);
                    side.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                    Describe(side, t);
                }
            }
            else
            {
                if (compare != null) NationText.Paragraph(details, "Choose a second trait to compare.", 14, Ui.Green);
                Describe(details, id);
            }
        }
        void Describe(Node parent, NationTrait id)
        {
            var t = _catalog.Traits[id];
            NationText.Paragraph(parent, t.Name, 18, Ui.Gold);
            NationText.Paragraph(parent, $"#{(int)id}   ·   {TraitOrigin(id)} · {t.Category}", 13);
            NationText.Paragraph(parent, t.Description, 14, Ui.Paper);
            if (InactiveBenefit(_catalog,t,Draft.Government) is {} unavailable)
                NationText.Paragraph(parent, unavailable, 14, Ui.Red);
            if (t.Conditional is { } conditional)
                NationText.Paragraph(parent, "Conditional   " + ConditionalText(conditional), 14, Ui.Gold);
            foreach (var effect in NationText.Effects(t))
                NationText.Paragraph(parent, $"{effect.Value} {effect.Name}", 14, effect.Benefit ? Ui.Green : Ui.Red);
            foreach (var other in available.Where(other => other != id && !_catalog.Compatible(other, id)))
                NationText.Paragraph(parent, $"Conflicts with {_catalog.Traits[other].Name}", 13, Ui.Red);
            if (_links.TryGetValue(id, out var links))
                foreach (var link in links)
                {
                    var partner = link.First == id ? link.Second : link.First;
                    if (!available.Contains(partner)) continue;
                    NationText.Paragraph(parent, $"With {_catalog.Traits[partner].Name}   ·   {SynergyText(link)}", 13,
                        selected.Contains(partner) ? Ui.Green : Ui.Gold);
                }
        }
        open.Toggled += value =>
        {
            if (!value && selected.Any(t => _catalog.Traits[t].ExclusiveTo is Government owner && owner != Draft.Government))
            {
                open.SetPressedNoSignal(true);
                note.Text = "Remove other government signatures before restricting the catalogue.";
                return;
            }
            Rebuild();
        };
        search.TextChanged += _ => Rebuild();
        search.TextSubmitted += _ =>
        {
            if(matches.Length==0)return;
            if(page!=0)ShowPage(0);
            rows[matches[0]].GrabFocus();
        };
        category.ItemSelected += _ => Rebuild();
        kind.ItemSelected += _ => Rebuild();
        dialog.Confirmed += () =>
        {
            Edit(Draft with { Traits = selected.ToArray(), UnrestrictedTraits = open.ButtonPressed });
            dialog.QueueFree();
        };
        Rebuild();
        dialog.PopupCentered();
        search.GrabFocus();
    }
}
