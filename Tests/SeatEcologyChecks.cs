namespace Sovereign.Core;

internal static class SeatEcologyChecks
{
    public static void Run(Balance rules)=>Simulation.CheckEcologyInstitutions(rules);
}

public sealed partial class Simulation
{
    internal static void CheckEcologyInstitutions(Balance rules)
    {
        string[] actions=["plan","refuge","shelter","target","park","nursery","climate","water","basin","standard","power","corridor","restore","field","welfare"];
        var errors=new List<Exception>();
        for(int id=536;id<=550;id++)
            try{ CheckCase(id); }catch(Exception e){errors.Add(new InvalidOperationException($"#{id} {e.Message}",e));}
        if(errors.Count>0)throw new AggregateException(errors);
        foreach(int age in new[]{1,5,9,11,14})
        {
            var park=new RuralTrial(RuralStart(rules,540,age:age));
            park.Act("park");park.Next();park.Act("tour");park.Next(2);
            foreach(var game in new[]{park,new RuralTrial(Load(rules,park.Sim.Save()))})
            {
                game.Act("ranger");int term=3+game.Sim.MandateEra(game.N);
                game.Need(game.R("greenDays")==term&&game.R("habitat")==12,"Ranger recovery after load.");
                game.Next(term);game.Need(game.R("greenDays")==0&&game.Sim.DecideSeat(0,"ranger")!=null,"Duplicate ranger training.");
            }
        }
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
                    SeatEcologyRules.Validate(s);
                }
            }
            foreach(var c in sim.Trials(n)){c.Happiness=86;c.Fatigue=0;c.Wealth=8;}
            Building Build(BuildingKind kind,Point at)=>sim.AddBuilding(0,kind,at,1);
            void Staff(Building site)
            {
                var worker=sim.Trials(n).First(x=>x.Workplace==0);worker.Workplace=site.Id;sim.CountWorker(worker);
            }
            Act(actions[id-536]);
            sim=Load(rules,sim.Save());n=sim.State.Nations[0];s=n.Seat;
            Dawn();
            switch(id)
            {
                case 536:
                    Act("protect");var point=sim.Terrain.Deposits[R("forest")-1].Position;
                    Verify(sim.ManagedTimber(0,point)==0 && sim.ManagedTimber(1,point)==1,"protected stand");Dawn();
                    Act("permit");Verify(sim.ManagedTimber(0,point)>0,"permitted harvest");Dawn(2);Verify(R("cycles")==1&&sim.ManagedTimber(0,point)==0,"closure");
                    Act("fallow");Verify(R("rest")==6&&R("cover")==11,"extended protection");break;
                case 537:case 538:
                    if(id==538){Act("donate");Dawn();}
                    Act("care");Dawn(3);Verify(R(id==537?"rescues":"cared")==1&&R("fund")==0,"sheltered animal");
                    Act(id==537?"track":"audit");Dawn(2);Verify(R("reviews")==1,"care follow-up");break;
                case 539:Act("extend");Dawn();Act("sign");Dawn(12);Verify(R("agreements")==1&&R("days")==12,"protected period");
                    Act("rollover");Dawn(6);Verify(R("days")==18&&R("agreements")==1,"renewal counted twice");break;
                case 540:Act("gate");Dawn();Act("tour");Dawn(2);Verify(R("visitors")==4&&R("habitat")==8,"tour effect");Act("ranger");
                    Verify(R("habitat")==10&&R("tour")==3,"ranger");Dawn();Act("rest");Verify(R("habitat")==12,"habitat recovery");break;
                case 541:Act("plant");Dawn();Act("mulch");Dawn(5);Verify(R("stands")==1&&R("canopy")==12,"regrowth");
                    Act("seedbank");Verify(R("canopy")==8&&R("seed")==3,"seed reserve");break;
                case 542:Act("region");Dawn();Act("adapt");Dawn(5);Verify(R("seasons")==1,"seasonal planning");Act("relief");break;
                case 543:Act("homes");Dawn();Verify(R("savings")==1&&R("water")==11,"conservation");Act("cistern");
                    Verify(R("water")==9&&R("cistern")==2,"emergency supply was free");Dawn();Act("fields");Dawn();Act("fields");Dawn();Act("reduce");Verify(R("fields")==0&&R("homes")==0,"rationing");break;
                case 544:
                    var coast=Enumerable.Range(0,3000).Select(i=>n.Capital+Point.Polar(i*2.399963f,22+MathF.Sqrt(i)*3))
                        .Where(p=>sim.Terrain.Walkable(p)&&sim.Berth(p)!=null).ToArray();
                    var source=coast.First();var mouth=sim.Berth(source)!.Value;
                    var target=coast.First(p=>sim.Berth(p) is {} exit&&exit.DistanceTo(mouth) is >5 and <=100&&sim.Water.Clear(mouth,exit));
                    sim.AddBuilding(0,BuildingKind.Dock,target,1);var line=Build(BuildingKind.Toolworks,source);
                    line.Factory=new(){Pollution=1.8f,Working=true};Act("watch");Dawn();Act("clean");Dawn();
                    Verify(R("clean")==1&&R("dirty")==1&&line.Factory.Pollution<1,"measured contamination");Act("filter");
                    Verify(line.Factory.Pollution<.5f,"water link remediation");break;
                case 545:
                    var core=sim.State.Settlements.Values.First(x=>x.Nation==0);
                    for(int j=0;j<3;j++)Build(BuildingKind.House,core.Center+new Point(j*5,8)).Settlement=core.Id;
                    Act("map");Dawn();Act("audit");Verify(R("valid")==12,"density check");Dawn();Act("public");Verify(R("valid")==7,"central works");break;
                case 546:
                    var mill=Build(BuildingKind.Windmill,n.Capital+new Point(8,0));
                    var factory=Build(BuildingKind.Toolworks,n.Capital+new Point(14,0));Staff(mill);Staff(factory);Act("connect");Dawn(3);
                    Verify(R("transitions")==1&&R("running")==1,"wind commissioning");Act("bearing");Verify(R("running")==0,"refit bypassed downtime");
                    Dawn(2);Verify(R("running")==1&&R("transitions")==1,"refit credited a second transition");Act("clear");Verify(R("running")==0,"detachment");break;
                case 547:Act("link");Dawn();Verify(R("habitats")==1,"missing plot");Act("census");Dawn();Act("release");Verify(R("length")==0&&R("forest")==0,"released area");
                    Dawn();Verify(R("observe")==0&&R("reviews")==0,"counted a released corridor");break;
                case 548:
                    var works=Build(BuildingKind.Toolworks,n.Capital+new Point(10,0));works.Factory=new(){Pollution=5};
                    Act("project");Dawn();Act("scrub");Dawn(5);Verify(R("sites")==1&&works.Factory.Pollution<1,"polluted district");
                    Act("bond");works.Factory.Pollution=2;Dawn(2);Verify(R("reviews")==0&&R("observe")==0,"relapse ignored");break;
                case 549:Act("trial2");Dawn(5);Verify(R("studies")==1&&R("policy")==0,"observation period");Act("replicate");Verify(R("papers")==1,"papers reused");break;
                case 550:Act("close");Dawn();Act("inspect");Verify(R("inspections")==1,"ban inspection");Dawn();Act("extend");
                    Verify(R("ban")==6,"closure extension");Dawn(7);Verify(R("ban")==0,"closure duration");break;
            }
            SeatEcologyRules.Validate(s);
        }
        Console.WriteLine("Ecology · 15 decision, persistence and consequence scenarios passed.");
    }
}
