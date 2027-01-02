using Godot;
using Sovereign.Core;
using Resource = Sovereign.Core.Resource;
using WorldAction = Sovereign.View.Game.WorldAction;

namespace Sovereign.View;

internal sealed class Hud
{
    private Button? _era;
    private ProgressBar? _work;
    private bool _future;
    private readonly Button? _showFuture;
    private readonly ScrollContainer _designScroll;
    private readonly Button _revealDesigns, _findPins, _manageHousing;
    private BuildTab _selectedTab;
    private readonly Button _waitingOnly;
    private readonly Label _emptyQueue;
    private readonly ScrollContainer _queueList;
    private enum BuildTab { Civic, Food, Economy, Defence, Transport, Industry, Monuments, Pinned }

    private readonly Game _game;
    private readonly Dictionary<Resource, Label> _stocks = [], _flows = [];
    private readonly Dictionary<Resource, Button> _ledgers = [];
    private readonly Dictionary<BuildingKind, DesignTile> _build = [];
    private readonly Dictionary<BuildTab, Button> _buildTabs = [];
    private readonly Dictionary<UnitKind, Button> _recruit = [];
    private bool _levies = true;
    private Button? _skipProvisions;
    private readonly Dictionary<int, Button> _speeds = [];
    private readonly Queue<string> _messages = [];
    private readonly PanelContainer _inspector, _queue, _mapCard;
    private ScrollContainer? _siteScroll;
    private readonly HFlowContainer _dispatch;
    private readonly VBoxContainer _details, _queueItems;
    private readonly Label _population, _calendar, _clock, _message, _tax, _title;
    private readonly Label[] _older = new Label[2];
    private readonly Button _mode, _attack, _hold, _formation, _queueButton;
    private readonly Button _autoHousing, _autoWork;
    private readonly Label _crewStatus;
    private readonly Button _foodMap;
    private readonly Button _housingArea;
    private readonly Label _foodStatus;
    private readonly ProgressBar _populationFill;
    private readonly Button _releaseWorkers, _scoutPack;
    private readonly Button _company;
    private readonly Button? _freight, _explore, _patrol;
    private readonly Button _idle;
    private readonly Button[] _groups = new Button[9];
    private readonly PanelContainer _sitePreview;
    private readonly Label _sitePreviewTitle, _sitePreviewDetails;
    private readonly Label _ordersCaption;
    private readonly Label _watchRate;
    private readonly Dictionary<int, (Button Button, ProgressBar Progress)> _queueEntries = [];
    private readonly Minimap _minimap;
    internal void ProfileMap(Action<double> draw) => _minimap.MeasureDraw = draw;
    private readonly Button _density;
    private readonly Label _densityLegend;
    private readonly HBoxContainer _legend;
    private int[] _legendNations = [];
    private readonly TextureRect _inspectedFlag;
    private readonly NationVisuals _visuals;
    private Label? _summary;
    private ProgressBar? _condition;
    private Button? _upgrade, _upgradeAll, _repair;
    private string _selection = "";
    internal BulletinStrip? Bulletins {get;}
    internal Control CivilDock {get;}
    public Control Root { get; }

    public Hud(Node parent, Game game, NationVisuals visuals)
    {
        _game = game;
        _visuals = visuals;
        Root = Ui.Layer(parent);
        var header = Ui.Card(Root, 0, 0, 1, 0, 0, 0, 0, 88);
        header.Name = "CampaignBar";
        var band = Ui.Frame(new("#0a181dfc"),new("#aa905f"),16,8);
        band.SetCornerRadiusAll(0);
        band.SetBorderWidthAll(0);
        band.BorderWidthBottom = 2;
        header.AddThemeStyleboxOverride("panel",band);
        var top = Ui.Row(header, 10);
        var identity = Ui.Row(top, 10);
        identity.Visible = !game.Spectating;
        identity.CustomMinimumSize = new(244,0);
        identity.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        var flagFrame = Ui.Inset(identity, new("#060e13"), 3, 3);
        flagFrame.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        NationFlags.Add(flagFrame, new Vector2(58,39), visuals.Flag(0));
        var nation = Ui.Column(identity, 1);
        nation.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        var realm = Ui.Text(nation, game.Sim.State.Nations[0].Name, 21, Ui.Gold, true);
        Ui.Trim(realm);
        realm.TooltipText = realm.Text;
        realm.MouseFilter = Control.MouseFilterEnum.Pass;
        _population = Ui.Text(nation, "", 13);
        Ui.Trim(_population);
        _population.MouseFilter = Control.MouseFilterEnum.Pass;
        _populationFill = new ProgressBar { MaxValue = 100, ShowPercentage = false, CustomMinimumSize = new(0,4) };
        nation.AddChild(_populationFill);
        _foodStatus = Ui.Text(nation, "", 12, Ui.Green);
        Ui.Trim(_foodStatus);
        _foodStatus.MouseFilter = Control.MouseFilterEnum.Pass;

        var stocks = Ui.Row(top, 1);
        stocks.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        foreach (var resource in Enum.GetValues<Resource>().Where(material => material <= Resource.Gold))
        {
            bool food = resource == Resource.Food && game.Sim.HasFood;
            var tile = Ui.Button(stocks, "", () =>
            {
                if (food) game.ShowFood("Overview");
                else game.ShowStock(resource);
            });
            tile.Name = resource + "Ledger";
            tile.CustomMinimumSize = new(86,68);
            tile.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            var divider = Ui.Style(Colors.Transparent,new("#304347"),0,0,0);
            divider.SetCornerRadiusAll(0);
            divider.BorderWidthLeft = 1;
            tile.AddThemeStyleboxOverride("normal", divider);
            tile.AddThemeStyleboxOverride("hover",Ui.ButtonSkin(new("#1e353a"),Ui.Edge));
            _ledgers[resource] = tile;
            var cell = Ui.Column(tile, 0);
            cell.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect, margin: 2);
            cell.Alignment = BoxContainer.AlignmentMode.Center;
            string caption = resource == Resource.Gold ? "TREASURY" : resource.ToString().ToUpperInvariant();
            var value = Ui.Row(cell, 5);
            value.Alignment = BoxContainer.AlignmentMode.Center;
            Heraldry.Mark(value,resource.ToString(),24);
            var amount = Ui.Text(value,"",22);
            Ui.Emphasize(amount);
            _stocks[resource] = amount;
            Ui.Caption(cell,caption,resource == Resource.Gold ? Ui.Gold : Ui.Muted)
                .HorizontalAlignment = HorizontalAlignment.Center;
            _flows[resource] = Ui.Text(cell, "", 13, Ui.Muted);
            _flows[resource].HorizontalAlignment = HorizontalAlignment.Center;
        }

        var dateBlock = Ui.Column(top, 1);
        dateBlock.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        dateBlock.CustomMinimumSize = new(148,0);
        _calendar = Ui.Text(dateBlock,"",16,Ui.Paper,true);
        _calendar.HorizontalAlignment = HorizontalAlignment.Center;
        _clock = Ui.Caption(dateBlock,"",Ui.Muted);
        _clock.HorizontalAlignment = HorizontalAlignment.Center;
        if (game.Sim.HasAges)
        {
            _era = Ui.Button(dateBlock, "", () => game.ShowResearch());
            _era.ClipText = true;
            _era.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            _era.Icon = Heraldry.Icon("book",15);
            _era.AddThemeFontSizeOverride("font_size",13);
            _era.AddThemeStyleboxOverride("normal",Ui.Style(new("#1d3337"),Ui.Edge,0,4,2));
            _work = new ProgressBar { ShowPercentage = false, MaxValue = 1, Step = .001, CustomMinimumSize = new(0,3) };
            dateBlock.AddChild(_work);
        }
        var system = Ui.Column(top, 4);
        system.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        var speed = Ui.Row(system, 3);
        void Hint(Button button, WorldAction action, string text) =>
            button.MouseEntered += () => button.TooltipText = $"{text} ({game.Shortcut(action)})";
        foreach (int setting in game.Spectating ? new[] { 0, 1, 2, 4, 5, 10, 20, 50, -1 } : new[] { 0, 1, 2, 4 })
        {
            int current = setting;
            var button = Ui.Button(speed, setting switch { 0 => "Ⅱ", -1 => "Uncapped", _ => $"{setting}×" }, () => game.SetSpeed(current),
                setting == 0 ? "Pause / resume" : $"Set speed to {setting}×");
            if (setting == 0) Hint(button, WorldAction.Pause, "Pause / resume");
            button.ToggleMode = true;
            button.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            if (!game.Spectating) button.CustomMinimumSize = new(37,30);
            button.AddThemeFontSizeOverride("font_size",14);
            if (setting == 0)
            {
                var paused = Ui.ButtonSkin(Ui.Gold, Ui.Gold);
                button.AddThemeStyleboxOverride("pressed", paused);
                button.AddThemeStyleboxOverride("hover_pressed", paused);
                button.AddThemeColorOverride("font_pressed_color", Ui.Ink);
                button.AddThemeColorOverride("font_hover_pressed_color", Ui.Ink);
            }
            _speeds.Add(setting, button);
        }
        _watchRate = Ui.Text(system, "", 12, Ui.Muted);
        _watchRate.Visible = game.Spectating;
        if (!game.Spectating)
        {
            var government = Ui.Button(speed, "Government", game.ShowGovernment);
            government.Icon = Heraldry.Icon("crown",18);
            Hint(government, WorldAction.Government, "Manage your government, leaders and laws");
        }
        var inventory = Ui.Button(speed, "All items", game.ShowAllItems,
            "Search national resources, stored goods, livestock and supplies. Includes items with zero stock.");
        inventory.Icon = Heraldry.Icon("stock",18);
        inventory.AddThemeColorOverride("font_color", Ui.Gold);
        var toggles = Ui.Row(system, 2);
        _mode = Ui.Button(toggles, "Political", game.TogglePolitical);
        Hint(_mode, WorldAction.Political, "Political map");
        _mode.ToggleMode = true;
        Hint(Ui.Button(toggles, "Nations", game.ShowNations), WorldAction.Nations, "Review flags, governments and traits");
        Hint(Ui.Button(toggles, "Towns", game.ShowSettlements), WorldAction.Towns, "Find and inspect settlements");
        if (game.Spectating) Ui.Button(toggles, "Housing", game.ShowHousing, "Inspect housing zones and beds");
        if (game.Spectating || game.Sim.State.World.Victory != VictoryMode.Sandbox)
            Hint(Ui.Button(toggles, game.Spectating ? "Observe" : "Victory", game.ShowCampaignResult), WorldAction.Victory, "Campaign conditions and results");
        Ui.Button(toggles, "Menu", game.ToggleMenu, "Pause menu (Esc)");
        foreach (var link in toggles.GetChildren().OfType<Button>())
        {
            Ui.Quiet(link);
            link.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        }

        var reports = Ui.Card(Root, 0, 0, 0, 0, 18, 100, 348, 140, true);
        reports.MouseFilter = Control.MouseFilterEnum.Ignore;
        if(!game.Spectating) Bulletins=new(game,Root,header,reports);
        reports.Name = "Dispatches";
        reports.AddThemeStyleboxOverride("panel", Ui.Frame(new("#0a171ce9"),Ui.Edge,10,6));
        var reportsBody = Ui.Column(reports, 4);
        var dispatchHeader = Ui.Row(reportsBody, 3);
        Ui.Caption(dispatchHeader, "DISPATCHES");
        Ui.Space(dispatchHeader);
        if (!game.Spectating)
        {
            var overview = Ui.Button(dispatchHeader, "Overview", game.ShowOverview, "National overview");
            Ui.Quiet(overview);
            overview.MouseEntered += () => overview.TooltipText = $"National overview [{game.OverviewShortcut}]";
        }
        Ui.Quiet(Ui.Button(dispatchHeader, "Chronicle", game.ShowChronicle));
        _foodMap = Ui.Button(reportsBody,"",()=>game.ShowFoodMap("No food overlay"),"Large rings mean more supply, gold rings indicate low levels and diamonds warn of hazards.");
        _foodMap.Visible = false;
        var entries = Ui.Column(reportsBody, 4);
        entries.Name = "DispatchHistory";
        _message = Ui.Text(entries, "", 14);
        _message.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _message.MaxLinesVisible = 3;
        _message.Name = "LatestDispatch";
        _message.CustomMinimumSize = new(0,20);
        for (int i=0; i<_older.Length; i++)
        {
            var entry = _older[i] = Ui.Text(entries, "", 13, Ui.Muted);
            Ui.Trim(entry);
            entry.Visible = false;
        }
        FoldButton(dispatchHeader, entries, "dispatches", foldsUp: true);

        var bottom = new MarginContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        CivilDock=bottom;
        Root.AddChild(bottom);
        bottom.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        bottom.AddThemeConstantOverride("margin_left", 18);
        bottom.AddThemeConstantOverride("margin_right", 18);
        bottom.AddThemeConstantOverride("margin_bottom", 18);

        var dock = Ui.Column(bottom, 6);
        dock.CustomMinimumSize = new Vector2(848, 0);
        dock.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        dock.SizeFlagsVertical = Control.SizeFlags.ShrinkEnd;
        dock.Visible = !game.Spectating;

        _queue = Ui.PanelCard(dock);
        _queue.SizeFlagsHorizontal = Control.SizeFlags.ShrinkBegin;
        _queue.CustomMinimumSize = new Vector2(454, 0);
        var queueBody = Ui.Column(_queue, 6);
        var queueHeader = Ui.Row(queueBody, 7);
        Heraldry.Mark(queueHeader,"queue",21);
        Ui.Text(queueHeader, "Construction queue", 18, Ui.Gold, true);
        Ui.Space(queueHeader);
        _waitingOnly = Ui.Button(queueHeader, "Waiting only", RefreshQueue,
            "Show sites and grouped routes with no assigned builders.");
        Ui.Tab(_waitingOnly);
        Ui.Button(queueHeader, "Close", ToggleQueue);
        _crewStatus = Ui.Text(queueBody, "", 14, Ui.Green);
        _crewStatus.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _queueList = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        queueBody.AddChild(_queueList);
        _emptyQueue = Ui.Text(queueBody, "", 14, Ui.Muted);
        _queueItems = Ui.Column(_queueList, 4);
        _queueItems.Name = "QueuedSites";
        _queueItems.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _queue.Visible = false;

        _sitePreview = Ui.PanelCard(dock, transparent: true);
        var preview = Ui.Column(_sitePreview, 4);
        var previewHeader = Ui.Row(preview, 7);
        Heraldry.Mark(previewHeader,"hammer",20);
        _sitePreviewTitle = Ui.Text(previewHeader, "", 16, Ui.Gold);
        Ui.Emphasize(_sitePreviewTitle);
        Ui.Space(previewHeader);
        Ui.Button(previewHeader, "Cancel", () =>
        {
            if (game.Placement is BuildingKind kind) game.ChooseBuild(kind);
            else if (game.DrawingHousing) game.ToggleHousingArea();
        }, "Cancel placement (Esc)");
        _sitePreviewDetails = Ui.Text(preview, "", 13, Ui.Muted);
        _sitePreviewDetails.AutowrapMode = TextServer.AutowrapMode.WordSmart;

        var controls = Ui.PanelCard(dock);
        controls.AddThemeStyleboxOverride("panel", Ui.Frame(new("#0c191efc"), Ui.Edge, 10, 7));
        var controlsBody = Ui.Column(controls, 5);
        _dispatch = new HFlowContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        _dispatch.AddThemeConstantOverride("h_separation", 4);
        _dispatch.AddThemeConstantOverride("v_separation", 4);
        controlsBody.AddChild(_dispatch);
        NationFlags.Add(_dispatch, new Vector2(24, 16), visuals.Flag(0));
        _ordersCaption = Ui.Text(_dispatch, "ORDERS", 11, Ui.Gold);
        _attack = Ui.Button(_dispatch, "Attack-move", game.ToggleAttack, "Arm attack-move, then click your destination");
        _attack.ToggleMode = true;
        _hold = Ui.Button(_dispatch, "Hold", game.Hold);
        _formation = Ui.Button(_dispatch, "Line", game.CycleFormation, "Cycle formation. Right-click to adjust frontage, spacing, facing and cohesion.");
        _formation.GuiInput+=e=>{if(e is InputEventMouseButton {Pressed:true,ButtonIndex:MouseButton.Right}) game.ShowFormation();};
        if (game.Sim.HasReconnaissance)
        {
            _explore = Ui.Button(_dispatch, "Explore", game.Explore, "Send a scout to reachable unexplored ground");
            _patrol = Ui.Button(_dispatch, "Patrol", game.TogglePatrol, "Choose a patrol destination");
        }
        _scoutPack = Ui.Button(_dispatch, "Scout packs", game.ShowScoutPacks,
            "Collect up to 60 days of food near a friendly food store. Only scouts in your selection will take food.");
        _scoutPack.Icon = Heraldry.Icon("Food", 16);
        _company = Ui.Button(_dispatch, "Companies", game.ShowCompanies);
        Ui.Button(_dispatch,"Battlefield",game.ToggleBattle,"Open battlefield command with this army");
        var orders = Ui.Button(_dispatch, "Orders", game.ShowSelectedOrders);
        orders.MouseEntered += () => orders.TooltipText = game.CommandVessel is {} ship ?
            ship.SeaBlock ?? $"Sailing orders [{game.OrdersShortcut}] · Edit numbered stops and manage the active leg" :
            $"Orders [{game.OrdersShortcut}] · Ctrl + right-click to escort a worker or focus an enemy";
        _releaseWorkers = Ui.Button(_dispatch, "Release", game.ReleaseWorkers, "Return selected workers to civic assignments");
        if (game.Sim.HasLocalInventories)
            _freight = Ui.Button(_dispatch, "Freight", game.ShowFreight, "Assign selected workers to a depot-to-depot delivery route");
        _dispatch.Visible = false;

        var shortcuts = Ui.Row(controlsBody, 4);
        _idle = Ui.Button(shortcuts, "Idle workers", game.CycleIdleWorker, "Select and centre on the next idle worker");
        _idle.Icon = Heraldry.Icon("crew",20);
        _autoWork = Ui.Button(shortcuts,"Auto work · Off",game.ToggleAutoWork);
        _autoWork.Name = "AutoWork";
        _autoWork.ToggleMode = true;
        _autoWork.Icon = Heraldry.Icon("hammer",21);
        _autoWork.CustomMinimumSize = new(158,32);
        Ui.Accent(_autoWork);
        game.CommandStrip(shortcuts);
        Ui.Space(shortcuts);
        for (int i = 0; i < _groups.Length; i++)
        {
            int number = i + 1;
            _groups[i] = Ui.Button(shortcuts, number.ToString(), () => game.RecallGroup(number));
            _groups[i].CustomMinimumSize = new Vector2(30, 27);
        }

        var catalog = Ui.PanelCard(dock);
        catalog.Name = "BuildPalette";
        catalog.AddThemeStyleboxOverride("panel",Ui.Frame(new("#0d1d22fc"), Ui.Edge, 10, 9));
        FoldButton(shortcuts, catalog, "construction", "Build");
        var catalogBody = Ui.Column(catalog, 6);
        var catalogHeader = Ui.Row(catalogBody, 5);
        var finder = Ui.Button(catalogHeader, "Construction", () => game.ShowBuildingList(null), "Search buildings and favourites");
        finder.Icon = Heraldry.Icon("search",17);
        finder.AddThemeColorOverride("font_color",Ui.Gold);
        Ui.Button(catalogHeader,"Battlefield",game.ToggleBattle,"Enter Battlefield Command or organise the army")
            .Icon = Heraldry.Icon("sword",17);
        Ui.Space(catalogHeader);
        _autoHousing = Ui.Button(catalogHeader, "Auto housing: Off", game.ToggleConstructionAutomation,
            "Allow residents to plan and build their own houses.");
        _autoHousing.ToggleMode = true;
        Ui.Accent(_autoHousing);
        _housingArea = Ui.Button(catalogHeader, "Housing area", game.ToggleHousingArea, "Drag to designate where automatic housing is built");
        _housingArea.ToggleMode = true;
        var housing = Ui.Button(catalogHeader, "Housing", game.ShowHousing, "Manage housing zones and available beds");
        housing.MouseEntered += () => housing.TooltipText = $"Manage housing zones and available beds [{game.HousingShortcut}]";
        _queueButton = Ui.Button(catalogHeader, "Queue", ToggleQueue, "Show or hide your construction sites");
        _queueButton.Name = "ConstructionQueue";
        _queueButton.ToggleMode = true;
        _queueButton.Icon = Heraldry.Icon("queue",16);

        if(game.Sim.HasAges)
        {
            _showFuture = Ui.Button(catalogHeader,"Later",ToggleFuture,"Include locked buildings. Select a design to open its research path.");
            _showFuture.ToggleMode = true;
            _showFuture.Icon = Heraldry.Icon("book",16);
        }
        var tabs = Ui.Row(catalogBody, 3);
        foreach (var category in Enum.GetValues<BuildTab>())
        {
            var tab = Ui.Button(tabs, category.ToString(), () => OpenBuildTab(category));
            Ui.Tab(tab);
            tab.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            tab.CustomMinimumSize = new(0, 30);
            tab.AddThemeFontSizeOverride("font_size",14);
            tab.Icon = Heraldry.Icon(category switch
            {
                BuildTab.Civic => "hall", BuildTab.Food => "Food", BuildTab.Economy => "Gold",
                BuildTab.Defence => "shield", BuildTab.Transport => "ship", BuildTab.Industry => "factory",
                BuildTab.Pinned => "crown", _ => "temple"
            }, 17);
            if (category == BuildTab.Pinned)
                tab.TooltipText = "Right-click a design to pin or unpin it here. Shares your Construction catalogue pins.";
            _buildTabs.Add(category, tab);
        }
        // All tabs use the same controls so pins retain costs, research paths and placement state.
        var page = new GridContainer { Columns = 4, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            MouseFilter = Control.MouseFilterEnum.Ignore };
        page.AddThemeConstantOverride("h_separation", 5);
        page.AddThemeConstantOverride("v_separation", 5);
        _designScroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        catalogBody.AddChild(_designScroll);
        _designScroll.AddChild(page);
        _revealDesigns = Ui.Button(page, "Show future designs", ToggleFuture, "See future designs and their requirements.");
        _revealDesigns.CustomMinimumSize = new(180,48);
        _revealDesigns.Icon = Heraldry.Icon("book",18);
        _revealDesigns.AddThemeColorOverride("font_color",Ui.Gold);
        _findPins = Ui.Button(page, "Find designs to pin", () => game.ShowBuildingList(null),
            "Pin designs in the catalogue or right-click a tile in another tab.");
        _findPins.CustomMinimumSize = new(180,48);
        _findPins.Icon = Heraldry.Icon("search",18);
        foreach (var kind in Enum.GetValues<BuildingKind>().Where(game.Sim.Rules.Buildings.ContainsKey))
        {
            var rule = game.Sim.Rules.Buildings[kind];
            var button = Ui.Button(page, rule.Name, () => game.ChooseBuild(kind));
            button.Name = "Design" + kind;
            button.GuiInput += input =>
            {
                if (input is not InputEventMouseButton { ButtonIndex: MouseButton.Right, Pressed: true } || game.Spectating) return;
                button.AcceptEvent();
                game.ToggleDesignPin(kind);
            };
            _build.Add(kind, new DesignTile(button,kind,rule.Cost));
        }
        _manageHousing = Ui.Button(page, "Manage housing", game.ShowHousing);
        _manageHousing.Icon = Heraldry.Icon("crew",19);
        _buildTabs[BuildTab.Civic].SetPressedNoSignal(true);

        var treasury = Ui.Card(Root, 1, 0, 1, 0, -309, 100, -18, 146);
        treasury.Name = "WageTax";
        treasury.AddThemeStyleboxOverride("panel",Ui.Frame(new("#0c1b20f5"),Ui.Edge,11,6));
        treasury.Visible = !game.Spectating;
        var t = Ui.Row(treasury, 9);
        Heraldry.Mark(t, "Gold", 18);
        Ui.Caption(t,"WAGE TAX",Ui.Muted);
        _tax = Ui.Text(t, "", 14);
        _tax.VerticalAlignment = VerticalAlignment.Center;
        Ui.Emphasize(_tax);
        float ceiling = game.Sim.Policy(0).Government.MaxTax;
        var slider = new HSlider { MinValue = 0, MaxValue = Mathf.RoundToInt(ceiling * 100), Step = 1,
            Value = game.Sim.State.Nations[0].Tax * 100, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            TooltipText = $"Share of wages returned to the treasury. Government ceiling {ceiling:0%}." };
        slider.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        slider.ValueChanged += value => game.Sim.SetTax(0, (float)value / 100);
        t.AddChild(slider);

        _inspector = Ui.Card(Root, 1, 0, 1, 0, -309, 154, -18, 200);
        _inspector.Name = "SelectionInspector";
        _details = Ui.Column(_inspector, 7);
        var inspected = Ui.Row(_details);
        _inspectedFlag = NationFlags.Add(inspected, new Vector2(32, 21));
        _title = Ui.Text(inspected, "", 20, Ui.Gold, true);
        Ui.Trim(_title);
        _title.MouseFilter = Control.MouseFilterEnum.Pass;
        _title.MouseEntered += () => _title.TooltipText = _title.Text;
        _inspector.Visible = false;

        var mapCard = _mapCard = Ui.PanelCard(bottom);
        mapCard.SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd;
        mapCard.SizeFlagsVertical = Control.SizeFlags.ShrinkEnd;
        mapCard.Name = "MapPanel";
        mapCard.AddThemeStyleboxOverride("panel", Ui.Frame(new("#0b181dfb"),Ui.Edge,9,8));
        var mapBody = Ui.Column(mapCard, 5);
        var mapHead = Ui.Row(mapBody);
        Heraldry.Mark(mapHead,"compass",21);
        Ui.Caption(mapHead, "WORLD MAP");
        var seed = Ui.Text(mapHead, $"SEED {game.Sim.State.Seed}", 11, Ui.Muted);
        seed.ClipText = true;
        seed.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        seed.HorizontalAlignment = HorizontalAlignment.Right;
        seed.TooltipText = seed.Text;
        _minimap = new Minimap();
        var zoomMap = Ui.Button(mapHead, "1x", _minimap.CycleZoom,
            "Cycle minimap zoom. Scroll over the map to zoom, click or drag to move the camera.\nDiamonds are town halls, bright dots are troops and triangles are ships.");
        zoomMap.Name = "MinimapZoom";
        _minimap.ZoomChanged += zoom => zoomMap.Text = $"{zoom}x";
        _minimap.SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter;
        mapBody.AddChild(_minimap);
        _minimap.Bind(game.Sim, game.Camera, visuals);
        _minimap.Pan += p => game.Camera.Focus(p);
        game.BindNavigation(_minimap, _groups, mapHead);
        _legend = Ui.Row(mapBody, 9);
        var mapModes = Ui.Row(mapBody, 5);
        _density = Ui.Button(mapModes, "Density", game.CyclePopulationMap, "Cycle residents, people present, and the normal map");
        _density.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _density.ToggleMode = true;
        Ui.Button(mapModes, "Towns", game.ShowSettlements, "Find and focus a settlement");
        _densityLegend = Ui.Text(mapBody, "", 12, Ui.Paper);
        _densityLegend.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        _densityLegend.Visible = false;

        var home = game.Sim.State.Nations[0];
        if (game.Spectating)
            Log("Double-click a citizen to follow them. Open Observe to change perspective.");
        else if (game.Sim.State.Tick == 0)
            Log($"{home.Name} founded. Select workers, then right-click trees, ore, berries or a completed farm.");
        else
        {
            Log($"{home.Name} · {game.Sim.Date} · {game.Sim.Population(0)} residents");
            if (home.MealCoverage < .99f)
                Log($"Last meal · {home.MealCoverage:P0} served. Check farms and food deliveries.");
        }
        RefreshShortcuts();
        Refresh(true);
    }

    private static void FoldButton(Node parent, Control panel, string topic, string caption = "", bool foldsUp = false)
    {
        var button = Ui.Button(parent,caption,() => panel.Visible = !panel.Visible);
        button.Name = "Fold" + panel.Name.ToString();
        button.CustomMinimumSize = new(29,28);
        button.AddThemeFontSizeOverride("font_size",14);
        void Sync()
        {
            button.Icon = Heraldry.Icon(panel.Visible != foldsUp ? "fold" : "unfold",14);
            button.TooltipText = $"{(panel.Visible ? "Hide" : "Show")} {topic}";
        }
        panel.VisibilityChanged += Sync;
        Sync();
    }

    private static BuildTab CategoryOf(BuildingKind kind) => kind switch
    {
        BuildingKind.GatheringCamp or BuildingKind.HuntingCamp or BuildingKind.Granary or
        BuildingKind.Farm or BuildingKind.Farmhouse or BuildingKind.Pasture or BuildingKind.Windmill => BuildTab.Food,
        BuildingKind.VehiclePlant or BuildingKind.Forge or BuildingKind.RoboticsWorks or BuildingKind.Substation => BuildTab.Industry,
        BuildingKind.Spaceport or BuildingKind.Airfield => BuildTab.Transport,
        BuildingKind.Bank or BuildingKind.PrintingHouse => BuildTab.Economy,
        BuildingKind.Observatory => BuildTab.Monuments,
        BuildingKind.LumberCamp or BuildingKind.TreeFarm or BuildingKind.Quarry or BuildingKind.IronMine or BuildingKind.Warehouse or BuildingKind.Marketplace => BuildTab.Economy,
        BuildingKind.Barracks or BuildingKind.Watchtower or BuildingKind.Wall or BuildingKind.Gate => BuildTab.Defence,
        BuildingKind.Road or BuildingKind.Dock or BuildingKind.Shipyard or BuildingKind.FreightStation => BuildTab.Transport,
        BuildingKind.CharcoalKiln or BuildingKind.Foundry or BuildingKind.Toolworks or BuildingKind.TextileMill or
            BuildingKind.PowerStation => BuildTab.Industry,
        BuildingKind.TerracedReservoir or BuildingKind.MeridianObservatory or BuildingKind.HarbourBeacon or BuildingKind.HallOfRecords => BuildTab.Monuments,
        _ => BuildTab.Civic
    };

    private void ToggleFuture()
    {
        _future = !_future;
        _showFuture?.SetPressedNoSignal(_future);
        Refresh();
    }

    private void OpenBuildTab(BuildTab selected)
    {
        _selectedTab = selected;
        foreach (var (category, tab) in _buildTabs) tab.SetPressedNoSignal(category == selected);
        _designScroll.ScrollVertical = 0;
        RefreshDesigns();
        if (_game.Placement is BuildingKind placement && !_build[placement].Button.Visible)
            _game.ChooseBuild(placement);
    }

    internal void DesignPinChanged(BuildingKind kind)
    {
        RefreshDesigns();
        if (_selectedTab == BuildTab.Pinned && _game.Placement == kind && !_build[kind].Button.Visible)
            _game.ChooseBuild(kind);
    }

    private void RefreshDesigns()
    {
        var sim = _game.Sim;
        var nation = sim.State.Nations[Math.Max(0, sim.ObservationNation)];
        bool pins = _selectedTab == BuildTab.Pinned;
        _manageHousing.Visible = _selectedTab == BuildTab.Civic;
        int visible = _manageHousing.Visible ? 1 : 0;
        float constructionSpeed = sim.Policy(0).Factor(NationEffect.Construction);
        foreach (var (type, tile) in _build)
        {
            var button = tile.Button;
            bool pinned = nation.FavouriteBuildings.Contains(type);
            if (pins ? !pinned : CategoryOf(type) != _selectedTab)
            {
                button.Visible = false;
                continue;
            }
            string? research = sim.HasAges ? sim.BuildLock(nation.Id, type) : null;
            button.Visible = pins || _future || research == null;
            if (!button.Visible) continue;
            visible++;
            var rule = sim.Rules.Buildings[type];
            string? reason = research ?? (type == BuildingKind.FreightStation && !sim.HasLocalInventories
                ? "Requires local inventories" : rule.Technology is string topic && !nation.Research.Completed.Contains(topic)
                    ? $"Requires {sim.Rules.Technologies[topic].Name}" : null);
            button.SetPressedNoSignal(type == _game.Placement);
            button.Disabled = reason != null && research == null;
            button.Text = research != null ? "◇ " + rule.Name : sim.HasAges && !sim.Studies(nation.Id).PreserveDesigns
                ? sim.DesignName(type, sim.CurrentAge(nation.Id)) : rule.Name;
            tile.Update(nation, reason, pinned);
            var heading = reason == null ? button.Text : $"{button.Text} · {reason}";
            button.TooltipText = $"{heading}\n{SiteDescription(type,rule.Description)}\n{Ui.Cost(rule.Cost)} · {rule.Seconds / constructionSpeed:0.#}s with {rule.Builders} builders" +
                (pinned ? "\nRight-click to unpin." : "\nRight-click to pin.");
        }
        _findPins.Visible = pins && visible == 0;
        _revealDesigns.Visible = !pins && visible == 0 && sim.HasAges;
        _designScroll.CustomMinimumSize = new(0, visible <= 4 ? 48 : 101);
    }

    public void Log(string message)
    {
        if (_messages.LastOrDefault() == message)
            return;
        _messages.Enqueue(message);
        if (_messages.Count > 3) _messages.Dequeue();
        _message.Text = message;
        var history = _messages.Reverse().Skip(1).ToArray();
        for (int i=0; i<_older.Length; i++)
        {
            _older[i].Visible = i < history.Length;
            if (i < history.Length) _older[i].Text = "•   " + history[i].Replace('\n',' ');
        }
    }

    public void ReadDensity(int[]? count)
    {
        string scale = $"Day {_game.Sim.Day} · blue low, gold high";
        if (count is null)
            _densityLegend.Text = scale + "\nPoint at land to count nearby.";
        else if (_game.DensityMode == PopulationMap.Residents)
            _densityLegend.Text = scale + $"\nHomes within 12 m: {count[(int)PopulationPresence.Resident]} residents";
        else
            _densityLegend.Text = scale + $"\nPeople within 12 m: {count.Sum()}\n" +
                $"{count[(int)PopulationPresence.Military]} military · {count[(int)PopulationPresence.Traveller]} travelling\n" +
                $"{count[(int)PopulationPresence.Passenger]} sailing · {count[(int)PopulationPresence.DockedPassenger]} docked";
    }

    public void RefreshShortcuts()
    {
        _selection = ""; // Rebuild selection buttons that include a binding, e.g. Railways.
        for (int i = 0; i < _groups.Length; i++)
        {
            _groups[i].TooltipText = _game.GroupHint(i + 1);
        }
        foreach (var (speed, button) in _speeds)
            if (speed > 0) button.TooltipText = _game.SpeedHint(speed);
        _attack.Text = $"Attack-move [{_game.Shortcut(WorldAction.Attack)}]";
        _hold.Text = $"Hold [{_game.Shortcut(WorldAction.Hold)}]";
        _company.Text = $"Companies [{_game.Shortcut(WorldAction.Companies)}]";
        _releaseWorkers.Text = $"Release [{_game.Shortcut(WorldAction.Release)}]";
        if (_explore is not null) _explore.Text = $"Explore [{_game.Shortcut(WorldAction.Explore)}]";
        if (_patrol is not null) _patrol.Text = $"Patrol [{_game.Shortcut(WorldAction.Patrol)}]";
        if (_freight is not null) _freight.Text = $"Freight [{_game.Shortcut(WorldAction.Freight)}]";
    }

    // Large stockpiles should never push the speed and menu controls off screen.
    private string SiteDescription(BuildingKind kind,string original) => kind switch
    {
        BuildingKind.Wall => "Drag to plan a wall. Start on an existing section to extend it. Leave an opening or place a gate for access.",
        BuildingKind.Gate => "Place in a gap or on a friendly wall. Workers build the gate. Allies can pass when open.",
        BuildingKind.Watchtower => "Place on open ground or replace a friendly wall. Staff the tower after construction to defend the area.",
        _ when !_game.Sim.HasFood => original,
        BuildingKind.Farm=>"Plant, tend and harvest crops. Set seed reserves, irrigation and rotation under Food → Agriculture.",
        BuildingKind.Pasture=>"House and breed livestock. Set the herd size and grazing area under Food → Livestock.",
        BuildingKind.Farmhouse=>"Receive harvests and animal products. Add stores or workshops under Food → Processing.",
        BuildingKind.GatheringCamp=>"Organise foraging. Select a worker and right-click a wild plant, or mark foraging grounds under Food → Hunting.",
        BuildingKind.HuntingCamp=>"Support local hunts. Set quotas and safe hunting grounds under Food → Hunting.",
        BuildingKind.TownHall or BuildingKind.Warehouse or BuildingKind.Granary=>original+" Manage food and equipment from the Food tile.",
        _=>original
    };

    private static string LedgerValue(double amount, bool rate = false)
    {
        double magnitude = Math.Abs(amount);
        if (magnitude >= 1_000_000_000) return $"{amount / 1_000_000_000:0.#}B";
        if (magnitude >= 1_000_000) return $"{amount / 1_000_000:0.#}M";
        if (magnitude >= (rate ? 1_000 : 10_000)) return $"{amount / 1_000:0.#}k";
        return rate ? $"{amount:0.#}" : $"{amount:0}";
    }

    public void Refresh(bool selection = false)
    {
        var sim = _game.Sim;
        RefreshMinimapLegend(sim);
        _foodMap.Visible=_game.ActiveFoodLayer!=null;
        if(_foodMap.Visible)_foodMap.Text=_game.ActiveFoodLayer+"   ×";
        var nation = sim.State.Nations[Math.Max(0, sim.ObservationNation)];
        _watchRate.Visible = _game.Spectating;
        _watchRate.Text =
            $"{(sim.ObservationNation < 0 ? "All nations" : nation.Name)} · {_game.SpectatorRate / sim.Rules.TickRate:0.0}× achieved";
        int idle = sim.IdleWorkers(0).Count();
        _idle.Text = $"Idle workers [{_game.Shortcut(WorldAction.Idle)}]  {idle}";
        _idle.Disabled = idle == 0;
        _game.RefreshNavigation();
        foreach (var resource in _stocks.Keys)
        {
            int i = (int)resource;
            double balance = resource == Resource.Gold
                ? sim.ObservationNation < 0 ? sim.State.Nations.Sum(n => n.Treasury) : nation.Treasury
                : sim.ObservationNation < 0 ? sim.State.Nations.Sum(n => n.Amount(resource)) : nation.Amount(resource);
            string total = LedgerValue(balance);
            var amount = _stocks[resource];
            if (amount.Text != total)
            {
                amount.Text = total;
                amount.AddThemeFontSizeOverride("font_size",total.Length <= 4 ? 22 : total.Length <= 5 ? 18 : 15);
            }
            double change = nation.Production[i] - nation.Consumption[i];
            _flows[resource].Text = sim.ObservationNation < 0 ? "World total" :
                sim.Day == 1 ? "—" : $"{(change >= .05 ? "+" : "")}{LedgerValue(change,true)} / day";
            _flows[resource].AddThemeColorOverride("font_color",sim.ObservationNation < 0 || Math.Abs(change) < .05 ?
                Ui.Muted : change < 0 ? Ui.Red : Ui.Green);
            string capacity = resource == Resource.Gold ? "Treasury" : $"Capacity {sim.Storage(nation.Id, resource):0}";
            if (sim.Day == 1 && sim.ObservationNation >= 0 && resource is Resource.Wood or Resource.Stone or Resource.Iron)
                _flows[resource].Text = $"of {LedgerValue(sim.Storage(nation.Id,resource))}";
            string history = sim.Day == 1 ? "First daily report pending" :
                $"Yesterday   +{nation.Production[i]:N2}   −{nation.Consumption[i]:N2}";
            string tip = sim.ObservationNation < 0 ? $"{resource} · World total {balance:N2}" :
                $"{resource} {balance:N2}  ·  {capacity}\n{history}";
            if(resource==Resource.Food&&sim.HasFood&&sim.ObservationNation>=0)
            {
                var days=sim.FoodRisk(nation.Id);
                if (sim.Day == 1) _flows[resource].Text = $"{days:0.#} days";
                if (days < 4)
                {
                    _flows[resource].Text = $"! {days:0.#} days left";
                    _flows[resource].AddThemeColorOverride("font_color",Ui.Red);
                }
                tip += $"\nFood cover {days:0.#} days\nOpen Food and agriculture";
            }
            if (resource == Resource.Gold && sim.ObservationNation >= 0 && sim.Day > 1)
                tip += $"\nOutside market earnings yesterday {nation.Money.LastMarketIncome:N2} gold" +
                    $"\nCurrent rate {sim.MarketRate(nation):P0} · Full reserve {sim.MarketReserve(nation):N0} gold" +
                    "\nOutside income tapers above 75% of reserve. Sales and taxes continue.";
            _ledgers[resource].TooltipText = tip + (resource == Resource.Food && sim.HasFood ?
                sim.ObservationNation < 0 ? "\nOpen Food and agriculture" : "" : "\nOpen in All items");
        }
        var people = sim.State.Citizens.Values.Where(c => c.Nation == 0).ToArray();
        int beds = sim.Beds(0);
        _population.Text = $"{people.Length} / {beds} beds   ·   {sim.Wellbeing(0):0}% happy";
        _populationFill.Value = Math.Clamp(people.Length / (double)Math.Max(1, beds) * 100, 0, 100);
        _population.AddThemeColorOverride("font_color", people.Length > beds ? Ui.Red : Ui.Paper);
        string reserve = $"Food reserve {sim.FoodDays(0, people.Length):0.#} days";
        string pressure = people.Length > beds ? $"{people.Length - beds} beds short" : "";
        _foodStatus.Text = people.Length > beds
            ? nation.MealCoverage < .99f ? $"Meals {nation.MealCoverage:P0} · {pressure}" : $"Overcrowded · {pressure}"
            : nation.MealCoverage < .99f ? $"Rations {nation.MealCoverage:P0}" : reserve;
        _foodStatus.TooltipText = _foodStatus.Text == reserve ? reserve : $"{_foodStatus.Text}\n{reserve}";
        _foodStatus.AddThemeColorOverride("font_color", nation.MealCoverage < .99f || people.Length > beds ? Ui.Red : Ui.Green);
        _population.TooltipText = $"{people.Length} residents · {beds} beds · {people.Count(c => sim.CanOrder(c, 0))} workers · {people.Count(c => !c.Adult)} children\n" +
            $"{people.Count(c => c.Workplace != 0 || c.WorkOrder == WorkerOrder.Gather)} employed · {people.Count(c => c.Unit is not null)} military";
        int minute = (int)(sim.Calendar % 1 * 1440);
        _calendar.Text = $"Year {sim.Date.Year}  ·  Day {sim.Date.DayOfYear}";
        _clock.Text = $"{minute / 60:00}:{minute % 60:00}    {(_game.Speed == 0 ? "PAUSED" : _game.Speed < 0 ? "UNCAPPED" : _game.Speed + "×")}";
        _clock.AddThemeColorOverride("font_color", _game.Speed == 0 ? Ui.Gold : Ui.Muted);
        _tax.Text = sim.PolicyActive(nation.Id, CivicPolicy.WageRelief)
            ? $"{nation.Tax:P0} → {sim.EffectiveWageTax(nation.Id):P1}" : $"{nation.Tax:P0}";
        foreach (var (speed, button) in _speeds) button.SetPressedNoSignal(speed == _game.Speed);
        if(_era!=null&&_work!=null&&nation.Knowledge is {} knowledge)
        {
            string? goal=nation.Research.Queue.FirstOrDefault();
            var study=goal==null?null:sim.Rules.Technologies[goal];
            _era.Text=$"{knowledge.Age} · "+(knowledge.Commissioned?"Advancing":study?.Name??AgeBook.Name(knowledge.Age));
            _era.TooltipText=sim.StudySummary(nation.Id);
            _work.Value=knowledge.Commissioned?knowledge.Transition/sim.ProjectWork(nation.Id):
                goal!=null?nation.Research.Progress.GetValueOrDefault(goal)/study!.Work:0;
        }
        RefreshDesigns();
        _autoHousing.Text = nation.ConstructionAutomation ? "Auto housing: On" : "Auto housing: Off";
        _autoHousing.SetPressedNoSignal(nation.ConstructionAutomation);
        bool paused = nation.Administration.Paused;
        _autoWork.SetPressedNoSignal(nation.StaffManualConstruction);
        _autoWork.Text = !nation.StaffManualConstruction ? "Auto work · Off" : paused ? "Auto work · Paused" : "Auto work · On";
        _autoWork.TooltipText = "Send free workers to sites and upgrades you order. No new buildings are placed.\n" +
            "Manual orders, held workers, crew locks, reserves and town rules take precedence.\n" +
            (paused ? "Resume automation in Overview." : "Select a held worker and choose Release to make them available.");
        _housingArea.SetPressedNoSignal(_game.DrawingHousing);
        RefreshQueue();
        _mode.SetPressedNoSignal(_game.Political);
        _density.Text = _game.DensityMode switch
        {
            PopulationMap.Residents => "Residents", PopulationMap.Present => "People present", _ => "Density"
        };
        _density.SetPressedNoSignal(_game.DensityMode != PopulationMap.Off);
        _densityLegend.Visible = _game.DensityMode != PopulationMap.Off;
        float mapSide = _inspector.Visible || _densityLegend.Visible ? 190 :
            Math.Clamp(MathF.Round(Root.Size.Y * .275f), 212, 280);
        _minimap.CustomMinimumSize = new Vector2(mapSide, mapSide);
        _minimap.Political = _game.Political;
        _minimap.QueueRedraw();
        var vessel = _game.CommandVessel;
        _dispatch.Visible = _game.Soldiers.Count > 0 || _game.Workers.Count > 0 || vessel != null;
        _ordersCaption.Text = vessel != null ? _game.CourseLabel(vessel) :
            _game.HoveredConstruction is Building target ? $"BUILD {sim.Rules.Buildings[target.Kind].Name.ToUpperInvariant()}" :
            _game.HoveredResource is { Ruin: > 0 } salvage ? $"SALVAGE {salvage.Resource.ToString().ToUpperInvariant()}" :
            _game.HoveredResource is GatherSource gather ? $"GATHER {gather.Resource.ToString().ToUpperInvariant()}" :
            _game.Workers.Count > 0 ? $"{_game.Workers.Count} WORKERS" : "ORDERS";
        _releaseWorkers.Visible = _game.Workers.Count > 0;
        if (_freight is not null) _freight.Visible = _game.Workers.Count > 0;
        _attack.Visible = _hold.Visible = _formation.Visible = _game.Soldiers.Count > 0;
        _company.Visible = _game.Soldiers.Count > 0;
        if (_patrol is not null) _patrol.Visible = _game.Soldiers.Count > 0;
        bool scouts = !_game.Spectating && _game.Soldiers.Any(id => sim.State.Citizens.GetValueOrDefault(id)?.Unit == UnitKind.Scout);
        if (_explore is not null) _explore.Visible = scouts;
        _scoutPack.Visible = scouts;
        _attack.SetPressedNoSignal(_game.AttackArmed);
        _hold.Disabled = _game.Soldiers.Count == 0;
        _formation.Text = $"{_game.Formation} [{_game.Shortcut(WorldAction.Formation)}]";
        _sitePreview.Visible = _game.Placement is not null || _game.DrawingHousing;
        if (_game.Placement is BuildingKind kind)
        {
            var rule = sim.Rules.Buildings[kind];
            int queued = _game.InfrastructureDraft.Count;
            var cost = queued > 0 ? rule.Cost.ToDictionary(item => item.Key, item => item.Value * queued) : rule.Cost;
            _sitePreviewTitle.Text = $"{(queued > 0 ? $"{queued} × " : "")}{rule.Name} · {Ui.Cost(cost)}";
            bool valid = (_game.InfrastructureProblem ?? _game.PlacementMessage) is null;
            string status = _game.PlacementPoint is null ? kind is BuildingKind.Road or BuildingKind.Wall ? "Drag on the map to plan a route" : "Click the map to place" :
                valid ? "✓  Site available" : $"×  {_game.PlacementMessage}";
            if (_game.InfrastructureProblem is string obstruction) status = $"×  {obstruction}";
            else if (queued > 0) status = "✓  Release to queue the marked sections";
            var details = new List<string> { status };
            if (_game.PlacementPoint is Point p)
            {
                if (valid && sim.ReplacementWall(0, kind, p) is { } wall)
                    details[0] = $"Replace wall #{wall.Id} with {rule.Name}. The wall opens during construction.";
                else if (valid && kind is BuildingKind.Gate or BuildingKind.Watchtower)
                    details.Add("Aim at a friendly wall to replace it");
                if (kind == BuildingKind.Wall)
                    details.Add(sim.State.Nations[0].StaffManualConstruction ? "Auto work on" : "Send builders or turn on Auto work");
                if (kind != BuildingKind.Watchtower && sim.BuildingFootprint(kind, p) != null)
                    details.Add("Blue lines mark road clearance");
                if (kind is BuildingKind.Farm or BuildingKind.Pasture && sim.VisibilityAt(sim.ObservationNation, p) != Sight.Unexplored)
                    details.Add($"Fertility {sim.Terrain.Fertility(p):P0} · requires 31%");
                if (kind == BuildingKind.Road && sim.RoadSnap(0, p) is not null) details.Add("Snaps to an entrance");
                if (rule.DropOff is Resource drop) details.Add($"{drop} drop-off · 9 m preference in depot choice");
                if (rule.Range > 0) details.Add($"Defence range {rule.Range:0.#} m");
            }
            _sitePreviewDetails.Text = string.Join("  ·  ", details);
            _sitePreviewDetails.AddThemeColorOverride("font_color", valid ? Ui.Paper : Ui.Red);
        }
        else if (_game.DrawingHousing)
        {
            _sitePreviewTitle.Text = _game.FoodAreaLabel ?? "Housing area";
            _sitePreviewDetails.Text = _game.HousingDraft is HousingZone draft
                ? $"{draft.Max.X - draft.Min.X:0.#} × {draft.Max.Y - draft.Min.Y:0.#} m\n{(_game.FoodAreaLabel!=null?"Release to confirm the boundary.":_game.HousingPreview)}"
                : "Drag on the map to draw the boundaries. Esc cancels.";
            _sitePreviewDetails.AddThemeColorOverride("font_color", Ui.Muted);
        }
        Inspect(selection);
    }

    private void RefreshMinimapLegend(Simulation sim)
    {
        var known = sim.State.Nations.Where(n => sim.KnowsNation(sim.ObservationNation, n.Id)).ToArray();
        var ids = known.Select(nation => nation.Id).ToArray();
        if (_legendNations.SequenceEqual(ids)) return;
        _legendNations = ids;
        Ui.Clear(_legend);
        foreach (var nation in known.Take(4))
        {
            var flag = Ui.Button(_legend, "", () =>
            {
                if (sim.KnownCapital(sim.ObservationNation, nation.Id) is KnownStructure capital) _game.Camera.Focus(capital.Position);
                else _game.ShowNations();
            }, nation.Name);
            flag.Icon = _visuals.Flag(nation.Id);
            flag.ExpandIcon = true;
            flag.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            flag.CustomMinimumSize = new Vector2(0, 29);
            flag.AddThemeConstantOverride("icon_max_width", 26);
        }
        if (known.Length > 4) Ui.Button(_legend, $"+{known.Length - 4}", _game.ShowNations, "Open the national directory");
    }

    private void ToggleQueue()
    {
        _queue.Visible = !_queue.Visible;
        RefreshQueue();
    }

    private void RefreshQueue()
    {
        var sim = _game.Sim;
        var sites = sim.State.Buildings.Values.Where(b => b.Nation == 0 && Simulation.NeedsConstruction(b))
            .OrderByDescending(b => b.Priority).ThenBy(b => b.Id).ToArray();
        var queued = new List<(int Site, string Label, float Progress, bool Waiting)>();
        var grouped = new HashSet<int>();
        foreach (var site in sites)
        {
            if (site.Improvement is BuildingImprovement work)
                queued.Add((site.Id, $"{work.Kind} {sim.Rules.Buildings[site.Kind].Name} · {work.Progress:P0} · Crew {sim.Builders(site)}/{sim.ConstructionCrewLimit(site)}",
                    work.Progress, sim.Builders(site) == 0));
            else if (!Simulation.IsRouteSegment(site.Kind) && site.Kind != BuildingKind.Watchtower)
                queued.Add((site.Id, $"{sim.Rules.Buildings[site.Kind].Name} #{site.Id}   {site.Progress:P0}   ·   Crew {sim.Builders(site)}/{sim.StaffingLimit(site)}" +
                    (site.Priority > 0 ? "   ↑" : ""), site.Progress, sim.Builders(site) == 0));
            else if (!grouped.Contains(site.Id))
            {
                var route = sim.RoadRoute(site).ToArray();
                grouped.UnionWith(route.Select(segment => segment.Id));
                string name = site.Kind == BuildingKind.Road ? "Road route" : "Fortifications";
                if (route.Length == 1 && site.Kind == BuildingKind.Watchtower) name = "Watchtower";
                int crews = route.Where(segment => !segment.Complete).Sum(sim.Builders);
                queued.Add((site.Id, $"{name}   {route.Count(segment => segment.Complete)}/{route.Length} built   ·   Crew {crews}",
                    route.Average(segment => segment.Progress), crews == 0));
            }
        }
        _queueButton.Text = $"Queue ({queued.Count})";
        _queueButton.SetPressedNoSignal(_queue.Visible);
        if (!_queue.Visible) return;
        var home = sim.State.Nations[0];
        int active = sites.Sum(sim.Builders);
        int waiting = queued.Count(entry => entry.Waiting);
        if (_waitingOnly.ButtonPressed) queued.RemoveAll(entry => !entry.Waiting);
        _queueList.Visible = queued.Count > 0;
        _emptyQueue.Visible = queued.Count == 0;
        _emptyQueue.Text = sites.Length == 0 ? "No sites queued. Choose a design to start building." : "All projects have a crew.";
        _queueList.CustomMinimumSize = new(0, Math.Min(3, queued.Count) * 41);
        _crewStatus.Visible = sites.Length > 0;
        _crewStatus.AddThemeColorOverride("font_color",waiting > 0 ? Ui.Gold : Ui.Green);
        _crewStatus.Text = $"{active} {(active == 1 ? "builder" : "builders")}  ·  {waiting} awaiting a crew  ·  {home.Administration.FreeWorkers} reserved";
        if (home.Administration.Paused) _crewStatus.Text += "\nAutomation paused in Overview.";
        else if (waiting > 0 && !home.StaffManualConstruction && sites.Any(b => (!b.Complete || b.Improvement?.Kind == ImprovementKind.Upgrade) && sim.Builders(b) == 0))
            _crewStatus.Text += "\nTurn on Auto work or send a crew to a site.";
        if (!_queueEntries.Keys.SequenceEqual(queued.Select(entry => entry.Site)))
        {
            Ui.Clear(_queueItems);
            _queueEntries.Clear();
            foreach (var entry in queued)
            {
                var button = Ui.Button(_queueItems, "", () => _game.FocusSite(entry.Site));
                button.Alignment = HorizontalAlignment.Left;
                button.Icon = Heraldry.Icon(Heraldry.Symbol(sim.State.Buildings[entry.Site].Kind), 23);
                button.AddThemeConstantOverride("h_separation", 10);
                button.CustomMinimumSize = new(0, 37);
                button.ClipText = true;
                var progress = new ProgressBar
                {
                    MouseFilter = Control.MouseFilterEnum.Ignore, ShowPercentage = false, MaxValue = 1, Step = .001,
                    AnchorTop = 1, AnchorBottom = 1, AnchorRight = 1,
                    OffsetTop = -5, OffsetBottom = -2, OffsetLeft = 4, OffsetRight = -4
                };
                button.AddChild(progress);
                _queueEntries[entry.Site] = (button, progress);
            }
        }
        foreach (var entry in queued)
        {
            var (button, progress) = _queueEntries[entry.Site];
            button.Text = entry.Label;
            progress.Value = entry.Progress;
            button.AddThemeColorOverride("font_color", entry.Waiting ? Ui.Gold : Ui.Paper);
            button.TooltipText = entry.Label + (entry.Waiting ? "\nWaiting for a crew." : "") + "\nSelect to visit this site.";
        }
    }

    private void Recruitment(Building barracks, VBoxContainer controls)
    {
        var tabs = Ui.Row(controls, 4);
        var levies = new Button { Text = "Levies", TooltipText = "Train with no gold and supply only food." };
        var regulars = new Button { Text = "Regulars", TooltipText = "Train professional soldiers with daily gold upkeep." };
        foreach (var tab in new[] { levies, regulars })
        {
            tabs.AddChild(tab);
            tab.FocusMode = Control.FocusModeEnum.None;
            tab.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            tab.ToggleMode = true;
            Ui.Accent(tab);
        }
        var hint = Ui.Text(controls, "", 13, Ui.Gold);
        var grid = new GridContainer { Columns = 2 };
        controls.AddChild(grid);
        foreach (var kind in Enum.GetValues<UnitKind>())
        {
            var button = Ui.Button(grid, Simulation.UnitName(kind), () => _game.Recruit(barracks.Id, kind));
            button.Name = $"Recruit{kind}";
            button.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            button.AddThemeFontSizeOverride("font_size", 14);
            _recruit[kind] = button;
        }
        void Select(bool levy)
        {
            _levies = levy;
            levies.SetPressedNoSignal(levy);
            regulars.SetPressedNoSignal(!levy);
            hint.Text = levy ? "Recruit · No gold · Food upkeep only" : "Recruit · Food and gold upkeep";
            foreach (var (kind, button) in _recruit) button.Visible = Simulation.IsLevy(kind) == levy;
        }
        levies.Pressed += () => Select(true);
        regulars.Pressed += () => Select(false);
        Select(_levies);
    }

    private void Inspect(bool force)
    {
        if (_game.RosterCard(_inspector,_details,_title,force))
        {
            _selection = "roster";
            _inspectedFlag.Texture = _visuals.Flag(0);
            return;
        }
        var sim = _game.Sim;
        sim.State.Citizens.TryGetValue(_game.Person, out var person);
        sim.State.Buildings.TryGetValue(_game.Site, out var site);
        string military = string.Join(",", _game.Soldiers.Order());
        string key = $"{person?.Id}/{site?.Id}/{_game.SelectedBuildingCount}/{site?.Nation}/{_game.Spectating}/{site?.Kind}/{site?.Complete}/{site?.Level}/{site?.Improvement?.Kind}/{site?.GateClosed}/{site?.Priority}/{site?.StoragePolicy?.Priority}/{sim.State.Nations[0].ConstructionAutomation}/{sim.State.Nations[0].StaffManualConstruction}/{military}";
        _inspector.Visible = person is not null || site is not null || _game.Soldiers.Count > 0 || _game.Workers.Count > 0;
        if (!_inspector.Visible)
            return;

        if (key != _selection || force)
        {
            _selection = key;
            foreach (var child in _details.GetChildren().Where(child => child != _title.GetParent()))
            {
                _details.RemoveChild(child);
                child.QueueFree();
            }
            _recruit.Clear();
            _skipProvisions = null;
            _upgrade = _upgradeAll = _repair = null;
            _siteScroll = null;
            var controls = _details;
            _condition = null;
            if (site != null || person != null)
            {
                _condition = new ProgressBar { ShowPercentage = false, MaxValue = 1, Step = .001, CustomMinimumSize = new(0,5) };
                _details.AddChild(_condition);
            }
            if (!_game.Spectating && site is { Nation: 0 } && _game.SelectedBuildingCount > 1)
                _upgradeAll = _game.AddUpgradeAll(_details, () => _game.ImproveBuilding(site, ImprovementKind.Upgrade));
            if (!_game.Spectating && site is { Nation: 0, Complete: true })
            {
                // Keep the site actions in reach even with long stock reports or training queues.
                var row = Ui.Row(_details, 5);
                if (site.Improvement is not null)
                    Ui.Button(row, "Cancel work", () => sim.Cancel(0, site.Id));
                else
                {
                    if (_upgradeAll == null && sim.LevelOf(site, 1) is not null)
                        _upgrade = Ui.Button(row, "Upgrade", () => _game.ImproveBuilding(site, ImprovementKind.Upgrade));
                    _repair = Ui.Button(row, "Repair", () => _game.ImproveBuilding(site, ImprovementKind.Repair));
                }
                Ui.Space(row);
                var demolish = Ui.Button(row, "Demolish", () => _game.ShowDemolition(site),
                    "Review the effects of permanently removing this structure.");
                demolish.AddThemeColorOverride("font_color", Ui.Red);

                _siteScroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
                _details.AddChild(_siteScroll);
                controls = Ui.Column(_siteScroll, 4);
                controls.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                if (sim.StorageSite(site))
                {
                    var storage = Ui.Button(controls, $"Storage · {Simulation.StorageRank(site)}", () => _game.ShowStorage(site.Id),
                        "Choose where workers deliver goods and set rules for this store.");
                    storage.Icon = Heraldry.Icon("stock", 18);
                    storage.AddThemeColorOverride("font_color", Ui.Gold);
                }
                if (site.Kind == BuildingKind.TreeFarm)
                {
                    var area = Ui.Button(controls, "Set planting area", _game.ArmTreeFarm,
                        "Click open ground within 36 m. Foresters replant a 10 m circle and seedlings mature after three days.");
                    area.Icon = Heraldry.Icon("Wood", 18);
                    area.AddThemeColorOverride("font_color", Ui.Green);
                    if (site.PlantingArea != null)
                        Ui.Button(controls, "Plant around farm", () => _game.ResetTreeFarm(site.Id));
                }
                if (Simulation.CanRallyWorkers(site))
                {
                    var rally = Ui.Button(controls, "Free worker rally point", _game.ShowRally,
                        "Gather unassigned workers here. Right-click open ground to set a flag, or open to place, pause or clear it.");
                    rally.Icon = Heraldry.Icon("crew", 18);
                    rally.AddThemeColorOverride("font_color", Ui.Green);
                }
            }
            _summary = Ui.Text(controls, "", 14);
            _summary.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            if (!_game.Spectating && site is { Nation: 0, Complete: false })
            {
                var row = Ui.Row(_details);
                if (_game.GroupedFoundations)
                {
                    Ui.Button(row, "Prioritise all", () => _game.OrderSelectedSites(BuildingCommand.Priority, 1)).SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                    Ui.Button(row, "Assign crews", () => _game.OrderSelectedSites(BuildingCommand.AssignIdle),
                        "Post available idle workers above your reserve to selected sites.").SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
                    Ui.Button(_details, $"Cancel sites · {_game.SelectedBuildingCount}", () => _game.ConfirmSiteCancellation(),
                        "Review selected construction before cancelling.").AddThemeColorOverride("font_color", Ui.Red);
                }
                else
                {
                    if (sim.CanAutoStaff(site))
                        Ui.Button(row, site.Priority == 0 ? "Prioritize" : "Clear priority", () => sim.TogglePriority(0, site.Id));
                    Ui.Button(row, "Cancel site", () => sim.Cancel(0, site.Id));
                    Ui.Button(_details, "Assign idle crew", () => Log($"{sim.AssignIdleCrew(site)} workers assigned."));
                }
            }
            if (!_game.Spectating && site is { Nation: 0 })
            {
                var actions = new HFlowContainer();
                controls.AddChild(actions);
                Ui.Button(actions, "Staffing", () => _game.ShowStaffing(site));
                Ui.Button(actions, "Copy type", () => _game.ChooseBuild(site.Kind));
                Ui.Button(actions,"Batch",_game.ShowSites,"Select matching buildings, order upgrades, change staffing or set rally points.");
                if(site.Design!=null)Ui.Button(actions,"Age",()=>_game.ShowDesign(site));
            }
            if (!_game.Spectating && site is { Nation: 0, Kind: BuildingKind.Barracks, Complete: true })
            {
                _skipProvisions = Ui.Button(controls, "Deploy without rations", () =>
                {
                    if (site.Queue.FirstOrDefault() is { ProvisionDepot: > 0 } order)
                        _game.ConfirmEarlyDeployment(site.Id, order.Citizen);
                }, "May miss the next meal if no depot is in reach.");
                Recruitment(site, controls);
            }
            if (!_game.Spectating && site is { Nation: 0, Complete: true, Kind: BuildingKind.Gate })
                Ui.Button(controls, site.GateClosed ? "Allow allies through" : "Lock gate", () => sim.ToggleGate(0, site.Id));
            if (!_game.Spectating && site is { Nation: 0, Complete: true } && Simulation.IsPort(site.Kind))
                Ui.Button(controls, "Fleet and shipbuilding", () => _game.ShowFleet(site.Id));
            if (!_game.Spectating && site is { Nation: 0, Complete: true, Kind: BuildingKind.FreightStation })
                Ui.Button(controls, $"Railways [{_game.RailwaysShortcut}]", () => _game.ShowRailways());
            if (_game.Soldiers.Count > 0 && site is null)
            {
                var stances = Ui.Row(_details, 4);
                foreach (var stance in Enum.GetValues<SoldierStance>())
                    Ui.Button(stances, stance.ToString(), () => _game.ChangeStance(stance));
                Ui.Button(_details, "Return to rally", _game.RetreatSelected);
            }
        }
        if (_summary is null)
            return;
        _inspectedFlag.Texture = _visuals.Flag(person?.Nation ?? site?.Nation ?? 0);
        void Condition(string label, float ratio)
        {
            if (_condition == null) return;
            _condition.Value = ratio;
            _condition.TooltipText = $"{label}  {ratio:P0}";
        }
        if (person != null) Condition("Health",sim.HealthRatio(person));
        else if (site != null && !_game.GroupedFoundations)
        {
            if (!site.Complete) Condition("Built",site.Progress);
            else if (site.Improvement is { } project) Condition(project.Kind.ToString(),project.Progress);
            else Condition("Integrity",site.Health / sim.MaxStructureHealth(site));
        }
        if (person is not null)
        {
            _title.Text = person.Name;
            string workplace = sim.State.Buildings.TryGetValue(person.Workplace, out var work) ? sim.Rules.Buildings[work.Kind].Name : "Unassigned";
            string home = sim.State.Buildings.TryGetValue(person.Home, out var house) ? $"{sim.Rules.Buildings[house.Kind].Name} #{house.Id}" : "Unhoused";
            _summary.Text = $"{sim.State.Nations[person.Nation].Name} · Citizen #{person.Id}\n\n" +
                $"{sim.Occupation(person)} · {(sim.IndoorWorkplace(person) != null ? "Working inside" : ActivityText(person.Activity))}\nAge {person.Age:0.0}    Health {person.Health:0}\n" +
                $"Happiness {person.Happiness:0}%    Hunger {person.Hunger:0}%\nHome  {home}\nWorkplace  {workplace}\n" +
                $"Wealth  {person.Wealth:0.0} gold" + (person.Cargo > 0 ? $"\n{(person.CartInUse ? "Horse cart" : "Carrying")}  {person.Cargo:0.0} {person.CargoKind}" : "");
            if (person.WarehousePost != 0)
                _summary.Text += $"\nDedicated hauler · Depot #{person.WarehousePost}";
            if (person.Freight is FreightOrder route)
                _summary.Text += $"\nFreight {route.Origin} → {route.Destination} · {route.Delivered:0.#} delivered";
            if (person.StrikeUntilDay > sim.Day)
                _summary.Text += $"\nOn strike until {new CampaignDate(person.StrikeUntilDay)}";
            if (person.ReenlistAfter > sim.Day)
                _summary.Text += $"\nOut of service until {new CampaignDate(person.ReenlistAfter)}";
            if (person.Resupply is { } supply && sim.State.Companies.TryGetValue(supply.Company, out var supported))
                _summary.Text += $"\nSupply route · Depot #{supply.Depot} → {supported.Name}";
            if (person.Unit is UnitKind militaryUnit)
                _summary.Text += militaryUnit == UnitKind.FlagBearer
                    ? $"\nStandard radius {sim.Rules.Units[militaryUnit].StandardRadius:0} m · {sim.Rules.Units[militaryUnit].StandardDamage:+0%} nearby damage"
                    : $"\nCombat morale {sim.Morale(person):0}%";
            if (person.Unit is { } role && Simulation.IsLevy(role))
                _summary.Text += "\nLevy · Food upkeep only";
            else if (sim.HasLocalInventories && person.Unit is not (null or UnitKind.FlagBearer))
            {
                _summary.Text += $" · Kit {Simulation.EquipmentCondition(person):P0}";
                if (person.Unit == UnitKind.Archer)
                    _summary.Text += Simulation.Arrows(person) == 0 ? " · Empty quiver · Melee" : $" · Arrows {Simulation.Arrows(person)}";
            }
            if(person.Kit is {} kit)
                _summary.Text+="\n"+(kit.Seconds>0?$"Refit · {kit.Seconds}s":Simulation.Arm(person)?.Name)+
                    (Simulation.RangedKit(person)?$" · {Simulation.Arrows(person)} rounds":"");
            if (person.RamBlows > 0)
                _summary.Text += $"\nRam · {person.RamBlows} blows · {(sim.RamSupported(person) ? "Ready" : "Needs infantry within 4 m")}";
            if (person.Unit is not null)
                _summary.Text += $"\n{sim.Rank(person)} · {person.Experience:0.#} experience\nFatigue {person.Fatigue:0}% · {person.Stance} stance" +
                    (sim.HasLocalInventories ? $"\nField rations {sim.FieldDays(person):0.0} days · {sim.Readiness(person)}" :
                        person.Unit == UnitKind.Scout ? $"\nScout pack · {sim.FieldDays(person):0.0} days" : "") +
                    (sim.State.Companies.TryGetValue(person.Company, out var company) ? $"\n{company.Name}" : "") +
                    (person.Orders.Count > 0 ? $"\nQueued orders  {person.Orders.Count}" : "");
        }
        else if (site is not null)
        {
            var rule = sim.Rules.Buildings[site.Kind];
            _title.Text = _game.GroupedFoundations ? $"{_game.SelectedBuildingCount} unfinished sites" : sim.DesignName(site);
            string work = site.Complete && rule.DropOff is Resource material
                ? $"Worker drop-off  ·  {material}" : site.Complete ? $"{sim.Workers(site.Id)} / {sim.StaffingCapacity(site)} jobs filled" :
                $"{site.Progress:P0} built · {sim.Workers(site.Id)} / {rule.Builders} builders";
            if (site.Complete && Simulation.IndoorJob(site.Kind) && (site.Nation == sim.ObservationNation || sim.ObservationNation < 0))
                work += $" · {sim.WorkingInside(site)} inside";
            if (site.Kind == BuildingKind.Road || Simulation.IsRampart(site.Kind))
            {
                var route = sim.RoadRoute(site).ToArray();
                string routeName = site.Kind == BuildingKind.Road ? "Road" : "Defences";
                work = $"{routeName} · {route.Count(segment => segment.Complete)}/{route.Length} built · {route.Where(b => !b.Complete).Sum(sim.Builders)} builders" +
                    (site.Complete ? "" : $"\nThis section · {site.Progress:P0} · Crew {sim.Builders(site)}/{sim.StaffingLimit(site)}");
            }
            if (site is { Nation: 0, Complete: false } && sim.Builders(site) == 0)
            {
                work += "\n" + (sim.StaffingLimit(site) == 0 ? "Increase the builder limit in Staffing." :
                    site.BlockAutomaticCrew ? "Manual only. Unlock in Staffing or assign a crew." :
                    sim.State.Nations[0].Administration.Paused ? "Automation paused. Resume it in Overview." :
                    sim.CanAutoStaff(site) ? "Waiting for a free builder above your reserve." :
                    "Turn on Auto work or send builders here.");
            }
            if (site is { Complete: true, Kind: BuildingKind.Farm }) work = $"Crops ready  {site.CropStock:0} / {rule.Crops:0}";
            if (site is { Complete: true, Kind: BuildingKind.Pasture }) work = $"Food ready  {site.CropStock:0} / {rule.Crops:0}";
            if (site is { Complete: true, Kind: BuildingKind.IronMine } && sim.MineWorkSuspended(site.Nation, site.Position))
                work += "\nMining suspended while a hostile garrison holds the site.";
            if (site is { Complete: true, Kind: BuildingKind.Gate }) work = site.GateClosed ? "Locked to all units" : "Opens for allied units";
            if (site is { Nation: 0, Complete: true, Kind: BuildingKind.Barracks } && sim.Workers(site.Id) == 0)
                work += $"\nRelease a worker with {_game.Shortcut(WorldAction.Release)} to make them available as a trainer.";
            if (sim.LevelOf(site) is LevelRule grade)
                work += $"\nLevel {site.Level} · {grade.Name}" + (site.Kind == BuildingKind.Road ? $" · {grade.RoadBonus:P0} faster on foot" : "") +
                    (grade.Maintenance > 0 ? $"\nDaily upkeep {grade.Maintenance:0.##} gold" : "");
            if (Simulation.IsMonument(site.Kind) && site.Complete && (site.Nation == sim.ObservationNation || sim.ObservationNation < 0))
            {
                string service = site.Health <= sim.MaxStructureHealth(site) * .5f ? "Repair above 50% integrity" :
                    sim.ActiveMonument(site) ? "In service" : "Needs staff, upkeep and local control";
                work += $"\n{service} · 2.5 gold daily";
            }
            if (site.Improvement is BuildingImprovement project)
                work += $"\n{project.Kind} {project.Progress:P0} · Crew {sim.Builders(site)}/{sim.ConstructionCrewLimit(site)}" +
                    (sim.Builders(site) > 0 ? "" : project.Kind == ImprovementKind.Upgrade && sim.CanAutoStaff(site)
                        ? " · Waiting for free builders" : " · Right-click to assign a crew");
            if (site.VesselWork is VesselProject hull)
                work += $"\n{sim.Rules.Vessels[hull.Kind].Name} · {hull.Progress / sim.Rules.Vessels[hull.Kind].Work:P0} built";
            if (site.Retail is RetailMarket retail && (site.Nation == sim.ObservationNation || sim.ObservationNation < 0))
            {
                var owner = sim.State.Nations[site.Nation];
                if (retail.Conditions is { } market)
                {
                    if (market.ClothWanted > 0 || market.GrainWanted > 0)
                        work += $"\nUnfilled orders · Grain {market.GrainWanted:0.#} · Cloth {market.ClothWanted:0.#}";
                    if (market.Commission > 0) work += $"\nStaff commission {market.Commission:0.00} gold";
                }
                work += $"\nTextiles {sim.TextileAsk(owner, retail):0.00} gold · {retail.Sold:0.0} sold · {retail.Revenue:0.0} gold last day";
                if (sim.HasMonetaryEconomy)
                {
                    float grain = sim.FactoryStock(site, Resource.Food);
                    work += site.LastStaffedDay <= 0 || site.LastStaffedDay < sim.Day - 1 ? "\nGrain sales need market staff" :
                        grain <= .001f ? "\nNo unreserved grain for sale" :
                        $"\nGrain {Simulation.GrainAsk(owner, grain, retail):0.00} gold · {grain:0.#} available";
                }
            }
            if (site.Retail is { TapestryRevenue: > 0 } artisan)
                work += $"\nTapestry · {Simulation.TapestryCloth:0.0} textiles · {artisan.TapestryRevenue:0.00} gold last day";
            if (sim.TapestryDays(site) > 0)
                work += $"\nWoven tapestry · +2 resident happiness · {sim.TapestryDays(site)} days remaining";
            if (sim.Line(site) is { } recipe)
            {
                string output = recipe.Product is { } good ? good.ToString().ToLowerInvariant() : "seconds of power";
                work += $"\n{Ui.Cost(recipe.Inputs)} → {recipe.Output:0.#} {output}";
                if (site.Complete && site.Nation == 0)
                {
                    string status = sim.FactoryStatus(site, findSource: true);
                    work += status.Length > 0 ? $"\n{status}" : site.Factory is { PowerSeconds: > 0 } turbine ?
                        $"\nGenerating · {turbine.PowerSeconds}s remaining" : $"\nWorking · {(site.Factory?.Work ?? 0) / recipe.Work:P0} of batch";
                    if (sim.PowerSource(site) is > 0 and var source) work += $"\nStation #{source} · +35% work";
                    if (site.Factory is { } factory)
                        work += $"\n{factory.Batches} batches · Local pollution {factory.Pollution:0.0}";
                }
            }
            if (site.Complete && site.Kind is BuildingKind.TreeFarm or BuildingKind.LumberCamp)
            {
                bool nursery = site.Kind == BuildingKind.TreeFarm;
                var stock = sim.TimberIn(site.PlantingArea ?? site.Position, nursery ? Simulation.GroveRadius : Simulation.LoggingRange);
                work += $"\n{stock.Trees} mature  ·  {stock.Saplings} saplings  ·  {stock.Loads} loads";
                work += nursery ? "\n10 m planting radius" :
                    stock.Trees == 0 ? "\nOut of timber. Plant a Tree Farm nearby." : "\n22 m cutting range  ·  4 loads per tree";
            }
            if (sim.HasLocalInventories)
            {
                var materials = Enum.GetValues<Resource>().Where(resource => resource != Resource.Gold);
                if (!site.Complete)
                {
                    work += "\nOn site  " + string.Join(" · ", rule.Cost.Where(item => item.Key != Resource.Gold).Select(item =>
                        $"{item.Key} {sim.ConstructionMaterials(site, item.Key):0.#}/{(item.Value * (1 - site.Progress)):0.#}"));
                    work += "\nBuilders collect supplies before work starts.";
                }
                else if (materials.Any(resource => sim.DepotCapacity(site, resource) > 0))
                    work += "\nLocal stock  " + string.Join(" · ", materials.Where(resource => sim.DepotCapacity(site, resource) > 0)
                        .Select(resource => $"{resource} {sim.LocalStock(site, resource):0.#}/{sim.DepotCapacity(site, resource):0.#}"));
            }
            if (site.Nation == 0 && site.StoragePolicy is { } storage)
            {
                work += $"\nStorage · {storage.Priority}";
                if (storage.Redistribute) work += storage.Haulers > 0 ?
                    $" · Haulers {sim.AssignedHaulers(site.Id)}/{storage.Haulers}" : " · Idle haulers";
                if (storage.Rules.Values.Any(r => !r.Accept))
                    work += "\nExcluded  " + string.Join(", ", storage.Rules.Where(pair => !pair.Value.Accept).Select(pair => pair.Key));
            }
            if (site.WaitingHarvest is { Count: > 0 } waiting &&
                (site.Nation == sim.ObservationNation || sim.ObservationNation < 0))
                work += "\nWaiting for storage  " + string.Join(" · ", waiting.Select(item => $"{item.Value:0.#} {item.Key}"));
            _summary.Text = $"{sim.State.Nations[site.Nation].Name} · {site.Health:0} integrity\n\n{SiteDescription(site.Kind,rule.Description)}\n\n{work}" +
                (sim.SettlementOf(site) is Settlement town ? $"\nSettlement  {town.Name}" : "") +
                (rule.Housing > 0 ? $"\nResidents {sim.Residents(site.Id)} / {sim.Capacity(site)}" : "") +
                (rule.FoodStorage > 0 ? $"\nFood storage +{rule.FoodStorage}" : "") +
                (rule.Storage > 0 ? $"\nStorage +{rule.Storage} per material" : "") +
                (site.Queue.FirstOrDefault() is { } trainee ?
                    $"\n{Simulation.UnitName(trainee.Kind)} · " + (trainee.ProvisionDepot > 0 ?
                        $"Awaiting rations at depot #{trainee.ProvisionDepot}" : $"Training {trainee.Progress:P0}") +
                    $"\n{site.Queue.Count} / 6 in queue" : "");
            if (!_game.Spectating && site is { Nation: 0, Complete: false })
            {
                if (_game.GroupedFoundations)
                {
                    _summary.Text = _game.FoundationSummary(site,out float progress);
                    Condition("Average completion",progress);
                }
                else _summary.Text = work;
            }
            if (_skipProvisions is not null) _skipProvisions.Visible = site.Queue.FirstOrDefault() is { ProvisionDepot: > 0 };
            if (_siteScroll is { } scroll)
            {
                float available = _mapCard.GlobalPosition.Y - _inspector.GlobalPosition.Y - 105;
                scroll.CustomMinimumSize = new Vector2(0, Math.Clamp(available, 120, 262));
            }
            if (_siteScroll is not null && site.Kind == BuildingKind.Barracks)
            {
                _summary.MouseFilter = Control.MouseFilterEnum.Pass;
                _summary.TooltipText = _summary.Text;
                int trainers = sim.Workers(site.Id);
                _summary.Text = $"{trainers} trainer{(trainers == 1 ? "" : "s")}   ·   {site.Queue.Count}/6 queued   ·   {site.Health:0} HP";
                if (site.Queue.FirstOrDefault() is { } first)
                    _summary.Text += $"\n{Simulation.UnitName(first.Kind)} · " +
                        (first.ProvisionDepot > 0 ? "Awaiting rations" : $"Training {first.Progress:P0}");
                foreach (var (unit, button) in _recruit)
                {
                    var issue = site.Queue.Count >= 6 ? "Training queue full" : trainers == 0 ? "Assign a trainer in Staffing" :
                        sim.HasAges && unit == UnitKind.Archer && !sim.State.Nations[0].Research.Completed.Contains("composite-bows") ?
                        "Research Composite bows" : !sim.State.Nations[0].CanAfford(sim.Rules.Units[unit].Cost) ? "Insufficient resources" : null;
                    button.Disabled = issue != null;
                    button.TooltipText = Muster.Description(sim, unit) + (issue == null ? "" : $"\n{issue}");
                }
            }
            if (_upgradeAll != null) _game.RefreshUpgradeAll(_upgradeAll);
            RefreshProject(_upgrade, sim, site, ImprovementKind.Upgrade);
            RefreshProject(_repair, sim, site, ImprovementKind.Repair);
        }
        else if (_game.Workers.Count > 0 && _game.Soldiers.Count == 0)
        {
            if (_game.Workers.Count == 1 && sim.State.Citizens.GetValueOrDefault(_game.Workers.First()) is { Freight: { } route } driver &&
                sim.InspectFreight(0, driver.Id) is { } trip)
            {
                _title.Text = driver.CartInUse ? "Horse cart" : "Freight carrier";
                var last = route.Receipts?.FirstOrDefault();
                string progress = driver.Moving ? $"≈ {trip.Seconds:0.#} s to {(route.Loaded ? "delivery" : "pickup")}" : "At stop or waiting";
                _summary.Text = $"{driver.PersonalName}\n{route.Material}   #{route.Origin} → #{route.Destination}\n" +
                    $"Load {driver.Cargo:0.#}   ·   Delivered {route.Delivered:0.#}\n{progress}   ·   {trip.Traffic} on leg\n" +
                    $"{(trip.Threat ? "Threat sighted" : "No threat in sight")}   ·   Guards {trip.Guards}" +
                    (last is null ? "" : $"\nLast trip   {last.Quantity:0.#} {last.Material} in {last.Seconds:0.#} s");
            }
            else
            {
                _title.Text = "Work crew";
                _summary.Text = $"Selected workers  ·  {_game.Workers.Count}\n\nRight-click a site to build.\nRight-click deposits, farms or ruins to gather.\nRight-click open ground to move.";
            }
        }
        else
        {
            var selected = _game.Soldiers.Select(id => sim.State.Citizens.GetValueOrDefault(id)?.Unit).OfType<UnitKind>().ToArray();
            var ram = _game.Soldiers.Select(id => sim.State.Citizens.GetValueOrDefault(id))
                .FirstOrDefault(c => c is { RamBlows: > 0 });
            string siege = ram is null ? "" : $"\nRam · {ram.RamBlows} blows · {(sim.RamSupported(ram) ? "Ready" : "Needs infantry within 4 m")}";
            _title.Text = "Field company";
            _summary.Text = $"{selected.Length} selected\n" + string.Join("\n", selected.GroupBy(kind => kind)
                .Select(g => $"{Simulation.UnitName(g.Key)}  ×{g.Count()}")) + siege +
                $"\n\nRight-click to move. Shift+right-click to queue.\nFormation  {_game.Formation}";
        }
    }

    private static void RefreshProject(Button? button, Simulation game, Building site, ImprovementKind kind)
    {
        if (button is null) return;
        string? issue = game.ImprovementProblem(0, site, kind);
        button.Disabled = issue is not null;
        var cost = game.ProjectCost(site, kind);
        string funding = cost.Count > 0 ? Ui.Cost(cost) : "";
        string? target = kind == ImprovementKind.Upgrade && game.LevelOf(site, 1) is LevelRule next
            ? $"Upgrade to {next.Name}" : null;
        button.TooltipText = string.Join("\n", new[] { target, issue, funding }.Where(value => !string.IsNullOrEmpty(value)));
    }

    private static string ActivityText(Activity activity) => activity switch
    {
        Activity.GoingToWork => "Going to work", Activity.GoingHome => "Going home", _ => activity.ToString()
    };
}
