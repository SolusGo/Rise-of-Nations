using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal sealed class NationDesigner
{
    private readonly NationCatalog _catalog;
    private readonly NationProfile[] _drafts;
    private readonly Texture2D[] _textures;
    private readonly Guid?[] _boundPresets = new Guid?[Territory.NationCount];
    private readonly Button[] _seats = new Button[Territory.NationCount];
    private readonly Dictionary<NationTrait, Button> _traitButtons = [];
    private readonly LineEdit _name, _motto;
    private readonly OptionButton _style, _government, _presetSelect;
    private readonly ColorPickerButton _color, _accent;
    private readonly TextureRect _preview;
    private readonly Button _use, _save, _saveNew, _remove, _removeFlag;
    private readonly Label _notice, _governmentInfo, _traitsHeading;
    private readonly Label _succession;
    private readonly VBoxContainer _effects;
    private readonly FileDialog _files;
    private readonly ConfirmationDialog _confirm;
    private NationPresets? _library;
    private NationPreset? _pendingDelete;
    private int _seat;
    private bool _updating;
    internal LineEdit Seed { get; }
    private NationProfile Draft => _drafts[_seat];
    private static readonly Government[] Governments = Enum.GetValues<Government>();
    private static readonly FlagStyle[] FlagStyles = Enum.GetValues<FlagStyle>();

    public NationDesigner(Control overlay, NationCatalog catalog, string presetPath, int seed,
        Action<string, IReadOnlyList<NationProfile>> start, Action back)
    {
        _catalog = catalog;
        _drafts = catalog.Defaults.ToArray();
        _textures = _drafts.Select(NationFlags.Texture).Cast<Texture2D>().ToArray();
        var panel = Ui.Card(overlay, 0.5f, 0.5f, 0.5f, 0.5f, -645, -365, 645, 365);
        panel.AddThemeStyleboxOverride("panel", Ui.Style(new Color("#152127fa"), Ui.Gold.Darkened(0.38f), 1, 23, 18));
        var body = Ui.Column(panel, 12);
        var header = Ui.Row(body, 10);
        Ui.Text(header, "Nation designer", 36, Ui.Gold, true);
        Ui.Space(header);
        Ui.Text(header, "World seed", 14, Ui.Muted);
        Seed = Entry(header, 42, "Enter an integer or text seed");
        Seed.SizeFlagsHorizontal = Control.SizeFlags.Fill;
        Seed.CustomMinimumSize = new Vector2(160, 0);
        Seed.Text = seed.ToString();
        Ui.Button(header, "Randomize", () => Seed.Text = Random.Shared.Next(int.MinValue, int.MaxValue).ToString());
        Ui.Button(header, "Shuffle presets", () => Randomize(false));
        Ui.Button(header, "Generate nations", () => Randomize(true));

        var seatRow = Ui.Row(body, 8);
        for (int i = 0; i < _seats.Length; i++)
        {
            int seat = i;
            var button = Ui.Button(seatRow, "", () => Select(seat));
            button.CustomMinimumSize = new Vector2(0, 43);
            button.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            button.ToggleMode = true;
            button.ExpandIcon = true;
            button.AddThemeConstantOverride("icon_max_width", 28);
            button.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            _seats[i] = button;
        }

        var columns = Ui.Row(body, 11);
        columns.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        var identity = NationText.Section(columns, 342);
        Ui.Text(identity, "Identity", 22, Ui.Paper, true);
        var flagBacking = new PanelContainer { CustomMinimumSize = new Vector2(0, 150) };
        flagBacking.AddThemeStyleboxOverride("panel", Ui.Style(new Color("#10181e"), new Color("#5d5a48"), 1, 8, 8));
        identity.AddChild(flagBacking);
        _preview = NationFlags.Add(flagBacking, new Vector2(0, 132));
        var fileActions = Ui.Row(identity);
        Ui.Button(fileActions, "Import flag…", OpenFlag, "PNG, JPEG or WebP image");
        _removeFlag = Ui.Button(fileActions, "Use designed flag", () => Edit(Draft with { FlagPng = null }, true),
            "Remove the imported image and use the selected pattern");
        Ui.Text(identity, "Flag pattern", 12, Ui.Gold);
        _style = Picker(identity, FlagStyles.Select(s => s.ToString()));
        _style.ItemSelected += index =>
        {
            if (!_updating) Edit(Draft with { FlagStyle = FlagStyles[index] }, true);
        };
        Ui.Text(identity, "Nation name", 12, Ui.Gold);
        _name = Entry(identity, NationProfile.NameLimit, "Nation name");
        _name.TextChanged += value => { if (!_updating) Edit(Draft with { Name = value }); };
        Ui.Text(identity, "Motto", 12, Ui.Gold);
        _motto = Entry(identity, NationProfile.MottoLimit, "Optional");
        _motto.TextChanged += value => { if (!_updating) Edit(Draft with { Motto = value }); };
        var palette = Ui.Row(identity, 9);
        _color = ColorField(palette, "National colour", "Colours borders, troops and map markers. Also used on designed flags.");
        _accent = ColorField(palette, "Flag accent", "Secondary colour for the designed flag.");
        _color.ColorChanged += value => { if (!_updating) Edit(Draft with { Color = "#" + value.ToHtml(false) }, true); };
        _accent.ColorChanged += value => { if (!_updating) Edit(Draft with { Accent = "#" + value.ToHtml(false) }, true); };

        var rules = NationText.Section(columns, 412);
        Ui.Text(rules, "Government", 22, Ui.Paper, true);
        _government = Picker(rules, Governments.Select(g => catalog.Governments[g].Name));
        _government.Name = "GovernmentPicker";
        _government.ItemSelected += index =>
        {
            if (_updating) return;
            var government = Governments[index];
            Edit(Draft with { Government = government, Traits = Draft.Traits.Where(
                _catalog.Governments[government].Traits.Contains).ToArray() });
        };
        _governmentInfo = NationText.Paragraph(rules, "");
        _governmentInfo.CustomMinimumSize = new Vector2(0, 56);
        _succession = NationText.Paragraph(rules, "", 13, Ui.Gold);
        _traitsHeading = Ui.Text(rules, "", 20, Ui.Paper, true);
        var traitGrid = new GridContainer { Columns = 2 };
        traitGrid.AddThemeConstantOverride("h_separation", 6);
        traitGrid.AddThemeConstantOverride("v_separation", 6);
        rules.AddChild(traitGrid);
        foreach (var (id, rule) in catalog.Traits)
        {
            string ruleText = rule.Description + "\n" + string.Join("   ", NationText.Effects(
                new NationPolicy(catalog, new NationProfile { Government = Government.Charter, Traits = [id] }))
                .Select(effect => $"{effect.Value} {effect.Name.ToLowerInvariant()}"));
            var button = Ui.Button(traitGrid, rule.Name, () => ToggleTrait(id), ruleText);
            button.ToggleMode = true;
            button.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            _traitButtons.Add(id, button);
        }
        NationText.Paragraph(rules, "Choose up to two traits. Hover over a trait to see its trade-offs.", 13);

        var library = NationText.Section(columns, 306);
        Ui.Text(library, "Campaign effects", 22, Ui.Paper, true);
        _effects = Ui.Column(library, 3);
        _effects.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        library.AddChild(new HSeparator());
        Ui.Text(library, "Saved nations", 22, Ui.Paper, true);
        _presetSelect = Picker(library, []);
        _presetSelect.Name = "NationPresetPicker";
        _presetSelect.ItemSelected += _ => SetPresetButtons();
        var presetActions = Ui.Row(library);
        _use = Ui.Button(presetActions, "Use", UsePreset, "Load this preset into the selected campaign slot");
        _remove = Ui.Button(presetActions, "Delete…", ConfirmRemove);
        var saveActions = Ui.Row(library);
        _save = Ui.Button(saveActions, "Save as preset", () => SavePreset(false),
            "Save the selected nation, including its flag, for future campaigns");
        _save.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _saveNew = Ui.Button(saveActions, "Save as new", () => SavePreset(true),
            "Give the draft a new nation name to save it without replacing the loaded preset");
        Ui.Button(library, "Restore slot defaults", Reset);

        var footer = Ui.Row(body, 10);
        Ui.Button(footer, "Back", back);
        _notice = NationText.Paragraph(footer, "", 14);
        _notice.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _notice.CustomMinimumSize = new Vector2(0, 36);
        Ui.Button(footer, "Start campaign", () =>
        {
            try
            {
                start(Seed.Text, _drafts.Select(profile => profile.Clean(_catalog)).ToArray());
            }
            catch (InvalidDataException ex)
            {
                Notice(ex.Message, true);
            }
        }, primary: true);

        _files = new FileDialog
        {
            Title = "Import a nation flag", Access = FileDialog.AccessEnum.Filesystem,
            FileMode = FileDialog.FileModeEnum.OpenFile, UseNativeDialog = true,
            Filters = ["*.png,*.jpg,*.jpeg,*.webp ; Flag images"]
        };
        _files.FileSelected += ImportFlag;
        overlay.AddChild(_files);
        _confirm = new ConfirmationDialog { Title = "Delete saved nation" };
        _confirm.Confirmed += () =>
        {
            if (_pendingDelete is NationPreset preset) DeletePreset(preset);
            _pendingDelete = null;
        };
        overlay.AddChild(_confirm);

        try
        {
            _library = new NationPresets(presetPath, catalog);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or System.Text.Json.JsonException)
        {
            Notice($"Could not open saved nations. {ex.Message}", true);
        }
        Randomize(false);
    }

    private void Select(int seat, bool clearNotice = true)
    {
        _seat = seat;
        _updating = true;
        _name.Text = Draft.Name;
        _motto.Text = Draft.Motto;
        _color.Color = new Color(Draft.Color);
        _accent.Color = new Color(Draft.Accent);
        _style.Selected = Array.IndexOf(FlagStyles, Draft.FlagStyle);
        _government.Selected = Array.IndexOf(Governments, Draft.Government);
        _updating = false;
        if (clearNotice) Notice("");
        RefreshPresets(_boundPresets[_seat]);
        Refresh();
    }

    private void Edit(NationProfile profile, bool flagChanged = false)
    {
        _drafts[_seat] = profile;
        if (flagChanged)
            _textures[_seat] = NationFlags.Texture(profile);
        Refresh();
    }

    private void Refresh()
    {
        for (int i = 0; i < _seats.Length; i++)
        {
            string role = i == 0 ? "Your nation" : $"Rival {i}";
            _seats[i].Text = $"{role}  ·  {(_drafts[i].Name.Length == 0 ? "Unnamed" : _drafts[i].Name)}";
            _seats[i].Icon = _textures[i];
            _seats[i].SetPressedNoSignal(i == _seat);
        }
        _preview.Texture = _textures[_seat];
        _removeFlag.Disabled = Draft.FlagPng is null;
        _style.Disabled = Draft.FlagPng is not null;
        _accent.Disabled = Draft.FlagPng is not null;
        _traitsHeading.Text = $"National traits  ·  {Draft.Traits.Length}/{NationProfile.TraitLimit}";
        foreach (var (trait, button) in _traitButtons)
        {
            button.Visible = _catalog.Governments[Draft.Government].Traits.Contains(trait) || Draft.Traits.Contains(trait);
            button.SetPressedNoSignal(Draft.Traits.Contains(trait));
        }
        var policy = new NationPolicy(_catalog, Draft);
        _governmentInfo.Text = policy.Government.Description;
        _succession.Text = $"{policy.Government.LeaderTitle}\n{Simulation.SuccessionSummary(policy.Government)}";
        Ui.Clear(_effects);
        NationText.EffectList(_effects, policy);
        Ui.Text(_effects, $"Wage tax ceiling  {policy.Government.MaxTax:0%}", 14, Ui.Gold);
    }

    private void ToggleTrait(NationTrait trait)
    {
        var selected = Draft.Traits;
        if (selected.Contains(trait))
            Edit(Draft with { Traits = selected.Where(t => t != trait).ToArray() });
        else if (selected.Length < NationProfile.TraitLimit)
            Edit(Draft with { Traits = [..selected, trait] });
        else
        {
            _traitButtons[trait].SetPressedNoSignal(false);
            Notice("Remove a selected trait before adding another.", true);
            return;
        }
        Notice("");
    }

    private void OpenFlag() => _files.PopupCentered(new Vector2I(760, 540));

    internal void ImportFlag(string path)
    {
        try
        {
            Edit(Draft with { FlagPng = NationFlags.ReadFile(path) }, true);
            Notice($"Flag imported from {Path.GetFileName(path)}.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            Notice(ex.Message, true);
        }
    }

    private void Reset()
    {
        _drafts[_seat] = _catalog.Defaults[_seat];
        _textures[_seat] = NationFlags.Texture(Draft);
        _boundPresets[_seat] = null;
        Select(_seat);
    }

    private void Randomize(bool generate)
    {
        var available = _library?.Items.Select(preset => preset.Profile) ?? _catalog.Defaults;
        var profiles = generate ? RandomNations() : available.OrderBy(_ => Random.Shared.Next())
            .DistinctBy(profile => profile.Name, StringComparer.OrdinalIgnoreCase).Take(_drafts.Length).ToArray();
        for (int i = 0; i < _drafts.Length; i++)
        {
            _drafts[i] = profiles[i];
            _textures[i] = NationFlags.Texture(profiles[i]);
            _boundPresets[i] = null;
        }
        Select(_seat, false);
    }

    private NationProfile[] RandomNations()
    {
        string[] stems = ["Cinder", "Northglass", "Elden", "Harth", "Osprey", "Thorn", "Whitewater", "Amber", "Merrow", "Greyfell"];
        string[] realms = ["Reach", "Holds", "Coast", "Basin", "Haven", "Vale", "Isles", "Highlands", "March", "League"];
        string[] colors = ["#DBA75D", "#82B3CE", "#77B58D", "#D97A67", "#A795CB", "#BCBF65", "#E6B294", "#5CB4AA"];
        var selection = Governments.Where(g => g != Government.Charter).OrderBy(_ => Random.Shared.Next()).Take(_drafts.Length).ToArray();
        var palette = colors.OrderBy(_ => Random.Shared.Next()).Take(_drafts.Length).ToArray();
        var names = stems.OrderBy(_ => Random.Shared.Next()).Take(_drafts.Length).ToArray();
        return selection.Select((government, i) => new NationProfile
        {
            Name = $"{names[i]} {realms[Random.Shared.Next(realms.Length)]}", Government = government, Color = palette[i],
            FlagStyle = FlagStyles[Random.Shared.Next(FlagStyles.Length)],
            Traits = _catalog.Governments[government].Traits.OrderBy(_ => Random.Shared.Next()).Take(2).ToArray()
        }).ToArray();
    }

    private void SavePreset(bool saveNew)
    {
        if (_library is null) return;
        try
        {
            var profile = Draft.Clean(_catalog);
            Guid? overwrite = saveNew ? null : _boundPresets[_seat];
            _boundPresets[_seat] = _library.Save(overwrite, profile);
            RefreshPresets(_boundPresets[_seat]);
            Notice(overwrite.HasValue ? $"Updated {profile.Name}." : $"Saved {profile.Name} as a nation preset.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            Notice(ex.Message, true);
        }
    }

    private void UsePreset()
    {
        var preset = SelectedPreset();
        if (preset is null) return;
        _drafts[_seat] = preset.Profile;
        _textures[_seat] = NationFlags.Texture(Draft);
        _boundPresets[_seat] = preset.BuiltIn ? null : preset.Id;
        Select(_seat);
        Notice($"Loaded {preset.Profile.Name} into this slot.");
    }

    private void ConfirmRemove()
    {
        var preset = SelectedPreset();
        if (preset is null || preset.BuiltIn) return;
        _pendingDelete = preset;
        _confirm.DialogText = $"Delete the saved nation “{preset.Profile.Name}”?";
        _confirm.GetOkButton().Text = "Delete preset";
        _confirm.PopupCentered();
    }

    private void DeletePreset(NationPreset preset)
    {
        try
        {
            _library!.Remove(preset.Id);
            for (int i = 0; i < _boundPresets.Length; i++)
                if (_boundPresets[i] == preset.Id) _boundPresets[i] = null;
            RefreshPresets();
            Notice($"Deleted the {preset.Profile.Name} preset.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Notice(ex.Message, true);
        }
    }

    private void RefreshPresets(Guid? selected = null)
    {
        _presetSelect.Clear();
        if (_library is null || _library.Items.Count == 0)
        {
            _presetSelect.AddItem("No saved nations");
            _presetSelect.Disabled = true;
        }
        else
        {
            _presetSelect.Disabled = false;
            for (int i = 0; i < _library.Items.Count; i++)
            {
                var item = _library.Items[i];
                _presetSelect.AddItem(item.Profile.Name);
                if (item.Id == selected) _presetSelect.Selected = i;
            }
            if (_presetSelect.Selected < 0) _presetSelect.Selected = 0;
        }
        SetPresetButtons();
    }

    private NationPreset? SelectedPreset() => _library is not null && _presetSelect.Selected >= 0 &&
        _presetSelect.Selected < _library.Items.Count ? _library.Items[_presetSelect.Selected] : null;

    private void SetPresetButtons()
    {
        _use.Disabled = SelectedPreset() is null;
        _remove.Disabled = SelectedPreset() is null or { BuiltIn: true };
        _save.Disabled = _library is null;
        _saveNew.Visible = _boundPresets[_seat].HasValue;
        _save.Text = _boundPresets[_seat].HasValue ? "Update loaded preset" : "Save as preset";
    }

    private void Notice(string text, bool error = false)
    {
        _notice.Text = text;
        _notice.AddThemeColorOverride("font_color", error ? Ui.Red : Ui.Green);
    }

    private static OptionButton Picker(Node parent, IEnumerable<string> options)
    {
        var button = new OptionButton { FitToLongestItem = false, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        foreach (string option in options) button.AddItem(option);
        parent.AddChild(button);
        return button;
    }

    private static LineEdit Entry(Node parent, int length, string hint)
    {
        var entry = new LineEdit { MaxLength = length, PlaceholderText = hint, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        parent.AddChild(entry);
        return entry;
    }

    private static ColorPickerButton ColorField(Node parent, string title, string hint)
    {
        var column = Ui.Column(parent, 3);
        column.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        Ui.Text(column, title, 12, Ui.Gold);
        var button = new ColorPickerButton
        {
            EditAlpha = false, TooltipText = hint, CustomMinimumSize = new Vector2(0, 32)
        };
        column.AddChild(button);
        return button;
    }
}
