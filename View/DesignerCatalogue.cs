using Godot;
using Sovereign.Core;
using System.Text.Json;

namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    private sealed class Bookmarks
    {
        public List<int> Favourites { get; set; } = [];
        public List<int> Recent { get; set; } = [];
        public bool Cards { get; set; } = true;
    }

    private string? _bookmarkPath;
    private Bookmarks _marks = new();
    private readonly Dictionary<int, string[]> _styles = [];
    private readonly Dictionary<NationTrait, string> _traitText = [];
    private readonly Dictionary<NationTrait, string> _traitIndex = [];
    private readonly Dictionary<NationTrait, List<TraitSynergy>> _links = [];
    private string[] _categories = [];
    private static readonly string[] Difficulties = ["Beginner", "Accessible", "Intermediate", "Advanced", "Expert", "Experimental"];
    private static readonly string[] Themes = ["Historical", "Modern", "Fantasy", "Science fiction", "Absurd", "Experimental"];
    private static readonly string[] PlayStyles = ["Beginner friendly", "Economic", "Military", "Diplomatic", "Cultural",
        "Scientific", "Expansionist", "Tall", "Defensive", "Maritime", "Agricultural", "Industrial", "Character-focused",
        "High risk", "High complexity", "Low micromanagement"];

    private void LoadBookmarks(string path)
    {
        _bookmarkPath = path + ".browser.json";
        if (!File.Exists(_bookmarkPath)) return;
        try
        {
            var saved = JsonSerializer.Deserialize<Bookmarks>(File.ReadAllText(_bookmarkPath));
            if (saved is not { Favourites: not null, Recent: not null }) throw new JsonException();
            _marks = saved;
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            // Never replace a player's damaged or unreadable preferences.
            _bookmarkPath = null;
        }
    }

    private void SaveBookmarks()
    {
        try
        {
            if (_bookmarkPath != null)
            {
                LocalJson.Write(_bookmarkPath, JsonSerializer.Serialize(_marks));
                return;
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        Notice("Browser choices are available for this session only. Could not save preferences.", true);
    }

    private void ApplyGovernment(Government id)
    {
        Notice("");
        if (id != Draft.Government)
        {
            var traits = Draft.Traits.Where(t => Draft.UnrestrictedTraits ||
                _catalog.Traits[t].ExclusiveTo is not Government owner || owner == id).ToArray();
            bool changed = traits.Length < Draft.Traits.Length;
            Edit(Draft with { Government = id, Traits = traits });
            if (changed) Notice("Previous government signatures removed.");
        }
        _marks.Recent.Remove((int)id);
        _marks.Recent.Insert(0, (int)id);
        if (_marks.Recent.Count > 24) _marks.Recent.RemoveRange(24, _marks.Recent.Count - 24);
        SaveBookmarks();
    }

    private void PrepareCatalogue()
    {
        _categories = _catalog.Governments.Values.OrderBy(g => g.CatalogueNumber).Select(g => g.Category).Distinct().ToArray();
        foreach (var pair in _catalog.Traits)
        {
            var t = pair.Value;
            var detail = NationText.Summary(t);
            if (t.Conditional is { } conditional)
                detail = string.Join(" · ", new[] { detail, ConditionalText(conditional) }.Where(s => s.Length > 0));
            _traitText[pair.Key] = detail;
            _traitIndex[pair.Key] = $"{t.Name} {t.Category} {t.Description} {detail} {TraitOrigin(pair.Key)}";
        }
        foreach (var link in _catalog.Synergies)
        {
            AddLink(link.First, link);
            AddLink(link.Second, link);
        }
        void AddLink(NationTrait id, TraitSynergy link)
        {
            if (!_links.TryGetValue(id, out var links)) _links.Add(id, links = []);
            links.Add(link);
            _traitIndex[id] += " " + link.Name;
        }
        foreach (var g in _catalog.Governments.Values)
            _styles[g.CatalogueNumber] = Classify(g).Distinct().ToArray();
    }

    private int CategoryOf(GovernmentRule g) => Array.IndexOf(_categories, g.Category) + 1;

    private string Complexity(GovernmentRule g)
    {
        return CategoryOf(g) == 35 ? Difficulties[5] : Difficulties[Math.Clamp(g.Complexity - 1, 0, 4)];
    }

    private IEnumerable<string> Classify(GovernmentRule g)
    {
        int category = CategoryOf(g);
        string text = $"{g.Name} {g.Mechanic} {g.Description}".ToLowerInvariant();
        bool Has(params string[] words) => words.Any(text.Contains);
        bool Bonus(params NationEffect[] effects) => effects.Any(e => g.Effects.GetValueOrDefault(e) > 0);
        string level = Complexity(g);
        yield return level;
        if (level is "Beginner" or "Accessible") yield return "Beginner friendly";
        if (level is "Advanced" or "Expert" or "Experimental") yield return "High complexity";
        if (category is 9 or 10 or 21 || g.Focus == AiFocus.Commerce || Bonus(NationEffect.Trade)) yield return "Economic";
        if (category == 8 || g.Focus == AiFocus.Military || Bonus(NationEffect.Damage, NationEffect.Training)) yield return "Military";
        if (Has("treat", "alliance", "diplom", "negotiat", "embass", "envoy")) yield return "Diplomatic";
        if (category is 7 or 19 or 20 || Has("ritual", "artis", "ceremon", "festival")) yield return "Cultural";
        if (category is 11 or 12 or 13 || Bonus(NationEffect.Research)) yield return "Scientific";
        if (g.Focus == AiFocus.Frontier || Bonus(NationEffect.Influence) || Has("conque", "territor", "coloni")) yield return "Expansionist";
        if (Bonus(NationEffect.Storage, NationEffect.Housebuilding) || Has("district", "density", "city")) yield return "Tall";
        if (Bonus(NationEffect.Fortification, NationEffect.TowerDamage) || Has("defen", "guard", "fortif")) yield return "Defensive";
        if (category == 25 || Bonus(NationEffect.Sailing, NationEffect.Shipbuilding) || Has("naval", "fleet", "coast")) yield return "Maritime";
        if (category == 14 || Bonus(NationEffect.Harvest, NationEffect.FarmBuilding) || Has("farm", "crop", "herd")) yield return "Agricultural";
        if (category is 15 or 16 || Bonus(NationEffect.Industry) || Has("factory", "manufactur")) yield return "Industrial";
        if (category is 1 or 32 || Has("dynast", "heir ", "personal")) yield return "Character-focused";
        if (category is 22 or 23 or 27 or 29 || Has("crisis", "rebell", "collapse", "dispute", "risk")) yield return "High risk";
        if (g.TermDays == 0 && level is "Beginner" or "Accessible" or "Intermediate") yield return "Low micromanagement";
        if (category <= 8 || category is 24 or 25 or 27) { yield return "Historical"; yield return "Realistic"; }
        else if (category == 30) { yield return "Fantasy"; yield return "Fictional"; }
        else if (category == 31) { yield return "Science fiction"; yield return "Fictional"; }
        else if (category == 35) { yield return "Absurd"; yield return "Experimental"; yield return "Fictional"; }
        else { yield return "Modern"; yield return category is 28 or 29 or 32 ? "Fictional" : "Realistic"; }
    }

    private static Button DeskButton(Node parent, string label, Action? action = null)
    {
        var button = new Button { Text = label };
        parent.AddChild(button);
        if (action != null) button.Pressed += action;
        button.FocusMode = Control.FocusModeEnum.All;
        return button;
    }

    private static VBoxContainer DeskScroll(Node parent, out ScrollContainer scroll)
    {
        scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            SizeFlagsVertical = Control.SizeFlags.ExpandFill, FollowFocus = true };
        parent.AddChild(scroll);
        var body = Ui.Column(scroll, 6);
        body.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        return body;
    }

    private ConfirmationDialog Desk(string id, string title, string ok, out VBoxContainer body)
    {
        var dialog = new ConfirmationDialog { Name = id, Title = title, Exclusive = true,
            OkButtonText = ok, MinSize = new Vector2I(1060, 646), Theme = Ui.Theme() };
        _host.AddChild(dialog);
        body = Ui.Column(dialog, 8);
        body.CustomMinimumSize = new Vector2(1024, 560);
        dialog.Canceled += dialog.QueueFree;
        return dialog;
    }

    private static OptionButton Filter(Node row, string title, IEnumerable<string> names, int width)
    {
        var picker = Picker(row, [title, ..names]);
        picker.TooltipText = title;
        picker.CustomMinimumSize = new Vector2(width, 0);
        picker.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        picker.GetPopup().MaxSize = new Vector2I(440, 370);
        picker.Select(0);
        return picker;
    }

    private static string Emblem(GovernmentRule rule) => rule.Group switch
    {
        GovernmentGroup.Food => "Food", GovernmentGroup.Industry => "Iron",
        GovernmentGroup.Military or GovernmentGroup.Competitive => "shield",
        GovernmentGroup.Science or GovernmentGroup.Faith => "book",
        GovernmentGroup.Business => "Gold", GovernmentGroup.Frontier or GovernmentGroup.Maritime => "compass",
        GovernmentGroup.Civic or GovernmentGroup.Arts => "scroll", _ => "crown"
    };
}
