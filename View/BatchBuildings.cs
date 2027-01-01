using Godot;
using Sovereign.Core;

namespace Sovereign.View;

public sealed partial class Game
{
    private Building[] SelectedSites() => _sites.Select(id => Sim.State.Buildings.GetValueOrDefault(id))
        .OfType<Building>().Where(b => b.Nation == 0 && b.Health > 0).OrderBy(b => b.Id).ToArray();

    internal void ShowSites() => SiteOrders();

    internal void ShowRally() => RallyPanel();

    private void RallyPanel(string response = "")
    {
        if (!_playing || Spectating) return;
        SyncSelection();
        var sites=SelectedSites();
        if (!sites.Any(Simulation.CanRally))
        {
            _hud?.Log("Select a completed civic building, barracks or port.");
            return;
        }
        var barracks=sites.Any(b=>Simulation.CanRally(b) && b.Kind==BuildingKind.Barracks);
        if (!barracks) { _rallyKind=null; _defensiveRally=false; }
        bool workers = sites.Any(Simulation.CanRallyWorkers);
        bool workersOnly = workers && !sites.Any(b => Simulation.CanRally(b) && !Simulation.CanRallyWorkers(b));
        var panel=CampaignPanel(workersOnly ? "Free worker rally point" : "Rally orders",372,239);
        var body=AdministrationRows(panel);
        void Note(string text,bool accent=false) =>
            Ui.Text(body,text,15,accent ? Ui.Gold : Ui.Muted).AutowrapMode=TextServer.AutowrapMode.WordSmart;
        if (response!="") Note(response,true);
        if (workers)
        {
            Note("Free workers gather at the active civic flag nearest their home. Right-click open land with the building selected to move the flag.", true);
            Note("Workers remain available for new jobs and Auto work. Held workers, deliveries, rest and queued orders take priority.");
        }
        if (!workersOnly)
            Note($"{sites.Count(Simulation.CanRally)} of {sites.Length} sites can rally. Recruits still need rations. Company assignments take priority.");
        if (barracks)
        {
            Note("Role overrides take precedence over the common flag. Clear an override to use the common flag again.");
            var roles=Flow(body);
            Chip(roles,"Common",()=>{_rallyKind=null;ShowRally();},"Edit the default flag for all recruits and ships.",_rallyKind==null);
            foreach (var kind in Sim.Rules.Units.Keys)
                Chip(roles,Simulation.UnitName(kind),()=>{_rallyKind=kind;ShowRally();},
                    "Edit a dedicated rally for this type of recruit.",_rallyKind==kind);
            Check(body,"Defend the next land rally on arrival",_defensiveRally,v=>_defensiveRally=v);
        }
        if (!workersOnly) Note("Choose reachable land, a friendly building or a friendly unit to follow. Ships use open water or a friendly port.");
        var targets=Flow(body);
        Chip(targets,"Place on map",()=>
        {
            CloseOverlay();
            _rallyArmed=true;
            _hud?.Log(workersOnly ? "Free worker rally point · click open land. Escape cancels." :
                "Rally · click a destination or friendly unit. Escape cancels.");
        },"Place a common flag by clicking on the map or minimap.",true);
        Chip(targets,"Camera centre",()=>{CloseOverlay();ApplyRally(Camera.FocusPoint);},"Use the ground beneath the camera centre.");
        if (barracks)
        {
            Chip(targets,"Capital",()=>{CloseOverlay();ApplyRally(Sim.State.Nations[0].Capital);},"Rally at the capital's entrance.");
            foreach (var company in Sim.State.Companies.Values.Where(c=>c.Nation==0 && !c.Archived && c.Commander!=0))
                Chip(targets,company.Name,()=>{CloseOverlay();ApplyRally(company.Rally,company.Commander);},
                    "Track this company's commander without changing recruit membership.");
        }
        int key=_rallyKind==null ? -1 : (int)_rallyKind.Value;
        RallyOrder? Explicit(Building b) => b.RallyOrders?.GetValueOrDefault(key) ??
            (_rallyKind==null && b.Rally is Point pos ? new RallyOrder(pos) : null);
        void Change(string action)
        {
            int ok=0;
            var issues=new List<string>();
            foreach(var b in sites)
            {
                if (Explicit(b) is not {} old) { issues.Add("No matching flag");continue; }
                var error=action=="Clear" ? Sim.SetRallyPoint(0,b.Id,null,kind:_rallyKind) :
                    Sim.SetRallyPoint(0,b.Id,old.Position,old.Follow,_rallyKind,action=="Pause",old.Defend);
                if (error==null) ok++;
                else issues.Add(error);
            }
            string message=$"{action} · {ok}/{sites.Length} flags" +
                string.Concat(issues.GroupBy(s=>s).Select(g=>$" · {g.Count()} {g.Key}"));
            if (CanHear) _audio?.Survey(ok==0 ? SurveyCue.Cancel : SurveyCue.Save);
            _hud?.Log(message);
            RallyPanel(message);
        }
        var manage=Flow(body);
        bool any=sites.Any(b=>Explicit(b)!=null);
        Chip(manage,"Pause",()=>Change("Pause"),"Keep the destination and suspend automatic deployment.").Disabled=!any;
        Chip(manage,"Resume",()=>Change("Resume"),"Check access and restart automatic deployment.").Disabled=!any;
        Chip(manage,"Clear",()=>Change("Clear"),"Remove only flags in the chosen category.").Disabled=!any;
        foreach(var b in sites.Where(Simulation.CanRally).Take(20))
        {
            string title=$"{Sim.Rules.Buildings[b.Kind].Name} #{b.Id}";
            if (Sim.RallyFor(b,_rallyKind) is not {} flag) {Note(title+" · no rally");continue;}
            var type=flag.Follow>0 ? $"follow #{flag.Follow}" : flag.Defend ? "defend" : Sim.Water.Open(flag.Position) ? "water" : "land";
            string state=flag.Disabled ? "paused" : Explicit(b)==null ? "common" : "active";
            Chip(Flow(body),$"{title} · {type} · {state} · {MapPoint(flag.Position)}",
                ()=>{CloseOverlay();Camera.Focus(flag.Position);},"Locate the current destination. Access is checked again at deployment.");
        }
        var footer=Flow(panel);
        Chip(footer,"Building orders",ShowSites,"Return to building management.");
        Chip(footer,"Close",CloseOverlay,"Keep these orders and return to play.");
    }

    private void ApplyRally(Point point, int follow=0)
    {
        if (Spectating) return;
        SyncSelection();
        bool explicitMode=_rallyArmed;
        _rallyArmed=false;
        var sites=SelectedSites();
        if (sites.Length==0) { _hud?.Log("Select a completed civic building, barracks or port."); return; }
        if (sites.All(b=>b.Kind!=BuildingKind.Barracks)) { _rallyKind=null; _defensiveRally=false; }
        bool workersOnly = sites.All(Simulation.CanRallyWorkers);
        if (workersOnly) follow = 0;
        var issues=new List<string>();
        var outcomes=new List<OrderReceipt>(sites.Length);
        Point? first=null;
        foreach (var b in sites)
        {
            string? why=Sim.SetRallyPoint(0,b.Id,point,follow,_rallyKind,defend:_defensiveRally);
            var actual=why==null?Sim.RallyFor(b,_rallyKind)?.Position:null;
            outcomes.Add(new(b.Id,actual??point,why));
            if (why!=null) { issues.Add(why); continue; }
            first ??= actual;
        }
        int accepted=sites.Length-issues.Count;
        var label=workersOnly ? "Free worker" : _rallyKind==null ? "Common" : Simulation.UnitName(_rallyKind.Value);
        string result=$"{label} rally · {accepted}/{sites.Length} set";
        if (first is Point destination)
        {
            result+=$" · {(follow>0 ? $"following #{follow}" : MapPoint(destination))}";
            PulseMap(destination);
        }
        else _rallyArmed=explicitMode;
        result+=string.Concat(issues.GroupBy(s=>s).Select(g=>$" · {g.Count()} {g.Key}"));
        if (issues.Count>0) RecordAlert("Rally · "+issues[0],issues.Count,point);
        RememberReport(new(++_serial,_clock,Sim.Date.ToString(),new("Rally",first??point),outcomes,result,Participants.Buildings));
        Pulse(first??point,accepted==0 ? "Invalid" : "Rally");
        _pulseCaption=accepted==0 ? issues[0] : $"{label} rally · {accepted}/{sites.Length} set";
        if (CanHear) _audio?.Survey(accepted==0 ? SurveyCue.Cancel : issues.Count==0 ? SurveyCue.Save : SurveyCue.Pin);
        _hud?.Log(result);
        _hud?.Refresh(true);
    }

    internal int SelectedBuildingCount => _sites.Count;
    internal bool GroupedFoundations => _constructionSelection && _sites.Count > 1;

    internal string FoundationSummary(Building anchor, out float average)
    {
        int builders = 0, empty = 0;
        float progress = 0;
        foreach (int id in _sites)
            if (Sim.State.Buildings.TryGetValue(id, out var b) && !b.Complete)
            {
                int count = Sim.Builders(b);
                builders += count;
                if (count == 0) empty++;
                progress += b.Progress;
            }
        average = progress / _sites.Count;
        return $"{builders} builders  ·  {average:P0} complete\n{empty} waiting for a crew\n" +
            $"Filter by type in Batch → Only {Sim.Rules.Buildings[anchor.Kind].Name}";
    }

    internal void OrderSelectedSites(BuildingCommand command, int value = 0)
    {
        if (!_playing || Spectating) return;
        var sites = SelectedSites().Where(b => !b.Complete).ToArray();
        if (sites.Length > 0)
            SubmitSiteOrders(sites[0], sites.Select(b => b.Id).ToArray(), command, value);
    }

    internal void ConfirmSiteCancellation(bool fromBatch = false)
    {
        if (!_playing || Spectating) return;
        var pending = SelectedSites().Where(b => !b.Complete).ToArray();
        if (pending.Length == 0) return;
        var ids = pending.Select(b => b.Id).ToArray();
        var campaign = Sim;
        var panel = CampaignPanel(ids.Length == 1 ? "Cancel this construction site?" :
            $"Cancel construction at {ids.Length} sites?", 323, Math.Min(210, 114 + pending.DistinctBy(b => b.Kind).Count() * 16));
        Ui.Text(panel, "Finished buildings, upgrades and repairs will stay in place. Unused materials are returned. Work already done is lost.",
            16).AutowrapMode = TextServer.AutowrapMode.WordSmart;
        var list = AdministrationRows(panel);
        foreach (var group in pending.GroupBy(b => b.Kind).OrderBy(g => g.Key))
            Ui.Text(list, $"{group.Count()} × {Sim.Rules.Buildings[group.Key].Name}", 16, Ui.Gold);
        if (pending.Any(b => b.Kind is BuildingKind.Gate or BuildingKind.Watchtower))
            Ui.Text(panel, "Cancelling a wall conversion leaves a gap in the wall.", 15, Ui.Gold);
        var actions = Ui.Row(panel);
        Ui.Button(actions, "Keep building", () => { if (fromBatch) ShowSites(); else CloseOverlay(); }, primary: true);
        Ui.Space(actions);
        var cancel = Ui.Button(actions, "Confirm cancellation", () =>
        {
            if (Sim != campaign || Spectating || !_playing || !ids.All(_sites.Contains))
            {
                CloseOverlay();
                _hud?.Log("Selection changed. No construction was cancelled.");
                return;
            }
            int removed = Sim.CancelFoundations(0, ids);
            CloseOverlay();
            ChooseSites(_sites);
            _hud?.Log($"Cancelled {removed} construction sites. Unused materials returned.");
        });
        cancel.AddThemeColorOverride("font_color", Ui.Red);
    }

    // The inspector can be focused on a busy or fully upgraded member of
    // the selection. Check the whole group, including offscreen buildings.
    internal Button? AddUpgradeAll(Node parent, Action submit)
    {
        if (Spectating || _sites.Count < 2 || !_sites.Any(id =>
            Sim.State.Buildings.TryGetValue(id, out var b) && b.Complete && Sim.LevelOf(b, 1) != null)) return null;

        const string hint = "Order one level per selected building in building number order.\n" +
            "Only eligible buildings you can afford are charged. Auto work can send free builders.";
        var button = Chip(parent, $"Upgrade all · {_sites.Count} selected", submit, hint, true);
        // Only price the full selection on hover. Nearby stores can be
        // shared, so the actual charge may be lower than this total.
        button.MouseEntered += () =>
        {
            var total = new Dictionary<Sovereign.Core.Resource, float>();
            foreach (var site in SelectedSites())
            {
                if (!site.Complete || site.Improvement != null || Sim.LevelOf(site, 1) == null) continue;
                foreach (var (material, amount) in Sim.ProjectCost(site, ImprovementKind.Upgrade))
                    total[material] = total.GetValueOrDefault(material) + amount;
            }
            button.TooltipText = total.Count == 0 ? hint : hint + "\nMaximum cost · " + Ui.Cost(total);
        };
        RefreshUpgradeAll(button);
        return button;
    }

    internal void RefreshUpgradeAll(Button button)
    {
        button.Disabled = !_sites.Any(id => Sim.State.Buildings.TryGetValue(id, out var site) &&
            site.Nation == 0 && site.Health > 0 && site.Complete && site.Improvement == null && Sim.LevelOf(site, 1) != null);
    }

    private (string Note, int[] Skipped) SubmitSiteOrders(Building anchor, int[] ids, BuildingCommand action,
        int value = 0, string recipe = "")
    {
        var answers = Sim.CommandBuildings(0, ids, action, value, recipe);
        var rejected = answers.Where(r => !r.Applied).ToArray();
        var reasons = rejected.GroupBy(r => r.Problem).Select(g => $"{g.Count()} {g.Key}");
        int accepted = answers.Count - rejected.Length;
        string note = action == BuildingCommand.Upgrade ? $"Upgrades queued · {accepted}/{answers.Count}" :
            $"{Words(action)} · {accepted}/{answers.Count} accepted";
        if (rejected.Length > 0) note += " · " + string.Join(" · ", reasons);
        var results = answers.Select(r => new OrderReceipt(r.Site,
            Sim.State.Buildings.GetValueOrDefault(r.Site)?.Position ?? anchor.Position, r.Problem)).ToList();
        RememberReport(new(++_serial, _clock, Sim.Date.ToString(), new(Words(action), anchor.Position),
            results, note, Participants.Buildings));
        _hud?.Refresh(true);
        _hud?.Log(note);
        return (note, rejected.Select(r => r.Site).ToArray());
    }

    private void SiteOrders(string result = "", int page = 0, int[]? failures = null)
    {
        if (!_playing || Spectating) return;
        var sites = SelectedSites();
        if (sites.Length == 0) { CloseOverlay(); _hud?.Log("Select a building you control."); return; }
        var anchor = sites.FirstOrDefault(b => b.Id == Site) ?? sites[0];
        string Name(Building b) => Sim.Rules.Buildings[b.Kind].Name;
        bool Short(Building b) => Sim.Workers(b.Id) < Sim.StaffingLimit(b);
        bool Damaged(Building b) => b.Complete && b.Health < Sim.MaxStructureHealth(b)-.01f;
        int staff = sites.Sum(b => Sim.Workers(b.Id)), spaces = sites.Sum(Sim.StaffingLimit);
        int[] ids = sites.Select(b => b.Id).ToArray();
        var panel = CampaignPanel($"Building orders · {sites.Length} selected", 413, 268);
        var body = AdministrationRows(panel);

        void Caption(string title, bool accent = false) =>
            Ui.Text(body,title,15,accent ? Ui.Gold : Ui.Muted).AutowrapMode = TextServer.AutowrapMode.WordSmart;
        void Filter(IEnumerable<int> chosen)
        {
            int[] use = chosen.ToArray();
            if (use.Length == 0) { SiteOrders("No matches. Selection retained.",page); return; }
            ChooseSites(use);
            SiteOrders();
        }
        void Submit(BuildingCommand action, int value = 0, string recipe = "")
        {
            var (note, skipped) = SubmitSiteOrders(anchor, ids, action, value, recipe);
            SiteOrders(note, page, skipped);
        }
        void Confirm(string title, string info, Action execute)
        {
            var request = CampaignPanel(title,320,153);
            var details = AdministrationRows(request);
            Ui.Text(details,info,16).AutowrapMode = TextServer.AutowrapMode.WordSmart;
            Ui.Text(details,"Only eligible buildings are charged. Orders run in building number order.",14,Ui.Muted)
                .AutowrapMode = TextServer.AutowrapMode.WordSmart;
            var actions = Flow(request);
            Chip(actions,"Confirm",execute,title,true);
            Chip(actions,"Cancel",()=>SiteOrders(page:page),"Return without placing orders.");
        }
        if (result != "") Caption(result,true);
        if (failures is { Length:>0 })
            Chip(Flow(body),$"Inspect {failures.Length} skipped",()=>Filter(failures),"Keep only buildings that could not carry out the last command.");
        Caption($"{staff}/{spaces} assigned · {sites.Count(Short)} with vacancies · {sites.Count(Simulation.NeedsConstruction)} projects · {sites.Count(Damaged)} damaged");
        var area=Flow(body);
        string scope = anchor.Complete ? Name(anchor) : "Unfinished sites";
        Chip(area,$"Visible · {scope}",()=>{EquivalentSites(anchor,true);SiteOrders();},$"Select {scope.ToLowerInvariant()} in view.");
        Chip(area,"Nationwide",()=>{EquivalentSites(anchor,false);SiteOrders();},$"Select {scope.ToLowerInvariant()} across your nation.");
        if (!anchor.Complete)
            Chip(area,$"Only {Name(anchor)}",()=>Filter(sites.Where(b=>!b.Complete && b.Kind==anchor.Kind).Select(b=>b.Id)),
                "Keep only foundations of the clicked type within this selection.");
        if (anchor.Settlement != 0)
            Chip(area,"Settlement",()=>Filter(Sim.State.Buildings.Values.Where(b=>b.Settlement==anchor.Settlement && b.Nation==0).Select(b=>b.Id)),
                "Select all friendly buildings of this settlement.");
        if (anchor.HousingDistrict != 0)
            Chip(area,"Housing district",()=>Filter(Sim.State.Buildings.Values.Where(b=>b.HousingDistrict==anchor.HousingDistrict && b.Nation==0).Select(b=>b.Id)),
                "Select the buildings in this housing district.");
        var filters=Flow(body);
        void Narrow(string label, Func<Building,bool> test, string tip)
        {
            int count=sites.Count(test);
            Chip(filters,$"{label} {count}",()=>Filter(sites.Where(test).Select(b=>b.Id)),tip).Disabled=count==0;
        }
        Narrow("Operational",Sim.SiteOperational,"Finished and not paused or occupied, with at least minimum staffing.");
        Narrow("Inactive",b=>!Sim.SiteOperational(b),"Unfinished, unstaffed, occupied or paused.");
        Narrow("Vacancies",Short,"Select sites below their maximum staff.");
        Narrow("No crew",b=>Short(b)&&Sim.Workers(b.Id)==0,"Staffable sites without workers.");
        Narrow("Projects",Simulation.NeedsConstruction,"Construction or improvements in progress.");
        Narrow("Unfinished",b=>!b.Complete,"Keep only new construction. Exclude upgrades and repairs.");
        Narrow("Damaged",Damaged,"Completed buildings below full integrity.");

        AddUpgradeAll(body, () => Submit(BuildingCommand.Upgrade));
        int unfinished = sites.Count(b => !b.Complete);
        if (unfinished > 0)
            Chip(Flow(body), $"Cancel sites · {unfinished}", () => ConfirmSiteCancellation(true),
                "Review unfinished sites before cancelling. Completed buildings are safe.").AddThemeColorOverride("font_color", Ui.Red);
        Caption("Staffing and orders",true);
        var assign=Flow(body);
        Chip(assign,"Select crews",()=>
        {
            var workers=Sim.State.Citizens.Values.Where(c=>_sites.Contains(c.Workplace) && Sim.CanOrder(c,0)).Select(c=>c.Id).ToArray();
            if (workers.Length==0) { SiteOrders("No eligible crew. Selection retained.",page);return; }
            CloseOverlay();
            ChooseUnits(workers);
        },"Switch to the workers and builders assigned to these sites.");
        Chip(assign,"Fill vacancies",()=>Submit(BuildingCommand.AssignIdle),
            "Manually post idle, unreserved workers above the national reserve to open slots. Builders handle active projects first at their site.");
        Chip(assign,"Manual only",()=>Submit(BuildingCommand.CrewLock,1),
            "Prevent automatic staffing and release automatic crews. Manual jobs stay assigned.");
        Chip(assign,"Allow staffing",()=>Submit(BuildingCommand.CrewLock),
            "Remove the local staffing lock. National and town settings still apply.");
        Chip(assign,"Prioritise",()=>Submit(BuildingCommand.Priority,1),"Give priority to these sites during staffing reviews.");
        Chip(assign,"Normal priority",()=>Submit(BuildingCommand.Priority),"Return these sites to ordinary priority.");
        int capacity=sites.Max(Sim.StaffingCapacity);
        if (capacity>0)
        {
            int people=Math.Min(1,capacity);
            var limits=Flow(body);
            NumberSetting(limits,"People per site",people,0,capacity,n=>people=n);
            Chip(limits,"Set minimum",()=>Submit(BuildingCommand.Minimum,people),"Set desired staffing where the value fits the current maximum.");
            Chip(limits,"Set maximum",()=>Submit(BuildingCommand.Maximum,people),"Limit new assignments. Existing positions remain intact. Values below the minimum are skipped.");
        }
        if (sites.Any(Damaged))
        {
            var costs=sites.Where(b=>Damaged(b) && b.Improvement==null)
                .SelectMany(b=>Sim.ProjectCost(b,ImprovementKind.Repair)).GroupBy(kv=>kv.Key)
                .ToDictionary(g=>g.Key,g=>g.Sum(kv=>kv.Value));
            string total=costs.Count==0 ? "No new materials" : Ui.Cost(costs);
            Chip(Flow(body),"Request repairs",()=>Confirm("Fund repairs?", $"Maximum cost · {total}. Sites with projects in progress are skipped. Use Fill vacancies to send free builders.",
                ()=>Submit(BuildingCommand.Repair)), $"Fund repairs at damaged buildings. {total}.");
        }
        if (sites.Any(b=>b.Complete && b.Kind==BuildingKind.Barracks))
        {
            Caption("Recruitment",true);
            int yards=sites.Count(b=>b.Kind==BuildingKind.Barracks && b.Complete);
            var train=Flow(body);
            foreach(var (kind,rule) in Sim.Rules.Units)
            {
                string unit=Simulation.UnitName(kind);
                string total=Ui.Cost(rule.Cost.ToDictionary(i=>i.Key,i=>i.Value*yards));
                Chip(train,unit,()=>Confirm($"Recruit {unit}?",
                    $"Request one recruit at each of {yards} completed barracks. Maximum cost · {total}. Each recruit needs a trainer and an eligible civilian. Upkeep · {Muster.Upkeep(Sim,kind)}.",
                    ()=>Submit(BuildingCommand.Recruit,(int)kind)),
                    $"One at each eligible barracks · {Ui.Cost(rule.Cost)} each. Trainers and available civilians required.").Disabled=yards==0;
            }
        }
        if (sites.Any(b=>Sim.Line(b)!=null))
        {
            Caption("Industry",true);
            var factories=Flow(body);
            Chip(factories,"Pause factories",()=>Submit(BuildingCommand.FactoryPause,1),"Pause manufacturing at completed factories.");
            Chip(factories,"Resume factories",()=>Submit(BuildingCommand.FactoryPause),"Clear the operator pause. Input and staffing requirements still apply.");
            if (Sim.HasAges)
                Chip(factories,"Change lines",()=>Confirm("Switch production lines?",
                    "Toggle alternate recipes at staffed flexible factories. Each change costs up to 1 tool and stops production for up to two days. Work in progress may be lost.",
                    ()=>Submit(BuildingCommand.Retool)),"Requires Programmable factories, tools and a crew at a flexible mill, toolworks or foundry.");
        }
        if (Sim.HasFood && sites.Any(Simulation.KitchenSite))
        {
            Caption("Food processing",true);
            var recipes=FoodWorks.Recipes.Where(r=>Sim.FoodUnlocked(0,r.Facility) &&
                sites.Any(b=>Sim.Food.Workshops.TryGetValue(b.Id,out var w) &&
                    (r.Facility==FoodFacility.Hearth || w.Installed.Contains(r.Facility)))).ToArray();
            var list = new OptionButton { ClipText=true, TooltipText="Select a recipe installed at one or more of these workshops." };
            foreach (var r in recipes) list.AddItem($"{FoodWorks.Facilities[r.Facility].Name} · {r.Label}");
            body.AddChild(list);
            var kitchen=Flow(body);
            Chip(kitchen,"Apply recipe",()=>
            {
                var chosen=recipes[list.Selected];
                Confirm("Run this recipe?", $"{chosen.Label}. Compatible workshops will run continuously. Changing recipes discards unfinished batches.",
                    ()=>Submit(BuildingCommand.Recipe,recipe:chosen.Id));
            },"Run the selected recipe continuously where available.").Disabled=recipes.Length==0;
            Chip(kitchen,"Automatic recipes",()=>Confirm("Return to automatic recipes?",
                "Workshops will follow your food policy. This clears unfinished batches.",()=>Submit(BuildingCommand.AutoRecipe)),
                "Return food processing to automatic selection.");
            Chip(kitchen,"Pause workshops",()=>Submit(BuildingCommand.SuspendRecipe),"Suspend processing while retaining the current recipe.");
        }

        const int size=10;
        page=Math.Clamp(page,0,(sites.Length-1)/size);
        Caption($"Selected sites · {page+1} of {(sites.Length-1)/size+1}",true);
        foreach(var b in sites.Skip(page*size).Take(size))
        {
            var row=Flow(body);
            Chip(row,$"#{b.Id}  {Name(b)}  ·  {Sim.Workers(b.Id)}/{Sim.StaffingLimit(b)}",()=>{CloseOverlay();Camera.Focus(b.Position);},
                $"Locate building #{b.Id}. Integrity {b.Health/Sim.MaxStructureHealth(b):P0} · {MapPoint(b.Position)}.");
            Chip(row,"Staffing",()=>ShowStaffing(b,()=>SiteOrders(page:page)),"Inspect staffing, locks and limits.");
            Chip(row,"Only",()=>Filter([b.Id]),"Isolate this building.");
            Chip(row,"Remove",()=>Filter(ids.Where(id=>id!=b.Id)),"Remove from selection.").Disabled=sites.Length==1;
        }
        var footer=Flow(panel);
        Chip(footer,"Previous",()=>SiteOrders(page:page-1),"Previous page of selected buildings.").Disabled=page==0;
        Chip(footer,"Next",()=>SiteOrders(page:page+1),"Next page of selected buildings.").Disabled=(page+1)*size>=sites.Length;
        if (sites.Any(Simulation.CanRally))
            Chip(footer,"Rally points",ShowRally,"Set or clear a common rally point at compatible buildings.");
        Chip(footer,"Close",CloseOverlay,"Keep this selection and return to the map.",true);
    }
}
