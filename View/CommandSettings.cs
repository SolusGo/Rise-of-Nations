using Godot;
using Sovereign.Core;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Sovereign.View;

internal enum MarkerStyle { All, Selected, OutlineAndDots, Outline, Centre, Disabled }
internal enum RouteStyle { Off, Minimal, Standard, Detailed, Tactical }
internal enum Bars { Selected, Always, Damaged, Combat, Held, Never }
internal enum Labels { Held, Always, Selected, Important, Never }
internal enum Supplies { Low, Critical, Always, Selected, Off }
internal enum Responses { All, Reduced, AudioOnly, VisualOnly, Minimal, Disabled }
internal enum LayerPreset { Minimal, Standard, Military, Logistics, Economic, Detailed, Custom }
internal enum Scope { Primary, Selected, Formation }
internal enum CommandPreset { StandardRTS, Classic, CompetitiveRTS, TacticalCommander, Cinematic, Custom }
internal sealed record Stroke(Key Key, int Mask = 0);
internal sealed class CommandOptions
{
    public BattleOptions Battlefield {get;set;}=new();
    public NavigationOptions Navigation { get; set; } = new();
    public CommandPreset Preset {get;set;}
    public Dictionary<string,Stroke> Keys {get;set;} = [];
    public Dictionary<string,int> Mouse {get;set;} = [];
    public bool SelectionSound {get;set;} = true;
    public bool SmartArmy {get;set;}
    public bool DoubleSelect {get;set;} = true;
    public bool Portraits {get;set;} = true;
    public bool Drag {get;set;} = true;
    public bool Workplace {get;set;} = true;
    public AfterBuild FinishBuilding {get;set;} = AfterBuild.Hold;
    public bool Gathering {get;set;} = true;
    public bool Preview {get;set;} = true;
    public bool PathsSeparate {get;set;}
    public bool Waypoints {get;set;} = true;
    public bool Persistent {get;set;}
    public bool Rings {get;set;} = true;
    public bool HighContrast {get;set;}
    public bool Colourblind {get;set;}
    public bool ReducedMotion {get;set;}
    public bool ReducedFlash {get;set;}
    public bool WorkerAlerts {get;set;} = true;
    public bool OverrideFounderPresentation {get;set;}
    public bool HistoricInstitutions {get;set;} = true;
    public bool SuggestBuildings {get;set;} = true;
    public bool SuggestDecisions {get;set;} = true;
    public bool ProductionAlerts {get;set;} = true;
    public int AlertSeverity {get;set;} = 1;
    public HashSet<string> MutedAlerts {get;set;} = [];
    public bool ArmyAlerts {get;set;} = true;
    public bool Tactical {get;set;}
    public bool ShowRanges {get;set;} = true;
    public bool ShowVision {get;set;}
    public bool ShowPaths {get;set;} = true;
    public bool ShowHealth {get;set;} = true;
    public bool ShowEnemies {get;set;} = true;
    public bool CompanyBars {get;set;} = true;
    public bool StatusIcons {get;set;} = true;
    public bool ShowRallies {get;set;} = true;
    public bool ShowSupply {get;set;} = true;
    public bool ShowWork {get;set;}
    public bool ShowOrders {get;set;} = true;
    public bool WarnFood {get;set;} = true;
    public bool ConfirmAttack {get;set;}
    public bool AutoDistribute {get;set;}
    public bool Adjustments {get;set;} = true;
    public MarkerStyle Markers {get;set;}
    public Responses Acknowledgements {get;set;}
    public RouteStyle Paths {get;set;} = RouteStyle.Standard;
    public Bars Health {get;set;}
    public Labels Names {get;set;}
    public Supplies Supply {get;set;}
    public LayerPreset Layers {get;set;} = LayerPreset.Standard;
    public Scope RangeScope {get;set;} = Scope.Formation;
    public FormationPlan Plan {get;set;} = new(Shape:Formation.Line);
    public RetreatTo Refuge {get;set;} = RetreatTo.Settlement;
    public int Threshold {get;set;} = 8;
    public int HistoryDepth {get;set;} = 8;
    public int Reports {get;set;} = 24;
    public int Wounded {get;set;} = 90;
    public int FoodDays {get;set;} = 1;
    public int Defend {get;set;} = 14;
    public int Follow {get;set;} = 5;
    public int Cursor {get;set;} = 18;
    public int Ring {get;set;} = 2;
    public int Marker {get;set;} = 100;
    public int Duration {get;set;} = 2200;
    public int FormationSize {get;set;} = 100;
    public int Opacity {get;set;} = 95;
    public int PathWidth {get;set;} = 2;
    public int PathOpacity {get;set;} = 78;
    public int Label {get;set;} = 13;
    public int Bar {get;set;} = 34;
    public int Notice {get;set;} = 5;
    public int Cooldown {get;set;} = 45;
    public int Hover {get;set;} = 280;
    public int Voice {get;set;} = 100;
    public int ArmyVoice {get;set;} = 100;
    public int WorkerVoice {get;set;} = 100;
    public int Feedback {get;set;} = 100;
    public int Warnings {get;set;} = 75;
}

public sealed partial class Game
{
    private CommandOptions _options = new();
    private const string OptionsFile = "user://command-control.json";
    private bool CanHear => _options.Acknowledgements is not (Responses.Disabled or Responses.VisualOnly);
    private bool CanShow => _options.Acknowledgements is not (Responses.Disabled or Responses.AudioOnly);
    private bool Tactical => _options.Tactical || HeldKey("TacticalHold") || _options.Paths == RouteStyle.Tactical;
    private static readonly Dictionary<string,int> Gestures = new()
    {
        ["Building list"]=4, ["Military"]=6, ["Workers"]=1, ["Subtract"]=3, ["Add"]=2,
        ["Force move"]=4, ["Context"]=5, ["Spacing"]=1, ["Lock facing"]=4, ["Queue"]=2
    };
    private static readonly Dictionary<string,Stroke> Bindings = CommandKeys();
    private static Dictionary<string,Stroke> CommandKeys()
    {
        // Modifiers are resolved before unmodified legacy actions. 1 Ctrl, 2 Shift, 4 Alt.
        Dictionary<string,Stroke> keys = new()
        {
            ["Cycle"]=new(Key.Tab), ["Military"]=new(Key.Tab,1), ["Civilians"]=new(Key.Tab,2),
            ["Restore"]=new(Key.Backspace), ["Previous"]=new(Key.Backspace,1), ["CycleType"]=new(Key.Tab,3),
            ["Visible"]=new(Key.A,1), ["National"]=new(Key.A,3), ["Idle"]=new(Key.A,4),
            ["Independent"]=new(Key.I,1), ["Company"]=new(Key.K,1), ["EquivalentSites"]=new(Key.B,1),
            ["Repeat"]=new(Key.R,1), ["Reform"]=new(Key.F,1), ["Reverse"]=new(Key.F,2),
            ["Tactical"]=new(Key.T,1), ["TacticalHold"]=new(Key.Quoteleft), ["Ranges"]=new(Key.G,1),
            ["Status"]=new(Key.Alt), ["Paths"]=new(Key.Space,1), ["Commands"]=new(Key.Slash,1),
            ["Retreat"]=new(Key.T,4), ["Resupply"]=new(Key.U,1), ["Home"]=new(Key.H,1),
            ["Defend"]=new(Key.D,1), ["Escort"]=new(Key.E,1), ["Regroup"]=new(Key.G,4),
            ["Stop"]=new(Key.S,1), ["History"]=new(Key.Y,1), ["Alerts"]=new(Key.J,1), ["NationalAlerts"]=new(Key.J,3),
            ["NextIdle"]=new(Key.I,4), ["PreviousIdle"]=new(Key.I,5), ["Roster"]=new(Key.M,1),
            ["Views"]=new(Key.B,4), ["RenameView"]=new(Key.F2,3), ["ClearView"]=new(Key.Delete,1),
            ["NextView"]=new(Key.Period,1), ["CentreSelection"]=new(Key.Space,4), ["CentreCompany"]=new(Key.K,4),
            ["LastAlert"]=new(Key.J,4), ["LastBattle"]=new(Key.M,4), ["LastBuild"]=new(Key.L,4),
            ["NearestIdle"]=new(Key.I,3), ["LastRecruit"]=new(Key.R,4), ["FollowView"]=new(Key.F,4)
        };
        for (int i=0; i<9; i++)
        {
            keys["SaveView"+(i+1)] = new((Key)((int)Key.F1+i),1);
            keys["View"+(i+1)] = new((Key)((int)Key.F1+i),2);
        }
        return keys;
    }

    private static int Modifiers(InputEventWithModifiers e) => (e.CtrlPressed?1:0)|(e.ShiftPressed?2:0)|(e.AltPressed?4:0);
    private int Mod(string name) => _options.Mouse.GetValueOrDefault(name,Gestures[name]);
    private static string ModText(int m) => ((m&1)!=0?"Ctrl+":"")+((m&2)!=0?"Shift+":"")+((m&4)!=0?"Alt+":"");
    private string Gesture(InputEventWithModifiers e, params string[] names) =>
        names.FirstOrDefault(n => Mod(n)==Modifiers(e)) ?? "";
    private bool Modified(InputEventWithModifiers e, string action) => (Modifiers(e)&Mod(action)) == Mod(action);
    private Stroke StrokeFor(string action) => _options.Keys.GetValueOrDefault(action, Bindings[action]);
    private string KeyLabel(string action)
    {
        var s = StrokeFor(action);
        return s.Key == Key.None ? "Unbound" : ModText(s.Mask)+KeyName(s.Key);
    }
    private bool HeldKey(string action)
    {
        var s = StrokeFor(action);
        return !WorldInputBlocked && s.Key != Key.None && !Conflicts(s) && Input.IsPhysicalKeyPressed(s.Key) &&
            ((s.Mask&1)==0 || Input.IsPhysicalKeyPressed(Key.Ctrl)) &&
            ((s.Mask&2)==0 || Input.IsPhysicalKeyPressed(Key.Shift)) &&
            ((s.Mask&4)==0 || Input.IsPhysicalKeyPressed(Key.Alt));
    }
    private bool Conflicts(Stroke s) => s.Key != Key.None && (s.Key==Key.Escape ||
        s.Mask == 0 && BoundAction(s.Key) != null || _groupKeys.Contains(s.Key) && s.Mask is 0 or 1 or 2 or 4 ||
        _legacySpeedKeys && ClassicSpeed(s.Key)!=0 && s.Mask==0 || s.Key == Key.F4 && s.Mask == 4);

    private void ReadCommandOptions()
    {
        try
        {
            var path = ProjectSettings.GlobalizePath(OptionsFile);
            if (File.Exists(path)) _options = JsonSerializer.Deserialize<CommandOptions>(File.ReadAllText(path), Balance.Json) ?? new();
            _options.Mouse ??= [];
            _options.MutedAlerts ??= [];
            _options.AlertSeverity = Math.Clamp(_options.AlertSeverity,0,2);
            _options.Navigation ??= new();
            _options.Battlefield ??= new();
            _options.Battlefield.Keys ??= [];
            _options.Battlefield.Schemes ??= [];
            _options.Battlefield.Drills ??= [];
            _options.Keys ??= [];
            _options.Plan ??= new(Shape:Formation.Line);
            _options.Reports = Math.Clamp(_options.Reports,1,80);
            foreach (string name in Gestures.Keys) if (Mod(name) is <1 or >7) _options.Mouse.Remove(name);
        }
        catch (Exception ex) when (ex is IOException or JsonException) { GD.PushWarning(ex.Message); }
    }

    private void SaveCommandOptions()
    {
        try
        {
            LocalJson.Write(ProjectSettings.GlobalizePath(OptionsFile),JsonSerializer.Serialize(_options,Balance.Json));
        }
        catch (Exception ex) when (CampaignSaves.IsSaveError(ex)) { _hud?.Log(ex.Message); }
    }

    private bool AdvancedKey(InputEventKey key)
    {
        if (WorldInputBlocked || Spectating || key.MetaPressed || !key.Pressed || key.Echo) return false;
        var code = key.PhysicalKeycode == Key.None ? key.Keycode : key.PhysicalKeycode;
        if(BattleKey(code,key))return true;
        if (code == Key.Escape) return CancelCommand();
        var mask = Modifiers(key);
        foreach (var name in Bindings.Keys)
        {
            var s = StrokeFor(name);
            if (s.Key == Key.None || s.Key != code || s.Mask != mask || Conflicts(s)) continue;
            _suppressedCameraKeys.Add(code);
            CommandKey(name);
            return true;
        }
        return false;
    }

    private void CommandKey(string name)
    {
        switch(name)
        {
            case "Cycle": CycleCategory(); break;
            case "Military": FilterTo(UnitFilter.Military); break;
            case "Civilians": FilterTo(UnitFilter.Civilians); break;
            case "Restore": FilterTo(UnitFilter.All); break;
            case "Previous": ChooseUnits(_memory.Previous(),false); break;
            case "CycleType": CycleRole(); break;
            case "Visible": case "National": case "Idle": case "Independent": MilitarySet(name); break;
            case "NextIdle": case "PreviousIdle": MilitarySet("Idle",name=="NextIdle"?1:-1); break;
            case "Company": SelectWholeCompanies(); break;
            case "EquivalentSites": if (Sim.State.Buildings.TryGetValue(Site,out var b) && b.Nation==0) EquivalentSites(b,false); break;
            case "Tactical": _options.Tactical=!_options.Tactical; _hud?.Log(_options.Tactical?"Tactical display on":"Tactical display off"); break;
            case "Repeat": RepeatReport(_history.LastOrDefault(Repeatable)); break;
            case "Stop" when CommandVessel is {} ship:
                _courseEdit = null;
                CourseResult(ship, ship.Position, "Stop", Sim.CancelSeaOrder(0,ship.Id,clear:true), "Vessel stopped.");
                break;
            case "Stop": case "Home": case "Regroup": case "Resupply": Direct(Enum.Parse<Tactic>(name)); break;
            case "Defend": case "Escort": Arm(Enum.Parse<Tactic>(name)); break;
            case "Retreat": if (_options.Refuge==RetreatTo.Selected) Arm(Tactic.Retreat); else Direct(Tactic.Retreat); break;
            case "Reform": Direct(Tactic.Move,SelectionCentre()); break;
            case "Reverse": _reverse = !_reverse; _nextPreview=0; break;
            case "Commands": CommandSettings(); break;
            case "Roster": ShowRoster(); break;
            case "History": Reports(); break;
            case "Alerts": DispatchCentre(); break;
            case "NationalAlerts": OpenBulletins(null); break;
            case "Status": case "Ranges": case "Paths": case "TacticalHold": break;
            default: Navigate(name); break;
        }
    }

    private static string Words(object name) => Regex.Replace(name.ToString() ?? "", "(?<=[a-z])(?=[A-Z0-9])"," ");
    private static HFlowContainer Flow(Node parent)
    {
        var flow = new HFlowContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        parent.AddChild(flow);
        return flow;
    }
    private static Button Chip(Node parent, string text, Action action, string hint = "", bool on = false)
    {
        var button = Ui.Button(parent,text,action,hint.Length==0 ? text : hint,on);
        button.AddThemeFontSizeOverride("font_size",14);
        return button;
    }
    private static void Check(Node parent, string text, bool value, Action<bool> set)
    {
        var control = new CheckBox { Text=text, ButtonPressed=value, TooltipText=text };
        control.Toggled += value => set(value);
        parent.AddChild(control);
    }
    private static void Pick<T>(Node parent, string name, T value, Action<T> set) where T:struct,Enum
    {
        var row = Ui.Row(parent,4);
        Ui.Text(row,name,14,Ui.Muted);
        var picker = new OptionButton { TooltipText=name };
        var choices = Enum.GetValues<T>();
        foreach (var c in choices) picker.AddItem(Words(c));
        picker.Select(Array.IndexOf(choices,value));
        picker.ItemSelected += i => set(choices[i]);
        row.AddChild(picker);
    }
    private static void NumberSetting(Node parent,string name,int value,int low,int high,Action<int> set,int step=1)
    {
        var row=Ui.Row(parent,6);
        Ui.Text(row,name,14,Ui.Muted);
        var box=new SpinBox { MinValue=low, MaxValue=high, Step=step, Value=value, TooltipText=name, CustomMinimumSize=new(86,28) };
        box.ValueChanged+=n=>set((int)n);
        row.AddChild(box);
    }
}
