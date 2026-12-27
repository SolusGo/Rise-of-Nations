using Sovereign.Core;

internal static partial class AgesChecks
{
    // Structural reachability with no ore seam, coast, allies or external
    // diffusion. Independent of the simulation tests for real travel and pay.
    private static void ResourceClosure(Simulation w,int first,int last)
    {
        var book=AgeBook.Current;
        var rules=w.Rules;
        var learned=w.State.Nations[0].Research.Completed.ToHashSet();
        var sites=w.State.Buildings.Values.Where(b=>b.Nation==0&&b.Complete).Select(b=>b.Kind).ToHashSet();
        var stock=Enum.GetValues<Resource>().Where(x=>w.State.Nations[0].Amount(x)>0).ToHashSet();
        bool Have(Dictionary<Resource,float> prices)=>prices.All(p=>p.Value<=0||stock.Contains(p.Key));
        bool work=w.State.Citizens.Values.Any(c=>c.Nation==0&&c.Adult&&c.Unit==null);
        Check(work,"Starting package lacks a worker");
        for(int age=first;age<=last;age++)
        {
            int before;
            do
            {
                before=sites.Count+learned.Count+stock.Count;
                foreach(var (site,rule) in rules.Buildings)
                {
                    if(site is BuildingKind.Dock or BuildingKind.Shipyard or BuildingKind.IronMine or BuildingKind.HarbourBeacon||
                       site==BuildingKind.Foundry&&age<9||site==BuildingKind.FreightStation&&!w.HasLocalInventories)continue;
                    if(rule.Technology!=null&&!learned.Contains(rule.Technology)||!Have(rule.Cost))continue;
                    sites.Add(site);
                    if(rule.Product is {} r&&rule.Jobs>0)stock.Add(r);
                    if(rule.Recipe is {Product:{} output} recipe&&rule.Jobs>0&&Have(recipe.Inputs))stock.Add(output);
                }
                foreach(var order in Simulation.Works.Where(o=>o.Product!=null&&learned.Contains(o.Study)&&sites.Contains(o.Site)))
                    if(Have(order.Price)&&(!order.Electricity||sites.Contains(BuildingKind.PowerStation)&&stock.Contains(Resource.Fuel)))
                        stock.Add(order.Product!.Value);
                foreach(var d in book.Technologies.Where(d=>d.Age==age&&d.Common))
                {
                    var campus=Simulation.College(d.Facility);
                    if(!sites.Contains(campus)&&!(d.Facility==1&&sites.Contains(BuildingKind.TownHall)))continue;
                    if(d.Requires.All(learned.Contains)&&Have(d.Cost))learned.Add(d.Id);
                }
            }
            while(before!=sites.Count+learned.Count+stock.Count);
            var missing=book.Technologies.FirstOrDefault(d=>d.Age==age&&d.Common&&!learned.Contains(d.Id));
            if(missing!=null)
                throw new InvalidOperationException($"Age {age} cannot reach {missing.Id}. Site {Simulation.College(missing.Facility)}, inputs {string.Join(",",missing.Cost.Keys.Except(stock))}, prior {string.Join(",",missing.Requires.Except(learned))}");
            Check(sites.Contains(BuildingKind.GatheringCamp)&&sites.Contains(BuildingKind.House)&&
                stock.Contains(Resource.Food)&&stock.Contains(Resource.Wood)&&stock.Contains(Resource.Stone),"Opening recovery");
            if(age>=7)Check(stock.Contains(Resource.Iron)&&stock.Contains(Resource.Steel)&&stock.Contains(Resource.Tools)&&
                stock.Contains(Resource.Fuel),"Missing inland industry in "+age);
        }
    }
}
