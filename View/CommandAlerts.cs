using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private enum SignalType { Worker, Army, Site, Ship, Economy }
    private sealed record DispatchItem(string Title, SignalType Type, int Level, Point Position, List<int> Members);
    private sealed record PastAlert(string Date, string Title, int Count, Point Position);
    private readonly List<PastAlert> _alerts=[];
    private readonly Dictionary<string,float> _alertTimes=[];
    private readonly Dictionary<string,DispatchItem> _outstanding=[];
    private readonly Dictionary<int,(int Job,bool Soldier,bool Builder,int Follow)> _lastDuty=[];
    private float _nextAlert;
    private int _idleIndex;
    private const string OutOfShots="Empty quivers",MissingShields="Unshielded front rank",
        Stragglers="Away from formation posts",BrokenRanks="Broken formations",Fleeing="Routed soldiers";
    private const string FreeHands="Available workers", ReserveHands="Free worker reserve", HeldHands="Awaiting manual orders",
        Unstaffed="No workers", SlotsOpen="Open positions", LowMeals="Low field provisions",
        IndependentArmy="Idle independents", IdleArmy="Idle military", NoRoute="Soldiers unable to travel",
        CivilRoute="Workers unable to travel", NoFood="Food shortage", Projects="Construction crews needed",
        LockedJobs="Automatic staffing blocked", FoodPosts="Food production vacancies";

    // Visits the roster once per census. The active view keeps IDs, while
    // history stores only an aggregate and the last legitimately seen point.
    private void RecordAlert(string title,int count,Point position)
    {
        _alerts.Add(new(Sim.Date.ToString(),title,count,position));
        if (_alerts.Count>40) _alerts.RemoveAt(0);
    }

    private void ScanAlerts() => SurveyOrders(true);

    private void SurveyOrders(bool notify)
    {
        if (_nextAlert==0)
        {
            _lastDuty.Clear();
            _outstanding.Clear();
            _idleIndex=0;
        }
        _nextAlert=_clock+2;
        if (Spectating || !_playing) return;
        var nation=Sim.State.Nations[0];
        var state=Sim.State;
        var now=new Dictionary<string,DispatchItem>();
        void Add(string title,SignalType type,int level,Point point,int id)
        {
            if (!now.TryGetValue(title,out var signal)) now[title]=signal=new(title,type,level,point,[]);
            else if (signal.Level<level) now[title]=signal=signal with { Level=level, Position=point };
            signal.Members.Add(id);
        }
        int reserve=nation.Administration.FreeWorkers;
        var carriers=new HashSet<int>();
        var waiting=new Dictionary<int,List<int>>();
        bool pollRelief=Sim.Rules.DailyWage>0 && state.Motions.Values.Any(m=>m.Nation==0 && m.Status==MotionStatus.Pending);
        PoliticalInterest? signers=null;
        _reliefSignatures=false;
        foreach (var c in state.Citizens.Values)
        {
            if (c.Nation!=0 || c.Health<=0) continue;
            if(pollRelief && !_reliefSignatures && Simulation.NeedsRelief(c,Sim.Rules.DailyWage))
            {
                var group=Sim.Interest(c);
                signers??=group;
                _reliefSignatures=signers!=group;
            }
            bool soldier=c.Unit!=null;
            bool old=_lastDuty.TryGetValue(c.Id,out var last);
            _lastDuty[c.Id]=(c.Workplace,soldier,c.WorkOrder==WorkerOrder.Build,c.Tactics?.Follow??0);
            if (c.Embarked!=0) continue;
            bool blocked=c.RouteFailures>0 || c.TrafficWait>Sim.Rules.TickRate*4;
            if (soldier)
            {
                void Army(string title,int level=0) => Add(title,SignalType.Army,level,c.Position,c.Id);
                if(c.Field is {Captor:>=0})continue;
                if(c.Field is {UnderOrders:true} service && Sim.InWing(c) is {} group)
                {
                    if(service.Routed)Army(Fleeing,1);
                    else
                    {
                        if(group.DisorderedUntil>Sim.Tick)Army(BrokenRanks,1);
                        if(!group.Melee && c.Unit==UnitKind.Archer && Simulation.Arrows(c)==0)Army(OutOfShots,1);
                        if(group.Plan.Shape is Formation.Testudo or Formation.ShieldWall &&
                            service.Slot>=0 && service.Slot<group.Front.Count && !Simulation.Shield(c))
                            Army(MissingShields,1);
                        if(!c.Moving && service.Post is {} post && service.Ready<Sim.Tick &&
                            group.Action is Manoeuvre.Regroup or Manoeuvre.Move or Manoeuvre.Advance &&
                            c.Position.DistanceTo(post)>5)Army(Stragglers,1);
                    }
                }
                if (old && !last.Soldier) Army("Recruits ready");
                if (old && last.Follow>0 && c.Tactics?.Follow is not >0 &&
                    (!state.Citizens.TryGetValue(last.Follow,out var escort) || escort.Health<=0 || escort.Nation!=0))
                    Army("Follow or escort target lost",1);
                if (blocked) Army(c.Order==Order.Patrol ? "Patrol interrupted" :
                    c.ReturningToSafety ? "Unable to return to safety" : NoRoute,1);
                if (Match(c,UnitFilter.Idle))
                {
                    Army(IdleArmy);
                    if (c.Company==0) Army(IndependentArmy);
                    else
                    {
                        if (!waiting.TryGetValue(c.Company,out var members)) waiting[c.Company]=members=[];
                        members.Add(c.Id);
                    }
                }
                if (Sim.HasLocalInventories && Sim.FieldDays(c)<_options.FoodDays)
                    Army(LowMeals,Sim.FieldDays(c)<1 ? 2 : 1);
                if (c.Health<Sim.Rules.Units[c.Unit!.Value].Health*.4f) Army("Gravely wounded",1);
                continue;
            }
            if (c.Resupply is { } delivery)
            {
                carriers.Add(delivery.Company);
                if (c.Cargo==0 && !c.Moving && c.Activity==Activity.Idle) Add("Idle supply carriers",SignalType.Worker,1,c.Position,c.Id);
            }
            if (!Sim.CanOrder(c,0)) continue;
            void Worker(string name,int level=0)=>Add(name,SignalType.Worker,level,c.Position,c.Id);
            if (blocked) Worker(CivilRoute,1);
            if (c.Workplace==0 && c.ManualGround==0 && c.WorkOrder==WorkerOrder.Automatic &&
                c.Cargo==0 && c.Migration==null && c.Court==null && c.Supply==null && c.Freight==null && c.Resupply==null)
            {
                if (old && last.Job>0 && !state.Buildings.ContainsKey(last.Job)) Worker("Workplace lost",1);
                if (c.Activity is Activity.Resting or Activity.GoingHome) Worker("On break or travelling home");
                else if (c.StrikeUntilDay>Sim.Day) Worker("Absent during a labour dispute");
                else if (!Sim.AvailableForAssignment(c,0)) Worker("Between jobs · still occupied");
                else if (reserve>0) { Worker(ReserveHands); reserve--; }
                else Worker(FreeHands);
            }
            if (Sim.CanResumeWork(0,c)) Worker(HeldHands);
            if (old && last.Builder && c.WorkOrder==WorkerOrder.Hold && !c.Moving && state.Buildings.GetValueOrDefault(last.Job)?.Complete==true)
                Worker("Returned from a construction crew");
            if (c.Workplace!=0 && c.Activity==Activity.Idle && !blocked && !c.Moving && c.Cargo==0)
                Worker("Assigned · awaiting work");
        }
        foreach(int id in _lastDuty.Keys.ToArray())
            if (!state.Citizens.TryGetValue(id,out var c) || c.Nation!=0 || c.Health<=0) _lastDuty.Remove(id);

        foreach (var force in state.Companies.Values)
        {
            if (force.Nation!=0 || force.Archived) continue;
            bool complete=waiting.TryGetValue(force.Id,out var idles) && idles.Count==force.Members.Length;
            bool casualty=force.Casualties>0 && force.LastLossDay>=Sim.Day-1;
            bool noCarrier=Sim.HasLocalInventories && force.AutoResupply && force.EstimatedCarriers>0 && !carriers.Contains(force.Id);
            foreach(int id in force.Members)
            {
                if (!state.Citizens.TryGetValue(id,out var c) || c.Nation!=0 || c.Health<=0 ||
                    c.Embarked!=0 || c.Field is {Captor:>=0}) continue;
                void Group(string text,int level=1) => Add(text,SignalType.Army,level,c.Position,id);
                if (complete) Group("Idle companies · members",0);
                if (casualty) Group("Companies taking casualties · survivors",2);
                if (noCarrier) Group("Company needs a supply carrier");
                if (force.SupplyBlocker!=null) Group("Company supply route blocked");
                if (Match(c,UnitFilter.Stragglers)) Group("Separated company members");
            }
        }
        bool inspect=StartSiteSurvey();
        foreach (var b in state.Buildings.Values)
        {
            if (b.Nation!=0 || b.Health<=0) continue;
            if(inspect && (Sim.MayHaveSiteActions(b) || CheckSiteOrders(b)))_surveySites.Add(b.Id);
            void SiteAlert(string name,int level=0) => Add(name,SignalType.Site,level,b.Position,b.Id);
            int staff=Sim.Workers(b.Id), limit=Sim.StaffingLimit(b);
            if (staff<limit)
            {
                SiteAlert(SlotsOpen);
                if (staff==0 && b.Complete) SiteAlert(Unstaffed);
                if (staff<b.MinimumWorkers) SiteAlert("Below minimum staffing",1);
                if (!Sim.AutomaticStaffing(b)) SiteAlert(LockedJobs);
                if (b.Complete && b.Kind is BuildingKind.Farm or BuildingKind.GatheringCamp or
                    BuildingKind.Pasture or BuildingKind.HuntingCamp || b.Complete && Sim.HasFood &&
                    Sim.Food.Workshops.TryGetValue(b.Id,out var workshop) && workshop.Installed.Count>0)
                    SiteAlert(FoodPosts);
                if (b.Complete && Sim.TeachingTier(b)>0 && staff==0 && nation.Research.Queue.Count>0)
                    SiteAlert("Research site unstaffed",1);
            }
            else if (limit>0 && staff>0) SiteAlert("Fully staffed");
            if (Simulation.NeedsConstruction(b) && Sim.Builders(b)<(b.Complete ? Sim.Rules.Buildings[b.Kind].Builders : limit))
                SiteAlert(Projects,Sim.Builders(b)==0 ? 1 : 0);
            if (b.Design?.Paused==true || b.Factory is { OperatorPause:true } or { AirPause:true } ||
                Sim.HasFood && Sim.Food.Workshops.TryGetValue(b.Id,out var w) && w.Order==FoodOrder.Suspended)
                SiteAlert("Production paused");
            if (b.Complete && staff>0 && Sim.Line(b)!=null && Sim.FactoryStatus(b)!="")
                SiteAlert("Production interrupted",1);
            if (b.RallyOrders?.Values.Any(r=>!r.Disabled && r.Follow>0 &&
                (!state.Citizens.TryGetValue(r.Follow,out var contact) || contact.Health<=0 || contact.Nation!=0))==true)
                SiteAlert("Rally target lost",1);
        }
        foreach (var ship in state.Vessels.Values)
            if (ship.Nation==0 && ship.Kind==VesselKind.TroopTransport && ship.Health>0 && !ship.Moving &&
                !ship.ReservedForPassage && ship.Repair==null && ship.Passengers.Length==0 && ship.Escort==null &&
                !ship.Patrolling && ship.Commerce==null)
                Add("Idle transports",SignalType.Ship,0,ship.Position,ship.Id);
        if (nation.MealCoverage<.99f || Sim.FoodDays(0,Math.Max(1,Sim.Population(0)))<1)
            Add(NoFood,SignalType.Economy,2,nation.Capital,0);

        DispatchItem? latest=null;
        foreach (var d in now.Values.OrderBy(d=>d.Level))
        {
            bool repeated=_alertTimes.TryGetValue(d.Title,out float when) && _clock-when<Math.Max(5,_options.Cooldown);
            if (repeated || _outstanding.TryGetValue(d.Title,out var old) && old.Members.Count==d.Members.Count && old.Level==d.Level) continue;
            _alertTimes[d.Title]=_clock;
            if (d.Level>0 || d.Title=="Recruits ready")
                RecordAlert(d.Title,d.Members.Count,d.Position);
            if (!notify || _clock<3 || d.Level<_options.AlertSeverity || !VisibleNotice(d)) continue;
            if (d.Level==0 && d.Title is not (FreeHands or HeldHands or IdleArmy or Unstaffed or "Recruits ready")) continue;
            latest=d;
        }
        _outstanding.Clear();
        foreach (var pair in now) _outstanding.Add(pair.Key,pair.Value);
        if (latest==null) return;
        string summary=$"{latest.Title} · {latest.Members.Count}";
        _hud?.Log($"{summary} · alerts [{KeyLabel("Alerts")}]");
        if (latest.Level==2)
        {
            if (CanHear && _options.Warnings>0) _audio?.Alert();
            MapAlert(latest.Position,summary);
        }
    }

    private bool VisibleNotice(DispatchItem d) => (d.Level==2 || !_options.MutedAlerts.Contains(d.Title)) &&
        (d.Type switch
        {
            SignalType.Worker=>_options.WorkerAlerts, SignalType.Army=>_options.ArmyAlerts,
            SignalType.Site=>_options.ProductionAlerts, _=>true
        });

    private void DispatchCentre()
    {
        if (!_playing || Spectating) return;
        SurveyOrders(false);
        DispatchPage(0);
    }

    private void DispatchPage(int tab, string answer="")
    {
        int[] Group(string key) => _outstanding.TryGetValue(key,out var d) ? d.Members.ToArray() : [];
        var free=Group(FreeHands);
        var held=Group(HeldHands);
        int[] eligible=[..free,..Group(ReserveHands),..held];
        int[] troops=Group(IdleArmy);
        var policy=Sim.State.Nations[0].Administration;
        var panel=CampaignPanel("Idle units and alerts",427,272);
        var tabs=Flow(panel);
        string[] titles=["Current","Workers","Army","Buildings","Recent","Preferences"];
        for(int i=0;i<titles.Length;i++)
        {
            int n=i;
            Chip(tabs,titles[i],()=>DispatchPage(n),"Show "+titles[i].ToLowerInvariant()+" information.",tab==i);
        }
        if(tab==0)Chip(tabs,"National alerts",()=>OpenBulletins(null),"Petitions, decisions and building opportunities.");
        var body=AdministrationRows(panel);
        void Note(string text,bool urgent=false) => Ui.Text(body,text,15,urgent?Ui.Gold:Ui.Muted)
            .AutowrapMode=TextServer.AutowrapMode.WordSmart;
        void Message(string text)
        {
            _hud?.Log(text);
            SurveyOrders(false);
            DispatchPage(tab,text);
        }
        void LocateAt(Point p)
        {
            CloseOverlay();
            EndTracking();
            Camera.Focus(p);
        }
        void SelectPeople(IEnumerable<int> members,bool locate=false)
        {
            CloseOverlay();
            ChooseUnits(members,locate:locate);
        }
        void InspectSites(int[] ids)
        {
            ChooseSites(ids);
            ShowSites();
        }
        if (answer!="") Note(answer,true);
        if (tab==5)
        {
            Note("Choose what appears on the map and in dispatch messages. All active conditions remain visible here.");
            Check(body,"Idle and unavailable workers",_options.WorkerAlerts,enabled=>{_options.WorkerAlerts=enabled;SaveCommandOptions();});
            Check(body,"Army and supply alerts",_options.ArmyAlerts,enabled=>{_options.ArmyAlerts=enabled;SaveCommandOptions();});
            Check(body,"Building opportunities in the alert strip",_options.SuggestBuildings,enabled=>{_options.SuggestBuildings=enabled;SaveCommandOptions();});
            Check(body,"Available government actions in the alert strip",_options.SuggestDecisions,enabled=>{_options.SuggestDecisions=enabled;SaveCommandOptions();});
            Check(body,"Staffing and production",_options.ProductionAlerts,enabled=>{_options.ProductionAlerts=enabled;SaveCommandOptions();});
            NumberSetting(body,"Seconds between repeated alerts",_options.Cooldown,5,300,seconds=>{_options.Cooldown=seconds; SaveCommandOptions();},5);
            NumberSetting(body,"Warning volume",_options.Warnings,0,100,volume=>{_options.Warnings=volume; SaveCommandOptions();},5);
            Note("Minimum severity");
            var levels=Flow(body);
            string[] names=["All changes","Warnings","Critical"];
            for(int i=0;i<names.Length;i++)
            {
                int level=i;
                Chip(levels,names[i],()=>{_options.AlertSeverity=level;SaveCommandOptions();DispatchPage(tab);},
                    "Apply this minimum when issuing new dispatches.",_options.AlertSeverity==level);
            }
            if (_options.MutedAlerts.Count>0)
            {
                Note("Muted · "+string.Join(", ",_options.MutedAlerts));
                Chip(Flow(body),"Restore muted warnings",()=>{_options.MutedAlerts.Clear();SaveCommandOptions();DispatchPage(tab);},
                    "Remove all per-warning mutes. Category and severity preferences still apply.");
            }
        }
        if (tab==4)
        {
            Note("Recent warnings and recruitment · latest 40");
            if (_alerts.Count==0) Note("No recent alerts.");
            foreach(var a in _alerts.AsEnumerable().Reverse())
            {
                var row=Flow(body);
                Chip(row,$"{a.Date} · {a.Title} · {a.Count}",()=>LocateAt(a.Position),"Locate the last reported position.");
                if (_outstanding.ContainsKey(a.Title)) Chip(row,"Active",()=>DispatchPage(0),"See all active conditions.");
            }
            Chip(Flow(body),"Clear recent",()=>{_alerts.Clear();DispatchPage(tab);},"Remove history only. Active alerts stay available.");
        }
        if (tab is 0 or 1)
        {
            Note($"{free.Length} available · {held.Length} manually held · {Group(ReserveHands).Length} in reserve · {Group(SlotsOpen).Length} sites with vacancies",true);
            if (policy.Paused) Note("National automation is paused. Direct orders are still available.");
            if (Group(LockedJobs).Length>0)
                Note("Some jobs are excluded by staffing locks or automation policy. Work orders still respect job limits and physical access.");
            var tools=Flow(body);
            Chip(tools,"All idle",()=>SelectPeople(eligible),"Select available, reserved and manually held workers without interrupting deliveries or breaks.").Disabled=eligible.Length==0;
            Chip(tools,"Next worker",()=>
            {
                _idleIndex=eligible.Where(id=>id>_idleIndex).DefaultIfEmpty(eligible.Min()).Min();
                SelectPeople([_idleIndex],true);
            },"Select and locate the next idle worker.").Disabled=eligible.Length==0;
            var town=Sim.State.Settlements.Values.Where(t=>t.Nation==0 && t.AbandonedDay==null)
                .MinBy(t=>t.Center.DistanceTo(Camera.FocusPoint));
            if (town!=null)
            {
                var locals=People(eligible).Where(c=>Sim.State.Buildings.GetValueOrDefault(c.Home)?.Settlement==town.Id)
                    .Select(c=>c.Id).ToArray();
                Chip(tools,$"Town · {locals.Length}",()=>SelectPeople(locals,true),$"Select idle residents of {town.Name}, the town nearest the camera.").Disabled=locals.Length==0;
            }
            Chip(tools,"Release held",()=>Message($"Released {Sim.ResumeHeldWorkers(0,held)} workers to automation."),
                "Return idle manual holds to automation. Current work and queued tasks are protected.").Disabled=held.Length==0;
            void Fill(string category)
            {
                var report=Sim.CommandBuildings(0,Group(category),BuildingCommand.AssignIdle);
                int success=report.Count(r=>r.Applied);
                var issues=report.Where(r=>!r.Applied).GroupBy(r=>r.Problem).Select(g=>$"{g.Count()} {g.Key}");
                Message($"Staffed {success}/{report.Count} sites. "+string.Join(" · ",issues));
            }
            var work=Flow(body);
            foreach (var (task,caption) in new[] {(FoodPosts,"Staff food"),(Projects,"Send builders"),(SlotsOpen,"Fill vacancies")})
            {
                bool ready=free.Length>0 && Group(task).Length>0;
                Chip(work,caption,()=>Fill(task),ready ?
                    "Use available workers above reserve, nearest eligible first at each site. Creates manual assignments." :
                    "Needs an open position and a free automatic worker above the national reserve.").Disabled=!ready;
            }
            Chip(work,"Workforce",()=>ShowWorkforce(),"See employment and occupation details for every resident.");
            Chip(work,"Automation",ShowAutomation,"Change automatic staffing and reserve settings.");
        }
        if (tab is 0 or 2)
        {
            var independent=Group(IndependentArmy);
            Note($"{troops.Length} idle military · {independent.Length} independent · {Group(LowMeals).Length} low on provisions",true);
            var army=Flow(body);
            Chip(army,"Idle soldiers",()=>SelectPeople(troops),"Select soldiers without active orders.").Disabled=troops.Length==0;
            Chip(army,"Join company",()=>{ChooseUnits(independent);ShowCompanies();},
                "Select idle independent soldiers and choose a company to add them to.").Disabled=independent.Length==0;
            Chip(army,"Return to barracks",()=>
            {
                SelectPeople(independent);
                var saved=_options.Refuge;
                try { _options.Refuge=RetreatTo.Barracks; Direct(Tactic.Retreat); }
                finally { _options.Refuge=saved; }
            },"Send idle independents to a reachable barracks.").Disabled=independent.Length==0;
            if (Sim.HasLocalInventories)
                Chip(army,"Resupply",()=>{SelectPeople(Group(LowMeals));Direct(Tactic.Resupply);},
                    "Send troops below your food threshold to reachable stocked depots.").Disabled=Group(LowMeals).Length==0;
            Chip(army,"Companies",ShowCompanies,"Review company losses, recruitment and supply routes.");
        }
        if (tab<=3)
        {
            var active=_outstanding.Values.Where(a=>tab switch
            {
                1=>a.Type==SignalType.Worker,
                2=>a.Type is SignalType.Army or SignalType.Ship,
                3=>a.Type==SignalType.Site,
                _=>a.Level>0 || a.Title is "Recruits ready" or Unstaffed or "Idle transports"
            }).OrderByDescending(a=>a.Level).ThenByDescending(a=>_alertTimes.GetValueOrDefault(a.Title)).ToArray();
            if (active.Length==0) Note("No current warnings in this view.");
            foreach(var alert in active)
            {
                var ids=alert.Members.ToArray();
                var row=Flow(body);
                string prefix=alert.Level switch { 2=>"!! ",1=>"! ",_=>"" };
                Chip(row,$"{prefix}{alert.Title} · {ids.Length}",()=>LocateAt(alert.Position),
                    "Locate the first affected unit or site. Categories can overlap.",alert.Level==2);
                if (alert.Type is SignalType.Worker or SignalType.Army)
                {
                    Chip(row,"Select",()=>SelectPeople(ids,true),"Select affected survivors and centre the camera.");
                    Chip(row,"Inspect",()=>{ChooseUnits(ids);ShowRoster();},"Inspect roles, routes and current orders.");
                    if (alert.Type==SignalType.Army && Sim.HasLocalInventories)
                    {
                        var force=People(ids).Select(c=>Sim.State.Companies.GetValueOrDefault(c.Company))
                            .FirstOrDefault(f=>f is {Nation:0,Archived:false});
                        if (force!=null)
                            Chip(row,"Supply",()=>ShowCompanySupply(force),$"Inspect supply routes for {force.Name}.");
                    }
                    if(alert.Title is OutOfShots or MissingShields or Stragglers or BrokenRanks or Fleeing)
                    {
                        void HandleGroup(int category=0,int index=0)
                        {
                            CloseOverlay();
                            ChooseUnits(ids,true,true);
                            if(!_battle)OpenBattle();
                            if(!_battle)return;
                            _participating.UnionWith(ids);
                            if(category==0)ArmyDesk();
                            else IssueField(category,index);
                        }
                        Chip(row,"Army",()=>HandleGroup(),"Inspect the affected formations and their equipment.");
                        void Remedy(string caption,int category,int index)
                        {
                            Chip(row,caption,()=>HandleGroup(category,index),
                                "Orders apply to the affected formations. Finish planning before giving immediate commands.").Disabled=_planning;
                        }
                        if(alert.Title==OutOfShots)
                        {
                            Remedy("Fetch ammo",8,6);
                            Remedy("Hold fire",4,1);
                            Remedy("Sidearms",4,4);
                        }
                        else if(alert.Title==MissingShields)Remedy("Form line",3,0);
                        else if(alert.Title==Fleeing)Remedy("Rally",7,0);
                        else Remedy("Regroup",1,7);
                    }
                    if (alert.Title is NoRoute or CivilRoute or "Separated company members")
                        Chip(row,"Fleet",()=>ShowFleet(),"Find eligible transport and open ports.");
                }
                else if (alert.Type==SignalType.Site)
                {
                    Chip(row,"Sites",()=>InspectSites(ids),"Review matching buildings and batch actions.");
                    if (alert.Title is Unstaffed or Projects or "Below minimum staffing" or "Research site unstaffed")
                        Chip(row,"Staff",()=>
                        {
                            var result=Sim.CommandBuildings(0,ids,BuildingCommand.AssignIdle);
                            string reason=result.FirstOrDefault(r=>!r.Applied)?.Problem??"";
                            Message($"Assigned workers at {result.Count(r=>r.Applied)}/{result.Count} sites. {reason}");
                        },"Send free workers above reserve to available vacancies.");
                }
                else if (alert.Type==SignalType.Ship)
                    Chip(row,"Fleet",()=>ShowFleet(),"Manage transports and port assignments.");
                else if (alert.Title==NoFood)
                {
                    if (Sim.HasFood) Chip(row,"Food",()=>ShowFood("Overview"),"Review reserves, production and consumption.");
                    Chip(row,"Staffing",ShowAutomation,"Review automatic food staffing.");
                }
                if (alert.Level<2)
                {
                    bool silent=_options.MutedAlerts.Contains(alert.Title);
                    Chip(row,silent?"Unmute":"Mute",()=>
                    {
                        if (silent) _options.MutedAlerts.Remove(alert.Title); else _options.MutedAlerts.Add(alert.Title);
                        SaveCommandOptions();
                        DispatchPage(tab);
                    },"Toggle routine notifications of this type without hiding active issues.");
                }
            }
        }
        var footer=Flow(panel);
        var recent=_outstanding.Values.Where(d=>d.Level>0).OrderByDescending(d=>_alertTimes.GetValueOrDefault(d.Title))
            .ThenByDescending(d=>d.Level).FirstOrDefault();
        Chip(footer,"Latest unresolved",()=>{if(recent!=null) LocateAt(recent.Position);},
            recent?.Title??"No unresolved warnings.").Disabled=recent==null;
        Chip(footer,"Close",CloseOverlay,"Return to the map.",true);
    }
}
