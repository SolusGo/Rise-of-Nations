using Godot;
using Sovereign.Core;

namespace Sovereign.View;

// A single canvas for all map feedback. The simulation owns routes and endpoints.
internal sealed partial class CommandCanvas : Control
{
    internal Action<CommandCanvas>? Painter;
    internal bool Dirty;
    public override void _Draw() => Painter?.Invoke(this);
}

public sealed partial class Game
{
    private static readonly Color Ink = new("#09171e");
    private static readonly Color Jade = new("#6dfabb");
    private static readonly Color Frost = new("#7ddbff");
    private readonly HashSet<(int,int,int,int)> _lines=[];
    private readonly HashSet<(int,int)> _labels=[];
    private readonly Dictionary<(Vector2 Point,Color Tint),int> _dots=[];
    private readonly List<Vector2> _formationPoints=[];
    private int _drawnDestinations, _sharedSegments;
    private Vector2 Project(Point p) => Camera.UnprojectPosition(_view.Land.Ground(p,.18f));
    private Color Tint(string name)
    {
        bool alternate=_options.Colourblind;
        return name switch
        {
            "Invalid" or "Restricted" or "Attack" or "Focus"=>alternate?new("#ff63bd"):new("#ff7064"),
            "Patrol"=>new("#c199ff"),
            "Retreat" or "Attack move" or "Attack Move" or "Hunt"=>new("#ffa245"),
            "Build" or "Repair" or "Defend" or "Hold" or "Escort" or "Fish" or "Embark" or "Disembark" or "Sail"=>Frost,
            "Move" or "Force move" or "Follow" or "Regroup"=>alternate?new("#53e6ff"):Jade,
            _=>Ui.Gold
        };
    }

    private void DrawCommands(CommandCanvas d)
    {
        if (!_playing || Spectating || _view==null || _ink!=d) return;
        var projection = new StrategyCamera.MapProjection(Camera);
        Vector2 Project(Point p) => projection.Pixel(_view.Land.Ground(p,.18f));
        bool tactical=Tactical, inspect=HeldKey("Status"), range=HeldKey("Ranges");
        bool fullPaths=HeldKey("Paths") || _options.PathsSeparate || _options.Paths==RouteStyle.Detailed;
        bool paths=HeldKey("Paths") || tactical && _options.ShowPaths || _options.Paths==RouteStyle.Detailed;
        bool large=CountSelected>=100;
        bool mass=large && !inspect && !_battle && Camera.ViewSize>=85;
        float spotSize=Math.Clamp(_options.Ring*.82f,1.35f,2.5f);
        bool share=large && !fullPaths;
        _sharedSegments=0;
        bool detailed=_options.Markers is MarkerStyle.Selected or MarkerStyle.All or MarkerStyle.OutlineAndDots;
        bool outline=_options.Markers is MarkerStyle.Outline or MarkerStyle.OutlineAndDots;
        float alpha=Math.Clamp(_options.Opacity*.01f,.1f,1);
        var screen=GetViewport().GetVisibleRect().Grow(38);
        float scale=Mathf.Clamp(54/Camera.ViewSize,.8f,1.3f);
        int marker=CountSelected>=250?3:5;
        _drawnDestinations=0;
        _labels.Clear();
        _summaries.Clear();
        _statusCells.Clear();
        _statusCount=0;
        _lines.Clear();
        _dots.Clear();
        _formationPoints.Clear();
        foreach(var set in _discs) set.Clear();
        var font=ThemeDB.FallbackFont;
        if (tactical || inspect || _options.Health is not Bars.Selected || _options.Names is not Labels.Held ||
            _options.Supply==Supplies.Always)
        {
            VisibleUnits();
            foreach(var (id,at) in _visibleUnits)
            {
                if (Soldiers.Contains(id) || Workers.Contains(id) || !Sim.State.Citizens.TryGetValue(id,out var c) || !_view.VisiblePerson(c)) continue;
                if (c.Nation!=0)
                {
                    if(tactical && _options.ShowEnemies && Sim.MayFight(0,c.Nation) && c.Unit!=null)
                    {
                        d.DrawArc(at,8,0,Mathf.Tau,12,Ui.Red,2);
                        Circle(c.Position,Sim.AttackRange(c),Ui.Red,.55f);
                    }
                    continue;
                }
                Status(c,at,false);
                if (tactical && c.Unit!=null) d.DrawCircle(at,3,Ui.Gold);
                if (paths && tactical && c.Moving) Route(c);
            }
        }
        foreach(var id in _sites)
        {
            if(!Sim.State.Buildings.TryGetValue(id,out var site)) continue;
            Vector2 at = Project(site.Position);
            if (screen.HasPoint(at) && !site.Complete)
            {
                bool staffed = Sim.Builders(site) > 0;
                Color accent = staffed ? Tint("Move") : Ui.Gold;
                Circle(site.Position, Sim.Rules.Buildings[site.Kind].Radius, accent, .92f);
                // Bars show progress, hollow diamonds mark sites without a
                // crew. Keep the distinction visible without relying on hue.
                var mark = at + Vector2.Up * 12;
                if (staffed)
                {
                    d.DrawRect(new Rect2(mark - new Vector2(9, 3), new Vector2(18, 6)), Ink);
                    d.DrawRect(new Rect2(mark - new Vector2(8, 2), new Vector2(Math.Max(2, 16 * site.Progress), 4)), accent);
                }
                else
                {
                    d.DrawArc(mark, 4, 0, Mathf.Tau, 5, Ink, 4);
                    d.DrawArc(mark, 4, 0, Mathf.Tau, 5, accent, 2);
                }
            }
            else if (site.Complete) Circle(site.Position,Sim.Rules.Buildings[site.Kind].Radius,Ui.Gold,.85f);
            if (range || tactical) BuildingRanges(site);
            if (site.Complete && site.Nation == 0 && site.Kind == BuildingKind.TreeFarm)
            {
                var centre = site.PlantingArea ?? site.Position;
                Circle(centre, Simulation.GroveRadius, Ui.Green, .95f);
                if (centre != site.Position) d.DrawDashedLine(Project(site.Position), Project(centre), Ui.Green, 2, 6);
                if (_rallyArmed)
                {
                    Circle(site.Position, Simulation.PlantingRange, Ui.Gold, .65f);
                    var pointer = GetViewport().GetMousePosition();
                    if (!DragBlocked(pointer) && Camera.PickGround(pointer) is Point candidate)
                        Circle(candidate, Simulation.GroveRadius, candidate.DistanceTo(site.Position) <= Simulation.PlantingRange &&
                            Sim.Terrain.Walkable(candidate) ? Ui.Green : Ui.Red, .7f);
                }
            }
            if (site.Complete && site.Nation == 0 && site.Kind == BuildingKind.LumberCamp)
                Circle(site.Position, Simulation.LoggingRange, Ui.Green, .7f);
            Rally(site);
        }
        if (tactical)
            foreach(var b in Sim.State.Buildings.Values)
            {
                if (_sites.Contains(b.Id) || b.Health<=0 || !screen.HasPoint(Project(b.Position))) continue;
                if (b.Nation!=0)
                {
                    if(_options.ShowEnemies && Sim.VisibilityAt(0,b.Position)==Sight.Visible && Sim.MayFight(0,b.Nation))
                        Circle(b.Position,Sim.AttackRange(b),Ui.Red,.6f);
                    continue;
                }
                if (_options.ShowRallies && Simulation.CanRally(b)) Rally(b);
                if (_options.ShowSupply || _options.ShowWork) BuildingRanges(b);
            }
        int index=0;
        foreach (int id in Selection)
        {
            if (!Sim.State.Citizens.TryGetValue(id,out var c)) continue;
            bool current=_signals.TryGetValue(id,out var signal);
            var at=Project(mass?_view.Units.At(c):c.Position);
            if(screen.HasPoint(at))
            {
                if(!_battle||inspect||CountSelected==1)Status(c,at,true);
                if (_options.Rings&&!_battle)
                {
                    Color ring=c.Unit!=null?Ui.Gold:Jade;
                    // At this scale one full-size ring obscures the next soldier.
                    // Keep one foot marker per selected unit and honour inspection.
                    if (mass)
                    {
                        if(_options.HighContrast)d.DrawCircle(at,spotSize+1,Ink);
                        d.DrawCircle(at,spotSize,new Color(ring,_options.HighContrast?1:.82f));
                    }
                    else if (large && !inspect) d.DrawArc(at,5,0,Mathf.Tau,12,new Color(ring,.78f),_options.Ring);
                    else d.DrawArc(at,Math.Max(5,scale*8),0,Mathf.Tau,16,ring,_options.Ring,true);
                }
                if (_responses.TryGetValue(c.Id,out float since) && CanShow && !_options.ReducedMotion && _clock-since<.55f)
                    d.DrawArc(at,7+(_clock-since)*18,0,Mathf.Tau,18,new Color(Jade,1-(_clock-since)/.55f),2,true);
            }
            if (range || tactical && _options.ShowRanges)
            {
                if (_options.RangeScope!=Scope.Primary || index==0)
                {
                    void Add(int layer,float radius)
                    {
                        if(radius<=0) return;
                        if(_options.RangeScope==Scope.Formation) _discs[layer].Add(new(c.Id,c.Position,radius));
                        else Circle(c.Position,radius,RadiusTints[layer],.68f);
                    }
                    Add(0,Sim.AttackRange(c));
                    Add(1,Sim.SupportRange(c));
                    float leadership=Sim.LeadershipRange(c);
                    if(leadership>0 && leadership!=Sim.SupportRange(c)) Add(2,leadership);
                    if(_options.ShowVision) Add(3,Sim.VisionRange(c));
                    if (c.Tactics is { Action:Tactic.Defend or Tactic.Escort } stance)
                        Circle(stance.Action==Tactic.Defend?stance.Anchor:c.Position,stance.Radius,Frost,.56f);
                }
            }
            index++;
            if (c.Moving && (paths || current && _options.Paths==RouteStyle.Standard)) Route(c);
            if ((current || c.Moving && (_options.Persistent || paths || _options.Markers==MarkerStyle.Selected || _options.Paths==RouteStyle.Minimal)) && CanShow)
                Endpoint(c,current?signal.Unit.Destination:c.Destination,current?signal.Action:Words(c.Tactics?.Action.ToString()??"Move"));
            if(c.RouteDeferredAt>0 && !c.Moving && (paths || current))
            {
                var point=Project(c.Destination);
                Arrow(at,(point-at).Normalized(),24,Ui.Gold);
                Text(point,"… checking route",Ui.Gold);
            }
            if(tactical && _options.ShowOrders && c.PatrolReturn is Point other && c.Order==Order.Patrol)
            {
                d.DrawArc(Project(other),8,0,Mathf.Tau,16,Tint("Patrol"),2,true);
                d.DrawArc(Project(c.OrderPoint),8,0,Mathf.Tau,16,Tint("Patrol"),2,true);
            }
            if (_options.Waypoints && (tactical ? _options.ShowOrders : _options.Paths!=RouteStyle.Off))
                for(int i=0;i<QueueLength(c);i++)
                {
                    var stop=StopAt(c,i);
                    Vector2 spot=Project(stop.At);
                    if (!screen.HasPoint(spot)) continue;
                    d.DrawCircle(spot,8,new Color(Ink,.85f));
                    d.DrawArc(spot,8,0,Mathf.Tau,14,new Color(Tint(stop.Name),.85f),1.5f);
                    Text(spot+new Vector2(-4,4),(i+1).ToString(),Ui.Paper,12);
                }
        }
        if(_options.RangeScope==Scope.Formation && (range || tactical && _options.ShowRanges)) CombinedRanges(d);
        if (_options.Markers is MarkerStyle.All or MarkerStyle.OutlineAndDots && CanShow)
            foreach (var (id,signal) in _signals)
                if (!Workers.Contains(id) && !Soldiers.Contains(id) && _memory.Eligible(id))
                    Endpoint(Sim.State.Citizens[id],signal.Unit.Destination,signal.Action);
        foreach(var ((at,colour),count) in _dots)
        {
            float r=Math.Max(2,marker*scale*_options.Marker*.01f);
            d.DrawCircle(at,r+1.8f,new Color(Ink,alpha));
            d.DrawCircle(at,r,new Color(colour,alpha));
            if(count>1) Text(at+new Vector2(6,-4),$"×{count}",Ui.Paper);
        }
        if(outline && _formationPoints.Count>2)
            d.DrawPolyline(Geometry2D.ConvexHull(_formationPoints.ToArray()),new Color(Jade,.7f),2,true);
        if(CommandVessel is {} ship)
        {
            Vector2 prev=SeaScreen(ship.Position);
            if (_options.Rings) d.DrawArc(prev,17,0,Mathf.Tau,28,Ui.Gold,2,true);
            if(ship.Moving && (paths || _options.Paths==RouteStyle.Standard))
                for(int i=ship.Waypoint;i<ship.Path.Count;i++)
                {
                    var q=SeaScreen(ship.Path[i]);
                    Segment(prev,q,Frost);
                    prev=q;
                }
            if(ship.Moving && _options.Markers!=MarkerStyle.Disabled)
            {
                var goal=SeaScreen(ship.Path[^1]);
                d.DrawArc(goal,8,0,Mathf.Tau,20,Ink,4,true);
                d.DrawArc(goal,8,0,Mathf.Tau,20,Jade,2,true);
                if (inspect) Caption(goal,SailingLeg(ship),Jade);
            }
            // Pending stops have no resolved path yet. Drawing a chord between
            // them could imply a passage through land or a hostile blockade.
            if (ShowSeaStops && ship.SeaOrders is {} stops)
            {
                var pointer=GetViewport().GetMousePosition();
                int hover=CourseHit(ship,pointer);
                for(int i=0;i<stops.Count;i++)
                {
                    var point=SeaScreen(stops[i]);
                    if (!screen.HasPoint(point)) continue;
                    Color edge=i==0 && ship.SeaBlock!=null?Ui.Red:ship.PauseSeaOrders?Ui.Gold:Frost;
                    d.DrawCircle(point,11,Ink);
                    d.DrawArc(point,11,0,Mathf.Tau,24,edge,i==hover?3:1.5f,true);
                    Text(point+new Vector2(-4,5),(i+1).ToString(),Ui.Paper,14);
                }
                if (DraggingCourse)
                    d.DrawArc(pointer,13,0,Mathf.Tau,24,_hover?.Block==null?Jade:Ui.Red,2,true);
                if (ship.SeaBlock!=null && stops.Count>0 && screen.HasPoint(SeaScreen(stops[0])))
                    Caption(SeaScreen(stops[0]),ship.SeaBlock,Ui.Red);
            }
        }
        if (_previewPlan is {} plan && _previewSlots is {} slots)
        {
            int ok=0,adjusted=0;
            foreach (var slot in slots)
            {
                var pt=Project(slot.Position);
                if(slot.Accepted)
                {
                    ok++;
                    if(slot.Adjusted) adjusted++;
                    float radius=_options.FormationSize*.055f;
                    d.DrawCircle(pt,radius,new Color(Ink,.7f));
                    d.DrawArc(pt,radius,0,Mathf.Tau,12,slot.Adjusted?Ui.Gold:Jade,2,true);
                }
                else Cross(pt);
            }
            var middle=Project(_origin);
            var direction=(Project(_origin+plan.Facing*3)-middle).Normalized();
            Arrow(middle,direction,31,Ui.Gold);
            d.DrawCircle(middle,4,Colors.White);
            int width=plan.Frontage(slots.Count);
            Caption(_lastPointer,$"{plan.Shape}   {width} × {(slots.Count+width-1)/width}   ·   {plan.Interval:0.#} m\n{ok} open   {adjusted} adjusted   {slots.Count-ok} blocked\n{KeyLabel("Reverse")} reverse   {ModText(Mod("Spacing"))}wheel spacing",Ui.Gold);
        }
        if(_dragPoint is Point pending) d.DrawArc(Project(pending),11,0,Mathf.Tau,20,Frost,2);
        if (_marquee.Visible && _dragSelection)
        {
            var rect=_marquee.GetRect();
            var col=DragColour();
            if (_dragMode=="Subtract")
            {
                Vector2[] corners=[rect.Position,new(rect.End.X,rect.Position.Y),rect.End,new(rect.Position.X,rect.End.Y)];
                for(int i=0;i<4;i++) d.DrawDashedLine(corners[i],corners[(i+1)%4],col,2);
            }
            else d.DrawRect(rect,col,false,2);
            int soldiers=0;
            foreach(int id in _marqueeIds)
            {
                if(!Sim.State.Citizens.TryGetValue(id,out var c)) continue;
                if(c.Unit!=null) soldiers++;
                d.DrawArc(Project(c.Position),9,0,Mathf.Tau,14,col,2);
            }
            Caption(GetViewport().GetMousePosition(),_dragMode=="Building list"?_dragMode:
                $"{(_dragMode==""?"Select":_dragMode)}   {_marqueeIds.Length}\n{soldiers} military   ·   {_marqueeIds.Length-soldiers} workers",col);
        }
        if (_hover!=null && _rightStart==null && !_dragSelection && !WorldInputBlocked && !DragBlocked(GetViewport().GetMousePosition()))
        {
            if (DrawCommandCursor(d,_hover,out var hue) is Vector2 anchor)
                Caption(anchor,_hint,hue);
        }
        float age=(_clock-_pulseAt)*2200/_options.Duration;
        if (age>=0 && age<1.1f && _options.Markers!=MarkerStyle.Disabled && CanShow)
        {
            var at=Sim.Water.Open(_pulse)?SeaScreen(_pulse):Project(_pulse);
            string symbol=CommandIcons.Key(_pulseType);
            Color col=Tint(symbol);
            float t=Math.Min(1,age/.7f), ease=1-(1-t)*(1-t);
            float fade=Math.Clamp((1.1f-age)*2,0,1)*alpha;
            float radius=(_options.ReducedMotion?18:8+20*ease)*scale*_options.Marker*.01f;
            var paint=new Color(col,fade);
            if(!_options.ReducedFlash && age<.17f) d.DrawCircle(at,radius,new Color(col,.24f*(1-age/.17f)));
            d.DrawArc(at,radius,0,Mathf.Tau,36,new Color(Ink,.75f*fade),4,true);
            d.DrawArc(at,radius,0,Mathf.Tau,36,paint,2,true);
            if (symbol!="Invalid")
            {
                if (symbol is "Move" or "Force move" or "Retreat" or "Attack move" or "Regroup")
                    for(int i=0;i<4;i++)
                    {
                        var normal=Vector2.Right.Rotated(i*Mathf.Pi*.5f);
                        var side=normal.Orthogonal();
                        var tip=at+normal*(radius+3);
                        var tail=normal*(_pulseType=="Retreat"?-5:5);
                        d.DrawPolyline([tip+tail+side*5,tip,tip+tail-side*5],paint,2,true);
                        if (_pulseType=="Force move") d.DrawPolyline([tip+tail*2+side*5,tip+tail,tip+tail*2-side*5],paint,2,true);
                    }
                if(symbol is "Attack" or "Attack move" or "Focus")
                {
                    d.DrawLine(at-Vector2.Right*18,at+Vector2.Right*18,paint,2);
                    d.DrawLine(at-Vector2.Down*18,at+Vector2.Down*18,paint,2);
                }
            }
            if (symbol=="Invalid" || !ShowSeaStops || CommandVessel?.SeaOrders?.Contains(_pulse)!=true)
                DrawBadge(d,symbol,at,col,Math.Clamp(Mathf.RoundToInt(18*scale*_options.Marker*.01f),14,40),fade);
            if (_pulseCaption!="" && !WorldInputBlocked)
            {
                if (_history.LastOrDefault() is {} last && last.Order.Site!=0 && Sim.State.Buildings.TryGetValue(last.Order.Site,out var b))
                    Circle(b.Position,Sim.Rules.Buildings[b.Kind].Radius,col,fade);
                Caption(at+new Vector2(8,-80),_pulseCaption,col);
            }
        }
        CompanyLabels(d);
        if (_pendingMarch is {} march)
        {
            var here=Project(march.Order.At);
            d.DrawArc(here,21,0,Mathf.Tau,32,Ink,5,true);
            d.DrawArc(here,21,-Mathf.Pi*.5f,Mathf.Pi,24,Ui.Gold,3,true);
            string progress=march.NextRoute>0?$"{march.NextRoute}/":"";
            Caption(here+new Vector2(5,-66),$"{march.Order.Action}  ·  checking {progress}{march.Recipients.Length} routes",Ui.Gold);
            march.Painted=true;
        }
        if (_rightStart is Vector2 down && _previewPlan==null)
        {
            d.DrawArc(down,10,0,Mathf.Tau,20,Ink,4);
            d.DrawArc(down,10,0,Mathf.Tau,20,Ui.Gold,2);
            d.DrawCircle(down,3,Ui.Gold);
        }

        if(_battle)PaintField(d);

        void Endpoint(Citizen c,Point location,string action)
        {
            var point=Project(c.Moving?c.Destination:location);
            if (outline) _formationPoints.Add(point);
            if (!detailed) return;
            _drawnDestinations++;
            if (screen.HasPoint(point))
            {
                var key=(point,Tint(action));
                _dots[key]=_dots.GetValueOrDefault(key)+1;
            }
        }

        void Segment(Vector2 a,Vector2 b,Color tint,bool final=false)
        {
            if(!screen.HasPoint(a) && !screen.HasPoint(b) && !new Rect2(a,b-a).Abs().Grow(1).Intersects(screen)) return;
            float opacity=_options.PathOpacity*.01f;
            if (share)
            {
                // One real segment per corridor. Keep the last few metres of
                // each branch on its own route, never invent a connecting line.
                var v=b-a;
                float length=v.Length();
                if(length<1) return;
                int bearing=Mathf.PosMod(Mathf.RoundToInt(v.Angle()*16/Mathf.Tau),16);
                var direction=Vector2.Right.Rotated(bearing*Mathf.Tau/16);
                int lane=Mathf.RoundToInt(a.Dot(direction.Orthogonal())/84);
                int from=Mathf.RoundToInt(a.Dot(direction)/270);
                int to=Mathf.RoundToInt(b.Dot(direction)/430);
                if (!_lines.Add((bearing+(tint==Frost?16:0),lane,from,to)))
                {
                    _sharedSegments++;
                    if (final && screen.HasPoint(b) && length>8)
                        d.DrawLine(b-v*(Math.Min(length,21)/length),b,new Color(tint,opacity*.7f),_options.PathWidth);
                    return;
                }
                opacity*=.66f;
            }
            else if(!fullPaths && !_lines.Add(((int)a.X/4,(int)a.Y/4,(int)b.X/4,(int)b.Y/4))) return;
            d.DrawDashedLine(a,b,new Color(tint,opacity),_options.PathWidth,7);
        }

        void Route(Citizen c)
        {
            Vector2 prev=Project(c.Position);
            for(int i=c.Waypoint;i<c.Path.Count;i++)
            {
                var next=Project(c.Path[i]);
                Segment(prev,next,c.Unit==null?Ui.Gold:Frost,i==c.Path.Count-1);
                prev=next;
            }
        }

        void Circle(Point p,float radius,Color colour,float opacity)
        {
            if(radius<=0) return;
            var points=new Vector2[41];
            for(int i=0;i<points.Length;i++) points[i]=Project(p+Point.Polar(i*Mathf.Tau/40,radius));
            d.DrawPolyline(points,new Color(colour,opacity),1.5f,true);
        }

        void BuildingRanges(Building b)
        {
            Circle(b.Position,Sim.AttackRange(b),Ui.Red,.8f);
            if (range || _options.ShowWork) Circle(b.Position,Sim.WorkRange(b),Ui.Gold,.6f);
            if (range || _options.ShowSupply) Circle(Sim.BuildingEntrance(b),Sim.SupplyRange(b),Jade,.6f);
            if (_options.ShowVision) Circle(b.Position,Sim.VisionRange(b),Frost,.48f);
            if (range && _sites.Contains(b.Id)) Circle(b.Position,Sim.InfluenceRange(b),Ui.Gold,.56f);
        }

        void Rally(Building b)
        {
            if(!Simulation.CanRally(b) || Sim.RallyFor(b,_rallyKind) is not { Disabled:false } flag) return;
            var dest=Project(flag.Position);
            var colour = Simulation.CanRallyWorkers(b) ? Ui.Green : Ui.Gold;
            d.DrawDashedLine(Project(b.Position),dest,colour,2,6);
            d.DrawLine(dest,dest+Vector2.Up*26,Ink,4);
            d.DrawLine(dest,dest+Vector2.Up*26,colour,2);
            float wave=_options.ReducedMotion?0:2*Mathf.Sin(_clock*5);
            d.DrawColoredPolygon([dest+new Vector2(0,-26),dest+new Vector2(20,-20+wave),dest+new Vector2(0,-14)],flag.Defend?Frost:colour);
        }

        void Status(Citizen c,Vector2 at,bool selected)
        {
            if(c.Nation!=0) return;
            float hp=Sim.HealthRatio(c);
            bool injured=hp<.999f;
            bool bars=_options.Health!=Bars.Never && (inspect || tactical && _options.ShowHealth || _options.Health switch
            {
                Bars.Always=>true,Bars.Selected=>selected,Bars.Damaged=>injured,Bars.Combat=>c.Activity==Activity.Fighting,_=>false
            });
            bool label=_options.Names!=Labels.Never && (inspect || _options.Names switch
            {
                Labels.Always=>true,Labels.Selected=>selected,Labels.Important=>c.Company!=0 && Sim.State.Companies.GetValueOrDefault(c.Company)?.Commander==c.Id,_=>false
            });
            bool supply=c.Unit!=null && Sim.HasLocalInventories && _options.Supply!=Supplies.Off &&
                (inspect || _options.Supply is Supplies.Always || _options.Supply==Supplies.Selected && selected ||
                _options.Supply==Supplies.Low && Sim.FieldDays(c)<1 || _options.Supply==Supplies.Critical && c.Rations<=0);
            bool hazard=c.RouteFailures>0 || c.RouteDeferredAt>0 || c.Hunger>=80 || c.TrafficWait>8;
            bool badge=_options.StatusIcons && (inspect || tactical && _options.ShowOrders && selected || hazard);
            if (!inspect && _options.CompanyBars && Camera.ViewSize>=105 && c.Company>0 && c.Unit!=null &&
                (tactical || selected) && c.Embarked==0 && Sim.State.Companies.TryGetValue(c.Company,out var company) && !company.Archived)
            {
                if (bars || label || supply || hazard || badge)
                    CountCompany(c,at,hp,bars,supply,hazard);
                return;
            }
            if(!bars && !label && !supply && !hazard && !badge) return;
            if(mass && selected && _options.CompanyBars && c.Unit!=null && c.Embarked==0 &&
               Sim.InWing(c) is {Nation:0} wing)
            {
                CountCompany(c,at,hp,bars,supply,hazard,wing.Id);
                return;
            }
            if (large && selected && !inspect && !injured && !label && !supply && !hazard && _options.Health==Bars.Selected &&
                !_labels.Add(((int)at.X/76,-20000-(int)at.Y/44))) return;
            float width=_options.Bar;
            var start=at+new Vector2(-width/2,-Mathf.Clamp(1300/Camera.ViewSize,16,92));
            if(!_labels.Add(((int)(start.X/width),(int)(start.Y/13)))) return;
            if(bars)
            {
                d.DrawRect(new Rect2(start-Vector2.One,new Vector2(width+2,6)),Ink);
                d.DrawRect(new Rect2(start,new Vector2(width*hp,4)),hp<.35f?Ui.Red:injured?Ui.Gold:Jade);
            }
            if(supply)
            {
                d.DrawRect(new Rect2(start+Vector2.Down*5,new Vector2(width,3)),Ink);
                d.DrawRect(new Rect2(start+Vector2.Down*5,new Vector2(width*Math.Clamp(Sim.FieldDays(c)/3,0,1),2)),Frost);
            }
            if(badge && _statusCells.Add(((int)(at.X/32),(int)(at.Y/27))))
            {
                string symbol=StatusSymbol(c,injured);
                var color=hazard || symbol=="Wound"?Ui.Red:Tint(symbol);
                d.DrawTexture(CommandIcons.FieldBadge(symbol,color,_options.HighContrast),(start-new Vector2(23,8)).Round());
                _statusCount++;
            }
            else if(hazard && (selected || inspect || tactical)) Text(start-Vector2.Right*10,c.Hunger>=80?"!":c.RouteDeferredAt>0?"…":"×",Ui.Red,15);
            if(label && _labels.Add(((int)start.X/(inspect?320:156),10000+(int)start.Y/28)))
                Text(start+Vector2.Up*4,MapStatusLabel(c,inspect),Ui.Paper,_options.Label);
        }

        void Arrow(Vector2 at,Vector2 v,float length,Color col)
        {
            var tip=at+v*length;
            var side=v.Orthogonal()*6;
            d.DrawLine(at,tip,col,2,true);
            d.DrawPolyline([tip-v*8+side,tip,tip-v*8-side],col,2,true);
        }

        void Cross(Vector2 at)
        {
            d.DrawLine(at-Vector2.One*7,at+Vector2.One*7,Ui.Red,3,true);
            d.DrawLine(at+new Vector2(-7,7),at+new Vector2(7,-7),Ui.Red,3,true);
        }

        void Text(Vector2 at,string text,Color colour,int size=14)
        {
            d.DrawStringOutline(font,at,text,HorizontalAlignment.Left,-1,size,4,Ink);
            d.DrawString(font,at,text,HorizontalAlignment.Left,-1,size,colour);
        }

        void Caption(Vector2 at,string text,Color col)
        {
            var lines=text.Split('\n');
            float w=Math.Min(385,lines.Max(x=>font.GetStringSize(x,fontSize:14).X)+18);
            float h=lines.Length*19+10;
            var bounds=d.GetViewportRect().Size;
            var pos=new Vector2(Mathf.Clamp(at.X+18,8,bounds.X-w-8),Mathf.Clamp(at.Y+14,8,bounds.Y-h-8));
            d.DrawRect(new Rect2(pos,new Vector2(w,h)),new Color(Ink,.95f));
            d.DrawRect(new Rect2(pos,new Vector2(3,h)),col);
            for(int i=0;i<lines.Length;i++)
                d.DrawString(font,pos+new Vector2(9,19+i*19),lines[i],HorizontalAlignment.Left,w-15,14,i==0?col:Ui.Paper);
        }
    }
}
