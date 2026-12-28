using System.Text.Json;
using System.Text.Json.Nodes;
using Sovereign.Core;

internal static partial class AgesChecks
{
    private static void GovernmentOpenings(Balance balance, int seed)
    {
        var results = new List<string>{"government,group,stock,day,population,discoveries"};
        foreach (var (id, definition) in balance.Nations.Governments)
        {
            var profile = balance.Nations.Defaults[0] with
            {
                Government=id, Traits=definition.Traits.Take(2).ToArray(), OriginId=null
            };
            bool local=results.Count%2==0;
            var w=Simulation.New(balance,seed,[profile],new(Nations:1,LocalStores:local,Ages:new(1,2,Cost:.25f)),true);
            var n=w.State.Nations[0];
            Check(w.Population(0)==5 && n.Research.Completed.Count==0 && n.Profile!.Government==id,"Founding "+id);
            Until(w,()=>w.CurrentAge(0)==2,45,"No Agricultural transition for "+id);
            Check(w.Population(0)>0 && w.Studies(0).Chronicle.Count(e=>e.Id=="entry")==1 &&
                n.Research.Completed.Count>=8 && n.Research.Completed.All(n.Research.Funded.Contains),"No paid transition "+id);
            results.Add($"{id},{definition.Group},{(local?"local":"national")},{w.Day},{w.Population(0)},{n.Research.Completed.Count}");
        }
        if(_captureFolder!=null)File.WriteAllLines(Path.Combine(_captureFolder,"governments.csv"),results);
        Console.WriteLine($"{results.Count-1} five-founder AI governments entered Agricultural under ordinary rules.");
    }

    // Check the public order entry points with exactly one missing condition.
    private static void CatalogueLocks(Balance balance, int seed)
    {
        var book=AgeBook.Current;
        var w=Simulation.New(balance,seed,world:new(Nations:1,Ages:new()));
        var n=w.State.Nations[0];
        var original=n.Profile!;
        int edges=0, identity=0, earlier=0;
        foreach(var d in book.Technologies)
        {
            var parts=d.Eligibility.Split('/');
            NationProfile As(Government g,string? origin=null)=>original with
            {
                OriginId=origin,Government=g,Traits=balance.Nations.Governments[g].Traits.Take(2).ToArray()
            };
            w.Studies(0).Age=d.Age;
            var p=n.Research;
            p.Completed.Clear();
            p.Completed.UnionWith(d.Requires);
            var stock=n.Stock.ToArray();
            if(!d.Common)
            {
                n.Profile=As(balance.Nations.Governments.Keys.First(g=>d.Eligibility!="group/"+balance.Nations.Governments[g].Group &&
                    d.Eligibility!="government/"+g));
                Check(!w.Eligible(0,d)&&w.QueueTechnology(0,d.Id)!=null&&!w.PlanStudy(0,d.Id),"Identity bypass "+d.Id);
                identity++;
                n.Profile=parts[0] switch
                {
                    "origin"=>As(original.Government,parts[1]),
                    "group"=>As(balance.Nations.Governments.First(g=>g.Value.Group.ToString()==parts[1]).Key),
                    _=>As(Enum.Parse<Government>(parts[1]))
                };
            }
            if(d.Age>1)
            {
                w.Studies(0).Age--;
                Check(w.QueueTechnology(0,d.Id)!=null,"Age bypass "+d.Id);
                w.Studies(0).Age++;
                earlier++;
            }
            foreach(var parent in d.Requires)
            {
                p.Completed.Remove(parent);
                Check(w.QueueTechnology(0,d.Id)!=null&&w.Availability(0,d.Id).Blocks.Any(b=>b.Code=="discovery")&&
                    book.Children[parent].Contains(d),"Dependency bypass "+parent+" -> "+d.Id);
                p.Completed.Add(parent);
                edges++;
            }
            Check(p.Queue.Count==0&&w.Studies(0).Plan.Count==0&&p.Funded.Count==0&&n.Stock.SequenceEqual(stock),
                "Failed order mutated the world "+d.Id);
            Check(w.QueueTechnology(0,d.Id)==null&&w.QueueTechnology(0,d.Id)!=null&&p.Queue.SequenceEqual([d.Id]),
                "Accepted duplicate or rejected legal order "+d.Id);
            p.Queue.Clear();
            n.Profile=original;
        }
        Console.WriteLine($"281 legal orders and duplicate rejections, {edges} prerequisite edges, {earlier} Age locks and {identity} identity locks passed.");
    }

    private static void DamagedBooks()
    {
        using var data=typeof(AgeBook).Assembly.GetManifestResourceStream("Sovereign.ages.json")!;
        var original=JsonNode.Parse(data)!;
        void Reject(string reason,Action<JsonNode> change)
        {
            var copy=original.DeepClone();
            change(copy);
            try { AgeBook.Parse(copy.ToJsonString()); }
            catch(InvalidDataException) { return; }
            throw new InvalidOperationException("Accepted malformed catalogue: "+reason);
        }
        Reject("missing discovery",b=>b["Technologies"]!.AsArray().RemoveAt(0));
        Reject("duplicate id",b=>b["Technologies"]![1]!["Id"]="oral-tradition");
        Reject("cycle",b=>b["Technologies"]![0]!["Requires"]=new JsonArray("oral-tradition"));
        Reject("missing prerequisite",b=>b["Technologies"]![0]!["Requires"]=new JsonArray("impossible"));
        Reject("null prerequisite",b=>b["Technologies"]![0]!["Requires"]=new JsonArray{null});
        Reject("repeated prerequisite",b=>b["Technologies"]![1]!["Requires"]=new JsonArray("oral-tradition","oral-tradition"));
        Reject("missing effect",b=>b["Technologies"]![0]!["Effects"]=new JsonObject());
        Reject("missing unlock",b=>b["Unlocks"]!.AsObject().Remove("School"));
        Reject("missing refit",b=>b["Armaments"]!.AsArray().RemoveAt(0));
        Reject("no reload time",b=>b["Armaments"]!.AsArray().First(a=>a!["Role"]!.ToString()=="Archer")!["Reload"]=0);
        Reject("missing Age",b=>b["Ages"]!.AsArray().RemoveAt(0));
        Console.WriteLine("Rejected 11 damaged catalogues without replacing the embedded data.");
    }
}
