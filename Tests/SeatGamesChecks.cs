namespace Sovereign.Core;

internal static class SeatGamesChecks
{
    public static void Run(Balance rules)=>Simulation.CheckGamesInstitutions(rules);
}

public sealed partial class Simulation
{
    internal static void CheckGamesInstitutions(Balance rules)
    {
        CheckGamesProjects(rules);
        string[] actions=["team","rig","rules","entries","coach","hall","vault","brief","proposal","ladder"];
        var errors=new List<Exception>();
        for(int id=391;id<=400;id++)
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
                    SeatGamesRules.Validate(s);
                }
            }
            foreach(var c in sim.Trials(n)){c.Happiness=86;c.Fatigue=0;}
            Act(actions[id-391]);
            sim=Load(rules,sim.Save());n=sim.State.Nations[0];s=n.Seat;
            Dawn();
            switch(id)
            {
                case 391:
                    int title=R("code");Dawn(3);Verify(sim.DecideSeat(0,"launch")!=null,"budget limit");Act("edit");Dawn();Act("launch");
                    Verify(R("launches")==1 && R("game0")==title && GamingTitle(title)!="Unassigned","indie title lost");break;
                case 392:
                    for(int j=0;j<3;j++){Act("train");Dawn();}Act("final");Dawn(2);Verify(R("finals")==1&&R("wear")==4,"training trial");Act("service");Verify(R("wear")==0,"offline repair");break;
                case 393:
                    Act("gather");Dawn(5);Verify(R("abandoned")==1&&R("turn")==0,"abandoned campaign");
                    Act("gather");Dawn();for(int j=0;j<3;j++){Act("round");Dawn();}
                    Verify(R("campaigns")==1&&R("abandoned")==0,"campaign end");break;
                case 394:
                    for(int j=0;j<4;j++){Act("seed");Dawn();}
                    Act("draw");Verify(R("brackets")==1&&R("winner")>0 && R("entries")==0,"knockout draw");break;
                case 395:
                    Act("discipline1");Dawn(2);Verify(sim.DecideSeat(0,"graduate")!=null,"one discipline");Act("discipline2");Dawn(2);
                    Act("graduate");Verify(R("graduates")==1&&R("pupil")==0,"course graduation");break;
                case 396:Act("exhibit");Dawn();Act("announce");Dawn();Act("expo");Dawn();Verify(R("audience")==14 && sim.DecideSeat(0,"hall")!=null,"repeat booking");Dawn(3);Act("hall");Dawn(6);Verify(R("missed")==1,"venue closure");break;
                case 397:
                    int original=R("original");Act("collect");Dawn(5);Verify(sim.DecideSeat(0,"archive")!=null,"damaged media");
                    Act("inspect");Dawn();Act("archive");Dawn();Verify(R("archive0")==original&&sim.DecideSeat(0,"collect")!=null,"duplicate recovery");
                    Act("local");Dawn();Verify(R("original")!=original,"repeat original");break;
                case 398:
                    Verify(sim.DecideSeat(0,"judge")!=null,"pre-existing entry");Act("amend");Dawn();
                    var built=sim.AddBuilding(0,R("selected")==1?BuildingKind.House:BuildingKind.Farm,n.Capital+new Point(14,0),1);
                    Act("judge");Verify(R("winner")==built.Id && R("challenges")==1,"construction credit");break;
                case 399:
                    Verify(sim.DecideSeat(0,"mod2")!=null,"missing review");Act("peer");Dawn();Act("mod1");Dawn(8);
                    Verify(R("active")==0,"term");Act("proposal");Dawn();Act("peer");Dawn();Act("mod2");Dawn();Act("revert");Verify(R("active")==0&&R("adoptions")==2,"early reversion");break;
                case 400:
                    Act("match1");Verify(Math.Abs(R("rating1")-R("rating2"))==40,"ratings");Dawn(5);
                    Verify(R("seasons")==1&&R("champion")>0&&Math.Abs(R("rating1")-R("rating2"))==20,"season reset");break;
            }
            SeatGamesRules.Validate(s);
        }
        Console.WriteLine("Games · 10 decision, persistence and consequence scenarios passed.");
    }
}
