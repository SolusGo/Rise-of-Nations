namespace Sovereign.Core;

internal static class SeatWorkshopChecks
{
    public static void Run(Balance rules)=>Simulation.CheckWorkshopInstitutions(rules);
}

public sealed partial class Simulation
{
    internal static void CheckWorkshopInstitutions(Balance rules)
    {
        string[] actions=["survey","kiln","pattern","mill","order","gauge","depot","design","studio","plan"];
        var errors=new List<Exception>();
        for(int id=321;id<=330;id++)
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
                    SeatWorkshopRules.Validate(s);
                }
            }
            foreach(var c in sim.Trials(n)){c.Happiness=86;c.Fatigue=0;}
            Act(actions[id-321]);
            sim=Load(rules,sim.Save());n=sim.State.Nations[0];s=n.Seat;
            Dawn();
            // Fork the opening to exercise alternative uses of the same materials.
            var untouched=Load(rules,sim.Save());
            switch(id)
            {
                case 321:
                {
                    int trade=R("trade");
                    var site=sim.CommerceFixtureSite(BuildingKind.House,.1f);
                    Act("tool"+trade);Dawn();Act("prove");
                    site.Progress=.5f;n.Production[(int)Resource.Food]=n.Production[(int)Resource.Stone]=3;Dawn();
                    Verify(R("tested")==1,"Working kit not recognised.");break;
                }
                case 322:
                    Act("fire");Dawn();foreach(var c in sim.Trials(n))c.Hunger=15;
                    float amount=n.Amount(Resource.Food);int jars=R("jars");Act("fill");
                    Verify(R("jars")==jars-2 && n.Amount(Resource.Food)==amount-2,"Food and jars diverged.");break;
                case 323:
                    Act("fit");Verify(R("bolts")==3 && sim.Trials(n).Any(c=>c.LastClothedDay==sim.Day),"Fitting did not clothe a resident.");break;
                case 324:
                    Act("pulp");Dawn();Act("gazette");Dawn(2);Verify(R("gazettes")==1,"Paper gazette missing.");break;
                case 325:
                    sim.WorksTestSite(BuildingKind.Farm);Dawn();Act("fit1");Dawn();Act("align");Dawn(2);
                    Verify(R("alignments")==1 && R("life")==12,"Drive alignment missing.");break;
                case 326:
                    Act("blank");Dawn();Act("hone");Dawn();Act("seal");Dawn();
                    var hall=sim.ReviewSites(0).First(x=>x.Kind==BuildingKind.TownHall);
                    float health=hall.Health;hall.Health-=10;Act("install");Dawn();
                    Verify(hall.Health==health && sim.DecideSeat(0,"install")!=null,"Certificate used twice.");break;
                case 327:
                    sim.WorksTestSite(BuildingKind.School);n.Stock[(int)Resource.Tools]=1;
                    Act("sort");Dawn();Act("reuse");Dawn();
                    Verify(R("classes")==1 && R("debris")==0 && sim.DecideSeat(0,"recover")!=null,"Workshop materials recovered twice.");break;
                case 328:
                {
                    var factory=sim.AddBuilding(0,BuildingKind.Toolworks,n.Capital+new Point(15,0),1);
                    n.Store(Resource.Tools,5,1000);n.Store(Resource.Steel,20,1000);Act("connect");Dawn();Act("monitor");
                    for(int tick=0;tick<16;tick++)sim.AdvanceFactories();
                    Dawn();Verify(R("observations")==1 && factory.Factory?.Batches>0,"Observed controller missed production.");break;
                }
                case 329:
                    Act("train");Dawn();Act("train");Dawn();Act("piece");Dawn();Act("teach");int pupil=R("pupil");
                    Dawn(2);Act("succeed");Verify(R("master")==pupil && R("trained")==0 && R("gallery")==1,"Artisan succession lost work.");break;
                case 330:
                    Act("build");Dawn(4);Act("connect");n.MealCoverage=.4f;Dawn();
                    Verify(R("connections")==0 && R("commission")==0,"Supply failure credited an aqueduct connection.");break;
            }
            sim=untouched;n=sim.State.Nations[0];s=n.Seat;
            switch(id)
            {
                case 321:Act("tool"+R("trade"));Verify(R("supplied")==1 && R("kit")>0,"mismatch");Dawn(13);Verify(R("kit")==0,"kit expiry");break;
                case 322:Act("fire");Dawn();Act("seal");Verify(R("fired")==1 && R("sealed")==6,"containers");Dawn(6);Verify(R("sealed")==0,"expired protection");break;
                case 323:Act("coats");Dawn();Act("canvas");Verify(R("canvas")>0&&R("warm")>0,"industrial diversion");Dawn(9);Verify(R("warm")==0&&R("canvas")==0,"clothing expiry");break;
                case 324:Act("pulp");Dawn(4);Verify(R("issued")>0,"paper not delivered");Dawn(28);Verify(R("backlog")>0,"paper shortage");break;
                case 325:
                    sim.AddBuilding(0,BuildingKind.Farm,n.Capital+new Point(14,0),1);
                    Verify(sim.DecideSeat(0,"fit1")!=null,"early installation");Dawn();Act("fit1");
                    Verify(R("upgrades")==1 && R("life")>0,"drive installation");Verify(sim.Demolish(0,R("fitted"))==null,"removal");Dawn();Verify(R("life")==0,"phantom upgrade");break;
                case 326:Act("blank");Dawn();Act("hone");Dawn();Act("seal");Verify(R("certified")==1,"precision inspection");Dawn(8);Act("blank");Dawn();Act("seal");Verify(R("scrap")==1,"bad gauge");break;
                case 327:
                    var site=sim.AddBuilding(0,BuildingKind.Toolworks,n.Capital+new Point(17,0),1);
                    Verify(sim.Demolish(0,site.Id)==null && R("debris")==10,"wrong demolition yield");
                    Verify(sim.Demolish(0,site.Id)!=null && R("debris")==10,"duplicate salvage");
                    sim.SpendNear(0,Resource.Wood,12,n.Capital);var before=n.Amount(Resource.Wood);
                    Act("recover");Verify(R("debris")==6 && R("recovered")==4 && n.Amount(Resource.Wood)==before+4,"timber not credited");break;
                case 328:
                    var line=sim.AddBuilding(0,BuildingKind.Toolworks,n.Capital+new Point(15,0),1);
                    n.Store(Resource.Tools,5,1000);n.Store(Resource.Steel,20,1000);
                    Verify(sim.FactoryStatus(line).Contains("workers"),"no crew guard");
                    Act("connect");Verify(sim.FactoryStatus(line)=="",sim.FactoryStatus(line));
                    for(int tick=0;tick<16;tick++)sim.AdvanceFactories();
                    Dawn();Verify(R("cycles")>0 && sim.Workers(line.Id)==0,"unstaffed batch");
                    Dawn(9);Verify(sim.FactoryStatus(line).Contains("workers"),"unmaintained line");
                    Act("maintain");Verify(sim.FactoryStatus(line)=="","maintenance failed");break;
                case 329:Act("train");Dawn();Act("train");Dawn();Act("piece");Dawn();Verify(sim.DecideSeat(0,"piece")!=null && R("gallery")==1,"studio limits");Act("gift");Verify(R("gallery")==0,"donation");break;
                case 330:
                    for(int j=1;j<=4;j++){Act("build");Dawn();Act("shift");Dawn(2);Verify(R("stages")==j,"aqueduct schedule");}
                    Verify(sim.DecideSeat(0,"build")!=null,"endless stages");break;
            }
            SeatWorkshopRules.Validate(s);
        }
        foreach(int age in new[]{1,5,9,11,14})
        {
            var game=new RuralTrial(RuralStart(rules,330,age:age));
            game.Act("plan");game.Next();game.Act("build");game.Next(4);game.Act("connect");
            foreach(var g in new[]{game,new RuralTrial(Load(rules,game.Sim.Save()))})
            {
                g.Next(2);
                g.Need(g.R("connections")==1 && g.R("orderDays")==3+g.Sim.ScienceGrade(g.N),"District inspection lost its stage.");
                g.Need(g.Sim.DecideSeat(0,"build")!=null,"New section ignored age progression.");
            }
        }
        Console.WriteLine("Workshop · 10 decision, persistence and consequence scenarios passed.");
    }
}
