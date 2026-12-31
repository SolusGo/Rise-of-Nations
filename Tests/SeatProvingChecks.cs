using B=Sovereign.Core.BuildingKind;
using Rsrc=Sovereign.Core.Resource;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void CheckProvingGround(Balance rules)
    {
        static string? Pick(RuralTrial g)=>g.Sim.RecommendDecision(g.N,g.Sim.SeatOptions(0),out _)?.Id;
        static void Refuse(RuralTrial g,string action)
        {
            string before=g.Sim.Save();
            g.Need(g.Sim.DecideSeat(0,action)!=null && before==g.Sim.Save(),"Unexpected debit for "+action);
        }
        foreach(var (age,days) in new[]{(1,5),(5,6),(9,7),(11,8),(14,9),(0,7)})
        {
            var g=new RuralTrial(RuralStart(rules,192,local:age is 1 or 9 or 14,age:age));
            g.Act("chassis");g.Next();
            var market=g.Sim.CommerceFixtureSite(B.Marketplace,staff:true);
            Refuse(g,"circuit");
            float wood=g.N.Amount(Rsrc.Wood),stone=g.N.Amount(Rsrc.Stone);
            g.Act("assemble");g.Next();
            g.Need(Pick(g)=="circuit","No proposal for a staffed market without roads.");
            var auto=new RuralTrial(Load(rules,g.Sim.Save()));
            g.Act("circuit");
            auto.S.DelegateActions=true;auto.Sim.RunDelegation(auto.N,auto.Sim.SeatOptions(0));auto.S.DelegateActions=false;
            g.Need(g.Sim.Save()==auto.Sim.Save(),"Manual circuit and delegated quote differ.");
            int due=g.Sim.Day+days-1;
            g.Need(g.N.Amount(Rsrc.Wood)==wood-5 && g.N.Amount(Rsrc.Stone)==stone-2 &&
                g.Sim.InspectFleet(0) is {Open:true,Stages:0} f && f.Market==market.Id && f.Due==due &&
                g.Sim.NationalBulletins(false).Any(x=>x.Title=="Vehicle proving deadline"&&x.Deadline==due),
                "Lost circuit quote, materials or reminder.");
            g.Next();
            g.Need(g.R("stages")==1 && g.R("parts")==1 && g.R("proven")==0,"Premature acceptance.");
            Refuse(g,"order2");Refuse(g,"chassis");Refuse(g,"assemble");
            var copy=new RuralTrial(Load(rules,g.Sim.Save()));
            foreach(var run in new[]{g,copy})
            {
                var host=run.Sim.State.Buildings[market.Id];
                float health=host.Health;
                host.Health=0;
                run.Build(B.Road,16);run.Build(B.Marketplace,23);
                run.Next();
                run.Need(run.R("stages")==0 && run.R("parts")==1 && run.R("deliveries")==0 &&
                    run.Sim.InspectFleet(0)!.Due==due,"Changed site satisfied the trial or extended time.");
                host.Health=health;
                run.Next(2);
                run.Need(run.R("deliveries")==1 && run.R("civilian")==1 && run.R("circuits")==1 &&
                    run.R("order")+run.R("parts")+run.R("stages")+run.R("deadline")==0 &&
                    run.Sim.NationalBulletins(false).All(x=>x.Title!="Vehicle proving deadline"),"Trial did not settle exactly once.");
                run.Act("service");run.Next(10);Refuse(run,"service");
                run.Need(run.R("inspections")==1 && run.R("businessDays")==0,"Repeated servicing.");
            }
            g.Need(g.Sim.Save()==copy.Sim.Save(),"Mid-circuit reload diverged.");
            Console.WriteLine($"Circuit · start {age} · {days} dawns · market #{market.Id} · manual and delegated settlement matched.");
        }
        var fail=new RuralTrial(RuralStart(rules,192));
        var original=fail.Sim.CommerceFixtureSite(B.Marketplace,staff:true);
        fail.Act("chassis");fail.Next();fail.Act("assemble");fail.Next();fail.Act("circuit");fail.Next();
        foreach(string key in new[]{"circuit","stages","parts","order","deadline"})
        {
            int old=fail.R(key);fail.S.Set(key,key=="stages"?2:0);
            bool refused=false;
            try{Load(rules,fail.Sim.Save());}catch(InvalidDataException){refused=true;}
            fail.S.Set(key,old);
            fail.Need(refused,"Accepted inconsistent "+key);
        }
        original.Health=0;
        fail.Next(fail.R("deadline"));fail.Warning();
        fail.Need(fail.R("lapsed")==1 && fail.R("parts")==1 && fail.R("proven")==0 &&
            fail.R("order")+fail.R("stages")+fail.R("circuit")==0,"Expired order took stock or kept proof.");
        fail.Act("warranty");fail.Next();fail.Warning(false);
        fail.Sim.CommerceFixtureSite(B.Barracks,staff:true);
        fail.Act("order2");fail.Next();
        fail.Need(fail.R("military")==1 && fail.R("parts")==0 && Pick(fail)?.StartsWith("chassis")==true,
            "Failed to use rejected stock or redesign an empty showroom.");

        var metal=new RuralTrial(RuralStart(rules,192,age:14));
        metal.N.Stock[(int)Rsrc.Steel]=metal.N.Stock[(int)Rsrc.Tools]=0;
        metal.Act("chassis3");metal.Next();Refuse(metal,"assemble");
        metal.Need(Pick(metal)=="refit","Stranded metal platform.");
        metal.Act("refit");metal.Next();
        metal.Need(metal.R("generation")==1 && metal.R("model")==1 && metal.R("proven")==0,"Refit advanced design.");
        metal.Build(B.Road,20);metal.Sim.CommerceFixtureSite(B.Barracks,staff:true);
        metal.Act("assemble");metal.Next();metal.Act("order1");metal.Next();
        metal.N.Stock[(int)Rsrc.Iron]=4;
        metal.Act("chassis2");metal.Next();metal.Act("assemble");metal.Next();
        metal.Need(metal.N.Amount(Rsrc.Iron)==2 && metal.R("parts")==2 && Pick(metal)=="order2","Batch or customer priority.");
        metal.Act("order2");metal.Next();Refuse(metal,"chassis");
        metal.Act("order1");metal.Next();
        metal.N.Stock[(int)Rsrc.Steel]=2;metal.N.Stock[(int)Rsrc.Tools]=1;
        metal.Act("chassis3");metal.Next();metal.Act("assemble");metal.Next();
        metal.Need(metal.N.Amount(Rsrc.Steel)==0 && metal.N.Amount(Rsrc.Tools)==0 && metal.R("parts")==3 &&
            !metal.S.Honours.Contains("Fleet supplier"),"Steel batch or premature honour.");
        metal.Act("order2");metal.Next();
        metal.Need(metal.S.Honours.Contains("Fleet supplier") && metal.R("parts")==2 && metal.R("proven")==3,
            "Mixed supply objective.");
        Console.WriteLine("Fleet · broken shifts, changed hosts, timed expiry, refit, three platforms, two customers, five damaged saves and mixed supply honour.");
    }
}
