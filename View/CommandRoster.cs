using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private string _rosterKey="";
    private readonly List<(Button Button,int[] Members,string Title)> _tiles=[];
    private Button? _dispatchButton;
    private static string StateLabel(Citizen c) => c.RouteFailures>0?"! Blocked":c.RouteDeferredAt>0?"… Routing":
        c.Tactics?.Status is {Length:>0} state?state:c.Tactics is {} t?Words(t.Action):
        c.Moving?"Moving":c.Resupply!=null?"Supply":c.Wild!=null?c.Wild.Role.ToString():
        c.Unit!=null?c.Order.ToString():c.Activity.ToString();

    private string Describe(Citizen c)
    {
        string company=Sim.State.Companies.GetValueOrDefault(c.Company)?.Name??"Independent";
        string role=c.Unit!=null?$"{Simulation.UnitRole(c)}   ·   {company}   ·   {Sim.Rank(c)}\n"+
            $"Morale {Sim.Morale(c):0}%   ·   {c.Kit?.Equipped??"Standard kit"}"+
            (c.Unit==UnitKind.Archer?$"   ·   {Simulation.Arrows(c)} shots":"")+
            (Sim.HasLocalInventories?$"   ·   {Sim.FieldDays(c):0.0} days of food":""):
            $"{Sim.Occupation(c)}   ·   {Sim.EmploymentStatus(c)}";
        return $"{c.PersonalName}   #{c.Id}   ·   {Sim.HealthRatio(c):P0} HP   ·   Hunger {c.Hunger:0}%\n{role}\n"+
            $"{StateLabel(c)}   ·   {QueueLength(c)} queued"+(c.Moving?"   ·   "+Travel(c):"");
    }

    private void ReleaseCommandStrip()
    {
        _dispatchButton = null;
        _tiles.Clear();
        _rosterKey = "";
    }

    internal void CommandStrip(Node bar)
    {
        if (Spectating) return;
        var desk=Chip(bar,"Command",()=>ShowRoster(),"Unit roster, tactics, jobs, alerts and controls");
        desk.MouseEntered+=()=>desk.TooltipText=$"Command & Control [{KeyLabel("Roster")}] · filter, give orders and manage units";
        _dispatchButton=Chip(bar,"Log",Reports,"Command history and failed orders. Right-click for alerts.");
        _dispatchButton.GuiInput+=input=>
        {
            if(input is InputEventMouseButton {Pressed:true,ButtonIndex:MouseButton.Right}) DispatchCentre();
        };
    }

    private static void TrimAfterTitle(Node parent,Label title)
    {
        foreach(var child in parent.GetChildren())
            if(child!=title.GetParent()) {parent.RemoveChild(child);child.QueueFree();}
    }

    internal bool RosterCard(PanelContainer card,VBoxContainer body,Label title,bool force)
    {
        bool show=!Spectating && _options.Portraits && Site==0 && (Person==0 || CountSelected==1 && _memory.Source.Count>1) && (CountSelected>0 || _memory.Source.Count>0 && _filter!=UnitFilter.All);
        if(_dispatchButton!=null)
        {
            if (_history.LastOrDefault() is {} last && _clock-last.When<_options.Notice)
            {
                _dispatchButton.Text=$"{last.Accepted}/{last.Units.Count}";
                _dispatchButton.TooltipText=last.Message+"\nClick for details. Right-click for alerts.";
                _dispatchButton.Modulate=last.Rejected>0?Ui.Red:Ui.Green;
            }
            else
            {
                _dispatchButton.Text="Log";
                _dispatchButton.Modulate=Colors.White;
                _dispatchButton.TooltipText=$"History [{KeyLabel("History")}] · Right-click for alerts [{KeyLabel("Alerts")}]";
            }
        }
        if (!show)
        {
            if (_rosterKey!="") { TrimAfterTitle(body,title); _rosterKey=""; _tiles.Clear(); }
            return false;
        }
        card.Visible=true;
        title.Text=$"Selected   {CountSelected}";
        // Losses and reinforcements change membership frequently. Keep the
        // controls while the page layout is stable and bind the live IDs
        // below, so a portrait can never issue an order to its old group.
        var groups=People(_memory.Source.Count>0 && _viewMode==0?_memory.Source:Selection).GroupBy(c=>_viewMode switch
        {
            1=>"#"+c.Id,
            2=>Sim.State.Companies.GetValueOrDefault(c.Company)?.Name??(c.Unit!=null?"Independent":"Civilian"),
            _=>Simulation.UnitRole(c)
        }).ToArray();
        int pages=Math.Max(1,(groups.Length+3)/4);
        _selectionPage=Math.Clamp(_selectionPage,0,pages-1);
        int first=_selectionPage*4, count=Math.Min(4,groups.Length-first);
        string key=$"{pages}-{count}-{_viewMode}-{_filter}";
        if (force || _rosterKey!=key)
        {
            _rosterKey=key;
            TrimAfterTitle(body,title);
            _tiles.Clear();
            var row=Ui.Row(body,3);
            void Small(Node parent,string text,Action click,string hint,bool on=false)
            {
                var b=Chip(parent,text,click,hint,on);
                b.AddThemeFontSizeOverride("font_size",12);
                b.AddThemeStyleboxOverride("normal",Ui.ButtonSkin(on?Ui.Gold:new Color("#233845"),on?Ui.Gold:new Color("#506571"),5,3));
            }
            foreach(var filter in new[]{UnitFilter.Military,UnitFilter.Civilians,UnitFilter.All})
            {
                string action=filter==UnitFilter.All?"Restore":filter.ToString();
                Small(row,action,()=>FilterTo(filter),$"{action} [{KeyLabel(action)}] · filter the original group",_filter==filter);
            }
            Small(row,"×",()=>ChooseUnits([]),"Clear selection");
            var grid=new GridContainer {Columns=2};
            body.AddChild(grid);
            for(int i=0;i<count;i++)
            {
                int slot=i;
                var b=Chip(grid,"",()=>{});
                b.CustomMinimumSize=new(119,44);
                b.ClipText=true;
                b.AddThemeFontSizeOverride("font_size",12);
                b.GuiInput+=input=>
                {
                    if(input is not InputEventMouseButton {Pressed:true} mouse ||
                        slot>=_tiles.Count || _tiles[slot].Button!=b) return;
                    Portrait(_tiles[slot].Members,mouse);
                    b.AcceptEvent();
                };
                _tiles.Add((b,[],""));
            }
            var nav=Ui.Row(body,4);
            Small(nav,new[]{"Roles","People","Companies"}[_viewMode],()=>{_viewMode=(_viewMode+1)%3;_selectionPage=0;_hud?.Refresh(true);},"Switch role, individual and company views");
            if(pages>1)
            {
                Small(nav,"‹",()=>{_selectionPage=(_selectionPage+pages-1)%pages;_hud?.Refresh();},"Previous page");
                Small(nav,"›",()=>{_selectionPage=(_selectionPage+1)%pages;_hud?.Refresh();},"Next page");
            }
            Small(nav,"Actions",()=>ShowRoster(),$"Filters and actions [{KeyLabel("Roster")}]");
            Small(nav,"Queue",ShowSelectedOrders,$"Edit waypoints [{OrdersShortcut}]");
        }
        for(int i=0;i<count;i++)
        {
            var group=groups[first+i];
            var member=group.First();
            var button=_tiles[i].Button;
            var icon=Heraldry.Icon(member.Unit switch
            {
                UnitKind.FlagBearer=>"crown", UnitKind.Archer or UnitKind.Slinger=>"shield",
                UnitKind.Scout=>"compass", null=>Simulation.Carrier(member)?"market":"crew",_=>"sword"
            },20);
            if(button.Icon!=icon)button.Icon=icon;
            _tiles[i]=(button,group.Select(c=>c.Id).ToArray(),_viewMode==1?member.PersonalName:group.Key);
        }
        foreach(var (b,ids,name) in _tiles)
        {
            var people=People(ids).ToArray();
            if (people.Length==0) continue;
            int hurt=people.Count(c=>Match(c,UnitFilter.Wounded));
            int low=people.Count(c=>Match(c,UnitFilter.Undersupplied) || Match(c,UnitFilter.Hungry));
            string hp=$"{people.Average(Sim.HealthRatio):P0}";
            b.Text=$"{name}  {people.Length}\n{hp}  {(hurt+low>0?$"!{hurt}/{low}":people[0].Moving?"Move":StateLabel(people[0]))}";
            bool included = ids.Any(id=>Workers.Contains(id) || Soldiers.Contains(id));
            if (!included) b.Text=$"{name}\n+ {people.Length} held";
            b.Modulate=!included?Ui.Muted:low>0?Ui.Red:hurt>0?Ui.Gold:Colors.White;
            b.TooltipText=$"{name}   ·   {people.Length}   ·   {hp} average health\n{hurt} wounded   ·   {low} low supply\n"+
                (people.Length==1?Describe(people[0]):string.Join("   ",people.GroupBy(StateLabel).Take(4).Select(g=>$"{g.Count()} {g.Key}")))+
                "\nClick to isolate · Shift removes · Ctrl toggles · Double-click centres · Right-click commands";
        }
        return true;
    }

    private void Portrait(int[] ids,InputEventMouseButton mouse)
    {
        SyncSelection();
        var chosen=ids.ToHashSet();
        if (mouse.ButtonIndex==MouseButton.Right)
        {
            ChooseUnits(_memory.Filter(c=>chosen.Contains(c.Id)),false);
            ShowRoster();
        }
        else if(mouse.ButtonIndex==MouseButton.Left)
        {
            var current=Selection.ToHashSet();
            bool Matches(Citizen c)=>mouse.ShiftPressed?current.Contains(c.Id)&&!chosen.Contains(c.Id):
                mouse.CtrlPressed?current.Contains(c.Id)^chosen.Contains(c.Id):chosen.Contains(c.Id);
            ChooseUnits(_memory.Filter(Matches),false,mouse.DoubleClick);
        }
    }

    private void ShowRoster(int page=0)
    {
        if(Spectating) return;
        SyncSelection();
        var body=CampaignPanel($"Command   ·   {Soldiers.Count} military   /   {Workers.Count} civilians",446,274);
        var top=Flow(body);
        Chip(top,"Orders",ShowSelectedOrders,$"Edit queue and patrols [{OrdersShortcut}]");
        Chip(top,"Formation",ShowFormation,"Shape, spacing, facing and cohesion");
        Chip(top,"Companies",()=>CompanyDesk(),"Manage members, supplies, reinforcement and rally");
        Chip(top,"Groups",()=>ShowGroupManager(),"Name and link control groups");
        Chip(top,"Views",()=>Navigate("Views"),"Camera and bookmarks");
        Chip(top,"Idle & alerts",DispatchCentre);
        Chip(top,"History",Reports);
        Chip(top,"Settings",()=>CommandSettings());
        var rows=AdministrationRows(body);
        Ui.Text(rows,"FILTER ORIGINAL SELECTION",13,Ui.Gold);
        var filters=Flow(rows);
        foreach(var f in Enum.GetValues<UnitFilter>())
        {
            int n=People(_memory.Source).Count(c=>Match(c,f));
            if(n==0 && f is not (UnitFilter.Military or UnitFilter.Civilians or UnitFilter.Combat or UnitFilter.Support or UnitFilter.Wounded or UnitFilter.Idle or UnitFilter.All)) continue;
            var key=f==UnitFilter.All?"Restore":f.ToString();
            var b=Chip(filters,$"{Words(key)} {n}",()=>{CloseOverlay();FilterTo(f);},
                n==0?"No matching units in the retained group":$"{key} {(Bindings.ContainsKey(key)?KeyLabel(key):"")} · filter without losing the original selection",_filter==f);
            b.Disabled=n==0;
        }
        Chip(filters,"Clear",()=>{CloseOverlay();ChooseUnits([]);});
        Chip(filters,"Previous",()=>{CloseOverlay();CommandKey("Previous");},KeyLabel("Previous"));
        Ui.Text(rows,"SELECT FROM THE NATION",13,Ui.Gold);
        var nation=Flow(rows);
        foreach(string action in new[]{"Visible","National","Idle","VisibleIdle","NextIdle","PreviousIdle","Independent","IndependentIdle","IdleCompanies"})
            Chip(nation,Words(action),()=>{CloseOverlay();if(Bindings.ContainsKey(action)) CommandKey(action);else MilitarySet(action);},
                "Select military · "+Words(action)+(Bindings.ContainsKey(action)?$" [{KeyLabel(action)}]":""));
        foreach(var f in new[]{UnitFilter.Wounded,UnitFilter.Undersupplied,UnitFilter.Stragglers})
            Chip(nation,Words(f),()=>{CloseOverlay();ChooseUnits(People(Sim.State.Citizens.Keys).Where(c=>c.Unit!=null && Match(c,f)).Select(c=>c.Id));});
        if (CountSelected>0)
        {
            Ui.Text(rows,"FIELD ORDERS",13,Ui.Gold);
            var commands=Flow(rows);
            foreach(var tactic in Enum.GetValues<Tactic>())
            {
                if(Soldiers.Count==0 && tactic is not (Tactic.Home or Tactic.Move or Tactic.Stop or Tactic.Hold or Tactic.Regroup)) continue;
                bool target=tactic is Tactic.Follow or Tactic.Escort or Tactic.Defend or Tactic.Move or Tactic.AttackMove or Tactic.Patrol ||
                    tactic==Tactic.Retreat && _options.Refuge==RetreatTo.Selected;
                string name=tactic.ToString();
                Chip(commands,Words(tactic),()=>{CloseOverlay(); if(target) Arm(tactic);else Direct(tactic);},
                    Words(tactic)+(Bindings.ContainsKey(name)?$" [{KeyLabel(name)}]":"")+(target?" · choose a target on the map":" · apply to eligible selected units"));
            }
            if(Soldiers.Count>0)
            {
                Chip(commands,"End escort",()=>{CloseOverlay();_hud?.Log($"{Sim.ResumeAfterFollow(0,Soldiers)} resumed previous orders.");});
                Chip(commands,"New company",()=>FormSelectedCompany());
                Chip(commands,"Whole company",()=>{CloseOverlay();SelectWholeCompanies();});
                foreach(var stance in Enum.GetValues<SoldierStance>())
                    Chip(commands,stance.ToString(),()=>{CloseOverlay();ChangeStance(stance);});
            }
            if(Workers.Count>0) Chip(commands,"Release",()=>{CloseOverlay();ReleaseWorkers();},$"Return workers to automation [{Shortcut(WorldAction.Release)}]");
            Chip(commands,"Follow camera",()=>{CloseOverlay();Navigate("FollowView");});
            Chip(commands,"Tactical layer",()=>{CloseOverlay();CommandKey("Tactical");},KeyLabel("Tactical"),Tactical);
            Ui.Text(rows,$"INDIVIDUALS   ·   {page*12+1}–{Math.Min((page+1)*12,CountSelected)} of {CountSelected}",13,Ui.Gold);
            foreach(var c in People(Selection).Skip(page*12).Take(12))
            {
                var bar=Ui.Row(rows);
                var stats=Ui.Text(bar,Describe(c),13);
                stats.AutowrapMode=TextServer.AutowrapMode.WordSmart;
                stats.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
                Chip(bar,"Inspect",()=>{CloseOverlay();ChooseUnits([c.Id]);});
                Chip(bar,"Locate",()=>{CloseOverlay();Camera.Focus(c.Position);});
                Chip(bar,"Remove",()=>{ChooseUnits(Selection.Where(id=>id!=c.Id));ShowRoster();});
            }
        }
        var foot=Ui.Row(body);
        if(page>0) Chip(foot,"Previous page",()=>ShowRoster(page-1));
        if((page+1)*12<CountSelected) Chip(foot,"More people",()=>ShowRoster(page+1));
        Ui.Space(foot);
        Chip(foot,"Return to map",CloseOverlay);
    }

    private void ContextMenu(Vector2 screen,Point p)
    {
        var request=Resolve(screen,p,false);
        var b=PickBuilding(screen);
        var unit=PickCitizen(screen);
        var body=CampaignPanel("Context orders",307,211);
        var rows=AdministrationRows(body);
        string hint=Hint(request);
        if(hint!="") NationText.Paragraph(rows,hint);
        void Option(Request r,string text)
        {
            Chip(rows,text,()=>{CloseOverlay();Execute(r);},$"{text} · eligible units only");
        }
        if(request.Block==null && request.Action!="Move") Option(request,request.Action);
        Option(new("Force move",p,Tactic.Move),"Move here");
        if(b is {Nation:0})
        {
            if(Workers.Count>0 && b.Complete && request.Action!="Repair")
                Option(new("Staff",b.Position,Site:b.Id,Distribute:true),"Distribute among nearby workplaces of this type");
            Chip(rows,"Staffing limits and production",()=>ShowStaffing(b));
            Chip(rows,b.Kind==BuildingKind.Barracks?"Inspect recruitment and costs":"Inspect building",()=>{CloseOverlay();FocusSite(b.Id);});
            if(Soldiers.Count>0) Chip(rows,"Find stocked depot",()=>{CloseOverlay();Direct(Tactic.Resupply);});
        }
        if(unit is {Nation:0})
        {
            if(Soldiers.Count>0)
            {
                Option(new("Follow",unit.Position,Tactic.Follow,unit.Id),"Follow unit");
                Option(new("Escort",unit.Position,Tactic.Escort,unit.Id),"Escort unit");
            }
            if(Sim.State.Companies.TryGetValue(unit.Company,out var company))
            {
                Chip(rows,"Inspect "+company.Name,()=>ManageCompany(company));
                if(Workers.Count>0) Chip(rows,"Supply "+company.Name,()=>ShowCompanySupply(company));
            }
        }
        Chip(body,"Cancel",CloseOverlay);
    }
}
