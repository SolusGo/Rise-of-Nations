using Godot;
using Sovereign.Core;

namespace Sovereign.View;

internal sealed partial class NationDesigner
{
    private readonly NationCatalog _catalog;
    private readonly bool? _historicInstitutions;
    private readonly NationProfile[] _drafts;
    private readonly Texture2D[] _textures;
    private readonly Guid?[] _boundPresets = new Guid?[WorldSettings.MaximumNations];
    private readonly Button[] _seats = new Button[WorldSettings.MaximumNations];
    private readonly ScrollContainer _seatStrip;
    private readonly Dictionary<NationTrait, Button> _traitButtons = [];
    private readonly LineEdit _name, _motto, _governmentSearch;
    private readonly Label _matches, _pair, _traitPreview;
    private readonly GridContainer _signatures, _traditions;
    private readonly Button _randomGovernment;
    private readonly Button _rollPair,_matchTraditions;
    private readonly (Government Id, string Name, string Search)[] _governmentIndex;
    private Government? _shownTraits;
    private readonly OptionButton _style, _governmentGroup, _government, _doctrine, _presetSelect;
    private readonly ColorPickerButton _color, _accent, _flagBackground;
    private readonly TextureRect _preview;
    private readonly Button _use, _save, _saveNew, _remove, _removeFlag;
    private readonly Button _architecture;
    private readonly Control _host;
    private readonly Label _notice, _governmentInfo, _traitsHeading;
    private readonly Label _succession;
    private readonly VBoxContainer _effects;
    private readonly FileDialog _files;
    private readonly ConfirmationDialog _confirm;
    private readonly NationPresets _library;
    private readonly LineEdit _presetSearch;
    private readonly Label _presetCount;
    private readonly Button _mine;
    private readonly Dictionary<Guid, Texture2D> _presetFlags = [];
    private readonly bool _canSave;
    private NationPreset[] _visiblePresets = [];
    private NationPreset? _pendingDelete;
    private int _seat;
    private bool _updating;
    private readonly OptionButton _mapSize, _victory, _geography;
    private readonly SpinBox _nationCount, _endurance;
    private readonly CheckButton _charters, _legacy, _spectator, _stores, _fog, _diplomacy, _seasons, _calmWeather, _money, _communities;
    private int SeatCount => (int)_nationCount.Value;
    private static readonly WorldSettings[] MapChoices = (from expanded in new[] { true, false }
        from size in Enum.GetValues<MapSize>() select new WorldSettings(size, ExpandedMap: expanded)).ToArray();
    private WorldSettings MapChoice => MapChoices[_mapSize.Selected];
    private WorldSettings World => new(MapChoice.Size, SeatCount, ExpandedMap: MapChoice.ExpandedMap, Reconnaissance: _fog.ButtonPressed,
        LocalStores: _stores.ButtonPressed, Diplomacy: _diplomacy.ButtonPressed, Spectator: _spectator.ButtonPressed,
        Victory: (VictoryMode)_victory.Selected, EnduranceDay: (int)_endurance.Value, Geography: (Geography)_geography.Selected,
        Seasons: _seasons.ButtonPressed, CalmWeather: _calmWeather.ButtonPressed, MonetaryEconomy: _money.ButtonPressed,
        LivingPopulation: _communities.ButtonPressed, Ages: _progression, RoyalLegacy: _legacy.ButtonPressed, CharterVictories: _charters.ButtonPressed,
        Food: _foodRules.Complexity==FoodComplexity.Classic?null:_foodRules);
    internal LineEdit Seed { get; }
    private NationProfile Draft => _drafts[_seat];
    private static readonly GovernmentGroup[] GovernmentGroups = Enum.GetValues<GovernmentGroup>();
    private static readonly FlagStyle[] FlagStyles = Enum.GetValues<FlagStyle>();
    private static readonly MilitaryDoctrine[] Doctrines = Enum.GetValues<MilitaryDoctrine>();

    public NationDesigner(Control overlay, NationCatalog catalog, string presetPath, int seed,
        Action<string, IReadOnlyList<NationProfile>, WorldSettings> start, Action back, bool historicInstitutions=true, bool overrideFounderPresentation=false)
    {
        _catalog = catalog;
        _historicInstitutions = overrideFounderPresentation ? historicInstitutions : null;
        _host = overlay;
        LoadBookmarks(presetPath);
        _drafts = new NationProfile[WorldSettings.MaximumNations];
        _textures = new Texture2D[WorldSettings.MaximumNations];
        var centered = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        overlay.AddChild(centered);
        centered.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        bool compact = overlay.GetWindow().ContentScaleSize.Y < 880;
        var panel = Ui.PanelCard(centered);
        panel.CustomMinimumSize = new Vector2(1290, 730);
        panel.Ornate = true;
        panel.AddThemeStyleboxOverride("panel", Ui.Frame(new("#0b1b20fc"), Ui.Edge, 18, compact ? 10 : 18));
        var body = Ui.Column(panel, compact ? 6 : 12);
        var header = Ui.Row(body, 10);
        Heraldry.Mark(header,"crown",35);
        Ui.Text(header, "Nation designer", 32, Ui.Gold, true);
        Ui.Space(header);
        Ui.Text(header, "World seed", 14, Ui.Muted);
        Seed = Entry(header, 42, "Enter an integer or text seed");
        Seed.SizeFlagsHorizontal = Control.SizeFlags.Fill;
        Seed.CustomMinimumSize = new Vector2(160, 0);
        Seed.Text = seed.ToString();
        Ui.Button(header, "Randomize", () => Seed.Text = Random.Shared.Next(int.MinValue, int.MaxValue).ToString());
        var shuffleRivals = Ui.Button(header, "Shuffle rivals", () => Randomize(false, rivalsOnly: true),
            "Keep the first nation and all world settings. Draw new rivals from your saved and built-in nations.");
        Ui.Button(header, "Shuffle presets", () => Randomize(false), "Replace all nations with a new mix of presets.");
        Ui.Button(header, "Generate nations", () => Randomize(true));

        var eraBar = Ui.Row(body, 8);
        Ui.Button(eraBar,"Progression",()=>ConfigureProgression(panel));
        _foodButton=Ui.Button(eraBar,"Food · Standard",()=>ConfigureFood(panel),"Wildlife, farming, survival and starting supplies");
        _ageSummary=Ui.Text(eraBar,"",14,Ui.Gold);
        _ageSummary.ClipText=true;
        _ageSummary.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
        _legacy=new CheckButton { Name="RoyalLegacy",Text="Dynastic victories",
            TooltipText="Optional goals for Crowned Monarchy, Elective Kingdom and Imperial Dynasty. The normal victory and continued play remain available." };
        eraBar.AddChild(_legacy);
        _charters=new CheckButton { Name="CharterVictories",Text="Charter victories",
            TooltipText="Long-term goals for 23 governments. Includes all feudal charters, Fortress, Merchant Republic, Research Collective, Football Club, Bouldering Gym, Esport Organization, Restaurant and One City. The campaign continues after a win. Enable diplomacy for international goals and food inventories for Restaurant." };
        eraBar.AddChild(_charters);
        AgeSummary();
        var configuration = Ui.Row(body, 8);
        Ui.Text(configuration, "Map size", 14, Ui.Muted);
        _mapSize = Picker(configuration, MapChoices.Select(choice =>
            $"{(choice.ExpandedMap ? "" : "Original ")}{choice.Size}  |  {choice.HalfExtent * 2:0} m"));
        _mapSize.Name = "MapSizePicker";
        _mapSize.GetPopup().MinSize = new Vector2I(255, 0);
        _mapSize.TooltipText = "Side length of the playable world. Original sizes reproduce earlier campaigns with the same seed and settings.";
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
        _endurance.CustomMinimumSize = new(145, 0);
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
        _seasons.ButtonPressed=true;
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
            Ui.Tab(button);
            button.ExpandIcon = true;
            button.AddThemeConstantOverride("icon_max_width", 28);
            button.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            _seats[i] = button;
        }

        var columns = Ui.Row(body, 11);
        columns.SizeFlagsVertical = Control.SizeFlags.ExpandFill;
        var identity = NationText.Section(columns, 342);
        void SectionHeading(Node parent, string symbol, string title)
        {
            var row = Ui.Row(parent, 9);
            Heraldry.Mark(row, symbol, 24);
            Ui.Text(row, title, 22, Ui.Gold, true);
        }
        SectionHeading(identity, "shield", "Identity");
        var flagBacking = new PanelContainer { CustomMinimumSize = new Vector2(0, 150) };
        flagBacking.AddThemeStyleboxOverride("panel", Ui.Style(new Color("#10181e"), new Color("#5d5a48"), 1, 8, 8));
        identity.AddChild(flagBacking);
        _preview = NationFlags.Add(flagBacking, new Vector2(0, 132));
        var fileActions = Ui.Row(identity);
        Ui.Button(fileActions, "Import flag…", OpenFlag, "PNG, JPEG or WebP image");
        _removeFlag = Ui.Button(fileActions, "Use designed flag", () => Edit(Draft with { FlagPng = null, FlagBackground = null }, true),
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
        _flagBackground = ColorField(palette, "Flag background",
            "Fill transparent areas in your imported flag. Your image and national colour stay unchanged.");
        _flagBackground.Name = "FlagBackground";
        _flagBackground.ColorChanged += value =>
        {
            if (!_updating && Draft.FlagPng != null) Edit(Draft with { FlagBackground = "#" + value.ToHtml(false) }, true);
        };
        _color.ColorChanged += value => { if (!_updating) Edit(Draft with { Color = "#" + value.ToHtml(false) }, true); };
        _accent.ColorChanged += value => { if (!_updating) Edit(Draft with { Accent = "#" + value.ToHtml(false) }, true); };
        _architecture = Ui.Button(identity, "", ShowArchitecture, "Preview and choose how this nation's buildings look");

        var rules = NationText.Section(columns, 446);
        if (compact) rules.AddThemeConstantOverride("separation", 5);
        var heading = Ui.Row(rules, 9);
        Ui.Text(heading, "Government", 21, Ui.Gold, true);
        _matches = Ui.Text(heading, "", 13, Ui.Gold);
        _governmentSearch = Entry(heading, 60, "Name, trait or effect…");
        _governmentSearch.Name = "GovernmentSearch";
        _governmentSearch.ClearButtonEnabled = true;
        _governmentSearch.TooltipText = "Search by government, leader title, succession, trait or effect. Enter picks the first match.";
        PrepareCatalogue();
        _governmentIndex = catalog.Governments.OrderBy(p => p.Value.Name, StringComparer.OrdinalIgnoreCase)
            .Select(p => (p.Key, p.Value.Name, IndexGovernment(p.Value))).ToArray();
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
        // Godot clamps both dimensions when MaxSize is set, including a zero width.
        var menu = _government.GetPopup();
        menu.MinSize = new Vector2I(260, 0);
        menu.MaxSize = new Vector2I(450, 450);
        _randomGovernment = Ui.Button(governmentRow, "Roll", () =>
            ChooseGovernment(Random.Shared.Next(_government.ItemCount)), "Choose a random government from the results");
        _governmentGroup.ItemSelected += _ => RefreshGovernmentPicker();
        _governmentSearch.TextChanged += _ => { if (!_updating) RefreshGovernmentPicker(); };
        _governmentSearch.TextSubmitted += _ => ChooseGovernment(0);
        _government.ItemSelected += index => ChooseGovernment((int)index);
        var browse = Ui.Row(rules);
        DeskButton(browse, "Browse & compare", BrowseGovernments).Name = "OpenGovernmentBrowser";
        DeskButton(browse, "Leadership", ConfigureOffice).Name = "OpenLeadership";
        DeskButton(browse, "All traits", BrowseTraits).Name = "OpenTraitBrowser";
        var choices = DeskScroll(rules, out _);
        _governmentInfo = NationText.Paragraph(choices, "", 14, Ui.Paper);
        _governmentInfo.CustomMinimumSize = new Vector2(0, 39);
        _succession = NationText.Paragraph(choices, "", 13, Ui.Gold);
        var military = Ui.Row(choices, 6);
        Ui.Text(military, "Military doctrine", 13, Ui.Gold);
        _doctrine = Picker(military, Doctrines.Select(Simulation.DoctrineName));
        _doctrine.ItemSelected += index =>
        {
            if (!_updating) Edit(Draft with { Doctrine = Doctrines[index] });
        };
        var traitHeading = Ui.Row(choices, 6);
        _traitsHeading = Ui.Text(traitHeading, "", 18, Ui.Paper, true);
        Ui.Space(traitHeading);
        _rollPair = Ui.Button(traitHeading, "Roll pair", RollPair, "Pick two compatible signature traits for this government");
        Ui.Button(traitHeading, "Clear", () => { Edit(Draft with { Traits = [] }); Notice(""); });
        _pair = NationText.Paragraph(choices, "", 13, Ui.Gold);
        _matchTraditions = Ui.Button(choices, "Complete with traditions", () =>
        {
            if(_catalog.RecommendTraditions(Draft.Government,Draft.Traits) is not {} match)return;
            Edit(Draft with {Traits=[..Draft.Traits,match.First,match.Second]});
            Notice(SynergyText(match));
        });
        _matchTraditions.Name = "CompleteTraditions";
        _pair.Name = "SignaturePair";
        _signatures = TraitGrid(choices);
        Ui.Text(choices, "Suggested traditions and other selected traits", 13, Ui.Muted);
        _traditions = TraitGrid(choices);
        _traitPreview = NationText.Paragraph(rules, "", 13);
        _traitPreview.CustomMinimumSize = new Vector2(0, 38);

        var library = NationText.Section(columns, 306);
        SectionHeading(library, "scroll", "Campaign effects");
        var effectScroll = new ScrollContainer
        {
            SizeFlagsVertical = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled
        };
        library.AddChild(effectScroll);
        _effects = Ui.Column(effectScroll, 3);
        _effects.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        library.AddChild(new HSeparator());
        var presetHeading = Ui.Row(library, 9);
        Heraldry.Mark(presetHeading, "book", 24);
        Ui.Text(presetHeading, "Saved nations", 22, Ui.Gold, true);
        Ui.Space(presetHeading);
        _presetCount = Ui.Text(presetHeading, "", 13, Ui.Gold);
        var filter = Ui.Row(library, 6);
        _presetSearch = Entry(filter, 64, "Find a nation...");
        _presetSearch.Name = "NationPresetSearch";
        _presetSearch.ClearButtonEnabled = true;
        _presetSearch.TooltipText = "Search by nation, government, trait, architecture or doctrine. Press Enter to use the selected result.";
        _mine = new Button { Name = "PersonalPresets", Text = "Mine", ToggleMode = true,
            TooltipText = "Show only your saved nations" };
        filter.AddChild(_mine);
        _presetSelect = Picker(library, []);
        _presetSelect.Name = "NationPresetPicker";
        var presetMenu = _presetSelect.GetPopup();
        presetMenu.MaxSize = new Vector2I(440, 360);
        _presetSelect.Resized += () => presetMenu.MinSize = new Vector2I(
            Math.Clamp(Mathf.CeilToInt(_presetSelect.Size.X), 260, presetMenu.MaxSize.X), 0);
        _presetSelect.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _presetSelect.ItemSelected += _ => SetPresetButtons();
        _presetSearch.TextChanged += _ => RefreshPresets();
        _presetSearch.TextSubmitted += _ => UsePreset();
        _mine.Toggled += _ => RefreshPresets();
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
        var setupFile = CampaignSetup.FileFor(presetPath);
        var previous = CampaignSetup.Load(setupFile, catalog, out bool unavailable);
        var setupActions = Ui.Row(footer, 7);
        var remember = new CheckButton { Name = "RememberSetup", Text = "Remember setup", ButtonPressed = true,
            TooltipText = "Remember this seed, the rules and every nation when you start. Uncheck to keep your previous setup for next time." };
        footer.AddChild(remember);
        _notice = NationText.Paragraph(footer, "", 14);
        _notice.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _notice.CustomMinimumSize = new Vector2(0, 36);
        var startButton = Ui.Button(footer, "Start campaign", () =>
        {
            try
            {
                var setup = CaptureSetup();
                bool save = remember.ButtonPressed;
                start(setup.Seed, setup.Nations, World);
                if (save) setup.Save(setupFile);
            }
            catch (Exception ex) when (ex is InvalidDataException or InvalidOperationException or ArgumentException)
            {
                Notice(ex.Message, true);
            }
        }, primary: true);
        void UpdateConfiguration()
        {
            var problem = World.Problem;
            startButton.Disabled = problem is not null;
            shuffleRivals.Disabled = SeatCount == 1;
            limits.Text = problem ?? (SeatCount == 1 ? "Peaceful sandbox" : $"Supports up to {World.MaxNations} nations");
            limits.AddThemeColorOverride("font_color", problem is null ? Ui.Muted : Ui.Red);
            Select(Math.Min(_seat, SeatCount - 1), clearNotice: false);
        }
        void Restore(CampaignSetup? setup)
        {
            ApplySetup(setup, seed);
            UpdateConfiguration();
            Notice(setup is null ? "Default rules and a fresh lineup." : "Last setup restored. Randomize changes just the seed.");
        }
        Ui.Button(setupActions, "Last setup", () => Restore(previous),
            "Undo edits and restore your last remembered seed, rules and nations.").Disabled = previous is null;
        Ui.Button(setupActions, "Defaults", () => Restore(null),
            "Reset all rules, the seed and every nation slot. Last setup can undo this until you start.");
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

        _library = new NationPresets(presetPath, catalog);
        try
        {
            _library.LoadSaved();
            _canSave = true;
            if (_library.Shared)
            {
                _mine.TooltipText = "Show your personal nations shared across development builds. Campaigns stay separate.";
                _presetCount.TooltipText = "Nations and custom flags are shared across development builds.";
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException or System.Text.Json.JsonException)
        {
            Notice($"Could not open saved nations. {ex.Message}", true);
        }
        ApplySetup(previous, seed);
        UpdateConfiguration();
        if (_canSave && previous is not null) Notice("Last setup restored. Randomize changes just the seed.");
        if (_canSave && unavailable) Notice("Last setup couldn’t be read. Using defaults.", true);
        if (_library.SkippedLibraries > 0)
            Notice($"Could not read {_library.SkippedLibraries} older nation libraries. The original files are unchanged.", true);
    }

    private void Select(int seat, bool clearNotice = true)
    {
        _seat = seat;
        _updating = true;
        _name.Text = Draft.Name;
        _motto.Text = Draft.Motto;
        _color.Color = new Color(Draft.Color);
        _accent.Color = new Color(Draft.Accent);
        _flagBackground.Color = new Color(Draft.FlagBackground ?? Draft.Accent);
        _style.Selected = Array.IndexOf(FlagStyles, Draft.FlagStyle);
        _governmentSearch.Text = "";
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

    private string IndexGovernment(GovernmentRule rule)
    {
        var words = new List<string> { rule.Name, rule.Group.ToString(), rule.LeaderTitle, rule.Description,
            rule.Category, rule.Mechanic, rule.Succession.ToString(), rule.Focus.ToString(),
            rule.CatalogueNumber.ToString("000"), string.Join(' ', _styles[rule.CatalogueNumber]),
            Simulation.SuccessionSummary(rule), NationText.Summary(rule), NationText.Pair(rule) };
        foreach (var id in rule.Traits)
        {
            var trait = _catalog.Traits[id];
            words.Add(trait.Name);
            words.Add(trait.Description);
            words.Add(_traitText[id]);
        }
        return string.Join(' ', words);
    }

    private void RefreshGovernmentPicker()
    {
        GovernmentGroup? group = _governmentGroup.Selected > 0 ? GovernmentGroups[_governmentGroup.Selected - 1] : null;
        string query = _governmentSearch.Text.Trim();
        _government.Clear();
        foreach (var (id, name, search) in _governmentIndex)
        {
            var rule = _catalog.Governments[id];
            if ((group is null || rule.Group == group) && search.Contains(query, StringComparison.OrdinalIgnoreCase))
                _government.AddItem(name, (int)id);
        }
        int selected = _government.GetItemIndex((int)Draft.Government);
        _government.Select(selected);
        _matches.Text = _government.ItemCount == _governmentIndex.Length ? $"{_governmentIndex.Length} types" : $"{_government.ItemCount} of {_governmentIndex.Length}";
        ShowGovernmentInfo(_catalog.Governments[Draft.Government]);
        _government.Disabled = _randomGovernment.Disabled = _government.ItemCount == 0;
        if (selected < 0)
            _government.Text = _government.Disabled ? "No matches" :
                _government.ItemCount == 1 ? $"Pick · {_government.GetItemText(0)}" : "Choose a government";
    }

    private void ShowGovernmentInfo(GovernmentRule rule)
    {
        _governmentInfo.Text = _government.Selected >= 0 ? $"{rule.Category}  ·  {Complexity(rule)}\n{MechanicLabel(rule)}" :
            $"Current government · {rule.Name}\n" + (_government.ItemCount == 0
                ? "Try another search or choose All types."
                : "Select a result or press Enter to use the first match.");
    }

    private void ChooseGovernment(int index)
    {
        if (_updating || index < 0 || index >= _government.ItemCount) return;
        _government.Select(index);
        var government = (Government)_government.GetItemId(index);
        ApplyGovernment(government);
    }

    private static GridContainer TraitGrid(Control parent)
    {
        var grid = new GridContainer { Columns = 2 };
        grid.AddThemeConstantOverride("h_separation", 6);
        grid.AddThemeConstantOverride("v_separation", 5);
        parent.AddChild(grid);
        return grid;
    }

    private void RollPair()
    {
        var choices = _catalog.Governments[Draft.Government].SignatureTraits;
        Edit(Draft with { Traits = CompatibleSet(choices.OrderBy(_ => Random.Shared.Next()), 2) });
        Notice("");
    }

    private void RefreshTraits(NationPolicy policy)
    {
        var rule = policy.Government;
        // Only create controls for this government and any inherited options from old saves.
        if (_shownTraits != Draft.Government || _traitButtons.Keys.Any(id => !rule.Traits.Contains(id) && !Draft.Traits.Contains(id))
            || Draft.Traits.Any(id => !_traitButtons.ContainsKey(id)))
        {
            _shownTraits = Draft.Government;
            Ui.Clear(_signatures);
            Ui.Clear(_traditions);
            _traitButtons.Clear();
            foreach (var id in rule.Traits.Union(Draft.Traits))
            {
                var trait = _catalog.Traits[id];
                bool own = trait.ExclusiveTo == Draft.Government;
                var details = _traitText[id];
                string source = own ? rule.Name + " signature" : TraitOrigin(id);
                var button = Ui.Button(own ? _signatures : _traditions, trait.Name, () => ToggleTrait(id),
                    $"{source}\n{trait.Description}\n{details}");
                button.ToggleMode = true;
                button.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                button.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
                button.MouseEntered += () => _traitPreview.Text = details;
                button.MouseExited += TraitHint;
                _traitButtons.Add(id, button);
            }
            TraitHint();
        }
        _traitsHeading.Text = $"National traits  ·  {Draft.Traits.Length}/{NationProfile.TraitLimit}";
        _rollPair.Disabled = rule.SignatureTraits.Length < 2;
        var fit = _catalog.RecommendTraditions(Draft.Government,Draft.Traits);
        _matchTraditions.Visible = fit!=null;
        if(fit!=null)
        {
            _matchTraditions.Text = "Fill last two slots · "+fit.Name;
            var proposal=new NationPolicy(_catalog,Draft with {Traits=[..Draft.Traits,fit.First,fit.Second]});
            _matchTraditions.TooltipText = _catalog.Traits[fit.First].Name+" + "+_catalog.Traits[fit.Second].Name+
                "\n"+SynergyText(fit)+"\nKeeps both current traits. Changes to starting rates\n"+
                NationText.DraftChange(policy,proposal);
        }
        _pair.Text = _rollPair.Disabled ? "Signatures pending · Choose shared traditions in All traits." :
            $"{(policy.SignaturePair ? "Pair active" : "Two signatures")}  ·  {NationText.Pair(rule)}";
        _pair.AddThemeColorOverride("font_color", policy.SignaturePair ? Ui.Green : Ui.Gold);
        foreach (var (trait, button) in _traitButtons)
            button.SetPressedNoSignal(Draft.Traits.Contains(trait));
    }

    private void TraitHint() => _traitPreview.Text = "Two signatures earn the bonus. Open All traits to search, compare and build a four-trait set.";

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
        _architecture.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
        _removeFlag.Disabled = Draft.FlagPng is null;
        _style.Disabled = Draft.FlagPng is not null;
        _accent.GetParent<Control>().Visible = Draft.FlagPng is null;
        _flagBackground.GetParent<Control>().Visible = Draft.FlagPng is not null;
        var policy = new NationPolicy(_catalog, Draft);
        RefreshTraits(policy);
        ShowGovernmentInfo(policy.Government);
        _government.TooltipText = $"{policy.Government.Name}\n{policy.Government.Description}\n{NationText.Summary(policy.Government)}";
        _succession.Text = $"{policy.Government.LeaderTitle}" +
            (Draft.FounderName is null ? "" : $" {Draft.FounderName}") +
            (Draft.FounderPersonality is null ? "" : $" · {Draft.FounderPersonality}") +
            $"\n{Simulation.SuccessionSummary(policy.Government)}";
        Ui.Clear(_effects);
        NationText.EffectList(_effects, policy);
        Ui.Text(_effects, $"Wage tax ceiling  {policy.Government.MaxTax:0%}", 14, Ui.Gold);
        if (Draft.Tendencies != null) NationText.Paragraph(_effects, PoliticalIdentity.Summary(Draft), 13);
        foreach (var synergy in policy.ActiveSynergies)
            NationText.Paragraph(_effects, SynergyText(synergy), 13, Ui.Green);
        foreach (var id in Draft.Traits)
            NationText.Paragraph(_effects, $"{_catalog.Traits[id].Name} · {_traitText[id]}", 13, Ui.Paper);
    }

    internal void PreviewFullRoster()
    {
        _mapSize.Select((int)MapSize.Huge);
        _nationCount.Value = WorldSettings.MaximumNations;
        Select(SeatCount - 1);
    }

    internal void ShowArchitecture()
    {
        var dialog = new ConfirmationDialog { Title = "Architecture", OkButtonText = "Use style",
            MinSize = new Vector2I(692, 450), Exclusive = true, Name = "ArchitectureDialog" };
        _host.AddChild(dialog);
        var content = Ui.Column(dialog, 7);
        var styles = Enum.GetValues<ArchitectureTheme>();
        var families = styles.Select(Art.ThemeFamily).Distinct().ToArray();
        var filters = Ui.Row(content, 7);
        var search = Entry(filters, 48, "Find a style or region");
        search.Name = "ArchitectureSearch";
        search.ClearButtonEnabled = true;
        var family = Picker(filters, ["All styles", .. families]);
        family.Name = "ArchitectureFamily";
        family.GetPopup().MaxSize = new Vector2I(380, 330);
        var nav = Ui.Row(content, 7);
        var current = Draft.Architecture;
        var previous = new Button { Text = "‹", TooltipText = "Previous style" };
        nav.AddChild(previous);
        var picker = Picker(nav, []);
        picker.Name = "ArchitecturePicker";
        picker.GetPopup().MinSize = new Vector2I(235, 0);
        picker.GetPopup().MaxSize = new Vector2I(480, 325);
        var next = new Button { Text = "›", TooltipText = "Next style" };
        nav.AddChild(next);
        previous.CustomMinimumSize = next.CustomMinimumSize = new Vector2(40,0);
        var count = Ui.Text(nav, "", 14, Ui.Gold);
        count.CustomMinimumSize = new Vector2(66, 0);
        count.HorizontalAlignment = HorizontalAlignment.Center;
        Ui.Text(nav, "Preview", 14, Ui.Muted);
        var age = Picker(nav, ["Timeless", .. Enumerable.Range(1,16).Select(i => $"{i} · {AgeBook.Name(i)}")]);
        age.Name = "ArchitectureAge";
        age.GetPopup().MaxSize = new Vector2I(320, 325);
        age.TooltipText = "View buildings from another Age without changing campaign settings.";
        var frame = new SubViewportContainer { Stretch = true, CustomMinimumSize = new Vector2(650, 250),
            MouseFilter = Control.MouseFilterEnum.Ignore, SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        content.AddChild(frame);
        var viewport = new SubViewport { Size = new Vector2I(650, 250), OwnWorld3D = true, Msaa3D = Viewport.Msaa.Msaa2X };
        frame.AddChild(viewport);
        var preview = new ArchitecturePreview();
        viewport.AddChild(preview);
        var caption = Ui.Row(content, 6);
        var wall = new ColorRect { CustomMinimumSize = new Vector2(22,19), TooltipText = "Walls" };
        var roof = new ColorRect { CustomMinimumSize = new Vector2(22,19), TooltipText = "Roof" };
        caption.AddChild(wall);
        caption.AddChild(roof);
        var label = Ui.Text(caption, "", 14, Ui.Gold);
        Ui.Space(caption);
        Ui.Button(caption, "Turn", preview.Turn, "Rotate all three buildings by a quarter turn");

        void Show(int index)
        {
            bool empty = picker.ItemCount == 0;
            dialog.GetOkButton().Disabled = previous.Disabled = next.Disabled = picker.Disabled = empty;
            // Keep the height while searching, even if there is no match.
            frame.Modulate = empty ? Colors.Transparent : Colors.White;
            wall.Visible = roof.Visible = !empty;
            if (empty)
            {
                label.Text = "No matching styles. Try a shorter name or clear the filter.";
                count.Text = "0 / 0";
                return;
            }
            picker.Select(index);
            current = (ArchitectureTheme)picker.GetItemId(index);
            count.Text = $"{index+1} / {picker.ItemCount}";
            label.Text = $"{Art.ThemeName(current)}   ·   {Art.ThemeFamily(current)}";
            (wall.Color,roof.Color) = Art.ThemeColours(current, new Color(Draft.Color));
            preview.Set(Draft, current, _textures[_seat], age.Selected);
        }

        void Filter()
        {
            string query = search.Text.Trim();
            picker.Clear();
            foreach (var style in styles)
            {
                string group = Art.ThemeFamily(style);
                if (family.Selected > 0 && group != families[family.Selected-1]) continue;
                if (!($"{Art.ThemeName(style)} {group} {style}").Contains(query, StringComparison.OrdinalIgnoreCase)) continue;
                picker.AddItem(Art.ThemeName(style), (int)style);
            }
            Show(Math.Max(0, picker.GetItemIndex((int)current)));
        }
        void Step(int direction)
        {
            if (picker.ItemCount > 0) Show((picker.Selected + direction + picker.ItemCount) % picker.ItemCount);
        }
        previous.Pressed += () => Step(-1);
        next.Pressed += () => Step(1);
        family.ItemSelected += _ => Filter();
        search.TextChanged += _ => Filter();
        picker.ItemSelected += index => Show((int)index);
        age.ItemSelected += _ => Show(picker.Selected);
        Filter();
        dialog.Confirmed += () =>
        {
            if (picker.ItemCount != 0) Edit(Draft with { Architecture = current });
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
        else if (TraitProblem(selected, trait, Draft.UnrestrictedTraits) is string issue)
        {
            _traitButtons[trait].SetPressedNoSignal(false);
            Notice(issue, true);
            return;
        }
        else
            Edit(Draft with { Traits = [..selected, trait] });
        Notice("");
    }

    private void OpenFlag() => _files.PopupCentered(new Vector2I(760, 540));

    internal void ImportFlag(string path)
    {
        try
        {
            var bytes = NationFlags.ReadFile(path);
            _flagBackground.Color = new Color(Draft.FlagBackground ?? Draft.Accent);
            Edit(Draft with { FlagPng = bytes }, true);
            Notice($"Flag imported from {Path.GetFileName(path)}.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            Notice(ex.Message, true);
        }
    }

    private void Reset()
    {
        _drafts[_seat] = _seat < _catalog.Defaults.Length ? _catalog.Defaults[_seat] with {OriginId=AgeBook.Origins[_seat]} :
            _catalog.CampaignProfiles(WorldSettings.MaximumNations, 2412)[_seat];
        _textures[_seat] = NationFlags.Texture(Draft);
        _boundPresets[_seat] = null;
        Select(_seat);
    }

    private void FillRoster(IEnumerable<NationProfile> preferred, int first, int count)
    {
        var generated = _catalog.CampaignProfiles(WorldSettings.MaximumNations, Random.Shared.Next(), foundings: false);
        var names = new HashSet<string>(_drafts.Take(first).Select(p => p.Name.Trim()), StringComparer.OrdinalIgnoreCase);
        foreach (var profile in preferred.Concat(generated))
        {
            if (!names.Add(profile.Name)) continue;
            _drafts[first] = profile;
            _textures[first] = null!;
            _boundPresets[first] = null;
            if (++first == count) break;
        }
    }

    private void Randomize(bool generate, bool rivalsOnly = false)
    {
        int first = rivalsOnly ? 1 : 0;
        if (first >= SeatCount) return;
        FillRoster(generate ? [] : _library.Shuffle(Random.Shared), first, SeatCount);
        Select(_seat);
        if (rivalsOnly) Notice("Rivals shuffled. Your first nation and world rules are unchanged.");
    }

    private void SavePreset(bool saveNew)
    {
        if (!_canSave) return;
        try
        {
            var profile = Draft.Clean(_catalog);
            Guid? overwrite = saveNew ? null : _boundPresets[_seat];
            Guid saved = _library.Save(overwrite, profile);
            _boundPresets[_seat] = saved;
            _presetFlags.Clear();
            _presetSearch.Text = "";
            RefreshPresets(saved);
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
        _confirm.DialogText = _library.Shared
            ? $"Delete “{preset.Profile.Name}” from the shared nation library for all linked builds?"
            : $"Delete the saved nation “{preset.Profile.Name}”?";
        _confirm.GetOkButton().Text = "Delete preset";
        _confirm.PopupCentered();
    }

    private void DeletePreset(NationPreset preset)
    {
        try
        {
            _library.Remove(preset.Id);
            _presetFlags.Clear();
            for (int i = 0; i < _boundPresets.Length; i++)
                if (_boundPresets[i] == preset.Id) _boundPresets[i] = null;
            RefreshPresets();
            Notice($"Deleted the {preset.Profile.Name} preset.");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            Notice(ex.Message, true);
        }
    }

    private void RefreshPresets(Guid? selected = null)
    {
        string query = _presetSearch.Text.Trim();
        bool Matches(NationPreset item)
        {
            if (_mine.ButtonPressed && item.BuiltIn) return false;
            if (query.Length == 0) return true;
            var p = item.Profile;
            bool Has(string value) => value.Contains(query, StringComparison.OrdinalIgnoreCase);
            return Has(p.Name) || Has(_catalog.Governments[p.Government].Name) ||
                Has(Art.ThemeName(p.Architecture)) || Has(Simulation.DoctrineName(p.Doctrine)) ||
                p.Traits.Any(t => Has(_catalog.Traits[t].Name));
        }

        _visiblePresets = _library.Items.Where(Matches).ToArray();
        _presetSelect.Clear();
        int total = _library.Items.Count();
        _presetCount.Text = _visiblePresets.Length == total ? $"{total} presets" : $"{_visiblePresets.Length} of {total}";
        selected ??= _boundPresets[_seat];
        _presetSelect.Disabled = _visiblePresets.Length == 0;
        if (_presetSelect.Disabled)
            _presetSelect.AddItem(query.Length > 0 ? "No matches" : "No personal presets");
        int index = 0;
        for (int i = 0; i < _visiblePresets.Length; i++)
        {
            var item = _visiblePresets[i];
            var p = item.Profile;
            if (!_presetFlags.TryGetValue(item.Id, out var flag))
                _presetFlags[item.Id] = flag = NationFlags.Thumbnail(p);
            _presetSelect.AddIconItem(flag, p.Name);
            _presetSelect.SetItemTooltip(i, $"{(item.BuiltIn ? "Built-in" : "Personal")}  |  {_catalog.Governments[p.Government].Name}\n" +
                $"{Art.ThemeName(p.Architecture)}  |  {Simulation.DoctrineName(p.Doctrine)}\n" +
                string.Join(", ", p.Traits.Select(t => _catalog.Traits[t].Name)));
            if (selected.HasValue ? item.Id == selected : item.BuiltIn && p.Name == Draft.Name) index = i;
        }
        _presetSelect.Select(index);
        SetPresetButtons();
    }

    private NationPreset? SelectedPreset() => _presetSelect.Selected >= 0 && _presetSelect.Selected < _visiblePresets.Length
        ? _visiblePresets[_presetSelect.Selected] : null;

    private void SetPresetButtons()
    {
        var preset = SelectedPreset();
        _presetSelect.TooltipText = preset is null ? "" : _presetSelect.GetItemTooltip(_presetSelect.Selected);
        _use.Disabled = preset is null;
        _remove.Disabled = !_canSave || preset is null or { BuiltIn: true };
        _save.Disabled = !_canSave;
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
