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
    private enum BuildTab { Civic, Food, Economy, Defence, Transport, Industry, Monuments }

    private readonly Game _game;
    private readonly Dictionary<Resource, Label> _stocks = [], _flows = [];
    private readonly Dictionary<BuildingKind, Button> _build = [];
    private readonly Dictionary<BuildTab, (Button Tab, GridContainer Buildings)> _buildTabs = [];
    private readonly Dictionary<UnitKind, Button> _recruit = [];
    private bool _levies = true;
    private Button? _skipProvisions;
    private readonly Dictionary<int, Button> _speeds = [];
    private readonly Queue<string> _messages = [];
    private readonly PanelContainer _inspector, _queue, _mapCard;
    private ScrollContainer? _siteScroll;
    private readonly HFlowContainer _dispatch;
    private readonly VBoxContainer _details, _queueItems;
    private readonly Label _population, _calendar, _message, _tax, _title;
    private readonly Button _mode, _attack, _hold, _formation, _queueButton;
    private readonly Button _autoHousing, _autoWork;
    private readonly Label _crewStatus;
    private readonly Button _foodMap;
    private readonly Button _housingArea;
    private readonly Label _foodStatus;
    private readonly ProgressBar _populationFill;
    private readonly Button _releaseWorkers;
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
        var header = Ui.Card(Root, 0, 0, 1, 0, 18, 14, -18, 92);
        header.Ornate = true;
        var top = Ui.Row(header, 9);
        var title = Ui.Column(top, 1);
        Ui.Text(title, "S O V E R E I G N", 18, Ui.Gold, true);
        title.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        _calendar = Ui.Text(title, "", 13, Ui.Muted);
        if(game.Sim.HasAges)
        {
            _era=Ui.Button(title,"",()=>game.ShowResearch());
            _era.ClipText=true;
            _era.AddThemeFontSizeOverride("font_size",12);
            _work=new ProgressBar{ShowPercentage=false,MaxValue=1,CustomMinimumSize=new(0,3)};
            title.AddChild(_work);
        }
        foreach (var resource in Enum.GetValues<Resource>().Where(material => material <= Resource.Gold))
        {
            var tile = new PanelContainer { CustomMinimumSize = new Vector2(93, 0) };
            Color hue = new Color(new[] { "#c2da90", "#ebae7b", "#d1d7d8", "#a3cadc", "#ffda8b" }[(int)resource]);
            var inset = Ui.Style(new("#0b1b28"), hue.Darkened(.58f), 1, 8, 3);
            inset.BorderWidthBottom = 2;
            tile.AddThemeStyleboxOverride("panel", inset);
            top.AddChild(tile);
            var resourceCell = Ui.Column(tile, 0);
            var caption = resource == Resource.Gold ? "TREASURY" : resource.ToString().ToUpperInvariant();
            Ui.Text(resourceCell, caption+(resource==Resource.Food&&game.Sim.HasFood?"  ▾":""), 12, hue).HorizontalAlignment = HorizontalAlignment.Center;
            if(resource==Resource.Food&&game.Sim.HasFood)
            {
                tile.Name="FoodLedger";
                tile.MouseDefaultCursorShape=Control.CursorShape.PointingHand;
                tile.TooltipText="Food and agriculture · open inventory, farming, hunting and supplies";
                tile.GuiInput+=input=>{
                    if(input is InputEventMouseButton { ButtonIndex:MouseButton.Left, Pressed:true })
                    {
                        tile.AcceptEvent();
                        game.ShowFood("Overview");
                    }
                };
            }
            var value=Ui.Row(resourceCell,5);
            value.MouseFilter=Control.MouseFilterEnum.Pass;
            resourceCell.MouseFilter=Control.MouseFilterEnum.Pass;
            value.Alignment=BoxContainer.AlignmentMode.Center;
            Heraldry.Mark(value,resource.ToString(),23);
            _stocks[resource] = Ui.Text(value, "", 21, Ui.Paper, true);
            _stocks[resource].MouseFilter = Control.MouseFilterEnum.Pass;
            _flows[resource] = Ui.Text(resourceCell, "", 12, Ui.Muted);
            _flows[resource].HorizontalAlignment=HorizontalAlignment.Center;
        }
        var identity = Ui.Row(top, 8);
        identity.Visible = !game.Spectating;
        var flagFrame = new PanelContainer();
        flagFrame.AddThemeStyleboxOverride("panel", Ui.Style(new Color("#111920"), visuals.Color(0).Darkened(.32f), 1, 5, 4));
        identity.AddChild(flagFrame);
        NationFlags.Add(flagFrame, new Vector2(72, 46), visuals.Flag(0));
        var nation = Ui.Column(identity, 3);
        var realm=Ui.Text(nation, game.Sim.State.Nations[0].Name, 20, visuals.Color(0).Lightened(.34f), true);
        realm.ClipText=true;
        realm.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;
        realm.TooltipText=game.Sim.State.Nations[0].Name;
        realm.MouseFilter=Control.MouseFilterEnum.Pass;
        _population = Ui.Text(nation, "", 15);
        _population.MouseFilter = Control.MouseFilterEnum.Pass;
        _populationFill = new ProgressBar { MaxValue = 100, ShowPercentage = false, CustomMinimumSize = new Vector2(135, 6) };
        _populationFill.AddThemeStyleboxOverride("background", Ui.Style(new Color("#151f24"), new Color("#536255"), 1, 0, 0));
        _populationFill.AddThemeStyleboxOverride("fill", Ui.Style(visuals.Color(0).Darkened(.21f), Colors.Transparent, 0, 0, 0));
        nation.AddChild(_populationFill);
        _foodStatus = Ui.Text(nation, "", 11, Ui.Green);
        Ui.Space(top);
        var system = Ui.Column(top, 4);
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
            if (!game.Spectating) button.CustomMinimumSize = new Vector2(46,29);
            _speeds.Add(setting, button);
        }
        _watchRate = Ui.Text(system, "", 12, Ui.Muted);
        _watchRate.Visible = game.Spectating;
        if (!game.Spectating)
            Hint(Ui.Button(speed, "Government", game.ShowGovernment), WorldAction.Government, "Manage your government, leaders and laws");
        var toggles = Ui.Row(system, 5);
        _mode = Ui.Button(toggles, "Political", game.TogglePolitical);
        Hint(_mode, WorldAction.Political, "Political map");
        _mode.ToggleMode = true;
        Hint(Ui.Button(toggles, "Nations", game.ShowNations), WorldAction.Nations, "Review flags, governments and traits");
        Hint(Ui.Button(toggles, "Towns", game.ShowSettlements), WorldAction.Towns, "Find and inspect settlements");
        if (game.Spectating) Ui.Button(toggles, "Housing", game.ShowHousing, "Inspect housing zones and beds");
        if (game.Spectating || game.Sim.State.World.Victory != VictoryMode.Sandbox)
            Hint(Ui.Button(toggles, game.Spectating ? "Observe" : "Victory", game.ShowCampaignResult), WorldAction.Victory, "Campaign conditions and results");
        Ui.Button(toggles, "Menu", game.ToggleMenu, "Pause menu (Esc)");

        var reports = Ui.Card(Root, 0, 0, 0, 0, 18, 115, 342, 182, true);
        reports.MouseFilter = Control.MouseFilterEnum.Ignore;
        if(!game.Spectating) Bulletins=new(game,Root,header,reports);
        var reportsBody = Ui.Column(reports, 2);
        var dispatchHeader = Ui.Row(reportsBody);
        NationFlags.Add(dispatchHeader, new Vector2(25, 15), visuals.Flag(0));
        Ui.Text(dispatchHeader, "DISPATCHES", 12, Ui.Gold);
        Ui.Space(dispatchHeader);
        if (!game.Spectating)
        {
            var overview = Ui.Button(dispatchHeader, "Overview", game.ShowOverview, "National overview");
            overview.MouseEntered += () => overview.TooltipText = $"National overview [{game.OverviewShortcut}]";
        }
        Ui.Button(dispatchHeader, "Chronicle", game.ShowChronicle);
        _foodMap=Ui.Button(reportsBody,"",()=>game.ShowFoodMap("No food overlay"),"Large rings mean more supply, gold rings indicate low levels and diamonds warn of hazards.");
        _foodMap.Visible=false;
        _message = Ui.Text(reportsBody, "", 13, Ui.Paper);
        _message.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        if(!game.Spectating)_message.MaxLinesVisible=4;

        var bottom = new MarginContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        CivilDock=bottom;
        Root.AddChild(bottom);
        bottom.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        bottom.AddThemeConstantOverride("margin_left", 18);
        bottom.AddThemeConstantOverride("margin_right", 18);
        bottom.AddThemeConstantOverride("margin_bottom", 18);

        var dock = Ui.Column(bottom, 6);
        dock.CustomMinimumSize = new Vector2(704, 0);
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
        Ui.Button(queueHeader, "Close", ToggleQueue);
        _crewStatus = Ui.Text(queueBody, "", 14, Ui.Green);
        _crewStatus.AutowrapMode = TextServer.AutowrapMode.WordSmart;
        var scroll = new ScrollContainer { CustomMinimumSize = new Vector2(0, 124), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        queueBody.AddChild(scroll);
        _queueItems = Ui.Column(scroll, 4);
        _queueItems.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        _queue.Visible = false;

        _sitePreview = Ui.PanelCard(dock, transparent: true);
        var preview = Ui.Column(_sitePreview, 4);
        var previewHeader = Ui.Row(preview, 7);
        _sitePreviewTitle = Ui.Text(previewHeader, "", 15, Ui.Paper);
        Ui.Space(previewHeader);
        Ui.Button(previewHeader, "Cancel", () =>
        {
            if (game.Placement is BuildingKind kind) game.ChooseBuild(kind);
            else if (game.DrawingHousing) game.ToggleHousingArea();
        }, "Cancel placement (Esc)");
        _sitePreviewDetails = Ui.Text(preview, "", 13, Ui.Muted);
        _sitePreviewDetails.AutowrapMode = TextServer.AutowrapMode.WordSmart;

        var controls = Ui.PanelCard(dock);
        controls.AddThemeStyleboxOverride("panel", Ui.Frame(new Color("#102330f7"), new Color("#5f777d"), 10, 7));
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
        catalog.Ornate = true;
        var catalogBody = Ui.Column(catalog, 8);
        var catalogHeader = Ui.Row(catalogBody, 5);
        NationFlags.Add(catalogHeader, new Vector2(25, 16), visuals.Flag(0));
        Ui.Button(catalogHeader,"Battlefield",game.ToggleBattle,"Enter Battlefield Command or organise the army");
        Ui.Button(catalogHeader, "Construction", () => game.ShowBuildingList(null), "Search buildings and favourites");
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
        _queueButton.ToggleMode = true;
        _queueButton.Icon = Heraldry.Icon("queue",16);

        if(game.Sim.HasAges)
        {
            var future=Ui.Button(catalogHeader,"Later",()=>{_future=!_future;Refresh();},"Include locked buildings. Select a design to open its research path.");
            future.ToggleMode=true;
        }
        var tabs = Ui.Row(catalogBody, 4);
        foreach (var category in Enum.GetValues<BuildTab>())
        {
            var tab = Ui.Button(tabs, category.ToString(), () => OpenBuildTab(category));
            tab.ToggleMode = true;
            tab.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            tab.CustomMinimumSize = new Vector2(0, 32);
            tab.AddThemeStyleboxOverride("normal", Ui.Style(new("#122532"),new("#3a5662"),1,8,4));
            var active = Ui.ButtonSkin(new("#5a4228"),Ui.Gold,8,4);
            active.BorderWidthBottom=3;
            tab.AddThemeStyleboxOverride("pressed",active);
            tab.AddThemeStyleboxOverride("hover_pressed",active);
            tab.AddThemeColorOverride("font_pressed_color",new("#ffe6ac"));
            tab.AddThemeColorOverride("font_hover_pressed_color",Colors.White);
            var page = new GridContainer { Columns = 4, CustomMinimumSize = new Vector2(0, 85), Visible = false,
                SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore };
            page.AddThemeConstantOverride("h_separation", 5);
            page.AddThemeConstantOverride("v_separation", 5);
            if(game.Sim.HasAges)
            {
                var scroller=new ScrollContainer{CustomMinimumSize=new(0,86),HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled,Visible=false};
                catalogBody.AddChild(scroller);
                scroller.AddChild(page);
            }
            else catalogBody.AddChild(page);
            _buildTabs.Add(category, (tab, page));
        }
        foreach (var kind in Enum.GetValues<BuildingKind>().Where(game.Sim.Rules.Buildings.ContainsKey))
        {
            var rule = game.Sim.Rules.Buildings[kind];
            float time = rule.Seconds / game.Sim.Policy(0).Factor(NationEffect.Construction);
            var button = Ui.Button(_buildTabs[CategoryOf(kind)].Buildings, rule.Name, () => game.ChooseBuild(kind),
                $"{SiteDescription(kind,rule.Description)}\n{Ui.Cost(rule.Cost)} · {time:0.#}s with {rule.Builders} builders");
            button.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            button.CustomMinimumSize = new Vector2(154,40);
            button.Icon = Heraldry.Icon(Heraldry.Symbol(kind),26);
            button.AddThemeConstantOverride("h_separation",7);
            button.Alignment=HorizontalAlignment.Left;
            button.AddThemeFontSizeOverride("font_size",14);
            button.ClipText=true;
            button.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;
            button.ToggleMode = true;
            _build.Add(kind, button);
        }
        Ui.Button(_buildTabs[BuildTab.Civic].Buildings, "Manage housing", game.ShowHousing);
        OpenBuildTab(BuildTab.Civic);

        var treasury = Ui.Card(Root, 1, 0, 1, 0, -297, 115, -18, 183);
        treasury.Visible = !game.Spectating;
        var treasuryBody = Ui.Column(treasury, 5);
        var t = Ui.Row(treasuryBody);
        Ui.Text(t, "WAGE TAX", 11, Ui.Gold);
        Ui.Space(t);
        _tax = Ui.Text(t, "", 13);
        float ceiling = game.Sim.Policy(0).Government.MaxTax;
        var slider = new HSlider { MinValue = 0, MaxValue = Mathf.RoundToInt(ceiling * 100), Step = 1,
            Value = game.Sim.State.Nations[0].Tax * 100, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
            TooltipText = $"Share of wages returned to the treasury. Government ceiling {ceiling:0%}." };
        slider.ValueChanged += value => game.Sim.SetTax(0, (float)value / 100);
        treasuryBody.AddChild(slider);

        _inspector = Ui.Card(Root, 1, 0, 1, 0, -297, 184, -18, 414);
        _details = Ui.Column(_inspector, 7);
        var inspected = Ui.Row(_details);
        _inspectedFlag = NationFlags.Add(inspected, new Vector2(32, 21));
        _title = Ui.Text(inspected, "", 22, Ui.Paper, true);
        _inspector.Visible = false;

        var mapCard = _mapCard = Ui.PanelCard(bottom);
        mapCard.SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd;
        mapCard.SizeFlagsVertical = Control.SizeFlags.ShrinkEnd;
        var mapBody = Ui.Column(mapCard, 6);
        var mapHead = Ui.Row(mapBody);
        Heraldry.Mark(mapHead,"compass",21);
        Ui.Text(mapHead, "WORLD MAP", 12, Ui.Gold);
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

    private static BuildTab CategoryOf(BuildingKind kind) => kind switch
    {
        BuildingKind.GatheringCamp or BuildingKind.HuntingCamp or BuildingKind.Granary or
        BuildingKind.Farm or BuildingKind.Farmhouse or BuildingKind.Pasture or BuildingKind.Windmill => BuildTab.Food,
        BuildingKind.VehiclePlant or BuildingKind.Forge or BuildingKind.RoboticsWorks or BuildingKind.Substation => BuildTab.Industry,
        BuildingKind.Spaceport or BuildingKind.Airfield => BuildTab.Transport,
        BuildingKind.Bank or BuildingKind.PrintingHouse => BuildTab.Economy,
        BuildingKind.Observatory => BuildTab.Monuments,
        BuildingKind.LumberCamp or BuildingKind.Quarry or BuildingKind.IronMine or BuildingKind.Warehouse or BuildingKind.Marketplace => BuildTab.Economy,
        BuildingKind.Barracks or BuildingKind.Watchtower or BuildingKind.Wall or BuildingKind.Gate => BuildTab.Defence,
        BuildingKind.Road or BuildingKind.Dock or BuildingKind.Shipyard or BuildingKind.FreightStation => BuildTab.Transport,
        BuildingKind.CharcoalKiln or BuildingKind.Foundry or BuildingKind.Toolworks or BuildingKind.TextileMill or
            BuildingKind.PowerStation => BuildTab.Industry,
        BuildingKind.TerracedReservoir or BuildingKind.MeridianObservatory or BuildingKind.HarbourBeacon or BuildingKind.HallOfRecords => BuildTab.Monuments,
        _ => BuildTab.Civic
    };

    private void OpenBuildTab(BuildTab selected)
    {
        foreach (var (category, (tab, buildings)) in _buildTabs)
        {
            tab.SetPressedNoSignal(category == selected);
            buildings.Visible = category == selected;
            if(buildings.GetParent() is ScrollContainer scroll)scroll.Visible=buildings.Visible;
        }

        if (_game.Placement is BuildingKind placement && CategoryOf(placement) != selected)
            _game.ChooseBuild(placement);
    }

    public void Log(string message)
    {
        if (_messages.LastOrDefault() == message)
            return;
        _messages.Enqueue(message);
        if (_messages.Count > 3) _messages.Dequeue();
        _message.Text = string.Join("\n", _messages.Reverse());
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
    private string SiteDescription(BuildingKind kind,string original) => !_game.Sim.HasFood ? original : kind switch
    {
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
            _stocks[resource].Text = LedgerValue(balance);
            _flows[resource].Text = sim.ObservationNation < 0 ? "World total" :
                $"+{LedgerValue(nation.Production[i], true)}   −{LedgerValue(nation.Consumption[i], true)}";
            string capacity = resource == Resource.Gold ? "Treasury" : $"Capacity {sim.Storage(nation.Id, resource):0}";
            _stocks[resource].TooltipText = sim.ObservationNation < 0 ? $"{resource} · World total {balance:N2}" :
                $"{resource} {balance:N2}  ·  {capacity}\nYesterday   +{nation.Production[i]:N2}   −{nation.Consumption[i]:N2}";
            if(resource==Resource.Food&&sim.HasFood&&sim.ObservationNation>=0)
            {
                var days=sim.FoodRisk(nation.Id);
                _flows[resource].Text=$"{(days<4?"! ":"")}{nation.Production[0]-nation.Consumption[0]:+0.#;-0.#;0}/d · {days:0}d";
                _flows[resource].AddThemeColorOverride("font_color",days<4?Ui.Red:Ui.Green);
                _stocks[resource].TooltipText+="\nOpen Food and agriculture";
            }
            if (resource == Resource.Gold && sim.ObservationNation >= 0)
                _stocks[resource].TooltipText += $"\nOutside market earnings yesterday {nation.Money.LastMarketIncome:N2} gold" +
                    $"\nCurrent rate {sim.MarketRate(nation):P0} · Full reserve {sim.MarketReserve(nation):N0} gold" +
                    "\nOutside income tapers above 75% of reserve. Sales and taxes continue.";
        }
        var people = sim.State.Citizens.Values.Where(c => c.Nation == 0).ToArray();
        int beds = sim.Beds(0);
        _population.Text = $"{people.Length} / {beds} residents  ·  {sim.Wellbeing(0):0}% happy";
        _populationFill.Value = Math.Clamp(people.Length / (double)Math.Max(1, beds) * 100, 0, 100);
        _population.AddThemeColorOverride("font_color", people.Length > beds ? Ui.Red : Ui.Paper);
        string pressure = people.Length > beds ? " · OVERCROWDED" : "";
        _foodStatus.Text = nation.MealCoverage < .99f ? $"Rations {nation.MealCoverage:P0}{pressure}" :
            $"Food reserve {sim.FoodDays(0, people.Length):0.#} days{pressure}";
        _foodStatus.AddThemeColorOverride("font_color", nation.MealCoverage < .99f || people.Length > beds ? Ui.Red : Ui.Green);
        _population.TooltipText = $"{beds} beds · {people.Count(c => sim.CanOrder(c, 0))} workers · {people.Count(c => !c.Adult)} children\n" +
            $"{people.Count(c => c.Workplace != 0 || c.WorkOrder == WorkerOrder.Gather)} employed · {people.Count(c => c.Unit is not null)} military";
        int minute = (int)(sim.Calendar % 1 * 1440);
        _calendar.Text = $"Y {sim.Date.Year} · D {sim.Date.DayOfYear:00}   {minute / 60:00}:{minute % 60:00}";
        _tax.Text = sim.PolicyActive(nation.Id, CivicPolicy.WageRelief)
            ? $"{nation.Tax:P0} → {sim.EffectiveWageTax(nation.Id):P1}" : $"{nation.Tax:P0}";
        foreach (var (speed, button) in _speeds) button.SetPressedNoSignal(speed == _game.Speed);
        if(_era!=null&&_work!=null&&nation.Knowledge is {} knowledge)
        {
            string? goal=nation.Research.Queue.FirstOrDefault();
            var study=goal==null?null:sim.Rules.Technologies[goal];
            _era.Text=$"◆ {knowledge.Age} · "+(knowledge.Commissioned?"Advancing":study?.Name??AgeBook.Name(knowledge.Age));
            _era.TooltipText=sim.StudySummary(nation.Id);
            _work.Value=knowledge.Commissioned?knowledge.Transition/sim.ProjectWork(nation.Id):
                goal!=null?nation.Research.Progress.GetValueOrDefault(goal)/study!.Work:0;
        }
        float constructionSpeed = sim.Policy(0).Factor(NationEffect.Construction);
        foreach (var (type, button) in _build)
        {
            button.SetPressedNoSignal(type == _game.Placement);
            string? requirement = sim.Rules.Buildings[type].Technology;
            string? lockReason = type == BuildingKind.FreightStation && !sim.HasLocalInventories ? "Requires local inventories" :
                requirement is not null && !nation.Research.Completed.Contains(requirement) ? $"Requires {sim.Rules.Technologies[requirement].Name}" : null;
            if(sim.HasAges)
            {
                var reason=sim.BuildLock(nation.Id,type);
                button.Visible=_future||reason==null;
                button.Text=(reason==null?"":"◇ ")+(reason==null&&!sim.Studies(nation.Id).PreserveDesigns?sim.DesignName(type,sim.CurrentAge(nation.Id)):sim.Rules.Buildings[type].Name);
                lockReason=reason??lockReason;
                button.Disabled=lockReason!=null&&reason==null;
            }
            else button.Disabled = lockReason is not null;
            if (sim.HasAges || requirement is not null || lockReason is not null)
            {
                var rule = sim.Rules.Buildings[type];
                var heading = lockReason is null ? button.Text : $"{button.Text} · {lockReason}";
                float seconds = rule.Seconds / constructionSpeed;
                button.TooltipText = $"{heading}\n{SiteDescription(type,rule.Description)}\n{Ui.Cost(rule.Cost)} · {seconds:0.#}s with {rule.Builders} builders";
            }
        }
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
        if (_explore is not null)
            _explore.Visible = _game.Soldiers.Any(id => sim.State.Citizens.GetValueOrDefault(id)?.Unit == UnitKind.Scout);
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
            else if (queued > 0) status = "✓  Release to queue the connected route";
            var details = new List<string> { status };
            if (_game.PlacementPoint is Point p)
            {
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
            else if (!Simulation.IsRouteSegment(site.Kind))
                queued.Add((site.Id, $"{sim.Rules.Buildings[site.Kind].Name} #{site.Id}   {site.Progress:P0}   ·   Crew {sim.Builders(site)}/{sim.StaffingLimit(site)}" +
                    (site.Priority > 0 ? "   ↑" : ""), site.Progress, sim.Builders(site) == 0));
            else if (!grouped.Contains(site.Id))
            {
                var route = sim.RoadRoute(site).ToArray();
                grouped.UnionWith(route.Select(segment => segment.Id));
                string name = site.Kind == BuildingKind.Road ? "Road route" : "Fortifications";
                queued.Add((site.Id, $"{name}   {route.Count(segment => segment.Complete)}/{route.Length} built",
                    route.Average(segment => segment.Progress), !route.Any(segment => !segment.Complete && sim.Builders(segment)>0)));
            }
        }
        _queueButton.Text = $"Queue ({queued.Count})";
        _queueButton.SetPressedNoSignal(_queue.Visible);
        if (!_queue.Visible) return;
        var home = sim.State.Nations[0];
        int active = sites.Sum(sim.Builders);
        int waiting = sites.Count(b => sim.Builders(b) == 0);
        _crewStatus.Text = $"{active} {(active == 1 ? "builder" : "builders")}  ·  {waiting} awaiting a crew  ·  {home.Administration.FreeWorkers} reserved";
        if (home.Administration.Paused) _crewStatus.Text += "\nAutomation paused in Overview.";
        else if (!home.StaffManualConstruction && sites.Any(b => (!b.Complete || b.Improvement?.Kind == ImprovementKind.Upgrade) && sim.Builders(b) == 0))
            _crewStatus.Text += "\nTurn on Auto work or send a crew to a site.";
        if (!_queueEntries.Keys.SequenceEqual(queued.Select(entry => entry.Site)) || _queueItems.GetChildCount() == 0)
        {
            Ui.Clear(_queueItems);
            _queueEntries.Clear();
            if (sites.Length == 0)
                Ui.Text(_queueItems, "No sites queued.", 14, Ui.Muted);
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
        string key = $"{person?.Id}/{site?.Id}/{_game.SelectedBuildingCount}/{site?.Nation}/{_game.Spectating}/{site?.Kind}/{site?.Complete}/{site?.Level}/{site?.Improvement?.Kind}/{site?.GateClosed}/{site?.Priority}/{sim.State.Nations[0].ConstructionAutomation}/{sim.State.Nations[0].StaffManualConstruction}/{military}";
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
            }
            _summary = Ui.Text(controls, "", 14);
            _summary.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            if (!_game.Spectating && site is { Nation: 0, Complete: false })
            {
                var row = Ui.Row(_details);
                if (sim.CanAutoStaff(site))
                    Ui.Button(row, site.Priority == 0 ? "Prioritize" : "Clear priority", () => sim.TogglePriority(0, site.Id));
                Ui.Button(row, "Cancel site", () => sim.Cancel(0, site.Id));
                Ui.Button(_details, "Assign idle crew", () => Log($"{sim.AssignIdleCrew(site)} workers assigned."));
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
        if (person is not null)
        {
            _title.Text = person.Name;
            string workplace = sim.State.Buildings.TryGetValue(person.Workplace, out var work) ? sim.Rules.Buildings[work.Kind].Name : "Unassigned";
            string home = sim.State.Buildings.TryGetValue(person.Home, out var house) ? $"{sim.Rules.Buildings[house.Kind].Name} #{house.Id}" : "Unhoused";
            _summary.Text = $"{sim.State.Nations[person.Nation].Name} · Citizen #{person.Id}\n\n" +
                $"{sim.Occupation(person)} · {(sim.IndoorWorkplace(person) != null ? "Working inside" : ActivityText(person.Activity))}\nAge {person.Age:0.0}    Health {person.Health:0}\n" +
                $"Happiness {person.Happiness:0}%    Hunger {person.Hunger:0}%\nHome  {home}\nWorkplace  {workplace}\n" +
                $"Wealth  {person.Wealth:0.0} gold" + (person.Cargo > 0 ? $"\n{(person.CartInUse ? "Horse cart" : "Carrying")}  {person.Cargo:0.0} {person.CargoKind}" : "");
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
                    (sim.HasLocalInventories ? $"\nField rations {sim.FieldDays(person):0.0} days · {sim.Readiness(person)}" : "") +
                    (sim.State.Companies.TryGetValue(person.Company, out var company) ? $"\n{company.Name}" : "") +
                    (person.Orders.Count > 0 ? $"\nQueued orders  {person.Orders.Count}" : "");
        }
        else if (site is not null)
        {
            var rule = sim.Rules.Buildings[site.Kind];
            _title.Text = sim.DesignName(site);
            string work = site.Complete && rule.DropOff is Resource material
                ? $"Worker drop-off  ·  {material}" : site.Complete ? $"{sim.Workers(site.Id)} / {sim.StaffingCapacity(site)} jobs filled" :
                $"{site.Progress:P0} built · {sim.Workers(site.Id)} / {rule.Builders} builders";
            if (site.Complete && Simulation.IndoorJob(site.Kind) && (site.Nation == sim.ObservationNation || sim.ObservationNation < 0))
                work += $" · {sim.WorkingInside(site)} inside";
            if (site is { Nation: 0, Complete: false } && sim.Workers(site.Id) == 0 && !sim.CanAutoStaff(site))
                work += "\nSelect workers and right-click this site.";
            if (site.Kind == BuildingKind.Road)
            {
                var route = sim.RoadRoute(site).ToArray();
                work = $"{route.Count(segment => segment.Complete)}/{route.Length} segments paved · {route.Sum(segment => sim.Workers(segment.Id))} workers\n" +
                    "Assign a crew anywhere along the route. They'll continue to connected segments.";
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
            if (sim.HasLocalInventories)
            {
                var materials = Enum.GetValues<Resource>().Where(resource => resource != Resource.Gold);
                if (!site.Complete)
                {
                    work += "\nOn site  " + string.Join(" · ", rule.Cost.Where(item => item.Key != Resource.Gold).Select(item =>
                        $"{item.Key} {sim.ConstructionMaterials(site, item.Key):0.#}/{(item.Value * (1 - site.Progress)):0.#}"));
                    work += "\nAssigned builders collect materials before starting work.";
                }
                else if (materials.Any(resource => sim.DepotCapacity(site, resource) > 0))
                    work += "\nLocal stock  " + string.Join(" · ", materials.Where(resource => sim.DepotCapacity(site, resource) > 0)
                        .Select(resource => $"{resource} {sim.LocalStock(site, resource):0.#}/{sim.DepotCapacity(site, resource):0.#}"));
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
