using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal sealed class NationDesigner
{
    private readonly NationCatalog _catalog;
    private readonly NationProfile[] _drafts;
    private readonly Texture2D[] _textures;
    private readonly Guid?[] _boundPresets = new Guid?[WorldSettings.MaximumNations];
    private readonly Button[] _seats = new Button[WorldSettings.MaximumNations];
    private readonly ScrollContainer _seatStrip;
    private readonly Dictionary<NationTrait, Button> _traitButtons = [];
    private readonly LineEdit _name, _motto;
    private readonly OptionButton _style, _governmentGroup, _government, _doctrine, _presetSelect;
    private readonly ColorPickerButton _color, _accent;
    private readonly TextureRect _preview;
    private readonly Button _use, _save, _saveNew, _remove, _removeFlag;
    private readonly Button _architecture;
    private readonly Control _host;
    private readonly Label _notice, _governmentInfo, _traitsHeading;
    private readonly Label _succession;
    private readonly VBoxContainer _effects;
    private readonly FileDialog _files;
    private readonly ConfirmationDialog _confirm;
    private NationPresets? _library;
    private NationPreset? _pendingDelete;
    private int _seat;
    private bool _updating;
    private readonly OptionButton _mapSize, _victory, _geography;
    private readonly SpinBox _nationCount, _endurance;
    private readonly CheckButton _spectator, _stores, _fog, _diplomacy, _seasons, _calmWeather, _money, _communities;
    private readonly Button _start;
    private int SeatCount => (int)_nationCount.Value;
    private WorldSettings World => new((MapSize)_mapSize.Selected, SeatCount, Reconnaissance: _fog.ButtonPressed,
        LocalStores: _stores.ButtonPressed, Diplomacy: _diplomacy.ButtonPressed, Spectator: _spectator.ButtonPressed,
        Victory: (VictoryMode)_victory.Selected, EnduranceDay: (int)_endurance.Value, Geography: (Geography)_geography.Selected,
        Seasons: _seasons.ButtonPressed, CalmWeather: _calmWeather.ButtonPressed, MonetaryEconomy: _money.ButtonPressed,
        LivingPopulation: _communities.ButtonPressed);
    internal LineEdit Seed { get; }
    private NationProfile Draft => _drafts[_seat];
    private static readonly GovernmentGroup[] GovernmentGroups = Enum.GetValues<GovernmentGroup>();
    private static readonly FlagStyle[] FlagStyles = Enum.GetValues<FlagStyle>();
    private static readonly MilitaryDoctrine[] Doctrines = Enum.GetValues<MilitaryDoctrine>();

    public NationDesigner(Control overlay, NationCatalog catalog, string presetPath, int seed,
        Action<string, IReadOnlyList<NationProfile>, WorldSettings> start, Action back)
    {
        _catalog = catalog;
        _host = overlay;
        _drafts = catalog.CampaignProfiles(WorldSettings.MaximumNations, seed);
        _textures = new Texture2D[WorldSettings.MaximumNations];
        var centered = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        overlay.AddChild(centered);
        centered.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        var panel = Ui.PanelCard(centered);
        panel.CustomMinimumSize = new Vector2(1290, 730);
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

        var configuration = Ui.Row(body, 8);
        Ui.Text(configuration, "Map size", 14, Ui.Muted);
        _mapSize = Picker(configuration, Enum.GetNames<MapSize>());
        _mapSize.Select((int)MapSize.Standard);
        Ui.Text(configuration, "Nations", 14, Ui.Muted);
        _nationCount = new SpinBox { MinValue = 1, MaxValue = WorldSettings.MaximumNations, Value = 3, Step = 1,
            TooltipText = "Choose one nation for a peaceful sandbox." };
        configuration.AddChild(_nationCount);
        _spectator = new CheckButton { Text = "All-AI spectator" };
        configuration.AddChild(_spectator);
        Ui.Text(configuration, "Victory", 14, Ui.Muted);
        _victory = Picker(configuration, ["Sandbox", "Dominion", "Prosperity", "Scientific leadership", "Endurance", "Diplomatic union"]);
        _victory.Select(0);
        _endurance = new SpinBox { MinValue = 30, MaxValue = 365000, Value = 365, Step = 1, Visible = false,
            TooltipText = "Campaign day on which scores decide the winner", Prefix = "Day" };
        configuration.AddChild(_endurance);
        var limits = Ui.Text(configuration, "", 13, Ui.Muted);
        var simulationOptions = Ui.Row(body, 12);
        Ui.Text(simulationOptions, "Geography", 14, Ui.Muted);
        _geography = Picker(simulationOptions, ["Classic island", "Continent", "Archipelago", "Island realms"]);
        _geography.Select(0);
        _fog = new CheckButton { Text = "Fog of war", TooltipText = "Scout to discover terrain, contacts and landmarks" };
        _stores = new CheckButton { Text = "Local inventories", TooltipText = "Goods stay in their depots. Enables railway freight" };
        _diplomacy = new CheckButton { Text = "Diplomacy", TooltipText = "Nations can negotiate treaties and begin at peace" };
        simulationOptions.AddChild(_fog);
        simulationOptions.AddChild(_stores);
        simulationOptions.AddChild(_diplomacy);
        _seasons = new CheckButton { Text = "Seasons", TooltipText = "Enable seasonal harvests and geographic weather hazards" };
        _calmWeather = new CheckButton { Text = "Calm weather", Disabled = true,
            TooltipText = "Keep the seasonal harvest cycle and disable natural hazards" };
        _money = new CheckButton { Text = "Currency", TooltipText = "Enable domestic currency, fiscal decisions and local staple purchases" };
        _communities = new CheckButton { Text = "Communities", TooltipText = "Enable voluntary integration, belief communities and household relocation across borders" };
        simulationOptions.AddChild(_seasons);
        simulationOptions.AddChild(_calmWeather);
        simulationOptions.AddChild(_money);
        simulationOptions.AddChild(_communities);
        _seasons.Toggled += enabled => _calmWeather.Disabled = !enabled;
        _seatStrip = new ScrollContainer { CustomMinimumSize = new Vector2(0, 51),
            VerticalScrollMode = ScrollContainer.ScrollMode.Disabled, FollowFocus = true };
        body.AddChild(_seatStrip);
        var seatRow = Ui.Row(_seatStrip, 8);
        seatRow.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        for (int i = 0; i < _seats.Length; i++)
        {
            int seat = i;
            var button = Ui.Button(seatRow, "", () => Select(seat));
            button.CustomMinimumSize = new Vector2(150, 38);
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
        _architecture = Ui.Button(identity, "", ShowArchitecture, "Preview and choose how this nation's buildings look");

        var rules = NationText.Section(columns, 412);
        Ui.Text(rules, "Government", 22, Ui.Paper, true);
        var governmentRow = Ui.Row(rules, 7);
        _governmentGroup = Picker(governmentRow, ["All types", ..GovernmentGroups.Select(group =>
            group == GovernmentGroup.Competitive ? "Sports & esports" : group.ToString())]);
        _governmentGroup.Name = "GovernmentGroupPicker";
        _governmentGroup.CustomMinimumSize = new Vector2(148, 0);
        _governmentGroup.SizeFlagsHorizontal = Control.SizeFlags.Fill;
        _governmentGroup.TooltipText = "Filter the government list by category";
        _government = Picker(governmentRow, []);
        _government.Name = "GovernmentPicker";
        _government.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _governmentGroup.ItemSelected += _ => RefreshGovernmentPicker();
        _government.ItemSelected += index =>
        {
            if (_updating) return;
            var government = (Government)_government.GetItemId((int)index);
            Edit(Draft with { Government = government, Traits = Draft.Traits.Where(
                _catalog.Governments[government].Traits.Contains).ToArray() });
        };
        _governmentInfo = NationText.Paragraph(rules, "");
        _governmentInfo.CustomMinimumSize = new Vector2(0, 56);
        _succession = NationText.Paragraph(rules, "", 13, Ui.Gold);
        var military = Ui.Row(rules, 6);
        Ui.Text(military, "Military doctrine", 13, Ui.Gold);
        _doctrine = Picker(military, Doctrines.Select(Simulation.DoctrineName));
        _doctrine.ItemSelected += index =>
        {
            if (!_updating) Edit(Draft with { Doctrine = Doctrines[index] });
        };
        _traitsHeading = Ui.Text(rules, "", 20, Ui.Paper, true);
        var traitGrid = new GridContainer { Columns = 2 };
        traitGrid.AddThemeConstantOverride("h_separation", 6);
        traitGrid.AddThemeConstantOverride("v_separation", 6);
        rules.AddChild(traitGrid);
        foreach (var (id, rule) in catalog.Traits.OrderByDescending(entry => entry.Value.ExclusiveTo is not null))
        {
            string ownership = rule.ExclusiveTo is Government government
                ? $"Exclusive to {catalog.Governments[government].Name}\n" : "";
            string ruleText = ownership + rule.Description + "\n" + string.Join("   ", NationText.Effects(rule)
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
        _start = Ui.Button(footer, "Start campaign", () =>
        {
            try
            {
                if (World.Problem is string problem) throw new InvalidDataException(problem);
                var profiles = _drafts.Take(SeatCount).Select(profile => profile.Clean(_catalog)).ToArray();
                if (profiles.Select(p => p.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() != profiles.Length)
                    throw new InvalidDataException("Give each nation a distinct name.");
                start(Seed.Text, profiles, World);
            }
            catch (Exception ex) when (ex is InvalidDataException or InvalidOperationException or ArgumentException)
            {
                Notice(ex.Message, true);
            }
        }, primary: true);
        void UpdateConfiguration()
        {
            var problem = World.Problem;
            _start.Disabled = problem is not null;
            limits.Text = problem ?? (SeatCount == 1 ? "Peaceful sandbox" : $"Supports up to {World.MaxNations} nations");
            limits.AddThemeColorOverride("font_color", problem is null ? Ui.Muted : Ui.Red);
            Select(Math.Min(_seat, SeatCount - 1), clearNotice: false);
        }
        _mapSize.ItemSelected += _ => UpdateConfiguration();
        _nationCount.ValueChanged += _ => UpdateConfiguration();
        _victory.ItemSelected += index =>
        {
            var mode = (VictoryMode)index;
            _endurance.Visible = mode == VictoryMode.Endurance;
            if (mode == VictoryMode.DiplomaticUnion) _diplomacy.SetPressedNoSignal(true);
            UpdateConfiguration();
        };
        _diplomacy.Toggled += _ => UpdateConfiguration();
        _geography.ItemSelected += _ => UpdateConfiguration();
        _endurance.ValueChanged += _ => UpdateConfiguration();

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
        UpdateConfiguration();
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
        if (_governmentGroup.Selected > 0 &&
            GovernmentGroups[_governmentGroup.Selected - 1] != _catalog.Governments[Draft.Government].Group)
            _governmentGroup.Select(0);
        RefreshGovernmentPicker();
        _doctrine.Selected = Array.IndexOf(Doctrines, Draft.Doctrine);
        _updating = false;
        if (clearNotice) Notice("");
        RefreshPresets(_boundPresets[_seat]);
        Refresh();
        _seatStrip.CallDeferred(ScrollContainer.MethodName.EnsureControlVisible, _seats[seat]);
    }

    private void Edit(NationProfile profile, bool flagChanged = false)
    {
        _drafts[_seat] = profile;
        if (flagChanged)
            _textures[_seat] = NationFlags.Texture(profile);
        Refresh();
    }

    private void RefreshGovernmentPicker()
    {
        GovernmentGroup? group = _governmentGroup.Selected > 0 ? GovernmentGroups[_governmentGroup.Selected - 1] : null;
        _government.Clear();
        foreach (var (government, rule) in _catalog.Governments.OrderBy(entry => entry.Value.Name, StringComparer.OrdinalIgnoreCase))
        {
            if (group is null || rule.Group == group)
                _government.AddItem(rule.Name, (int)government);
        }
        int selected = _government.GetItemIndex((int)Draft.Government);
        _government.Select(selected);
        if (selected < 0) _government.Text = $"Current · {_catalog.Governments[Draft.Government].Name}";
    }

    private void Refresh()
    {
        for (int i = 0; i < _seats.Length; i++)
        {
            _seats[i].Visible = i < SeatCount;
            if (!_seats[i].Visible) continue;
            string role = i == 0 ? "Your nation" : $"Rival {i}";
            _seats[i].Text = $"{role}  ·  {(_drafts[i].Name.Length == 0 ? "Unnamed" : _drafts[i].Name)}";
            _seats[i].TooltipText = _seats[i].Text;
            _seats[i].Icon = _textures[i] ??= NationFlags.Texture(_drafts[i]);
            _seats[i].SetPressedNoSignal(i == _seat);
        }
        _preview.Texture = _textures[_seat];
        _architecture.Text = $"Architecture · {Art.ThemeName(Draft.Architecture)}";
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
        _government.TooltipText = policy.Government.Name;
        _succession.Text = $"{policy.Government.LeaderTitle}\n{Simulation.SuccessionSummary(policy.Government)}";
        Ui.Clear(_effects);
        NationText.EffectList(_effects, policy);
        Ui.Text(_effects, $"Wage tax ceiling  {policy.Government.MaxTax:0%}", 14, Ui.Gold);
    }

    internal void PreviewFullRoster()
    {
        _mapSize.Select((int)MapSize.Huge);
        _nationCount.Value = WorldSettings.MaximumNations;
        Select(SeatCount - 1);
    }

    internal void ShowArchitecture()
    {
        var dialog = new ConfirmationDialog { Title = "Architectural theme", OkButtonText = "Use theme",
            MinSize = new Vector2I(675, 365), Exclusive = true, Name = "ArchitectureDialog" };
        _host.AddChild(dialog);
        var content = Ui.Column(dialog, 8);
        var styles = Enum.GetValues<ArchitectureTheme>();
        var picker = Picker(content, styles.Select(Art.ThemeName));
        picker.Name = "ArchitecturePicker";
        picker.Select(Array.IndexOf(styles, Draft.Architecture));
        var frame = new SubViewportContainer { Stretch = true, CustomMinimumSize = new Vector2(630, 255),
            MouseFilter = Control.MouseFilterEnum.Ignore };
        content.AddChild(frame);
        var viewport = new SubViewport { Size = new Vector2I(630, 255), OwnWorld3D = true };
        frame.AddChild(viewport);
        var preview = new ArchitecturePreview();
        viewport.AddChild(preview);
        Ui.Text(content, "Home                              Civic hall                              Watchtower", 14, Ui.Muted);
        picker.ItemSelected += index => preview.Set(Draft, styles[index], _textures[_seat]);
        preview.Set(Draft, Draft.Architecture, _textures[_seat]);
        dialog.Confirmed += () =>
        {
            Edit(Draft with { Architecture = styles[picker.Selected] });
            dialog.QueueFree();
        };
        dialog.Canceled += dialog.QueueFree;
        dialog.PopupCentered();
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
        _drafts[_seat] = _seat < _catalog.Defaults.Length ? _catalog.Defaults[_seat] :
            _catalog.CampaignProfiles(WorldSettings.MaximumNations, 2412)[_seat];
        _textures[_seat] = NationFlags.Texture(Draft);
        _boundPresets[_seat] = null;
        Select(_seat);
    }

    private void Randomize(bool generate)
    {
        var available = _library?.Items.Select(preset => preset.Profile) ?? _catalog.Defaults;
        var generated = _catalog.CampaignProfiles(WorldSettings.MaximumNations, Random.Shared.Next(), foundings: false);
        var profiles = (generate ? generated : available.OrderBy(_ => Random.Shared.Next()).Concat(generated))
            .DistinctBy(profile => profile.Name, StringComparer.OrdinalIgnoreCase).Take(SeatCount).ToArray();
        for (int i = 0; i < SeatCount; i++)
        {
            _drafts[i] = profiles[i];
            _textures[i] = NationFlags.Texture(profiles[i]);
            _boundPresets[i] = null;
        }
        Select(_seat, false);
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
        int occupied = Enumerable.Range(0, SeatCount).FirstOrDefault(i => i != _seat &&
            string.Equals(_drafts[i].Name, preset.Profile.Name, StringComparison.OrdinalIgnoreCase), -1);
        if (occupied >= 0)
        {
            _drafts[occupied] = Draft;
            _textures[occupied] = _textures[_seat];
            _boundPresets[occupied] = _boundPresets[_seat];
        }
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
