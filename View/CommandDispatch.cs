using Godot;
using Sovereign.Core;
using Resource = Sovereign.Core.Resource;

namespace Sovereign.View;

public sealed partial class Game
{
    private sealed record Request(string Action, Point At, Tactic? Tactic=null, int Target=0,
        int Site=0, GatherSource? Source=null, FieldTarget? Contact=null, int Ground=0, string? Block=null,
        bool Distribute=false, int Ship=0);
    private enum Participants { Citizens, Buildings, Vessel, Company, Queue }
    private sealed record Report(long Id,float When,string Time,Request Order,List<OrderReceipt> Units,string Message,
        Participants Kind=Participants.Citizens)
    {
        public int Accepted => Units.Count(r=>r.Accepted);
        public int Rejected => Units.Count-Accepted;
    }
    private readonly List<Report> _history=[];
    private readonly Dictionary<int,(long Report,OrderReceipt Unit,float When,string Action)> _signals=[];
    private readonly Dictionary<int,long> _assignedOrders=[];
    private readonly Dictionary<int,float> _responses=[];
    private long _serial;
    private float _clock, _nextPreview, _hoverAt, _hintAt, _lastReply;
    private Request? _hover;
    private string _hint="";
    private bool _reverse, _rallyArmed, _defensiveRally;
    private UnitKind? _rallyKind;
    private Tactic? _armed;
    private Vector2? _rightStart;
    private Point _origin;
    private FormationPlan? _previewPlan;
    private List<TacticalSlot>? _previewSlots;
    private Vector2 _lastPointer, _plannedPointer;
    private FormationPlan Plan => _options.Plan with {Shape=Formation};
    private (int Person,int Index)? _waypointDrag, _insertStop;
    private Point? _dragPoint;
    private float _pulseAt=-100;
    private Point _pulse;
    private string _pulseType="";
    private CommandCanvas? _ink;
    private string _pulseCaption="";

    private void MountCommands()
    {
        _seenAt = 0;
        _rangeKey=0;
        _rangeArcs.Clear();
        _clock=0;
        _hoverAt=_hintAt=_nextPreview=0;
        _pulseAt=_lastReply=-100;
        _hover=null;
        _history.Clear();
        _signals.Clear();
        _assignedOrders.Clear();
        _responses.Clear();
        _alerts.Clear();
        _lastDuty.Clear();
        _outstanding.Clear();
        _alertTimes.Clear();
        _nextAlert=0;
        ResetBulletins();
        _viewMode=0;
        _rallyKind=null;
        _reverse=false;
        _ink=new CommandCanvas { MouseFilter=Control.MouseFilterEnum.Ignore, Painter=DrawCommands };
        _canvas.AddChild(_ink);
        _ink.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
    }

    private void UnmountCommands()
    {
        ResetBattle();
        _pendingMarch=null;
        CancelCommand();
        if (_ink == null) return;
        _ink.Painter=null;
        _ink.QueueFree();
        _ink=null;
    }

    private void UpdateCommands(float dt)
    {
        _clock+=dt;
        BattleFrame();
        SyncSelection();
        if (_audio!=null) _audio.Controls=_options;
        if (_clock>=_nextAlert && !WorldInputBlocked) ScanAlerts();
        UpdateBulletins();
        if (_clock>=_hoverAt)
        {
            _hoverAt=_clock+.125f;
            var cursor=GetViewport().GetMousePosition();
            Request? old=_hover;
            _hover=null;
            _hint="";
            if (!_battle && !WorldInputBlocked && !DrawingHousing && !Placement.HasValue && !_dragSelection &&
                _rightStart==null && (CountSelected>0 || _rallyArmed || _selectedVessel!=0) && !DragBlocked(cursor) && Camera.PickGround(cursor) is Point p)
            {
                if (CommandVessel is {} ship)
                {
                    var dock=Sim.At(p);
                    bool append=MouseModHeld("Queue");
                    int stop=CourseHit(ship,cursor);
                    bool takeover=!_planningSeaPatrol && !append && _courseEdit==null && Sim.CanReplaceSeaDuty(0,ship.Id);
                    if (_courseEdit==null && !append && !_planningSeaPatrol && stop>=0)
                        _hover=new("Queue",p,Block:null);
                    else if (_courseEdit==null && !_planningSeaPatrol && !append && dock is {Nation:0} && Sim.CanLandAt(ship,dock.Id))
                        _hover=new("Disembark",p);
                    else
                        _hover=new(_planningSeaPatrol?"Patrol":_courseEdit!=null || append?"Queue":"Sail",p,
                            Block:(_planningSeaPatrol || takeover?null:Sim.SeaOrderProblem(0,ship.Id)) ??
                                (Sim.Water.Open(_planningSeaPatrol?p:BerthOrWater(p))?null:"Choose open water or a friendly port"));
                    if (_options.Preview && takeover && _hover.Action=="Sail" && _hover.Block==null)
                        _hint="Review taking command of this vessel";
                    if (_options.Preview && stop>=0 && _hover.Action=="Queue" && !append && _courseEdit==null)
                        _hint=$"Stop {stop+1}   ·   drag to move\nClick for orders   ·   right-click to remove";
                }
                else _hover=Resolve(cursor,p,ForceDown());
                if (old?.Action!=_hover.Action || old?.Site!=_hover.Site || old?.Ground!=_hover.Ground)
                    _hintAt=_clock+_options.Hover*.001f;
                if (_options.Preview && _hint=="") _hint=Hint(_hover);
            }
            MaintainSignals();
        }
        if (_rightStart!=null && _previewPlan!=null && _clock>=_nextPreview &&
            (_plannedPointer!=_lastPointer || _nextPreview==0 || _previewTick!=Sim.Tick))
            PreviewPlacement(_lastPointer);
        PrepareMarch();
        if (_ink!=null)
        {
            // Godot retains the last draw list. Paused maps and frames between
            // simulation ticks need only animate short effects or a moving cursor.
            var viewport=GetViewport();
            var signature=HashCode.Combine(Camera.GlobalTransform,Camera.Size,viewport.GetVisibleRect(),Sim.Tick,
                HashCode.Combine(Tactical,HeldKey("Status"),HeldKey("Ranges"),HeldKey("Paths"),CountSelected,
                    Site,_selectedVessel,_signals.Count),
                HashCode.Combine(_options.Health,_options.Paths,_options.Names,_options.Layers,_options.Markers,_options.RangeScope,
                    _options.CompanyBars,_options.StatusIcons),
                WorldInputBlocked,HashCode.Combine(_hover?.Action,_hover?.Block,_hover==null?default:viewport.GetMousePosition(),_clock>=_hintAt));
            bool animation=_clock-_pulseAt<_options.Duration*.00052f || _dragSelection ||
                _rightStart!=null || _waypointDrag!=null || DraggingCourse || _sites.Count>0 || Tactical && _options.ShowRallies && _options.ReducedMotion==false &&
                Sim.State.Buildings.Values.Any(b=>b.Nation==0 && (b.Rally!=null || b.RallyOrders!=null));
            if(_ink.Dirty || animation || signature!=_canvasSignature || _wasAnimated)
            {
                _canvasSignature=signature;
                _ink.Dirty=false;
                _ink.QueueRedraw();
            }
            _wasAnimated=animation;
        }
    }

    private int _canvasSignature;
    private bool _wasAnimated;

    private Point SelectionCentre()
    {
        Point total=default;
        int n=0;
        foreach(var c in People(Selection)){total+=c.Position;n++;}
        return n==0?Camera.FocusPoint:total*(1f/n);
    }

    private void Arm(Tactic tactic)
    {
        CloseOverlay();
        if (CountSelected==0) { _hud?.Log("Select units first."); return; }
        AttackArmed=PatrolArmed=_choosingFieldTarget=false;
        Placement=null;
        _armed=tactic;
        _hud?.Log($"{Words(tactic)} · Choose {(tactic is Tactic.Follow or Tactic.Escort?"a friendly unit":"a point on the map")}. Esc cancels.");
    }

    private bool CancelCommand()
    {
        bool had=_rightStart!=null || _armed!=null || _rallyArmed || _waypointDrag!=null || _insertStop!=null || _courseEdit!=null;
        _courseEdit=null;
        _rightStart=null;
        _previewSlots=null;
        _previewPlan=null;
        _rallyArmed=false;
        _armed=null;
        _waypointDrag=_insertStop=null;
        _dragPoint=null;
        _reverse=false;
        if (_ink!=null) _ink.Dirty=true;
        return had;
    }

    private bool MouseModHeld(string name)
    {
        int m=Mod(name);
        return ((m&1)==0 || Input.IsPhysicalKeyPressed(Key.Ctrl)) && ((m&2)==0 || Input.IsPhysicalKeyPressed(Key.Shift))
            && ((m&4)==0 || Input.IsPhysicalKeyPressed(Key.Alt));
    }

    private bool ForceDown()
    {
        int m=(Input.IsPhysicalKeyPressed(Key.Ctrl)?1:0)|(Input.IsPhysicalKeyPressed(Key.Shift)?2:0)|(Input.IsPhysicalKeyPressed(Key.Alt)?4:0);
        return (m & Mod("Force move"))==Mod("Force move") && m!=Mod("Context");
    }

    private bool TreeFarmSelected => CountSelected == 0 && _sites.Count > 0 &&
        _sites.All(id => Sim.State.Buildings.GetValueOrDefault(id) is { Kind: BuildingKind.TreeFarm, Nation: 0, Complete: true });

    internal void ArmTreeFarm()
    {
        if (Spectating || !TreeFarmSelected) return;
        CancelCommand();
        _rallyArmed = true;
        _hud?.Log("Tree Farm · choose open ground within 36 m. Escape cancels.");
    }

    internal void ResetTreeFarm(int id)
    {
        if (Spectating) return;
        CancelCommand();
        _hud?.Log(Sim.SetPlantingArea(0, id, null) ?? "Foresters will plant around the farm.");
        _hud?.Refresh(true);
    }

    private void PlantingOrder(Point point)
    {
        if (Spectating || !TreeFarmSelected) return;
        string? problem = null;
        int accepted = 0;
        foreach (int id in _sites)
        {
            if (Sim.SetPlantingArea(0, id, point) is string issue) problem ??= issue;
            else accepted++;
        }
        if (accepted != 0) _rallyArmed = false;
        string report = accepted == 0 ? problem ?? "Select a Tree Farm" :
            $"Planting area set · {accepted}/{_sites.Count} farms · 10 m radius" + (problem == null ? "" : $" · {problem}");
        Pulse(point, accepted == 0 ? "Invalid" : "Wood");
        _pulseCaption = report;
        _hud?.Log(report);
        _hud?.Refresh(true);
    }

    private Request Resolve(Vector2 screen,Point p,bool force)
    {
        bool seen=Sim.VisibilityAt(0,p)==Sight.Visible;
        var person=PickCitizen(screen);
        var site=person==null || Workers.Count>0 || _rallyArmed?PickBuilding(screen):null;
        if (person is {Nation:0} && Workers.Count>0 && site?.Nation==0 && _armed==null) person=null;
        if (TreeFarmSelected) return new("Plant trees", p);
        if (_rallyArmed || CountSelected==0 && _sites.Any(id=>Sim.State.Buildings.TryGetValue(id,out var b) && Simulation.CanRally(b)))
            return new("Rally",site is {Nation:0}?site.Position:p,Target:person?.Nation==0?person.Id:0);
        if (_armed is Tactic choice)
            return new(Words(choice),person?.Position??p,choice,person?.Id??0,Block:
                choice is Tactic.Follow or Tactic.Escort && person?.Nation!=0?"Choose a friendly unit":null);
        if (AttackArmed || PatrolArmed) return new(AttackArmed?"Attack move":"Patrol",p,AttackArmed?Tactic.AttackMove:Tactic.Patrol);
        if (force) return new("Force move",p,Tactic.Move,Block:Sim.Terrain.Walkable(p)?null:"Unwalkable terrain");
        if (person is {Nation: not 0} || site is {Nation:not 0})
        {
            var contact=person!=null?new FieldTarget(person.Id,person.Nation):new FieldTarget(site!.Id,site.Nation,true);
            return new("Attack",person?.Position??site!.Position,Contact:contact,
                Block:Soldiers.Count==0?"Civilians cannot attack":!Sim.PermittedTarget(0,Order.Focus,contact)?"Target protected or not at war":null);
        }
        if (person!=null && !Selection.Contains(person.Id) && Soldiers.Count>0)
            return new(person.Unit==null?"Escort":"Follow",person.Position,person.Unit==null?Tactic.Escort:Tactic.Follow,person.Id);
        if (seen && Sim.State.Vessels.Count>0 && Sim.State.Vessels.Values.FirstOrDefault(s=>s.Nation==0 && s.Position.DistanceTo(p)<2.5f) is {} ship)
            return new("Embark",ship.Position,Ship:ship.Id);
        if (Workers.Count>0)
        {
            if (site is {Nation:0} && (Simulation.NeedsConstruction(site) || Simulation.IsRouteSegment(site.Kind) &&
                Sim.RoadRoute(site).Any(Simulation.NeedsConstruction))) return new("Build",site.Position,Site:site.Id);
            if (_options.Workplace && site is {Nation:0} && !Simulation.IsRouteSegment(site.Kind))
            {
                string action=site.Health<Sim.MaxStructureHealth(site)-.01f?"Repair":site.Kind switch
                {
                    BuildingKind.House=>"Residence", BuildingKind.Farm=>"Farm", BuildingKind.HuntingCamp=>"Hunt",
                    BuildingKind.University or BuildingKind.School or BuildingKind.ResearchInstitute=>"Study", _=>"Staff"
                };
                return new(action,site.Position,Site:site.Id,Distribute:_options.AutoDistribute);
            }
            if (seen && _options.Workplace && Sim.WorkGroundAt(0,p) is {} ground)
                return new(ground.Role==WildRole.Fish?"Fish":ground.Role==WildRole.Hunt?"Hunt":"Forage",ground.Site??p,Ground:ground.Id);
            if (seen && _options.Gathering && Sim.GatherAt(p,0) is {} source)
                return new(source.WildGroup!=0?Sim.WildById(source.WildGroup)?.Role switch
                { WildRole.Fish=>"Fish",WildRole.Forage=>"Forage",_=>"Hunt" }:source.Resource switch
                {
                    Resource.Wood=>"Wood",Resource.Stone=>"Stone",Resource.Iron=>"Mine",_=>"Forage"
                },source.Position,Source:source);
        }
        return new("Move",p,Tactic.Move,Block:Sim.Terrain.Walkable(p)?null:
            Sim.Terrain.Height(p) > .36f ? "Slope too steep for units" : "Destination is not traversable land");
    }

    private WorkplaceReport? Staff(Request order,bool preview)
    {
        if (order.Ground!=0)
            return Sim.WorkGroundAt(0,order.At) is {} zone && zone.Id==order.Ground?Sim.AssignGround(0,Workers,zone,preview):null;
        return order.Site!=0?Sim.AssignWorkplace(0,Workers,order.Site,preview,order.Distribute,order.Action=="Repair",after:_options.FinishBuilding):null;
    }

    private string Hint(Request r)
    {
        if (r.Block!=null) return r.Block;
        if (r.Action=="Plant trees") return "10 m planting area · up to 36 m from the farm";
        if (r.Source is { Resource: Resource.Wood, Ruin: 0 } source && Sim.TreeAt(source.Position) is { Harvestable: true } tree)
            return $"Tree · {tree.Loads} of {Simulation.LoadsPerTree} loads left";
        if (r.Site!=0 || r.Ground!=0)
        {
            var site=Sim.State.Buildings.GetValueOrDefault(r.Site);
            string title=site==null?r.Action:Sim.Rules.Buildings[site.Kind].Name;
            if (Staff(r,true) is {} job)
            {
                if (job.Accepted==0 && _hover==r) _hover=r with {Block=job.Results.FirstOrDefault()?.Reason??job.Summary};
                return $"{title}   {job.Staff}/{job.Limit}   ·   {job.Vacancies} free\n{job.Eligible} eligible   ·   {job.Role}   +{job.Accepted}\n"+
                    (job.Accepted==0?job.Results.FirstOrDefault()?.Reason??job.Summary:$"{CountSelected-job.Accepted} keep orders")+
                    (site==null?"":r.Action=="Repair"?$"\nMaterials · {Ui.Cost(Sim.ProjectCost(site,ImprovementKind.Repair))}":
                        $"\n{Sim.Rules.Buildings[site.Kind].Description}");
            }
        }
        if (r.Ship!=0 && Sim.State.Vessels.TryGetValue(r.Ship,out var ship))
            return $"{Sim.Rules.Vessels[ship.Kind].Seats-ship.Passengers.Length} seats free · board at port";
        if (r.Source!=null && Soldiers.Count>0) return $"{Workers.Count} gather · {Soldiers.Count} soldiers keep orders";
        if (r.Contact!=null && Workers.Count>0) return $"{Soldiers.Count} attack · {Workers.Count} civilians stay";
        return "";
    }

    private bool CommandMouse(InputEventMouseButton click)
    {
        if (Placement==null && _coastalLanding==0 && CommandVessel is {} ship && CourseClick(click,ship)) return true;
        if (_rightStart!=null && click.Pressed && click.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
        {
            if (Modified(click,"Spacing"))
            {
                _options.Plan=Plan with { Spacing=Math.Clamp(Plan.Spacing+(click.ButtonIndex==MouseButton.WheelUp?.25f:-.25f),1.15f,10) };
                _nextPreview=0;
                return true;
            }
        }
        if (click.ButtonIndex==MouseButton.Left && Placement==null && _coastalLanding==0)
        {
            if (click.Pressed && _rightStart!=null) return CancelCommand();
            if (click.Pressed && (_armed!=null || _rallyArmed) && Camera.PickGround(click.Position) is Point dest)
            {
                IssueContext(click,dest);
                return true;
            }
            if (WaypointClick(click)) return true;
        }
        if (click.ButtonIndex!=MouseButton.Right) return false;
        if (!click.Pressed)
        {
            if (_rightStart==null) return false;
            var pos=_rightStart.Value;
            bool drag=pos.DistanceTo(click.Position)>_options.Threshold;
            if (drag && (_previewPlan==null || _plannedPointer!=click.Position || _nextPreview==0 || _previewTick!=Sim.Tick))
                PreviewPlacement(click.Position);
            var plan=_previewPlan;
            _rightStart=null;
            _previewPlan=null;
            _previewSlots=null;
            if (drag && plan!=null)
            {
                var tactic=_armed??(AttackArmed?Tactic.AttackMove:PatrolArmed?Tactic.Patrol:Tactic.Move);
                Execute(new(Words(tactic),_origin,tactic),Modified(click,"Queue"),plan);
            }
            else IssueContext(click,_origin);
            _reverse=false;
            return true;
        }
        if (Placement!=null || _coastalLanding!=0 || _selectedVessel!=0 || _choosingFieldTarget) return false;
        if (Camera.PickGround(click.Position) is not Point p)
        {
            if (CountSelected>0) _hud?.Log("Choose a destination on the map.");
            return true;
        }
        if (_insertStop!=null || HitWaypoint(click.Position) is {} && !Modified(click,"Queue"))
            return WaypointClick(click);
        if (CountSelected==0 && _sites.Count==0) return true;
        if (Gesture(click,"Context")!="") { ContextMenu(click.Position,p); return true; }
        if (click.CtrlPressed && !click.AltPressed && Soldiers.Count>0 && (PickCitizen(click.Position)!=null || PickBuilding(click.Position)!=null))
            return false;
        // A direct civilian job has no frontage. Accept it on press, including connected roads.
        if (Workers.Count>0 && Soldiers.Count==0 && _armed==null && !Modified(click,"Force move") &&
            Resolve(click.Position,p,false) is {Tactic:null, Action:not "Rally"})
        {
            IssueContext(click,p);
            return true;
        }
        if (_options.Drag && CountSelected>0 && _armed is null or Tactic.Move or Tactic.Defend or Tactic.AttackMove &&
            !_rallyArmed && _sites.Count==0)
        {
            _rightStart=click.Position;
            _origin=p;
            _lastPointer=click.Position;
            _nextPreview=0;
        }
        else IssueContext(click,p);
        return true;
    }

    private void MoveCommandMouse(InputEventMouseMotion motion)
    {
        if (_waypointDrag!=null) _dragPoint=Camera.PickGround(motion.Position);
        if (_rightStart==null) return;
        _lastPointer=motion.Position;
        if (_rightStart.Value.DistanceTo(motion.Position)<=_options.Threshold)
        {
            _previewPlan=null;
            _previewSlots=null;
        }
        else if (_clock>=_nextPreview) PreviewPlacement(motion.Position);
    }

    private long _previewTick;
    private void PreviewPlacement(Vector2 cursor)
    {
        if (Camera.PickGround(cursor) is not Point end) return;
        _plannedPointer=cursor;
        _previewTick=Sim.Tick;
        _previewRoute=0;
        var across=end-_origin;
        var face=new Point(-across.Y,across.X);
        if (face.Length>.001f) face*=1/face.Length;
        if (MouseModHeld("Lock facing") && _previewPlan!=null) face=_previewPlan.Facing;
        else if (_reverse) face*=-1;
        var tactic=_armed??(AttackArmed?Tactic.AttackMove:PatrolArmed?Tactic.Patrol:Tactic.Move);
        _previewPlan=Plan with { Width=Math.Clamp((int)Math.Round(2*across.Length/Plan.Interval)+1,1,Math.Max(CountSelected,1)), Facing=face };
        _previewSlots=Sim.TacticalOrder(0,Selection,tactic,_origin,_previewPlan,true,radius:_options.Defend);
        _nextPreview=_clock+(CountSelected>200?.12f:.04f);
    }

    private void IssueContext(InputEventMouseButton click,Point p)
    {
        var r=Resolve(click.Position,p,Modified(click,"Force move"));
        if (r.Action=="Residence" || r.Action=="Repair" && Sim.State.Buildings.GetValueOrDefault(r.Site)?.Improvement==null)
        {
            ContextMenu(click.Position,p);
            return;
        }
        Execute(r,Modified(click,"Queue"));
    }

    private void MapOrder(Point position,bool queue)
    {
        if (_courseEdit is {} edit && CommandVessel is {} ship) CommitCourseEdit(ship,edit,position);
        else if (_selectedVessel!=0) VesselOrder(position,queue);
        else if (TreeFarmSelected) PlantingOrder(position);
        else if (_rallyArmed || CountSelected==0 && _sites.Count!=0) Execute(new("Rally",position));
        else if (CountSelected>0)
        {
            Tactic action=_armed??(AttackArmed?Tactic.AttackMove:PatrolArmed?Tactic.Patrol:Tactic.Move);
            Execute(new(Words(action),position,action),queue);
        }
        else _hud?.Log("Select units or a civic building, barracks or port first.");
    }

    private void VesselOrder(Point point,bool queue)
    {
        if(CommandVessel is not {} ship)
        { _hud?.Log("Vessel unavailable."); return; }
        string? problem;
        string message;
        string name;
        if(_planningSeaPatrol)
        {
            problem=Sim.OrderSeaPatrol(0,_selectedVessel,point);
            message="Patrol started. Use Fleet to end the patrol.";
            name="Patrol";
            if(problem==null) ClearSelection();
        }
        else if(!queue && Sim.At(point) is { Nation:0 } dock && Sim.CanLandAt(ship,dock.Id))
        {
            int count=Sim.Disembark(0,ship.Id,dock.Id);
            problem=count==0?"Passengers cannot land here":null;
            name="Disembark";
            message=$"{count} passengers ashore.";
        }
        else
        {
            point=BerthOrWater(point);
            name="Sail";
            if (!queue && Sim.Water.Open(point) && Sim.CanReplaceSeaDuty(0,ship.Id))
            {
                ConfirmSailing(ship,point);
                return;
            }
            problem=queue?Sim.ExtendCourse(0,ship.Id,point):Sim.SailTo(0,ship.Id,point);
            message=queue && ship.SeaOrders is { Count:>0 } stops ? $"Stop {stops.Count} queued." : "Vessel under way.";
        }
        CourseResult(ship,point,name,problem,message);
    }

    private void Direct(Tactic action, Point? target=null,int follow=0) =>
        Execute(new(Words(action),target??SelectionCentre(),action,follow));

    private void DispatchOrder(Point p,Order order,bool queue,FieldTarget? objective)
    {
        if (order==Order.Hold) p=SelectionCentre();
        if (objective!=null || order==Order.Explore) Execute(new(Words(order),p,Contact:objective),queue,confirmed:true);
        else Execute(new(Words(order),p,Enum.Parse<Tactic>(order.ToString())),queue,confirmed:true);
    }

    private void Execute(Request r,bool queue=false,FormationPlan? plan=null,bool confirmed=false)
    {
        if (Spectating) return;
        FinishMarch();
        if (r.Action=="Plant trees") { PlantingOrder(r.At); return; }
        if (r.Action=="Rally") { ApplyRally(r.At,r.Target); return; }
        if (CountSelected==0) { _hud?.Log("Select units first."); return; }
        _armed=null;
        AttackArmed=PatrolArmed=_choosingFieldTarget=false;
        if (r.Block==null && !confirmed && (_options.ConfirmAttack && r.Contact!=null ||
            _options.WarnFood && Sim.HasLocalInventories && (r.Tactic is Tactic.Move or Tactic.AttackMove or Tactic.Patrol || r.Contact!=null)
            && People(Soldiers).Any(c=>Sim.FieldDays(c)<1)))
        {
            var panel=CampaignPanel("Review orders",275,140);
            NationText.Paragraph(panel,r.Contact!=null && _options.ConfirmAttack?"Confirm this target. Only authorised combatants can attack.":
                "Some soldiers have less than a day's food. Moving out may leave them without a meal.");
            MenuButton(panel,"Proceed",()=>{CloseOverlay(); Execute(r,queue,plan,true);},true);
            MenuButton(panel,"Resupply",()=>{CloseOverlay(); Direct(Tactic.Resupply);});
            MenuButton(panel,"Cancel",CloseOverlay);
            return;
        }
        if (StartMarch(r,queue,plan??Plan)) return;
        var results=new List<OrderReceipt>(CountSelected);
        string? detail=null;
        if (r.Block!=null) results.AddRange(Selection.Select(id=>new OrderReceipt(id,r.At,r.Block)));
        else if (r.Tactic is Tactic action)
        {
            var radius=action is Tactic.Follow or Tactic.Escort?_options.Follow:_options.Defend;
            results=Sim.DispatchTactic(0,Selection,action,r.At,plan??Plan,queue,r.Target,radius,_options.Refuge);
            if (action is Tactic.Home or Tactic.Regroup or Tactic.Resupply or Tactic.Retreat && results.FirstOrDefault(x=>x.Accepted) is {Id:>0} first)
                r=r with {At=first.Destination};
        }
        else if (r.Ship!=0)
        {
            if (Sim.State.Vessels.TryGetValue(r.Ship,out var vessel))
            {
                foreach(var port in Sim.State.Buildings.Values.Where(b=>b.Nation==0 && Simulation.IsPort(b.Kind)).OrderBy(b=>b.Position.DistanceTo(r.At)).Take(3))
                    if(Sim.Embark(0,r.Ship,port.Id,Selection)>0) break;
                foreach (int id in Selection) results.Add(new(id,r.At,vessel.Passengers.Contains(id)?null:"Needs free seat and nearby dock, no cargo"));
            }
        }
        else if (r.Contact!=null || r.Action=="Explore")
        {
            var order=r.Contact==null?Order.Explore:r.Action=="Escort"?Order.Escort:Order.Focus;
            foreach(var c in People(Soldiers))
            {
                int before=c.Orders.Count;
                int ok=queue?Sim.QueueOrders(0,[c.Id],order,r.At,Formation,r.Contact):Sim.Command(0,[c.Id],order,r.At,Formation,objective:r.Contact);
                results.Add(new(c.Id,c.Moving?c.Destination:r.At,ok!=0?null:before>=8 && queue?"Queue full":
                    r.Contact!=null && !Sim.PermittedTarget(0,order,r.Contact)?"Protected or hidden target":"Role, stance or route prevents this order",
                    c.Orders.Count>before?c.Orders.Count:0));
            }
        }
        else if (!queue && (r.Site!=0 || r.Ground!=0))
        {
            var job=Staff(r,false);
            if (job!=null)
            {
                results.AddRange(job.Results.Select(d=>new OrderReceipt(d.Id,d.Destination,d.Reason)));
                detail=job.Summary;
            }
        }
        else if (r.Source is {} gather)
            results=Sim.GatherOrders(0,Workers,gather,queue);
        else if (queue && (r.Site!=0 || r.Ground!=0))
        {
            var task=r.Ground!=0?new WorkerTask(r.At){Ground=r.Ground}:
                r.Action=="Build"?new WorkerTask(r.At,Construction:r.Site){AfterBuilding=_options.FinishBuilding}:
                new WorkerTask(r.At,r.Source,Workplace:r.Site,Repair:r.Action=="Repair"){AfterBuilding=_options.FinishBuilding};
            foreach(var c in People(Workers))
            {
                var block=Sim.WorkerBlock(c,0);
                int before=c.PendingTasks?.Count??0;
                int ok=Sim.QueueWorkerTask(0,[c.Id],task);
                int number=c.PendingTasks?.Count??0;
                results.Add(new(c.Id,number>before?r.At:c.Destination,ok!=0?null:before>=8 && queue?"Queue full":
                    block??"Resource, workplace or route unavailable",number>before?number:0));
            }
        }
        var affected=results.Select(x=>x.Id).ToHashSet();
        foreach(int id in Selection)
            if (!affected.Contains(id)) results.Add(new(id,r.At,Workers.Contains(id)?
                "Civilian kept orders":"Soldier kept orders"));
        Publish(r,results,detail);
    }

    private void Publish(Request r,List<OrderReceipt> results,string? detail=null)
    {
        long serial=++_serial;
        int ok=0, queued=0, adjusted=0;
        Citizen? speaker=null;
        foreach(var item in results)
        {
            if (!item.Accepted) continue;
            ok++;
            if(item.Adjusted) adjusted++;
            _responses[item.Id]=_clock;
            if(item.Number>0) queued++;
            else
            {
                _signals[item.Id]=(serial,item,_clock,r.Action);
                _assignedOrders[item.Id]=serial;
            }
            if(Sim.State.Citizens.TryGetValue(item.Id,out var c))
            {
                speaker??=c;
                if(CanShow && _options.Acknowledgements==Responses.All) _view.Units.Acknowledge(item.Id);
            }
        }
        string reason=string.Join(" · ",results.Where(x=>!x.Accepted).GroupBy(x=>x.Problem).Take(3).Select(g=>$"{g.Count()} {g.Key}"));
        string msg=detail??$"{r.Action}   {ok}/{results.Count} accepted";
        if(queued>0) msg+=$"   ·   {queued} queued";
        if(adjusted>0 && _options.Adjustments) msg+=$"   ·   {adjusted} adjusted";
        if(reason!="" && detail==null) msg+="   ·   "+reason;
        else if(detail!=null && Soldiers.Count>0 && (r.Site!=0 || r.Ground!=0)) msg+=$"   ·   {Soldiers.Count} soldiers unchanged";
        RememberReport(new(serial,_clock,Sim.Date.ToString(),r,results,msg));
        Pulse(r.At,ok==0?"Invalid":r.Action);
        if (ok==0) _pulseCaption=results.FirstOrDefault().Problem??msg;
        else if(r.Site!=0 || r.Ground!=0) _pulseCaption=$"+{ok}  {r.Action}"+(results.Count>ok?$"   ·   {results.Count-ok} unchanged":"");
        else if(results.Count>ok) _pulseCaption=$"{ok} accepted · {results.Count-ok} unchanged";
        else if(queued>0) _pulseCaption=$"{queued} queued";
        if(ok>0) PulseMap(r.At);
        if(CanHear)
        {
            if(ok==0) _audio?.Survey(SurveyCue.Cancel);
            else if(ok<results.Count) _audio?.Survey(SurveyCue.Pin);
            else if(queued!=0 || r.Site!=0) _audio?.Survey(SurveyCue.Save);
            else _audio?.Acknowledge();
            if(speaker!=null && _clock-_lastReply>(_options.Acknowledgements==Responses.Reduced?2.1f:.45f) &&
                _options.Acknowledgements!=Responses.Minimal)
            {
                _lastReply=_clock;
                if(speaker.Unit is UnitKind kind) _audio?.SoldierReply(kind,r.Tactic switch
                {
                    Tactic.AttackMove=>MilitaryReply.Attack,Tactic.Hold or Tactic.Stop=>MilitaryReply.Hold,
                    Tactic.Defend=>MilitaryReply.Defend,Tactic.Patrol=>MilitaryReply.Patrol,
                    _=>r.Contact!=null?MilitaryReply.Attack:r.Action=="Explore"?MilitaryReply.Explore:MilitaryReply.Move
                },speaker);
                else _audio?.CitizenReply(speaker.Id,queued>0?Reply.Queue:r.Action switch
                {
                    "Wood"=>Reply.Wood,"Mine"=>Reply.Iron,"Stone"=>Reply.Stone,"Hunt" or "Fish" or "Farm" or "Forage"=>Reply.Food,
                    "Release"=>Reply.Release,"Build" or "Repair"=>Reply.Build,"Staff"=>Reply.Gather,_=>Reply.Move
                });
            }
        }
        _hud?.Log(msg);
        _hud?.Refresh();
    }

    private void Pulse(Point p,string action)
    {
        _pulseAt=_clock; _pulse=p; _pulseType=action; _pulseCaption="";
        _ink?.QueueRedraw();
    }

    private void MaintainSignals()
    {
        foreach (var (id,started) in _responses)
            if (_clock-started>.65f || !_memory.Eligible(id)) _responses.Remove(id);
        foreach(var (id,signal) in _signals)
        {
            if (!_memory.Eligible(id)) { _signals.Remove(id); continue; }
            var c=Sim.State.Citizens[id];
            if (!c.Moving && _clock-signal.When>.65f || _clock-signal.When>_options.Duration*.001f && !_options.Persistent)
                _signals.Remove(id);
        }
    }

    private void CompanyReport(string action,Company company,IEnumerable<int> members,int expectedCompany,
        Point? marker=null,string? failure=null)
    {
        Point at=marker??CompanyLocation(company)??company.Rally;
        var results=new List<OrderReceipt>();
        int applied=0;
        foreach (int id in members)
        {
            string? problem=failure;
            if (!Sim.State.Citizens.TryGetValue(id,out var c) || c.Nation!=0 || c.Health<=0) problem="Unavailable";
            else if (c.Company!=expectedCompany) problem="Membership unchanged";
            if (problem==null) applied++;
            results.Add(new(id,at,problem));
        }
        string summary=$"{company.Name} · {applied}/{results.Count} affected";
        if(results.Count==0) { _hud?.Log(failure??$"{company.Name} · {action}"); return; }
        RememberReport(new(++_serial,_clock,Sim.Date.ToString(),new(action,at),results,summary,Participants.Company));
        _hud?.Log(failure??$"{action} · {summary}");
    }

    private void RememberReport(Report report)
    {
        _history.Add(report);
        int expired=_history.Count-_options.Reports;
        if (expired<=0) return;
        for(int i=0;i<expired;i++)
            foreach(var receipt in _history[i].Units)
                if(_assignedOrders.GetValueOrDefault(receipt.Id)==_history[i].Id)
                    _assignedOrders.Remove(receipt.Id);
        _history.RemoveRange(0,expired);
    }

    private static bool Repeatable(Report item) => item.Kind==Participants.Citizens && item.Order.Contact==null &&
        item.Order.Action is not ("Embark" or "Repair" or "Residence" or "Resume march" or "Delivery" or "Release" or "Stop") &&
        item.Order.Tactic!=Tactic.Stop;

    private void RepeatReport(Report? item)
    {
        if (item==null || !Repeatable(item))
        { _hud?.Log("Choose a reversible order to repeat."); return; }
        if (CountSelected==0) ChooseUnits(item.Units.Select(u=>u.Id));
        Execute(item.Order);
    }
}
