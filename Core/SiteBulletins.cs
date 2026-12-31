namespace Sovereign.Core;

public sealed partial class Simulation
{
    public bool MayHaveSiteActions(Building b)
    {
        if(b.Nation!=0 || b.Health<=0 || !b.Complete || b.Improvement!=null)return false;
        var s=State.Nations[0].Seat;
        return b.Health<MaxStructureHealth(b)-.01f || LevelOf(b,1)!=null ||
            b.Design is {Protected:false} d && d.Installed<CurrentAge(0) ||
            s.Project==null && SeatFacilities.All.TryGetValue(s.Number,out var plan) &&
            (b.Kind==plan.Host || b.Kind==BuildingKind.TownHall) || HasFood && KitchenSite(b);
    }

    // Reuse the actual construction checks, including the radius of nearby stock.
    // Presence in this list does not reserve materials or authorise a purchase.
    public void SiteBulletins(int id,List<Bulletin> output)
    {
        if(!State.Buildings.TryGetValue(id,out var b) || !MayHaveSiteActions(b))return;
        string place=$"{Rules.Buildings[b.Kind].Name} #{id}";
        void Project(BulletinRoute route,string name,string gain,Dictionary<Resource,float> cost)
        {
            string price=string.Join(" · ",cost.Select(p=>$"{p.Value:0.#} {p.Key}"));
            output.Add(new(BulletinGroup.Buildings,route,name,
                place+"   ·   "+gain+(price.Length==0?"":"\n"+price),id));
        }
        float integrity=b.Health/MaxStructureHealth(b);
        if(integrity<.5f)
            output.Add(new(BulletinGroup.Emergency,BulletinRoute.Site,"Major damage",$"{place} · {integrity:P0} integrity",id,Urgent:true));
        if(integrity<1 && ImprovementProblem(0,b,ImprovementKind.Repair)==null)
            Project(BulletinRoute.Site,"Repair",$"Restore integrity from {integrity:P0}",ProjectCost(b,ImprovementKind.Repair));
        var s=State.Nations[0].Seat;
        if(s.Project==null && SeatFacilities.All.TryGetValue(s.Number,out var plan) &&
            (b.Kind==plan.Host || b.Kind==BuildingKind.TownHall) && SeatProjectProblem(0,id)==null)
        {
            bool dedicated=b.Kind==plan.Host;
            Project(BulletinRoute.Rooms,plan.Name,$"{FoodCatalog.Label(plan.Effect)} +{(dedicated?3:1)}% base when active",
                plan.Materials(dedicated));
        }
        if(LevelOf(b,1) is {} next && ImprovementProblem(0,b,ImprovementKind.Upgrade)==null)
        {
            var old=LevelOf(b);
            int beds=next.Beds-(old?.Beds??0), storage=next.Storage-(old?.Storage??0);
            float speed=next.RoadBonus-(old?.RoadBonus??Rules.Buildings[b.Kind].SpeedBonus);
            var change=new List<string>();
            if(beds>0)change.Add($"+{beds} beds");
            if(storage>0)change.Add($"+{storage} storage");
            if(speed>0)change.Add($"+{speed*100:0.#} percentage points of road speed");
            if(next.Maintenance>0)change.Add($"{next.Maintenance:0.##} upkeep");
            change.Add($"{next.Seconds:0.#}s work");
            Project(BulletinRoute.Site,"Upgrade to "+next.Name,string.Join(" · ",change),ProjectCost(b,ImprovementKind.Upgrade));
        }
        if(b.Design is {} design && design.Installed<CurrentAge(0) && ImprovementProblem(0,b,ImprovementKind.Renovate)==null)
            Project(BulletinRoute.Design,"Renovate",$"Adopt {AgeBook.Name(CurrentAge(0))} construction",
                ProjectCost(b,ImprovementKind.Renovate));
        if(!HasFood || !KitchenSite(b))return;
        foreach(var (f,rule) in FoodWorks.Facilities)
        {
            if(f==FoodFacility.Hearth || !HasAges && rule.Age>10 || !FoodUnlocked(0,f) || AdditionProblem(0,b,f)!=null)continue;
            bool storage=f is FoodFacility.Cache or FoodFacility.Jars or FoodFacility.Cellar or FoodFacility.Granary or FoodFacility.ColdStore or FoodFacility.Freezer;
            Project(storage?BulletinRoute.Storage:BulletinRoute.Processing,rule.Name,rule.Use,rule.Cost());
        }
    }
}
