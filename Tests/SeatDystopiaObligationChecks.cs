namespace Sovereign.Core;

public sealed partial class Simulation
{
    private static void CheckDystopiaPledge(Balance rules,Simulation sim)
    {
        var g=new RuralTrial(sim);
        if(g.S.Acted>=sim.Day)g.Next();
        static Citizen Person(RuralTrial t,string key)=>t.Sim.State.Citizens[t.R(key)];
        switch(g.S.Number)
        {
            case 581:
                CivicReplay(rules,g,"bargain",x=>x.Need(x.S.Relations[(int)PoliticalInterest.Regional]>0 && x.R("budgets")==1,"Minority ministry excluded."));
                break;
            case 582:
                int done=g.R("cleared");
                CivicReplay(rules,g,"triage",x=>x.Need(x.R("cleared")==done+2 && x.R("pledgeEntry")==done+2,"Relief batch mismatch."));
                foreach(int age in new[]{1,5,8,11,14})
                {
                    var desk=new CulturalTrial(rules).Start(582,age);
                    CulturalTrial.Play(desk,"desk","process","clerk","simplify");
                    int start=desk.R("cleared"),queue=desk.R("queue");
                    CivicReplay(rules,desk,"triage",x=>x.Need(x.R("cleared")==start+Math.Min(queue+2,2+x.Sim.ScienceGrade(x.N)),"Desk throughput across Ages."));
                }
                break;
            case 583:
                float tenant=Person(g,"tenant").Wealth;
                CivicReplay(rules,g,"tenant",x=>x.Need(Person(x,"tenant").Wealth==tenant+2 && x.R("supported")==1,"Housing beneficiary."));
                break;
            case 584:
                CivicReplay(rules,g,"holdout",x=>x.Need(x.R("forecasts")==1 && x.R("hits")==1 && x.R("errors")==0,"Extra model credit."),
                    before:x=>{x.Output(5);x.N.Production[(int)Resource.Wood]=2;},
                    fail:x=>{x.Output(0);x.N.Production[(int)Resource.Wood]=0;x.Next();x.Need(x.R("errors")==1,"Failed backtest ignored.");});
                break;
            case 585:
                float food=g.N.Amount(Resource.Food);int stock=g.R("stock");
                CivicReplay(rules,g,"receipt",x=>x.Need(x.R("stock")==stock+1 && x.N.Amount(Resource.Food)==food && x.R("redemptions")==1,"Card duplicated a meal."));
                break;
            case 586:
                float wood=g.N.Amount(Resource.Wood);
                CivicReplay(rules,g,"shade",x=>x.Need(x.N.Amount(Resource.Wood)==wood-2 && x.R("blocks")==1,"Courtyard bill."));
                break;
            case 587:
                CivicReplay(rules,g,"sunset",x=>x.Need(x.R("terms")==1 && x.R("fatigue")==0,"Emergency continued."),
                    fail:x=>{x.Next();x.Act("order");x.Next();});
                break;
            case 588:
                CivicReplay(rules,g,"survey",x=>x.Need(x.R("errors")==0 && x.R("audits")==1,"Survey credibility."),
                    fail:x=>{foreach(var c in x.Sim.Trials(x.N))c.Happiness=55;x.Next(2);});
                break;
            case 589:
                CivicReplay(rules,g,"flex",x=>x.Need(Person(x,"worker").Fatigue==0 && x.R("shifts")==2,"Flexible leave."));
                break;
            case 590:
                float xp=Person(g,"runner").Experience;
                CivicReplay(rules,g,"apprentice",x=>x.Need(x.R("term")==1 && Person(x,"runner").Experience==Math.Min(100,xp+2),"Shared occupation."));
                break;
            case 591:
                g.N.Stock[(int)Resource.Stone]=15;
                CivicReplay(rules,g,"brace",x=>{x.Act("tier");x.Need(x.N.Amount(Resource.Stone)==7 && x.R("braced")==0,"Reinforcement reused twice.");},
                    fail:x=>{x.Sim.State.Buildings[x.R("house")].Health=1;x.Next();});
                break;
            case 592:
                g.Act("sell");g.Next();
                CivicReplay(rules,g,"durable",x=>x.Need(x.R("streak")==1 && x.R("need")==2 && x.R("sales")==3,"Demand revised by a fictitious sale."));
                break;
            case 593:
                float balance=Person(g,"settledBy").Wealth;
                CivicReplay(rules,g,"savings",x=>x.Need(Person(x,"settledBy").Wealth==balance+2 && x.R("principal")==0,"Protected savings."),
                    fail:x=>{x.Next();x.Act("lend");x.Next();});
                break;
            case 594:
                float award=Person(g,"heard").Wealth;
                CivicReplay(rules,g,"ombudsman",x=>x.Need(Person(x,"heard").Wealth==award && x.R("exceptions")==1 && x.R("waited")==5,"Appeal duplicated."));
                break;
            case 595:
                CivicReplay(rules,g,"reserve",x=>
                {
                    x.Act("plan");x.Need(x.R("due")==4 && x.R("buffer")==0,"No planning margin.");
                    x.Next(3);x.Act("step1");x.Need(x.R("due")==4,"No grace on second stage.");
                    x.Next(4);x.Need(x.R("failures")==1 && x.R("grace")==0,"Grace persisted beyond plan expiry.");
                });
                break;
        }
    }
}
