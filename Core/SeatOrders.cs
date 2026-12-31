namespace Sovereign.Core;

public enum StandingKind { Grant, StudyDelivery, FieldSupply, Fellowship }
public sealed record GrantItem(Resource Material,float Quantity);
public sealed record FieldTerms(string Name,int Limit,float Food,int Depot,int Backup,bool Carts,float Gold);
public sealed record SeatStandingOrder(StandingKind Kind,int Charter,int Term,int Requested,string Project,int Company,
    GrantItem[] Bill,FieldTerms? Terms,bool Approved,int Campus=0)
{
    public int Expiry=>Requested+14;
    public void Validate(int day)
    {
        bool field=Kind==StandingKind.FieldSupply;
        if(!Enum.IsDefined(Kind)||Charter is <1 or >765||Term<1||Requested<1||Requested>day||Requested>int.MaxValue-14||
            Bill==null||Bill.Length>Nation.ResourceCount||Bill.Any(p=>p==null||!Enum.IsDefined(p.Material)||
                !float.IsFinite(p.Quantity)||p.Quantity is <0 or >1000000)||Bill.Select(p=>p.Material).Distinct().Count()!=Bill.Length||
            (Kind is not (StandingKind.Grant or StandingKind.Fellowship)&&Bill.Length!=0)||
            (Kind==StandingKind.Fellowship?Campus<=0:Campus!=0)||Project==null||Project.Length>256||
            (field?(Project.Length!=0||Company<=0||Terms==null||Terms.Name is not {Length:>0 and <=512}||
                !float.IsFinite(Terms.Food)||Terms.Food<0||!float.IsFinite(Terms.Gold)||Terms.Gold<0||
                Terms.Limit<0||Terms.Depot<0||Terms.Backup<0):(Project.Length==0||Company!=0||Terms!=null)))
            throw new InvalidDataException("Invalid government standing order.");
    }
}
public sealed record StandingReport(string Title,string Detail,string? Hold,int Site=0,int Worker=0,int Destination=0);

public sealed partial class Simulation
{
    private static FieldTerms QuoteCompany(Company c)=>new(c.Name,c.CarrierLimit,c.CivilianFoodReserve,
        c.PreferredFoodDepot,c.BackupFoodDepot,c.HireCarts,c.ReserveTreasury);

    private GrantItem[] GrantCost(int nation,string project)=>StudyCost(nation,project).OrderBy(p=>p.Key)
        .Select(p=>new GrantItem(p.Key,p.Value)).ToArray();

    public IEnumerable<(WorksOrder Work,Building Site)> FellowshipSites(int nation)
    {
        if(!HasAges)yield break;
        var n=State.Nations[nation];
        foreach(var work in Works)
            if(FieldGrants.Contains(work.Study)&&n.Research.Completed.Contains(work.Study))
                foreach(var site in ReviewSites(nation))
                    if(site.Nation==nation&&site.Kind==work.Site&&site.Health>0&&site.Design!=null)
                        yield return (work,site);
    }

    private SeatStandingOrder? NewStanding(Nation n,StandingKind kind,string project,int company,int campus)
    {
        if(n.Computer||n.Leader==null||!Enum.IsDefined(kind))return null;
        if(kind==StandingKind.Fellowship)
        {
            var grant=FellowshipSites(n.Id).FirstOrDefault(g=>g.Work.Study==project&&g.Site.Id==campus);
            if(grant.Work==null)return null;
            return new(kind,n.Seat.Number,n.Leader.Sequence,Day,project,0,
                grant.Work.Price.OrderBy(p=>p.Key).Select(p=>new GrantItem(p.Key,p.Value)).ToArray(),null,false,campus);
        }
        FieldTerms? terms=null;
        if(kind==StandingKind.FieldSupply)
        {
            if(!HasLocalInventories||!State.Companies.TryGetValue(company,out var force)||force.Archived||
                force.Nation!=n.Id||force.AutoResupply||force.Name.Length is 0 or >512)return null;
            terms=QuoteCompany(force);project="";
        }
        else
        {
            if(string.IsNullOrEmpty(project)||!Rules.Technologies.ContainsKey(project)||n.Research.Completed.Contains(project)||
                n.Research.Funded.Contains(project))return null;
            if(kind==StandingKind.StudyDelivery)
            {
                if(!HasLocalInventories||n.Research.Queue.FirstOrDefault()!=project)return null;
            }
            else if(n.Research.Queue.Contains(project)||HasAges&&!Eligible(n.Id,AgeBook.Current.ById[project]))return null;
            company=0;
        }
        return new(kind,n.Seat.Number,n.Leader.Sequence,Day,project,company,
            kind==StandingKind.Grant?GrantCost(n.Id,project):[],terms,false);
    }

    public string? ScheduleStanding(int nation,StandingKind kind,string project="",int company=0,int campus=0)
    {
        var n=State.Nations[nation];
        if(n.Seat.Orders?.Standing?.Any(j=>j.Kind==kind)==true)return "Finish or remove the existing proposal first.";
        if(NewStanding(n,kind,project,company,campus) is not {} proposal)return "Review the target or wait for a leader before scheduling.";
        var settings=n.Seat.Orders??=new();
        (settings.Standing??=[]).Add(proposal);
        return null;
    }

    public string? ConfirmStanding(int nation,SeatStandingOrder job,bool approve)
    {
        var n=State.Nations[nation];
        var jobs=n.Seat.Orders?.Standing;
        int index=jobs?.IndexOf(job)??-1;
        if(jobs==null||index<0)return "Proposal no longer pending.";
        if(!approve){jobs[index]=job with {Approved=false};return null;}
        if(Day>=job.Expiry||NewStanding(n,job.Kind,job.Project,job.Company,job.Campus) is not {} fresh||fresh.Charter!=job.Charter)
            return "Target unavailable. Remove the proposal and review current options.";
        if(fresh.Terms!=job.Terms||!fresh.Bill.SequenceEqual(job.Bill))
            return "Terms changed. Remove the old request and schedule a new quote.";
        jobs[index]=job with {Approved=true,Term=fresh.Term};
        return null;
    }

    public void RemoveStanding(int nation,SeatStandingOrder job)
    {
        var n=State.Nations[nation];
        if(n.Seat.Orders?.Standing is not {} jobs||!jobs.Remove(job))return;
        if(jobs.Count==0)n.Seat.Orders.Standing=null;
    }

    private void CancelStandingOrders(Nation n)
    {
        if(n.Seat.Orders?.Standing is not {} jobs)return;
        n.Seat.Orders.Standing=null;
        Minute(n,"Government proposals",$"{jobs.Count} pending proposals cancelled with the previous charter.");
    }

    public static string GrantBill(IEnumerable<GrantItem> bill)=>string.Join(" · ",bill.Select(p=>$"{p.Quantity:0.##} {p.Material}"));

    private string? ClosedStanding(Nation n,SeatStandingOrder job)
    {
        if(job.Charter!=n.Seat.Number||n.Computer)return "The charter or national control changed.";
        if(job.Kind==StandingKind.FieldSupply)
        {
            if(!HasLocalInventories||!State.Companies.TryGetValue(job.Company,out var c)||c.Nation!=n.Id||c.Archived)
                return "Company no longer in service.";
            return c.AutoResupply?"Company supply is already active.":null;
        }
        if(job.Kind==StandingKind.Fellowship)
        {
            if(!HasAges||!State.Buildings.TryGetValue(job.Campus,out var campus)||campus.Nation!=n.Id||campus.Health<=0||
                !FieldGrants.Contains(job.Project)||!n.Research.Completed.Contains(job.Project))
                return "The programme or its site is unavailable.";
            if(campus.Design?.Order==job.Project)return "This grant is already commissioned.";
            return null;
        }
        if(!Rules.Technologies.ContainsKey(job.Project))return "The study is unavailable.";
        if(n.Research.Completed.Contains(job.Project)||n.Research.Funded.Contains(job.Project))return "The study has already been funded.";
        if(job.Kind==StandingKind.StudyDelivery&&n.Research.Queue.FirstOrDefault()!=job.Project)
            return "The research queue changed. Review the current head of the queue.";
        if(job.Kind==StandingKind.Grant&&n.Research.Queue.Contains(job.Project))
            return "The study was queued independently. The ordinary research budget applies.";
        return null;
    }

    public StandingReport ReviewStanding(int nation,SeatStandingOrder job)=>AssessStanding(State.Nations[nation],job,false);

    private StandingReport AssessStanding(Nation n,SeatStandingOrder job,bool execute)
    {
        int owner=n.Id;
        var orders=n.Seat.Orders!;
        bool field=job.Kind==StandingKind.FieldSupply;
        string title=job.Kind switch{StandingKind.Grant=>"Study funding",StandingKind.Fellowship=>"Research grant",StandingKind.StudyDelivery=>"Research freight",_=>"Company supply"};
        string label=field?job.Terms!.Name:Rules.Technologies.GetValueOrDefault(job.Project)?.Name??job.Project;
        string detail=job.Kind switch
        {
            StandingKind.Fellowship=>$"Start a district grant at #{job.Campus}. The field is determined on completion. "+GrantBill(job.Bill),
            StandingKind.Grant=>"Fund once when the research queue is empty. "+GrantBill(job.Bill),
            StandingKind.StudyDelivery=>"Send at most one free carrier per dawn for this queued study. Research still uses the ordinary budget.",
            _=>$"Activate automatic supply below two days of rations. Up to {job.Terms!.Limit} carriers · leave {job.Terms.Food:0.#} food at depots · "+
                (job.Terms.Carts?$"carts permitted above {job.Terms.Gold:0.#} gold.":"no cart hire.")
        };
        StandingReport Result(string? hold,int site=0,int worker=0,int destination=0)=>
            new(title+" · "+label,detail,hold,site,worker,destination);
        if(ClosedStanding(n,job) is {} closed)return Result(closed);
        if(Day>job.Expiry)return Result("Expired. Request a new quote.");
        if(n.Leader?.Sequence!=job.Term)return Result("New term. Review the proposal with the new leader.");
        if(!job.Approved)return Result("Approve the proposal or remove it.");
        if(n.SeatLostDay!=0||n.Exile!=null)return Result("Restore the seat of government.");
        if(n.MissedPay is {Count:>0}||n.MealCoverage<.95f)return Result("Restore pay and at least 95% meal coverage.");
        if(orders.SuspendInWar&&State.Wars.Values.Any(w=>w.Ended==null&&(w.Attackers.Contains(owner)||w.Defenders.Contains(owner))))
            return Result("Wartime hold. Review the war setting or wait for peace.");
        if(!field)
        {
            if(n.Research.Paused)return Result("Resume research in the study panel.");
            if(HasAges&&Availability(owner,job.Project).Problem is {} problem)return Result(problem);
            if(n.Knowledge?.Commissioned==true)return Result("Complete the active Age project first.");
        }
        if(job.Kind is StandingKind.Grant or StandingKind.Fellowship)
        {
            if(job.Kind==StandingKind.Grant&&(n.Research.Queue.Count>0||n.Knowledge?.Plan.Count>0))return Result("Finish the existing research queue and plan first.");
            var grant=job.Kind==StandingKind.Fellowship?Works.FirstOrDefault(w=>w.Study==job.Project):null;
            if(job.Kind==StandingKind.Fellowship&&grant==null)return Result("Grant is unavailable.");
            var bill=grant==null?GrantCost(owner,job.Project):
                grant.Price.OrderBy(p=>p.Key).Select(p=>new GrantItem(p.Key,p.Value)).ToArray();
            if(!bill.SequenceEqual(job.Bill))return Result("Grant cost changed. Replace the proposal to update the quote.");
            foreach(var item in bill)
            {
                if(item.Quantity<=0)continue;
                if(item.Material==Resource.Gold)
                {
                    if(item.Quantity>orders.Ceiling)return Result("Raise the decision fee limit or choose a cheaper study.");
                    if(n.Treasury-item.Quantity<OrderedReserve(n))return Result($"Protecting {OrderedReserve(n):N0} treasury gold. Raise funds or review the reserve.");
                }
                else
                {
                    float floor=orders.MaterialReserve;
                    if(item.Material==Resource.Food)floor=Math.Max(floor,Math.Max(LockedReserve(owner),4*Rules.Meal*Population(owner)));
                    if(n.Amount(item.Material)-item.Quantity<floor)return Result($"Stock {item.Quantity+floor:0.##} {item.Material} including reserves.");
                }
            }
            if(grant!=null)
            {
                var site=State.Buildings[job.Campus];
                if(site.Design?.Paused==true||!OnDuty(site))return Result("Reopen and staff the host site.",site.Id);
                if(grant.Electricity&&!Connected(site))return Result("Connect this site to power.",site.Id);
                if(WorksProblem(owner,site,grant) is {} blocker)return Result(blocker,site.Id);
                if(ReviewSites(owner).Any(b=>b.Nation==owner&&b.Design is {Order.Length:>0} design&&FieldGrants.Contains(design.Order)))
                    return Result("Finish the other commissioned research grant.",site.Id);
                if(execute)
                {
                    if(OrderWorks(owner,site,grant) is {} problem)return Result(problem,site.Id);
                    Minute(n,title,$"{label} commissioned at #{site.Id} for {grant.Days} staffed shifts. "+GrantBill(bill));
                }
                return Result(null,site.Id);
            }
            string issue=ResearchProblem(owner,job.Project,null,out var where);
            if(issue.Length>0)return Result(issue==UnfundedResearch?ResearchStatus(owner,job.Project):issue);
            if(ResearchOutput(owner,ResearchStaff(owner,Rules.Technologies[job.Project].Facility))<=0)
                return Result("Restore teaching output before funding this study.");
            if(execute)
            {
                if(QueueTechnology(owner,job.Project) is {} error)return Result(error);
                CommitResearch(n,job.Project,where);
                Minute(n,title,label+" entered the programme. Paid once · "+GrantBill(bill));
            }
            return Result(null);
        }
        if(n.Administration.Paused)return Result("Resume the administration before assigning a carrier.");
        if(field&&!n.Administration.Supply)return Result("Enable company supply in administration.");
        ProjectLoad? load=null;
        Company? force=null;
        int depot=0;
        if(field)
        {
            force=State.Companies[job.Company];
            if(QuoteCompany(force)!=job.Terms)return Result("Company settings changed. Replace this proposal.");
            if(force.CarrierLimit<1)return Result("Set a positive carrier limit and request a new quote.");
            if(force.HireCarts&&force.ReserveTreasury<OrderedReserve(n))return Result("Raise the company's treasury reserve or disable cart hire, then replace the proposal.");
            var front=FieldMembers(force).MinBy(FieldDays);
            if(front==null)return Result("Wait for a serving soldier on land.");
            if(FieldDays(front)>=2)return Result("Monitoring rations. Supply starts below two days.");
            var source=ReviewSites(owner).Where(x=>x.Nation==owner&&DepotCapacity(x,Resource.Food)>0&&
                RationStock(x,force.CivilianFoodReserve)>=Rules.Meal)
                .OrderByDescending(x=>x.Id==force.PreferredFoodDepot).ThenByDescending(x=>x.Id==force.BackupFoodDepot)
                .ThenBy(x=>x.Position.DistanceTo(front.Position)).ThenBy(x=>x.Id).FirstOrDefault();
            if(source==null)return Result("Stock a food depot above the company's civilian reserve.");
            depot=source.Id;
            var route=ReviewSupplyRoute(owner,force.Id,depot);
            if(route==null||route.Problem!=null||route.Exposed)
                return Result(route?.Problem??"Secure the route or choose a safer preferred depot.",depot);
        }
        else
        {
            if(ReviewRoster(owner).Any(c=>c.Nation==owner&&c.Health>0&&c.Freight?.ResearchProject==job.Project))
                return Result("A research load is already travelling. Wait for delivery.");
            if(NextResearchLoad(owner) is not {} shipment)
            {
                string issue=ResearchStatus(owner,job.Project);
                return Result(issue.Length==0?"Supplies are ready or already arriving. Wait for the scholars.":
                    issue+". Check surplus, storage, open roads and construction reservations.");
            }
            load=shipment;depot=shipment.Origin;
            detail+=$" Next · {load.Quantity:0.##} {load.Material} from #{depot} to #{load.Destination}.";
        }
        var sourceBuilding=State.Buildings[depot];
        int free=n.Administration.FreeWorkers+n.Administration.DedicatedBuilders;
        var workers=AvailableHousingBuilders(owner,0).Where(p=>p.Court==null&&p.Migration==null&&p.Supply==null&&
            p.PausedDelivery==null&&p.AgentMission==0&&p.StrikeUntilDay<=Day&&p.Id!=n.Leader?.Citizen)
            .OrderBy(p=>p.Position.DistanceTo(sourceBuilding.Position)).ThenBy(p=>p.Id).ToArray();
        if(workers.Length<=free)return Result($"Release an idle automatic worker above the {free} reserved for labour and building.",depot);
        var worker=workers.Take(4).FirstOrDefault(p=>TravelRoute(p.Position,field?Entrance(sourceBuilding,p.Id):BuildingEntrance(sourceBuilding),owner).Count>0);
        if(worker==null)return Result("The nearest available carriers cannot reach this depot. Check gates and roads.",depot);
        if(execute)
        {
            if(force!=null)
            {
                if(AssignCompanySupply(owner,[worker.Id],depot,force.Id,true)!=1)return Result("Carrier no longer free. Review dispatch.",depot);
                SetAutomaticSupply(force,true);
                Minute(n,title,$"{worker.PersonalName} assigned from depot #{depot} to {force.Name}. Automatic supply started.");
            }
            else
            {
                if(!SendResearchLoad(owner,worker.Id,load!))return Result("Freight changed. Review the queue and source.",depot);
                worker.Freight!.ReturnToAutomation=true;
                Minute(n,title,$"{worker.PersonalName} dispatched from #{depot} to #{load!.Destination} for {label}.");
            }
        }
        return Result(null,depot,worker.Id,load?.Destination??0);
    }

    private void ReviewStandingOrders(Nation n)
    {
        if(n.Seat.Orders?.Standing is not {Count:>0} jobs)return;
        for(int i=0;i<jobs.Count;)
        {
            var job=jobs[i];
            string? end=ClosedStanding(n,job);
            if(end==null&&job.Approved&&job.Term!=n.Leader?.Sequence)jobs[i]=job=job with {Approved=false};
            if(end==null&&job.Approved&&Day>job.Requested&&Day<=job.Expiry&&AssessStanding(n,job,true).Hold==null&&job.Kind!=StandingKind.StudyDelivery)
            {
                jobs.RemoveAt(i);
                continue;
            }
            if(end==null&&Day<job.Expiry){i++;continue;}
            jobs.RemoveAt(i);
            Minute(n,"Government proposal closed",job.Kind+" · "+(end??"The fourteen-day authorisation expired."));
        }
        if(jobs.Count==0)n.Seat.Orders.Standing=null;
    }
}
