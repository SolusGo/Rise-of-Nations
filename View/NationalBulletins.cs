using Godot;
using Sovereign.Core;
using Stopwatch=System.Diagnostics.Stopwatch;

namespace Sovereign.View;

public sealed partial class Game
{
    internal string BulletinShortcut=>KeyLabel("NationalAlerts");
    private static readonly ILookup<BuildingKind,WorksOrder> BulletinWorksByKind=Simulation.Works.ToLookup(w=>w.Site);
    private bool CheckSiteOrders(Building b)=>Sim.HasAges && b.Complete && b.Nation==0 && b.Health>0 &&
        b.Improvement==null && b.Design is {Order:"",ReservedBy:0} && BulletinWorksByKind.Contains(b.Kind);

    // Works are listed exactly where the design inspector offers them.
    // Include the original benefit, delivery time and price of each order.
    private void ReadSiteNotices(int id,List<Bulletin> result)
    {
        Sim.SiteBulletins(id,result);
        if(!Sim.State.Buildings.TryGetValue(id,out var site) || !CheckSiteOrders(site))return;
        var learned=Sim.State.Nations[0].Research.Completed;
        foreach(var job in BulletinWorksByKind[site.Kind])
        {
            if(!learned.Contains(job.Study) || !Sim.Eligible(0,AgeBook.Current.ById[job.Study]) ||
                Sim.WorksProblem(0,site,job)!=null)continue;
            var kind=Sim.Rules.Buildings[site.Kind];
            string requirements=job.Electricity?" · requires district power":"";
            if(kind.Jobs==0)requirements+=site.Kind==BuildingKind.Gate?" · nearby guard":" · nearby worker";
            result.Add(new(BulletinGroup.Buildings,BulletinRoute.Design,job.Label,
                $"{kind.Name} #{id} · {job.Days} {(job.Days==1?"day":"days")}{requirements}\n{Ui.Cost(job.Price)}",id));
        }
    }

    private readonly List<int> _surveySites=[];
    private int _siteCursor,_bulletinDay;
    private bool _reliefSignatures;
    private bool _refreshBulletins,_surveyActive,_dispatchChanged;
    private List<Bulletin> _siteNotices=[],_nextSiteNotices=[],_stateNotices=[];

    private void ResetBulletins()
    {
        _surveySites.Clear();
        _siteNotices.Clear();
        _nextSiteNotices.Clear();
        _stateNotices.Clear();
        _surveyActive=_reliefSignatures=false;
        _siteCursor=_bulletinDay=0;
        _refreshBulletins=true;
    }

    // Collect candidate IDs in the existing two-second dispatch pass. Do not
    // restart an unfinished survey, even in a city with thousands of roads.
    private bool StartSiteSurvey()
    {
        _dispatchChanged=true;
        if(_surveyActive)return false;
        _siteCursor=0;
        _surveySites.Clear();
        _nextSiteNotices.Clear();
        _surveyActive=true;
        return true;
    }

    private void UpdateBulletins()
    {
        if(WorldInputBlocked || _hud?.Bulletins is not {} strip)return;
        bool refresh=_refreshBulletins || _dispatchChanged || _bulletinDay!=Sim.Day;
        if(refresh)
        {
            _stateNotices=Sim.NationalBulletins(_options.SuggestDecisions,!_refreshBulletins,_reliefSignatures);
            _refreshBulletins=_dispatchChanged=false;
            _bulletinDay=Sim.Day;
        }
        if(_surveyActive)
        {
            long start=Stopwatch.GetTimestamp();
            for(int done=0;done<10 && _siteCursor<_surveySites.Count;done++)
            {
                int id=_surveySites[_siteCursor++];
                if(Sim.State.Buildings.TryGetValue(id,out var b) &&
                    (_options.SuggestBuildings || b.Health<Sim.MaxStructureHealth(b)*.5f))
                    ReadSiteNotices(id,_nextSiteNotices);
                if(Stopwatch.GetElapsedTime(start).TotalMilliseconds>=.30)break;
            }
            if(_siteCursor==_surveySites.Count)
            {
                _surveyActive=false;
                (_siteNotices,_nextSiteNotices)=(_nextSiteNotices,_siteNotices);
                refresh=true;
            }
        }
        if(refresh)strip.Refresh(CurrentBulletins(),Sim.Day);
    }

    private Bulletin[] CurrentBulletins()
    {
        var entries=new List<Bulletin>(_stateNotices);
        foreach(var site in _siteNotices)
            if((site.Urgent || _options.SuggestBuildings) &&
                Sim.State.Buildings.TryGetValue(site.Target,out var b) && b.Nation==0 && b.Health>0 &&
                b.Complete && b.Improvement==null)entries.Add(site);
        foreach(var item in _outstanding.Values)
        {
            if(item.Level<Math.Max(1,_options.AlertSeverity) || !VisibleNotice(item))continue;
            if(item.Title==NoFood && entries.Any(b=>b.Route==BulletinRoute.Nutrition))continue;
            bool emergency=item.Level>=2;
            string description=item.Title==NoFood?"Check food reserves and distribution.":$"{item.Members.Count} affected · review orders and locations.";
            entries.Add(new(emergency?BulletinGroup.Emergency:BulletinGroup.Dispatches,
                item.Title==NoFood?BulletinRoute.Food:BulletinRoute.Dispatch,item.Title,description,Urgent:emergency));
        }
        return Bulletin.Ordered(entries).ToArray();
    }

    internal void OpenBulletins(BulletinGroup? filter)
    {
        if(!_playing || Spectating || Sim.TickInProgress || _fieldWork!=null)return;
        _stateNotices=Sim.NationalBulletins(_options.SuggestDecisions,false,_reliefSignatures);
        var items=CurrentBulletins();
        _hud?.Bulletins?.Refresh(items,Sim.Day);
        var group=items.Where(i=>i.Group==filter).Take(2).ToArray();
        if(group.Length==1 && filter!=BulletinGroup.Buildings)
        {
            VisitBulletin(group[0]);
            return;
        }
        BulletinPage(items,filter);
    }

    private void BulletinPage(Bulletin[] items,BulletinGroup? filter,int offset=0,BulletinRoute? category=null)
    {
        const int batch=12;
        var filtered=filter==null?items:items.Where(i=>i.Group==filter).ToArray();
        var panel=CampaignPanel("National alerts",424,280);
        var navigation=Flow(panel);
        void Tab(string name,BulletinGroup? key)=>Chip(navigation,name,()=>BulletinPage(items,key),"",key==filter);
        Tab("All",null);
        foreach(var g in Enum.GetValues<BulletinGroup>())
            if(items.Any(i=>i.Group==g))Tab(g==BulletinGroup.Emergency?"Urgent":g.ToString(),g);
        if(filter==BulletinGroup.Buildings)
        {
            var works=Flow(panel);
            Chip(works,"All buildings",()=>BulletinPage(items,filter),"",category==null);
            foreach(var route in filtered.Select(i=>i.Route).Distinct())
            {
                string name=route switch
                {
                    BulletinRoute.Site=>"Upgrades and repairs", BulletinRoute.Design=>"Site orders",
                    BulletinRoute.Rooms=>"Institutions",_=>route.ToString()
                };
                Chip(works,name,()=>BulletinPage(items,filter,0,route),"",category==route);
            }
            if(category!=null)filtered=filtered.Where(i=>i.Route==category).ToArray();
        }
        var body=AdministrationRows(panel);
        if(filtered.Length==0)
            SeatLine(body,_surveyActive?"Checking workplaces. New opportunities appear as the survey finishes.":"No outstanding alerts here.",Ui.Muted);
        foreach(var item in filtered.Skip(offset).Take(batch))
        {
            var card=Ui.Column(Ui.PanelCard(body),3);
            var title=Ui.Row(card,6);
            var colour=item.Urgent?Ui.Red:item.Group==BulletinGroup.Buildings?Ui.Green:Ui.Gold;
            string heading=(item.Urgent?"Urgent   ·   ":"")+item.Title;
            var label=Ui.Text(title,heading,17,colour,true);
            label.AutowrapMode=TextServer.AutowrapMode.WordSmart;
            label.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
            if(item.Deadline>0)Ui.Text(title,item.Timing(Sim.Day)+"  ·  "+new CampaignDate(item.Deadline),14,colour);
            MenuButton(title,item.Route switch
            {
                BulletinRoute.Docket=>"Read petition", BulletinRoute.Tasks=>"Task queue", BulletinRoute.Council=>"View vote",
                BulletinRoute.Embassy=>"Embassy", BulletinRoute.Evacuate=>"Evacuation",
                BulletinRoute.Government=>"Decisions", BulletinRoute.Rooms=>"Institution",
                BulletinRoute.Design=>"Site orders", BulletinRoute.Site=>"Inspect", BulletinRoute.Food=>"Food supplies",
                BulletinRoute.Nutrition=>"Find shortages", BulletinRoute.MarketDelivery=>"Locate market",
                BulletinRoute.Storage or BulletinRoute.Processing=>"Depot",_=>"Review"
            },()=>VisitBulletin(item));
            SeatLine(card,item.Detail,Ui.Paper,14);
        }
        var footer=Ui.Row(panel,6);
        MenuButton(footer,"Preferences",()=>DispatchPage(5));
        MenuButton(footer,"All dispatches",DispatchCentre);
        Ui.Space(footer);
        if(offset>0)MenuButton(footer,"Previous",()=>BulletinPage(items,filter,offset-batch,category));
        if(offset+batch<filtered.Length)MenuButton(footer,"Next",()=>BulletinPage(items,filter,offset+batch,category));
        MenuButton(footer,"Return to campaign",CloseOverlay);
    }

    private void VisitBulletin(Bulletin i)
    {
        if(!_playing || Spectating || Sim.TickInProgress || _fieldWork!=null)return;
        var state=Sim.State;
        switch(i.Route)
        {
            case BulletinRoute.Docket: ShowSeatEvents();return;
            case BulletinRoute.Tasks: GovernmentPage(15);return;
            case BulletinRoute.Council: CouncilAgenda((CivicPolicy)i.Target);return;
            case BulletinRoute.Programme: GovernmentPage(i.Target);return;
            case BulletinRoute.Government: GovernmentPage(1);return;
            case BulletinRoute.Ministry: ShowMinistry();return;
            case BulletinRoute.Leadership: ShowLeadership();return;
            case BulletinRoute.Assembly: ShowOrganisations();return;
            case BulletinRoute.Embassy when Sim.KnowsNation(0,i.Target): ShowEmbassy(i.Target);return;
            case BulletinRoute.Capital: ShowCapitalRecovery();return;
            case BulletinRoute.MarketDelivery:
                if(Sim.MarketDeliveryNotice()?.Target!=i.Target)break;
                CloseOverlay();EndTracking();FocusSite(i.Target);return;
            case BulletinRoute.Payroll:
            case BulletinRoute.Overview when i.Target==0 && state.Nations[0].MissedPay is {Count:>0}:
                ShowEconomy(ledger:true);return;
            case BulletinRoute.Overview: ShowOverview();return;
            case BulletinRoute.Dispatch: DispatchCentre();return;
            case BulletinRoute.Nutrition:
                if(Sim.HasFood)ShowFood("Nutrition");else ShowOverview();
                return;
            case BulletinRoute.Food:
                if(Sim.HasFood)ShowFood("Overview");else ShowOverview();
                return;
            case BulletinRoute.Local or BulletinRoute.Town or BulletinRoute.Evacuate:
                if(state.Settlements.GetValueOrDefault(i.Target) is not {Nation:0} town)break;
                if(i.Route==BulletinRoute.Local)ShowTownDetails(town);
                else if(i.Route==BulletinRoute.Town)ShowTownLife(town);else ShowEvacuation(town);
                return;
            case BulletinRoute.Rooms when state.Nations[0].Seat.Project?.Host==i.Target ||
                state.Nations[0].Seat.WorksOrder?.Host==i.Target: ShowSeatProjects();return;
            case BulletinRoute.Site or BulletinRoute.Design or BulletinRoute.Rooms or BulletinRoute.Processing or BulletinRoute.Storage:
                var verified=new List<Bulletin>();
                ReadSiteNotices(i.Target,verified);
                if(!verified.Contains(i))break;
                switch(i.Route)
                {
                    case BulletinRoute.Rooms: ShowSeatProjects();break;
                    case BulletinRoute.Design: ShowDesign(state.Buildings[i.Target]);break;
                    case BulletinRoute.Processing or BulletinRoute.Storage:
                        _foodWorkSite=i.Target;
                        ShowFood(i.Route==BulletinRoute.Storage?"Storage":"Processing");
                        break;
                    default: CloseOverlay();EndTracking();FocusSite(i.Target);break;
                }
                return;
        }
        _siteNotices.Remove(i);
        _hud?.Log("That alert has changed. Check the latest report.");
        OpenBulletins(null);
    }
}
