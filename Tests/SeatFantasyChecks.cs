using B=Sovereign.Core.BuildingKind;
namespace Sovereign.Core;

internal static class SeatFantasyChecks
{
    public static void Run(Balance rules)=>Simulation.CheckFantasy(rules);
}

public sealed partial class Simulation
{
    internal static void CheckFantasy(Balance rules)
    {
        FantasyFollowup(rules);
        static void Miss(RuralTrial g,string remedy="reset")
        {
            g.Deadline();g.Warning();g.Act(remedy);g.Warning(false);g.Next();
        }
        static void Expedition(RuralTrial g,bool elevated)
        {
            var sim=g.Sim;
            var point=Enumerable.Range(0,2400).Select(i=>g.N.Capital+Point.Polar(i*2.4f,18+i%64)).First(p=>
                (!elevated||sim.Terrain.Height(p)>=9)&&sim.Terrain.Walkable(p)&&sim.Terrain.Slope(p)<.34f&&
                sim.Navigation.Route(g.N.Capital,p).Count>0);
            var site=sim.AddBuilding(0,B.School,point,1);
            g.Next();g.Act("go"+site.Id);
            g.Need(g.R("appointed")==1&&g.R("to")==site.Id,"Failed to depart.");
            if(!elevated)
            {
                g.Next(g.R("until")-sim.Day);g.Warning();g.Act("regroup");g.Warning(false);
                g.Next();g.Act("go"+site.Id);
                g.Need(g.R("rider")>0&&g.R("carrier")!=g.R("rider"),"Missing adventuring companion.");
            }
            foreach(string name in new[]{"carrier","rider"})
            {
                if(g.R(name)==0)continue;
                var c=sim.State.Citizens[g.R(name)];
                for(int i=0;i<1300&&c.Moving;i++)sim.Move(c,sim.Step);
                g.Need(c.Position.DistanceTo(c.WorkPoint)<2,"Party missed its destination.");
            }
            g.Next(Math.Max(1,g.R("difficulty")));
            g.Need(g.R("appointed")==0&&g.R("camp")==site.Id,"Journey never completed.");
        }
        RuralReplay(rules,596,"quest",g=>{
            Expedition(g,false);
            g.Need(g.R("quests")==1&&g.R("stories")!=0&&g.R("renown")==g.R("difficulty"),"Quest report lost.");
        });
        RuralReplay(rules,597,"lodge",g=>{
            float before=g.N.Amount(Resource.Stone);g.Next();g.Act("offer2");g.Warning();
            g.Need(g.R("book")==0&&g.N.Amount(Resource.Stone)==before-1,"Wrong offering credited or refunded.");
            g.Next();g.Act("reset");g.Warning(false);g.Next();g.Act("lodge");g.Next();g.Act("offer1");
            g.Need(g.R("discoveries")==1&&g.R("light")==4,"Transformation failed.");
            g.Next();g.Act("glow");g.Need(g.R("light")==0,"Glimmer was not spent.");
        });
        RuralReplay(rules,598,"audience",g=>{
            Miss(g);g.Act("audience");g.Next();g.First("land");g.Next();g.Act("reduce");g.Next();
            float start=g.N.Amount(Resource.Stone);g.Act("tribute");
            g.Need(g.R("ward")==7&&g.R("pacts")==1&&g.N.Amount(Resource.Stone)==start-3,"Tribute price or duration incorrect.");
        });
        RuralReplay(rules,599,"hall",g=>{
            g.Next();g.First("dig");g.Next();g.Act("forge");Miss(g);
            g.Act("forge");g.Next(5);g.Act("display");
            g.Need(g.R("masterworks")==1&&g.R("work")==10&&g.R("depth")==1,"Ancestral craft failed.");
        });
        RuralReplay(rules,600,"grove",g=>{
            g.N.Production[(int)Resource.Wood]=50;g.Next();g.Act("pact1");Miss(g);
            g.N.Production[(int)Resource.Wood]=0;g.Act("pact1");g.Next();
            g.Need(g.Sim.RetireLeader(0)==null,"Lost the leadership transition.");g.Deadline();
            g.Need(g.R("compacts")==1&&g.R("generations")==1,"Lost the intergenerational covenant.");
        });
        RuralReplay(rules,601,"trial",g=>{
            Miss(g);g.Act("trial");g.Next();g.Act("test0");g.Next();g.Act("test1");g.Next();g.Act("judge");
            g.Need(g.R("victories")==1&&g.Sim.State.Citizens[g.R("winner")].Experience>=1,"Failed to recognise the victor.");
            g.Next();g.Act("challenge");g.Need(g.N.Leader?.Citizen==g.R("winner"),"The electoral challenge ignored experience.");
        });
        RuralReplay(rules,602,"retreat",g=>{
            Expedition(g,true);
            g.Need(g.R("deliveries")==1&&g.R("height")>=9&&g.R("stores")==7,"Failed to supply the high retreat.");
            g.Next(g.R("stores"));g.Warning();g.Act("regroup");g.Warning(false);
        });
        RuralReplay(rules,603,"memorial",g=>{
            g.Sim.Record(HistoricalEventKind.Death,0,90001,"Aster",g.N.Capital,"Old age");
            g.Sim.Record(HistoricalEventKind.Death,1,90002,"Corin",g.N.Capital,"Old age");
            g.Next();g.Need(g.Sim.DecideSeat(0,"honour90002")!=null,"Honoured a foreign record.");
            g.Act("honour90001");Miss(g);g.Act("honour90001");g.Next();g.Act("echo");
            g.Need(g.R("light")==0&&g.R("memory")==8&&g.R("last")==90001,"Memorial failed.");
        });
        RuralReplay(rules,604,"school",g=>{
            g.Next();g.Act("topic1");Miss(g,"mediate");g.Act("topic1");g.Next(3);g.Act("record");
            g.Next();g.Act("topic2");g.Next(3);g.Act("record");g.Next();
            g.Need(g.R("rivalry")==6&&g.Sim.DecideSeat(0,"topic3")!=null,"Rivalry was ignored.");
            g.Act("mediate");g.Next();g.Act("topic3");g.Next(3);g.Act("record");
            g.Need(g.R("disciplines")==3&&g.R("mastered")==7,"Missing discipline.");
        });
        RuralReplay(rules,605,"monument",g=>{
            Miss(g);g.Act("monument");g.Next();g.First("site");
            float wood=g.N.Amount(Resource.Wood),stone=g.N.Amount(Resource.Stone);
            for(int i=0;i<5;i++){g.Next();g.Act(i<3?"stone":"timber");}
            g.Next(3);g.Need(g.R("monuments")==1&&g.N.Amount(Resource.Wood)==wood-20&&g.N.Amount(Resource.Stone)==stone-36,
                "A monumental arch did not consume the required materials.");
        });
        RuralReplay(rules,606,"parley",g=>{
            Miss(g);g.Act("parley");g.Next();int offer=g.R("demand");g.Act("appeal");
            g.Need(Math.Abs(offer-g.R("demand"))==2,"Appeal did not affect the request.");
            g.Next();g.Act("offer");g.Need(g.R("bargains")==1&&g.R("favour")==g.R("demand")+2,"Spirit pact failed.");
        });
        RuralReplay(rules,607,"assembly",g=>{
            Miss(g);g.S.Trust=50;g.N.Ministry.Approval=50;g.Act("assembly");g.Next();g.Act("code1");
            g.Next();g.Act("hearing");g.Next();g.Act("hearing");g.Next();g.Act("license");
            g.Need(g.R("licences")==1&&g.R("permit")>0,"Licence missing.");
            g.S.Trust=30;g.Next();g.Warning();g.Need(g.R("permit")==0,"Licence survived loss of trust.");g.Act("reset");g.Warning(false);
        });
        RuralReplay(rules,608,"listen",g=>{
            g.N.Production[(int)Resource.Wood]=50;g.Next(2);g.Warning();g.Act("reset");g.Warning(false);
            g.N.Production[(int)Resource.Wood]=0;g.Next();g.Act("listen");g.Next();g.Act("care");g.Deadline();
            g.Need(g.R("cycles")==1&&g.R("bonding")>=7,"Quiet woodland failed to recover.");
        });
        RuralReplay(rules,609,"guild",g=>{
            g.Next();g.First("hero");g.Next();g.Act("deed2");g.Output(0);Miss(g);
            g.Act("deed1");g.Deadline();g.Need(g.R("deeds")==1&&g.R("level")>=1&&g.R("deedsMask")==1,"Lost champion experience.");
        });
        RuralReplay(rules,610,"ledger",g=>{
            g.Next();g.Act("pact1");int standing=g.S.Legitimacy;Miss(g);
            g.Need(g.S.Legitimacy==standing-8&&g.R("settled")==0,"The agreement did not default.");
            g.Act("pact2");g.Next();double gold=g.N.Treasury;g.Act("pay");g.Deadline();
            g.Need(g.N.Treasury==gold-9&&g.R("settled")==1,"The court billed a paid contract incorrectly.");
        });
    }
}
