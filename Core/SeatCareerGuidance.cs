using SiteKind = Sovereign.Core.BuildingKind;

namespace Sovereign.Core;

public sealed partial class Simulation
{
    private bool CareerBuildable(Nation n,SiteKind kind) =>
        Rules.Buildings.TryGetValue(kind,out var rule) && BuildLock(n.Id,kind)==null &&
        (rule.Technology==null || n.Research.Completed.Contains(rule.Technology)) && n.CanAfford(rule.Cost);

    // A proposal is a preview only. The normal building, appointments,
    // research and voting rules still settle the order and its effects.
    public sealed record CareerOrder(int Nation,int Term,int Charter,string Action,string Terms,
        SiteKind? Building=null,Point Plot=default,string? Study=null,Portfolio? Office=null,
        int Pupil=0,int Incumbent=0,int Bill=0,int Worker=0,int Site=0);

    public CareerOrder? PlanCareerOrder(int nation)
    {
        if((uint)nation>=State.Nations.Count)return null;
        var n=State.Nations[nation];
        var s=n.Seat;
        int V(string key)=>s.Read(key);
        if(V("personalState")!=1 || n.Computer || n.Leader is not {} head ||
            head.Sequence!=V("personalTerm") || head.Citizen!=V("personalOwner") ||
            n.AbsorbedBy!=null || n.Exile!=null || n.SeatLostDay!=0 || n.Administration.Paused)return null;
        int term=head.Sequence,number=s.Number;
        bool busy=V("days")>0;
        if(number==685)
        {
            var cabinet=n.Ministry.Cabinet;
            bool full=cabinet.Count>=CabinetCapacity(n);
            for(int i=0;i<4;i++)
            {
                int id=V("pupil"+i);
                if(id==0 || V("rose"+i)!=0 || !State.Citizens.TryGetValue(id,out var pupil) ||
                    !AvailableMinister(n,pupil) || cabinet.Values.Any(x=>x.Citizen==id) ||
                    HealthTowns(n).Any(t=>t.Governor?.Citizen==id))continue;
                foreach(var p in Portfolios.Where(p=>cabinet.ContainsKey(p)==full)
                    .OrderByDescending(p=>MinistryScore(n,p,pupil)))
                {
                    int old=cabinet.GetValueOrDefault(p)?.Citizen??0;
                    string change=old==0?"Fill a vacant post.":
                        $"Replace {State.Citizens.GetValueOrDefault(old)?.PersonalName??"the current minister"} in this post.";
                    return new(nation,term,number,$"Appoint {pupil.PersonalName} · {SeatPersonalities.Label(p)}",
                        $"{change} Suitability {MinistryScore(n,p,pupil)}. The graduate must still serve at the next review.",
                        Office:p,Pupil:id,Incumbent:old);
                }
            }
            return null;
        }
        if(number==694 && busy && V("phases")==2 && s.Legislated<=V("law"))
        {
            foreach(var bill in SeatLaw.Book.Values.Where(b=>!s.Statutes.ContainsKey(b.Id)))
            {
                var vote=PredictAct(nation,bill.Id);
                if(vote.Block==null && vote.Replaces==0)
                    return new(nation,term,number,"Vote on "+bill.Name,
                        $"{vote.Gold} gold · {bill.Description} · {vote.Forecast}",Bill:bill.Id);
            }
            return null;
        }

        bool discovery=number switch
        {
            656=>V("path")==3,682=>busy && V("event")==3,695=>busy && V("chapter")==2,_=>false
        };
        bool opening=number switch
        {
            656=>V("path")==2,682=>busy && V("event")==2,695=>busy && V("chapter")==0,_=>false
        };
        if(!discovery && !opening && number is not (686 or 688 or 693))return null;
        var sites=ReviewSites(nation).Where(b=>b.Nation==nation && b.Health>0).ToArray();
        bool Exists(SiteKind kind)=>sites.Any(b=>b.Kind==kind);
        CareerOrder? Build(SiteKind kind)
        {
            if(Exists(kind) || !CareerBuildable(n,kind))return null;
            var rule=Rules.Buildings[kind];
            for(int i=0;i<120;i++)
            {
                var plot=n.Capital+Point.Polar(i*2.399963f,6+2*MathF.Sqrt(i));
                if(PlacementProblem(nation,kind,plot)!=null || !CanReachConstruction(nation,kind,plot))continue;
                return new(nation,term,number,"Build "+rule.Name,
                    $"{plot.DistanceTo(n.Capital):0.#} m from the capital. Request idle builders here. "+
                    (rule.Jobs>0?"Request one worker on opening. ":"")+
                    (HasLocalInventories?"Deliveries use local stores.":""),Building:kind,Plot:plot);
            }
            return null;
        }
        if(HasFood && (n.MealCoverage<.98f || FoodDays(nation,Math.Max(1,Population(nation)))<5))
            return Build(SiteKind.Farm);
        if(discovery)
        {
            if(n.Research.Paused || n.Research.Queue.Count>0)return null;
            foreach(var (key,tech) in Rules.Technologies.OrderBy(x=>x.Value.Work).ThenBy(x=>x.Key,StringComparer.Ordinal))
                if(!n.Research.Completed.Contains(key) && ResearchProblem(nation,key).Length==0)
                    return new(nation,term,number,"Queue "+tech.Name,
                        "Researchers must complete the discovery during this chapter.",Study:key);
            return !sites.Any(b=>TeachingTier(b)>0)?Build(SiteKind.CivicOffice)??Build(SiteKind.School):null;
        }
        if(opening)
        {
            if(sites.Any(b=>!b.Complete && (number==656 || b.Id>=V("base"))))return null;
            return Build(SiteKind.CivicOffice)??Build(SiteKind.Farm)??Build(SiteKind.LumberCamp)??
                   Build(SiteKind.Quarry)??Build(SiteKind.MeetingHouse);
        }
        if(number==688)
        {
            if(!busy)return null;
            if(HasFood && !sites.Any(b=>FoodWork(b) && b.Complete))return Build(SiteKind.Farm);
            return Build((SiteKind)V("kind"));
        }
        if(busy || V("charter")==0 || V("risk")!=0)return null;
        if(number==693)return !Exists(SiteKind.Farm)?Build(SiteKind.Farm):
            Build(SiteKind.MeetingHouse)??Build(SiteKind.Pasture)??Build(SiteKind.Farmhouse);
        // Show the exact person and destination before asking a player to
        // switch an automatic job to a manual one. Leave food crews alone.
        foreach(var site in sites)
        {
            int bit=site.Kind switch{SiteKind.Farm=>1,SiteKind.LumberCamp=>2,SiteKind.Quarry=>4,_=>0};
            if(bit==0 || (V("portfolio")&bit)!=0 || !SiteOpen(site) || Workers(site.Id)>0 ||
                site.BlockAutomaticCrew || StaffingLimit(site)==0)continue;
            foreach(var worker in ReviewRoster(nation))
            {
                if(worker.Nation!=nation || worker.Id==head.Citizen || worker.WorkOrder!=WorkerOrder.Automatic ||
                    worker.Cargo>0 || worker.PendingTasks is {Count:>0} || worker.Freight!=null ||
                    worker.Resupply!=null || worker.Supply!=null || worker.Reserved ||
                    worker.Activity is not (Activity.Idle or Activity.Working or Activity.GoingToWork))continue;
                var old=State.Buildings.GetValueOrDefault(worker.Workplace);
                if(old!=null && (old.Kind!=SiteKind.Marketplace || Workers(old.Id)<=Math.Max(2,old.MinimumWorkers)))continue;
                if(AssignWorkplace(nation,[worker.Id],site.Id,preview:true).Accepted!=1)continue;
                return new(nation,term,number,$"Assign {worker.PersonalName} to {Rules.Buildings[site.Kind].Name} #{site.Id}",
                    (old==null?"Leave automatic work.":$"Leave market #{old.Id}.")+
                    " This is a manual job. Return the worker to automatic work after testing.",
                    Worker:worker.Id,Site:site.Id);
            }
        }
        return Build(SiteKind.Farm)??Build(SiteKind.LumberCamp)??Build(SiteKind.Quarry);
    }

    public string? ConfirmCareerOrder(CareerOrder order)
    {
        int nation=order.Nation;
        if(PlanCareerOrder(nation)!=order)return "The proposed order has changed. Review the current conditions.";
        if(order.Study!=null)return QueueTechnology(nation,order.Study);
        if(order.Office is {} post)return AssignMinister(nation,post,order.Pupil);
        if(order.Worker>0)
        {
            var report=AssignWorkplace(nation,[order.Worker],order.Site);
            return report.Accepted==1?null:report.Summary;
        }
        if(order.Bill>0)return RatifyAct(nation,order.Bill,false);
        if(order.Building is not {} kind)return "Choose a career order.";
        int id=State.NextId;
        if(!Place(nation,kind,order.Plot,out string reason))return reason;
        int jobs=Rules.Buildings[kind].Jobs;
        State.Buildings[id].OnCompletion=new OpeningCrew(Math.Min(1,jobs),jobs){StaffSite=true};
        DispatchIdleBuilders(State.Nations[nation],id);
        return null;
    }
}
