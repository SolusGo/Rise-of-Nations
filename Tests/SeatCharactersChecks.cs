using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

internal static class SeatCharactersChecks
{
    public static void Run(Balance rules)=>Simulation.CheckCharacters(rules);
}

public sealed partial class Simulation
{
    internal static void CheckCharacters(Balance rules)
    {
        static Citizen Actor(RuralTrial g)=>g.Sim.State.Citizens[g.N.Leader!.Citizen];
        static void MarketDay(RuralTrial g)
        {
            var sim=g.Sim;
            g.Need(!sim.HasMonetaryEconomy,"Expected the standard treasury.");
            sim.EarnMarketIncome(g.N,3);
            sim.State.Tick+=(long)(sim.Rules.TickRate*sim.Rules.SecondsPerDay);
            foreach(var part in sim.CloseAccounts()){}
            g.Need(g.N.Money.LastMarketIncome>0&&g.N.Money.LastTrade==null,"The standard market failed to post actual receipts.");
            sim.InstitutionDay(g.N);g.Validate();
        }
        static void Miss(RuralTrial g)
        {
            g.Deadline();g.Warning();g.Act("review");g.Warning(false);g.Next();
        }
        static void CloseRecord(RuralTrial g,string id,Func<bool> check)
        {
            if(g.S.Acted==g.Sim.Day)g.Next();
            int wins=g.R("personal");g.Act(id);
            g.Need(check() && g.R("personal")==wins && g.R("commentary")==wins,id+" changed an achievement or lost the outcome.");
            g.Next();g.Need(g.Sim.DecideSeat(0,id)!=null,id+" repeated without a new milestone.");
        }
        RuralReplay(rules,669,"clock",g=>{
            g.Next();g.Output(0);g.Act("run2");Miss(g);g.Act("run1");int window=g.R("due")-g.Sim.Day;
            g.Next(3);g.Need(g.R("records")==1&&g.R("best")==3,"Timed record missing.");
            CloseRecord(g,"split-times",()=>g.R("publishedBest")==3);
            g.Output(1);g.Act("run2");g.Need(g.R("due")-g.Sim.Day==window-1,"Clock did not tighten.");
            int previous=Actor(g).Id;g.Need(g.Sim.RetireLeader(0)==null,"No succession.");g.Next();
            g.Need(g.R("personal")==0&&g.R("records")==1&&g.R("owner")!=previous&&g.R("due")==0,"New leader inherited unfinished personal work.");
        });
        RuralReplay(rules,670,"journal",g=>{
            g.Next();g.Act("question");Miss(g);g.Act("question");float wood=g.N.Amount(Resource.Wood);
            g.Next();g.Act("care");g.Need(g.R("care")==1&&g.N.Amount(Resource.Wood)==wood-3&&g.S.Relations[0]>0,"Care lost support.");
            g.Next();g.Act("question");g.Next();g.Act("duty");
            g.Need(g.R("decisions")==2&&g.R("duty")==1,"Journal did not evolve.");
            CloseRecord(g,"dialogue",()=>g.S.Relations[0]>0);
        });
        RuralReplay(rules,671,"lab",g=>{
            g.Next();g.Act("study1");Miss(g);
            for(int i=1;i<=3;i++){g.Act("study"+i);g.Next(4);g.Act("publish");g.Next();}
            g.Need(g.R("papers")==3&&g.R("rivalry")==6&&g.Sim.SeatOptions(0).Earned,"Lost research diversity.");
            g.Act("share");g.Need(g.R("rivalry")==0,"Failed to resolve rivalry.");
            CloseRecord(g,"byline",()=>g.R("author")>0);
        });
        RuralReplay(rules,672,"atlas",g=>{
            var actor=Actor(g);actor.Position=g.N.Capital;g.Next();g.Act("survey");Miss(g);
            g.Act("survey");actor.Position=g.Sim.Terrain.Deposits.First(d=>d.Position.DistanceTo(g.N.Capital)>=14).Position;g.Next();
            g.Need(g.R("discoveries")==1&&g.Sim.State.History.Any(e=>e.Kind==HistoricalEventKind.Voyage&&e.Subject==actor.Id),
                "No personal discovery recorded.");
            CloseRecord(g,"field-guide",()=>g.R("guide")>0);
        });
        RuralReplay(rules,673,"charter",g=>{
            var actor=Actor(g);actor.Wealth=8;var shop=g.Build(B.Marketplace);g.Next();g.Act("invest"+shop.Id);Miss(g);
            var aide=g.Sim.State.Citizens[g.R("apprentice")];float funds=aide.Wealth;g.Act("invest"+shop.Id);
            g.Need(actor.Wealth==6&&aide.Wealth==funds+1,"Private investment was not conserved.");
            MarketDay(g);MarketDay(g);g.Act("inherit");
            g.Need(g.N.Ministry.CrownHeir==aide.Id&&g.R("ventures")==1,"Failed to establish a family trading line.");
            CloseRecord(g,"dividend",()=>g.R("dividends")==2);
        });
        RuralReplay(rules,674,"staff",g=>{
            var sim=g.Sim;var battle=new Engagement{Id=sim.State.NextId++,Name="West field",EndedDay=sim.Day,
                First=new BattleSide{Nation=0,Shots=12},Second=new BattleSide{Nation=1}};
            sim.State.Battles.Add(battle.Id,battle);sim.Record(HistoricalEventKind.Battle,0,battle.Id,battle.Name,g.N.Capital,"Ended",1);
            g.Next();g.Act("study"+battle.Id);Miss(g);g.Act("study"+battle.Id);g.Next(3);
            g.Need(sim.DecideSeat(0,"lesson3")!=null,"Unrecorded losses generated a recovery doctrine.");
            g.Act("lesson2");g.Next();
            g.Need(g.R("doctrines")==1&&g.R("focus")==2&&sim.DecideSeat(0,"study"+battle.Id)!=null,"Ranged campaign lesson duplicated.");
            CloseRecord(g,"veterans",()=>g.R("reviewedBattle")>0);
        });
        RuralReplay(rules,675,"mission",g=>{
            g.Next();g.Act("talk1");Miss(g);g.Act("talk1");g.Next();var peer=g.Sim.State.Nations[1];
            double ours=g.N.Treasury,theirs=peer.Treasury;g.Act("redress");g.Next(3);
            g.Need(g.N.Treasury==ours-3&&peer.Treasury==theirs+3&&g.R("settlements")==1,"Redress or peaceful settlement failed.");
            CloseRecord(g,"embassy",()=>g.R("visited")==2);
        });
        RuralReplay(rules,676,"table",g=>{
            double gold=g.N.Treasury;g.Next();
            for(int i=0;i<10;i++)
            {
                if(g.R("tokens")<=2){g.Act("break");g.Next(3);}
                g.Act("draw2");g.Next();
                g.Need(g.R("tokens") is >=0 and <=10&&g.Sim.DecideSeat(0,"draw1")!=null,"Draw limit failed.");
                if(g.R("stress")>=6)g.Act("review");
                g.Next(2);
            }
            g.Need(g.N.Treasury==gold&&g.R("attempts")==10&&g.R("rounds") is >0 and <10,"Token game affected money or failed to resolve.");
            CloseRecord(g,"stand-down",()=>g.R("rest")>g.Sim.Day);
        });
        RuralReplay(rules,677,"cabinet",g=>{
            g.Next();g.Act("open");Miss(g);g.Act("open");g.Next();g.Act("craft");
            g.Next();g.Act("open");g.Next();g.Need(g.Sim.DecideSeat(0,"trade")!=null,"Missing import still credited.");
            MarketDay(g);g.Act("trade");g.Next();g.Act("open");
            g.Sim.Record(HistoricalEventKind.Technology,0,1,"Maps",g.N.Capital,"Discovery");g.Next();g.Act("find");
            g.Need(g.R("exhibits")==3&&g.Sim.SeatOptions(0).Earned,"Collection incomplete.");
            CloseRecord(g,"collection-tour",()=>g.R("catalogue")==7);
        });
        RuralReplay(rules,678,"standards",g=>{
            g.Next();g.First("inspect");var site=g.Sim.State.Buildings[g.R("site")];float health=site.Health;
            site.Health*=.6f;Miss(g);site.Health=health;g.Act("inspect"+site.Id);g.Next();g.Act("trim");g.Next(2);
            g.Need(g.R("seals")==1&&g.R("quality")==3,"Inspection did not recover.");
            CloseRecord(g,"warranty",()=>g.R("warranted")>0);
        });
        RuralReplay(rules,679,"troupe",g=>{
            g.Sim.Record(HistoricalEventKind.Office,0,Actor(g).Id,"Council",g.N.Capital,"Election");
            g.Next();g.First("write");Miss(g);g.First("write");g.Next(2);g.Act("show2");
            g.Need(g.R("shows")==1&&g.S.Relations[1]<0,"Satire caused no response.");
            CloseRecord(g,"reply",()=>g.R("answered")>0);
        });
        RuralReplay(rules,680,"blueprint",g=>{
            g.Next();g.Act("style1");g.Next();g.First("anchor");Miss(g);g.First("anchor");
            var a=g.Build(B.House);var z=g.Build(B.House,0,13);
            g.Next();g.Act("inspect"+a.Id);g.Next();g.Need(g.Sim.DecideSeat(0,"inspect"+a.Id)!=null,"Counted the same house twice.");
            g.Act("inspect"+z.Id);g.Need(g.R("landmarks")==1,"New court did not qualify.");
            CloseRecord(g,"plaque",()=>g.R("dedicated")>0);
        });
        RuralReplay(rules,681,"wall",g=>{
            g.Next();g.First("fit");g.Next();g.Act("route");Miss(g);g.Act("route");g.Next();g.Act("train");g.Next();g.Act("climb");
            g.Need(g.R("grade")==1&&g.R("ascents")==1,"First ascent failed.");
            g.Next();g.Act("route");g.Next();g.Act("train");g.Next();
            g.Need(g.Sim.DecideSeat(0,"climb")!=null,"Grade two did not require additional practice.");
            g.Act("train");g.Next(4);g.Act("climb");g.Need(g.R("grade")==2,"Second ascent failed.");
            CloseRecord(g,"descent",()=>g.R("returnedGrade")==2);
        });
    }
}
