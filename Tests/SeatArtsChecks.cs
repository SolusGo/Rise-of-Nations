using B=Sovereign.Core.BuildingKind;
using H=Sovereign.Core.HistoricalEventKind;
namespace Sovereign.Core;

internal static class SeatArtsChecks
{
    public static void Run(Balance rules)=>Simulation.CheckArts(rules);
}

public sealed partial class Simulation
{
    internal static void CheckArts(Balance rules)
    {
        CheckArtsProjects(rules);
        static int Archive(RuralTrial g,H kind,int nation)
        {
            g.Sim.Record(kind,nation,707,"Site 707",g.N.Capital,"Dedicated");
            return g.Sim.State.History.Count-1;
        }
        RuralReplay(rules,401,"region",g=>{
            g.Next();g.Act("design");g.Deadline();g.Warning();g.Act("revise");g.Warning(false);
            g.Next();g.Act("design");g.Next();g.N.Stock[(int)Resource.Textiles]=0;
            g.Need(g.Sim.DecideSeat(0,"cut")!=null,"Cut without textiles.");
            g.N.Stock[(int)Resource.Textiles]=2;g.Act("cut");g.Next();g.Act("fit");
            int first=g.R("last");g.Next();g.Act("fit");
            g.Need(first!=g.R("last")&&g.Sim.State.Citizens[first].LastClothedDay==g.Sim.Day-1&&
                g.R("collections")==1&&g.N.Amount(Resource.Textiles)==0,"Fittings did not reach two residents.");
        });
        RuralReplay(rules,402,"script",g=>{
            g.Deadline();g.Warning();g.Act("reconcile");g.Warning(false);
            g.Next();g.Act("script");g.Next();float wood=g.N.Amount(Resource.Wood);g.Act("set2");
            g.Need(g.N.Amount(Resource.Wood)==wood-7,"The soundstage lacked material costs.");
            g.Next(4);g.Act("release");g.Need(g.R("films")==1&&g.R("scenes")==4,"Film not released.");
        });
        RuralReplay(rules,403,"gallery",g=>{
            int local=Archive(g,H.Monument,0),foreign=Archive(g,H.Monument,1);
            g.Next();g.Need(g.Sim.DecideSeat(0,"acquire"+foreign)!=null,"Foreign provenance accepted.");
            g.Act("acquire"+local);g.Next();g.Act("curate");g.N.MealCoverage=.5f;g.Deadline();
            g.Warning();g.Act("conserve");g.Warning(false);g.N.MealCoverage=1;g.Next();g.Act("curate");g.Deadline();
            g.Need(g.R("shows")==1&&g.R("visits")>=6&&g.R("shown")==1,"Museum attendance failed.");
        });
        RuralReplay(rules,404,"school1",g=>{
            g.Next();g.Act("lesson");g.Deadline();g.Warning();g.Act("remedial");g.Warning(false);
            g.Next();g.Act("lesson");g.Next(3);g.Act("recital");
            g.Need(g.R("recitals")==1&&g.R("schools")==1&&g.R("student")!=g.R("tutor"),"Pupil recital failed.");
        });
        RuralReplay(rules,405,"commission",g=>{
            g.Deadline();g.Warning();g.Act("reading");g.Warning(false);
            g.Next();g.Act("commission");g.Next(5);g.Act("stage");
            g.Need(g.R("plays")==1&&g.R("review")>=12,"The play did not attract its audience.");
        });
        RuralReplay(rules,406,"salon",g=>{
            g.Next();g.First("patron");g.Deadline();g.Warning();g.Act("salon");g.Warning(false);
            g.Next();var wealth=g.Sim.State.Citizens.Values.ToDictionary(c=>c.Id,c=>c.Wealth);g.First("patron");
            int id=g.R("author");g.Need(g.Sim.State.Citizens[id].Wealth==wealth[id]+4,"Author never received patronage.");
            g.Next(5);g.Act("publish");g.Need(g.R("books")==1&&g.R("movements")==2,"No publication.");
        });
        RuralReplay(rules,407,"tour",g=>{
            var point=Enumerable.Range(0,80).Select(i=>g.N.Capital+Point.Polar(i*2.4f,18+i%10))
                .First(x=>g.Sim.Terrain.Walkable(x)&&g.Sim.Terrain.Slope(x)<.34f&&g.Sim.Navigation.Route(g.N.Capital,x).Count>0);
            var stage=g.Sim.AddBuilding(0,B.School,point,1);
            g.Next();g.Act("visit"+stage.Id);g.Need(g.R("appointed")==1,"No volunteer departed.");
            var c=g.Sim.State.Citizens[g.R("carrier")];
            for(int i=0;i<240&&c.Moving;i++)g.Sim.Move(c,g.Sim.Step);
            g.Next();g.Need(g.R("stops")==1&&g.R("appointed")==0&&c.Position.DistanceTo(g.Sim.BuildingEntrance(stage))<2.5f,
                "Tour failed to reach its destination.");
            var hall=g.Sim.State.Buildings.Values.First(x=>x.Nation==0&&x.Kind==B.TownHall);
            c.Activity=Activity.Idle;g.Act("visit"+hall.Id);g.Deadline();g.Warning();g.Act("tour");g.Warning(false);
        });
        RuralReplay(rules,408,"score",g=>{
            g.Deadline();g.Warning();g.Act("recast");g.Warning(false);
            g.Next();g.Act("score");g.Next();g.Act("stage1");g.Next(4);g.Act("premiere");
            g.Need(g.R("operas")==1&&Enumerable.Range(0,4).Select(i=>g.R("role"+i)).Distinct().Count()==4,"Incomplete opera cast.");
        });
        RuralReplay(rules,409,"studio",g=>{
            var room=g.Build(B.School);g.Next();g.Act("space"+room.Id);g.Next(5);g.Act("movement");
            g.Need(g.R("works")==2&&g.R("joint")==1&&g.R("artist0")!=g.R("artist1"),"Collaborative movement failed.");
            g.Next(8);g.Warning();g.Act("review");g.Warning(false);
        });
        RuralReplay(rules,410,"region",g=>{
            g.Next();g.Act("rehearse");g.Deadline();g.Warning();g.Act("review");g.Warning(false);
            g.Next();g.Act("rehearse");g.Next(4);g.Act("dance");
            g.Need(g.R("dances")==1&&g.R("forms")==1,"Regional performance failed.");
        });
        RuralReplay(rules,411,"board",g=>{
            g.Deadline();g.Warning();g.Act("revise");g.Warning(false);
            g.Next();g.Act("board");g.Next(2);g.Need(g.Sim.DecideSeat(0,"step2")!=null,"Skipped storyboards.");
            g.Act("step1");g.Next(2);g.Act("step2");g.Next(2);g.Act("step3");
            g.Need(g.R("shorts")==1&&g.R("phase")==0,"Animation did not complete.");
        });
        RuralReplay(rules,412,"album",g=>{
            int first=Archive(g,H.StructureCompleted,0);
            g.Next();g.Act("expose"+first);g.Deadline();g.Warning();g.Act("album");g.Warning(false);
            int domestic=Archive(g,H.Technology,0),foreign=Archive(g,H.Monument,1);
            g.Next();g.Need(g.Sim.DecideSeat(0,"expose"+foreign)!=null,"Exposed a foreign milestone.");
            g.Act("expose"+domestic);g.Next();g.Act("develop");g.Next();g.Act("print");
            g.Need(g.R("plates")==1&&g.R("printed")==1&&g.R("genres")==4&&g.R("photo0Lo")==domestic+1,
                "Incorrect milestone preserved.");
        });
        var early=new RuralTrial(RuralStart(rules,412,age:1));early.Act("album");
        var late=new RuralTrial(RuralStart(rules,412,age:15));late.Act("album");
        late.Need(late.R("frames")>early.R("frames"),"Later photographic technology did not affect plate capacity.");
    }
}
