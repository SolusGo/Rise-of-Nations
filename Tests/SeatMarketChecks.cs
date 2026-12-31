using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

public sealed partial class Simulation
{
    internal static void CheckMarketExpeditions(Balance rules)
    {
        static void Blocked(RuralTrial g,string action)
        {
            string before=g.Sim.Save();
            g.Need(g.Sim.DecideSeat(0,action)!=null && g.Sim.Save()==before,"Blocked expedition changed state "+action);
        }
        foreach(int age in new[]{1,5,8,11,14,0})
        {
            var g=new RuralTrial(RuralStart(rules,194,local:age is 1 or 8 or 14,age:age));
            var site=g.Sim.CommerceFixtureSite(B.Marketplace,staff:true);
            foreach(var c in g.Sim.Trials(g.N)){c.Wealth=12;c.Happiness=80;c.Family="House "+c.Id;}
            g.Act("houses");g.Next();
            var sponsor=g.Sim.State.Citizens[g.R("family1")];
            float wood=g.N.Amount(Resource.Wood),stake=sponsor.Wealth;
            double gold=g.N.Treasury;
            g.Act("fair1");
            g.Need(g.R("fair")==site.Id && g.N.Treasury==gold-2 && sponsor.Wealth==stake-1 &&
                g.N.Amount(Resource.Wood)==wood-2 && g.Sim.NationalBulletins(false).Any(b=>b.Title=="Merchant expedition"),
                "Missing market cargo, investment, fee or alert.");
            g.N.Money.LastTrade=new(){Exports=2};g.Next();
            g.Need(g.R("journeys")==0,"An export settled an inland fair.");
            Blocked(g,"fair2");Blocked(g,"voyage");g.Act("stall");
            int client=g.R("firstClient");
            g.Need(client>0 && client!=sponsor.Id && g.Sim.State.Citizens[client].Wealth==11 &&
                sponsor.Wealth==stake && g.R("vote1")==0,"First delivery paid the wrong party.");
            g.Next();
            var copy=new RuralTrial(Load(rules,g.Sim.Save()));
            g.Act("stall");
            copy.S.DelegateActions=true;copy.Sim.RunDelegation(copy.N,copy.Sim.SeatOptions(0));copy.S.DelegateActions=false;
            g.Need(copy.Sim.Save()==g.Sim.Save() && sponsor.Wealth==stake+1 && g.R("fairSales")==2 &&
                g.R("vote1")==1 && g.R("journeys")==1 && g.R("caravan")==0 && g.R("fair")==0 &&
                g.Sim.State.Citizens[client].Wealth==11,"Repeat buyer, duplicate endorsement or lost remittance.");
            g.Next();Blocked(g,"stall");g.Act("endorse1");g.Next();Blocked(g,"endorse1");
            g.Act("fair2");g.Next();g.Act("stall");g.Next();
            var bad=new RuralTrial(Load(rules,g.Sim.Save()));
            bad.S.Set("firstClient",0);
            bool refused=false;
            try{Load(rules,bad.Sim.Save());}catch(InvalidDataException){refused=true;}
            g.Need(refused,"Repeated first sale accepted on reload.");
            site.Health=0;g.Sim.CommerceFixtureSite(B.Marketplace,staff:true);Blocked(g,"stall");
            g.Next(g.R("caravan"));g.Warning();
            g.Need(g.R("lostBundles")==1 && g.R("vote2")==0 && g.R("fair")==0 && g.R("investment")==0,
                "Abandoned market awarded an endorsement.");
            g.Act("mediate");g.Warning(false);
        }
        var early=new RuralTrial(RuralStart(rules,194,local:true,age:2));
        foreach(var c in early.Sim.Trials(early.N)){c.Wealth=15;c.Happiness=90;c.Family="Trade "+c.Id;}
        early.Act("houses");early.Next();Blocked(early,"stand1");
        early.N.Research.Completed.Add("market-days");
        float timber=early.N.Amount(Resource.Wood);
        var house=early.Sim.State.Citizens[early.R("family1")];
        double permit=early.N.Treasury;
        house.Wealth=2;Blocked(early,"stand1");house.Wealth=3;
        early.Act("stand1");
        early.Need(house.Wealth==1 && early.N.Treasury==permit+1 && early.R("permits")==1,"Stand was not privately funded.");
        early.Next();early.Act("stall");early.Next();
        var loaded=new RuralTrial(Load(rules,early.Sim.Save()));
        loaded.Act("stall");loaded.Next();
        loaded.Need(loaded.R("stand")==0 && loaded.R("standDone1")==1 && loaded.R("completedFairs")==1 &&
            loaded.Sim.State.Citizens[house.Id].Wealth==3 && loaded.R("vote1")==1 && loaded.N.Amount(Resource.Wood)==timber-3,"Hall stand lost its cargo or house.");
        Blocked(loaded,"stand1");loaded.Act("stand2");loaded.Next(4);
        loaded.Need(loaded.R("lostBundles")==2 && loaded.R("stand")==0 && loaded.R("standDone2")==0,"Failed stand rewarded.");
        loaded.Act("stand2");
        var invalid=new RuralTrial(Load(rules,loaded.Sim.Save()));
        invalid.S.Set("stand",1);
        bool rejected=false;
        try{Load(rules,invalid.Sim.Save());}catch(InvalidDataException){rejected=true;}
        loaded.Need(rejected,"Foreign stand assignment accepted.");
        Console.WriteLine("Six inland market expeditions · both sponsors, cash, cargo, first customer, market loss, recovery and reload.");
    }
}
