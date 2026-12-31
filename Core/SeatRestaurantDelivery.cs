using R=Sovereign.Core.Resource;
using K=Sovereign.Core.FoodKind;

namespace Sovereign.Core;

public sealed partial class Simulation
{
    // Industrial workshop runs have no stop plan. A kitchen request combines
    // one normal civilian stop with an ingredient filter. Recheck the site,
    // specific lots and national reserve when the worker actually loads.
    private float? RestaurantFreightDemand(Building from,Building to,FreightOrder order,WorkshopRun run)
    {
        if(!order.FinishTrip||order.Stops is not {Length:1}||run.Ingredient is not {} kind)return null;
        if(!HasFood||!HasLocalInventories||order.Material!=R.Food||!Enum.IsDefined(kind)||!FoodCatalog.Get(kind).Edible||
            from.Nation!=to.Nation||!SiteOpen(from)||!SiteOpen(to))return 0;
        var owner=State.Nations[to.Nation];var seat=owner.Seat;
        if(seat.Number!=441||!State.Citizens.TryGetValue(seat.Read("porter"),out var worker)||worker.Freight!=order||
            RestaurantVenue(owner,seat.Read("supplyRoom")) is not {} venue||!KitchenAccess(owner,venue,to)||
            KitchenPantry(owner,seat.Read("supplyRoom"),venue)!=to.Id)return 0;
        float floor=Math.Max(LockedReserve(owner.Id),Rules.Meal*Population(owner.Id)*seat.Read("keep",3));
        float free=owner.Amount(R.Food)-floor;
        float quantity=Math.Min(FoodStock(owner.Id,from.Id,kind),FreightDemand(from,to,R.Food,order.Reserve,order.Target));
        return Math.Max(0,Math.Min(seat.Read("load"),Math.Min(quantity,free)));
    }
    private sealed partial class DiningRoom
    {
        private void Supply()
        {
            if(!sim.HasLocalInventories||!sim.HasFood)return;
            var current=sim.State.Citizens.GetValueOrDefault(V("porter"));
            if(current?.Nation==n.Id&&current.Freight is {FinishTrip:true,Workshop.Ingredient:{} item} trip)
            {
                b.Describe(b.Title,b.Briefing+$"\n{current.PersonalName} · {item} #{trip.Origin} → #{trip.Destination} · "+
                    (trip.Loaded?$"{current.Cargo:0.#} on the way":"heading to collect"));
                return;
            }
            if(pantry<=0||site==null)return;
            var target=sim.State.Buildings[pantry];
            var person=sim.Trials(n).FirstOrDefault(c=>!InBrigade(c.Id)&&c.Id!=n.Leader?.Citizen&&c.Id!=V("diner")&&
                c.WorkOrder==WorkerOrder.Automatic&&c.Workplace==0&&c.Activity==Activity.Idle&&!c.Moving&&
                c.Cargo<=0&&c.Freight==null&&c.Supply==null&&c.Resupply==null&&c.PausedDelivery==null&&
                c.PendingTasks is not {Count:>0}&&!c.PausedWorkQueue&&c.Migration==null&&c.Court==null&&c.AgentMission==0&&
                c.IslandCamp==0&&c.RescuedFrom==0&&c.Happiness>=45&&c.Hunger<20&&c.StrikeUntilDay<=Day&&
                sim.CanOrder(c,n.Id)&&sim.SameShore(c.Position,target.Position));
            var sources=sim.ReviewSites(n.Id).Where(x=>x.Id!=pantry&&x.Nation==n.Id&&sim.SiteOpen(x)&&
                sim.DepotCapacity(x,R.Food)>0&&sim.LocalStock(x,R.Food)>2&&sim.SameShore(target.Position,x.Position)&&
                sim.InstitutionSite(n,x.Id)!=null).Take(16).ToArray();
            int featured=V("feature"+slot)-1;
            var course=featured>=12?Special(featured):Dishes[featured<0?season:featured];
            int limit=Office(Portfolio.Logistics)?6:4;
            var offered=new HashSet<K>();
            void Request(K kind)
            {
                if(!offered.Add(kind))return;
                var source=sources.Where(x=>sim.FoodStock(n.Id,x.Id,kind)>=1).MinBy(x=>x.Position.DistanceTo(target.Position));
                float free=source==null?0:Math.Min(sim.FoodStock(n.Id,source.Id,kind),sim.FreightDemand(source,target,R.Food,2,sim.LocalStock(target,R.Food)+limit));
                int qty=(int)Math.Max(0,Math.Floor(Math.Min(free,n.Amount(R.Food)-reserve)));
                Act("supply-"+kind,"Bring "+kind+" to #"+pantry,
                    $"{person?.PersonalName??"A free carrier"} · {qty} {kind} from #{source?.Id??0}. One trip, retaining two food at origin. Supply arrives only on delivery.",0,
                    Stock(kind).Amount<1?23:0,source==null?"Need matching stock in another depot on the same shore.":
                    person==null?"Need a free civilian without a standing or queued order.":qty==0?"Protect civilian reserves and clear delivery space.":null,()=>{
                        var stop=new FreightStop(source!.Id,pantry,R.Food,2,sim.LocalStock(target,R.Food)+qty);
                        if(sim.BeginDelivery(person!,stop,false)!=1)return "No open route. No stock was removed.";
                        person!.Freight!.Workshop=new(kind);
                        Set("porter",person.Id);Set("load",qty);Set("supplyRoom",slot);Add("shipments");
                        return person.PersonalName+" will collect "+kind+" for #"+pantry+".";
                    });
            }
            Request(course.Main);if(course.Side is {} side)Request(side);
            Request(Dishes[season].Main);Request(K.Nuts);
        }
    }
}
