using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private static int QueueLength(Citizen c) => c.Unit==null?c.PendingTasks?.Count??0:c.Orders.Count;
    private static (string Name,Point At,bool Movable) StopAt(Citizen c,int i)
    {
        if(c.Unit!=null)
        {
            var o=c.Orders[i];
            return (Words(o.Intent?.Action.ToString()??o.Order.ToString())+FieldLabel(o.Objective),o.Destination,Simulation.Reusable(o));
        }
        var t=c.PendingTasks![i];
        if (t.Ground!=0) return ($"Staff grounds #{t.Ground}",t.Destination,false);
        if (t.Delivery is {} delivery)
            return ($"Deliver {delivery.Material} · #{delivery.Origin} → #{delivery.Destination}",t.Destination,false);
        bool move=t.Resource==null && t.Construction==0 && t.Workplace==0 && t.March?.Action is null or Tactic.Move;
        return (t.Workplace!=0?$"{(t.Repair?"Repair":"Staff")} #{t.Workplace}":t.Construction>0?$"Build #{t.Construction}":
            t.Resource is {} s?$"Gather {s.Resource}":Words(t.March?.Action.ToString()??"Move"),t.Destination,move);
    }

    private (int Person,int Index)? HitWaypoint(Vector2 screen)
    {
        if(!_options.Waypoints || (Tactical ? !_options.ShowOrders : _options.Paths==RouteStyle.Off)) return null;
        foreach(var c in People(Selection))
            for(int i=0;i<QueueLength(c);i++)
                if(Project(StopAt(c,i).At).DistanceSquaredTo(screen)<=81) return (c.Id,i);
        return null;
    }

    private bool WaypointClick(InputEventMouseButton click)
    {
        if(_insertStop is {} insert && click.Pressed)
        {
            _insertStop=null;
            bool ok=Camera.PickGround(click.Position) is Point at && Sim.InsertStop(0,insert.Person,insert.Index,at,Formation);
            _hud?.Log(ok?"Waypoint inserted.":"Invalid ground, unavailable unit or queue full.");
            if (CanHear) _audio?.Survey(ok?SurveyCue.Save:SurveyCue.Cancel);
            return true;
        }
        if(click.Pressed && HitWaypoint(click.Position) is {} hit)
        {
            if(click.ButtonIndex==MouseButton.Right)
            {
                EditStop(hit.Person,hit.Index,-1);
                return true;
            }
            _waypointDrag=hit;
            _mouseStart=click.Position;
            return true;
        }
        if(!click.Pressed && _waypointDrag is {} edit)
        {
            _waypointDrag=null; _dragPoint=null;
            if(click.Position.DistanceTo(_mouseStart)<_options.Threshold)
                OrderBook(0,edit.Person);
            else if(Camera.PickGround(click.Position) is Point at)
                EditStop(edit.Person,edit.Index,edit.Index,at);
            return true;
        }
        return false;
    }

    private void EditStop(int id,int from,int to,Point? at=null)
    {
        bool ok=Sim.EditStop(0,id,from,to,at);
        _hud?.Log(ok?$"#{id} · waypoint {(to<0?"removed":"updated")}.":"Only pending move orders can be dragged to valid ground.");
        if(CanHear) _audio?.Survey(ok?to<0?SurveyCue.Open:SurveyCue.Save:SurveyCue.Cancel);
        if(_ink!=null) _ink.Dirty=true;
    }

    private string Travel(Citizen c)
    {
        var (length,time)=Sim.RemainingMarch(c);
        return $"{length:0} m to {MapPoint(c.Destination)}"+(time is float seconds?
            $"   ~{seconds:0}s on current route":"   waiting for access");
    }

    private string StopDetails(Citizen c,int index)
    {
        const string hint="Click to locate. Only move stops can be dragged. Routes resolve at departure.";
        if(c.Unit!=null)
        {
            var order=c.Orders[index];
            if(order.Objective is {} contact && !Sim.PermittedTarget(0,order.Order,contact))
                return "Target no longer visible or permitted. "+hint;
            if(order.Intent is { Follow:>0 } track) return $"Follow #{track.Follow} when available. "+hint;
            return hint;
        }
        var task=c.PendingTasks![index];
        if(task.Delivery!=null) return "Goods and transport are checked when the trip begins. "+hint;
        if(task.Ground!=0) return "Requires accessible, open grounds and a crew vacancy. "+hint;
        if(task.Workplace!=0 || task.Construction!=0)
        {
            if(Sim.State.Buildings.GetValueOrDefault(task.Workplace!=0?task.Workplace:task.Construction) is not {Nation:0,Health:>0} site)
                return "Building no longer available. "+hint;
            if(task.Repair) return "Repair needs materials when work begins. "+hint;
            if(task.Workplace!=0) return $"{Sim.Workers(site.Id)}/{Sim.StaffingLimit(site)} staff now. No place is reserved. "+hint;
        }
        return hint;
    }

    private bool QueueAction(Citizen c,string action)
    {
        int n=QueueLength(c);
        switch(action)
        {
            case "Clear queue":
                while(n>0) if(!Sim.EditStop(0,c.Id,--n,-1)) return false;
                return true;
            case "Drop last": return n>0 && Sim.EditStop(0,c.Id,n-1,-1);
            case "Cancel current":
                return c.Unit==null?Sim.CancelWorkerTask(0,c.Id):
                    Sim.TacticalOrder(0,[c.Id],Tactic.Stop,c.Position,Plan,preserveQueue:true).Any(r=>r.Accepted);
            case "Pause": case "Resume":
                if(c.Unit==null) return Sim.PauseWorkerQueue(0,c.Id,action=="Pause");
                c.PauseOrders=action=="Pause";
                return true;
            case "Save route":
                if(n==0 || n>8 || Enumerable.Range(0,n).Any(i=>!StopAt(c,i).Movable)) return false;
                c.SavedRoute=Enumerable.Range(0,n).Select(i=>StopAt(c,i).At).ToArray();
                return true;
            case "Append route":
                if(c.SavedRoute==null || n+c.SavedRoute.Length>8) return false;
                foreach(var p in c.SavedRoute)
                    if(!Sim.InsertStop(0,c.Id,QueueLength(c),p,Formation))
                    {
                        while(QueueLength(c)>n && Sim.EditStop(0,c.Id,n,-1)) {}
                        return false;
                    }
                return true;
            case "Loop":
                if(c.Unit==null || n<2 || !c.Orders.All(Simulation.Reusable)) return false;
                c.LoopRoute=!c.LoopRoute;
                return true;
            default:return false;
        }
    }

    private void OrderBook(int page=0,int only=0)
    {
        if(Spectating) return;
        if(CommandVessel is {} selected) { CoursePanel(selected); return; }
        var body=CampaignPanel("Selected orders",435,270);
        var head=Flow(body);
        if(Soldiers.Count>0) Chip(head,"Escort or focus",()=>
        {
            CloseOverlay(); AttackArmed=PatrolArmed=false; Placement=null; _choosingFieldTarget=true;
            _hud?.Log("Select a worker to guard, or a visible enemy to focus. Esc cancels.");
        });
        Chip(head,"Repeat last",()=>{CloseOverlay();RepeatReport(_history.LastOrDefault(Repeatable));},KeyLabel("Repeat"));
        Chip(head,"Formation",ShowFormation);
        Chip(head,"Command history",Reports);
        Chip(head,"Roster",()=>ShowRoster());
        var units=People(Selection).Where(c=>only==0 || c.Id==only).ToArray();
        var note=Ui.Text(body,"Apply to compatible units below. Insert, edit and reorder controls affect one unit.",14,Ui.Gold);
        var tools=Flow(body);
        foreach(string action in new[]{"Cancel current","Clear queue","Drop last","Pause","Resume","Save route","Append route","Loop"})
            Chip(tools,action,()=>
            {
                var decisions=new List<OrderReceipt>(units.Length);
                foreach(var c in units)
                {
                    bool okForUnit=QueueAction(c,action);
                    decisions.Add(new(c.Id,c.Position,okForUnit?null:"Incompatible queue or reservation"));
                }
                int ok=decisions.Count(r=>r.Accepted);
                string result=$"{action} · {ok}/{units.Length} compatible";
                if(decisions.Count!=0)
                    RememberReport(new(++_serial,_clock,Sim.Date.ToString(),new(action,decisions[0].Destination),
                        decisions,result,Participants.Queue));
                if(CanHear) _audio?.Survey(ok>0?SurveyCue.Open:SurveyCue.Cancel);
                _hud?.Log(result);
                if(ok>0) OrderBook(page,only);
                else note.Text="No compatible units. Save only moves, loop two or more military moves. Check cargo and capacity.";
            },action+" · operates on compatible queues only. Saved routes contain pending moves, up to eight per unit.");
        var rows=AdministrationRows(body);
        foreach(var c in units.Skip(page*10).Take(10))
        {
            var row=Ui.Row(rows);
            var label=Ui.Text(row,$"{c.PersonalName}   ·   {StateLabel(c)}  {FieldLabel(c.Objective)}"+
                (c.PauseOrders || c.PausedWorkQueue?"   PAUSED":"")+(c.LoopRoute?"   LOOP":""),15,Ui.Gold);
            label.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
            Chip(row,"Locate",()=>{CloseOverlay();Camera.Focus(c.Position);});
            if(c.Moving) Chip(row,"Trace route",()=>TraceOrders([c]));
            Chip(row,"Clear queue",()=>{QueueAction(c,"Clear queue");OrderBook(page,only);}).Disabled=QueueLength(c)==0;
            if(c.Moving) Ui.Text(rows,Travel(c),13,Ui.Muted);
            else if(c.Unit==null) Ui.Text(rows,Sim.EmploymentStatus(c),13,Ui.Muted);
            for(int i=0;i<=QueueLength(c);i++)
            {
                int index=i;
                var item=Ui.Row(rows);
                if(index<QueueLength(c))
                {
                    var stop=StopAt(c,index);
                    var b=Chip(item,$"{i+1}   {stop.Name}   {MapPoint(stop.At)}",()=>{CloseOverlay();Camera.Focus(stop.At);Pulse(stop.At,stop.Name);},
                        StopDetails(c,index));
                    b.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
                    void Change(int to) {EditStop(c.Id,index,to);OrderBook(page,only);}
                    Chip(item,"Up",()=>Change(index-1)).Disabled=index==0;
                    Chip(item,"Down",()=>Change(index+1)).Disabled=index==QueueLength(c)-1;
                    Chip(item,"Remove",()=>Change(-1));
                }
                if(QueueLength(c)<8) Chip(item,index==QueueLength(c)?"Append move":"Insert before",()=>
                {
                    CloseOverlay();_insertStop=(c.Id,index);_hud?.Log("Click a move destination. Esc cancels.");
                });
            }
        }
        var footer=Ui.Row(body);
        if(only!=0) Chip(footer,"All selected",ShowSelectedOrders);
        if(page>0) Chip(footer,"Previous",()=>OrderBook(page-1,only));
        if(units.Length>(page+1)*10) Chip(footer,"Next",()=>OrderBook(page+1,only));
        Ui.Space(footer);
        Chip(footer,"Return to campaign",CloseOverlay);
    }

    private void Reports()
    {
        var body=CampaignPanel("Command history",409,265);
        var rows=AdministrationRows(body);
        if(_history.Count==0) Ui.Text(rows,"Issue a command to review its outcome here.");
        foreach(var item in _history.AsEnumerable().Reverse())
        {
            Ui.Text(rows,$"#{item.Id}   ·   {item.Time}   {item.Order.Action}   ·   {MapPoint(item.Order.At)}",15,Ui.Gold);
            NationText.Paragraph(rows,item.Message);
            var row=Flow(rows);
            Chip(row,"Locate",()=>{CloseOverlay();Camera.Focus(item.Order.At);Pulse(item.Order.At,item.Order.Action);});
            void Select(IEnumerable<OrderReceipt> chosen)
            {
                CloseOverlay();
                int[] ids=chosen.Select(x=>x.Id).ToArray();
                if (item.Kind==Participants.Buildings)
                {
                    ChooseSites(ids);
                    if (Site==0) _hud?.Log("These buildings are no longer available.");
                }
                else if (item.Kind==Participants.Vessel)
                {
                    if(Sim.State.Vessels.GetValueOrDefault(ids.FirstOrDefault()) is {Nation:0,Health:>0} ship)
                    {
                        SelectVessel(ship);
                        Camera.Focus(ship.Position);
                    }
                    else _hud?.Log("This vessel is no longer available.");
                }
                else
                {
                    ChooseUnits(ids);
                    if(CountSelected==0) _hud?.Log("These units are no longer available.");
                }
            }
            Chip(row,"All "+item.Units.Count,()=>Select(item.Units));
            if(item.Accepted>0) Chip(row,"Accepted "+item.Accepted,()=>Select(item.Units.Where(x=>x.Accepted)));
            foreach(var failure in item.Units.Where(x=>!x.Accepted).GroupBy(x=>x.Problem))
                Chip(row,$"{failure.Count()} {failure.Key}",()=>Select(failure),$"Select affected survivors · [{KeyLabel("Previous")}] restores your group");
            if(item.Kind==Participants.Citizens)
            {
                if (item.Units.Any(r=>r.Adjusted))
                    Chip(row,"Adjusted",()=>Select(item.Units.Where(r=>r.Adjusted)),"Select units assigned an alternate position");
                var states=new Dictionary<string,List<OrderReceipt>>();
                foreach(var result in item.Units)
                {
                    if(!result.Accepted || !_memory.Eligible(result.Id)) continue;
                    var c=Sim.State.Citizens[result.Id];
                    string? status=result.Number>0?"Queued at issue":
                        _assignedOrders.GetValueOrDefault(c.Id)!=item.Id?"Superseded":
                        c.RouteFailures>0?"Blocked":
                        c.RouteDeferredAt>0?"Checking access":
                        c.Moving?"Travelling":c.Position.DistanceTo(result.Destination)<1?"Arrived":null;
                    if(status==null) continue;
                    if(!states.TryGetValue(status,out var members)) states.Add(status,members=[]);
                    members.Add(result);
                }
                foreach(var (name,members) in states)
                    Chip(row,$"{name} {members.Count}",()=>Select(members),"Select these units");
            }
            if(Repeatable(item))
                Chip(row,"Repeat",()=>{CloseOverlay();RepeatReport(item);},"Repeat with current selection, checking costs and availability again");
        }
        var footer=Ui.Row(body);
        Chip(footer,"Clear history",()=>{_history.Clear();_assignedOrders.Clear();Reports();});
        Chip(footer,"Alerts",DispatchCentre);
        Ui.Space(footer);
        Chip(footer,"Return",CloseOverlay);
    }
}
