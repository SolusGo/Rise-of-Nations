namespace Sovereign.Core;

// A quote reserves neither materials nor workers. The construction command
// rechecks the actual site and debits local inventory on the processing dawn.
public sealed record SeatWorksOrder(int Charter,int Host,BuildingKind Kind,int Term,int Requested,
    int Wood,int Stone,int Gold,bool Approved)
{
    public int Expiry=>Requested+14;
    internal void Validate(int day,int number)
    {
        if(Charter!=number || Host<=0 || Term<=0 || Requested<1 || Requested>day ||
           !SeatFacilities.All.TryGetValue(Charter,out var plan) || Kind!=plan.Host && Kind!=BuildingKind.TownHall)
            throw new InvalidDataException("Invalid national building order.");
        var price=plan.Materials(Kind==plan.Host);
        if(Wood!=price[Resource.Wood] || Stone!=price[Resource.Stone] || Gold!=price[Resource.Gold])
            throw new InvalidDataException("Invalid national building quote.");
    }
}

public sealed partial class Simulation
{
    public string? ScheduleRooms(int nation,int host)
    {
        var n=State.Nations[nation];var s=n.Seat;
        if(s.WorksOrder!=null || s.Project!=null)return "Cancel the existing order or release the current rooms first.";
        if(n.Computer || n.Leader==null || !SeatFacilities.All.TryGetValue(s.Number,out var plan))return "A serving player government is required.";
        if(!State.Buildings.TryGetValue(host,out var site) || site.Nation!=nation || site.Health<=0 ||
            site.Kind!=BuildingKind.TownHall && site.Kind!=plan.Host)return "Choose a suitable national workplace.";
        var cost=plan.Materials(site.Kind==plan.Host);
        s.WorksOrder=new(s.Number,host,site.Kind,n.Leader.Sequence,Day,(int)cost[Resource.Wood],
            (int)cost[Resource.Stone],(int)cost[Resource.Gold],false);
        return null;
    }

    public string? ApproveRooms(int nation,bool approved)
    {
        var n=State.Nations[nation];
        if(n.Seat.WorksOrder is not {} job)return "The order is no longer pending.";
        if(!approved){n.Seat.WorksOrder=job with {Approved=false};return null;}
        if(n.Computer || n.Leader==null || Day>=job.Expiry || !State.Buildings.TryGetValue(job.Host,out var site) ||
            site.Nation!=nation || site.Kind!=job.Kind || site.Health<=0)return "This order cannot be approved.";
        n.Seat.WorksOrder=job with {Term=n.Leader.Sequence,Approved=true};
        return null;
    }

    public void CancelRooms(int nation)=>State.Nations[nation].Seat.WorksOrder=null;

    public string? RoomHold(int nation)
    {
        var n=State.Nations[nation];var s=n.Seat;
        if(s.WorksOrder is not {} job)return "No order.";
        if(job.Charter!=s.Number || n.Computer || Day>job.Expiry)return "The order has expired.";
        if(!State.Buildings.TryGetValue(job.Host,out var host) || host.Health<=0 || host.Nation!=nation || host.Kind!=job.Kind)
            return "Site lost or replaced.";
        if(n.Leader?.Sequence!=job.Term)return "Leadership changed. Review the order again.";
        if(!job.Approved)return "Awaiting your approval.";
        if(!host.Complete)return "Awaiting completion of the host.";
        if(n.MissedPay is {Count:>0} || n.SeatLostDay!=0 || n.Exile!=null || n.MealCoverage<.95f)
            return "Paused during shortages, wage arrears or loss of government.";
        if(n.Treasury-job.Gold<s.Reserve)return $"Protecting {s.Reserve} treasury gold.";
        if(s.Orders is {} orders)
        {
            if(job.Gold>orders.Ceiling)return "Above the automation price ceiling.";
            if(orders.SuspendInWar && State.Wars.Values.Any(w=>w.Ended==null &&
                (w.Attackers.Contains(nation)||w.Defenders.Contains(nation))))return "Wartime hold.";
        }
        return SeatProjectProblem(nation,job.Host);
    }

    private void ReviewRoomOrder(Nation n,SeatWorksOrder job)
    {
        var s=n.Seat;
        bool valid=job.Charter==s.Number && !n.Computer && Day<=job.Expiry &&
            State.Buildings.TryGetValue(job.Host,out var host) && host.Health>0 && host.Nation==n.Id && host.Kind==job.Kind;
        if(valid)
        {
            if(n.Leader?.Sequence!=job.Term && job.Approved)s.WorksOrder=job with {Approved=false};
            // Allow an approval on day 14 its final processing dawn before closing the quote.
            if(job.Approved && Day>job.Requested && RoomHold(n.Id)==null)
                CommissionSeatProject(n.Id,job.Host);
            if(s.WorksOrder==null || Day<job.Expiry)return;
        }
        s.WorksOrder=null;
        Minute(n,"Institutional order closed",$"Order for site #{job.Host} expired or lost its host. No payment was taken.");
    }
}
