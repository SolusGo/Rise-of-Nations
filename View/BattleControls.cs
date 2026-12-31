using Godot;
using Sovereign.Core;
using MusterPreset=Sovereign.Core.Muster;

namespace Sovereign.View;

internal enum OfficerChoice { Balanced, Veteran, ExperiencedLeader, Fitness }
internal sealed class BattleOptions
{
    public List<FieldTemplate> Drills {get;set;}=[];
    public List<ArmyPattern> Schemes {get;set;}=[];
    public MusterPreset Grouping {get;set;}=MusterPreset.Balanced;
    public OfficerChoice Appointment {get;set;}
    public bool Resume {get;set;}
    public Delegation Assignment {get;set;}=Delegation.Manual;
    public int[] Numbers {get;set;}=Enumerable.Range(0,10).ToArray();
    public bool Officers {get;set;}=true;
    public bool Routes {get;set;}=true;
    public bool Readiness {get;set;}=true;
    public bool Reach {get;set;}
    public bool Supports {get;set;}=true;
    public bool Frontage {get;set;}=true;
    public bool LockBearing {get;set;}
    public bool RoleMarkers {get;set;}=true;
    public bool AutoFit {get;set;}=true;
    public int Opacity {get;set;}=85;
    public int Interval {get;set;}=145;
    public Formation Foot {get;set;}=Formation.Line;
    public Formation Mounted {get;set;}=Formation.Line;
    public Formation Archers {get;set;}=Formation.Line;
    public Formation Guns {get;set;}=Formation.Line;
    public Cohesion Cohesion {get;set;}=Cohesion.Strict;
    public Key Toggle {get;set;}=Key.F12;
    public bool Compact {get;set;}
    public bool Sticky {get;set;}
    public int Timeout {get;set;}=6;
    public int Auto {get;set;}
    public bool Banners {get;set;}=true;
    public bool Posts {get;set;}=true;
    public Dictionary<int,int[]> Keys {get;set;}=[];
}

public sealed partial class Game
{
    private static readonly string[][] TreeOrders=[
        ["Move","Facing","Formation","Combat","Adjust","Delegate","Leadership","Fieldcraft","Army","Camera"],
        ["Move here","Follow officer","Charge","Advance","Fall back","Stop","Retreat","Regroup","Reserve","March"],
        ["Direction","Face enemy","Maintain","Nearest threat","Reverse","Face target","Automatic"],
        ["Line","Shield wall","Loose","Square","Circle","Wedge","Column","Staggered","Phalanx","Mixed arms"],
        ["Fire at will","Hold fire","Volley","Focus target","Draw melee","Draw ranged","Brace","Hold line","Skirmish","Controlled"],
        ["Spread out","Stand closer","Add depth","Widen","Close ranks","Reform","Reverse face","Reverse ranks","Restore","Automatic"],
        ["Reclaim","Automatic","Aggressive","Defensive","Cautious","Guard archers","Skirmish","Hold reserve","Reinforce","More…"],
        ["Rally","Hold fast","Inspire","Forced march","Brace","Volley","Reform","Withdraw","Commit","Standard"],
        ["Testudo","Pike square","Crescent","Left echelon","Right echelon","Mark reserve","Resupply","Deploy guns","Pack guns","Exercises"]
    ];
    private static readonly Formation[] BattleShapes=[Formation.Line,Formation.ShieldWall,Formation.Loose,Formation.Square,Formation.Circle,
        Formation.Wedge,Formation.Column,Formation.Staggered,Formation.Phalanx,Formation.MixedArms,
        Formation.Testudo,Formation.PikeSquare,Formation.Crescent,Formation.EchelonLeft,Formation.EchelonRight];
    private static readonly Color[] Livery=[new("#80d7ec"),new("#f6ca76"),new("#83edbf"),new("#ed9788"),new("#cbadfd"),new("#efebde")];
    private BattleOptions FieldPrefs=>_options.Battlefield;
    private bool _battle,_planning,_closeCamera;
    private int _branch,_repeat,_lastSelected;
    private float _fieldTime,_fieldRefresh;
    private string _pointOrder="",_fieldNote="";
    private Control? _battleBar;
    private Label? _battleStats;
    private Point? _battleStart;
    private readonly List<(Rect2 Box,int Id)> _standards=[];
    private readonly List<TacticalSlot> _deployment=[];
    private readonly HashSet<int> _participating=[];
    private readonly List<(Button Button,int Number)> _wingButtons=[];
    private readonly List<(Button Button,int Index)> _orderButtons=[];
    private IEnumerable<Wing> OwnWings=>Sim.FieldArmy.Wings.Values.Where(w=>w.Nation==0);
    private Wing[] MarkedWings()=>OwnWings.Where(w=>w.Members.Any(Soldiers.Contains)).ToArray();
    private int[] GroupKeys => FieldPrefs.Numbers is { Length:10 } map && map.All(k=>k>=0&&k<10) && map.Distinct().Count()==10
        ?map:FieldPrefs.Numbers=Enumerable.Range(0,10).ToArray();
    private int[] FieldKeys(int category)=>FieldPrefs.Keys.TryGetValue(category,out var k)&&k.Length==10?k:Enumerable.Range(1,10).ToArray();

    private void ResetBattle()
    {
        if(_battleBar!=null){_battleBar.Visible=false;_battleBar.QueueFree();}
        _battleBar=null;_battleStats=null;
        if(_followFormation!=0)EndTracking();
        if(_fieldReturn is {} previous && _closeCamera && Camera!=null && GodotObject.IsInstanceValid(Camera)) Camera.RecallView(previous);
        _fieldReturn=null;
        _battle=_planning=_closeCamera=false;
        _repeat=_branch=0;
        _participating.Clear(); _standards.Clear(); _plannedSlots.Clear(); CancelField();
        _lastSelected=Soldiers.Count;
        if(_hud!=null)_hud.CivilDock.Visible=true;
    }

    internal void ToggleBattle(){if(_battle)ResetBattle();else OpenBattle();}
    private void OpenBattle()
    {
        if(!_playing||Spectating||_hud==null)return;
        var ids=People(Soldiers).Where(c=>Simulation.FieldFit(c,0)).Select(c=>c.Id).ToArray();
        if(ids.Length==0)ids=Sim.State.Citizens.Values.Where(c=>Simulation.FieldFit(c,0)).Select(c=>c.Id).ToArray();
        if(ids.Length==0){_hud.Log("Recruit troops at a barracks to take battlefield command.");return;}
        CancelCommand();
        _battle=true;_hud.CivilDock.Visible=false;
        int sequence=Sim.FieldArmy.Sequence;
        Sim.Organise(0,ids.Where(i=>Sim.InWing(Sim.State.Citizens[i])==null),FieldPrefs.Grouping,true);
        foreach(var w in OwnWings.Where(w=>w.Id>sequence))
        {
            var shape=w.Number switch{2=>FieldPrefs.Archers,3 or 4=>FieldPrefs.Mounted,7=>FieldPrefs.Guns,_=>FieldPrefs.Foot};
            w.Plan=w.Plan with{Shape=Sim.FormationIssue(w,shape)==null?shape:Formation.Line,
                Spacing=FieldPrefs.Interval*.01f,Cohesion=FieldPrefs.Cohesion};
            w.Orders=w.Orders with {Resume=FieldPrefs.Resume};
            if(FieldPrefs.Appointment!=OfficerChoice.Balanced)
            {
                var nominee=Sim.Ranks(w).Where(c=>!c.Field!.Routed).MaxBy(c=>FieldPrefs.Appointment switch{
                    OfficerChoice.Veteran=>c.Experience,OfficerChoice.Fitness=>100-c.Fatigue,_=>c.Field!.Command});
                if(nominee!=null)Sim.Appoint(w,nominee.Id);
            }
            if(FieldPrefs.Assignment!=Delegation.Manual)Sim.DelegateWing(w,FieldPrefs.Assignment);
        }
        _participating.UnionWith(ids);
        if(Soldiers.Count==0)ChooseUnits(ids);
        _fieldNote="Right-drag a front   ·   Shift adds groups   ·   F11 repeats";
        DrawBattleBar(0);
    }

    private void SelectWings(IEnumerable<Wing> wings,bool add)
    {
        var ids=wings.SelectMany(w=>Sim.Ranks(w)).Select(c=>c.Id).ToArray();
        if(ids.Length==0){Note("No troops in this group");return;}
        ChooseUnits(add?Soldiers.Concat(ids):ids);
        _participating.UnionWith(ids);
        MilitaryVoice(MilitaryReply.Select);
        _fieldRefresh=0;
    }

    private void FieldNumber(int number,bool add,bool assign)
    {
        if(assign&&number!=0)
        {
            foreach(var w in MarkedWings().Where(w=>!w.Locked))w.Number=number;
            _fieldRefresh=0;return;
        }
        SelectWings(OwnWings.Where(w=>(number==0||w.Number==number)&&w.Members.Any(_participating.Contains)),add);
    }

    private bool BattleKey(Key key,InputEventKey input)
    {
        if(key==FieldPrefs.Toggle && !input.AltPressed&&!input.CtrlPressed){ToggleBattle();return true;}
        if(!_battle||input.AltPressed)return false;
        if(key==Key.Escape)
        {
            if(_battleStart!=null||_pointOrder!="")CancelField();
            else if(_branch!=0)DrawBattleBar(0);else ResetBattle();
            return true;
        }
        if(key>=Key.Key0&&key<=Key.Key9){FieldNumber(Array.IndexOf(GroupKeys,(int)key-(int)Key.Key0),input.ShiftPressed,input.CtrlPressed);return true;}
        if(key==Key.F11){if(_repeat>0)IssueField(_repeat/100,_repeat%100);return true;}
        if(key<Key.F1||key>Key.F10)return false;
        int index=Array.IndexOf(FieldKeys(_branch),(int)key-(int)Key.F1+1);
        if(index>=0&&index<TreeOrders[_branch].Length)IssueField(_branch,index);
        return true;
    }

    private void Note(string message)
    {
        _fieldNote=message; _fieldRefresh=0;
        _hud?.Log(message);
    }

    private void DrawBattleBar(int category)
    {
        _branch=category;_fieldTime=_clock+FieldPrefs.Timeout;_fieldRefresh=0;
        if(_battleBar!=null){_battleBar.Visible=false;_battleBar.QueueFree();}
        _wingButtons.Clear();_orderButtons.Clear();
        var width=Math.Min(875,GetViewport().GetVisibleRect().Size.X-356);
        var bar=Ui.Card(_hud!.Root,0,1,0,1,18,FieldPrefs.Compact?-181:-225,width+18,-16);
        bar.AddThemeStyleboxOverride("panel",Ui.Frame(new("#0c1d29f7"),new("#b69860"),11,7));
        _battleBar=bar;
        var body=Ui.Column(bar,4);
        var row=Ui.Row(body,6);
        Ui.Text(row,category==0?"FIELD COMMAND":"FIELD   /   "+TreeOrders[0][category-1].ToUpperInvariant(),15,Ui.Gold,true);
        Ui.Space(row);
        if(category!=0)Chip(row,"‹ Back",()=>DrawBattleBar(0));
        Chip(row,"Army",()=>ArmyDesk());
        Chip(row,_planning?"Planning…":"Plan",()=>{_planning=!_planning;DrawBattleBar(category);},"Stage positions without interrupting the world",_planning);
        if(Sim.FieldArmy.Deployment.Count>0)Chip(row,"Execute",ExecuteField);
        Chip(row,_closeCamera?"Return":"Lens",FieldLens);
        Chip(row,"Tools",FieldTools,"Follow, locate, select troops by status or recall groups");
        Chip(row,"Exit · "+FieldPrefs.Toggle,ResetBattle);
        var numbers=Ui.Row(body,4);
        for(int n=0;n<=9;n++)
        {
            int num=n;
            var b=Chip(numbers,"",()=>FieldNumber(num,Input.IsKeyPressed(Key.Shift),Input.IsKeyPressed(Key.Ctrl)),Simulation.Corps[n]);
            b.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
            _wingButtons.Add((b,n));
        }
        _battleStats=Ui.Text(body,"",13,Ui.Paper);
        _battleStats.ClipText=true;
        var grid=new GridContainer {Columns=5};
        body.AddChild(grid);
        for(int i=0;i<TreeOrders[category].Length;i++)
        {
            int index=i;
            var btn=Chip(grid,$"F{FieldKeys(category)[i]}   {TreeOrders[category][i]}",()=>IssueField(category,index));
            btn.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
            btn.AddThemeFontSizeOverride("font_size",13);
            _orderButtons.Add((btn,index));
        }
    }

    private MapBookmark? _fieldReturn;
    private void FieldLens()
    {
        if(_closeCamera && _fieldReturn is {} previous)
        {
            Camera.RecallView(previous);
            _closeCamera=false;_fieldReturn=null;
            if(_battle)DrawBattleBar(_branch);
            return;
        }
        _fieldReturn=Camera.CaptureView("Before field",true);
        _closeCamera=true;
        var pos=MarkedWings().FirstOrDefault()?.Centre??Camera.FocusPoint;
        Camera.RecallView(Camera.CaptureView("Field",true) with {Position=pos,Zoom=21});
        if(_battle)DrawBattleBar(_branch);
    }

    private string? Unavailable(Wing w,int branch,int i)
    {
        if(branch==3||branch==8&&i<5)return Sim.FormationIssue(w,BattleShapes[i+(branch==3?0:10)]);
        if(branch==4&&i==6&&!Sim.Ranks(w).Any(Simulation.Pole))return "Needs spears";
        if(branch==4&&i is 0 or 1 or 2 or 5 or 8 or 9 && !Sim.Ranks(w).Any(Simulation.Bow))return "Needs ranged troops";
        if(branch==8&&i is 7 or 8 && !Sim.Ranks(w).Any(c=>Simulation.ArmGroup(c)==7))return "Needs artillery";
        if(branch==7)return Sim.SignalProblem(w,(Core.Signal)i);
        return null;
    }

    private void BattleFrame()
    {
        if(!_battle)
        {
            if(FieldPrefs.Auto>0 && Soldiers.Count>=FieldPrefs.Auto&&_lastSelected!=Soldiers.Count&&!WorldInputBlocked)OpenBattle();
            _lastSelected=Soldiers.Count;return;
        }
        if(_overlay!=null||_battleStats==null)return;
        if(_branch!=0&&!FieldPrefs.Sticky&&_clock>_fieldTime)DrawBattleBar(0);
        if(_ink!=null)_ink.Dirty=true;
        if(_clock<_fieldRefresh)return;
        _fieldRefresh=_clock+.18f;
        _participating.UnionWith(Soldiers);
        var active=MarkedWings();
        var current=OwnWings.Where(w=>w.Members.Any(_participating.Contains)).ToArray();
        var numbers=GroupKeys;
        foreach(var (b,n) in _wingButtons)
        {
            var set=current.Where(w=>n==0||w.Number==n).ToArray();
            int count=set.Sum(w=>w.Members.Count);
            string label=n==0?"All":n.ToString();
            b.Text=$"{(numbers[n]==n?label:$"[{numbers[n]}] {label}")} · {count}";
            b.Disabled=count==0;
            b.Modulate=set.Any(active.Contains)?Ui.Gold:Ui.Paper;
            b.TooltipText=string.Join("\n",set.Select(w=>WingReadout(w,false)));
        }
        foreach(var (button,i) in _orderButtons)
        {
            string? reason=_branch==0?null:active.Length==0?"Select a formation":
                active.All(w=>Unavailable(w,_branch,i)!=null)?Unavailable(active[0],_branch,i):null;
            button.Disabled=reason!=null;
            if(_branch==7 && active.Length>0)
            {
                button.TooltipText=Sim.SignalSummary(active[0],(Core.Signal)i)+(reason==null?"":"\n"+reason);
                continue;
            }
            button.TooltipText=reason??TreeOrders[_branch][i]+" · "+(_branch switch
            {
                1=>"Move or disengage with the selected ranks",2=>"Change the direction soldiers face",
                3=>"Soldiers travel to new positions",4=>"Set weapon handling and fire discipline",
                5=>"Adjust the current ranks",6=>"Give or reclaim officer control",7=>"Uses commander recovery time",
                _=>"Select with mouse or the displayed key"
            });
        }
        string summary="Select a group above";
        if(active.FirstOrDefault() is {} first)
        {
            var people=active.SelectMany(Sim.Ranks).ToArray();
            var officer=Sim.State.Citizens.GetValueOrDefault(first.Officer);
            summary=$"{people.Length}   ·   {first.Name}   /   {Words(first.Plan.Shape)}   /   {Words(first.Action)}   /   {first.Fire}   ·   {officer?.PersonalName}   ·   {first.Delegate}";
            if(!FieldPrefs.Compact)summary+=$"\nMorale {active.Average(w=>w.Morale):0}   ·   Discipline {active.Average(w=>w.Discipline):0}   ·   Stamina {active.Average(w=>w.Stamina):0}   ·   Integrity {active.Average(w=>w.Integrity):0}%   ·   Shots {people.Where(c=>c.Unit==UnitKind.Archer).Sum(Simulation.Arrows)}   ·   Rations {people.Sum(c=>c.Rations):0.#}   ·   {people.Count(c=>c.Field!.Routed)} routing";
        }
        _battleStats.Text=summary+"\n"+(_pointOrder!=""?"Target   /   "+_pointOrder+"     ·     Esc cancels":_fieldNote);
    }
}
