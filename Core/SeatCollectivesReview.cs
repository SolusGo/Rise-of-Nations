using E=Sovereign.Core.NationEffect;
using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void CollectiveDay(Nation n)
    {
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        void Set(string key,int value)=>s.Set(key,value);
        void Add(string key,int value=1)=>s.Add(key,value);
        void Stress(int delta)=>Set("pressure",Math.Clamp(V("pressure")+delta,0,20));
        int term=V("days");
        if(term>0)Add("days",-1);
        switch(s.Number)
        {
            case 81:
                for(int i=0;i<8;i++)
                {
                    string key="contract"+i;
                    if(V(key)==0)continue;
                    var steward=CollectiveWorker(n,V("rep"+i));
                    if(steward==null || Interest(steward)!=(PoliticalInterest)i)
                    {
                        Set(key,0);Minute(n,"Union vacancy",$"The {(PoliticalInterest)i} steward left the profession.");
                        continue;
                    }
                    Add(key,-1);
                    if(n.Treasury>=s.Reserve+1)
                    {
                        n.Spend(Resource.Gold,1);steward.Wealth++;Add("paid");
                        steward.Happiness=Math.Min(100,steward.Happiness+2);
                    }
                    else {Stress(1);Add("arrears"+i);steward.Happiness=Math.Max(0,steward.Happiness-3);}
                }
                if(V("pressure")>0 && !Enumerable.Range(0,8).Any(i=>V("contract"+i)>0))Stress(-1);
                break;
            case 82:
                Set("surplus",Math.Min(30,V("surplus")+CollectiveNet(n,Resource.Gold)));
                break;
            case 83 when V("deadline")>0:
                Add("output",CollectiveNet(n,Resource.Food));
                if(V("mobilised")>0)Add("mobilised",-1);
                if(V("annual")==0 && Day==V("deadline")-CampaignDate.DaysPerYear)
                {
                    bool onTrack=V("output")*2>=V("quota");
                    Set("annual",onTrack?1:2);
                    Minute(n,"First-year accounts",onTrack?"Half the production target has been reached.":"Output is behind the two-year target. A corrective drive is available.",onTrack?2:-2);
                }
                if(Day>=V("deadline"))
                {
                    bool met=V("output")>=V("quota");
                    Set("deadline",0);
                    if(met)Add("plans");else Stress(1);
                    Minute(n,"Two-year review",$"The plan delivered {V("output")} against a quota of {V("quota")}.",met?7:-5);
                }
                break;
            case 84:
                bool stable=s.Read("stake",2) is 2 or 3;
                if(stable)Add("balance");
                Stress(stable || term>0?-1:1);
                break;
            case 85 when term>0:
                bool wood=n.Production[(int)Resource.Wood]>0;
                bool ore=n.Production[(int)Resource.Iron]>0;
                if(wood && ore){Add("links");Stress(-1);Set("missing",0);}
                else if(wood!=ore){Stress(1);Set("missing",wood?(int)Resource.Iron:(int)Resource.Wood);}
                if(term==1)Set("chain",0);
                break;
            case 86 when term>0:
                if(term==1 || CollectiveTown(n,V("town"))==null || CollectiveWorker(n,V("delegate"))==null)
                {
                    Set("days",0);Stress(1);Minute(n,"Lapsed mandate","The workers' delegation ended without an agreement.",-2);
                }
                break;
            case 87:
                for(int i=V("plots")-1;i>=0;i--)
                    if(CollectiveWorker(n,V("farmer"+i))==null)
                    {
                        Add("plots",-1);Set("farmer"+i,V("farmer"+V("plots")));Set("farmer"+V("plots"),0);
                    }
                if(V("plots")==0)Set("pressure",0);
                // AI estates skip personal harvest statistics. Require actual
                // food output and a working farm before issuing their shares.
                else if((n.LastHarvest??0)>0 || n.HarvestToday>0 || n.Computer&&n.Production[(int)Resource.Food]>0&&
                    ReviewSites(n.Id).Any(site=>site.Nation==n.Id&&site.Kind==B.Farm&&SiteOperational(site)))
                {
                    Add("harvests");Set("pressure",0);Set("shares",V("plots"));
                    for(int i=0;i<V("plots");i++)Set("share"+i,V("farmer"+i));
                    for(int i=0;i<V("plots");i++)
                        if(CollectiveWorker(n,V("farmer"+i)) is {} farmer)farmer.Happiness=Math.Min(100,farmer.Happiness+2);
                }
                else Stress(1);
                break;
            case 88 when term>0:
                int sales=CollectiveNet(n,Resource.Gold);
                int goods=CollectiveNet(n,Resource.Tools)+CollectiveNet(n,Resource.Textiles);
                if(goods+sales==0)Stress(1);
                else
                {
                    if(goods!=sales)Add(goods>sales?"industry":"trade");
                    Stress(-1);Set("profit",Math.Min(30,V("profit")+sales));
                }
                break;
            case 89 when term>0:
                if(term==1 || n.Leader?.Sequence!=V("term"))
                {Set("days",0);Stress(1);ResolveSocialPledge(n,0);Minute(n,"Unfulfilled mandate","Electoral authority expired before delivery.",-3);}
                break;
            case 90 when V("family")!=0:
                if(CollectiveWorker(n,V("family"))==null){Set("family",V("alternate"));Set("alternate",0);Set("pressure",0);}
                else Stress(1);
                break;
            case 91:
                for(int i=V("members")-1;i>=0;i--)
                {
                    var plant=CollectiveSite(n,V("plant"+i));
                    if(plant==null)
                    {
                        Add("members",-1);
                        int last=V("members");
                        Set("plant"+i,V("plant"+last));Set("baseline"+i,V("baseline"+last));
                        Set("plant"+last,0);Set("baseline"+last,0);
                        Minute(n,"Maintenance union","A plant left the service network.");
                        continue;
                    }
                    int total=Math.Min(1000000,plant.Factory?.Batches??0);
                    int delta=Math.Max(0,total-V("baseline"+i));
                    int serviced=Math.Min(delta,V("spares"));
                    Set("baseline"+i,total);Add("spares",-serviced);Add("batches",serviced);Stress(delta-serviced);
                }
                break;
            case 92:
                for(int i=V("waiting")-1;i>=0;i--)
                    if(CollectiveWorker(n,V("applicant"+i))==null)CollectiveDequeue(s,i);
                if(V("waiting")>0)Stress(1);
                break;
            case 93 when V("register")>0:
                // Only inspect events added since the last review. The cursor
                // prevents a repeated claim when the campaign is reloaded.
                for(int i=V("cursor");i<State.History.Count;i++)
                {
                    var ev=State.History[i];
                    if(ev.Nation!=n.Id || ev.Kind!=HistoricalEventKind.StructureCompleted || ev.Cause!="Construction" ||
                        !State.Buildings.TryGetValue(ev.Subject,out var site) || site.Kind==B.House ||
                        CollectiveWorker(n,ev.Related) is not {} worker)continue;
                    if(V("credits")>=4+CollectiveEra(n)){Stress(1);continue;}
                    if(V("credits")==0)Set("holder",worker.Id);
                    Set("creditOwner"+V("credits"),worker.Id);
                    Add("credits");
                    Minute(n,"Service entitlement",$"{worker.Name} completed {ev.Name} and contributed one transferable service credit.");
                }
                Set("cursor",State.History.Count);
                break;
            case 94 when term>0:
                var region=CollectiveTown(n,V("region"));
                if(region is { ResidentsEmployed:>0 } && n.Production[V("materials")]>0)Add("met");
                if(V("met")>=3 && region!=null)
                {
                    Add("fulfilled");Set("days",0);region.Loyalty=Math.Min(100,region.Loyalty+6);
                    Minute(n,"Supply schedule",$"{region.Name} completed three qualifying production days.",3);
                }
                else if(term==1 || region==null)
                {
                    Set("days",0);Stress(1);
                    if(region!=null)region.Loyalty=Math.Max(0,region.Loyalty-4);
                    Minute(n,"Supply shortfall","The regional schedule was not met.",-2);
                }
                break;
            case 95 when term>0:
                Add("output",Math.Max(0,(int)n.Production[V("motion")-1]));
                if(V("output")>=V("quota"))
                {
                    if(CollectiveWorker(n,V("proposer")) is {} sponsor)sponsor.Happiness=Math.Min(100,sponsor.Happiness+8);
                    Add("met");Set("days",0);Set("proposer",0);Stress(-1);
                    Minute(n,"Citizen investment","The proposed production target was met.",4);
                }
                else if(term==1){Set("proposer",0);Stress(1);Minute(n,"Production vote","The funded proposal missed its deadline.",-2);}
                break;
            case 96 when term>0:
                if(CollectiveSite(n,V("origin"))==null || CollectiveSite(n,V("destination"))==null)
                {
                    Set("days",0);Stress(1);Minute(n,"Dispatch suspended","The cooperative lost a signatory.",-2);
                }
                else Add("linked");
                break;
            case 97 when V("guarantee")>0:
                if(Beds(n.Id)-Population(n.Id)>=V("guarantee")){Add("stable");Set("pressure",0);}
                else {Set("stable",0);Stress(1);}
                break;
            case 98:
                bool care=term>0 || ReviewSites(n.Id).Any(site=>site.Nation==n.Id && site.Kind is B.Hospital or B.Clinic &&
                    SiteOperational(site) && site.LastStaffedDay>0 && site.LastStaffedDay>=Day-1);
                if(care && n.MealCoverage>=.95f){Add("covered");Stress(-1);}
                else {Set("covered",0);Stress(1);}
                break;
            case 99 when V("access")>0:
                if(n.Amount(Resource.Tools)<5-V("automation"))Stress(1);
                else
                {
                    Set("pressure",0);Add("free");
                    if(V("automation")==5)Add("autonomous");
                }
                break;
            case 100 when term==0: Stress(-1);break;
        }
        CollectiveReviewTerms(n);
    }
}

public sealed partial class NationPolicy
{
    internal static void CollectiveEffects(SeatState s,Action<E,float> change)
    {
        int V(string key)=>s.Read(key);
        bool active=V("days")>0;
        int pressure=V("pressure");
        switch(s.Number)
        {
            case 81:
                int agreements=0;
                for(int i=0;i<8;i++)if(V("contract"+i)>0)agreements++;
                change(E.Materials,pressure>=3?-.15f:agreements*.03f);
                break;
            case 82: change(E.Industry,V("capital")*.03f);change(E.Happiness,pressure>=3?-4:0);break;
            case 83 when V("deadline")>0:
                change(E.Harvest,V("boost")*.01f+(V("mobilised")>0?.12f:0));
                change(E.Industry,V("mobilised")>0?-.18f:-.06f);break;
            case 84:
                int stake=s.Read("stake",2);
                change(E.CivicBuilding,.025f*stake+(active?.03f:0));
                change(E.Trade,.025f*(5-stake)+(active?.03f:0));
                change(E.Happiness,-Math.Min(6,pressure));break;
            case 85 when active:
                change(E.Materials,pressure>=4?-.08f:.1f);
                change(E.Hauling,.1f*V("chain"));change(E.Harvest,-.05f*V("chain"));break;
            case 86: if(V("focus")>0)change(V("focus")==1?E.Harvest:E.Construction,.08f);break;
            case 87:
                change(E.Harvest,.02f*V("plots")+(active?.1f:0));change(E.Industry,-.01f*V("plots"));break;
            case 88:
                if(active && V("trade")!=V("industry"))change(V("trade")>V("industry")?E.Trade:E.Industry,.08f);
                change(E.Recovery,.03f*V("services"));break;
            case 89: change(E.Recovery,.04f*V("welfare"));change(E.Industry,.04f*V("ownership"));break;
            case 90: change(E.Storage,.01f*V("store"));break;
            case 91: change(E.Industry,pressure>=3?-.12f:.06f*V("members"));break;
            case 92: change(E.Happiness,pressure>=5?-3:Math.Min(3,V("issued")/2));break;
            case 93: change(E.CivicBuilding,.02f*Math.Min(6,V("used")));break;
            case 94: change(E.Hauling,.025f*Math.Min(5,V("fulfilled")));break;
            case 95 when active: change(V("motion")==1?E.Food:E.Timber,V("seconder")>0?.06f:.12f);break;
            case 96 when active: change(E.Hauling,V("inspected")>0?.19f:.14f);change(E.Trade,-.03f);break;
            case 97:
                if(V("guarantee")>0)
                {
                    change(E.Growth,pressure>0?-.10f:.08f);
                    change(E.Housebuilding,pressure>0?.12f:0);
                }
                if(active)change(E.Housebuilding,.1f);
                break;
            case 98: change(E.Happiness,pressure>=3?-4:Math.Min(4,V("covered")));break;
            case 99 when V("access")!=0 && pressure==0:
                change(E.Industry,.12f);change(E.Happiness,3);change(E.Trade,-.05f);break;
            case 100 when active: change(E.Recovery,pressure>=5?-.05f:.06f);break;
        }
    }
}
