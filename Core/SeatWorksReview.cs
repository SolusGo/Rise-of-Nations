using E=Sovereign.Core.NationEffect;
using B=Sovereign.Core.BuildingKind;
using R=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    private void WorksDay(Nation n)
    {
        var s=n.Seat;
        int V(string k)=>s.Read(k);
        void Set(string k,int v)=>s.Set(k,v);
        void Add(string k,int d=1)=>s.Add(k,d);
        int days=V("days"),risk=V("risk");
        if(days>0)Add("days",-1);
        var site=CollectiveSite(n,V("site"));
        switch(s.Number)
        {
            case 311 when days>0:
            {
                var clerk=CareVolunteer(n,V("clerk"));
                if(clerk!=null && site!=null && WorksDeposit(site) && site.Kind==(V("trade")==2?B.IronMine:B.Quarry) &&
                    n.Production[(int)(V("trade")==2?R.Iron:R.Stone)]>0 && risk<2)Add("shifts");
                if(V("shifts")>=2)
                {
                    Add("concessions");Set("days",0);Set("metals",V("metals")|V("trade"));Set("last",V("site"));
                    Minute(n,"Extraction licence",$"Claim #{V("site")} delivered two productive shifts.",2);
                }
                else if(days==1 || clerk==null || site==null)
                {
                    Set("days",0);Set("risk",Math.Min(3,risk+2));Set("shifts",0);
                    Minute(n,"Mining dispute","The concession closed before recording two productive shifts.",-2);
                }
                break;
            }
            case 312 when days>0:
            {
                var build=WorksTarget(n,V("site"));
                if(build?.Complete==true)
                {
                    Set("days",0);Add("contracts");Set("crews",0);
                    Minute(n,"Development completed",$"{build.Kind} #{build.Id} was handed over on time.",3);
                }
                else if(build==null || days==1)
                {
                    Set("days",0);Set("crews",0);Set("risk",1);
                    Minute(n,"Contract default","The site was lost or its completion date passed.",-3);
                }
                else Set("crews",Builders(build)>0?1:0);
                break;
            }
            case 313 when V("grid")>0:
                Set("risk",WorksLoads(n).Any()?Math.Min(5,risk+1):0);break;
            case 314:
                if(V("windows")>0)Add("windows",-1);
                if(V("lenses")>0)Add("lenses",-1);
                if(days==1)
                {
                    int count=V("pending");Add("stock",count);Add("panes",count);Set("pending",0);Add("risk");
                    Minute(n,"Glass cooled",$"{count} panes ready for glazing or optics.",1);
                }
                break;
            case 315:
                if(V("supply")>0)Add("supply",-1);
                if(days>0 && (days==1 || WorksTarget(n,V("site")) is not {Kind:B.Foundry}))
                {Set("days",0);Set("risk",1);Minute(n,"Steel default","The contract expired before delivery.",-3);}
                break;
            case 316:
                if(days==0){Set("cover",Math.Min(10,s.Read("cover",10)+1+V("rotation")));break;}
                if(site is {Kind:B.LumberCamp} && Terrain.NearDeposit(site.Position,DepositKind.Forest) && n.Production[(int)R.Wood]>0)Add("shifts");
                if(days==1)
                {
                    if(V("shifts")>0){Add("harvests");Minute(n,"Timber delivered",$"Camp #{V("site")} fulfilled a concession.",2);}
                    else{Set("risk",1);Minute(n,"Failed concession","No staffed delivery was recorded. Replant the cut.",-2);}
                }
                break;
            case 317:
                if(days==0){Set("risk",Math.Max(0,risk-1));break;}
                int pressure=Math.Min(12,risk+Math.Max(0,V("heat")-V("plan")));
                Set("risk",pressure);
                if(site==null || pressure>=10)
                {
                    Set("days",0);Set("plan",0);
                    Minute(n,"Emergency shutdown",site==null?"The extraction site ceased operating.":"Unsafe pressure interrupted the cycle.",-3);
                }
                else if(days==1){Set("plan",0);Add("cycles");Minute(n,"Geothermal cycle",$"Field #{site.Id} completed a heat cycle.",2);}
                break;
            case 318 when V("site")>0:
            {
                if(site==null || !WorksFactory(site)){Set("site",0);Set("shift",0);Set("shield",0);break;}
                int actual=site.Factory?.Batches??0;
                int batches=Math.Max(0,actual-V("start"));Set("start",actual);
                if(batches>0 && risk<8)
                {
                    int saved=V("protectedLine")==site.Id?Math.Min(V("shield"),batches):0;
                    if(saved>0){Add("shield",-saved);Add("savedWear",saved);}
                    Add("runs",batches);Set("risk",Math.Min(10,risk+Math.Min(20,batches)*(V("shift")==2?3:1)-saved));
                }
                if(V("risk")>=s.Read("limit",6) && WorksLocal(site,R.Tools,1))
                {
                    SpendNear(n.Id,R.Tools,1,BuildingEntrance(site));Set("risk",0);Add("serviced");
                    Minute(n,"Production line serviced",$"One local tool was used at {site.Kind} #{site.Id}.",1);
                }
                break;
            }
            case 319:
            {
                if(V("supply")>0)Add("supply",-1);
                if(days==0)break;
                var user=CollectiveSite(n,V("second"));
                if(site is {Kind:B.Foundry} && user is {Kind:B.Toolworks})
                {
                    if(V("stage")==1 && site.Factory?.Batches>V("start"))
                    {
                        Set("stage",2);Set("start",user.Factory?.Batches??0);
                        Minute(n,"Steel ready",$"The next batch at toolworks #{user.Id} will close the contract.",1);
                    }
                    else if(V("stage")==2 && user.Factory?.Batches>V("start"))
                    {
                        Set("stage",0);Set("days",0);Set("supply",5);Set("supplier",user.Id);Add("chains");
                        Minute(n,"Manufacturing chain fulfilled",$"Foundry #{site.Id} and toolworks #{user.Id} met the deadline.",3);break;
                    }
                }
                if(days==1 || WorksTarget(n,V("site"))==null || WorksTarget(n,V("second"))==null)
                {Set("risk",1);Set("stage",0);Set("days",0);Minute(n,"Manufacturing shortfall","The contracted output did not arrive in sequence.",-2);}
                break;
            }
            case 320 when V("hull")>0:
                Set("risk",!State.Vessels.TryGetValue(V("hull"),out var ship) || WorksBerth(n,ship)==null?1:0);break;
        }
        WorksPledges(n,null);
    }
}

public sealed partial class NationPolicy
{
    internal static void WorksEffects(SeatState s,Action<E,float> change)
    {
        int V(string k)=>s.Read(k);
        bool active=V("days")>0;
        if(V("bonusDays")>0)
        {
            if(s.Number==311){change(E.IronMining,.08f);change(E.Quarrying,.08f);}
            if(s.Number is 312 or 314 or 316 or 317 or 319 or 320)
                change(s.Number switch{312=>E.CivicBuilding,314=>E.Influence,316=>E.Timber,320=>E.Shipbuilding,_=>E.Repairs},.08f);
        }
        switch(s.Number)
        {
            case 311 when active && V("risk")<2:
                change(E.IronMining,V("trade")==2?.16f:-.07f);change(E.Quarrying,V("trade")==1?.16f:-.07f);break;
            case 312 when active && V("crews")>0:change(E.Construction,.12f);change(E.Industry,-.04f);break;
            case 313 when active:change(E.Industry,-.09f);break;
            case 314:
                if(V("windows")>0)change(E.Housebuilding,.17f);
                if(V("lenses")>0)change(E.Research,.12f);break;
            case 315 when V("supply")>0:change(E.Construction,.09f);change(E.Repairs,.13f);break;
            case 316:
                if(V("rotation")==1)change(E.Timber,-.06f);
                if(active){change(E.Timber,.14f);if(V("cut")==5)change(E.Construction,.07f);}
                if(s.Read("cover",10)<3)change(E.Happiness,-3);break;
            case 317 when active:change(E.Industry,.04f*V("heat"));break;
            case 318 when V("shift")>0 && V("risk")<8:change(E.Industry,V("shift")==2?.15f:.06f);break;
            case 319:
                if(V("supply")>0)change(E.Hauling,.15f);
                if(active && V("priority")==1){change(E.Hauling,.08f);change(E.Industry,-.04f);}break;
            case 320 when V("retired")>0:change(E.Shipbuilding,.02f*Math.Min(5,V("retired")));break;
        }
    }
}
