namespace Sovereign.Core;

internal static class SeatSportsChecks
{
    public static void Run(Balance rules)=>Simulation.CheckSportsInstitutions(rules);
}

public sealed partial class Simulation
{
    internal static void CheckSportsInstitutions(Balance rules)
    {
        string[] actions=["routine","dojo","scales","route","beach","lodge","park","course","bows","committee"];
        var errors=new List<Exception>();
        for(int id=371;id<=380;id++)
            try{ CheckCase(id); }catch(Exception e){errors.Add(new InvalidOperationException($"#{id} {e.Message}",e));}
        if(errors.Count>0)throw new AggregateException(errors);
        void CheckCase(int id)
        {
            void Verify(bool ok,string why)
            {
                if(!ok)throw new InvalidOperationException($"{id} · {why}");
            }
            var profiles=rules.Nations.CampaignProfiles(3,42);
            profiles[0]=profiles[0] with {Government=rules.Nations.Governments.Single(p=>p.Value.CatalogueNumber==id).Key,Traits=[]};
            var sim=New(rules,42,profiles,new WorldSettings());
            var n=sim.State.Nations[0];var s=n.Seat;
            n.SetTreasury(300);
            int R(string key)=>s.Read(key);
            void Act(string act)
            {
                var pick=sim.SeatOptions(0).Choices.Single(x=>x.Id==act);
                double before=n.Treasury;
                string? problem=sim.DecideSeat(0,act);
                Verify(problem==null && n.Treasury==before-pick.Gold,$"{act} · {problem}");
                Verify(sim.DecideSeat(0,act)!=null && n.Treasury==before-pick.Gold,"repeat allowed");
            }
            void Dawn(int days=1)
            {
                while(days-->0)
                {
                    sim.State.Tick+=(long)(rules.TickRate*rules.SecondsPerDay);
                    sim.InstitutionDay(n);
                    SeatSportsRules.Validate(s);
                }
            }
            foreach(var c in sim.Trials(n)){c.Happiness=86;c.Fatigue=0;}
            Act(actions[id-371]);
            sim=Load(rules,sim.Save());n=sim.State.Nations[0];s=n.Seat;
            Dawn();
            switch(id)
            {
                case 371:Act("land");Dawn();Act("land");Dawn();Act("twist");Dawn();Act("final");Verify(R("medals")==1&&R("best")==13,"execution mark");break;
                case 372:Act("pupil");Dawn();Act("grade");Verify(R("retest")==2,"failed grading");Dawn(2);Act("form");Dawn();Act("spar");Dawn();Act("grade");Verify(R("promotions")==1,"belt award");break;
                case 373:
                    Act("lift");Dawn();Verify(sim.DecideSeat(0,"lift")!=null,"ignored recovery");Dawn();
                    Act("lift");Dawn(2);Act("lift");Verify(R("missed")==1,"overweight attempt");Dawn(4);Act("class");Dawn(3);Act("lift");
                    Verify(R("record1")>0&&R("record2")>0,"class records");break;
                case 374:
                    Act("run");Verify(R("dnf")==1,"unassisted runner");Dawn();Act("loop");Dawn();Act("loop");Dawn();
                    for(int j=0;j<3&&sim.SeatOptions(0).Choices.Single(o=>o.Id=="station").Problem==null;j++){Act("station");Dawn();}
                    Act("run");Verify(R("long")==1 && R("dnf")==0 && R("stops")==0,"planned marathon");break;
                case 375:
                    Verify(sim.DecideSeat(0,"port")!=null,"dock requirement");
                    var coast=Enumerable.Range(0,3000).Select(i=>n.Capital+Point.Polar(i*2.399963f,22+MathF.Sqrt(i)*3))
                        .Where(p=>sim.Terrain.Walkable(p)&&sim.Berth(p)!=null)
                        .First(p=>sim.Terrain.Height(sim.Berth(p)!.Value+Point.Polar(.4f,3))>-3);
                    sim.AddBuilding(0,BuildingKind.Dock,coast,1);Act("port");Dawn();Act("shore1");Dawn();Act("heat");Verify(R("contests")==1,"coastal conditions");break;
                case 376:Act("beds");Dawn();Act("trail");Dawn();Act("snow");Dawn(3);Verify(R("visitors")==12,"visitor count");Dawn();Verify(R("visitors")==12,"off-season attendance");break;
                case 377:Act("feature1");Dawn();Act("feature2");Dawn();Act("feature3");Dawn();Act("jam");Dawn();Verify(R("score")==12 && R("wear")==1,"feature diversity");Act("surface");Verify(R("wear")==0,"park repair");break;
                case 378:for(int j=0;j<6;j++){Act("fair"+j%2);Dawn();}Act("open");Verify(R("major")==1 && R("par")==66+R("hazards"),"terrain par");break;
                case 379:Act("shoot");Dawn();Act("check");Dawn();Act("shoot");Dawn();Act("shoot");Dawn();Act("check");Dawn();Act("shoot");Verify(R("circuits")==1 && R("sets")==0 && R("faults")==0,"standard bow circuit");break;
                case 380:
                    Act("qualify0");Dawn();Act("qualify1");Dawn();Verify(sim.DecideSeat(0,"travel")!=null,"incomplete team");Act("qualify2");Dawn();
                    Act("travel");Verify(R("delegations")==1 && R("entry0")==0,"team reset");break;
            }
            string outreach=new[]{"replay","demonstrate","physio","marshal","rescue","shuttle","festival","public-tee","salvage","homecoming"}[id-371];
            Dawn();
            var copy=Load(rules,sim.Save());
            Act(outreach);
            Verify(copy.DecideSeat(0,outreach)==null && copy.Save()==sim.Save(),"outreach changed across reload");
            Verify(R("outreach")>0 && R("outreach")==SeatSportsRules.Opportunities(s),"unknown qualification");
            Dawn();Verify(sim.DecideSeat(0,outreach)!=null,"reused completed effort");
            SeatSportsRules.Validate(s);
        }
        Console.WriteLine("Sports · 10 decision, persistence and consequence scenarios passed.");
    }
}
